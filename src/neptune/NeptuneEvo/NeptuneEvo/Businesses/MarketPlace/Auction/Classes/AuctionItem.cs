using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Premium;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Auction.Classes;

public class AuctionItem
{
	private static readonly nLog Log = new nLog("AuctionItem");

	private static readonly ConcurrentDictionary<int, byte> FinishingGuards = new ConcurrentDictionary<int, byte>();

	public int Id { get; set; }

	public LotType Type { get; set; }

	public string? Data { get; set; }

	public List<BetData> Bets { get; set; } = new List<BetData>();

	public long BetStep { get; set; }

	public long Cost { get; set; }

	public DateTime EndDate { get; set; }

	public List<int> Views { get; set; } = new List<int>();

	public List<int> Favourites { get; set; } = new List<int>();

	public bool IsSave { get; set; }

	public int Participants => Bets.Select((BetData x) => x.Author).Distinct().Count();

	public BetData? CurrentBet
	{
		get
		{
			if (Bets.Count != 0)
			{
				return Bets.Last();
			}
			return null;
		}
	}

	public static void ReleaseFinishGuard(int auctionId)
	{
		FinishingGuards.TryRemove(auctionId, out var _);
	}

	public void Save()
	{
		AuctionManager.MarkAuctionDirty(this);
	}

	public void TryFinish()
	{
		if (EndDate > DateTime.Now || !FinishingGuards.TryAdd(Id, 0))
		{
			return;
		}
		try
		{
			lock (Manager.GetAuctionLotLock(Id))
			{
				FinishCore(allowAsyncWarm: true);
			}
		}
		catch
		{
			FinishingGuards.TryRemove(Id, out var _);
			throw;
		}
	}

	internal void FinishCore(bool allowAsyncWarm)
	{
		byte value;
		if (!AuctionManager.AuctionItems.ContainsKey(Id))
		{
			FinishingGuards.TryRemove(Id, out value);
			return;
		}
		if (Manager.TryGetLotByTypeData(Type, Data, out MarketItem _))
		{
			FinishingGuards.TryRemove(Id, out value);
			AuctionSettlement.EnqueueCancelAuctionsForProperty(Type, Data, "market_conflict");
			return;
		}
		BetData currentBet = CurrentBet;
		if (currentBet == null)
		{
			FinishingGuards.TryRemove(Id, out value);
			return;
		}
		bool flag = Type == LotType.House || Type == LotType.Business || Type == LotType.Atm;
		bool warmProfile = !Manager.IsUserProfileCached(currentBet.Author);
		bool warmLimits = flag && !Repository.GetMaxSlotsSnapshot(currentBet.Author).IsKnown;
		if (warmProfile | warmLimits)
		{
			if (!allowAsyncWarm)
			{
				FinishingGuards.TryRemove(Id, out value);
				return;
			}
			int auctionId = Id;
			int author = currentBet.Author;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					if (warmLimits)
					{
						await Repository.GetMaxSlotsSnapshotAsync(author).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (warmProfile)
					{
						await Manager.GetOrCreateUserProfileAsync(author).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						lock (Manager.GetAuctionLotLock(auctionId))
						{
							byte value4;
							if (!AuctionManager.AuctionItems.TryGetValue(auctionId, out AuctionItem value3) || value3 == null)
							{
								FinishingGuards.TryRemove(auctionId, out value4);
							}
							else if (value3.CurrentBet == null || value3.CurrentBet.Author != author)
							{
								FinishingGuards.TryRemove(auctionId, out value4);
							}
							else
							{
								value3.FinishCore(allowAsyncWarm: false);
							}
						}
					}, "FinishCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\Classes\\AuctionItem.cs", 121).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					FinishingGuards.TryRemove(auctionId, out var _);
					Console.WriteLine($"[Auction] TryFinish warm #{auctionId}: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Auction\\Classes\\AuctionItem.cs", 113) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("AuctionItem admit rejected");
			}
		}
		else
		{
			AuctionSettlement.BeginFinish(Id);
		}
	}
}
