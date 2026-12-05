using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Stock;

namespace NeptuneEvo.Fractions.Table.Settings;

public class Events : Script
{
	[CustomEvent("server.frac.main.updateStock")]
	public void UpdateStock(ExtPlayer player)
	{
		Repository.UpdateWarehouseOpen(player);
	}

	[CustomEvent("server.frac.main.updateWarehouseOpen")]
	public void UpdateWarehouseOpen(ExtPlayer player)
	{
		Repository.UpdateWarehouseOpen(player);
	}

	[CustomEvent("server.frac.main.updateCraftEnabled")]
	public void UpdateCraftEnabled(ExtPlayer player)
	{
		Repository.UpdateCraftEnabled(player);
	}

	[CustomEvent("server.frac.main.updateGunStock")]
	public void UpdateGunStock(ExtPlayer player)
	{
		Repository.UpdateGunStock(player);
	}

	[CustomEvent("server.frac.main.craftMatrixLoad")]
	public void CraftMatrixLoad(ExtPlayer player)
	{
		Repository.CraftMatrixLoad(player);
	}

	[CustomEvent("server.frac.main.craftMatrixSave")]
	public void CraftMatrixSave(ExtPlayer player, string json)
	{
		if (InboundArgs.server_frac_main_craftMatrixSaveArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			json = dto.A0;
			Repository.CraftMatrixSave(player, json ?? "");
		}
	}

	[CustomEvent("server.frac.main.setCraftAccess")]
	public void SetCraftAccess(ExtPlayer player, string itemKey, int minRank)
	{
		Repository.SetCraftAccess(player, itemKey ?? "", minRank);
	}

	[CustomEvent("server.frac.main.craftMemberMatrixLoad")]
	public void CraftMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_frac_main_craftMemberMatrixLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			Repository.CraftMemberMatrixLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.frac.main.gunStockMatrixLoad")]
	public void GunStockMatrixLoad(ExtPlayer player)
	{
		Repository.GunStockMatrixLoad(player);
	}

	[CustomEvent("server.frac.main.gunStockMatrixSave")]
	public void GunStockMatrixSave(ExtPlayer player, string json)
	{
		if (InboundArgs.server_frac_main_gunStockMatrixSaveArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			json = dto.A0;
			Repository.GunStockMatrixSave(player, json ?? "");
		}
	}

	[CustomEvent("server.frac.main.gunStockMemberMatrixLoad")]
	public void GunStockMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_frac_main_gunStockMemberMatrixLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			Repository.GunStockMemberMatrixLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.frac.main.stockRankAccessLoad")]
	public void StockRankAccessLoad(ExtPlayer player, int rankId)
	{
		if (InboundArgs.server_frac_main_stockRankAccessLoadArgs.TryParse(new object[1] { rankId }, out var dto, out var _))
		{
			rankId = dto.A0;
			StockAccessRepository.FractionRankAccessLoad(player, rankId);
		}
	}

	[CustomEvent("server.frac.main.stockRankAccessSave")]
	public void StockRankAccessSave(ExtPlayer player, int rankId, string json)
	{
		if (InboundArgs.server_frac_main_stockRankAccessSaveArgs.TryParse(new object[2] { rankId, json }, out var dto, out var _))
		{
			rankId = dto.A0;
			json = dto.A1;
			StockAccessRepository.FractionRankAccessSave(player, rankId, json ?? "");
		}
	}

	[CustomEvent("server.frac.main.stockMemberAccessLoad")]
	public void StockMemberAccessLoad(ExtPlayer player, int memberUuid)
	{
		if (InboundArgs.server_frac_main_stockMemberAccessLoadArgs.TryParse(new object[1] { memberUuid }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			StockAccessRepository.FractionMemberAccessLoad(player, memberUuid);
		}
	}

	[CustomEvent("server.frac.main.stockMemberAccessSave")]
	public void StockMemberAccessSave(ExtPlayer player, int memberUuid, string json)
	{
		if (InboundArgs.server_frac_main_stockMemberAccessSaveArgs.TryParse(new object[2] { memberUuid, json }, out var dto, out var _))
		{
			memberUuid = dto.A0;
			json = dto.A1;
			StockAccessRepository.FractionMemberAccessSave(player, memberUuid, json ?? "");
		}
	}
}
