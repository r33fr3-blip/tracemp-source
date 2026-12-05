using System;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Stock;

namespace NeptuneEvo.Organizations.Table.Settings;

public class Events : Script
{
	[CustomEvent("server.org.main.updateStock")]
	public void UpdateStock(ExtPlayer player)
	{
		Repository.UpdateWarehouseOpen(player);
	}

	[CustomEvent("server.org.main.updateWarehouseOpen")]
	public void UpdateWarehouseOpen(ExtPlayer player)
	{
		Repository.UpdateWarehouseOpen(player);
	}

	[CustomEvent("server.org.main.updateCraftEnabled")]
	public void UpdateCraftEnabled(ExtPlayer player)
	{
		Repository.UpdateCraftEnabled(player);
	}

	[CustomEvent("server.org.main.craftMatrixLoad")]
	public void CraftMatrixLoad(ExtPlayer player)
	{
		Repository.CraftMatrixLoad(player);
	}

	[CustomEvent("server.org.main.craftMatrixSave")]
	public void CraftMatrixSave(ExtPlayer player, string json)
	{
		if (InboundArgs.server_org_main_craftMatrixSaveArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			json = dto.A0;
			Repository.CraftMatrixSave(player, json ?? "");
		}
	}

	[CustomEvent("server.org.main.setCraftAccess")]
	public void SetCraftAccess(ExtPlayer player, string itemKey, int minRank)
	{
		Repository.SetCraftAccess(player, itemKey ?? "", minRank);
	}

	[CustomEvent("server.org.main.craftMemberMatrixLoad")]
	public void CraftMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_org_main_craftMemberMatrixLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			Repository.CraftMemberMatrixLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.org.main.gunStockMatrixLoad")]
	public void GunStockMatrixLoad(ExtPlayer player)
	{
		Repository.GunStockMatrixLoad(player);
	}

	[CustomEvent("server.org.main.gunStockMatrixSave")]
	public void GunStockMatrixSave(ExtPlayer player, string json)
	{
		if (InboundArgs.server_org_main_gunStockMatrixSaveArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			json = dto.A0;
			Repository.GunStockMatrixSave(player, json ?? "");
		}
	}

	[CustomEvent("server.org.main.gunStockMemberMatrixLoad")]
	public void GunStockMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_org_main_gunStockMemberMatrixLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			Repository.GunStockMemberMatrixLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.org.main.stockRankAccessLoad")]
	public void StockRankAccessLoad(ExtPlayer player, int rankId)
	{
		if (InboundArgs.server_org_main_stockRankAccessLoadArgs.TryParse(new object[1] { rankId }, out var dto, out var _))
		{
			rankId = dto.A0;
			StockAccessRepository.OrganizationRankAccessLoad(player, rankId);
		}
	}

	[CustomEvent("server.org.main.stockRankAccessSave")]
	public void StockRankAccessSave(ExtPlayer player, int rankId, string json)
	{
		if (InboundArgs.server_org_main_stockRankAccessSaveArgs.TryParse(new object[2] { rankId, json }, out var dto, out var _))
		{
			rankId = dto.A0;
			json = dto.A1;
			StockAccessRepository.OrganizationRankAccessSave(player, rankId, json ?? "");
		}
	}

	[CustomEvent("server.org.main.stockMemberAccessLoad")]
	public void StockMemberAccessLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_org_main_stockMemberAccessLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			StockAccessRepository.OrganizationMemberAccessLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.org.main.stockMemberAccessSave")]
	public void StockMemberAccessSave(ExtPlayer player, int memberUuid, string json)
	{
		if (InboundArgs.server_org_main_stockMemberAccessSaveArgs.TryParse(new object[2] { memberUuid, json }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			json = dto.A1;
			StockAccessRepository.OrganizationMemberAccessSave(player, memberUuid, json ?? "");
		}
	}

	[CustomEvent("server.org.main.saveLogo")]
	public void SaveLogo(ExtPlayer player, string logoUrl)
	{
		if (!InboundArgs.server_org_main_saveLogoArgs.TryParse(new object[1] { logoUrl }, out var dto, out var _))
		{
			return;
		}
		logoUrl = dto.A0;
		try
		{
			Repository.SaveLogo(player, logoUrl ?? "");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("server.org.main.saveFamilySettings")]
	public void SaveFamilySettings(ExtPlayer player, string slogan, byte salary, string discord, string tag, string mainColor, string ipadTheme, string chatColor)
	{
		if (!InboundArgs.server_org_main_saveFamilySettingsArgs.TryParse(new object[7] { slogan, salary, discord, tag, mainColor, ipadTheme, chatColor }, out var dto, out var _))
		{
			return;
		}
		slogan = dto.A0;
		salary = (byte)dto.A1;
		discord = dto.A2;
		tag = dto.A3;
		mainColor = dto.A4;
		ipadTheme = dto.A5;
		chatColor = dto.A6;
		try
		{
			Repository.SaveFamilySettings(player, slogan ?? "", salary, discord ?? "", tag ?? "", mainColor ?? "", ipadTheme ?? "", chatColor ?? "");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("server.org.main.setOrgHouse")]
	public void SetOrgHouse(ExtPlayer player, int houseId)
	{
		if (!InboundArgs.server_org_main_setOrgHouseArgs.TryParse(new object[1] { houseId }, out var dto, out var _))
		{
			return;
		}
		houseId = dto.A0;
		try
		{
			Repository.SetOrgHouse(player, houseId);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("server.org.main.accessGetBackFamilyHouse")]
	public void AccessGetBackFamilyHouse(ExtPlayer player)
	{
		AccessPartialRepository.GetBackFamilyHouse(player);
	}

	[CustomEvent("server.org.main.accessLoadGarageId")]
	public void AccessLoadGarageId(ExtPlayer player)
	{
		AccessPartialRepository.LoadGarageId(player);
	}

	[CustomEvent("server.org.main.accessLoadPumping")]
	public void AccessLoadPumping(ExtPlayer player)
	{
		AccessPartialRepository.LoadPumping(player);
	}

	[CustomEvent("server.org.main.setHouseLocked")]
	public void SetHouseLocked(ExtPlayer player, bool locked)
	{
		if (InboundArgs.server_org_main_setHouseLockedArgs.TryParse(new object[1] { locked }, out var dto, out var _))
		{
			locked = dto.A0;
			AccessPartialRepository.SetHouseLocked(player, locked);
		}
	}

	[CustomEvent("server.org.main.setPropertyGPS")]
	public void SetPropertyGps(ExtPlayer player)
	{
		AccessPartialRepository.SetPropertyGps(player);
	}

	[CustomEvent("server.org.main.setPropertyAccess")]
	public void SetPropertyAccess(ExtPlayer player, string propertyId, int rank)
	{
		AccessPartialRepository.SetPropertyAccess(player, propertyId ?? "", rank);
	}

	[CustomEvent("server.org.main.setKitsAccess")]
	public void SetKitsAccess(ExtPlayer player, string payload)
	{
		if (InboundArgs.server_org_main_setKitsAccessArgs.TryParse(new object[1] { payload }, out var dto, out var _))
		{
			payload = dto.A0;
			AccessPartialRepository.SetKitsAccess(player, payload ?? "");
		}
	}
}
