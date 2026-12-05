using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public sealed class ParachuteItemService : Script
{
	private sealed class Flight
	{
		public int Uuid;

		public int Generation;

		public int SqlId;

		public int Slot;

		public int Epoch;

		public uint Dimension;

		public SessionData Session;

		public string Receipt = "";

		public string? Timer;

		public long ReportedAt;

		public long SampledAt;

		public int State = -1;

		public Vector3? Position;

		public double Distance;

		public int Chunk;

		public bool Deployed;

		public bool Consuming;

		public bool Consumed;

		public float PeakZ;

		public int DescendingSamples;

		public bool ProgressEligible;
	}

	private static readonly Dictionary<int, Flight> Flights = new Dictionary<int, Flight>();

	private static readonly HashSet<SessionData> PendingEquips = new HashSet<SessionData>();

	private static readonly nLog Log = new nLog("Inventory.Parachute");

	public const string EquippedSharedKey = "PARACHUTE_ITEM_EQUIPPED";

	public const string UsedSharedKey = "PARACHUTE_ITEM_USED";

	public static bool IsDeployed(ExtPlayer player)
	{
		if (Flights.TryGetValue(player.Value, out Flight value) && player.GetSessionData() == value.Session && value.State == 2 && Environment.TickCount64 - value.ReportedAt <= 1500 && CanAct(player))
		{
			if (!value.Consumed && !value.Consuming)
			{
				return Owns(player, value.SqlId);
			}
			return true;
		}
		return false;
	}

	public static async void SyncFromFastSlots(ExtPlayer player)
	{
		try
		{
			if (!CanAct(player))
			{
				Stop(player.Value);
				return;
			}
			if (Flights.TryGetValue(player.Value, out Flight value))
			{
				if (player.GetSessionData() == value.Session && player.Dimension == value.Dimension && value.Session.DeathData.DeathEpoch == value.Epoch && (value.Consumed || value.Consuming || Owns(player, value.SqlId)))
				{
					return;
				}
				Stop(player.Value);
			}
			if (Main.GetSharedData(player, "PARACHUTE_ITEM_EQUIPPED", defaultValue: false))
			{
				ClearEquipped(player);
			}
			for (int i = 0; i < NeptuneEvo.Chars.Repository.GetMaxSlots(player, "fastSlots"); i++)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", i);
				if (itemData.ItemId == ItemId.Parachute && itemData.Count > 0 && !itemData.Locked)
				{
					await TryUseAsync(player, "fastSlots", i, itemData, automatic: true).ConfigureAwait(continueOnCapturedContext: false);
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncFromFastSlots Exception: {arg}");
		}
	}

	public static bool IsLegitimateMovement(ExtPlayer player, Vector3 from, Vector3 to, double seconds)
	{
		if (!Flights.TryGetValue(player.Value, out Flight value) || !CanAct(player) || player.IsInVehicle || player.GetSessionData() != value.Session || player.GetUUID() != value.Uuid || player.Dimension != value.Dimension || value.Session.DeathData.DeathEpoch != value.Epoch || value.State < 0 || value.State > 2 || Environment.TickCount64 - value.ReportedAt > 1500 || seconds < 0.12 || seconds > 4.0 || (!value.Consumed && !value.Consuming && !Owns(player, value.SqlId)))
		{
			return false;
		}
		double num = (double)to.DistanceTo2D(from) / seconds;
		double num2 = (double)(from.Z - to.Z) / seconds;
		if (double.IsFinite(num) && double.IsFinite(num2) && num <= 35.0 && num2 >= 0.2)
		{
			return num2 <= (double)((value.State == 2) ? 15 : 100);
		}
		return false;
	}

	private static bool CanAct(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (player.Exists && sessionData != null && sessionData.IsConnect && sessionData.LoggedIn && characterData != null && characterData.IsAlive && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath)
		{
			return !sessionData.DeathData.IsDying;
		}
		return false;
	}

	private static bool Owns(ExtPlayer player, int sqlId)
	{
		for (int i = 0; i < NeptuneEvo.Chars.Repository.GetMaxSlots(player, "fastSlots"); i++)
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", i);
			if (itemData.SqlId == sqlId && itemData.ItemId == ItemId.Parachute && itemData.Count > 0 && !itemData.Locked)
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData == null || sessionData.ItemsTrade?.IsSqlReserved(sqlId) != true)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item, bool automatic = false)
	{
		if (item.ItemId != ItemId.Parachute)
		{
			return false;
		}
		if (location != "fastSlots")
		{
			if (!automatic)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Поместите парашют в быстрый слот перед использованием.", 4000);
				}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 127).ConfigureAwait(continueOnCapturedContext: false);
			}
			return true;
		}
		if (item.SqlId <= 0 || index < 0 || index >= NeptuneEvo.Chars.Repository.GetMaxSlots(player, location))
		{
			return true;
		}
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (session == null || character == null)
		{
			return true;
		}
		int playerId = player.Value;
		int uuid = character.UUID;
		int generation = session.SessionGeneration;
		int epoch = session.DeathData.DeathEpoch;
		int sqlId = item.SqlId;
		if (!(await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!Valid() || PendingEquips.Contains(session))
			{
				if (!automatic)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, PendingEquips.Contains(session) ? "Дождитесь подготовки парашюта." : "Сейчас нельзя подготовить парашют. Проверьте предмет и состояние персонажа.", 4000);
				}
				Acknowledge();
				return false;
			}
			if (Flights.TryGetValue(playerId, out Flight value) && value.Session == session && value.Epoch == epoch && (value.Consumed || value.Consuming || Owns(player, value.SqlId)))
			{
				if (!automatic)
				{
					if (!value.Deployed && !value.Consumed)
					{
						NAPI.Player.GivePlayerWeapon(player, WeaponHash.Parachute, 1);
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, (value.State == 2) ? "Парашют уже раскрыт" : "Парашют подготовлен. Раскрытие — ЛКМ.", 3000);
				}
				Acknowledge();
				return false;
			}
			PendingEquips.Add(session);
			return true;
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 156).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return true;
		}
		try
		{
			string receipt = $"parachute_use:{uuid}:{sqlId}:{Guid.NewGuid():N}";
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(receipt, "parachute_use", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
			{
				if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)Valid, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 187).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:actor_changed");
				}
				return (!(await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{uuid}", location).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == sqlId && row.SlotId == index && row.ItemId == 694 && row.Count > 0)) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot") : (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
			}, null, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Valid())
				{
					if (!result.Ok)
					{
						if (!automatic)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось использовать парашют. Повторите попытку.", 4000);
						}
					}
					else
					{
						Stop(playerId);
						NAPI.Player.GivePlayerWeapon(player, WeaponHash.Parachute, 1);
						Flight flight = new Flight
						{
							Uuid = uuid,
							Generation = generation,
							SqlId = sqlId,
							Slot = index,
							Epoch = epoch,
							Dimension = player.Dimension,
							Session = session,
							Receipt = receipt,
							PeakZ = player.Position.Z,
							ProgressEligible = (player.GetFractionId() == 14 && session.WorkData.OnDuty && !session.AfkData.IsAfk)
						};
						Flights[playerId] = flight;
						player.SetSharedData("PARACHUTE_ITEM_USED", false);
						player.SetSharedData("PARACHUTE_ITEM_EQUIPPED", true);
						flight.Timer = Timers.Start(1000, () =>
						{
							Tick(playerId, flight);
						}, isnapitask: true, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 216);
						if (!automatic)
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Парашют подготовлен. Раскрытие — ЛКМ. После раскрытия он будет израсходован.", 4000);
						}
					}
				}
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 195).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				PendingEquips.Remove(session);
				Acknowledge();
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 223).ConfigureAwait(continueOnCapturedContext: false);
		}
		return true;
		void Acknowledge()
		{
			if (player.GetSessionData() == session && player.GetCharacterData() == character && session.SessionGeneration == generation && index < NeptuneEvo.Chars.Repository.GetMaxSlots(player, location))
			{
				ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
			}
		}
		bool Valid()
		{
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetSessionData() != session || player2.GetCharacterData() != character || session.DeathData.DeathEpoch != epoch || !CanAct(player2))
			{
				return false;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, location, index);
			if (itemData.SqlId == sqlId && itemData.ItemId == ItemId.Parachute && itemData.Count > 0 && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = session.ItemsTrade;
				if (itemsTrade == null)
				{
					return true;
				}
				return !itemsTrade.IsSqlReserved(sqlId);
			}
			return false;
		}
	}

	public static bool UpdateState(ExtPlayer player, int state)
	{
		if (state < -1 || state > 3)
		{
			return false;
		}
		if (!Flights.TryGetValue(player.Value, out Flight value))
		{
			if (state == -1)
			{
				SyncFromFastSlots(player);
			}
			return false;
		}
		if (player.GetSessionData() != value.Session || player.Dimension != value.Dimension || value.Session.DeathData.DeathEpoch != value.Epoch || !CanAct(player) || (!value.Consumed && !value.Consuming && !Owns(player, value.SqlId)))
		{
			return false;
		}
		bool flag = value.State != state;
		bool flag2 = flag;
		if (flag2)
		{
			int state2 = value.State;
			bool flag3 = ((state2 == -1 || state2 == 3) ? true : false);
			flag2 = flag3;
		}
		if (flag2 && state >= 0 && state <= 2)
		{
			value.Receipt = $"parachute_flight:{value.Uuid}:{value.SqlId}:{Guid.NewGuid():N}";
			value.PeakZ = player.Position.Z;
			value.DescendingSamples = 0;
			value.Chunk = 0;
			value.ProgressEligible = player.GetFractionId() == 14 && value.Session.WorkData.OnDuty && !value.Session.AfkData.IsAfk;
		}
		value.State = state;
		value.ReportedAt = Environment.TickCount64;
		if (state == 2)
		{
			value.Deployed = true;
			player.SetSharedData("PARACHUTE_ITEM_USED", true);
			if (!value.Consumed && !value.Consuming)
			{
				ConsumeAsync(player, value);
			}
		}
		if (value.Deployed && (state == -1 || state == 3))
		{
			Tick(player.Value, value);
			value.Distance = 0.0;
			if (!value.Consuming)
			{
				Stop(player.Value);
				if (state == -1)
				{
					SyncFromFastSlots(player);
				}
			}
			return flag;
		}
		if (flag && state == -1)
		{
			NAPI.Player.GivePlayerWeapon(player, WeaponHash.Parachute, 1);
		}
		return flag;
	}

	private static async Task ConsumeAsync(ExtPlayer player, Flight flight)
	{
		flight.Consuming = true;
		int playerId = player.Value;
		for (int i = 0; i < NeptuneEvo.Chars.Repository.GetMaxSlots(player, "fastSlots"); i++)
		{
			if (NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", i).SqlId == flight.SqlId)
			{
				flight.Slot = i;
				break;
			}
		}
		try
		{
			_ = 2;
			try
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync("parachute_consume:" + flight.Receipt, "parachute_consume", flight.Uuid, InventoryWriteChannel.OrderedBagKeys($"char_{flight.Uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)Valid, "ConsumeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 300).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:actor_changed");
					}
					bool flag = !(await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{flight.Uuid}", "fastSlots").ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.AutoId == flight.SqlId && row.SlotId == flight.Slot && row.ItemId == 694 && row.Count > 0);
					if (!flag)
					{
						flag = !(await Trigger.RunOnMainThreadAsync((Func<bool>)Valid, "ConsumeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 305).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, $"char_{flight.Uuid}", "fastSlots", (short)flight.Slot, 1).ConfigureAwait(continueOnCapturedContext: false);
					return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_slot");
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!MedicalItemService.IsCommitted(result))
				{
					goto end_IL_00f0;
				}
				await Trigger.RunOnMainThreadAsync(() => flight.Consumed = true, "ConsumeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 312).ConfigureAwait(continueOnCapturedContext: false);
				await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				goto end_IL_00d9;
				end_IL_00f0:;
			}
			catch (Exception arg)
			{
				Log.Write($"ConsumeAsync Exception: {arg}");
				goto end_IL_00d9;
			}
			end_IL_00d9:;
		}
		finally
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				flight.Consuming = false;
				if (Trigger.TryResolvePlayer(playerId, flight.Generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == flight.Uuid && player2.GetSessionData() == flight.Session)
				{
					NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
					ClientEvents.client_inventory_UpdateSlot(player2, "fastSlots", flight.Slot, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player2, "fastSlots", flight.Slot)), false);
					bool flag = Flights.TryGetValue(playerId, out Flight value) && value == flight;
					if (flag)
					{
						int state = flight.State;
						bool flag2 = ((state == -1 || state == 3) ? true : false);
						flag = flag2;
					}
					if (flag)
					{
						Stop(playerId);
						if (flight.State == -1)
						{
							SyncFromFastSlots(player2);
						}
					}
				}
			}, "ConsumeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\ParachuteItemService.cs", 321).ConfigureAwait(continueOnCapturedContext: false);
		}
		bool Valid()
		{
			if (!Trigger.TryResolvePlayer(playerId, flight.Generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != flight.Uuid || !Flights.TryGetValue(playerId, out Flight value) || value != flight || player2.GetSessionData() != flight.Session || !CanAct(player2) || player2.Dimension != flight.Dimension || flight.Session.DeathData.DeathEpoch != flight.Epoch)
			{
				return false;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, "fastSlots", flight.Slot);
			if (itemData.SqlId == flight.SqlId && itemData.ItemId == ItemId.Parachute && itemData.Count > 0 && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = flight.Session.ItemsTrade;
				if (itemsTrade == null)
				{
					return true;
				}
				return !itemsTrade.IsSqlReserved(flight.SqlId);
			}
			return false;
		}
	}

	private static void Tick(int playerId, Flight flight)
	{
		long tickCount = Environment.TickCount64;
		if (!Trigger.TryResolvePlayer(playerId, flight.Generation, requireGeneration: true, out ExtPlayer player) || player.GetUUID() != flight.Uuid || player.GetSessionData() != flight.Session || !CanAct(player) || player.Dimension != flight.Dimension || flight.Session.DeathData.DeathEpoch != flight.Epoch || (!flight.Consumed && !flight.Consuming && !Owns(player, flight.SqlId)))
		{
			Stop(playerId);
			return;
		}
		Vector3 position = player.Position;
		if (float.IsFinite(position.Z))
		{
			flight.PeakZ = Math.Max(flight.PeakZ, position.Z);
		}
		double num = (double)(tickCount - flight.SampledAt) / 1000.0;
		double num2 = ((flight.Position == null) ? double.NaN : ((double)position.DistanceTo(flight.Position)));
		double num3 = ((flight.Position == null) ? double.NaN : ((double)(flight.Position.Z - position.Z)));
		bool flag = flight.State == 2 && tickCount - flight.ReportedAt <= 2000 && !player.IsInVehicle && !flight.Session.AfkData.IsAfk && flight.Session.TeleportLegitUntilMsk <= ServerTime.NowMsk && flight.Session.TeleportWatchSpawnGraceUntilMsk <= ServerTime.NowMsk && flight.Session.TeleportWatchGraceTicks <= 0 && num >= 0.5 && num <= 2.5 && double.IsFinite(num2) && num2 > 0.0 && num2 / num <= 35.0 && double.IsFinite(num3) && num3 / num >= 0.2 && num3 / num <= 15.0;
		flight.DescendingSamples = (flag ? (flight.DescendingSamples + 1) : 0);
		if (flag && flight.PeakZ - position.Z >= 5f && flight.DescendingSamples >= 2 && flight.ProgressEligible && flight.Session.WorkData.OnDuty && player.GetFractionId() == 14)
		{
			flight.Distance += num2;
		}
		if (flight.Distance >= 10.0 || (flight.State != 2 && flight.Distance >= 1.0))
		{
			int num4 = (int)Math.Floor(flight.Distance);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "parachute_distance", num4, $"{flight.Receipt}:{++flight.Chunk}");
			flight.Distance -= num4;
		}
		flight.Position = ((flight.State == 2) ? position : null);
		flight.SampledAt = tickCount;
	}

	private static void Stop(int playerId)
	{
		if (Flights.Remove(playerId, out Flight value))
		{
			if (value.Timer != null)
			{
				Timers.Stop(value.Timer);
			}
			if (Trigger.TryResolvePlayer(playerId, value.Generation, requireGeneration: true, out ExtPlayer player) && player.GetSessionData() == value.Session)
			{
				ClearEquipped(player);
			}
		}
	}

	private static void ClearEquipped(ExtPlayer player)
	{
		player.SetSharedData("PARACHUTE_STATE", -1);
		player.SetSharedData("PARACHUTE_ITEM_EQUIPPED", false);
		player.SetSharedData("PARACHUTE_ITEM_USED", false);
		NAPI.Player.RemovePlayerWeapon(player, WeaponHash.Parachute);
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public static void OnDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		Stop(player.Value);
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		Stop(player.Value);
	}
}
