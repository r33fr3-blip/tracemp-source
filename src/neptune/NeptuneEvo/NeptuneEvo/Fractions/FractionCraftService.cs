using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Fractions;

public static class FractionCraftService
{
	private sealed class ResourceSnapshot
	{
		public int Weapons;

		public int Medical;

		public int Technical;
	}

	private sealed class OperationState
	{
		public readonly SemaphoreSlim AttemptGate = new SemaphoreSlim(1, 1);

		public SemaphoreSlim? StockGate;

		public ResourceSnapshot? Before;

		public bool WorkExecuted;

		public bool Completed;
	}

	private static readonly ConcurrentDictionary<string, OperationState> Operations = new ConcurrentDictionary<string, OperationState>(StringComparer.Ordinal);

	private static readonly HashSet<int> PendingPlayers = new HashSet<int>();

	private static readonly nLog Log = new nLog("FractionCraftService");

	public static bool IsMajesticFraction(int fractionId)
	{
		return MaterialSupplyRules.IsMajesticFraction(fractionId);
	}

	public static ItemId GetResourceItem(string stockKey)
	{
		return MaterialSupplyRules.Resource(MaterialSupplyRules.StockType(stockKey) ?? "weapon");
	}

	public static string GetColumn(ItemId resource)
	{
		return resource switch
		{
			ItemId.Material => "mats", 
			ItemId.MedicalMaterial => "medkits", 
			ItemId.TechnicalMaterial => "technical_materials", 
			_ => throw new ArgumentOutOfRangeException("resource"), 
		};
	}

	public static bool IsTerminalFailure(string? error)
	{
		switch (error)
		{
		case "not_at_stock":
		case "invalid_item":
		case "no_free_slot":
		case "unknown_item":
		case "invalid_food_data":
		case "invalid_item_data":
		case "stale_slot":
		case "stock_full":
		case "invalid_request":
		case "insufficient_materials":
		case "fraction_missing":
		case "access_denied":
		case "player_changed":
		case "operation_mismatch":
			return true;
		default:
			return false;
		}
	}

	public static async Task<InventoryDomainService.ExecuteResult> ExecuteAsync(string operationKey, int actorUuid, int fractionId, IEnumerable<string> bagKeys, Func<MySqlConnection, MySqlTransaction, Task<(List<ItemLedger.MutationSnap> Snaps, string? ResultJson)>> work, CancellationToken cancellationToken, string operationType = "fraction_materials", string? payloadJson = null)
	{
		if (string.IsNullOrWhiteSpace(operationKey) || actorUuid <= 0 || !IsMajesticFraction(fractionId))
		{
			return new InventoryDomainService.ExecuteResult
			{
				Error = "invalid_request"
			};
		}
		if (!Operations.TryGetValue(operationKey, out OperationState state))
		{
			if (Operations.Count >= 2048)
			{
				return new InventoryDomainService.ExecuteResult
				{
					Error = "resource_queue_full"
				};
			}
			state = Operations.GetOrAdd(operationKey, (string _) => new OperationState());
		}
		await state.AttemptGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			using (SqlExecutionScope.Enter(cancellationToken))
			{
				if (state.StockGate == null)
				{
					SemaphoreSlim stockGate = TreasuryBalance.FractionGate(fractionId);
					await stockGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					state.StockGate = stockGate;
				}
				if (state.Before == null)
				{
					OperationState operationState = state;
					operationState.Before = await Trigger.RunOnMainThreadAsync(() =>
					{
						FractionData fractionData = Manager.GetFractionData(fractionId);
						return (fractionData != null) ? Snapshot(fractionData) : null;
					}, cancellationToken, "ExecuteAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCraftService.cs", 92).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (state.Before == null)
				{
					Finish(operationKey, state);
					return new InventoryDomainService.ExecuteResult
					{
						Error = "fraction_missing"
					};
				}
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, operationType, actorUuid, bagKeys, async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, SqlExecutionScope.CurrentToken, "fractions", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					state.WorkExecuted = true;
					(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
					await using (MySqlCommand exists = new MySqlCommand("SELECT `id` FROM `fractions` WHERE `id`=@id FOR UPDATE", connection, transaction))
					{
						exists.Parameters.AddWithValue("@id", fractionId);
						if (await exists.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == null)
						{
							result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:fraction_missing");
						}
						else
						{
							(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
							await using (MySqlCommand flush = new MySqlCommand("UPDATE `fractions` SET `mats`=@weapons,`medkits`=@medical,`technical_materials`=@technical WHERE `id`=@id", connection, transaction))
							{
								flush.Parameters.AddWithValue("@id", fractionId);
								flush.Parameters.AddWithValue("@weapons", state.Before.Weapons);
								flush.Parameters.AddWithValue("@medical", state.Before.Medical);
								flush.Parameters.AddWithValue("@technical", state.Before.Technical);
								await flush.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								tuple = await work(connection, transaction).ConfigureAwait(continueOnCapturedContext: false);
							}
							result2 = tuple;
						}
					}
					return result2;
				}, payloadJson, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					if (state.WorkExecuted && !state.Completed)
					{
						ResourceSnapshot after = await ReadResourcesAsync(fractionId, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							FractionData fractionData = Manager.GetFractionData(fractionId);
							if (fractionData != null && !state.Completed)
							{
								fractionData.Materials = Merge(fractionData.Materials, state.Before.Weapons, after.Weapons);
								fractionData.MedKits = Merge(fractionData.MedKits, state.Before.Medical, after.Medical);
								fractionData.TechnicalMaterials = Merge(fractionData.TechnicalMaterials, state.Before.Technical, after.Technical);
								fractionData.UpdateLabel();
								state.Completed = true;
							}
						}, cancellationToken, "ExecuteAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCraftService.cs", 127).ConfigureAwait(continueOnCapturedContext: false);
					}
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					Finish(operationKey, state);
				}
				else if (IsTerminalFailure(result.Error))
				{
					Finish(operationKey, state);
				}
				else
				{
					Log.Write($"Pending receipt={operationKey} fraction={fractionId} reason={result.Error}", nLog.Type.Warn);
				}
				return result;
			}
		}
		finally
		{
			state.AttemptGate.Release();
		}
	}

	public static void Start(ExtPlayer player, TableData stock, ItemId item, int count, string data, int weapons, int medical, int technical, Action onSuccess)
	{
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (!FractionCraftLogistics.TryVehicle(player, out ExtVehicle vehicle, out string cargoId, out int cargoSlots))
		{
			CraftingManager.NotifyResult(player, success: false, "Подъедьте к точке крафта за рулём матовозки своей фракции.");
			return;
		}
		string cargoPlate = vehicle.NumberPlate;
		int cargoSqlId = VehicleManager.GetVehicleToNumber(cargoPlate)?.SqlId ?? 0;
		decimal cargoCapacity = FractionCraftLogistics.Capacity(player);
		if (uuid <= 0 || session == null || character == null || count < 1 || count > 99999 || weapons < 0 || medical < 0 || technical < 0 || !CanCraft(player, stock, item))
		{
			CraftingManager.NotifyResult(player, success: false, "Крафт недоступен. Проверьте доступ и склад.");
			return;
		}
		if (PendingPlayers.Count >= 2048 || !PendingPlayers.Add(uuid))
		{
			CraftingManager.NotifyResult(player, success: false, "Дождитесь завершения предыдущего крафта.");
			return;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		int lastSerial = ((stock is FractionData && WeaponRepository.FractionsLastSerial.TryGetValue(stock.Id, out var value)) ? value : 0);
		string operationKey = $"cargo:craft:{CraftingManager.StockKey(stock)}:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		bool validated = false;
		EconomyGrants.ScheduleCharacterCredit(operationKey, async (CancellationToken cancellationToken) =>
		{
			if (!validated)
			{
				if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && player2.GetSessionData() == session && session.DeathData.DeathEpoch == deathEpoch && SameCargo(player2) && CanCraft(player2, stock, item), cancellationToken, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCraftService.cs", 189).ConfigureAwait(continueOnCapturedContext: false)))
				{
					await CompleteAsync(success: false, "Крафт отменён: персонаж, доступ или положение изменились.").ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
				validated = true;
			}
			using (SqlExecutionScope.Enter(cancellationToken))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, "cargo_craft", uuid, InventoryWriteChannel.OrderedBagKeys(cargoId), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch && SameCargo(player2) && CanCraft(player2, stock, item), SqlExecutionScope.CurrentToken, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCraftService.cs", 205).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, SqlExecutionScope.CurrentToken, "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					(string Type, int Units)[] array = new (string, int)[3]
					{
						("weapon", weapons),
						("medical", medical),
						("technical", technical)
					};
					for (int num = 0; num < array.Length; num++)
					{
						(string, int) tuple = array[num];
						if (tuple.Item2 != 0)
						{
							ItemLedger.CommitPlanResult commitPlanResult = await ConsumeCargoAsync(connection, transaction, cargoId, tuple.Item1, tuple.Item2, cargoSlots, playerId, generation, uuid, (stock is FractionData) ? stock.Id : (-stock.Id)).ConfigureAwait(continueOnCapturedContext: false);
							if (!commitPlanResult.Ok)
							{
								return (Snaps: snaps, ResultJson: "fail:" + commitPlanResult.Reason);
							}
							snaps.AddRange(commitPlanResult.Snaps);
						}
					}
					string outputData = FoodItemService.InitializeGrantData(item, data);
					for (int num = 0; num < count; num += 500)
					{
						int amount = Math.Min(500, count - num);
						ItemLedger.CommitPlanResult commitPlanResult2 = await CommitCargoAsync(connection, transaction, cargoId, ItemId.CraftProductCrate, 1, CraftProductCrates.Pack(item, amount, outputData, CraftingManager.StockKey(stock), num), cargoSlots, snaps, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!commitPlanResult2.Ok)
						{
							return (Snaps: snaps, ResultJson: "fail:" + commitPlanResult2.Reason);
						}
						snaps.AddRange(commitPlanResult2.Snaps);
					}
					if ((await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, cargoId, "vehicle", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).Sum((ItemLedger.SlotSnap row) => CraftProductCrates.Weight((ItemId)row.ItemId, row.Data, row.Count)) > cargoCapacity)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
					}
					if (stock is FractionData && NeptuneEvo.Chars.Repository.ItemsInfo[item].functionType == newItemType.Weapons && Manager.GovTags.ContainsKey(stock.Id))
					{
						await using MySqlCommand persistSerial = new MySqlCommand("UPDATE `fractions` SET `lastserial`=GREATEST(`lastserial`,@serial) WHERE `id`=@id", connection, transaction);
						persistSerial.Parameters.AddWithValue("@serial", lastSerial);
						persistSerial.Parameters.AddWithValue("@id", stock.Id);
						await persistSerial.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!result.Ok && !IsTerminalFailure(result.Error))
				{
					return false;
				}
				bool ok = result.Ok;
				string message = (result.Ok ? $"Создано: {NeptuneEvo.Chars.Repository.ItemsInfo[item].Name} ×{count}, ящиков: {(count + 500 - 1) / 500}" : ((result.Error == "insufficient_materials") ? "Недостаточно материалов в матовозке." : ((result.Error == "no_free_slot") ? "Недостаточно места в багажнике." : ((result.Error == "invalid_item_data") ? "Не удалось сохранить изготовленный предмет. Материалы не списаны." : "Крафт отменён: проверьте персонажа, доступ и положение матовозки."))));
				await CompleteAsync(ok, message).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		async Task CompleteAsync(bool success, string message)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!finalized)
				{
					finalized = true;
					PendingPlayers.Remove(uuid);
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character)
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						if (success && vehicle.Exists)
						{
							NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
						}
						if (success)
						{
							onSuccess();
						}
						CraftingManager.NotifyResult(player2, success, message);
					}
				}
			}, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCraftService.cs", 261).ConfigureAwait(continueOnCapturedContext: false);
		}
		bool SameCargo(ExtPlayer live)
		{
			if (FractionCraftLogistics.TryVehicle(live, out ExtVehicle vehicle2, out string dataId, out int maxSlots) && (object)vehicle2 == vehicle && dataId == cargoId && maxSlots == cargoSlots && vehicle.NumberPlate == cargoPlate)
			{
				return (VehicleManager.GetVehicleToNumber(cargoPlate)?.SqlId ?? 0) == cargoSqlId;
			}
			return false;
		}
	}

	private static async Task<ItemLedger.CommitPlanResult> ConsumeCargoAsync(MySqlConnection connection, MySqlTransaction transaction, string dataId, string type, int units, int maxSlots, int playerId, long generation, int uuid, int stock)
	{
		List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
		HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
		List<ItemLedger.SlotSnap> list = (from slotSnap in rows
			where !slotSnap.RamOnly && usable.Contains(slotSnap.AutoId) && MaterialSupplyRules.IsCargo((ItemId)slotSnap.ItemId) && MaterialSupplyRules.Type((ItemId)slotSnap.ItemId) == type
			orderby MaterialSupplyRules.IsCrate((ItemId)slotSnap.ItemId), slotSnap.AutoId
			select slotSnap).ToList();
		if (list.Sum((ItemLedger.SlotSnap slotSnap) => (long)slotSnap.Count * (long)MaterialSupplyRules.Units((ItemId)slotSnap.ItemId, slotSnap.Data)) < units)
		{
			return new ItemLedger.CommitPlanResult
			{
				Reason = "insufficient_materials"
			};
		}
		List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
		foreach (ItemLedger.SlotSnap row in list)
		{
			int scale = MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data);
			int count = (int)Math.Min(row.Count, ((long)units + (long)scale - 1) / scale);
			ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, transaction, dataId, "vehicle", row.SlotId, count).ConfigureAwait(continueOnCapturedContext: false);
			if (!ledgerResult.Ok)
			{
				return new ItemLedger.CommitPlanResult
				{
					Reason = "insufficient_materials"
				};
			}
			snaps.AddRange(ledgerResult.Snaps);
			await SupplyDeliveryLedger.CreditAsync(connection, transaction, row.Data ?? "", Math.Min(units, count * scale), stock).ConfigureAwait(continueOnCapturedContext: false);
			int num = count * scale - units;
			units = Math.Max(0, units - count * scale);
			if (num > 0)
			{
				ItemLedger.CommitPlanResult commitPlanResult = await CommitCargoAsync(connection, transaction, dataId, MaterialSupplyRules.Crate(type), 1, MaterialSupplyRules.PartialCrateData(num, row.Data), maxSlots, snaps, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
				if (!commitPlanResult.Ok)
				{
					return commitPlanResult;
				}
				snaps.AddRange(commitPlanResult.Snaps);
			}
			if (units == 0)
			{
				break;
			}
		}
		return new ItemLedger.CommitPlanResult
		{
			Ok = true,
			Snaps = snaps
		};
	}

	private static async Task<ItemLedger.CommitPlanResult> CommitCargoAsync(MySqlConnection connection, MySqlTransaction transaction, string dataId, ItemId item, int count, string data, int maxSlots, List<ItemLedger.MutationSnap> mutations, int playerId, long generation, int uuid, bool initializeFoodData = false)
	{
		List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
		HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
		HashSet<int> released = (from snap in mutations
			where snap.Deleted && snap.DataId == dataId && snap.Location == "vehicle"
			select snap.AutoId).ToHashSet();
		usable.UnionWith(from snap in mutations
			where !snap.Deleted && snap.DataId == dataId && snap.Location == "vehicle"
			select snap.AutoId);
		bool stack = !rows.Any((ItemLedger.SlotSnap row) => !released.Contains(row.AutoId) && !usable.Contains(row.AutoId) && InventorySlotPlanner.CanStackOnto((ItemId)row.ItemId, row.Data, row.Price, item, data, 0));
		return await ItemLedger.TryCommitPlanAsync(connection, transaction, dataId, "vehicle", item, count, data, maxSlots, stack, 0, initializeFoodData, released).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool CanCraft(ExtPlayer player, TableData stock, ItemId item)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && stock.IsOpenStock && stock.IsCraftEnabled && CraftingManager.CanAccessCraftStock(player, stock) && CraftingManager.CanCraftRecipe(player, stock, item) && ((stock is OrganizationData) ? MajesticCrafts.GetFamily() : MajesticCrafts.Get(stock.Id)).Any((CraftItem recipe) => recipe.ItemId == item && FractionCraftLogistics.Allows(player, item, recipe.MaterialType)))
		{
			return CraftingManager.IsAtCraftStock(player, CraftingManager.StockKey(stock));
		}
		return false;
	}

	private static ResourceSnapshot Snapshot(FractionData stock)
	{
		return new ResourceSnapshot
		{
			Weapons = Math.Max(0, stock.Materials),
			Medical = Math.Max(0, stock.MedKits),
			Technical = Math.Max(0, stock.TechnicalMaterials)
		};
	}

	private static int Merge(int current, int before, int after)
	{
		return (int)Math.Clamp((long)current + (long)after - before, 0L, 2147483647L);
	}

	private static void Finish(string key, OperationState state)
	{
		state.Completed = true;
		SemaphoreSlim? stockGate = state.StockGate;
		state.StockGate = null;
		((ICollection<KeyValuePair<string, OperationState>>)Operations).Remove(new KeyValuePair<string, OperationState>(key, state));
		stockGate?.Release();
	}

	private static async Task<ResourceSnapshot> ReadResourcesAsync(int fractionId, CancellationToken cancellationToken)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		ResourceSnapshot result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			ResourceSnapshot resourceSnapshot2;
			await using (MySqlCommand command = new MySqlCommand("SELECT `mats`,`medkits`,`technical_materials` FROM `fractions` WHERE `id`=@id", connection))
			{
				command.Parameters.AddWithValue("@id", fractionId);
				ResourceSnapshot resourceSnapshot;
				await using (MySqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (!(await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InvalidOperationException("fraction_missing");
					}
					resourceSnapshot = new ResourceSnapshot
					{
						Weapons = reader.GetInt32(0),
						Medical = reader.GetInt32(1),
						Technical = reader.GetInt32(2)
					};
				}
				resourceSnapshot2 = resourceSnapshot;
			}
			result = resourceSnapshot2;
		}
		return result;
	}
}
