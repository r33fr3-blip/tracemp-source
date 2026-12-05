using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class AirHornItemService
{
	private const float Radius = 10f;

	private const int UseDurationMs = 3000;

	private const int EffectDurationMs = 10000;

	private const int CooldownSeconds = 30;

	public static bool IsAffected(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.AirHornStunnedUntilUtc > DateTime.UtcNow && player.GetCharacterData()?.UUID == sessionData.AirHornStunnedUuid && sessionData.DeathData.DeathEpoch == sessionData.AirHornStunnedDeathEpoch)
		{
			return sessionData.SessionGeneration == sessionData.AirHornStunnedGeneration;
		}
		return false;
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (item.ItemId != ItemId.AirHorn || (location != "inventory" && location != "fastSlots"))
		{
			return false;
		}
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (session == null || character == null)
		{
			return true;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int uuid = character.UUID;
		int deathEpoch = session.DeathData.DeathEpoch;
		int sqlId = item.SqlId;
		string data = item.Data;
		int revision = 0;
		int inventorySlots = 0;
		if (!(await Main.RunOnMainAsync(() =>
		{
			if (!Resolve(out var current))
			{
				return false;
			}
			if (!Validate(pending: false))
			{
				string msg = (IsCapture(current) ? "Горн запрещён на каптах" : ((!CanAttackHere(current)) ? "Здесь нельзя использовать горн" : ((character.Time.AirHornNextUseUtc > DateTime.UtcNow) ? $"Горн можно использовать через {(int)Math.Ceiling((character.Time.AirHornNextUseUtc - DateTime.UtcNow).TotalSeconds)} сек." : "Сейчас нельзя использовать горн")));
				Notify.Send(current, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
				Acknowledge();
				return false;
			}
			revision = ++session.ConsumableUseRevision;
			session.ConsumableUsePending = true;
			inventorySlots = NeptuneEvo.Chars.Repository.GetMaxSlots(current, "inventory");
			return true;
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\AirHornItemService.cs", 75).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return true;
		}
		string key = $"airhorn:use:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		if (!DurableWorkRegistry.Enqueue(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "airhorn_use", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					ItemLedger.SlotSnap row = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{uuid}", location).ConfigureAwait(continueOnCapturedContext: false)).Find((ItemLedger.SlotSnap value) => !value.RamOnly && value.SlotId == index && value.AutoId == sqlId && value.ItemId == 681 && value.Count > 0 && (value.Data ?? "") == (data ?? ""));
					if (row == null)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					int condition = (string.IsNullOrWhiteSpace(row.Data) ? 100 : (int.TryParse(row.Data, out var result2) ? result2 : 0));
					if (condition < 20 || condition > 100 || condition % 20 != 0)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_charges");
					}
					if (!(await Main.RunOnMainAsync(() => Validate(pending: true), "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\AirHornItemService.cs", 112).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled");
					}
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (row.Count > 1)
					{
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, $"char_{uuid}", location, (short)index, row.Count - 1).ConfigureAwait(continueOnCapturedContext: false);
						if (!ledgerResult.Ok)
						{
							return (Snaps: ledgerResult.Snaps, ResultJson: "fail:stale_slot");
						}
						ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, transaction, $"char_{uuid}", "inventory", ItemId.AirHorn, row.Count - 1, condition.ToString(), inventorySlots, stack: false, row.Price).ConfigureAwait(continueOnCapturedContext: false);
						if (!commitPlanResult.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
						}
						snaps.AddRange(commitPlanResult.Snaps);
					}
					if (condition > 20)
					{
						List<ItemLedger.MutationSnap> list = snaps;
						list.AddRange(await ItemLedger.UpdateDataInSlotAsync(connection, transaction, $"char_{uuid}", location, (short)index, (condition - 20).ToString()).ConfigureAwait(continueOnCapturedContext: false));
						return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
					}
					ItemLedger.LedgerResult ledgerResult2 = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, $"char_{uuid}", location, (short)index, 1).ConfigureAwait(continueOnCapturedContext: false);
					if (!ledgerResult2.Ok)
					{
						return (Snaps: ledgerResult2.Snaps, ResultJson: "fail:stale_slot");
					}
					snaps.AddRange(ledgerResult2.Snaps);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, JsonConvert.SerializeObject(new { sqlId, location, index }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "stale_slot" && result.Error != "cancelled" && result.Error != "invalid_charges" && result.Error != "no_free_slot")
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					string soundId;
					if (!finalized)
					{
						finalized = true;
						if (session.ConsumableUseRevision == revision)
						{
							if (Resolve(out var current))
							{
								soundId = null;
								bool flag = false;
								try
								{
									if (!result.Ok)
									{
										ExtPlayer player2 = current;
										string msg = ((result.Error == "invalid_charges") ? "Горн израсходован" : ((result.Error == "no_free_slot") ? "Освободите место в инвентаре для разделения горнов" : "Не удалось использовать горн"));
										Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
									}
									else if (session.DeathData.DeathEpoch == deathEpoch && CanAct(current) && !current.IsInVehicle && !IsCapture(current) && CanAttackHere(current))
									{
										ClientEvents.client_inventory_Close(current);
										WeaponRepository.RemoveHands(current, syncAttachments: true, notifyRp: false);
										Attachments.AddAttachment(current, Attachments.AttachmentsName.AirHorn);
										soundId = Controller.CreateSound(current, SoundType.Player, "https://cdn.trace-rp.com/cloud/sound/inventory/air_horn.ogg", 100, isLooped: false, 10, 3000);
										Trigger.PlayTimedUseAnimation(current, "majestic_animations_custom_4", "air_horn_attack", 49, 3000, Finish, null, skipPlayIfInVehicle: false, Finish);
										flag = true;
										ApplyEffect(current);
										GameLog.Items($"usedItem({sqlId})", $"char_{uuid}", 681, 1, data ?? "");
									}
									return;
								}
								finally
								{
									if (!flag)
									{
										Finish();
									}
									Acknowledge();
								}
							}
							session.ConsumableUsePending = false;
						}
					}
					void Finish()
					{
						if (soundId != null)
						{
							Controller.Destroy(soundId);
							soundId = null;
						}
						if (session.ConsumableUseRevision == revision)
						{
							session.ConsumableUsePending = false;
							if (Resolve(out var current2))
							{
								Attachments.RemoveAttachment(current2, Attachments.AttachmentsName.AirHorn);
							}
							else
							{
								session.Attachments.Remove(Attachments.AttachmentsName.AirHorn);
							}
						}
					}
				}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\AirHornItemService.cs", 142).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		}))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (session.ConsumableUseRevision == revision)
				{
					session.ConsumableUsePending = false;
				}
				if (Resolve(out var current))
				{
					Notify.Send(current, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось использовать горн", 3000);
				}
				Acknowledge();
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\AirHornItemService.cs", 196).ConfigureAwait(continueOnCapturedContext: false);
		}
		return true;
		void Acknowledge()
		{
			if (Resolve(out var current))
			{
				NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(current);
				if (index >= 0 && index < NeptuneEvo.Chars.Repository.GetMaxSlots(current, location))
				{
					ClientEvents.client_inventory_UpdateSlot(current, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(current, location, index)), false);
				}
			}
		}
		bool Resolve(out ExtPlayer current)
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out current) && current.GetUUID() == uuid && current.GetSessionData() == session)
			{
				return current.GetCharacterData() == character;
			}
			return false;
		}
		bool Validate(bool pending)
		{
			if (!Resolve(out var current) || session.DeathData.DeathEpoch != deathEpoch || index < 0 || index > 32767 || index >= NeptuneEvo.Chars.Repository.GetMaxSlots(current, location) || !CanAct(current) || current.IsInVehicle || session.AntiAnimDown || session.CuffedData.Cuffed || session.MedicalUsePending || session.ConsumableUsePending != pending || IsAffected(current) || (pending && session.ConsumableUseRevision != revision) || IsCapture(current) || !CanAttackHere(current) || character.Time.AirHornNextUseUtc > DateTime.UtcNow)
			{
				return false;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(current, location, index);
			if (itemData.ItemId == ItemId.AirHorn && itemData.SqlId == sqlId && sqlId > 0 && itemData.Count > 0 && itemData.Data == data && !itemData.Locked)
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

	private static void ApplyEffect(ExtPlayer current)
	{
		SessionData session = current.GetSessionData();
		CharacterData character = current.GetCharacterData();
		int playerId = current.Value;
		int generation = session.SessionGeneration;
		int uuid = character.UUID;
		int deathEpoch = session.DeathData.DeathEpoch;
		DateTime utcNow = DateTime.UtcNow;
		character.Time.AirHornNextUseUtc = utcNow.AddSeconds(30.0);
		Vector3 origin = current.Position;
		uint dimension = current.Dimension;
		DateTime until = utcNow.AddMilliseconds(10000.0);
		(int PlayerId, int Uuid, int Generation, int DeathEpoch)[] targets = (from target in Main.GetPlayersInRadiusOfPosition(origin, 10f, dimension)
			where target != current
			select (PlayerId: target.Value, Uuid: target.GetUUID(), Generation: target.GetSessionData()?.SessionGeneration ?? 0, DeathEpoch: target.GetSessionData()?.DeathData.DeathEpoch ?? (-1))).ToArray();
		ApplyBatch(0);
		void ApplyBatch(int offset)
		{
			if (!(DateTime.UtcNow >= until) && Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == uuid && player.GetSessionData() == session && player.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch && player.Dimension == dimension && CanAct(player) && !IsCapture(player) && CanAttackHere(player))
			{
				for (int i = offset; i < Math.Min(offset + 32, targets.Length); i++)
				{
					(int, int, int, int) tuple = targets[i];
					if (Trigger.TryResolvePlayer(tuple.Item1, tuple.Item3, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == tuple.Item2 && player2.GetSessionData()?.DeathData.DeathEpoch == tuple.Item4 && player2.Dimension == dimension && CanAct(player2) && !IsCapture(player2) && Finite(player2.Position) && !(player2.Position.DistanceTo(origin) > 10f) && (!player2.GetSessionData().IsSafeZone || !SafeZones.RevalidatePlayerSafeZone(player2)) && !NeptuneEvo.Fractions.SupplyCombat.Repository.TryGetDamageBlock(player, player2, out var _) && !NeptuneEvo.Events.HummerWars.Repository.BlocksAcrossBoundary(player, player2))
					{
						SessionData sessionData = player2.GetSessionData();
						DateTime dateTime = ((IsAffected(player2) && sessionData.AirHornStunnedUntilUtc > until) ? sessionData.AirHornStunnedUntilUtc : until);
						int num = (int)Math.Ceiling((dateTime - DateTime.UtcNow).TotalMilliseconds);
						if (num > 0)
						{
							sessionData.AirHornStunnedUuid = tuple.Item2;
							sessionData.AirHornStunnedDeathEpoch = tuple.Item4;
							sessionData.AirHornStunnedGeneration = tuple.Item3;
							sessionData.AirHornStunnedUntilUtc = dateTime;
							WeaponRepository.RemoveHands(player2, syncAttachments: true, notifyRp: false);
							Trigger.PlayTimedUseAnimation(player2, "majestic_animations_custom_4", "air_horn_defense", 1, Math.Min(3000, num), null, null, skipPlayIfInVehicle: true);
							ClientEvents.client_inventory_airHornEffect(player2, num, true);
						}
					}
				}
				if (offset + 32 < targets.Length)
				{
					Trigger.SetMainTask(() =>
					{
						ApplyBatch(offset + 32);
					}, "ApplyEffect", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\AirHornItemService.cs", 254);
				}
			}
		}
	}

	private static bool CanAct(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null && characterData.IsAlive && characterData.DemorganTime < 1 && player.Health > 0 && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.KillData.DamageDisabled)
		{
			return Finite(player.Position);
		}
		return false;
	}

	private static bool IsCapture(ExtPlayer player)
	{
		NeptuneEvo.World.War.Models.WarData war;
		if (!GangCaptureRules.TryGetGangCaptureContext(player, out var _))
		{
			return FamilyCaptureRules.TryGetFamilyWar(player, out war);
		}
		return true;
	}

	private static bool CanAttackHere(ExtPlayer player)
	{
		if (!UpdateData.IsCombatRestricted(player) && !WeaponRepository.IsInEventWeaponBanZone(player))
		{
			if (player.GetSessionData().IsSafeZone)
			{
				return !SafeZones.RevalidatePlayerSafeZone(player);
			}
			return true;
		}
		return false;
	}

	private static bool Finite(Vector3 position)
	{
		if (float.IsFinite(position.X) && float.IsFinite(position.Y))
		{
			return float.IsFinite(position.Z);
		}
		return false;
	}
}
