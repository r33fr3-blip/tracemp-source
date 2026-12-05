using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class GangHitman
{
	private sealed class HitmanRewardPayload
	{
		public List<int>? Winners { get; set; }

		public Dictionary<int, int>? Deltas { get; set; }

		public int MaxCount { get; set; }
	}

	private static readonly nLog Log = new nLog("Fractions.GangHitman");

	private const int BlipUpdateIntervalMs = 10000;

	private const int VictimProtectionSeconds = 3600;

	private static readonly int[] GangFractionIds = new int[5] { 1, 2, 3, 4, 5 };

	private static readonly ConcurrentDictionary<int, HitmanContract> ActiveByKillerUuid = new ConcurrentDictionary<int, HitmanContract>();

	private static readonly ConcurrentDictionary<int, int> ActiveTargetUuid = new ConcurrentDictionary<int, int>();

	private static readonly ConcurrentDictionary<int, DateTime> OrderCooldownUntil = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, DateTime> VictimProtectedUntil = new ConcurrentDictionary<int, DateTime>();

	private static readonly ConcurrentDictionary<int, int> DailySuccessByFraction = new ConcurrentDictionary<int, int>();

	private static readonly object DailyLoadLock = new object();

	private static bool _dailyStatsLoaded;

	private static DateTime? _lastDailyRewardDate;

	private static int RewardAmount
	{
		get
		{
			if (Main.ServerSettings.HitmanRewardAmount <= 0)
			{
				return 75000000;
			}
			return Main.ServerSettings.HitmanRewardAmount;
		}
	}

	private static int MissionDurationMs => ((Main.ServerSettings.HitmanMissionMinutes > 0) ? Main.ServerSettings.HitmanMissionMinutes : 15) * 60 * 1000;

	private static int OrderCooldownMs => ((Main.ServerSettings.HitmanOrderCooldownMinutes > 0) ? Main.ServerSettings.HitmanOrderCooldownMinutes : 15) * 60 * 1000;

	private static int DailyRewardMats
	{
		get
		{
			if (Main.ServerSettings.HitmanDailyMatsReward <= 0)
			{
				return 20000;
			}
			return Main.ServerSettings.HitmanDailyMatsReward;
		}
	}

	private static int MissionDurationSeconds => MissionDurationMs / 1000;

	public static bool AreDailyStatsLoaded => _dailyStatsLoaded;

	public static bool HasActiveContract(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		int uUID = characterData.UUID;
		if (!ActiveByKillerUuid.ContainsKey(uUID))
		{
			return player.GetSessionData()?.HitmanData.IsActive ?? false;
		}
		return true;
	}

	public static bool IsBusyWithGangMission(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (HasActiveContract(player))
		{
			return true;
		}
		if (sessionData.DeliveryData.Vehicle != null)
		{
			return true;
		}
		if (player.HasData("HouseRobberyID"))
		{
			return true;
		}
		if (player.HasData("HijackingPlayer"))
		{
			return true;
		}
		return false;
	}

	public static void OnCharacterSpawn(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				long num = DateTimeOffset.Now.ToUnixTimeSeconds();
				if (characterData.HitmanOrderCdUntil > num)
				{
					OrderCooldownUntil[characterData.UUID] = DateTimeOffset.FromUnixTimeSeconds(characterData.HitmanOrderCdUntil).LocalDateTime;
				}
				if (characterData.HitmanVictimProtectedUntil > num)
				{
					VictimProtectedUntil[characterData.UUID] = DateTimeOffset.FromUnixTimeSeconds(characterData.HitmanVictimProtectedUntil).LocalDateTime;
				}
				EnsureDailyStatsLoaded();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnCharacterSpawn Exception: {arg}");
		}
	}

	public static void TryStartContract(ExtPlayer killer)
	{
		TryStartContractAsync(killer);
	}

	private static async Task TryStartContractAsync(ExtPlayer killer)
	{
		try
		{
			if (killer == null || !killer.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = killer.GetSessionData();
			CharacterData characterData = killer.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			int killerUuid = characterData.UUID;
			int killerFracId = killer.GetFractionId();
			if (!Manager.FractionTypes.TryGetValue(killerFracId, out var value) || value != FractionsType.Gangs)
			{
				Notify.Send(killer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				return;
			}
			if (HasActiveContract(killer))
			{
				Notify.Send(killer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanAlreadyActive), 3000);
				return;
			}
			if (IsOrderOnCooldown(characterData))
			{
				int num = Math.Max(1, (int)Math.Ceiling((GetOrderCooldownUntil(characterData) - DateTime.Now).TotalMinutes));
				Notify.Send(killer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanOrderCooldown, num), 5000);
				return;
			}
			if (IsBusyWithGangMission(killer))
			{
				Notify.Send(killer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanMissionBusy), 3000);
				return;
			}
			List<ExtPlayer> eligibleTargets = GetEligibleTargets(killer, killerFracId);
			if (eligibleTargets.Count == 0)
			{
				Notify.Send(killer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanNoTargets), 5000);
				return;
			}
			ExtPlayer extPlayer = eligibleTargets[ThreadSafeRandom.Next(eligibleTargets.Count)];
			CharacterData targetCharacterData = extPlayer.GetCharacterData();
			if (targetCharacterData == null)
			{
				return;
			}
			var (flag, vector) = await Main.TryGetPositionOnMainAsync(extPlayer).ConfigureAwait(continueOnCapturedContext: false);
			if (flag)
			{
				HitmanContract hitmanContract = new HitmanContract
				{
					KillerUuid = killerUuid,
					TargetUuid = targetCharacterData.UUID,
					KillerFractionId = killerFracId
				};
				ActiveByKillerUuid[killerUuid] = hitmanContract;
				ActiveTargetUuid[targetCharacterData.UUID] = killerUuid;
				sessionData.HitmanData.IsActive = true;
				sessionData.HitmanData.TargetUuid = targetCharacterData.UUID;
				string text = LangFunc.GetText(LangType.Ru, DataName.HitmanBlipName);
				ClientEvents.hitman_blip_create(killer, vector.X, vector.Y, vector.Z, text);
				ClientEvents.client_addEffect_hud(killer, "hitman", MissionDurationSeconds);
				hitmanContract.BlipTimerId = Timers.Start($"hitman_blip_{killerUuid}", 10000, () =>
				{
					BlipUpdateTick(killerUuid);
				}, isnapitask: true) ?? "";
				hitmanContract.MissionTimerId = Timers.StartOnce($"hitman_mission_{killerUuid}", MissionDurationMs, () =>
				{
					EndContract(killerUuid, HitmanEndReason.Timeout);
				}, isnapitask: true) ?? "";
				Notify.Send(killer, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanOrderAccepted), 5000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryStartContract Exception: {arg}");
		}
	}

	public static void OnPlayerDeath(ExtPlayer victim, ExtPlayer? killer)
	{
		try
		{
			if (victim == null || !victim.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = victim.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			if (!ActiveTargetUuid.TryGetValue(uUID, out var value) || !ActiveByKillerUuid.TryGetValue(value, out HitmanContract value2) || value2.TargetUuid != uUID)
			{
				return;
			}
			if (killer != null && killer.IsCharacterData())
			{
				CharacterData? characterData2 = killer.GetCharacterData();
				if (characterData2 != null && characterData2.UUID == value && !IsInEventContext(victim, killer))
				{
					CompleteSuccess(killer, victim, value2);
					return;
				}
			}
			EndContract(value, HitmanEndReason.TargetKilledByOther);
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int uUID = characterData.UUID;
				if (ActiveByKillerUuid.ContainsKey(uUID))
				{
					EndContract(uUID, HitmanEndReason.KillerDisconnected, applyCooldown: false);
				}
				if (ActiveTargetUuid.TryGetValue(uUID, out var value))
				{
					EndContract(value, HitmanEndReason.TargetDisconnected);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDisconnect Exception: {arg}");
		}
	}

	public static void ProcessDailyReward(bool force = false)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await ProcessDailyRewardAsync(ServerTime.NowMsk.Date.AddDays(-1.0)).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ProcessDailyReward Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessDailyReward", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 433) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}

	public static async Task ProcessDailyRewardAsync(DateTime? forDate = null)
	{
		using CancellationTokenSource sqlBudget = SqlExecutionScope.CreateBudget();
		using (SqlExecutionScope.Enter(sqlBudget.Token))
		{
			DateTime day = (forDate ?? ServerTime.NowMsk.Date.AddDays(-1.0)).Date;
			string dateKey = day.ToString("yyyy-MM-dd");
			string scope = "daily:" + dateKey;
			Dictionary<int, int> maxByFrac = await Trigger.RunOnMainThreadAsync(() =>
			{
				Dictionary<int, int> dictionary = new Dictionary<int, int>();
				int[] gangFractionIds = GangFractionIds;
				foreach (int num in gangFractionIds)
				{
					dictionary[num] = Stocks.GetMaxStock(num);
				}
				return dictionary;
			}, "ProcessDailyRewardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 458).ConfigureAwait(continueOnCapturedContext: false);
			List<string> entityKeys = GangFractionIds.Select(EconomyWriteCoordinator.Fraction).ToList();
			int rewardMats = DailyRewardMats;
			EffectExecutionResult exec = await PayDayEffectStore.ExecuteAsync(scope, "hitman:reward", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
			{
				EffectResult result;
				await using (MySqlCommand statsCmd = new MySqlCommand("SELECT `fraction_id`, `kill_count` FROM `gang_hitman_daily` WHERE `stat_date`=@date", conn, tx))
				{
					statsCmd.Parameters.AddWithValue("@date", dateKey);
					Dictionary<int, int> counts = new Dictionary<int, int>();
					await using (MySqlDataReader reader = await statsCmd.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
					{
						while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							counts[reader.GetInt32(0)] = reader.GetInt32(1);
						}
					}
					int maxCount = 0;
					int[] gangFractionIds = GangFractionIds;
					foreach (int key in gangFractionIds)
					{
						if (counts.TryGetValue(key, out var value) && value > maxCount)
						{
							maxCount = value;
						}
					}
					Dictionary<int, int> deltas = new Dictionary<int, int>();
					List<int> winners = new List<int>();
					if (maxCount > 0)
					{
						int[] gangFractionIds2 = GangFractionIds;
						foreach (int fracId in gangFractionIds2)
						{
							if (counts.TryGetValue(fracId, out var value2) && value2 == maxCount)
							{
								winners.Add(fracId);
								int maxStock = (maxByFrac.TryGetValue(fracId, out var value3) ? value3 : 0);
								await using MySqlCommand readMats = new MySqlCommand("SELECT `mats` FROM `fractions` WHERE `id`=@id LIMIT 1 FOR UPDATE", conn, tx);
								readMats.Parameters.AddWithValue("@id", fracId);
								int num = Convert.ToInt32((await readMats.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) ?? ((object)0));
								int toAdd = Math.Min(rewardMats, Math.Max(0, maxStock - num));
								if (toAdd > 0)
								{
									await using MySqlCommand upd = new MySqlCommand("UPDATE `fractions` SET `mats`=`mats`+@a WHERE `id`=@id", conn, tx);
									upd.Parameters.AddWithValue("@a", toAdd);
									upd.Parameters.AddWithValue("@id", fracId);
									await upd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
									deltas[fracId] = toAdd;
								}
								else
								{
									deltas[fracId] = 0;
								}
							}
						}
					}
					EffectResult effectResult;
					await using (MySqlCommand mark = new MySqlCommand("INSERT INTO `gang_hitman_daily_reward` (`stat_date`, `rewarded_at`) VALUES (@date, @rewardedAt) ON DUPLICATE KEY UPDATE `rewarded_at`=VALUES(`rewarded_at`)", conn, tx))
					{
						mark.Parameters.AddWithValue("@date", dateKey);
						mark.Parameters.AddWithValue("@rewardedAt", ServerTime.NowMsk);
						await mark.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						effectResult = new EffectResult
						{
							Status = "applied",
							PayloadJson = JsonConvert.SerializeObject(new { winners, deltas, maxCount })
						};
					}
					result = effectResult;
				}
				return result;
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (string.IsNullOrEmpty(exec.PayloadJson))
			{
				return;
			}
			HitmanRewardPayload payload = JsonConvert.DeserializeObject<HitmanRewardPayload>(exec.PayloadJson);
			if (payload == null)
			{
				return;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!exec.AlreadyApplied && payload.Deltas != null)
				{
					foreach (KeyValuePair<int, int> delta in payload.Deltas)
					{
						FractionData fractionData = Manager.GetFractionData(delta.Key);
						if (fractionData != null && delta.Value > 0)
						{
							fractionData.Materials += delta.Value;
							fractionData.UpdateLabel();
						}
					}
				}
				if (!exec.AlreadyApplied && payload.Winners != null && payload.Winners.Count > 0 && day == ServerTime.NowMsk.Date.AddDays(-1.0))
				{
					List<string> list = new List<string>();
					foreach (int winner in payload.Winners)
					{
						if (Manager.FractionNames.TryGetValue(winner, out string value))
						{
							list.Add(value);
						}
					}
					if (list.Count > 0)
					{
						string text = string.Join(", ", list);
						NAPI.Chat.SendChatMessageToAll("~o~" + LangFunc.GetText(LangType.Ru, DataName.HitmanDailyReward, text));
					}
				}
				if (day < ServerTime.NowMsk.Date)
				{
					_lastDailyRewardDate = day;
				}
			}, "ProcessDailyRewardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 544).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void ApplyDailyReward(DateTime day, bool alreadyClaimed)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await ProcessDailyRewardAsync(day.Date).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ApplyDailyReward Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyDailyReward", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 595) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}

	private static async Task<bool> IsDailyRewardAlreadyGivenAsync(DateTime statDate)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT 1 FROM `gang_hitman_daily_reward` WHERE `stat_date` = @date LIMIT 1");
			cmd.Parameters.AddWithValue("@date", statDate.ToString("yyyy-MM-dd"));
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
			return dataTable != null && dataTable.Rows.Count > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"IsDailyRewardAlreadyGivenAsync Exception: {arg}");
			return false;
		}
	}

	public static string GetDailyStatsText()
	{
		EnsureDailyStatsLoaded();
		List<string> list = new List<string>();
		int[] gangFractionIds = GangFractionIds;
		for (int i = 0; i < gangFractionIds.Length; i++)
		{
			int key = gangFractionIds[i];
			DailySuccessByFraction.TryGetValue(key, out var value);
			Manager.FractionNames.TryGetValue(key, out string value2);
			list.Add($"{value2 ?? key.ToString()}: {value}");
		}
		return string.Join(" | ", list);
	}

	public static int GetDailyKillsForFraction(int fractionId)
	{
		EnsureDailyStatsLoaded();
		if (!DailySuccessByFraction.TryGetValue(fractionId, out var value))
		{
			return 0;
		}
		return value;
	}

	public static void AdminResetCooldown(ExtPlayer admin, ExtPlayer target)
	{
		if (!(target == null) && target.IsCharacterData())
		{
			CharacterData characterData = target.GetCharacterData();
			if (characterData != null)
			{
				characterData.HitmanOrderCdUntil = 0L;
				OrderCooldownUntil.TryRemove(characterData.UUID, out var _);
				PersistCharacterHitmanFields(characterData.UUID, 0L, characterData.HitmanVictimProtectedUntil);
				GameLog.Admin(admin.GetCharacterData()?.UUID, "hitmanreset", characterData.UUID);
				Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, "КД заказа сброшен для " + target.Name + ".", 3000);
			}
		}
	}

	public static void AdminResetCooldownByUuid(ExtPlayer admin, int uuid)
	{
		if (uuid > 0)
		{
			OrderCooldownUntil.TryRemove(uuid, out var _);
			PersistOrderCooldown(uuid, 0L);
			GameLog.Admin(admin.GetCharacterData()?.UUID, "hitmanreset", uuid);
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, $"КД заказа сброшен для UUID {uuid}.", 3000);
		}
	}

	public static void AdminResetProtection(ExtPlayer admin, ExtPlayer target)
	{
		if (!(target == null) && target.IsCharacterData())
		{
			CharacterData characterData = target.GetCharacterData();
			if (characterData != null)
			{
				characterData.HitmanVictimProtectedUntil = 0L;
				VictimProtectedUntil.TryRemove(characterData.UUID, out var _);
				PersistCharacterHitmanFields(characterData.UUID, characterData.HitmanOrderCdUntil, 0L);
				GameLog.Admin(admin.GetCharacterData()?.UUID, "hitmanprotect", characterData.UUID);
				Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, "Защита жертвы сброшена для " + target.Name + ".", 3000);
			}
		}
	}

	public static void AdminCancelContract(ExtPlayer admin, ExtPlayer target)
	{
		if (target == null || !target.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = target.GetCharacterData();
		if (characterData != null)
		{
			int uUID = characterData.UUID;
			if (!ActiveByKillerUuid.ContainsKey(uUID))
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет активного заказа.", 3000);
				return;
			}
			EndContract(uUID, HitmanEndReason.Failed, applyCooldown: false);
			GameLog.Admin(admin.GetCharacterData()?.UUID, "hitmancancel", uUID);
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, "Заказ киллера отменён для " + target.Name + ".", 3000);
		}
	}

	private static void CompleteSuccess(ExtPlayer killer, ExtPlayer victim, HitmanContract contract)
	{
		int killerUuid = contract.KillerUuid;
		int targetUuid = contract.TargetUuid;
		int num = Convert.ToInt32((float)RewardAmount * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(killer));
		EconomyGrants.EnqueueCharacterCredit($"ganghitman:reward:{killerUuid}:v{targetUuid}", "ganghitman", "reward", killerUuid, num, "gangHitman");
		GameLog.Money("server", $"player({killerUuid})", num, "gangHitman");
		long num2 = DateTimeOffset.Now.AddSeconds(3600.0).ToUnixTimeSeconds();
		VictimProtectedUntil[targetUuid] = DateTimeOffset.FromUnixTimeSeconds(num2).LocalDateTime;
		CharacterData characterData = victim.GetCharacterData();
		if (characterData != null)
		{
			characterData.HitmanVictimProtectedUntil = num2;
			PersistCharacterHitmanFields(targetUuid, characterData.HitmanOrderCdUntil, num2);
		}
		IncrementDailyKill(contract.KillerFractionId);
		Trigger.SendToAdmins(1, $"Киллер({killer.Value}) устранил цель ({victim.Value}).", 0);
		Trigger.SendToAdmins(3, $"[Hitman] {killer.Name} ({killerUuid}) получил {num:N0}$ за устранение цели {victim.Name} (uuid {targetUuid}).", 0);
		GameLog.AddInfo($"(GangHitman) killer({killerUuid}) victim({targetUuid}) reward({num})");
		Notify.Send(killer, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanOrderSuccess), 5000);
		Manager.sendFractionMessage(contract.KillerFractionId, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.HitmanFractionSuccess, killer.Name), inChat: true);
		NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(killer, FractionLogsType.TakeSpecial, LangFunc.GetText(LangType.Ru, DataName.HitmanFractionLog, killer.Name));
		EndContract(killerUuid, HitmanEndReason.Success, applyCooldown: true, skipNotify: true);
	}

	private static void BlipUpdateTick(int killerUuid)
	{
		try
		{
			if (!ActiveByKillerUuid.TryGetValue(killerUuid, out HitmanContract value))
			{
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.TargetUuid);
			if (playerByUUID == null || !Main.SafeEntityExists(playerByUUID) || !playerByUUID.IsCharacterData())
			{
				EndContract(killerUuid, HitmanEndReason.TargetDisconnected);
				return;
			}
			ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(killerUuid);
			if (!(playerByUUID2 == null) && Main.SafeEntityExists(playerByUUID2))
			{
				Vector3 position = playerByUUID.Position;
				ClientEvents.hitman_blip_update(playerByUUID2, position.X, position.Y, position.Z);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BlipUpdateTick Exception: {arg}");
		}
	}

	private static void EndContract(int killerUuid, HitmanEndReason reason, bool applyCooldown = true, bool skipNotify = false)
	{
		try
		{
			if (!ActiveByKillerUuid.TryRemove(killerUuid, out HitmanContract value))
			{
				return;
			}
			ActiveTargetUuid.TryRemove(value.TargetUuid, out var _);
			if (!string.IsNullOrEmpty(value.MissionTimerId))
			{
				Timers.Stop(value.MissionTimerId);
			}
			if (!string.IsNullOrEmpty(value.BlipTimerId))
			{
				Timers.Stop(value.BlipTimerId);
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(killerUuid);
			if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
			{
				SessionData sessionData = playerByUUID.GetSessionData();
				if (sessionData != null)
				{
					sessionData.HitmanData.IsActive = false;
					sessionData.HitmanData.TargetUuid = -1;
				}
				ClientEvents.hitman_blip_remove(playerByUUID);
				ClientEvents.client_removeEffect_Hud(playerByUUID, "hitman");
				if (!skipNotify)
				{
					switch (reason)
					{
					case HitmanEndReason.Timeout:
						Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanOrderTimeout), 5000);
						break;
					case HitmanEndReason.TargetDisconnected:
						Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanTargetLost), 5000);
						break;
					case HitmanEndReason.TargetKilledByOther:
						Notify.Send(playerByUUID, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanTargetKilledByOther), 5000);
						break;
					}
				}
			}
			if (!applyCooldown || reason == HitmanEndReason.KillerDisconnected)
			{
				return;
			}
			DateTime dateTime = DateTime.Now.AddMilliseconds(OrderCooldownMs);
			OrderCooldownUntil[killerUuid] = dateTime;
			long num = new DateTimeOffset(dateTime).ToUnixTimeSeconds();
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				CharacterData characterData = playerByUUID.GetCharacterData();
				if (characterData != null)
				{
					characterData.HitmanOrderCdUntil = num;
					PersistCharacterHitmanFields(killerUuid, num, characterData.HitmanVictimProtectedUntil);
				}
			}
			else
			{
				PersistOrderCooldown(killerUuid, num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndContract Exception: {arg}");
		}
	}

	private static List<ExtPlayer> GetEligibleTargets(ExtPlayer killer, int killerFracId)
	{
		List<ExtPlayer> list = new List<ExtPlayer>();
		foreach (ExtPlayer item in Entities.Players.All.Cast<ExtPlayer>())
		{
			if (item == killer || !item.IsCharacterData())
			{
				continue;
			}
			CharacterData characterData = item.GetCharacterData();
			if (characterData != null)
			{
				int fractionId = item.GetFractionId();
				if (Manager.FractionTypes.TryGetValue(fractionId, out var value) && value == FractionsType.Gangs && fractionId >= 1 && fractionId <= 5 && fractionId != killerFracId && !IsVictimProtected(characterData) && !ActiveTargetUuid.ContainsKey(characterData.UUID) && !IsInEventContext(item, null))
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	private static bool IsVictimProtected(CharacterData characterData)
	{
		long num = DateTimeOffset.Now.ToUnixTimeSeconds();
		if (VictimProtectedUntil.TryGetValue(characterData.UUID, out var value) && value > DateTime.Now)
		{
			return true;
		}
		return characterData.HitmanVictimProtectedUntil > num;
	}

	private static bool IsOrderOnCooldown(CharacterData characterData)
	{
		return GetOrderCooldownUntil(characterData) > DateTime.Now;
	}

	private static DateTime GetOrderCooldownUntil(CharacterData characterData)
	{
		if (OrderCooldownUntil.TryGetValue(characterData.UUID, out var value))
		{
			return value;
		}
		if (characterData.HitmanOrderCdUntil > 0)
		{
			return DateTimeOffset.FromUnixTimeSeconds(characterData.HitmanOrderCdUntil).LocalDateTime;
		}
		return DateTime.MinValue;
	}

	private static bool IsInEventContext(ExtPlayer victim, ExtPlayer? killer)
	{
		SessionData sessionData = victim?.GetSessionData();
		if (sessionData != null)
		{
			if (sessionData.InAirsoftLobby >= 0)
			{
				return true;
			}
			if (sessionData.InTanksLobby > -1)
			{
				return true;
			}
			if (sessionData.WarData.IsWarZone)
			{
				return true;
			}
		}
		if (victim != null && EventSys.AdminEvent.EventState == 2)
		{
			int num = victim.GetCharacterData()?.UUID ?? 0;
			if (num > 0 && EventSys.AdminEvent.EventMembers.ContainsKey(num))
			{
				return true;
			}
		}
		if (killer != null)
		{
			SessionData sessionData2 = killer.GetSessionData();
			if (sessionData2 != null)
			{
				if (sessionData2.InAirsoftLobby >= 0)
				{
					return true;
				}
				if (sessionData2.InTanksLobby > -1)
				{
					return true;
				}
				if (sessionData2.WarData.IsWarZone)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void EnsureDailyStatsLoaded()
	{
		if (_dailyStatsLoaded)
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				EnsureDailyStatsLoaded();
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureDailyStatsLoaded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 1187);
			return;
		}
		lock (DailyLoadLock)
		{
			if (!_dailyStatsLoaded)
			{
				LoadDailyStatsFromDb();
				_dailyStatsLoaded = true;
			}
		}
	}

	private static void LoadDailyStatsFromDb()
	{
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `fraction_id`, `kill_count` FROM `gang_hitman_daily` WHERE `stat_date` = @date");
			mySqlCommand.Parameters.AddWithValue("@date", ServerTime.NowMsk.ToString("yyyy-MM-dd"));
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null)
			{
				return;
			}
			for (int i = 0; i < dataTable.Rows.Count; i++)
			{
				DataRow dataRow = dataTable.Rows[i];
				if (dataRow != null)
				{
					int key = Convert.ToInt32(dataRow["fraction_id"]);
					int value = Convert.ToInt32(dataRow["kill_count"]);
					DailySuccessByFraction[key] = value;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LoadDailyStatsFromDb Exception: {arg}");
		}
	}

	private static void IncrementDailyKill(int fractionId)
	{
		EnsureDailyStatsLoaded();
		DailySuccessByFraction.AddOrUpdate(fractionId, 1, (int _, int count) => count + 1);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.ExecuteAsync("INSERT INTO `gang_hitman_daily` (`fraction_id`, `stat_date`, `kill_count`) VALUES (@frac, @date, 1) ON DUPLICATE KEY UPDATE `kill_count` = `kill_count` + 1", new
				{
					frac = fractionId,
					date = ServerTime.NowMsk.ToString("yyyy-MM-dd")
				});
			}
			catch (Exception arg)
			{
				Log.Write($"IncrementDailyKill Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "IncrementDailyKill", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 1266) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}

	private static bool IsDailyRewardAlreadyGiven(DateTime statDate)
	{
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT 1 FROM `gang_hitman_daily_reward` WHERE `stat_date` = @date LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@date", statDate.ToString("yyyy-MM-dd"));
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			return dataTable != null && dataTable.Rows.Count > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"IsDailyRewardAlreadyGiven Exception: {arg}");
			return false;
		}
	}

	private static void MarkDailyRewardGiven(DateTime statDate)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.ExecuteAsync("INSERT INTO `gang_hitman_daily_reward` (`stat_date`, `rewarded_at`) VALUES (@date, @rewardedAt) ON DUPLICATE KEY UPDATE `rewarded_at` = @rewardedAt", new
				{
					date = statDate.ToString("yyyy-MM-dd"),
					rewardedAt = ServerTime.NowMsk
				});
			}
			catch (Exception arg)
			{
				Log.Write($"MarkDailyRewardGiven Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MarkDailyRewardGiven", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 1341) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}

	private static void PersistCharacterHitmanFields(int uuid, long orderCdUntil, long victimProtectedUntil)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.HitmanOrderCdUntil, orderCdUntil).Set((Characters v) => v.HitmanVictimProtectedUntil, victimProtectedUntil)
					.UpdateAsync();
			}
			catch (Exception arg)
			{
				Log.Write($"PersistCharacterHitmanFields Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PersistCharacterHitmanFields", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 1382) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}

	private static void PersistOrderCooldown(int uuid, long orderCdUntil)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Characters.Where((Characters v) => v.Uuid == uuid).Set((Characters v) => v.HitmanOrderCdUntil, orderCdUntil).UpdateAsync();
			}
			catch (Exception arg)
			{
				Log.Write($"PersistOrderCooldown Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PersistOrderCooldown", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangHitman.cs", 1425) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GangHitman admit rejected");
		}
	}
}
