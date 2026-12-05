using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Crafting;

public class ThrowableItemService : Script
{
	private sealed class Release
	{
		public int SqlId;

		public int Uuid;

		public int PlayerId;

		public long Generation;

		public long StartedAt;

		public long ExpiresAt;

		public long DeathEpoch;

		public ItemId Item;

		public uint Dimension;

		public Vector3 Origin = new Vector3();

		public Vector3 Position = new Vector3();

		public SessionData Session;

		public bool Committed;

		public bool Detonated;

		public bool HasPosition;
	}

	private static readonly Dictionary<int, Release> Releases = new Dictionary<int, Release>();

	private static readonly HashSet<int> Pending = new HashSet<int>();

	public static bool IsThrowable(ItemId item)
	{
		if ((uint)(item - 665) <= 4u)
		{
			return true;
		}
		return false;
	}

	public static bool IsPending(int sqlId)
	{
		return Pending.Contains(sqlId);
	}

	private static int ExplosionType(ItemId item)
	{
		return item switch
		{
			ItemId.Grenade => 0, 
			ItemId.Molotov => 3, 
			ItemId.TearGas => 21, 
			_ => 20, 
		};
	}

	public static void SetEquipPermission(ExtPlayer player, int itemId, int sqlId, int ammo)
	{
		if (!Trigger.IsOnMainThread)
		{
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int uuid = player.GetUUID();
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					SetEquipPermission(player2, itemId, sqlId, ammo);
				}
			}, "SetEquipPermission", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 45);
		}
		else if (IsThrowable((ItemId)itemId) && sqlId > 0 && ammo > 0 && !IsPending(sqlId))
		{
			object arg = sqlId;
			object arg2 = itemId;
			ItemId itemId2 = (ItemId)itemId;
			player.SetSharedData("craft.throwable.equipped", $"{arg}|{arg2}|{(int)WeaponRepository.GetHash(itemId2.ToString())}");
		}
		else if (player.HasSharedData("craft.throwable.equipped"))
		{
			player.ResetSharedData("craft.throwable.equipped");
		}
	}

	private static void Publish(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		long now = Environment.TickCount64;
		object[][] value = (from r in Releases.Values
			where r.Uuid == uuid && r.Committed && r.ExpiresAt > now
			select new object[10]
			{
				r.SqlId,
				(int)r.Item,
				ExplosionType(r.Item),
				r.Origin.X,
				r.Origin.Y,
				r.Origin.Z,
				r.HasPosition ? r.Position.X : r.Origin.X,
				r.HasPosition ? r.Position.Y : r.Origin.Y,
				r.HasPosition ? r.Position.Z : r.Origin.Z,
				r.Detonated
			}).ToArray();
		player.SetSharedData("craft.throwable.releases", EventJson.Of(value));
	}

	public static void Consume(ExtPlayer player, InventoryItemData item, int slot)
	{
		if (!Trigger.IsOnMainThread)
		{
			return;
		}
		int uuid = player.GetUUID();
		SessionData sessionData = player.GetSessionData();
		if (!IsThrowable(item.ItemId) || item.SqlId <= 0 || uuid <= 0 || sessionData == null || sessionData.DeathData.InDeath || sessionData.CuffedData.Cuffed || item.Locked)
		{
			return;
		}
		ItemsTrade? itemsTrade = sessionData.ItemsTrade;
		if ((itemsTrade != null && itemsTrade.IsSqlReserved(item.SqlId)) || sessionData.ActiveWeap?.Item?.SqlId != item.SqlId || UpdateData.IsCombatRestricted(player) || AirHornItemService.IsAffected(player) || WeaponRepository.IsInEventWeaponBanZone(player) || (sessionData.IsSafeZone && SafeZones.RevalidatePlayerSafeZone(player)) || Pending.Count >= 2048 || Releases.Count >= 128 || Enumerable.Count(Releases.Values, (Release r) => r.Uuid == uuid) >= 8 || !Pending.Add(item.SqlId))
		{
			return;
		}
		Release release = new Release
		{
			SqlId = item.SqlId,
			Uuid = uuid,
			PlayerId = player.Value,
			Generation = sessionData.SessionGeneration,
			Item = item.ItemId,
			Dimension = player.Dimension,
			Origin = player.Position,
			StartedAt = Environment.TickCount64,
			Session = sessionData,
			DeathEpoch = sessionData.DeathData.DeathEpoch,
			ExpiresAt = Environment.TickCount64 + 15000
		};
		Releases[release.SqlId] = release;
		string expectedData = item.Data;
		ulong expectedVersion = item.LedgerRowVersion;
		string receipt = $"throwable:{uuid}:{release.SqlId}";
		WeaponRepository.RemoveHands(player);
		EconomyGrants.ScheduleCharacterCredit(receipt, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(receipt, "throwable_consume", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, SqlExecutionScope.CurrentToken, "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					if (!(await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, $"char_{uuid}", "fastSlots", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => row.AutoId == release.SqlId && row.SlotId == slot && row.ItemId == (short)release.Item && row.Count == 1 && row.Data == expectedData && (expectedVersion == 0L || row.RowVersion == expectedVersion)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, $"char_{uuid}", "fastSlots", (short)slot, 1).ConfigureAwait(continueOnCapturedContext: false);
					return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : "fail:stale_slot");
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "stale_slot")
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Pending.Remove(release.SqlId);
					if (!result.Ok)
					{
						Releases.Remove(release.SqlId);
					}
					else
					{
						release.Committed = true;
						if (release.HasPosition)
						{
							DetonateRelease(release);
						}
						Timers.StartOnce(35000, () =>
						{
							Releases.Remove(release.SqlId);
							if (Trigger.TryResolvePlayer(release.PlayerId, release.Generation, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == uuid)
							{
								Publish(player3);
							}
						}, isnapitask: true, "Consume", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 113);
					}
					if (Trigger.TryResolvePlayer(release.PlayerId, release.Generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						Publish(player2);
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
					}
				}, "Consume", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 105).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	[CustomEvent("server.fractions.throwableDetonate")]
	public void Detonate(ExtPlayer player, int sqlId, int type, float x, float y, float z)
	{
		if (!InboundArgs.server_fractions_throwableDetonateArgs.TryParse(new object[5] { sqlId, type, x, y, z }, out var args, out var _))
		{
			return;
		}
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int uuid = player.GetUUID();
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && Releases.TryGetValue(args.A0, out Release value) && value.Uuid == uuid && value.Generation == generation && !value.HasPosition && value.ExpiresAt >= Environment.TickCount64 && player2.Dimension == value.Dimension && ExplosionType(value.Item) == args.A1 && float.IsFinite(args.A2) && float.IsFinite(args.A3) && float.IsFinite(args.A4))
			{
				Vector3 vector = new Vector3(args.A2, args.A3, args.A4);
				long num = Environment.TickCount64 - value.StartedAt;
				if (num >= 100 && !((double)vector.DistanceTo(value.Origin) > Math.Min(90.0, 5.0 + (double)num * 0.04)) && !(Math.Abs(vector.X) > 16000f) && !(Math.Abs(vector.Y) > 16000f) && !(vector.Z < -2000f) && !(vector.Z > 3000f))
				{
					value.Position = vector;
					value.HasPosition = true;
					if (value.Committed)
					{
						DetonateRelease(value);
					}
					Publish(player2);
				}
			}
		}, "Detonate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 136);
	}

	private static bool CanAffect(ExtPlayer target, Release r, ExtPlayer owner)
	{
		SessionData sessionData = target.GetSessionData();
		if (sessionData != null && target.Dimension == r.Dimension && target.Health > 0 && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.KillData.DamageDisabled && (!sessionData.IsSafeZone || !SafeZones.RevalidatePlayerSafeZone(target)) && !NeptuneEvo.Fractions.SupplyCombat.Repository.TryGetDamageBlock(owner, target, out var _))
		{
			return !NeptuneEvo.Events.HummerWars.Repository.BlocksAcrossBoundary(owner, target);
		}
		return false;
	}

	private static void ApplyArea(Release r, float radius, int damage)
	{
		(int PlayerId, int Uuid, int Generation)[] targets = (from target in Main.GetPlayersInRadiusOfPosition(r.Position, radius, r.Dimension)
			select (PlayerId: target.Value, Uuid: target.GetUUID(), Generation: target.GetSessionData()?.SessionGeneration ?? 0)).ToArray();
		ApplyBatch(0);
		void ApplyBatch(int offset)
		{
			if (Trigger.TryResolvePlayer(r.PlayerId, r.Generation, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == r.Uuid && player.GetSessionData() == r.Session && r.Session.DeathData.DeathEpoch == r.DeathEpoch && !r.Session.DeathData.InDeath && !r.Session.DeathData.IsDying && !UpdateData.IsCombatRestricted(player) && !WeaponRepository.IsInEventWeaponBanZone(player) && (!r.Session.IsSafeZone || !SafeZones.RevalidatePlayerSafeZone(player)))
			{
				for (int i = offset; i < Math.Min(offset + 32, targets.Length); i++)
				{
					(int, int, int) tuple = targets[i];
					if (Trigger.TryResolvePlayer(tuple.Item1, tuple.Item3, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == tuple.Item2 && !(player2.Position.DistanceTo(r.Position) > radius) && CanAffect(player2, r, player))
					{
						if (r.Item == ItemId.Flashbang)
						{
							ClientEvents.client_fractions_flashEffect(player2, Math.Max(300, (int)(5000f * (1f - player2.Position.DistanceTo(r.Position) / radius))));
						}
						else
						{
							CustomDamage.PlayerDamage(player2, player, (uint)WeaponRepository.GetHash(r.Item.ToString()), damage);
						}
					}
				}
				if (offset + 32 < targets.Length)
				{
					Trigger.SetMainTask(() =>
					{
						ApplyBatch(offset + 32);
					}, "ApplyArea", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 182);
				}
			}
		}
	}

	private static void DetonateRelease(Release r)
	{
		if (r.Detonated || !r.Committed || !r.HasPosition || r.ExpiresAt < Environment.TickCount64)
		{
			return;
		}
		r.Detonated = true;
		r.ExpiresAt = Environment.TickCount64 + 20000;
		switch (r.Item)
		{
		case ItemId.Grenade:
			ApplyArea(r, 8f, 100);
			break;
		case ItemId.Flashbang:
			ApplyArea(r, 15f, 0);
			break;
		case ItemId.TearGas:
		case ItemId.Molotov:
		{
			for (int i = 1; i <= 10; i++)
			{
				Timers.StartOnce(i * 2000, () =>
				{
					ApplyArea(r, (r.Item == ItemId.Molotov) ? 4 : 6, (r.Item == ItemId.Molotov) ? 10 : 5);
				}, isnapitask: true, "DetonateRelease", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\ThrowableItemService.cs", 199);
			}
			break;
		}
		case ItemId.SmokeGrenade:
			break;
		}
	}
}
