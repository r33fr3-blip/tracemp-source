using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Premium;

public static class PropertyOverflowService
{
	private static readonly nLog Log = new nLog("Premium.PropertyOverflow");

	private const int GraceHours = 72;

	public static void OnPremiumExpired(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				Repository.ClearMaxSlotsCache(characterData.UUID);
				if (IsOverPropertyLimit(player, out var houseCount, out var bizCount, out var maxHouse, out var maxBiz))
				{
					characterData.PremiumPropertyGraceUntil = ServerTime.NowMsk.AddHours(72.0);
					Repository.SavePremiumPropertyGrace(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumPropertyGraceWarning, 72, houseCount, maxHouse, bizCount, maxBiz), 10000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPremiumExpired Exception: {arg}");
		}
	}

	public static void OnPremiumRenewed(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				Repository.ClearMaxSlotsCache(characterData.UUID);
				if (!IsOverPropertyLimit(player, out var _, out var _, out var _, out var _))
				{
					characterData.PremiumPropertyGraceUntil = null;
					Repository.SavePremiumPropertyGrace(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPremiumRenewed Exception: {arg}");
		}
	}

	public static void CheckPlayerOnLogin(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				if (!IsOverPropertyLimit(player, out var _, out var _, out var _, out var _))
				{
					if (characterData.PremiumPropertyGraceUntil.HasValue)
					{
						characterData.PremiumPropertyGraceUntil = null;
						Repository.SavePremiumPropertyGrace(player);
					}
				}
				else if (!characterData.PremiumPropertyGraceUntil.HasValue)
				{
					characterData.PremiumPropertyGraceUntil = ServerTime.NowMsk.AddHours(72.0);
					Repository.SavePremiumPropertyGrace(player);
					IsOverPropertyLimit(player, out var houseCount2, out var bizCount2, out var maxHouse2, out var maxBiz2);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumPropertyGraceWarning, 72, houseCount2, maxHouse2, bizCount2, maxBiz2), 10000);
				}
				else if (characterData.PremiumPropertyGraceUntil.Value <= ServerTime.NowMsk)
				{
					using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
					{
						ProcessSeizure(player);
						return;
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckPlayerOnLogin Exception: {arg}");
		}
	}

	public static async Task ProcessOfflineGraceExpired()
	{
		_ = 2;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DateTime now = ServerTime.NowMsk;
			foreach (var row in await LinqToDBAsyncCompatibility.ToListAsync(from c in db.Characters
				where !c.IsDelete && c.PremiumPropertyGraceUntil != null && c.PremiumPropertyGraceUntil <= now
				select new { c.Uuid, c.PremiumTier, c.PremiumUntil }))
			{
				(int maxHouse, int maxBiz) slots = Repository.ComputeMaxSlots((byte)row.PremiumTier, row.PremiumUntil);
				Repository.WarmMaxSlotsCache(row.Uuid, slots);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					using (PlayerSyncLocks.AcquireCharacterLock(row.Uuid))
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(row.Uuid);
						if (playerByUUID != null && playerByUUID.IsCharacterData())
						{
							ProcessSeizure(playerByUUID);
						}
						else
						{
							ProcessSeizureOffline(row.Uuid, slots.maxHouse, slots.maxBiz);
						}
					}
				}, "ProcessOfflineGraceExpired", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\PropertyOverflowService.cs", 134);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessOfflineGraceExpired Exception: {arg}");
		}
	}

	private static void ProcessSeizure(ExtPlayer player)
	{
		int houseCount;
		int bizCount;
		int maxHouse;
		int maxBiz;
		while (IsOverPropertyLimit(player, out houseCount, out bizCount, out maxHouse, out maxBiz))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TrySeizeCheapestProperty(characterData.UUID, player))
			{
				break;
			}
		}
		CharacterData characterData2 = player.GetCharacterData();
		if (characterData2 != null && !IsOverPropertyLimit(player, out maxBiz, out maxHouse, out bizCount, out houseCount))
		{
			characterData2.PremiumPropertyGraceUntil = null;
			Repository.SavePremiumPropertyGrace(player);
		}
	}

	private static void ProcessSeizureOffline(int uuid, int maxHouse, int maxBiz)
	{
		while (IsOverPropertyLimitOffline(uuid, maxHouse, maxBiz) && TrySeizeCheapestProperty(uuid, null))
		{
		}
		if (IsOverPropertyLimitOffline(uuid, maxHouse, maxBiz))
		{
			return;
		}
		DurableWorkRegistry.Enqueue($"premium:clear-grace:{uuid}", async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				bool result;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					await db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Expression<Func<Characters, DateTime?>>)((Characters c) => c.PremiumPropertyGraceUntil), (DateTime?)null).UpdateAsync();
					result = true;
				}
				return result;
			}
			catch (Exception arg)
			{
				Log.Write($"ProcessSeizureOffline clear grace Exception: {arg}");
				return false;
			}
		});
	}

	private static bool TrySeizeCheapestProperty(int ownerUuid, ExtPlayer? notifyPlayer)
	{
		List<(string, int, long)> list = new List<(string, int, long)>();
		foreach (House ownedHouse in HouseManager.GetOwnedHouses(ownerUuid))
		{
			list.Add(("house", ownedHouse.ID, ownedHouse.Price));
		}
		foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(ownerUuid))
		{
			list.Add(("biz", ownedBusiness.ID, ownedBusiness.SellPrice));
		}
		if (list.Count == 0)
		{
			return false;
		}
		(string, int, long) tuple = list.OrderBy(((string kind, int id, long price) c) => c.price).ThenBy(((string kind, int id, long price) c) => c.id).First();
		OwnershipAssetKind kind = ((!(tuple.Item1 == "house")) ? OwnershipAssetKind.business : OwnershipAssetKind.house);
		int propertyId = tuple.Item2;
		bool shouldNotify = notifyPlayer != null;
		int notifyPlayerId = notifyPlayer?.Value ?? 65535;
		int notifyGeneration = (notifyPlayer?.GetSessionData()?.SessionGeneration).GetValueOrDefault();
		return DurableWorkRegistry.Enqueue($"premium:seize:{kind}:{propertyId}:{ownerUuid}", async (CancellationToken ct) =>
		{
			if (!(await AuctionManager.TryClearThenAuctionAsync(kind, propertyId, ownerUuid, "premium_seize", $"premium:seize:{kind}:{propertyId}:{ownerUuid}").ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyIntegrityDiagnostics.AlertOperational("premium_seize_failed", $"kind={kind} id={propertyId} uuid={ownerUuid}");
				return false;
			}
			if (shouldNotify)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(notifyPlayerId, notifyGeneration, out ExtPlayer player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PremiumPropertySeized), 8000);
					}
				}, "TrySeizeCheapestProperty", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Premium\\PropertyOverflowService.cs", 237).ConfigureAwait(continueOnCapturedContext: false);
			}
			return true;
		});
	}

	private static bool IsOverPropertyLimit(ExtPlayer player, out int houseCount, out int bizCount, out int maxHouse, out int maxBiz)
	{
		int ownerUuid = player.GetCharacterData()?.UUID ?? 0;
		houseCount = HouseManager.GetOwnedHouses(ownerUuid).Count;
		bizCount = BusinessManager.GetOwnedBusinessCount(player);
		maxHouse = Repository.GetMaxHouseSlots(player);
		maxBiz = Repository.GetMaxBusinessSlots(player);
		if (houseCount <= maxHouse)
		{
			return bizCount > maxBiz;
		}
		return true;
	}

	private static bool IsOverPropertyLimitOffline(int uuid, int maxHouse, int maxBiz)
	{
		int count = HouseManager.GetOwnedHouses(uuid).Count;
		int count2 = BusinessManager.GetOwnedBusinesses(uuid).Count;
		if (count <= maxHouse)
		{
			return count2 > maxBiz;
		}
		return true;
	}
}
