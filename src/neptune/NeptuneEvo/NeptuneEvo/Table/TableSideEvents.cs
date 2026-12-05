using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Table;

public static class TableSideEvents
{
	public static string BlacklistInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.blacklistInit";
		}
		return "client.frac.main.blacklistInit";
	}

	public static string SetBoard(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.setBoard";
		}
		return "client.frac.main.setBoard";
	}

	public static string BalanceInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.balanceInit";
		}
		return "client.frac.main.balanceInit";
	}

	public static string Logs(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.logs";
		}
		return "client.frac.main.logs";
	}

	public static string WeaponsInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.weaponsInit";
		}
		return "client.frac.main.weaponsInit";
	}

	public static string WeaponKitInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.weaponKitInit";
		}
		return "client.frac.main.weaponKitInit";
	}

	public static string RankAccessInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.rankAccessInit";
		}
		return "client.frac.main.rankAccessInit";
	}

	public static string IsStock(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.isStock";
		}
		return "client.frac.main.isStock";
	}

	public static string IsGunStock(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.isGunStock";
		}
		return "client.frac.main.isGunStock";
	}

	public static string IsCraft(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.isCraft";
		}
		return "client.frac.main.isCraft";
	}

	public static string CraftMatrixInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.craftMatrixInit";
		}
		return "client.frac.main.craftMatrixInit";
	}

	public static string CraftMemberMatrixInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.craftMemberMatrixInit";
		}
		return "client.frac.main.craftMemberMatrixInit";
	}

	public static string GunStockMatrixInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.gunStockMatrixInit";
		}
		return "client.frac.main.gunStockMatrixInit";
	}

	public static string GunStockMemberMatrixInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.gunStockMemberMatrixInit";
		}
		return "client.frac.main.gunStockMemberMatrixInit";
	}

	public static string Vehicles(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.vehicles";
		}
		return "client.frac.main.vehicles";
	}

	public static string MainLoad(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.mainLoad";
		}
		return "client.frac.main.mainLoad";
	}

	public static string Members(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.members";
		}
		return "client.frac.main.members";
	}

	public static string MembersData(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.membersData";
		}
		return "client.frac.main.membersData";
	}

	public static string ControlInit(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return "client.org.main.controlInit";
		}
		return "client.frac.main.controlInit";
	}
}
