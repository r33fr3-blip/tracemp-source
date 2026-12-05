using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Email;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Accounts.Save;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.History;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.Containers;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Character;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.EternalFactions.Arrest;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Identity;
using NeptuneEvo.Jobs.Fishing;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Disconnect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Tinder;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.Data;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Admin : Script
{
	public static readonly nLog Log = new nLog("Core.Admin");

	public static bool IsServerStoping;

	public static bool AllowCleanShutdownMarker;

	public static bool TimeChanged;

	public static short[] SetTime = new short[3];

	private static int _saveServerRunning;

	private static int _saveServerRerun;

	private static int _moneyAttemptSeq;

	private static int _serverStopArmed;

	private static int _serverShutdownStarted;

	private static readonly CancellationTokenSource LifetimeCts = new CancellationTokenSource();

	private const long StopServerEconomyBudgetMs = 10000L;

	private const long StopServerWorldBudgetMs = 20000L;

	private const int ServerStopFailsafeMs = 35000;

	private const int RespawnVehicleBatchSize = 2;

	private const int SaveSnapshotBatchSize = 40;

	private static int _respawnAllBusy;

	private static int _respawnAllPending;

	private static List<ExtVehicle>? _respawnAllVehicles;

	private static int _respawnAllCursor;

	private static int _respawnAllRespawned;

	private static List<ExtPlayer>? _saveSnapshotPlayers;

	private static int _saveSnapshotPlayerCursor;

	private static List<(CharacterSaveSnapshot Character, AccountSaveSnapshot? Account, long Generation)>? _saveSnapshotCollected;

	private static List<Vehicle>? _saveSnapshotVehicles;

	private static int _saveSnapshotVehicleCursor;

	public static Dictionary<string, (string newName, string admName, int admLvl, int targetUuid, int adminUuid)> ChangeNameQueue = new Dictionary<string, (string, string, int, int, int)>();

	public static Dictionary<int, (int, string, int)> SetLeaderQueue = new Dictionary<int, (int, string, int)>();

	public static Dictionary<int, (string, int)> SendCreatorQueue = new Dictionary<int, (string, int)>();

	public static Dictionary<int, (string, string, int, DateTime)> GlobalQueue = new Dictionary<int, (string, string, int, DateTime)>();

	public static int GlobalID;

	private const long GiveMoneyMaxAmount = 50000000000L;

	private const int GiveTraceCoinsMaxAmount = 100000;

	private const int GiveRubleMaxAmount = 25000;

	public static CancellationToken LifetimeToken => LifetimeCts.Token;

	public static CancellationToken CancellationToken => LifetimeCts.Token;

	public static void CancelLifetimeWorkers()
	{
		try
		{
			if (!LifetimeCts.IsCancellationRequested)
			{
				LifetimeCts.Cancel();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CancelLifetimeWorkers Exception: {arg}");
		}
	}

	public static void ArmServerStop()
	{
		if (Interlocked.Exchange(ref _serverStopArmed, 1) != 0)
		{
			IsServerStoping = true;
			return;
		}
		IsServerStoping = true;
		AllowCleanShutdownMarker = false;
		CancelLifetimeWorkers();
		try
		{
			PlayerSaveCoordinator.StopProjectionRetries();
		}
		catch (Exception arg)
		{
			Log.Write($"ArmServerStop player projection Stop Exception: {arg}");
		}
		try
		{
			LsNewsSystem.StopDeferredDrains();
		}
		catch (Exception arg2)
		{
			Log.Write($"ArmServerStop advert publication Stop Exception: {arg2}");
		}
		Timers.StopAll();
		try
		{
			PlayersOnlineSync.Stop();
		}
		catch (Exception arg3)
		{
			Log.Write($"ArmServerStop PlayersOnlineSync Stop Exception: {arg3}");
		}
		try
		{
			TclMapSync.Stop();
		}
		catch (Exception arg4)
		{
			Log.Write($"ArmServerStop TclMapSync Stop Exception: {arg4}");
		}
		try
		{
			TclStatsSync.Stop();
		}
		catch (Exception arg5)
		{
			Log.Write($"ArmServerStop TclStatsSync Stop Exception: {arg5}");
		}
		try
		{
			MarketProfilePersistenceQueue.Stop();
		}
		catch (Exception arg6)
		{
			Log.Write($"ArmServerStop market Stop Exception: {arg6}");
		}
		Task.Run(async () =>
		{
			try
			{
				await Task.Delay(35000).ConfigureAwait(continueOnCapturedContext: false);
				if (IsServerStoping)
				{
					Log.Write($"stopServer failsafe Environment.Exit after {35000}ms", nLog.Type.Warn);
					Environment.Exit(2);
				}
			}
			catch
			{
				Environment.Exit(2);
			}
		});
	}

	internal static bool TryGetPlayerUuid(ExtPlayer? player, out int uuid)
	{
		uuid = 0;
		if (player == null || !player.IsCharacterData())
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		uuid = characterData.UUID;
		return true;
	}

	internal static void RunWithAdminQueuesLock(Action action)
	{
		if (action == null)
		{
			return;
		}
		lock (SharedSyncLocks.AdminQueuesLock)
		{
			action();
		}
	}

	internal static bool TryGetSetLeaderEntry(ExtPlayer? target, out (int fracId, string admName, int admLvl) entry)
	{
		entry = default;
		if (!TryGetPlayerUuid(target, out var uuid))
		{
			return false;
		}
		lock (SharedSyncLocks.AdminQueuesLock)
		{
			if (!SetLeaderQueue.TryGetValue(uuid, out (int, string, int) value))
			{
				return false;
			}
			entry = (fracId: value.Item1, admName: value.Item2, admLvl: value.Item3);
			return true;
		}
	}

	internal static void RemoveSetLeaderEntry(ExtPlayer? target)
	{
		if (!TryGetPlayerUuid(target, out var uuid))
		{
			return;
		}
		lock (SharedSyncLocks.AdminQueuesLock)
		{
			SetLeaderQueue.Remove(uuid);
		}
	}

	internal static bool TryGetSendCreatorEntry(ExtPlayer? target, out (string admName, int admLvl) entry)
	{
		entry = default;
		if (!TryGetPlayerUuid(target, out var uuid))
		{
			return false;
		}
		lock (SharedSyncLocks.AdminQueuesLock)
		{
			if (!SendCreatorQueue.TryGetValue(uuid, out (string, int) value))
			{
				return false;
			}
			entry = value;
			return true;
		}
	}

	internal static bool TryGetChangeNameEntry(string curient, out (string newName, string admName, int admLvl, int targetUuid, int adminUuid) entry)
	{
		(string newName, string admName, int admLvl, int targetUuid, int adminUuid) local = default;
		bool found = false;
		RunWithAdminQueuesLock(() =>
		{
			if (ChangeNameQueue.TryGetValue(curient, out (string, string, int, int, int) value))
			{
				local = value;
				found = true;
			}
		});
		entry = local;
		return found;
	}

	internal static void RemoveChangeNameEntry(string curient, int targetUuid)
	{
		RunWithAdminQueuesLock(() =>
		{
			if (ChangeNameQueue.TryGetValue(curient, out (string, string, int, int, int) value) && value.Item4 == targetUuid)
			{
				ChangeNameQueue.Remove(curient);
			}
		});
	}

	public static void RemoveQueue(ExtPlayer player, string text = "выходом игрока")
	{
		bool removedLeader = false;
		bool removedCreator = false;
		if (!TryGetPlayerUuid(player, out var uuid))
		{
			return;
		}
		RunWithAdminQueuesLock(() =>
		{
			if (SetLeaderQueue.Remove(uuid))
			{
				removedLeader = true;
			}
			if (SendCreatorQueue.Remove(uuid))
			{
				removedCreator = true;
			}
		});
		if (removedLeader)
		{
			Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] Запрос на выдачу лидерки для {player.Name} ({player.Value}) удалён в связи с {text}.", 0);
		}
		if (removedCreator)
		{
			Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] Запрос на смену внешности для {player.Name} ({player.Value}) удалён в связи с {text}.", 0);
		}
	}

	public static void AdminLog(int myadm, string message)
	{
		try
		{
			message = "!{#636363}[A] " + message;
			int num = 0;
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null)
				{
					num = characterData.AdminLVL;
					if (characterData.ConfigData.AdminOption.ALog && num >= 6 && num >= myadm)
					{
						Trigger.SendChatMessage(item, message);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AdminLog Exception: " + ex.ToString());
		}
	}

	public static void AdminsLog(int myadm, string message, byte levels_to = 2, string color = "#FFB833", bool highRankActionHide = true, byte hideAdminLevel = 8)
	{
		try
		{
			if (myadm >= hideAdminLevel && highRankActionHide)
			{
				return;
			}
			message = "!{" + color + "}[A] " + message;
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.AdminLVL >= levels_to)
				{
					Trigger.SendChatMessage(item, message);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AdminsLog Exception: " + ex.ToString());
		}
	}

	public static void ErrorLog(string message)
	{
		try
		{
			message = "!{#d35400}[A][ELOG] " + message;
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.ConfigData.AdminOption.ELog && CommandsAccess.RankAtLeast(characterData.AdminLVL, "elog"))
				{
					Trigger.SendChatMessage(item, message);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ErrorLog Exception: " + ex.ToString());
		}
	}

	public static void WinLog(string message)
	{
		try
		{
			message = "!{#EAEAB3}[A][WINLOG] " + message;
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.ConfigData.AdminOption.WinLog && CommandsAccess.RankAtLeast(characterData.AdminLVL, "winlog_receive_min"))
				{
					Trigger.SendChatMessage(item, message);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("WinLog Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDeathHandler(ExtPlayer player, ExtPlayer? entityKiller, uint weapon, Vector3 pos, bool isHeadshot = false)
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
			characterData.Deaths++;
			ExtPlayer extPlayer = entityKiller;
			if (extPlayer != null && player == extPlayer)
			{
				extPlayer = null;
			}
			CharacterData characterData2 = ((extPlayer != null) ? extPlayer.GetCharacterData() : null);
			if (characterData2 != null && extPlayer != null)
			{
				characterData2.Kills++;
				NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 205);
				string text = extPlayer.Name ?? "Unknown";
				int value = extPlayer.Value;
				string text2 = player.Name ?? "Unknown";
				_ = player.Value;
				sessionData.DeathData.LastDeath = string.Format("{0} | {1} ({2}) убил {3} с {4}", DateTime.Now.ToString("s"), text, value, text2, weapon);
				GameLog.Kills($"player({characterData2.UUID})", weapon.ToString(), $"player({characterData.UUID})", $"{pos.X} {pos.Y} {pos.Z}");
				SessionData sessionData2 = extPlayer.GetSessionData();
				if (sessionData2 != null && sessionData2.KillData.DamageDisabled && !Airsoft.IsAirsoftCombatActive(extPlayer) && !Airsoft.IsAirsoftCombatActive(player))
				{
					sessionData2.KillData.Count++;
					if (sessionData2.KillData.Count == 1)
					{
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Если Вы убьёте еще 1 человека до получения 3 уровня, то будете кикнуты", 10000);
					}
					else if (sessionData2.KillData.Count >= 2)
					{
						extPlayer.Kick();
					}
				}
			}
			else
			{
				GameLog.Kills("system", "", $"player({characterData.UUID})", $"{pos.X} {pos.Y} {pos.Z}");
			}
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData3 = item.GetCharacterData();
				if (characterData3 != null)
				{
					AdminOption adminOption = characterData3.ConfigData?.AdminOption;
					if (adminOption != null && adminOption.KillList != 0 && (adminOption.KillList != 2 || !(item.Position.DistanceTo2D(player.Position) > 300f)))
					{
						SendKillLog(item, extPlayer, player, weapon, isHeadshot);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex.ToString());
		}
	}

	public static void PayDayStairs()
	{
		try
		{
			using List<ExtPlayer>.Enumerator enumerator = NeptuneEvo.Character.Repository.GetPlayers().GetEnumerator();
			if (!enumerator.MoveNext())
			{
				return;
			}
			ExtPlayer current = enumerator.Current;
			if (!current.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = current.GetCharacterData();
			if (characterData != null && characterData.WantedLVL != null)
			{
				characterData.WantedLVL.Level--;
				if (characterData.WantedLVL.Level == 0)
				{
					characterData.WantedLVL = null;
				}
				Police.setPlayerWantedLevel(current, null);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PayDayStairs Exception: " + ex.ToString());
		}
	}

	public static void AutoBizProd()
	{
		try
		{
			for (int i = 0; i <= 110; i++)
			{
				if (!BusinessManager.BizList.ContainsKey(i))
				{
					continue;
				}
				Business business = BusinessManager.BizList[i];
				foreach (Product product in business.Products)
				{
					if (product.Name != null && BusinessManager.BusProductsData.ContainsKey(product.Name))
					{
						product.Lefts = BusinessManager.BusProductsData[product.Name].MaxCount;
					}
				}
				business.IsSave = true;
			}
			Log.Write("Все бизнесы успешно пополнены!");
			Trigger.SendToAdmins(9, "!{#FFB833}[A] Все бизнесы успешно пополнены! !{#ffffff}", 0);
		}
		catch (Exception ex)
		{
			Log.Write("AutoBizProd Exception: " + ex.ToString());
		}
	}

	public static void RespawnAllUnoccupiedVehiclesWithDelay(int count = 5)
	{
		if (count < 1)
		{
			Trigger.SetMainTask(RespawnAllUnoccupiedVehicles, "RespawnAllUnoccupiedVehiclesWithDelay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 481);
			return;
		}
		Trigger.SetMainTask(() =>
		{
			Tick(count);
		}, "RespawnAllUnoccupiedVehiclesWithDelay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 499);
		static void Tick(int minutesLeft)
		{
			if (minutesLeft <= 0)
			{
				RespawnAllUnoccupiedVehicles();
			}
			else
			{
				if (minutesLeft % 2 != 0)
				{
					NAPI.Chat.SendChatMessageToAll($"~o~Респавн всего незанятого транспорта через {minutesLeft} мин.");
				}
				Timers.StartOnce(60000, () =>
				{
					Tick(minutesLeft - 1);
				}, isnapitask: true, "RespawnAllUnoccupiedVehiclesWithDelay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 496);
			}
		}
	}

	public static void RespawnAllUnoccupiedVehicles()
	{
		if (Thread.CurrentThread.Name != "Main")
		{
			Trigger.SetMainTask(RespawnAllUnoccupiedVehicles, "RespawnAllUnoccupiedVehicles", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 505);
			return;
		}
		if (Interlocked.CompareExchange(ref _respawnAllBusy, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _respawnAllPending, 1);
			return;
		}
		try
		{
			_respawnAllVehicles = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle v) => v != null).ToList();
			_respawnAllCursor = 0;
			_respawnAllRespawned = 0;
			DrainRespawnAllUnoccupiedVehicles();
		}
		catch (Exception arg)
		{
			Interlocked.Exchange(ref _respawnAllBusy, 0);
			Log.Write($"[ERROR] RespawnAllUnoccupiedVehicles Exception: {arg}");
		}
	}

	private static void DrainRespawnAllUnoccupiedVehicles()
	{
		bool flag = false;
		try
		{
			List<ExtVehicle> respawnAllVehicles = _respawnAllVehicles;
			if (respawnAllVehicles == null)
			{
				return;
			}
			if (MainThreadDispatcher.CriticalDepth >= 256)
			{
				flag = true;
				return;
			}
			int num = Math.Min(_respawnAllCursor + 2, respawnAllVehicles.Count);
			while (_respawnAllCursor < num)
			{
				try
				{
					if (TryRespawnUnoccupiedVehicle(respawnAllVehicles[_respawnAllCursor]))
					{
						_respawnAllRespawned++;
					}
				}
				catch (Exception arg)
				{
					Log.Write($"[RespawnAllUnoccupiedVehicles]: Error processing vehicle with ID {respawnAllVehicles[_respawnAllCursor]?.Id}: {arg}");
				}
				_respawnAllCursor++;
			}
			if (_respawnAllCursor < respawnAllVehicles.Count)
			{
				flag = true;
				return;
			}
			Log.Write($"Респавн завершен. Зареспавнено {_respawnAllRespawned} транспортных средств.");
			NAPI.Chat.SendChatMessageToAll("~o~Респавн всего незанятого транспорта прошёл успешно!");
			Trigger.SendToAdmins(9, $"~o~[A] Респавн завершен. Зареспавнено {_respawnAllRespawned} транспортных средств.", 0);
			_respawnAllVehicles = null;
			_respawnAllCursor = 0;
		}
		catch (Exception arg2)
		{
			Log.Write($"[ERROR] RespawnAllUnoccupiedVehicles Exception: {arg2}");
			_respawnAllVehicles = null;
			_respawnAllCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				if (Timers.StartOnce(50, DrainRespawnAllUnoccupiedVehicles, isnapitask: true, "DrainRespawnAllUnoccupiedVehicles", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 583) == null)
				{
					MainThreadDispatcher.EnqueueBackground("admin.respawnAll.drain", DrainRespawnAllUnoccupiedVehicles, "admin.respawnAll.drain");
				}
			}
			else
			{
				Interlocked.Exchange(ref _respawnAllBusy, 0);
				if (Interlocked.Exchange(ref _respawnAllPending, 0) == 1)
				{
					RespawnAllUnoccupiedVehicles();
				}
			}
		}
	}

	private static bool TryRespawnUnoccupiedVehicle(ExtVehicle? vehicle)
	{
		if (vehicle == null)
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = vehicle.VehicleLocalData;
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (VehicleManager.HasLiveOccupants(vehicle))
		{
			return false;
		}
		if (DateTime.Now < vehicleLocalData.ExitTime)
		{
			return false;
		}
		switch (vehicleLocalData.Access)
		{
		case VehicleAccess.Fraction:
			if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false))
			{
				return false;
			}
			RespawnFractionCar(vehicle);
			return true;
		case VehicleAccess.Personal:
		{
			string numberPlate2 = vehicleLocalData.NumberPlate;
			if (string.IsNullOrEmpty(numberPlate2))
			{
				return false;
			}
			NeptuneEvo.VehicleData.Models.VehicleData? vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(numberPlate2);
			string text = vehicleToNumberCached?.Model;
			int num = vehicleToNumberCached?.HomeId ?? 0;
			int num2 = vehicleToNumberCached?.OwnerUuid ?? 0;
			if (vehicleToNumberCached == null)
			{
				if (!VehicleManager.TryGetVehicleMeta(numberPlate2, out VehicleMeta meta) || meta == null)
				{
					if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate2))
					{
						string hopNumber = numberPlate2;
						ExtVehicle hopVehicle = vehicle;
						Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
							Trigger.SetMainTask(() =>
							{
								TryRespawnUnoccupiedVehicle(hopVehicle);
							}, "TryRespawnUnoccupiedVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 642);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryRespawnUnoccupiedVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 639);
						return false;
					}
					return false;
				}
				text = meta.Model;
				num = meta.HomeId;
				num2 = meta.OwnerUuid;
			}
			if (!AirAutoRoom.isAirCar(text ?? ""))
			{
				House house;
				if (num > 0)
				{
					house = HouseManager.GetHouseById(num);
				}
				else
				{
					house = ((num2 > 0) ? HouseManager.GetOwnedHouses(num2).FirstOrDefault() : null);
				}
				if (house == null)
				{
					return false;
				}
				Garage garageData = house.GetGarageData();
				if (garageData == null)
				{
					return false;
				}
				if (garageData.Type != -1)
				{
					garageData.SendVehicleIntoGarage(numberPlate2);
				}
				else
				{
					garageData.DeleteCar(numberPlate2);
					garageData.GetVehicleFromGarage(numberPlate2);
				}
			}
			else
			{
				ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, numberPlate2);
				if (vehicleToNumber != null)
				{
					VehicleStreaming.DeleteVehicle(vehicleToNumber);
				}
			}
			return true;
		}
		case VehicleAccess.Organization:
		{
			if (Ticket.IsVehicleTickets(vehicleLocalData.NumberPlate, VehicleTicketType.Organization))
			{
				return false;
			}
			int fraction = vehicleLocalData.Fraction;
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(fraction);
			if (organizationData == null)
			{
				return false;
			}
			int petrol = vehicleLocalData.Petrol;
			float dirt = 0f;
			VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
			if (vehicleLocalStateData != null)
			{
				dirt = vehicleLocalStateData.Dirt;
			}
			VehicleStreaming.DeleteVehicle(vehicle);
			if (!organizationData.Vehicles.TryGetValue(vehicleLocalData.NumberPlate, out OrganizationVehicleData value) || value == null)
			{
				return false;
			}
			if (value.garageId < 0 || value.garageId >= 15)
			{
				Log.Write($"[RespawnAllUnoccupiedVehicles]: Invalid garageId {value.garageId} for vehicle {vehicleLocalData.NumberPlate}");
				return false;
			}
			uint hashKey = NAPI.Util.GetHashKey(value.model);
			Vector3 pos = NeptuneEvo.Organizations.Manager.GaragePositions[value.garageId];
			float rot = NeptuneEvo.Organizations.Manager.GarageRotations[value.garageId];
			string numberPlate = vehicleLocalData.NumberPlate;
			int dimension = NeptuneEvo.Organizations.Manager.DefaultDimension + fraction;
			int fr = fraction;
			int rank = value.rank;
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(hashKey, pos, rot, 0, 0, numberPlate, byte.MaxValue, locked: true, engine: false, (uint)dimension, petrol, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, fr, -1, JobsId.None, dirt, rank);
			if (extVehicle == null)
			{
				return false;
			}
			if (value.customization != null)
			{
				VehicleManager.OrgApplyCustomization(extVehicle, value.customization);
			}
			VehicleStreaming.SetVehiclePetrol(extVehicle, 100);
			return true;
		}
		default:
			return false;
		}
	}

	public static void Containers(bool state)
	{
		try
		{
			if (state)
			{
				NeptuneEvo.Businesses.Containers.Manager.TryStart();
			}
		}
		catch (Exception ex)
		{
			Log.Write("Containers Exception: " + ex.ToString());
		}
	}

	public static void SendKillLog(ExtPlayer player, ExtPlayer? killer, ExtPlayer? victim, uint weapon, bool isHeadshot = false)
	{
		int num = ((killer != null) ? killer.Id : (-1));
		int num2 = ((victim != null) ? victim.Id : (-1));
		string a = ((killer != null) ? $"{killer.Name}({num})" : "");
		string a2 = ((victim != null) ? $"{victim.Name}({num2})" : "");
		ClientEvents.hud_kill(player, num, num2, weapon.ToString(), a, a2, isHeadshot);
	}

	public static void sendTraceCoins(ExtPlayer player, ExtPlayer? target, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givetcoins"))
			{
				return;
			}
			if (amount < 1 || amount > 100000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выдать можно минимум 1 TC и максимум {100000:N0} TC.", 3000);
			}
			else if (!(target == null) && target.GetAccountData() != null && target.IsCharacterData())
			{
				string targetName = target.Name;
				string adminName = player.Name;
				int? adminUuid = player.GetCharacterData()?.UUID;
				int? targetUuid = target.GetCharacterData()?.UUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!(await UpdateData.TraceCoinsTryApplyAsync(target, amount, "Отправка TC", immediateSave: true).ConfigureAwait(continueOnCapturedContext: false)).Item1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать TC (баланс не изменён).", 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TCOutcome, targetName, amount), 3000);
						GameLog.Admin(adminUuid, $"givetcoins({amount})", targetUuid);
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, LangFunc.GetText(LangType.Ru, DataName.TCIncome, amount, adminName), ServerTime.NowMsk);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "sendTraceCoins", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 767) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendTraceCoins Exception: " + ex.ToString());
		}
	}

	public static void sendRubleCoins(ExtPlayer player, ExtPlayer? target, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "giveruble"))
			{
				return;
			}
			if (amount < 1 || amount > 25000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выдать можно минимум 1 RUB и максимум {25000:N0} RUB.", 3000);
				return;
			}
			AccountData accountData = target.GetAccountData();
			if (accountData != null && target.IsCharacterData())
			{
				if (accountData.RubleCoins + amount < 0)
				{
					amount = 0;
				}
				UpdateData.RubleCoins(target, amount, "Отправка RUB");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы отправили {target.Name} {amount} RUB", 3000);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"giveruble({amount})", target.GetCharacterData()?.UUID);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, $"Вы получили {amount} RUB от {player.Name}", ServerTime.NowMsk);
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendRubleCoins Exception: " + ex.ToString());
		}
	}

	public static void OffGiveRuble(ExtPlayer player, string name, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "offgiveruble"))
			{
				return;
			}
			if (amount < 1 || amount > 25000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Выдать можно минимум 1 RUB и максимум {25000:N0} RUB.", 3000);
				return;
			}
			name = name.ToLower();
			ExtPlayer playerToLogin = NeptuneEvo.Accounts.Repository.GetPlayerToLogin(name);
			if (playerToLogin != null)
			{
				sendRubleCoins(player, playerToLogin, amount);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offgiveruble был заменён на giveruble", 3000);
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно выдали {amount} RUB игроку с логином {name}", 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					TraceCoinsAdjustResult item = (await Money.TryAdjustRubleCoinsByLoginAsync(name, amount, "admin_offgiveruble")).Item1;
					if (item != TraceCoinsAdjustResult.Ok)
					{
						Log.Write($"offgiveruble fail login={name} amount={amount} result={item}");
					}
				}
				catch (Exception arg)
				{
					Log.Write($"offgiveruble Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OffGiveRuble", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 832) != TaskQueueAdmitResult.Accepted && playerToLogin != null)
			{
				Notify.Send(playerToLogin, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			GameLog.Admin(player.GetCharacterData()?.UUID, $"offgiveruble({amount},{name})");
		}
		catch (Exception ex)
		{
			Log.Write("OffGiveRuble Exception: " + ex.ToString());
		}
	}

	public static async Task sendArmorSkin(ExtPlayer player, ExtPlayer? target, int skinId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "give_armor_skin") || target == null || !target.IsCharacterData() || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (skinId < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите номер из названия (как в «Скин №N»), начиная с 1.", 3000);
				return;
			}
			int catalogSkinId = skinId - 1;
			if (ArmorSkinVestSyntheticRegistry.IsSynthetic(catalogSkinId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот скин нельзя выдать вручную.", 3000);
				return;
			}
			if (!ArmorSkinCatalog.TryGetRow(catalogSkinId, characterData.Gender, out ArmorSkinRow row) || row == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Скин №{skinId} не найден для пола игрока.", 3000);
				return;
			}
			string rowTitle = (string.IsNullOrWhiteSpace(row.Title) ? $"№{skinId}" : row.Title);
			if (!ArmorSkinCatalog.IsPlayerFaction(row))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"«{rowTitle}» (каталог id {catalogSkinId}) — не гражданский скин, выдать нельзя.", 3000);
				return;
			}
			if (ArmorSkinCatalog.IsFreeStandardSkin(row))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "«" + rowTitle + "» — стандартный скин, и так доступен.", 3000);
				return;
			}
			if (characterData.ArmorSkinUnlockIds != null && characterData.ArmorSkinUnlockIds.Contains(catalogSkinId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У {target.Name} уже есть «{rowTitle}» (каталог id {catalogSkinId}).", 3000);
				return;
			}
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int? adminUuid = player.GetCharacterData()?.UUID;
			int targetPlayerId = target.Value;
			int targetGeneration = target.GetSessionData()?.SessionGeneration ?? 0;
			string targetName = target.Name;
			int targetUuid = characterData.UUID;
			bool unlocked = await ArmorSkinPlayerStore.UnlockIfNewAsync(targetUuid, characterData, catalogSkinId);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				try
				{
					if (!unlocked)
					{
						if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, $"Не удалось выдать «{rowTitle}» (каталог id {catalogSkinId}).", 3000);
						}
					}
					else
					{
						if (Trigger.TryGetPlayerGeneration(targetPlayerId, targetGeneration, out ExtPlayer player3))
						{
							CharacterData characterData2 = player3.GetCharacterData();
							if (characterData2 != null)
							{
								Notify.Send(player3, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили скин брони «" + rowTitle + "» от " + adminName + ".", 3000);
								NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player3, 101, "Вы получили скин брони «" + rowTitle + "» от " + adminName + ".", ServerTime.NowMsk);
								ArmorSkinRemote.RefreshOpenCatalog(player3, characterData2);
							}
						}
						if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player4))
						{
							Notify.Send(player4, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали {targetName} «{rowTitle}» (№{skinId}, каталог id {catalogSkinId}).", 3000);
						}
						GameLog.Admin(adminUuid, $"give_armor_skin(№{skinId},id{catalogSkinId})", targetUuid);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"sendArmorSkin (main thread) Exception: {arg}");
				}
			}, "sendArmorSkin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 921);
		}
		catch (Exception ex)
		{
			Log.Write("sendArmorSkin Exception: " + ex.ToString());
		}
	}

	public static void giveFractionServiceArmor(ExtPlayer player, ExtPlayer? target, int fractionId, bool heavy)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "give_frac_armor") || target == null || !target.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (heavy)
			{
				if (!BodyArmorCatalog.FractionCanCraftHeavyService(fractionId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Тяжёлый служебный бронежилет для этой фракции недоступен (id из enum Fractions).", 4000);
					return;
				}
				int num = 100;
				string itemData = BodyArmorSerial.ForFractionWarehouse(fractionId, num, num);
				if (NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData2.UUID}", "inventory", ItemId.BodyArmorHeavyService, 1, itemData) == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет места в инвентаре.", 3000);
					return;
				}
			}
			else
			{
				if (!BodyArmorCatalog.FractionCanCraftLightService(fractionId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лёгкий служебный бронежилет для этой фракции недоступен (id из enum Fractions).", 4000);
					return;
				}
				int num2 = 50;
				string itemData2 = BodyArmorSerial.ForFractionWarehouse(fractionId, num2, num2);
				if (NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData2.UUID}", "inventory", ItemId.BodyArmorLightService, 1, itemData2) == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет места в инвентаре.", 3000);
					return;
				}
			}
			string text = (heavy ? "тяжёлый" : "лёгкий");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выдали {target.Name} {text} служебный бронежилет (фракция {fractionId}).", 4000);
			Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Администратор выдал вам " + text + " служебный бронежилет.", 4000);
			AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал {text} служебный бронёк fractionId={fractionId} игроку {target.Name} ({target.Value})");
			GameLog.Admin(characterData.UUID, string.Format("give_frac_armor(frac{0},{1})", fractionId, heavy ? "H" : "L"), characterData2.UUID);
		}
		catch (Exception arg)
		{
			Log.Write($"giveFractionServiceArmor Exception: {arg}");
		}
	}

	public static void stopServer(ExtPlayer sender, string reason = "Происходит плановая перезагрузка сервера!")
	{
		try
		{
			if (CommandsAccess.CanUseCmd(sender, "restart"))
			{
				stopServer(sender.Name ?? "", reason);
			}
		}
		catch (Exception ex)
		{
			Log.Write("stopServer Exception: " + ex.ToString());
		}
	}

	public static void SaveServer()
	{
		if (IsServerStoping)
		{
			return;
		}
		if (Interlocked.CompareExchange(ref _saveServerRunning, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _saveServerRerun, 1);
			return;
		}
		try
		{
			if (Thread.CurrentThread.Name != "Main")
			{
				Interlocked.Exchange(ref _saveServerRunning, 0);
				Trigger.SetMainTask(SaveServer, "SaveServer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 1040);
				return;
			}
			_saveSnapshotPlayers = Main.CapturePeriodicCharacters().Players.ToList();
			_saveSnapshotPlayerCursor = 0;
			_saveSnapshotCollected = new List<(CharacterSaveSnapshot, AccountSaveSnapshot, long)>();
			_saveSnapshotVehicles = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Cast<Vehicle>().ToList();
			_saveSnapshotVehicleCursor = 0;
			DrainSaveServerSnapshot();
		}
		catch (Exception ex)
		{
			Interlocked.Exchange(ref _saveServerRunning, 0);
			Log.Write("saveDatabase Exception: " + ex.ToString());
		}
	}

	private static void DrainSaveServerSnapshot()
	{
		bool flag = false;
		try
		{
			List<ExtPlayer> saveSnapshotPlayers = _saveSnapshotPlayers;
			List<(CharacterSaveSnapshot, AccountSaveSnapshot, long)> saveSnapshotCollected = _saveSnapshotCollected;
			if (saveSnapshotPlayers != null && saveSnapshotCollected != null && _saveSnapshotPlayerCursor < saveSnapshotPlayers.Count)
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				int num = Math.Min(_saveSnapshotPlayerCursor + 40, saveSnapshotPlayers.Count);
				while (_saveSnapshotPlayerCursor < num && stopwatch.ElapsedMilliseconds < 2)
				{
					ExtPlayer player = saveSnapshotPlayers[_saveSnapshotPlayerCursor];
					try
					{
						SessionData sessionData = player.GetSessionData();
						CharacterData characterData = player.GetCharacterData();
						if (sessionData != null && sessionData.IsConnect && characterData != null && characterData.UUID > 0)
						{
							player.SavePlayerPosition();
							NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, characterData.Armor);
							long item = PlayerSaveCoordinator.Begin(characterData.UUID);
							CharacterSaveSnapshot characterSaveSnapshot = NeptuneEvo.Character.Save.Repository.Capture(player);
							if (characterSaveSnapshot != null)
							{
								AccountSaveSnapshot item2 = NeptuneEvo.Accounts.Save.Repository.Capture(player);
								saveSnapshotCollected.Add((characterSaveSnapshot, item2, item));
							}
						}
					}
					catch (Exception arg)
					{
						Log.Write($"SaveServer player snapshot Exception: {arg}");
					}
					_saveSnapshotPlayerCursor++;
				}
				if (_saveSnapshotPlayerCursor < saveSnapshotPlayers.Count)
				{
					flag = true;
					return;
				}
			}
			List<Vehicle> saveSnapshotVehicles = _saveSnapshotVehicles;
			if (saveSnapshotVehicles != null && _saveSnapshotVehicleCursor < saveSnapshotVehicles.Count)
			{
				int num2 = Math.Min(_saveSnapshotVehicleCursor + 40, saveSnapshotVehicles.Count);
				while (_saveSnapshotVehicleCursor < num2)
				{
					try
					{
						ExtVehicle extVehicle = ExtVehicle.FromVehicle(saveSnapshotVehicles[_saveSnapshotVehicleCursor]);
						if (!(extVehicle == null))
						{
							VehicleLocalData vehicleLocalData = extVehicle.VehicleLocalData;
							if (vehicleLocalData != null && (vehicleLocalData.Access == VehicleAccess.Garage || vehicleLocalData.Access == VehicleAccess.Personal))
							{
								extVehicle.SavePosition();
							}
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"SaveServer vehicle snapshot Exception: {arg2}");
					}
					_saveSnapshotVehicleCursor++;
				}
				if (_saveSnapshotVehicleCursor < saveSnapshotVehicles.Count)
				{
					flag = true;
					return;
				}
			}
			List<(CharacterSaveSnapshot Character, AccountSaveSnapshot? Account, long Generation)> playersToSave = _saveSnapshotCollected ?? new List<(CharacterSaveSnapshot, AccountSaveSnapshot, long)>();
			_saveSnapshotPlayers = null;
			_saveSnapshotCollected = null;
			_saveSnapshotVehicles = null;
			_saveSnapshotPlayerCursor = 0;
			_saveSnapshotVehicleCursor = 0;
			List<string> spawnedPersonalNumbers = new List<string>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Personal, out ConcurrentDictionary<string, ExtVehicle> value))
			{
				foreach (string key in value.Keys)
				{
					if (hashSet.Add(key))
					{
						spawnedPersonalNumbers.Add(key);
					}
				}
			}
			if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Garage, out ConcurrentDictionary<string, ExtVehicle> value2))
			{
				foreach (string key2 in value2.Keys)
				{
					if (hashSet.Add(key2))
					{
						spawnedPersonalNumbers.Add(key2);
					}
				}
			}
			if (Trigger.SetDurabilityTask(async (CancellationToken ct) =>
			{
				List<Exception> saveFailures;
				try
				{
					Log.Write("Saving Database...");
					saveFailures = new List<Exception>();
					using SemaphoreSlim gate = new SemaphoreSlim(8);
					Task[] array = new Task[playersToSave.Count];
					for (int i = 0; i < playersToSave.Count; i++)
					{
						(CharacterSaveSnapshot, AccountSaveSnapshot, long) tuple = playersToSave[i];
						array[i] = SaveServerPlayerAsync(gate, tuple.Item1, tuple.Item2, tuple.Item3, ct);
					}
					try
					{
						await Task.WhenAll(array).ConfigureAwait(continueOnCapturedContext: false);
						Log.Write("Players and Accounts has been saved to DB");
					}
					catch (OperationCanceledException) when (ct.IsCancellationRequested)
					{
						throw;
					}
					catch (Exception innerException)
					{
						saveFailures.Add(new InvalidOperationException("autosave stage=players", innerException));
					}
					ServerBD db = ServerDb.OpenMain();
					try
					{
						foreach (string number in spawnedPersonalNumbers)
						{
							await SaveStageAsync("vehicle", () => VehicleManager.SaveSql(db, number));
						}
						await SaveStageAsync("vehicles", () => VehicleManager.FlushDirtyVehicles(db));
						VehicleManager.EvictColdVehicles();
						Log.Write("Vehicles has been saved to DB");
						await SaveStageAsync("organizations", () => NeptuneEvo.Organizations.Manager.SaveOrganizations(db));
						foreach (House house in HouseManager.DirtyHouses.Values.ToList())
						{
							await SaveStageAsync("house", () => house.Save(db));
						}
						foreach (Garage garage in GarageManager.DirtyGarages.Values.ToList())
						{
							await SaveStageAsync("garage", () => garage.Save(db));
						}
						await SaveStageAsync("fraction_stocks", () => Stocks.SaveFractions(db));
						await SaveStageAsync("weapons", () => WeaponRepository.SaveWeaponsDB());
						await SaveStageAsync("alcohol", () => AlcoFabrication.SaveAlco());
						await SaveStageAsync("doors", () => Main.SaveDoorsControl(db));
						await SaveStageAsync("tinder", () => NeptuneEvo.Players.Phone.Tinder.Repository.Saves(db));
						await SaveStageAsync("marketplace", () => NeptuneEvo.Businesses.MarketPlace.Manager.Save());
						await Ban.Delete();
						Main.GetStats();
						if (saveFailures.Count > 0)
						{
							throw new AggregateException("Server autosave incomplete", saveFailures);
						}
						Log.Write("Database was saved");
					}
					finally
					{
						if (db != null)
						{
							await db.DisposeAsync();
						}
					}
				}
				catch (Exception ex3)
				{
					Log.Write("saveDatabase Exception: " + ex3.ToString());
				}
				finally
				{
					Interlocked.Exchange(ref _saveServerRunning, 0);
					if (Interlocked.Exchange(ref _saveServerRerun, 0) != 0 && !IsServerStoping)
					{
						Trigger.SetMainTask(SaveServer, "DrainSaveServerSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 1216);
					}
				}
				async Task SaveStageAsync(string stage, Func<Task> save)
				{
					try
					{
						await save().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (OperationCanceledException) when (ct.IsCancellationRequested)
					{
						throw;
					}
					catch (Exception innerException2)
					{
						saveFailures.Add(new InvalidOperationException("autosave stage=" + stage, innerException2));
					}
				}
			}, "admin.saveServer.persist", -1, default, 0, TaskQueueWorkPolicy.MustRun, "DrainSaveServerSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 1154) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Admin SetDurabilityTask admit rejected");
				Interlocked.Exchange(ref _saveServerRunning, 0);
			}
		}
		catch (Exception ex)
		{
			_saveSnapshotPlayers = null;
			_saveSnapshotCollected = null;
			_saveSnapshotVehicles = null;
			Interlocked.Exchange(ref _saveServerRunning, 0);
			Log.Write("saveDatabase Exception: " + ex.ToString());
			flag = false;
		}
		finally
		{
			if (flag)
			{
				MainThreadDispatcher.EnqueueBackground("admin.saveServer.drain", DrainSaveServerSnapshot, "admin.saveServer.drain");
			}
		}
	}

	private static async Task SaveServerPlayerAsync(SemaphoreSlim gate, CharacterSaveSnapshot character, AccountSaveSnapshot? account, long generation, CancellationToken cancellationToken)
	{
		PlayerSaveResult playerSaveResult = await PlayerSaveCoordinator.RunAsync(character.Uuid, generation, async (CancellationToken ct) =>
		{
			await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				ServerBD db = ServerDb.OpenMain();
				try
				{
					await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
					{
						if (account != null)
						{
							await DonateSlotSaveFence.PreserveAsync(db, account.AccountId, new int[3] { account.Character1, account.Character2, account.Character3 }, token).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (await NeptuneEvo.Character.Save.Repository.IsSnapshotCurrentAsync(db, character, token).ConfigureAwait(continueOnCapturedContext: false))
						{
							if (account != null)
							{
								await NeptuneEvo.Accounts.Save.Repository.SaveSql(db, account).ConfigureAwait(continueOnCapturedContext: false);
							}
							await NeptuneEvo.Character.Save.Repository.SaveSql(db, character).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					if (db != null)
					{
						await db.DisposeAsync();
					}
				}
			}
			finally
			{
				gate.Release();
			}
		}, cancellationToken, 30000, null, null, 0).ConfigureAwait(continueOnCapturedContext: false);
		if (playerSaveResult != PlayerSaveResult.Saved && playerSaveResult != PlayerSaveResult.Superseded)
		{
			throw new InvalidOperationException($"Player autosave failed uuid={character.Uuid} result={playerSaveResult}");
		}
	}

	public static void stopServer(string Admin = "server", string reason = "Происходит плановая перезагрузка сервера!")
	{
		if (Interlocked.Exchange(ref _serverShutdownStarted, 1) != 0)
		{
			return;
		}
		List<ExtPlayer> playersSnapshot;
		List<int> onlineUuids;
		int disconnectCaptureFailures;
		try
		{
			Log.Write("Force saving database...", nLog.Type.Warn);
			ArmServerStop();
			NeptuneEvo.AdminDuty.Repository.CloseAllOnlineDutySessions();
			GameLog.Admin(null, "stopServer(" + reason + ")");
			Log.Write("Force kicking players...", nLog.Type.Warn);
			playersSnapshot = new List<ExtPlayer>();
			onlineUuids = new List<int>();
			disconnectCaptureFailures = 0;
			if (Thread.CurrentThread.Name == "Main")
			{
				SendRestartAndKick();
			}
			else
			{
				Trigger.SetMainTask(SendRestartAndKick, "stopServer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 1763);
			}
		}
		catch (Exception ex)
		{
			Log.Write("stopServer Exception: " + ex.ToString());
		}
		void SendRestartAndKick()
		{
			playersSnapshot = Entities.Players.All.Cast<ExtPlayer>().ToList();
			foreach (ExtPlayer item in playersSnapshot)
			{
				try
				{
					ClientEvent.EventSync(item, "restart", reason);
				}
				catch (Exception arg)
				{
					Log.Write($"stopServer restart ui Exception: {arg}");
				}
			}
			foreach (ExtPlayer item2 in playersSnapshot)
			{
				try
				{
					int num = item2.GetCharacterData()?.UUID ?? 0;
					long num2 = item2.GetAccountData()?.AccountId ?? 0;
					if (num > 0)
					{
						onlineUuids.Add(num);
					}
					if (!NeptuneEvo.Players.Disconnect.Repository.OnPlayerDisconnect(item2, DisconnectionType.Kicked, reason, isSave: true, isRestart: true) && (num > 0 || num2 > 0))
					{
						disconnectCaptureFailures++;
					}
				}
				catch (Exception arg2)
				{
					disconnectCaptureFailures++;
					Log.Write($"stopServer kick Exception: {arg2}");
				}
			}
			Task.Run(async () =>
			{
				using (SqlExecutionScope.Enter(CancellationToken.None))
				{
					Stopwatch totalSw = Stopwatch.StartNew();
					List<string> incomplete = new List<string>();
					if (disconnectCaptureFailures > 0)
					{
						incomplete.Add("player_capture");
					}
					long durabilityMs = 0L;
					long bankMs = 0L;
					long moneyMs = 0L;
					long pendingMs = 0L;
					long profilesMs = 0L;
					long playersMs = 0L;
					long vehiclesMs = 0L;
					long bizMs = 0L;
					long atmMs = 0L;
					long housesMs = 0L;
					long orgsMs = 0L;
					long itemsMs = 0L;
					long membersMs = 0L;
					long phoneMs = 0L;
					long gameLogMs = 0L;
					try
					{
						Log.Write($"[{totalSw.Elapsed}] All players has kicked!", nLog.Type.Success);
						long kickMs = totalSw.ElapsedMilliseconds;
						ServerBD db = ServerDb.OpenMain();
						Stopwatch economySw;
						Stopwatch worldSw;
						long worldDeadlineMs;
						try
						{
							bool economyOk = true;
							economySw = Stopwatch.StartNew();
							try
							{
								long num3 = EconomyRemainingMs();
								bool flag = num3 < 1;
								if (!flag)
								{
									flag = !(await WorkerLifecycle.DrainAsync(TimeSpan.FromMilliseconds((double)num3)).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									throw new TimeoutException("database background workers still running");
								}
							}
							catch (Exception arg3)
							{
								economyOk = false;
								incomplete.Add("databaseWorkers");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer database worker drain failed: {arg3}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								if (EconomyRemainingMs() < 1)
								{
									throw new TimeoutException("shutdown durability budget exhausted");
								}
								if (!(await DrainCharacterWorkAsync((TimeSpan timeout) => DurableDisconnectSave.DrainAllAsync(timeout)).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new TimeoutException("shutdown durability incomplete " + DurableDisconnectSave.FormatMetrics());
								}
								durabilityMs = economySw.ElapsedMilliseconds - t0;
								playersMs = durabilityMs;
								Log.Write($"[{totalSw.Elapsed}] Durability drained!", nLog.Type.Success);
							}
							catch (Exception arg4)
							{
								economyOk = false;
								incomplete.Add("durability");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer durability drain failed: {arg4}", nLog.Type.Error);
							}
							try
							{
								if (EconomyRemainingMs() < 1)
								{
									throw new TimeoutException("shutdown durable operations budget exhausted");
								}
								if (!(await DrainCharacterWorkAsync((TimeSpan timeout) => DurableWorkRegistry.DrainAllAsync(timeout)).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new TimeoutException("shutdown durable operations incomplete " + DurableWorkRegistry.FormatMetrics());
								}
							}
							catch (Exception arg5)
							{
								economyOk = false;
								incomplete.Add("durableOperations");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer durable operations drain failed: {arg5}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								long num4 = EconomyRemainingMs();
								if (num4 < 1)
								{
									throw new TimeoutException("shutdown bank flush budget exhausted");
								}
								await NeptuneEvo.MoneySystem.Bank.SaveAllPendingForShutdownAsync(db, num4);
								await NeptuneEvo.Database.Models.Bank.FlushDeletionsAsync(db).ConfigureAwait(continueOnCapturedContext: false);
								bankMs = economySw.ElapsedMilliseconds - t0;
								Log.Write($"[{totalSw.Elapsed}] All banks saved!", nLog.Type.Success);
							}
							catch (Exception arg6)
							{
								economyOk = false;
								incomplete.Add("bank");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer bank flush failed: {arg6}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								long num5 = EconomyRemainingMs();
								if (num5 < 1)
								{
									throw new TimeoutException("shutdown money flush budget exhausted");
								}
								await Money.FlushOnlineCharactersForShutdownAsync(onlineUuids, num5);
								moneyMs = economySw.ElapsedMilliseconds - t0;
								Log.Write($"[{totalSw.Elapsed}] All money saved!", nLog.Type.Success);
							}
							catch (Exception arg7)
							{
								economyOk = false;
								incomplete.Add("money");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer money flush failed: {arg7}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								long num6 = EconomyRemainingMs();
								if (num6 < 1)
								{
									throw new TimeoutException("shutdown inventory drain budget exhausted");
								}
								if (!(await SlotRepairBatch.DrainAllAsync(TimeSpan.FromMilliseconds((double)num6)).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new TimeoutException("shutdown slot repair drain incomplete " + SlotRepairBatch.FormatMetrics());
								}
								long num7 = EconomyRemainingMs();
								if (num7 < 1)
								{
									throw new TimeoutException("shutdown inventory channel budget exhausted");
								}
								InventoryWriteChannel.StopAndDrain(TimeSpan.FromMilliseconds((double)num7));
								long num8 = EconomyRemainingMs();
								if (num8 < 1)
								{
									throw new TimeoutException("shutdown inventory wait budget exhausted");
								}
								await InventoryWriteChannel.WaitEmptyAsync(TimeSpan.FromMilliseconds((double)num8));
								if (InventoryWriteChannel.Depth > 0)
								{
									throw new TimeoutException($"shutdown inventory drain incomplete depth={InventoryWriteChannel.Depth}");
								}
								pendingMs = economySw.ElapsedMilliseconds - t0;
								Log.Write($"[{totalSw.Elapsed}] Inventory channel drained!", nLog.Type.Success);
							}
							catch (Exception arg8)
							{
								economyOk = false;
								incomplete.Add("pendingItems");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer inventory drain failed: {arg8}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								long num9 = EconomyRemainingMs();
								if (num9 < 1)
								{
									throw new TimeoutException("shutdown economy effects budget exhausted");
								}
								await EconomyEffects.FlushForShutdownAsync(TimeSpan.FromMilliseconds((double)num9)).ConfigureAwait(continueOnCapturedContext: false);
								Log.Write($"[{totalSw.Elapsed}] Economy effects drained! ({economySw.ElapsedMilliseconds - t0}ms)", nLog.Type.Success);
							}
							catch (Exception arg9)
							{
								economyOk = false;
								incomplete.Add("economyEffects");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer economy effects flush failed: {arg9}", nLog.Type.Error);
							}
							try
							{
								long t0 = economySw.ElapsedMilliseconds;
								long num10 = EconomyRemainingMs();
								if (num10 < 1)
								{
									throw new TimeoutException("shutdown market profile flush budget exhausted");
								}
								MarketProfileFlushResult marketProfileFlushResult = await MarketProfilePersistenceQueue.StopAndDrainAsync((int)((num10 > int.MaxValue) ? int.MaxValue : num10)).ConfigureAwait(continueOnCapturedContext: false);
								if (marketProfileFlushResult != MarketProfileFlushResult.Completed)
								{
									throw new TimeoutException($"shutdown market profile flush incomplete result={marketProfileFlushResult}");
								}
								profilesMs = economySw.ElapsedMilliseconds - t0;
								Log.Write($"[{totalSw.Elapsed}] Market profiles flushed!", nLog.Type.Success);
							}
							catch (Exception arg10)
							{
								economyOk = false;
								incomplete.Add("marketProfiles");
								AllowCleanShutdownMarker = false;
								MarketProfilePersistenceQueue.Stop();
								Log.Write($"stopServer market profile flush failed: {arg10}", nLog.Type.Error);
							}
							if (economyOk)
							{
								try
								{
									long num11 = EconomyRemainingMs();
									if (num11 < 1)
									{
										throw new TimeoutException("shutdown bank dirty reflush budget exhausted");
									}
									await NeptuneEvo.MoneySystem.Bank.SaveAllPendingForShutdownAsync(db, num11);
									if (NeptuneEvo.MoneySystem.Bank.HasPendingDirtyAccounts)
									{
										throw new InvalidOperationException("shutdown bank dirty accounts remain after reflush");
									}
								}
								catch (Exception arg11)
								{
									economyOk = false;
									incomplete.Add("bank");
									AllowCleanShutdownMarker = false;
									Log.Write($"stopServer bank dirty reflush failed: {arg11}", nLog.Type.Error);
								}
							}
							try
							{
								if (EconomyRemainingMs() < 1)
								{
									throw new TimeoutException("shutdown taskqueue budget exhausted");
								}
								if (!(await DrainCharacterWorkAsync((TimeSpan timeout) => TaskQueue.DrainAsync(timeout, default, closeDurabilityAdmission: false)).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new TimeoutException("shutdown taskqueue incomplete " + TaskQueue.FormatLaneSummary());
								}
								bool flag = EconomyRemainingMs() < 1;
								if (!flag)
								{
									flag = !(await DrainCharacterWorkAsync((TimeSpan timeout) => DurableWorkRegistry.DrainAllAsync(timeout)).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									throw new TimeoutException("shutdown late durable operations incomplete " + DurableWorkRegistry.FormatMetrics());
								}
								flag = EconomyRemainingMs() < 1;
								if (!flag)
								{
									flag = !(await DrainCharacterWorkAsync((TimeSpan timeout) => TaskQueue.DrainAsync(timeout)).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									throw new TimeoutException("shutdown final taskqueue drain incomplete " + TaskQueue.FormatLaneSummary());
								}
								flag = EconomyRemainingMs() < 1;
								if (!flag)
								{
									flag = !(await DrainCharacterWorkAsync((TimeSpan _) => Task.FromResult(result: true)).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									throw new TimeoutException($"shutdown character operations incomplete projections={PlayerSaveCoordinator.ProjectionPendingCount} inFlight={PlayerSaveCoordinator.ProjectionInFlightCount} weddings={Wedding.PendingOperationCount} pledges={NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount}");
								}
							}
							catch (Exception arg12)
							{
								economyOk = false;
								incomplete.Add("taskqueue");
								AllowCleanShutdownMarker = false;
								Log.Write($"stopServer taskqueue drain failed: {arg12}", nLog.Type.Error);
							}
							worldSw = Stopwatch.StartNew();
							worldDeadlineMs = 20000L;
							CancellationTokenSource worldCancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds((double)worldDeadlineMs));
							try
							{
								using (SqlExecutionScope.Enter(worldCancellation.Token))
								{
									await SaveWorldStageAsync("email", () => NeptuneEvo.Accounts.Email.Repository.VerificationsDelete());
									await SaveWorldStageAsync("vehicles", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
										if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Personal, out ConcurrentDictionary<string, ExtVehicle> value))
										{
											foreach (string key in value.Keys)
											{
												hashSet.Add(key);
											}
										}
										if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(VehicleAccess.Garage, out ConcurrentDictionary<string, ExtVehicle> value2))
										{
											foreach (string key2 in value2.Keys)
											{
												hashSet.Add(key2);
											}
										}
										foreach (string item3 in hashSet)
										{
											VehicleManager.MarkVehicleDirty(item3);
											await VehicleManager.SaveSql(db, item3);
										}
										await VehicleManager.FlushDirtyVehicles(db);
										if (!VehicleManager.DirtyVehicles.IsEmpty)
										{
											incomplete.Add("vehicles");
										}
										vehiclesMs = worldSw.ElapsedMilliseconds - t1;
										Log.Write($"[{totalSw.Elapsed}] Vehicles saved!", nLog.Type.Success);
									});
									await SaveWorldStageAsync("business", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										BusinessManager.SavingBusiness();
										await NeptuneEvo.Database.Models.Business.FlushAsync(db);
										if (NeptuneEvo.Database.Models.Business.HasPending)
										{
											incomplete.Add("business");
										}
										bizMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("atm", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										NeptuneEvo.Atms.Repository.MarkAllSave();
										await Atm.FlushAsync(db, worldCancellation.Token);
										if (NeptuneEvo.Atms.History.Repository.IsCountInsertHistory() || NeptuneEvo.Atms.Repository.AtmById.Values.Any((AtmData atm) => atm.IsSave))
										{
											incomplete.Add("atm");
										}
										atmMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("houses", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										HouseManager.SavingHouses(isRestart: true);
										await NeptuneEvo.Database.Models.Houses.FlushAsync(db);
										if (!HouseManager.DirtyHouses.IsEmpty || !GarageManager.DirtyGarages.IsEmpty || HouseManager.Houses.Any((House h) => h.IsFurnitureSave))
										{
											incomplete.Add("houses");
										}
										housesMs = worldSw.ElapsedMilliseconds - t1;
									});
									if (WithinWorldDeadline("orgs"))
									{
										long t0 = worldSw.ElapsedMilliseconds;
										await SaveWorldStageAsync("departments", () =>
										{
											DepartmentPersistence.SaveAllLoaded();
											return Task.CompletedTask;
										});
										await SaveWorldStageAsync("organizations", () => NeptuneEvo.Organizations.Manager.SaveOrganizations(db));
										await SaveWorldStageAsync("fraction_stocks", () => Stocks.SaveFractions(db));
										await SaveWorldStageAsync("weapons", () => WeaponRepository.SaveWeaponsDB());
										await SaveWorldStageAsync("alcohol", () => AlcoFabrication.SaveAlco());
										await SaveWorldStageAsync("doors", () => Main.SaveDoorsControl(db));
										await SaveWorldStageAsync("tinder", () => NeptuneEvo.Players.Phone.Tinder.Repository.Saves(db));
										await SaveWorldStageAsync("marketplace", () => NeptuneEvo.Businesses.MarketPlace.Manager.Save());
										orgsMs = worldSw.ElapsedMilliseconds - t0;
									}
									await SaveWorldStageAsync("items", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										await Items.FlushAsync(db);
										itemsMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("members", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										await Members.FlushAsync(db);
										if (Members.HasPending)
										{
											incomplete.Add("members");
										}
										membersMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("phone", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										await SmsPersistence.FlushAsync(worldCancellation.Token);
										await Phone.FlushAsync(db, worldCancellation.Token);
										if (SmsPersistence.PendingCount > 0 || NeptuneEvo.Players.Phone.Messages.Repository.IsCountUpdateMessages())
										{
											incomplete.Add("phone");
											Log.Write($"shutdown has pending SMS writes={SmsPersistence.PendingCount} readUpdates={NeptuneEvo.Players.Phone.Messages.Repository.IsCountUpdateMessages()}", nLog.Type.Warn);
										}
										phoneMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("sql_snapshots", async () =>
									{
										try
										{
											await LatestSqlWrites.FlushAsync((int)Math.Max(1L, worldDeadlineMs - worldSw.ElapsedMilliseconds));
										}
										catch (OperationCanceledException)
										{
											incomplete.Add("sql_snapshots");
										}
										if (LatestSqlWrites.PendingCount > 0 && !incomplete.Contains("sql_snapshots"))
										{
											incomplete.Add("sql_snapshots");
										}
									});
									await SaveWorldStageAsync("gamelog", async () =>
									{
										long t1 = worldSw.ElapsedMilliseconds;
										await NeptuneEvo.Database.Models.GameLog.FlushAsync(worldCancellation.Token, int.MaxValue);
										if (GameLog.PendingSqlLogs > 0)
										{
											incomplete.Add("gamelog");
										}
										gameLogMs = worldSw.ElapsedMilliseconds - t1;
									});
									await SaveWorldStageAsync("fish_sell_quota", async () =>
									{
										await FishSellQuota.FlushAsync();
										if (FishSellQuota.PendingCount > 0)
										{
											incomplete.Add("fish_sell_quota");
										}
									});
									long elapsedMilliseconds = totalSw.ElapsedMilliseconds;
									Log.Write($"stopServer done kick={kickMs}ms durability={durabilityMs}ms bank={bankMs}ms money={moneyMs}ms pending={pendingMs}ms profiles={profilesMs}ms players={playersMs}ms vehicles={vehiclesMs}ms biz={bizMs}ms atm={atmMs}ms houses={housesMs}ms orgs={orgsMs}ms items={itemsMs}ms members={membersMs}ms phone={phoneMs}ms gamelog={gameLogMs}ms total={elapsedMilliseconds}ms economyOk={economyOk}", nLog.Type.Success);
									if (incomplete.Count > 0)
									{
										Log.Write("stopServer incomplete: " + string.Join(",", incomplete), nLog.Type.Warn);
									}
									AllowCleanShutdownMarker = economyOk && incomplete.Count == 0 && WorkerLifecycle.ActiveCount == 0 && PlayerSaveCoordinator.ProjectionPendingCount == 0 && PlayerSaveCoordinator.ProjectionInFlightCount == 0 && !PlayerSaveCoordinator.ProjectionRetryWorkerRunning && Wedding.PendingOperationCount == 0 && NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount == 0;
									Environment.Exit(0);
								}
							}
							finally
							{
								if (worldCancellation != null)
								{
									((IDisposable)worldCancellation).Dispose();
								}
							}
						}
						finally
						{
							if (db != null)
							{
								await db.DisposeAsync();
							}
						}
						async Task<bool> DrainCharacterWorkAsync(Func<TimeSpan, Task<bool>> drain)
						{
							long num12 = EconomyRemainingMs();
							if (num12 < 1)
							{
								return false;
							}
							TimeSpan timeSpan = TimeSpan.FromMilliseconds((double)num12);
							Task<bool> task = drain(timeSpan);
							Task<bool>[] array = new Task<bool>[3] { task, null, null };
							Task pendingWork = task;
							array[1] = Wedding.DrainOperationsAsync(timeSpan, default, pendingWork);
							pendingWork = task;
							array[2] = NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.DrainPledgeOperationsAsync(timeSpan, default, pendingWork);
							Task<bool[]> operations = Task.WhenAll(array);
							bool projections = await PlayerSaveCoordinator.DrainProjectionsAsync(timeSpan, default, operations).ConfigureAwait(continueOnCapturedContext: false);
							return (await operations.ConfigureAwait(continueOnCapturedContext: false)).All((bool completed) => completed) & projections;
						}
						long EconomyRemainingMs()
						{
							return Math.Max(0L, 10000 - economySw.ElapsedMilliseconds);
						}
						async Task SaveWorldStageAsync(string stage, Func<Task> save)
						{
							if (!WithinWorldDeadline(stage))
							{
								return;
							}
							try
							{
								await save().ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg14)
							{
								if (!incomplete.Contains(stage))
								{
									incomplete.Add(stage);
								}
								Log.Write($"stopServer {stage} save failed: {arg14}", nLog.Type.Error);
							}
						}
						bool WithinWorldDeadline(string stage)
						{
							if (worldSw.ElapsedMilliseconds < worldDeadlineMs)
							{
								return true;
							}
							incomplete.Add(stage);
							return false;
						}
					}
					catch (Exception arg13)
					{
						AllowCleanShutdownMarker = false;
						Log.Write($"stopServer shutdown task Exception: {arg13}", nLog.Type.Error);
						Environment.Exit(1);
					}
				}
			});
		}
	}

	public static void saveCoords(ExtPlayer player, string msg)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "save"))
			{
				return;
			}
			Vector3 vector = NAPI.Entity.GetEntityPosition(player);
			Vector3 entityRotation = NAPI.Entity.GetEntityRotation(player);
			if (NAPI.Player.IsPlayerInAnyVehicle(player) && player.Vehicle != null)
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle != null && extVehicle.Exists)
				{
					vector = NAPI.Entity.GetEntityPosition(extVehicle) + new Vector3(0.0, 0.0, 0.5);
					entityRotation = NAPI.Entity.GetEntityRotation(extVehicle);
				}
			}
			using (StreamWriter streamWriter = new StreamWriter("coords.txt", append: true, Encoding.UTF8))
			{
				streamWriter.Write($"{msg}: new Vector3({vector.X}, {vector.Y}, {vector.Z}), new Vector3({entityRotation.X}, {entityRotation.Y}, {entityRotation.Z})\r\n");
				streamWriter.Close();
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Координаты сохранены: " + msg, 3000);
		}
		catch (Exception ex)
		{
			Log.Write("saveCoords Exception: " + ex.ToString());
		}
	}

	public static void saveCamCoords(ExtPlayer player, string msg, float posX, float posY, float posZ, float rotX, float rotY, float rotZ, float camFov)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "savecam"))
			{
				using (StreamWriter streamWriter = new StreamWriter("savecams.txt", append: true, Encoding.UTF8))
				{
					streamWriter.Write($"{msg}: new Vector3({posX}, {posY}, {posZ}), new Vector3({rotX}, {rotY}, {rotZ}), fov: {camFov}\r\n");
					streamWriter.Close();
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Координаты камеры сохранены: " + msg, 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("saveCamCoords Exception: " + ex.ToString());
		}
	}

	public static void setPlayerAdminGroup(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setadmin"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				string text = AdminUuidActions.SetAdminByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID);
				if (text == "already_admin")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека уже есть админ. прав", 3000);
				}
				else if (text == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы Выдали админ. права игроку " + target.Name, 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("setPlayerAdminGroup Exception: " + ex.ToString());
		}
	}

	public static void OffdelPlayerAdminGroup(ExtPlayer player, string targetName)
	{
		try
		{
			if (!AdminTargetLookup.Prepare(player, targetName, "offdeladmin", (string resolved) =>
			{
				OffdelPlayerAdminGroup(player, resolved);
			}))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && Main.TryGetUuidByName(targetName, out var uuid))
				{
					string text = AdminUuidActions.DelAdminByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, uuid);
					string msg = text switch
					{
						"target_changed" => "Права цели изменились. Повторите команду", 
						"target_admin_rank" => "Нельзя снять администратора равного или более высокого уровня", 
						"target_is_self" => "Вы не можете забрать админ. права у себя", 
						"not_admin" => "У человека нет админ. прав", 
						null => "Вы забрали права администратора у " + targetName, 
						_ => "Не удалось снять администратора. Попробуйте ещё раз", 
					};
					Notify.Send(player, (text != null) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, msg, 5000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OffdelPlayerAdminGroup Exception: {arg}");
		}
	}

	public static void delPlayerAdminGroup(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "deladmin"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			string name = target.Name;
			Main.PlayerNames.TryAdd(characterData2.UUID, name);
			Main.PlayerUUIDs.TryAdd(name, characterData2.UUID);
			string text = AdminUuidActions.DelAdminByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID);
			switch (text)
			{
			case "target_is_self":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете забрать админ. права у себя", 3000);
				break;
			case "not_admin":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет админ. прав", 3000);
				break;
			case "target_admin_rank":
				Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался снять {name} ({target.Value}), который имеет выше уровень администратора.", 0);
				break;
			default:
				if (text == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы забрали права у администратора " + name, 3000);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("delPlayerAdminGroup Exception: " + ex.ToString());
		}
	}

	public static void setPlayerAdminRank(ExtPlayer player, ExtPlayer? target, int rank)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "arank"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			string text = AdminUuidActions.SetAdminRankByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID, rank);
			switch (text)
			{
			case "target_is_self":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете установить себе ранг", 3000);
				return;
			case "not_admin":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не является администратором!", 3000);
				return;
			case "target_admin_rank":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете изменить уровень прав у этого администратора", 3000);
				return;
			case "rank_invalid":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно выдать такой ранг", 3000);
				return;
			}
			if (text == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы выдали игроку {target.Name} {rank} уровень админ. прав", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("setPlayerAdminRank Exception: " + ex.ToString());
		}
	}

	public static void offSetPlayerAdminRank(ExtPlayer player, string targetName, int rank)
	{
		try
		{
			if (!AdminTargetLookup.Prepare(player, targetName, "offarank", (string resolved) =>
			{
				offSetPlayerAdminRank(player, resolved, rank);
			}))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && Main.TryGetUuidByName(targetName, out var uuid))
				{
					string text = AdminUuidActions.SetAdminRankByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, uuid, rank);
					string msg = text switch
					{
						"target_admin_rank" => "Нельзя изменить права администратора равного или более высокого уровня", 
						"target_is_self" => "Нельзя изменить свой уровень прав", 
						"rank_invalid" => "Невозможно выдать такой ранг", 
						"not_admin" => "Человек не является администратором", 
						null => $"Вы выдали игроку {targetName} {rank} уровень админ. прав", 
						_ => "Не удалось изменить права. Повторите команду", 
					};
					Notify.Send(player, (text != null) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, msg, 5000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"offSetPlayerAdminRank Exception: {arg}");
		}
	}

	public static void setPlayerPremium(ExtPlayer player, ExtPlayer? target, int rank, ushort days)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givevip"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (rank > 5 || rank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно выдать такой уровень премиум-статуса", 3000);
			}
			else if (days > 1095)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Максимальный срок для выдачи - 3 года (1095 дней)", 3000);
			}
			else if (target == null || !target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else
			{
				if (target == null)
				{
					return;
				}
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null)
				{
					PremiumTier premiumTier = MapAdminRankToTier(rank);
					string tierName = NeptuneEvo.Premium.Repository.GetTierName(premiumTier);
					if (rank == 0 || premiumTier == PremiumTier.None)
					{
						characterData2.PremiumTier = 0;
						characterData2.PremiumUntil = null;
						NeptuneEvo.Premium.Repository.ClearMaxSlotsCache(characterData2.UUID);
						NeptuneEvo.Premium.Repository.SyncClient(target);
						NeptuneEvo.Premium.Repository.SavePremium(target);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы сняли премиум-статус у " + target.Name, 3000);
						EventSys.SendCoolMsg(target, "Администрация", "Премиум статус", "Администратор " + player.Name + " снял ваш премиум-статус", "", 7000);
						AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) снял премиум-статус у {target.Name}.", 2, "#FFB833", highRankActionHide: true, 8);
					}
					else
					{
						NeptuneEvo.Premium.Repository.Grant(target, premiumTier, days);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы выдали {target.Name} {tierName} на {days} дн.", 3000);
						EventSys.SendCoolMsg(target, "Администрация", "Премиум статус", $"Администратор {player.Name} выдал вам {tierName} на {days} дн.", "", 7000);
						AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал {target.Name} {tierName} на {days} дней.", 2, "#FFB833", highRankActionHide: true, 8);
					}
					GameLog.Admin(characterData.UUID, $"setPremium({rank},{days})", characterData2.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("setPlayerPremium Exception: " + ex.ToString());
		}
	}

	private static PremiumTier MapAdminRankToTier(int rank)
	{
		return rank switch
		{
			1 => PremiumTier.Bronze, 
			2 => PremiumTier.Silver, 
			3 => PremiumTier.Gold, 
			4 => PremiumTier.Platinum, 
			5 => PremiumTier.Platinum, 
			_ => PremiumTier.None, 
		};
	}

	private static bool AssignFractionLeader(ExtPlayer actor, ExtPlayer? target, int uuid, string name, FractionData fraction)
	{
		int num = fraction.LeaderRank();
		if (target != null && target.IsCharacterData())
		{
			if (!target.AddFractionMemberData(fraction.Id, num))
			{
				return false;
			}
			target.ClearAccessories();
			Customization.ApplyCharacter(target);
			EventSys.SendCoolMsg(target, "Администрация", "Лидерка", "Вы стали лидером фракции " + NeptuneEvo.Fractions.Manager.GetName(fraction.Id), "", 7000);
			if (NeptuneEvo.Fractions.FractionClothingSets.FractionMainCloakrooms.ContainsKey(fraction.Id))
			{
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartWorkDay), 3000);
				NeptuneEvo.Fractions.Manager.SetSkin(target);
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData != null)
			{
				NeptuneEvo.Chars.Repository.AccessoriesUse(target, 7, toggled: true, characterData.Gender);
			}
			return true;
		}
		DateTime now = DateTime.Now;
		FractionMemberData member = new FractionMemberData
		{
			UUID = uuid,
			Name = name,
			Id = fraction.Id,
			Rank = (byte)num,
			Date = now,
			LastLoginDate = now
		};
		if (!Members.TryAdd(member, organization: false))
		{
			Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			return false;
		}
		NeptuneEvo.Fractions.Manager.RegisterFractionMember(member);
		return true;
	}

	public static void setFracLeader(ExtPlayer player, ExtPlayer? target, int fractionId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setleader"))
			{
				return;
			}
			CharacterData character = player.GetCharacterData();
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
			CharacterData characterData = target?.GetCharacterData();
			if (character == null || fractionData == null)
			{
				return;
			}
			if (target == null || characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			int uuid = characterData.UUID;
			string name = target.Name;
			bool flag = CommandsAccess.AdminRankSatisfies(player, "setleader_self_rank", AdminRankCheckMode.Exact) && player == target;
			bool flag2 = CommandsAccess.HasMinAdminRank(player, "setleader_senior_min");
			bool flag3 = TryGetSetLeaderEntry(target, out (int, string, int) entry) && entry.Item1 == fractionId;
			if (!flag && !flag2 && !flag3)
			{
				bool replaced = false;
				RunWithAdminQueuesLock(() =>
				{
					if (SetLeaderQueue.TryGetValue(uuid, out (int, string, int) value3) && value3.Item1 != fractionId)
					{
						replaced = true;
					}
					SetLeaderQueue[uuid] = (fractionId, player.Name, character.AdminLVL);
				});
				if (replaced)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Старый запрос на выдачу лидерки для этого персонажа удалён", 3000);
				}
				Trigger.SendToAdmins(2, "!{#FFB833}" + $"[A] Запрос от {player.Name} ({player.Value}) на выдачу лидерки({fractionId}) для {name} ({target.Value}). Чтобы подтвердить действие - введите: /setleader {target.Value} {fractionId}", 0);
			}
			else if (!flag && !flag2 && entry.Item2 == player.Name)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтвердить может только другой администратор!", 3000);
			}
			else
			{
				if (!AssignFractionLeader(player, target, uuid, name, fractionData))
				{
					return;
				}
				RemoveSetLeaderEntry(target);
				if (!flag && !flag2)
				{
					AdminsLog(character.AdminLVL, $"{player.Name} ({player.Value}) подтвердил запрос выдачи лидерки администратора {entry.Item2}", 2, "#FFB833", highRankActionHide: true, 8);
					AdminsLog(entry.Item3, $"{entry.Item2} выдал лидерку({fractionId}) {name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
					GameLog.Admin(character.UUID, $"setFracLeaderAccept({fractionId})", Main.PlayerUUIDs.TryGetValue(entry.Item2, out var value) ? new int?(value) : ((int?)null));
					GameLog.Admin(Main.PlayerUUIDs.TryGetValue(entry.Item2, out var value2) ? new int?(value2) : ((int?)null), $"setFracLeader({fractionId})", uuid);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы подтвердили запрос на выдачу лидерки!", 3000);
					return;
				}
				AdminsLog(character.AdminLVL, $"{player.Name} ({player.Value}) выдал лидерку({fractionId}) {name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
				GameLog.Admin(character.UUID, $"setFracLeader({fractionId})", uuid);
				if (!flag)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы поставили " + name + " на лидерство " + NeptuneEvo.Fractions.Manager.GetName(fractionId), 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"setFracLeader Exception: {arg}");
		}
	}

	public static void setFracLeaderOffline(ExtPlayer player, int targetUuid, int fractionId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setleader"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || NeptuneEvo.Fractions.Manager.GetFractionData(fractionId) == null)
			{
				return;
			}
			if (!CommandsAccess.HasMinAdminRank(player, "setleader_offline_min"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для выдачи лидерки оффлайн игроку требуется уровень администратора 5+", 3000);
				return;
			}
			int actorId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int actorUuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
					await using ServerBD db = ServerDb.OpenMain();
					Characters targetCharacter = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Characters.Where((Characters c) => c.Uuid == targetUuid), budget.Token);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(actorId, generation, out ExtPlayer player2) && player2.GetUUID() == actorUuid && CommandsAccess.CanUseCmd(player2, "setleader") && CommandsAccess.HasMinAdminRank(player2, "setleader_offline_min"))
						{
							if (targetCharacter == null)
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден в базе данных", 3000);
							}
							else
							{
								FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
								if (fractionData != null)
								{
									string text = targetCharacter.Firstname + "_" + targetCharacter.Lastname;
									if (AssignFractionLeader(player2, Main.GetPlayerByUUID(targetUuid), targetUuid, text, fractionData))
									{
										AdminsLog(player2.GetCharacterData().AdminLVL, $"{player2.Name} ({player2.Value}) выдал лидерку({fractionId}) {text} (оффлайн)", 2, "#FFB833", highRankActionHide: true, 8);
										GameLog.Admin(actorUuid, $"setFracLeader({fractionId})", targetUuid);
										Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы поставили " + text + " на лидерство " + NeptuneEvo.Fractions.Manager.GetName(fractionId), 3000);
									}
								}
							}
						}
					}, budget.Token, "setFracLeaderOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2119).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"setFracLeaderOffline Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "setFracLeaderOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2112) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"setFracLeaderOffline Exception: {arg}");
		}
	}

	public static void delFracLeader(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delleader") && !CommandsAccess.CanUseCmd(player, "offdelleader"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (target == null || !target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден или оффлайн. Используйте команду с UUID: /delleader <uuid>", 3000);
				return;
			}
			int uUID = target.GetUUID();
			FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uUID) ?? target.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			if (fractionMemberData.Rank < fractionData.LeaderRank())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не является лидером", 3000);
				return;
			}
			if (!NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fractionMemberData.Id, uUID, isBdDell: true, target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять игрока с поста лидера", 3000);
				return;
			}
			target.ClearAccessories();
			Customization.ApplyCharacter(target);
			EventSys.SendCoolMsg(target, "Администрация", "Лидерка", player.Name.Replace('_', ' ') + " снял Вас с поста лидера фракции", "", 7000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы сняли " + target.Name.Replace('_', ' ') + " с поста лидера фракции", 3000);
			AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) снял лидерку {target.Name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
			GameLog.Admin(characterData.UUID, "delFracLeader", target.GetCharacterData()?.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("delFracLeader Exception: " + ex.ToString());
		}
	}

	public static void delFracLeaderOffline(ExtPlayer player, int targetUuid)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delleader") && !CommandsAccess.CanUseCmd(player, "offdelleader"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(targetUuid);
			if (fractionMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			if (fractionMemberData.Rank < fractionData.LeaderRank())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не является лидером", 3000);
				return;
			}
			if (!NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fractionMemberData.Id, targetUuid, isBdDell: true, Main.GetPlayerByUUID(targetUuid)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять игрока с поста лидера", 3000);
				return;
			}
			AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) снял лидерку {fractionMemberData.Name} (оффлайн)", 2, "#FFB833", highRankActionHide: true, 8);
			GameLog.Admin(characterData.UUID, "delFracLeader", targetUuid);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы сняли " + fractionMemberData.Name + " с поста лидера фракции", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("delFracLeaderOffline Exception: " + ex.ToString());
		}
	}

	public static void delJob(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "deljob"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (characterData2.WorkID != 0)
			{
				if (sessionData.WorkData.OnWork)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек должен быть не в рабочей форме", 3000);
					return;
				}
				UpdateData.Work(target, 0);
				Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, player.Name.Replace('_', ' ') + " снял трудоустройство с Вашего персонажа", 3000);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы сняли " + target.Name.Replace('_', ' ') + " с трудоустройства", 3000);
				AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) уволил с работы {target.Name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
				GameLog.Admin(characterData.UUID, "delJob", characterData2.UUID);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет работы", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("delJob Exception: " + ex.ToString());
		}
	}

	public static void delFrac(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delfrac"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = target.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У человека нет фракции", 3000);
				return;
			}
			if (fractionMemberData.Rank >= fractionData.LeaderRank())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек является лидером фракции", 3000);
				return;
			}
			target.RemoveFractionMemberData();
			target.ClearAccessories();
			Customization.ApplyCharacter(target);
			Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + player.Name.Replace('_', ' ') + " выгнал Вас из фракции", 3000);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы выгнали " + target.Name.Replace('_', ' ') + " из фракции", 3000);
			AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выкинул из фракции {target.Name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
			GameLog.Admin(characterData.UUID, "delFrac", target.GetCharacterData()?.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("delFrac Exception: " + ex.ToString());
		}
	}

	public static void giveBankMoney(ExtPlayer player, int bankid, long amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givemoney"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (amount > 50000000000L || amount < -50000000000L)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Сумма не может превышать {50000000000L:N0}$ за одну операцию.", 3000);
				return;
			}
			NeptuneEvo.MoneySystem.Bank.Data data = NeptuneEvo.MoneySystem.Bank.Get(bankid);
			if (data == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок с таким ID/номером банк.счёта не найден", 3000);
			}
			else if (data.Type != 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Банковский счёт, который Вы пытаетесь вписать - не принадлежит человеку.", 3000);
			}
			else if (amount != 0L)
			{
				int adminUuid = characterData.UUID;
				string grantKey = ((amount > 0) ? EconomyOperationKeys.ForAttempt("admin", "give_bank", adminUuid, $"{bankid}:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()) : null);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool bankOk;
					if (amount > 0)
					{
						bankOk = await EconomyGrants.CreditBankAsync(grantKey, "admin", "give_bank", bankid, amount, "adminGiveBank").ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						bankOk = await BankTransferStore.TryDebitAsync(bankid, -amount, NeptuneEvo.MoneySystem.Bank.GetOnlinePlayerByBankId(bankid)).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!bankOk)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на банковском счёте", 3000);
						}
						else
						{
							GameLog.Money($"player({adminUuid})", $"bank({bankid})", amount, "admin");
							int num = NeptuneEvo.MoneySystem.Bank.ResolveHolderUuid(bankid);
							string arg = NeptuneEvo.MoneySystem.Bank.ResolveHolderName(bankid);
							GameLog.Admin(adminUuid, $"giveBankMoney({amount})", (num > 0) ? new int?(num) : ((int?)null));
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали человеку {arg} {amount}$ на банковский счёт {bankid}", 3000);
						}
					}, "giveBankMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2382).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "giveBankMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2367) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveBankMoney Exception: " + ex.ToString());
		}
	}

	public static void giveMoney(ExtPlayer player, ExtPlayer? target, long amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givemoney"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				int adminUuid = characterData.UUID;
				string adminName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
				int targetUuid = characterData2.UUID;
				string targetName = target.Name;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					string error = await AdminUuidActions.GiveMoneyByUuid(adminUuid, adminName, targetUuid, amount).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						if (error == "amount_invalid")
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Сумма не может превышать {50000000000L:N0}$ за одну операцию.", 3000);
						}
						else if (error == "insufficient_funds")
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств у игрока", 3000);
						}
						else if (error == null)
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали человеку {targetName} {amount}$", 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать деньги", 3000);
						}
					}, "giveMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2424);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "giveMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2421) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveMoney Exception: " + ex.ToString());
		}
	}

	public static void OffGiveMoney(ExtPlayer player, string name, long amount)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offgivemoney", (string resolved) =>
			{
				OffGiveMoney(player, resolved, amount);
			}) || !CommandsAccess.CanUseCmd(player, "offgivemoney"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.TryGetUuidByName(name, out var targetUuid) || targetUuid <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
				return;
			}
			int adminUuid = characterData.UUID;
			string adminName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				string error = await AdminUuidActions.GiveMoneyByUuid(adminUuid, adminName, targetUuid, amount).ConfigureAwait(continueOnCapturedContext: false);
				Trigger.SetMainTask(() =>
				{
					if (error == "amount_invalid")
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Сумма не может превышать {50000000000L:N0}$ за одну операцию.", 3000);
					}
					else if (error == "insufficient_funds")
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств у игрока", 3000);
					}
					else if (error == "target_not_found")
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
					}
					else if (error != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать деньги", 3000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали {name} {amount}$", 3000);
					}
				}, "OffGiveMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2477);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OffGiveMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 2473) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffGiveMoney Exception: " + ex.ToString());
		}
	}

	public static bool RejectPendingPunishment(ExtPlayer actor, int uuid)
	{
		if (!PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return false;
		}
		Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
		return true;
	}

	public static void ApplyMuteToOnline(int uuid, int seconds)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Mute projection requires Main");
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
		SessionData sessionData = (((object)playerByUUID != null) ? playerByUUID.GetSessionData() : null);
		if (playerByUUID == null || characterData == null || characterData.UUID != uuid || sessionData == null || !sessionData.IsConnect)
		{
			return;
		}
		characterData.Unmute = seconds;
		characterData.VoiceMuted = seconds > 0;
		playerByUUID.SetSharedData("vmuted", seconds > 0);
		if (seconds > 0)
		{
			StartMuteTimer(playerByUUID);
			return;
		}
		if (sessionData.TimersData.MuteTimer != null)
		{
			Timers.Stop(sessionData.TimersData.MuteTimer);
		}
		sessionData.TimersData.MuteTimer = null;
	}

	public static void ApplyGunbanToOnline(int uuid, int seconds)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Gunban projection requires Main");
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
		SessionData sessionData = (((object)playerByUUID != null) ? playerByUUID.GetSessionData() : null);
		if (playerByUUID == null || characterData == null || characterData.UUID != uuid || sessionData == null || !sessionData.IsConnect)
		{
			return;
		}
		characterData.Ungunban = seconds;
		if (seconds > 0)
		{
			StartGunbanTimer(playerByUUID);
			ClientEvents.client_addEffect_hud(playerByUUID, "gunban", seconds);
			WeaponRepository.RemoveHands(playerByUUID);
			return;
		}
		if (sessionData.TimersData.GunBanTimer != null)
		{
			Timers.Stop(sessionData.TimersData.GunBanTimer);
		}
		sessionData.TimersData.GunBanTimer = null;
		ClientEvents.client_removeEffect_Hud(playerByUUID, "gunban");
	}

	public static void mutePlayer(ExtPlayer player, ExtPlayer? target, int time, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mute") || !player.IsCharacterData() || target.GetSessionData() == null || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (time < 5 || time > 10080)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать мут больше, чем на 10080 минут", 3000);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (CheckMe(player, 0))
			{
				int unmute = time * 60;
				string text = DurationFormat.FromMinutes(time);
				if (!RejectPendingPunishment(player, characterData.UUID))
				{
					characterData.Unmute = unmute;
					characterData.VoiceMuted = true;
					StartMuteTimer(target);
					target.SetSharedData("vmuted", true);
					string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminDisplayName} выдал мут игроку {target.Name}({target.Value}) на {text}. Причина: {reason}", target);
					GameLog.Admin(player.GetCharacterData()?.UUID, "mutePlayer(" + text + ", " + reason + ")", characterData.UUID);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, adminDisplayName + " выдал Вам мут на " + text + ". Причина: " + reason, ServerTime.NowMsk);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("mutePlayer Exception: " + ex.ToString());
		}
	}

	public static void unmutePlayer(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!player.IsCharacterData() || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.Unmute >= 0)
			{
				if (!RejectPendingPunishment(player, characterData.UUID))
				{
					characterData.Unmute = 1;
					string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminDisplayName} снял мут с игрока {target.Name}({target.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, "unmutePlayer", characterData.UUID);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, adminDisplayName + " снял с Вас мут.", ServerTime.NowMsk);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет мута", 1500);
			}
		}
		catch (Exception ex)
		{
			Log.Write("unmutePlayer Exception: " + ex.ToString());
		}
	}

	public static void OffMutePlayer(ExtPlayer player, string targetName, int time, string reason)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offmute", (string resolved) =>
			{
				OffMutePlayer(player, resolved, time, reason);
			}) || !CommandsAccess.CanUseCmd(player, "offmute"))
			{
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
			if (extPlayer.IsCharacterData())
			{
				mutePlayer(player, extPlayer, time, reason);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offmute заменён на mute", 3000);
			}
			else if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
			}
			else if (time < 5 || time > 10080)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать мут больше, чем на 10080 минут", 3000);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (!player.Name.Equals(targetName) && CheckMe(player, 0))
			{
				int firstTime = time * 60;
				string text = DurationFormat.FromMinutes(time);
				int targetuuid = Main.PlayerUUIDs[targetName];
				targetName.Split('_');
				if (NeptuneEvo.Character.Save.Repository.SaveUnMute(targetuuid, firstTime, () =>
				{
					ApplyMuteToOnline(targetuuid, firstTime);
				}) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					return;
				}
				Trigger.SendPunishment(CommandsAccess.AdminPrefix + player.Name + " выдал мут игроку " + targetName + " в оффлайне на " + text + ". Причина: " + reason);
				GameLog.Admin(player.GetCharacterData()?.UUID, "mutePlayer(" + text + ", " + reason + ")", targetuuid);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffMutePlayer Exception: " + ex.ToString());
		}
	}

	public static void OffUnMutePlayer(ExtPlayer player, string targetName)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offunmute", (string resolved) =>
			{
				OffUnMutePlayer(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offunmute"))
			{
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
			if (extPlayer.IsCharacterData())
			{
				unmutePlayer(player, extPlayer);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offunmute заменён на unmute", 3000);
			}
			else if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
			}
			else if (!player.Name.Equals(targetName))
			{
				int targetuuid = Main.PlayerUUIDs[targetName];
				targetName.Split('_');
				if (NeptuneEvo.Character.Save.Repository.SaveUnMute(targetuuid, 0, () =>
				{
					ApplyMuteToOnline(targetuuid, 0);
				}) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					return;
				}
				Trigger.SendPunishment(CommandsAccess.AdminPrefix + player.Name + " снял мут с игрока " + targetName + " в оффлайне.");
				GameLog.Admin(player.GetCharacterData()?.UUID, "unmutePlayer", targetuuid);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffUnMutePlayer Exception: " + ex.ToString());
		}
	}

	public static void GunbanPlayer(ExtPlayer player, ExtPlayer? target, int time, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "gunban") || !player.IsCharacterData() || target.GetSessionData() == null || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (time < 5 || time > 10080)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать Gunban больше, чем на 10080 минут", 3000);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (CheckMe(player, 0))
			{
				int num = time * 60;
				string text = DurationFormat.FromMinutes(time);
				if (!RejectPendingPunishment(player, characterData.UUID))
				{
					characterData.Ungunban = num;
					StartGunbanTimer(target);
					ClientEvents.client_addEffect_hud(target, "gunban", num);
					WeaponRepository.RemoveHands(target);
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} выдал Gunban игроку {target.Name}({target.Value}) на {text}. Причина: {reason}", target);
					GameLog.Admin(player.GetCharacterData()?.UUID, "GunbanPlayer(" + text + ", " + reason + ")", characterData.UUID);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, player.Name + " выдал Вам Gunban на " + text + ". Причина: " + reason, ServerTime.NowMsk);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("gunbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void ungunbanPlayer(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!player.IsCharacterData() || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.Ungunban >= 0)
			{
				if (!RejectPendingPunishment(player, characterData.UUID))
				{
					characterData.Ungunban = 1;
					ClientEvents.client_removeEffect_Hud(target, "gunban");
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} снял Gunban с игрока {target.Name}({target.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, "unGunbanPlayer", characterData.UUID);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, player.Name + " снял с Вас Gunban.", ServerTime.NowMsk);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет Gunban", 1500);
			}
		}
		catch (Exception ex)
		{
			Log.Write("unGunbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void OffGunbanPlayer(ExtPlayer player, string targetName, int time, string reason)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offgunban", (string resolved) =>
			{
				OffGunbanPlayer(player, resolved, time, reason);
			}) || !CommandsAccess.CanUseCmd(player, "offgunban"))
			{
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
			if (extPlayer.IsCharacterData())
			{
				GunbanPlayer(player, extPlayer, time, reason);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offgunban заменён на gunban", 3000);
			}
			else if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
			}
			else if (time < 5 || time > 10080)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать Gunban больше, чем на 10080 минут", 3000);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (!player.Name.Equals(targetName) && CheckMe(player, 0))
			{
				int firstTime = time * 60;
				string text = DurationFormat.FromMinutes(time);
				int targetuuid = Main.PlayerUUIDs[targetName];
				targetName.Split('_');
				if (NeptuneEvo.Character.Save.Repository.SaveUnGunban(targetuuid, firstTime, () =>
				{
					ApplyGunbanToOnline(targetuuid, firstTime);
				}) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					return;
				}
				Trigger.SendPunishment(CommandsAccess.AdminPrefix + player.Name + " выдал Gunban игроку " + targetName + " в оффлайне на " + text + ". Причина: " + reason);
				GameLog.Admin(player.GetCharacterData()?.UUID, "GunbanPlayer(" + text + ", " + reason + ")", targetuuid);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffGunbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void OffUnGunbanPlayer(ExtPlayer player, string targetName)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offungunban", (string resolved) =>
			{
				OffUnGunbanPlayer(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offungunban"))
			{
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
			if (extPlayer.IsCharacterData())
			{
				ungunbanPlayer(player, extPlayer);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offgunban заменён на ungunban", 3000);
			}
			else if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
			}
			else if (!player.Name.Equals(targetName))
			{
				int targetuuid = Main.PlayerUUIDs[targetName];
				targetName.Split('_');
				if (NeptuneEvo.Character.Save.Repository.SaveUnGunban(targetuuid, 0, () =>
				{
					ApplyGunbanToOnline(targetuuid, 0);
				}) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					return;
				}
				Trigger.SendPunishment(CommandsAccess.AdminPrefix + player.Name + " снял Gunban с игрока " + targetName + " в оффлайне.");
				GameLog.Admin(player.GetCharacterData()?.UUID, "unGunbanPlayer", targetuuid);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffGunbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void getTC(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "getlogin"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				AccountData accountData = target.GetAccountData();
				if (accountData != null)
				{
					int traceCoins = accountData.TraceCoins;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"У игрока {target.Name} ({target.Value}) - {traceCoins} Trace Coins", 5000);
					AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) узнал количество TC у {target.Name} ({target.Value}) - {traceCoins}");
					GameLog.Admin(characterData.UUID, "getTC", target.GetCharacterData()?.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("getTC Exception: " + ex.ToString());
		}
	}

	public static void getVip(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "getvip"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null)
				{
					PremiumTier tier = NeptuneEvo.Premium.Repository.GetTier(target);
					DateTime? premiumUntil = characterData2.PremiumUntil;
					string text = (premiumUntil.HasValue ? premiumUntil.Value.ToString("dd.MM.yyyy HH:mm") : "—");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"У игрока {target.Name} ({target.Value}) — премиум {NeptuneEvo.Premium.Repository.GetTierName(tier)} до {text}", 5000);
					AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) узнал premium-статус {target.Name} ({target.Value}) — {(int)tier}");
					GameLog.Admin(characterData.UUID, "getVip", target.GetCharacterData()?.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("getTC Exception: " + ex.ToString());
		}
	}

	public static void getLogin(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "getlogin"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && !(target == null) && !(player == target))
				{
					string text = target.GetLogin() ?? "";
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Логин игрока {target.Name} ({target.Value}) - {text}", 5000);
					AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверил логин {target.Name} ({target.Value}) - {text}");
					GameLog.Admin(characterData.UUID, "getLogin", target.GetCharacterData()?.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("getLogin Exception: " + ex.ToString());
		}
	}

	public static bool CheckMe(ExtPlayer player, byte type)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (characterData.AdminLVL == 0)
			{
				return false;
			}
			if (Main.ServerNumber == 0 || CommandsAccess.AdminRankSatisfies(player, "admin_director_level", AdminRankCheckMode.Exact))
			{
				return true;
			}
			int adminLVL = characterData.AdminLVL;
			int minRankOrDefault = CommandsAccess.GetMinRankOrDefault("admin_punish_tier1_max_level", 5);
			int num = ((adminLVL >= 1 && adminLVL <= minRankOrDefault) ? CommandsAccess.GetMinRankOrDefault("admin_punish_cap_tier1", 5) : CommandsAccess.GetMinRankOrDefault("admin_punish_cap_tier2", 10));
			switch (type)
			{
			case 0:
				if (sessionData.AdminData.MuteCount == num)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.MuteCount++;
				break;
			case 1:
				if (sessionData.AdminData.KickCount == num)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.KickCount++;
				break;
			case 2:
				if (sessionData.AdminData.JailCount == num)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.JailCount++;
				break;
			case 3:
				if (sessionData.AdminData.WarnCount == num)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.WarnCount++;
				break;
			case 4:
				if (sessionData.AdminData.BansCount == num)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.BansCount++;
				break;
			case 5:
				if (sessionData.AdminData.AclearCount == CommandsAccess.GetMinRankOrDefault("admin_aclear_cap", 5))
				{
					Trigger.SendToAdmins(3, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой безопасности за превышение лимита наказаний", 0);
					BanMe(player, 1);
					return false;
				}
				sessionData.AdminData.AclearCount++;
				break;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("CheckMe Exception: " + ex.ToString());
			return false;
		}
	}

	public static void BanMe(ExtPlayer player, byte type)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string text = "Забанен системой ";
				switch (type)
				{
				case 0:
					text += "за попытку бана неблокируемых персонажей";
					break;
				case 1:
					text += "за превышение лимита наказаний в минуту";
					break;
				}
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				Ban.Online(player, DateTime.MaxValue, ishard: true, text, "server");
				GameLog.Ban(-2, characterData.UUID, (accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), DateTime.MaxValue, text, isHard: true);
				player.Kick(text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BanMe Exception: " + ex.ToString());
		}
	}

	public static void banPlayer(ExtPlayer player, ExtPlayer? target, int time, string reason, bool isSBan = false)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null || (isSBan && !CommandsAccess.CanUseCmd(player, "sban")) || (!isSBan && !CommandsAccess.CanUseCmd(player, "ban")) || player == target)
			{
				return;
			}
			int adminLVL = characterData2.AdminLVL;
			switch (adminLVL)
			{
			case 9:
				Trigger.SendToAdmins(1, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался забанить {target.Name} ({target.Value}).", 0);
				BanMe(player, 0);
				return;
			default:
				if (adminLVL >= characterData.AdminLVL)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) забанил {target.Name} ({target.Value}) и был забанен системой.", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(target);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
					Notify.Send(target, NotifyType.Warning, NotifyPosition.Center, "Вы заблокированы навсегда администратором " + player.Name + ".", 30000);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.Center, "Вы заблокированы навсегда системой за бан администратора " + target.Name + ".", 30000);
					Ban.EnforceOnlineBan(target, DateTime.MaxValue, reason, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.UUID);
					Ban.EnforceOnlineBan(player, DateTime.MaxValue, "Забанен системой за бан администратора " + target.Name, "server", -2);
					return;
				}
				break;
			case 0:
				break;
			}
			if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else
			{
				if (!CheckMe(player, 4))
				{
					return;
				}
				DateTime until = ((time >= 3650) ? DateTime.MaxValue : ServerTime.NowMsk.AddDays(time));
				if (time >= 3650)
				{
					if (isSBan)
					{
						AdminsLog(characterData.AdminLVL, $"{player.Name} забанил игрока {target.Name}({target.Value}) без лишнего шума навсегда. Причина: {reason}", 1, "#FFB833", highRankActionHide: false, 8);
					}
					else
					{
						Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} заблокировал персонажа {target.Name}({target.Value}) навсегда. Причина: {reason}", target);
					}
				}
				else if (isSBan)
				{
					AdminsLog(characterData.AdminLVL, $"{player.Name} забанил игрока {target.Name}({target.Value}) без лишнего шума на {time} дней. Причина: {reason}", 1, "#FFB833", highRankActionHide: false, 8);
				}
				else
				{
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} заблокировал персонажа {target.Name}({target.Value}) на {time} дней. Причина: {reason}.", target);
				}
				Ban.EnforceOnlineBan(target, until, reason, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("banPlayer Exception: " + ex.ToString());
		}
	}

	public static void banLoginPlayer(ExtPlayer player, string login, int time, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "banlogin"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int adminPlayerId = player.Value;
				int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
				string adminName = player.Name;
				int adminValue = player.Value;
				int adminLvl = characterData.AdminLVL;
				int adminUuid = characterData.UUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						Task<Banneds> banToLogin = Ban.GetBanToLogin(login);
						if (banToLogin != null)
						{
							Banneds banneds = await banToLogin;
							if (banneds != null)
							{
								string hard = ((banneds.Ishard > 0) ? "хард " : "");
								Trigger.SetMainTask(() =>
								{
									if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
									{
										Notify.Send(player2, NotifyType.Warning, NotifyPosition.Center, "Игрок уже в " + hard + "бане.", 3000);
									}
								}, "banLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3190);
							}
							else
							{
								long num = await AccountIds.ResolveByLoginAsync(login).ConfigureAwait(continueOnCapturedContext: false);
								long? banAccountId = ((num > 0) ? new long?(num) : ((long?)null));
								Trigger.SetMainTask(() =>
								{
									try
									{
										if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
										{
											Notify.Send(player2, NotifyType.Warning, NotifyPosition.Center, "Вы забанили логин " + login + " в оффлайне с причиной " + reason + ".", 3000);
											DateTime until = ServerTime.NowMsk.AddDays(time);
											Ban.OfflineBanToLogin(login, until, ishard: true, reason, "System");
											GameLog.Ban(-1, -1, banAccountId, until, reason, isHard: true);
											GameLog.Admin(adminUuid, $"banlogin({login},{time} дней, {reason})");
											ExtPlayer playerToLogin = NeptuneEvo.Accounts.Repository.GetPlayerToLogin(login);
											if (playerToLogin.IsAccountData())
											{
												AdminLog(adminLvl, $"{adminName} ({adminValue}) в оффлайне забанил логин({login}) {playerToLogin.Name} ({playerToLogin.Value}) по причине {reason}");
												GameLog.Admin(adminUuid, $"banlogin({login},{time} дней, {reason})", playerToLogin.GetCharacterData()?.UUID);
												Notify.Send(playerToLogin, NotifyType.Warning, NotifyPosition.Center, "Вы заблокированы до " + ServerTime.FormatBanUntilBody(until) + ".", 30000);
												Notify.Send(playerToLogin, NotifyType.Warning, NotifyPosition.Center, "Причина: " + reason, 30000);
												playerToLogin.Kick(reason);
											}
											else
											{
												AdminLog(adminLvl, $"{adminName} ({adminValue}) в оффлайне забанил логин({login}) по причине {reason}");
												GameLog.Admin(adminUuid, $"banlogin({login},{time} дней, {reason})");
											}
										}
									}
									catch (Exception ex3)
									{
										Log.Write("banLoginPlayer NAPI.Task Exception: " + ex3.ToString());
									}
								}, "banLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3202);
							}
						}
					}
					catch (Exception ex2)
					{
						Log.Write("banLoginPlayer Task Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "banLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3179) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("banLoginPlayer Exception: " + ex.ToString());
		}
	}

	public static void unbanLoginPlayer(ExtPlayer player, string login)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "unbanlogin"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int adminPlayerId = player.Value;
				int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
				string adminName = player.Name;
				int adminValue = player.Value;
				int adminLvl = characterData.AdminLVL;
				int adminUuid = characterData.UUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						if (await IdentityClient.ResolveAccountIdAsync(login) <= 0)
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
								{
									Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, "Такого логина не найдено в системе.", 3000);
								}
							}, "unbanLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3287);
						}
						else if (!(await Ban.PardonLogin(login)))
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, login + " не находится в бане!", 3000);
								}
							}, "unbanLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3300);
						}
						else
						{
							Trigger.SetMainTask(() =>
							{
								try
								{
									if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
									{
										AdminLog(adminLvl, $"{adminName} ({adminValue}) разбанил логин({login})");
										GameLog.Admin(adminUuid, "unbanlogin(" + login + ")");
										Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Логин разблокирован!", 3000);
									}
								}
								catch (Exception ex3)
								{
									Log.Write("unbanLoginPlayer Task.Run Exception: " + ex3.ToString());
								}
							}, "unbanLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3309);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("unbanLoginPlayer Task.Run Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "unbanLoginPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3280) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("unbanLoginPlayer Exception: " + ex.ToString());
		}
	}

	public static void hardbanPlayer(ExtPlayer player, ExtPlayer? target, int time, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hardban") || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null || player == target)
			{
				return;
			}
			int adminLVL = characterData2.AdminLVL;
			string login = target.GetLogin();
			switch (adminLVL)
			{
			case 9:
				Trigger.SendToAdmins(1, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался забанить хардом {target.Name} ({target.Value}).", 0);
				BanMe(player, 0);
				return;
			default:
				if (adminLVL >= characterData.AdminLVL)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) забанил хардом {target.Name} ({target.Value}) и был забанен системой.", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(target);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
					Notify.Send(target, NotifyType.Warning, NotifyPosition.Center, "Вы получили банхаммер навсегда администратором " + player.Name + ".", 30000);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.Center, "Вы получили банхаммер навсегда системой за бан администратора " + target.Name + ".", 30000);
					int uUID = characterData.UUID;
					Ban.EnforceOnlineHardBan(target, DateTime.MaxValue, reason, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), uUID);
					Ban.EnforceOnlineHardBan(player, DateTime.MaxValue, "Забанен системой за бан администратора " + target.Name, "server", -2);
					return;
				}
				break;
			case 0:
				break;
			}
			if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (NeptuneEvo.Character.Repository.LoginsBlck.Contains(login))
			{
				Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался забанить хардом {target.Name} ({target.Value}).", 0);
				BanMe(player, 0);
			}
			else if (CheckMe(player, 4))
			{
				DateTime dateTime = ((time >= 3650) ? DateTime.MaxValue : ServerTime.NowMsk.AddDays(time));
				if (time >= 3650)
				{
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} выдал пожизненный банхаммер игроку {target.Name}({target.Value}). Причина: {reason}", target);
				}
				else
				{
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} выдал банхаммер игроку {target.Name}({target.Value}) на {time} дней. Причина: {reason}", target);
				}
				string text = ((dateTime.Year >= 3000) ? ServerTime.FormatBanUntilBody(dateTime) : ServerTime.FormatPlayer(dateTime));
				EventSys.SendCoolMsg(target, "Администрация", "БАНХАММЕР", "Вы получили банхаммер до " + text + ". Причина: " + reason + ". До новых встреч!", "", 15000);
				Ban.EnforceOnlineHardBan(target, dateTime, reason, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("hardbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void isHardPlayer(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "ishard") || player == target || target == null || !target.IsCharacterData())
			{
				return;
			}
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					SessionData sessionData = target.GetSessionData();
					if (sessionData != null)
					{
						Task<Banneds> isHard = Ban.GetIsHard(sessionData.RealHWID ?? "");
						if (isHard != null)
						{
							Banneds banneds = await isHard;
							if (banneds != null)
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "HWID персонажа совпадает с забаненным аккаунтом " + banneds.AccountId, 3000);
							}
							else
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "HWID персонажа не найден в бане", 3000);
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("isHardPlayer Task.Run Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "isHardPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3420);
		}
		catch (Exception ex)
		{
			Log.Write("isHardPlayer Exception: " + ex.ToString());
		}
	}

	public static void offBanPlayer(ExtPlayer player, string name, int time, string reason, bool isHard = false)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, isHard ? "offhardban" : "offban", (string resolved) =>
			{
				offBanPlayer(player, resolved, time, reason, isHard);
			}) || (!isHard && !CommandsAccess.CanUseCmd(player, "offban")) || (isHard && !CommandsAccess.CanUseCmd(player, "offhardban")))
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.Name == name)
			{
				return;
			}
			ExtPlayer target = AdminTargetLookup.FindOnline(name);
			if (target.IsCharacterData())
			{
				if (isHard)
				{
					hardbanPlayer(player, target, time, reason);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offhardban был заменён на hardban", 3000);
				}
				else
				{
					banPlayer(player, target, time, reason);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offban был заменён на ban", 3000);
				}
				return;
			}
			string prefix = "";
			if (isHard)
			{
				prefix = "хард";
			}
			name = name.Trim().Replace(' ', '_');
			if (string.IsNullOrWhiteSpace(name) || name.IndexOf('_') < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат имени. Используйте формат: Имя_Фамилия", 3000);
				return;
			}
			CharacterData adminCharacterData = characterData;
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 4;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					if (!Main.TryGetUuidByName(name, out var targetUuid) || targetUuid <= 0)
					{
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
							}
						}, "offBanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3513);
						return;
					}
					var targetCharacter = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Characters
						select new { v.Uuid, v.Firstname, v.Lastname, v.Adminlvl } into c
						where c.Uuid == targetUuid
						select c);
					Banneds ban = null;
					if (targetCharacter != null)
					{
						Task<Banneds> banToUUID = Ban.GetBanToUUID(db, targetCharacter.Uuid);
						if (banToUUID != null)
						{
							ban = await banToUUID;
						}
					}
					long targetAid = await AccountIds.ResolveByUuidAsync(targetUuid);
					string targetLogin = await Main.GetLoginFromUUIDAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
							{
								if (targetCharacter == null)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
								}
								else if (targetCharacter.Adminlvl == 9)
								{
									Trigger.SendToAdmins(1, "!{#FF0000}" + $"[A] {player2.Name} ({player2.Value}) попытался забанить {prefix} {name} (offline).", 0);
									BanMe(player2, 0);
								}
								else if (targetCharacter.Adminlvl != 0 && targetCharacter.Adminlvl >= adminCharacterData.AdminLVL)
								{
									string text = targetLogin;
									if (text != null && NeptuneEvo.Character.Repository.LoginsBlck.Contains(text))
									{
										Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player2.Name} ({player2.Value}) попытался забанить {prefix} {name} (offline).", 0);
										BanMe(player2, 0);
									}
									else
									{
										Trigger.SendToAdmins(3, $"{ChatColors.StrongOrange}[A] {player2.Name} ({player2.Value}) забанил {name} в оффлайне и был забанен системой.", 0);
										NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player2);
										string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player2);
										Ban.QueueOfflineBan(name, DateTime.MaxValue, isHard, reason, adminDisplayName, targetCharacter.Uuid, (bool ok) =>
										{
											ExtPlayer player4;
											if (!ok)
											{
												if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player3))
												{
													Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать оффлайн-бан", 3000);
												}
											}
											else if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out player4))
											{
												Ban.Online(player4, DateTime.MaxValue, isHard, "Забанен системой за бан администратора " + name, "server");
												Notify.Send(player4, NotifyType.Warning, NotifyPosition.Center, "Вы заблокированы навсегда системой за офф" + prefix + "бан администратора " + name + ".", 30000);
												GameLog.Ban(adminCharacterData.UUID, targetCharacter.Uuid, (targetAid > 0) ? new long?(targetAid) : ((long?)null), DateTime.MaxValue, reason, isHard);
												GameLog.Ban(-2, adminCharacterData.UUID, (accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), DateTime.MaxValue, "Забанен системой за офф" + prefix + "бан администратора " + name, isHard);
												player4.Kick("Забанен системой за бан администратора");
											}
										});
									}
								}
								else if (ban != null)
								{
									string text2 = ((ban.Ishard > 0) ? "хард " : "");
									Notify.Send(player2, NotifyType.Warning, NotifyPosition.Center, "Игрок уже в " + text2 + "бане", 3000);
								}
								else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
								{
									Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player2.Name} ({player2.Value}) был снят системой за причину в наказании: {reason}", 0);
									NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player2);
								}
								else if (CheckMe(player2, 4))
								{
									DateTime unbanTime = ((time >= 3650) ? DateTime.MaxValue : ServerTime.NowMsk.AddDays(time));
									string adminDisplayName2 = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player2);
									Ban.QueueOfflineBan(name, unbanTime, isHard, reason, adminDisplayName2, targetCharacter.Uuid, (bool ok) =>
									{
										ExtPlayer player4;
										if (!ok)
										{
											if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player3))
											{
												Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать оффлайн-бан", 3000);
											}
										}
										else if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out player4))
										{
											if (isHard)
											{
												if (time >= 3650)
												{
													Trigger.SendPunishment(CommandsAccess.AdminPrefix + player4.Name + " выдал пожизненный банхаммер игроку " + name + " в оффлайне. Причина: " + reason, target);
												}
												else
												{
													Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player4.Name} выдал банхаммер игроку {name} в оффлайне на {time} дней. Причина: {reason}", target);
												}
											}
											else if (time >= 3650)
											{
												Trigger.SendPunishment(CommandsAccess.AdminPrefix + player4.Name + " заблокировал персонажа " + name + " в оффлайне навсегда. Причина: " + reason);
											}
											else
											{
												Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player4.Name} заблокировал персонажа {name} в оффлайне на {time} дней. Причина: {reason}");
											}
											GameLog.Ban(adminCharacterData.UUID, targetCharacter.Uuid, (targetAid > 0) ? new long?(targetAid) : ((long?)null), unbanTime, reason, isHard);
										}
									});
								}
							}
						}
						catch (Exception ex3)
						{
							Log.Write("offBanPlayer NAPI.Task.Run Exception: " + ex3.ToString());
						}
					}, "offBanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3545);
				}
				catch (Exception ex2)
				{
					Log.Write("offBanPlayer NAPI.Task.Run 1 Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "offBanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3505) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Admin SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("offBanPlayer Exception: " + ex.ToString());
		}
	}

	public static void unbanPlayer(ExtPlayer player, string name)
	{
		try
		{
			name = name?.Trim().Replace(' ', '_') ?? string.Empty;
			if (string.IsNullOrWhiteSpace(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите имя игрока!", 3000);
				return;
			}
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int adminValue = player.Value;
			int? adminUuid = player.GetCharacterData()?.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					bool isBan = await Ban.Pardon(name);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
							{
								if (!isBan)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, name + " не находится в бане!", 3000);
								}
								else
								{
									Trigger.SendToAdmins(1, $"~r~[A] {adminName} ({adminValue}) снял бан {name}", 0);
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Игрок разблокирован!", 3000);
									GameLog.Admin(adminUuid, "unban", Main.PlayerUUIDs.TryGetValue(name, out var value) ? new int?(value) : ((int?)null));
								}
							}
						}
						catch (Exception ex3)
						{
							Log.Write("unbanPlayer NAPI.Task.Run Exception: " + ex3.ToString());
						}
					}, "unbanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3722);
				}
				catch (Exception ex2)
				{
					Log.Write("unbanPlayer Task.Run Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "unbanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3718) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("unbanPlayer Exception: " + ex.ToString());
		}
	}

	public static void unhardbanPlayer(ExtPlayer player, string name)
	{
		try
		{
			name = name?.Trim().Replace(' ', '_') ?? string.Empty;
			if (string.IsNullOrWhiteSpace(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите имя игрока!", 3000);
				return;
			}
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int adminValue = player.Value;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					bool isBan = await Ban.PardonHard(name);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
							{
								if (!isBan)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, name + " не находится в бане!", 3000);
								}
								else
								{
									Trigger.SendToAdmins(1, $"~r~[A] {adminName} ({adminValue}) снял хардбан {name}", 0);
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "С игрока снят хардбан!", 3000);
								}
							}
						}
						catch (Exception ex3)
						{
							Log.Write("unhardbanPlayer NAPI.Task.Run Exception: " + ex3.ToString());
						}
					}, "unhardbanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3784);
				}
				catch (Exception ex2)
				{
					Log.Write("unhardbanPlayer Task.Run Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "unhardbanPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3779) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("unhardbanPlayer Exception: " + ex.ToString());
		}
	}

	public static async Task unbanIp(ExtPlayer player, string ip)
	{
		try
		{
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int adminValue = player.Value;
			await using ServerBD db = ServerDb.OpenMain();
			int deleted = await db.BannedIps.Where((BannedIps b) => b.Ip == ip).DeleteAsync();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
				{
					if (deleted > 0)
					{
						Trigger.SendToAdmins(1, $"~r~[A] {adminName} ({adminValue}) разблокировал IP адрес: {ip}", 0);
						Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы разблокировали IP адрес.", 3000);
					}
					else
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Этот IP не заблокирован.", 3000);
					}
				}
			}, "unbanIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3838);
		}
		catch (Exception ex)
		{
			Log.Write("unbanIp Exception: " + ex.ToString());
		}
	}

	public static async Task addWhitelistIp(ExtPlayer player, string ip)
	{
		try
		{
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int adminValue = player.Value;
			await using ServerBD db = ServerDb.OpenMain();
			if (await LinqToDBAsyncCompatibility.AnyAsync(db.IpWhitelist, (IpWhitelists w) => w.Ip == ip))
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Этот IP уже в whitelist.", 3000);
					}
				}, "addWhitelistIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3871);
				return;
			}
			await db.InsertAsync(new IpWhitelists
			{
				Ip = ip
			});
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
				{
					Trigger.SendToAdmins(1, $"~g~[A] {adminName} ({adminValue}) добавил IP в whitelist: {ip}", 0);
					Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "IP добавлен в whitelist.", 3000);
				}
			}, "addWhitelistIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3880);
		}
		catch (Exception ex)
		{
			Log.Write("addWhitelistIp Exception: " + ex.ToString());
		}
	}

	public static async Task removeWhitelistIp(ExtPlayer player, string ip)
	{
		try
		{
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			string adminName = player.Name;
			int adminValue = player.Value;
			await using ServerBD db = ServerDb.OpenMain();
			int deleted = await db.IpWhitelist.Where((IpWhitelists w) => w.Ip == ip).DeleteAsync();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player2))
				{
					if (deleted > 0)
					{
						Trigger.SendToAdmins(1, $"~o~[A] {adminName} ({adminValue}) удалил IP из whitelist: {ip}", 0);
						Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "IP удалён из whitelist.", 3000);
					}
					else
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Этого IP нет в whitelist.", 3000);
					}
				}
			}, "removeWhitelistIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 3904);
		}
		catch (Exception ex)
		{
			Log.Write("removeWhitelistIp Exception: " + ex.ToString());
		}
	}

	public static void kickPlayer(ExtPlayer player, ExtPlayer? target, string reason, bool isSilence)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null || target == player)
			{
				return;
			}
			if (target.IsCharacterData() && characterData2.AdminLVL >= characterData.AdminLVL)
			{
				Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался кикнуть {target.Name} ({target.Value}), который имеет выше уровень администратора.", 0);
			}
			else if (isSilence && Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (CheckMe(player, 1))
			{
				if (!isSilence)
				{
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player)} кикнул игрока {target.Name}({target.Value}). Причина: {reason}", target);
					GameLog.Admin(characterData.UUID, "kickPlayer(" + reason + ")", characterData2.UUID);
				}
				else
				{
					Trigger.SendToAdmins(1, "!{#FFB833}" + $"[A] {player.Name} кикнул игрока {target.Name}({target.Value}) без лишнего шума.", 0);
					GameLog.Admin(characterData.UUID, "skickPlayer", characterData2.UUID);
				}
				NAPI.Player.KickPlayer(target, reason);
			}
		}
		catch (Exception ex)
		{
			Log.Write("kickPlayer Exception: " + ex.ToString());
		}
	}

	public static void warnPlayer(ExtPlayer player, ExtPlayer? target, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "warn"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (characterData2.AdminLVL >= characterData.AdminLVL)
			{
				Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался предупредить {target.Name} ({target.Value}), который имеет выше уровень администратора.", 0);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (CheckMe(player, 3) && !RejectPendingPunishment(player, characterData2.UUID))
			{
				characterData2.WarnInfo.Admin[characterData2.Warns] = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
				characterData2.WarnInfo.Reason[characterData2.Warns] = reason;
				characterData2.Warns++;
				characterData2.Unwarn = DateTime.Now.AddDays(14.0);
				if (target.GetFractionId() > 0)
				{
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(target, FractionLogsType.UnInvite, "Получил предупреждение");
				}
				target.RemoveFractionMemberData();
				target.ClearAccessories();
				Customization.ApplyCharacter(target);
				string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
				Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminDisplayName} выдал предупреждение игроку {target.Name}({target.Value}). | {characterData2.Warns}/3. Причина: {reason}", target);
				if (characterData2.Warns >= 3)
				{
					DateTime until = ServerTime.NowMsk.AddMinutes(43200.0);
					characterData2.Warns = 0;
					characterData2.WarnInfo = new WarnInfo();
					Ban.EnforceOnlineBan(target, until, "Warns 3/3", "Server", -2);
				}
				else
				{
					target.Kick("Предупреждение");
				}
				GameLog.Admin(characterData.UUID, "warnPlayer(" + reason + ")", characterData2.UUID);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, $"{adminDisplayName} выдал Вам WARN | {characterData2.Warns}/3. Причина: {reason}", ServerTime.NowMsk);
			}
		}
		catch (Exception ex)
		{
			Log.Write("warnPlayer Exception: " + ex.ToString());
		}
	}

	public static void killTarget(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "kill"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null && AdminUuidActions.KillByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID) == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы убили игрока {target.Name}({target.Value})", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("killTarget Exception: " + ex.ToString());
		}
	}

	public static void ReviveMe(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath))
			{
				sessionData.DeathData.IsReviving = false;
				Ems.ReviveFunc(player, reviveonplace: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ReviveMe Exception: " + ex.ToString());
		}
	}

	public static void reviveTarget(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "revive"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null && AdminUuidActions.ReviveByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID) == "target_not_dead")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не мёртв.", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("reviveTarget Exception: " + ex.ToString());
		}
	}

	public static void healTarget(ExtPlayer player, ExtPlayer? target, int hp)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "sethp"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				SessionData sessionData = target.GetSessionData();
				if (sessionData != null && target.IsCharacterData() && !sessionData.DeathData.IsDying && hp >= 0 && hp <= 100)
				{
					AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выставил HP({hp}) {target.Name} ({target.Value})", 1, "#636363", highRankActionHide: true, 9);
					AnticheatTac.SetPlayerHealth(target, hp);
					Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Администратор {player.Name} изменил Вам уровень здоровья на {hp}.", 3000);
					GameLog.Admin(characterData.UUID, $"healPlayer({hp})", target.GetCharacterData()?.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("healTarget Exception: " + ex.ToString());
		}
	}

	public static void armorTarget(ExtPlayer player, ExtPlayer? target, int ar)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setar"))
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				HopOffMain(player, target, (ExtPlayer live, ExtPlayer? liveTarget) =>
				{
					armorTarget(live, liveTarget, ar);
				});
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null && ar > 0 && ar <= 100)
			{
				(ItemId Id, int MaxHp) tuple = BodyArmorCatalog.ResolveWarehouseArmor(ItemId.BodyArmor, ar);
				ItemId item = tuple.Id;
				int item2 = tuple.MaxHp;
				ar = Math.Clamp(ar, 1, item2);
				if (NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData2.UUID}", "inventory", item, 1, BodyArmorSerial.BlackMarket(ar, item2)) == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока недостаточно места в инвентаре", 3000);
					return;
				}
				AdminLog(characterData.AdminLVL, $"{SafePlayerName(player)} ({SafePlayerId(player)}) выдал Armor({ar}) {SafePlayerName(target)} ({SafePlayerId(target)})");
				GameLog.Admin(characterData.UUID, $"armorPlayer({ar})", characterData2.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("armorTarget Exception: " + ex.ToString());
		}
	}

	public static void checkGodmode(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "gm"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null || !target.IsCharacterData() || sessionData.DeathData.IsDying)
			{
				return;
			}
			int targetHealth = target.Health;
			if (targetHealth <= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У {target.Name} ({target.Value}) критическое HP, проверка невозможна", 3000);
				return;
			}
			int adminPlayerId = player.Value;
			int adminGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			int targetPlayerId = target.Value;
			int targetGeneration = sessionData.SessionGeneration;
			string targetName = target.Name;
			int targetValue = target.Value;
			AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверил на GM {targetName} ({targetValue})");
			target.Eval("(()=>{const p=global.localplayer;const h=typeof p.getHealth==='function'?p.getHealth():p.health;if(h>1)p.applyDamageTo(1,false);})();");
			Timers.StartOnce(500, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(targetPlayerId, targetGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null)
						{
							ExtPlayer player4;
							if (sessionData2.DeathData.IsDying)
							{
								if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out ExtPlayer player3))
								{
									Notify.Send(player3, NotifyType.Warning, NotifyPosition.BottomCenter, $"У {targetName} ({targetValue}) смерть во время проверки GM", 3000);
								}
							}
							else if (Trigger.TryGetPlayerGeneration(adminPlayerId, adminGeneration, out player4))
							{
								if (player2.Health >= targetHealth)
								{
									Notify.Send(player4, NotifyType.Warning, NotifyPosition.BottomCenter, $"У {targetName} ({targetValue}) возможно есть GM", 3000);
								}
								else
								{
									Notify.Send(player4, NotifyType.Warning, NotifyPosition.BottomCenter, $"У {targetName} ({targetValue}) нет GM", 3000);
									AnticheatTac.SetPlayerHealth(player2, targetHealth);
								}
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("checkGodmode Task Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "checkGodmode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 4181);
			GameLog.Admin(characterData.UUID, "checkGm", target.GetCharacterData()?.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("checkGodmode Exception: " + ex.ToString());
		}
	}

	public static void slapPlayer(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "slap"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null)
				{
					AdminUuidActions.SlapByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("slapPlayer Exception: " + ex.ToString());
		}
	}

	public static void agpsSend(ExtPlayer player, float x, float y, int targetId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "agps"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(targetId);
				if (playerByID == null || !playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
					return;
				}
				if (player == playerByID)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя передать метку себе", 3000);
					return;
				}
				ClientEvents.createWaypoint(playerByID, x, y);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы передали метку игроку {playerByID.Name} ({playerByID.Value})", 3000);
				Notify.Send(playerByID, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + player.Name + " передал Вам метку на карте", 3000);
				AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) передал GPS метку {playerByID.Name} ({playerByID.Value})");
				GameLog.Admin(characterData.UUID, "agps", playerByID.GetCharacterData()?.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("agpsSend Exception: " + ex.ToString());
		}
	}

	public static void checkMoney(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "checkmoney"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				NeptuneEvo.MoneySystem.Bank.Data data = null;
				if (Main.PlayerBankAccs.TryGetValue(characterData2.UUID, out var value))
				{
					data = NeptuneEvo.MoneySystem.Bank.Get(value);
				}
				long value2 = 0L;
				if (data != null)
				{
					value2 = data.Balance;
				}
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "У " + target.Name + " " + Wallet.Format(characterData2.Money) + "$ | Bank: " + Wallet.Format(value2), 3000);
				AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверил денежные средства {target.Name} ({target.Value})");
				GameLog.Admin(characterData.UUID, "checkMoney", characterData2.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("checkMoney Exception: " + ex.ToString());
		}
	}

	public static void teleportTargetToPlayer(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "metp"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				if (CommandsAccess.RankAtLeast(characterData2.AdminLVL, "admin_chat_senior_min") && characterData2.ConfigData.AdminOption.HideMe && characterData.AdminLVL < characterData2.AdminLVL)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок с таким ID не найден", 3000);
					Notify.Send(target, NotifyType.Alert, NotifyPosition.BottomCenter, $"{player.Name} ({player.Value}) попытался телепортировать Вас к себе (/metp)", 3000);
					return;
				}
				AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировал к себе {target.Name} ({target.Value})", 1, "#636363", highRankActionHide: true, 8);
				GameLog.Admin(characterData.UUID, $"metp({player.Position.X}, {player.Position.Y}, {player.Position.Z})", characterData2.UUID);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(target, player.Position, UpdateData.GetPlayerDimension(player), instancedFullVoiceAndRadioReset: false);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы телепортировали " + target.Name + " к себе", 3000);
				EventSys.SendCoolMsg(target, "Телепорт", "Телепорт", player.Name + " телепортировал Вас к себе", "", 7000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("teleportTargetToPlayer Exception: " + ex.ToString());
		}
	}

	public static void freezeTarget(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "fz"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null && AdminUuidActions.FreezeByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID) == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы заморозили игрока " + target.Name, 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("freezeTarget Exception: " + ex.ToString());
		}
	}

	public static void unFreezeTarget(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "unfz"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null && AdminUuidActions.UnfreezeByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData.AdminLVL, characterData2.UUID) == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы разморозили игрока " + target.Name, 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("unFreezeTarget Exception: " + ex.ToString());
		}
	}

	public static void freezeTargetForSoftcheck(ExtPlayer admin, ExtPlayer? target)
	{
		try
		{
			CharacterData characterData = admin.GetCharacterData();
			if (characterData != null)
			{
				freezeTargetForSoftcheck(characterData.UUID, admin.Name, characterData.AdminLVL, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("freezeTargetForSoftcheck Exception: " + ex.ToString());
		}
	}

	public static void freezeTargetForSoftcheck(int adminUuid, string adminName, int adminLvl, ExtPlayer? target)
	{
		try
		{
			if (adminUuid > 0 && target.IsCharacterData())
			{
				AdminLog(adminLvl, $"{adminName} ({adminUuid}) заморозил {target.Name} ({target.Value}) (softcheck)");
				ClientEvents.freeze(target, true);
				GameLog.Admin(adminUuid, "freeze_softcheck", target.GetCharacterData()?.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("freezeTargetForSoftcheck Exception: " + ex.ToString());
		}
	}

	private static string SafePlayerName(ExtPlayer player)
	{
		string name = player.GetName();
		if (!string.IsNullOrEmpty(name))
		{
			return name;
		}
		return player.GetSessionData()?.Name ?? "";
	}

	private static int SafePlayerId(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.Value >= 0)
		{
			return sessionData.Value;
		}
		return player.GetUUID();
	}

	private static void HopOffMain(ExtPlayer player, ExtPlayer? target, Action<ExtPlayer, ExtPlayer?> work)
	{
		if (!Trigger.IsOnMainThread)
		{
			work(player, target);
			return;
		}
		int targetId = ((target != null) ? target.Value : (-1));
		if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
		{
			ExtPlayer arg = null;
			if (targetId >= 0 && Main.PlayerIdToEntity.TryGetValue(targetId, out ExtPlayer value))
			{
				arg = value;
			}
			work(live, arg);
			return Task.CompletedTask;
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HopOffMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 4437) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void giveTargetGun(ExtPlayer player, ExtPlayer? target, string weapon, string serial)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givegun"))
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				HopOffMain(player, target, (ExtPlayer live, ExtPlayer? liveTarget) =>
				{
					giveTargetGun(live, liveTarget, weapon, serial);
				});
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null || !target.IsCharacterData())
			{
				return;
			}
			string text = SafePlayerName(player);
			int num = SafePlayerId(player);
			string text2 = SafePlayerName(target);
			int num2 = SafePlayerId(target);
			if (serial == null || serial.Length != 9)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Серийный номер состоит из 9 символов", 3000);
				return;
			}
			if (!new Regex("^[a-zA-Z0-9]+$").IsMatch(serial))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный ввод серийного номера! Разрешены только буквы и цифры.", 3000);
				return;
			}
			serial = serial.Replace("\\", "").Replace("'", "").Replace("/", "");
			if (!Enum.TryParse<ItemId>(weapon, out var result) || result == ItemId.CarCoupon || ((NeptuneEvo.Chars.Repository.StrongWeapons.Contains(result) || NeptuneEvo.Chars.Repository.HeavyWeapons.Contains(result)) && !CommandsAccess.HasMinAdminRank(player, "givegun_heavy_min")))
			{
				return;
			}
			if (CommandsAccess.HasMinAdminRank(player, "givegun_full_min") || (!CommandsAccess.HasMinAdminRank(player, "givegun_full_min") && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(result, out ItemsInfo value) && (value.functionType == newItemType.Weapons || value.functionType == newItemType.MeleeWeapons)))
			{
				if (WeaponRepository.GiveWeapon(target, result, serial) != -1)
				{
					AdminLog(characterData.AdminLVL, $"{text} ({num}) выдал оружие ({weapon}|{serial}) {text2} ({num2})");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы выдали игроку " + text2 + " оружие (" + weapon + ")", 3000);
					GameLog.Admin(characterData.UUID, "giveGun(" + weapon + "," + serial + ")", target.GetCharacterData()?.UUID);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Доступно с 8 уровня администрирования.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"giveTargetGun Exception: {arg}");
		}
	}

	public static void giveTargetCar(ExtPlayer player, ExtPlayer? target, string vehicle)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "carcoupon"))
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				HopOffMain(player, target, (ExtPlayer live, ExtPlayer? liveTarget) =>
				{
					giveTargetCar(live, liveTarget, vehicle);
				});
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(target == null))
			{
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 != null && NeptuneEvo.Chars.Repository.isFreeSlots(target, ItemId.CarCoupon) == 0)
				{
					NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData2.UUID}", "inventory", ItemId.CarCoupon, 1, vehicle);
					string text = SafePlayerName(player);
					int num = SafePlayerId(player);
					string text2 = SafePlayerName(target);
					int num2 = SafePlayerId(target);
					AdminLog(characterData.AdminLVL, $"{text} ({num}) выдал купон на машину ({vehicle}) {text2} ({num2})");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы выдали игроку " + text2 + " купон на машину (" + vehicle + ")", 3000);
					GameLog.Admin(characterData.UUID, "giveCarC(" + vehicle + ")", characterData2.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveTargetCar Exception: " + ex.ToString());
		}
	}

	public static void giveTargetSkin(ExtPlayer player, ExtPlayer? target, string pedModel)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setskin") || player.GetCharacterData() == null)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null || target == null || target.GetCharacterData() == null)
			{
				return;
			}
			if (pedModel.Equals("-1"))
			{
				if (sessionData.AdminSkin)
				{
					sessionData.AdminSkin = false;
					target.SetDefaultSkin();
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы восстановили игроку внешность", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игроку не меняли внешность", 3000);
				}
				return;
			}
			PedHash pedHash = NAPI.Util.PedNameToModel(pedModel);
			if (pedHash != 0)
			{
				sessionData.AdminSkin = true;
				target.SetSkin(pedHash);
				AnticheatTac.SyncExpectedSkin(target);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы сменили игроку " + target.Name + " внешность на (" + pedModel + ")", 3000);
			}
			else if (!CommandsAccess.HasMinAdminRank(player, "skin_custom_hash_min"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Внешности с таким названием не было найдено", 3000);
			}
			else
			{
				sessionData.AdminSkin = true;
				target.SetSkin(NAPI.Util.GetHashKey(pedModel));
				AnticheatTac.SyncExpectedSkin(target);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы сменили игроку " + target.Name + " внешность на (" + pedModel + ")", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveTargetSkin Exception: " + ex.ToString());
		}
	}

	public static void giveTargetClothes(ExtPlayer player, ExtPlayer? target, string weapon, string serial)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "giveclothes"))
			{
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				HopOffMain(player, target, (ExtPlayer live, ExtPlayer? liveTarget) =>
				{
					giveTargetClothes(live, liveTarget, weapon, serial);
				});
			}
			else
			{
				if (target == null)
				{
					return;
				}
				CharacterData characterData = target.GetCharacterData();
				if (characterData != null)
				{
					serial = (serial ?? "").Replace("\\", "").Replace("'", "").Replace("/", "");
					if (serial.Length < 6 || serial.Length > 12)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Серийный номер состоит из 6-12 символов", 3000);
						return;
					}
					if (!Enum.TryParse<ItemId>(weapon, ignoreCase: true, out var result) || !NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(result))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный предмет", 3000);
						return;
					}
					if (NeptuneEvo.Chars.Repository.ItemsInfo[result].functionType != newItemType.Clothes)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этой командой можно выдавать только предметы одежды", 3000);
						return;
					}
					if (NeptuneEvo.Chars.Repository.isFreeSlots(target, result, 1, send: false) != 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока недостаточно места в инвентаре", 3000);
						return;
					}
					if (NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData.UUID}", "inventory", result, 1, serial) == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать одежду", 3000);
						return;
					}
					GameLog.Admin(player.GetCharacterData()?.UUID, "giveClothes(" + weapon + "," + serial + ")", characterData.UUID);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы выдали игроку " + SafePlayerName(target) + " одежду (" + weapon.ToString() + ")", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveTargetClothes Exception: " + ex.ToString());
		}
	}

	public static void takeTargetGun(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "delgun"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && target.IsCharacterData())
				{
					NeptuneEvo.Chars.Repository.RemoveAllWeapons(target, ammo: true);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы забрали у игрока " + target.Name + " всё оружие", 3000);
					AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) забрал все оружия {target.Name} ({target.Value})");
					GameLog.Admin(characterData.UUID, "takeGuns", target.GetCharacterData()?.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("takeTargetGun Exception: " + ex.ToString());
		}
	}

	private static bool takeTargetMilitaryTicketInternal(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (target == null || !target.IsCharacterData())
			{
				return false;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return false;
			}
			if (characterData2.Licenses == null || characterData2.Licenses.Count <= 9 || !characterData2.Licenses[9])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока " + target.Name + " нет военного билета", 3000);
				return false;
			}
			characterData2.Licenses[9] = false;
			NeptuneEvo.Character.Save.Repository.SaveLicenses(target);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы изъяли военный билет у игрока " + target.Name, 3000);
			Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "У вас изъят военный билет администратором " + player.Name, 3000);
			AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) изъял военный билет у {target.Name} ({target.Value})");
			GameLog.Admin(characterData.UUID, "takeMilitaryTicket", characterData2.UUID);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("takeTargetMilitaryTicketInternal Exception: " + ex.ToString());
			return false;
		}
	}

	public static void takeTargetMilitaryTicket(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "delmilitaryticket"))
			{
				takeTargetMilitaryTicketInternal(player, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("takeTargetMilitaryTicket Exception: " + ex.ToString());
		}
	}

	public static void takeOfflineTargetMilitaryTicket(ExtPlayer player, string targetName)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offdelmilitaryticket", (string resolved) =>
			{
				takeOfflineTargetMilitaryTicket(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offdelmilitaryticket"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
			if (extPlayer.IsCharacterData())
			{
				if (takeTargetMilitaryTicketInternal(player, extPlayer))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offdelmilitaryticket заменён на delmilitaryticket", 3000);
				}
				return;
			}
			int targetUuid = Main.PlayerUUIDs[targetName];
			int adminUuid = characterData.UUID;
			string adminName = player.Name;
			int adminValue = player.Value;
			int adminLvl = characterData.AdminLVL;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					Characters characters = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Characters, (Characters c) => c.Uuid == targetUuid);
					if (characters == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не найден", 3000);
						return;
					}
					List<bool> list = CharacterJsonCodec.DeserializeLicenses(characters.Licenses);
					if (list.Count <= 9 || !list[9])
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока " + targetName.Replace('_', ' ') + " нет военного билета", 3000);
						return;
					}
					list[9] = false;
					await db.Characters.Where((Characters c) => c.Uuid == targetUuid).Set((Characters c) => c.Licenses, CharacterJsonCodec.SerializeBoolFlags(list)).UpdateAsync();
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы изъяли военный билет у " + targetName.Replace('_', ' ') + " (оффлайн)", 3000);
					AdminLog(adminLvl, $"{adminName} ({adminValue}) изъял военный билет у {targetName.Replace('_', ' ')} (оффлайн)");
					GameLog.Admin(adminUuid, "takeMilitaryTicketOffline", targetUuid);
				}
				catch (Exception ex2)
				{
					Log.Write("takeOfflineTargetMilitaryTicket SetTask Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "takeOfflineTargetMilitaryTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Admin.cs", 4779) != TaskQueueAdmitResult.Accepted && extPlayer != null)
			{
				Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("takeOfflineTargetMilitaryTicket Exception: " + ex.ToString());
		}
	}

	public static void CMD_Cnum(ExtPlayer player, ExtPlayer? target, string a)
	{
		try
		{
			if (player.GetCharacterData() == null || !target.IsCharacterData())
			{
				return;
			}
			int num = target.GetCharacterData()?.UUID ?? 0;
			if (!Roulette.RouletteMap.ContainsValue(a) || num <= 0 || !Roulette.PlayerData.TryGetValue(num, out RoulettePlayerData value) || Roulette.RouletteTables.Count <= value.SelectedTable)
			{
				return;
			}
			NeptuneEvo.NewCasino.Table table = Roulette.RouletteTables[value.SelectedTable];
			if (!table.Process)
			{
				KeyValuePair<int, string> keyValuePair = Roulette.RouletteMap.FirstOrDefault((KeyValuePair<int, string> p) => p.Value.Equals(a));
				if (!keyValuePair.Equals(default(KeyValuePair<int, string>)))
				{
					table.Win = keyValuePair.Key;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, keyValuePair.Value ?? "", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Cnum Exception: " + ex.ToString());
		}
	}

	public static void CMD_Chnum(ExtPlayer player, int a)
	{
		try
		{
			if (player.GetCharacterData() != null && a >= 1 && a <= 6 && Horses.curentScreen == 0 && Horses.GameStatus == Horses.horsesStatus.Betting)
			{
				Horses.WinHorse = a;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Лошадь #{a}", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Chnum Exception: " + ex.ToString());
		}
	}

	public static void CMD_Cinum(ExtPlayer player, int a, byte b, byte c)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(a);
			SessionData sessionData = playerByID.GetSessionData();
			if (sessionData == null || !playerByID.IsCharacterData())
			{
				return;
			}
			if (b == byte.MaxValue || c == byte.MaxValue)
			{
				sessionData.CaseWin = byte.MaxValue;
				sessionData.CaseItemWin = byte.MaxValue;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "RESET", 1000);
			}
			else
			{
				if (b >= NeptuneEvo.Chars.Repository.RouletteCasesData.Count)
				{
					return;
				}
				RouletteCaseData rouletteCaseData = NeptuneEvo.Chars.Repository.RouletteCasesData[b];
				if (rouletteCaseData == null)
				{
					return;
				}
				CharacterData characterData = playerByID.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				List<RouletteItemData> list = NeptuneEvo.Chars.Repository.RouletteItemsForGender(rouletteCaseData, characterData.Gender);
				if (list != null && c < list.Count)
				{
					RouletteItemData rouletteItemData = list[c];
					if (rouletteItemData != null)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, rouletteCaseData.Name + " - " + rouletteItemData.Name, 1000);
						sessionData.CaseWin = b;
						sessionData.CaseItemWin = c;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Cinum Exception: " + ex.ToString());
		}
	}

	public static void adminSMS(ExtPlayer player, ExtPlayer? target, string message)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "asms"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && target.IsCharacterData() && !(player == target))
				{
					Trigger.SendChatMessage(target, $"{ChatColors.Report}Администратор {player.Name} ({player.Value}): {message}");
					Trigger.SendToAdmins(characterData.AdminLVL, $"{ChatColors.Report}[A][ASMS] {player.Name} ({player.Value}) для {target.Name} ({target.Value}): {message}", 0);
					EventSys.SendCoolMsg(target, "Администрация", player.Name ?? "", message ?? "", "", 8000);
					GameLog.Admin(characterData.UUID, "aSMS(" + message + ")", target.GetCharacterData()?.UUID);
					ClientEvents.StartDangerButtonSound_client(target, "polic/icq");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("adminSMS Exception: " + ex.ToString());
		}
	}

	public static void checkKill(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "checkkill"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || target == null)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.DeathData.LastDeath == null)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У " + target.Name + " нет данных последней смерти.", 2500);
					return;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, sessionData.DeathData.LastDeath, 7000);
				AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверил данные последней смерти {target.Name} ({target.Value})");
				GameLog.Admin(characterData.UUID, "checkKill", target.GetCharacterData()?.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("checkKill Exception: " + ex.ToString());
		}
	}

	public static void adminChat(ExtPlayer player, string message)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "a"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			GameLog.AddInfo($"(AChat) player({characterData.UUID}) {message}");
			message = (CommandsAccess.HasMinAdminRank(player, "admin_chat_senior_min") ? $"{ChatColors.AdminChat}[A] {ChatColors.HAdmin}{player.Name}{ChatColors.AdminChat} ({player.Value}): {message}" : $"{ChatColors.AdminChat}[A] {ChatColors.LAdmin}{player.Name}{ChatColors.AdminChat} ({player.Value}): {message}");
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				CharacterData characterData2 = item.GetCharacterData();
				if (characterData2 != null && CommandsAccess.RankAtLeast(characterData2.AdminLVL, "listed_admin_min"))
				{
					Trigger.SendChatMessage(item, message);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("adminChat Exception: " + ex.ToString());
		}
	}

	public static void adminGlobal(ExtPlayer player, string message)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "global"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!CommandsAccess.HasMinAdminRank(player, "admin_global_wordfilter_bypass_min") && Main.stringGlobalBlock.Any((string c) => message.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в глобале: {message}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				return;
			}
			if (CommandsAccess.HasMinAdminRank(player, "admin_global_direct_min"))
			{
				NAPI.Chat.SendChatMessageToAll(CommandsAccess.AdminPrefixChat + player.Name.Replace('_', ' ') + ": " + message);
				GameLog.Admin(player.GetCharacterData()?.UUID, "global(" + message + ")");
				EventSys.SendPlayersToEvent("Администрация", player.Name ?? "", message ?? "", "", 10000);
				return;
			}
			int queueId = 0;
			RunWithAdminQueuesLock(() =>
			{
				queueId = GlobalID++;
				GlobalQueue.Add(queueId, (message, player.Name, characterData.AdminLVL, DateTime.Now.AddSeconds(60.0)));
			});
			Trigger.SendToAdmins(2, "!{#FFB833}" + $"[A] Запрос от {player.Name} ({player.Value}) на global({message}). Чтобы подтвердить действие - введите: /accept {queueId}", 0);
		}
		catch (Exception ex)
		{
			Log.Write("adminGlobal Exception: " + ex.ToString());
		}
	}

	public static void adminMsg(ExtPlayer player, string message)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "msg") && player.GetCharacterData() != null)
			{
				if (!CommandsAccess.HasMinAdminRank(player, "admin_msg_wordfilter_bypass_min") && Main.stringGlobalBlock.Any((string c) => message.Contains(c)))
				{
					Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в глобале: {message}", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				}
				else
				{
					NAPI.Chat.SendChatMessageToAll("!{#006400}" + player.Name.Replace('_', ' ') + ": " + message);
					GameLog.Admin(player.GetCharacterData()?.UUID, "global(" + message + ")");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("adminMsg Exception: " + ex.ToString());
		}
	}

	public static void adminGlobalAccept(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "accept"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			(string text, string admName, int admLvl, DateTime exp)? entry = null;
			RunWithAdminQueuesLock(() =>
			{
				if (GlobalQueue.TryGetValue(id, out (string, string, int, DateTime) value2))
				{
					entry = value2;
				}
			});
			if (!entry.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, запроса подтверждения global с таким ID не существует.", 3000);
				return;
			}
			if (entry.Value.exp < DateTime.Now)
			{
				RunWithAdminQueuesLock(() =>
				{
					GlobalQueue.Remove(id);
				});
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Время выполнения запроса истекло (60 секунд).", 3000);
				return;
			}
			if (entry.Value.admName == player.Name)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтвердить может только другой администратор!", 3000);
				return;
			}
			bool removed = false;
			RunWithAdminQueuesLock(() =>
			{
				if (GlobalQueue.ContainsKey(id))
				{
					GlobalQueue.Remove(id);
					removed = true;
				}
			});
			if (removed)
			{
				AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) подтвердил запрос на global({entry.Value.admName})", 2, "#FFB833", highRankActionHide: true, 8);
				NAPI.Chat.SendChatMessageToAll(CommandsAccess.AdminPrefixChat + entry.Value.admName.Replace('_', ' ') + ": " + entry.Value.text);
				GameLog.Admin(Main.PlayerUUIDs.TryGetValue(entry.Value.admName, out var value) ? new int?(value) : ((int?)null), "global(" + entry.Value.text + ")");
				GameLog.Admin(player.GetCharacterData()?.UUID, "globalAccept(" + entry.Value.admName + ")");
			}
		}
		catch (Exception ex)
		{
			Log.Write("adminGlobalAccept Exception: " + ex.ToString());
		}
	}

	public static void sendPlayerToDemorgan(ExtPlayer admin, ExtPlayer? target, int time, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(admin, "jail") || target.GetSessionData() == null || !target.IsCharacterData())
			{
				return;
			}
			if (time < 5 || time > 10080)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать Jail больше, чем на 10080 минут", 3000);
			}
			else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {admin.Name} ({admin.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(admin);
			}
			else
			{
				if (!CheckMe(admin, 2))
				{
					return;
				}
				int seconds = time * 60;
				string text = DurationFormat.FromMinutes(time);
				if (target == null)
				{
					return;
				}
				CharacterData characterData = target.GetCharacterData();
				if (characterData != null)
				{
					string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(admin);
					if (!RejectPendingPunishment(admin, characterData.UUID))
					{
						Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminDisplayName} посадил в деморган {target.Name}({target.Value}) на {text}. Причина: {reason}", target);
						NeptuneEvo.Core.Demorgan.Repository.EnterDemorgan(target, adminDisplayName, reason, seconds);
						target.Eval("mp.game.audio.playSoundFrontend(-1, \"Deliver_Pick_Up\", \"HUD_FRONTEND_MP_COLLECTABLE_SOUNDS\", true);");
						GameLog.Admin(admin.GetCharacterData()?.UUID, "demorgan(" + text + "," + reason + ")", characterData.UUID);
						EventSys.SendCoolMsg(target, "Администрация", adminDisplayName ?? "", "Отправил Вас в деморган на " + text + ". Причина: " + reason, "", 15000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("sendPlayerToDemorgan Exception: " + ex.ToString());
		}
	}

	public static void releasePlayerFromDemorgan(ExtPlayer player, ExtPlayer? target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "unjail") || target == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.DemorganTime <= 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не находится в спец.тюрьме.", 3000);
				}
				else if (!RejectPendingPunishment(player, characterData.UUID))
				{
					NeptuneEvo.Core.Demorgan.Repository.ReleaseFromDemorgan(target);
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{player.Name} выпустил из деморгана {target.Name} ({target.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, "undemorgan", characterData.UUID);
					EventSys.SendCoolMsg(target, "Администрация", player.Name ?? "", "Выпустил Вас из деморгана. Приятной игры и больше не нарушайте! :)", "", 15000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("releasePlayerFromDemorgan Exception: " + ex.ToString());
		}
	}

	public static void StartGunbanTimer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			if (sessionData.TimersData.GunBanTimer != null)
			{
				Timers.Stop(sessionData.TimersData.GunBanTimer);
			}
			int playerId = player.Value;
			int generation = sessionData.SessionGeneration;
			string timerId = Guid.NewGuid().ToString();
			sessionData.TimersData.GunBanTimer = timerId;
			if (Timers.Start(timerId, 1000, () =>
			{
				timer_gunban(playerId, generation, sessionData, characterData, timerId);
			}, isnapitask: true) == null && string.Equals(sessionData.TimersData.GunBanTimer, timerId, StringComparison.Ordinal))
			{
				sessionData.TimersData.GunBanTimer = null;
			}
		}
	}

	public static void StartMuteTimer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			if (sessionData.TimersData.MuteTimer != null)
			{
				Timers.Stop(sessionData.TimersData.MuteTimer);
			}
			int playerId = player.Value;
			int generation = sessionData.SessionGeneration;
			string timerId = Guid.NewGuid().ToString();
			sessionData.TimersData.MuteTimer = timerId;
			if (Timers.Start(timerId, 1000, () =>
			{
				timer_mute(playerId, generation, sessionData, characterData, timerId);
			}, isnapitask: true) == null && string.Equals(sessionData.TimersData.MuteTimer, timerId, StringComparison.Ordinal))
			{
				sessionData.TimersData.MuteTimer = null;
			}
		}
	}

	private static void timer_gunban(int playerId, int generation, SessionData sessionData, CharacterData characterData, string timerId)
	{
		try
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player) && player.GetSessionData() == sessionData && player.GetCharacterData() == characterData && string.Equals(sessionData.TimersData.GunBanTimer, timerId, StringComparison.Ordinal) && !PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID) && characterData.Ungunban-- <= 0 && sessionData.TimersData.GunBanTimer != null)
			{
				Timers.Stop(sessionData.TimersData.GunBanTimer);
				sessionData.TimersData.GunBanTimer = null;
				characterData.Ungunban = 0;
				ClientEvents.client_removeEffect_Hud(player, "gunban");
				if (characterData.DemorganTime <= 0)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Gunban был снят, не нарушайте больше!", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Gunban был снят, но воспользоваться оружием вы сможете после истечения срока другого наказания.", 10000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("timer_gunban Exception: " + ex.ToString());
		}
	}

	private static void timer_mute(int playerId, int generation, SessionData sessionData, CharacterData characterData, string timerId)
	{
		try
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player) && player.GetSessionData() == sessionData && player.GetCharacterData() == characterData && string.Equals(sessionData.TimersData.MuteTimer, timerId, StringComparison.Ordinal) && !PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID) && characterData.Unmute-- <= 0 && sessionData.TimersData.MuteTimer != null)
			{
				Timers.Stop(sessionData.TimersData.MuteTimer);
				sessionData.TimersData.MuteTimer = null;
				characterData.Unmute = 0;
				characterData.VoiceMuted = false;
				player.SetSharedData("vmuted", false);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Mute был снят, не нарушайте больше!", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("timer_mute Exception: " + ex.ToString());
		}
	}

	[CustomEvent("saveCamCoords")]
	public void ClientEvent_SaveCamCoords(ExtPlayer player, string msg, float posX, float posY, float posZ, float rotX, float rotY, float rotZ, float camFov)
	{
		if (!InboundArgs.saveCamCoordsArgs.TryParse(new object[8] { msg, posX, posY, posZ, rotX, rotY, rotZ, camFov }, out var dto, out var _))
		{
			return;
		}
		msg = dto.A0;
		posX = dto.A1;
		posY = dto.A2;
		posZ = dto.A3;
		rotX = dto.A4;
		rotY = dto.A5;
		rotZ = dto.A6;
		camFov = dto.A7;
		try
		{
			if (player.IsCharacterData())
			{
				saveCamCoords(player, msg, posX, posY, posZ, rotX, rotY, rotZ, camFov);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_SaveCamCoords Exception: " + ex.ToString());
		}
	}

	[CustomEvent("agps")]
	public void ClientEvent_Agps(ExtPlayer player, float x, float y, int targetId)
	{
		try
		{
			agpsSend(player, x, y, targetId);
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_Agps Exception: " + ex.ToString());
		}
	}

	[CustomEvent("saveEspState")]
	public void ClientEvent_SaveEspState(ExtPlayer player, byte state)
	{
		if (!InboundArgs.saveEspStateArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = (byte)dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 1)
			{
				characterData.ConfigData.AdminOption.ESP = state;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_SaveEspState Exception: " + ex.ToString());
		}
	}

	public static bool RespawnFractionCar(ExtVehicle vehicle, bool isEvacuation = false)
	{
		try
		{
			if (vehicle == null)
			{
				return false;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return false;
			}
			if (!isEvacuation && DateTime.Now < vehicleLocalData.ExitTime)
			{
				return false;
			}
			if (vehicleLocalData.LoaderMats != null)
			{
				ExtPlayer loaderMats = vehicleLocalData.LoaderMats;
				SessionData sessionData = loaderMats.GetSessionData();
				if (sessionData != null)
				{
					Notify.Send(loaderMats, NotifyType.Warning, NotifyPosition.BottomCenter, "Загрузка материалов отменена, так как машина покинула чекпоинт", 3000);
					if (sessionData.TimersData.LoadMatsTimer != null)
					{
						Timers.Stop(sessionData.TimersData.LoadMatsTimer);
						sessionData.TimersData.LoadMatsTimer = null;
					}
				}
			}
			return Configs.RespawnFractionCar(vehicle, isEvacuation);
		}
		catch (Exception ex)
		{
			Log.Write("RespawnFractionCar Exception: " + ex.ToString());
		}
		return false;
	}
}
