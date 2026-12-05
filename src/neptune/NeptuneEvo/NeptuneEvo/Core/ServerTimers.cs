using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Email;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Delete;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Tent;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Forbes;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Premium;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Table.Tasks;
using NeptuneEvo.Table.Tasks.Patrolling;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleLombard;
using NeptuneEvo.World.War;
using NeptuneEvo.World.Weather;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class ServerTimers
{
	private sealed class MinutePlayer
	{
		public ExtPlayer Player;

		public IdentityReceipt<SessionData, CharacterData> Identity;

		public int Uuid => Identity.Uuid;
	}

	private struct PlayedMinutesWave
	{
		public List<MinutePlayer> Players;

		public int Minute;

		public DateTime Now;

		public long Bucket;
	}

	private static DayOfWeek _lastDayOfWeek = ServerTime.NowMsk.DayOfWeek;

	private static int CurrentHour = -1;

	private static int MaxPlayersInHour;

	private static int PlayersLoggedInThisHour;

	private static int PlayersReturnedThisHour;

	private const int DateTimeBatchSize = 40;

	private static int _dateTimeGeneration;

	private static int _dateTimeCursor;

	private static int _dateTimeActiveGeneration;

	private static List<ExtPlayer>? _dateTimePlayers;

	private static string? _dateTimePayload;

	private static bool _dateTimeSendEndEvent;

	private const int ClearDayVehicleBatchSize = 25;

	private static int _clearDayBusy;

	private static int _clearDayPending;

	private static List<ExtVehicle>? _clearDayVehicles;

	private static int _clearDayCursor;

	private const int PlayedMinutesBatchSize = 50;

	private static readonly BoundedPendingQueue<PlayedMinutesWave> _playedMinutesQueue = new BoundedPendingQueue<PlayedMinutesWave>(120);

	private static readonly RetryingMainDrain PlayedMinutesDrain = new RetryingMainDrain("timers.playedMins.drain", () => _playedMinutesPlayers != null || !_playedMinutesQueue.IsEmpty, DrainPlayedMinutesBatch);

	private static readonly RetryingMainDrain ClearDayDrain = new RetryingMainDrain("timers.clearDay.drain", () => Volatile.Read(in _clearDayBusy) != 0, DrainClearDayVehicleFuel);

	private static List<MinutePlayer>? _playedMinutesPlayers;

	private static int _playedMinutesCursor;

	private static int _playedMinutesMinute;

	private static DateTime _playedMinutesNow;

	private static long _playedMinutesBucket = -1L;

	private const int EnvStepInfoMs = 50;

	public static void StopDeferredDrains()
	{
		PlayedMinutesDrain.Dispose();
		ClearDayDrain.Dispose();
	}

	public static void IncrementLoggedIn()
	{
		Interlocked.Increment(ref PlayersLoggedInThisHour);
	}

	public static void IncrementReturned()
	{
		Interlocked.Increment(ref PlayersReturnedThisHour);
	}

	public static void GarbageCollector()
	{
		Main.Log.Write("Start Clear");
		MemoryProbe.Checkpoint("GarbageCollector");
		Main.Log.Write("End Clear");
	}

	private static long MinuteBucketOf(DateTime now)
	{
		return now.Ticks / 600000000;
	}

	private static void DrainDateTimeFanOut()
	{
		if (_dateTimePlayers == null || _dateTimePayload == null)
		{
			return;
		}
		if (_dateTimeCursor >= _dateTimePlayers.Count)
		{
			_dateTimePlayers = null;
			return;
		}
		string dateTimePayload = _dateTimePayload;
		bool dateTimeSendEndEvent = _dateTimeSendEndEvent;
		int dateTimeActiveGeneration = _dateTimeActiveGeneration;
		int num = Math.Min(_dateTimeCursor + 40, _dateTimePlayers.Count);
		while (_dateTimeCursor < num)
		{
			if (dateTimeActiveGeneration != _dateTimeActiveGeneration)
			{
				return;
			}
			ExtPlayer player = _dateTimePlayers[_dateTimeCursor];
			if (player.IsCharacterData())
			{
				ClientEvents.DateTime(player, dateTimePayload);
				if (dateTimeSendEndEvent)
				{
					ClientEvents.EndEvent(player);
				}
			}
			_dateTimeCursor++;
		}
		if (_dateTimeCursor >= _dateTimePlayers.Count)
		{
			_dateTimePlayers = null;
		}
	}

	private static void ProcessPlayedMinutesPlayer(MinutePlayer receipt, int thisminute, DateTime now, long bucket)
	{
		ExtPlayer player = receipt.Player;
		SessionData sessionData = player.GetSessionData();
		if (!receipt.Identity.Matches(sessionData, player.GetCharacterData(), sessionData?.SessionGeneration ?? 0, player.GetCharacterData()?.UUID ?? 0, sessionData?.EconomySessionId ?? 0) || sessionData == null || !sessionData.IsConnect || sessionData.LastProcessedMinuteBucket >= bucket)
		{
			return;
		}
		sessionData.LastProcessedMinuteBucket = bucket;
		if (player.GetAccountData() == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 8 && sessionData.AdminData.LastPunishMinute != thisminute)
		{
			sessionData.AdminData.MuteCount = 0;
			sessionData.AdminData.KickCount = 0;
			sessionData.AdminData.JailCount = 0;
			sessionData.AdminData.WarnCount = 0;
			sessionData.AdminData.BansCount = 0;
			sessionData.AdminData.AclearCount = 0;
			sessionData.AdminData.LastPunishMinute = thisminute;
		}
		characterData.LastHourMin++;
		bool num = sessionData != null && !sessionData.AfkData.IsAfk;
		characterData.Time = Main.GetCurrencyTime(player, characterData.Time);
		characterData.Time.TotalTime++;
		characterData.Time.TodayTime++;
		if (num && sessionData != null)
		{
			characterData.Time.TodayActiveMinutes++;
			NeptuneEvo.Premium.Repository.SyncClient(player);
			if (sessionData.AdminDuty)
			{
				NeptuneEvo.AdminDuty.Repository.TickActiveMinute(player);
			}
		}
		characterData.Time.WeekTime++;
		characterData.Time.MonthTime++;
		characterData.Time.YearTime++;
		player.UpdateFractionTime();
		player.UpdateOrganizationTime();
		NeptuneEvo.Table.Tasks.Patrolling.Repository.RecordMinute(player, bucket);
		FortWorkArea.RecordMinute(player, bucket);
		if (characterData.Warns > 0 && DateTime.Now > characterData.Unwarn && !PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID))
		{
			characterData.Warns--;
			if (characterData.Warns > 0)
			{
				characterData.Unwarn = DateTime.Now.AddDays(14.0);
			}
			characterData.WarnInfo.Admin[characterData.Warns] = "-1";
			characterData.WarnInfo.Reason[characterData.Warns] = "-1";
			long warnGeneration = PlayerSaveCoordinator.Begin(characterData.UUID);
			CharacterSaveSnapshot warnSnapshot = NeptuneEvo.Character.Save.Repository.Capture(player);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					if (warnSnapshot != null)
					{
						ServerBD db = ServerDb.OpenMain();
						try
						{
							PlayerSaveResult playerSaveResult = await PlayerSaveCoordinator.RunAsync(warnSnapshot.Uuid, warnGeneration, (CancellationToken token) => SqlSaveTransaction.RunAsync(db, (CancellationToken _) => NeptuneEvo.Character.Save.Repository.SaveSql(db, warnSnapshot), token), ct, 30000, null, null, 0).ConfigureAwait(continueOnCapturedContext: false);
							if (playerSaveResult != PlayerSaveResult.Saved && playerSaveResult != PlayerSaveResult.Superseded)
							{
								Main.Log.Write($"Warn snapshot save failed uuid={warnSnapshot.Uuid} result={playerSaveResult}");
							}
						}
						finally
						{
							if (db != null)
							{
								await db.DisposeAsync();
							}
						}
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessPlayedMinutesPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ServerTimers.cs", 195) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("ServerTimers admit rejected");
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OneWarnSnyat, characterData.Warns), 3000);
		}
		Rewards.ProcessFiveHourTcBonus(player);
		Rewards.ProcessDailyCases(player);
		Rewards.SyncFiveHourTcHud(player);
		NeptuneEvo.Premium.Repository.CheckExpiry(player);
		EventPrivilegedAccess.SyncClient(player);
		MonthlyOnlineReward.Request(player);
		try
		{
			if (sessionData != null && sessionData.RentData != null && now > sessionData.RentData.Date)
			{
				Rentcar.OnReturnVehicle(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RentOver), 3000);
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write("Rent Vehicle Delete Exception: " + ex.ToString());
		}
	}

	private static void StartPlayedMinutesWave(PlayedMinutesWave wave)
	{
		_playedMinutesPlayers = wave.Players;
		_playedMinutesCursor = 0;
		_playedMinutesMinute = wave.Minute;
		_playedMinutesNow = wave.Now;
		_playedMinutesBucket = wave.Bucket;
	}

	private static void EnqueuePlayedMinutesWave(DateTime now, int thisminute)
	{
		AcceptPlayedMinutesWaveAsync(new PlayedMinutesWave
		{
			Players = (from player in Main.CapturePeriodicCharacters().Players
				where player.GetSessionData() != null && player.GetCharacterData() != null
				select new MinutePlayer
				{
					Player = player,
					Identity = new IdentityReceipt<SessionData, CharacterData>(player.GetSessionData(), player.GetCharacterData(), player.GetSessionData().SessionGeneration, player.GetCharacterData().UUID, player.GetSessionData().EconomySessionId)
				}).ToList(),
			Minute = thisminute,
			Now = now,
			Bucket = MinuteBucketOf(now)
		});
		PlayedMinutesDrain.Schedule();
	}

	private static async Task AcceptPlayedMinutesWaveAsync(PlayedMinutesWave wave)
	{
		try
		{
			await _playedMinutesQueue.EnqueueAsync(wave, Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false);
			PlayedMinutesDrain.Schedule();
		}
		catch (OperationCanceledException) when (Admin.LifetimeToken.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			Main.Log.Write("PlayedMinutes wave not accepted: " + ex2.Message, nLog.Type.Warn);
		}
	}

	private static void DrainPlayedMinutesBatch()
	{
		if (_playedMinutesPlayers == null)
		{
			if (_playedMinutesQueue.Count == 0)
			{
				return;
			}
			if (_playedMinutesQueue.TryDequeue(out var item))
			{
				StartPlayedMinutesWave(item);
			}
		}
		int thisminute = _playedMinutesMinute;
		DateTime now = _playedMinutesNow;
		long bucket = _playedMinutesBucket;
		List<MinutePlayer> playedMinutesPlayers = _playedMinutesPlayers;
		MainBatchSlice.Run(playedMinutesPlayers, ref _playedMinutesCursor, 50, 4, (MinutePlayer receipt) =>
		{
			ProcessPlayedMinutesPlayer(receipt, thisminute, now, bucket);
		}, (MinutePlayer receipt, Exception error) =>
		{
			Main.Log.Write($"PlayedMinutes player failed uuid={receipt.Uuid}: {error}");
		});
		if (_playedMinutesCursor < playedMinutesPlayers.Count)
		{
			PlayedMinutesDrain.Schedule();
			return;
		}
		_playedMinutesPlayers = null;
		NeptuneEvo.Players.Phone.Forbes.Repository.UpdateData();
		if (_playedMinutesQueue.Count > 0)
		{
			if (_playedMinutesQueue.TryDequeue(out var item2))
			{
				StartPlayedMinutesWave(item2);
			}
			PlayedMinutesDrain.Schedule();
		}
	}

	public static void EnviromentChangeTrigger()
	{
		try
		{
			if (MainThreadDispatcher.Health != MainThreadHealthState.Healthy || MainThreadDispatcher.CriticalDepth > 8 || MainThreadDispatcher.OldestCriticalAgeMs() > 100)
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if (Main.ServerDateTime.Minute != nowMsk.Minute)
			{
				bool isEvent = Festive.isEvent;
				if (isEvent)
				{
					Festive.isEvent = nowMsk < Festive.DateTimeEnd;
				}
				Main.ServerDateTime = nowMsk;
				if (Admin.TimeChanged)
				{
					NAPI.World.SetTime(Admin.SetTime[0], Admin.SetTime[1], Admin.SetTime[2]);
				}
				else
				{
					NAPI.World.SetTime(nowMsk.Hour, nowMsk.Minute, 0);
				}
				_dateTimeGeneration++;
				_dateTimeActiveGeneration = _dateTimeGeneration;
				_dateTimePlayers = Main.CapturePeriodicCharacters().Players;
				_dateTimeCursor = 0;
				_dateTimePayload = ServerTime.FormatRoundTripMsk(Main.ServerDateTime);
				_dateTimeSendEndEvent = isEvent && !Festive.isEvent;
			}
			TimeEnvStep("DrainDateTimeFanOut", DrainDateTimeFanOut);
			TimeEnvStep("DrainPlayedMinutesBatch", DrainPlayedMinutesBatch);
			TimeEnvStep("Weather.Set", NeptuneEvo.World.Weather.Repository.Set);
			TimeEnvStep("DeathControler", VehicleManager.DeathControler);
			TimeEnvStep("VehiclesDestroy", VehicleManager.VehiclesDestroy);
			TimeEnvStep("MafiaLobbiesStartInterval", MafiaGame.MafiaLobbiesStartInterval);
			TimeEnvStep("AirsoftLobbiesStartInterval", Airsoft.AirsoftLobbiesStartInterval);
			TimeEnvStep("TanksLobbiesStartInterval", TankRoyale.TanksLobbiesStartInterval);
			TimeEnvStep("DonatePack.DeleteTime", DonatePack.DeleteTime);
			TimeEnvStep("War.Unix", NeptuneEvo.World.War.Repository.Unix);
		}
		catch (Exception ex)
		{
			Main.Log.Write("enviromentChangeTrigger Exception: " + ex.ToString());
		}
	}

	private static void TimeEnvStep(string step, Action action)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		action();
		stopwatch.Stop();
		long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
		MainThreadLagTracker.ObserveCallback("envTimer:" + step, 0L, elapsedMilliseconds);
		if (elapsedMilliseconds >= 50)
		{
			nLog.Type logType = ((elapsedMilliseconds >= MainThreadLagTracker.WarningMs) ? nLog.Type.Warn : nLog.Type.Info);
			Main.Log.Write($"envTimer step={step} ms={elapsedMilliseconds}", logType);
		}
	}

	private static void ClearDataInNewDay()
	{
		GameLog.Uniques(Main.TodayUniqueHWIDs.Count, Main.PlayersAtOnce);
		Main.PlayersAtOnce = Main.PlayerIdToEntity.Count;
		Main.TodayUniqueHWIDs.Clear();
		foreach (House house in HouseManager.Houses)
		{
			house.ItemsGot = 5;
		}
		foreach (Business value in BusinessManager.BizList.Values)
		{
			value.Pribil = 0;
			value.Zatratq = 0L;
		}
		foreach (AtmData item in NeptuneEvo.Atms.Repository.GetAll())
		{
			item.Pribil = 0L;
			item.Zatratq = 0L;
			item.IsSave = true;
		}
		RequestClearDayVehicleFuel();
	}

	private static void RequestClearDayVehicleFuel()
	{
		if (Interlocked.CompareExchange(ref _clearDayBusy, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _clearDayPending, 1);
		}
		else
		{
			DrainClearDayVehicleFuel();
		}
	}

	private static void DrainClearDayVehicleFuel()
	{
		bool flag = false;
		try
		{
			if (_clearDayVehicles == null)
			{
				List<ExtVehicle> list = new List<ExtVehicle>();
				foreach (ExtVehicle item in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles)
				{
					if (!(item == null) && item.VehicleLocalData != null && item.VehicleLocalData.Access == VehicleAccess.Fraction && item.VehicleLocalData.Petrol < 10)
					{
						list.Add(item);
					}
				}
				_clearDayVehicles = list;
				_clearDayCursor = 0;
			}
			List<ExtVehicle> clearDayVehicles = _clearDayVehicles;
			int num = Math.Min(_clearDayCursor + 25, clearDayVehicles.Count);
			while (_clearDayCursor < num)
			{
				try
				{
					VehicleStreaming.SetVehiclePetrol(clearDayVehicles[_clearDayCursor], 10);
				}
				catch (Exception ex)
				{
					Main.Log.Write("FuelControl foreach Exception: " + ex.ToString());
				}
				_clearDayCursor++;
			}
			if (_clearDayCursor < clearDayVehicles.Count)
			{
				flag = true;
				return;
			}
			_clearDayVehicles = null;
			_clearDayCursor = 0;
		}
		catch (Exception arg)
		{
			Main.Log.Write($"ClearDataInNewDay vehicles Exception: {arg}");
			_clearDayVehicles = null;
			_clearDayCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				ClearDayDrain.Schedule();
			}
			else
			{
				Interlocked.Exchange(ref _clearDayBusy, 0);
				if (Interlocked.Exchange(ref _clearDayPending, 0) == 1)
				{
					RequestClearDayVehicleFuel();
				}
			}
		}
	}

	public static void PlayedMinutesTrigger()
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await NeptuneEvo.Players.Session.Repository.DeleteSessions(db);
					await NeptuneEvo.Character.Delete.Repository.DeleteCharacters(db);
					await NeptuneEvo.Accounts.Email.Repository.DeleteToTime();
				}
				catch (Exception ex2)
				{
					Main.Log.Write("playedMinutesTrigger Task Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PlayedMinutesTrigger", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ServerTimers.cs", 488) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("ServerTimers admit rejected");
			}
			DateTime nowMsk = ServerTime.NowMsk;
			int count = NeptuneEvo.Character.Repository.GetPlayers().Count;
			if (nowMsk.Hour != CurrentHour)
			{
				if (CurrentHour != -1 && nowMsk.Minute == 0)
				{
					if (MaxPlayersInHour > 0)
					{
						HelperThread.AddEvent("server_online", MaxPlayersInHour);
					}
					int num = Interlocked.Exchange(ref PlayersLoggedInThisHour, 0);
					int num2 = Interlocked.Exchange(ref PlayersReturnedThisHour, 0);
					if (num > 0)
					{
						HelperThread.AddEvent("players_logged_in", num);
					}
					if (num2 > 0)
					{
						HelperThread.AddEvent("players_returned", num2);
					}
				}
				CurrentHour = nowMsk.Hour;
				MaxPlayersInHour = count;
			}
			else
			{
				MaxPlayersInHour = Math.Max(MaxPlayersInHour, count);
				if (nowMsk.Minute == 0)
				{
					if (MaxPlayersInHour > 0)
					{
						HelperThread.AddEvent("server_online", MaxPlayersInHour);
					}
					if (PlayersLoggedInThisHour > 0)
					{
						HelperThread.AddEvent("players_logged_in", PlayersLoggedInThisHour);
					}
					if (PlayersReturnedThisHour > 0)
					{
						HelperThread.AddEvent("players_returned", PlayersReturnedThisHour);
					}
				}
			}
			if (Main.AutoRestart)
			{
				if (Schedule.DueDaily("autorestart.warn.06_00", 6, 0))
				{
					NAPI.Chat.SendChatMessageToAll("!{#FF0000}[AUTO RESTART] Дорогие игроки, в 06:15 произойдёт автоматическая перезагрузка сервера.");
				}
				if (Schedule.DueDaily("autorestart.warn.06_05", 6, 5))
				{
					NAPI.Chat.SendChatMessageToAll("!{#FF0000}[AUTO RESTART] Дорогие игроки, напоминаем, что в 06:15 произойдёт автоматическая перезагрузка сервера.");
				}
				if (Schedule.DueDaily("autorestart.warn.06_10", 6, 10))
				{
					if (Main.ServerNumber != 0)
					{
						Blackjack.BlackJackWorking = false;
						Roulette.RouletteWorking = false;
						Spin.SpinsWorking = false;
						Horses.HorsesWorking = false;
					}
					NAPI.Chat.SendChatMessageToAll("!{#FF0000}[AUTO RESTART] Дорогие игроки, напоминаем, что в 06:15 произойдёт автоматическая перезагрузка сервера.");
				}
				if (Schedule.DueDaily("autorestart.stop.06_15", 6, 15) && !Admin.IsServerStoping && Main.ServerNumber != 0)
				{
					NAPI.Chat.SendChatMessageToAll("!{#FF0000}[AUTO RESTART] Дорогие игроки, сейчас произойдёт автоматическая перезагрузка сервера, сервер будет доступен вновь примерно в течение пары минут.");
					Admin.stopServer("Происходит автоматическая перезагрузка, будем рады видеть Вас снова через пару минут! :)");
				}
			}
			NeptuneEvo.Events.AirDrop.Repository.CreateEvent();
			NeptuneEvo.Inventory.Tent.Repository.MinuteTimer();
			NeptuneEvo.ShopSupply.Repository.TryRunScheduledRestock();
			VehicleLombardRepository.ProcessBuybackWarnings();
			VehicleLombardRepository.ProcessExpiredEntries();
			if (Schedule.DueHourly("helicrash", 35))
			{
				NeptuneEvo.Events.HeliCrash.Repository.Create();
			}
			DayOfWeek dayOfWeek = nowMsk.DayOfWeek;
			bool num3 = dayOfWeek != _lastDayOfWeek && dayOfWeek == DayOfWeek.Monday;
			if (_lastDayOfWeek != dayOfWeek)
			{
				_lastDayOfWeek = dayOfWeek;
				ClearDataInNewDay();
				NeptuneEvo.Table.Tasks.Repository.UpdateOrg();
				NeptuneEvo.Organizations.Manager.NewDay();
			}
			if (num3)
			{
				Main.WeekInfo = CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(nowMsk, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
				Stocks.CargobobMats = Stocks.MaxCargobobMats;
			}
			int minute = nowMsk.Minute;
			EnqueuePlayedMinutesWave(nowMsk, minute);
			DrainPlayedMinutesBatch();
		}
		catch (Exception ex)
		{
			Main.Log.Write("playedMinutesTrigger Exception: " + ex.ToString());
		}
	}
}
