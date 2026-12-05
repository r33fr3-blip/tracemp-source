using System;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.AdminDuty;

public static class Repository
{
	private static readonly nLog Log = new nLog("AdminDuty");

	private static readonly Regex AdminNickRegex = new Regex("^[a-zA-Z]+$", RegexOptions.Compiled);

	private const int MinNickLength = 3;

	private const int MaxNickLength = 24;

	public static bool HasAdminInDb(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVLStored > 0;
		}
		return false;
	}

	public static string GetAdminDisplayName(ExtPlayer player)
	{
		if (player == null)
		{
			return "";
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && !string.IsNullOrEmpty(characterData.AdminNick))
		{
			return characterData.AdminNick;
		}
		return player.Name ?? "";
	}

	public static string GetAdminDisplayName(int uuid)
	{
		if (uuid <= 0)
		{
			return "";
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			string adminDisplayName = GetAdminDisplayName(playerByUUID);
			if (!string.IsNullOrEmpty(adminDisplayName))
			{
				return adminDisplayName;
			}
		}
		if (Main.PlayerNames.TryGetValue(uuid, out string value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (Thread.CurrentThread.Name == "Main")
		{
			return uuid.ToString();
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `admin_nick`,`firstname`,`lastname` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				string text = dataTable.Rows[0]["admin_nick"]?.ToString();
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text.Trim();
				}
				string text2 = dataTable.Rows[0]["firstname"]?.ToString() ?? "";
				string text3 = dataTable.Rows[0]["lastname"]?.ToString() ?? "";
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2 + "_" + text3;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GetAdminDisplayName({uuid}) Exception: {arg}");
		}
		return uuid.ToString();
	}

	public static bool IsOnDuty(ExtPlayer player)
	{
		return player.GetSessionData()?.AdminDuty ?? false;
	}

	public static bool IsAdminRestricted(ExtPlayer player)
	{
		if (!IsOnDuty(player))
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.AdminLVL >= 1)
		{
			return characterData.AdminLVL <= 9;
		}
		return false;
	}

	public static bool IsRedNameMandatory(int adminLvl)
	{
		if (adminLvl >= 1)
		{
			return adminLvl <= 9;
		}
		return false;
	}

	public static bool TryNotifyRestricted(ExtPlayer player)
	{
		if (!IsAdminRestricted(player))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
		return true;
	}

	public static bool IsClothesSlotLocked(ExtPlayer player, int accessoriesSlotId)
	{
		if (!IsAdminRestricted(player))
		{
			return false;
		}
		if (accessoriesSlotId != 5 && accessoriesSlotId != 6 && accessoriesSlotId != 9)
		{
			return accessoriesSlotId == 13;
		}
		return true;
	}

	public static bool TryValidateAdminNick(string rawNick, int selfUuid, out string? nick, out string? errorMessage)
	{
		nick = null;
		errorMessage = null;
		if (string.IsNullOrWhiteSpace(rawNick))
		{
			errorMessage = LangFunc.GetText(LangType.Ru, DataName.AloginNickInvalid);
			return false;
		}
		nick = Main.BlockSymbols(Main.RainbowExploit(rawNick.Trim()));
		if (nick.Contains('_') || nick.Contains(' ') || nick.Length < 3 || nick.Length > 24 || !AdminNickRegex.IsMatch(nick))
		{
			errorMessage = LangFunc.GetText(LangType.Ru, DataName.AloginNickInvalid);
			return false;
		}
		string text = nick;
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			string nickLower = text.ToLower();
			if ((from c in serverBD.Characters
				where string.Concat(c.Firstname + "_", c.Lastname).ToLower() == nickLower && c.Uuid != selfUuid
				select c.Uuid).FirstOrDefault() != 0)
			{
				errorMessage = LangFunc.GetText(LangType.Ru, DataName.AloginNickTaken);
				return false;
			}
			if ((from c in serverBD.Characters
				where c.AdminNick != null && c.AdminNick.ToLower() == nickLower && c.Uuid != selfUuid
				select c.Uuid).FirstOrDefault() != 0)
			{
				errorMessage = LangFunc.GetText(LangType.Ru, DataName.AloginNickTaken);
				return false;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryValidateAdminNick Exception: {arg}");
			errorMessage = LangFunc.GetText(LangType.Ru, DataName.AloginNickTaken);
			return false;
		}
		return true;
	}

	public static void CMD_Alogin(ExtPlayer player, string args)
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
			if (characterData.AdminLVLStored <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginNotAdmin), 3000);
				return;
			}
			if (sessionData.AdminDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginAlreadyOnDuty), 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(args))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginUsage), 4000);
				return;
			}
			string[] array = args.Trim().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (string.IsNullOrEmpty(characterData.AloginPassword))
			{
				if (array.Length != 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginSetupUsage), 4000);
					return;
				}
				string text = array[0];
				string text2 = array[1];
				if (text != text2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginPasswordMismatch), 3000);
					return;
				}
				if (text.Length < 4)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginPasswordShort), 3000);
					return;
				}
				if (!TryValidateAdminNick(array[2], characterData.UUID, out string nick, out string errorMessage) || nick == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, errorMessage ?? string.Empty, 3000);
					return;
				}
				string passwordHash = (characterData.AloginPassword = PasswordArgon2Hasher.Hash(text));
				characterData.AdminNick = nick;
				NeptuneEvo.Character.Save.Repository.SaveAlogin(characterData.UUID, passwordHash, nick);
				EnterDuty(player);
			}
			else if (array.Length != 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginUsage), 4000);
			}
			else if (!PasswordArgon2Hasher.Verify(characterData.AloginPassword, array[0]))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginWrongPassword), 3000);
			}
			else
			{
				EnterDuty(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Alogin Exception: {arg}");
		}
	}

	public static void CMD_Alogout(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				if (!sessionData.AdminDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlogoutNotOnDuty), 3000);
					return;
				}
				ExitDuty(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlogoutSuccess), 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Alogout Exception: {arg}");
		}
	}

	public static void EnterDuty(ExtPlayer player, bool fromPersist = false)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && characterData.AdminLVLStored > 0 && !sessionData.AdminDuty && !string.IsNullOrEmpty(characterData.AdminNick))
		{
			characterData.AdminLVL = characterData.AdminLVLStored;
			sessionData.AdminDuty = true;
			OpenDutySession(sessionData, characterData);
			WriteAloginPersist(player, enabled: true);
			SwapDisplayName(player, characterData.FirstName + "_" + characterData.LastName, characterData.AdminNick);
			if (IsRedNameMandatory(characterData.AdminLVL))
			{
				characterData.ConfigData.AdminOption.RedName = true;
			}
			NeptuneEvo.Character.BindConfig.Repository.InitAdmin(player);
			ApplyAdminClothes(player);
			NeptuneEvo.Core.GameLog.Admin(characterData.UUID, fromPersist ? "alogin_persist" : "alogin");
			if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 5)
			{
				Trigger.SendToAdmins(1, $"!{{#FFB833}}[A] {characterData.AdminNick} авторизовался ({characterData.AdminLVL} lvl)", 0);
			}
			if (!fromPersist)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginSuccess), 3000);
			}
		}
	}

	public static void ExitDuty(ExtPlayer player, bool restoreClothes = true, bool clearPersist = true)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && sessionData.AdminDuty)
		{
			string adminNick = characterData.AdminNick;
			string toName = characterData.FirstName + "_" + characterData.LastName;
			int uUID = characterData.UUID;
			CloseDutySession(sessionData, uUID);
			NeptuneEvo.Core.GameLog.Admin(uUID, clearPersist ? "alogout" : "alogout_session");
			sessionData.AdminDuty = false;
			characterData.AdminLVL = 0;
			ReportSys.ReleaseOpenTicketsAssignedTo(uUID);
			if (!string.IsNullOrEmpty(adminNick))
			{
				SwapDisplayName(player, adminNick, toName);
			}
			ClearAdminSession(player, restoreClothes);
			if (clearPersist)
			{
				WriteAloginPersist(player, enabled: false);
			}
		}
	}

	public static void TryRestoreDuty(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || sessionData.AdminDuty || !characterData.AloginPersist)
			{
				return;
			}
			if (characterData.AdminLVLStored <= 0 || string.IsNullOrEmpty(characterData.AdminNick) || string.IsNullOrEmpty(characterData.AloginPassword))
			{
				WriteAloginPersist(player, enabled: false);
				return;
			}
			long accountId = player.GetAccountData()?.AccountId ?? 0;
			string ip = sessionData.Address ?? "";
			string hwid = sessionData.RealHWID ?? "";
			int playerId = player.Value;
			int gen = sessionData.SessionGeneration;
			if (accountId <= 0)
			{
				WriteAloginPersist(player, enabled: false);
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					bool ok = await AccountLoginHistory.MatchesPriorSessionAsync(accountId, ip, hwid);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer player2))
							{
								SessionData sessionData2 = player2.GetSessionData();
								CharacterData characterData2 = player2.GetCharacterData();
								if (sessionData2 != null && characterData2 != null && !sessionData2.AdminDuty)
								{
									if (!ok || !characterData2.AloginPersist)
									{
										WriteAloginPersist(player2, enabled: false);
									}
									else
									{
										EnterDuty(player2, fromPersist: true);
									}
								}
							}
						}
						catch (Exception arg3)
						{
							Log.Write($"TryRestoreDuty main Exception: {arg3}");
						}
					}, "TryRestoreDuty", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\AdminDuty\\Repository.cs", 409);
				}
				catch (Exception arg2)
				{
					Log.Write($"TryRestoreDuty async Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryRestoreDuty", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\AdminDuty\\Repository.cs", 404) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryRestoreDuty Exception: {arg}");
		}
	}

	public static void OnAfterCharacterApplied(ExtPlayer player)
	{
		try
		{
			if (IsOnDuty(player))
			{
				ApplyAdminClothes(player);
			}
			else
			{
				TryRestoreDuty(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnAfterCharacterApplied Exception: {arg}");
		}
	}

	public static void TickActiveMinute(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.AdminDuty)
		{
			sessionData.AdminDutyActiveMinutes++;
		}
	}

	public static void CloseAllOnlineDutySessions()
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (IsOnDuty(player))
				{
					ExitDuty(player, restoreClothes: false, clearPersist: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CloseAllOnlineDutySessions Exception: {arg}");
		}
	}

	public static void CloseOrphanDutySessions()
	{
		try
		{
			NeptuneEvo.Core.GameLog.AdminDutyCloseOrphans();
		}
		catch (Exception arg)
		{
			Log.Write($"CloseOrphanDutySessions Exception: {arg}");
		}
	}

	public static (int today, int week, int month, int total) GetDutyAggregates(int adminUuid)
	{
		if (Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Duty aggregates must be loaded asynchronously on the main thread");
		}
		return GetDutyAggregatesAsync(adminUuid).GetAwaiter().GetResult();
	}

	public static async Task<(int today, int week, int month, int total)> GetDutyAggregatesAsync(int adminUuid, CancellationToken cancellationToken = default(CancellationToken))
	{
		int today = 0;
		int week = 0;
		int month = 0;
		int total = 0;
		try
		{
			DateTime now = DateTime.Now;
			DateTime date = now.Date;
			DateTime dateTime = date.AddDays(0 - date.DayOfWeek + 1);
			if (date.DayOfWeek == DayOfWeek.Sunday)
			{
				dateTime = date.AddDays(-6.0);
			}
			DateTime dateTime2 = new DateTime(now.Year, now.Month, 1);
			using MySqlCommand cmd = new MySqlCommand("SELECT COALESCE(SUM(CASE WHEN `start` >= @dayStart THEN `active_minutes` ELSE 0 END), 0) AS today_m, COALESCE(SUM(CASE WHEN `start` >= @weekStart THEN `active_minutes` ELSE 0 END), 0) AS week_m, COALESCE(SUM(CASE WHEN `start` >= @monthStart THEN `active_minutes` ELSE 0 END), 0) AS month_m, COALESCE(SUM(`active_minutes`), 0) AS total_m FROM `adminduty_log` WHERE `admin_uuid`=@uuid AND `end` IS NOT NULL");
			cmd.Parameters.AddWithValue("@uuid", adminUuid);
			cmd.Parameters.AddWithValue("@dayStart", date.ToString("s"));
			cmd.Parameters.AddWithValue("@weekStart", dateTime.ToString("s"));
			cmd.Parameters.AddWithValue("@monthStart", dateTime2.ToString("s"));
			using DataTable dataTable = await MySQL.ReadLogsAsync(cmd, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				DataRow dataRow = dataTable.Rows[0];
				today = Convert.ToInt32(dataRow["today_m"]);
				week = Convert.ToInt32(dataRow["week_m"]);
				month = Convert.ToInt32(dataRow["month_m"]);
				total = Convert.ToInt32(dataRow["total_m"]);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception arg)
		{
			Log.Write($"GetDutyAggregates Exception: {arg}");
			throw;
		}
		return (today: today, week: week, month: month, total: total);
	}

	private static void OpenDutySession(SessionData sessionData, CharacterData characterData)
	{
		DateTime now = DateTime.Now;
		sessionData.AdminDutyLogId = 1;
		sessionData.AdminDutyStarted = now;
		sessionData.AdminDutyActiveMinutes = 0;
		NeptuneEvo.Core.GameLog.AdminDutyOpen(characterData.UUID, characterData.AdminNick, now);
	}

	private static void CloseDutySession(SessionData sessionData, int adminUuid)
	{
		if (sessionData.AdminDutyLogId > 0 || !(sessionData.AdminDutyStarted == DateTime.MinValue))
		{
			NeptuneEvo.Core.GameLog.AdminDutyClose(adminUuid, DateTime.Now, sessionData.AdminDutyActiveMinutes);
			sessionData.AdminDutyLogId = 0;
			sessionData.AdminDutyStarted = DateTime.MinValue;
			sessionData.AdminDutyActiveMinutes = 0;
		}
	}

	public static void OnDisconnect(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.AdminDuty)
			{
				ExitDuty(player, restoreClothes: false, clearPersist: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnDisconnect Exception: {arg}");
		}
	}

	public static void ClearAdminCredentials(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (IsOnDuty(player))
			{
				ExitDuty(player);
			}
			else
			{
				WriteAloginPersist(player, enabled: false);
			}
			characterData.AloginPassword = string.Empty;
			characterData.AdminNick = string.Empty;
			characterData.AloginPersist = false;
			characterData.AdminLVLStored = 0;
			characterData.AdminLVL = 0;
			NeptuneEvo.Character.Save.Repository.SaveAdminLvl(characterData.UUID, 0);
			NeptuneEvo.Character.Save.Repository.ClearAlogin(characterData.UUID);
			EventPrivilegedAccess.SyncClient(player);
		}
	}

	private static void WriteAloginPersist(ExtPlayer player, bool enabled)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			characterData.AloginPersist = enabled;
			NeptuneEvo.Character.Save.Repository.SaveAloginPersist(characterData.UUID, enabled);
		}
	}

	public static void ApplyAdminClothes(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && IsOnDuty(player) && characterData.AdminLVL >= 1 && characterData.AdminLVL <= 9 && TryGetSuit(characterData.AdminLVL, characterData.Gender, out var legs, out var tops, out var shoes, out var texture))
		{
			ClothesComponents.SetSpecialClothes(player, 4, legs, texture);
			ClothesComponents.SetSpecialClothes(player, 11, tops, texture);
			ClothesComponents.SetSpecialClothes(player, 6, shoes, texture);
			ClothesComponents.SetSpecialClothes(player, 3, characterData.Gender ? 15 : 3, 0);
			ClothesComponents.SetSpecialClothes(player, 8, characterData.Gender ? 15 : 14, 0);
			ClothesComponents.UpdateClothes(player, force: true);
		}
	}

	public static void RefreshAdminClothes(ExtPlayer player)
	{
		if (IsAdminRestricted(player))
		{
			ApplyAdminClothes(player);
		}
	}

	private static bool TryGetSuit(int lvl, bool male, out int legs, out int tops, out int shoes, out int texture)
	{
		legs = (tops = (shoes = (texture = 0)));
		if (lvl >= 1 && lvl <= 3)
		{
			texture = 1;
		}
		else if (lvl >= 4 && lvl <= 5)
		{
			texture = 0;
		}
		else if (lvl >= 6 && lvl <= 7)
		{
			texture = 2;
		}
		else
		{
			if (lvl < 8 || lvl > 9)
			{
				return false;
			}
			texture = 5;
		}
		if (male)
		{
			legs = 77;
			tops = 178;
			shoes = 55;
		}
		else
		{
			legs = 79;
			tops = 180;
			shoes = 58;
		}
		return true;
	}

	public static void ChangeAdminNick(ExtPlayer actor, ExtPlayer target, string newNick)
	{
		try
		{
			CharacterData characterData = actor.GetCharacterData();
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData == null || characterData2 == null)
			{
				return;
			}
			if (characterData2.AdminLVLStored <= 0)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AloginNotAdmin), 3000);
				return;
			}
			if (target != actor && characterData2.AdminLVLStored > characterData.AdminLVL)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя изменить ник администратора, который выше уровнем!", 3000);
				return;
			}
			if (!TryValidateAdminNick(newNick, characterData2.UUID, out string nick, out string errorMessage) || nick == null)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, errorMessage ?? string.Empty, 3000);
				return;
			}
			string text = characterData2.AdminNick ?? string.Empty;
			if (string.Equals(text, nick, StringComparison.OrdinalIgnoreCase))
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Новый админ-ник совпадает с текущим", 3000);
				return;
			}
			characterData2.AdminNick = nick;
			NeptuneEvo.Character.Save.Repository.SaveAdminNick(characterData2.UUID, nick);
			if (IsOnDuty(target) && !string.IsNullOrEmpty(text))
			{
				SwapDisplayName(target, text, nick);
			}
			Admin.AdminsLog(characterData.AdminLVL, $"{actor.Name} ({actor.Value}) изменил админ-ник {text} -> {nick}", 2, "#FFB833", highRankActionHide: true, 8);
			NeptuneEvo.Core.GameLog.Admin(characterData.UUID, "setaname(" + text + "," + nick + ")", characterData2.UUID);
			Notify.Send(actor, NotifyType.Success, NotifyPosition.BottomCenter, "Админ-ник изменен!", 3000);
			if (target != actor)
			{
				Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Ваш админ-ник изменен на " + nick, 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ChangeAdminNick Exception: {arg}");
		}
	}

	public static void ChangeAdminNickOffline(ExtPlayer actor, string currentAdminNick, string newNick)
	{
		try
		{
			CharacterData characterData = actor.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(currentAdminNick))
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Администратор с таким ником не найден!", 3000);
				return;
			}
			string text = currentAdminNick.Trim();
			ExtPlayer extPlayer = null;
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				CharacterData characterData2 = player.GetCharacterData();
				if (characterData2 != null && !string.IsNullOrEmpty(characterData2.AdminNick) && string.Equals(characterData2.AdminNick, text, StringComparison.OrdinalIgnoreCase))
				{
					extPlayer = player;
					break;
				}
			}
			if (extPlayer != null)
			{
				ChangeAdminNick(actor, extPlayer, newNick);
				return;
			}
			int uuid;
			int valueOrDefault;
			string adminNick;
			try
			{
				using ServerBD serverBD = ServerDb.OpenMain();
				string nickLower = text.ToLower();
				var anon = (from c in serverBD.Characters
					where c.AdminNick != null && c.AdminNick.ToLower() == nickLower && (c.Adminlvl ?? 0) > 0
					select new { c.Uuid, c.Adminlvl, c.AdminNick }).FirstOrDefault();
				if (anon == null)
				{
					Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Администратор с таким ником не найден!", 3000);
					return;
				}
				uuid = anon.Uuid;
				valueOrDefault = anon.Adminlvl.GetValueOrDefault();
				adminNick = anon.AdminNick;
			}
			catch (Exception arg)
			{
				Log.Write($"ChangeAdminNickOffline DB Exception: {arg}");
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Администратор с таким ником не найден!", 3000);
				return;
			}
			if (uuid != characterData.UUID && valueOrDefault > characterData.AdminLVL)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя изменить ник администратора, который выше уровнем!", 3000);
				return;
			}
			if (!TryValidateAdminNick(newNick, uuid, out string nick, out string errorMessage) || nick == null)
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, errorMessage ?? string.Empty, 3000);
				return;
			}
			if (string.Equals(adminNick, nick, StringComparison.OrdinalIgnoreCase))
			{
				Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Новый админ-ник совпадает с текущим", 3000);
				return;
			}
			NeptuneEvo.Character.Save.Repository.SaveAdminNick(uuid, nick);
			Admin.AdminsLog(characterData.AdminLVL, $"{actor.Name} ({actor.Value}) изменил админ-ник {adminNick} -> {nick} в оффлайне", 2, "#FFB833", highRankActionHide: true, 8);
			NeptuneEvo.Core.GameLog.Admin(characterData.UUID, "setaname(" + adminNick + "," + nick + ")", uuid);
			Notify.Send(actor, NotifyType.Success, NotifyPosition.BottomCenter, "Админ-ник изменен!", 3000);
		}
		catch (Exception arg2)
		{
			Log.Write($"ChangeAdminNickOffline Exception: {arg2}");
		}
	}

	private static void SwapDisplayName(ExtPlayer player, string fromName, string toName)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uUID = characterData.UUID;
			if (!string.IsNullOrEmpty(fromName) && !string.IsNullOrEmpty(toName) && !(fromName == toName))
			{
				Main.PlayerNames[uUID] = toName;
				Main.PlayerUUIDs.TryRemove(fromName, out var _);
				Main.PlayerUUIDs.TryAdd(toName, uUID);
				player.Name = toName;
				player.SetName(toName);
				NeptuneEvo.Core.GameLog.UpdateName(toName, uUID, player.Value);
			}
		}
	}

	private static void ClearAdminSession(ExtPlayer player, bool restoreClothes)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		player.ResetSharedData("ALVL");
		player.ResetSharedData("REDNAME");
		player.ResetSharedData("HideNick");
		ClientEvents.setEspState(player, 0);
		player.ResetSharedData("INVISIBLE");
		player.Transparency = 255;
		player.ResetSharedData("AGM");
		EventPrivilegedAccess.SyncClient(player);
		lock (Main.AllAdminsOnlineLock)
		{
			if (Main.AllAdminsOnline.Contains(player))
			{
				Main.AllAdminsOnline.Remove(player);
			}
		}
		ReportSys.ClearAdminReportPanel(player);
		if (restoreClothes)
		{
			player.ClearAccessories();
			Customization.ApplyCharacter(player);
		}
	}
}
