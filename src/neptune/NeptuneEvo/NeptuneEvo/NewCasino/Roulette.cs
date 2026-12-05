using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

internal class Roulette : Script
{
	private static long _roundSeq;

	private static int MaxBetsLimit = 5;

	private static long MinBet = 500000L;

	private static long MaxBet = 500000000000L;

	private static long MaxWin = 18000000000000L;

	private static int Timeout = 15;

	private static int GameSpinDuration = 45;

	private static readonly nLog Log = new nLog("NewCasino.Roulette");

	public static bool RouletteWorking = true;

	private static readonly RandomNumberGenerator _secureRandom = RandomNumberGenerator.Create();

	public static List<Table> RouletteTables = new List<Table>
	{
		new Table(0),
		new Table(1),
		new Table(2),
		new Table(3),
		new Table(4),
		new Table(5)
	};

	public static Dictionary<int, string> RouletteMap = new Dictionary<int, string>
	{
		[1] = "00",
		[2] = "27",
		[3] = "10",
		[4] = "25",
		[5] = "29",
		[6] = "12",
		[7] = "8",
		[8] = "19",
		[9] = "31",
		[10] = "18",
		[11] = "6",
		[12] = "21",
		[13] = "33",
		[14] = "16",
		[15] = "4",
		[16] = "23",
		[17] = "35",
		[18] = "14",
		[19] = "2",
		[20] = "0",
		[21] = "28",
		[22] = "9",
		[23] = "26",
		[24] = "30",
		[25] = "11",
		[26] = "7",
		[27] = "20",
		[28] = "32",
		[29] = "17",
		[30] = "5",
		[31] = "22",
		[32] = "34",
		[33] = "15",
		[34] = "3",
		[35] = "24",
		[36] = "36",
		[37] = "13",
		[38] = "1"
	};

	public static Dictionary<int, float> coefficientData = new Dictionary<int, float>
	{
		{ 1, 36f },
		{ 2, 18f },
		{ 3, 12f },
		{ 4, 8f },
		{ 5, 7f },
		{ 6, 6f },
		{ 12, 3f },
		{ 18, 2f }
	};

	public static List<List<string>> TableChipsOffsets = new List<List<string>>
	{
		new List<string> { "0" },
		new List<string> { "00" },
		new List<string> { "1" },
		new List<string> { "2" },
		new List<string> { "3" },
		new List<string> { "4" },
		new List<string> { "5" },
		new List<string> { "6" },
		new List<string> { "7" },
		new List<string> { "8" },
		new List<string> { "9" },
		new List<string> { "10" },
		new List<string> { "11" },
		new List<string> { "12" },
		new List<string> { "13" },
		new List<string> { "14" },
		new List<string> { "15" },
		new List<string> { "16" },
		new List<string> { "17" },
		new List<string> { "18" },
		new List<string> { "19" },
		new List<string> { "20" },
		new List<string> { "21" },
		new List<string> { "22" },
		new List<string> { "23" },
		new List<string> { "24" },
		new List<string> { "25" },
		new List<string> { "26" },
		new List<string> { "27" },
		new List<string> { "28" },
		new List<string> { "29" },
		new List<string> { "30" },
		new List<string> { "31" },
		new List<string> { "32" },
		new List<string> { "33" },
		new List<string> { "34" },
		new List<string> { "35" },
		new List<string> { "36" },
		new List<string> { "0", "00" },
		new List<string> { "1", "2" },
		new List<string> { "2", "3" },
		new List<string> { "4", "5" },
		new List<string> { "5", "6" },
		new List<string> { "7", "8" },
		new List<string> { "8", "9" },
		new List<string> { "10", "11" },
		new List<string> { "11", "12" },
		new List<string> { "13", "14" },
		new List<string> { "14", "15" },
		new List<string> { "16", "17" },
		new List<string> { "17", "18" },
		new List<string> { "19", "20" },
		new List<string> { "20", "21" },
		new List<string> { "22", "23" },
		new List<string> { "23", "24" },
		new List<string> { "25", "26" },
		new List<string> { "26", "27" },
		new List<string> { "28", "29" },
		new List<string> { "29", "30" },
		new List<string> { "31", "32" },
		new List<string> { "32", "33" },
		new List<string> { "34", "35" },
		new List<string> { "35", "36" },
		new List<string> { "1", "4" },
		new List<string> { "2", "5" },
		new List<string> { "3", "6" },
		new List<string> { "4", "7" },
		new List<string> { "5", "8" },
		new List<string> { "6", "9" },
		new List<string> { "7", "10" },
		new List<string> { "8", "11" },
		new List<string> { "9", "12" },
		new List<string> { "10", "13" },
		new List<string> { "11", "14" },
		new List<string> { "12", "15" },
		new List<string> { "13", "16" },
		new List<string> { "14", "17" },
		new List<string> { "15", "18" },
		new List<string> { "16", "19" },
		new List<string> { "17", "20" },
		new List<string> { "18", "21" },
		new List<string> { "19", "22" },
		new List<string> { "20", "23" },
		new List<string> { "21", "24" },
		new List<string> { "22", "25" },
		new List<string> { "23", "26" },
		new List<string> { "24", "27" },
		new List<string> { "25", "28" },
		new List<string> { "26", "29" },
		new List<string> { "27", "30" },
		new List<string> { "28", "31" },
		new List<string> { "29", "32" },
		new List<string> { "30", "33" },
		new List<string> { "31", "34" },
		new List<string> { "32", "35" },
		new List<string> { "33", "36" },
		new List<string> { "1", "2", "3" },
		new List<string> { "4", "5", "6" },
		new List<string> { "7", "8", "9" },
		new List<string> { "10", "11", "12" },
		new List<string> { "13", "14", "15" },
		new List<string> { "16", "17", "18" },
		new List<string> { "19", "20", "21" },
		new List<string> { "22", "23", "24" },
		new List<string> { "25", "26", "27" },
		new List<string> { "28", "29", "30" },
		new List<string> { "31", "32", "33" },
		new List<string> { "34", "35", "36" },
		new List<string> { "1", "2", "4", "5" },
		new List<string> { "2", "3", "5", "6" },
		new List<string> { "4", "5", "7", "8" },
		new List<string> { "5", "6", "8", "9" },
		new List<string> { "7", "8", "10", "11" },
		new List<string> { "8", "9", "11", "12" },
		new List<string> { "10", "11", "13", "14" },
		new List<string> { "11", "12", "14", "15" },
		new List<string> { "13", "14", "16", "17" },
		new List<string> { "14", "15", "17", "18" },
		new List<string> { "16", "17", "19", "20" },
		new List<string> { "17", "18", "20", "21" },
		new List<string> { "19", "20", "22", "23" },
		new List<string> { "20", "21", "23", "24" },
		new List<string> { "22", "23", "25", "26" },
		new List<string> { "23", "24", "26", "27" },
		new List<string> { "25", "26", "28", "29" },
		new List<string> { "26", "27", "29", "30" },
		new List<string> { "28", "29", "31", "32" },
		new List<string> { "29", "30", "32", "33" },
		new List<string> { "31", "32", "34", "35" },
		new List<string> { "32", "33", "35", "36" },
		new List<string> { "0", "00", "1", "2", "3" },
		new List<string> { "1", "2", "3", "4", "5", "6" },
		new List<string> { "4", "5", "6", "7", "8", "9" },
		new List<string> { "7", "8", "9", "10", "11", "12" },
		new List<string> { "10", "11", "12", "13", "14", "15" },
		new List<string> { "13", "14", "15", "16", "17", "18" },
		new List<string> { "16", "17", "18", "19", "20", "21" },
		new List<string> { "19", "20", "21", "22", "23", "24" },
		new List<string> { "22", "23", "24", "25", "26", "27" },
		new List<string> { "25", "26", "27", "28", "29", "30" },
		new List<string> { "28", "29", "30", "31", "32", "33" },
		new List<string> { "31", "32", "33", "34", "35", "36" },
		new List<string>
		{
			"1", "2", "3", "4", "5", "6", "7", "8", "9", "10",
			"11", "12"
		},
		new List<string>
		{
			"13", "14", "15", "16", "17", "18", "19", "20", "21", "22",
			"23", "24"
		},
		new List<string>
		{
			"25", "26", "27", "28", "29", "30", "31", "32", "33", "34",
			"35", "36"
		},
		new List<string>
		{
			"1", "4", "7", "10", "13", "16", "19", "22", "25", "28",
			"31", "34"
		},
		new List<string>
		{
			"2", "5", "8", "11", "14", "17", "20", "23", "26", "29",
			"32", "35"
		},
		new List<string>
		{
			"3", "6", "9", "12", "15", "18", "21", "24", "27", "30",
			"33", "36"
		},
		new List<string>
		{
			"1", "2", "3", "4", "5", "6", "7", "8", "9", "10",
			"11", "12", "13", "14", "15", "16", "17", "18"
		},
		new List<string>
		{
			"2", "4", "6", "8", "10", "12", "14", "16", "18", "20",
			"22", "24", "26", "28", "30", "32", "34", "36"
		},
		new List<string>
		{
			"1", "3", "5", "7", "9", "12", "14", "16", "18", "19",
			"21", "23", "25", "27", "30", "32", "34", "36"
		},
		new List<string>
		{
			"2", "4", "6", "8", "10", "11", "13", "15", "17", "20",
			"22", "24", "26", "28", "29", "31", "33", "35"
		},
		new List<string>
		{
			"1", "3", "5", "7", "9", "11", "13", "15", "17", "19",
			"21", "23", "25", "27", "29", "31", "33", "35"
		},
		new List<string>
		{
			"19", "20", "21", "22", "23", "24", "25", "26", "27", "28",
			"29", "30", "31", "32", "33", "34", "35", "36"
		}
	};

	public static Dictionary<int, RoulettePlayerData> PlayerData = new Dictionary<int, RoulettePlayerData>();

	private static Dictionary<int, DateTime> LastBetTime = new Dictionary<int, DateTime>();

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(PlayerData, uuid, out var _);
			DictionaryExtensions.TryRemove(LastBetTime, uuid, out var _);
		}
	}

	private static bool TryGetRoulettePlayerData(ExtPlayer player, out RoulettePlayerData data)
	{
		data = null;
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return PlayerData.TryGetValue(playerUuid, out data);
		}
		return false;
	}

	private static bool HasRoulettePlayerData(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return PlayerData.ContainsKey(playerUuid);
		}
		return false;
	}

	private static DurableWorkOptions CasinoOwnerOpts(int uuid)
	{
		return new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxLoginAttempts = ((uuid > 0) ? 10 : 0)
		};
	}

	private static void ReleaseHoldFireAndForget(Guid holdId, ExtPlayer? player = null)
	{
		if (!(holdId == Guid.Empty))
		{
			int uuid = ((player != null) ? GetPlayerUuid(player) : 0);
			DurableWorkRegistry.Enqueue($"roulette:release:{holdId:N}", (CancellationToken ct) => BetEscrow.ReleaseAsync(holdId), CasinoOwnerOpts(uuid));
		}
	}

	private static void AbortRoundToBetting(int index, string reason)
	{
		if (RouletteTables.Count <= index)
		{
			return;
		}
		Table table = RouletteTables[index];
		Log.Write($"Roulette abort table={index} reason={reason}", nLog.Type.Warn);
		if (table.EndTimeout != null)
		{
			Timers.Stop(table.EndTimeout);
		}
		table.EndTimeout = null;
		table.Process = false;
		table.ProcessStarted = default;
		lock (table.Seats)
		{
			foreach (ExtPlayer seat in table.Seats)
			{
				if (!(seat == null) && HasRoulettePlayerData(seat) && TryGetRoulettePlayerData(seat, out RoulettePlayerData data))
				{
					bool flag = data.AllBets.Count > 0;
					ReleaseBets(seat, data.AllBets);
					DestroyAllPlayerBets(seat);
					data.AllBets = new List<BetData>();
					ClientEvents.client_roulette_TOGGLE_BET(seat, 0.0);
					if (flag)
					{
						string msg = ((reason == "stuck_no_win") ? "Раунд прерван. Ставка сгорела." : "Ставки отменены из‑за сбоя. Начните заново.");
						Notify.Send(seat, NotifyType.Warning, NotifyPosition.BottomCenter, msg, 5000);
					}
				}
			}
		}
		StartGame(index);
	}

	private static void ReleaseBets(ExtPlayer? player, List<BetData> bets)
	{
		if (bets == null)
		{
			return;
		}
		foreach (BetData bet in bets)
		{
			if (bet.HoldId != Guid.Empty)
			{
				ReleaseHoldFireAndForget(bet.HoldId, player);
				bet.HoldId = Guid.Empty;
			}
		}
	}

	private static void CreditRouletteCash(int uuid, string opKey, string opType, long amount, string reason)
	{
		if (uuid > 0 && amount > 0)
		{
			DurableWorkRegistry.Enqueue(opKey, (CancellationToken ct) => EconomyGrants.CreditCharacterAsync(opKey, "roulette", opType, uuid, amount, reason), CasinoOwnerOpts(uuid));
		}
	}

	private static int GetSecureRandomInt(int minValue, int maxValue)
	{
		if (minValue >= maxValue)
		{
			throw new ArgumentOutOfRangeException("maxValue", "maxValue must be greater than minValue.");
		}
		long num = (long)maxValue - (long)minValue;
		byte[] array = new byte[4];
		uint num2;
		long num3;
		long num4;
		do
		{
			_secureRandom.GetBytes(array);
			num2 = BitConverter.ToUInt32(array, 0);
			num3 = 4294967296L;
			num4 = num3 % num;
		}
		while (num2 >= num3 - num4);
		return (int)(minValue + num2 % num);
	}

	private static bool TryReleaseStuckTable(Table table)
	{
		if (table == null)
		{
			return false;
		}
		if (!table.Process && table.WaitTimeout != null)
		{
			nTimer nTimer2 = Timers.Get(table.WaitTimeout);
			bool num = nTimer2 != null && !nTimer2.isFinished;
			bool flag = table.WaitStarted != default(DateTime) && (DateTime.Now - table.WaitStarted).TotalSeconds > (double)(Timeout + 5);
			if (!num | flag)
			{
				if (table.WaitTimeout != null)
				{
					Timers.Stop(table.WaitTimeout);
				}
				table.WaitTimeout = null;
				table.WaitStarted = default;
			}
		}
		if (!table.Process)
		{
			return true;
		}
		nTimer nTimer3 = ((table.EndTimeout != null) ? Timers.Get(table.EndTimeout) : null);
		bool flag2 = nTimer3 != null && !nTimer3.isFinished;
		bool flag3 = table.ProcessStarted != default(DateTime) && (DateTime.Now - table.ProcessStarted).TotalSeconds > (double)(GameSpinDuration + 20);
		if (flag2 && !flag3)
		{
			return false;
		}
		if (!flag3 && table.ProcessStarted != default(DateTime))
		{
			double totalSeconds = (DateTime.Now - table.ProcessStarted).TotalSeconds;
			if (totalSeconds < (double)(GameSpinDuration + 5))
			{
				if (!flag2)
				{
					int interval = Math.Max(1000, (int)(((double)(GameSpinDuration + 5) - totalSeconds) * 1000.0));
					if (table.EndTimeout != null)
					{
						Timers.Stop(table.EndTimeout);
					}
					table.EndTimeout = Timers.StartOnce(interval, () =>
					{
						ServerEndGame(table.TableId);
					}, isnapitask: true, "TryReleaseStuckTable", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 470);
				}
				return false;
			}
		}
		Log.Write($"TryReleaseStuckTable: table {table.TableId} stuck (endAlive={flag2}, tooLong={flag3}), forcing EndGame");
		FinalizeStuckProcess(table.TableId);
		return !table.Process;
	}

	private static void FinalizeStuckProcess(int index)
	{
		if (RouletteTables.Count <= index)
		{
			return;
		}
		Table table = RouletteTables[index];
		if (table.Process)
		{
			if (table.Win > 0 && !string.IsNullOrEmpty(table.WinNum) && table.WinNum != "-")
			{
				EndGame(index);
			}
			else
			{
				AbortRoundToBetting(index, "stuck_no_win");
			}
		}
	}

	public static void StartGame(int index)
	{
		try
		{
			if (RouletteTables.Count <= index)
			{
				return;
			}
			Table table = RouletteTables[index];
			if (!TryReleaseStuckTable(table))
			{
				return;
			}
			if (table.WaitTimeout != null)
			{
				nTimer nTimer2 = Timers.Get(table.WaitTimeout);
				bool flag = nTimer2 != null && !nTimer2.isFinished;
				bool flag2 = table.WaitStarted != default(DateTime) && (DateTime.Now - table.WaitStarted).TotalSeconds > (double)(Timeout + 5);
				if (flag & flag2)
				{
					if (table.WaitTimeout != null)
					{
						Timers.Stop(table.WaitTimeout);
					}
					table.WaitTimeout = null;
					table.WaitStarted = default;
					ContinueGame(index);
					return;
				}
				if (flag)
				{
					return;
				}
				if (table.WaitTimeout != null)
				{
					Timers.Stop(table.WaitTimeout);
				}
				table.WaitTimeout = null;
				table.WaitStarted = default;
			}
			int timer = Timeout;
			table.WaitStarted = DateTime.Now;
			table.WaitTimeout = Timers.Start(1000, () =>
			{
				if (--timer > 0)
				{
					lock (table.Seats)
					{
						foreach (ExtPlayer seat in table.Seats)
						{
							if (seat.IsCharacterData() && HasRoulettePlayerData(seat))
							{
								ClientEvents.client_roulette_timer(seat, timer);
							}
						}
						return;
					}
				}
				ContinueGame(index);
			}, isnapitask: true, "StartGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 528);
		}
		catch (Exception ex)
		{
			Log.Write("StartGame Exception: " + ex.ToString());
		}
	}

	public static void ContinueGame(int index)
	{
		try
		{
			if (RouletteTables.Count <= index)
			{
				return;
			}
			Table table = RouletteTables[index];
			if (table.WaitTimeout != null)
			{
				Timers.Stop(table.WaitTimeout);
			}
			table.WaitTimeout = null;
			table.WaitStarted = default;
			table.WinNum = "-";
			table.WinSpots = new List<int>();
			long num = 0L;
			long num2 = 0L;
			lock (table.Seats)
			{
				foreach (ExtPlayer seat in table.Seats)
				{
					if (seat.IsCharacterData() && HasRoulettePlayerData(seat))
					{
						if (!TryGetRoulettePlayerData(seat, out RoulettePlayerData data))
						{
							return;
						}
						num++;
						if (data.AllBets.Count > 0)
						{
							num2 += data.AllBets.Count;
						}
					}
				}
			}
			if (num == 0L || num2 == 0L)
			{
				table.Win = 0;
				table.Process = false;
				table.ProcessStarted = default;
				lock (table.Seats)
				{
					foreach (ExtPlayer seat2 in table.Seats)
					{
						if (seat2.IsCharacterData() && HasRoulettePlayerData(seat2))
						{
							ClientEvents.client_roulette_timer(seat2, 0);
						}
					}
					return;
				}
			}
			if (num <= 0 || num2 <= 0)
			{
				return;
			}
			table.Process = true;
			table.ProcessStarted = DateTime.Now;
			table.RoundId = Interlocked.Increment(ref _roundSeq);
			SendRouletteNotify(index, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka));
			List<Guid> list = new List<Guid>();
			bool flag = false;
			lock (table.Seats)
			{
				foreach (ExtPlayer seat3 in table.Seats)
				{
					if (seat3 == null || !TryGetRoulettePlayerData(seat3, out RoulettePlayerData data2))
					{
						continue;
					}
					foreach (BetData allBet in data2.AllBets)
					{
						if (allBet.HoldId != Guid.Empty)
						{
							list.Add(allBet.HoldId);
						}
						else
						{
							flag = true;
						}
					}
				}
			}
			if (flag || (num2 > 0 && list.Count == 0))
			{
				AbortRoundToBetting(index, "allbets_without_holds");
				return;
			}
			List<Guid> holds = list;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool flag2 = holds.Count == 0;
				if (!flag2)
				{
					flag2 = await BetEscrow.TryBurnOrReleaseEachAsync(holds).ConfigureAwait(continueOnCapturedContext: false);
				}
				bool burned = flag2;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					FinishContinueGameAfterBurn(index, burned);
				}, "ContinueGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 634).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ContinueGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 630) != TaskQueueAdmitResult.Accepted)
			{
				AbortRoundToBetting(index, $"burn_admit_rejected holds={holds.Count}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("ContinueGame Exception: " + ex.ToString());
			try
			{
				if (RouletteTables.Count <= index)
				{
					return;
				}
				Table table2 = RouletteTables[index];
				if (table2.Process && (table2.EndTimeout == null || Timers.Get(table2.EndTimeout) == null))
				{
					if (table2.EndTimeout != null)
					{
						Timers.Stop(table2.EndTimeout);
					}
					table2.EndTimeout = Timers.StartOnce(GameSpinDuration * 1000, () =>
					{
						ServerEndGame(index);
					}, isnapitask: true, "ContinueGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 656);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ContinueGame recover Exception: {arg}");
			}
		}
	}

	private static void FinishContinueGameAfterBurn(int index, bool burned)
	{
		try
		{
			if (RouletteTables.Count <= index)
			{
				return;
			}
			Table table = RouletteTables[index];
			if (!table.Process)
			{
				return;
			}
			if (!burned)
			{
				AbortRoundToBetting(index, "burn_failed");
				return;
			}
			lock (table.Seats)
			{
				foreach (ExtPlayer seat in table.Seats)
				{
					if (seat == null || !TryGetRoulettePlayerData(seat, out RoulettePlayerData data))
					{
						continue;
					}
					foreach (BetData allBet in data.AllBets)
					{
						if (allBet.HoldId != Guid.Empty)
						{
							allBet.HoldId = Guid.Empty;
						}
					}
				}
			}
			table.Win = GetSecureRandomInt(1, 39);
			while (!RouletteMap.ContainsKey(table.Win))
			{
				table.Win = GetSecureRandomInt(1, 39);
			}
			while (!RouletteMap.ContainsKey(table.Win))
			{
				table.Win = GetSecureRandomInt(1, 39);
			}
			string a = "exit_" + table.Win + "_";
			table.WinSpots = new List<int>();
			for (int i = 0; i < TableChipsOffsets.Count; i++)
			{
				if (TableChipsOffsets[i].Contains(RouletteMap[table.Win]))
				{
					table.WinSpots.Add(i);
				}
			}
			table.WinNum = RouletteMap[table.Win];
			if (table.EndTimeout != null)
			{
				Timers.Stop(table.EndTimeout);
			}
			table.EndTimeout = Timers.StartOnce(GameSpinDuration * 1000, () =>
			{
				ServerEndGame(index);
			}, isnapitask: true, "FinishContinueGameAfterBurn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 712);
			lock (table.Seats)
			{
				foreach (ExtPlayer seat2 in table.Seats)
				{
					if (seat2.IsCharacterData())
					{
						if (TryGetRoulettePlayerData(seat2, out RoulettePlayerData data2))
						{
							data2.Time = DateTime.Now.AddSeconds(5.0);
						}
						ClientEvents.client_roulette_START_GAME(seat2, a, table.WinNum);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FinishContinueGameAfterBurn Exception: {arg}");
			try
			{
				AbortRoundToBetting(index, "finish_after_burn_exception");
			}
			catch
			{
			}
		}
	}

	public static void DestroyAllPlayerBets(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !HasRoulettePlayerData(player) || !TryGetRoulettePlayerData(player, out RoulettePlayerData data))
			{
				return;
			}
			for (int i = 0; i < data.BetObjects.Count; i++)
			{
				if (data.BetObjects[i] != null && data.BetObjects[i].Exists)
				{
					data.BetObjects[i].Delete();
				}
			}
			data.BetObjects.Clear();
		}
		catch (Exception ex)
		{
			Log.Write("DestroyAllPlayerBets Exception: " + ex.ToString());
		}
	}

	private static void SendTableHistory(ExtPlayer player, Table table)
	{
		try
		{
			if (!(player == null) && table != null)
			{
				ClientEvents.client_roulette_history(player, EventJson.Of(table.LastResults));
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendTableHistory Exception: " + ex.ToString());
		}
	}

	private static void BroadcastTableHistory(Table table)
	{
		try
		{
			if (table == null)
			{
				return;
			}
			string a = JsonConvert.SerializeObject(table.LastResults);
			lock (table.Seats)
			{
				foreach (ExtPlayer seat in table.Seats)
				{
					if (seat != null && seat.IsCharacterData())
					{
						ClientEvents.client_roulette_history(seat, a);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("BroadcastTableHistory Exception: " + ex.ToString());
		}
	}

	private static void PushLastResult(Table table, string winNum)
	{
		if (table != null && !string.IsNullOrEmpty(winNum) && !(winNum == "-"))
		{
			table.LastResults.Insert(0, winNum);
			while (table.LastResults.Count > 10)
			{
				table.LastResults.RemoveAt(table.LastResults.Count - 1);
			}
		}
	}

	private static string GetChipModelByBet(long bet)
	{
		if (bet >= 10000000000L)
		{
			return "vw_prop_chip_100dollar_x50";
		}
		if (bet >= 1000000000)
		{
			return "vw_prop_chip_100dollar_x20";
		}
		if (bet >= 100000000)
		{
			return "vw_prop_chip_100dollar_x10";
		}
		if (bet >= 5000000)
		{
			return "vw_prop_chip_100dollar_x5";
		}
		return "vw_prop_chip_100dollar_x1";
	}

	public static void SendRouletteNotify(int index, string message)
	{
		try
		{
			if (RouletteTables.Count <= index)
			{
				return;
			}
			Table table = RouletteTables[index];
			lock (table.Seats)
			{
				foreach (ExtPlayer seat in table.Seats)
				{
					if (seat.IsCharacterData() && HasRoulettePlayerData(seat))
					{
						Notify.Send(seat, NotifyType.Warning, NotifyPosition.BottomCenter, message, 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendRouletteNotify Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.roulette.CHARACTER_OCCUPY_PLACE")]
	public static void OnCharacterOccupyPlace(ExtPlayer player, int tableIndex, int placeID)
	{
		if (!InboundArgs.server_roulette_CHARACTER_OCCUPY_PLACEArgs.TryParse(new object[2] { tableIndex, placeID }, out var dto, out var _))
		{
			return;
		}
		tableIndex = dto.A0;
		placeID = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || HasRoulettePlayerData(player))
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("roulette"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (!EconomyInputValidation.IsValidIndex(tableIndex, RouletteTables.Count))
				{
					return;
				}
				Table table = RouletteTables[tableIndex];
				if (!EconomyInputValidation.IsValidIndex(placeID, table.Seats.Count))
				{
					return;
				}
				if (table.Seats[placeID] != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlaceOwned), 3000);
					return;
				}
				bool flag = false;
				if (table.Process)
				{
					bool flag2 = false;
					lock (table.Seats)
					{
						foreach (ExtPlayer seat in table.Seats)
						{
							if (!(seat == null) && TryGetRoulettePlayerData(seat, out RoulettePlayerData data) && data.AllBets.Count > 0)
							{
								flag2 = true;
								break;
							}
						}
					}
					if (!flag2)
					{
						flag = true;
					}
				}
				PlayerData.TryAdd(GetPlayerUuid(player), new RoulettePlayerData(tableIndex)
				{
					SeatDim = player.Dimension,
					SeatX = player.Position.X,
					SeatY = player.Position.Y
				});
				sessionData.IsCasinoGame = "Roulette";
				Trigger.StopAnimation(player);
				table.Seats[placeID] = player;
				if (flag)
				{
					FinalizeStuckProcess(tableIndex);
				}
				else
				{
					TryReleaseStuckTable(table);
				}
				ClientEvents.client_roulette_CHARACTER_OCCUPY_PLACE(player, tableIndex, placeID, (!table.Process) ? 1 : 0);
				SendTableHistory(player, table);
				int occupyTimerPlayerId = player.Value;
				int occupyTimerGeneration = sessionData.SessionGeneration;
				Timers.StartOnce(120, () =>
				{
					if (Trigger.TryGetPlayerGeneration(occupyTimerPlayerId, occupyTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && HasRoulettePlayerData(player2))
					{
						Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "sit_enter_left_side", 3);
					}
				}, isnapitask: true, "OnCharacterOccupyPlace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 910);
				Timers.StartOnce(4000, () =>
				{
					if (Trigger.TryGetPlayerGeneration(occupyTimerPlayerId, occupyTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && HasRoulettePlayerData(player2))
					{
						Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_a", 3);
					}
				}, isnapitask: true, "OnCharacterOccupyPlace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 918);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnCharacterOccupyPlace Exception: " + ex.ToString());
		}
	}

	private static bool TableHasSeatedPlayer(Table table)
	{
		if (table == null)
		{
			return false;
		}
		lock (table.Seats)
		{
			foreach (ExtPlayer seat in table.Seats)
			{
				if (seat.IsCharacterData() && HasRoulettePlayerData(seat))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void EndGameIfNoSeatedPlayers(int index)
	{
		if (RouletteTables.Count > index)
		{
			Table table = RouletteTables[index];
			if (table.Process && !TableHasSeatedPlayer(table))
			{
				EndGame(index);
			}
		}
	}

	private static bool PlayerStillAtOccupiedSeat(ExtPlayer player, RoulettePlayerData rData)
	{
		if (player == null || rData == null)
		{
			return false;
		}
		if (player.Dimension != rData.SeatDim)
		{
			return false;
		}
		double num = player.Position.X - rData.SeatX;
		double num2 = player.Position.Y - rData.SeatY;
		return num * num + num2 * num2 <= 36.0;
	}

	[CustomEvent("server.roulette.CHARACTER_LEAVE_PLACE")]
	public static void OnCharacterLeavePlace(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || !HasRoulettePlayerData(player) || !TryGetRoulettePlayerData(player, out RoulettePlayerData data) || RouletteTables.Count <= data.SelectedTable)
			{
				return;
			}
			Table table = RouletteTables[data.SelectedTable];
			bool flag = PlayerStillAtOccupiedSeat(player, data);
			if (data.AllBets.Count > 0)
			{
				if (!table.Process)
				{
					long num = 0L;
					for (int i = 0; i < data.AllBets.Count; i++)
					{
						num += data.AllBets[i].Bet;
					}
					ReleaseBets(player, data.AllBets);
					if (num > 0)
					{
						GameLog.CasinoRouletteLog(num);
						CharacterData characterData = player.GetCharacterData();
						if (characterData != null)
						{
							GameLog.Money("system", $"player({characterData.UUID})", num, "RouletteBetReturn_Leave");
						}
					}
				}
				DestroyAllPlayerBets(player);
				data.AllBets = new List<BetData>();
			}
			DictionaryExtensions.TryRemove(PlayerData, GetPlayerUuid(player), out var _);
			int num2 = table.Seats.IndexOf(player);
			if (num2 != -1)
			{
				table.Seats[num2] = null;
			}
			sessionData.IsCasinoGame = null;
			EndGameIfNoSeatedPlayers(data.SelectedTable);
			if (!table.Process && table.WaitTimeout != null && !TableHasSeatedPlayer(table))
			{
				if (table.WaitTimeout != null)
				{
					Timers.Stop(table.WaitTimeout);
				}
				table.WaitTimeout = null;
				table.WaitStarted = default;
			}
			if (flag)
			{
				Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", "sit_exit_left", 39);
			}
			ClientEvents.client_roulette_CHARACTER_LEAVE_PLACE(player);
			CasinoUi.UnlockRouletteBet(player);
			if (!flag)
			{
				return;
			}
			int leaveTimerPlayerId = player.Value;
			int leaveTimerGeneration = sessionData.SessionGeneration;
			Timers.StartOnce(2500, () =>
			{
				if (Trigger.TryGetPlayerGeneration(leaveTimerPlayerId, leaveTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && !HasRoulettePlayerData(player2) && player2.GetSessionData()?.IsCasinoGame == null)
				{
					Trigger.StopAnimation(player2);
				}
			}, isnapitask: true, "OnCharacterLeavePlace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 1027);
		}
		catch (Exception ex)
		{
			Log.Write("OnCharacterLeavePlace Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.roulette.CREATE_BET")]
	public static void OnCreateBet(ExtPlayer player, long bet, int spot, float x, float y, float z)
	{
		if (!InboundArgs.server_roulette_CREATE_BETArgs.TryParse(new object[5] { bet, spot, x, y, z }, out var dto, out var _))
		{
			CasinoUi.UnlockRouletteBet(player);
			return;
		}
		bet = dto.A0;
		spot = dto.A1;
		x = dto.A2;
		y = dto.A3;
		z = dto.A4;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			DateTime value;
			if (characterData == null)
			{
				CasinoUi.UnlockRouletteBet(player);
			}
			else if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				CasinoUi.UnlockRouletteBet(player);
			}
			else if (!HasRoulettePlayerData(player))
			{
				CasinoUi.UnlockRouletteBet(player);
			}
			else if (LastBetTime.TryGetValue(GetPlayerUuid(player), out value) && DateTime.Now - value < TimeSpan.FromSeconds(1.0))
			{
				CasinoUi.UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите секунду перед следующей ставкой", 2000);
			}
			else if (bet < MinBet || bet > MaxBet)
			{
				CasinoUi.UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Минимальная ставка: " + Wallet.Format(MinBet) + ", максимальная: " + Wallet.Format(MaxBet), 3000);
			}
			else if (UpdateData.CanIChange(player, bet, errortext: true) != byte.MaxValue)
			{
				CasinoUi.UnlockRouletteBet(player);
			}
			else if (!RouletteWorking)
			{
				CasinoUi.UnlockRouletteBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (!TryGetRoulettePlayerData(player, out RoulettePlayerData data))
				{
					return;
				}
				if (data.AllBets.Count >= MaxBetsLimit)
				{
					CasinoUi.UnlockRouletteBet(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OneGameMaxBets, MaxBetsLimit), 3000);
					return;
				}
				if (spot < 0 || spot >= TableChipsOffsets.Count)
				{
					CasinoUi.UnlockRouletteBet(player);
					return;
				}
				if (RouletteTables.Count <= data.SelectedTable)
				{
					CasinoUi.UnlockRouletteBet(player);
					return;
				}
				Table table = RouletteTables[data.SelectedTable];
				if (!TryReleaseStuckTable(table) || table.Process)
				{
					CasinoUi.UnlockRouletteBet(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WaitUntilGameEnds), 3000);
					return;
				}
				for (int i = 0; i < data.AllBets.Count; i++)
				{
					if (data.AllBets[i].Spot == spot)
					{
						CasinoUi.UnlockRouletteBet(player);
						return;
					}
				}
				int count = data.AllBets.Count;
				LastBetTime[GetPlayerUuid(player)] = DateTime.Now;
				long actualBet = (long)((double)bet * 0.93);
				int uuidRef = characterData.UUID;
				int spotRef = spot;
				int casenumRef = count;
				float xRef = x;
				float yRef = y;
				float zRef = z;
				long betRef = bet;
				_ = data.SelectedTable;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer playerRef, CancellationToken ct) =>
				{
					Guid holdId = Guid.Empty;
					try
					{
						(bool, Guid) tuple = await BetEscrow.TryHoldAsync(playerRef, actualBet).ConfigureAwait(continueOnCapturedContext: false);
						bool item = tuple.Item1;
						Guid item2 = tuple.Item2;
						holdId = item2;
						if (!item)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								CasinoUi.UnlockRouletteBet(playerRef);
								Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							}, "OnCreateBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 1167).ConfigureAwait(continueOnCapturedContext: false);
							return;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							try
							{
								if (!TryGetRoulettePlayerData(playerRef, out RoulettePlayerData data2))
								{
									ReleaseHoldFireAndForget(holdId, playerRef);
									holdId = Guid.Empty;
									CasinoUi.UnlockRouletteBet(playerRef);
								}
								else if (RouletteTables.Count <= data2.SelectedTable)
								{
									ReleaseHoldFireAndForget(holdId, playerRef);
									holdId = Guid.Empty;
									CasinoUi.UnlockRouletteBet(playerRef);
								}
								else
								{
									Table table2 = RouletteTables[data2.SelectedTable];
									if (!TryReleaseStuckTable(table2) || table2.Process)
									{
										ReleaseHoldFireAndForget(holdId, playerRef);
										holdId = Guid.Empty;
										CasinoUi.UnlockRouletteBet(playerRef);
										Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WaitUntilGameEnds), 3000);
									}
									else
									{
										if (data2.AllBets.Count < MaxBetsLimit)
										{
											for (int j = 0; j < data2.AllBets.Count; j++)
											{
												if (data2.AllBets[j].Spot == spotRef)
												{
													ReleaseHoldFireAndForget(holdId, playerRef);
													holdId = Guid.Empty;
													CasinoUi.UnlockRouletteBet(playerRef);
													return;
												}
											}
											GameLog.CasinoRouletteLog(-actualBet);
											GameLog.Money($"player({uuidRef})", "system", actualBet, $"RouletteBet({spotRef}, {casenumRef})");
											data2.AllBets.Add(new BetData(actualBet, spotRef, holdId));
											holdId = Guid.Empty;
											Notify.Send(playerRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBet, actualBet), 3000);
											StartGame(data2.SelectedTable);
											ClientEvents.client_roulette_CREATE_BET_OK(playerRef, xRef, yRef, zRef);
											try
											{
												GTANetworkAPI.Object obj = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(GetChipModelByBet(betRef)), new Vector3(xRef, yRef, zRef), new Vector3(), byte.MaxValue, playerRef.Dimension);
												if (obj != null)
												{
													data2.BetObjects.Add(obj);
												}
											}
											catch (Exception arg2)
											{
												Log.Write($"OnCreateBet chip Exception: {arg2}");
											}
											try
											{
												NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 55);
												if (actualBet >= 150000000)
												{
													NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 147);
												}
												if (actualBet >= 100000)
												{
													Zdobich.MarkAndTryComplete(playerRef, zdobich_quests.CasinoRoulette);
												}
												return;
											}
											catch (Exception arg3)
											{
												Log.Write($"OnCreateBet side Exception: {arg3}");
												return;
											}
										}
										ReleaseHoldFireAndForget(holdId, playerRef);
										holdId = Guid.Empty;
										CasinoUi.UnlockRouletteBet(playerRef);
									}
								}
							}
							catch (Exception arg4)
							{
								Log.Write($"OnCreateBet main Exception: {arg4}");
								if (holdId != Guid.Empty)
								{
									ReleaseHoldFireAndForget(holdId, playerRef);
									holdId = Guid.Empty;
								}
								CasinoUi.UnlockRouletteBet(playerRef);
							}
						}, "OnCreateBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 1175).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"OnCreateBet hold: {arg}");
						if (holdId != Guid.Empty)
						{
							ReleaseHoldFireAndForget(holdId, playerRef);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							CasinoUi.UnlockRouletteBet(playerRef);
						}, "OnCreateBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 1267).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnCreateBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Roulette\\Roulette.cs", 1158) != TaskQueueAdmitResult.Accepted)
				{
					DictionaryExtensions.TryRemove(LastBetTime, uuidRef, out var _);
					CasinoUi.UnlockRouletteBet(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			CasinoUi.UnlockRouletteBet(player);
			Log.Write("OnCreateBet Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.roulette.DESTROY_LAST_BET")]
	public static void OnDestroyLastBet(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !HasRoulettePlayerData(player) || !TryGetRoulettePlayerData(player, out RoulettePlayerData data) || data.SelectedTable < 0 || data.SelectedTable >= RouletteTables.Count)
			{
				return;
			}
			Table table = RouletteTables[data.SelectedTable];
			if (!TryReleaseStuckTable(table) || table.Process)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBetByGame), 3000);
				return;
			}
			lock (data)
			{
				int count = data.AllBets.Count;
				if (count <= 0)
				{
					return;
				}
				long bet = data.AllBets[count - 1].Bet;
				Guid holdId = data.AllBets[count - 1].HoldId;
				data.AllBets.RemoveAt(count - 1);
				int num = data.BetObjects.Count - 1;
				if (num >= 0)
				{
					if (data.BetObjects[num] != null && data.BetObjects[num].Exists)
					{
						data.BetObjects[num].Delete();
					}
					data.BetObjects.RemoveAt(num);
				}
				ReleaseHoldFireAndForget(holdId, player);
				GameLog.CasinoRouletteLog(bet);
				GameLog.Money("system", $"player({characterData.UUID})", bet, $"RouletteBetReturn({count})");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDestroyLastBet Exception: " + ex.ToString());
		}
	}

	private static void ServerEndGame(int index)
	{
		try
		{
			if (RouletteTables.Count > index && RouletteTables[index].Process)
			{
				Log.Write($"ServerEndGame: table {index} finalized by server timer");
				EndGame(index);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ServerEndGame Exception: " + ex.ToString());
		}
	}

	private static void ForceEndGame(int index)
	{
		try
		{
			if (RouletteTables.Count > index && RouletteTables[index].Process)
			{
				Log.Write($"ForceEndGame: table {index} auto-ended by safety timeout");
				FinalizeStuckProcess(index);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ForceEndGame Exception: " + ex.ToString());
		}
	}

	private static void EndGame(int index)
	{
		Table table = null;
		bool flag = false;
		try
		{
			if (RouletteTables.Count <= index)
			{
				return;
			}
			table = RouletteTables[index];
			if (table.EndTimeout != null)
			{
				Timers.Stop(table.EndTimeout);
			}
			table.EndTimeout = null;
			lock (table.Seats)
			{
				flag = table.Process;
				if (!flag)
				{
					return;
				}
				table.Process = false;
			}
			string winNum = table.WinNum;
			PushLastResult(table, winNum);
			table.Win = 0;
			table.Process = false;
			table.ProcessStarted = default;
			lock (table.Seats)
			{
				foreach (ExtPlayer seat in table.Seats)
				{
					if (seat == null)
					{
						continue;
					}
					CharacterData characterData = seat.GetCharacterData();
					if (characterData == null || !HasRoulettePlayerData(seat) || !TryGetRoulettePlayerData(seat, out RoulettePlayerData data))
					{
						continue;
					}
					if (data.AllBets.Count > 0)
					{
						data.WinMoney = 0L;
						List<int> list = new List<int>();
						for (int i = 0; i < data.AllBets.Count; i++)
						{
							BetData betData = data.AllBets[i];
							if (betData.Spot >= 0 && betData.Spot < TableChipsOffsets.Count && table.WinSpots.Contains(betData.Spot) && !list.Contains(betData.Spot))
							{
								list.Add(betData.Spot);
								float num = (coefficientData.ContainsKey(TableChipsOffsets[betData.Spot].Count) ? coefficientData[TableChipsOffsets[betData.Spot].Count] : 1.25f);
								long num2 = Convert.ToInt64((float)betData.Bet * num);
								if (data.WinMoney + num2 > MaxWin)
								{
									data.WinMoney = MaxWin;
									break;
								}
								data.WinMoney += num2;
							}
						}
						data.WinMoney = Math.Min(data.WinMoney, MaxWin);
						string msg = "Выпало [" + winNum + "]. Вы " + ((data.WinMoney > 0) ? ("выиграли $" + Wallet.Format(data.WinMoney)) : "проиграли.");
						if (data.WinMoney > 0)
						{
							Notify.Send(seat, NotifyType.Success, NotifyPosition.BottomCenter, msg, 3000);
						}
						else
						{
							Notify.Send(seat, NotifyType.Warning, NotifyPosition.BottomCenter, msg, 3000);
						}
						ClientEvents.client_roulette_TOGGLE_BET(seat, data.WinMoney);
						if (data.WinMoney > 0)
						{
							GameLog.CasinoRouletteLog(data.WinMoney);
							string opKey = $"roulette:win:{index}:{table.RoundId}:{characterData.UUID}:w{data.WinMoney}";
							CreditRouletteCash(characterData.UUID, opKey, "win", data.WinMoney, "roulette_win");
							GameLog.Money("system", $"player({characterData.UUID})", data.WinMoney, "RouletteWin");
							if (data.WinMoney >= 100000000)
							{
								NeptuneEvo.BattlePass.Repository.UpdateReward(seat, 188);
							}
						}
						else
						{
							GameLog.Money("system", $"player({characterData.UUID})", 0L, "RouletteWin");
						}
						DestroyAllPlayerBets(seat);
						data.AllBets = new List<BetData>();
					}
					else if (seat.IsCharacterData())
					{
						ClientEvents.client_roulette_TOGGLE_BET(seat, 0.0);
					}
				}
			}
			BroadcastTableHistory(table);
		}
		catch (Exception ex)
		{
			Log.Write("EndGame Exception: " + ex.ToString());
		}
		finally
		{
			if ((table != null) & flag)
			{
				table.Process = false;
				table.ProcessStarted = default;
				table.Win = 0;
				table.WinSpots = new List<int>();
				if (table.EndTimeout != null)
				{
					Timers.Stop(table.EndTimeout);
				}
				table.EndTimeout = null;
			}
		}
	}

	[CustomEvent("server.roulette.CLEAR_TABLE")]
	public static void OnClearTable(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			int num = -1;
			if (TryGetRoulettePlayerData(player, out RoulettePlayerData data))
			{
				num = data.SelectedTable;
			}
			else
			{
				for (int i = 0; i < RouletteTables.Count; i++)
				{
					if (RouletteTables[i].Seats.IndexOf(player) != -1)
					{
						num = i;
						break;
					}
				}
			}
			if (num >= 0 && RouletteTables.Count > num)
			{
				EndGame(num);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnClearTable Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (player.IsCharacterData() && HasRoulettePlayerData(player))
			{
				Disconnect(player, DisconnectionType.Timeout);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void Disconnect(ExtPlayer player, DisconnectionType type)
	{
		try
		{
			if (!HasRoulettePlayerData(player) || !TryGetRoulettePlayerData(player, out RoulettePlayerData data))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			DestroyAllPlayerBets(player);
			DictionaryExtensions.TryRemove(PlayerData, GetPlayerUuid(player), out var _);
			DictionaryExtensions.TryRemove(LastBetTime, GetPlayerUuid(player), out var _);
			if (sessionData != null)
			{
				sessionData.IsCasinoGame = null;
			}
			if (RouletteTables.Count <= data.SelectedTable)
			{
				return;
			}
			Table table = RouletteTables[data.SelectedTable];
			long num = 0L;
			for (int i = 0; i < data.AllBets.Count; i++)
			{
				num += data.AllBets[i].Bet;
			}
			if (num > 0 && characterData != null && !table.Process)
			{
				ReleaseBets(player, data.AllBets);
				GameLog.Money("system", $"player({characterData.UUID})", num, "RouletteBetsReturn");
			}
			else
			{
				_ = table.Process;
			}
			data.AllBets = new List<BetData>();
			int num2 = table.Seats.IndexOf(player);
			if (num2 != -1)
			{
				table.Seats[num2] = null;
			}
			EndGameIfNoSeatedPlayers(data.SelectedTable);
			if (!table.Process && table.WaitTimeout != null && !TableHasSeatedPlayer(table))
			{
				if (table.WaitTimeout != null)
				{
					Timers.Stop(table.WaitTimeout);
				}
				table.WaitTimeout = null;
				table.WaitStarted = default;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Disconnect Exception: " + ex.ToString());
		}
	}
}
