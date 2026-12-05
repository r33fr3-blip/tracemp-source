using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Atms;

public class AtmManager : Script
{
	public static readonly nLog Log = new nLog("Atms.AtmManager");

	private static bool _colShapesRegistered;

	public const long ChecksPackCost = 250000000L;

	public const int ChecksPackSize = 3000;

	public const int ChecksMax = 3000;

	public const int MarkupMax = 50;

	public const int DefaultOwnerMarkup = 25;

	public const int PropertyCategory = 2;

	public static readonly int[] PremiumAtmIndices = new int[3] { 9, 49, 61 };

	private static bool _bootCompleted;

	private static Task? _bootLoadTask;

	public static Task? BootLoadTask => _bootLoadTask;

	public static long GetDefaultSellPrice(int atmIndex)
	{
		if (!PremiumAtmIndices.Contains(atmIndex))
		{
			return 1000000000L;
		}
		return 5000000000L;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Atms.AtmManager.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	public static void BootLoadOffMain()
	{
		if (!_bootCompleted && _bootLoadTask == null)
		{
			TaskCompletionSource<bool> loadTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await Repository.LoadAll().ConfigureAwait(continueOnCapturedContext: false);
					foreach (AtmData item in Repository.GetAll())
					{
						ChecksRepossessService.SyncChecksEmptyTracking(item);
					}
					PropertyOwnerHelper.ReconcileAllDisplayOwners();
					await EnsureAll().ConfigureAwait(continueOnCapturedContext: false);
					loadTcs.TrySetResult(result: true);
				}
				catch (Exception exception)
				{
					loadTcs.TrySetException(exception);
				}
			}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "BootLoadOffMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\Manager.cs", 50) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("ATM BootBlocking SetBulkTask admit rejected");
				loadTcs.TrySetException(new InvalidOperationException("ATM boot admit rejected"));
			}
			_bootLoadTask = loadTcs.Task;
		}
	}

	public static void BootFinishOnMain()
	{
		if (!_bootCompleted)
		{
			_bootLoadTask = null;
			RegisterColShapesAndBlips();
			_bootCompleted = true;
			Log.Write($"ATMs loaded: {Repository.AtmById.Count}/{ATM.ATMs.Count}{MemoryProbe.TakeStepMsSuffix()}", nLog.Type.Success);
		}
	}

	public static void BootBlocking()
	{
		if (_bootCompleted)
		{
			return;
		}
		try
		{
			BootLoadOffMain();
			MainThreadDispatcher.WaitWithPump(_bootLoadTask ?? Task.CompletedTask);
			BootFinishOnMain();
		}
		catch (Exception arg)
		{
			Log.Write($"BootBlocking Exception: {arg}");
		}
	}

	public static async Task EnsureAll()
	{
		await using ServerBD db = ServerDb.OpenMain();
		List<AtmData> toSave = new List<AtmData>();
		int i = 0;
		while (true)
		{
			if (i >= ATM.ATMs.Count)
			{
				break;
			}
			if (Repository.GetByIndex(i) == null)
			{
				Vector3 pos = ATM.ATMs[i];
				long sellPrice = GetDefaultSellPrice(i);
				int bankId = await Bank.Create("", 3, 1000L);
				int cashBankId = await Bank.Create("", 3, 0L);
				bool isPremium = PremiumAtmIndices.Contains(i);
				await db.InsertWithInt32IdentityAsync(new global::Database.Atms
				{
					AtmIndex = (uint)i,
					PosX = pos.X,
					PosY = pos.Y,
					PosZ = pos.Z,
					OwnerUuid = 0u,
					SellPrice = sellPrice,
					IsPremium = isPremium,
					BankId = bankId,
					CashBankId = cashBankId,
					Tax = 0.05,
					ChecksMax = 3000u,
					ChecksPackSize = 3000u,
					ChecksPackCost = 250000000L,
					OwnerMarkupMax = 50u,
					CommissionThreshold = 50000000000L,
					CommissionInLow = 0.1,
					CommissionInHigh = 0.25,
					CommissionOutLow = 0.1,
					CommissionOutHigh = 0.25,
					CommissionTransferLow = 0.15,
					CommissionTransferHigh = 0.25
				});
				global::Database.Atms atms = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Atms.Where((global::Database.Atms a) => a.AtmIndex == (uint)i));
				if (atms != null)
				{
					Repository.Register(new AtmData(atms));
				}
			}
			i++;
		}
		foreach (AtmData atm in Repository.GetAll().ToList())
		{
			bool flag = false;
			if (atm.BankId <= 0)
			{
				AtmData atmData = atm;
				atmData.BankId = await Bank.Create("", 3, 1000L);
				flag = true;
			}
			if (atm.CashBankId <= 0)
			{
				AtmData atmData = atm;
				atmData.CashBankId = await Bank.Create("", 3, 0L);
				flag = true;
			}
			if (atm.SellPrice <= 0)
			{
				atm.SellPrice = GetDefaultSellPrice(atm.AtmIndex);
				flag = true;
			}
			if (atm.OwnerMarkupMax <= 0)
			{
				atm.OwnerMarkupMax = 50;
				flag = true;
			}
			if (flag)
			{
				toSave.Add(atm);
			}
		}
		foreach (AtmData item in toSave)
		{
			await Repository.Save(item, db);
		}
	}

	public static Vector3? ResolvePosition(AtmData? atm)
	{
		if (atm == null)
		{
			return null;
		}
		Vector3 position = atm.Position;
		if (position != null)
		{
			return position;
		}
		if (atm.AtmIndex >= 0 && atm.AtmIndex < ATM.ATMs.Count)
		{
			return ATM.ATMs[atm.AtmIndex];
		}
		return position;
	}

	public static void RegisterColShapesAndBlips()
	{
		if (_colShapesRegistered)
		{
			return;
		}
		HashSet<int> hashSet = new HashSet<int>();
		foreach (AtmData item in from a in Repository.GetAll()
			orderby a.AtmIndex
			select a)
		{
			if (item.AtmIndex >= 0 && hashSet.Add(item.AtmIndex))
			{
				Vector3 vector = ResolvePosition(item);
				if (vector == null)
				{
					Log.Write($"Skip ATM colshape: id={item.Id}, index={item.AtmIndex} (no position)", nLog.Type.Warn);
					continue;
				}
				Main.CreateBlip(new Main.BlipData(500, "Банкомат", vector, 2, shortRange1: true, 0.32f));
				CustomColShape.CreateCylinderColShape(vector, 1f, 2f, 0u, ColShapeEnums.Atm, item.AtmIndex);
			}
		}
		_colShapesRegistered = true;
	}

	public static int GetOwnedPropertySlotCount(ExtPlayer player)
	{
		return BusinessManager.GetOwnedBusinesses(player).Count + Repository.GetOwnedCount(player);
	}

	public static int GetOwnedPropertySlotCount(int uuid)
	{
		return BusinessManager.GetOwnedBusinesses(uuid).Count + Repository.GetOwnedCount(uuid);
	}

	public static int ToManageId(uint atmId)
	{
		return (int)(0 - atmId);
	}

	public static bool TryParseManageId(int manageId, out uint atmId)
	{
		if (manageId >= 0)
		{
			atmId = 0u;
			return false;
		}
		atmId = (uint)(-manageId);
		return atmId != 0;
	}
}
