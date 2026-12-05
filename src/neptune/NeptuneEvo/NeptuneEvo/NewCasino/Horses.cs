using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

internal class Horses : Script
{
	public enum horsesStatus
	{
		None,
		Betting,
		BetsLocked,
		Racing,
		WinScreen
	}

	public enum horsesTimers
	{
		Betting = 30,
		Racing = 15,
		WinScreen = 5
	}

	private sealed class HorseTicket
	{
		public int Uuid;

		public string? Name;

		public long Bet;

		public int Spot;

		public Guid HoldId;

		public bool StakeBurned;
	}

	public static horsesStatus GameStatus = horsesStatus.None;

	public static bool StateInWork;

	public static string? Timer;

	public static bool HorsesWorking = true;

	public static DateTime TimeStage;

	public static DateTime GameStart;

	private static long MinBet = 100000L;

	private static long MaxBet = 25000000L;

	private static readonly object PhaseLock = new object();

	private static readonly Dictionary<int, HorseTicket> Tickets = new Dictionary<int, HorseTicket>();

	private static readonly Dictionary<int, DateTime> LastBetTime = new Dictionary<int, DateTime>();

	private static readonly Dictionary<int, DateTime> LastSitTime = new Dictionary<int, DateTime>();

	private static long _raceSeq;

	public static Vector3 pos = new Vector3(1098.281, 256.4169, -52.36092);

	public static float radius = 250f;

	private const float HorseMaxDistance = 12f;

	public static int curentScreen = 5;

	public static List<int> curentRandomHours = new List<int>();

	public static int WinHorse = -1;

	private static readonly RandomNumberGenerator _secureRandom = RandomNumberGenerator.Create();

	private static readonly nLog Log = new nLog("NewCasino.Horses");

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
			DictionaryExtensions.TryRemove(LastBetTime, uuid, out var value);
			DictionaryExtensions.TryRemove(LastSitTime, uuid, out value);
		}
	}

	private static bool IsHorsesEnabled()
	{
		if (HorsesWorking)
		{
			return FunctionsAccess.IsWorking("horse");
		}
		return false;
	}

	private static bool IsNearHorses(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return false;
			}
			return player.Position.DistanceTo(pos) <= 12f;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsBettingOpen()
	{
		if (GameStatus == horsesStatus.Betting)
		{
			return curentScreen == 0;
		}
		return false;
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

	private static bool ShouldRigResult(long totalBets)
	{
		double num = 0.12;
		if (totalBets > 25000000)
		{
			num = 0.35;
		}
		else if (totalBets > 5000000)
		{
			num = 0.28;
		}
		byte[] array = new byte[8];
		_secureRandom.GetBytes(array);
		return (double)BitConverter.ToUInt64(array, 0) / 1.8446744073709552E+19 < num;
	}

	private static int GetLosingHorse(List<int> betHorses)
	{
		List<int> list = new List<int> { 1, 2, 3, 4, 5, 6 };
		List<int> list2 = new List<int>();
		foreach (int item in list)
		{
			if (!betHorses.Contains(item))
			{
				list2.Add(item);
			}
		}
		if (list2.Count == 0)
		{
			return GetSecureRandomInt(1, 7);
		}
		int secureRandomInt = GetSecureRandomInt(0, list2.Count);
		return list2[secureRandomInt];
	}

	public static void init()
	{
		Timer = Timers.Start("horses.game", 1000, () =>
		{
			GameInterval();
		}, isnapitask: true);
	}

	public static void GameInterval()
	{
		if (Timer == null || WorldBootGate.ShouldPauseBackgroundWorkers || StateInWork)
		{
			return;
		}
		StateInWork = true;
		try
		{
			switch (GameStatus)
			{
			case horsesStatus.None:
				curentScreen = 0;
				ClientEvents.client_horse_COUNTDOWN_SCREENInRange(pos, radius);
				ClientEvents.client_horse_START_TIMERInRange(pos, radius, 30);
				TimeStage = DateTime.Now.AddSeconds(30.0);
				GameStatus = horsesStatus.Betting;
				break;
			case horsesStatus.Betting:
				if (!(TimeStage > DateTime.Now))
				{
					LockBetsAndStartRace();
				}
				break;
			case horsesStatus.BetsLocked:
				LockBetsAndStartRace();
				break;
			case horsesStatus.Racing:
				if (!(TimeStage > DateTime.Now))
				{
					SettleTickets();
				}
				break;
			case horsesStatus.WinScreen:
				if (TimeStage > DateTime.Now)
				{
					break;
				}
				lock (PhaseLock)
				{
					TimeStage = DateTime.Now;
					GameStatus = horsesStatus.None;
					Tickets.Clear();
					WinHorse = -1;
					curentScreen = 5;
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GameInterval Exception: {arg}");
			try
			{
				RecoverAfterIntervalError();
			}
			catch (Exception arg2)
			{
				Log.Write($"GameInterval recover Exception: {arg2}");
			}
		}
		finally
		{
			StateInWork = false;
		}
	}

	private static void RecoverAfterIntervalError()
	{
		lock (PhaseLock)
		{
			if (GameStatus == horsesStatus.Betting || GameStatus == horsesStatus.None)
			{
				curentScreen = 0;
			}
			else if ((GameStatus == horsesStatus.BetsLocked || GameStatus == horsesStatus.Racing) && Tickets.Count > 0 && WinHorse >= 1 && WinHorse <= 6)
			{
				GameStatus = horsesStatus.Racing;
				TimeStage = DateTime.Now;
			}
			else
			{
				GameStatus = horsesStatus.WinScreen;
				TimeStage = DateTime.Now;
				curentScreen = 2;
			}
		}
	}

	private static void LockBetsAndStartRace()
	{
		List<HorseTicket> list;
		List<Guid> list4;
		lock (PhaseLock)
		{
			if (GameStatus != horsesStatus.Betting && GameStatus != horsesStatus.BetsLocked)
			{
				return;
			}
			GameStatus = horsesStatus.BetsLocked;
			curentScreen = 1;
			list = Tickets.Values.ToList();
			if (WinHorse == -1)
			{
				long num = 0L;
				List<int> list2 = new List<int>();
				foreach (HorseTicket item in list)
				{
					num += item.Bet;
					if (!list2.Contains(item.Spot))
					{
						list2.Add(item.Spot);
					}
				}
				WinHorse = ((num > 0 && ShouldRigResult(num)) ? GetLosingHorse(list2) : GetSecureRandomInt(1, 7));
			}
			if (WinHorse < 1 || WinHorse > 6)
			{
				WinHorse = GetSecureRandomInt(1, 7);
			}
			List<int> list3 = new List<int>();
			list3.Add(1);
			list3.Add(2);
			list3.Add(3);
			list3.Add(4);
			list3.Add(5);
			list3.Add(6);
			list3.Remove(WinHorse);
			curentRandomHours = Shuffle(list3);
			curentRandomHours.Insert(0, WinHorse);
			list4 = new List<Guid>();
			foreach (HorseTicket item2 in list)
			{
				if (item2.HoldId == Guid.Empty)
				{
					item2.StakeBurned = false;
				}
				else
				{
					list4.Add(item2.HoldId);
				}
			}
		}
		List<Guid> holdSnapshot = list4;
		List<HorseTicket> ticketsSnapshot = list;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool flag = holdSnapshot.Count == 0;
			if (!flag)
			{
				flag = await BetEscrow.TryBurnOrReleaseEachAsync(holdSnapshot).ConfigureAwait(continueOnCapturedContext: false);
			}
			bool burned = flag;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				FinishLockBetsAndStartRace(ticketsSnapshot, burned);
			}, "LockBetsAndStartRace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 335).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LockBetsAndStartRace", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 331) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("LockBetsAndStartRace admit rejected", nLog.Type.Warn);
			FinishLockBetsAndStartRace(ticketsSnapshot, burned: false);
		}
	}

	private static void FinishLockBetsAndStartRace(List<HorseTicket> snapshot, bool burned)
	{
		lock (PhaseLock)
		{
			if (GameStatus != horsesStatus.BetsLocked)
			{
				return;
			}
			foreach (HorseTicket item in snapshot)
			{
				if (item.HoldId == Guid.Empty)
				{
					item.StakeBurned = false;
					continue;
				}
				Guid holdId = item.HoldId;
				item.HoldId = Guid.Empty;
				item.StakeBurned = burned;
				if (!burned)
				{
					Log.Write($"LockBets burn failed uuid={item.Uuid} hold={holdId}", nLog.Type.Warn);
				}
			}
			GameStart = DateTime.Now.AddSeconds(3.0);
			GameStatus = horsesStatus.Racing;
			TimeStage = DateTime.Now.AddSeconds(15.0);
		}
		int secureRandomInt = GetSecureRandomInt(1, 10);
		ClientEvents.client_horse_START_RACINGInRange(pos, radius, secureRandomInt, curentRandomHours[0], curentRandomHours[1], curentRandomHours[2], curentRandomHours[3], curentRandomHours[4], curentRandomHours[5], 1);
	}

	private static void SettleTickets()
	{
		List<HorseTicket> list;
		int winHorse;
		long raceId;
		lock (PhaseLock)
		{
			curentScreen = 2;
			list = Tickets.Values.ToList();
			Tickets.Clear();
			winHorse = WinHorse;
			raceId = Interlocked.Increment(ref _raceSeq);
			GameStatus = horsesStatus.WinScreen;
			TimeStage = DateTime.Now.AddSeconds(5.0);
		}
		List<string> list2 = new List<string>();
		List<long> list3 = new List<long>();
		foreach (HorseTicket item in list)
		{
			list2.Add(LangFunc.GetText(LangType.Ru, DataName.Horse, item.Name, item.Spot));
			if (item.Spot == winHorse)
			{
				if (!item.StakeBurned)
				{
					Log.Write($"Horse payout skipped burn not confirmed uuid={item.Uuid} spot={item.Spot}", nLog.Type.Warn);
					list3.Add(-item.Bet);
					continue;
				}
				long num = checked(item.Bet * 3);
				CreditHorsePayout(item, num, notifyWin: true, raceId);
				GameLog.CasinoHorsesLog(num);
				GameLog.Money("system", $"player({item.Uuid})", num, $"HorseWin({item.Spot})");
				list3.Add(num);
			}
			else
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Uuid);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLoseHorse, item.Spot), 5000);
				}
				list3.Add(-item.Bet);
			}
		}
		ClientEvents.client_horse_SHOW_RESULTSInRange(pos, radius, EventJson.Of(list2), EventJson.Of(list3));
	}

	private static DurableWorkOptions CasinoOwnerOpts(int uuid)
	{
		return new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxLoginAttempts = ((uuid > 0) ? 10 : 0)
		};
	}

	private static void CreditHorsePayout(HorseTicket ticket, long payment, bool notifyWin, long raceId)
	{
		int uuid = ticket.Uuid;
		int spot = ticket.Spot;
		string opKey = $"horses:payout:{raceId}:{uuid}:s{spot}:b{ticket.Bet}:p{payment}";
		DurableWorkRegistry.Enqueue(opKey, async (CancellationToken ct) =>
		{
			if (!(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(opKey, "horses", "payout", "character", uuid, payment, "horses_payout").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			if (notifyWin)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData())
					{
						Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWinHorse, Wallet.Format(payment), spot), 7000);
					}
				}, ct, "CreditHorsePayout", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 463).ConfigureAwait(continueOnCapturedContext: false);
			}
			return true;
		}, CasinoOwnerOpts(uuid));
	}

	private static void ReleaseHorseHold(Guid holdId, int ownerUuid = 0)
	{
		if (!(holdId == Guid.Empty))
		{
			DurableWorkRegistry.Enqueue($"horses:release:{holdId:N}", (CancellationToken ct) => BetEscrow.ReleaseAsync(holdId), CasinoOwnerOpts(ownerUuid));
		}
	}

	public static List<T> Shuffle<T>(List<T> list)
	{
		try
		{
			int num = list.Count;
			while (num > 1)
			{
				num--;
				int secureRandomInt = GetSecureRandomInt(0, num + 1);
				T value = list[secureRandomInt];
				list[secureRandomInt] = list[num];
				list[num] = value;
			}
			return list;
		}
		catch (Exception arg)
		{
			Log.Write($"Shuffle Exception: {arg}");
			return list;
		}
	}

	[CustomEvent("server.horse.SIT_SLOT")]
	private static void sit_slot(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (!IsHorsesEnabled())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (!IsNearHorses(player))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы находитесь слишком далеко", 3000);
				return;
			}
			int playerUuid = GetPlayerUuid(player);
			if (playerUuid <= 0 || (LastSitTime.TryGetValue(playerUuid, out var value) && DateTime.Now - value < TimeSpan.FromSeconds(1.0)))
			{
				return;
			}
			LastSitTime[playerUuid] = DateTime.Now;
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			lock (PhaseLock)
			{
				if (Tickets.ContainsKey(characterData.UUID))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HorseBetAlready, Tickets[characterData.UUID].Spot), 6000);
					return;
				}
			}
			sessionData.IsCasinoGame = "Horses";
			sessionData.HorseSeatActive = true;
			ClientEvents.client_horse_SLOT(player, curentScreen);
		}
		catch (Exception arg)
		{
			Log.Write($"sit_slot Exception: {arg}");
		}
	}

	[CustomEvent("server.horse.TEARS_SLOT")]
	private static void tears_slot(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.HorseSeatActive = false;
				if (sessionData.IsCasinoGame == "Horses")
				{
					sessionData.IsCasinoGame = null;
				}
				ClientEvents.client_horse_TEARS_SLOT(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"tears_slot Exception: {arg}");
		}
	}

	private static void UnlockHorseBetBtn(ExtPlayer player)
	{
		CasinoUi.UnlockHorse(player);
	}

	[CustomEvent("server.horse.setBet")]
	public static void CMD_SelectHorse(ExtPlayer player, int horse, int money)
	{
		if (!InboundArgs.server_horse_setBetArgs.TryParse(new object[2] { horse, money }, out var dto, out var _))
		{
			UnlockHorseBetBtn(player);
			return;
		}
		horse = dto.A0;
		money = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				UnlockHorseBetBtn(player);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				UnlockHorseBetBtn(player);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				UnlockHorseBetBtn(player);
				return;
			}
			if (!IsHorsesEnabled())
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (!IsNearHorses(player))
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы находитесь слишком далеко", 3000);
				return;
			}
			if (!sessionData.HorseSeatActive && sessionData.IsCasinoGame != "Horses")
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka), 3000);
				return;
			}
			if (horse < 1 || horse > 6)
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka), 3000);
				return;
			}
			if (money < MinBet || money > MaxBet)
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Минимальная ставка: " + Wallet.Format(MinBet) + ", максимальная: " + Wallet.Format(MaxBet), 3000);
				return;
			}
			if (LastBetTime.TryGetValue(characterData.UUID, out var value) && DateTime.Now - value < TimeSpan.FromSeconds(1.0))
			{
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите секунду перед следующей ставкой", 2000);
				return;
			}
			if (UpdateData.CanIChange(player, money, errortext: true) != byte.MaxValue)
			{
				UnlockHorseBetBtn(player);
				return;
			}
			lock (PhaseLock)
			{
				if (!IsBettingOpen())
				{
					UnlockHorseBetBtn(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka), 3000);
					return;
				}
				if (Tickets.ContainsKey(characterData.UUID))
				{
					UnlockHorseBetBtn(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka), 3000);
					return;
				}
			}
			LastBetTime[characterData.UUID] = DateTime.Now;
			int uuidRef = characterData.UUID;
			long moneyRef = money;
			int horseRef = horse;
			string nameRef = sessionData.Name ?? player.Name;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer playerRef, CancellationToken ct) =>
			{
				Guid holdId = Guid.Empty;
				try
				{
					(bool, Guid) tuple = await BetEscrow.TryHoldAsync(playerRef, moneyRef).ConfigureAwait(continueOnCapturedContext: false);
					bool item = tuple.Item1;
					Guid item2 = tuple.Item2;
					holdId = item2;
					if (!item)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							UnlockHorseBetBtn(playerRef);
							Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}, "CMD_SelectHorse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 685).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						try
						{
							lock (PhaseLock)
							{
								if (!IsBettingOpen() || Tickets.ContainsKey(uuidRef))
								{
									Guid guid = holdId;
									holdId = Guid.Empty;
									if (guid != Guid.Empty)
									{
										ReleaseHorseHold(guid, uuidRef);
									}
									UnlockHorseBetBtn(playerRef);
									Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoStavka), 3000);
									return;
								}
								Tickets[uuidRef] = new HorseTicket
								{
									Uuid = uuidRef,
									Name = nameRef,
									Bet = moneyRef,
									Spot = horseRef,
									HoldId = holdId
								};
								holdId = Guid.Empty;
							}
							GameLog.CasinoHorsesLog(-moneyRef);
							GameLog.Money($"player({uuidRef})", "system", moneyRef, $"HorseBet({horseRef})");
							NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 55);
							List<string> list = new List<string>();
							List<long> list2 = new List<long>();
							lock (PhaseLock)
							{
								foreach (HorseTicket value3 in Tickets.Values)
								{
									list.Add($"{value3.Name} - Конь #{value3.Spot}");
									list2.Add(value3.Bet);
								}
							}
							ClientEvents.client_horse_SHOW_HORSEInRange(playerRef.Position, 100f, EventJson.Of(list), horseRef, EventJson.Of(list2));
							Notify.Send(playerRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BetOnHorse, horseRef), 3000);
							tears_slot(playerRef);
						}
						finally
						{
							UnlockHorseBetBtn(playerRef);
						}
					}, "CMD_SelectHorse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 693).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"CMD_SelectHorse hold: {arg2}");
					if (holdId != Guid.Empty)
					{
						try
						{
							await BetEscrow.ReleaseAsync(holdId, playerRef).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						UnlockHorseBetBtn(playerRef);
					}, "CMD_SelectHorse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 753).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_SelectHorse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\horses\\Horses.cs", 676) != TaskQueueAdmitResult.Accepted)
			{
				DictionaryExtensions.TryRemove(LastBetTime, uuidRef, out var _);
				UnlockHorseBetBtn(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			UnlockHorseBetBtn(player);
			Log.Write($"CMD_SelectHorse Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Disconnect(player, DisconnectionType.Timeout);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void Disconnect(ExtPlayer player, DisconnectionType type)
	{
		try
		{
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
			sessionData.HorseSeatActive = false;
			if (sessionData.IsCasinoGame == "Horses")
			{
				sessionData.IsCasinoGame = null;
			}
			ClearForUuid(characterData.UUID);
			HorseTicket value = null;
			bool flag = false;
			lock (PhaseLock)
			{
				if (!Tickets.TryGetValue(characterData.UUID, out value))
				{
					return;
				}
				if (GameStatus == horsesStatus.Betting && curentScreen == 0)
				{
					Tickets.Remove(characterData.UUID);
					flag = value.Bet > 0;
				}
			}
			if (!flag || value == null)
			{
				return;
			}
			Guid holdId = value.HoldId;
			long bet = value.Bet;
			int uuid = characterData.UUID;
			if (!(holdId != Guid.Empty))
			{
				return;
			}
			DurableWorkRegistry.Enqueue($"horses:refund:{holdId:N}", async (CancellationToken ct) =>
			{
				bool flag2 = await BetEscrow.ReleaseAsync(holdId).ConfigureAwait(continueOnCapturedContext: false);
				if (flag2)
				{
					GameLog.CasinoHorsesLog(bet);
					GameLog.Money("system", $"player({uuid})", bet, "HorseBetReturn");
				}
				return flag2;
			}, CasinoOwnerOpts(uuid));
		}
		catch (Exception arg)
		{
			Log.Write($"Disconnect Exception: {arg}");
		}
	}
}
