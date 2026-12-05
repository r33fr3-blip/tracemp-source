using System;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class AdminUuidActions
{
	private static readonly nLog Log = new nLog("Core.AdminUuidActions");

	public const long GiveMoneyMaxAmount = 50000000000L;

	public const int GiveTraceCoinsMaxAmount = 100000;

	public const int GiveRubleMaxAmount = 25000;

	public const int ItemDataMaxLength = 25;

	private static ExtPlayer? FindOnline(int uuid)
	{
		return AdminTargetLookup.FindOnline(uuid);
	}

	private static bool TryResolveTargetName(int uuid, out string name)
	{
		if (Main.PlayerNames.TryGetValue(uuid, out string value) && !string.IsNullOrEmpty(value))
		{
			name = value;
			return true;
		}
		if (Trigger.IsOnMainThread)
		{
			name = "";
			return false;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `firstname`,`lastname` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			name = "";
			return false;
		}
		string text = dataTable.Rows[0]["firstname"]?.ToString() ?? "";
		string text2 = dataTable.Rows[0]["lastname"]?.ToString() ?? "";
		name = text + "_" + text2;
		return !string.IsNullOrWhiteSpace(text);
	}

	private static int GetStoredAdminLvl(int uuid, ExtPlayer? online)
	{
		CharacterData characterData = online?.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVLStored;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `adminlvl` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null)
		{
			throw new InvalidOperationException("Admin rank lookup unavailable");
		}
		if (dataTable.Rows.Count == 0)
		{
			return 0;
		}
		int.TryParse(dataTable.Rows[0]["adminlvl"]?.ToString(), out var result);
		return result;
	}

	public static async Task<string?> GiveMoneyByUuid(int adminUuid, string adminName, int targetUuid, long amount, string? operationKey = null)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (amount == 0L)
			{
				return "amount_invalid";
			}
			if (amount > 50000000000L || amount < -50000000000L)
			{
				return "amount_invalid";
			}
			if (!TryResolveTargetName(targetUuid, out string _))
			{
				return "target_not_found";
			}
			bool wasOnline = await Trigger.RunOnMainThreadAsync(() => FindOnline(targetUuid) != null, "GiveMoneyByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 90).ConfigureAwait(continueOnCapturedContext: false);
			if (!(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(string.IsNullOrWhiteSpace(operationKey) ? $"admin:givemoney:{adminUuid}:{targetUuid}:{amount}:{ServerTime.NowMsk:yyyyMMddHHmmss}" : operationKey, "admin", "givemoney", "character", targetUuid, amount, "admin_givemoney").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return "drain_failed";
			}
			GameLog.Money($"player({adminUuid})", $"player({targetUuid})", amount, "admin");
			GameLog.Admin(adminUuid, wasOnline ? $"giveMoney({amount})" : $"offGiveMoney({amount})", targetUuid);
			if (amount > 0)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					ExtPlayer extPlayer = FindOnline(targetUuid);
					if (!(extPlayer == null))
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 4386, LangFunc.GetText(LangType.Ru, DataName.MoneyIncome, amount), ServerTime.NowMsk);
					}
				}, "GiveMoneyByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 111).ConfigureAwait(continueOnCapturedContext: false);
			}
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"GiveMoneyByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static async Task<string?> GiveTraceCoinsByUuid(int adminUuid, string adminName, int targetUuid, int amount, string? operationKey = null)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (amount == 0)
			{
				return "amount_invalid";
			}
			if (amount > 100000 || amount < -100000)
			{
				return "amount_invalid";
			}
			if (!TryResolveTargetName(targetUuid, out string _))
			{
				return "target_not_found";
			}
			long accountId = await AccountIds.ResolveByUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
			if (accountId <= 0 || accountId > int.MaxValue)
			{
				return "target_not_found";
			}
			int applied = amount;
			if (amount < 0)
			{
				string text = await Main.GetLoginFromUUIDAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
				if (string.IsNullOrEmpty(text))
				{
					return "target_not_found";
				}
				int? num = await Money.TryGetTraceCoinsByLoginAsync(text).ConfigureAwait(continueOnCapturedContext: false);
				if (!num.HasValue)
				{
					return "target_not_found";
				}
				applied = -Math.Min(-amount, num.Value);
				if (applied == 0)
				{
					GameLog.Admin(adminUuid, "givetcoins(0)", targetUuid);
					return null;
				}
			}
			if (!(await EconomyTraceCoins.TryApplyByAccountIdAsync(string.IsNullOrWhiteSpace(operationKey) ? $"admin:givetcoins:{adminUuid}:{targetUuid}:{applied}:{ServerTime.NowMsk:yyyyMMddHHmmss}" : operationKey, payloadJson: JsonConvert.SerializeObject(new
			{
				adminUuid = adminUuid,
				targetUuid = targetUuid,
				amount = applied,
				kind = "givetcoins"
			}), domain: "admin", operationType: "givetcoins", accountId: (int)accountId, delta: applied).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return "adjust_failed";
			}
			if (await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer extPlayer = FindOnline(targetUuid);
				if (extPlayer == null)
				{
					return false;
				}
				AccountCurrencyEngine.SyncOnlineFromDb(extPlayer, AccountCurrency.TraceCoins);
				if (applied > 0)
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, LangFunc.GetText(LangType.Ru, DataName.TCIncome, applied, adminName), ServerTime.NowMsk);
				}
				return true;
			}, "GiveTraceCoinsByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 172).ConfigureAwait(continueOnCapturedContext: false))
			{
				GameLog.Admin(adminUuid, $"givetcoins({applied})", targetUuid);
			}
			else
			{
				string arg = (await Main.GetLoginFromUUIDAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
				GameLog.Admin(adminUuid, $"offgivetcoins({applied},{arg})", targetUuid);
			}
			return null;
		}
		catch (Exception arg2)
		{
			Log.Write($"GiveTraceCoinsByUuid Exception: {arg2}");
			return "exception";
		}
	}

	public static async Task<string?> GiveRubleCoinsByUuid(int adminUuid, string adminName, int targetUuid, int amount, string? operationKey = null)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (amount == 0)
			{
				return "amount_invalid";
			}
			if (amount > 25000 || amount < -25000)
			{
				return "amount_invalid";
			}
			if (!TryResolveTargetName(targetUuid, out string _))
			{
				return "target_not_found";
			}
			long num = await AccountIds.ResolveByUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
			if (num <= 0 || num > int.MaxValue)
			{
				return "target_not_found";
			}
			int accountId = (int)num;
			int applied = amount;
			if (amount < 0)
			{
				string text = await Main.GetLoginFromUUIDAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
				if (string.IsNullOrEmpty(text))
				{
					return "target_not_found";
				}
				int? num2 = await Money.TryGetRubleCoinsByLoginAsync(text).ConfigureAwait(continueOnCapturedContext: false);
				if (!num2.HasValue)
				{
					return "target_not_found";
				}
				applied = -Math.Min(-amount, num2.Value);
				if (applied == 0)
				{
					GameLog.Admin(adminUuid, "giveruble(0)", targetUuid);
					return null;
				}
			}
			if (!(await AccountCurrencyEngine.TryApplyAsync(string.IsNullOrWhiteSpace(operationKey) ? $"admin:giveruble:{adminUuid}:{targetUuid}:{applied}:{ServerTime.NowMsk:yyyyMMddHHmmssfff}" : operationKey, payloadJson: JsonConvert.SerializeObject(new
			{
				adminUuid = adminUuid,
				targetUuid = targetUuid,
				amount = applied,
				kind = "giveruble"
			}), domain: "admin", operationType: "giveruble", accountId: accountId, currency: AccountCurrency.RubleCoins, delta: applied).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return "adjust_failed";
			}
			if (await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer extPlayer = FindOnline(targetUuid);
				if (extPlayer == null)
				{
					return false;
				}
				AccountCurrencyEngine.SyncOnlineFromDb(extPlayer, AccountCurrency.RubleCoins);
				if (applied > 0)
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, $"Вы получили {applied} RUB от {adminName}", ServerTime.NowMsk);
				}
				return true;
			}, "GiveRubleCoinsByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 246).ConfigureAwait(continueOnCapturedContext: false))
			{
				GameLog.Admin(adminUuid, $"giveruble({applied})", targetUuid);
			}
			else
			{
				string arg = (await Main.GetLoginFromUUIDAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
				GameLog.Admin(adminUuid, $"offgiveruble({applied},{arg})", targetUuid);
			}
			return null;
		}
		catch (Exception arg2)
		{
			Log.Write($"GiveRubleCoinsByUuid Exception: {arg2}");
			return "exception";
		}
	}

	public static string? SetAdminByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (targetUuid == adminUuid)
			{
				return "target_is_self";
			}
			if (!TryResolveTargetName(targetUuid, out string name))
			{
				return "target_not_found";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (GetStoredAdminLvl(targetUuid, extPlayer) >= 1)
			{
				return "already_admin";
			}
			NeptuneEvo.Character.Save.Repository.SaveAdminLvl(targetUuid, 1);
			if (extPlayer.IsCharacterData())
			{
				CharacterData characterData = extPlayer.CharacterData;
				if (characterData == null)
				{
					return "target_offline";
				}
				characterData.AdminLVLStored = 1;
				characterData.AdminLVL = 0;
				EventPrivilegedAccess.SyncClient(extPlayer);
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, adminName + " Выдал Вам админ. права. Используйте /alogin", 3000);
			}
			Admin.AdminsLog(adminLvl, adminName + " выдал " + name + " админ. права 1 уровня", 1, "#FFB833", highRankActionHide: false, 8);
			GameLog.Admin(adminUuid, "setadmin", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SetAdminByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? DelAdminByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (targetUuid == adminUuid)
			{
				return "target_is_self";
			}
			if (!TryResolveTargetName(targetUuid, out string name))
			{
				return "target_not_found";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			int stored = GetStoredAdminLvl(targetUuid, extPlayer);
			if (stored < 1)
			{
				return "not_admin";
			}
			if (stored >= adminLvl)
			{
				return "target_admin_rank";
			}
			if (extPlayer != null)
			{
				NeptuneEvo.AdminDuty.Repository.ClearAdminCredentials(extPlayer);
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, adminName + " забрал у Вас админ. права", 3000);
			}
			else
			{
				using ServerBD serverBD = ServerDb.OpenMain();
				if (serverBD.Characters.Where((Characters c) => c.Uuid == targetUuid && c.Adminlvl == (int?)stored && c.Adminlvl < (int?)adminLvl).Set((Characters c) => c.Adminlvl, 0).Set((Characters c) => c.AloginPassword, string.Empty)
					.Set((Characters c) => c.AdminNick, string.Empty)
					.Set((Characters c) => c.AloginPersist, value: false)
					.Update() != 1)
				{
					return "target_changed";
				}
			}
			Admin.AdminsLog(adminLvl, adminName + " снял с " + name + " админ. права", 1, "#FFB833", highRankActionHide: false, 8);
			GameLog.Admin(adminUuid, "delAdmin", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"DelAdminByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static TaskQueueAdmitResult QueuePunishmentWrite(int uuid, byte punishment, Func<CancellationToken, Task> action)
	{
		IDisposable reservation = PlayerSaveCoordinator.TryReservePunishmentWrite(uuid);
		if (reservation == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		long generation = PlayerSaveCoordinator.Begin(uuid);
		TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			try
			{
				PlayerSaveResult playerSaveResult = await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () => PlayerSaveCoordinator.RunPartialAsync(uuid, punishment, generation, action, ct), 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (playerSaveResult != PlayerSaveResult.Saved)
				{
					Log.Write($"Punishment write uuid={uuid} kind={punishment} result={playerSaveResult}", nLog.Type.Error);
				}
			}
			finally
			{
				reservation.Dispose();
			}
		}, null, -1, default, 60000, TaskQueueWorkPolicy.MustRun, "QueuePunishmentWrite", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 357);
		if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
		{
			reservation.Dispose();
		}
		return taskQueueAdmitResult;
	}

	public static TaskQueueAdmitResult WarnOffline(int adminUuid, string adminName, int adminLevel, int uuid, string targetName, string reason)
	{
		return QueuePunishmentWrite(uuid, 4, async (CancellationToken ct) =>
		{
			await using ServerBD db = ServerDb.OpenMain();
			var character = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
				where c.Uuid == uuid
				select new { c.Uuid, c.Adminlvl, c.Warns, c.Warninfo }, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (character == null || character.Adminlvl >= adminLevel)
			{
				throw new InvalidOperationException("Warning target unavailable");
			}
			int num = Convert.ToInt32(character.Warns);
			if (num < 0 || num >= 3)
			{
				throw new InvalidOperationException("Invalid warning state");
			}
			WarnInfo warnInfo = CharacterJsonCodec.DeserializeWarn(character.Warninfo);
			warnInfo.Admin[num] = adminName;
			warnInfo.Reason[num] = reason;
			int warns = num + 1;
			int storedWarns = ((warns < 3) ? warns : 0);
			string storedInfo = CharacterJsonCodec.SerializeWarn((warns >= 3) ? new WarnInfo() : warnInfo, storedWarns);
			DateTime unwarn = ServerTime.NowMsk.AddDays(14.0);
			if (await db.Characters.Where((Characters c) => c.Uuid == uuid && c.Warns == character.Warns && c.Warninfo == character.Warninfo).Set((Characters c) => c.Warns, storedWarns).Set((Characters c) => c.Warninfo, storedInfo)
				.Set((Characters c) => c.Unwarn, unwarn)
				.UpdateAsync(ct)
				.ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException("Warning target changed");
			}
			await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				CharacterData characterData = FindOnline(uuid)?.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid)
				{
					characterData.Warns = storedWarns;
					characterData.WarnInfo = CharacterJsonCodec.DeserializeWarn(storedInfo);
					characterData.Unwarn = unwarn;
				}
			}, token, "WarnOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 395), ct, (CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer extPlayer = FindOnline(uuid);
				CharacterData characterData = (((object)extPlayer != null) ? extPlayer.GetCharacterData() : null);
				try
				{
					if (extPlayer != null && characterData != null && characterData.UUID == uuid)
					{
						if (extPlayer.GetFractionId() > 0)
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(extPlayer, FractionLogsType.UnInvite, "Получил предупреждение");
						}
						extPlayer.RemoveFractionMemberData();
						extPlayer.ClearAccessories();
						Customization.ApplyCharacter(extPlayer);
					}
					else
					{
						FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid);
						if (fractionMemberData != null)
						{
							if (!NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fractionMemberData.Id, uuid, isBdDell: true, null, fractionMemberData))
							{
								throw new InvalidOperationException("Warning membership admission rejected");
							}
							NeptuneEvo.Fractions.Table.Logs.Repository.AddOffLogs(fractionMemberData.Id, targetName, uuid, FractionLogsType.UnInvite, "Получил предупреждение");
						}
					}
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} выдал предупреждение игроку {targetName} в оффлайне | {warns}/3. Причина: {reason}");
					GameLog.Admin(adminUuid, "offwarnPlayer(" + reason + ")", uuid);
				}
				finally
				{
					if (warns >= 3)
					{
						if (extPlayer != null)
						{
							Ban.EnforceOnlineBan(extPlayer, ServerTime.NowMsk.AddMinutes(43200.0), "Warns 3/3", "Server", -2);
						}
						else
						{
							Ban.OfflineBanToNickName(targetName, ServerTime.NowMsk.AddMinutes(43200.0), ishard: false, "Warns 3/3", "Server");
						}
					}
					else if (extPlayer != null)
					{
						extPlayer.Kick("Предупреждение");
					}
				}
			}, token, "WarnOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 405)).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static TaskQueueAdmitResult SaveDemorganOffline(int uuid, int seconds, string adminName, string reason)
	{
		string info = CharacterJsonCodec.SerializeDemorgan((seconds > 0) ? new DemorganInfo
		{
			Admin = adminName,
			Reason = reason
		} : new DemorganInfo());
		return QueuePunishmentWrite(uuid, 6, async (CancellationToken ct) =>
		{
			await using ServerBD db = ServerDb.OpenMain();
			if (await db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Characters c) => c.Demorgan, seconds).Set((Characters c) => c.Demorganinfo, info)
				.Set((Characters c) => c.Arrest, 0)
				.Set((Expression<Func<Characters, string>>)((Characters c) => c.Arrestinfo), (string)null)
				.UpdateAsync(ct)
				.ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				throw new InvalidOperationException("Custody target unavailable");
			}
			await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
			{
				CharacterData characterData = FindOnline(uuid)?.GetCharacterData();
				if (characterData != null && characterData.UUID == uuid)
				{
					characterData.DemorganTime = seconds;
					characterData.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(info);
					characterData.ArrestTime = 0;
					characterData.ArrestType = 0;
					characterData.ArrestInfo = new ArrestInfo();
					Spawn.ApplyCustodyToOnline(uuid);
				}
			}, token, "SaveDemorganOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 455), ct).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static string? UnwarnByUuid(int adminUuid, string adminName, int targetUuid)
	{
		try
		{
			if (!TryResolveTargetName(targetUuid, out string targetName))
			{
				return "target_not_found";
			}
			if (PlayerSaveCoordinator.IsCharacterOperationPending(targetUuid))
			{
				return "character_operation_pending";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			CharacterData characterData = (((object)extPlayer != null) ? extPlayer.GetCharacterData() : null);
			if (characterData != null)
			{
				if (characterData.Warns <= 0)
				{
					return "no_warn";
				}
				if (characterData.Warns > 3)
				{
					return "invalid_warn_state";
				}
				int remainingWarns = characterData.Warns - 1;
				WarnInfo warnInfo = CharacterJsonCodec.DeserializeWarn(CharacterJsonCodec.SerializeWarn(characterData.WarnInfo, characterData.Warns));
				warnInfo.Admin[remainingWarns] = "-1";
				warnInfo.Reason[remainingWarns] = "-1";
				characterData.Warns = remainingWarns;
				characterData.WarnInfo = warnInfo;
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, $"С Вас было снято предупреждение, осталось {remainingWarns} варнов", 3000);
				Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} снял предупреждение с игрока {targetName}. Осталось {remainingWarns}/3.");
				GameLog.Admin(adminUuid, "unwarn", targetUuid);
				return null;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			var character = (from c in serverBD.Characters
				where c.Uuid == targetUuid
				select new { c.Warns, c.Warninfo }).FirstOrDefault();
			if (character == null)
			{
				return "target_not_found";
			}
			if (character.Warns.GetValueOrDefault() <= 0)
			{
				return "no_warn";
			}
			if (character.Warns > 3)
			{
				return "invalid_warn_state";
			}
			int num = character.Warns.Value - 1;
			WarnInfo warnInfo2 = CharacterJsonCodec.DeserializeWarn(character.Warninfo);
			warnInfo2.Admin[num] = "-1";
			warnInfo2.Reason[num] = "-1";
			int storedWarns = num;
			string storedInfo = CharacterJsonCodec.SerializeWarn(warnInfo2, num);
			return (QueuePunishmentWrite(targetUuid, 4, async (CancellationToken ct) =>
			{
				await using ServerBD write = ServerDb.OpenMain();
				if (await write.Characters.Where((Characters c) => c.Uuid == targetUuid && c.Warns == character.Warns && c.Warninfo == character.Warninfo).Set((Characters c) => c.Warns, storedWarns).Set((Characters c) => c.Warninfo, storedInfo)
					.UpdateAsync(ct)
					.ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InvalidOperationException("Warning target changed");
				}
				await PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
				{
					CharacterData characterData2 = FindOnline(targetUuid)?.GetCharacterData();
					if (characterData2 != null && characterData2.UUID == targetUuid)
					{
						characterData2.Warns = storedWarns;
						characterData2.WarnInfo = CharacterJsonCodec.DeserializeWarn(storedInfo);
					}
				}, token, "UnwarnByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 513), ct, (CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
				{
					ExtPlayer extPlayer2 = FindOnline(targetUuid);
					if ((object)extPlayer2 != null && extPlayer2.GetCharacterData()?.UUID == targetUuid)
					{
						Notify.Send(extPlayer2, NotifyType.Info, NotifyPosition.BottomCenter, $"С Вас было снято предупреждение, осталось {storedWarns} варнов", 3000);
					}
					Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} снял предупреждение с игрока {targetName}. Осталось {storedWarns}/3.");
					GameLog.Admin(adminUuid, "unwarn", targetUuid);
				}, token, "UnwarnByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 522)).ConfigureAwait(continueOnCapturedContext: false);
			}) == TaskQueueAdmitResult.Accepted) ? null : "character_operation_pending";
		}
		catch (Exception arg)
		{
			Log.Write($"UnwarnByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? SetAdminRankByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid, int rank)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (targetUuid == adminUuid)
			{
				return "target_is_self";
			}
			if (rank < 1 || rank >= adminLvl)
			{
				return "rank_invalid";
			}
			if (!TryResolveTargetName(targetUuid, out string name))
			{
				return "target_not_found";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			int stored = GetStoredAdminLvl(targetUuid, extPlayer);
			if (stored < 1)
			{
				return "not_admin";
			}
			if (stored >= adminLvl)
			{
				return "target_admin_rank";
			}
			if (extPlayer == null)
			{
				using ServerBD serverBD = ServerDb.OpenMain();
				if (serverBD.Characters.Where((Characters c) => c.Uuid == targetUuid && c.Adminlvl == (int?)stored && c.Adminlvl < (int?)adminLvl).Set((Characters c) => c.Adminlvl, rank).Update() != 1)
				{
					return "target_changed";
				}
			}
			else
			{
				NeptuneEvo.Character.Save.Repository.SaveAdminLvl(targetUuid, rank);
			}
			if (extPlayer.IsCharacterData())
			{
				CharacterData characterData = extPlayer.CharacterData;
				if (characterData == null)
				{
					return "target_offline";
				}
				characterData.AdminLVLStored = rank;
				if (NeptuneEvo.AdminDuty.Repository.IsOnDuty(extPlayer))
				{
					characterData.AdminLVL = rank;
					extPlayer.SetSharedData("ALVL", rank);
					NeptuneEvo.AdminDuty.Repository.ApplyAdminClothes(extPlayer);
					ReportSys.RefreshAdminReportPanel(extPlayer);
				}
				EventPrivilegedAccess.SyncClient(extPlayer);
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, $"{adminName} выдал Вам {rank} уровень админ. прав", 3000);
			}
			Admin.AdminsLog(adminLvl, $"{adminName} выдал {name} {rank} уровень админ. прав", 1, "#FFB833", highRankActionHide: false, 8);
			GameLog.Admin(adminUuid, $"setAdminRank({rank})", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SetAdminRankByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? SlapByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData == null || sessionData.DeathData.IsDying)
			{
				return "target_offline";
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(extPlayer, extPlayer.Position + new Vector3(0f, 0f, 5f));
			Admin.AdminLog(adminLvl, $"{adminName} подкинул {extPlayer.GetName()} ({extPlayer.Value})");
			Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + adminName + " подкинул Вас", 3000);
			GameLog.Admin(adminUuid, "Slap", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SlapByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? FreezeByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			Admin.AdminLog(adminLvl, $"{adminName} заморозил {extPlayer.Name} ({extPlayer.Value})");
			ClientEvents.freeze(extPlayer, true);
			GameLog.Admin(adminUuid, "freeze", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"FreezeByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? UnfreezeByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			Admin.AdminLog(adminLvl, $"{adminName} разморозил {extPlayer.Name} ({extPlayer.Value})");
			ClientEvents.freeze(extPlayer, false);
			GameLog.Admin(adminUuid, "unfreeze", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"UnfreezeByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? KillByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData == null)
			{
				return "target_offline";
			}
			Admin.AdminsLog(adminLvl, $"{adminName} убил игрока {extPlayer.Name} ({extPlayer.Value})", 1, "#636363", highRankActionHide: true, 9);
			if (!sessionData.DeathData.IsDying)
			{
				AnticheatTac.SetPlayerHealth(extPlayer, 0);
			}
			else
			{
				Ems.FinishToHospital(extPlayer);
			}
			GameLog.Admin(adminUuid, "killPlayer", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"KillByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? ReviveByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData == null)
			{
				return "target_offline";
			}
			if (!sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath)
			{
				return "target_not_dead";
			}
			Admin.AdminsLog(adminLvl, $"{adminName} возродил игрока {extPlayer.Name} ({extPlayer.Value})", 2, "#636363", highRankActionHide: true, 8);
			GameLog.Admin(adminUuid, "revivePlayer", targetUuid);
			EventSys.SendCoolMsg(extPlayer, "Администрация", "Реанимация", "Администратор " + adminName + " реанимировал Вас", "", 7000);
			Admin.ReviveMe(extPlayer);
			AnticheatTac.SetPlayerHealth(extPlayer, 100);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"ReviveByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? SendCreatorByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			if (!Customization.SendToCreator(extPlayer))
			{
				return "creator_failed";
			}
			Admin.AdminsLog(adminLvl, $"{adminName} отправил в creator {extPlayer.Name} ({extPlayer.Value})", 1, "#636363", highRankActionHide: true, 8);
			GameLog.Admin(adminUuid, "sendcreator", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SendCreatorByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? ClearWantedByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			Police.setPlayerWantedLevel(extPlayer, null);
			GameLog.Admin(adminUuid, "clear", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"ClearWantedByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? CrClearByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (!TryResolveTargetName(targetUuid, out string targetName))
			{
				return "target_not_found";
			}
			if (Trigger.IsOnMainThread)
			{
				return (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						if (await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false) > 0)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								ExtPlayer extPlayer2 = FindOnline(targetUuid);
								if (extPlayer2 != null)
								{
									Notify.Send(extPlayer2, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + adminName + " снял с вас судимость", 5000);
								}
								GameLog.Admin(adminUuid, "crclear", targetUuid);
								Admin.AdminsLog(adminLvl, $"{adminName} снял судимость с {targetName} (#{targetUuid})", 2, "#FFB833", highRankActionHide: true, 8);
							}, "CrClearByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 749).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"CrClearByUuid Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CrClearByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 743) == TaskQueueAdmitResult.Accepted) ? null : "queue_full";
			}
			if (NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuid(targetUuid) <= 0)
			{
				return "no_criminal_record";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer != null)
			{
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + adminName + " снял с вас судимость", 5000);
			}
			GameLog.Admin(adminUuid, "crclear", targetUuid);
			Admin.AdminsLog(adminLvl, $"{adminName} снял судимость с {targetName} (#{targetUuid})", 2, "#FFB833", highRankActionHide: true, 8);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"CrClearByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? CrimeBanByUuid(int adminUuid, string adminName, int targetUuid, string reason)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (string.IsNullOrWhiteSpace(reason))
			{
				return "comment_required";
			}
			if (!TryResolveTargetName(targetUuid, out string name))
			{
				return "target_not_found";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer.IsCharacterData())
			{
				CharacterData characterData = extPlayer.CharacterData;
				if (characterData == null)
				{
					return "target_offline";
				}
				if (characterData.IsBannedCrime)
				{
					return "already_crimebanned";
				}
				characterData.IsBannedCrime = true;
				characterData.BanCrimeReason = reason;
				Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} ограничил доступ к системам capture и bizwar персонажу {extPlayer.Name}({extPlayer.Value}) навсегда. Причина: {reason}", extPlayer);
				GameLog.Admin(adminUuid, "crimeban(" + reason + ")", targetUuid);
				return null;
			}
			using (ServerBD serverBD = ServerDb.OpenMain())
			{
				var anon = (from c in serverBD.Characters
					where c.Uuid == targetUuid
					select new { c.Uuid, c.IsBannedCrime }).FirstOrDefault();
				if (anon == null)
				{
					return "target_not_found";
				}
				if (anon.IsBannedCrime)
				{
					return "already_crimebanned";
				}
				serverBD.Characters.Where((Characters c) => c.Uuid == targetUuid).Set((Characters c) => c.IsBannedCrime, value: true).Set((Characters c) => c.BanCrimeReason, reason)
					.Update();
			}
			Trigger.SendToAdmins(1, "~r~" + CommandsAccess.AdminPrefix + adminName + " ограничил доступ к системам capture и bizwar персонажу " + name + " в оффлайне навсегда. Причина: " + reason + ".", 0);
			GameLog.Admin(adminUuid, "crimeban(" + reason + ")", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"CrimeBanByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? UncrimeBanByUuid(int adminUuid, string adminName, int targetUuid)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (!TryResolveTargetName(targetUuid, out string name))
			{
				return "target_not_found";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer.IsCharacterData())
			{
				CharacterData characterData = extPlayer.CharacterData;
				if (characterData == null)
				{
					return "target_offline";
				}
				if (!characterData.IsBannedCrime)
				{
					return "not_crimebanned";
				}
				characterData.IsBannedCrime = false;
				characterData.BanCrimeReason = "";
				Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.UnblockBizAdmin, CommandsAccess.AdminPrefix, adminName, extPlayer.Name), 0);
				GameLog.Admin(adminUuid, "uncrimeban", targetUuid);
				return null;
			}
			using (ServerBD serverBD = ServerDb.OpenMain())
			{
				var anon = (from c in serverBD.Characters
					where c.Uuid == targetUuid
					select new { c.Uuid, c.IsBannedCrime }).FirstOrDefault();
				if (anon == null)
				{
					return "target_not_found";
				}
				if (!anon.IsBannedCrime)
				{
					return "not_crimebanned";
				}
				serverBD.Characters.Where((Characters c) => c.Uuid == targetUuid).Set((Characters c) => c.IsBannedCrime, value: false).Set((Characters c) => c.BanCrimeReason, string.Empty)
					.Update();
			}
			Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.UnblockBizAdmin, CommandsAccess.AdminPrefix, adminName, name), 0);
			GameLog.Admin(adminUuid, "offuncrimeban", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"UncrimeBanByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? SaveServerByUuid(int adminUuid)
	{
		try
		{
			Admin.SaveServer();
			GameLog.Admin(adminUuid, "saveserver");
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SaveServerByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? RestartByUuid(int adminUuid, string adminName, string reason)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(reason))
			{
				reason = "Происходит плановая перезагрузка сервера!";
			}
			GameLog.Admin(adminUuid, "restart(" + reason + ")");
			Admin.stopServer(adminName, reason);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"RestartByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? PromoSyncByUuid(int adminUuid)
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await SyncThread.PromoSync();
				Trigger.SetMainTask(() =>
				{
					try
					{
						foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
						{
							try
							{
								CharacterData characterData = player.GetCharacterData();
								if (characterData != null)
								{
									player.SetSharedData("IS_MEDIA", Main.Media.Contains(characterData.UUID));
								}
							}
							catch (Exception arg2)
							{
								Log.Write($"PromoSyncByUuid Foreach Exception: {arg2}");
							}
						}
					}
					catch (Exception arg3)
					{
						Log.Write($"PromoSyncByUuid Task Exception: {arg3}");
					}
				}, "PromoSyncByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 917);
			}, -1, default, 300000, TaskQueueWorkPolicy.ExecuteAll, "PromoSyncByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 914) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("PromoSyncByUuid SetDefaultTask admit rejected");
			}
			GameLog.Admin(adminUuid, "promosync");
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"PromoSyncByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? BonusSyncByUuid(int adminUuid)
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await SyncThread.BonusSync();
			}, -1, default, 300000, TaskQueueWorkPolicy.ExecuteAll, "BonusSyncByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 957) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("BonusSyncByUuid SetDefaultTask admit rejected");
			}
			GameLog.Admin(adminUuid, "bonussync");
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"BonusSyncByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? TpToCoordsByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid, float x, float y, float z)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null || !extPlayer.IsCharacterData())
			{
				return "target_offline";
			}
			uint playerDimension = UpdateData.GetPlayerDimension(extPlayer);
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(extPlayer, new Vector3(x, y, z), playerDimension, instancedFullVoiceAndRadioReset: false);
			Admin.AdminLog(adminLvl, $"{adminName} телепортировал {extPlayer.Name} ({extPlayer.Value}) на {x} {y} {z}");
			GameLog.Admin(adminUuid, $"tpCoords({x},{y},{z})", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"TpToCoordsByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static string? SetDimByUuid(int adminUuid, string adminName, int adminLvl, int targetUuid, int dim)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			ExtPlayer extPlayer = FindOnline(targetUuid);
			if (extPlayer == null)
			{
				return "target_offline";
			}
			SessionData sessionData = extPlayer.GetSessionData();
			if (sessionData == null)
			{
				return "target_offline";
			}
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				return "target_offline";
			}
			if (sessionData.TestDriveVehicle != null)
			{
				return "target_on_testdrive";
			}
			if (characterData.InsideHouseID != -1 && characterData.AdminLVL == 0)
			{
				return "target_in_house";
			}
			TeleportDetectMonitor.ChangeDimensionArmed(extPlayer, (uint)dim);
			Admin.AdminLog(adminLvl, $"{adminName} выставил Dimension({dim}) {extPlayer.Name} ({extPlayer.Value})");
			GameLog.Admin(adminUuid, $"setDim({dim})", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"SetDimByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static async Task<string?> GiveItemByUuid(int adminUuid, string adminName, int targetUuid, int itemIdRaw, string? itemData)
	{
		try
		{
			if (targetUuid <= 0)
			{
				return "target_required";
			}
			if (!Enum.IsDefined(typeof(ItemId), itemIdRaw))
			{
				return "item_invalid";
			}
			if (itemIdRaw == 0)
			{
				return "item_invalid";
			}
			if (!TryResolveTargetName(targetUuid, out string _))
			{
				return "target_not_found";
			}
			if (itemData == null)
			{
				itemData = "";
			}
			if (itemData.Length > 25)
			{
				return "itemdata_too_long";
			}
			if ((await NeptuneEvo.Chars.Repository.AddNewItemAsync(await Trigger.RunOnMainThreadAsync(() => FindOnline(targetUuid), "GiveItemByUuid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminUuidActions.cs", 1035).ConfigureAwait(continueOnCapturedContext: false), $"char_{targetUuid}", "inventory", (ItemId)itemIdRaw, 1, itemData).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
			{
				return "inventory_full";
			}
			GameLog.Admin(adminUuid, $"giveitem({(ItemId)itemIdRaw},{itemData})", targetUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"GiveItemByUuid Exception: {arg}");
			return "exception";
		}
	}

	public static async Task<string?> RemoveItemBySqlId(int adminUuid, int sqlId)
	{
		try
		{
			if (sqlId <= 0)
			{
				return "item_not_found";
			}
			string text = await NeptuneEvo.Chars.Repository.AdminDeleteItemBySqlIdAsync(sqlId).ConfigureAwait(continueOnCapturedContext: false);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
			GameLog.Admin(adminUuid, $"removeitem({sqlId})");
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"RemoveItemBySqlId Exception: {arg}");
			return "exception";
		}
	}
}
