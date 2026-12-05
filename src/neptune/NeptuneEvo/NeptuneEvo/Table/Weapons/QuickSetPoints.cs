using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Table.Weapons;

public static class QuickSetPoints
{
	private static List<QuickSetPoint> Points = new List<QuickSetPoint>();

	public static void Initialize()
	{
		GangCraft.InitializeQuickSetNpcs();
		Points = (Redage.SDK.Settings.ReadAsync("fractionQuickSetPoints", new List<QuickSetPoint>()) ?? new List<QuickSetPoint>()).Where((QuickSetPoint point) => MajesticCrafts.Applies(point.Fraction) && float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z) && (point.X != 0f || point.Y != 0f || point.Z != 0f)).ToList();
		foreach (FractionData fraction in NeptuneEvo.Fractions.Manager.Fractions.Values.Where((FractionData fractionData) => MajesticCrafts.Applies(fractionData.Id)))
		{
			if (!Points.Any((QuickSetPoint point) => point.Fraction == fraction.Id))
			{
				Vector3 vector = fraction.Id switch
				{
					1 => new Vector3(-260.27975, -1520.428, 31.560513), 
					2 => new Vector3(-95.1885, -1801.0774, 28.994259), 
					3 => new Vector3(962.1418, -1834.0879, 31.302422), 
					4 => new Vector3(1036.9613, -2540.4788, 31.993164), 
					5 => new Vector3(505.49078, -1353.7, 29.48957), 
					6 => Cityhall.GiveGunPosition, 
					7 => Police.StockNpcPosition, 
					8 => Ems.emsCheckpoints[3], 
					9 => Fbi.fbiCheckpoints[10], 
					14 => Army.ArmyCheckpoints[0], 
					15 => LsNewsSystem.LSNewsCoords[1], 
					18 => Sheriff.FirstGunsPosition, 
					_ => null, 
				};
				if (vector != null)
				{
					Points.Add(new QuickSetPoint
					{
						Fraction = fraction.Id,
						X = vector.X,
						Y = vector.Y,
						Z = vector.Z
					});
				}
			}
		}
		QuickSetService.CanUsePoint = CanUse;
		WorldBootGate.RunWhenReady(() =>
		{
			foreach (QuickSetPoint point in Points)
			{
				PedData pedData = NeptuneEvo.PedSystem.Repository.PedsData.Values.FirstOrDefault((PedData candidate) =>
				{
					ExtPed ped = candidate.Ped;
					return (object)ped != null && ped.Exists && ped.Dimension == point.Dimension && ped.Position.DistanceTo(point.Position) <= 1.5f && (candidate.ColShape?.Exists ?? false);
				});
				ExtPed extPed = pedData?.Ped;
				if ((object)extPed != null && extPed.Exists)
				{
					ExtTextLabel textLabel = pedData.TextLabel;
					if ((object)textLabel != null && textLabel.Exists)
					{
						textLabel.Position = extPed.Position + new Vector3(0f, 0f, 1.1f);
					}
				}
				else
				{
					CustomColShape.CreateCylinderColShape(point.Position, 1.5f, 2f, point.Dimension, ColShapeEnums.FractionQuickSets, point.Fraction);
					NAPI.Marker.CreateMarker(1, point.Position - new Vector3(0.0, 0.0, 0.9), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 200), bobUpAndDown: false, point.Dimension);
					NAPI.TextLabel.CreateTextLabel(Main.StringToU16("Быстрые наборы"), point.Position + new Vector3(0.0, 0.0, 0.5), 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: false, point.Dimension);
				}
			}
		});
	}

	public static bool IsAtFamilyStock(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null || !organizationData.Status || !organizationData.Stock || FamilyWarehouses.IsPropertyOperationPending(organizationData.Id))
		{
			return false;
		}
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(organizationData.WarehouseSlot);
		if (building != null && player.Dimension == FamilyWarehouseConfig.Dimension(organizationData.WarehouseSlot))
		{
			if (FamilyWarehouses.CanAccess(player))
			{
				return player.Position.DistanceTo(building.QuickSets) <= 2f;
			}
			return false;
		}
		return false;
	}

	public static bool CanUse(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread && Main.SafeEntityExists(player) && !player.IsInVehicle)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData == null || !sessionData.IsOrgTableActive)
			{
				return Points.Any((QuickSetPoint point) => point.Fraction == player.GetFractionId() && point.Dimension == player.Dimension && player.Position.DistanceTo(point.Position) <= 2f);
			}
			return IsAtFamilyStock(player);
		}
		return false;
	}
}
