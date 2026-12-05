using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.Containers.Settlement;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class CharacterWipeExecutor
{
	private static readonly nLog Log = new nLog("Core.CharacterWipeExecutor");

	private static int _registered;

	public static void Register()
	{
		if (Interlocked.Exchange(ref _registered, 1) == 0)
		{
			CharacterWipeJobs.ExecutePhasesAsync = ExecuteAsync;
		}
	}

	private static async Task ExecuteAsync(CharacterWipeJobs.WipeJob job, CancellationToken ct)
	{
		string text = job.Phase ?? "snapshot";
		CharacterWipeJobs.WipePayload payload = (string.IsNullOrEmpty(job.PayloadJson) ? null : JsonConvert.DeserializeObject<CharacterWipeJobs.WipePayload>(job.PayloadJson));
		if (text == "finalize")
		{
			return;
		}
		if (text == "snapshot" || payload == null)
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			payload = await SnapshotAsync(job).ConfigureAwait(continueOnCapturedContext: false);
			string json = JsonConvert.SerializeObject(payload);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "purchase_drain", json).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at snapshot");
			}
			text = "purchase_drain";
			job.PayloadJson = json;
		}
		if (text == "purchase_drain")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await MarketplacePurchaseFlow.DrainForWipeAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
			payload = await MergeSnapshotAsync(job, payload).ConfigureAwait(continueOnCapturedContext: false);
			string json = JsonConvert.SerializeObject(payload);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "auction_prepare", json).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at purchase_drain");
			}
			text = "auction_prepare";
			job.PayloadJson = json;
		}
		if (text == "auction_prepare")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			payload = await MergeSnapshotAsync(job, payload).ConfigureAwait(continueOnCapturedContext: false);
			string json = JsonConvert.SerializeObject(payload);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.UpdatePayloadAsync(job.Id, json).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at auction_prepare merge");
			}
			job.PayloadJson = json;
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await AuctionSettlement.PrepareWipeAuctionsAsync(job.Id, job.TargetUuid, payload).ConfigureAwait(continueOnCapturedContext: false);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "bet_escrow_drain").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at auction_prepare");
			}
			text = "bet_escrow_drain";
		}
		if (text == "bet_escrow_drain")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await BetEscrowGameCancel.CancelHeldGamesForWipeAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
			await BetEscrow.DrainForWipeAsync(job.TargetUuid, payload.PersonalBankId, payload.PropertyBankIds).ConfigureAwait(continueOnCapturedContext: false);
			if (await BetEscrow.HasInFlightForUuidAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
			{
				throw new InvalidOperationException($"wipe job={job.Id} escrow still in-flight before money barrier");
			}
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "container_drain").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at bet_escrow_drain");
			}
			text = "container_drain";
		}
		if (text == "container_drain")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await ContainerAuctionStore.DrainForWipeAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
			if (await ContainerAuctionStore.HasInFlightForUuidAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false))
			{
				throw new InvalidOperationException($"wipe job={job.Id} container bets still in-flight before money barrier");
			}
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "money_barrier").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at container_drain");
			}
			text = "money_barrier";
		}
		if (text == "money_barrier")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await EconomyWipeBarrier.WipeCharacterMoneyAsync(job.TargetUuid, payload.PersonalBankId, payload.PropertyBankIds, payload.CashAfter, "aclear:" + job.Reason).ConfigureAwait(continueOnCapturedContext: false);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "marketplace").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at money_barrier");
			}
			text = "marketplace";
		}
		if (text == "marketplace")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				NeptuneEvo.Businesses.MarketPlace.Commands.DeleteAllPlayerLotsCore(job.TargetUuid);
				NeptuneEvo.Businesses.MarketPlace.Commands.ClearPlayerFavourites(job.TargetUuid);
			}, "ExecuteAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\CharacterWipeExecutor.cs", 137).ConfigureAwait(continueOnCapturedContext: false);
			await Commands.WipeMarketStorageForCharacterAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
			await Manager.PurgeProfileCompletelyAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "properties").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at marketplace");
			}
			text = "properties";
		}
		if (text == "properties")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await Commands.WipePropertiesVehiclesPetsFractionAsync(job.Id, job.TargetUuid, payload).ConfigureAwait(continueOnCapturedContext: false);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "inventories").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at properties");
			}
			text = "inventories";
		}
		if (text == "inventories")
		{
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			await Commands.WipeInventoriesAccountsAndCharacterRowAsync(job).ConfigureAwait(continueOnCapturedContext: false);
			await CharacterWipeJobs.EnsureOwnsOrThrowAsync(job.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await CharacterWipeJobs.AdvancePhaseAsync(job.Id, "finalize").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"wipe job={job.Id} lost lease at inventories");
			}
		}
	}

	private static async Task<CharacterWipeJobs.WipePayload> MergeSnapshotAsync(CharacterWipeJobs.WipeJob job, CharacterWipeJobs.WipePayload existing)
	{
		return MergePayload(existing, await SnapshotAsync(job).ConfigureAwait(continueOnCapturedContext: false));
	}

	private static CharacterWipeJobs.WipePayload MergePayload(CharacterWipeJobs.WipePayload existing, CharacterWipeJobs.WipePayload fresh)
	{
		return new CharacterWipeJobs.WipePayload
		{
			PersonalBankId = ((fresh.PersonalBankId > 0) ? fresh.PersonalBankId : existing.PersonalBankId),
			PropertyBankIds = UnionSorted(existing.PropertyBankIds, fresh.PropertyBankIds),
			HouseIds = UnionSorted(existing.HouseIds, fresh.HouseIds),
			BusinessIds = UnionSorted(existing.BusinessIds, fresh.BusinessIds),
			AtmIds = UnionSorted(existing.AtmIds, fresh.AtmIds),
			VehicleIds = UnionSorted(existing.VehicleIds, fresh.VehicleIds),
			OwnBidAuctionIds = UnionSorted(existing.OwnBidAuctionIds, fresh.OwnBidAuctionIds),
			AssetAuctionIds = UnionSorted(existing.AssetAuctionIds, fresh.AssetAuctionIds),
			Sim = fresh.Sim,
			WeddingPartnerUuid = fresh.WeddingPartnerUuid,
			CashAfter = fresh.CashAfter
		};
	}

	private static List<int> UnionSorted(IEnumerable<int>? a, IEnumerable<int>? b)
	{
		return (from x in (from x in (a ?? Enumerable.Empty<int>()).Concat(b ?? Enumerable.Empty<int>())
				where x > 0
				select x).Distinct()
			orderby x
			select x).ToList();
	}

	private static async Task<CharacterWipeJobs.WipePayload> SnapshotAsync(CharacterWipeJobs.WipeJob job)
	{
		using MySqlCommand cmd = new MySqlCommand
		{
			CommandText = "SELECT `adminlvl`,`sim`,`WeddingUUID`,`bank` FROM `characters` WHERE uuid=@val0"
		};
		cmd.Parameters.AddWithValue("@val0", job.TargetUuid);
		using DataTable result = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (result == null || result.Rows.Count == 0)
		{
			throw new InvalidOperationException("character row missing");
		}
		DataRow dataRow = result.Rows[0];
		int result2 = 0;
		if (dataRow["adminlvl"] != DBNull.Value)
		{
			int.TryParse(dataRow["adminlvl"]?.ToString(), out result2);
		}
		if (result2 >= job.AdminLvl)
		{
			throw new InvalidOperationException("target_admin_level");
		}
		int sim = -1;
		if (dataRow["sim"] != DBNull.Value)
		{
			int.TryParse(dataRow["sim"]?.ToString(), out sim);
		}
		int weddingPartnerUuid = 0;
		if (dataRow["WeddingUUID"] != DBNull.Value)
		{
			int.TryParse(dataRow["WeddingUUID"]?.ToString(), out weddingPartnerUuid);
		}
		int personalBankId = 0;
		if (dataRow["bank"] != DBNull.Value)
		{
			int.TryParse(dataRow["bank"]?.ToString(), out personalBankId);
		}
		if (personalBankId <= 0)
		{
			throw new InvalidOperationException($"wipe snapshot: personal bank missing uuid={job.TargetUuid}");
		}
		List<int> propertyBankIds = new List<int>();
		HashSet<int> houseIds = new HashSet<int>();
		HashSet<int> businessIds = new HashSet<int>();
		HashSet<int> atmIds = new HashSet<int>();
		HashSet<int> vehicleIds = new HashSet<int>();
		HashSet<int> ownBidAuctionIds = new HashSet<int>();
		HashSet<int> assetAuctionIds = new HashSet<int>();
		List<StorageItem> storageItems = await Manager.TryPeekProfileStorageAsync(job.TargetUuid).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(job.TargetUuid))
			{
				businessIds.Add(ownedBusiness.ID);
				if (ownedBusiness.BankID > 0)
				{
					propertyBankIds.Add(ownedBusiness.BankID);
				}
			}
			foreach (AtmData item in Repository.GetOwned(job.TargetUuid))
			{
				atmIds.Add((int)item.Id);
				if (item.BankId > 0)
				{
					propertyBankIds.Add(item.BankId);
				}
			}
			foreach (House ownedHouse in HouseManager.GetOwnedHouses(job.TargetUuid))
			{
				houseIds.Add(ownedHouse.ID);
				if (ownedHouse.BankID > 0)
				{
					propertyBankIds.Add(ownedHouse.BankID);
				}
			}
			foreach (string item2 in VehicleManager.GetVehiclesCarAndAirNumberToPlayer(job.TargetUuid))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item2);
				if (vehicleToNumber != null && vehicleToNumber.SqlId > 0)
				{
					vehicleIds.Add(vehicleToNumber.SqlId);
				}
			}
			foreach (StorageItem item3 in storageItems)
			{
				if (item3 != null && int.TryParse(item3.Data, out var result3) && result3 > 0)
				{
					if (item3.Type == LotType.House)
					{
						houseIds.Add(result3);
					}
					else if (item3.Type == LotType.Business)
					{
						businessIds.Add(result3);
					}
					else if (item3.Type == LotType.Atm)
					{
						atmIds.Add(result3);
					}
					else if (item3.Type == LotType.Vehicle)
					{
						vehicleIds.Add(result3);
					}
				}
			}
			foreach (int id in houseIds)
			{
				House house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == id);
				if (house != null && house.BankID > 0)
				{
					propertyBankIds.Add(house.BankID);
				}
			}
			foreach (int item4 in businessIds)
			{
				if (BusinessManager.BizList.TryGetValue(item4, out Business value) && value != null && value.BankID > 0)
				{
					propertyBankIds.Add(value.BankID);
				}
			}
			foreach (int item5 in atmIds)
			{
				AtmData byId = Repository.GetById((uint)item5);
				if (byId != null && byId.BankId > 0)
				{
					propertyBankIds.Add(byId.BankId);
				}
			}
			foreach (AuctionItem value2 in AuctionManager.AuctionItems.Values)
			{
				if (value2?.CurrentBet?.Author == job.TargetUuid)
				{
					ownBidAuctionIds.Add(value2.Id);
				}
				if (value2 != null && int.TryParse(value2.Data, out var result4) && ((value2.Type == LotType.House && houseIds.Contains(result4)) || (value2.Type == LotType.Business && businessIds.Contains(result4)) || (value2.Type == LotType.Atm && atmIds.Contains(result4)) || (value2.Type == LotType.Vehicle && vehicleIds.Contains(result4))))
				{
					assetAuctionIds.Add(value2.Id);
				}
			}
		}, "SnapshotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\CharacterWipeExecutor.cs", 246).ConfigureAwait(continueOnCapturedContext: false);
		return new CharacterWipeJobs.WipePayload
		{
			PersonalBankId = personalBankId,
			PropertyBankIds = propertyBankIds.Distinct().ToList(),
			HouseIds = houseIds.ToList(),
			BusinessIds = businessIds.ToList(),
			AtmIds = atmIds.ToList(),
			VehicleIds = vehicleIds.ToList(),
			OwnBidAuctionIds = ownBidAuctionIds.ToList(),
			AssetAuctionIds = assetAuctionIds.ToList(),
			Sim = sim,
			WeddingPartnerUuid = weddingPartnerUuid,
			CashAfter = Main.MoneySettings.CreateCharMoney
		};
	}
}
