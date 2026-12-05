using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public sealed class StationaryShieldService : Script
{
	private sealed class Preview
	{
		public int SqlId;

		public int Generation;

		public string Location = "";

		public int Slot;

		public long Expires;
	}

	private sealed class VehicleApproach
	{
		public int VehicleId;

		public int Generation;

		public uint Dimension;

		public Vector3 Position = new Vector3();

		public double Speed;

		public DateTime SampledAt;
	}

	private sealed class Deployment
	{
		public int Uuid;

		public int PlayerId;

		public int Generation;

		public int SqlId;

		public string Location = "";

		public short Slot;

		public uint Dimension;

		public GTANetworkAPI.Object? Object;

		public string? Timer;

		public int Health;

		public long Expires;

		public Dictionary<int, DateTime> ImpactSamples = new Dictionary<int, DateTime>();

		public long LastImpactAt;

		public bool Released;
	}

	private sealed class MutationScope : IDisposable
	{
		private readonly int previous = AllowedMutation.Value;

		public MutationScope(int sqlId)
		{
			AllowedMutation.Value = sqlId;
		}

		public void Dispose()
		{
			AllowedMutation.Value = previous;
		}
	}

	public const int MaxDurability = 20000;

	public const int LifetimeSeconds = 1800;

	public const string Model = "mj_shield_open";

	private const float PlacementDistance = 5f;

	private static readonly ConcurrentDictionary<int, Deployment> Active = new ConcurrentDictionary<int, Deployment>();

	private static readonly ConcurrentDictionary<int, Deployment> Owners = new ConcurrentDictionary<int, Deployment>();

	private static readonly ConcurrentDictionary<int, Preview> Previews = new ConcurrentDictionary<int, Preview>();

	private static readonly ConcurrentDictionary<int, VehicleApproach> VehicleApproaches = new ConcurrentDictionary<int, VehicleApproach>();

	private static readonly ConcurrentDictionary<int, VehicleApproach> VehicleSamples = new ConcurrentDictionary<int, VehicleApproach>();

	private static readonly AsyncLocal<int> AllowedMutation = new AsyncLocal<int>();

	private static readonly nLog Log = new nLog("Inventory.StationaryShield");

	public static void TrackVehicleMovement(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		VehicleApproach value;
		if (Active.IsEmpty || sessionData == null || !sessionData.LoggedIn || !player.IsInVehicle || player.VehicleSeat != 0)
		{
			VehicleApproaches.TryRemove(player.Value, out value);
			VehicleSamples.TryRemove(player.Value, out value);
			return;
		}
		Vector3 position = player.Position;
		VehicleApproach vehicleApproach = new VehicleApproach
		{
			VehicleId = player.Vehicle.Value,
			Generation = sessionData.SessionGeneration,
			Dimension = player.Dimension,
			Position = new Vector3(position.X, position.Y, position.Z),
			SampledAt = ServerTime.NowMsk
		};
		VehicleSamples.TryGetValue(player.Value, out VehicleApproach value2);
		VehicleSamples[player.Value] = vehicleApproach;
		if (value2 == null || value2.VehicleId != vehicleApproach.VehicleId || value2.Generation != vehicleApproach.Generation || value2.Dimension != vehicleApproach.Dimension)
		{
			VehicleApproaches.TryRemove(player.Value, out value);
			return;
		}
		double totalSeconds = (vehicleApproach.SampledAt - value2.SampledAt).TotalSeconds;
		if (!(totalSeconds <= 0.0) && !(totalSeconds > 3.0))
		{
			vehicleApproach.Speed = (double)vehicleApproach.Position.DistanceTo2D(value2.Position) / totalSeconds;
			if (double.IsFinite(vehicleApproach.Speed) && vehicleApproach.Speed >= 2.0 && vehicleApproach.Speed <= 150.0)
			{
				VehicleApproaches[player.Value] = vehicleApproach;
			}
		}
	}

	public static void RequireMutationAllowed(int sqlId)
	{
		if (Active.ContainsKey(sqlId) && AllowedMutation.Value != sqlId)
		{
			throw new InventoryPlanFailedException("shield_placed", "shield_placed");
		}
	}

	private static bool CanRemain(ExtPlayer player, SessionData? session)
	{
		if (session != null && session.IsConnect)
		{
			CharacterData? characterData = player.GetCharacterData();
			if (characterData != null && characterData.IsAlive)
			{
				CharacterData? characterData2 = player.GetCharacterData();
				if (characterData2 != null && characterData2.DemorganTime == 0 && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.DeathData.HospitalTransitionStarted)
				{
					if (session.WarData.IsWarZone)
					{
						if (session.WarData.Type != WarType.Gangs)
						{
							return session.WarData.Type != WarType.OrgWarZone;
						}
						return false;
					}
					return true;
				}
			}
		}
		return false;
	}

	private static bool CanAct(ExtPlayer player, SessionData? session)
	{
		if (CanRemain(player, session) && !player.IsInVehicle && !session.CuffedData.Cuffed && !session.AntiAnimDown)
		{
			return !WorkToolHandLogic.IsHandsBusy(player);
		}
		return false;
	}

	private static bool IsCurrent(Deployment deployment, out ExtPlayer player)
	{
		player = null;
		if (Active.TryGetValue(deployment.SqlId, out Deployment value) && value == deployment && Trigger.TryGetPlayerGeneration(deployment.PlayerId, deployment.Generation, out player))
		{
			return player.GetCharacterData()?.UUID == deployment.Uuid;
		}
		return false;
	}

	public static Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (item.ItemId != ItemId.StationaryShield)
		{
			return Task.FromResult(result: false);
		}
		SessionData sessionData = player.GetSessionData();
		int num = player.GetCharacterData()?.UUID ?? 0;
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
		if (CanAct(player, sessionData) && !sessionData.IsSafeZone && num > 0 && !Owners.ContainsKey(num) && (!(location != "inventory") || !(location != "fastSlots")) && !item.Locked && !sessionData.ConsumableUsePending && !sessionData.MedicalUsePending && item.SqlId > 0 && itemData.SqlId == item.SqlId && itemData.Count == 1 && itemData.ItemId == ItemId.StationaryShield)
		{
			ItemsTrade? itemsTrade = sessionData.ItemsTrade;
			if (itemsTrade == null || !itemsTrade.IsSqlReserved(item.SqlId))
			{
				Previews[num] = new Preview
				{
					SqlId = item.SqlId,
					Generation = sessionData.SessionGeneration,
					Location = location,
					Slot = index,
					Expires = Environment.TickCount64 + 120000
				};
				ClientEvents.client_inventory_objecteditor(player, (int)NAPI.Util.GetHashKey("mj_shield_open"), location, index);
				ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(itemData), false);
				return Task.FromResult(result: true);
			}
		}
		string msg;
		if (sessionData != null && sessionData.IsSafeZone)
		{
			msg = "Щит нельзя установить в зелёной зоне.";
		}
		else if (Owners.ContainsKey(num))
		{
			msg = "У вас уже установлен щит. Дождитесь его удаления.";
		}
		else if (WorkToolHandLogic.IsHandsBusy(player))
		{
			msg = "Освободите руки, чтобы установить щит.";
		}
		else
		{
			msg = (item.Locked ? "Щит занят другим действием." : "Сейчас нельзя установить щит.");
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
		NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
		ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(itemData), false);
		return Task.FromResult(result: true);
	}

	public static async Task<bool> TryPlaceAsync(ExtPlayer player, string location, int index, InventoryItemData expected, Vector3 position, float heading)
	{
		if (expected.ItemId != ItemId.StationaryShield)
		{
			return false;
		}
		string failure = "Сейчас нельзя установить щит.";
		Deployment deployment = await Trigger.RunOnMainThreadAsync(() =>
		{
			SessionData sessionData = player.GetSessionData();
			int num = player.GetCharacterData()?.UUID ?? 0;
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
			float num2 = player.Position.DistanceTo(position);
			bool flag2 = Previews.TryGetValue(num, out Preview value) && value.Expires >= Environment.TickCount64 && value.SqlId == expected.SqlId && value.Generation == sessionData?.SessionGeneration && value.Location == location && value.Slot == index;
			if (CanAct(player, sessionData) && !sessionData.IsSafeZone && num > 0 && expected.SqlId > 0 && !sessionData.ConsumableUsePending && !sessionData.MedicalUsePending && flag2 && index >= 0 && index <= 32767 && (!(location != "inventory") || !(location != "fastSlots")) && float.IsFinite(position.X) && float.IsFinite(position.Y) && float.IsFinite(position.Z) && float.IsFinite(heading) && !(num2 > 5f) && itemData.SqlId == expected.SqlId && itemData.ItemId == ItemId.StationaryShield && itemData.Count == 1 && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = sessionData.ItemsTrade;
				if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemData.SqlId))
				{
					Previews.TryRemove(num, out Preview _);
					Deployment deployment2 = new Deployment
					{
						Uuid = num,
						PlayerId = player.Value,
						Generation = sessionData.SessionGeneration,
						SqlId = expected.SqlId,
						Location = location,
						Slot = (short)index,
						Dimension = player.Dimension
					};
					if (!Owners.TryAdd(num, deployment2))
					{
						failure = "У вас уже установлен щит. Дождитесь его удаления.";
						return (Deployment)null;
					}
					if (!Active.TryAdd(deployment2.SqlId, deployment2))
					{
						Owners.TryRemove(num, out Deployment _);
						return (Deployment)null;
					}
					itemData.Locked = true;
					return deployment2;
				}
			}
			failure = ((sessionData != null && sessionData.IsSafeZone) ? "Щит нельзя установить в зелёной зоне." : ((num2 > 5f) ? "Установите щит не дальше 5 метров от персонажа." : ((!flag2) ? "Заново откройте установку щита и выберите место." : (itemData.Locked ? "Щит занят другим действием." : failure))));
			Log.Write($"Placement rejected uuid={num} sqlId={expected.SqlId} distance={num2:F2} preview={flag2} locked={itemData.Locked} safeZone={sessionData?.IsSafeZone}", nLog.Type.Warn);
			return (Deployment)null;
		}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 169).ConfigureAwait(continueOnCapturedContext: false);
		if (deployment == null)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.IsConnect)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, failure, 3000);
					NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
					ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
				}
			}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 208).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		bool placed = false;
		bool result;
		try
		{
			TaskCompletionSource<bool> animation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!IsCurrent(deployment, out ExtPlayer player2) || !CanAct(player2, player2.GetSessionData()) || player2.GetSessionData().IsSafeZone || player2.Position.DistanceTo(position) > 5f || player2.Dimension != deployment.Dimension)
				{
					animation.TrySetResult(result: false);
				}
				else
				{
					Trigger.PlayTimedUseAnimation(player2, "majestic_animations_props_custom_3", "shield_intro", 0, 1460, () =>
					{
						animation.TrySetResult(result: true);
					}, "stationaryshield", skipPlayIfInVehicle: false, () =>
					{
						animation.TrySetResult(result: false);
					});
				}
			}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 222).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await animation.Task.ConfigureAwait(continueOnCapturedContext: false)))
			{
				result = false;
			}
			else if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!IsCurrent(deployment, out ExtPlayer player2) || !CanAct(player2, player2.GetSessionData()) || player2.GetSessionData().IsSafeZone || player2.Position.DistanceTo(position) > 5f || player2.Dimension != deployment.Dimension)
				{
					return false;
				}
				deployment.Object = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("mj_shield_open"), position, new Vector3(0f, 0f, heading), 0, deployment.Dimension);
				GTANetworkAPI.Object? obj = deployment.Object;
				if ((object)obj == null || !obj.Exists)
				{
					return false;
				}
				deployment.Timer = Timers.Start(1000, () =>
				{
					GTANetworkAPI.Object? obj2 = deployment.Object;
					if ((object)obj2 == null || !obj2.Exists || (deployment.Expires > 0 && Environment.TickCount64 >= deployment.Expires))
					{
						Release(deployment);
					}
					else if (deployment.Expires != 0L)
					{
						int value = (int)((deployment.Expires - Environment.TickCount64 + 999) / 1000);
						deployment.Object.SetSharedData("shieldSeconds", value);
					}
				}, isnapitask: true, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 244);
				return !string.IsNullOrEmpty(deployment.Timer);
			}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 236).ConfigureAwait(continueOnCapturedContext: false)))
			{
				result = false;
			}
			else
			{
				InventoryDomainService.ExecuteResult result2 = await InventoryDomainService.ExecuteAsync($"shield_place:{deployment.SqlId}:{Guid.NewGuid():N}", "shield_place", deployment.Uuid, InventoryWriteChannel.OrderedBagKeys($"char_{deployment.Uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() => IsCurrent(deployment, out ExtPlayer player2) && CanAct(player2, player2.GetSessionData()) && !player2.GetSessionData().IsSafeZone && player2.Position.DistanceTo(position) <= 5f && player2.Dimension == deployment.Dimension && (deployment.Object?.Exists ?? false), "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 263).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_shield");
					}
					ItemLedger.SlotSnap row = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{deployment.Uuid}", location).ConfigureAwait(continueOnCapturedContext: false)).FirstOrDefault((ItemLedger.SlotSnap value) => !value.RamOnly && value.AutoId == deployment.SqlId && value.SlotId == deployment.Slot && value.ItemId == 634 && value.Count == 1);
					if (row == null || (!string.IsNullOrEmpty(row.Data) && (!int.TryParse(row.Data, out var result3) || result3 <= 0 || result3 > 30000)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_shield");
					}
					if (!(await Trigger.RunOnMainThreadAsync(() => IsCurrent(deployment, out ExtPlayer player2) && CanAct(player2, player2.GetSessionData()) && !player2.GetSessionData().IsSafeZone && player2.Position.DistanceTo(position) <= 5f && player2.Dimension == deployment.Dimension && (deployment.Object?.Exists ?? false), "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 275).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_shield");
					}
					deployment.Health = (string.IsNullOrEmpty(row.Data) ? 20000 : Math.Min(20000, int.Parse(row.Data, CultureInfo.InvariantCulture)));
					using (new MutationScope(deployment.SqlId))
					{
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, $"char_{deployment.Uuid}", location, deployment.Slot, 1).ConfigureAwait(continueOnCapturedContext: false);
						return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_shield");
					}
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!MedicalItemService.IsCommitted(result2))
				{
					result = false;
				}
				else
				{
					bool flag = await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Active.TryGetValue(deployment.SqlId, out Deployment value) && value == deployment)
						{
							GTANetworkAPI.Object? obj = deployment.Object;
							if ((object)obj != null && obj.Exists)
							{
								deployment.Expires = Environment.TickCount64 + 1800000;
								deployment.Object.Transparency = 255;
								deployment.Object.SetSharedData("shieldId", deployment.SqlId);
								deployment.Object.SetSharedData("shieldOwner", deployment.PlayerId);
								deployment.Object.SetSharedData("shieldHealth", deployment.Health);
								deployment.Object.SetSharedData("shieldSeconds", 1800);
								return true;
							}
						}
						return false;
					}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 287).ConfigureAwait(continueOnCapturedContext: false);
					placed = flag;
					await InventoryDomainService.ApplyLocalProjectionAsync(result2.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(deployment.PlayerId, deployment.Generation, out ExtPlayer player2) && player2.GetCharacterData()?.UUID == deployment.Uuid)
						{
							SessionData? sessionData = player2.GetSessionData();
							if (sessionData != null && sessionData.IsConnect)
							{
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
								ClientEvents.client_inventory_UpdateSlot(player2, deployment.Location, deployment.Slot, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player2, deployment.Location, deployment.Slot)), false);
							}
						}
					}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 300).ConfigureAwait(continueOnCapturedContext: false);
					result = placed;
				}
			}
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (placed)
				{
					GTANetworkAPI.Object? obj = deployment.Object;
					if ((object)obj != null && obj.Exists)
					{
						return;
					}
				}
				Release(deployment);
				if (Trigger.TryGetPlayerGeneration(deployment.PlayerId, deployment.Generation, out ExtPlayer player2) && player2.GetCharacterData()?.UUID == deployment.Uuid)
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось установить щит.", 3000);
				}
			}, "TryPlaceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 312).ConfigureAwait(continueOnCapturedContext: false);
		}
		return result;
	}

	public static bool TryPickup(ExtPlayer player, GTANetworkAPI.Object obj)
	{
		if (!Active.Values.Any((Deployment value) => value.Object?.Handle == obj.Handle))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Установленный щит одноразовый. Забрать его нельзя.", 3000);
		return true;
	}

	private static void Release(Deployment deployment)
	{
		if (!Active.TryGetValue(deployment.SqlId, out Deployment value) || value != deployment)
		{
			return;
		}
		deployment.Released = true;
		Active.TryRemove(deployment.SqlId, out Deployment value2);
		if (Owners.TryGetValue(deployment.Uuid, out Deployment value3) && value3 == deployment)
		{
			Owners.TryRemove(deployment.Uuid, out value2);
		}
		if (deployment.Timer != null)
		{
			Timers.Stop(deployment.Timer);
		}
		GTANetworkAPI.Object? obj = deployment.Object;
		if ((object)obj != null && obj.Exists)
		{
			deployment.Object.Delete();
		}
		if (deployment.Expires > 0)
		{
			return;
		}
		if (NeptuneEvo.Chars.Repository.ItemsData.Raw.TryGetValue($"char_{deployment.Uuid}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value4) && value4.TryGetValue(deployment.Location, out var value5) && value5.TryGetValue(deployment.Slot, out var value6) && value6.SqlId == deployment.SqlId)
		{
			value6.Locked = false;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(deployment.Uuid);
		if ((((object)playerByUUID == null) ? ((int?)null) : playerByUUID.GetCharacterData()?.UUID) == deployment.Uuid)
		{
			SessionData? sessionData = playerByUUID.GetSessionData();
			if (sessionData != null && sessionData.IsConnect)
			{
				NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(playerByUUID);
				ClientEvents.client_inventory_UpdateSlot(playerByUUID, deployment.Location, deployment.Slot, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(playerByUUID, deployment.Location, deployment.Slot)), false);
			}
		}
	}

	public static void OnDisconnect(ExtPlayer player)
	{
		VehicleApproaches.TryRemove(player.Value, out VehicleApproach value);
		VehicleSamples.TryRemove(player.Value, out value);
		int key = player.GetCharacterData()?.UUID ?? 0;
		Previews.TryRemove(key, out Preview _);
	}

	public static void PrepareForSeizure(ExtPlayer player)
	{
		int key = player.GetCharacterData()?.UUID ?? 0;
		Previews.TryRemove(key, out Preview _);
		if (Owners.TryGetValue(key, out Deployment value2) && value2.Expires == 0L)
		{
			Release(value2);
		}
	}

	[CustomEvent("server.stationaryShield.hit")]
	private void OnHit(ExtPlayer player, int sqlId, int weaponHash)
	{
		if (Active.TryGetValue(sqlId, out Deployment value))
		{
			GTANetworkAPI.Object? obj = value.Object;
			if ((object)obj != null && obj.Exists && value.Expires != 0L && !value.Released && CanRemain(player, player.GetSessionData()) && !player.GetSessionData().CuffedData.Cuffed && !player.GetSessionData().IsSafeZone && PvPDamageValidator.TryValidateShield(player, value.Object, weaponHash, out var damage))
			{
				AddDamage(value, damage);
			}
		}
	}

	[CustomEvent("server.stationaryShield.vehicleImpact")]
	private void OnVehicleImpact(ExtPlayer player, int sqlId, int vehicleId, float speedMax, float speedDrop)
	{
		SessionData sessionData = player.GetSessionData();
		ExtVehicle byValue = VehicleWorldSnapshotCache.GetByValue(vehicleId);
		long tickCount = Environment.TickCount64;
		if (!Active.TryGetValue(sqlId, out Deployment value))
		{
			return;
		}
		GTANetworkAPI.Object? obj = value.Object;
		if ((object)obj == null || !obj.Exists || value.Expires == 0L || value.Released || !CanRemain(player, sessionData) || sessionData.IsSafeZone || sessionData.CuffedData.Cuffed || !player.IsInVehicle || player.VehicleSeat != 0 || (object)byValue == null || !byValue.Exists)
		{
			return;
		}
		NetHandle? netHandle = player.Vehicle?.Handle;
		NetHandle handle = byValue.Handle;
		if (netHandle.HasValue && !(netHandle.GetValueOrDefault() != handle) && byValue.Dimension == value.Dimension && player.Dimension == value.Dimension && !(byValue.Position.DistanceTo(value.Object.Position) > 6f) && float.IsFinite(speedMax) && float.IsFinite(speedDrop) && !(speedMax < 5f) && !(speedMax > 150f) && !(speedDrop < 5f) && !(speedDrop > speedMax + 1f) && tickCount - value.LastImpactAt >= 300 && VehicleApproaches.TryGetValue(player.Value, out VehicleApproach value2) && value2.VehicleId == vehicleId && value2.Generation == sessionData.SessionGeneration && value2.Dimension == value.Dimension && (!value.ImpactSamples.TryGetValue(vehicleId, out var value3) || !(value3 >= value2.SampledAt)))
		{
			double totalSeconds = (ServerTime.NowMsk - value2.SampledAt).TotalSeconds;
			if (!(totalSeconds < 0.0) && !(totalSeconds > 3.0) && !(value2.Speed > (double)(speedMax + 35f)) && !((double)value2.Position.DistanceTo2D(value.Object.Position) > 6.0 + (double)speedMax * totalSeconds))
			{
				value.LastImpactAt = tickCount;
				value.ImpactSamples[vehicleId] = value2.SampledAt;
				AddDamage(value, 10000);
			}
		}
	}

	private static void AddDamage(Deployment deployment, int damage)
	{
		Trigger.SetMainTask(() =>
		{
			if (damage > 0 && !deployment.Released && deployment.Expires != 0L && Active.TryGetValue(deployment.SqlId, out Deployment value) && value == deployment)
			{
				GTANetworkAPI.Object? obj = deployment.Object;
				if ((object)obj != null && obj.Exists)
				{
					deployment.Health = Math.Max(0, deployment.Health - damage);
					if (deployment.Health == 0)
					{
						Release(deployment);
					}
					else
					{
						deployment.Object.SetSharedData("shieldHealth", deployment.Health);
					}
				}
			}
		}, "AddDamage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\StationaryShieldService.cs", 406);
	}
}
