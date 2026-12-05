using System.Data;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Stock;

public static class CraftAccessPersistence
{
	public static void ApplyFractionRow(TableData data, DataRow row)
	{
		data.IsCraftEnabled = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "is_craft_enabled");
		data.CraftAccessMatrix = DeserializeMatrix(row["craft_access"]?.ToString());
		data.GunStockAccessMatrix = DeserializeMatrix(row["gun_stock_access"]?.ToString());
	}

	public static void ApplyOrganizationRow(TableData data, DataRow row)
	{
		data.IsCraftEnabled = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "IsCraftEnabled");
		data.CraftAccessMatrix = DeserializeMatrix(row["craft_access"]?.ToString());
		data.GunStockAccessMatrix = DeserializeMatrix(row["gun_stock_access"]?.ToString());
	}

	public static CraftAccessMatrixData DeserializeMatrix(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new CraftAccessMatrixData();
		}
		try
		{
			return JsonConvert.DeserializeObject<CraftAccessMatrixData>(json) ?? new CraftAccessMatrixData();
		}
		catch
		{
			return new CraftAccessMatrixData();
		}
	}

	public static string SerializeMatrix(CraftAccessMatrixData matrix)
	{
		return JsonConvert.SerializeObject(matrix ?? new CraftAccessMatrixData());
	}
}
