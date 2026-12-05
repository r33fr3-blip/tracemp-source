using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Table.Stock;

public static class WarehouseInventoryView
{
	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	private static readonly nLog Log = new nLog("WarehouseInventoryView");

	private static TableData? Stock(ExtPlayer player, string bag)
	{
		if (!(bag == $"Fraction_{player.GetFractionId()}"))
		{
			if (!(bag == $"Organization_{player.GetOrganizationData()?.Id}"))
			{
				return null;
			}
			return player.GetOrganizationData();
		}
		return player.GetFractionData();
	}

	private static ExtVehicle? Vehicle(ExtPlayer player, string bag)
	{
		ExtVehicle extVehicle = player.GetSessionData()?.SelectData.SelectedVeh;
		if ((object)extVehicle == null || !extVehicle.Exists || !(bag == VehicleManager.GetVehicleToInventory(extVehicle.NumberPlate)))
		{
			return null;
		}
		return extVehicle;
	}

	private static JArray MaterialBalances(ExtPlayer player, TableData? stock)
	{
		JArray jArray = new JArray();
		if (!(stock is FractionData fractionData))
		{
			return jArray;
		}
		(string, int, int)[] array = new (string, int, int)[3]
		{
			("weapon", fractionData.Materials, -1),
			("medical", fractionData.MedKits, -2),
			("technical", fractionData.TechnicalMaterials, -3)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, int, int) tuple = array[i];
			ItemId itemId = MaterialSupplyRules.Resource(tuple.Item1);
			if (tuple.Item2 > 0 && MaterialSupplyRules.CanTakeMaterial(player, tuple.Item1))
			{
				jArray.Add(new JObject
				{
					["ItemId"] = (int)MaterialSupplyRules.Crate(tuple.Item1),
					["Count"] = ((long)tuple.Item2 + 499L) / 500,
					["MaterialUnits"] = tuple.Item2,
					["MaterialItemId"] = (int)itemId,
					["MaterialCargo"] = true,
					["MaterialBalance"] = true,
					["UnitWeight"] = 1,
					["SqlId"] = 0,
					["index"] = tuple.Item3,
					["RankForbid"] = !player.IsFractionAccess(RankToAccess.OpenWeaponStock, notify: false) || !GunStockAccessService.CanTakeItemId(player, stock, player.GetFractionMemberData()?.Rank ?? 0, itemId)
				});
			}
		}
		return jArray;
	}

	public static JObject Row(ExtPlayer player, string bag, JObject row)
	{
		TableData tableData = Stock(player, bag);
		ItemId valueOrDefault = (ItemId)row.Value<int?>("ItemId").GetValueOrDefault();
		string data = row.Value<string>("Data");
		CraftProductCrates.Contents contents = CraftProductCrates.Read(valueOrDefault, data);
		ItemId itemId = contents?.Item ?? valueOrDefault;
		if (MaterialSupplyRules.IsCargo(valueOrDefault))
		{
			row["MaterialCargo"] = true;
			row["MaterialItemId"] = (int)MaterialSupplyRules.Resource(MaterialSupplyRules.Type(valueOrDefault));
			row["MaterialUnits"] = (long)row.Value<int?>("Count").GetValueOrDefault() * (long)MaterialSupplyRules.Units(valueOrDefault, data);
			row["UnitWeight"] = CraftProductCrates.Weight(valueOrDefault, data, 1);
		}
		if (contents != null)
		{
			row["ContentsItemId"] = (int)contents.Item;
			row["ContentsAmount"] = contents.Amount;
			row["UnitWeight"] = CraftProductCrates.Weight(valueOrDefault, data, 1);
		}
		if (tableData == null)
		{
			return row;
		}
		bool flag = tableData is OrganizationData;
		byte memberRank = ((!flag) ? (player.GetFractionMemberData()?.Rank ?? 0) : (player.GetOrganizationMemberData()?.Rank ?? 0));
		string text = (MaterialSupplyRules.IsCargo(itemId) ? MaterialSupplyRules.Type(itemId) : null);
		bool flag2 = GunStockAccessService.CanTakeItemId(player, tableData, memberRank, itemId);
		if (!flag)
		{
			flag2 &= player.IsFractionAccess(RankToAccess.OpenWeaponStock, notify: false);
		}
		if (!flag && text != null)
		{
			flag2 &= MaterialSupplyRules.CanTakeMaterial(player, text);
		}
		row["MaterialCargo"] = text != null;
		row["RankForbid"] = !flag2;
		row["Hidden"] = !flag2 && text != null;
		row["MinRank"] = GunStockAccessService.GetMinRank(tableData, itemId.ToString());
		row["UnitWeight"] = CraftProductCrates.Weight(valueOrDefault, data, 1);
		return row;
	}

	public static string Slot(ExtPlayer player, string bag, string json)
	{
		Refresh(player, bag);
		if (Stock(player, bag) != null || !(Vehicle(player, bag) == null))
		{
			return Row(player, bag, JObject.Parse(json)).ToString(Formatting.None);
		}
		return json;
	}

	public static void Refresh(ExtPlayer player, string? bag)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || bag == null || sessionData.InventoryOtherLocationName != bag || (Stock(player, bag) == null && Vehicle(player, bag) == null))
		{
			return;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		int uuid = player.GetUUID();
		if (Pending.Count >= 2048 || !Pending.TryAdd(playerId, 0))
		{
			Pending.TryUpdate(playerId, 1, 0);
			return;
		}
		long revision = NeptuneEvo.Chars.Repository.ItemsData.GetRevision(bag);
		string location;
		if (bag.StartsWith("Fraction_", StringComparison.Ordinal))
		{
			location = "Fraction";
		}
		else
		{
			location = (bag.StartsWith("Organization_", StringComparison.Ordinal) ? "Organization" : "vehicle");
		}
		if (Trigger.SetDefaultTask(async (CancellationToken token) =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(token);
			CancellationToken ct = budget.Token;
			bool refreshed = false;
			try
			{
				_ = 7;
				try
				{
					List<ItemLedger.SlotSnap> rows;
					using (SqlExecutionScope.Enter(ct))
					{
						MysqlSettings mysqlSettings = Redage.SDK.Settings.ReadAsync("mainDB", new MysqlSettings());
						await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct).ConfigureAwait(continueOnCapturedContext: false);
						rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, location, includeInvalidSlots: true, includeRamOccupancy: false, forUpdate: false).ConfigureAwait(continueOnCapturedContext: false);
						(decimal Weight, long Weapon, long Medical, long Technical) stats = (Weight: await FamilyWarehouses.WeightAsync(connection, tx, rows, forUpdate: false).ConfigureAwait(continueOnCapturedContext: false), Weapon: Units("weapon"), Medical: Units("medical"), Technical: Units("technical"));
						await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && !(player2.GetSessionData()?.InventoryOtherLocationName != bag))
							{
								TableData tableData = Stock(player2, bag);
								if (tableData == null)
								{
									ExtVehicle extVehicle = Vehicle(player2, bag);
									if ((object)extVehicle != null)
									{
										Trigger.ClientEvent(player2, "client.warehouse.summary", JsonConvert.SerializeObject(new
										{
											Bag = bag,
											Weight = stats.Weight,
											Capacity = ((MaterialSupplyRules.VehicleCapacity(extVehicle) > 0) ? MaterialSupplyRules.CargoCapacity(extVehicle) : ((decimal)vMain.GetMaxSlots(extVehicle)))
										}));
									}
								}
								else
								{
									FractionData fractionData = tableData as FractionData;
									long value2 = stats.Weapon + tableData.Materials;
									long value3 = stats.Medical + tableData.MedKits;
									long value4 = stats.Technical + (fractionData?.TechnicalMaterials ?? 0);
									Trigger.ClientEvent(player2, "client.warehouse.summary", JsonConvert.SerializeObject(new
									{
										Bag = bag,
										Money = tableData.Money,
										CanTakeMoney = ((fractionData != null) ? player2.IsFractionAccess(RankToAccess.TakeMoney, notify: false) : FamilyWarehouses.CanAccess(player2)),
										Weight = stats.Weight + Math.Ceiling((decimal)tableData.Materials / 500m) + Math.Ceiling((decimal)tableData.MedKits / 500m) + Math.Ceiling((decimal)(fractionData?.TechnicalMaterials ?? 0) / 500m),
										MaterialBalances = MaterialBalances(player2, tableData),
										Weapon = ((fractionData == null || MaterialSupplyRules.CanTakeMaterial(player2, "weapon")) ? new long?(value2) : ((long?)null)),
										Medical = ((fractionData == null || MaterialSupplyRules.CanTakeMaterial(player2, "medical")) ? new long?(value3) : ((long?)null)),
										Technical = ((fractionData == null || MaterialSupplyRules.CanTakeMaterial(player2, "technical")) ? new long?(value4) : ((long?)null))
									}));
								}
							}
						}, ct, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Stock\\WarehouseInventoryView.cs", 133).ConfigureAwait(continueOnCapturedContext: false);
						refreshed = true;
					}
					long Units(string type)
					{
						return rows.Where((ItemLedger.SlotSnap row) => MaterialSupplyRules.IsCargo(CraftProductCrates.Item(row)) && MaterialSupplyRules.Type(CraftProductCrates.Item(row)) == type).Sum((ItemLedger.SlotSnap row) => (long)CraftProductCrates.Amount(row) * (long)MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data));
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Warehouse summary failed: {arg}");
				}
			}
			finally
			{
				Pending.TryRemove(playerId, out var requestedAgain);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						string text = player2.GetSessionData()?.InventoryOtherLocationName;
						if (text != null && (requestedAgain != 0 || (refreshed && (text != bag || NeptuneEvo.Chars.Repository.ItemsData.GetRevision(bag) != revision))))
						{
							Refresh(player2, text);
						}
					}
				}, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Stock\\WarehouseInventoryView.cs", 172).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Refresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Stock\\WarehouseInventoryView.cs", 114) != TaskQueueAdmitResult.Accepted)
		{
			Pending.TryRemove(playerId, out var _);
		}
	}

	public static string Decorate(ExtPlayer player, string bag, string json)
	{
		TableData tableData = Stock(player, bag);
		ExtVehicle extVehicle = Vehicle(player, bag);
		if (tableData == null && extVehicle == null)
		{
			return json;
		}
		Refresh(player, bag);
		JArray jArray = JArray.Parse(json);
		foreach (JObject item in jArray.OfType<JObject>())
		{
			Row(player, bag, item);
		}
		OrganizationData organizationData = tableData as OrganizationData;
		JArray items = jArray;
		string bag2 = bag;
		string? title = tableData?.Name ?? "Багажник";
		bool treasury = tableData != null;
		long money = tableData?.Money ?? 0;
		JArray materialBalances = MaterialBalances(player, tableData);
		bool canTakeMoney = tableData != null && ((organizationData == null) ? player.IsFractionAccess(RankToAccess.TakeMoney, notify: false) : FamilyWarehouses.CanAccess(player));
		decimal? capacity;
		if (extVehicle != null)
		{
			capacity = ((MaterialSupplyRules.VehicleCapacity(extVehicle) > 0) ? MaterialSupplyRules.CargoCapacity(extVehicle) : ((decimal)vMain.GetMaxSlots(extVehicle)));
		}
		else
		{
			capacity = ((organizationData != null) ? new decimal?(FamilyWarehouseConfig.FromSlot(organizationData.WarehouseSlot)?.Capacity ?? 0) : ((decimal?)null));
		}
		return JsonConvert.SerializeObject(new
		{
			Items = items,
			Warehouse = new
			{
				Bag = bag2,
				Title = title,
				Treasury = treasury,
				Money = money,
				MaterialBalances = materialBalances,
				CanTakeMoney = canTakeMoney,
				Capacity = capacity
			}
		});
	}

	public static bool TryRefreshItems(ExtPlayer player, string bag, int maxSlots)
	{
		if (player.GetSessionData()?.InventoryOtherLocationName != bag || (Stock(player, bag) == null && Vehicle(player, bag) == null))
		{
			return false;
		}
		bool flag = bag.StartsWith("Organization_", StringComparison.Ordinal);
		ExtVehicle extVehicle = Vehicle(player, bag);
		string text;
		if (extVehicle != null)
		{
			text = "vehicle";
		}
		else
		{
			text = (flag ? "Organization" : "Fraction");
		}
		Tuple<string, int> tuple = NeptuneEvo.Chars.Repository.ClientEventLoadItemsData(bag, text, maxSlots, player.GetCharacterData());
		ClientEvents.client_inventory_InitOtherData(player, (extVehicle != null) ? 1 : (flag ? 6 : 5), bag.Substring(text.Length + 1), Decorate(player, bag, tuple.Item1), maxSlots, "", (object)extVehicle != null && extVehicle.GetVehicleLocalData()?.Fraction == 14, false, true);
		return true;
	}
}
