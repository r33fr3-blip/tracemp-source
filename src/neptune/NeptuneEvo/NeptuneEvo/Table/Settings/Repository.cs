using System;
using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Settings;

public static class Repository
{
	private class CraftMatrixSaveDto
	{
		public Dictionary<string, int>? ItemMinRanks { get; set; }

		public int MemberUuid { get; set; }

		public Dictionary<string, int>? MemberOverrides { get; set; }
	}

	private static bool CanManage(ExtPlayer player, TableSideKind side, RankToAccess perm)
	{
		if (side == TableSideKind.Fraction)
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return false;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && fractionData.IsLeader(fractionMemberData.Rank))
			{
				return true;
			}
			return player.IsFractionAccess(perm);
		}
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null)
		{
			return false;
		}
		if (organizationData.IsLeader(player.GetUUID()))
		{
			return true;
		}
		return player.IsOrganizationAccess(perm);
	}

	public static void UpdateWarehouseOpen(ExtPlayer player, TableSideKind side)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.OpenStock))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					fractionData.IsOpenStock = !fractionData.IsOpenStock;
					if (fractionData.IsOpenStock)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreWarehouseOpened), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.OpenStock, "Открыл склад");
						Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) открыл склад.", inChat: true);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreWarehouseClosed), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.CloseStock, "Закрыл склад");
						Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) закрыл склад.", inChat: true);
					}
					fractionData.SaveStockFlags();
					Trigger.ClientEvent(player, TableSideEvents.IsStock(side), fractionData.IsOpenStock);
				}
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				organizationData.IsOpenStock = !organizationData.IsOpenStock;
				if (organizationData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreWarehouseOpened), 3000);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.OpenStock, "Открыл склад");
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreWarehouseClosed), 3000);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.CloseStock, "Закрыл склад");
				}
				organizationData.SaveStockFlags();
				Trigger.ClientEvent(player, TableSideEvents.IsStock(side), organizationData.IsOpenStock);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateCraftEnabled(ExtPlayer player, TableSideKind side)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.OpenCraft))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					fractionData.IsCraftEnabled = !fractionData.IsCraftEnabled;
					if (fractionData.IsCraftEnabled)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftEnabled), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.OpenStock, "Разрешил крафт");
						Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) разрешил крафт.", inChat: true);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.CloseStock, "Запретил крафт");
						Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) запретил крафт.", inChat: true);
					}
					fractionData.SaveStockFlags();
					Trigger.ClientEvent(player, TableSideEvents.IsCraft(side), fractionData.IsCraftEnabled);
				}
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				organizationData.IsCraftEnabled = !organizationData.IsCraftEnabled;
				if (organizationData.IsCraftEnabled)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftEnabled), 3000);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.OpenStock, "Разрешил крафт");
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftDisabled), 3000);
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.CloseStock, "Запретил крафт");
				}
				organizationData.SaveStockFlags();
				Trigger.ClientEvent(player, TableSideEvents.IsCraft(side), organizationData.IsCraftEnabled);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateStock(ExtPlayer player, TableSideKind side)
	{
		UpdateWarehouseOpen(player, side);
	}

	public static void UpdateGunStock(ExtPlayer player, TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return;
		}
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && CanManage(player, side, RankToAccess.OpenGunStock))
			{
				fractionData.IsOpenGunStock = !fractionData.IsOpenGunStock;
				if (fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreGunWarehouseOpened), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.OpenStock, "Открыл оружейный склад");
					Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) открыл оружейный склад.", inChat: true);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreGunWarehouseClosed), 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.CloseStock, "Закрыл оружейный склад");
					Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) закрыл оружейный склад.", inChat: true);
				}
				fractionData.SaveStockFlags();
				Trigger.ClientEvent(player, TableSideEvents.IsGunStock(side), fractionData.IsOpenGunStock);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void CraftMatrixLoad(ExtPlayer player, TableSideKind side)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.CraftMatrix))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					List<CraftAccessService.CraftCatalogItem> fractionCatalog = CraftAccessService.GetFractionCatalog(fractionData);
					IssueAccessSyncService.SeedCraftMatrixFromFractionWeapons(fractionData);
					IssueAccessSyncService.EnsureCatalogDefaults(fractionData, fractionCatalog);
					CraftAccessService.CraftMatrixPayload value = CraftAccessService.BuildMatrixPayload(fractionData, fractionCatalog, fractionData.Ranks);
					Trigger.ClientEvent(player, TableSideEvents.CraftMatrixInit(side), JsonConvert.SerializeObject(value));
				}
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null)
				{
					List<CraftAccessService.CraftCatalogItem> organizationCatalog = CraftAccessService.GetOrganizationCatalog(organizationData);
					IssueAccessSyncService.EnsureCatalogDefaults(organizationData, organizationCatalog);
					CraftAccessService.CraftMatrixPayload value2 = CraftAccessService.BuildMatrixPayload(organizationData, organizationCatalog, organizationData.Ranks);
					Trigger.ClientEvent(player, TableSideEvents.CraftMatrixInit(side), JsonConvert.SerializeObject(value2));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void CraftMatrixSave(ExtPlayer player, TableSideKind side, string json)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.CraftMatrix))
			{
				return;
			}
			CraftMatrixSaveDto craftMatrixSaveDto = JsonConvert.DeserializeObject<CraftMatrixSaveDto>(json);
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null)
				{
					return;
				}
				CraftAccessService.ApplyMatrixSave(fractionData, json);
				if (craftMatrixSaveDto != null && craftMatrixSaveDto.MemberUuid > 0 && craftMatrixSaveDto.MemberOverrides != null)
				{
					CraftAccessService.ApplyMemberOverridesSave(fractionData, craftMatrixSaveDto.MemberUuid, craftMatrixSaveDto.MemberOverrides);
				}
				fractionData.SaveCraftAccessMatrix();
				IssueAccessSyncService.ApplyCraftMatrixToFractionWeapons(fractionData);
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return;
				}
				CraftAccessMatrixData craftAccessMatrix = organizationData.CraftAccessMatrix;
				organizationData.CraftAccessMatrix = ApplyMatrixSave(craftMatrixSaveDto, craftAccessMatrix);
				if (craftMatrixSaveDto != null && craftMatrixSaveDto.MemberUuid > 0 && craftMatrixSaveDto.MemberOverrides != null)
				{
					CraftAccessService.ApplyMemberOverridesSave(organizationData, craftMatrixSaveDto.MemberUuid, craftMatrixSaveDto.MemberOverrides);
				}
				organizationData.SaveCraftAccessMatrix();
				IssueAccessSyncService.ApplyCraftMatrixToOrganizationWeapons(organizationData);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftMatrixSaved), 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetCraftAccess(ExtPlayer player, TableSideKind side, string itemKey, int minRank)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.CraftMatrix))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null)
				{
					return;
				}
				CraftAccessService.ApplyCraftAccess(fractionData, itemKey, minRank);
				fractionData.SaveCraftAccessMatrix();
				IssueAccessSyncService.ApplyCraftMatrixToFractionWeapons(fractionData);
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return;
				}
				CraftAccessService.ApplyCraftAccess(organizationData, itemKey, minRank);
				organizationData.SaveCraftAccessMatrix();
				IssueAccessSyncService.ApplyCraftMatrixToOrganizationWeapons(organizationData);
			}
			CraftMatrixLoad(player, side);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void CraftMemberMatrixLoad(ExtPlayer player, TableSideKind side, int memberUuid)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.CraftMatrix))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					List<CraftAccessService.CraftCatalogItem> fractionCatalog = CraftAccessService.GetFractionCatalog(fractionData);
					IssueAccessSyncService.SeedCraftMatrixFromFractionWeapons(fractionData);
					IssueAccessSyncService.EnsureCatalogDefaults(fractionData, fractionCatalog);
					CraftAccessService.CraftMatrixPayload craftMatrixPayload = CraftAccessService.BuildMatrixPayload(fractionData, fractionCatalog, fractionData.Ranks);
					craftMatrixPayload.MemberOverrides = CraftAccessService.GetMemberOverrides(fractionData, memberUuid).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
					Trigger.ClientEvent(player, TableSideEvents.CraftMemberMatrixInit(side), memberUuid, JsonConvert.SerializeObject(craftMatrixPayload));
				}
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				List<CraftAccessService.CraftCatalogItem> organizationCatalog = CraftAccessService.GetOrganizationCatalog(organizationData);
				IssueAccessSyncService.EnsureCatalogDefaults(organizationData, organizationCatalog);
				CraftAccessService.CraftMatrixPayload craftMatrixPayload2 = CraftAccessService.BuildMatrixPayload(organizationData, organizationCatalog, organizationData.Ranks);
				craftMatrixPayload2.MemberOverrides = CraftAccessService.GetMemberOverrides(organizationData, memberUuid).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
				Trigger.ClientEvent(player, TableSideEvents.CraftMemberMatrixInit(side), memberUuid, JsonConvert.SerializeObject(craftMatrixPayload2));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void GunStockMatrixLoad(ExtPlayer player, TableSideKind side)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.StockMatrix))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					List<CraftAccessService.CraftCatalogItem> fractionCatalog = GunStockAccessService.GetFractionCatalog(fractionData);
					IssueAccessSyncService.EnsureGunStockCatalogDefaults(fractionData, fractionCatalog);
					CraftAccessService.CraftMatrixPayload value = GunStockAccessService.BuildMatrixPayload(fractionData, fractionCatalog, fractionData.Ranks);
					Trigger.ClientEvent(player, TableSideEvents.GunStockMatrixInit(side), JsonConvert.SerializeObject(value));
				}
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null)
				{
					List<CraftAccessService.CraftCatalogItem> organizationCatalog = GunStockAccessService.GetOrganizationCatalog(organizationData);
					IssueAccessSyncService.EnsureGunStockCatalogDefaults(organizationData, organizationCatalog);
					CraftAccessService.CraftMatrixPayload value2 = GunStockAccessService.BuildMatrixPayload(organizationData, organizationCatalog, organizationData.Ranks);
					Trigger.ClientEvent(player, TableSideEvents.GunStockMatrixInit(side), JsonConvert.SerializeObject(value2));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void GunStockMatrixSave(ExtPlayer player, TableSideKind side, string json)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.StockMatrix))
			{
				return;
			}
			CraftMatrixSaveDto craftMatrixSaveDto = JsonConvert.DeserializeObject<CraftMatrixSaveDto>(json);
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData == null)
				{
					return;
				}
				CraftAccessMatrixData gunStockAccessMatrix = fractionData.GunStockAccessMatrix;
				fractionData.GunStockAccessMatrix = ApplyMatrixSave(craftMatrixSaveDto, gunStockAccessMatrix);
				if (craftMatrixSaveDto != null && craftMatrixSaveDto.MemberUuid > 0 && craftMatrixSaveDto.MemberOverrides != null)
				{
					GunStockAccessService.ApplyMemberOverridesSave(fractionData, craftMatrixSaveDto.MemberUuid, craftMatrixSaveDto.MemberOverrides);
				}
				fractionData.SaveGunStockAccessMatrix();
			}
			else
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData == null)
				{
					return;
				}
				CraftAccessMatrixData gunStockAccessMatrix2 = organizationData.GunStockAccessMatrix;
				organizationData.GunStockAccessMatrix = ApplyMatrixSave(craftMatrixSaveDto, gunStockAccessMatrix2);
				if (craftMatrixSaveDto != null && craftMatrixSaveDto.MemberUuid > 0 && craftMatrixSaveDto.MemberOverrides != null)
				{
					GunStockAccessService.ApplyMemberOverridesSave(organizationData, craftMatrixSaveDto.MemberUuid, craftMatrixSaveDto.MemberOverrides);
				}
				organizationData.SaveGunStockAccessMatrix();
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreCraftMatrixSaved), 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void GunStockMemberMatrixLoad(ExtPlayer player, TableSideKind side, int memberUuid)
	{
		try
		{
			if (!CanManage(player, side, RankToAccess.StockMatrix))
			{
				return;
			}
			if (side == TableSideKind.Fraction)
			{
				FractionData fractionData = player.GetFractionData();
				if (fractionData != null)
				{
					List<CraftAccessService.CraftCatalogItem> fractionCatalog = GunStockAccessService.GetFractionCatalog(fractionData);
					CraftAccessService.CraftMatrixPayload craftMatrixPayload = GunStockAccessService.BuildMatrixPayload(fractionData, fractionCatalog, fractionData.Ranks);
					craftMatrixPayload.MemberOverrides = GunStockAccessService.GetMemberOverrides(fractionData, memberUuid).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
					Trigger.ClientEvent(player, TableSideEvents.GunStockMemberMatrixInit(side), memberUuid, JsonConvert.SerializeObject(craftMatrixPayload));
				}
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				List<CraftAccessService.CraftCatalogItem> organizationCatalog = GunStockAccessService.GetOrganizationCatalog(organizationData);
				CraftAccessService.CraftMatrixPayload craftMatrixPayload2 = GunStockAccessService.BuildMatrixPayload(organizationData, organizationCatalog, organizationData.Ranks);
				craftMatrixPayload2.MemberOverrides = GunStockAccessService.GetMemberOverrides(organizationData, memberUuid).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
				Trigger.ClientEvent(player, TableSideEvents.GunStockMemberMatrixInit(side), memberUuid, JsonConvert.SerializeObject(craftMatrixPayload2));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static CraftAccessMatrixData ApplyMatrixSave(CraftMatrixSaveDto? dto, CraftAccessMatrixData matrix)
	{
		if (dto?.ItemMinRanks == null)
		{
			return matrix;
		}
		if (matrix == null)
		{
			matrix = new CraftAccessMatrixData();
		}
		CraftAccessMatrixData craftAccessMatrixData = matrix;
		if (craftAccessMatrixData.Items == null)
		{
			Dictionary<string, CraftItemAccessRule> dictionary = (craftAccessMatrixData.Items = new Dictionary<string, CraftItemAccessRule>());
		}
		foreach (KeyValuePair<string, int> itemMinRank in dto.ItemMinRanks)
		{
			if (itemMinRank.Value >= 1)
			{
				if (!matrix.Items.ContainsKey(itemMinRank.Key))
				{
					matrix.Items[itemMinRank.Key] = new CraftItemAccessRule();
				}
				matrix.Items[itemMinRank.Key].MinRank = itemMinRank.Value;
			}
		}
		return matrix;
	}
}
