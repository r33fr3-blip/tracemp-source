using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Database;
using NeptuneEvo.Jobs.Fishing.Classes;
using NeptuneEvo.Jobs.Fishing.Data;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing;

public static class FishSellQuota
{
	private sealed class PendingWrite
	{
		public ItemId Item;

		public int Sold;

		public DateTime Window;
	}

	private static readonly nLog Log = new nLog("FishSellQuota");

	private static readonly object Sync = new object();

	private static DateTime _windowStart = DateTime.MinValue;

	private static readonly Dictionary<ItemId, int> Sold = new Dictionary<ItemId, int>();

	private static DateTime? _nowOverride;

	private static readonly Dictionary<(ItemId Item, DateTime Window), PendingWrite> Pending = new Dictionary<(ItemId, DateTime), PendingWrite>();

	private static readonly SemaphoreSlim FlushGate = new SemaphoreSlim(1, 1);

	public static int PendingCount
	{
		get
		{
			lock (Sync)
			{
				return Pending.Count;
			}
		}
	}

	public static DateTime GetWindowStart(DateTime? now = null)
	{
		DateTime dateTime = now ?? _nowOverride ?? DateTime.Now;
		return dateTime.Date.AddHours((dateTime.Hour >= 12) ? 12 : 0);
	}

	public static DateTime GetWindowEnd(DateTime? now = null)
	{
		return GetWindowStart(now).AddHours(12.0);
	}

	public static void Initialize()
	{
		lock (Sync)
		{
			_nowOverride = null;
			ResetWindow(GetWindowStart());
			LoadCurrentWindow();
		}
		WorkerLifecycle.Start("FishSellQuota", WorkerAsync);
	}

	public static void ObserveCommitted(ItemId itemId, DateTime window, int sold)
	{
		lock (Sync)
		{
			EnsureWindow();
			if (!(window != _windowStart))
			{
				Sold[itemId] = Math.Max(Sold.TryGetValue(itemId, out var value) ? value : 0, sold);
			}
		}
	}

	public static int GetRemain(ItemId itemId)
	{
		lock (Sync)
		{
			EnsureWindow();
			int num = (Sold.TryGetValue(itemId, out var value) ? value : 0);
			return Math.Max(0, 1500 - num);
		}
	}

	public static bool TryConsume(ItemId itemId, int amount, bool persist = true)
	{
		if (amount <= 0)
		{
			return false;
		}
		lock (Sync)
		{
			EnsureWindow();
			int num = (Sold.TryGetValue(itemId, out var value) ? value : 0);
			if (amount > 1500 - num)
			{
				return false;
			}
			Sold[itemId] = num + amount;
			if (persist)
			{
				SaveRow(itemId, Sold[itemId], _windowStart);
			}
			return true;
		}
	}

	public static void Restore(ItemId itemId, int amount, bool persist = true)
	{
		if (amount <= 0)
		{
			return;
		}
		lock (Sync)
		{
			EnsureWindow();
			int num = (Sold.TryGetValue(itemId, out var value) ? value : 0);
			Sold[itemId] = Math.Max(0, num - amount);
			if (persist)
			{
				SaveRow(itemId, Sold[itemId], _windowStart);
			}
		}
	}

	public static void SetSoldForTest(ItemId itemId, int sold)
	{
		lock (Sync)
		{
			EnsureWindow();
			Sold[itemId] = Math.Max(0, sold);
		}
	}

	public static void SetNowForTest(DateTime? now)
	{
		lock (Sync)
		{
			_nowOverride = now;
		}
	}

	private static void EnsureWindow()
	{
		DateTime windowStart = GetWindowStart();
		if (windowStart != _windowStart)
		{
			ResetWindow(windowStart);
		}
	}

	private static void ResetWindow(DateTime windowStart)
	{
		_windowStart = windowStart;
		Sold.Clear();
		foreach (FishItemData fISH_ITEMS_DATum in Config.FISH_ITEMS_DATA)
		{
			Sold[fISH_ITEMS_DATum.ItemId] = 0;
		}
	}

	private static void LoadCurrentWindow()
	{
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `item_id`, `sold` FROM `fishing_sell_quota` WHERE `window_start` = @ws");
			mySqlCommand.Parameters.AddWithValue("@ws", _windowStart);
			DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return;
			}
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				if (item != null)
				{
					ItemId key = (ItemId)Convert.ToInt32(item["item_id"]);
					int val = Convert.ToInt32(item["sold"]);
					if (Sold.ContainsKey(key))
					{
						Sold[key] = Math.Max(0, val);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadCurrentWindow: " + ex);
		}
	}

	private static void SaveRow(ItemId itemId, int sold, DateTime windowStart)
	{
		Pending[(itemId, windowStart)] = new PendingWrite
		{
			Item = itemId,
			Sold = sold,
			Window = windowStart
		};
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				await FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex2)
			{
				Log.Write("SaveRow: " + ex2);
			}
			await Task.Delay(1000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task FlushAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		await FlushGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			PendingWrite[] array;
			lock (Sync)
			{
				array = Pending.Values.ToArray();
			}
			PendingWrite[] array2 = array;
			foreach (PendingWrite row in array2)
			{
				cancellationToken.ThrowIfCancellationRequested();
				using MySqlCommand cmd = new MySqlCommand("INSERT INTO `fishing_sell_quota` (`item_id`, `window_start`, `sold`) VALUES (@id, @ws, @sold) ON DUPLICATE KEY UPDATE `sold` = @sold");
				cmd.Parameters.AddWithValue("@id", (int)row.Item);
				cmd.Parameters.AddWithValue("@ws", row.Window);
				cmd.Parameters.AddWithValue("@sold", row.Sold);
				await MySQL.ExecuteAsync(cmd, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				lock (Sync)
				{
					(ItemId, DateTime) key = (row.Item, row.Window);
					if (Pending.TryGetValue(key, out PendingWrite value) && row == value)
					{
						Pending.Remove(key);
					}
				}
			}
		}
		finally
		{
			FlushGate.Release();
		}
	}
}
