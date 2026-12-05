using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Organizations;

public static class FamilyWarehouseTax
{
	public const int IncludedDays = 7;

	public const int MaxPrepaidDays = 14;

	public const int GraceDays = 7;

	private static int running;

	private static readonly ConcurrentDictionary<int, byte> Transfers = new ConcurrentDictionary<int, byte>();

	private static readonly nLog Log = new nLog("FamilyWarehouseTax");

	public static bool SchemaReady { get; set; }

	public static bool IsTransferPending(int organization)
	{
		return Transfers.ContainsKey(organization);
	}

	public static long Daily(FamilyWarehouseConfig.Building building)
	{
		return building.Price / 1000;
	}

	public static int PaymentDays(DateTime paidUntil)
	{
		return Math.Clamp((int)Math.Floor((DateTime.UtcNow.AddDays(14.0) - paidUntil).TotalDays), 0, 14);
	}

	public static bool IsAuctioned(int id)
	{
		OrganizationData? organizationData = Manager.GetOrganizationData(id);
		if (organizationData == null)
		{
			return false;
		}
		return organizationData.WarehouseAuctionId > 0;
	}

	public static void Initialize()
	{
		Timers.Start("familyWarehouseTax", 60000, Kick);
		Kick();
	}

	private static void Kick()
	{
		if (SchemaReady && AuctionManager.IsInitialized && Interlocked.CompareExchange(ref running, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				using (SqlExecutionScope.Enter(ct))
				{
					using MySqlCommand command = new MySqlCommand("SELECT Organization FROM organizations WHERE warehouse_slot IS NOT NULL AND (warehouse_auction_id IS NOT NULL OR warehouse_tax_paid_until <= UTC_TIMESTAMP() - INTERVAL 7 DAY) ORDER BY Organization LIMIT 180");
					using DataTable rows = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (rows == null)
					{
						throw new InvalidOperationException("Warehouse tax scan failed");
					}
					foreach (DataRow item in rows.Rows.Cast<DataRow>())
					{
						await ProcessAsync(Convert.ToInt32(item[0]), ct).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Tax processing failed: {arg}");
			}
			finally
			{
				Interlocked.Exchange(ref running, 0);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Kick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 51) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref running, 0);
		}
	}

	public static void OpenPayment(ExtPlayer player)
	{
		OrganizationData family = player.GetOrganizationData();
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(family?.WarehouseSlot ?? 0);
		if (!SchemaReady || family == null || building == null || family.OwnerUUID != player.GetUUID() || family.WarehouseAuctionId > 0 || !FamilyWarehouses.AtEntrance(player, building))
		{
			return;
		}
		FrameListData frameListData = new FrameListData
		{
			Header = $"Налог: ${Daily(building):N0}/сутки. Оплачено до {family.WarehouseTaxPaidUntil.ToLocalTime():dd.MM.yyyy HH:mm}"
		};
		int availableDays = PaymentDays(family.WarehouseTaxPaidUntil);
		if (availableDays == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад можно оплатить максимум на 14 дней вперёд.", 5000);
			return;
		}
		foreach (int item in from days in new int[4] { 1, 3, 7, 14 }.Append(availableDays).Distinct()
			orderby days
			where days <= availableDays
			select days)
		{
			frameListData.List.Add(new ListData($"Оплатить {item} суток — ${Daily(building) * item:N0}", item));
		}
		frameListData.Callback = (ExtPlayer live, string value) =>
		{
			if (int.TryParse(value, out var result) && result >= 1 && result <= availableDays)
			{
				Pay(live, family.Id, family.WarehouseSlot, result);
			}
		};
		NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
	}

	private static bool CanPay(ExtPlayer player, int organization, int slot, FamilyWarehouseConfig.Building building, bool fromTablet)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		SessionData sessionData = player.GetSessionData();
		if (SchemaReady && organizationData != null && organizationData.Id == organization && organizationData.Status && !organizationData.IsFrozen() && organizationData.OwnerUUID == player.GetUUID() && organizationData.WarehouseSlot == slot && organizationData.WarehouseAuctionId == 0 && !FamilyWarehouses.IsPropertyOperationPending(organization) && player.GetCharacterData() != null && sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
		{
			if (!fromTablet)
			{
				return FamilyWarehouses.AtEntrance(player, building);
			}
			return true;
		}
		return false;
	}

	public static void Pay(ExtPlayer player, int organization, int slot, int days, bool fromTablet = false)
	{
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(slot);
		if (building == null || !CanPay(player, organization, slot, building, fromTablet))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к оплате склада.", 5000);
			return;
		}
		if (days < 1 || days > PaymentDays(player.GetOrganizationData().WarehouseTaxPaidUntil))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад можно оплатить максимум на 14 дней вперёд.", 5000);
			if (fromTablet)
			{
				NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
			}
			return;
		}
		int uuid = player.GetUUID();
		int playerId = player.Value;
		int generation = player.GetSessionData().SessionGeneration;
		string key = $"warehouse_tax:{uuid}:{Guid.NewGuid():N}";
		string[] keys = new string[3]
		{
			EconomyWriteCoordinator.Character(uuid),
			InventoryWriteChannel.BagKey($"Organization_{organization}"),
			$"family_warehouse:slot:{slot}"
		};
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await EconomyWriteCoordinator.RunAsync(keys, async () =>
				{
					MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
					{
						throw new InvalidOperationException("Warehouse tax cash flush failed");
					}
					InventoryDomainService.ExecuteResult outcome = await InventoryDomainService.ExecuteAsync(key, "warehouse_tax", uuid, keys, async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "organizations", "characters", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
						if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && CanPay(player2, organization, slot, building, fromTablet), ct, "Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 133).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: snaps, ResultJson: "fail:access_denied");
						}
						(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
						await using (MySqlCommand read = new MySqlCommand("SELECT warehouse_tax_paid_until FROM organizations WHERE Organization=@org AND OwnerUUID=@uuid AND Status=1 AND warehouse_slot=@slot AND warehouse_auction_id IS NULL FOR UPDATE", connection, tx))
						{
							read.Parameters.AddWithValue("@org", organization);
							read.Parameters.AddWithValue("@uuid", uuid);
							read.Parameters.AddWithValue("@slot", slot);
							object obj = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							if (obj == null || obj == DBNull.Value)
							{
								result2 = (Snaps: snaps, ResultJson: "fail:access_denied");
							}
							else
							{
								DateTime paidUntil = Convert.ToDateTime(obj);
								if (paidUntil.AddDays(7.0) <= DateTime.UtcNow)
								{
									result2 = (Snaps: snaps, ResultJson: "fail:access_denied");
								}
								else if (days > PaymentDays(paidUntil))
								{
									result2 = (Snaps: snaps, ResultJson: "fail:pay_limit");
								}
								else if (!(await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, Daily(building) * days).ConfigureAwait(continueOnCapturedContext: false)).Ok)
								{
									result2 = (Snaps: snaps, ResultJson: "fail:insufficient_money");
								}
								else
								{
									(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
									await using (MySqlCommand update = new MySqlCommand("UPDATE organizations SET warehouse_tax_paid_until=DATE_ADD(warehouse_tax_paid_until,INTERVAL @days DAY) WHERE Organization=@org", connection, tx))
									{
										update.Parameters.AddWithValue("@org", organization);
										update.Parameters.AddWithValue("@days", days);
										await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										await FamilyWarehouses.EnqueueProjectionAsync(connection, tx, key, organization, uuid).ConfigureAwait(continueOnCapturedContext: false);
										tuple = (Snaps: snaps, ResultJson: null);
									}
									result2 = tuple;
								}
							}
						}
						return result2;
					}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					using MySqlCommand balanceCommand = new MySqlCommand("SELECT money FROM characters WHERE uuid=@uuid");
					balanceCommand.Parameters.AddWithValue("@uuid", uuid);
					DataTable balance = await MySQL.QueryReadAsync(balanceCommand, ct).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						DataTable dataTable = balance;
						if (dataTable == null || dataTable.Rows.Count != 1)
						{
							throw new InvalidOperationException("Warehouse tax cash projection failed");
						}
						await Trigger.RunOnMainThreadAsync(() => EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, Convert.ToInt64(balance.Rows[0][0])), ct, "Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 156).ConfigureAwait(continueOnCapturedContext: false);
						await FamilyWarehouses.RefreshAsync(organization).ConfigureAwait(continueOnCapturedContext: false);
						return outcome;
					}
					finally
					{
						if (balance != null)
						{
							((IDisposable)balance).Dispose();
						}
					}
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "access_denied" && result.Error != "insufficient_money" && result.Error != "pay_limit")
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						ExtPlayer player3 = player2;
						int type = ((!result.Ok) ? 1 : 2);
						string msg = (result.Ok ? $"Налог оплачен на {days} суток." : ((result.Error == "insufficient_money") ? "Недостаточно наличных." : ((result.Error == "pay_limit") ? "Склад можно оплатить максимум на 14 дней вперёд." : "Склад уже изъят или доступ изменился.")));
						Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
						if (fromTablet)
						{
							OrganizationData? organizationData = player2.GetOrganizationData();
							if (organizationData != null && organizationData.Id == organization)
							{
								NeptuneEvo.Organizations.Table.Modules.Repository.Load(player2, "familyInfo");
							}
						}
					}
				}, ct, "Pay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 161).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	private static async Task ProcessAsync(int organization, CancellationToken ct)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false);
		await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "organizations", "e-dev_marketplace-auction", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
		int slot;
		DateTime paidUntil;
		int auctionId;
		await using (MySqlCommand read = new MySqlCommand("SELECT warehouse_slot,warehouse_tax_paid_until,warehouse_auction_id FROM organizations WHERE Organization=@org FOR UPDATE", connection, tx))
		{
			read.Parameters.AddWithValue("@org", organization);
			await using MySqlDataReader reader = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false) && !reader.IsDBNull(0) && !reader.IsDBNull(1))
			{
				slot = reader.GetInt32(0);
				paidUntil = reader.GetDateTime(1);
				auctionId = ((!reader.IsDBNull(2)) ? reader.GetInt32(2) : 0);
				goto IL_05d3;
			}
		}
		goto end_IL_01fb;
		IL_05d3:
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(slot);
		if (building == null || (auctionId == 0 && paidUntil.AddDays(7.0) > DateTime.UtcNow))
		{
			return;
		}
		AuctionItem auction = null;
		if (auctionId > 0)
		{
			await using MySqlCommand read = new MySqlCommand("SELECT type,data,bets,endDate,views,favourites,cost,betStep,settlement_status FROM `e-dev_marketplace-auction` WHERE id=@id", connection, tx);
			read.Parameters.AddWithValue("@id", auctionId);
			await using MySqlDataReader reader = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false) && (reader.GetString(8) == "active" || reader.GetString(8) == "settling"))
			{
				auction = new AuctionItem
				{
					Id = auctionId,
					Type = (LotType)reader.GetInt32(0),
					Data = reader.GetString(1),
					Bets = (JsonConvert.DeserializeObject<List<BetData>>(reader.GetString(2)) ?? new List<BetData>()),
					EndDate = reader.GetDateTime(3),
					Views = (JsonConvert.DeserializeObject<List<int>>(reader.GetString(4)) ?? new List<int>()),
					Favourites = (JsonConvert.DeserializeObject<List<int>>(reader.GetString(5)) ?? new List<int>()),
					Cost = reader.GetInt64(6),
					BetStep = reader.GetInt64(7)
				};
			}
		}
		if (auction != null && (auction.Type != LotType.Warehouse || auction.Data != slot.ToString()))
		{
			throw new InvalidOperationException($"Warehouse auction mismatch organization={organization} auction={auctionId}");
		}
		if (auction == null)
		{
			auction = new AuctionItem
			{
				Id = AuctionManager.GenerateId(),
				Type = LotType.Warehouse,
				Data = slot.ToString(),
				Cost = building.Price * 75 / 100,
				BetStep = building.Price / 100,
				EndDate = DateTime.Now.AddHours(NeptuneEvo.Businesses.MarketPlace.Manager.Config.App.AuctionTime)
			};
			await using MySqlCommand read = new MySqlCommand("INSERT INTO `e-dev_marketplace-auction` (id,type,data,bets,endDate,views,favourites,cost,betStep,next_bet_seq,settlement_status,settlement_version) VALUES (@id,@type,@data,'[]',@end,'[]','[]',@cost,@step,0,'active',0)", connection, tx);
			read.Parameters.AddWithValue("@id", auction.Id);
			read.Parameters.AddWithValue("@type", (int)auction.Type);
			read.Parameters.AddWithValue("@data", auction.Data);
			read.Parameters.AddWithValue("@end", auction.EndDate);
			read.Parameters.AddWithValue("@cost", auction.Cost);
			read.Parameters.AddWithValue("@step", auction.BetStep);
			await read.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlCommand update = new MySqlCommand("UPDATE organizations SET warehouse_auction_id=@auction WHERE Organization=@org", connection, tx);
			update.Parameters.AddWithValue("@auction", auction.Id);
			update.Parameters.AddWithValue("@org", organization);
			await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		await FamilyWarehouses.EnqueueProjectionAsync(connection, tx, $"warehouse_auction:{auction.Id}", organization, 0).ConfigureAwait(continueOnCapturedContext: false);
		await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			AuctionManager.AuctionItems.TryAdd(auction.Id, auction);
			AuctionManager.NoteLiveAuctionProperty(auction.Type, auction.Data, auction.Id);
			NeptuneEvo.Businesses.MarketPlace.Manager.UpdatePage("auction");
		}, ct, "ProcessAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 224).ConfigureAwait(continueOnCapturedContext: false);
		await FamilyWarehouses.RefreshAsync(organization).ConfigureAwait(continueOnCapturedContext: false);
		end_IL_01fb:;
	}

	public static async Task<bool> CanBidAsync(MySqlConnection connection, MySqlTransaction tx, int uuid)
	{
		if (!SchemaReady)
		{
			return false;
		}
		bool result;
		await using (MySqlCommand read = new MySqlCommand("SELECT Organization FROM organizations WHERE OwnerUUID=@uuid AND Status=1 AND warehouse_slot IS NULL LIMIT 2", connection, tx))
		{
			read.Parameters.AddWithValue("@uuid", uuid);
			bool flag;
			await using (MySqlDataReader reader = await read.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
				{
					flag = false;
				}
				else
				{
					int id = reader.GetInt32(0);
					flag = !(await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) && await Trigger.RunOnMainThreadAsync(() =>
					{
						OrganizationData organizationData = Manager.GetOrganizationData(id);
						return organizationData != null && organizationData.Status && organizationData.WarehouseSlot == 0 && organizationData.OwnerUUID == uuid && !organizationData.IsFrozen() && !FamilyWarehouses.IsPropertyOperationPending(id);
					}, "CanBidAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 242).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			result = flag;
		}
		return result;
	}

	public static async Task<SetToEstateResult> DeliverAsync(int uuid, string? data, string key, int auctionId, int version)
	{
		if (SchemaReady && int.TryParse(data, out var slot))
		{
			FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(slot);
			if (building != null)
			{
				using MySqlCommand query = new MySqlCommand("SELECT Organization FROM organizations WHERE (warehouse_slot=@slot AND warehouse_auction_id=@auction) OR (OwnerUUID=@uuid AND Status=1 AND warehouse_slot IS NULL) ORDER BY Organization");
				query.Parameters.AddWithValue("@slot", slot);
				query.Parameters.AddWithValue("@auction", auctionId);
				query.Parameters.AddWithValue("@uuid", uuid);
				using DataTable owners = await MySQL.QueryReadAsync(query).ConfigureAwait(continueOnCapturedContext: false);
				if (owners == null)
				{
					return SetToEstateResult.RetryableFailure;
				}
				int[] ids = (from DataRow row in owners.Rows
					select Convert.ToInt32(row[0])).ToArray();
				string[] keys = ids.Select((int id) => InventoryWriteChannel.BagKey($"Organization_{id}")).Append($"family_warehouse:slot:{slot}").ToArray();
				SemaphoreSlim[] gates = ids.Select(TreasuryBalance.OrganizationGate).ToArray();
				int acquired = 0;
				List<int> reserved = new List<int>();
				try
				{
					int[] array = ids;
					foreach (int num2 in array)
					{
						if (!Transfers.TryAdd(num2, 0))
						{
							return SetToEstateResult.RetryableFailure;
						}
						reserved.Add(num2);
					}
					CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
					try
					{
						SemaphoreSlim[] array2 = gates;
						for (int num3 = 0; num3 < array2.Length; num3++)
						{
							await array2[num3].WaitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							acquired++;
						}
						InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(key, "auction_delivery", uuid, keys, async (MySqlConnection connection, MySqlTransaction tx) =>
						{
							List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
							await SqlTransactionTables.RequireInnoDbAsync(connection, tx, budget.Token, "organizations", "items_data", "e-dev_marketplace-auction", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
							(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result;
							await using (MySqlCommand settlement = new MySqlCommand("SELECT 1 FROM `e-dev_marketplace-auction` WHERE id=@id AND settlement_status='settling' AND settlement_version=@version FOR UPDATE", connection, tx))
							{
								settlement.Parameters.AddWithValue("@id", auctionId);
								settlement.Parameters.AddWithValue("@version", version);
								(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple2;
								if (await settlement.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) == null)
								{
									result = (Snaps: snaps, ResultJson: "fail:access_denied");
								}
								else
								{
									int source = 0;
									int target = 0;
									int[] legacy = new int[3];
									(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
									await using (MySqlCommand read = new MySqlCommand("SELECT Organization,OwnerUUID,Status,warehouse_slot,warehouse_auction_id,Mats,MedKits,Drugs FROM organizations WHERE Organization IN (" + string.Join(",", ids.DefaultIfEmpty(0)) + ") ORDER BY Organization FOR UPDATE", connection, tx))
									{
										await using (MySqlDataReader reader = await read.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
										{
											while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
											{
												if (!reader.IsDBNull(3) && reader.GetInt32(3) == slot && !reader.IsDBNull(4) && reader.GetInt32(4) == auctionId)
												{
													source = reader.GetInt32(0);
												}
												if (reader.GetInt32(1) != uuid || !Convert.ToBoolean(reader.GetValue(2)) || !reader.IsDBNull(3))
												{
													continue;
												}
												if (target == 0)
												{
													target = reader.GetInt32(0);
													legacy = new int[3]
													{
														reader.GetInt32(5),
														reader.GetInt32(6),
														reader.GetInt32(7)
													};
													continue;
												}
												tuple = (Snaps: snaps, ResultJson: "fail:access_denied");
												goto IL_05fa;
											}
										}
										tuple = default;
										goto end_IL_031c;
										IL_05fa:
										tuple2 = tuple;
										goto IL_06d8;
										end_IL_031c:;
									}
									tuple2 = default;
									bool flag = source == 0 || target == 0 || source == target;
									if (!flag)
									{
										flag = !(await Trigger.RunOnMainThreadAsync(() =>
										{
											OrganizationData organizationData = Manager.GetOrganizationData(target);
											return organizationData != null && organizationData.Status && organizationData.WarehouseSlot == 0 && organizationData.OwnerUUID == uuid && !organizationData.IsFrozen();
										}, "DeliverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 290).ConfigureAwait(continueOnCapturedContext: false));
									}
									if (flag)
									{
										result = (Snaps: snaps, ResultJson: "fail:access_denied");
									}
									else
									{
										legacy = await Trigger.RunOnMainThreadAsync(() =>
										{
											OrganizationData organizationData = Manager.GetOrganizationData(target);
											if (organizationData == null)
											{
												return legacy;
											}
											lock (Manager.GetStockLock(target))
											{
												return new int[3] { organizationData.Materials, organizationData.MedKits, organizationData.Drugs };
											}
										}, budget.Token, "DeliverAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouseTax.cs", 292).ConfigureAwait(continueOnCapturedContext: false);
										string from = $"Organization_{source}";
										string to = $"Organization_{target}";
										List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, from, "Organization", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
										(ItemId, int)[] array4 = new (ItemId, int)[3]
										{
											(ItemId.Material, legacy[0]),
											(ItemId.MedicalMaterial, legacy[1]),
											(ItemId.Drugs, legacy[2])
										};
										int num5 = 0;
										List<ItemLedger.SlotSnap> targets;
										while (true)
										{
											if (num5 >= array4.Length)
											{
												targets = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, to, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
												if (await FamilyWarehouses.WeightAsync(connection, tx, rows).ConfigureAwait(continueOnCapturedContext: false) + await FamilyWarehouses.WeightAsync(connection, tx, targets).ConfigureAwait(continueOnCapturedContext: false) > (decimal)building.Capacity)
												{
													result = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:capacity");
												}
												else
												{
													foreach (ItemLedger.SlotSnap row in rows.Where((ItemLedger.SlotSnap slotSnap) => slotSnap.ItemId != 0 && slotSnap.Count > 0))
													{
														targets = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, to, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
														int num6 = (from index in Enumerable.Range(0, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"])
															where !targets.Any((ItemLedger.SlotSnap item) => item.SlotId == index && item.ItemId != 0)
															select index).DefaultIfEmpty(-1).First();
														if (num6 < 0 || row.SlotId < 0)
														{
															result = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:capacity");
															goto end_IL_0abf;
														}
														ItemLedger.LedgerResult ledgerResult = await ItemLedger.MoveAtomicAsync(connection, tx, from, "Organization", row.SlotId, row.Count, to, "Organization", (short)num6, NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"]).ConfigureAwait(continueOnCapturedContext: false);
														if (!ledgerResult.Ok)
														{
															result = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + ledgerResult.FailReason);
															goto end_IL_0abf;
														}
														snaps.AddRange(ledgerResult.Snaps);
													}
													await using (MySqlCommand release = new MySqlCommand("UPDATE organizations SET warehouse_slot=NULL,warehouse_auction_id=NULL,warehouse_tax_paid_until=NULL WHERE Organization=@source", connection, tx))
													{
														release.Parameters.AddWithValue("@source", source);
														await release.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
														await using (MySqlCommand assign = new MySqlCommand("UPDATE organizations SET warehouse_slot=@slot,warehouse_tax_paid_until=UTC_TIMESTAMP()+INTERVAL 7 DAY,warehouse_auction_id=NULL,Stock=1,IsOpen=1,Mats=0,MedKits=0,Drugs=0 WHERE Organization=@target AND warehouse_slot IS NULL", connection, tx))
														{
															assign.Parameters.AddWithValue("@slot", slot);
															assign.Parameters.AddWithValue("@target", target);
															if (await assign.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
															{
																tuple = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
															}
															else
															{
																await MarketplaceAtomicDelivery.MarkAuctionDeliveryAckInTxAsync(connection, tx, auctionId, key, JsonConvert.SerializeObject(new
																{
																	WarehouseSlot = slot,
																	Organization = target,
																	WinnerUuid = uuid
																})).ConfigureAwait(continueOnCapturedContext: false);
																await FamilyWarehouses.EnqueueProjectionAsync(connection, tx, key + ":source", source, 0).ConfigureAwait(continueOnCapturedContext: false);
																await FamilyWarehouses.EnqueueProjectionAsync(connection, tx, key + ":target", target, uuid).ConfigureAwait(continueOnCapturedContext: false);
																tuple = (Snaps: snaps, ResultJson: null);
															}
														}
														tuple2 = tuple;
													}
													result = tuple2;
												}
												break;
											}
											(ItemId, int) tuple3 = array4[num5];
											if (tuple3.Item2 > 0)
											{
												ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, to, "Organization", tuple3.Item1, tuple3.Item2, "", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"], stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
												if (!commitPlanResult.Ok)
												{
													result = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:capacity");
													break;
												}
												snaps.AddRange(commitPlanResult.Snaps);
											}
											num5++;
											continue;
											end_IL_0abf:
											break;
										}
									}
								}
								goto end_IL_01c2;
								IL_06d8:
								result = tuple2;
								end_IL_01c2:;
							}
							return result;
						}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
						if (!executeResult.Ok)
						{
							return (executeResult.Error == "access_denied" || executeResult.Error == "capacity") ? SetToEstateResult.PermanentFailure : SetToEstateResult.RetryableFailure;
						}
						await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
						int[] array3 = ids;
						for (int num3 = 0; num3 < array3.Length; num3++)
						{
							await FamilyWarehouses.RefreshAsync(array3[num3]).ConfigureAwait(continueOnCapturedContext: false);
						}
						return SetToEstateResult.Success;
					}
					finally
					{
						if (budget != null)
						{
							((IDisposable)budget).Dispose();
						}
					}
				}
				finally
				{
					for (int num4 = acquired - 1; num4 >= 0; num4--)
					{
						gates[num4].Release();
					}
					foreach (int item in reserved)
					{
						Transfers.TryRemove(item, out var _);
					}
				}
			}
		}
		return SetToEstateResult.PermanentFailure;
	}
}
