using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal static class RouletteCaseStore
{
	public static async Task<List<RouletteCaseData>> LoadAsync()
	{
		using MySqlCommand command = new MySqlCommand("SELECT * FROM roulette_cases ORDER BY sort_order,case_id");
		using DataTable dataTable = (await MySQL.ReadAsync(command).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Case catalog query failed");
		List<RouletteCaseData> list = new List<RouletteCaseData>();
		foreach (DataRow item in dataTable.Rows.OfType<DataRow>())
		{
			list.Add(new RouletteCaseData((string)item["name"], (int)item["price"], (string)item["image"], (string)item["description"], (int)item["case_id"], (int)item["price_rub"], (int)item["return_tc"])
			{
				StartsAt = ((item["starts_at"] == DBNull.Value) ? ((DateTime?)null) : ((DateTime?)item["starts_at"])),
				EndsAt = ((item["ends_at"] == DBNull.Value) ? ((DateTime?)null) : ((DateTime?)item["ends_at"])),
				Status = (string)item["status"],
				Main = Convert.ToBoolean(item["is_main"]),
				IsReadonly = Convert.ToBoolean(item["is_readonly"]),
				DisabledBuy = Convert.ToBoolean(item["disabled_buy"]),
				Discount = Convert.ToInt32(item["discount"]),
				Limit = ((item["limit_count"] == DBNull.Value) ? ((int?)null) : ((int?)item["limit_count"])),
				Sold = (int)item["sold_count"],
				SortOrder = (int)item["sort_order"],
				Servers = (JsonConvert.DeserializeObject<int[]>((string)item["servers"]) ?? Array.Empty<int>())
			});
		}
		return list;
	}

	public static Task BoughtAsync(int id, int count)
	{
		return Trigger.RunOnMainThreadAsync(checked(() =>
		{
			RouletteCaseData rouletteCaseData = Repository.RouletteCasesData.Find((RouletteCaseData row) => row.CaseId == id);
			if (rouletteCaseData != null)
			{
				rouletteCaseData.Sold += count;
			}
		}), "BoughtAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\RouletteCaseStore.cs", 38);
	}

	public static async Task<bool> PurchaseAsync(MySqlConnection connection, MySqlTransaction transaction, StorefrontPurchase purchase, CancellationToken token)
	{
		if (!purchase.CaseCatalogId.HasValue)
		{
			return true;
		}
		int value = purchase.CaseCatalogId.Value;
		if (purchase.Cases.Count != 1 || !purchase.Cases.TryGetValue((byte)value, out var value2))
		{
			return false;
		}
		bool result;
		await using (MySqlCommand command = new MySqlCommand("UPDATE roulette_cases SET sold_count=sold_count+@count WHERE case_id=@id AND (status='enabled' OR JSON_CONTAINS(servers,@server)) AND disabled_buy=0 AND (starts_at IS NULL OR starts_at<=UTC_TIMESTAMP()) AND (ends_at IS NULL OR ends_at>UTC_TIMESTAMP()) AND (limit_count IS NULL OR sold_count+@count<=limit_count) AND FLOOR(IF(@trace,price,price_rub)*(100-discount)/100)*@count=@price AND @price>0", connection, transaction))
		{
			command.Parameters.AddWithValue("@server", Main.ServerNumber.ToString(CultureInfo.InvariantCulture));
			command.Parameters.AddWithValue("@id", value);
			command.Parameters.AddWithValue("@count", value2);
			command.Parameters.AddWithValue("@trace", purchase.UseTraceCoins);
			command.Parameters.AddWithValue("@price", purchase.Price);
			result = await command.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}
}
