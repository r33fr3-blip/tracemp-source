using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Premium;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.ActivityWar;
using NeptuneEvo.World.ActivityWar.Classes;
using NeptuneEvo.World.ActivityWar.Data;
using NeptuneEvo.World.PayDayBonus;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PayDay
{
	private sealed class PlayerSnap
	{
		public int Uuid;

		public int LastHourMin;

		public int WorkID;

		public int LVL;

		public int FractionId;

		public int FractionRank;

		public long RankSalary;

		public int OrgId;

		public byte OrgSalaryPct;

		public int PremiumTier;

		public float PayDayMultiplier;

		public bool GovernorAppreciation;

		public int BankId;

		public bool IsGovDuty;

		public string AccountLogin = "";

		public ExtPlayer Player;
	}

	private sealed class BizSnap
	{
		public int Id;

		public int BankId;

		public int OwnerUuid;

		public long SellPrice;

		public double Tax;

		public int Mafia;
	}

	private sealed class HouseSnap
	{
		public int Id;

		public int BankId;

		public int OwnerUuid;

		public long Price;

		public int Type;

		public double HouseAuctionBuyMultiplier;
	}

	private sealed class AtmSnap
	{
		public int Id;

		public int BankId;

		public int OwnerUuid;

		public long SellPrice;

		public long HourlyTax;

		public bool IsPremium;

		public bool ChecksRepossess;
	}

	private sealed class PlayerPaydayPayload
	{
		public long Amount;

		public byte Type;

		public int? ExpAmount;
	}

	private sealed class TaxPayload
	{
		public long Tax;

		public bool NeedRepossess;

		public int OwnerUuid;

		public int MafiaId;

		public long MafiaPay;
	}

	private sealed class RepossessPayload
	{
		public long Compensation;

		public int OwnerUuid;

		public bool ToAuction;
	}

	private sealed class Context
	{
		public DateTime HourBucket;

		public string Scope = "";

		public Dictionary<int, long> FamilyZonesSalary = new Dictionary<int, long>();

		public Dictionary<int, int> FamilyZonesPlayers = new Dictionary<int, int>();

		public Dictionary<int, long> ActivityWarPay = new Dictionary<int, long>();

		public List<PlayerSnap> PlayerSnaps = new List<PlayerSnap>();

		public List<BizSnap> Businesses = new List<BizSnap>();

		public List<HouseSnap> TaxHouses = new List<HouseSnap>();

		public List<AtmSnap> Atms = new List<AtmSnap>();

		public List<int> AuctionBusinesses = new List<int>();

		public List<int> AuctionHouses = new List<int>();

		public List<(int GangOwner, long Amount)> GangPoints = new List<(int, long)>();
	}

	private static int _running;

	private const int SliceBudgetMs = 16;

	private const int SnapshotBatchBudgetMs = 16;

	private static readonly object HoursLock = new object();

	private static readonly SortedDictionary<DateTime, bool> PendingHours = new SortedDictionary<DateTime, bool>();

	private const int HourCapacity = 168;

	private const int HourRunBudgetMs = 240000;

	private static long _hourRetryAt;

	private static int _hourFailures;

	private static readonly Timer HourRetryTimer = new Timer((object? _) =>
	{
		TryStartHour();
	}, null, 1000, 1000);

	private static readonly BoundedPendingQueue<AcknowledgedMainAction> ProjectionQueue = new BoundedPendingQueue<AcknowledgedMainAction>(8192);

	private static int _projectionExecuting;

	private static readonly RetryingMainDrain ProjectionDrain = new RetryingMainDrain("payday.proj.drain", () => !ProjectionQueue.IsEmpty, DrainProjections);

	private static int _handlersRegistered;

	private static readonly PayDayBalanceStore BalanceStore = new PayDayBalanceStore(MySQL.GetMainConnectionString);

	public static bool IsBusy => Volatile.Read(in _running) != 0;

	public static void StopDeferredDrains()
	{
		HourRetryTimer.Dispose();
		ProjectionDrain.Dispose();
	}

	private static async Task EnqueueProjectionAsync(Action action)
	{
		if (action == null)
		{
			return;
		}
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(Admin.LifetimeToken, SqlExecutionScope.CurrentToken);
		budget.CancelAfter(TimeSpan.FromSeconds(60.0));
		AcknowledgedMainAction work = new AcknowledgedMainAction(action, budget.Token);
		while (true)
		{
			budget.Token.ThrowIfCancellationRequested();
			try
			{
				ProjectionQueue.Enqueue(work);
			}
			catch (InvalidOperationException)
			{
				await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				continue;
			}
			break;
		}
		ScheduleProjectionDrain();
		using (budget.Token.Register(() =>
		{
			work.Completion.TrySetCanceled();
		}))
		{
			await work.Completion.Task.ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void ScheduleProjectionDrain()
	{
		ProjectionDrain.Schedule();
	}

	private static void DrainProjections()
	{
		Interlocked.Increment(ref _projectionExecuting);
		try
		{
			long num = Environment.TickCount64 + 16;
			AcknowledgedMainAction item;
			while (ProjectionQueue.TryDequeue(out item))
			{
				item.Run();
				if (Environment.TickCount64 >= num)
				{
					break;
				}
			}
		}
		finally
		{
			Interlocked.Decrement(ref _projectionExecuting);
		}
	}

	private static async Task FlushProjectionsAsync()
	{
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
		budget.CancelAfter(TimeSpan.FromSeconds(60.0));
		while (!ProjectionQueue.IsEmpty || Volatile.Read(in _projectionExecuting) != 0)
		{
			ScheduleProjectionDrain();
			await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task ReconcileOrganizationsAsync(IEnumerable<int> ids, bool reputation = false)
	{
		foreach (int id in from value in ids.Distinct()
			orderby value
			select value)
		{
			await EconomyWriteCoordinator.RunAsync(new string[1] { "org:" + id }, async () =>
			{
				PayDayOrganizationBalance state = await BalanceStore.ReadOrganizationAsync(id, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				await EnqueueProjectionAsync(() =>
				{
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(id);
					if (organizationData != null)
					{
						if (state == null)
						{
							throw new InvalidOperationException($"PayDay organization missing in SQL: {id}");
						}
						int num = organizationData.MoneyMultiplier();
						lock (NeptuneEvo.Organizations.Manager.GetStockLock(id))
						{
							organizationData.Money = state.Money;
							if (reputation)
							{
								organizationData.Reputation = state.Reputation;
							}
						}
						if (num != organizationData.MoneyMultiplier())
						{
							NeptuneEvo.Organizations.Manager.UpdateForMembers(id, OrganizationOfficeTypeUpdate.Money, organizationData.MoneyMultiplier());
						}
					}
				}).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task ReconcileFractionsAsync(IEnumerable<int> ids)
	{
		foreach (int id in from value in ids.Where((int value) => value >= 0).Distinct()
			orderby value
			select value)
		{
			await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Fraction(id) }, async () =>
			{
				long? money = await BalanceStore.ReadFractionAsync(id, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				await EnqueueProjectionAsync(() =>
				{
					FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(id);
					if (fractionData == null)
					{
						return;
					}
					if (!money.HasValue)
					{
						throw new InvalidOperationException($"PayDay fraction missing in SQL: {id}");
					}
					lock (NeptuneEvo.Fractions.Manager.GetStockLock(id))
					{
						fractionData.Money = money.Value;
					}
				}).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static void RegisterOutboxHandlers()
	{
		if (Interlocked.Exchange(ref _handlersRegistered, 1) == 0)
		{
			LotteryDrawService.RegisterOutboxHandlers();
			PayDayProgressDelivery.Register();
			EconomyEffects.Register("auction:biz:", HandleAuctionBizAsync);
			EconomyEffects.Register("auction:house:", HandleAuctionHouseAsync);
			EconomyEffects.Register("auction:atm:", HandleAuctionAtmAsync);
			EconomyEffects.Register("notify:mechanic:", HandleMechanicNotifyAsync);
			PersonalMechanicBilling.RegisterOutboxHandlers();
		}
	}

	public static void Run(bool withlottery)
	{
		EnqueueOrStart(PayDayRunLedger.TruncateHour(ServerTime.NowMsk), withlottery);
	}

	private static void EnqueueOrStart(DateTime hourBucket, bool withLottery)
	{
		lock (HoursLock)
		{
			if (PendingHours.TryGetValue(hourBucket, out var value))
			{
				PendingHours[hourBucket] = value | withLottery;
			}
			else
			{
				if (PendingHours.Count >= 168)
				{
					Main.Log.Write($"PayDay hour admission rejected; pending={PendingHours.Count} hour={hourBucket:O}", nLog.Type.Warn);
					return;
				}
				PendingHours.Add(hourBucket, withLottery);
			}
		}
		TryStartHour();
	}

	private static void TryStartHour()
	{
		if (Admin.IsServerStoping || Environment.TickCount64 < Interlocked.Read(in _hourRetryAt))
		{
			return;
		}
		DateTime hour;
		bool lottery;
		lock (HoursLock)
		{
			if (PendingHours.Count == 0 || Interlocked.CompareExchange(ref _running, 1, 0) != 0)
			{
				return;
			}
			KeyValuePair<DateTime, bool> keyValuePair = PendingHours.First();
			hour = keyValuePair.Key;
			lottery = keyValuePair.Value;
		}
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			try
			{
				ct.ThrowIfCancellationRequested();
				if (!(await RunHourAsync(hour, lottery).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Interlocked.Exchange(ref _hourRetryAt, Environment.TickCount64 + 30000);
				}
				else
				{
					lock (HoursLock)
					{
						PendingHours.Remove(hour);
					}
					Interlocked.Exchange(ref _hourFailures, 0);
				}
			}
			catch (Exception ex)
			{
				int failures = Math.Min(30, Interlocked.Increment(ref _hourFailures));
				Interlocked.Exchange(ref _hourRetryAt, Environment.TickCount64 + RetryBackoff.DelayMs(failures, hour.GetHashCode()));
				Main.Log.Write(string.Format("PayDay hour remains pending hour={0:O}: {1}", hour, (ex is OperationCanceledException) ? "operation cancelled" : ex.ToString()));
			}
			finally
			{
				Interlocked.Exchange(ref _running, 0);
			}
		}, null, Admin.LifetimeToken, 240000, TaskQueueWorkPolicy.MustRun, "TryStartHour", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 285) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _hourRetryAt, Environment.TickCount64 + 1000);
			Interlocked.Exchange(ref _running, 0);
		}
	}

	private static async Task<bool> RunHourAsync(DateTime hourBucket, bool withLottery)
	{
		hourBucket = PayDayRunLedger.TruncateHour(hourBucket);
		if (await PayDayRunLedger.GetHourStatus(hourBucket).ConfigureAwait(continueOnCapturedContext: false) == "completed")
		{
			Main.Log.Write($"Payday skipped: hour {hourBucket:yyyy-MM-dd HH:mm} already completed");
			return true;
		}
		if (!(await PayDayRunLedger.TryClaimHour(hourBucket, withLottery).ConfigureAwait(continueOnCapturedContext: false)))
		{
			string text = await PayDayRunLedger.GetHourStatus(hourBucket).ConfigureAwait(continueOnCapturedContext: false);
			if (text == "completed")
			{
				Main.Log.Write($"Payday skipped: hour {hourBucket:yyyy-MM-dd HH:mm} already completed");
				return true;
			}
			if (text == "running")
			{
				Main.Log.Write($"Payday claim skipped: hour {hourBucket:yyyy-MM-dd HH:mm} running elsewhere");
				return false;
			}
			throw new InvalidOperationException($"PayDay claim failed for {hourBucket:yyyy-MM-dd HH:mm} status={text}");
		}
		string phase;
		try
		{
			phase = await PayDayRunLedger.GetPhase(hourBucket).ConfigureAwait(continueOnCapturedContext: false);
			string scope = PayDayRunLedger.HourScope(hourBucket);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Main.Log.Write("Payday time started!");
			}, SqlExecutionScope.CurrentToken, "RunHourAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 346).ConfigureAwait(continueOnCapturedContext: false);
			if (PayDayRunLedger.ShouldRunPhase(phase, "prep"))
			{
				await RunPrepPhaseAsync(hourBucket, scope).ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("prep").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (withLottery && PayDayRunLedger.ShouldRunPhase(phase, "lottery"))
			{
				await LotteryDrawService.RunForHourAsync(hourBucket).ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("lottery").ConfigureAwait(continueOnCapturedContext: false);
			}
			Context ctx = await SnapshotContextAsync(hourBucket, scope).ConfigureAwait(continueOnCapturedContext: false);
			WarmPaydayAccounts(ctx);
			if (PayDayRunLedger.ShouldRunPhase(phase, "players"))
			{
				await ProcessPlayersSliced(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("players").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "family"))
			{
				await PayFamilyZonesAsync(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("family").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "bonus"))
			{
				await RunBonusPhaseAsync(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("bonus").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "business"))
			{
				await ProcessBusinessTaxesSliced(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("business").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "atm"))
			{
				await ProcessAtmTaxesSliced(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("atm").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "house"))
			{
				await ProcessHouseTaxesSliced(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("house").ConfigureAwait(continueOnCapturedContext: false);
			}
			if (PayDayRunLedger.ShouldRunPhase(phase, "finalize"))
			{
				await FinalizePaydayAsync(ctx).ConfigureAwait(continueOnCapturedContext: false);
				await FlushProjectionsAsync().ConfigureAwait(continueOnCapturedContext: false);
				await CompletePhase("finalize").ConfigureAwait(continueOnCapturedContext: false);
			}
			await PayDayRunLedger.MarkHourCompleted(hourBucket).ConfigureAwait(continueOnCapturedContext: false);
			if (await PayDayRunLedger.GetHourStatus(hourBucket).ConfigureAwait(continueOnCapturedContext: false) != "completed")
			{
				throw new InvalidOperationException("PayDay hour has not completed");
			}
		}
		catch (Exception ex)
		{
			await PayDayRunLedger.MarkHourFailed(hourBucket, ex.Message).ConfigureAwait(continueOnCapturedContext: false);
			throw;
		}
		Main.Log.Write("Payday time ended!");
		try
		{
			await Trigger.RunOnMainThreadAsync(Main.GetStats, SqlExecutionScope.CurrentToken, "RunHourAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 431).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Main.Log.Write($"PayDay statistics refresh failed: {arg}");
		}
		return true;
		async Task CompletePhase(string name)
		{
			await PayDayRunLedger.SetPhase(hourBucket, name).ConfigureAwait(continueOnCapturedContext: false);
			await PayDayRunLedger.TouchHourLease(hourBucket).ConfigureAwait(continueOnCapturedContext: false);
			phase = name;
		}
	}

	private static async Task RunPrepPhaseAsync(DateTime hourBucket, string scope)
	{
		bool bootstrapApplied = await PayDayEffectStore.IsAppliedAsync(scope, "prep:bootstrap").ConfigureAwait(continueOnCapturedContext: false);
		bool flag = !bootstrapApplied;
		if (flag)
		{
			flag = await PayDayEffectStore.AreAllAppliedAsync(scope, "prep:init", "prep:containers", "prep:overflow").ConfigureAwait(continueOnCapturedContext: false);
		}
		if (flag)
		{
			await PayDayEffectStore.AcknowledgeAppliedBatchAsync(scope, new string[1] { "prep:bootstrap" }).ConfigureAwait(continueOnCapturedContext: false);
			bootstrapApplied = true;
		}
		if (!bootstrapApplied && !(await PayDayEffectStore.ExecuteAsync(scope, "prep:bootstrap", Array.Empty<string>(), (MySqlConnection _, MySqlTransaction _) => Task.FromResult(new EffectResult
		{
			Status = "applied"
		})).ConfigureAwait(continueOnCapturedContext: false)).AlreadyApplied)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Cityhall.lastHourTax = 0L;
			}, SqlExecutionScope.CurrentToken, "RunPrepPhaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 461).ConfigureAwait(continueOnCapturedContext: false);
			await PropertyOverflowService.ProcessOfflineGraceExpired().ConfigureAwait(continueOnCapturedContext: false);
		}
		Dictionary<int, long> activityPay = await Trigger.RunOnMainThreadAsync(() =>
		{
			Dictionary<int, long> dictionary = new Dictionary<int, long>();
			foreach (KeyValuePair<int, ActivityPoint> activity in NeptuneEvo.World.ActivityWar.Manager.Activities)
			{
				ActivityPoint value = activity.Value;
				if (value.Owner != -1)
				{
					if (!dictionary.ContainsKey(value.Owner))
					{
						dictionary[value.Owner] = 0L;
					}
					dictionary[value.Owner] += Config.PRICE_FOR_ANY_ACTIVIY;
				}
			}
			return dictionary;
		}, SqlExecutionScope.CurrentToken, "RunPrepPhaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 466).ConfigureAwait(continueOnCapturedContext: false);
		List<string> entityKeys = activityPay.Keys.Select((int id) => $"org:{id}").ToList();
		EffectExecutionResult effectExecutionResult = await PayDayEffectStore.ExecuteAsync(scope, "prep:activitywar", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			foreach (KeyValuePair<int, long> item in activityPay)
			{
				await using MySqlCommand cmd = new MySqlCommand("UPDATE `organizations` SET `Money`=`Money`+@a WHERE `Organization`=@id", conn, tx);
				cmd.Parameters.AddWithValue("@a", item.Value);
				cmd.Parameters.AddWithValue("@id", item.Key);
				await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			return new EffectResult
			{
				Status = "applied",
				PayloadJson = JsonConvert.SerializeObject(activityPay)
			};
		}).ConfigureAwait(continueOnCapturedContext: false);
		await ReconcileOrganizationsAsync((string.IsNullOrEmpty(effectExecutionResult.PayloadJson) ? activityPay : (JsonConvert.DeserializeObject<Dictionary<int, long>>(effectExecutionResult.PayloadJson) ?? activityPay)).Keys).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void WarmPaydayAccounts(Context ctx)
	{
		foreach (BizSnap business in ctx.Businesses)
		{
			Bank.EnsureAccountLoaded(business.BankId);
		}
		foreach (HouseSnap taxHouse in ctx.TaxHouses)
		{
			Bank.EnsureAccountLoaded(taxHouse.BankId);
		}
		foreach (AtmSnap atm in ctx.Atms)
		{
			Bank.EnsureAccountLoaded(atm.BankId);
		}
	}

	private static async Task<Context> SnapshotContextAsync(DateTime hourBucket, string scope)
	{
		Context ctx = new Context
		{
			HourBucket = hourBucket,
			Scope = scope
		};
		List<ExtPlayer> players = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			players = Main.CapturePeriodicCharacters().Players;
		}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 526).ConfigureAwait(continueOnCapturedContext: false);
		await SnapshotListSliced(players.Count, (int from, long budgetEnd) =>
		{
			int i;
			for (i = from; i < players.Count; i++)
			{
				if (Environment.TickCount64 >= budgetEnd)
				{
					break;
				}
				SnapshotOnePlayer(ctx, players[i]);
			}
			return i;
		}).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (FamilyZoneData value in NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values)
			{
				if (value.OrganizationId != 0)
				{
					if (!ctx.FamilyZonesSalary.ContainsKey(value.OrganizationId))
					{
						ctx.FamilyZonesSalary[value.OrganizationId] = 0L;
					}
					ctx.FamilyZonesSalary[value.OrganizationId] += NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZoneMoney;
				}
			}
		}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 542).ConfigureAwait(continueOnCapturedContext: false);
		await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (Main.ServerSettings.IsBusinessTax)
		{
			List<Business> businesses = null;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				businesses = new List<Business>(BusinessManager.BizList.Count);
				foreach (Business value2 in BusinessManager.BizList.Values)
				{
					businesses.Add(value2);
				}
			}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 558).ConfigureAwait(continueOnCapturedContext: false);
			await SnapshotListSliced(businesses.Count, (int from, long budgetEnd) =>
			{
				int num = from;
				while (num < businesses.Count && Environment.TickCount64 < budgetEnd)
				{
					Business business = businesses[num++];
					if (business.ID > 0 && business.IsOwner())
					{
						ctx.Businesses.Add(new BizSnap
						{
							Id = business.ID,
							BankId = business.BankID,
							OwnerUuid = business.OwnerUuid,
							SellPrice = business.SellPrice,
							Tax = business.Tax,
							Mafia = business.Mafia
						});
					}
				}
				return num;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (Main.ServerSettings.IsHouseTax)
		{
			List<House> houses = null;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				houses = new List<House>(HouseManager.HousesById.Count);
				foreach (House value3 in HouseManager.HousesById.Values)
				{
					houses.Add(value3);
				}
			}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 590).ConfigureAwait(continueOnCapturedContext: false);
			await SnapshotListSliced(houses.Count, (int from, long budgetEnd) =>
			{
				int num = from;
				while (num < houses.Count && Environment.TickCount64 < budgetEnd)
				{
					House house = houses[num++];
					if (house.ID > 0 && house.IsOwned)
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(house.OwnerUuid);
						double houseAuctionBuyMultiplier = ((playerByUUID != null && playerByUUID.IsCharacterData()) ? NeptuneEvo.Premium.Repository.GetHouseAuctionBuyMultiplier(playerByUUID) : 0.6);
						ctx.TaxHouses.Add(new HouseSnap
						{
							Id = house.ID,
							BankId = house.BankID,
							OwnerUuid = house.OwnerUuid,
							Price = house.Price,
							Type = house.Type,
							HouseAuctionBuyMultiplier = houseAuctionBuyMultiplier
						});
					}
				}
				return num;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		List<AtmData> atms = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			atms = new List<AtmData>();
			foreach (AtmData item in NeptuneEvo.Atms.Repository.GetAll())
			{
				atms.Add(item);
			}
		}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 624).ConfigureAwait(continueOnCapturedContext: false);
		if (atms != null && atms.Count > 0)
		{
			await SnapshotListSliced(atms.Count, (int from, long budgetEnd) =>
			{
				int num = from;
				while (num < atms.Count && Environment.TickCount64 < budgetEnd)
				{
					AtmData atmData = atms[num++];
					ctx.Atms.Add(new AtmSnap
					{
						Id = (int)atmData.Id,
						BankId = atmData.BankId,
						OwnerUuid = atmData.OwnerUuid,
						SellPrice = atmData.GetDisplaySellPrice(),
						HourlyTax = atmData.GetHourlyTax(),
						IsPremium = atmData.IsPremium,
						ChecksRepossess = ChecksRepossessService.IsEmptyTooLong(atmData)
					});
				}
				return num;
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (GangsCapture.GangPoint value4 in GangsCapture.GangPoints.Values)
			{
				ctx.GangPoints.Add((value4.GangOwner, EconomyConfig.GangForPoint));
			}
			foreach (PlayerSnap playerSnap in ctx.PlayerSnaps)
			{
				if (playerSnap.LastHourMin >= 15 && playerSnap.OrgId > 0 && ctx.FamilyZonesSalary.ContainsKey(playerSnap.OrgId))
				{
					if (!ctx.FamilyZonesPlayers.ContainsKey(playerSnap.OrgId))
					{
						ctx.FamilyZonesPlayers[playerSnap.OrgId] = 0;
					}
					ctx.FamilyZonesPlayers[playerSnap.OrgId]++;
				}
			}
		}, SqlExecutionScope.CurrentToken, "SnapshotContextAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 654).ConfigureAwait(continueOnCapturedContext: false);
		return ctx;
	}

	private static async Task SnapshotListSliced(int count, Func<int, long, int> advance)
	{
		int index = 0;
		while (index < count)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			int from = index;
			int next = from;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				next = advance(from, Environment.TickCount64 + 16);
			}, SqlExecutionScope.CurrentToken, "SnapshotListSliced", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 682).ConfigureAwait(continueOnCapturedContext: false);
			if (next <= from)
			{
				next = from + 1;
			}
			index = next;
			if (index < count)
			{
				await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static void SnapshotOnePlayer(Context ctx, ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		AccountData accountData = player.GetAccountData();
		OrganizationData organizationData = player.GetOrganizationData();
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		long rankSalary = 0L;
		int fractionId = fractionMemberData?.Id ?? 0;
		byte fractionRank = fractionMemberData?.Rank ?? 0;
		if (fractionMemberData != null)
		{
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null && fractionData.Ranks.TryGetValue(fractionMemberData.Rank, out RankData value))
			{
				rankSalary = value.Salary;
			}
		}
		PremiumBenefits benefits = NeptuneEvo.Premium.Repository.GetBenefits(player);
		ctx.PlayerSnaps.Add(new PlayerSnap
		{
			Uuid = characterData.UUID,
			LastHourMin = characterData.LastHourMin,
			WorkID = characterData.WorkID,
			LVL = characterData.LVL,
			FractionId = fractionId,
			FractionRank = fractionRank,
			RankSalary = rankSalary,
			OrgId = (organizationData?.Id ?? 0),
			OrgSalaryPct = (organizationData?.Salary ?? 0),
			PremiumTier = (int)NeptuneEvo.Premium.Repository.GetTier(player),
			PayDayMultiplier = benefits.PayDayMultiplier,
			GovernorAppreciation = (characterData.Time.GovernorAppreciationUntilUtc > DateTime.UtcNow),
			BankId = characterData.Bank,
			IsGovDuty = GovPaydayHelper.IsPlayerOnGovDuty(player),
			AccountLogin = (accountData?.Login ?? ""),
			Player = player
		});
	}

	private static async Task ProcessPlayersSliced(Context ctx)
	{
		List<Exception> errors = new List<Exception>();
		int index = 0;
		while (index < ctx.PlayerSnaps.Count)
		{
			int end = Math.Min(index + 8, ctx.PlayerSnaps.Count);
			for (int i = index; i < end; i++)
			{
				SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
				try
				{
					await ProcessOnePlayerAsync(ctx.PlayerSnaps[i], ctx).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex) when (!(ex is OperationCanceledException))
				{
					errors.Add(ex);
					Main.Log.Write($"payDayTrigger player {ctx.PlayerSnaps[i].Uuid} Exception: {ex}");
				}
			}
			index = end;
			if (index < ctx.PlayerSnaps.Count)
			{
				await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		if (errors.Count > 0)
		{
			throw new AggregateException("PayDay players phase failed", errors);
		}
	}

	private static async Task ProcessOnePlayerAsync(PlayerSnap snap, Context ctx)
	{
		if (snap.LastHourMin < 15)
		{
			await EnqueueProjectionAsync(() =>
			{
				GameLog.Money("server", $"player({snap.Uuid})", 0L, "nopayday(15min)");
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(snap.Uuid);
				if (playerByUUID != null)
				{
					Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustPlay15MinForPd), 3000);
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		long payment = 0L;
		byte type = 0;
		if (snap.FractionId > 0 && NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(snap.FractionId, out var value))
		{
			switch (value)
			{
			case FractionsType.None:
			case FractionsType.Mafia:
			case FractionsType.Gangs:
			case FractionsType.Bikers:
				type = 1;
				if (snap.WorkID == 0)
				{
					type = 2;
					payment += Convert.ToInt64((float)(((snap.LVL < 30) ? Main.PricesSettings.PosobieNew : Main.PricesSettings.PosobieOld) * Main.ServerSettings.MoneyMultiplier) * snap.PayDayMultiplier);
				}
				break;
			case FractionsType.Gov:
				type = 1;
				if (snap.IsGovDuty)
				{
					type = 3;
					payment += GovPaydayHelper.CalculateGovPayday(Main.ServerSettings.MoneyMultiplier, snap.PayDayMultiplier * (snap.GovernorAppreciation ? 1.5f : 1f));
				}
				break;
			case FractionsType.Nongov:
				type = 3;
				payment += Convert.ToInt64((float)(snap.RankSalary * Main.ServerSettings.MoneyMultiplier) * snap.PayDayMultiplier * (snap.GovernorAppreciation ? 1.5f : 1f));
				break;
			}
		}
		else
		{
			type = 1;
			if (snap.WorkID == 0)
			{
				type = 2;
				payment += Convert.ToInt64((float)(((snap.LVL < 30) ? Main.PricesSettings.PosobieNew : Main.PricesSettings.PosobieOld) * Main.ServerSettings.MoneyMultiplier) * snap.PayDayMultiplier);
			}
		}
		int num = Math.Min(4, Math.Max(0, snap.PremiumTier));
		int[] array = new int[5] { 1, 1, 1, 2, 2 };
		int expAmount = checked(array[num] * Main.ServerSettings.ExpMultiplier);
		List<string> entityKeys = new List<string> { EconomyWriteCoordinator.Character(snap.Uuid) };
		EffectExecutionResult exec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"player:{snap.Uuid}:payday", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			EffectResult result;
			await using (MySqlCommand upd = new MySqlCommand("UPDATE `characters` SET `lasthour`=0 WHERE `uuid`=@u", conn, tx))
			{
				upd.Parameters.AddWithValue("@u", snap.Uuid);
				await upd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				if (payment != 0L)
				{
					await EconomyLedger.EnqueueInTransaction(conn, tx, $"{ctx.Scope}:player:{snap.Uuid}:payday", "character", snap.Uuid, payment, "payday").ConfigureAwait(continueOnCapturedContext: false);
				}
				result = new EffectResult
				{
					Status = "applied",
					PayloadJson = JsonConvert.SerializeObject(new PlayerPaydayPayload
					{
						Amount = payment,
						Type = type,
						ExpAmount = expAmount
					}),
					OutboxActions = new List<EconomyOutboxAction> { PayDayProgressDelivery.MakeAction(ctx.Scope, snap.Uuid, ctx.HourBucket.Ticks, expAmount, payment) }
				};
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (payment != 0L)
		{
			await EconomyLedger.DrainCharacterAsync(snap.Uuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		PlayerPaydayPayload payload = (string.IsNullOrEmpty(exec.PayloadJson) ? new PlayerPaydayPayload
		{
			Amount = payment,
			Type = type
		} : (JsonConvert.DeserializeObject<PlayerPaydayPayload>(exec.PayloadJson) ?? new PlayerPaydayPayload()));
		bool flag = payload.Type == 3 && payload.Amount > 0;
		if (flag)
		{
			flag = await EconomyLedger.ReadStatusByCreditKeyAsync($"{ctx.Scope}:player:{snap.Uuid}:payday").ConfigureAwait(continueOnCapturedContext: false) == "applied";
		}
		bool fractionSalaryPaid = flag;
		await PayDayProgressDelivery.EnsureAndApplyAsync(ctx.Scope, snap.Uuid, ctx.HourBucket.Ticks, payload.ExpAmount.GetValueOrDefault(expAmount), payload.Amount).ConfigureAwait(continueOnCapturedContext: false);
		await EnqueueProjectionAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(snap.Uuid);
			if (!(playerByUUID == null))
			{
				if (fractionSalaryPaid && playerByUUID.GetFractionId() == snap.FractionId)
				{
					NeptuneEvo.Fractions.Progress.Repository.Record(playerByUUID, "payday", (int)Math.Min(payload.Amount, 2147483647L), $"{ctx.Scope}:player:{snap.Uuid}:payday");
				}
				if (!exec.AlreadyApplied)
				{
					switch (payload.Type)
					{
					case 0:
						GameLog.Money("server", $"player({snap.Uuid})", payload.Amount, "payday(exp)");
						break;
					case 1:
						GameLog.Money("server", $"player({snap.Uuid})", payload.Amount, "payday(exp,noallowance)");
						break;
					case 2:
						GameLog.Money("server", $"player({snap.Uuid})", payload.Amount, "payday(exp,allowance)");
						break;
					case 3:
						GameLog.Money("server", $"player({snap.Uuid})", payload.Amount, "payday(exp,payday)");
						break;
					}
				}
				Rewards.ProcessHourlyTc(playerByUUID);
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task PayFamilyZonesAsync(Context ctx)
	{
		List<Exception> errors = new List<Exception>();
		int zoneMoney = NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZoneMoney;
		foreach (KeyValuePair<int, long> item in ctx.FamilyZonesSalary)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			try
			{
				long amount = item.Value;
				if (amount <= 0)
				{
					continue;
				}
				int zoneCount = (int)((zoneMoney > 0) ? (amount / zoneMoney) : 0);
				if (zoneCount <= 0)
				{
					continue;
				}
				int orgId = item.Key;
				if (!(await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId) != null, SqlExecutionScope.CurrentToken, "PayFamilyZonesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 921).ConfigureAwait(continueOnCapturedContext: false)))
				{
					continue;
				}
				EffectExecutionResult exec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"org:{orgId}:family_zone", new string[1] { $"org:{orgId}" }, async (MySqlConnection conn, MySqlTransaction tx) =>
				{
					EffectResult result;
					await using (MySqlCommand cmd = new MySqlCommand("UPDATE `organizations` SET `Money`=`Money`+@a, `reputation`=LEAST(100000,GREATEST(-100000,`reputation`+@r)) WHERE `Organization`=@id", conn, tx))
					{
						cmd.Parameters.AddWithValue("@a", amount);
						cmd.Parameters.AddWithValue("@r", zoneCount);
						cmd.Parameters.AddWithValue("@id", orgId);
						await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						result = new EffectResult
						{
							Status = "applied",
							PayloadJson = JsonConvert.SerializeObject(new
							{
								amount = amount,
								reputation = zoneCount
							})
						};
					}
					return result;
				}).ConfigureAwait(continueOnCapturedContext: false);
				await ReconcileOrganizationsAsync(new int[1] { orgId }, reputation: true).ConfigureAwait(continueOnCapturedContext: false);
				if (exec.AlreadyApplied)
				{
					continue;
				}
				await EnqueueProjectionAsync(() =>
				{
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
					if (organizationData != null)
					{
						GameLog.Money("server", $"org({organizationData.Id})", amount, "familyZoneHold");
					}
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				errors.Add(ex);
			}
		}
		if (errors.Count > 0)
		{
			throw new AggregateException("PayDay family phase failed", errors);
		}
	}

	private static async Task RunBonusPhaseAsync(Context ctx)
	{
		if (!(await PayDayEffectStore.IsAppliedAsync(ctx.Scope, "bonus:happyhours").ConfigureAwait(continueOnCapturedContext: false)))
		{
			List<int> winners = await Trigger.RunOnMainThreadAsync(() =>
			{
				List<int> list = NeptuneEvo.World.PayDayBonus.Repository.TakeHappyHourWinnerUuids(Main.ServerSettings.NumberWinners);
				NeptuneEvo.World.PayDayBonus.Repository.AwardHappyHourWinners(list);
				return list;
			}, SqlExecutionScope.CurrentToken, "RunBonusPhaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 970).ConfigureAwait(continueOnCapturedContext: false);
			await PayDayEffectStore.ExecuteAsync(ctx.Scope, "bonus:happyhours", Array.Empty<string>(), (MySqlConnection _, MySqlTransaction _) => Task.FromResult(new EffectResult
			{
				Status = "applied",
				PayloadJson = JsonConvert.SerializeObject(winners)
			})).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task ProcessBusinessTaxesSliced(Context ctx)
	{
		if (!Main.ServerSettings.IsBusinessTax)
		{
			return;
		}
		List<Exception> errors = new List<Exception>();
		int cityId = 6;
		int index = 0;
		foreach (BizSnap biz in ctx.Businesses)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			try
			{
				await ProcessOneBusinessTaxAsync(biz, ctx, cityId).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				errors.Add(ex);
				Main.Log.Write($"payDayTrigger biz {biz.Id} Exception: {ex}");
			}
			index++;
			if ((index & 3) == 0)
			{
				await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		if (errors.Count <= 0)
		{
			return;
		}
		throw new AggregateException("PayDay business phase failed", errors);
	}

	private static async Task ProcessOneBusinessTaxAsync(BizSnap biz, Context ctx, int cityId)
	{
		if (biz.Id <= 0)
		{
			return;
		}
		long tax = Convert.ToInt64((double)biz.SellPrice / 100.0 * biz.Tax);
		long mafiaPay = ((biz.Mafia != -1) ? EconomyConfig.MafiaForBiz : 0);
		List<string> keys = new List<string>
		{
			EconomyWriteCoordinator.Business(biz.Id),
			EconomyWriteCoordinator.Bank(biz.BankId),
			EconomyWriteCoordinator.Fraction(cityId)
		};
		if (biz.Mafia != -1)
		{
			keys.Add(EconomyWriteCoordinator.Fraction(biz.Mafia));
		}
		if (biz.OwnerUuid > 0)
		{
			keys.Add(EconomyWriteCoordinator.Character(biz.OwnerUuid));
		}
		if (!(await EconomyLedger.DrainBankAsync(biz.BankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"Business tax account pending bank={biz.BankId}");
		}
		EffectExecutionResult taxExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"biz:{biz.Id}:tax", keys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			EconomyMoneyDebitOutcome balance = await EconomyMoneyDebit.TryDebitInTx(conn, tx, "bank", biz.BankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
			if (!balance.Ok)
			{
				throw new InvalidOperationException($"Business tax account missing bank={biz.BankId}");
			}
			if (mafiaPay > 0 && biz.Mafia != -1)
			{
				await using MySqlCommand mafiaCmd = new MySqlCommand("UPDATE `fractions` SET `money`=`money`+@a WHERE `id`=@id", conn, tx);
				mafiaCmd.Parameters.AddWithValue("@a", mafiaPay);
				mafiaCmd.Parameters.AddWithValue("@id", biz.Mafia);
				await mafiaCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!(await EconomyLedger.EnqueueInTransaction(conn, tx, $"{ctx.Scope}:biz:{biz.Id}:tax", "bank", biz.BankId, -tax, "tax").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"Business tax enqueue failed bank={biz.BankId}");
			}
			EffectResult result;
			await using (MySqlCommand cityCmd = new MySqlCommand("UPDATE `fractions` SET `money`=`money`+@t WHERE `id`=@id", conn, tx))
			{
				cityCmd.Parameters.AddWithValue("@t", tax);
				cityCmd.Parameters.AddWithValue("@id", cityId);
				await cityCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				result = new EffectResult
				{
					Status = "applied",
					PayloadJson = JsonConvert.SerializeObject(new TaxPayload
					{
						Tax = tax,
						NeedRepossess = (balance.BalanceAfter < tax),
						OwnerUuid = biz.OwnerUuid,
						MafiaId = biz.Mafia,
						MafiaPay = mafiaPay
					})
				};
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		TaxPayload taxPayload = (string.IsNullOrEmpty(taxExec.PayloadJson) ? new TaxPayload
		{
			Tax = tax,
			NeedRepossess = false,
			MafiaId = biz.Mafia
		} : (JsonConvert.DeserializeObject<TaxPayload>(taxExec.PayloadJson) ?? new TaxPayload()));
		await ReconcileFractionsAsync(new int[2] { cityId, taxPayload.MafiaId }).ConfigureAwait(continueOnCapturedContext: false);
		await EnqueueProjectionAsync(() =>
		{
			if (!taxExec.AlreadyApplied)
			{
				if (BusinessManager.BizList.TryGetValue(biz.Id, out Business value))
				{
					value.Zatratq += taxPayload.Tax;
				}
				Cityhall.lastHourTax += taxPayload.Tax;
				GameLog.Money($"biz({biz.Id})", "frac(6)", taxPayload.Tax, "bizTaxHour");
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await EconomyLedger.DrainBankAsync(biz.BankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			Main.Log.Write($"payDayTrigger biz {biz.Id} repossess deferred: bank drain pending");
		}
		else
		{
			if (!taxPayload.NeedRepossess)
			{
				return;
			}
			long compensation = Convert.ToInt64((double)biz.SellPrice * 0.8);
			bool toAuction = ThreadSafeRandom.Next(0, 2) == 0;
			string text = $"{ctx.Scope}:biz:{biz.Id}:repossess";
			if (!(await PropertyOwnershipStore.TryCommitDetailedAsync(text, OwnershipAssetKind.business, biz.Id, biz.OwnerUuid, 0, "repossess", null, (biz.OwnerUuid > 0 && compensation > 0) ? new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec(text, "character", biz.OwnerUuid, compensation, "repossess")) : ((PropertyEconomyCreditSpec?)null), null, biz.BankId).ConfigureAwait(continueOnCapturedContext: false)).Ok)
			{
				Main.Log.Write($"payDayTrigger biz {biz.Id} repossess ownership commit failed");
				return;
			}
			if (biz.OwnerUuid > 0 && compensation > 0)
			{
				await EconomyLedger.DrainCharacterAsync(biz.OwnerUuid).ConfigureAwait(continueOnCapturedContext: false);
			}
			List<string> list = new List<string>
			{
				EconomyWriteCoordinator.Business(biz.Id),
				EconomyWriteCoordinator.Bank(biz.BankId)
			};
			if (biz.OwnerUuid > 0)
			{
				list.Add(EconomyWriteCoordinator.Character(biz.OwnerUuid));
			}
			EffectExecutionResult repoExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"biz:{biz.Id}:repossess_settle", list, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				RepossessPayload value = new RepossessPayload
				{
					Compensation = compensation,
					OwnerUuid = biz.OwnerUuid,
					ToAuction = toAuction
				};
				EffectResult effectResult = new EffectResult
				{
					Status = "applied",
					PayloadJson = JsonConvert.SerializeObject(value)
				};
				if (toAuction)
				{
					effectResult.OutboxActions.Add(new EconomyOutboxAction
					{
						ActionKey = $"auction:biz:{biz.Id}",
						PayloadJson = JsonConvert.SerializeObject(new
						{
							id = biz.Id
						})
					});
				}
				return effectResult;
			}).ConfigureAwait(continueOnCapturedContext: false);
			RepossessPayload repoPayload = (string.IsNullOrEmpty(repoExec.PayloadJson) ? new RepossessPayload
			{
				Compensation = compensation,
				OwnerUuid = biz.OwnerUuid,
				ToAuction = toAuction
			} : (JsonConvert.DeserializeObject<RepossessPayload>(repoExec.PayloadJson) ?? new RepossessPayload()));
			await EnqueueProjectionAsync(() =>
			{
				int ownerUuid = biz.OwnerUuid;
				if (ownerUuid > 0)
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData() && !repoExec.AlreadyApplied)
					{
						Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizSlet), 3000);
					}
					if (!repoExec.AlreadyApplied)
					{
						GameLog.Money("server", $"player({ownerUuid})", compensation, $"bizTax({biz.Id})");
					}
				}
				MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, biz.Id, biz.OwnerUuid);
				if (!repoPayload.ToAuction)
				{
					ctx.AuctionBusinesses.Add(biz.Id);
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task ProcessAtmTaxesSliced(Context ctx)
	{
		List<Exception> errors = new List<Exception>();
		int cityId = 6;
		int index = 0;
		foreach (AtmSnap atm in ctx.Atms)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			try
			{
				await ProcessOneAtmTaxAsync(atm, ctx, cityId).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				errors.Add(ex);
				Main.Log.Write($"payDayTrigger atm {atm.Id} Exception: {ex}");
			}
			index++;
			if ((index & 3) == 0)
			{
				await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		if (errors.Count > 0)
		{
			throw new AggregateException("PayDay atm phase failed", errors);
		}
	}

	private static async Task ProcessOneAtmTaxAsync(AtmSnap atm, Context ctx, int cityId)
	{
		if (atm.ChecksRepossess)
		{
			if (!(await PropertyOwnershipStore.TryCommitAsync($"{ctx.Scope}:atm:{atm.Id}:checks_repossess", OwnershipAssetKind.atm, atm.Id, atm.OwnerUuid, 0, "checks_repossess").ConfigureAwait(continueOnCapturedContext: false)))
			{
				Main.Log.Write($"payDayTrigger atm {atm.Id} checks repossess ownership commit failed");
				return;
			}
			List<string> entityKeys = new List<string> { EconomyWriteCoordinator.Atm(atm.Id) };
			if (!(await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"atm:{atm.Id}:checks_repossess_settle", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				EffectResult result;
				await using (MySqlCommand clear = new MySqlCommand("UPDATE `atms` SET `checks_left`=0, `checks_empty_since`=NULL, `owner_markup`=0 WHERE `id`=@id", conn, tx))
				{
					clear.Parameters.AddWithValue("@id", atm.Id);
					await clear.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					result = new EffectResult
					{
						Status = "applied"
					};
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false)).AlreadyApplied)
			{
				await EnqueueProjectionAsync(() =>
				{
					ChecksRepossessService.ProjectRepossessed(atm.Id, atm.OwnerUuid);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else
		{
			if (!Main.ServerSettings.IsBusinessTax || atm.OwnerUuid <= 0 || atm.HourlyTax <= 0)
			{
				return;
			}
			long tax = atm.HourlyTax;
			List<string> keys = new List<string>
			{
				EconomyWriteCoordinator.Atm(atm.Id),
				EconomyWriteCoordinator.Bank(atm.BankId),
				EconomyWriteCoordinator.Fraction(cityId),
				EconomyWriteCoordinator.Character(atm.OwnerUuid)
			};
			if (!(await EconomyLedger.DrainBankAsync(atm.BankId).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"ATM tax account pending bank={atm.BankId}");
			}
			EffectExecutionResult taxExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"atm:{atm.Id}:tax", keys, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				EconomyMoneyDebitOutcome balance = await EconomyMoneyDebit.TryDebitInTx(conn, tx, "bank", atm.BankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
				if (!balance.Ok)
				{
					throw new InvalidOperationException($"ATM tax account missing bank={atm.BankId}");
				}
				if (!(await EconomyLedger.EnqueueInTransaction(conn, tx, $"{ctx.Scope}:atm:{atm.Id}:tax", "bank", atm.BankId, -tax, "tax").ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"ATM tax enqueue failed bank={atm.BankId}");
				}
				EffectResult result;
				await using (MySqlCommand cityCmd = new MySqlCommand("UPDATE `fractions` SET `money`=`money`+@t WHERE `id`=@id", conn, tx))
				{
					cityCmd.Parameters.AddWithValue("@t", tax);
					cityCmd.Parameters.AddWithValue("@id", cityId);
					await cityCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					EffectResult effectResult;
					await using (MySqlCommand zat = new MySqlCommand("UPDATE `atms` SET `zatratq`=`zatratq`+@t WHERE `id`=@id", conn, tx))
					{
						zat.Parameters.AddWithValue("@t", tax);
						zat.Parameters.AddWithValue("@id", atm.Id);
						await zat.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						effectResult = new EffectResult
						{
							Status = "applied",
							PayloadJson = JsonConvert.SerializeObject(new TaxPayload
							{
								Tax = tax,
								NeedRepossess = (balance.BalanceAfter < tax),
								OwnerUuid = atm.OwnerUuid
							})
						};
					}
					result = effectResult;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
			TaxPayload taxPayload = (string.IsNullOrEmpty(taxExec.PayloadJson) ? new TaxPayload() : (JsonConvert.DeserializeObject<TaxPayload>(taxExec.PayloadJson) ?? new TaxPayload()));
			await ReconcileFractionsAsync(new int[1] { cityId }).ConfigureAwait(continueOnCapturedContext: false);
			await EnqueueProjectionAsync(() =>
			{
				if (!taxExec.AlreadyApplied)
				{
					AtmData byId = NeptuneEvo.Atms.Repository.GetById(atm.Id);
					if (byId != null)
					{
						byId.Zatratq += taxPayload.Tax;
					}
					Cityhall.lastHourTax += taxPayload.Tax;
					GameLog.Money($"atm({atm.Id})", "frac(6)", taxPayload.Tax, "atmTaxHour");
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await EconomyLedger.DrainBankAsync(atm.BankId).ConfigureAwait(continueOnCapturedContext: false)))
			{
				Main.Log.Write($"payDayTrigger atm {atm.Id} repossess deferred: bank drain pending");
			}
			else
			{
				if (!taxPayload.NeedRepossess)
				{
					return;
				}
				long compensation = Convert.ToInt64((double)atm.SellPrice * 0.8);
				string text = $"{ctx.Scope}:atm:{atm.Id}:repossess";
				if (!(await PropertyOwnershipStore.TryCommitDetailedAsync(text, OwnershipAssetKind.atm, atm.Id, atm.OwnerUuid, 0, "repossess", null, (compensation > 0 && atm.OwnerUuid > 0) ? new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec(text, "character", atm.OwnerUuid, compensation, "repossess")) : ((PropertyEconomyCreditSpec?)null), null, atm.BankId).ConfigureAwait(continueOnCapturedContext: false)).Ok)
				{
					Main.Log.Write($"payDayTrigger atm {atm.Id} repossess ownership commit failed");
					return;
				}
				if (compensation > 0 && atm.OwnerUuid > 0)
				{
					await EconomyLedger.DrainCharacterAsync(atm.OwnerUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				List<string> entityKeys2 = new List<string>
				{
					EconomyWriteCoordinator.Atm(atm.Id),
					EconomyWriteCoordinator.Bank(atm.BankId),
					EconomyWriteCoordinator.Character(atm.OwnerUuid)
				};
				EffectExecutionResult repoExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"atm:{atm.Id}:repossess_settle", entityKeys2, async (MySqlConnection conn, MySqlTransaction tx) =>
				{
					EffectResult result;
					await using (MySqlCommand clear = new MySqlCommand("UPDATE `atms` SET `checks_left`=0, `checks_empty_since`=NULL, `owner_markup`=0 WHERE `id`=@id", conn, tx))
					{
						clear.Parameters.AddWithValue("@id", atm.Id);
						await clear.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						EffectResult effectResult = new EffectResult
						{
							Status = "applied",
							PayloadJson = JsonConvert.SerializeObject(new RepossessPayload
							{
								Compensation = compensation,
								OwnerUuid = atm.OwnerUuid,
								ToAuction = atm.IsPremium
							})
						};
						if (atm.IsPremium)
						{
							effectResult.OutboxActions.Add(new EconomyOutboxAction
							{
								ActionKey = $"auction:atm:{atm.Id}",
								PayloadJson = JsonConvert.SerializeObject(new
								{
									id = atm.Id
								})
							});
						}
						result = effectResult;
					}
					return result;
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(repoExec.PayloadJson))
				{
					if (JsonConvert.DeserializeObject<RepossessPayload>(repoExec.PayloadJson) == null)
					{
						new RepossessPayload();
					}
				}
				else
				{
					new RepossessPayload
					{
						Compensation = compensation,
						OwnerUuid = atm.OwnerUuid,
						ToAuction = atm.IsPremium
					};
				}
				await EnqueueProjectionAsync(() =>
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(atm.OwnerUuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData() && !repoExec.AlreadyApplied)
					{
						Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizSlet), 3000);
					}
					if (!repoExec.AlreadyApplied)
					{
						GameLog.Money("server", $"player({atm.OwnerUuid})", compensation, $"atmTax({atm.Id})");
					}
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.atm, atm.Id, atm.OwnerUuid);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static async Task ProcessHouseTaxesSliced(Context ctx)
	{
		if (!Main.ServerSettings.IsHouseTax)
		{
			return;
		}
		List<Exception> errors = new List<Exception>();
		int cityId = 6;
		int index = 0;
		foreach (HouseSnap house in ctx.TaxHouses)
		{
			SqlExecutionScope.CurrentToken.ThrowIfCancellationRequested();
			try
			{
				await ProcessOneHouseTaxAsync(house, ctx, cityId).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				errors.Add(ex);
				Main.Log.Write($"payDayTrigger house {house.Id} Exception: {ex}");
			}
			index++;
			if ((index & 3) == 0)
			{
				await Task.Delay(1, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		if (errors.Count <= 0)
		{
			return;
		}
		throw new AggregateException("PayDay house phase failed", errors);
	}

	private static async Task ProcessOneHouseTaxAsync(HouseSnap house, Context ctx, int cityId)
	{
		if (house.Id <= 0)
		{
			return;
		}
		long tax = Convert.ToInt64((double)house.Price / 100.0 * HouseManager.HouseTax);
		List<string> keys = new List<string>
		{
			EconomyWriteCoordinator.House(house.Id),
			EconomyWriteCoordinator.Bank(house.BankId),
			EconomyWriteCoordinator.Fraction(cityId)
		};
		if (house.OwnerUuid > 0)
		{
			keys.Add(EconomyWriteCoordinator.Character(house.OwnerUuid));
		}
		if (!(await EconomyLedger.DrainBankAsync(house.BankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException($"House tax account pending bank={house.BankId}");
		}
		EffectExecutionResult taxExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"house:{house.Id}:tax", keys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			EconomyMoneyDebitOutcome balance = await EconomyMoneyDebit.TryDebitInTx(conn, tx, "bank", house.BankId, 0L, requireFunds: false).ConfigureAwait(continueOnCapturedContext: false);
			if (!balance.Ok)
			{
				throw new InvalidOperationException($"House tax account missing bank={house.BankId}");
			}
			if (!(await EconomyLedger.EnqueueInTransaction(conn, tx, $"{ctx.Scope}:house:{house.Id}:tax", "bank", house.BankId, -tax, "tax").ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException($"House tax enqueue failed bank={house.BankId}");
			}
			EffectResult result;
			await using (MySqlCommand cityCmd = new MySqlCommand("UPDATE `fractions` SET `money`=`money`+@t WHERE `id`=@id", conn, tx))
			{
				cityCmd.Parameters.AddWithValue("@t", tax);
				cityCmd.Parameters.AddWithValue("@id", cityId);
				await cityCmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				result = new EffectResult
				{
					Status = "applied",
					PayloadJson = JsonConvert.SerializeObject(new TaxPayload
					{
						Tax = tax,
						NeedRepossess = (balance.BalanceAfter < tax),
						OwnerUuid = house.OwnerUuid
					})
				};
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		TaxPayload taxPayload = (string.IsNullOrEmpty(taxExec.PayloadJson) ? new TaxPayload() : (JsonConvert.DeserializeObject<TaxPayload>(taxExec.PayloadJson) ?? new TaxPayload()));
		await ReconcileFractionsAsync(new int[1] { cityId }).ConfigureAwait(continueOnCapturedContext: false);
		await EnqueueProjectionAsync(() =>
		{
			if (!taxExec.AlreadyApplied)
			{
				Cityhall.lastHourTax += taxPayload.Tax;
				if (house.Type != 7)
				{
					GameLog.Money($"house({house.Id})", "frac(6)", taxPayload.Tax, "houseTaxHour");
				}
				else
				{
					GameLog.Money($"park({house.Id})", "frac(6)", taxPayload.Tax, "parkTaxHour");
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await EconomyLedger.DrainBankAsync(house.BankId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			Main.Log.Write($"payDayTrigger house {house.Id} repossess deferred: bank drain pending");
		}
		else
		{
			if (!taxPayload.NeedRepossess)
			{
				return;
			}
			long compensation = Convert.ToInt64((double)house.Price * house.HouseAuctionBuyMultiplier);
			int[] source = new int[3] { 9, 10, 11 };
			bool toAuction = source.Contains(house.Type);
			string ownershipKey = $"{ctx.Scope}:house:{house.Id}:repossess";
			var (flag, num) = await MarketplaceOwnership.TryReadDbAsync(OwnershipAssetKind.house, house.Id).ConfigureAwait(continueOnCapturedContext: false);
			if (flag && num == 0)
			{
				bool listed = await MarketplaceListingStore.HasBlockingMarketPresenceAsync(LotType.House, house.Id.ToString()).ConfigureAwait(continueOnCapturedContext: false);
				int fromOwner = house.OwnerUuid;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, house.Id, fromOwner);
				}, SqlExecutionScope.CurrentToken, "ProcessOneHouseTaxAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 1546).ConfigureAwait(continueOnCapturedContext: false);
				await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"house:{house.Id}:repossess_settle", new string[2]
				{
					EconomyWriteCoordinator.House(house.Id),
					EconomyWriteCoordinator.Bank(house.BankId)
				}, (MySqlConnection _, MySqlTransaction _) => Task.FromResult(new EffectResult
				{
					Status = "skipped",
					PayloadJson = JsonConvert.SerializeObject(new RepossessPayload
					{
						Compensation = 0L,
						OwnerUuid = fromOwner,
						ToAuction = false
					})
				})).ConfigureAwait(continueOnCapturedContext: false);
				if (listed)
				{
					Main.Log.Write($"payDayTrigger house {house.Id} repossess skipped: sql owner already 0 (market listing), projection reconciled");
				}
				else
				{
					Main.Log.Write($"payDayTrigger house {house.Id} repossess skipped: sql owner already 0, projection reconciled");
				}
				return;
			}
			OwnershipCommitResult ownershipCommitResult = await PropertyOwnershipStore.TryCommitDetailedAsync(ownershipKey, OwnershipAssetKind.house, house.Id, house.OwnerUuid, 0, "repossess", null, (house.OwnerUuid > 0 && compensation > 0) ? new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec(ownershipKey, "character", house.OwnerUuid, compensation, "repossess")) : ((PropertyEconomyCreditSpec?)null), null, house.BankId).ConfigureAwait(continueOnCapturedContext: false);
			if (!ownershipCommitResult.Ok)
			{
				Main.Log.Write($"payDayTrigger house {house.Id} repossess ownership commit failed reason={ownershipCommitResult.Reason} expected={house.OwnerUuid} live={ownershipCommitResult.LiveOwner}");
				return;
			}
			if (house.OwnerUuid > 0 && compensation > 0)
			{
				await EconomyLedger.DrainCharacterAsync(house.OwnerUuid).ConfigureAwait(continueOnCapturedContext: false);
			}
			List<string> list = new List<string>
			{
				EconomyWriteCoordinator.House(house.Id),
				EconomyWriteCoordinator.Bank(house.BankId)
			};
			if (house.OwnerUuid > 0)
			{
				list.Add(EconomyWriteCoordinator.Character(house.OwnerUuid));
			}
			EffectExecutionResult repoExec = await PayDayEffectStore.ExecuteAsync(ctx.Scope, $"house:{house.Id}:repossess_settle", list, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				EffectResult result;
				await using (MySqlCommand clear = new MySqlCommand("UPDATE `houses` SET `roommates`='' WHERE `id`=@id", conn, tx))
				{
					clear.Parameters.AddWithValue("@id", house.Id);
					await clear.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					EffectResult effectResult = new EffectResult
					{
						Status = "applied",
						PayloadJson = JsonConvert.SerializeObject(new RepossessPayload
						{
							Compensation = compensation,
							OwnerUuid = house.OwnerUuid,
							ToAuction = toAuction
						})
					};
					if (toAuction)
					{
						effectResult.OutboxActions.Add(new EconomyOutboxAction
						{
							ActionKey = $"auction:house:{house.Id}",
							PayloadJson = JsonConvert.SerializeObject(new
							{
								id = house.Id
							})
						});
					}
					result = effectResult;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
			RepossessPayload repoPayload = (string.IsNullOrEmpty(repoExec.PayloadJson) ? new RepossessPayload
			{
				Compensation = compensation,
				OwnerUuid = house.OwnerUuid,
				ToAuction = toAuction
			} : (JsonConvert.DeserializeObject<RepossessPayload>(repoExec.PayloadJson) ?? new RepossessPayload()));
			await EnqueueProjectionAsync(() =>
			{
				int ownerUuid = house.OwnerUuid;
				if (ownerUuid > 0)
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData() && !repoExec.AlreadyApplied)
					{
						Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NalogPokaPoka), 3000);
					}
					if (!repoExec.AlreadyApplied)
					{
						if (house.Type != 7)
						{
							GameLog.Money("server", $"player({ownerUuid})", compensation, $"houseTax({house.Id})");
						}
						else
						{
							GameLog.Money("server", $"player({ownerUuid})", compensation, $"parkTax({house.Id})");
						}
					}
				}
				MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, house.Id, house.OwnerUuid);
				if (!repoPayload.ToAuction)
				{
					ctx.AuctionHouses.Add(house.Id);
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task FinalizePaydayAsync(Context ctx)
	{
		List<string> entityKeys = ctx.GangPoints.Select(((int GangOwner, long Amount) g) => EconomyWriteCoordinator.Fraction(g.GangOwner)).Distinct().ToList();
		EffectExecutionResult effectExecutionResult = await PayDayEffectStore.ExecuteAsync(ctx.Scope, "finalize:gangpoints", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			Dictionary<int, long> deltas = new Dictionary<int, long>();
			foreach (var (key, num) in ctx.GangPoints)
			{
				if (!deltas.ContainsKey(key))
				{
					deltas[key] = 0L;
				}
				deltas[key] += num;
			}
			foreach (KeyValuePair<int, long> item in deltas)
			{
				await using MySqlCommand cmd = new MySqlCommand("UPDATE `fractions` SET `money`=`money`+@a WHERE `id`=@id", conn, tx);
				cmd.Parameters.AddWithValue("@a", item.Value);
				cmd.Parameters.AddWithValue("@id", item.Key);
				await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
			return new EffectResult
			{
				Status = "applied",
				PayloadJson = JsonConvert.SerializeObject(deltas)
			};
		}).ConfigureAwait(continueOnCapturedContext: false);
		Dictionary<int, long> dictionary = null;
		if (!string.IsNullOrEmpty(effectExecutionResult.PayloadJson))
		{
			dictionary = JsonConvert.DeserializeObject<Dictionary<int, long>>(effectExecutionResult.PayloadJson);
		}
		if (dictionary != null)
		{
			await ReconcileFractionsAsync(dictionary.Keys).ConfigureAwait(continueOnCapturedContext: false);
		}
		await EnqueueProjectionAsync(() =>
		{
			List<House> houses = (from id in ctx.AuctionHouses
				select (!HouseManager.HousesById.TryGetValue(id, out House value)) ? null : value into h
				where h != null
				select h).Cast<House>().ToList();
			List<Business> businesses = (from id in ctx.AuctionBusinesses
				select (!BusinessManager.BizList.TryGetValue(id, out Business value)) ? null : value into b
				where b != null
				select b).Cast<Business>().ToList();
			NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(houses, businesses);
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task HandleAuctionBizAsync(string? payloadJson)
	{
		int id = ParseIdPayload(payloadJson, "id");
		if (id > 0)
		{
			Business biz = null;
			await Trigger.RunOnMainThreadAsync(() => BusinessManager.BizList.TryGetValue(id, out biz), "HandleAuctionBizAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 1725).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = biz != null;
			if (flag)
			{
				flag = !(await AuctionManager.SetPropertyToAuctionAsync(biz).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				EconomyIntegrityDiagnostics.AlertOperational("payday_auction_create_refused", $"biz={id}");
			}
		}
	}

	private static async Task HandleAuctionHouseAsync(string? payloadJson)
	{
		int id = ParseIdPayload(payloadJson, "id");
		if (id <= 0)
		{
			return;
		}
		House house = null;
		await Trigger.RunOnMainThreadAsync(() => house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == id), "HandleAuctionHouseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 1743).ConfigureAwait(continueOnCapturedContext: false);
		bool flag = house != null;
		if (flag)
		{
			flag = !(await AuctionManager.SetPropertyToAuctionAsync(house).ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			EconomyIntegrityDiagnostics.AlertOperational("payday_auction_create_refused", $"house={id}");
		}
	}

	private static async Task HandleAuctionAtmAsync(string? payloadJson)
	{
		int id = ParseIdPayload(payloadJson, "id");
		if (id > 0)
		{
			AtmData atm = null;
			await Trigger.RunOnMainThreadAsync(() => atm = NeptuneEvo.Atms.Repository.GetById(id), "HandleAuctionAtmAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 1761).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = atm != null;
			if (flag)
			{
				flag = !(await AuctionManager.SetPropertyToAuctionAsync(atm).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				EconomyIntegrityDiagnostics.AlertOperational("payday_auction_create_refused", $"atm={id}");
			}
		}
	}

	private static async Task HandleMechanicNotifyAsync(string effectKey, string? payloadJson)
	{
		if (string.IsNullOrEmpty(payloadJson))
		{
			return;
		}
		Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(payloadJson);
		if (dictionary == null)
		{
			return;
		}
		int ownerUuid = (dictionary.TryGetValue("ownerUuid", out var value) ? Convert.ToInt32(value) : 0);
		int houseId = (dictionary.TryGetValue("houseId", out var value2) ? Convert.ToInt32(value2) : 0);
		bool removed = dictionary.TryGetValue("removed", out var value3) && NeptuneEvo.Utils.Repository.SafeConvertToBoolean(value3);
		int price = (dictionary.TryGetValue("price", out var value4) ? Convert.ToInt32(value4) : 0);
		if (!(await EconomyEffectDelivery.TryClaimAsync(effectKey, ownerUuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		string message = (removed ? LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicRemovedNonPayment, houseId) : LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicDailyCharged, price, houseId));
		await Trigger.RunOnMainThreadAsync(() =>
		{
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessageToUuid(ownerUuid, 4386, message, ServerTime.NowMsk);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
			if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
			{
				if (removed)
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, message, 8000);
				}
				else
				{
					Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, message, 6000);
				}
			}
		}, "HandleMechanicNotifyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDay.cs", 1789).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static int ParseIdPayload(string? payloadJson, string key)
	{
		if (string.IsNullOrEmpty(payloadJson))
		{
			return 0;
		}
		try
		{
			Dictionary<string, int> dictionary = JsonConvert.DeserializeObject<Dictionary<string, int>>(payloadJson);
			int value;
			return (dictionary != null && dictionary.TryGetValue(key, out value)) ? value : 0;
		}
		catch
		{
			return 0;
		}
	}
}
