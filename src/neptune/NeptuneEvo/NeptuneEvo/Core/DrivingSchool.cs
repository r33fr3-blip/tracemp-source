using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class DrivingSchool : Script
{
	private enum ExamEndReason
	{
		SeatTimeout,
		Abort,
		ExitVehicle,
		FailHp,
		Pass,
		Disconnect
	}

	private static readonly nLog Log = new nLog("Core.DrivingSchool");

	private static int _moneyAttemptSeq;

	private const int SeatTimeoutMs = 20000;

	private const uint ExamDimOffset = 13340u;

	public static Vector3 enterSchool = new Vector3(-929.0728, -2048.9614, 9.536631);

	private static Vector3 exitSchool = new Vector3(-909.9898, -2043.9696, 9.2994995);

	private static List<Vector3> startCourseCoord = new List<Vector3>
	{
		new Vector3(-714.47266, -2218.8108, 5.7312117)
	};

	private static List<Vector3> drivingCoords = new List<Vector3>
	{
		new Vector3(-698.6846, -2218.9638, 5.4438),
		new Vector3(-594.0919, -2252.0454, 5.5948),
		new Vector3(-518.4127, -2163.8156, 7.1273),
		new Vector3(-430.4526, -2159.5283, 9.7572),
		new Vector3(-267.6979, -2194.1989, 9.8079),
		new Vector3(-90.7409, -2156.7377, 9.7731),
		new Vector3(6.508, -2053.5217, 9.7518),
		new Vector3(-224.2945, -1862.1308, 28.4248),
		new Vector3(-273.7565, -1826.3107, 27.0347),
		new Vector3(-446.3153, -1862.953, 18.1328),
		new Vector3(-613.7388, -2018.7169, 16.8334),
		new Vector3(-780.275, -2199.3242, 15.8608),
		new Vector3(-919.061, -2386.2717, 13.4534),
		new Vector3(-1039.119, -2550.3803, 13.2865),
		new Vector3(-1029.3673, -2704.4636, 13.2363),
		new Vector3(-892.6002, -2663.1083, 13.2855),
		new Vector3(-822.5467, -2562.4611, 13.2869),
		new Vector3(-769.8825, -2472.2927, 13.6505),
		new Vector3(-649.0633, -2315.8034, 7.1107),
		new Vector3(-718.6427, -2211.4453, 5.4773)
	};

	private static uint GetExamDimension(int uuid)
	{
		return (uint)(uuid + 13340);
	}

	private static string MakeExamPlate(int uuid)
	{
		string text = Math.Abs(uuid).ToString();
		if (text.Length > 5)
		{
			text = text.Substring(text.Length - 5);
		}
		return "SCH" + text;
	}

	private static void ClearExamColShapes(SessionData sessionData)
	{
		List<ExtColShape> examColShapes = sessionData.DSchoolData.ExamColShapes;
		if (examColShapes == null)
		{
			return;
		}
		foreach (ExtColShape item in examColShapes)
		{
			if (item != null)
			{
				CustomColShape.DeleteColShape(item);
			}
		}
		examColShapes.Clear();
		sessionData.DSchoolData.ExamColShapes = null;
	}

	private static void StopSchoolTimer(SessionData sessionData)
	{
		if (sessionData.TimersData.SchoolTimer != null)
		{
			Timers.Stop(sessionData.TimersData.SchoolTimer);
			sessionData.TimersData.SchoolTimer = null;
		}
	}

	private static void RefundExamFee(ExtPlayer player, FractionData? fractionData)
	{
		int num = EconomyConfig.LicPrices[1];
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && num > 0)
		{
			EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("driving", "lic_refund", characterData.UUID, characterData.UUID, $"refund:{Interlocked.Increment(ref _moneyAttemptSeq)}"), "driving", "lic_refund", characterData.UUID, num, "drivingLicRefund");
		}
		if (fractionData == null)
		{
			return;
		}
		lock (Manager.GetStockLock(fractionData.Id))
		{
			fractionData.Money = Math.Max(0L, fractionData.Money - num);
		}
	}

	private static void EndExam(ExtPlayer player, SessionData sessionData, ExamEndReason reason, bool relocate)
	{
		if (sessionData == null)
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			sessionData.DSchoolData.Phase = DrivingSchoolPhase.Idle;
			Trigger.SetMainTask(() =>
			{
				EndExam(player, sessionData, reason, relocate);
			}, "EndExam", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 126);
			return;
		}
		ExtVehicle vehicle = sessionData.DSchoolData.Vehicle;
		StopSchoolTimer(sessionData);
		sessionData.DSchoolData.Vehicle = null;
		sessionData.DSchoolData.Phase = DrivingSchoolPhase.Idle;
		sessionData.DSchoolData.License = 0;
		sessionData.DSchoolData.Check = 0;
		ClearExamColShapes(sessionData);
		if (player != null && Main.SafeEntityExists(player))
		{
			player.SetData("CHECK", 0);
			ClientEvents.deleteCheckpoint(player, 12.ToString());
		}
		if (vehicle != null && Main.SafeEntityExists(vehicle))
		{
			VehicleStreaming.DeleteVehicle(vehicle);
		}
		if (!(player == null) && Main.SafeEntityExists(player))
		{
			switch (reason)
			{
			case ExamEndReason.SeatTimeout:
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Не удалось сесть в учебный транспорт, деньги возвращены.", 5000);
				break;
			case ExamEndReason.ExitVehicle:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы покинули транспорт.", 3000);
				break;
			case ExamEndReason.FailHp:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы провалили экзамен.", 3000);
				break;
			case ExamEndReason.Pass:
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно сдали экзамен.", 3000);
				break;
			}
			if (relocate)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exitSchool, 0u, instancedFullVoiceAndRadioReset: false);
			}
		}
	}

	private static void ConfirmExamSeated(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.DSchoolData.Phase != DrivingSchoolPhase.Seating)
		{
			return;
		}
		ExtVehicle vehicle = sessionData.DSchoolData.Vehicle;
		if (vehicle == null || !vehicle.Exists)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.School && vehicleLocalData.WorkDriver == characterData.UUID && player.IsInVehicle)
		{
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && !(extVehicle.Handle != vehicle.Handle))
			{
				StopSchoolTimer(sessionData);
				sessionData.DSchoolData.Phase = DrivingSchoolPhase.Active;
			}
		}
	}

	private static void FailSeatAndRefund(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.DSchoolData.Phase == DrivingSchoolPhase.Seating)
		{
			FractionData fractionData = Manager.GetFractionData(6);
			RefundExamFee(player, fractionData);
			EndExam(player, sessionData, ExamEndReason.SeatTimeout, relocate: true);
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.DrivingSchool.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(enterSchool, 1f, 2f, 0u, ColShapeEnums.DriveSchool);
			Main.CreateBlip(new Main.BlipData(498, "Автошкола", enterSchool, 2, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_bankman", enterSchool, 131.90102f, 0u, null, ColShapeEnums.DriveSchool, "Billy Washington\nСотрудник Автошколы");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void onPlayerEnterVehicleHandler(ExtPlayer player, Vehicle vehicle, sbyte seatid)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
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
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.School)
			{
				if (vehicleLocalData.WorkDriver != characterData.UUID)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Эта учебная машина не предназначается для Вас.", 3000);
				}
				else if (sessionData.DSchoolData.Phase == DrivingSchoolPhase.Seating && sessionData.DSchoolData.Vehicle != null && sessionData.DSchoolData.Vehicle.Handle == extVehicle.Handle)
				{
					ConfirmExamSeated(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerEnterVehicleHandler Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void Event_OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && player.GetCharacterData() != null && player.IsCharacterData() && sessionData.DSchoolData.Phase == DrivingSchoolPhase.Active && !(sessionData.DSchoolData.Vehicle == null) && !(sessionData.DSchoolData.Vehicle.Handle != extVehicle.Handle))
				{
					EndExam(player, sessionData, ExamEndReason.ExitVehicle, relocate: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerExitVehicle Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.drivingSchool.seated")]
	public static void OnDrivingSchoolSeated(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				ConfirmExamSeated(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDrivingSchoolSeated Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.drivingSchool.seatFailed")]
	public static void OnDrivingSchoolSeatFailed(ExtPlayer player)
	{
		try
		{
			if (player == null || !Main.SafeEntityExists(player))
			{
				return;
			}
			if (Thread.CurrentThread.Name != "Main")
			{
				Trigger.SetMainTask(() =>
				{
					OnDrivingSchoolSeatFailed(player);
				}, "OnDrivingSchoolSeatFailed", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 311);
			}
			else
			{
				FailSeatAndRefund(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDrivingSchoolSeatFailed Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (sessionData.DSchoolData.Phase == DrivingSchoolPhase.Idle && sessionData.DSchoolData.Vehicle == null && sessionData.DSchoolData.ExamColShapes == null))
			{
				return;
			}
			if (Thread.CurrentThread.Name != "Main")
			{
				Trigger.SetMainTask(() =>
				{
					EndExam(player, sessionData, ExamEndReason.Disconnect, relocate: false);
				}, "onPlayerDisconnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 335);
			}
			else
			{
				EndExam(player, sessionData, ExamEndReason.Disconnect, relocate: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnected Exception: " + ex.ToString());
		}
	}

	public static async Task startDrivingCourse(ExtPlayer player, int index)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await startDrivingCourse(live, index);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "startDrivingCourse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 351) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (!FunctionsAccess.IsWorking("startDrivingCourse"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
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
			if (sessionData.DSchoolData.Phase != DrivingSchoolPhase.Idle || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				return;
			}
			if (characterData.Licenses[index])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyHaveLic), 3000);
				return;
			}
			FractionData fractionData = Manager.GetFractionData(6);
			if (fractionData == null)
			{
				return;
			}
			switch (index)
			{
			case 0:
			{
				if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[0], errortext: true) != byte.MaxValue)
				{
					break;
				}
				string operationKey2 = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "0", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "driving", "buy_license", EconomyConfig.LicPrices[0], "buyLic(0)")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				characterData.Licenses[0] = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"- {EconomyConfig.LicPrices[0]}$", 3000);
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += EconomyConfig.LicPrices[0];
				}
				GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[0], "buyLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucBuyMotoLic), 3000);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				break;
			}
			case 1:
			{
				ExtVehicle examVehicle = null;
				bool examPaymentDone = false;
				try
				{
					if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[1], errortext: true) != byte.MaxValue)
					{
						break;
					}
					string operationKey5 = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "1", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey5, "driving", "buy_license", EconomyConfig.LicPrices[1], "buyLic(1)")))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						break;
					}
					lock (Manager.GetStockLock(fractionData.Id))
					{
						fractionData.Money += EconomyConfig.LicPrices[1];
					}
					GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[1], "buyLic");
					examPaymentDone = true;
					uint examDim = GetExamDimension(characterData.UUID);
					string plate = MakeExamPlate(characterData.UUID);
					ExtPlayer playerRef = player;
					int uuid = characterData.UUID;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ClearExamColShapes(sessionData);
						sessionData.DSchoolData.ExamColShapes = new List<ExtColShape>();
						playerRef.SetData("CHECK", 0);
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(playerRef, startCourseCoord[0], examDim, instancedFullVoiceAndRadioReset: false);
						examVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey("jackal"), startCourseCoord[0], -91f, 30, 30, plate, byte.MaxValue, locked: false, engine: false, workdriv: uuid, dimension: examDim, petrol: 25, cm: false, cd: false, cmk: false, by: "NONE", acc: VehicleAccess.School);
						if (examVehicle == null || !Main.SafeEntityExists(examVehicle))
						{
							RefundExamFee(playerRef, fractionData);
							EndExam(playerRef, sessionData, ExamEndReason.Abort, relocate: true);
							Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, "Экзамен не запущен из-за ошибки, деньги возвращены.", 5000);
						}
						else
						{
							sessionData.DSchoolData.Vehicle = examVehicle;
							sessionData.DSchoolData.License = 1;
							sessionData.DSchoolData.Check = 0;
							sessionData.DSchoolData.Phase = DrivingSchoolPhase.Seating;
							StopSchoolTimer(sessionData);
							int schoolTimerPlayerId = playerRef.Value;
							int schoolTimerGeneration = sessionData.SessionGeneration;
							sessionData.TimersData.SchoolTimer = Timers.StartOnce(20000, () =>
							{
								try
								{
									Trigger.SetMainTask(() =>
									{
										try
										{
											if (Trigger.TryGetPlayerGeneration(schoolTimerPlayerId, schoolTimerGeneration, out ExtPlayer player2))
											{
												FailSeatAndRefund(player2);
											}
										}
										catch (Exception ex4)
										{
											Log.Write("SchoolTimer Main Exception: " + ex4.ToString());
										}
									}, "startDrivingCourse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 469);
								}
								catch (Exception ex3)
								{
									Log.Write("SchoolTimer Exception: " + ex3.ToString());
								}
							}, isnapitask: true, "startDrivingCourse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 465);
							ClientEvents.startDrivingExam(playerRef, examVehicle, -1);
							TeleportDetectMonitor.ResetAfterServerTeleport(playerRef);
							TeleportDetectMonitor.ExtendUiTeleportWatchSilence(playerRef);
							ClientEvents.createCheckpoint(playerRef, 12.ToString(), 1, (drivingCoords[0] - new Vector3(0f, 0f, 2f)).X, (drivingCoords[0] - new Vector3(0f, 0f, 2f)).Y, (drivingCoords[0] - new Vector3(0f, 0f, 2f)).Z, 4f, (int)examDim, 242, 182, 17);
							ClientEvents.createWaypoint(playerRef, drivingCoords[0].X, drivingCoords[0].Y);
							for (int num = 0; num < drivingCoords.Count; num++)
							{
								ExtColShape colshape = CustomColShape.CreateCylinderColShape(drivingCoords[num], 5f, 5f, examDim, ColShapeEnums.DriveSchoolCoord, num);
								sessionData.DSchoolData.ExamColShapes.Add(colshape);
								colshape.OnEntityEnterColShape += (ColShape s, Player ent) =>
								{
									if (ent is ExtPlayer extPlayer && extPlayer.Id == playerRef.Id)
									{
										onPlayerEnterDrive(colshape, playerRef);
										CustomColShape.DeleteColShape(colshape);
									}
								};
							}
							Notify.Send(playerRef, NotifyType.Info, NotifyPosition.BottomCenter, "Вы начали сдачу экзамена, чтобы завести транспорт, нажмите B.", 3000);
						}
					}, "startDrivingCourse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DrivingSchool.cs", 429).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					if (examPaymentDone)
					{
						RefundExamFee(player, fractionData);
					}
					EndExam(player, sessionData, ExamEndReason.Abort, relocate: true);
					if (Main.SafeEntityExists(player))
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, examPaymentDone ? "Экзамен не запущен из-за ошибки, деньги возвращены." : "Экзамен не запущен из-за ошибки.", 5000);
					}
					Log.Write("startDrivingCourse case 1 Exception: " + ex.ToString());
				}
				break;
			}
			case 2:
			{
				if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[2], errortext: true) != byte.MaxValue)
				{
					break;
				}
				string operationKey4 = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "2", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey4, "driving", "buy_license", EconomyConfig.LicPrices[2], "buyLic(2)")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				characterData.Licenses[2] = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"- {EconomyConfig.LicPrices[2]}$", 3000);
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += EconomyConfig.LicPrices[2];
				}
				GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[2], "buyLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucBuyGruzLic), 3000);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				break;
			}
			case 3:
			{
				if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[3], errortext: true) != byte.MaxValue)
				{
					break;
				}
				string operationKey6 = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "3", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey6, "driving", "buy_license", EconomyConfig.LicPrices[3], "buyLic(3)")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				characterData.Licenses[3] = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"- {EconomyConfig.LicPrices[3]}$", 3000);
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += EconomyConfig.LicPrices[3];
				}
				GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[3], "buyLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucBuySeaLic), 3000);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				break;
			}
			case 4:
			{
				if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[4], errortext: true) != byte.MaxValue)
				{
					break;
				}
				if (characterData.LVL < 20)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LicMustBe20), 3000);
					break;
				}
				string operationKey3 = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "4", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey3, "driving", "buy_license", EconomyConfig.LicPrices[4], "buyLic(4)")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				characterData.Licenses[4] = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"- {EconomyConfig.LicPrices[4]}$", 3000);
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += EconomyConfig.LicPrices[4];
				}
				GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[4], "buyLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucBuyHeliLic), 3000);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				break;
			}
			case 5:
			{
				if (UpdateData.CanIChange(player, EconomyConfig.LicPrices[5], errortext: true) != byte.MaxValue)
				{
					break;
				}
				if (characterData.LVL < 20)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LicMustBe20), 3000);
					break;
				}
				string operationKey = EconomyOperationKeys.ForAttempt("driving", "buy_license", characterData.UUID, "5", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "driving", "buy_license", EconomyConfig.LicPrices[5], "buyLic(5)")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					break;
				}
				characterData.Licenses[5] = true;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"- {EconomyConfig.LicPrices[5]}$", 3000);
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += EconomyConfig.LicPrices[5];
				}
				GameLog.Money($"player({characterData.UUID})", "frac(6)", EconomyConfig.LicPrices[5], "buyLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucBuyPlaneLic), 3000);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				break;
			}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("startDrivingCourse Exception: " + ex2.ToString());
		}
	}

	private static void onPlayerEnterDrive(ExtColShape shape, ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || sessionData.DSchoolData.Phase != DrivingSchoolPhase.Active)
			{
				return;
			}
			uint examDimension = GetExamDimension(characterData.UUID);
			if (player.Dimension != examDimension || !player.IsInVehicle || player.VehicleSeat != 0)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || sessionData.DSchoolData.Vehicle == null || !sessionData.DSchoolData.Vehicle.Exists || extVehicle.Handle != sessionData.DSchoolData.Vehicle.Handle)
			{
				return;
			}
			int data = player.GetData<int>("CHECK");
			if (data == drivingCoords.Count - 1)
			{
				if (player.Vehicle.Health < 500f)
				{
					EndExam(player, sessionData, ExamEndReason.FailHp, relocate: true);
					return;
				}
				characterData.Licenses[1] = true;
				Zdobich.TryComplete(player, zdobich_quests.DriverLicense);
				NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
				EndExam(player, sessionData, ExamEndReason.Pass, relocate: true);
			}
			else
			{
				player.SetData("CHECK", data + 1);
				if (data + 2 < drivingCoords.Count)
				{
					ClientEvents.createCheckpoint(player, 12.ToString(), 1, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).X, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).Y, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).Z, 4f, (int)examDimension, 242, 182, 17, (drivingCoords[data + 2] - new Vector3(0.0, 0.0, 1.12)).X, (drivingCoords[data + 2] - new Vector3(0.0, 0.0, 1.12)).Y, (drivingCoords[data + 2] - new Vector3(0.0, 0.0, 1.12)).Z);
				}
				else
				{
					ClientEvents.createCheckpoint(player, 12.ToString(), 1, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).X, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).Y, (drivingCoords[data + 1] - new Vector3(0f, 0f, 2f)).Z, 4f, (int)examDimension, 242, 182, 17);
				}
				ClientEvents.createWaypoint(player, drivingCoords[data + 1].X, drivingCoords[data + 1].Y);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ENTERDRIVE:\n" + ex.ToString(), nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.DriveSchool, false, false)]
	public static void OnDriveSchool(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				FrameListData frameListData = new FrameListData();
				frameListData.Header = "Лицензии";
				frameListData.Callback = callback_driveschool;
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.MotoLic, EconomyConfig.LicPrices[0]), 0));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.LegLic, EconomyConfig.LicPrices[1]), 1));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.GruzLic, EconomyConfig.LicPrices[2]), 2));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.VodLic, EconomyConfig.LicPrices[3]), 3));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.VertLic, EconomyConfig.LicPrices[4]), 4));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.SamLic, EconomyConfig.LicPrices[5]), 5));
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 149);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDriveSchool Exception: " + ex.ToString());
		}
	}

	private static void callback_driveschool(ExtPlayer player, string listItem)
	{
		if (listItem != null && int.TryParse(listItem, out var result) && player.IsCharacterData())
		{
			startDrivingCourse(player, result);
		}
	}
}
