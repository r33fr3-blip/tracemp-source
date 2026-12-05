using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Crafting.Classes;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Logs;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Weapons;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Crafting;

public class CraftingManager
{
	private static readonly nLog Log = new nLog("CraftingManager");

	public static void OnStart()
	{
		CraftAttachmentService.OnStart();
		FractionCraftLogistics.Initialize();
		QuickSetPoints.Initialize();
		Config.CRAFTING_TABLES.Where((CraftingTable x) => !MajesticCrafts.Applies((int)x.FractionId)).ToList().ForEach((CraftingTable x) =>
		{
			x.GTAElements();
		});
	}

	public static void OnInteraction(ExtPlayer player, int fractionId, bool isOrg = false)
	{
		if (!isOrg && (fractionId >= 1000 || MajesticCrafts.Applies(fractionId)))
		{
			ExtPlayer player2 = player;
			int fractionId2;
			if (fractionId >= 1000 && FractionCraftLogistics.Audience(player) == "family")
			{
				fractionId2 = -(player.GetOrganizationData()?.Id ?? 0);
			}
			else
			{
				fractionId2 = ((fractionId >= 1000) ? player.GetFractionId() : fractionId);
			}
			OpenMajesticCraft(player2, fractionId2);
			return;
		}
		try
		{
			if (isOrg)
			{
				CraftingTable.Interaction(player, fractionId);
				return;
			}
			Config.CRAFTING_TABLES.Find((CraftingTable x) => x.FractionId == (NeptuneEvo.Fractions.Models.Fractions)fractionId)?.Interaction(player);
		}
		catch (Exception ex)
		{
			Log.Write("OnInteraction: " + ex.ToString());
		}
	}

	public static void Craft(ExtPlayer player, int index, int qty = 1)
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
					Craft(player2, index, qty);
				}
			}, "Craft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 70);
			return;
		}
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && player.GetSessionData()?.CraftingFractionId == -organizationData.Id)
			{
				StartMajesticCraft(player, organizationData, (ItemId)index, qty);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && MajesticCrafts.Applies(fractionData.Id) && (player.GetSessionData()?.CraftingFractionId == fractionData.Id || MajesticCrafts.Get(fractionData.Id).Any((CraftItem recipe) => recipe.ItemId == (ItemId)index)))
			{
				StartMajesticCraft(player, fractionData, (ItemId)index, qty);
				return;
			}
			ExtColShapeData colShapeData = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.FractionCrafting);
			if (colShapeData == null)
			{
				colShapeData = player.ColShapesData?.Find((ExtColShapeData x) => x.ColShapeId == ColShapeEnums.Organizations && x.Index == 1);
				if (colShapeData != null)
				{
					OrganizationData organizationData2 = player.GetOrganizationData();
					if (organizationData2 != null)
					{
						CraftingTable.Craft(player, index, organizationData2.Id, qty);
					}
				}
			}
			else
			{
				Config.CRAFTING_TABLES.Find((CraftingTable x) => x.FractionId == (NeptuneEvo.Fractions.Models.Fractions)colShapeData.Index)?.Craft(player, index, qty);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Craft: " + ex.ToString());
			NotifyResult(player, success: false, "Не удалось выполнить крафт.");
		}
	}

	public static bool IsAtCraftStock(ExtPlayer player, int fractionId)
	{
		return FractionCraftLogistics.IsAtPoint(player, fractionId);
	}

	public static bool IsAtWarehouseStock(ExtPlayer player, int fractionId)
	{
		if (!Trigger.IsOnMainThread || !Main.SafeEntityExists(player) || player.Dimension != 0 || player.GetFractionId() != fractionId || !MajesticCrafts.Applies(fractionId))
		{
			return false;
		}
		Vector3 position = player.Position;
		if (Stocks.stockCoords.TryGetValue(fractionId, out Vector3 value) && position.DistanceTo(value) < 5f)
		{
			return true;
		}
		if (Stocks.matsCoords.TryGetValue(fractionId, out Vector3 value2) && position.DistanceTo(value2) < 5f)
		{
			return true;
		}
		CraftingTable craftingTable = Config.CRAFTING_TABLES.Find((CraftingTable x) => x.FractionId == (NeptuneEvo.Fractions.Models.Fractions)fractionId);
		if (craftingTable != null && position.DistanceTo(craftingTable.Position) < 3f)
		{
			return true;
		}
		return fractionId switch
		{
			7 => position.DistanceTo(Police.GunsPosition) < 5f || position.DistanceTo(Police.StockNpcPosition) < 5f, 
			18 => position.DistanceTo(Sheriff.FirstGunsPosition) < 5f, 
			9 => position.DistanceTo(Fbi.fbiCheckpoints[10]) < 5f || position.DistanceTo(Fbi.fbiCheckpoints[6]) < 5f, 
			6 => position.DistanceTo(Cityhall.GiveGunPosition) < 5f, 
			14 => position.DistanceTo(Army.ArmyCheckpoints[0]) < 5f, 
			8 => position.DistanceTo(Ems.emsCheckpoints[3]) < 5f, 
			15 => position.DistanceTo(LsNewsSystem.LSNewsCoords[1]) < 5f, 
			3 => position.DistanceTo(new Vector3(962.1418, -1834.0879, 31.302422)) < 3f, 
			5 => position.DistanceTo(new Vector3(505.49078, -1353.7, 29.48957)) < 3f, 
			4 => position.DistanceTo(new Vector3(1036.9613, -2540.4788, 31.993164)) < 3f, 
			2 => position.DistanceTo(new Vector3(-95.1885, -1801.0774, 28.994259)) < 3f, 
			1 => position.DistanceTo(new Vector3(-260.27975, -1520.428, 31.560513)) < 3f, 
			_ => false, 
		};
	}

	public static bool CanAccessCraftStock(ExtPlayer player, TableData stock)
	{
		if (stock is OrganizationData organizationData)
		{
			if (player.GetOrganizationData() == organizationData && organizationData.Stock && player.IsOrganizationAccess(RankToAccess.TakeStock, notify: false))
			{
				return player.IsOrganizationAccess(RankToAccess.OpenCraft, notify: false);
			}
			return false;
		}
		if (player.GetFractionData() != stock || !MajesticCrafts.Applies(stock.Id))
		{
			return false;
		}
		if (stock.Id == 9 && player.Position.DistanceTo(Fbi.fbiCheckpoints[6]) < 5f)
		{
			if ((stock as FractionData).IsOpenGunStock)
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.WorkData.OnDuty)
				{
					goto IL_0098;
				}
			}
			return false;
		}
		goto IL_0098;
		IL_0098:
		switch (stock.Id)
		{
		case 6:
		case 7:
		case 9:
		case 14:
		case 18:
			return player.IsFractionAccess(RankToAccess.OpenWeaponStock, notify: false);
		case 8:
		case 15:
			return player.GetFractionMemberData() != null;
		default:
			return player.IsFractionAccess(RankToAccess.TakeStock, notify: false);
		}
	}

	private static string BuildMajesticPayload(ExtPlayer player, TableData stock)
	{
		return EventJson.Of(new
		{
			items = (from recipe in Recipes(stock)
				where FractionCraftLogistics.Allows(player, recipe.ItemId, recipe.MaterialType) && CanCraftRecipe(player, stock, recipe.ItemId)
				select new
				{
					ItemId = recipe.ItemId,
					Name = (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(recipe.ItemId, out ItemsInfo value) ? value.Name : recipe.Name),
					Cost = recipe.Cost,
					MaterialType = recipe.MaterialType,
					Count = recipe.Count,
					Weight = FactionItemWeight.Get(recipe.ItemId),
					MaxCount = GetCraftMax(player, recipe)
				}).ToArray(),
			balances = new
			{
				weapon = FractionCraftLogistics.Materials(player, "weapon"),
				medical = FractionCraftLogistics.Materials(player, "medical"),
				technical = FractionCraftLogistics.Materials(player, "technical")
			},
			stableIds = true,
			cargoWeight = FractionCraftLogistics.CargoWeight(player),
			cargoCapacity = FractionCraftLogistics.Capacity(player)
		});
	}

	private static int GetCraftMax(ExtPlayer player, CraftItem recipe)
	{
		int num = FractionCraftLogistics.Materials(player, recipe.MaterialType);
		if (!FractionCraftLogistics.TryVehicle(player, out ExtVehicle _, out string _, out int maxSlots))
		{
			return 0;
		}
		int val = Math.Min(99999, maxSlots * 500);
		decimal num2 = FactionItemWeight.Get(recipe.ItemId) - (decimal)recipe.Cost / 500m;
		if (num2 > 0m)
		{
			val = Math.Min(val, (int)Math.Max(0m, decimal.Floor((FractionCraftLogistics.Capacity(player) - FractionCraftLogistics.CargoWeight(player)) / num2)));
		}
		return Math.Max(0, Math.Min(val, num / recipe.Cost));
	}

	public static void NotifyResult(ExtPlayer player, bool success, string message)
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
					NotifyResult(player2, success, message);
				}
			}, "NotifyResult", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 205);
		}
		else if (Main.SafeEntityExists(player))
		{
			TableData tableData = CurrentStock(player, player.GetSessionData()?.CraftingFractionId ?? 0);
			string a = ((tableData != null && IsAtCraftStock(player, StockKey(tableData)) && FractionCraftLogistics.TryVehicle(player, out ExtVehicle _, out string dataId, out int _) && NeptuneEvo.Chars.Repository.IsLocationReady(dataId)) ? BuildMajesticPayload(player, tableData) : string.Empty);
			ClientEvents.client_fractions_crafting_result(player, success, message, a);
			if (!string.IsNullOrEmpty(message))
			{
				Notify.Send(player, (!success) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, message, 3000);
			}
		}
	}

	public static void OpenMajesticCraft(ExtPlayer player, int fractionId)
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
					OpenMajesticCraft(player2, fractionId);
				}
			}, "OpenMajesticCraft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 229);
			return;
		}
		TableData tableData = CurrentStock(player, fractionId);
		SessionData sessionData = player.GetSessionData();
		if (tableData != null && StockKey(tableData) == fractionId && sessionData != null)
		{
			string text;
			if (IsAtCraftStock(player, fractionId))
			{
				if (tableData.IsCraftEnabled)
				{
					if (tableData.IsOpenStock)
					{
						if (CanAccessCraftStock(player, tableData))
						{
							if (sessionData.DeathData.InDeath)
							{
								text = "Крафт недоступен во время смерти.";
							}
							else
							{
								text = (sessionData.CuffedData.Cuffed ? "Крафт недоступен в наручниках." : string.Empty);
							}
						}
						else
						{
							text = "Нет доступа к крафту на складе.";
						}
					}
					else
					{
						text = "Склад закрыт.";
					}
				}
				else
				{
					text = "Крафт отключён руководством.";
				}
			}
			else
			{
				text = "Подъедьте к точке крафта за рулём грузового транспорта своей фракции или семьи.";
			}
			if (!string.IsNullOrEmpty(text))
			{
				NotifyResult(player, success: false, text);
			}
			else if (EnsureCraftCargoLoaded(player, (ExtPlayer live) =>
			{
				OpenMajesticCraft(live, fractionId);
			}))
			{
				ClientEvents.client_fractions_crafting_open(player, FractionCraftLogistics.Title(player), BuildMajesticPayload(player, tableData));
				sessionData.CraftingFractionId = StockKey(tableData);
			}
		}
	}

	private static bool EnsureCraftCargoLoaded(ExtPlayer player, Action<ExtPlayer> onReady)
	{
		if (!FractionCraftLogistics.TryVehicle(player, out ExtVehicle sourceVehicle, out string cargoId, out int _))
		{
			NotifyResult(player, success: false, "Подъедьте к точке крафта за рулём грузового транспорта своей фракции или семьи.");
			return false;
		}
		if (NeptuneEvo.Chars.Repository.IsLocationReady(cargoId))
		{
			NeptuneEvo.Chars.Repository.ItemsData.Touch(cargoId);
			return true;
		}
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int uuid = player.GetUUID();
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool loaded = await LocationHydrationFlight.EnsureAsync(cargoId, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(cargoId)).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					if (!FractionCraftLogistics.TryVehicle(player2, out ExtVehicle vehicle, out string dataId, out int _) || (object)vehicle != sourceVehicle || dataId != cargoId)
					{
						NotifyResult(player2, success: false, "Крафт отменён: транспорт или положение изменились.");
					}
					else if (loaded)
					{
						onReady(player2);
					}
					else
					{
						NotifyResult(player2, success: false, "Багажник временно недоступен. Повторите позже.");
					}
				}
			}, ct, "EnsureCraftCargoLoaded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 274).ConfigureAwait(continueOnCapturedContext: false);
		}, playerId, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "EnsureCraftCargoLoaded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 270) != TaskQueueAdmitResult.Accepted)
		{
			NotifyResult(player, success: false, "Очередь занята. Повторите позже.");
		}
		return false;
	}

	public static void StartMajesticCraft(ExtPlayer player, TableData stock, ItemId itemId, int qty)
	{
		if (!Trigger.IsOnMainThread)
		{
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int queuedUuid = player.GetUUID();
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == queuedUuid && CurrentStock(player2, StockKey(stock)) == stock)
				{
					StartMajesticCraft(player2, stock, itemId, qty);
				}
			}, "StartMajesticCraft", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftingManager.cs", 296);
			return;
		}
		CraftItem craftItem = Recipes(stock).FirstOrDefault((CraftItem item) => item.ItemId == itemId);
		SessionData sessionData = player.GetSessionData();
		if (craftItem == null || !FractionCraftLogistics.Allows(player, itemId, craftItem.MaterialType) || sessionData == null || CurrentStock(player, StockKey(stock)) != stock || !IsAtCraftStock(player, StockKey(stock)) || !stock.IsOpenStock || !stock.IsCraftEnabled || sessionData.DeathData.InDeath || sessionData.CuffedData.Cuffed || !CanAccessCraftStock(player, stock) || !CanCraftRecipe(player, stock, itemId))
		{
			NotifyResult(player, success: false, "Крафт этого предмета здесь недоступен.");
		}
		else
		{
			if (!EnsureCraftCargoLoaded(player, (ExtPlayer live) =>
			{
				StartMajesticCraft(live, stock, itemId, qty);
			}))
			{
				return;
			}
			if (qty < 1 || qty > GetCraftMax(player, craftItem))
			{
				NotifyResult(player, success: false, "Недостаточно материалов или неверное количество.");
				return;
			}
			int uuid = player.GetUUID();
			string playerName = player.GetName();
			byte memberRank = player.GetOrganizationMemberData()?.Rank ?? 0;
			string data = craftItem.Data ?? string.Empty;
			if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value) && value.functionType == newItemType.Weapons)
			{
				data = WeaponRepository.GetSerial(isFraction: true, stock.Id, stock is OrganizationData, qty);
			}
			else if (BodyArmorCatalog.IsBodyArmor(itemId))
			{
				int maxArmor = BodyArmorCatalog.GetMaxArmor(itemId);
				data = ((stock is FractionData && Manager.GovTags.ContainsKey(stock.Id)) ? BodyArmorSerial.ForFractionWarehouse(stock.Id, maxArmor, maxArmor) : BodyArmorSerial.BlackMarket(maxArmor, maxArmor));
			}
			int num = checked(craftItem.Cost * qty);
			FractionCraftService.Start(player, stock, itemId, qty, data, (craftItem.MaterialType == "weapon") ? num : 0, (craftItem.MaterialType == "medical") ? num : 0, (craftItem.MaterialType == "technical") ? num : 0, () =>
			{
				if (stock is FractionData)
				{
					GameLog.Stock(stock.Id, uuid, playerName, $"{itemId}({data})", qty, "out");
				}
				else
				{
					NeptuneEvo.Table.Logs.Repository.AddMemberLog(TableSideKind.Organization, stock.Id, playerName, uuid, memberRank, 12, $"Скрафтил {itemId} x{qty}");
				}
			});
		}
	}

	public static int StockKey(TableData stock)
	{
		if (!(stock is OrganizationData))
		{
			return stock.Id;
		}
		return -stock.Id;
	}

	private static TableData? CurrentStock(ExtPlayer player, int key)
	{
		if (key >= 0)
		{
			return player.GetFractionData();
		}
		return player.GetOrganizationData();
	}

	private static IReadOnlyList<CraftItem> Recipes(TableData stock)
	{
		if (!(stock is OrganizationData))
		{
			return MajesticCrafts.Get(stock.Id);
		}
		return MajesticCrafts.GetFamily();
	}

	public static bool CanCraftRecipe(ExtPlayer player, TableData stock, ItemId item)
	{
		byte? b = ((!(stock is OrganizationData)) ? player.GetFractionMemberData()?.Rank : player.GetOrganizationMemberData()?.Rank);
		if (b.HasValue && (!(stock is OrganizationData stock2) || MajesticCrafts.HasFamilyScheme(stock2, item)))
		{
			return CraftAccessService.CanCraftItem(player, stock, b.Value, item.ToString());
		}
		return false;
	}
}
