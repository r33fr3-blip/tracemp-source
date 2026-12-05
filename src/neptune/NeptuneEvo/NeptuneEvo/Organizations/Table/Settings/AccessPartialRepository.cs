using System;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Settings;

public static class AccessPartialRepository
{
	public static void GetBackFamilyHouse(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (organizationData.HouseId <= 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Штаб не назначен", 3000);
				return;
			}
			int houseId = organizationData.HouseId;
			House? house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
			organizationData.HouseId = 0;
			house?.DestroyOrganizationPlaces();
			house?.UpdateLabel();
			OrganizationData orgToSave = organizationData;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await orgToSave.Save(db);
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetBackFamilyHouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\AccessPartialRepository.cs", 49) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Штаб снят с дома №{houseId}", 3000);
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.None, $"Снят штаб: дом №{houseId}");
			NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void LoadGarageId(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			int garageId = 0;
			int slots = 0;
			if (organizationData.HouseId > 0)
			{
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
				if (house != null)
				{
					garageId = house.GarageID;
					slots = GarageManager.GetGarageSlotsForHouse(house);
				}
			}
			ClientEvents.client_org_main_accessGarageId(player, JsonConvert.SerializeObject(new
			{
				garageId = garageId,
				slots = slots,
				houseId = organizationData.HouseId,
				warehouseMinRank = organizationData.WarehouseMinRank,
				garageMinRank = organizationData.GarageMinRank
			}));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void LoadPumping(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				ClientEvents.client_org_main_accessPumping(player, JsonConvert.SerializeObject(new
				{
					level = organizationData.OfficeUpgrade,
					maxLevel = 3,
					materials = organizationData.Materials
				}));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetHouseLocked(ExtPlayer player, bool locked)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || organizationData.HouseId <= 0)
			{
				return;
			}
			if (!player.IsOrganizationAccess(RankToAccess.OpenStock, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
			if (house != null)
			{
				house.SetLock(locked);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, locked ? "Дом закрыт" : "Дом открыт", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetPropertyGps(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || organizationData.HouseId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Штаб не назначен", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
			if (house != null)
			{
				ClientEvents.createWaypoint(player, house.Position.X, house.Position.Y);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Маршрут к штабу построен", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetPropertyAccess(ExtPlayer player, string propertyId, int rank)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()) && !player.IsOrganizationAccess(RankToAccess.SetRank, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (organizationData.HouseId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Штаб не назначен", 3000);
				return;
			}
			if (!organizationData.Ranks.ContainsKey(rank) && rank != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
				return;
			}
			switch ((propertyId ?? "").Trim().ToLowerInvariant())
			{
			case "warehouse":
			case "stock":
			case "1":
				organizationData.WarehouseMinRank = rank;
				break;
			case "garage":
			case "2":
				organizationData.GarageMinRank = rank;
				break;
			default:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный объект", 3000);
				return;
			}
			OrganizationData orgToSave = organizationData;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Organizations.Where((global::Database.Organizations o) => o.Organization == orgToSave.Id).Set((global::Database.Organizations o) => o.WarehouseMinRank, orgToSave.WarehouseMinRank).Set((global::Database.Organizations o) => o.GarageMinRank, orgToSave.GarageMinRank)
						.UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetPropertyAccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\AccessPartialRepository.cs", 221) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			LoadGarageId(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetKitsAccess(ExtPlayer player, string payload)
	{
	}
}
