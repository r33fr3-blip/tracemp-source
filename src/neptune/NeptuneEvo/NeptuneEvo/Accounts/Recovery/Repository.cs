using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.EmailFix;
using NeptuneEvo.Accounts.Registration;
using NeptuneEvo.Chars;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Recovery;

internal class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Repository.Events");

	private const int SendCooldownSeconds = 30;

	private static readonly Dictionary<int, DateTime> _lastSetPasswordTime = new Dictionary<int, DateTime>();

	public static bool CanSetRecoveredPassword(bool recoveryAwaitingPassword)
	{
		return recoveryAwaitingPassword;
	}

	private static bool RecoverySocialClubMatches(string? storedSocialclub, string? storedName, SessionData sessionData)
	{
		string text = storedSocialclub ?? "";
		if (string.IsNullOrEmpty(text))
		{
			return true;
		}
		string text2 = sessionData.RealSocialClub ?? "";
		string text3 = sessionData.SocialClubName ?? "";
		if (SocialClubBind.IsNumericId(text))
		{
			return SocialClubBind.Matches(text, text2, text3, storedName).ok;
		}
		if (!string.Equals(text, text2, StringComparison.Ordinal))
		{
			return string.Equals(text, text3, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static int CooldownUiStep(SessionData? sessionData)
	{
		if (sessionData == null)
		{
			return 0;
		}
		if (sessionData.RecoveryAwaitingPassword)
		{
			return 3;
		}
		if (!string.IsNullOrEmpty(sessionData.RecoveryCode))
		{
			return 1;
		}
		return 0;
	}

	private static void NotifyRecoveryEmailQueued(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Если аккаунт с этим логином или email существует, код отправлен. Проверьте почту.", 5000);
		AuthEmailStep.Recovery(player, 1, "sent");
	}

	private static void NotifyRecoveryFailed(ExtPlayer player, string message, string reason = "mail_failed")
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 5000);
		AuthEmailStep.Recovery(player, 2, reason, 0, message);
	}

	private static bool MatchesDeviceBoundAccount(string? deviceBoundLogin, IdentityAccountSnapshot? identity, string loginInput)
	{
		if (string.IsNullOrEmpty(deviceBoundLogin))
		{
			return false;
		}
		if (string.Equals(deviceBoundLogin, loginInput, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (identity != null)
		{
			return string.Equals(identity.Login, deviceBoundLogin, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static async Task<string?> TryGetDeviceBoundLoginAsync(SessionData sessionData)
	{
		try
		{
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				return null;
			}
			string result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Hwid == sessionData.RealHWID));
				if (accounts == null)
				{
					goto IL_02e3;
				}
				long num = LocalAccountLink.TraceIdOrZero(accounts);
				if (num <= 0)
				{
					goto IL_02e3;
				}
				IdentityAccountSnapshot identityAccountSnapshot = await IdentityClient.GetAccountAsync(num);
				if (string.IsNullOrEmpty(identityAccountSnapshot?.Login))
				{
					goto IL_02e3;
				}
				result = identityAccountSnapshot.Login;
				goto end_IL_00eb;
				IL_02e3:
				AccountDevices item = (await RegistrationDeviceGate.FindBlockingDeviceAsync(db, sessionData)).Item1;
				if (item == null)
				{
					result = null;
				}
				else
				{
					long num2 = await AccountIds.ResolveIdentityByAccountAsync(item.AccountId);
					result = ((num2 > 0) ? (await IdentityClient.GetAccountAsync(num2))?.Login : null);
				}
				end_IL_00eb:;
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	public static void CancelRecovery(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.RecoveryCode = null;
			sessionData.RecoveryCodeUntil = default;
			sessionData.RecoveryAwaitingPassword = false;
			sessionData.RecoveryPendingScRebind = false;
			sessionData.RecoveryRebindAccountId = 0L;
			AuthEmailStep.Recovery(player, 0, "cancelled");
		}
	}

	public static async Task SendEmail(ExtPlayer player, string login)
	{
		_ = 6;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				NotifyRecoveryFailed(player, "Сессия не найдена. Перезайдите на сервер.", "session_expired");
				return;
			}
			int playerHandle = player.Handle.Value;
			if (!AuthEmailSendCooldown.TryGetWaitSeconds(playerHandle, 30, out var waitSeconds))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Слишком быстро! Подождите {waitSeconds} сек.", 3000);
				AuthEmailStep.Recovery(player, CooldownUiStep(sessionData), "cooldown", waitSeconds, $"Слишком быстро! Подождите {waitSeconds} сек.");
				return;
			}
			sessionData.RecoveryAwaitingPassword = false;
			NeptuneEvo.Accounts.Autorization.Repository.ClearTotpPending(sessionData.AuntificationData);
			if (string.IsNullOrEmpty(login))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите логин или email.", 4500);
				AuthEmailStep.Recovery(player, 2, "validation", 0, "Укажите логин или email.");
				return;
			}
			login = login.Trim().ToLower();
			await TryGetDeviceBoundLoginAsync(sessionData);
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис идентификации недоступен. Попробуйте позже.", 4500);
				AuthEmailStep.Recovery(player, 2, "validation", 0, "Сервис идентификации недоступен. Попробуйте позже.");
				return;
			}
			IdentityAccountSnapshot identity = await IdentityClient.LookupAccountAsync(login);
			if (identity == null)
			{
				Log.Write("Recovery lookup miss: " + login);
				NotifyRecoveryEmailQueued(player);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts accounts = await LocalAccountLink.FindByTraceIdAsync(db, identity.AccountId);
			if (accounts == null)
			{
				if (identity.Draft)
				{
					Log.Write($"Recovery draft miss: identity={identity.AccountId}");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Регистрация не завершена. Подтвердите письмо или отмените регистрацию и создайте аккаунт заново.", 6000);
					AuthEmailStep.Recovery(player, 2, "draft", 0, "Регистрация не завершена. Подтвердите письмо или отмените регистрацию и создайте аккаунт заново.");
					return;
				}
				if (string.IsNullOrEmpty(identity.Email) || !identity.Email.Contains("@") || !EmailHealth.IsDeliverable(identity.Email))
				{
					Log.Write($"Recovery ensure blocked email → emailFix: identity={identity.AccountId}");
					AuntificationData auntificationData = sessionData.AuntificationData;
					auntificationData.Login = identity.Login;
					auntificationData.Email = identity.Email ?? "";
					auntificationData.IdentityId = identity.AccountId;
					auntificationData.IsCreateAccount = true;
					NeptuneEvo.Accounts.EmailFix.Repository.BeginStandalone(player, sessionData, identity.AccountId, identity.Login, EmailFixResumeKind.Recovery);
					return;
				}
				accounts = await LocalAccountLink.EnsureAsync(db, identity, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
				if (accounts == null)
				{
					Log.Write($"Recovery ensure fail: identity={identity.AccountId}");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подготовить аккаунт на сервере. Попробуйте позже или обратитесь в поддержку.", 5500);
					AuthEmailStep.Recovery(player, 2, "ensure_fail", 0, "Не удалось подготовить аккаунт на сервере. Попробуйте позже или обратитесь в поддержку.");
					return;
				}
				Log.Write($"Recovery ensure created: identity={identity.AccountId} localId={accounts.Id}");
			}
			sessionData.RecoveryPendingScRebind = false;
			sessionData.RecoveryRebindAccountId = 0L;
			if (Main.ServerNumber != 0 && !RecoverySocialClubMatches(accounts.Socialclub, accounts.SocialclubName, sessionData))
			{
				if (!EmailHealth.IsDeliverable(identity.Email))
				{
					Log.Write($"Recovery SC mismatch undeliverable: identity={identity.AccountId}");
					string text = NeptuneEvo.Accounts.EmailFix.Repository.SupportScMismatchMessage();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 5500);
					AuthEmailStep.Recovery(player, 2, "sc_mismatch", 0, text);
					return;
				}
				Log.Write($"Recovery SC mismatch → rebind via email: identity={identity.AccountId}");
				sessionData.RecoveryPendingScRebind = true;
				sessionData.RecoveryRebindAccountId = accounts.Id;
			}
			if (string.IsNullOrEmpty(identity.Email) || !identity.Email.Contains("@") || !EmailHealth.IsDeliverable(identity.Email))
			{
				if (Main.ServerNumber == 0 || RecoverySocialClubMatches(accounts.Socialclub, accounts.SocialclubName, sessionData))
				{
					Log.Write($"Recovery undeliverable email → emailFix: identity={identity.AccountId}");
					AuntificationData auntificationData2 = sessionData.AuntificationData;
					auntificationData2.Login = identity.Login;
					auntificationData2.Email = identity.Email ?? "";
					auntificationData2.IdentityId = identity.AccountId;
					auntificationData2.IsCreateAccount = true;
					NeptuneEvo.Accounts.EmailFix.Repository.BeginStandalone(player, sessionData, identity.AccountId, identity.Login, EmailFixResumeKind.Recovery);
				}
				else
				{
					Log.Write($"Recovery undeliverable no sc match: identity={identity.AccountId}");
					string text2 = NeptuneEvo.Accounts.EmailFix.Repository.SupportUndeliverableMessage();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text2, 5500);
					AuthEmailStep.Recovery(player, 2, "validation", 0, text2);
				}
				return;
			}
			AuntificationData auntificationData3 = sessionData.AuntificationData;
			auntificationData3.Login = identity.Login;
			auntificationData3.Email = identity.Email;
			auntificationData3.IdentityId = identity.AccountId;
			auntificationData3.IsCreateAccount = true;
			string recoveryCode = Generate.RandomString(10);
			if (recoveryCode == null)
			{
				string text3 = LangFunc.GetText(LangType.Ru, DataName.RecoveryError);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 5000);
				AuthEmailStep.Recovery(player, 2, "validation", 0, text3);
				return;
			}
			string value = sessionData.Address ?? "";
			MailSendResult mailSendResult = await MailApiClient.SendAsync("recovery.php", new Dictionary<string, string>
			{
				["email"] = identity.Email,
				["name"] = identity.Login,
				["code"] = recoveryCode,
				["ip"] = value
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (!mailSendResult.Ok)
			{
				NotifyRecoveryFailed(player, mailSendResult.UserMessage);
				return;
			}
			AuthEmailSendCooldown.MarkSent(playerHandle);
			sessionData.RecoveryCode = recoveryCode;
			sessionData.RecoveryCodeUntil = DateTime.Now.AddMinutes(10.0);
			if (sessionData.RecoveryPendingScRebind)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Если аккаунт существует, код отправлен. После восстановления Social Club будет привязан к текущему лаунчеру.", 6000);
				AuthEmailStep.Recovery(player, 1, "sent");
			}
			else
			{
				NotifyRecoveryEmailQueued(player);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			NotifyRecoveryFailed(player, "Не удалось отправить код. Попробуйте позже.");
		}
	}

	public static void RecoveryPassword(ExtPlayer player, string code)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				NotifyRecoveryFailed(player, "Сессия не найдена. Перезайдите на сервер.", "session_expired");
				return;
			}
			if (!sessionData.AuntificationData.IsCreateAccount)
			{
				string text = LangFunc.GetText(LangType.Ru, DataName.RecoveryCantFind);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 4500);
				AuthEmailStep.Recovery(player, 2, "validation", 0, text);
				return;
			}
			if (sessionData.RecoveryCodeUntil == default(DateTime) || DateTime.Now > sessionData.RecoveryCodeUntil)
			{
				sessionData.RecoveryCode = null;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код истёк. Запросите новый.", 4500);
				AuthEmailStep.Recovery(player, 2, "validation", 0, "Код истёк. Запросите новый.");
				return;
			}
			if (!TotpAttemptGate.Allow($"recovery:{player.Value}", 8, 600, out var waitSeconds))
			{
				string text2 = $"Слишком много попыток. Подождите {waitSeconds} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text2, 4000);
				AuthEmailStep.Recovery(player, 1, "rate_limited", waitSeconds, text2);
				return;
			}
			byte[] bytes = Encoding.UTF8.GetBytes(sessionData.RecoveryCode ?? "");
			byte[] bytes2 = Encoding.UTF8.GetBytes(code ?? "");
			if (bytes.Length == bytes2.Length && CryptographicOperations.FixedTimeEquals(bytes, bytes2))
			{
				Log.Debug(sessionData.RealSocialClub + " подтвердил код восстановления!");
				sessionData.RecoveryCode = null;
				sessionData.RecoveryCodeUntil = default;
				sessionData.RecoveryAwaitingPassword = true;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Код верный. Введите новый пароль для аккаунта.", 5000);
				AuthEmailStep.Recovery(player, 3, "code_ok");
			}
			else
			{
				string text3 = LangFunc.GetText(LangType.Ru, DataName.CodeDoesntMatter);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 4500);
				AuthEmailStep.Recovery(player, 1, "sent", 0, text3);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			string text4 = "Не удалось проверить код. Попробуйте ещё раз.";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text4, 4500);
			AuthEmailStep.Recovery(player, 1, "sent", 0, text4);
		}
	}

	public static async Task SetRecoveredPassword(ExtPlayer player, string newPassword)
	{
		_ = 6;
		try
		{
			int value = player.Handle.Value;
			if (_lastSetPasswordTime.TryGetValue(value, out var value2) && (DateTime.Now - value2).TotalSeconds < 1.0)
			{
				string text = "Попробуйте еще раз через секунду.";
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 2500);
				AuthEmailStep.Recovery(player, 3, "validation", 1, text);
				return;
			}
			_lastSetPasswordTime[value] = DateTime.Now;
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				NotifyRecoveryFailed(player, "Сессия не найдена. Перезайдите на сервер.", "session_expired");
				return;
			}
			if (!CanSetRecoveredPassword(sessionData.RecoveryAwaitingPassword))
			{
				string text2 = "Сессия восстановления истекла. Запросите код снова.";
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text2, 4500);
				AuthEmailStep.Recovery(player, 0, "session_expired", 0, text2);
				return;
			}
			AuntificationData auntificationData = sessionData.AuntificationData;
			if (!auntificationData.IsCreateAccount || string.IsNullOrEmpty(auntificationData.Login))
			{
				sessionData.RecoveryAwaitingPassword = false;
				string text3 = LangFunc.GetText(LangType.Ru, DataName.RecoveryCantFind);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 4500);
				AuthEmailStep.Recovery(player, 2, "validation", 0, text3);
				return;
			}
			newPassword = newPassword ?? "";
			PasswordValidationCode passwordValidationCode = PasswordValidator.Validate(newPassword, auntificationData.Login);
			if (passwordValidationCode != PasswordValidationCode.Valid)
			{
				string text4 = PasswordValidator.FormatMessage(passwordValidationCode);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text4, 5000);
				AuthEmailStep.Recovery(player, 3, "validation", 0, text4);
				return;
			}
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				string text5 = "Сервис идентификации недоступен. Попробуйте позже.";
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text5, 4500);
				AuthEmailStep.Recovery(player, 3, "validation", 0, text5);
				return;
			}
			long num = auntificationData.IdentityId;
			if (num <= 0)
			{
				num = await IdentityClient.ResolveAccountIdAsync(auntificationData.Login, forceFresh: true);
				if (num <= 0)
				{
					string text6 = LangFunc.GetText(LangType.Ru, DataName.RecoveryCantFind);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text6, 4500);
					AuthEmailStep.Recovery(player, 3, "validation", 0, text6);
					return;
				}
			}
			if (!(await IdentityClient.SetPasswordAsync(num, newPassword)))
			{
				string text7 = LangFunc.GetText(LangType.Ru, DataName.RecoveryError);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text7, 4500);
				AuthEmailStep.Recovery(player, 3, "validation", 0, text7);
				return;
			}
			bool scRebindFailed = false;
			string scRebindMsg = "";
			if (sessionData.RecoveryPendingScRebind && sessionData.RecoveryRebindAccountId > 0)
			{
				long rebindAccountId = sessionData.RecoveryRebindAccountId;
				await using ServerBD bindDb = ServerDb.OpenMain();
				var (flag, bindKind) = await SocialClubGate.BindAfterEmailConfirmAsync(bindDb, rebindAccountId, sessionData.RealSocialClub, sessionData.SocialClubName);
				if (!flag)
				{
					scRebindFailed = true;
					scRebindMsg = await SocialClubGate.FailMessageAsync(bindDb, bindKind, sessionData.RealSocialClub, rebindAccountId);
					Log.Write($"Recovery SC rebind fail: account={rebindAccountId} kind={bindKind}", (bindKind != SocialClubGateKind.Taken) ? nLog.Type.Warn : nLog.Type.Info);
				}
				else
				{
					sessionData.RecoveryPendingScRebind = false;
					sessionData.RecoveryRebindAccountId = 0L;
				}
			}
			sessionData.RecoveryAwaitingPassword = false;
			await NeptuneEvo.Accounts.Autorization.Repository.AutorizationAccount(player, auntificationData.Login, newPassword);
			if (scRebindFailed)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Пароль обновлён. " + scRebindMsg + " Если войти не удалось — напишите в поддержку.", 8000);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Доступ к аккаунту восстановлен. Сменить пароль позже: Настройки → Безопасность.", 8000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			string text8 = "Не удалось сменить пароль. Попробуйте ещё раз.";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text8, 4500);
			AuthEmailStep.Recovery(player, 3, "validation", 0, text8);
		}
	}
}
