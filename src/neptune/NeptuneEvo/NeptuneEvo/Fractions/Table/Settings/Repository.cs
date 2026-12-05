using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Settings;

namespace NeptuneEvo.Fractions.Table.Settings;

public class Repository
{
	public static void UpdateWarehouseOpen(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateWarehouseOpen(player, TableSideKind.Fraction);
	}

	public static void UpdateCraftEnabled(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateCraftEnabled(player, TableSideKind.Fraction);
	}

	public static void UpdateStock(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateStock(player, TableSideKind.Fraction);
	}

	public static void UpdateGunStock(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateGunStock(player, TableSideKind.Fraction);
	}

	public static void CraftMatrixLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMatrixLoad(player, TableSideKind.Fraction);
	}

	public static void CraftMatrixSave(ExtPlayer player, string json)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMatrixSave(player, TableSideKind.Fraction, json);
	}

	public static void SetCraftAccess(ExtPlayer player, string itemKey, int minRank)
	{
		NeptuneEvo.Table.Settings.Repository.SetCraftAccess(player, TableSideKind.Fraction, itemKey, minRank);
	}

	public static void CraftMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMemberMatrixLoad(player, TableSideKind.Fraction, memberUuid);
	}

	public static void GunStockMatrixLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMatrixLoad(player, TableSideKind.Fraction);
	}

	public static void GunStockMatrixSave(ExtPlayer player, string json)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMatrixSave(player, TableSideKind.Fraction, json);
	}

	public static void GunStockMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMemberMatrixLoad(player, TableSideKind.Fraction, memberUuid);
	}
}
