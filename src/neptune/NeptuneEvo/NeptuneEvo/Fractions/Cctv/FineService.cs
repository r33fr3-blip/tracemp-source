using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class FineService
{
	private sealed class PreparedFine
	{
		public CctvFineTarget Target;

		public uint SectorId;

		public string Plate = "";

		public int SpeedKm;

		public int Amount;

		public CctvFineMode Mode;

		public int? OverrideFractionId;

		public int OfficerUuid;

		public string OfficerName = "Система";

		public int OfficerFractionId;

		public ExtPlayer? Officer;

		public int OfficerPlayerId;

		public long OfficerGeneration;

		public readonly string ProgressReceipt = Guid.NewGuid().ToString("N");
	}

	private static readonly nLog Log = new nLog("Fractions.Cctv.Fine");

	private static int _moneyAttemptSeq;

	public const int SpeedLimit = 160;

	public const int CooldownMinutes = 20;

	public const int ManualSpeedCapKm = 320;

	public const double ServerSpeedTolerance = 1.15;

	public const int ClientServerDiscrepancyKm = 40;

	public const float AutoDomeRadius = 40f;

	public const float CameraDefaultPitch = -30f;

	public const float CameraDefaultFov = 50f;

	private static readonly ConcurrentDictionary<string, DateTime> ManualMeasureDedupe = new ConcurrentDictionary<string, DateTime>();

	private static readonly ConcurrentDictionary<string, DateTime> TreasuryFineCooldowns = new ConcurrentDictionary<string, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> PlayerFineCooldowns = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, byte> PlayerFineInFlight = new ConcurrentDictionary<int, byte>();

	private const int ManualMeasureDedupeSeconds = 3;

	public static bool IsEligibleForSpeedFine(ExtVehicle? vehicle)
	{
		if (vehicle == null || !vehicle.Exists)
		{
			return false;
		}
		try
		{
			int num = vehicle.Class;
			if (num == 14 || num == 15 || num == 16)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		return true;
	}

	public static int GetTierAmount(int speedKm)
	{
		if (speedKm <= 160)
		{
			return 0;
		}
		if (speedKm <= 180)
		{
			return 5000000;
		}
		if (speedKm <= 200)
		{
			return 8000000;
		}
		return 12000000;
	}

	public static bool IsValidPlate([NotNullWhen(true)] string? plate)
	{
		if (string.IsNullOrWhiteSpace(plate))
		{
			return false;
		}
		string text = plate.Trim();
		if (text.Equals("null", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (text.Equals("none", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		switch (text)
		{
		case "0":
		case "-":
		case "—":
			return false;
		default:
			return text.Length >= 2;
		}
	}

	public static int ResolveServerSpeedKm(ExtVehicle vehicle, int clientSpeedHint)
	{
		if (clientSpeedHint < 0)
		{
			return 0;
		}
		if (clientSpeedHint > 450)
		{
			return 450;
		}
		return clientSpeedHint;
	}

	public static int ResolveManualSpeedKm(ExtVehicle? vehicle, int clientSpeedHint)
	{
		bool usedServerEstimate;
		return ResolveManualSpeedWithAnticheat(vehicle, clientSpeedHint, out usedServerEstimate);
	}

	public static int ResolveManualSpeedWithAnticheat(ExtVehicle? vehicle, int clientSpeedHint, out bool usedServerEstimate)
	{
		usedServerEstimate = false;
		if (vehicle == null || !vehicle.Exists)
		{
			return 0;
		}
		int num = ((clientSpeedHint >= 0) ? clientSpeedHint : 0);
		if (num > 320)
		{
			num = 320;
		}
		int lastSpeed = CctvSpeedTracker.GetLastSpeed(vehicle.Value);
		if (lastSpeed >= 100 && num - lastSpeed > 40)
		{
			int result = (int)Math.Round((double)lastSpeed * 1.15);
			Log.Write($"Manual measure suspicious: client={num} server={lastSpeed} vehicle={vehicle.Value}", nLog.Type.Warn);
			usedServerEstimate = true;
			return result;
		}
		return num;
	}

	public static bool IsInAutoDome(Vector3 pos, uint sectorId)
	{
		if (!Repository.TryGetSector(sectorId, out CctvSectorData sector) || sector == null)
		{
			return false;
		}
		CctvVec3 dome = sector.Dome;
		if (dome == null)
		{
			return false;
		}
		float num = pos.X - dome.X;
		float num2 = pos.Y - dome.Y;
		float num3 = 40f;
		return num * num + num2 * num2 <= num3 * num3;
	}

	public static void WarmPlayerCooldowns()
	{
		Trigger.SetTask(() =>
		{
			try
			{
				DateTime cutoff = ServerTime.NowMsk.AddMinutes(-20.0);
				using ServerBD serverBD = ServerDb.OpenMain();
				foreach (CctvFineCooldowns item in serverBD.CctvFineCooldowns.Where((CctvFineCooldowns c) => c.FinedAt > cutoff))
				{
					PlayerFineCooldowns[item.HolderUuid] = item.FinedAt;
				}
			}
			catch (Exception arg)
			{
				Log.Write($"WarmPlayerCooldowns Exception: {arg}");
			}
		}, "WarmPlayerCooldowns", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 160);
	}

	public static bool TryEnqueueAutoFine(uint sectorId, string? plate, int speedKm, ExtVehicle? vehicle)
	{
		if (!TryPrepareFine(null, sectorId, plate, speedKm, CctvFineMode.Auto, vehicle, null, out PreparedFine prepared, out CctvFineResult _))
		{
			return false;
		}
		return EnqueuePreparedFine(prepared, null);
	}

	public static void EnqueueManualFine(ExtPlayer officer, uint sectorId, string? plate, int speedKm, ExtVehicle? vehicle, Action<CctvFineResult> onDone)
	{
		if (!TryPrepareFine(officer, sectorId, plate, speedKm, CctvFineMode.Manual, vehicle, null, out PreparedFine prepared, out CctvFineResult fail))
		{
			onDone(fail);
		}
		else if (!EnqueuePreparedFine(prepared, onDone))
		{
			onDone(new CctvFineResult
			{
				Success = false,
				Plate = prepared.Plate,
				Speed = speedKm,
				Amount = prepared.Amount,
				Reason = "Очередь штрафов перегружена"
			});
		}
	}

	public static CctvFineResult TryIssueFine(ExtPlayer? officer, uint sectorId, string? plate, int speedKm, CctvFineMode mode, ExtVehicle? vehicle = null, int? overrideFractionId = null)
	{
		if (!TryPrepareFine(officer, sectorId, plate, speedKm, mode, vehicle, overrideFractionId, out PreparedFine prepared, out CctvFineResult fail))
		{
			return fail;
		}
		if (Trigger.IsOnMainThread)
		{
			CctvFineResult result = new CctvFineResult
			{
				Success = false,
				Plate = prepared.Plate,
				Speed = speedKm,
				Amount = prepared.Amount,
				Reason = "Оформление штрафа…"
			};
			EnqueuePreparedFine(prepared, null);
			return result;
		}
		return FinalizeFineAsync(prepared).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
	}

	private static bool TryPrepareFine(ExtPlayer? officer, uint sectorId, string? plate, int speedKm, CctvFineMode mode, ExtVehicle? vehicle, int? overrideFractionId, out PreparedFine prepared, out CctvFineResult fail)
	{
		prepared = null;
		fail = new CctvFineResult
		{
			Success = false,
			Plate = (plate ?? ""),
			Speed = speedKm,
			Amount = 0,
			Reason = ""
		};
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				fail.Reason = "ТС не найдено";
				return false;
			}
			if (!IsEligibleForSpeedFine(vehicle))
			{
				fail.Reason = "Штраф за скорость не применяется к этому типу ТС";
				return false;
			}
			CctvFineTarget cctvFineTarget = VehicleFineResolver.Resolve(vehicle, plate);
			if (!cctvFineTarget.Success)
			{
				fail.Reason = cctvFineTarget.Error ?? "Не удалось определить плательщика";
				fail.Plate = cctvFineTarget.Plate ?? plate ?? "";
				return false;
			}
			plate = cctvFineTarget.Plate ?? "";
			fail.Plate = plate;
			if (speedKm <= 160)
			{
				fail.Reason = $"Скорость {speedKm} км/ч — в пределах нормы";
				return false;
			}
			int tierAmount = GetTierAmount(speedKm);
			if (tierAmount <= 0)
			{
				fail.Reason = "Некорректная скорость";
				return false;
			}
			fail.Amount = tierAmount;
			if (IsOnCooldown(cctvFineTarget))
			{
				fail.Reason = "Штраф уже выписан недавно (кулдаун 20 мин)";
				return false;
			}
			if (cctvFineTarget.Type == CctvChargeTargetType.Player && cctvFineTarget.PlayerUuid > 0 && !PlayerFineInFlight.TryAdd(cctvFineTarget.PlayerUuid, 0))
			{
				fail.Reason = "Штраф уже оформляется";
				return false;
			}
			int officerUuid = 0;
			string officerName = "Система";
			int officerFractionId = 0;
			if (mode == CctvFineMode.Manual && officer != null && officer.IsCharacterData())
			{
				CharacterData? characterData = officer.GetCharacterData();
				FractionMemberData fractionMemberData = officer.GetFractionMemberData();
				officerUuid = characterData?.UUID ?? 0;
				officerName = officer.Name ?? "Сотрудник";
				officerFractionId = fractionMemberData?.Id ?? 0;
			}
			prepared = new PreparedFine
			{
				Target = cctvFineTarget,
				SectorId = sectorId,
				Plate = plate,
				SpeedKm = speedKm,
				Amount = tierAmount,
				Mode = mode,
				OverrideFractionId = overrideFractionId,
				OfficerUuid = officerUuid,
				OfficerName = officerName,
				OfficerFractionId = officerFractionId,
				Officer = officer,
				OfficerPlayerId = (officer?.Value ?? (-1)),
				OfficerGeneration = (officer?.GetSessionData()?.SessionGeneration).GetValueOrDefault()
			};
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryPrepareFine Exception: {arg}");
			fail.Reason = "Ошибка оформления штрафа";
			return false;
		}
	}

	private static bool EnqueuePreparedFine(PreparedFine prepared, Action<CctvFineResult>? onDone)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			CctvFineResult obj;
			try
			{
				obj = await FinalizeFineAsync(prepared).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"EnqueuePreparedFine Exception: {arg}");
				obj = new CctvFineResult
				{
					Success = false,
					Plate = prepared.Plate,
					Speed = prepared.SpeedKm,
					Amount = prepared.Amount,
					Reason = "Ошибка оформления штрафа"
				};
			}
			finally
			{
				ReleasePlayerFineInFlight(prepared.Target);
			}
			if (onDone == null)
			{
				return;
			}
			try
			{
				onDone(obj);
			}
			catch (Exception arg2)
			{
				Log.Write($"EnqueuePreparedFine onDone Exception: {arg2}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnqueuePreparedFine", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 354) == TaskQueueAdmitResult.Accepted)
		{
			return true;
		}
		ReleasePlayerFineInFlight(prepared.Target);
		return false;
	}

	private static void ReleasePlayerFineInFlight(CctvFineTarget target)
	{
		if (target.Type == CctvChargeTargetType.Player && target.PlayerUuid > 0)
		{
			PlayerFineInFlight.TryRemove(target.PlayerUuid, out var _);
		}
	}

	private static async Task<CctvFineResult> FinalizeFineAsync(PreparedFine prepared)
	{
		CctvFineResult result = new CctvFineResult
		{
			Success = false,
			Plate = prepared.Plate,
			Speed = prepared.SpeedKm,
			Amount = prepared.Amount,
			Reason = ""
		};
		try
		{
			CctvFineTarget target = prepared.Target;
			int amount = prepared.Amount;
			string plate = prepared.Plate;
			int speedKm = prepared.SpeedKm;
			CctvFineMode mode = prepared.Mode;
			uint sectorId = prepared.SectorId;
			ExtPlayer officer = prepared.Officer;
			if (IsOnCooldown(target))
			{
				result.Reason = "Штраф уже выписан недавно (кулдаун 20 мин)";
				return result;
			}
			var (flag, text) = await TryChargeTargetAsync(target, amount).ConfigureAwait(continueOnCapturedContext: false);
			if (!flag)
			{
				result.Reason = text ?? "Недостаточно средств";
				return result;
			}
			SetCooldown(target);
			int officerUuid = prepared.OfficerUuid;
			string officerName = prepared.OfficerName;
			int num = prepared.OverrideFractionId.GetValueOrDefault();
			int playerUuid = target.PlayerUuid;
			if (mode == CctvFineMode.Manual && officerUuid > 0)
			{
				num = ((prepared.OfficerFractionId != 0) ? prepared.OfficerFractionId : num);
				long num2 = Convert.ToInt64(Math.Floor((double)amount * 0.7));
				long num3 = Convert.ToInt64(Math.Floor((double)amount * 0.1));
				result.OfficerReward = (int)num2;
				if (num2 > 0)
				{
					DateTime nowMsk = ServerTime.NowMsk;
					EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("cctv", "officer_share", officerUuid, target.PlayerUuid, $"plate{plate}:a{num2}:at{nowMsk.Ticks}"), "cctv", "officer_share", officerUuid, num2, "cctvSpeedFine");
				}
				FractionData fractionData = Manager.GetFractionData(num);
				if (fractionData != null && num3 > 0)
				{
					lock (Manager.GetStockLock(fractionData.Id))
					{
						fractionData.Money += num3;
					}
				}
				string payerLogLabel = GetPayerLogLabel(target);
				GameLog.Money(payerLogLabel, $"player({officerUuid})", num2, "cctvSpeedFine");
				GameLog.Money(payerLogLabel, $"frac({num})", num3, "cctvSpeedFine");
			}
			else
			{
				if (Repository.TryGetSector(sectorId, out CctvSectorData sector) && sector != null)
				{
					num = sector.FractionId;
				}
				long num4 = Convert.ToInt64(Math.Floor((double)amount * 0.1));
				FractionData fractionData2 = Manager.GetFractionData(num);
				if (fractionData2 != null && num4 > 0)
				{
					lock (Manager.GetStockLock(fractionData2.Id))
					{
						fractionData2.Money += num4;
					}
				}
				GameLog.Money(GetPayerLogLabel(target), $"frac({num})", num4, "cctvSpeedFineAuto");
			}
			string tnick = ((target.Type == CctvChargeTargetType.Player) ? (target.PlayerName ?? "").Replace('_', ' ') : (target.TreasuryName ?? "—"));
			GameLog.Ticket(officerUuid, playerUuid, amount, $"Превышение скорости {speedKm} км/ч (камера)", officerName, tnick);
			WriteFineLog(plate, playerUuid, speedKm, amount, mode, officerUuid, num, sectorId);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (mode == CctvFineMode.Manual && officer != null)
				{
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(officer, FractionLogsType.Ticket, $"CCTV штраф {plate}: ${amount} ({speedKm} км/ч)");
					if (Trigger.TryResolvePlayer(prepared.OfficerPlayerId, prepared.OfficerGeneration, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == officerUuid && player.GetFractionId() == prepared.OfficerFractionId)
					{
						NeptuneEvo.Fractions.Progress.Repository.Record(player, "speed_fine", 1, "cctv:" + prepared.ProgressReceipt);
					}
				}
				NotifyTarget(target, amount, speedKm, plate, mode, officer);
				if (mode == CctvFineMode.Manual)
				{
					CamerasHelper.NotifyCamerasDataChanged(officer, broadcastAll: false);
				}
			}, "FinalizeFineAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 494).ConfigureAwait(continueOnCapturedContext: false);
			result.Success = true;
			result.Reason = ((mode == CctvFineMode.Manual) ? $"Вы оштрафовали водителя на {amount}$" : $"Авто-штраф ${amount} ({plate}, {speedKm} км/ч)");
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"FinalizeFineAsync Exception: {arg}");
			result.Reason = "Ошибка оформления штрафа";
			return result;
		}
	}

	private static string GetPayerLogLabel(CctvFineTarget target)
	{
		return target.Type switch
		{
			CctvChargeTargetType.FractionTreasury => $"frac({target.FractionId})", 
			CctvChargeTargetType.OrganizationTreasury => $"org({target.OrganizationId})", 
			_ => $"player({target.PlayerUuid})", 
		};
	}

	private static bool IsOnCooldown(CctvFineTarget target)
	{
		if (!string.IsNullOrEmpty(target.CooldownKey) && TreasuryFineCooldowns.TryGetValue(target.CooldownKey, out var value) && value.AddMinutes(20.0) > ServerTime.NowMsk)
		{
			return true;
		}
		if (target.Type != CctvChargeTargetType.Player || target.PlayerUuid <= 0)
		{
			return false;
		}
		if (PlayerFineCooldowns.TryGetValue(target.PlayerUuid, out var value2))
		{
			return value2.AddMinutes(20.0) > ServerTime.NowMsk;
		}
		return false;
	}

	private static void SetCooldown(CctvFineTarget target)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		if (!string.IsNullOrEmpty(target.CooldownKey))
		{
			TreasuryFineCooldowns[target.CooldownKey] = nowMsk;
		}
		else if (target.Type == CctvChargeTargetType.Player && target.PlayerUuid > 0)
		{
			PlayerFineCooldowns[target.PlayerUuid] = nowMsk;
			PersistPlayerCooldown(target.PlayerUuid, nowMsk);
		}
	}

	private static void PersistPlayerCooldown(int holderUuid, DateTime finedAt)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				using ServerBD serverBD = ServerDb.OpenMain();
				CctvFineCooldowns cctvFineCooldowns = serverBD.CctvFineCooldowns.FirstOrDefault((CctvFineCooldowns c) => c.HolderUuid == holderUuid);
				if (cctvFineCooldowns == null)
				{
					serverBD.Insert(new CctvFineCooldowns
					{
						HolderUuid = holderUuid,
						FinedAt = finedAt
					});
				}
				else
				{
					cctvFineCooldowns.FinedAt = finedAt;
					serverBD.Update(cctvFineCooldowns);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"PersistPlayerCooldown Exception: {arg}");
			}
		}, "PersistPlayerCooldown", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 568);
	}

	private static async Task<(bool ok, string? error)> TryChargeTargetAsync(CctvFineTarget target, int amount)
	{
		string error;
		string error2;
		return target.Type switch
		{
			CctvChargeTargetType.FractionTreasury => TryChargeFractionTreasury(target.FractionId, amount, out error) ? (ok: true, error: null) : (ok: false, error: error), 
			CctvChargeTargetType.OrganizationTreasury => TryChargeOrganizationTreasury(target.OrganizationId, amount, out error2) ? (ok: true, error: null) : (ok: false, error: error2), 
			_ => await TryChargePlayerAsync(target.PlayerUuid, target.PlayerName, amount).ConfigureAwait(continueOnCapturedContext: false), 
		};
	}

	private static async Task<(bool ok, string? error)> TryChargePlayerAsync(int holderUuid, string? holderName, int amount)
	{
		ExtPlayer target = Main.GetPlayerByUUID(holderUuid);
		if (target == null || !target.IsCharacterData())
		{
			return (ok: false, error: "Владелец оффлайн");
		}
		CharacterData targetData = target.GetCharacterData();
		if (targetData == null)
		{
			return (ok: false, error: "Владелец недоступен");
		}
		if (UpdateData.CanIChange(target, amount, errortext: true) != byte.MaxValue)
		{
			return (ok: false, error: "Недостаточно средств у нарушителя");
		}
		string operationKey = EconomyOperationKeys.ForAttempt("cctv", "fine_charge", holderUuid, amount.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
		if (await EconomyMoneyDebit.TryDebitCharacterAsync(target, operationKey, "cctv", "fine_charge", amount, "cctvFine").ConfigureAwait(continueOnCapturedContext: false))
		{
			return (ok: true, error: null);
		}
		if (await BankTransferStore.TryDebitAsync(targetData.Bank, amount, target).ConfigureAwait(continueOnCapturedContext: false))
		{
			return (ok: true, error: null);
		}
		return (ok: false, error: "Недостаточно средств у нарушителя");
	}

	private static bool TryChargeFractionTreasury(int fractionId, int amount, out string? error)
	{
		error = null;
		FractionData fractionData = Manager.GetFractionData(fractionId);
		if (fractionData == null)
		{
			error = "Казна фракции не найдена";
			return false;
		}
		lock (Manager.GetStockLock(fractionData.Id))
		{
			if (fractionData.Money < amount)
			{
				error = "Недостаточно средств в казне фракции";
				return false;
			}
			fractionData.Money -= amount;
		}
		return true;
	}

	private static bool TryChargeOrganizationTreasury(int orgId, int amount, out string? error)
	{
		error = null;
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
		if (organizationData == null)
		{
			error = "Казна семьи не найдена";
			return false;
		}
		lock (NeptuneEvo.Organizations.Manager.GetStockLock(organizationData.Id))
		{
			if (organizationData.Money < amount)
			{
				error = "Недостаточно средств в казне семьи";
				return false;
			}
			organizationData.Money -= amount;
		}
		return true;
	}

	private static void NotifyTarget(CctvFineTarget target, int amount, int speedKm, string? plate, CctvFineMode mode, ExtPlayer? officer)
	{
		switch (target.Type)
		{
		case CctvChargeTargetType.FractionTreasury:
			Manager.sendFractionMessage(target.FractionId, $"CCTV: превышение {speedKm} км/ч ({plate}). Штраф ${amount} с казны.");
			return;
		case CctvChargeTargetType.OrganizationTreasury:
			Manager.sendOrganizationMessage(target.OrganizationId, $"CCTV: превышение {speedKm} км/ч ({plate}). Штраф ${amount} с казны семьи.");
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(target.PlayerUuid);
		if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
		{
			Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, $"Камера зафиксировала превышение: {speedKm} км/ч ({plate}). Штраф ${amount}", 7000);
		}
	}

	private static void WriteFineLog(string? plate, int holderUuid, int speed, int amount, CctvFineMode mode, int officerUuid, int fractionId, uint sectorId)
	{
		DateTime createdAt = ServerTime.NowMsk;
		string modeStr = ((mode == CctvFineMode.Manual) ? "manual" : "auto");
		Trigger.SetTask(() =>
		{
			try
			{
				using ServerBD dataContext = ServerDb.OpenMain();
				dataContext.Insert(new CctvFinesLogs
				{
					Plate = plate,
					HolderUuid = holderUuid,
					Speed = speed,
					Amount = amount,
					Mode = modeStr,
					OfficerUuid = officerUuid,
					FractionId = fractionId,
					SectorId = sectorId,
					CreatedAt = createdAt
				});
			}
			catch (Exception arg)
			{
				Log.Write($"WriteFineLog Exception: {arg}");
			}
		}, "WriteFineLog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 718);
	}

	public static void HandleMeasure(ExtPlayer player, uint sectorId, string plate, int clientSpeed, int vehicleRemoteId)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!SessionManager.TryGetSessionByPlayer(characterData.UUID, out CctvSession session) || session == null || session.SectorId != sectorId)
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", Math.Max(0, clientSpeed), "Нет активной сессии камеры");
				return;
			}
			ExtVehicle extVehicle = null;
			if (vehicleRemoteId >= 0)
			{
				try
				{
					Vehicle vehicle = NAPI.Pools.GetAllVehicles().FirstOrDefault((Vehicle v) => v != null && v.Exists && (v.Value == vehicleRemoteId || v.Id == vehicleRemoteId));
					if (vehicle != null)
					{
						extVehicle = ExtVehicle.FromVehicle(vehicle);
					}
				}
				catch
				{
				}
			}
			if (extVehicle != null && extVehicle.Exists)
			{
				CctvSpeedTracker.Update(extVehicle.Value, extVehicle.Position, DateTime.Now);
				VehicleLocalData vehicleLocalData = extVehicle.VehicleLocalData;
				if (vehicleLocalData != null && !string.IsNullOrWhiteSpace(vehicleLocalData.NumberPlate))
				{
					plate = vehicleLocalData.NumberPlate;
				}
				else if (!string.IsNullOrWhiteSpace(extVehicle.NumberPlate))
				{
					plate = extVehicle.NumberPlate;
				}
			}
			int num = ResolveManualSpeedKm(extVehicle, clientSpeed);
			if (extVehicle == null || !extVehicle.Exists)
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", Math.Max(0, clientSpeed), "ТС не найдено на сервере — наведите прицел и попробуйте снова");
				return;
			}
			if (!IsEligibleForSpeedFine(extVehicle))
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", Math.Max(0, clientSpeed), "Штраф за скорость не применяется к этому типу ТС");
				return;
			}
			if (!IsValidPlate(plate))
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", num, "Машина без номеров — штраф выписать нельзя");
				return;
			}
			if (num <= 160)
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", num, $"Скорость {num} км/ч — в пределах нормы (лимит {160})");
				return;
			}
			string key = $"{sectorId}:{plate.Trim().ToUpperInvariant()}";
			if (ManualMeasureDedupe.TryGetValue(key, out var value) && (DateTime.Now - value).TotalSeconds < 3.0)
			{
				SendFineResult(player, success: false, 0, 0, plate ?? "", num, "Подождите перед повторным замером этого номера");
				return;
			}
			ManualMeasureDedupe[key] = DateTime.Now;
			EnqueueManualFine(player, sectorId, plate, num, extVehicle, (CctvFineResult fine) =>
			{
				if (Trigger.IsOnMainThread)
				{
					Deliver();
				}
				else
				{
					Trigger.SetMainTask(Deliver, "HandleMeasure", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\FineService.cs", 845);
				}
				void Deliver()
				{
					ExtPlayer player2 = player;
					bool success = fine.Success;
					int amount = fine.Amount;
					int officerReward = fine.OfficerReward;
					string? plate2 = fine.Plate;
					int speed = fine.Speed;
					string reason;
					if (fine.Success)
					{
						reason = (string.IsNullOrWhiteSpace(fine.Reason) ? $"Вы оштрафовали водителя на {fine.Amount}$" : fine.Reason);
					}
					else if (string.IsNullOrWhiteSpace(fine.Reason))
					{
						reason = "Штраф не выписан";
					}
					else
					{
						reason = (fine.Reason.StartsWith("Штраф не выписан", StringComparison.OrdinalIgnoreCase) ? fine.Reason : ("Штраф не выписан: " + fine.Reason));
					}
					SendFineResult(player2, success, amount, officerReward, plate2, speed, reason);
				}
			});
		}
		catch (Exception arg)
		{
			Log.Write($"HandleMeasure Exception: {arg}");
			SendFineResult(player, success: false, 0, 0, plate ?? "", Math.Max(0, clientSpeed), "Ошибка оформления штрафа");
		}
	}

	private static void SendFineResult(ExtPlayer player, bool success, int amount, int officerReward, string? plate, int speed, string reason)
	{
		string text;
		if (string.IsNullOrWhiteSpace(reason))
		{
			text = (success ? $"Вы оштрафовали водителя на {amount}$" : "Штраф не выписан");
		}
		else
		{
			text = reason;
		}
		ClientEvents.client_table_cameras_fineResult(player, EventJson.Of(new ClienttableCamerasFineResultA0Payload
		{
			success = success,
			amount = amount,
			officerReward = officerReward,
			plate = (plate ?? ""),
			speed = speed,
			reason = text
		}));
		if (success)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 6500);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 6000);
		}
	}

	private static void NotifyFineFailed(ExtPlayer player, string reason)
	{
		SendFineResult(player, success: false, 0, 0, "", 0, reason);
	}
}
