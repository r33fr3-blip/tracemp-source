using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Minigames;

public static class Repository
{
	public sealed class CrashBetEntry
	{
		public int Amount;

		public double? TakenMult;
	}

	private sealed class RouletteBacklogEntry
	{
		public long Id;

		public int Uuid;

		public int Win;

		public int Mult;
	}

	private static readonly nLog Log = new nLog("Minigames.Repository");

	private const double CrashPointBustChance = 0.24;

	private const double CrashPointAlpha = 0.38;

	private const double CrashPointMax = 7.0;

	private static readonly object MinigamesSync = new object();

	public static DateTime CrashTimeToStart = default;

	public static readonly Dictionary<int, double> CrashGameHistory = new Dictionary<int, double>();

	public static int CrashLastGameUuid;

	public static readonly Dictionary<int, CrashBetEntry> CrashBets = new Dictionary<int, CrashBetEntry>();

	public static readonly Dictionary<int, ExtPlayer> CrashClients = new Dictionary<int, ExtPlayer>();

	public static bool CrashRoundFlying;

	public static bool CrashRoundRigActive;

	public static double CrashCurrentMult = 1.0;

	public static double CrashPointValue = 2.0;

	public static DateTime CrashRoundStartedAt = default;

	public static double CrashRoundDurationSec;

	public static int CrashTickSeq;

	public static int CrashRoundTickBaseMs = 42;

	public static int CrashRoundTickJitterMs = 20;

	public static double CrashRoundTickPulseChance = 0.14;

	public static int CrashRoundTickPulseMinMs = 8;

	public static int CrashRoundTickPulseRangeMs = 16;

	private const double CrashGrowthK = 0.16;

	public const int CrashWaitSeconds = 10;

	private static readonly object CrashThrottleSync = new object();

	private static readonly Dictionary<int, long> CrashBetTakeLastThrottleMs = new Dictionary<int, long>();

	private static readonly Dictionary<int, long> CrashRegisterLastThrottleMs = new Dictionary<int, long>();

	public static readonly int[] RouletteMultipliers = new int[4] { 2, 3, 5, 10 };

	private static readonly (int mult, double weight)[] RouletteWeightedMultipliers = new (int, double)[4]
	{
		(2, 0.44),
		(3, 0.29),
		(5, 0.18),
		(10, 0.09)
	};

	private static readonly HashSet<int> RouletteRoundWinCredited = new HashSet<int>();

	public const int RouletteWaitSeconds = 10;

	public static DateTime RouletteTimeToStart = default;

	public static readonly Dictionary<int, Tuple<int, int>> RouletteBets = new Dictionary<int, Tuple<int, int>>();

	public static readonly Dictionary<int, ExtPlayer> RouletteClients = new Dictionary<int, ExtPlayer>();

	public static readonly Dictionary<int, int> RouletteGameHistory = new Dictionary<int, int>();

	public static int RouletteLastUuid;

	public static int RouletteWinningX = -1;

	public static DateTime RouletteSpinSinceMsk = default;

	public const int RouletteSpinDurationMs = 10000;

	private static readonly Dictionary<int, long> RouletteBetThrottleMs = new Dictionary<int, long>();

	private static readonly Dictionary<int, long> RouletteRegisterThrottleMs = new Dictionary<int, long>();

	private static readonly List<RouletteBacklogEntry> RoulettePayoutBacklogList = new List<RouletteBacklogEntry>();

	private static readonly object RoulettePayoutBacklogLock = new object();

	private static long RoulettePayoutBacklogId;

	private static int RoulettePayoutBacklogWorker;

	private static double CrashCryptoPickPoint()
	{
		if (CryptoUniform01() < 0.24)
		{
			return 1.0;
		}
		double num = CryptoUniform01();
		if (num > 0.999999)
		{
			num = 0.999999;
		}
		double num2 = Math.Pow(1.0 - num, -0.38);
		if (!double.IsFinite(num2) || num2 > 7.0)
		{
			num2 = 7.0;
		}
		if (num2 < 1.01)
		{
			num2 = 1.01;
		}
		return Math.Floor(num2 * 100.0) / 100.0;
	}

	private static int CryptoUniformIndex(int length)
	{
		if (length < 1)
		{
			return 0;
		}
		uint num = uint.MaxValue - uint.MaxValue % (uint)length;
		byte[] array = new byte[4];
		uint num2;
		do
		{
			RandomNumberGenerator.Fill(array);
			num2 = BitConverter.ToUInt32(array, 0);
		}
		while (num2 >= num);
		return (int)(num2 % (uint)length);
	}

	private static int CryptoUniformInt1To(int inclusiveMax)
	{
		if (inclusiveMax < 1)
		{
			return 1;
		}
		return CryptoUniformIndex(inclusiveMax) + 1;
	}

	private static double CryptoUniform01()
	{
		byte[] array = new byte[8];
		RandomNumberGenerator.Fill(array);
		return (double)BitConverter.ToUInt64(array, 0) / 1.8446744073709552E+19;
	}

	private static int RoulettePickWinningMultiplier()
	{
		double num = CryptoUniform01();
		double num2 = 0.0;
		(int, double)[] rouletteWeightedMultipliers = RouletteWeightedMultipliers;
		for (int i = 0; i < rouletteWeightedMultipliers.Length; i++)
		{
			(int, double) tuple = rouletteWeightedMultipliers[i];
			num2 += tuple.Item2;
			if (num < num2)
			{
				return tuple.Item1;
			}
		}
		return RouletteWeightedMultipliers[RouletteWeightedMultipliers.Length - 1].mult;
	}

	private static void RouletteBroadcastCountdownCancelled()
	{
		RouletteBroadcast2("CEF.Minigame.Roulette.StartTimer", ServerTime.FormatRoundTripMsk(ServerTime.NowMsk), 0);
		RouletteBroadcast1("CEF.Minigame.Roulette.BetState", 0);
		RouletteBroadcastStats();
	}

	public static async Task<bool> MinigamesDebitTraceCoinsAsync(ExtPlayer player, int amount, string msg)
	{
		if (player == null || amount < 1)
		{
			return false;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null || accountData.TraceCoins < amount)
		{
			return false;
		}
		return (await UpdateData.TraceCoinsTryApplyAsync(player, -amount, msg).ConfigureAwait(continueOnCapturedContext: false)).Item1;
	}

	public static async Task<(bool paid, string path)> MinigamesCreditTraceCoinsAsync(int uuid, int amount, string msg, Action<int, int>? backlogEnqueue = null)
	{
		if (amount < 1)
		{
			return (paid: false, path: "zero");
		}
		for (int attempt = 0; attempt < 4; attempt++)
		{
			if (attempt > 0)
			{
				await Task.Delay(400);
			}
			ExtPlayer live = null;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				live = Main.GetPlayerByUUID(uuid);
			}, "MinigamesCreditTraceCoinsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 132).ConfigureAwait(continueOnCapturedContext: false);
			if (live != null && (await UpdateData.TraceCoinsTryApplyAsync(live, amount, msg).ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				return (paid: true, path: "online");
			}
		}
		if (await Money.TryAddTraceCoinsByCharacterUuidAsync(uuid, amount, msg))
		{
			MinigamesSyncTraceCoinsOnline(uuid);
			return (paid: true, path: "db");
		}
		backlogEnqueue?.Invoke(uuid, amount);
		MinigamesLogger.EnqueueError("minigames", "CreditFailed", uuid, $"amount={amount} msg={msg}");
		return (paid: false, path: "backlog");
	}

	private static void MinigamesSyncTraceCoinsOnline(int uuid)
	{
		ExtPlayer p = Main.GetPlayerByUUID(uuid);
		if (!(p == null) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await UpdateData.SyncTraceCoinsFromDbAsync(p).ConfigureAwait(continueOnCapturedContext: false);
		}, p.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "MinigamesSyncTraceCoinsOnline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 163) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Minigames SyncTraceCoins admit rejected");
		}
	}

	private static void RouletteSendPlayerResult(ExtPlayer player, bool won, int payout, int mult)
	{
		if (!(player == null))
		{
			ClientEvent.Event(player, "CEF.Minigame.Roulette.PlayerResult", won ? 1 : 0, payout, mult);
		}
	}

	public static void PrefillCrashHistory(List<(int gameId, double point)> items)
	{
		if (items == null || items.Count == 0)
		{
			return;
		}
		lock (MinigamesSync)
		{
			foreach (var (num, value) in items)
			{
				if (num > 0)
				{
					CrashGameHistory[num] = value;
					if (num > CrashLastGameUuid)
					{
						CrashLastGameUuid = num;
					}
				}
			}
			while (CrashGameHistory.Count > 50)
			{
				int key = CrashGameHistory.Keys.Min();
				CrashGameHistory.Remove(key);
			}
		}
	}

	public static void PrefillRouletteHistory(List<(int gameId, int winX)> items)
	{
		if (items == null || items.Count == 0)
		{
			return;
		}
		lock (MinigamesSync)
		{
			foreach (var (num, value) in items)
			{
				if (num > 0)
				{
					RouletteGameHistory[num] = value;
					if (num > RouletteLastUuid)
					{
						RouletteLastUuid = num;
					}
				}
			}
			while (RouletteGameHistory.Count > 15)
			{
				int key = RouletteGameHistory.Keys.Min();
				RouletteGameHistory.Remove(key);
			}
		}
	}

	private static void CrashThrottlePruneDictionary(Dictionary<int, long> d, long nowMs)
	{
		if (d.Count <= 2000)
		{
			return;
		}
		long num = nowMs - 600000;
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, long> item in d)
		{
			if (item.Value < num)
			{
				list.Add(item.Key);
			}
		}
		foreach (int item2 in list)
		{
			d.Remove(item2);
		}
	}

	private static bool CrashBetTakeThrottleHit(int uuid)
	{
		long num = ServerTime.NowMsk.Ticks / 10000;
		lock (CrashThrottleSync)
		{
			CrashThrottlePruneDictionary(CrashBetTakeLastThrottleMs, num);
			if (CrashBetTakeLastThrottleMs.TryGetValue(uuid, out var value) && num - value < 180)
			{
				return true;
			}
			CrashBetTakeLastThrottleMs[uuid] = num;
			return false;
		}
	}

	private static bool CrashRegisterThrottleHit(int uuid)
	{
		long num = ServerTime.NowMsk.Ticks / 10000;
		lock (CrashThrottleSync)
		{
			CrashThrottlePruneDictionary(CrashRegisterLastThrottleMs, num);
			if (CrashRegisterLastThrottleMs.TryGetValue(uuid, out var value) && num - value < 250)
			{
				return true;
			}
			CrashRegisterLastThrottleMs[uuid] = num;
			return false;
		}
	}

	private static double CrashEvalRoundDurationSec(double crashPoint)
	{
		if (crashPoint <= 1.0)
		{
			return 0.0;
		}
		return Math.Log(crashPoint) / 0.16;
	}

	private static double CrashEvalMultiplier(double elapsedSec)
	{
		if (elapsedSec <= 0.0)
		{
			return 1.0;
		}
		return Math.Exp(0.16 * elapsedSec);
	}

	private static int CrashNextTickDelayMs()
	{
		int num = CrashRoundTickBaseMs + CryptoUniformIndex(CrashRoundTickJitterMs + 1) + CryptoUniformIndex(Math.Max(2, CrashRoundTickJitterMs / 2 + 1));
		if (CryptoUniform01() < CrashRoundTickPulseChance)
		{
			num += CrashRoundTickPulseMinMs + CryptoUniformIndex(CrashRoundTickPulseRangeMs + 1);
		}
		return Math.Max(18, num);
	}

	private static int CrashCurrentElapsedMsUnsafe()
	{
		if (CrashRoundStartedAt == default(DateTime))
		{
			return 0;
		}
		return (int)Math.Max(0.0, Math.Round((ServerTime.NowMsk - CrashRoundStartedAt).TotalMilliseconds));
	}

	private static void CrashBroadcastTick(double mult, int elapsedMs, int tickSeq)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in CrashClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, "CEF.Minigame.Crash.Tick", mult.ToString("F4", CultureInfo.InvariantCulture), elapsedMs, tickSeq);
			}
			else
			{
				CrashClients.Remove(item.Key);
			}
		}
	}

	private static void CrashRegister(ExtPlayer player)
	{
		if (!(player == null))
		{
			CrashClients[player.GetUUID()] = player;
		}
	}

	private static void CrashBroadcast1(string eventName, object a1)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in CrashClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, eventName, a1);
			}
			else
			{
				CrashClients.Remove(item.Key);
			}
		}
	}

	private static void CrashBroadcast2(string eventName, object a1, object a2)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in CrashClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, eventName, a1, a2);
			}
			else
			{
				CrashClients.Remove(item.Key);
			}
		}
	}

	private static string CrashBuildStatsJson(int viewerUuid)
	{
		lock (MinigamesSync)
		{
			int gameId = CrashLastGameUuid + 1;
			int count = CrashBets.Count;
			long num = 0L;
			foreach (CrashBetEntry value in CrashBets.Values)
			{
				if (!value.TakenMult.HasValue)
				{
					num += value.Amount;
				}
			}
			List<object> list = new List<object>();
			int num2 = 0;
			foreach (KeyValuePair<int, CrashBetEntry> item in CrashBets.OrderByDescending((KeyValuePair<int, CrashBetEntry> x) => x.Value.Amount))
			{
				string name = "—";
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Key);
				if (playerByUUID != null)
				{
					CharacterData characterData = playerByUUID.GetCharacterData();
					if (characterData != null)
					{
						name = (characterData.FirstName + " " + characterData.LastName).Trim();
					}
				}
				list.Add(new
				{
					rowKey = num2,
					uuid = item.Key,
					name = name,
					bet = item.Value.Amount,
					self = (item.Key == viewerUuid),
					takenMult = item.Value.TakenMult
				});
				num2++;
			}
			return JsonConvert.SerializeObject(new
			{
				gameId = gameId,
				p = count,
				b = num,
				rows = list
			});
		}
	}

	private static void CrashBroadcastStats()
	{
		foreach (KeyValuePair<int, ExtPlayer> item in CrashClients.ToList())
		{
			if (item.Value == null)
			{
				CrashClients.Remove(item.Key);
				continue;
			}
			string text = CrashBuildStatsJson(item.Key);
			ClientEvent.Event(item.Value, "CEF.Minigame.Crash.Stats", text);
		}
	}

	private static void CrashBroadcastCountdownCancelled()
	{
		CrashBroadcast2("CEF.Minigame.Crash.StartTimer", ServerTime.FormatRoundTripMsk(ServerTime.NowMsk), 0);
		CrashBroadcast1("CEF.Minigame.Crash.BetState", 0);
		CrashBroadcastStats();
	}

	[CustomEvent("server.minigames.crash.register")]
	public static void CrashRegisterEvent(ExtPlayer player)
	{
		if (!(player == null) && !CrashRegisterThrottleHit(player.GetUUID()))
		{
			CrashRegister(player);
			string text = JsonConvert.SerializeObject(CrashGameHistory);
			ClientEvent.Event(player, "CEF.Minigame.Crash.History", text);
			if (CrashTimeToStart != default(DateTime))
			{
				int num = (int)Math.Max(0.0, Math.Ceiling((CrashTimeToStart - ServerTime.NowMsk).TotalMilliseconds));
				ClientEvent.Event(player, "CEF.Minigame.Crash.StartTimer", ServerTime.FormatRoundTripMsk(CrashTimeToStart), num);
			}
			if (CrashRoundFlying)
			{
				ClientEvent.Event(player, "CEF.Minigame.Crash.FlyStart", string.Empty);
				ClientEvent.Event(player, "CEF.Minigame.Crash.Tick", CrashCurrentMult.ToString("F4", CultureInfo.InvariantCulture), CrashCurrentElapsedMsUnsafe(), CrashTickSeq);
			}
			int num2 = 0;
			if (CrashBets.TryGetValue(player.GetUUID(), out CrashBetEntry value) && !value.TakenMult.HasValue)
			{
				num2 = 1;
			}
			ClientEvent.Event(player, "CEF.Minigame.Crash.BetState", num2);
			ClientEvent.Event(player, "CEF.Minigame.Crash.Stats", CrashBuildStatsJson(player.GetUUID()));
		}
	}

	[CustomEvent("server.minigames.crash.bet")]
	public static void CrashBet(ExtPlayer player, int amount)
	{
		if (!InboundArgs.server_minigames_crash_betArgs.TryParse(new object[1] { amount }, out var dto, out var _))
		{
			UnlockCrashBet(player);
			return;
		}
		amount = dto.A0;
		if (player == null)
		{
			return;
		}
		if (player.GetCharacterData() == null)
		{
			UnlockCrashBet(player);
			return;
		}
		if (player.GetAccountData() == null)
		{
			UnlockCrashBet(player);
			return;
		}
		if (amount < 100)
		{
			UnlockCrashBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Сумма не может быть меньше 100 коинов", 3000);
			return;
		}
		if (amount > 10000)
		{
			UnlockCrashBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Сумма не должна превышать 10.000 коинов", 3000);
			return;
		}
		int uuid = player.GetUUID();
		lock (MinigamesSync)
		{
			if (CrashRoundFlying)
			{
				UnlockCrashBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Раунд уже идёт", 3000);
				return;
			}
			if (CrashBets.ContainsKey(uuid))
			{
				UnlockCrashBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Вы уже поставили в этом раунде", 3000);
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null || accountData.TraceCoins < amount)
			{
				UnlockCrashBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Недостаточно коинов!", 3000);
				return;
			}
			if (CrashBetTakeThrottleHit(uuid))
			{
				UnlockCrashBet(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.Center, "Слишком часто, подождите", 2000);
				return;
			}
		}
		int betAmount = amount;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool debited = await MinigamesDebitTraceCoinsAsync(player, betAmount, "Ставка в Crash").ConfigureAwait(continueOnCapturedContext: false);
			bool startCrashTimer = false;
			bool refund = false;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!Main.SafeEntityExists(player))
				{
					if (debited)
					{
						refund = true;
					}
				}
				else if (!debited)
				{
					UnlockCrashBet(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Ошибка списания ставки", 3000);
				}
				else
				{
					lock (MinigamesSync)
					{
						if (CrashRoundFlying || CrashBets.ContainsKey(uuid))
						{
							refund = true;
							UnlockCrashBet(player);
							Notify.Send(player, NotifyType.Error, NotifyPosition.Center, CrashRoundFlying ? "Раунд уже идёт" : "Вы уже поставили в этом раунде", 3000);
							return;
						}
						CrashBets[uuid] = new CrashBetEntry
						{
							Amount = betAmount,
							TakenMult = null
						};
						CrashRegister(player);
						Notify.Send(player, NotifyType.Success, NotifyPosition.Center, $"Вы поставили {betAmount} коинов", 3000);
						ClientEvent.Event(player, "CEF.Minigame.Crash.BetState", 1);
						if (CrashBets.Count == 1 && CrashTimeToStart == default(DateTime))
						{
							startCrashTimer = true;
						}
					}
					CrashBroadcastStats();
					if (startCrashTimer)
					{
						CrashStartTimer();
					}
				}
			}, "CrashBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 554).ConfigureAwait(continueOnCapturedContext: false);
			if (refund)
			{
				await MinigamesCreditTraceCoinsAsync(uuid, betAmount, "Возврат ставки Crash").ConfigureAwait(continueOnCapturedContext: false);
			}
		}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "CrashBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 548) != TaskQueueAdmitResult.Accepted)
		{
			UnlockCrashBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static void UnlockCrashBet(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvent.Event(player, "CEF.Minigame.Crash.BetState", 0);
		}
	}

	private static async Task CrashStartTimer()
	{
		DateTime target;
		lock (MinigamesSync)
		{
			if (CrashTimeToStart != default(DateTime) || CrashBets.Count == 0)
			{
				return;
			}
			CrashTimeToStart = ServerTime.NowMsk.AddSeconds(10.0);
			target = CrashTimeToStart;
		}
		int num = (int)Math.Max(0.0, Math.Ceiling((target - ServerTime.NowMsk).TotalMilliseconds));
		CrashBroadcast2("CEF.Minigame.Crash.StartTimer", ServerTime.FormatRoundTripMsk(target), num);
		while (true)
		{
			bool flag = false;
			lock (MinigamesSync)
			{
				if (CrashTimeToStart != target)
				{
					return;
				}
				if (CrashBets.Count == 0)
				{
					CrashTimeToStart = default;
					flag = true;
				}
			}
			if (flag)
			{
				CrashBroadcastCountdownCancelled();
				return;
			}
			double totalMilliseconds = (target - ServerTime.NowMsk).TotalMilliseconds;
			if (totalMilliseconds <= 0.0)
			{
				break;
			}
			int num2 = (int)Math.Min(Math.Ceiling(totalMilliseconds), 500.0);
			if (num2 < 1)
			{
				num2 = 1;
			}
			await Task.Delay(num2);
		}
		bool flag2 = false;
		lock (MinigamesSync)
		{
			if (CrashTimeToStart != target)
			{
				return;
			}
			if (CrashBets.Count == 0)
			{
				CrashTimeToStart = default;
				flag2 = true;
			}
		}
		if (flag2)
		{
			CrashBroadcastCountdownCancelled();
		}
		else
		{
			await CrashRunRoundAsync();
		}
	}

	private static bool CrashShouldRig(long totalBank, int maxStake)
	{
		double num = 0.24;
		if (totalBank > 2000000)
		{
			num = 0.55;
		}
		else if (totalBank > 200000)
		{
			num = 0.44;
		}
		if ((long)maxStake >= 6000L)
		{
			num = Math.Min(0.92, num + 0.22);
		}
		return CryptoUniform01() < num;
	}

	private static async Task CrashRunRoundAsync()
	{
		bool startRig;
		DateTime startedAtMsk;
		lock (MinigamesSync)
		{
			if (CrashRoundFlying)
			{
				return;
			}
			CrashRoundFlying = true;
			long num = 0L;
			int num2 = 0;
			int num3 = 0;
			foreach (CrashBetEntry value in CrashBets.Values)
			{
				num += value.Amount;
				num2++;
				if (value.Amount > num3)
				{
					num3 = value.Amount;
				}
			}
			CrashRoundRigActive = CrashShouldRig(num, num3);
			CrashPointValue = CrashCryptoPickPoint();
			CrashCurrentMult = 1.0;
			CrashRoundStartedAt = ServerTime.NowMsk;
			CrashRoundDurationSec = CrashEvalRoundDurationSec(CrashPointValue);
			CrashTickSeq = 0;
			startRig = CrashRoundRigActive;
			startedAtMsk = CrashRoundStartedAt;
		}
		CrashBroadcast1("CEF.Minigame.Crash.FlyStart", string.Empty);
		CrashBroadcastStats();
		CrashBroadcastTick(1.0, 0, 0);
		bool flag;
		do
		{
			await Task.Delay(CrashNextTickDelayMs());
			double crashCurrentMult;
			int elapsedMs;
			int crashTickSeq;
			lock (MinigamesSync)
			{
				double num4 = Math.Max(0.0, (ServerTime.NowMsk - CrashRoundStartedAt).TotalSeconds);
				double num5 = CrashEvalMultiplier(num4);
				if (num5 < CrashCurrentMult)
				{
					num5 = CrashCurrentMult;
				}
				CrashCurrentMult = Math.Min(CrashPointValue, num5);
				if (CrashRoundRigActive && CrashCurrentMult > 1.02 && CrashCurrentMult < CrashPointValue && CrashBets.Values.Any((CrashBetEntry v) => !v.TakenMult.HasValue))
				{
					CrashPointValue = CrashCurrentMult;
					CrashRoundDurationSec = num4;
				}
				flag = num4 >= CrashRoundDurationSec - 1E-06 || CrashCurrentMult >= CrashPointValue - 1E-09;
				if (flag)
				{
					CrashCurrentMult = CrashPointValue;
					num4 = CrashRoundDurationSec;
				}
				crashCurrentMult = CrashCurrentMult;
				elapsedMs = (int)Math.Max(0.0, Math.Round(num4 * 1000.0));
				CrashTickSeq++;
				crashTickSeq = CrashTickSeq;
			}
			CrashBroadcastTick(crashCurrentMult, elapsedMs, crashTickSeq);
		}
		while (!flag);
		List<(int, int, double?)> list = new List<(int, int, double?)>();
		int crashLastGameUuid;
		double crashPointValue;
		string a;
		string a2;
		int num6;
		lock (MinigamesSync)
		{
			CrashLastGameUuid++;
			crashLastGameUuid = CrashLastGameUuid;
			crashPointValue = CrashPointValue;
			CrashGameHistory[CrashLastGameUuid] = CrashPointValue;
			while (CrashGameHistory.Count > 50)
			{
				int key = CrashGameHistory.Keys.Min();
				CrashGameHistory.Remove(key);
			}
			a = CrashPointValue.ToString("F2", CultureInfo.InvariantCulture);
			a2 = JsonConvert.SerializeObject(CrashGameHistory);
			num6 = 0;
			foreach (KeyValuePair<int, CrashBetEntry> crashBet in CrashBets)
			{
				list.Add((crashBet.Key, crashBet.Value.Amount, crashBet.Value.TakenMult));
				if (!crashBet.Value.TakenMult.HasValue)
				{
					num6 += crashBet.Value.Amount;
				}
			}
			CrashBets.Clear();
			CrashRoundFlying = false;
			CrashRoundRigActive = false;
			CrashTimeToStart = default;
			CrashCurrentMult = 1.0;
			CrashRoundStartedAt = default;
			CrashRoundDurationSec = 0.0;
			CrashTickSeq = 0;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		List<MinigamesLogger.CrashBetLog> list2 = new List<MinigamesLogger.CrashBetLog>(list.Count);
		int num7 = 0;
		int num8 = 0;
		foreach (var item4 in list)
		{
			int item = item4.Item1;
			int item2 = item4.Item2;
			double? item3 = item4.Item3;
			num7 += item2;
			if (item3.HasValue)
			{
				int num9 = (int)Math.Max(1.0, Math.Floor((double)item2 * item3.Value * 0.98));
				num8 += num9;
				list2.Add(new MinigamesLogger.CrashBetLog
				{
					U = item,
					A = item2,
					M = item3.Value,
					P = num9,
					R = "win"
				});
			}
			else
			{
				list2.Add(new MinigamesLogger.CrashBetLog
				{
					U = item,
					A = item2,
					M = null,
					P = 0,
					R = "lose"
				});
			}
		}
		int sum = num7 - num8;
		MinigamesLogger.EnqueueCrashRound(crashLastGameUuid, crashPointValue, num6, sum, startRig, (startedAtMsk == default(DateTime)) ? ((DateTime?)null) : new DateTime?(startedAtMsk), nowMsk, list2);
		CrashBroadcast2("CEF.Minigame.Crash.End", a, a2);
		CrashBroadcastStats();
	}

	[CustomEvent("server.minigames.crash.take")]
	public static void CrashTake(ExtPlayer player)
	{
		if (player == null || player.GetAccountData() == null)
		{
			return;
		}
		int uuid = player.GetUUID();
		double num = 0.0;
		int num2 = 0;
		bool flag = false;
		lock (MinigamesSync)
		{
			if (!CrashRoundFlying || !CrashBets.TryGetValue(uuid, out CrashBetEntry value) || value.TakenMult.HasValue)
			{
				return;
			}
			int amount = value.Amount;
			if (CrashBetTakeThrottleHit(uuid))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.Center, "Слишком часто, подождите", 2000);
				return;
			}
			int num3 = (int)Math.Floor((double)amount * CrashCurrentMult * 0.98);
			if (num3 < 1)
			{
				num3 = 1;
			}
			value.TakenMult = CrashCurrentMult;
			num = CrashCurrentMult;
			num2 = num3;
			flag = true;
		}
		if (!flag)
		{
			return;
		}
		int payoutAmount = num2;
		double takeMult = num;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = (await UpdateData.TraceCoinsTryApplyAsync(player, payoutAmount, "Выигрыш в Crash").ConfigureAwait(continueOnCapturedContext: false)).Item1;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!ok)
				{
					lock (MinigamesSync)
					{
						if (CrashBets.TryGetValue(uuid, out CrashBetEntry value3))
						{
							value3.TakenMult = null;
						}
					}
					if (Main.SafeEntityExists(player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Ошибка выплаты, попробуйте снова", 3000);
					}
				}
				else if (Main.SafeEntityExists(player))
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.Center, $"Вы забрали {payoutAmount} коинов (x{takeMult:F2})", 3000);
					ClientEvent.Event(player, "CEF.Minigame.Crash.BetState", 0);
					string name = "—";
					CharacterData characterData = player.GetCharacterData();
					if (characterData != null)
					{
						string text = (characterData.FirstName + " " + characterData.LastName).Trim();
						if (!string.IsNullOrWhiteSpace(text))
						{
							name = text;
						}
					}
					string a = JsonConvert.SerializeObject(new
					{
						mult = takeMult,
						payout = payoutAmount,
						name = name,
						elapsedMs = CrashCurrentElapsedMsUnsafe()
					});
					CrashBroadcast1("CEF.Minigame.Crash.Cashout", a);
					CrashBroadcastStats();
				}
			}, "CrashTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 882).ConfigureAwait(continueOnCapturedContext: false);
		}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "CrashTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 878) == TaskQueueAdmitResult.Accepted)
		{
			return;
		}
		lock (MinigamesSync)
		{
			if (CrashBets.TryGetValue(uuid, out CrashBetEntry value2))
			{
				value2.TakenMult = null;
			}
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Сервис перегружен, попробуйте ещё раз", 3000);
	}

	private static int RouletteWheelLandDeg(int mult)
	{
		return mult switch
		{
			2 => 63, 
			3 => 315, 
			5 => 243, 
			10 => 189, 
			_ => 0, 
		};
	}

	private static void RoulettePayoutFailEnqueue(int uuid, int win, int mult)
	{
		long num;
		int count;
		lock (RoulettePayoutBacklogLock)
		{
			num = Interlocked.Increment(ref RoulettePayoutBacklogId);
			if (RoulettePayoutBacklogList.Count >= 200)
			{
				RoulettePayoutBacklogList.RemoveAt(0);
			}
			RoulettePayoutBacklogList.Add(new RouletteBacklogEntry
			{
				Id = num,
				Uuid = uuid,
				Win = win,
				Mult = mult
			});
			count = RoulettePayoutBacklogList.Count;
		}
		MinigamesLogger.EnqueueError("roulette", "Backlog", uuid, $"id={num} win={win} mult={mult} backlogLen={count}");
		RoulettePayoutBacklogEnsureWorker();
	}

	private static void RoulettePayoutBacklogEnsureWorker()
	{
		if (Interlocked.CompareExchange(ref RoulettePayoutBacklogWorker, 1, 0) == 0)
		{
			RoulettePayoutBacklogWorkerAsync();
		}
	}

	private static async Task RoulettePayoutBacklogWorkerAsync()
	{
		while (true)
		{
			try
			{
				await Task.Delay(TimeSpan.FromMinutes(3.0));
				RouletteBacklogEntry[] array;
				lock (RoulettePayoutBacklogLock)
				{
					array = RoulettePayoutBacklogList.ToArray();
				}
				RouletteBacklogEntry[] array2 = array;
				foreach (RouletteBacklogEntry e in array2)
				{
					try
					{
						if (!(await Money.TryAddTraceCoinsByCharacterUuidAsync(e.Uuid, e.Win, "Выигрыш в Roulette (отложенная выплата)")))
						{
							continue;
						}
						MinigamesSyncTraceCoinsOnline(e.Uuid);
						lock (RoulettePayoutBacklogLock)
						{
							for (int num = RoulettePayoutBacklogList.Count - 1; num >= 0; num--)
							{
								if (RoulettePayoutBacklogList[num].Id == e.Id)
								{
									RoulettePayoutBacklogList.RemoveAt(num);
								}
							}
						}
						MinigamesLogger.EnqueueError("roulette", "BacklogPaid", e.Uuid, $"id={e.Id} win={e.Win} mult={e.Mult}");
					}
					catch (Exception arg)
					{
						MinigamesLogger.EnqueueError("roulette", "BacklogWorkerEntry", e.Uuid, $"id={e.Id}: {arg}");
					}
				}
			}
			catch (Exception ex)
			{
				MinigamesLogger.EnqueueError("roulette", "BacklogWorker", null, ex.ToString());
				await Task.Delay(TimeSpan.FromSeconds(30.0));
			}
		}
	}

	private static void RouletteFaultAbortRoundClientSync()
	{
		List<(int uuid, int stake)> refunds;
		lock (MinigamesSync)
		{
			refunds = (from kv in RouletteBets
				where !RouletteRoundWinCredited.Contains(kv.Key)
				select (Key: kv.Key, kv.Value.Item1)).ToList();
			RouletteBets.Clear();
			RouletteRoundWinCredited.Clear();
			RouletteWinningX = -1;
			RouletteSpinSinceMsk = default;
			RouletteTimeToStart = default;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			foreach (var (uuid, stake) in refunds)
			{
				if (stake >= 1)
				{
					try
					{
						await MinigamesCreditTraceCoinsAsync(uuid, stake, "Возврат ставки Roulette (сбой раунда)", (int u, int a) =>
						{
							RoulettePayoutFailEnqueue(u, a, 0);
						});
					}
					catch (Exception arg)
					{
						MinigamesLogger.EnqueueError("roulette", "FaultAbortRefund", uuid, $"stake={stake}: {arg}");
					}
				}
			}
		}, -1, default, 300000, TaskQueueWorkPolicy.ExecuteAll, "RouletteFaultAbortRoundClientSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 1066) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("RouletteFaultAbortRefund SetDefaultTask admit rejected");
		}
		RouletteBroadcastCountdownCancelled();
	}

	private static bool RouletteBetThrottleHit(int uuid)
	{
		long tickCount = Environment.TickCount64;
		lock (MinigamesSync)
		{
			long value;
			return RouletteBetThrottleMs.TryGetValue(uuid, out value) && tickCount - value < 320;
		}
	}

	private static void RouletteBetThrottleTouch(int uuid)
	{
		lock (MinigamesSync)
		{
			RouletteBetThrottleMs[uuid] = Environment.TickCount64;
		}
	}

	private static void RouletteRegister(ExtPlayer player)
	{
		if (!(player == null))
		{
			RouletteClients[player.GetUUID()] = player;
		}
	}

	private static void RouletteBroadcast1(string eventName, object a1)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in RouletteClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, eventName, a1);
			}
			else
			{
				RouletteClients.Remove(item.Key);
			}
		}
	}

	private static void RouletteBroadcast2(string eventName, object a1, object a2)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in RouletteClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, eventName, a1, a2);
			}
			else
			{
				RouletteClients.Remove(item.Key);
			}
		}
	}

	private static void RouletteBroadcast3(string eventName, object a1, object a2, object a3)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in RouletteClients.ToList())
		{
			if (item.Value != null)
			{
				ClientEvent.Event(item.Value, eventName, a1, a2, a3);
			}
			else
			{
				RouletteClients.Remove(item.Key);
			}
		}
	}

	private static string RouletteBuildStatsJson(int viewerUuid)
	{
		List<(int, int, int)> list;
		int num;
		lock (MinigamesSync)
		{
			list = RouletteBets.Select((KeyValuePair<int, Tuple<int, int>> kv) => (Key: kv.Key, kv.Value.Item1, kv.Value.Item2)).ToList();
			num = RouletteLastUuid + 1;
		}
		Dictionary<int, (int, int)> dictionary = RouletteMultipliers.ToDictionary((int m) => m, (int _) => (players: 0, bank: 0));
		Dictionary<int, List<object>> dictionary2 = RouletteMultipliers.ToDictionary((int m) => m, (int _) => new List<object>());
		string server = Main.ServerSettings?.ServerName?.Trim() ?? string.Empty;
		foreach (var (num2, num3, key) in list)
		{
			if (!dictionary.ContainsKey(key))
			{
				continue;
			}
			(int, int) tuple2 = dictionary[key];
			dictionary[key] = (tuple2.Item1 + 1, tuple2.Item2 + num3);
			string name = "—";
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(num2);
			if (playerByUUID != null)
			{
				CharacterData characterData = playerByUUID.GetCharacterData();
				if (characterData != null)
				{
					name = (characterData.FirstName + " " + characterData.LastName).Trim();
				}
			}
			bool self = viewerUuid != 0 && num2 == viewerUuid;
			string text = num2.ToString(CultureInfo.InvariantCulture);
			string rowKey = key.ToString(CultureInfo.InvariantCulture) + ":" + text;
			dictionary2[key].Add(new
			{
				uuid = text,
				rowKey = rowKey,
				name = name,
				bet = num3,
				server = server,
				self = self
			});
		}
		Dictionary<string, object> dictionary3 = new Dictionary<string, object> { ["gameId"] = num };
		int[] rouletteMultipliers = RouletteMultipliers;
		for (int num4 = 0; num4 < rouletteMultipliers.Length; num4++)
		{
			int key2 = rouletteMultipliers[num4];
			string key3 = key2.ToString(CultureInfo.InvariantCulture);
			dictionary3[key3] = new
			{
				p = dictionary[key2].Item1,
				b = dictionary[key2].Item2,
				rows = dictionary2[key2]
			};
		}
		return JsonConvert.SerializeObject(dictionary3);
	}

	private static void RouletteBroadcastStats()
	{
		foreach (KeyValuePair<int, ExtPlayer> item in RouletteClients.ToList())
		{
			if (item.Value == null)
			{
				RouletteClients.Remove(item.Key);
				continue;
			}
			string text = RouletteBuildStatsJson(item.Key);
			ClientEvent.Event(item.Value, "CEF.Minigame.Roulette.Stats", text);
		}
	}

	[CustomEvent("server.minigames.roulette.register")]
	public static void RouletteRegisterEvent(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		RouletteRegister(player);
		int uUID = player.GetUUID();
		lock (MinigamesSync)
		{
			long tickCount = Environment.TickCount64;
			if (RouletteRegisterThrottleMs.TryGetValue(uUID, out var value) && tickCount - value < 200)
			{
				return;
			}
		}
		string text = JsonConvert.SerializeObject(RouletteGameHistory);
		ClientEvent.Event(player, "CEF.Minigame.Roulette.History", text);
		ClientEvent.Event(player, "CEF.Minigame.Roulette.Stats", RouletteBuildStatsJson(uUID));
		if (RouletteTimeToStart != default(DateTime))
		{
			int num = (int)Math.Max(0.0, Math.Ceiling((RouletteTimeToStart - ServerTime.NowMsk).TotalMilliseconds));
			ClientEvent.Event(player, "CEF.Minigame.Roulette.StartTimer", ServerTime.FormatRoundTripMsk(RouletteTimeToStart), num);
		}
		int num2 = 0;
		lock (MinigamesSync)
		{
			if (RouletteBets.ContainsKey(player.GetUUID()))
			{
				num2 = 1;
			}
		}
		ClientEvent.Event(player, "CEF.Minigame.Roulette.BetState", num2);
		lock (MinigamesSync)
		{
			RouletteRegisterThrottleMs[uUID] = Environment.TickCount64;
		}
	}

	[CustomEvent("server.minigames.roulette.bet")]
	public static void RouletteBet(ExtPlayer player, int bet, int betObject)
	{
		if (!InboundArgs.server_minigames_roulette_betArgs.TryParse(new object[2] { bet, betObject }, out var dto, out var _))
		{
			UnlockRouletteBet(player);
			return;
		}
		bet = dto.A0;
		betObject = dto.A1;
		if (player == null)
		{
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			UnlockRouletteBet(player);
			return;
		}
		if (player.GetCharacterData() == null)
		{
			UnlockRouletteBet(player);
			return;
		}
		if (!RouletteMultipliers.Contains(betObject))
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Некорректная позиция для ставки", 3000);
			return;
		}
		if (bet < 100)
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Ставка не может быть меньше 100 коинов", 3000);
			return;
		}
		if (bet > 10000)
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Ставка не может превышать 10.000 коинов", 3000);
			return;
		}
		if (accountData.TraceCoins < bet)
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Недостаточно коинов", 3000);
			return;
		}
		if (RouletteBetThrottleHit(player.GetUUID()))
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Слишком частые запросы", 2000);
			return;
		}
		int uuid = player.GetUUID();
		lock (MinigamesSync)
		{
			if (RouletteWinningX != -1)
			{
				UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Игра уже началась", 3000);
				return;
			}
			if (RouletteBets.ContainsKey(uuid))
			{
				UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Вы уже ставили в этом раунде", 3000);
				return;
			}
			AccountData accountData2 = player.GetAccountData();
			if (accountData2 == null || accountData2.TraceCoins < bet)
			{
				UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Недостаточно коинов", 3000);
				return;
			}
		}
		int betAmount = bet;
		int betSlot = betObject;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool debited = await MinigamesDebitTraceCoinsAsync(player, betAmount, "Ставка в Roulette").ConfigureAwait(continueOnCapturedContext: false);
			bool start = false;
			bool refund = false;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!Main.SafeEntityExists(player))
				{
					if (debited)
					{
						refund = true;
					}
				}
				else if (!debited)
				{
					UnlockRouletteBet(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Ошибка списания ставки", 3000);
				}
				else
				{
					lock (MinigamesSync)
					{
						if (RouletteWinningX != -1 || RouletteBets.ContainsKey(uuid))
						{
							refund = true;
							UnlockRouletteBet(player);
							Notify.Send(player, NotifyType.Error, NotifyPosition.Center, (RouletteWinningX != -1) ? "Игра уже началась" : "Вы уже ставили в этом раунде", 3000);
							return;
						}
						RouletteBets[uuid] = Tuple.Create(betAmount, betSlot);
						if (RouletteBets.Count >= 1 && RouletteTimeToStart == default(DateTime))
						{
							start = true;
						}
					}
					RouletteBetThrottleTouch(uuid);
					RouletteRegister(player);
					Notify.Send(player, NotifyType.Success, NotifyPosition.Center, $"Вы поставили {betAmount} коинов на x{betSlot}", 3000);
					ClientEvent.Event(player, "CEF.Minigame.Roulette.BetState", 1);
					if (start)
					{
						RouletteStartTimer();
					}
					RouletteBroadcastStats();
				}
			}, "RouletteBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 1335).ConfigureAwait(continueOnCapturedContext: false);
			if (refund)
			{
				await MinigamesCreditTraceCoinsAsync(uuid, betAmount, "Возврат ставки Roulette").ConfigureAwait(continueOnCapturedContext: false);
			}
		}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "RouletteBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Repository.cs", 1329) != TaskQueueAdmitResult.Accepted)
		{
			UnlockRouletteBet(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static void UnlockRouletteBet(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvent.Event(player, "CEF.Minigame.Roulette.BetState", 0);
		}
	}

	private static async Task RouletteStartTimer()
	{
		DateTime target;
		lock (MinigamesSync)
		{
			if (RouletteTimeToStart != default(DateTime) || RouletteBets.Count == 0)
			{
				return;
			}
			RouletteTimeToStart = ServerTime.NowMsk.AddSeconds(10.0);
			target = RouletteTimeToStart;
		}
		int num = (int)Math.Max(0.0, Math.Ceiling((target - ServerTime.NowMsk).TotalMilliseconds));
		RouletteBroadcast2("CEF.Minigame.Roulette.StartTimer", ServerTime.FormatRoundTripMsk(target), num);
		while (true)
		{
			bool flag = false;
			lock (MinigamesSync)
			{
				if (RouletteTimeToStart != target)
				{
					return;
				}
				if (RouletteBets.Count == 0)
				{
					RouletteTimeToStart = default;
					flag = true;
				}
			}
			if (flag)
			{
				RouletteBroadcastCountdownCancelled();
				return;
			}
			double totalMilliseconds = (target - ServerTime.NowMsk).TotalMilliseconds;
			if (totalMilliseconds <= 0.0)
			{
				break;
			}
			int num2 = (int)Math.Min(Math.Ceiling(totalMilliseconds), 500.0);
			if (num2 < 1)
			{
				num2 = 1;
			}
			await Task.Delay(num2);
		}
		bool flag2 = false;
		lock (MinigamesSync)
		{
			if (RouletteTimeToStart != target)
			{
				return;
			}
			if (RouletteBets.Count == 0)
			{
				RouletteTimeToStart = default;
				flag2 = true;
			}
		}
		if (flag2)
		{
			RouletteBroadcastCountdownCancelled();
			return;
		}
		try
		{
			await RouletteRunRoundAsync();
		}
		catch (Exception ex)
		{
			MinigamesLogger.EnqueueError("roulette", "RouletteRunRoundAsync", null, ex.ToString());
		}
	}

	private static async Task RouletteRunRoundAsync()
	{
		bool completed = false;
		try
		{
			int x;
			DateTime startedAtMsk;
			lock (MinigamesSync)
			{
				RouletteRoundWinCredited.Clear();
				x = (RouletteWinningX = RoulettePickWinningMultiplier());
				RouletteSpinSinceMsk = ServerTime.NowMsk;
				startedAtMsk = RouletteSpinSinceMsk;
			}
			string a = x.ToString(CultureInfo.InvariantCulture);
			int num = RouletteWheelLandDeg(x);
			RouletteBroadcast3("CEF.Minigame.Roulette.SpinStart", a, 10000, num);
			await Task.Delay(10000);
			int winningX = x;
			List<(int uuid, int amount, int betMult, int payout, string result)> betLogs = new List<(int, int, int, int, string)>();
			foreach (KeyValuePair<int, Tuple<int, int>> item in RouletteBets.ToList())
			{
				int uuid = item.Key;
				int stake = item.Value.Item1;
				int betMult = item.Value.Item2;
				ExtPlayer p = Main.GetPlayerByUUID(uuid);
				if (betMult == winningX)
				{
					long num2 = (long)Math.Floor((double)(stake * winningX) * 1.0);
					if (num2 < 1 || num2 > int.MaxValue)
					{
						MinigamesLogger.EnqueueError("roulette", "PayoutOverflow", uuid, $"stake={stake} x={winningX}");
						await MinigamesCreditTraceCoinsAsync(uuid, stake, "Возврат ставки Roulette (overflow payout)", (int uuid2, int win2) =>
						{
							RoulettePayoutFailEnqueue(uuid2, win2, winningX);
						});
						betLogs.Add((uuid, stake, betMult, 0, "win_unpaid"));
						if (p != null)
						{
							RouletteSendPlayerResult(p, won: false, 0, winningX);
							Notify.Send(p, NotifyType.Error, NotifyPosition.Center, "Ошибка выплаты выигрыша", 3000);
						}
						continue;
					}
					int win = (int)num2;
					if ((await MinigamesCreditTraceCoinsAsync(uuid, win, "Выигрыш в Roulette", (int uuid2, int win2) =>
					{
						RoulettePayoutFailEnqueue(uuid2, win2, winningX);
					})).Item1)
					{
						lock (MinigamesSync)
						{
							RouletteRoundWinCredited.Add(uuid);
						}
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
						if (playerByUUID != null)
						{
							Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.Center, $"Вы выиграли {win} коинов (x{winningX})", 3000);
							RouletteSendPlayerResult(playerByUUID, won: true, win, winningX);
						}
						betLogs.Add((uuid, stake, betMult, win, "win"));
					}
					else
					{
						if (p != null)
						{
							RouletteSendPlayerResult(p, won: false, 0, winningX);
							Notify.Send(p, NotifyType.Error, NotifyPosition.Center, "Выигрыш поставлен в очередь на выплату", 3000);
						}
						betLogs.Add((uuid, stake, betMult, 0, "win_unpaid"));
					}
				}
				else
				{
					if (p != null)
					{
						Notify.Send(p, NotifyType.Error, NotifyPosition.Center, "Вы проиграли в рулетке", 3000);
						RouletteSendPlayerResult(p, won: false, 0, winningX);
					}
					betLogs.Add((uuid, stake, betMult, 0, "lose"));
				}
			}
			int num3 = 0;
			int rouletteLastUuid;
			lock (MinigamesSync)
			{
				RouletteBets.Clear();
				RouletteRoundWinCredited.Clear();
				RouletteLastUuid++;
				rouletteLastUuid = RouletteLastUuid;
				RouletteGameHistory[RouletteLastUuid] = winningX;
				while (RouletteGameHistory.Count > 15)
				{
					int key = RouletteGameHistory.Keys.Min();
					RouletteGameHistory.Remove(key);
				}
				string a2 = JsonConvert.SerializeObject(RouletteGameHistory);
				RouletteBroadcast2("CEF.Minigame.Roulette.End", winningX.ToString(CultureInfo.InvariantCulture), a2);
				RouletteWinningX = -1;
				RouletteSpinSinceMsk = default;
				RouletteTimeToStart = default;
			}
			foreach (var item2 in betLogs)
			{
				num3 += item2.amount;
			}
			int num4 = 0;
			foreach (var item3 in betLogs)
			{
				num4 += item3.payout;
			}
			int sum = num3 - num4;
			DateTime nowMsk = ServerTime.NowMsk;
			List<MinigamesLogger.RouletteBetLog> list = new List<MinigamesLogger.RouletteBetLog>(betLogs.Count);
			foreach (var (u, a3, m, p2, text) in betLogs)
			{
				list.Add(new MinigamesLogger.RouletteBetLog
				{
					U = u,
					A = a3,
					M = m,
					P = p2,
					R = text,
					Pd = (text == "win")
				});
			}
			MinigamesLogger.EnqueueRouletteRound(rouletteLastUuid, winningX, num3, sum, rig: false, (startedAtMsk == default(DateTime)) ? ((DateTime?)null) : new DateTime?(startedAtMsk), nowMsk, list);
			RouletteBroadcast1("CEF.Minigame.Roulette.BetState", 0);
			RouletteBroadcastStats();
			completed = true;
		}
		finally
		{
			if (!completed)
			{
				RouletteFaultAbortRoundClientSync();
			}
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int uUID = player.GetUUID();
		bool flag = false;
		bool flag2 = false;
		int num = 0;
		int num2 = 0;
		lock (MinigamesSync)
		{
			CrashClients.Remove(uUID);
			RouletteClients.Remove(uUID);
			if (CrashBets.TryGetValue(uUID, out CrashBetEntry value) && !CrashRoundFlying && !value.TakenMult.HasValue)
			{
				CrashBets.Remove(uUID);
				num = value.Amount;
				if (CrashBets.Count == 0 && CrashTimeToStart != default(DateTime))
				{
					CrashTimeToStart = default;
					flag2 = true;
				}
			}
			if (RouletteBets.TryGetValue(uUID, out Tuple<int, int> value2) && RouletteWinningX == -1)
			{
				num2 = value2.Item1;
				RouletteBets.Remove(uUID);
				if (RouletteBets.Count == 0 && RouletteTimeToStart != default(DateTime))
				{
					RouletteTimeToStart = default;
					flag = true;
				}
			}
		}
		if (num > 0)
		{
			MinigamesCreditTraceCoinsAsync(uUID, num, "Возврат ставки Crash");
		}
		if (num2 > 0)
		{
			MinigamesCreditTraceCoinsAsync(uUID, num2, "Возврат ставки Roulette");
		}
		if (flag2)
		{
			CrashBroadcastCountdownCancelled();
		}
		if (flag)
		{
			RouletteBroadcastCountdownCancelled();
		}
	}
}
