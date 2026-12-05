using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts.AuthChallenge;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.Repository");

	public static async Task<AutorizationEnum> AutorizationAccount(ExtPlayer player, string loginOrEmail, string? passwordPlain = null, bool fromSession = false)
	{
		DateTime testSpeedLoad = DateTime.Now;
		AutorizationEnum result = await InitAccount(player, loginOrEmail, passwordPlain, fromSession, testSpeedLoad);
		switch (result)
		{
		case AutorizationEnum.Authorized:
		{
			bool flag = player.GetAccountData() != null;
			if (flag)
			{
				flag = await Ban.TryFinalizePendingIpBanAsync(player);
			}
			if (flag)
			{
				return result;
			}
			NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, testSpeedLoad);
			break;
		}
		case AutorizationEnum.NeedsTotp:
			Trigger.SetMainTask(() =>
			{
				if (fromSession)
				{
					OpenLoginUi(player);
				}
				ClientEvents.client_auth_totpRequired(player);
			}, "AutorizationAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 43);
			break;
		case AutorizationEnum.NeedsGate:
		{
			PostAuthGate gate = (player.GetSessionData()?.AuntificationData?.PendingPostAuthGate).GetValueOrDefault();
			Trigger.SetMainTask(() =>
			{
				if (fromSession)
				{
					OpenLoginUi(player);
				}
				PostAuthGateRunner.OpenGateUi(player, gate);
			}, "AutorizationAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 53);
			break;
		}
		default:
		{
			string text = GetErrorMessage(player, result);
			if (string.IsNullOrEmpty(text) && result == AutorizationEnum.MaxSlots)
			{
				text = DescribeMaxSlots(player);
			}
			if (!string.IsNullOrEmpty(text))
			{
				string msg = text;
				Trigger.SetMainTask(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
				}, "AutorizationAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 68);
			}
			break;
		}
		}
		return result;
	}

	public static async Task<AutorizationEnum> AutorizationTotpComplete(ExtPlayer player, string code)
	{
		DateTime now = DateTime.Now;
		var (result, loadMark) = await CompleteTotpSignIn(player, code, now);
		switch (result)
		{
		case AutorizationEnum.Authorized:
		{
			bool flag = player.GetAccountData() != null;
			if (flag)
			{
				flag = await Ban.TryFinalizePendingIpBanAsync(player);
			}
			if (flag)
			{
				return result;
			}
			NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, loadMark);
			break;
		}
		case AutorizationEnum.NeedsGate:
		{
			PostAuthGate gate = (player.GetSessionData()?.AuntificationData?.PendingPostAuthGate).GetValueOrDefault();
			Trigger.SetMainTask(() =>
			{
				PostAuthGateRunner.OpenGateUi(player, gate);
			}, "AutorizationTotpComplete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 89);
			break;
		}
		default:
		{
			string text = GetErrorMessage(player, result);
			if (string.IsNullOrEmpty(text) && result == AutorizationEnum.Refused)
			{
				text = LangFunc.GetText(LangType.Ru, DataName.TotpSignInFailed);
			}
			if (string.IsNullOrEmpty(text) && result == AutorizationEnum.MaxSlots)
			{
				text = DescribeMaxSlots(player);
			}
			if (!string.IsNullOrEmpty(text))
			{
				string msg = text;
				Trigger.SetMainTask(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
				}, "AutorizationTotpComplete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 101);
			}
			break;
		}
		}
		return result;
	}

	public static void ClearTotpPending(AuntificationData ad)
	{
		if (ad != null)
		{
			ad.PendingTotpLogin = string.Empty;
			ad.PendingTotpChallengeId = string.Empty;
			ad.PendingIdentityAccountId = 0L;
			ad.PendingTotpUntilUtc = DateTime.MinValue;
			ad.PendingTotpSpeedLoad = DateTime.MinValue;
		}
	}

	public static void ClearTotpRecover(SessionData? sessionData)
	{
		if (sessionData != null)
		{
			sessionData.TotpRecoverChallengeId = null;
			sessionData.TotpRecoverUntil = default;
			NeptuneEvo.Accounts.AuthChallenge.Repository.ClearChallenge(sessionData);
		}
	}

	public static bool IsPreSpawnAccount(ExtPlayer player)
	{
		if (player != null && player.IsAccountData())
		{
			return player.GetCharacterData() == null;
		}
		return false;
	}

	public static void OpenLoginUi(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			AuntificationData auntificationData = sessionData?.AuntificationData;
			string a = JsonConvert.SerializeObject(new
			{
				login = ((!string.IsNullOrEmpty(auntificationData?.Login)) ? auntificationData.Login : "")
			});
			if ((sessionData == null || sessionData.ConnectFlow?.Failed != true) && (sessionData == null || !sessionData.LifecycleToken.IsCancellationRequested))
			{
				ClientEvents.client_auth(player, a);
				if (sessionData != null)
				{
					sessionData.ConnectLoginUiReady = true;
					sessionData.ConnectFlow?.Handoff("login_ui_sent");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenLoginUi Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть вход. Перезайдите.", 5000);
		}
	}

	public static async Task<bool> TryAbandonPreSpawnAuthAsync(ExtPlayer player, bool openLogin)
	{
		if (!IsPreSpawnAccount(player))
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		AccountData accountData = player.GetAccountData();
		if (sessionData == null || accountData == null)
		{
			return false;
		}
		int generation = sessionData.SessionGeneration;
		if (!(await Trigger.RunOnMainThreadAsync(() =>
		{
			if (player.SessionData != sessionData || sessionData.SessionGeneration != generation || player.AccountData != accountData || !IsPreSpawnAccount(player) || !player.ClearAccountData(accountData, sessionData))
			{
				return false;
			}
			sessionData.IsSession = false;
			sessionData.IsLoadCharacterInProgress = false;
			sessionData.ArmorSkinSelectPreview = null;
			sessionData.SelectUUID = 0;
			ClearTotpPending(sessionData.AuntificationData);
			PostAuthGateRunner.ClearPendingPostAuth(sessionData.AuntificationData, sessionData);
			return true;
		}, sessionData.LifecycleToken, "TryAbandonPreSpawnAuthAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 167).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		if (openLogin)
		{
			Trigger.SetMainTask(() =>
			{
				OpenLoginUi(player);
			}, "TryAbandonPreSpawnAuthAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 184);
		}
		NeptuneEvo.Players.Connect.Repository.ArmAuthorizationTimeout(player);
		return true;
	}

	public static async Task<(AutorizationEnum result, DateTime loadMark)> CompleteTotpSignIn(ExtPlayer player, string code, DateTime testSpeedLoad)
	{
		_ = 5;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return (result: Fail(player, AutorizationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер."), loadMark: testSpeedLoad);
			}
			if (player.IsAccountData())
			{
				return (result: Fail(player, AutorizationEnum.Already, LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized)), loadMark: testSpeedLoad);
			}
			AuntificationData ad = sessionData.AuntificationData;
			if (string.IsNullOrEmpty(ad.PendingTotpLogin) || ad.PendingTotpUntilUtc < ServerTime.NowMsk)
			{
				ClearTotpPending(ad);
				return (result: Fail(player, AutorizationEnum.Refused, "Сессия 2FA истекла. Войдите заново."), loadMark: testSpeedLoad);
			}
			DateTime loadMark = ((ad.PendingTotpSpeedLoad != DateTime.MinValue) ? ad.PendingTotpSpeedLoad : testSpeedLoad);
			if (string.IsNullOrEmpty(ad.PendingTotpChallengeId))
			{
				ClearTotpPending(ad);
				return (result: Fail(player, AutorizationEnum.Refused, "Сессия 2FA не найдена. Войдите заново."), loadMark: loadMark);
			}
			await IdentityClient.EnsureHealthyCachedAsync();
			ConnectFlow.EnsureCurrentActive();
			if (!IdentityClient.IsAvailable)
			{
				ClearTotpPending(ad);
				return (result: Fail(player, AutorizationEnum.IdentityUnavailable, "Сервис идентификации недоступен. Попробуйте позже."), loadMark: loadMark);
			}
			IdentityAuthResult identityAuthResult = await IdentityClient.AuthenticateTotpAsync(ad.PendingTotpChallengeId, code);
			if (!identityAuthResult.Ok || identityAuthResult.Account == null)
			{
				return (result: Fail(player, AutorizationEnum.Refused, DescribeIdentityAuthFail(identityAuthResult)), loadMark: loadMark);
			}
			IdentityAccountSnapshot identitySnapshot = identityAuthResult.Account;
			sessionData.TotpVerifiedThisLogin = true;
			ConnectFlow.EnsureCurrentActive();
			(AutorizationEnum result, DateTime loadMark) result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				global::Database.Accounts account = await LocalAccountLink.EnsureAsync(db, identitySnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
				if (account == null)
				{
					ClearTotpPending(ad);
					result = (result: Fail(player, AutorizationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова."), loadMark: loadMark);
				}
				else
				{
					if (!Main.ServerSettings.IsCheckOnlineLogin || Main.ServerNumber == 0)
					{
						goto IL_04f6;
					}
					ExtPlayer extPlayer = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(account.Id), "CompleteTotpSignIn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 249);
					if (!(extPlayer != null) || !(extPlayer != player))
					{
						goto IL_04f6;
					}
					ClearTotpPending(ad);
					result = (result: Fail(player, AutorizationEnum.Already, "Этот аккаунт уже в игре."), loadMark: loadMark);
				}
				goto end_IL_030b;
				IL_04f6:
				if (NeptuneEvo.Players.Queue.Repository.AddQueue(player))
				{
					ClearTotpPending(ad);
					result = (result: AutorizationEnum.MaxSlots, loadMark: loadMark);
				}
				else
				{
					if (sessionData.TimersData.AutoDCTimer != null)
					{
						Timers.Stop(sessionData.TimersData.AutoDCTimer);
						sessionData.TimersData.AutoDCTimer = null;
					}
					ClearTotpPending(ad);
					ClearTotpRecover(sessionData);
					result = (result: await PostAuthGateRunner.RunPostAuthGatesAsync(player, sessionData, account, identitySnapshot, loadMark, fromSession: false), loadMark: loadMark);
				}
				end_IL_030b:;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"CompleteTotpSignIn Exception: {arg}");
			return (result: Fail(player, AutorizationEnum.Error, "Внутренняя ошибка входа. Повторите попытку."), loadMark: testSpeedLoad);
		}
	}

	public static async Task<AutorizationEnum> ResumeLoginAfterTotpRecover(ExtPlayer player, IdentityAccountSnapshot identitySnapshot)
	{
		_ = 5;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return Fail(player, AutorizationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
			}
			if (player.IsAccountData())
			{
				return Fail(player, AutorizationEnum.Already, LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized));
			}
			AuntificationData ad = sessionData.AuntificationData;
			DateTime loadMark = ((ad.PendingTotpSpeedLoad != DateTime.MinValue) ? ad.PendingTotpSpeedLoad : DateTime.Now);
			ConnectFlow.EnsureCurrentActive();
			AutorizationEnum result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				global::Database.Accounts account = await LocalAccountLink.EnsureAsync(db, identitySnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
				if (account == null)
				{
					ClearTotpPending(ad);
					ClearTotpRecover(sessionData);
					result = Fail(player, AutorizationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова.");
				}
				else
				{
					var (flag, socialClubGateKind) = await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName);
					if (!flag && socialClubGateKind != SocialClubGateKind.Unbound && socialClubGateKind != SocialClubGateKind.Mismatch)
					{
						ClearTotpPending(ad);
						ClearTotpRecover(sessionData);
						AutorizationEnum code = SocialClubGate.ToAutorizationEnum(socialClubGateKind);
						result = Fail(player, code, await SocialClubGate.FailMessageAsync(db, socialClubGateKind, sessionData.RealSocialClub, account.Id));
					}
					else
					{
						if (!Main.ServerSettings.IsCheckOnlineLogin || Main.ServerNumber == 0)
						{
							goto IL_047f;
						}
						ExtPlayer extPlayer = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(account.Id), "ResumeLoginAfterTotpRecover", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 333);
						if (!(extPlayer != null) || !(extPlayer != player))
						{
							goto IL_047f;
						}
						ClearTotpPending(ad);
						ClearTotpRecover(sessionData);
						result = Fail(player, AutorizationEnum.Already, "Этот аккаунт уже в игре.");
					}
				}
				goto end_IL_00fd;
				IL_047f:
				if (NeptuneEvo.Players.Queue.Repository.AddQueue(player))
				{
					ClearTotpPending(ad);
					ClearTotpRecover(sessionData);
					result = AutorizationEnum.MaxSlots;
				}
				else
				{
					if (sessionData.TimersData.AutoDCTimer != null)
					{
						Timers.Stop(sessionData.TimersData.AutoDCTimer);
						sessionData.TimersData.AutoDCTimer = null;
					}
					ClearTotpPending(ad);
					ClearTotpRecover(sessionData);
					result = await PostAuthGateRunner.RunPostAuthGatesAsync(player, sessionData, account, identitySnapshot, loadMark, fromSession: false);
				}
				end_IL_00fd:;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"ResumeLoginAfterTotpRecover Exception: {arg}");
			return Fail(player, AutorizationEnum.Error, "Внутренняя ошибка входа. Повторите попытку.");
		}
	}

	public static AutorizationEnum FailPublic(ExtPlayer? player, AutorizationEnum code, string message)
	{
		return Fail(player, code, message);
	}

	public static string DescribeDeviceGateFailPublic(string? reason)
	{
		return DescribeDeviceGateFail(reason);
	}

	public static async Task<AutorizationEnum> FinalizeAuthorizedLoginPublic(ExtPlayer player, SessionData sessionData, global::Database.Accounts account, bool fromSession, DateTime testSpeedLoad, IdentityAccountSnapshot? identitySnapshot = null, bool skipDeviceGate = false)
	{
		return await FinalizeAuthorizedLogin(player, sessionData, account, fromSession, testSpeedLoad, identitySnapshot, skipDeviceGate);
	}

	private static AutorizationEnum Fail(ExtPlayer? player, AutorizationEnum code, string message)
	{
		AuntificationData auntificationData = player?.GetSessionData()?.AuntificationData;
		string text = auntificationData?.AuthTraceId;
		Log.Write(string.IsNullOrEmpty(text) ? $"Auth {code}: {message}" : $"Auth[{text}] {code}: {message}");
		if (auntificationData != null)
		{
			auntificationData.LastAuthError = message;
		}
		return code;
	}

	public static string DescribeIdentityAuthFail(IdentityAuthResult auth)
	{
		string text = (auth?.Error ?? "invalid").Trim();
		Log.Write("Identity auth fail: " + text.ToLowerInvariant());
		switch (text.ToLowerInvariant())
		{
		case "account_not_found":
			return "Аккаунт с таким логином или email не найден.";
		case "bad_password":
			return "Неверный пароль.";
		case "auth_failed":
			return "Сервис идентификации отклонил вход: неверный логин или пароль.";
		case "not_found":
			return "Аккаунт не найден в сервисе идентификации.";
		case "login_required":
			return "Введите логин или email.";
		case "totp_recover_failed":
			return "Неверный код или пароль.";
		case "totp_recover_expired":
			return "Код сброса 2FA истёк. Запросите новый.";
		case "totp_not_enabled":
			return "2FA уже отключена. Войдите заново.";
		case "email_required":
			return "2FA нельзя сбросить без привязанной почты. Обратитесь в поддержку.";
		case "unavailable":
		case "internalservererror":
		case "serviceunavailable":
			return "Сервис идентификации недоступен. Попробуйте позже.";
		case "unauthorized":
			return "Сервер не смог авторизоваться в сервисе идентификации. Обратитесь к администрации.";
		case "totp_challenge_required":
			return "Сессия 2FA не найдена. Войдите заново.";
		case "totp_challenge_not_found":
			return "Сессия 2FA недействительна. Войдите заново.";
		case "totp_expired":
			return "Сессия 2FA истекла. Войдите заново.";
		case "totp_not_configured":
			return "На аккаунте не настроена 2FA. Войдите заново.";
		case "totp_code_required":
			return "Введите код 2FA.";
		case "totp_failed":
			return "Неверный код 2FA.";
		case "invalid":
			return "Некорректный запрос авторизации.";
		default:
			return "Вход отклонён сервисом идентификации.";
		}
	}

	private static string DescribeAuthResult(AutorizationEnum result)
	{
		return result switch
		{
			AutorizationEnum.Refused => "Вход отклонён (Refused).", 
			AutorizationEnum.SclubError => SocialClubGate.FailMessage(SocialClubGateKind.Mismatch, null, 0L), 
			AutorizationEnum.SclubTaken => SocialClubGate.FailMessage(SocialClubGateKind.Taken, null, 0L), 
			AutorizationEnum.SclubInvalid => SocialClubGate.FailMessage(SocialClubGateKind.InvalidLive, null, 0L), 
			AutorizationEnum.DeviceLocked => LangFunc.GetText(LangType.Ru, DataName.DeviceLocked), 
			AutorizationEnum.IdentityUnavailable => "Сервис идентификации недоступен. Попробуйте позже.", 
			AutorizationEnum.Error => "Внутренняя ошибка входа (Error). Повторите попытку.", 
			AutorizationEnum.Banned => "Вход запрещён: аккаунт заблокирован (Banned).", 
			AutorizationEnum.NeedRegister => LangFunc.GetText(LangType.Ru, DataName.SocialClubNeedRegister), 
			AutorizationEnum.Already => LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized), 
			AutorizationEnum.DeviceSerialInvalid => "Не удалось получить данные устройства (DeviceSerialInvalid). Перезапустите лаунчер.", 
			AutorizationEnum.LoadingError => "Сессия не найдена (LoadingError). Перезайдите на сервер.", 
			_ => $"Вход отклонён ({result}).", 
		};
	}

	private static string DescribeDeviceGateFail(string? reason)
	{
		switch (reason)
		{
		case "missing":
			return "Не удалось получить данные устройства. Перезапустите лаунчер.";
		case "banned_device":
			return "Вход запрещён: с этого клиента уже висит hardban (HWID или Social Club). Это не вторая GTA — снимите ту блокировку.";
		case "unknown":
			return "Вход с нового устройства заблокирован. Подтвердите устройство по письму на email.";
		case "pending":
			return "Это устройство ещё не подтверждено. Проверьте почту.";
		case "hwid_changed":
			return "На этом устройстве изменилось железо. Подтвердите вход по письму на email.";
		case "locked":
			return LangFunc.GetText(LangType.Ru, DataName.DeviceLocked) + " (device: locked)";
		default:
			if (!string.IsNullOrEmpty(reason))
			{
				return "Вход с устройства отклонён (" + reason + ").";
			}
			return LangFunc.GetText(LangType.Ru, DataName.DeviceLocked);
		}
	}

	private static string? GetErrorMessage(ExtPlayer player, AutorizationEnum result)
	{
		if (result == AutorizationEnum.Authorized || result == AutorizationEnum.NeedsTotp || result == AutorizationEnum.NeedsGate)
		{
			return null;
		}
		AuntificationData auntificationData = player?.GetSessionData()?.AuntificationData;
		string text = auntificationData?.LastAuthError;
		if (auntificationData != null)
		{
			auntificationData.LastAuthError = null;
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (result == AutorizationEnum.MaxSlots)
		{
			return "";
		}
		return DescribeAuthResult(result);
	}

	public static string DescribeMaxSlots(ExtPlayer player)
	{
		List<ExtPlayer> list = NeptuneEvo.Players.Queue.Repository.List;
		int num = list.IndexOf(player);
		if (num >= 0)
		{
			return LangFunc.GetText(LangType.Ru, DataName.YouQueued, num + 1, list.Count);
		}
		return "Сервер заполнен. Подождите свободный слот или зайдите позже.";
	}

	public static Task<AutorizationEnum> ContinueAuthAfterScBind(ExtPlayer player, DateTime loadMark, bool totpEnabled)
	{
		return PostAuthGateRunner.ContinueAfterGateAsync(player, PostAuthGate.EmailCode);
	}

	private static AutorizationEnum ParkTotpChallenge(AuntificationData auntificationData, string login, string challengeId, long accountId, DateTime? speedLoadMark)
	{
		DateTime pendingTotpSpeedLoad = speedLoadMark ?? DateTime.Now;
		auntificationData.PendingTotpLogin = login;
		auntificationData.PendingTotpChallengeId = challengeId ?? "";
		auntificationData.PendingIdentityAccountId = accountId;
		auntificationData.PendingTotpUntilUtc = ServerTime.NowMsk.AddMinutes(3.0);
		auntificationData.PendingTotpSpeedLoad = pendingTotpSpeedLoad;
		auntificationData.Login = login;
		return AutorizationEnum.NeedsTotp;
	}

	public static async Task<AutorizationEnum> InitAccount(ExtPlayer player, string loginOrEmail, string? passwordPlain = null, bool fromSession = false, DateTime? speedLoadMark = null)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return Fail(player, AutorizationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
			}
			if (sessionData.RealHWID == "NONE")
			{
				DeviceTrigger.Report(player, "DEVICE_SERIAL_NONE(auth)");
				return Fail(player, AutorizationEnum.DeviceSerialInvalid, "Не удалось получить данные устройства. Перезапустите лаунчер.");
			}
			if (!SocialClubBind.IsLiveIdValid(sessionData.RealSocialClub))
			{
				return Fail(player, AutorizationEnum.SclubInvalid, SocialClubGate.FailMessage(SocialClubGateKind.InvalidLive, null, 0L));
			}
			if (player.IsAccountData())
			{
				await TryAbandonPreSpawnAuthAsync(player, openLogin: false);
				if (player.IsAccountData())
				{
					return Fail(player, AutorizationEnum.Already, LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized));
				}
			}
			AuntificationData auntificationData = sessionData.AuntificationData;
			if (fromSession && !auntificationData.IsCreateAccount)
			{
				return Fail(player, AutorizationEnum.NeedRegister, LangFunc.GetText(LangType.Ru, DataName.SocialClubNeedRegister));
			}
			loginOrEmail = loginOrEmail.ToLower();
			await IdentityClient.EnsureHealthyCachedAsync();
			ConnectFlow.EnsureCurrentActive();
			IdentityAccountSnapshot identitySnapshot;
			if (!fromSession)
			{
				if (!IdentityClient.IsAvailable)
				{
					return Fail(player, AutorizationEnum.IdentityUnavailable, "Сервис идентификации недоступен. Попробуйте позже.");
				}
				IdentityAuthResult identityAuthResult = await IdentityClient.AuthenticateAsync(loginOrEmail, passwordPlain ?? "");
				if (!identityAuthResult.Ok)
				{
					return Fail(player, AutorizationEnum.Refused, DescribeIdentityAuthFail(identityAuthResult));
				}
				if (identityAuthResult.NeedsTotp)
				{
					return Fail(player, AutorizationEnum.Refused, "Сервис авторизации вернул неожиданный запрос 2FA. Обновите сервис идентификации.");
				}
				identitySnapshot = identityAuthResult.Account;
				if (identitySnapshot == null)
				{
					return Fail(player, AutorizationEnum.Refused, "Сервис авторизации вернул пустой ответ. Повторите вход.");
				}
				if (identitySnapshot.Draft)
				{
					return Fail(player, AutorizationEnum.Refused, "Регистрация не завершена. Подтвердите почту или зарегистрируйтесь заново.");
				}
			}
			else
			{
				long num = sessionData.AuntificationData?.IdentityId ?? 0;
				if (num <= 0)
				{
					return Fail(player, AutorizationEnum.IdentityUnavailable, "Сессия входа недействительна. Войдите заново.");
				}
				identitySnapshot = await IdentityClient.GetAccountAsync(num, forceFresh: true);
				if (identitySnapshot == null)
				{
					return Fail(player, AutorizationEnum.IdentityUnavailable, "Не удалось загрузить аккаунт из сервиса идентификации.");
				}
				if (identitySnapshot.Draft)
				{
					Trigger.SetMainTask(() =>
					{
						OpenLoginUi(player);
					}, "InitAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 616);
					return Fail(player, AutorizationEnum.Refused, "Регистрация не завершена. Войдите через логин и пароль после подтверждения почты.");
				}
			}
			ConnectFlow.EnsureCurrentActive();
			AutorizationEnum result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				global::Database.Accounts account;
				if (fromSession)
				{
					account = await LocalAccountLink.FindByTraceIdAsync(db, identitySnapshot.AccountId);
					if (account != null)
					{
						goto IL_0725;
					}
					Trigger.SetMainTask(() =>
					{
						OpenLoginUi(player);
					}, "InitAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 631);
					result = Fail(player, AutorizationEnum.Refused, "Сессия входа устарела. Войдите через логин и пароль.");
				}
				else
				{
					account = await LocalAccountLink.EnsureAsync(db, identitySnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
					if (account != null)
					{
						goto IL_0725;
					}
					result = Fail(player, AutorizationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова.");
				}
				goto end_IL_0550;
				IL_0725:
				if (!fromSession && !string.IsNullOrEmpty(auntificationData.PendingTotpLogin) && !string.Equals(auntificationData.PendingTotpLogin, identitySnapshot.Login, StringComparison.OrdinalIgnoreCase))
				{
					ClearTotpPending(auntificationData);
				}
				auntificationData.Login = identitySnapshot.Login;
				auntificationData.Email = identitySnapshot.Email ?? string.Empty;
				auntificationData.IdentityId = identitySnapshot.AccountId;
				if (string.IsNullOrEmpty(auntificationData.AuthTraceId))
				{
					auntificationData.AuthTraceId = Guid.NewGuid().ToString("N").Substring(0, 8);
				}
				if (fromSession && !EmailHealth.IsDeliverable(identitySnapshot.Email))
				{
					Trigger.SetMainTask(() =>
					{
						OpenLoginUi(player);
					}, "InitAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 664);
					result = Fail(player, AutorizationEnum.Refused, "У аккаунта указан нерабочий email. Войдите через логин и пароль, чтобы обновить почту.");
				}
				else
				{
					var (flag, socialClubGateKind) = await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName);
					if (flag)
					{
						goto IL_0a44;
					}
					if (fromSession && (socialClubGateKind == SocialClubGateKind.Unbound || socialClubGateKind == SocialClubGateKind.Mismatch))
					{
						Trigger.SetMainTask(() =>
						{
							OpenLoginUi(player);
						}, "InitAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 682);
						result = Fail(player, AutorizationEnum.Refused, (socialClubGateKind == SocialClubGateKind.Mismatch) ? "Social Club не совпадает с привязанным. Войдите логином и паролем, чтобы подтвердить смену по почте." : "К аккаунту не привязан Social Club. Войдите логином и паролем для привязки по почте.");
					}
					else
					{
						if (socialClubGateKind == SocialClubGateKind.Unbound || socialClubGateKind == SocialClubGateKind.Mismatch)
						{
							goto IL_0a44;
						}
						if (!fromSession)
						{
							ClearTotpPending(auntificationData);
						}
						ExtPlayer player2 = player;
						AutorizationEnum code = SocialClubGate.ToAutorizationEnum(socialClubGateKind);
						result = Fail(player2, code, await SocialClubGate.FailMessageAsync(db, socialClubGateKind, sessionData.RealSocialClub, account.Id));
					}
				}
				goto end_IL_0550;
				IL_0a44:
				bool flag2 = !fromSession && identitySnapshot.TotpEnabled;
				if (flag2)
				{
					flag2 = !(await DeviceGate.IsTrustedForTotpSkipAsync(sessionData, account).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag2)
				{
					IdentityAuthResult identityAuthResult2 = await IdentityClient.StartSessionTotpAsync(identitySnapshot.AccountId);
					if (identityAuthResult2.Ok)
					{
						result = ((identityAuthResult2.NeedsTotp && !string.IsNullOrEmpty(identityAuthResult2.ChallengeId)) ? ParkTotpChallenge(auntificationData, identityAuthResult2.Login ?? identitySnapshot.Login, identityAuthResult2.ChallengeId, (identityAuthResult2.AccountId > 0) ? identityAuthResult2.AccountId : identitySnapshot.AccountId, speedLoadMark) : Fail(player, AutorizationEnum.Refused, "Не удалось начать проверку 2FA. Повторите вход."));
					}
					else
					{
						result = Fail(player, AutorizationEnum.Refused, DescribeIdentityAuthFail(identityAuthResult2));
					}
				}
				else
				{
					if (!Main.ServerSettings.IsCheckOnlineLogin || Main.ServerNumber == 0)
					{
						goto IL_0cf6;
					}
					ExtPlayer extPlayer = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(account.Id), "InitAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 716);
					if (!(extPlayer != null) || !(extPlayer != player))
					{
						goto IL_0cf6;
					}
					if (!fromSession)
					{
						ClearTotpPending(auntificationData);
					}
					result = Fail(player, AutorizationEnum.Already, "Этот аккаунт уже в игре.");
				}
				goto end_IL_0550;
				IL_0cf6:
				if (NeptuneEvo.Players.Queue.Repository.AddQueue(player))
				{
					if (!fromSession)
					{
						ClearTotpPending(auntificationData);
					}
					result = AutorizationEnum.MaxSlots;
				}
				else
				{
					if (sessionData.TimersData.AutoDCTimer != null)
					{
						Timers.Stop(sessionData.TimersData.AutoDCTimer);
						sessionData.TimersData.AutoDCTimer = null;
					}
					result = await PostAuthGateRunner.RunPostAuthGatesAsync(player, sessionData, account, identitySnapshot, speedLoadMark ?? DateTime.Now, fromSession);
				}
				end_IL_0550:;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"AutorizationAccount Exception: {arg}");
			return Fail(player, AutorizationEnum.Error, "Внутренняя ошибка входа. Повторите попытку.");
		}
	}

	private static async Task<AutorizationEnum> FinalizeAuthorizedLogin(ExtPlayer player, SessionData sessionData, global::Database.Accounts account, bool fromSession, DateTime testSpeedLoad, IdentityAccountSnapshot? identitySnapshot = null, bool skipDeviceGate = false)
	{
		int sessionGeneration = sessionData.SessionGeneration;
		if (!fromSession)
		{
			ClearTotpPending(sessionData.AuntificationData);
		}
		ClearTotpRecover(sessionData);
		if (!skipDeviceGate)
		{
			var (flag, reason) = await DeviceGate.EvaluateAsync(player, sessionData, account);
			if (!flag)
			{
				return Fail(player, AutorizationEnum.DeviceLocked, DescribeDeviceGateFail(reason));
			}
		}
		await CheckScPairMismatchAsync(player, sessionData);
		string liveScName = sessionData.SocialClubName ?? "";
		IdentityAccountSnapshot identityAccountSnapshot = identitySnapshot;
		if (identityAccountSnapshot == null)
		{
			long num = LocalAccountLink.TraceIdOrZero(account);
			if (num <= 0)
			{
				return Fail(player, AutorizationEnum.IdentityUnavailable, "Не удалось загрузить аккаунт из сервиса идентификации.");
			}
			identityAccountSnapshot = await IdentityClient.GetAccountAsync(num);
		}
		if (identityAccountSnapshot == null)
		{
			return Fail(player, AutorizationEnum.IdentityUnavailable, "Не удалось загрузить аккаунт из сервиса идентификации.");
		}
		string text = SocialClubField.ForAccounts(sessionData.RealSocialClub ?? "");
		AccountData accountData = new AccountData
		{
			Login = identityAccountSnapshot.Login,
			IdentityId = identityAccountSnapshot.AccountId,
			AccountId = account.Id,
			Email = (identityAccountSnapshot.Email ?? ""),
			EmailHealthOk = EmailHealth.IsPolicyCompliant(identityAccountSnapshot.Email),
			HWID = sessionData.RealHWID,
			IP = sessionData.Address,
			SocialClub = ((!string.IsNullOrEmpty(account.Socialclub)) ? account.Socialclub : (SocialClubBind.IsLiveIdValid(text) ? text : "")),
			SocialClubName = ((!string.IsNullOrEmpty(account.SocialclubName)) ? account.SocialclubName : (liveScName ?? "")),
			TraceCoins = account.TraceCoins,
			RubleCoins = account.RubleCoins,
			PresentGet = (account.Present != 0),
			RefPresentGet = (account.Refpresent != 0),
			RefferalId = account.RefferalId,
			LastSelectCharUUID = account.LastSelectCharUUID,
			Ga = AccountJsonCodec.CoalesceEmpty(account.Ga),
			TotpEnabled = identityAccountSnapshot.TotpEnabled,
			StarterTcClaimed = account.StarterTcClaimed,
			PromoCodes = AccountJsonCodec.DeserializeStringList(account.Promocodes),
			BonusCodes = AccountJsonCodec.DeserializeStringList(account.Bonuscodes),
			CollectionGifts = AccountJsonCodec.DeserializeIntList(account.CollectionGifts)
		};
		accountData.Chars = new List<int>
		{
			(account.Character1 == 0) ? (-1) : account.Character1,
			(account.Character2 == 0) ? (-1) : account.Character2,
			(account.Character3 == 0) ? (-1) : account.Character3
		};
		AutorizationEnum result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			if (!string.IsNullOrEmpty(liveScName) && SocialClubBind.IsLiveIdValid(account.Socialclub ?? ""))
			{
				await SocialClubBind.SyncNameAsync(db, account.Id, liveScName);
			}
			string realHwid = sessionData.RealHWID ?? "";
			if (!string.IsNullOrEmpty(realHwid) && !string.Equals(realHwid, "NONE", StringComparison.OrdinalIgnoreCase) && !string.Equals(account.Hwid ?? "", realHwid, StringComparison.Ordinal))
			{
				await db.Accounts.Where((global::Database.Accounts a) => a.Id == account.Id).Set((global::Database.Accounts a) => a.Hwid, realHwid).UpdateAsync();
				account.Hwid = realHwid;
			}
			int hwidAccountCount = await LinqToDBAsyncCompatibility.CountAsync(db.Accounts.Where((global::Database.Accounts a) => a.Hwid == sessionData.RealHWID));
			bool multiHwid = hwidAccountCount > 1;
			long logAccountId = account.Id;
			string logIp = sessionData.Address ?? "";
			string logHw = sessionData.RealHWID ?? "";
			string logSc = accountData.SocialClub ?? "";
			string logDuid = sessionData.DeviceUid ?? "";
			string logFp = sessionData.FpHash ?? "";
			string logFpEnv = sessionData.FpEnvHash ?? "";
			string logScId = sessionData.RealSocialClub ?? "";
			string logScName = sessionData.SocialClubName ?? "";
			string logEmail = accountData.Email ?? "";
			DateTime exitDate = account.ExitDate;
			AutorizationEnum applyResult = await Trigger.RunOnMainThreadAsync(() => ApplyAuthorizedLogin(player, sessionData, sessionGeneration, accountData, multiHwid, hwidAccountCount, exitDate), "FinalizeAuthorizedLogin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 855);
			if (applyResult == AutorizationEnum.Authorized)
			{
				if (!fromSession)
				{
					await using ServerBD sessionDb = ServerDb.OpenMain();
					await NeptuneEvo.Players.Session.Repository.EnsurePersistentSessionAsync(sessionDb, player, account.Id);
				}
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						await AccountLoginHistory.AppendAsync(logAccountId, logIp, logHw, logSc, logDuid, logFp, logScId, logScName, logHw, logFpEnv);
						await HwidLoginLog.UpsertAsync(logHw, logIp, logScName, logScId, logEmail);
						await CheckBannedAccountLinksAsync(player, logAccountId);
					}
					catch
					{
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinalizeAuthorizedLogin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 866) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Repository admit rejected");
				}
			}
			result = applyResult;
		}
		return result;
	}

	private static AutorizationEnum ApplyAuthorizedLogin(ExtPlayer player, SessionData sourceSession, int sourceGeneration, AccountData accountData, bool multiHwid, int hwidAccountCount, DateTime exitDate)
	{
		if (player == null || !player.Exists)
		{
			return Fail(player, AutorizationEnum.Error, "Игрок отключился во время входа.");
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData != sourceSession || sessionData.SessionGeneration != sourceGeneration || sessionData.EventsRejected || !sessionData.IsConnect)
		{
			return Fail(player, AutorizationEnum.Error, "Сессия прервана. Подключитесь снова.");
		}
		ConnectFlow.EnsureCurrentActive();
		if (sessionData.LifecycleToken.IsCancellationRequested)
		{
			return AutorizationEnum.LoadingError;
		}
		if (player.CharacterData != null)
		{
			return Fail(player, AutorizationEnum.LoadingError, "Персонаж ещё загружается. Повторите вход позже.");
		}
		if (!player.SetAccountData(accountData, sourceSession))
		{
			return Fail(player, AutorizationEnum.LoadingError, "Сохранение данных временно перегружено. Повторите вход позже.");
		}
		if (!string.IsNullOrEmpty(accountData.Login) && !string.IsNullOrEmpty(accountData.Email))
		{
			Main.LoginToEmail[accountData.Login.ToLower()] = accountData.Email;
		}
		if (!string.IsNullOrEmpty(accountData.Login))
		{
			Main.Usernames[accountData.Login.ToLower()] = accountData.Chars;
		}
		if (multiHwid)
		{
			DeviceTrigger.Report(player, $"DEVICE_MULTI_HWID(count={hwidAccountCount})");
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Свяжитесь с администрацией: на вашем железе зарегистрировано больше одного аккаунта.", 8000);
		}
		Main.TryAddUniqueHwid(accountData.HWID ?? "");
		Main.SetUpEverything(player);
		long num = Convert.ToInt64(DateTime.Now.Ticks - exitDate.Ticks);
		if (num >= 1)
		{
			if (new DateTime(num).Day > 20)
			{
				Main.IncrementReturned();
			}
			else
			{
				Main.IncrementLoggedIn();
			}
		}
		return AutorizationEnum.Authorized;
	}

	private static async Task CheckBannedAccountLinksAsync(ExtPlayer player, long accountId)
	{
		try
		{
			if (accountId <= 0)
			{
				return;
			}
			int threshold = AccountLinks.Weights().banLinkThreshold;
			List<AccountLinkHit> list = (await AccountLinks.FindAsync(accountId, AccountLinks.Weights().maxResults)).Where((AccountLinkHit h) => h.HardBanned && h.Score >= threshold).ToList();
			if (list.Count != 0)
			{
				AccountLinkHit accountLinkHit = list.OrderByDescending((AccountLinkHit h) => h.Score).First();
				string msg = string.Format("DEVICE_LINK_BANNED({0}:{1}:{2})", accountLinkHit.Login, accountLinkHit.Score, string.Join("+", accountLinkHit.Reasons));
				await Trigger.RunOnMainThreadAsync(() =>
				{
					DeviceTrigger.Report(player, msg);
				}, "CheckBannedAccountLinksAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 949);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckBannedAccountLinksAsync Exception: {arg}");
		}
	}

	private static async Task CheckScPairMismatchAsync(ExtPlayer player, SessionData sessionData)
	{
		try
		{
			if (sessionData == null)
			{
				return;
			}
			string scId = sessionData.RealSocialClub;
			string scName = sessionData.SocialClubName;
			if (string.IsNullOrEmpty(scId) || scId == "NONE" || string.IsNullOrEmpty(scName))
			{
				return;
			}
			ConnectFlow.EnsureCurrentActive();
			await using ServerBD db = ServerDb.OpenMain();
			List<AccountLoginHistories> source = await LinqToDBAsyncCompatibility.ToListAsync((from h in db.AccountLoginHistory
				where h.ScIdLive == scId || h.ScNameLive == scName
				orderby h.Id descending
				select h).Take(20));
			bool flag = source.Any((AccountLoginHistories h) => !string.IsNullOrEmpty(h.ScIdLive) && h.ScIdLive == scId && !string.IsNullOrEmpty(h.ScNameLive) && !string.Equals(h.ScNameLive, scName, StringComparison.OrdinalIgnoreCase));
			bool flag2 = source.Any((AccountLoginHistories h) => !string.IsNullOrEmpty(h.ScNameLive) && string.Equals(h.ScNameLive, scName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(h.ScIdLive) && h.ScIdLive != scId);
			if (flag | flag2)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					DeviceTrigger.Report(player, "DEVICE_SC_MISMATCH");
				}, "CheckScPairMismatchAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Repository.cs", 988);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckScPairMismatchAsync Exception: {arg}");
		}
	}
}
