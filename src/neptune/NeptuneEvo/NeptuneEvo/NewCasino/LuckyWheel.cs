using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

internal class LuckyWheel : Script
{
	private static readonly nLog Log = new nLog("NewCasino.LuckyWheel");

	private static readonly Vector3 WheelPosition = new Vector3(1111.052f, 229.857f, -49.64f);

	private static readonly Vector3 PrizeVehiclePosition = new Vector3(1099.867f, 220.1293f, -49.15f);

	private const float PrizeVehicleHeading = 245.9566f;

	private const long PrizeVehicleMinPrice = 1000000000L;

	private const float WheelMaxDistance = 3.5f;

	private const float PrizeVehicleMaxDistance = 8f;

	private const string PrizeVehiclePlate = "ROULETTE";

	private static readonly ConcurrentDictionary<int, byte> ClaimingPlayers = new ConcurrentDictionary<int, byte>();

	private const string PrizeVehicleWatchdogId = "casinoPrizeVehicle";

	private const int PrizeVehicleWatchdogMs = 30000;

	private static DateTime WaitFor { get; set; }

	private static int BlockTimeSeconds { get; } = 21;

	public static string DailyPrizeVehicleModel { get; private set; } = "bolide";

	public static bool IsReplacingPrizeVehicle { get; private set; }

	public static void Init()
	{
		try
		{
			PickDailyPrizeVehicle();
			SpawnPrizeVehicle();
			if (string.IsNullOrWhiteSpace(DailyPrizeVehicleModel))
			{
				Log.Write("Init: DailyPrizeVehicleModel empty after pick", nLog.Type.Warn);
			}
			if (VehicleManager.CasinoVeh == null || !VehicleManager.CasinoVeh.Exists)
			{
				Log.Write("Init: prize vehicle missing after spawn model=" + DailyPrizeVehicleModel, nLog.Type.Warn);
			}
			Timers.Start("casinoPrizeVehicle", 30000, EnsurePrizeVehicle, isnapitask: true);
		}
		catch (Exception arg)
		{
			Log.Write($"Init Exception: {arg}");
		}
	}

	public static void EnsurePrizeVehicle()
	{
		try
		{
			if (!IsReplacingPrizeVehicle && !IsPrizeVehicleHealthy(VehicleManager.CasinoVeh))
			{
				Log.Write("EnsurePrizeVehicle: missing/invalid, respawning model=" + DailyPrizeVehicleModel, nLog.Type.Warn);
				SpawnPrizeVehicle();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnsurePrizeVehicle Exception: {arg}");
		}
	}

	private static bool IsPrizeVehicleHealthy(ExtVehicle? veh)
	{
		if (veh == null || !veh.Exists)
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = veh.GetVehicleLocalData();
		if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Casino)
		{
			return false;
		}
		if (vehicleLocalData.IsDeath || veh.Health < 1f)
		{
			return false;
		}
		if (veh.Position.DistanceTo(PrizeVehiclePosition) > 8f)
		{
			return false;
		}
		if (!Main.GetSharedData(veh, "CASINO_PRIZE_VEH", defaultValue: false))
		{
			return false;
		}
		return true;
	}

	public static void AdminReset()
	{
		WaitFor = default;
		PickDailyPrizeVehicle();
		SpawnPrizeVehicle();
	}

	private static List<string> GetEligiblePrizeVehicles()
	{
		return (from kv in BusinessManager.VehInfosData
			where kv.Value != null && kv.Value.salon == BusinessManager.AutoSaloType.Motors && kv.Value.price > 1000000000 && !string.IsNullOrWhiteSpace(kv.Key)
			select kv.Key).ToList();
	}

	private static void PickDailyPrizeVehicle()
	{
		List<string> list = GetEligiblePrizeVehicles();
		if (list.Count == 0)
		{
			list = (from kv in BusinessManager.VehInfosData
				where kv.Value != null && kv.Value.salon == BusinessManager.AutoSaloType.Motors && kv.Value.price > 0 && !string.IsNullOrWhiteSpace(kv.Key)
				select kv.Key).ToList();
		}
		DailyPrizeVehicleModel = ((list.Count > 0) ? list[CasinoSecureRandom.Next(0, list.Count)] : "bolide");
		Log.Write($"Daily prize vehicle: {DailyPrizeVehicleModel} (pool={list.Count})");
	}

	public static void SpawnPrizeVehicle()
	{
		try
		{
			IsReplacingPrizeVehicle = true;
			DeleteOldPrizeVehicleSync();
			if (string.IsNullOrWhiteSpace(DailyPrizeVehicleModel))
			{
				DailyPrizeVehicleModel = "bolide";
			}
			ExtVehicle extVehicle = TryCreatePrizeVehicle(DailyPrizeVehicleModel);
			if (extVehicle == null || !extVehicle.Exists)
			{
				string dailyPrizeVehicleModel = DailyPrizeVehicleModel;
				PickDailyPrizeVehicle();
				if (string.Equals(DailyPrizeVehicleModel, dailyPrizeVehicleModel, StringComparison.OrdinalIgnoreCase))
				{
					DailyPrizeVehicleModel = "bolide";
				}
				Log.Write("SpawnPrizeVehicle failed model=" + dailyPrizeVehicleModel + ", retry=" + DailyPrizeVehicleModel, nLog.Type.Warn);
				extVehicle = TryCreatePrizeVehicle(DailyPrizeVehicleModel);
			}
			if ((extVehicle == null || !extVehicle.Exists) && !string.Equals(DailyPrizeVehicleModel, "bolide", StringComparison.OrdinalIgnoreCase))
			{
				DailyPrizeVehicleModel = "bolide";
				extVehicle = TryCreatePrizeVehicle(DailyPrizeVehicleModel);
			}
			if (extVehicle == null || !extVehicle.Exists)
			{
				VehicleManager.CasinoVeh = null;
				Log.Write("SpawnPrizeVehicle failed after retry model=" + DailyPrizeVehicleModel, nLog.Type.Warn);
			}
			else
			{
				AnchorPrizeVehicle(extVehicle);
				VehicleManager.CasinoVeh = extVehicle;
			}
		}
		catch (Exception arg)
		{
			VehicleManager.CasinoVeh = null;
			Log.Write($"SpawnPrizeVehicle Exception: {arg}");
		}
		finally
		{
			IsReplacingPrizeVehicle = false;
		}
	}

	private static void DeleteOldPrizeVehicleSync()
	{
		ExtVehicle casinoVeh = VehicleManager.CasinoVeh;
		VehicleManager.CasinoVeh = null;
		if (casinoVeh == null || !casinoVeh.Exists)
		{
			return;
		}
		try
		{
			if (VehicleStreaming.VehiclesDelele.Contains(casinoVeh))
			{
				VehicleStreaming.VehiclesDelele.Remove(casinoVeh);
			}
			VehicleLocalData vehicleLocalData = casinoVeh.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				VehicleStreaming.DeleteVehicleData(casinoVeh, vehicleLocalData.Access);
			}
			else
			{
				VehicleStreaming.DeleteVehicleData(casinoVeh, VehicleAccess.Casino, "ROULETTE");
			}
			if (casinoVeh.Exists)
			{
				casinoVeh.Delete();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DeleteOldPrizeVehicleSync Exception: {arg}");
			try
			{
				if (casinoVeh.Exists)
				{
					VehicleStreaming.DeleteVehicle(casinoVeh);
				}
			}
			catch (Exception arg2)
			{
				Log.Write($"DeleteOldPrizeVehicleSync fallback Exception: {arg2}");
			}
		}
	}

	private static ExtVehicle? TryCreatePrizeVehicle(string model)
	{
		if (string.IsNullOrWhiteSpace(model))
		{
			model = "bolide";
		}
		return VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(model), PrizeVehiclePosition, 245.9566f, 121, 13, "ROULETTE", byte.MaxValue, locked: true, engine: false, 0u, 0, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Casino);
	}

	private static void AnchorPrizeVehicle(ExtVehicle veh)
	{
		if (!(veh == null) && veh.Exists)
		{
			veh.Repair();
			veh.Health = 1000f;
			VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(veh);
			veh.Position = PrizeVehiclePosition;
			veh.Rotation = new Vector3(0f, 0f, 245.9566f);
			VehicleStreaming.SetEngineState(veh, status: false);
			veh.SetSharedData("CASINO_PRIZE_VEH", true);
			VehicleSlapperDetectMonitor.AfterServerMovedVehicle(veh);
			VehicleLocalData vehicleLocalData = veh.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.IsDeath = false;
				vehicleLocalData.IsTicket = false;
				vehicleLocalData.ExitTime = DateTime.MaxValue;
			}
			veh.SetSharedData("isTicket", false);
		}
	}

	private static bool IsNearLuckyWheel(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return false;
		}
		return player.Position.DistanceTo(WheelPosition) <= 3.5f;
	}

	private static bool CanBeginSpin(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (player.IsCharacterData() && sessionData != null && sessionData.LoggedIn && characterData != null && characterData.ArrestTime == 0 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.DeathData.IsReviving && !player.IsInVehicle && IsNearLuckyWheel(player))
		{
			return !player.HasSharedData("LUCKY_WHEEL_CALL");
		}
		return false;
	}

	private static void ComeToLuckyWheel(ExtPlayer player)
	{
		if (player.HasSharedData("LUCKY_WHEEL_CALL"))
		{
			return;
		}
		if (!CanBeginSpin(player) || NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
		{
			CasinoUi.UnlockLuckyWheel(player);
			return;
		}
		if (DateTime.Now < WaitFor || !ClaimingPlayers.TryAdd(player.Value, 0))
		{
			CasinoUi.UnlockLuckyWheel(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Колесо занято. Дождитесь окончания вращения.", 3000);
			return;
		}
		int uuid = player.GetUUID();
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		WaitFor = DateTime.Now.AddSeconds(BlockTimeSeconds);
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				WheelSpinService.BeginResult result = await WheelSpinService.BeginAsync(live, (ExtPlayer current) =>
				{
					if (current.GetUUID() == uuid)
					{
						SessionData? sessionData = current.GetSessionData();
						if (sessionData != null && sessionData.SessionGeneration == generation)
						{
							return CanBeginSpin(current);
						}
					}
					return false;
				}).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (live.IsCharacterData() && live.GetUUID() == uuid)
					{
						SessionData? sessionData = live.GetSessionData();
						if (sessionData != null && sessionData.SessionGeneration == generation)
						{
							if (!result.Ok || result.Spin == null)
							{
								WaitFor = DateTime.Now;
								CasinoUi.UnlockLuckyWheel(live);
								ExtPlayer player2 = live;
								string? error = result.Error;
								Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, (error != null && error.Contains("spin_pending")) ? "Предыдущее вращение ещё обрабатывается." : "Нет доступных вращений. Дождитесь бесплатного жетона или положите счастливый пенни в инвентарь.", 4000);
							}
							else
							{
								string id = result.Spin.Id;
								live.SetSharedData("LUCKY_WHEEL_SPIN_ID", id);
								live.SetSharedData("LUCKY_WHEEL_CALL", true);
								live.SetSharedData("LUCKY_WHEEL_WIN", result.Spin.WheelSlot);
								Trigger.StopAnimation(live);
								Main.OnAntiAnim(live);
								ClientEvents.luckywheel_come(live, result.Spin.WheelSlot);
								int playerId = live.Value;
								Timers.StartOnce(25000, () =>
								{
									if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player3) && player3.HasSharedData("LUCKY_WHEEL_SPIN_ID") && player3.GetSharedData<string>("LUCKY_WHEEL_SPIN_ID") == id)
									{
										FinishSpin(player3);
									}
								}, isnapitask: true, "ComeToLuckyWheel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 310);
							}
						}
					}
				}, "ComeToLuckyWheel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 288).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ComeToLuckyWheel payment: {arg}");
				await Trigger.RunOnMainThreadAsync(() =>
				{
					CasinoUi.UnlockLuckyWheel(live);
				}, "ComeToLuckyWheel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 322).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				ClaimingPlayers.TryRemove(live.Value, out var _);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ComeToLuckyWheel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 281) != TaskQueueAdmitResult.Accepted)
		{
			WaitFor = DateTime.Now;
			ClaimingPlayers.TryRemove(player.Value, out var _);
			CasinoUi.UnlockLuckyWheel(player);
		}
	}

	private static void SpinLuckyWheel(ExtPlayer player)
	{
		if (!IsNearLuckyWheel(player))
		{
			CasinoUi.UnlockLuckyWheel(player);
		}
		else if (player.HasSharedData("LUCKY_WHEEL_WIN") && player.HasSharedData("LUCKY_WHEEL_CALL"))
		{
			player.SetSharedData("LUCKY_WHEEL_CALL", true);
			ClientEvents.luckywheel_playSpinInRange(player.Position, 100f, Main.GetSharedData(player, "LUCKY_WHEEL_WIN", 0));
		}
		else
		{
			CasinoUi.UnlockLuckyWheel(player);
		}
	}

	private static void FinishSpin(ExtPlayer player)
	{
		if (!player.IsCharacterData() || !player.HasSharedData("LUCKY_WHEEL_SPIN_ID"))
		{
			CasinoUi.UnlockLuckyWheel(player);
		}
		else if (ClaimingPlayers.TryAdd(player.Value, 0))
		{
			int uuid = player.GetUUID();
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			string spinId = player.GetSharedData<string>("LUCKY_WHEEL_SPIN_ID");
			player.ResetSharedData("LUCKY_WHEEL_CALL");
			player.ResetSharedData("LUCKY_WHEEL_WIN");
			player.ResetSharedData("LUCKY_WHEEL_SPIN_ID");
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					string label = await WheelSpinService.CompleteAsync(live, spinId).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (live.IsCharacterData() && live.GetUUID() == uuid)
						{
							SessionData? sessionData = live.GetSessionData();
							if (sessionData != null && sessionData.SessionGeneration == generation)
							{
								CasinoUi.UnlockLuckyWheel(live);
								Main.OffAntiAnim(live);
								if (label == null)
								{
									Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, "Выигрыш сохранён и будет выдан после завершения обработки.", 4000);
								}
								else
								{
									EventSys.SendCoolMsg(live, "Колесо удачи", "Diamond Casino", "Выигрыш: " + label + ". Поздравляем!", "", 3000);
									NeptuneEvo.BattlePass.Repository.UpdateReward(live, 156);
									Zdobich.TryComplete(live, zdobich_quests.LuckyWheel);
								}
							}
						}
					}, "FinishSpin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 370).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"FinishSpin payment: {arg}");
					await Trigger.RunOnMainThreadAsync(() =>
					{
						CasinoUi.UnlockLuckyWheel(live);
						Main.OffAntiAnim(live);
					}, "FinishSpin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 390).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					ClaimingPlayers.TryRemove(live.Value, out var _);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishSpin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 365) != TaskQueueAdmitResult.Accepted)
			{
				ClaimingPlayers.TryRemove(player.Value, out var _);
				CasinoUi.UnlockLuckyWheel(player);
				Main.OffAntiAnim(player);
			}
		}
	}

	[CustomEvent("luckywheel.requestCome")]
	public static void ComeToLuckyWheel_Event(ExtPlayer player)
	{
		ComeToLuckyWheel(player);
	}

	[CustomEvent("luckywheel.requestSpin")]
	public static void SpinLuckyWheel_Event(ExtPlayer player)
	{
		SpinLuckyWheel(player);
	}

	[CustomEvent("startRoll")]
	public static void StartRoll_Event(ExtPlayer player)
	{
		SpinLuckyWheel(player);
	}

	[CustomEvent("luckywheel.finishspin")]
	public static void FinishSpin_Event(ExtPlayer player)
	{
		FinishSpin(player);
	}

	[CustomEvent("luckywheel.getCooldown")]
	public static void GetCooldown_Event(ExtPlayer player)
	{
		Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await WheelSpinService.RefreshAsync(live).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (live.IsCharacterData())
				{
					bool value = WheelSpinService.CanSpin(live, out var remaining);
					ClientEvents.luckywheel_cooldownUpdate(live, value, (int)Math.Ceiling(remaining.TotalSeconds));
				}
			}, "GetCooldown_Event", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 441).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetCooldown_Event", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\LuckyWheel.cs", 438);
	}
}
