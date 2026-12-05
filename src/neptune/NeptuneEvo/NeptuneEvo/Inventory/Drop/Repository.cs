using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Drop.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Inventory.Drop;

public class Repository
{
	public class GroundPickupTimestamp
	{
		public DateTime PickupTime { get; set; }

		public int PlayerId { get; set; }
	}

	private static readonly nLog Log = new nLog("Inventory.Drop.Repository");

	private static int _dropControlRunning;

	private static ConcurrentDictionary<GTANetworkAPI.Object, DropData> DropsData = new ConcurrentDictionary<GTANetworkAPI.Object, DropData>();

	private static ConcurrentDictionary<int, GroundPickupTimestamp> GroundPickupTimestamps = new ConcurrentDictionary<int, GroundPickupTimestamp>();

	public static void SaveGroundPickupTimestamp(int sqlId, int playerId)
	{
		if (sqlId > 0)
		{
			GroundPickupTimestamps[sqlId] = new GroundPickupTimestamp
			{
				PickupTime = DateTime.Now,
				PlayerId = playerId
			};
		}
	}

	public static GroundPickupTimestamp? GetGroundPickupTimestamp(int sqlId)
	{
		if (sqlId > 0 && GroundPickupTimestamps.TryGetValue(sqlId, out GroundPickupTimestamp value))
		{
			return value;
		}
		return null;
	}

	public static void RemoveGroundPickupTimestamp(int sqlId)
	{
		if (sqlId > 0)
		{
			GroundPickupTimestamps.TryRemove(sqlId, out GroundPickupTimestamp _);
		}
	}

	public static ConcurrentDictionary<int, GroundPickupTimestamp> GetAllGroundPickupTimestamps()
	{
		return GroundPickupTimestamps;
	}

	public static void OnResourceStart()
	{
		EconomyEffects.Register("inventory:ground_spawn:", async (string? payload) =>
		{
			if (!ulong.TryParse(payload, out var id) || id == 0L)
			{
				throw new InvalidOperationException("Invalid ground drop effect");
			}
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			ItemDropStore.DropRow row = await ItemDropStore.ReadGroundAsync(connection, id).ConfigureAwait(continueOnCapturedContext: false);
			if (row != null)
			{
				await Trigger.RunOnMainThreadAsync(() => SpawnDropObject(row, null), "OnResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 86).ConfigureAwait(continueOnCapturedContext: false);
			}
		});
		Timers.Start("dropControl", 30000, () =>
		{
			DropControlAsync();
		});
		Timers.Start("groundPickupCleanup", 60000, () =>
		{
			CleanupExpiredGroundPickups();
		});
		try
		{
			LoadGroundDropsFromDb();
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart LoadGroundDropsFromDb Exception: {arg}");
		}
	}

	private static void CleanupExpiredGroundPickups()
	{
		try
		{
			DateTime now = DateTime.Now;
			List<int> list = new List<int>();
			foreach (KeyValuePair<int, GroundPickupTimestamp> groundPickupTimestamp in GroundPickupTimestamps)
			{
				if ((now - groundPickupTimestamp.Value.PickupTime).TotalSeconds >= 5.0)
				{
					list.Add(groundPickupTimestamp.Key);
				}
			}
			foreach (int item in list)
			{
				GroundPickupTimestamps.TryRemove(item, out GroundPickupTimestamp _);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CleanupExpiredGroundPickups Exception: " + ex.ToString());
		}
	}

	private static async Task DropControlAsync()
	{
		if (Interlocked.CompareExchange(ref _dropControlRunning, 1, 0) != 0)
		{
			return;
		}
		try
		{
			await Trigger.RunOnMainThreadAsync(DespawnStaleExpiredDrops, "DropControlAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 134).ConfigureAwait(continueOnCapturedContext: false);
			List<GTANetworkAPI.Object> myObjects = (from d in DropsData
				where DateTime.Now >= d.Value.DeleteTime
				select d.Key).ToList();
			for (int offset = 0; offset < myObjects.Count; offset += 24)
			{
				List<GTANetworkAPI.Object> list = myObjects.Skip(offset).Take(24).ToList();
				List<(GTANetworkAPI.Object, DropData)> list2 = new List<(GTANetworkAPI.Object, DropData)>();
				foreach (GTANetworkAPI.Object item in list)
				{
					if (TryClaimDrop(item, out DropData dropData))
					{
						list2.Add((item, dropData));
					}
				}
				foreach (var entry in list2)
				{
					try
					{
						await FinalizeDropObjectAsync(entry.Item1, entry.Item2).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"Drop expiry failed DropId={entry.Item2.DropId}: {arg}");
					}
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"DropControlAsync Exception: {arg2}");
		}
		finally
		{
			Interlocked.Exchange(ref _dropControlRunning, 0);
		}
	}

	private static MySqlConnection OpenMainConnection()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MySqlConnection mySqlConnection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		mySqlConnection.Open();
		return mySqlConnection;
	}

	private static void LoadGroundDropsFromDb()
	{
		using (MySqlConnection mySqlConnection = OpenMainConnection())
		{
			using MySqlTransaction mySqlTransaction = mySqlConnection.BeginTransaction();
			try
			{
				ItemDropStore.ExpirePastDueAsync(mySqlConnection, mySqlTransaction).GetAwaiter().GetResult();
				mySqlTransaction.Commit();
			}
			catch
			{
				try
				{
					mySqlTransaction.Rollback();
				}
				catch
				{
				}
				throw;
			}
		}
		List<ItemDropStore.DropRow> list;
		using (MySqlConnection connection = OpenMainConnection())
		{
			list = ItemDropStore.LoadGroundForBootAsync(connection).GetAwaiter().GetResult()
				.ToList();
		}
		foreach (ItemDropStore.DropRow item in list)
		{
			try
			{
				SpawnDropObject(item, null);
			}
			catch (Exception arg)
			{
				Log.Write($"LoadGroundDropsFromDb spawn Exception id={item.Id}: {arg}");
			}
		}
		Log.Write($"Ground drops loaded ({list.Count})");
	}

	private static void DespawnStaleExpiredDrops()
	{
		for (int i = 0; i < 24; i++)
		{
			if (!ItemDropStore.TryDequeueStaleExpiredDropId(out var dropId))
			{
				break;
			}
			GTANetworkAPI.Object obj = null;
			foreach (KeyValuePair<GTANetworkAPI.Object, DropData> dropsDatum in DropsData)
			{
				if (dropsDatum.Value != null && dropsDatum.Value.DropId == dropId)
				{
					obj = dropsDatum.Key;
					break;
				}
			}
			if (obj == null || !DropsData.TryRemove(obj, out DropData _))
			{
				continue;
			}
			try
			{
				if (obj.Exists)
				{
					obj.Delete();
				}
			}
			catch
			{
			}
		}
	}

	private static GTANetworkAPI.Object? SpawnDropObject(ItemDropStore.DropRow row, ExtPlayer? owner, float? rotX = null, float? rotY = null, float? rotZ = null)
	{
		DespawnStaleExpiredDrops();
		if (DropsData.Any((KeyValuePair<GTANetworkAPI.Object, DropData> entry) => entry.Value.DropId == row.Id))
		{
			return null;
		}
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue((ItemId)row.ItemId, out ItemsInfo value))
		{
			return null;
		}
		GTANetworkAPI.Object obj = NAPI.Object.CreateObject(CraftProductCrates.GroundModel((ItemId)row.ItemId, row.Data, value.Model), new Vector3(row.X, row.Y, row.Z), new Vector3(rotX ?? value.RotOffset.X, rotY ?? value.RotOffset.Y, rotZ ?? value.RotOffset.Z), byte.MaxValue, (uint)row.Dimension);
		if (obj == null)
		{
			return null;
		}
		InventoryItemData item = new InventoryItemData(row.ItemSqlId, (ItemId)row.ItemId, row.Count, row.Data ?? "")
		{
			Price = row.Price
		};
		DropData value2 = new DropData
		{
			Item = item,
			DeleteTime = row.ExpiresAt,
			DropId = row.Id,
			RowVersion = row.RowVersion,
			Player = owner
		};
		DropsData[obj] = value2;
		ApplyDropSharedData(obj, item, owner);
		return obj;
	}

	private static void ApplyDropSharedData(GTANetworkAPI.Object obj, InventoryItemData item, ExtPlayer? owner)
	{
		try
		{
			string text = item.Data;
			if (item.ItemId == ItemId.CarKey)
			{
				text = NeptuneEvo.Chars.Repository.GetVehicleName(text);
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>
			{
				{ "ItemId", item.ItemId },
				{ "Count", item.Count },
				{
					"Data",
					text ?? string.Empty
				}
			};
			NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo value);
			if (value != null && !string.IsNullOrEmpty(value.Name))
			{
				dictionary["Name"] = value.Name;
			}
			if (TryResolveDropCondition(item, value, out var condition, out var limit))
			{
				dictionary["Condition"] = condition;
				dictionary["Limit"] = limit;
				dictionary["Wear"] = Math.Max(0, Math.Min(100, (int)Math.Floor((double)condition * 100.0 / (double)Math.Max(1, limit))));
			}
			else
			{
				int? num = TryResolveDropWearPercent(item, value);
				if (num.HasValue)
				{
					dictionary["Wear"] = num.Value;
				}
			}
			DropData value2;
			if (FoodItemService.GetConditionLimit(item.ItemId) > 0 && FoodItemService.TryGetConditionPercent(item.ItemId, item.Data, DateTime.UtcNow, out var percent))
			{
				dictionary["FoodCondition"] = percent;
				dictionary["Wear"] = percent;
			}
			else if (IsFoodLikeDrop(value) && DropsData.TryGetValue(obj, out value2) && value2.DeleteTime != default(DateTime))
			{
				int num2 = 15;
				if (num2 < 1)
				{
					num2 = 15;
				}
				double num3 = Math.Max(0.0, (value2.DeleteTime - ServerTime.NowMsk).TotalMilliseconds);
				double val = (double)num2 * 60000.0;
				dictionary["ExpiresAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + (long)num3;
				dictionary["TtlMinutes"] = num2;
				dictionary["FoodCondition"] = Math.Max(0, Math.Min(100, (int)Math.Round(num3 * 100.0 / Math.Max(1.0, val))));
			}
			if (owner != null)
			{
				dictionary.Add("pId", owner.Value);
			}
			obj.SetSharedData("DropData", JsonConvert.SerializeObject(dictionary));
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyDropSharedData Exception: {arg}");
		}
	}

	private static bool IsFoodLikeDrop(ItemsInfo? info)
	{
		if (info == null)
		{
			return false;
		}
		return info.functionType == newItemType.Eat;
	}

	private static bool TryResolveDropCondition(InventoryItemData item, ItemsInfo? info, out int condition, out int limit)
	{
		condition = 0;
		limit = 0;
		try
		{
			if (BodyArmorCatalog.IsBodyArmor(item.ItemId))
			{
				limit = BodyArmorCatalog.GetMaxArmor(item.ItemId);
				if (limit <= 0)
				{
					return false;
				}
				int num = BodyArmorSerial.ParseArmorHpFromItemData(item.Data ?? "", limit);
				condition = ((num < 0) ? limit : Math.Clamp(num, 0, limit));
				return true;
			}
			if (info != null && info.functionType == newItemType.Weapons)
			{
				if (!CustomDamage.WeaponsHP.TryGetValue(item.ItemId, out limit))
				{
					limit = 100;
				}
				if (limit <= 0)
				{
					return false;
				}
				condition = limit;
				if (!string.IsNullOrEmpty(item.Data) && item.Data.Contains("_"))
				{
					string[] array = item.Data.Replace("_CACHE", "").Split('_');
					if (array.Length >= 2 && int.TryParse(array[1], out var result))
					{
						condition = Math.Clamp(result, 0, limit);
					}
				}
				return true;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryResolveDropCondition Exception: {arg}");
		}
		return false;
	}

	private static int? TryResolveDropWearPercent(InventoryItemData item, ItemsInfo? info)
	{
		try
		{
			if (TryResolveDropCondition(item, info, out var condition, out var limit) && limit > 0)
			{
				return Math.Max(0, Math.Min(100, (int)Math.Floor((double)condition * 100.0 / (double)limit)));
			}
			if (!string.IsNullOrEmpty(item.Data) && !item.Data.Contains("_") && double.TryParse(item.Data, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result >= 0.0 && result <= 100.0)
			{
				return (int)Math.Round(result);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryResolveDropWearPercent Exception: {arg}");
		}
		return null;
	}

	public static bool TryDropPartialFromSlot(ExtPlayer player, string dataId, string location, short slotId, int dropCount, float posX, float posY, float posZ, bool isMy = false)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("TryDropPartialFromSlot cannot run on Main; use TryDropPartialFromSlotAsync");
		}
		return TryDropPartialFromSlotAsync(player, dataId, location, slotId, dropCount, posX, posY, posZ, isMy).GetAwaiter().GetResult();
	}

	public static async Task<bool> TryDropPartialFromSlotAsync(ExtPlayer player, string dataId, string location, short slotId, int dropCount, float posX, float posY, float posZ, bool isMy = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location) || dropCount <= 0)
			{
				return false;
			}
			int dim = (int)UpdateData.GetPlayerDimension(player);
			(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result;
			try
			{
				result = await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(dataId), async (CancellationToken ct) =>
				{
					MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
					(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result2;
					await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
					{
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? tuple;
						await using (MySqlTransaction tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? partial = await ItemDropStore.DropPartialFromSlotAsync(connection, tx, dataId, location, slotId, dropCount, posX, posY, posZ, dim, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								if (!partial.HasValue)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = null;
								}
								else
								{
									await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									ItemDropStore.PublishCommittedCleanup(tx);
									tuple = partial;
								}
							}
							catch
							{
								try
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
								throw;
							}
						}
						result2 = tuple;
					}
					return result2;
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"TryDropPartialFromSlotAsync ItemDropStore Exception: {arg}");
				return false;
			}
			if (!result.HasValue)
			{
				return false;
			}
			try
			{
				await ApplySourceSnapsAsync(player, dataId, location, result.Value.Source).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg2)
			{
				Log.Write($"Drop committed projection failed dropId={result.Value.Drop.Id} uuid={characterData.UUID}: {arg2}", nLog.Type.Error);
			}
			ItemDropStore.DropRow drop = result.Value.Drop;
			ExtPlayer owner = (isMy ? player : null);
			await Trigger.RunOnMainThreadAsync(() => SpawnDropObject(drop, owner), "TryDropPartialFromSlotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 485).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg3)
		{
			Log.Write($"TryDropPartialFromSlotAsync Exception: {arg3}");
			return false;
		}
	}

	public static async Task ReleaseCarriedCrateAsync(int uuid, InventoryItemData expected, Vector3 position, int dimension)
	{
		string bag = $"char_{uuid}";
		(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result = await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(bag), async (CancellationToken ct) =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result2;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? tuple;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? dropped = await ItemDropStore.TransferFullFromSlotAsync(connection, tx, bag, "carry", (short)expected.Index, expected.SqlId, position.X, position.Y, position.Z - 1f, dimension, uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (!dropped.HasValue)
					{
						tuple = dropped;
					}
					else
					{
						await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						ItemDropStore.PublishCommittedCleanup(tx);
						tuple = dropped;
					}
				}
				result2 = tuple;
			}
			return result2;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (result.HasValue)
		{
			await InventoryDomainService.ApplyLocalProjectionAsync(result.Value.Source.ToList()).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() => SpawnDropObject(result.Value.Drop, null), "ReleaseCarriedCrateAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 515).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static bool TryDropFullFromSlot(ExtPlayer player, string dataId, string location, short slotId, InventoryItemData expected, float posX, float posY, float posZ, float rotX = 0f, float rotY = 0f, float rotZ = 0f, bool isMy = false)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("TryDropFullFromSlot cannot run on Main; use TryDropFullFromSlotAsync");
		}
		return TryDropFullFromSlotAsync(player, dataId, location, slotId, expected, posX, posY, posZ, rotX, rotY, rotZ, isMy).GetAwaiter().GetResult();
	}

	public static async Task<bool> TryDropFullFromSlotAsync(ExtPlayer player, string dataId, string location, short slotId, InventoryItemData expected, float posX, float posY, float posZ, float rotX = 0f, float rotY = 0f, float rotZ = 0f, bool isMy = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || expected == null || expected.ItemId == ItemId.Debug)
			{
				return false;
			}
			if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location))
			{
				return false;
			}
			if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(expected.ItemId, out ItemsInfo _))
			{
				return false;
			}
			if (expected.ItemId == ItemId.StationaryShield)
			{
				return await StationaryShieldService.TryPlaceAsync(player, location, slotId, expected, new Vector3(posX, posY, posZ), rotZ).ConfigureAwait(continueOnCapturedContext: false);
			}
			int dim = (int)UpdateData.GetPlayerDimension(player);
			(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result;
			try
			{
				result = await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(dataId), async (CancellationToken ct) =>
				{
					MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
					(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? result2;
					await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
					{
						await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? tuple;
						await using (MySqlTransaction tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
						{
							try
							{
								(IReadOnlyList<ItemLedger.MutationSnap> Source, ItemDropStore.DropRow Drop)? full = await ItemDropStore.TransferFullFromSlotAsync(connection, tx, dataId, location, slotId, expected.SqlId, posX, posY, posZ, dim, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
								if (!full.HasValue)
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple = null;
								}
								else
								{
									await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
									ItemDropStore.PublishCommittedCleanup(tx);
									tuple = full;
								}
							}
							catch
							{
								try
								{
									await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
								throw;
							}
						}
						result2 = tuple;
					}
					return result2;
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"TryDropFullFromSlotAsync ItemDropStore Exception: {arg}");
				return false;
			}
			if (!result.HasValue)
			{
				return false;
			}
			try
			{
				await ApplySourceSnapsAsync(player, dataId, location, result.Value.Source).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg2)
			{
				Log.Write($"Drop committed projection failed dropId={result.Value.Drop.Id} uuid={characterData.UUID}: {arg2}", nLog.Type.Error);
			}
			ItemDropStore.DropRow drop = result.Value.Drop;
			ExtPlayer owner = (isMy ? player : null);
			await Trigger.RunOnMainThreadAsync(() => SpawnDropObject(drop, owner, rotX, rotY, rotZ), "TryDropFullFromSlotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 613).ConfigureAwait(continueOnCapturedContext: false);
			EconomyReconciliation.NotifyItemDropCommittedAsync(drop.Id);
			return true;
		}
		catch (Exception arg3)
		{
			Log.Write($"TryDropFullFromSlotAsync Exception: {arg3}");
			return false;
		}
	}

	private static void ApplySourceSnaps(ExtPlayer player, string dataId, string location, IReadOnlyList<ItemLedger.MutationSnap>? sourceSnaps)
	{
		ApplySourceSnapsAsync(player, dataId, location, sourceSnaps).GetAwaiter().GetResult();
	}

	private static async Task ApplySourceSnapsAsync(ExtPlayer player, string dataId, string location, IReadOnlyList<ItemLedger.MutationSnap>? sourceSnaps)
	{
		if (sourceSnaps == null || sourceSnaps.Count == 0)
		{
			return;
		}
		await ItemRamHydrator.HydrateCommittedAsync(dataId, location, sourceSnaps).ConfigureAwait(continueOnCapturedContext: false);
		foreach (ItemLedger.MutationSnap sourceSnap in sourceSnaps)
		{
			if (sourceSnap != null && string.Equals(sourceSnap.DataId, dataId, StringComparison.Ordinal) && string.Equals(sourceSnap.Location, location, StringComparison.Ordinal))
			{
				if (sourceSnap.Deleted)
				{
					InventoryItemData item = new InventoryItemData();
					NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, dataId, location, sourceSnap.SlotId, item);
					NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, dataId, location, sourceSnap.SlotId, item);
				}
				else
				{
					InventoryItemData item2 = new InventoryItemData(sourceSnap.AutoId, (ItemId)sourceSnap.ItemId, sourceSnap.Count, sourceSnap.Data, sourceSnap.SlotId)
					{
						Price = sourceSnap.Price
					};
					NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, dataId, location, sourceSnap.SlotId, item2);
					NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, dataId, location, sourceSnap.SlotId, item2);
				}
			}
		}
	}

	public static bool PutToObject(ExtPlayer player, InventoryItemData item, float posX, float posY, float posZ, float rotX, float rotY, float rotZ, bool isMy = false)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("PutToObject cannot run on Main; use PutToObjectAsync");
		}
		return PutToObjectAsync(player, item, posX, posY, posZ, rotX, rotY, rotZ, isMy).GetAwaiter().GetResult();
	}

	public static async Task<bool> PutToObjectAsync(ExtPlayer player, InventoryItemData item, float posX, float posY, float posZ, float rotX, float rotY, float rotZ, bool isMy = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo itemInfo))
			{
				Log.Write($"PutToObject missing ItemsInfo ItemId={(int)item.ItemId} Count={item.Count}");
				return false;
			}
			uint dim = UpdateData.GetPlayerDimension(player);
			int originalSqlId = item.SqlId;
			ItemDropStore.DropRow drop = null;
			try
			{
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				await using MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool result;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync().ConfigureAwait(continueOnCapturedContext: false))
				{
					try
					{
						drop = ((item.SqlId <= 0) ? (await ItemDropStore.InsertNewGroundAsync(connection, tx, (short)item.ItemId, item.Count, item.Data, item.Price, posX, posY, posZ, (int)dim, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false)) : (await ItemDropStore.TransferFullToGroundAsync(connection, tx, item.SqlId, posX, posY, posZ, (int)dim, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false)));
						if (drop == null)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							result = false;
							goto IL_0759;
						}
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						ItemDropStore.PublishCommittedCleanup(tx);
					}
					catch
					{
						try
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
						throw;
					}
				}
				goto end_IL_01ce;
				IL_0759:
				return result;
				end_IL_01ce:;
			}
			catch (Exception arg)
			{
				Log.Write($"PutToObject ItemDropStore Exception ItemId={(int)item.ItemId}: {arg}");
				return false;
			}
			item.SqlId = drop.ItemSqlId;
			item.Count = drop.Count;
			ItemDropStore.DropRow dropRow = drop;
			ExtPlayer owner = (isMy ? player : null);
			return await Trigger.RunOnMainThreadAsync(() =>
			{
				GTANetworkAPI.Object obj3 = NAPI.Object.CreateObject(CraftProductCrates.GroundModel(item.ItemId, item.Data, itemInfo.Model), new Vector3(posX, posY, posZ), new Vector3(rotX, rotY, rotZ), byte.MaxValue, dim);
				if (obj3 == null)
				{
					Log.Write($"PutToObject CreateObject null after commit DropId={dropRow.Id} ItemSqlId={dropRow.ItemSqlId}");
					return true;
				}
				DropData value = new DropData
				{
					Item = item,
					DeleteTime = dropRow.ExpiresAt,
					DropId = dropRow.Id,
					RowVersion = dropRow.RowVersion,
					Player = owner
				};
				try
				{
					DropsData[obj3] = value;
				}
				catch (Exception arg3)
				{
					Log.Write($"PutToObject DropsData Exception ItemId={(int)item.ItemId} Count={item.Count}: {arg3}");
					item.SqlId = originalSqlId;
					if (obj3.Exists)
					{
						obj3.Delete();
					}
					return true;
				}
				ApplyDropSharedData(obj3, item, owner);
				return true;
			}, "PutToObjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 740).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg2)
		{
			Log.Write($"PutToObject Exception ItemId={(int)item.ItemId} Count={item.Count}: {arg2}");
			return false;
		}
	}

	private static void ReleaseDropOwner(GTANetworkAPI.Object obj)
	{
		if (obj == null || !obj.Exists)
		{
			return;
		}
		try
		{
			string sharedData = Main.GetSharedData(obj, "DropData", string.Empty);
			Dictionary<string, object> dictionary = (string.IsNullOrEmpty(sharedData) ? null : JsonConvert.DeserializeObject<Dictionary<string, object>>(sharedData));
			if (dictionary != null)
			{
				dictionary.Remove("pId");
				obj.SetSharedData("DropData", JsonConvert.SerializeObject(dictionary));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReleaseDropOwner Exception: {arg}");
		}
	}

	private static async Task FinalizeDropObjectAsync(GTANetworkAPI.Object obj, DropData dropData)
	{
		try
		{
			bool flag = dropData.DropId != 0;
			if (flag)
			{
				flag = !(await ItemDropStore.ExpireDropStandaloneAsync(dropData.DropId, dropData.RowVersion).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					RestoreClaimedDrop(obj, dropData);
				}, "FinalizeDropObjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 808).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (obj != null && obj.Exists)
				{
					obj.Delete();
				}
			}, "FinalizeDropObjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 811).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				RestoreClaimedDrop(obj, dropData);
			}, "FinalizeDropObjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 818).ConfigureAwait(continueOnCapturedContext: false);
			throw;
		}
	}

	private static bool TryClaimDrop(GTANetworkAPI.Object obj, [NotNullWhen(true)] out DropData? dropData)
	{
		dropData = null;
		if (obj == null)
		{
			return false;
		}
		if (DropsData.TryRemove(obj, out dropData))
		{
			return dropData != null;
		}
		return false;
	}

	private static void RestoreClaimedDrop(GTANetworkAPI.Object obj, DropData dropData)
	{
		if (!(obj == null) && dropData != null)
		{
			DropsData[obj] = dropData;
		}
	}

	private static void RestorePickupRemainder(GTANetworkAPI.Object obj, DropData dropData, InventoryItemData dropItem)
	{
		if (obj == null || dropData == null || dropItem == null)
		{
			return;
		}
		dropData.Item = dropItem;
		RestoreClaimedDrop(obj, dropData);
		try
		{
			string sharedData = Main.GetSharedData(obj, "DropData", string.Empty);
			Dictionary<string, object> dictionary = (string.IsNullOrEmpty(sharedData) ? null : JsonConvert.DeserializeObject<Dictionary<string, object>>(sharedData));
			if (dictionary == null)
			{
				throw new Exception("DropData missing");
			}
			dictionary["Count"] = dropItem.Count;
			obj.SetSharedData("DropData", JsonConvert.SerializeObject(dictionary));
		}
		catch
		{
			ApplyDropSharedData(obj, dropItem, dropData.Player);
		}
	}

	private static void DeleteObject(GTANetworkAPI.Object obj)
	{
		try
		{
			if (TryClaimDrop(obj, out DropData dropData) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await FinalizeDropObjectAsync(obj, dropData).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"DeleteObject Task Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteObject", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 870) != TaskQueueAdmitResult.Accepted)
			{
				RestoreClaimedDrop(obj, dropData);
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteObject Exception: " + ex.ToString());
		}
	}

	private static async Task ApplyInventorySnapsAsync(ExtPlayer player, string locationName, string location, List<ItemLedger.MutationSnap> snaps)
	{
		if (snaps == null || snaps.Count == 0)
		{
			return;
		}
		await ItemRamHydrator.HydrateCommittedAsync(locationName, location, snaps).ConfigureAwait(continueOnCapturedContext: false);
		Trigger.SetMainTask(() =>
		{
			CharacterData characterData = player?.GetCharacterData();
			if (characterData == null || !string.Equals(locationName, $"char_{characterData.UUID}", StringComparison.Ordinal))
			{
				return;
			}
			foreach (ItemLedger.MutationSnap snap in snaps)
			{
				if (snap != null && string.Equals(snap.DataId, locationName, StringComparison.Ordinal) && string.Equals(snap.Location, location, StringComparison.Ordinal))
				{
					if (snap.Deleted)
					{
						if (player != null)
						{
							InventoryItemData item = new InventoryItemData();
							NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, locationName, location, snap.SlotId, item);
							NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, locationName, location, snap.SlotId, item);
						}
					}
					else
					{
						if (snap.RowVersion == 1)
						{
							NeptuneEvo.Chars.Repository.OnAddItem((ItemId)snap.ItemId, snap.Data ?? "");
						}
						if (player != null)
						{
							InventoryItemData item2 = new InventoryItemData(snap.AutoId, (ItemId)snap.ItemId, snap.Count, snap.Data, snap.SlotId)
							{
								Price = snap.Price
							};
							NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, locationName, location, snap.SlotId, item2, isInfo: true);
							NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, locationName, location, snap.SlotId, item2);
						}
					}
				}
			}
		}, "ApplyInventorySnapsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 899);
	}

	private static async Task<(bool Success, bool LeaveOnGround)> TryPickupInventoryAsync(ExtPlayer player, DropData dropData, int pickupCount, int expectedUuid)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.UUID != expectedUuid || dropData?.Item == null || dropData.DropId == 0L)
		{
			return (Success: false, LeaveOnGround: false);
		}
		string locationName = $"char_{characterData.UUID}";
		InventoryItemData dropItem = dropData.Item;
		bool flag = MaterialSupplyRules.IsCrate(dropItem.ItemId);
		string location = (flag ? "carry" : "inventory");
		int maxSlots = (flag ? 1 : NeptuneEvo.Chars.Repository.GetMaxSlots(player, location));
		try
		{
			return await InventoryWriteChannel.RunAsync(new string[2]
			{
				InventoryWriteChannel.BagKey(locationName),
				$"drop:{dropData.DropId}"
			}, async (CancellationToken ct) =>
			{
				if (player.GetCharacterData() != characterData)
				{
					return (false, false);
				}
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				(bool, bool) result;
				await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
				{
					await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					(bool, bool) tuple2;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							ItemDropStore.DropRow dropRow;
							List<ItemLedger.MutationSnap> snaps;
							if (pickupCount >= dropItem.Count)
							{
								(ItemDropStore.DropRow, List<ItemLedger.MutationSnap>)? tuple = await ItemDropStore.PickupFullAsync(connection, tx, dropData.DropId, dropData.RowVersion, locationName, location, maxSlots).ConfigureAwait(continueOnCapturedContext: false);
								if (tuple.HasValue)
								{
									dropRow = tuple.Value.Item1;
									snaps = tuple.Value.Item2;
									goto IL_0498;
								}
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple2 = (false, false);
							}
							else
							{
								(ItemDropStore.DropRow, List<ItemLedger.MutationSnap>)? tuple3 = await ItemDropStore.PickupPartialAsync(connection, tx, dropData.DropId, dropData.RowVersion, pickupCount, locationName, location, maxSlots).ConfigureAwait(continueOnCapturedContext: false);
								if (tuple3.HasValue)
								{
									dropRow = tuple3.Value.Item1;
									snaps = tuple3.Value.Item2;
									goto IL_0498;
								}
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple2 = (false, false);
							}
							goto end_IL_01d3;
							IL_0498:
							await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							ItemDropStore.PublishCommittedCleanup(tx);
							try
							{
								await ApplyInventorySnapsAsync(player, locationName, location, snaps).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg2)
							{
								Log.Write($"Pickup committed projection failed dropId={dropData.DropId} uuid={expectedUuid}: {arg2}", nLog.Type.Error);
							}
							dropData.RowVersion = dropRow.RowVersion;
							bool item = false;
							if (dropRow.Status == "ground" && dropRow.Count > 0)
							{
								dropItem.Count = dropRow.Count;
								dropItem.SqlId = dropRow.ItemSqlId;
								item = true;
							}
							else
							{
								dropItem.Count = 0;
							}
							tuple2 = (true, item);
							end_IL_01d3:;
						}
						catch
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result = tuple2;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryPickupInventory Exception: {arg}");
			return (Success: false, LeaveOnGround: false);
		}
	}

	private static async Task<bool> TryPickupBagEquipAsync(ExtPlayer player, DropData dropData, int expectedUuid)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.UUID != expectedUuid || dropData?.Item == null || dropData.DropId == 0L)
		{
			return false;
		}
		InventoryItemData dropItem = dropData.Item;
		string charLoc = $"char_{characterData.UUID}";
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
		int maxSlots = NeptuneEvo.Chars.Repository.GetMaxSlots(player, "inventory");
		int freeInvSlot = -1;
		if (itemData.ItemId != ItemId.Debug)
		{
			NeptuneEvo.Chars.Repository.AddInventoryArray(charLoc, "inventory");
			if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(charLoc, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("inventory", out var value2) && value2 != null)
			{
				for (int i = 0; i < maxSlots; i++)
				{
					if (!value2.TryGetValue(i, out var value3) || value3 == null || value3.ItemId == ItemId.Debug)
					{
						freeInvSlot = i;
						break;
					}
				}
			}
			if (freeInvSlot < 0)
			{
				return false;
			}
		}
		try
		{
			int wornSqlId = ((itemData.ItemId != ItemId.Debug) ? itemData.SqlId : 0);
			List<ItemLedger.MutationSnap> snaps = await InventoryWriteChannel.RunAsync(new string[2]
			{
				InventoryWriteChannel.BagKey(charLoc),
				$"drop:{dropData.DropId}"
			}, async (CancellationToken ct) =>
			{
				if (player.GetCharacterData() != characterData)
				{
					return (List<ItemLedger.MutationSnap>)null;
				}
				MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
				List<ItemLedger.MutationSnap> result2;
				await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
				{
					await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.MutationSnap> list;
					await using (MySqlTransaction tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						try
						{
							List<ItemLedger.MutationSnap> result = await ItemDropStore.PickupBagEquipAsync(connection, tx, dropData.DropId, dropData.RowVersion, dropItem.SqlId, (short)dropItem.ItemId, dropItem.Count, dropItem.Data, dropItem.Price, charLoc, wornSqlId, (short)((freeInvSlot < 0) ? (-1) : freeInvSlot)).ConfigureAwait(continueOnCapturedContext: false);
							if (result == null)
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								list = null;
							}
							else
							{
								await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								ItemDropStore.PublishCommittedCleanup(tx);
								await ItemRamHydrator.HydrateCommittedAsync(new List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)>
								{
									(charLoc, "inventory", result),
									(charLoc, "accessories", result)
								}).ConfigureAwait(continueOnCapturedContext: false);
								list = result;
							}
						}
						catch
						{
							try
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
							throw;
						}
					}
					result2 = list;
				}
				return result2;
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (snaps == null || snaps.Count == 0)
			{
				return false;
			}
			Trigger.SetMainTask(() =>
			{
				if (player.GetCharacterData() == characterData)
				{
					foreach (ItemLedger.MutationSnap item3 in snaps)
					{
						if (item3 == null || item3.Deleted)
						{
							if (item3 != null)
							{
								InventoryItemData item = new InventoryItemData();
								NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, item3.DataId, item3.Location, item3.SlotId, item);
								NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, item3.DataId, item3.Location, item3.SlotId, item);
							}
						}
						else
						{
							if (item3.RowVersion == 1)
							{
								NeptuneEvo.Chars.Repository.OnAddItem((ItemId)item3.ItemId, item3.Data ?? "");
							}
							InventoryItemData item2 = new InventoryItemData(item3.AutoId, (ItemId)item3.ItemId, item3.Count, item3.Data, item3.SlotId)
							{
								Price = item3.Price
							};
							NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player, item3.DataId, item3.Location, item3.SlotId, item2, isInfo: true);
							NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player, item3.DataId, item3.Location, item3.SlotId, item2);
						}
					}
					NeptuneEvo.Chars.Repository.AccessoriesUse(player, 8);
					ClothesComponents.UpdateClothes(player);
				}
			}, "TryPickupBagEquipAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1106);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryPickupBagEquip SQL Exception: {arg}");
			return false;
		}
	}

	public static void ItemRaise(ExtPlayer player, GTANetworkAPI.Object obj)
	{
		bool flag = false;
		try
		{
			if (player == null || obj == null || !DropsData.ContainsKey(obj))
			{
				return;
			}
			DropData dropData = DropsData[obj];
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (sessionData.AdminData.IsRemoveObject)
			{
				DeleteObject(obj);
				sessionData.AdminData.IsRemoveObject = false;
				return;
			}
			if (UpdateData.IsCombatEquipRestricted(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Need3Lvl), 3000);
				return;
			}
			if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 4)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminCantPickupItems), 3000);
				return;
			}
			if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantPickupInCar), 3000);
				return;
			}
			if (!obj.Exists || obj.Dimension != player.Dimension || obj.Position.DistanceTo(player.Position) >= 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 1500);
				return;
			}
			InventoryItemData dropItem = dropData.Item;
			if (dropItem == null || dropItem.ItemId == ItemId.Debug)
			{
				return;
			}
			bool flag2 = MaterialSupplyRules.IsCargo(dropItem.ItemId);
			bool crate = MaterialSupplyRules.IsCrate(dropItem.ItemId);
			if (flag2 && (!crate || MaterialCarryService.HasCarry(player) || WorkToolHandLogic.IsHandsBusy(player)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Материалы переносятся только в ящиках. Освободите руки.", 4000);
				return;
			}
			if (dropData.DropId == 0L || dropItem.SqlId <= 0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 2000);
				return;
			}
			ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[dropItem.ItemId];
			int count = (crate ? 1 : NeptuneEvo.Chars.Repository.isFreeSlots(player, dropItem.ItemId, dropItem.Count));
			if (count < 0)
			{
				return;
			}
			int pickupSqlId = dropItem.SqlId;
			ItemId pickupItemId = dropItem.ItemId;
			Vector3 pickupPosition = player.Position;
			int pickupDimension = (int)player.Dimension;
			int sessionGeneration = sessionData.SessionGeneration;
			int playerId = player.Value;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 2000);
				return;
			}
			flag = true;
			if (!TryClaimDrop(obj, out dropData))
			{
				InventoryBusy.Exit(playerId);
				flag = false;
				return;
			}
			TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool committed = false;
				try
				{
					bool leaveOnGround = false;
					bool flag3;
					if (dropItem.ItemId == ItemId.BagWithDrill || dropItem.ItemId == ItemId.BagWithMoney)
					{
						flag3 = await TryPickupBagEquipAsync(player, dropData, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						int pickupCount = ((count == 0) ? dropItem.Count : count);
						(flag3, leaveOnGround) = await TryPickupInventoryAsync(player, dropData, pickupCount, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (!flag3)
					{
						Trigger.SetMainTask(() =>
						{
							RestoreClaimedDrop(obj, dropData);
						}, "ItemRaise", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1255);
						try
						{
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
							return;
						}
						catch
						{
							return;
						}
					}
					committed = true;
					SaveGroundPickupTimestamp(pickupSqlId, player.Value);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (leaveOnGround)
						{
							RestorePickupRemainder(obj, dropData, dropItem);
						}
						else if (obj != null && obj.Exists)
						{
							obj.Delete();
						}
						if (!Trigger.TryResolvePlayer(playerId, sessionGeneration, requireGeneration: true, out ExtPlayer player2) || player2.GetCharacterData() != characterData)
						{
							if (crate)
							{
								MaterialCarryService.ReleaseUnheldCrate(characterData.UUID, new InventoryItemData(pickupSqlId, pickupItemId, 1, dropItem.Data), pickupPosition, pickupDimension);
							}
						}
						else
						{
							try
							{
								if (player.IsCharacterData())
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
								}
							}
							catch
							{
								Log.Write("ItemRaise InitInventory ERROR");
							}
							if (!leaveOnGround)
							{
								Commands.RPChat("sme", player, "поднял" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
								NeptuneEvo.BattlePass.Repository.UpdateReward(player, 17);
							}
							else
							{
								Commands.RPChat("sme", player, "поднял" + (characterData.Gender ? "" : "а") + " часть " + itemsInfo.Name);
							}
							if (MaterialSupplyRules.IsCrate(pickupItemId))
							{
								if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw($"char_{characterData.UUID}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("carry", out var value2))
								{
									InventoryItemData inventoryItemData = value2.Values.FirstOrDefault((InventoryItemData item) => item.SqlId == pickupSqlId && item.ItemId == pickupItemId);
									if (inventoryItemData != null && !MaterialCarryService.Begin(player2, inventoryItemData))
									{
										MaterialCarryService.ReleaseUnheldCrate(player2, inventoryItemData);
									}
								}
							}
							else
							{
								Trigger.PlayTimedUseAnimation(player, "random@domestic", "pickup_low", 39, 1700);
							}
						}
					}, "ItemRaise", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1262).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"ItemRaise Exception: {arg}");
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!committed)
						{
							RestoreClaimedDrop(obj, dropData);
						}
						else if (dropItem.Count > 0)
						{
							RestorePickupRemainder(obj, dropData, dropItem);
						}
						else if (obj != null && obj.Exists)
						{
							obj.Delete();
						}
					}, "ItemRaise", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1308).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player);
					}
					catch
					{
					}
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ItemRaise", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1234);
			if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
			{
				RestoreClaimedDrop(obj, dropData);
				InventoryBusy.Exit(playerId);
				Log.Write($"Pickup queue rejected dropId={dropData.DropId} uuid={characterData.UUID} reason={taskQueueAdmitResult}", nLog.Type.Warn);
			}
			flag = false;
		}
		catch (Exception ex)
		{
			if (flag)
			{
				InventoryBusy.Exit(player.Id);
			}
			Log.Write("ItemRaise Exception: " + ex.ToString());
		}
	}

	public static void OnHookah(ExtPlayer player, GTANetworkAPI.Object obj)
	{
		if (DropsData.TryGetValue(obj, out DropData dropData))
		{
			HookahItemService.Use(player, obj, dropData, () =>
			{
				ApplyDropSharedData(obj, dropData.Item, dropData.Player);
			});
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int value = player.Value;
			DateTime now = DateTime.Now;
			List<int> list = new List<int>();
			foreach (KeyValuePair<int, GroundPickupTimestamp> groundPickupTimestamp in GroundPickupTimestamps)
			{
				GroundPickupTimestamp value2 = groundPickupTimestamp.Value;
				if (value2.PlayerId == value && (now - value2.PickupTime).TotalSeconds < 5.0)
				{
					list.Add(groundPickupTimestamp.Key);
				}
			}
			if (list.Count > 0)
			{
				Vector3 position = player.Position;
				Vector3 rotation = player.Rotation;
				foreach (int item4 in list)
				{
					try
					{
						Tuple<string, string, int, InventoryItemData> tuple = NeptuneEvo.Chars.Repository.FindItemBySqlId(player, item4);
						if (tuple == null)
						{
							RemoveGroundPickupTimestamp(item4);
							continue;
						}
						_ = tuple.Item1;
						string item = tuple.Item2;
						int item2 = tuple.Item3;
						InventoryItemData item3 = tuple.Item4;
						if (item3.ItemId != ItemId.Debug && item3.SqlId > 0)
						{
							ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[item3.ItemId];
							Vector3 vector = position + itemsInfo.PosOffset;
							Vector3 vector2 = rotation + itemsInfo.RotOffset;
							if (NeptuneEvo.Chars.Repository.TryDropSlotAt(player, item, item2, item3, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z))
							{
								RemoveGroundPickupTimestamp(item4);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Write("OnPlayerDisconnected item drop Exception: " + ex.ToString());
					}
				}
			}
			foreach (GTANetworkAPI.Object obj in (from o in DropsData
				where o.Value.Player == player
				select o.Key).ToList())
			{
				if (!TryClaimDrop(obj, out DropData dropData))
				{
					continue;
				}
				InventoryItemData dropItem = dropData.Item;
				if (dropItem != null && dropItem.ItemId != ItemId.Debug && dropData.DropId != 0)
				{
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						(bool Success, bool LeaveOnGround) pickup = await TryPickupInventoryAsync(player, dropData, dropItem.Count, characterData.UUID).ConfigureAwait(continueOnCapturedContext: false);
						Trigger.SetMainTask(() =>
						{
							if (pickup.Success)
							{
								if (!pickup.LeaveOnGround)
								{
									if (obj != null && obj.Exists)
									{
										obj.Delete();
									}
								}
								else
								{
									RestorePickupRemainder(obj, dropData, dropItem);
									dropData.Player = null;
									ReleaseDropOwner(obj);
								}
							}
							else
							{
								RestoreClaimedDrop(obj, dropData);
								dropData.Player = null;
								ReleaseDropOwner(obj);
							}
						}, "OnPlayerDisconnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1432);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerDisconnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1429) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Repository admit rejected");
					}
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await FinalizeDropObjectAsync(obj, dropData).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"OnPlayerDisconnected FinalizeDrop Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerDisconnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Drop\\Repository.cs", 1457) != TaskQueueAdmitResult.Accepted)
				{
					RestoreClaimedDrop(obj, dropData);
					Log.Write("Repository admit rejected");
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("OnPlayerDisconnected Exception: " + ex2.ToString());
		}
	}
}
