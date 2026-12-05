using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Modules;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class BalanceHelper
{
	public static void LoadFractionBalance(ExtPlayer player, FractionData fractionData, string? query = null)
	{
		NeptuneEvo.Table.Modules.BalanceHelper.LoadFractionBalance(player, fractionData, query);
	}

	public static void RefreshFractionBalance(ExtPlayer player, FractionData fractionData)
	{
		NeptuneEvo.Table.Modules.BalanceHelper.RefreshFractionBalance(player, fractionData);
	}

	public static Task<List<object>> BuildFractionBalanceRows(FractionData fractionData, string? query = null)
	{
		return NeptuneEvo.Table.Modules.BalanceHelper.BuildFractionBalanceRows(fractionData, query);
	}

	public static void ParseBalanceSearch(string query, out string field, out string needle)
	{
		NeptuneEvo.Table.Modules.BalanceHelper.ParseBalanceSearch(query, out field, out needle);
	}

	public static bool IsStockMoneyText(string balKind)
	{
		return NeptuneEvo.Table.Modules.BalanceHelper.IsStockMoneyText(balKind);
	}

	public static bool IsBalanceHistoryText(string balKind)
	{
		return NeptuneEvo.Table.Modules.BalanceHelper.IsBalanceHistoryText(balKind);
	}

	public static object? ParseBalanceLog(string name, int uuid, int rank, string text, DateTime time, string? rankName = null, string? balKind = null)
	{
		return NeptuneEvo.Table.Modules.BalanceHelper.ParseBalanceLog(name, uuid, rank, text, time, rankName, balKind);
	}
}
