using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class PoliceEvidenceService
{
	private sealed class EvidenceItem
	{
		public string Bag = "";

		public string Location = "";

		public short Slot;

		public int SqlId;

		public ItemId ItemId;

		public int Count;

		public string? Data;

		public long Reward;
	}

	private const string ProjectionPrefix = "police:evidence:projection:";

	private static readonly nLog Log = new nLog("Fractions.PoliceEvidence");

	public static void Register()
	{
		EconomyEffects.Register("police:evidence:projection:", ProjectCashAsync);
	}

	private static async Task ProjectCashAsync(string? payload)
	{
		int uuid = JsonConvert.DeserializeObject<int>(payload ?? "0");
		if (uuid <= 0)
		{
			return;
		}
		await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			if (!(await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("Evidence pending cash drain failed");
			}
			using MySqlCommand cash = new MySqlCommand("SELECT money FROM characters WHERE uuid=@uuid");
			cash.Parameters.AddWithValue("@uuid", uuid);
			DataTable balance = await MySQL.QueryReadAsync(cash, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				DataTable dataTable = balance;
				if (dataTable == null || dataTable.Rows.Count != 1)
				{
					throw new InvalidOperationException("Evidence cash projection unavailable");
				}
				await Trigger.RunOnMainThreadAsync(() => EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, Convert.ToInt64(balance.Rows[0][0])), "ProjectCashAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 43).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				if (balance != null)
				{
					((IDisposable)balance).Dispose();
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<InventoryDomainService.ExecuteResult> CommitEvidenceAsync(string key, int uuid, string payload, Func<MySqlConnection, MySqlTransaction, Task<(List<ItemLedger.MutationSnap> Snaps, string? Error)>> work, CancellationToken ct)
	{
		bool commitAttempted = false;
		InventoryDomainService.ExecuteResult executeResult;
		InventoryDomainService.ExecuteResult result = default;
		try
		{
			MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
			object obj = null;
			int num = 0;
			try
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "items_data", "economy_ops", "economy_effects", "account_fraction_progress", "account_fraction_progress_events").ConfigureAwait(continueOnCapturedContext: false);
						EconomyOpRow receipt = await EconomyOps.EnsureInTransaction(connection, transaction, key, "police_evidence", "submit", payload, uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (receipt == null)
						{
							throw new InvalidOperationException("Evidence receipt unavailable");
						}
						if (EconomyOps.IsTerminalSuccess(receipt.Status))
						{
							executeResult = ReadReceipt(receipt);
						}
						else
						{
							if (receipt.Domain != "police_evidence" || receipt.OpType != "submit" || receipt.ActorUuid != uuid || receipt.PayloadHash != EconomyOps.HashPayload(payload) || receipt.Status != "pending")
							{
								throw new InvalidOperationException("Evidence receipt mismatch");
							}
							List<ItemLedger.MutationSnap> snaps;
							string error;
							(snaps, error) = await work(connection, transaction).ConfigureAwait(continueOnCapturedContext: false);
							if (error != null)
							{
								await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								executeResult = new InventoryDomainService.ExecuteResult
								{
									Error = (error.StartsWith("fail:", StringComparison.Ordinal) ? error.Substring(5) : error)
								};
							}
							else
							{
								await EconomyOps.MarkCommittedInTx(connection, transaction, receipt.Id, JsonConvert.SerializeObject(snaps)).ConfigureAwait(continueOnCapturedContext: false);
								await InventoryDomainService.EnqueueProjectionInTransactionAsync(connection, transaction, key, snaps).ConfigureAwait(continueOnCapturedContext: false);
								ct.ThrowIfCancellationRequested();
								commitAttempted = true;
								await transaction.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								executeResult = new InventoryDomainService.ExecuteResult
								{
									Ok = true,
									Snaps = snaps
								};
							}
						}
					}
					catch
					{
						try
						{
							await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				result = executeResult;
				num = 1;
			}
			catch (Exception obj4)
			{
				obj = obj4;
			}
			if (connection != null)
			{
				await connection.DisposeAsync();
			}
			object obj5 = obj;
			if (obj5 != null)
			{
				ExceptionDispatchInfo.Capture((Exception)obj5).Throw();
			}
			if (num == 1)
			{
				return result;
			}
			result = null;
		}
		catch (Exception ex)
		{
			if (!commitAttempted)
			{
				throw;
			}
			Log.Write("Evidence commit confirmation pending receipt=" + key + ": " + ex.GetType().Name);
		}
		while (true)
		{
			using CancellationTokenSource recovery = new CancellationTokenSource(5000);
			using (SqlExecutionScope.Enter(recovery.Token))
			{
				try
				{
					await using (MySqlConnection connection2 = new MySqlConnection(MySQL.GetMainConnectionString()))
					{
						await connection2.OpenAsync(recovery.Token).ConfigureAwait(continueOnCapturedContext: false);
						await using (MySqlTransaction transaction = await connection2.BeginTransactionAsync(IsolationLevel.ReadCommitted, recovery.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection2, transaction, key).ConfigureAwait(continueOnCapturedContext: false);
							executeResult = ((economyOpRow == null) ? new InventoryDomainService.ExecuteResult
							{
								Error = "rolled_back"
							} : ReadReceipt(economyOpRow));
						}
						result = executeResult;
					}
					return result;
				}
				catch (Exception ex2)
				{
					Log.Write("Evidence receipt confirmation pending receipt=" + key + ": " + ex2.GetType().Name);
					await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
		InventoryDomainService.ExecuteResult ReadReceipt(EconomyOpRow economyOpRow2)
		{
			if (economyOpRow2.Domain != "police_evidence" || economyOpRow2.OpType != "submit" || economyOpRow2.ActorUuid != uuid || economyOpRow2.PayloadHash != EconomyOps.HashPayload(payload))
			{
				throw new InvalidOperationException("Evidence receipt identity mismatch");
			}
			if (!EconomyOps.IsTerminalSuccess(economyOpRow2.Status))
			{
				throw new InvalidOperationException("Evidence receipt incomplete");
			}
			return new InventoryDomainService.ExecuteResult
			{
				Ok = true,
				Snaps = (JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(economyOpRow2.ResultJson ?? "") ?? throw new InvalidOperationException("Evidence receipt result unavailable"))
			};
		}
	}

	private static async Task SyncCashHeldAsync(int uuid)
	{
		while (true)
		{
			using CancellationTokenSource recovery = new CancellationTokenSource(5000);
			using (SqlExecutionScope.Enter(recovery.Token))
			{
				try
				{
					using MySqlCommand cash = new MySqlCommand("SELECT money FROM characters WHERE uuid=@uuid");
					cash.Parameters.AddWithValue("@uuid", uuid);
					DataTable balance = await MySQL.QueryReadAsync(cash, recovery.Token).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						DataTable dataTable = balance;
						if (dataTable == null || dataTable.Rows.Count != 1)
						{
							throw new InvalidOperationException("Evidence cash projection unavailable");
						}
						if (!(await Trigger.RunOnMainThreadAsync(() => EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, Convert.ToInt64(balance.Rows[0][0])), recovery.Token, "SyncCashHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 131).ConfigureAwait(continueOnCapturedContext: false)))
						{
							throw new InvalidOperationException("Evidence cash projection postponed");
						}
						break;
					}
					finally
					{
						if (balance != null)
						{
							((IDisposable)balance).Dispose();
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write($"Evidence cash projection pending uuid={uuid}: {ex.GetType().Name}");
					await Task.Delay(1000).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
	}

	public static void SubmitBag(ExtPlayer player)
	{
		Execute(player, player, "bag");
	}

	public static void SubmitIllegal(ExtPlayer player)
	{
		Execute(player, player, "illegal");
	}

	public static void Seize(ExtPlayer player, ExtPlayer target, bool weapons = false)
	{
		Execute(player, target, weapons ? "weapons" : "seize");
	}

	public static void ConfiscateStolen(ExtPlayer player, ExtVehicle vehicle)
	{
		SessionData session = player.GetSessionData();
		long accountId = player.GetAccountData()?.AccountId ?? 0;
		int uuid = player.GetUUID();
		if (session == null || accountId <= 0 || uuid <= 0 || !PoliceInteractionService.CanInteract(player) || !vehicle.Exists || vehicle.Dimension != player.Dimension || player.Position.DistanceTo(vehicle.Position) > 5f)
		{
			return;
		}
		VehicleLocalData local = vehicle.GetVehicleLocalData();
		if (local != null && !local.BagInUse && local.Occupants.Count <= 0)
		{
			string plate = local.NumberPlate;
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(plate);
			string bag = ((vehicleToNumberCached != null) ? VehicleManager.GetVehicleToInventory(vehicleToNumberCached.SqlId) : ("vehicle_" + plate));
			string key = "police:confiscate:" + Guid.NewGuid().ToString("N");
			IReadOnlyList<string> keys = InventoryWriteChannel.OrderedBagKeys(bag, $"fraction_progress_{accountId}:police");
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					_ = 2;
					try
					{
						InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "police_confiscate_stolen", uuid, keys, async (MySqlConnection connection, MySqlTransaction transaction) =>
						{
							if (!(await Trigger.RunOnMainThreadAsync(() =>
							{
								if (live.GetSessionData() == session)
								{
									AccountData? accountData = live.GetAccountData();
									if (accountData != null && accountData.AccountId == accountId && PoliceInteractionService.CanInteract(live) && vehicle.Exists && vehicle.GetVehicleLocalData() == local && local.NumberPlate == plate && !local.BagInUse && local.Occupants.Count == 0 && vehicle.Dimension == live.Dimension && live.Position.DistanceTo(vehicle.Position) <= 5f)
									{
										if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false))
										{
											return CraftToolService.CanAccessCargo(live, vehicle);
										}
										return true;
									}
								}
								return false;
							}, ct, "ConfiscateStolen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 178).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:actor_changed");
							}
							List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, bag, "vehicle", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
							List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
							foreach (ItemLedger.SlotSnap row in source.Where((ItemLedger.SlotSnap slotSnap) => slotSnap.ItemId == 241 && slotSnap.Count > 0))
							{
								string[] array = row.Data?.Split(':');
								if (array != null && array.Length == 3 && !(array[0] != "house-loot") && int.TryParse(array[1], out var result2) && result2 > 0 && Guid.TryParseExact(array[2], "N", out var _))
								{
									EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, "house:stolen_loot:" + array[2]).ConfigureAwait(continueOnCapturedContext: false);
									if (economyOpRow != null && !(economyOpRow.Domain != "inventory") && !(economyOpRow.OpType != "house_stolen_loot") && EconomyOps.IsTerminalSuccess(economyOpRow.Status))
									{
										List<ItemLedger.MutationSnap>? list = JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(economyOpRow.ResultJson ?? "[]");
										if (list != null && list.Any((ItemLedger.MutationSnap item) => item.ItemId == 241 && item.Data == row.Data && !item.Deleted && item.Count == 1))
										{
											List<ItemLedger.MutationSnap> list2 = snaps;
											list2.AddRange(await ItemLedger.DeleteSqlIdAsync(connection, transaction, row.AutoId).ConfigureAwait(continueOnCapturedContext: false));
											await NeptuneEvo.Fractions.Progress.Repository.RecordInTransactionAsync(connection, transaction, accountId, "police", "confiscate_items", 1, "stolen:" + row.Data, ct).ConfigureAwait(continueOnCapturedContext: false);
										}
									}
								}
							}
							return (snaps.Count > 0) ? (Snaps: snaps, ResultJson: null) : (Snaps: snaps, ResultJson: "fail:no_stolen_items");
						}, JsonConvert.SerializeObject(new { accountId, uuid, bag }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
						if (result.Ok)
						{
							await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (live.GetSessionData() == session)
							{
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(live);
								ExtPlayer player2 = live;
								int type = ((!result.Ok) ? 1 : 2);
								string msg = (result.Ok ? $"Конфисковано украденных предметов: {result.Snaps.Count}" : ((result.Error == "no_stolen_items") ? "В багажнике нет подтверждённых украденных предметов" : "Не удалось подтвердить конфискацию"));
								Notify.Send(player2, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
							}
						}, "ConfiscateStolen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 202).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfiscateStolen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 171) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static bool AtNpc(ExtPlayer player)
	{
		if (player.Dimension == 0)
		{
			if (!(player.Position.DistanceTo(Police.DutyNpcPosition) <= 4f))
			{
				return player.Position.DistanceTo(SheriffLocations.Reception.Position) <= 4f;
			}
			return true;
		}
		return false;
	}

	private static bool Allowed(ExtPlayer actor, ExtPlayer target, string mode)
	{
		if ((!(mode == "bag") && !(mode == "illegal")) || 1 == 0)
		{
			if (PoliceInteractionService.CanInteract(actor))
			{
				SessionData sessionData = actor.GetSessionData();
				if (sessionData != null && sessionData.WorkData.OnDuty && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && actor != target && target.Exists && target.Dimension == actor.Dimension && actor.Position.DistanceTo(target.Position) <= 2f)
				{
					CharacterData? characterData = target.GetCharacterData();
					if (characterData != null && characterData.IsAlive)
					{
						SessionData? sessionData2 = target.GetSessionData();
						if (sessionData2 != null && sessionData2.CuffedData.Cuffed)
						{
							return actor.IsFractionAccess(RankToAccess.TakeGuns);
						}
					}
				}
			}
			return false;
		}
		if (PoliceInteractionService.CanInteract(actor) && actor == target)
		{
			return AtNpc(actor);
		}
		return false;
	}

	private static long Reward(InventoryItemData item)
	{
		if (!Police.IllegalsItems.TryGetValue(item.ItemId, out var value))
		{
			return 0L;
		}
		if (Police.WeaponsMaxHP.TryGetValue((int)item.ItemId, out var value2) && !string.IsNullOrEmpty(item.Data))
		{
			string[] array = item.Data.Split('_');
			if (array.Length < 2 || !int.TryParse(array[1], out var result) || (double)result / (double)value2 < 0.2)
			{
				return 0L;
			}
		}
		return (long)value * (long)item.Count;
	}

	private static bool Matches(InventoryItemData item, string location, int slot, string mode)
	{
		switch (mode)
		{
		case "bag":
		{
			bool flag = location == "accessories" && slot == 8;
			if (flag)
			{
				ItemId itemId = item.ItemId;
				bool flag3 = ((itemId == ItemId.BagWithMoney || itemId == ItemId.BagWithDrill) ? true : false);
				flag = flag3;
			}
			return flag;
		}
		case "illegal":
			if ((location == "inventory" || location == "fastSlots") ? true : false)
			{
				return Reward(item) > 0;
			}
			return false;
		case "seize":
		{
			ItemId itemId = item.ItemId;
			if ((uint)(itemId - 13) > 1u)
			{
				return BodyArmorCatalog.IsBodyArmor(item.ItemId);
			}
			return true;
		}
		default:
		{
			bool flag = NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo value);
			if (flag)
			{
				ItemId itemId = item.ItemId;
				bool flag2 = ((itemId == ItemId.Flashlight || itemId == ItemId.Wrench || itemId == ItemId.Ball) ? true : false);
				flag = !flag2;
			}
			bool flag3 = flag;
			if (flag3)
			{
				newItemType functionType = value.functionType;
				bool flag2 = (uint)(functionType - 2) <= 2u;
				flag3 = flag2;
			}
			return flag3;
		}
		}
	}

	private static void Execute(ExtPlayer actor, ExtPlayer target, string mode)
	{
		if (mode == "illegal" && !FunctionsAccess.IsWorking("TakeIllegalStuff"))
		{
			Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Функция временно отключена администрацией", 3000);
			return;
		}
		long accountId = actor.GetAccountData()?.AccountId ?? 0;
		string branch = NeptuneEvo.Fractions.Progress.Repository.Branch(actor.GetFractionId());
		int uuid = actor.GetUUID();
		SessionData actorSession = actor.GetSessionData();
		SessionData targetSession = target.GetSessionData();
		if (accountId <= 0 || uuid <= 0 || actorSession == null || targetSession == null || !Allowed(actor, target, mode))
		{
			return;
		}
		List<EvidenceItem> items = new List<EvidenceItem>();
		List<string> list = new List<string> { $"char_{target.GetUUID()}" };
		int num = NeptuneEvo.Chars.Repository.isBackpackItemsData(target);
		string text = mode;
		bool flag = ((text == "seize" || text == "weapons") ? true : false);
		if (flag && num > 0)
		{
			list.Add($"backpack_{num}");
		}
		foreach (string item2 in list)
		{
			if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(item2, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, ConcurrentDictionary<int, InventoryItemData>> item3 in value)
			{
				foreach (KeyValuePair<int, InventoryItemData> item4 in item3.Value)
				{
					InventoryItemData value2 = item4.Value;
					if (value2 != null && value2.SqlId > 0 && value2.Count > 0 && !value2.Locked)
					{
						ItemsTrade? itemsTrade = targetSession.ItemsTrade;
						if ((itemsTrade == null || !itemsTrade.IsSqlReserved(value2.SqlId)) && Matches(value2, item3.Key, item4.Key, mode))
						{
							items.Add(new EvidenceItem
							{
								Bag = item2,
								Location = item3.Key,
								Slot = (short)item4.Key,
								SqlId = value2.SqlId,
								ItemId = value2.ItemId,
								Count = value2.Count,
								Data = value2.Data,
								Reward = ((mode == "bag") ? EconomyConfig.PoliceAward : ((mode == "illegal") ? Reward(value2) : 0))
							});
						}
					}
				}
			}
		}
		if (items.Count == 0)
		{
			Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Подходящих предметов не найдено", 3000);
			return;
		}
		long payout = items.Sum((EvidenceItem item) => item.Reward);
		text = mode;
		flag = ((text == "bag" || text == "illegal") ? true : false);
		if (!flag || (payout > 0 && payout <= 100000000000L))
		{
			string payload = EconomyOps.NormalizePayloadJson(JsonConvert.SerializeObject(new
			{
				accountId = accountId,
				uuid = uuid,
				mode = mode,
				target = target.GetUUID(),
				items = items.OrderBy((EvidenceItem item) => item.SqlId)
			}));
			string key = "police:evidence:" + EconomyOps.HashPayload(payload);
			IReadOnlyList<string> locks = EconomyWriteCoordinator.OrderedKeys(InventoryWriteChannel.OrderedBagKeys(list.ToArray()).Concat(new string[2]
			{
				EconomyWriteCoordinator.Character(uuid),
				InventoryWriteChannel.BagKey($"fraction_progress_{accountId}:police")
			}));
			if (Trigger.SetPlayerDefaultTask(actor, async (ExtPlayer live, CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					try
					{
						InventoryDomainService.ExecuteResult result = await InventoryWriteChannel.RunAsync(locks, async (CancellationToken token) =>
						{
							if (payout > 0)
							{
								if (!(await EconomyLedger.DrainCharacterAsync(uuid).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Evidence pending cash drain failed");
								}
								if ((uint)(await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false) - 3) <= 1u)
								{
									throw new InvalidOperationException("Evidence cash flush failed");
								}
							}
							InventoryDomainService.ExecuteResult outcome = await CommitEvidenceAsync(key, uuid, payload, async (MySqlConnection connection, MySqlTransaction transaction) =>
							{
								if (!(await Trigger.RunOnMainThreadAsync(() =>
								{
									if (live.GetSessionData() == actorSession)
									{
										AccountData? accountData = live.GetAccountData();
										if (accountData != null && accountData.AccountId == accountId && target.GetSessionData() == targetSession && Allowed(live, target, mode))
										{
											return items.All((EvidenceItem evidenceItem) =>
											{
												ItemsTrade? itemsTrade2 = targetSession.ItemsTrade;
												return itemsTrade2 == null || !itemsTrade2.IsSqlReserved(evidenceItem.SqlId);
											});
										}
									}
									return false;
								}, token, "Execute", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 310).ConfigureAwait(continueOnCapturedContext: false)))
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), Error: "fail:actor_changed");
								}
								await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, token, "characters", "items_data", "economy_ops", "economy_effects", "account_fraction_progress", "account_fraction_progress_events").ConfigureAwait(continueOnCapturedContext: false);
								List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
								foreach (EvidenceItem item in items)
								{
									ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, item.Bag, item.Location, includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).FirstOrDefault((ItemLedger.SlotSnap slotSnap2) => slotSnap2.AutoId == item.SqlId && slotSnap2.SlotId == item.Slot);
									if (slotSnap == null || slotSnap.ItemId != (short)item.ItemId || slotSnap.Count != item.Count || slotSnap.Data != item.Data)
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), Error: "fail:item_changed");
									}
									List<ItemLedger.MutationSnap> list2 = snaps;
									list2.AddRange(await ItemLedger.DeleteSqlIdAsync(connection, transaction, item.SqlId).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (payout > 0)
								{
									if (!(await EconomyMoneyDebit.TryCreditInTx(connection, transaction, "character", uuid, payout).ConfigureAwait(continueOnCapturedContext: false)).Ok)
									{
										return (Snaps: new List<ItemLedger.MutationSnap>(), Error: "fail:credit_failed");
									}
									await EconomyEffects.EnqueueInTransaction(connection, transaction, "police_evidence", key + ":cash", "police:evidence:projection:" + key, JsonConvert.SerializeObject(uuid)).ConfigureAwait(continueOnCapturedContext: false);
								}
								string taskId = ((mode == "bag") ? "cash_out" : ((mode == "illegal") ? "utilize_drugs" : "seize_items"));
								long num2 = ((mode == "bag") ? items.Where((EvidenceItem evidenceItem) => evidenceItem.ItemId == ItemId.BagWithMoney).Sum((EvidenceItem evidenceItem) => evidenceItem.Reward) : ((mode == "illegal") ? items.Where((EvidenceItem evidenceItem) => evidenceItem.ItemId == ItemId.Drugs).Sum((EvidenceItem evidenceItem) => evidenceItem.Reward) : ((IEnumerable<EvidenceItem>)items).Sum((Func<EvidenceItem, long>)((EvidenceItem evidenceItem) => evidenceItem.Count))));
								if (num2 > 0 && branch == "police")
								{
									await NeptuneEvo.Fractions.Progress.Repository.RecordInTransactionAsync(connection, transaction, accountId, branch, taskId, (int)Math.Min(num2, 2147483647L), key, token).ConfigureAwait(continueOnCapturedContext: false);
								}
								return ((List<ItemLedger.MutationSnap> Snaps, string? Error))(Snaps: snaps, Error: null);
							}, token).ConfigureAwait(continueOnCapturedContext: false);
							if (payout > 0)
							{
								await SyncCashHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (outcome.Ok)
							{
								await InventoryDomainService.ApplyLocalProjectionAsync(outcome.Snaps).ConfigureAwait(continueOnCapturedContext: false);
							}
							return outcome;
						}, ct, key).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (live.GetSessionData() == actorSession)
							{
								if (!result.Ok)
								{
									Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить изъятие. Обновите инвентарь", 5000);
								}
								else
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(live);
									if (target.GetSessionData() == targetSession)
									{
										foreach (ItemLedger.MutationSnap item5 in result.Snaps.Where((ItemLedger.MutationSnap snap) => snap.Deleted && snap.DataId == $"char_{target.GetUUID()}" && snap.Location == "accessories"))
										{
											NeptuneEvo.Chars.Repository.AccessoriesUse(target, item5.SlotId);
										}
										if (result.Snaps.Any((ItemLedger.MutationSnap snap) => snap.Deleted && snap.Location == "accessories"))
										{
											ClothesComponents.UpdateClothes(target);
										}
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(target);
										if (mode == "weapons")
										{
											ClientEvents.removeAllWeapons(target);
											target.RemoveAllWeapons();
										}
									}
									if (payout > 0)
									{
										NeptuneEvo.Core.GameLog.Money("server", $"player({uuid})", payout, "policeEvidence(" + mode + ")");
									}
									else
									{
										live.AddTableScore(TableTaskId.Item10);
										NeptuneEvo.BattlePass.Repository.UpdateReward(live, (mode == "weapons") ? 208 : 207);
									}
									Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, (payout > 0) ? $"Улики сданы. Награда: ${payout}" : $"Изъято предметов: {((IEnumerable<EvidenceItem>)items).Sum((Func<EvidenceItem, long>)((EvidenceItem item) => item.Count))}", 5000);
								}
							}
						}, "Execute", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 347).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (live.GetSessionData() == actorSession)
							{
								Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить операцию. Обновите инвентарь", 5000);
							}
						}, "Execute", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 382).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Execute", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\PoliceEvidenceService.cs", 293) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
