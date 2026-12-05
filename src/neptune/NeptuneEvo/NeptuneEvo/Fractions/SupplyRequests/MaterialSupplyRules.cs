using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class MaterialSupplyRules
{
	public const int CrateSize = 500;

	public const int MinOrderAmount = 500;

	public const int MaxOrderAmount = 50000;

	public const int OrderStep = 500;

	public const string CarryLocation = "carry";

	private static readonly Dictionary<uint, int> MaterialCapacities = new Dictionary<uint, int>
	{
		{
			NAPI.Util.GetHashKey("barracks"),
			30000
		},
		{
			NAPI.Util.GetHashKey("barracks3"),
			30000
		},
		{
			NAPI.Util.GetHashKey("speedo"),
			20000
		},
		{
			NAPI.Util.GetHashKey("bobcatxl"),
			10000
		},
		{
			NAPI.Util.GetHashKey("gburrito"),
			20000
		},
		{
			NAPI.Util.GetHashKey("gburrito2"),
			20000
		},
		{
			NAPI.Util.GetHashKey("bcat"),
			20000
		},
		{
			NAPI.Util.GetHashKey("brickade"),
			10000
		},
		{
			NAPI.Util.GetHashKey("youga"),
			860
		},
		{
			NAPI.Util.GetHashKey("burrito3"),
			860
		},
		{
			NAPI.Util.GetHashKey("terbyte"),
			50000
		},
		{
			NAPI.Util.GetHashKey("nspeedo"),
			1100
		},
		{
			NAPI.Util.GetHashKey("benson"),
			2100
		},
		{
			NAPI.Util.GetHashKey("pounder"),
			2200
		},
		{
			NAPI.Util.GetHashKey("mule"),
			1750
		},
		{
			NAPI.Util.GetHashKey("flatbed"),
			500
		},
		{
			NAPI.Util.GetHashKey("msprinter"),
			1800
		},
		{
			NAPI.Util.GetHashKey("f150"),
			1750
		},
		{
			NAPI.Util.GetHashKey("contender"),
			950
		},
		{
			NAPI.Util.GetHashKey("guardian"),
			20000
		},
		{
			NAPI.Util.GetHashKey("avenger"),
			50000
		},
		{
			NAPI.Util.GetHashKey("avenger2"),
			15000
		},
		{
			NAPI.Util.GetHashKey("titan"),
			100000
		},
		{
			NAPI.Util.GetHashKey("cargobob"),
			35000
		}
	};

	public static bool IsValidAmount(int amount)
	{
		if (amount >= 500 && amount <= 50000)
		{
			return amount % 500 == 0;
		}
		return false;
	}

	public static int SupplyActor(ExtPlayer player)
	{
		if (!IsMajesticFraction(player.GetFractionId()))
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.Status || (!organizationData.CrimeOptions && !MaterialPerks.HasMansion(organizationData) && !MaterialPerks.Has(organizationData.Id, "interceptionOfTransport") && !MaterialPerks.Has(organizationData.Id, "attackOnTheArmy")))
			{
				return 0;
			}
			return -organizationData.Id;
		}
		return player.GetFractionId();
	}

	public static bool CanParticipate(ExtPlayer player)
	{
		int num = SupplyActor(player);
		if (num != 0)
		{
			if (num <= 0)
			{
				return player.IsOrganizationAccess(RankToAccess.OrgCrime, notify: false);
			}
			return player.IsFractionAccess(RankToAccess.SupplyParticipant, notify: false);
		}
		return false;
	}

	public static bool CanStore(ItemId item, string dataId, string location)
	{
		if (IsCargo(item) && (!dataId.StartsWith("vehicle_", StringComparison.Ordinal) || !(location == "vehicle")) && (!dataId.StartsWith("Fraction_", StringComparison.Ordinal) || !(location == "Fraction")) && (!dataId.StartsWith("Organization_", StringComparison.Ordinal) || !(location == "Organization")) && (!IsCrate(item) || !dataId.StartsWith("char_", StringComparison.Ordinal) || !(location == "carry")))
		{
			if (IsCrate(item) && location == "ground")
			{
				if (!dataId.StartsWith("drop_", StringComparison.Ordinal))
				{
					return dataId.StartsWith("dp", StringComparison.Ordinal);
				}
				return true;
			}
			return false;
		}
		return true;
	}

	public static void ValidateDestination(ItemId item, string dataId, string location)
	{
		if (!CanStore(item, dataId, location))
		{
			throw new InventoryPlanFailedException("invalid_item", "Materials can only be transported as cargo or carried crates");
		}
	}

	public static Vector3 LoadingPoint(string type)
	{
		if (!(type == "weapon"))
		{
			if (!(type == "medical"))
			{
				return new Vector3(134.31, -3217.89, 5.85);
			}
			return new Vector3(-111.1253, -2385.9033, 5.9934);
		}
		return new Vector3(3121.21, -4796.9, 15.26);
	}

	public static bool IsAircraft(uint model)
	{
		if (model != 1981688531 && model != 4244420235u && model != 2176659152u)
		{
			return model == 408970549;
		}
		return true;
	}

	public static int VehicleCapacity(ExtVehicle vehicle)
	{
		int num = FamilyMaterialVehicles.Capacity(vehicle);
		if (num <= 0)
		{
			if (!MaterialCapacities.TryGetValue(vehicle.Model, out var value))
			{
				return 0;
			}
			return value;
		}
		return num;
	}

	public static decimal CargoCapacity(ExtVehicle vehicle)
	{
		return (decimal)VehicleCapacity(vehicle) * 0.1m;
	}

	public static float LoadingDistance(ExtVehicle vehicle)
	{
		if (vehicle.Model != 1981688531)
		{
			if (vehicle.Model != 4244420235u)
			{
				if (!IsAircraft(vehicle.Model))
				{
					return 5f;
				}
				return 15f;
			}
			return 8f;
		}
		return 15f;
	}

	private static string? Receipt(string? data)
	{
		if (data == null || !data.StartsWith("FMAT:", StringComparison.Ordinal))
		{
			return data;
		}
		return data.Substring(data.IndexOf('|') + 1);
	}

	public static int RequestId(string? data)
	{
		string text = Receipt(data);
		if (text == null || (!text.StartsWith("FARMY:A", StringComparison.Ordinal) && !text.StartsWith("FARMY:R", StringComparison.Ordinal)) || !int.TryParse(text.Substring(7), NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			return 0;
		}
		return result;
	}

	public static bool IsAirCargo(string? data)
	{
		return Receipt(data)?.StartsWith("FARMY:A", StringComparison.Ordinal) ?? false;
	}

	public static int AirRequest(string? data)
	{
		if (!IsAirCargo(data))
		{
			return 0;
		}
		return RequestId(data);
	}

	public static bool CanDeliver(string? data, int stockId)
	{
		if (IsAirCargo(data))
		{
			return stockId == 14;
		}
		return true;
	}

	public static string AirCargoData(int units, string? data)
	{
		return PartialCrateData(units, $"FARMY:A{RequestId(data)}");
	}

	public static string PartialCrateData(int units, string? data)
	{
		return $"FMAT:{units}" + ((RequestId(data) > 0 || IsAirCargo(data)) ? ("|" + Receipt(data)) : "");
	}

	public static bool CanLoad(ExtVehicle vehicle, ItemId item, string? data, int actorFraction)
	{
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.IsDeath || MaterialCargoStore.IsCargoUnavailable(vehicle))
		{
			return false;
		}
		if (IsAircraft(vehicle.Model))
		{
			if (actorFraction == 14 && vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == actorFraction && Type(item) == "weapon")
			{
				return IsAirCargo(data);
			}
			return false;
		}
		if (MaterialCargoTransfer.IsTransport(vehicle) && (vehicleLocalData.CanMats || vehicleLocalData.Access == VehicleAccess.Organization || (vehicleLocalData.CanMedKits && Type(item) == "medical")))
		{
			return !IsAirCargo(data);
		}
		return false;
	}

	public static bool CanUnload(ExtVehicle vehicle, int stockId)
	{
		if (IsAircraft(vehicle.Model))
		{
			if (stockId == 14)
			{
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Fraction)
				{
					return vehicleLocalData.Fraction == 14;
				}
				return false;
			}
			return false;
		}
		return true;
	}

	public static bool AtStock(ExtPlayer player, ExtVehicle vehicle, int stockId)
	{
		if (player.Dimension == 0 && vehicle.Dimension == 0 && Stocks.matsCoords.TryGetValue(stockId, out Vector3 value) && player.Position.DistanceTo(value) <= (IsAircraft(vehicle.Model) ? 20f : 10f))
		{
			if (IsAircraft(vehicle.Model))
			{
				return Math.Abs(player.Position.Z - value.Z) <= 4f;
			}
			return true;
		}
		return false;
	}

	public static bool ValidateInventoryMove(ExtPlayer player, string? source, string? destination, InventoryItemData item, InventoryItemData target, int expectedSqlId = 0)
	{
		if (MaterialCargoStore.IsCargoUnavailable(source) || MaterialCargoStore.IsCargoUnavailable(destination))
		{
			return false;
		}
		if (!IsCargo(item.ItemId) && !IsCargo(target.ItemId))
		{
			return true;
		}
		if (expectedSqlId > 0 && item.SqlId != expectedSqlId)
		{
			return false;
		}
		if (IsCargo(item.ItemId) && destination == $"char_{player.GetUUID()}" && source != null && MaterialCarryService.WithdrawInventory(player, source, item))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Материалы нельзя перемещать через инвентарь. Переносите ящики в руках и загружайте транспорт через E.", 5000);
		return false;
	}

	public static bool IsMajesticFraction(int fractionId)
	{
		if ((fractionId < 1 || fractionId > 9) && fractionId != 14 && fractionId != 15)
		{
			return fractionId == 18;
		}
		return true;
	}

	public static bool IsGang(int fractionId)
	{
		if (fractionId >= 1)
		{
			return fractionId <= 5;
		}
		return false;
	}

	public static long StoredUnits(int fractionId, string type)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw($"Fraction_{fractionId}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("Fraction", out var value2))
		{
			return 0L;
		}
		return value2.Values.Where((InventoryItemData item) => IsCargo(item.ItemId) && Type(item.ItemId) == type).Sum((InventoryItemData item) => (long)item.Count * (long)Units(item.ItemId, item.Data));
	}

	public static bool CanTakeMaterial(ExtPlayer player, string type)
	{
		ExtPlayer player2 = player;
		RankToAccess command;
		if (type == "weapon")
		{
			command = RankToAccess.TakeMats;
		}
		else
		{
			command = ((type == "medical") ? RankToAccess.TakeMedkits : RankToAccess.TakeStock);
		}
		return player2.IsFractionAccess(command, notify: false);
	}

	public static bool AtFamilyWarehouse(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null || !organizationData.Status || !organizationData.Stock || player.Dimension != 0)
		{
			return false;
		}
		if (organizationData.WarehouseSlot > 0)
		{
			return FamilyWarehouses.AtCargo(player);
		}
		return false;
	}

	public static bool IsType(string? type)
	{
		if (!(type == "weapon") && !(type == "medical"))
		{
			return type == "technical";
		}
		return true;
	}

	public static string NormalizeType(string? type)
	{
		if (!string.IsNullOrWhiteSpace(type))
		{
			return type.Trim().ToLowerInvariant();
		}
		return "weapon";
	}

	public static int UnitPrice(string type)
	{
		if (!(type == "technical"))
		{
			if (!(type == "medical"))
			{
				return 100;
			}
			return 50;
		}
		return 25;
	}

	public static string Label(string type)
	{
		if (!(type == "technical"))
		{
			if (!(type == "medical"))
			{
				return "Оружейные материалы";
			}
			return "Медицинские материалы";
		}
		return "Технические материалы";
	}

	public static ItemId Resource(string type)
	{
		if (!(type == "technical"))
		{
			if (!(type == "medical"))
			{
				return ItemId.Material;
			}
			return ItemId.MedicalMaterial;
		}
		return ItemId.TechnicalMaterial;
	}

	public static ItemId Crate(string type)
	{
		if (!(type == "technical"))
		{
			if (!(type == "medical"))
			{
				return ItemId.WeaponMaterialCrate;
			}
			return ItemId.MedicalMaterialCrate;
		}
		return ItemId.TechnicalMaterialCrate;
	}

	public static bool IsResource(ItemId item)
	{
		if (item != ItemId.Material && item != ItemId.MedicalMaterial)
		{
			return item == ItemId.TechnicalMaterial;
		}
		return true;
	}

	public static bool IsCargo(ItemId item)
	{
		if (!IsResource(item))
		{
			return IsCrate(item);
		}
		return true;
	}

	public static int Units(ItemId item, string? data)
	{
		if (IsCrate(item))
		{
			if (data == null || !data.StartsWith("FMAT:", StringComparison.Ordinal) || !int.TryParse(data.Substring(5).Split('|')[0], NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result <= 0 || result > 500)
			{
				return 500;
			}
			return result;
		}
		return 1;
	}

	public static bool IsCrate(ItemId item)
	{
		if (item != ItemId.WeaponMaterialCrate && item != ItemId.MedicalMaterialCrate)
		{
			return item == ItemId.TechnicalMaterialCrate;
		}
		return true;
	}

	public static string Type(ItemId item)
	{
		switch (item)
		{
		default:
			return "weapon";
		case ItemId.MedicalMaterial:
		case ItemId.MedicalMaterialCrate:
			return "medical";
		case ItemId.TechnicalMaterial:
		case ItemId.TechnicalMaterialCrate:
			return "technical";
		}
	}

	public static string? StockType(string? key)
	{
		return key switch
		{
			"technical" => "technical", 
			"medkits" => "medical", 
			"mats" => "weapon", 
			_ => null, 
		};
	}
}
