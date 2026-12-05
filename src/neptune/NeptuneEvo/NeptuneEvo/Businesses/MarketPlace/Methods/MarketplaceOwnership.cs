using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public static class MarketplaceOwnership
{
	public static bool TryResolveKind(LotType lotType, out OwnershipAssetKind kind)
	{
		switch (lotType)
		{
		case LotType.House:
			kind = OwnershipAssetKind.house;
			return true;
		case LotType.Business:
			kind = OwnershipAssetKind.business;
			return true;
		case LotType.Atm:
			kind = OwnershipAssetKind.atm;
			return true;
		case LotType.Vehicle:
			kind = OwnershipAssetKind.vehicle;
			return true;
		default:
			kind = OwnershipAssetKind.house;
			return false;
		}
	}

	public static bool TryToLotType(OwnershipAssetKind kind, out LotType lotType)
	{
		switch (kind)
		{
		case OwnershipAssetKind.house:
			lotType = LotType.House;
			return true;
		case OwnershipAssetKind.business:
			lotType = LotType.Business;
			return true;
		case OwnershipAssetKind.atm:
			lotType = LotType.Atm;
			return true;
		case OwnershipAssetKind.vehicle:
			lotType = LotType.Vehicle;
			return true;
		default:
			lotType = LotType.None;
			return false;
		}
	}

	public static bool TryReadLive(OwnershipAssetKind kind, int propertyId, out int ownerUuid)
	{
		ownerUuid = 0;
		switch (kind)
		{
		case OwnershipAssetKind.house:
		{
			House house = HouseManager.Houses.Find((House h) => h.ID == propertyId);
			if (house == null)
			{
				return false;
			}
			ownerUuid = house.OwnerUuid;
			return true;
		}
		case OwnershipAssetKind.business:
		{
			if (!BusinessManager.BizList.TryGetValue(propertyId, out Business value) || value == null)
			{
				return false;
			}
			ownerUuid = value.OwnerUuid;
			return true;
		}
		case OwnershipAssetKind.atm:
		{
			AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)propertyId);
			if (byId == null)
			{
				return false;
			}
			ownerUuid = byId.OwnerUuid;
			return true;
		}
		case OwnershipAssetKind.vehicle:
			if (!VehicleManager.TryGetVehicleOwnerUuidBySqlId(propertyId, out ownerUuid))
			{
				return false;
			}
			return true;
		default:
			return false;
		}
	}

	public static async Task<(bool Ok, int OwnerUuid)> TryReadDbAsync(OwnershipAssetKind kind, int propertyId)
	{
		if (propertyId <= 0)
		{
			return (Ok: false, OwnerUuid: 0);
		}
		string text;
		string text2;
		try
		{
			text = PropertyOwnershipStore.TableName(kind);
			text2 = PropertyOwnershipStore.IdColumn(kind);
		}
		catch (ArgumentOutOfRangeException)
		{
			return (Ok: false, OwnerUuid: 0);
		}
		using MySqlCommand cmd = new MySqlCommand("SELECT `owner_uuid` FROM `" + text + "` WHERE `" + text2 + "`=@id LIMIT 1");
		cmd.Parameters.AddWithValue("@id", propertyId);
		using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return (Ok: false, OwnerUuid: 0);
		}
		int item = Convert.ToInt32(dataTable.Rows[0]["owner_uuid"]);
		return (Ok: true, OwnerUuid: item);
	}

	public static bool AcceptOwnershipProjection(OwnershipAssetKind kind, int propertyId, int fromOwner, int toOwner, int liveOwner)
	{
		if (liveOwner == toOwner)
		{
			return true;
		}
		if (liveOwner == fromOwner)
		{
			return true;
		}
		EconomyIntegrityDiagnostics.AlertOperational("ownership_projection_owner_conflict", $"kind={kind} property={propertyId} from={fromOwner} to={toOwner} liveOwner={liveOwner}");
		return false;
	}

	private static bool TryAcceptOwnershipProjection(OwnershipAssetKind kind, int propertyId, int fromOwner, int toOwner)
	{
		if (!TryReadLive(kind, propertyId, out var ownerUuid))
		{
			return false;
		}
		return AcceptOwnershipProjection(kind, propertyId, fromOwner, toOwner, ownerUuid);
	}

	public static Task<bool> TryListAsync(OwnershipAssetKind kind, int propertyId, int ownerUuid, int generation, int bankId = 0, long commission = 0L)
	{
		string operationKey = $"market:list:{kind}:{propertyId}:{ownerUuid}:g{generation}";
		PropertyEconomyDebitSpec? buyerDebit = ((commission > 0 && bankId > 0) ? new PropertyEconomyDebitSpec?(new PropertyEconomyDebitSpec($"market:list:fee:{kind}:{propertyId}:{ownerUuid}:g{generation}", "bank", bankId, commission)) : ((PropertyEconomyDebitSpec?)null));
		return PropertyOwnershipStore.TryCommitAsync(operationKey, kind, propertyId, ownerUuid, 0, "market_list", null, null, buyerDebit);
	}

	public static async Task<(bool Ok, bool BlockedByMarket)> TryClaimAsync(OwnershipAssetKind kind, int propertyId, int buyerUuid, string? deliveryKey = null)
	{
		if (propertyId <= 0 || buyerUuid <= 0)
		{
			return (Ok: false, BlockedByMarket: false);
		}
		if (!TryToLotType(kind, out var lotType))
		{
			return (Ok: false, BlockedByMarket: false);
		}
		string opKey = (string.IsNullOrEmpty(deliveryKey) ? $"market:claim:{kind}:{propertyId}:{buyerUuid}" : $"market:claim:{kind}:{propertyId}:{buyerUuid}:{deliveryKey}");
		var (ok, blocked) = await EconomyWriteCoordinator.RunAsync(new List<string> { PropertyOwnershipStore.AssetGate(kind, propertyId) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			(bool, bool) result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				(bool, bool) tuple2;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						bool flag = await MarketplaceListingStore.HasActiveLotForPropertyInTxAsync(connection, tx, lotType, propertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
						if (!flag)
						{
							flag = await MarketplaceListingStore.HasActiveAuctionForPropertyInTxAsync(connection, tx, lotType, propertyId.ToString()).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (flag)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple2 = (false, true);
						}
						else if (!(await PropertyOwnershipStore.TryApplyInTxAsync(connection, tx, opKey, kind, propertyId, 0, buyerUuid, "market_claim").ConfigureAwait(continueOnCapturedContext: false)))
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple2 = (false, false);
						}
						else
						{
							await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							tuple2 = (true, false);
						}
					}
					catch
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				result = tuple2;
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (ok)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return (Ok: ok, BlockedByMarket: blocked);
	}

	public static Task<bool> TryClearAsync(string operationKey, string operationType, OwnershipAssetKind kind, int propertyId, int fromOwner, PropertyEconomyCreditSpec? sellerCredit = null)
	{
		return PropertyOwnershipStore.TryCommitAsync(operationKey, kind, propertyId, fromOwner, 0, operationType, null, sellerCredit);
	}

	public static void ProjectClear(OwnershipAssetKind kind, int propertyId, int fromOwner)
	{
		if (!TryAcceptOwnershipProjection(kind, propertyId, fromOwner, 0))
		{
			return;
		}
		switch (kind)
		{
		case OwnershipAssetKind.house:
		{
			House house = HouseManager.Houses.Find((House h) => h.ID == propertyId);
			if (house != null)
			{
				if (house.IsOwned)
				{
					house.ClearOwner(isClearUpgraded: true, isSave: false);
				}
				Manager.OnHouseOwnerChanged(house);
			}
			break;
		}
		case OwnershipAssetKind.business:
		{
			if (BusinessManager.BizList.TryGetValue(propertyId, out Business value) && value != null)
			{
				if (value.IsOwner())
				{
					value.ClearOwner();
				}
				Manager.OnBusinessOwnerChanged(value);
			}
			break;
		}
		case OwnershipAssetKind.atm:
		{
			AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)propertyId);
			if (byId != null)
			{
				if (byId.IsOwner())
				{
					byId.ClearOwner();
				}
				Manager.OnAtmOwnerChanged(byId);
			}
			break;
		}
		case OwnershipAssetKind.vehicle:
			VehicleManager.ApplyMarketplaceOwnershipProjection(propertyId, 0, fromOwner);
			break;
		}
	}

	public static void ProjectSet(OwnershipAssetKind kind, int propertyId, int toOwner, int fromOwner, ExtPlayer? onlinePlayer = null)
	{
		if (!TryAcceptOwnershipProjection(kind, propertyId, fromOwner, toOwner))
		{
			return;
		}
		switch (kind)
		{
		case OwnershipAssetKind.house:
		{
			House house = HouseManager.Houses.Find((House h) => h.ID == propertyId);
			if (house == null)
			{
				break;
			}
			if (toOwner <= 0)
			{
				if (house.IsOwned)
				{
					house.ClearOwner(isClearUpgraded: true, isSave: false);
				}
			}
			else if (house.OwnerUuid != toOwner)
			{
				ExtPlayer extPlayer = onlinePlayer ?? Main.GetPlayerByUUID(toOwner);
				if (extPlayer != null && extPlayer.IsCharacterData())
				{
					HouseManager.OnHouseAcquiredByPlayer(extPlayer, house);
				}
				else
				{
					house.SetOwner(toOwner, extPlayer);
				}
			}
			Manager.OnHouseOwnerChanged(house);
			break;
		}
		case OwnershipAssetKind.business:
		{
			if (!BusinessManager.BizList.TryGetValue(propertyId, out Business value) || value == null)
			{
				break;
			}
			value.IsAuction = false;
			if (toOwner <= 0)
			{
				if (value.IsOwner())
				{
					value.ClearOwner();
				}
			}
			else if (value.OwnerUuid != toOwner)
			{
				value.SetOwner(toOwner);
			}
			Manager.OnBusinessOwnerChanged(value);
			break;
		}
		case OwnershipAssetKind.atm:
		{
			AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)propertyId);
			if (byId == null)
			{
				break;
			}
			byId.IsAuction = false;
			if (toOwner <= 0)
			{
				if (byId.IsOwner())
				{
					byId.ClearOwner();
				}
			}
			else if (byId.OwnerUuid != toOwner)
			{
				byId.SetOwner(toOwner, onlinePlayer);
			}
			Manager.OnAtmOwnerChanged(byId);
			break;
		}
		case OwnershipAssetKind.vehicle:
			VehicleManager.ApplyMarketplaceOwnershipProjection(propertyId, toOwner, fromOwner, onlinePlayer);
			break;
		}
	}
}
