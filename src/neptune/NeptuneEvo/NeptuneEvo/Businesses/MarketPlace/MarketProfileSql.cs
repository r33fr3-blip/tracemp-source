using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace;

public static class MarketProfileSql
{
	public static async Task<bool> TryCasWriteStorageAsync(MySqlConnection connection, MySqlTransaction? tx, int uuid, string storageJson, DateTime nextExpiry, int expectedVersion, CancellationToken cancellationToken = default(CancellationToken))
	{
		bool result;
		await using (MySqlCommand cmd = ((tx == null) ? new MySqlCommand("INSERT INTO `e-dev_marketplace-profiles` (`uuid`,`storage`,`next_storage_expiry_at`,`storage_version`) VALUES (@uuid,@storage,@nextExpiry,@newVersion) ON DUPLICATE KEY UPDATE `storage`=IF(`storage_version`=@expected, VALUES(`storage`), `storage`), `next_storage_expiry_at`=IF(`storage_version`=@expected, VALUES(`next_storage_expiry_at`), `next_storage_expiry_at`), `storage_version`=IF(`storage_version`=@expected, VALUES(`storage_version`), `storage_version`)", connection) : new MySqlCommand("INSERT INTO `e-dev_marketplace-profiles` (`uuid`,`storage`,`next_storage_expiry_at`,`storage_version`) VALUES (@uuid,@storage,@nextExpiry,@newVersion) ON DUPLICATE KEY UPDATE `storage`=IF(`storage_version`=@expected, VALUES(`storage`), `storage`), `next_storage_expiry_at`=IF(`storage_version`=@expected, VALUES(`next_storage_expiry_at`), `next_storage_expiry_at`), `storage_version`=IF(`storage_version`=@expected, VALUES(`storage_version`), `storage_version`)", connection, tx)))
		{
			cmd.Parameters.AddWithValue("@storage", storageJson ?? "[]");
			cmd.Parameters.AddWithValue("@nextExpiry", nextExpiry);
			cmd.Parameters.AddWithValue("@newVersion", expectedVersion + 1);
			cmd.Parameters.AddWithValue("@uuid", uuid);
			cmd.Parameters.AddWithValue("@expected", expectedVersion);
			result = await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false) > 0;
		}
		return result;
	}

	public static async Task<MarketProfileAppendResult> EnsureEstateDeliveryEntryInTxAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, string deliveryKey, LotType lotType, string propertyData, DateTime endDate)
	{
		if (uuid <= 0)
		{
			throw new ArgumentOutOfRangeException("uuid");
		}
		if (string.IsNullOrEmpty(deliveryKey))
		{
			throw new ArgumentException("deliveryKey required", "deliveryKey");
		}
		if (string.IsNullOrEmpty(propertyData))
		{
			throw new ArgumentException("propertyData required", "propertyData");
		}
		if (lotType != LotType.House && lotType != LotType.Business && lotType != LotType.Atm && lotType != LotType.Vehicle)
		{
			throw new ArgumentOutOfRangeException("lotType");
		}
		string storageJson = null;
		int version = 0;
		bool found = false;
		await using (MySqlCommand select = new MySqlCommand("SELECT `storage`,`storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1 FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@uuid", uuid);
			await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				found = true;
				storageJson = (reader.IsDBNull(0) ? "[]" : reader.GetString(0));
				version = reader.GetInt32(1);
			}
		}
		List<StorageItem> storage = (string.IsNullOrWhiteSpace(storageJson) ? new List<StorageItem>() : (JsonConvert.DeserializeObject<List<StorageItem>>(storageJson) ?? new List<StorageItem>()));
		if (storage.Any((StorageItem x) => x != null && x.DeliveryKey == deliveryKey))
		{
			return new MarketProfileAppendResult
			{
				AlreadyPresent = true,
				StorageVersion = version,
				StorageJson = JsonConvert.SerializeObject(storage),
				NextExpiry = (Manager.ComputeNextStorageExpiryAt(storage) ?? Manager.StorageExpiryFarFuture),
				Storage = storage
			};
		}
		StorageItem storageItem = storage.FirstOrDefault((StorageItem x) => x != null && x.Type == lotType && x.Data == propertyData);
		if (storageItem != null)
		{
			if (string.IsNullOrEmpty(storageItem.DeliveryKey))
			{
				storageItem.DeliveryKey = deliveryKey;
			}
			if (storageItem.EndDate < endDate)
			{
				storageItem.EndDate = endDate;
			}
		}
		else
		{
			int id = ((storage.Count == 0) ? 1 : (storage.Max((StorageItem x) => x.Id) + 1));
			storage.Add(new StorageItem
			{
				Id = id,
				Type = lotType,
				Data = propertyData,
				EndDate = endDate,
				DeliveryKey = deliveryKey
			});
		}
		string nextJson = JsonConvert.SerializeObject(storage);
		DateTime nextExpiry = Manager.ComputeNextStorageExpiryAt(storage) ?? Manager.StorageExpiryFarFuture;
		int nextVersion = ((!found) ? 1 : (version + 1));
		if (!found)
		{
			await using MySqlCommand select = new MySqlCommand("INSERT INTO `e-dev_marketplace-profiles` (`uuid`,`storage`,`next_storage_expiry_at`,`storage_version`) VALUES (@uuid,@storage,@nextExpiry,1)", connection, tx);
			select.Parameters.AddWithValue("@uuid", uuid);
			select.Parameters.AddWithValue("@storage", nextJson);
			select.Parameters.AddWithValue("@nextExpiry", nextExpiry);
			await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			await using MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-profiles` SET `storage`=@storage,`next_storage_expiry_at`=@nextExpiry,`storage_version`=@next WHERE `uuid`=@uuid AND `storage_version`=@expected", connection, tx);
			select.Parameters.AddWithValue("@storage", nextJson);
			select.Parameters.AddWithValue("@nextExpiry", nextExpiry);
			select.Parameters.AddWithValue("@next", nextVersion);
			select.Parameters.AddWithValue("@uuid", uuid);
			select.Parameters.AddWithValue("@expected", version);
			if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException($"marketplace profile cas miss uuid={uuid}");
			}
		}
		return new MarketProfileAppendResult
		{
			AlreadyPresent = false,
			StorageVersion = nextVersion,
			StorageJson = nextJson,
			NextExpiry = nextExpiry,
			Storage = storage
		};
	}

	public static async Task<MarketProfileAppendResult> EnsureDeliveryEntriesInTxAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, string deliveryKey, LotType lotType, IReadOnlyList<int> sqlIds, DateTime endDate)
	{
		if (uuid <= 0)
		{
			throw new ArgumentOutOfRangeException("uuid");
		}
		if (string.IsNullOrEmpty(deliveryKey))
		{
			throw new ArgumentException("deliveryKey required", "deliveryKey");
		}
		string storageJson = null;
		int version = 0;
		bool found = false;
		await using (MySqlCommand select = new MySqlCommand("SELECT `storage`,`storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1 FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@uuid", uuid);
			await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				found = true;
				storageJson = (reader.IsDBNull(0) ? "[]" : reader.GetString(0));
				version = reader.GetInt32(1);
			}
		}
		List<StorageItem> storage = (string.IsNullOrWhiteSpace(storageJson) ? new List<StorageItem>() : (JsonConvert.DeserializeObject<List<StorageItem>>(storageJson) ?? new List<StorageItem>()));
		if (storage.Any((StorageItem x) => x != null && x.DeliveryKey == deliveryKey))
		{
			return new MarketProfileAppendResult
			{
				AlreadyPresent = true,
				StorageVersion = version,
				StorageJson = JsonConvert.SerializeObject(storage),
				NextExpiry = (Manager.ComputeNextStorageExpiryAt(storage) ?? Manager.StorageExpiryFarFuture),
				Storage = storage
			};
		}
		bool flag = false;
		int id = ((storage.Count == 0) ? 1 : (storage.Max((StorageItem x) => x.Id) + 1));
		bool flag2 = false;
		foreach (int item in sqlIds ?? Array.Empty<int>())
		{
			if (item <= 0)
			{
				continue;
			}
			string sqlIdStr = item.ToString();
			StorageItem storageItem = storage.FirstOrDefault((StorageItem x) => x != null && (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == sqlIdStr);
			if (storageItem != null)
			{
				if (!flag2 && string.IsNullOrEmpty(storageItem.DeliveryKey))
				{
					storageItem.DeliveryKey = deliveryKey;
					flag2 = true;
					flag = true;
				}
				if (storageItem.EndDate < endDate)
				{
					storageItem.EndDate = endDate;
					flag = true;
				}
			}
			else
			{
				storage.Add(new StorageItem
				{
					Id = id++,
					Type = lotType,
					Data = sqlIdStr,
					EndDate = endDate,
					DeliveryKey = ((!flag2) ? deliveryKey : null)
				});
				flag2 = true;
				flag = true;
			}
		}
		if (!flag2 && sqlIds != null && sqlIds.Count > 0)
		{
			string primary = sqlIds.First((int num) => num > 0).ToString();
			StorageItem storageItem2 = storage.FirstOrDefault((StorageItem x) => x != null && (x.Type == LotType.Item || x.Type == LotType.Clothes) && x.Data == primary);
			if (storageItem2 != null)
			{
				storageItem2.DeliveryKey = deliveryKey;
				flag = true;
			}
			else
			{
				storage.Add(new StorageItem
				{
					Id = id,
					Type = lotType,
					Data = primary,
					EndDate = endDate,
					DeliveryKey = deliveryKey
				});
				flag = true;
			}
		}
		if (!flag & found)
		{
			return new MarketProfileAppendResult
			{
				AlreadyPresent = false,
				StorageVersion = version,
				StorageJson = JsonConvert.SerializeObject(storage),
				NextExpiry = (Manager.ComputeNextStorageExpiryAt(storage) ?? Manager.StorageExpiryFarFuture),
				Storage = storage
			};
		}
		string nextJson = JsonConvert.SerializeObject(storage);
		DateTime nextExpiry = Manager.ComputeNextStorageExpiryAt(storage) ?? Manager.StorageExpiryFarFuture;
		int nextVersion = ((!found) ? 1 : (version + 1));
		if (!found)
		{
			await using MySqlCommand select = new MySqlCommand("INSERT INTO `e-dev_marketplace-profiles` (`uuid`,`storage`,`next_storage_expiry_at`,`storage_version`) VALUES (@uuid,@storage,@nextExpiry,1)", connection, tx);
			select.Parameters.AddWithValue("@uuid", uuid);
			select.Parameters.AddWithValue("@storage", nextJson);
			select.Parameters.AddWithValue("@nextExpiry", nextExpiry);
			await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			await using MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-profiles` SET `storage`=@storage,`next_storage_expiry_at`=@nextExpiry,`storage_version`=@next WHERE `uuid`=@uuid AND `storage_version`=@expected", connection, tx);
			select.Parameters.AddWithValue("@storage", nextJson);
			select.Parameters.AddWithValue("@nextExpiry", nextExpiry);
			select.Parameters.AddWithValue("@next", nextVersion);
			select.Parameters.AddWithValue("@uuid", uuid);
			select.Parameters.AddWithValue("@expected", version);
			if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException($"marketplace profile cas miss uuid={uuid}");
			}
		}
		return new MarketProfileAppendResult
		{
			AlreadyPresent = false,
			StorageVersion = nextVersion,
			StorageJson = nextJson,
			NextExpiry = nextExpiry,
			Storage = storage
		};
	}

	public static async Task<MarketProfileAppendResult?> RemoveStorageEntryInTxAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, LotType lotType, string propertyData)
	{
		int num = await RemoveStorageEntryIfPresentInTxAsync(connection, tx, uuid, lotType, propertyData).ConfigureAwait(continueOnCapturedContext: false);
		return (num > 0) ? new MarketProfileAppendResult
		{
			StorageVersion = num
		} : null;
	}

	public static async Task<int> RemoveStorageEntryIfPresentInTxAsync(MySqlConnection connection, MySqlTransaction tx, int uuid, LotType lotType, string propertyData)
	{
		if (uuid <= 0)
		{
			throw new ArgumentOutOfRangeException("uuid");
		}
		if (string.IsNullOrEmpty(propertyData))
		{
			throw new ArgumentException("propertyData required", "propertyData");
		}
		string storageJson = null;
		int version = 0;
		bool found = false;
		await using (MySqlCommand select = new MySqlCommand("SELECT `storage`,`storage_version` FROM `e-dev_marketplace-profiles` WHERE `uuid`=@uuid LIMIT 1 FOR UPDATE", connection, tx))
		{
			select.Parameters.AddWithValue("@uuid", uuid);
			await using MySqlDataReader reader = await select.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				found = true;
				storageJson = (reader.IsDBNull(0) ? "[]" : reader.GetString(0));
				version = reader.GetInt32(1);
			}
		}
		if (!found)
		{
			return 0;
		}
		List<StorageItem> list = (string.IsNullOrWhiteSpace(storageJson) ? new List<StorageItem>() : (JsonConvert.DeserializeObject<List<StorageItem>>(storageJson) ?? new List<StorageItem>()));
		StorageItem storageItem = list.FirstOrDefault((StorageItem x) => x != null && x.Type == lotType && x.Data == propertyData);
		if (storageItem == null)
		{
			return 0;
		}
		list.Remove(storageItem);
		string value = JsonConvert.SerializeObject(list);
		DateTime dateTime = Manager.ComputeNextStorageExpiryAt(list) ?? Manager.StorageExpiryFarFuture;
		int nextVersion = version + 1;
		await using (MySqlCommand select = new MySqlCommand("UPDATE `e-dev_marketplace-profiles` SET `storage`=@storage,`next_storage_expiry_at`=@nextExpiry,`storage_version`=@next WHERE `uuid`=@uuid AND `storage_version`=@expected", connection, tx))
		{
			select.Parameters.AddWithValue("@storage", value);
			select.Parameters.AddWithValue("@nextExpiry", dateTime);
			select.Parameters.AddWithValue("@next", nextVersion);
			select.Parameters.AddWithValue("@uuid", uuid);
			select.Parameters.AddWithValue("@expected", version);
			if (await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException($"marketplace profile cas miss uuid={uuid}");
			}
		}
		return nextVersion;
	}
}
