using System;
using System.Collections.Concurrent;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;

namespace NeptuneEvo.Fractions;

public static class FractionCraftLogistics
{
	public sealed class Point
	{
		public Vector3 Position;

		public string Material;

		public string Audience;

		public bool Ammo;

		public string Title;

		public Point(Vector3 position, string material, string audience, bool ammo, string title)
		{
			Position = position;
			Material = material;
			Audience = audience;
			Ammo = ammo;
			Title = title;
		}
	}

	private static readonly Point[] Points = new Point[23]
	{
		new Point(new Vector3(3626.6638, 3752.8879, 28.5), "medical", "government", ammo: false, "Лаборатория Humane Labs and Research"),
		new Point(new Vector3(2786.0, 1581.17, 24.24), "weapon", "government", ammo: false, "ТЭС Palmer-Taylor"),
		new Point(new Vector3(1081.08, -2323.98, 30.31), "weapon", "government", ammo: true, "Железнодорожная станция"),
		new Point(new Vector3(-41.6835, 1881.7715, 195.823), "technical", "government", ammo: false, "Склад The Secure Unit"),
		new Point(new Vector3(735.0, 4177.75, 40.46), "medical", "gang", ammo: false, "Медицинский крафт"),
		new Point(new Vector3(-638.32, -1776.26, 24.12), "weapon", "gang", ammo: false, "Оружейный крафт"),
		new Point(new Vector3(315.05, 2867.6, 43.58), "weapon", "gang", ammo: false, "Оружейный крафт"),
		new Point(new Vector3(2673.75, 3515.16, 52.71), "technical", "gang", ammo: false, "Технический крафт"),
		new Point(new Vector3(2544.5374, 2581.5222, 37.94), "medical", "family", ammo: false, "Медицинский крафт семьи №1"),
		new Point(new Vector3(1426.4766, 6349.5454, 23.985), "medical", "family", ammo: false, "Медицинский крафт семьи №2"),
		new Point(new Vector3(757.4844, 4177.9814, 40.7283), "medical", "family", ammo: false, "Медицинский крафт семьи №3"),
		new Point(new Vector3(1907.7434, 572.704, 175.8216), "medical", "family", ammo: false, "Медицинский крафт семьи №4"),
		new Point(new Vector3(-519.9587, -2904.4456, 6.0004), "medical", "family", ammo: false, "Медицинский крафт семьи №5"),
		new Point(new Vector3(2464.394, 4101.459, 38.064), "weapon", "family", ammo: false, "Оружейный крафт семьи №1"),
		new Point(new Vector3(2726.607, 1463.149, 24.501), "weapon", "family", ammo: false, "Оружейный крафт семьи №2"),
		new Point(new Vector3(273.958, 2881.959, 43.61), "weapon", "family", ammo: false, "Оружейный крафт семьи №3"),
		new Point(new Vector3(228.1884, -3314.4531, 5.7903), "weapon", "family", ammo: false, "Оружейный крафт семьи №4"),
		new Point(new Vector3(-671.019, 5794.0894, 17.3309), "weapon", "family", ammo: false, "Оружейный крафт семьи №5"),
		new Point(new Vector3(1520.4111, 3595.1243, 35.2524), "technical", "family", ammo: false, "Технический крафт семьи №1"),
		new Point(new Vector3(-2166.7422, 4283.6011, 48.9572), "technical", "family", ammo: false, "Технический крафт семьи №2"),
		new Point(new Vector3(2703.3091, 3455.0623, 55.6403), "technical", "family", ammo: false, "Технический крафт семьи №3"),
		new Point(new Vector3(-1290.3138, -3425.2051, 13.9401), "technical", "family", ammo: false, "Технический крафт семьи №4"),
		new Point(new Vector3(1244.5719, -3164.6589, 5.5283), "technical", "family", ammo: false, "Технический крафт семьи №5")
	};

	public static void Initialize()
	{
		for (int i = 0; i < Points.Length; i++)
		{
			CustomColShape.CreateCylinderColShape(Points[i].Position, 6f, 4f, 0u, ColShapeEnums.FractionCrafting, 1000 + i);
		}
	}

	public static Point? GetPoint(int index)
	{
		if (index < 1000 || index - 1000 >= Points.Length)
		{
			return null;
		}
		return Points[index - 1000];
	}

	public static string Audience(ExtPlayer player)
	{
		if (player.IsInVehicle)
		{
			VehicleLocalData vehicleLocalData = ExtVehicle.FromVehicle(player.Vehicle)?.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Organization && player.GetOrganizationData()?.Id == vehicleLocalData.Fraction)
			{
				return "family";
			}
		}
		if (!MajesticCrafts.Applies(player.GetFractionId()))
		{
			if (player.GetOrganizationData() == null)
			{
				return string.Empty;
			}
			return "family";
		}
		if (!MaterialSupplyRules.IsGang(player.GetFractionId()))
		{
			return "government";
		}
		return "gang";
	}

	private static Point? Find(ExtPlayer player)
	{
		return Points.FirstOrDefault((Point point) =>
		{
			if (point.Audience == Audience(player))
			{
				goto IL_0058;
			}
			if (point.Audience == "gang" && Audience(player) == "family")
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null && MaterialPerks.HasMansion(organizationData))
				{
					goto IL_0058;
				}
			}
			goto IL_0086;
			IL_0058:
			if (player.Dimension == 0)
			{
				return player.Position.DistanceTo(point.Position) <= 6f;
			}
			goto IL_0086;
			IL_0086:
			return false;
		});
	}

	public static string Title(ExtPlayer player)
	{
		return Find(player)?.Title ?? "Крафт";
	}

	public static bool IsAtPoint(ExtPlayer player, int fractionId)
	{
		bool num;
		int maxSlots;
		if (Trigger.IsOnMainThread && Main.SafeEntityExists(player) && player.Dimension == 0)
		{
			if (fractionId >= 0)
			{
				if (player.GetFractionId() == fractionId)
				{
					num = MajesticCrafts.Applies(fractionId);
					goto IL_007f;
				}
			}
			else
			{
				int? num2 = player.GetOrganizationData()?.Id;
				maxSlots = -fractionId;
				if (num2 == maxSlots)
				{
					num = Audience(player) == "family";
					goto IL_007f;
				}
			}
		}
		goto IL_0096;
		IL_007f:
		ExtVehicle vehicle;
		string dataId;
		if (num && Find(player) != null)
		{
			return TryVehicle(player, out vehicle, out dataId, out maxSlots);
		}
		goto IL_0096;
		IL_0096:
		return false;
	}

	public static bool Allows(ExtPlayer player, ItemId item, string material)
	{
		Point point = Find(player);
		if (point == null || point.Material != material || !NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item, out ItemsInfo value))
		{
			return false;
		}
		if (!(material != "weapon") && !(point.Audience != "government"))
		{
			return (value.functionType == newItemType.Ammo || value.functionType == newItemType.Modification) == point.Ammo;
		}
		return true;
	}

	public static bool TryVehicle(ExtPlayer player, out ExtVehicle? vehicle, out string dataId, out int maxSlots)
	{
		vehicle = null;
		dataId = string.Empty;
		maxSlots = 0;
		if (!player.IsInVehicle || player.VehicleSeat != 0)
		{
			return false;
		}
		vehicle = ExtVehicle.FromVehicle(player.Vehicle);
		ExtVehicle? obj = vehicle;
		VehicleLocalData vehicleLocalData = (((object)obj != null) ? obj.GetVehicleLocalData() : null);
		SessionData sessionData = player.GetSessionData();
		bool num;
		if (!(vehicle == null) && vehicleLocalData != null && !vehicleLocalData.IsDeath && !MaterialCargoStore.IsCargoUnavailable(vehicle) && vehicle.Exists && vehicle.Dimension == 0 && !MaterialSupplyRules.IsAircraft(vehicle.Model) && sessionData != null)
		{
			if (vehicleLocalData.Access != VehicleAccess.Organization)
			{
				if (vehicleLocalData.Access == VehicleAccess.Fraction)
				{
					num = vehicleLocalData.Fraction != player.GetFractionId();
					goto IL_0115;
				}
			}
			else if (vehicleLocalData.Fraction == player.GetOrganizationData()?.Id)
			{
				num = !FamilyMaterialVehicles.IsDedicated(vehicleLocalData.Fraction, vehicle.NumberPlate);
				goto IL_0115;
			}
		}
		goto IL_0189;
		IL_0115:
		if (!num && (vehicleLocalData.CanMats || vehicleLocalData.CanMedKits || (vehicleLocalData.Access == VehicleAccess.Organization && (Stocks.maxMats(vehicle) > 0 || vehicle.Model == 2186977100u))) && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
		{
			if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle) && (sessionData.IsSupplyPassive || NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player) || !MaterialSupplyRules.CanParticipate(player)))
			{
				return false;
			}
			string text = vehicleLocalData.NumberPlate ?? vehicle.NumberPlate;
			if (string.IsNullOrEmpty(text) || text != vehicle.NumberPlate)
			{
				return false;
			}
			dataId = VehicleManager.GetVehicleToInventory(text);
			maxSlots = vMain.GetMaxSlots(vehicle);
			if (maxSlots > 0)
			{
				return !string.IsNullOrEmpty(dataId);
			}
			return false;
		}
		goto IL_0189;
		IL_0189:
		return false;
	}

	public static int Materials(ExtPlayer player, string material)
	{
		if (!TryVehicle(player, out ExtVehicle _, out string dataId, out int _) || !NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("vehicle", out var value2))
		{
			return 0;
		}
		long val = value2.Values.Where((InventoryItemData item) => !item.Locked && MaterialSupplyRules.IsCargo(item.ItemId) && MaterialSupplyRules.Type(item.ItemId) == material).Sum((InventoryItemData item) => (long)item.Count * (long)MaterialSupplyRules.Units(item.ItemId, item.Data));
		return (int)Math.Min(2147483647L, val);
	}

	public static decimal CargoWeight(ExtPlayer player)
	{
		if (!TryVehicle(player, out ExtVehicle _, out string dataId, out int _) || !NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("vehicle", out var value2))
		{
			return 0m;
		}
		return value2.Values.Sum((InventoryItemData item) => CraftProductCrates.Weight(item.ItemId, item.Data, item.Count));
	}

	public static decimal Capacity(ExtPlayer player)
	{
		if (!TryVehicle(player, out ExtVehicle vehicle, out string _, out int _))
		{
			return 0m;
		}
		return MaterialSupplyRules.CargoCapacity(vehicle);
	}
}
