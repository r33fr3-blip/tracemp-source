using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Utils;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Inventory;

public static class InventoryItemRetirement
{
	private static readonly int[] ReplacedIds = new int[8] { 29, 643, 656, 657, 658, 659, 660, 661 };

	private const string RemovedIds = "21,24,25,27,28,279,670,671,672,678,679";

	public static ItemId Resolve(ItemId itemId)
	{
		switch ((int)itemId)
		{
		case 29:
			return ItemId.ArmDrink2;
		case 643:
			return ItemId.PitStopToast;
		case 656:
			return ItemId.PistolAmmo;
		case 657:
		case 660:
			return ItemId.ShotgunsAmmo;
		case 658:
		case 659:
			return ItemId.RiflesAmmo;
		case 661:
			return ItemId.SMGAmmo;
		default:
			return itemId;
		}
	}

	public static bool IsRemoved(ItemId itemId)
	{
		switch ((int)itemId)
		{
		case 21:
		case 24:
		case 25:
		case 27:
		case 28:
		case 279:
		case 670:
		case 671:
		case 672:
		case 678:
		case 679:
			return true;
		default:
			return false;
		}
	}

	public static bool IsRemovedLotData(int type, string? data)
	{
		if ((type != 4 && type != 6) || string.IsNullOrEmpty(data))
		{
			return false;
		}
		int num = data.IndexOf("@@", StringComparison.Ordinal);
		if (num > 0 && int.TryParse(data.Substring(0, num), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			if (!IsRemoved((ItemId)result))
			{
				return MaterialSupplyRules.IsCargo((ItemId)result);
			}
			return true;
		}
		return false;
	}

	public static string? ResolveLotData(int type, string? data)
	{
		if ((type != 4 && type != 6) || string.IsNullOrEmpty(data))
		{
			return data;
		}
		int num = data.IndexOf("@@", StringComparison.Ordinal);
		if (num <= 0 || !int.TryParse(data.Substring(0, num), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return data;
		}
		ItemId itemId = Resolve((ItemId)result);
		if (itemId != (ItemId)result)
		{
			int num2 = (int)itemId;
			return num2.ToString(CultureInfo.InvariantCulture) + data.Substring(num);
		}
		return data;
	}

	public static async Task NormalizeAsync(CancellationToken cancellationToken)
	{
		using (SqlExecutionScope.Enter(cancellationToken))
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			HashSet<string> tables = new HashSet<string>(StringComparer.Ordinal);
			await using (MySqlCommand schema = new MySqlCommand("SELECT `TABLE_NAME` FROM `INFORMATION_SCHEMA`.`TABLES` WHERE `TABLE_SCHEMA`=DATABASE() AND `TABLE_NAME` IN ('items_data','item_drops','e-dev_marketplace-items','e-dev_marketplace-auction','alcoclubs')", connection))
			{
				await using MySqlDataReader reader = await schema.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					tables.Add(reader.GetString(0));
				}
			}
			if (!tables.Contains("items_data"))
			{
				throw new InvalidOperationException("Inventory retirement requires items_data");
			}
			await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			string ids = string.Join(",", ReplacedIds);
			string itemCase = "CASE `item_id` " + string.Join(" ", ReplacedIds.Select((int id) => $"WHEN {id} THEN {(int)Resolve((ItemId)id)}")) + " ELSE `item_id` END";
			await using (MySqlCommand schema = new MySqlCommand("UPDATE `items_data` SET `item_id`=" + itemCase + ",`row_version`=`row_version`+1 WHERE `item_id` IN (" + ids + ")", connection, transaction))
			{
				await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (tables.Contains("item_drops"))
			{
				await using (MySqlCommand drops = new MySqlCommand("UPDATE `item_drops` SET `item_id`=" + itemCase + ",`row_version`=`row_version`+1 WHERE `item_id` IN (" + ids + ")", connection, transaction))
				{
					await drops.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				await using MySqlCommand schema = new MySqlCommand("UPDATE `item_drops` SET `status`='expired',`row_version`=`row_version`+1,`updated_at`=@now,`expires_at`=@now WHERE `status`='ground' AND `item_id` IN (21,24,25,27,28,279,670,671,672,678,679,13,648,649)", connection, transaction);
				schema.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			await using (MySqlCommand schema = new MySqlCommand("DELETE FROM `items_data` WHERE `item_id` IN (21,24,25,27,28,279,670,671,672,678,679)", connection, transaction))
			{
				await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			List<(int Uuid, string SqlId)> materialStorageRows = new List<(int, string)>();
			await using (MySqlCommand schema = new MySqlCommand("SELECT `data_id`,`auto_id` FROM `items_data` WHERE `item_id` IN (13,648,649,650,651,652) AND `data_id` REGEXP '^marketStorage_[0-9]+$' ORDER BY `data_id`,`auto_id` FOR UPDATE", connection, transaction))
			{
				await using MySqlDataReader reader = await schema.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (int.TryParse(reader.GetString(0).Substring(14), out var result) && result > 0)
					{
						materialStorageRows.Add((result, reader.GetInt32(1).ToString(CultureInfo.InvariantCulture)));
					}
				}
			}
			foreach (var row in materialStorageRows)
			{
				LotType[] array = new LotType[2]
				{
					LotType.Item,
					LotType.Clothes
				};
				foreach (LotType type in array)
				{
					while (await MarketProfileSql.RemoveStorageEntryInTxAsync(connection, transaction, row.Uuid, type, row.SqlId).ConfigureAwait(continueOnCapturedContext: false) != null)
					{
					}
				}
			}
			await using (MySqlCommand schema = new MySqlCommand("DELETE FROM `items_data` WHERE `item_id` IN (13,648,649,650,651,652) AND NOT (COALESCE(`data_id`,'') REGEXP '^Fraction_[0-9]+$' AND COALESCE(`location`,'')='Fraction' OR COALESCE(`data_id`,'') REGEXP '^Organization_[0-9]+$' AND COALESCE(`location`,'')='Organization' OR COALESCE(`data_id`,'') REGEXP '^vehicle_[0-9]+$' AND COALESCE(`location`,'')='vehicle' OR `item_id` IN (650,651,652) AND COALESCE(`location`,'')='ground' AND COALESCE(`data_id`,'') REGEXP '^(drop_|dp)')", connection, transaction))
			{
				await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			string lotId = "CAST(SUBSTRING_INDEX(`data`,'@@',1) AS UNSIGNED)";
			string lotCase = "CASE " + lotId + " " + string.Join(" ", ReplacedIds.Select((int id) => $"WHEN {id} THEN {(int)Resolve((ItemId)id)}")) + " END";
			string[] array2 = new string[2] { "e-dev_marketplace-items", "e-dev_marketplace-auction" };
			foreach (string text in array2)
			{
				if (tables.Contains(text))
				{
					await using MySqlCommand schema = new MySqlCommand("UPDATE `" + text + "` SET `data`=CONCAT(" + lotCase + ",SUBSTRING(`data`,LOCATE('@@',`data`))) WHERE `type` IN (@item,@clothes) AND LOCATE('@@',`data`)>0 AND " + lotId + " IN (" + ids + ")", connection, transaction);
					schema.Parameters.AddWithValue("@item", 4);
					schema.Parameters.AddWithValue("@clothes", 6);
					await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			if (tables.Contains("alcoclubs"))
			{
				await using MySqlCommand schema = new MySqlCommand("UPDATE `alcoclubs` SET `alco2`=CASE WHEN `id`=@armenian THEN `alco1`+`alco2` ELSE 0 END,`alco3`=CASE WHEN `id` IN (@lcn,@yakuza) THEN 0 ELSE `alco3` END,`alco1`=CASE WHEN `id`=@armenian THEN 0 ELSE `alco1` END WHERE `id` IN (@lcn,@russian,@yakuza,@armenian)", connection, transaction);
				schema.Parameters.AddWithValue("@lcn", 10);
				schema.Parameters.AddWithValue("@russian", 11);
				schema.Parameters.AddWithValue("@yakuza", 12);
				schema.Parameters.AddWithValue("@armenian", 13);
				await schema.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}
}
