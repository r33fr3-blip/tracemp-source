using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Accounts.Recovery;
using NeptuneEvo.Accounts.TotpRecovery;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.EmailFix;

internal class Repository
{
	private enum EmailFixContext
	{
		PreAuth,
		InGame
	}

	private static readonly nLog Log = new nLog("Accounts.EmailFix.Repository");

	private const int SendCooldownSeconds = 30;

	public static void ClearEmailFix(SessionData? sessionData)
	{
		if (sessionData != null)
		{
			sessionData.EmailFixCode = null;
			sessionData.EmailFixUntil = default;
			sessionData.EmailFixPending = null;
		}
	}

	public static void TryNotifyEmailHealthPending(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		AccountData accountData = player.GetAccountData();
		if (sessionData != null && accountData != null && !accountData.EmailHealthOk && !sessionData.EmailHealthNotifySent)
		{
			sessionData.EmailHealthNotifySent = true;
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Укажите актуальную почту в F2 → Безопасность → Аккаунт. Это нужно для восстановления доступа.", 8000);
		}
	}

	private static void NotifyPreAuthFailed(ExtPlayer player, string reason = "mail_failed", string? message = null)
	{
		AuthEmailStep.EmailFix(player, 2, reason, 0, deferrable: false, message);
	}

	private static void NotifyInGameFailed(ExtPlayer player, string reason = "mail_failed", string? message = null)
	{
		AuthEmailStep.EmailFixInGame(player, 2, reason, 0, message);
	}

	public static async Task HandleStep(ExtPlayer player, byte step, string payload)
	{
		_ = 2;
		try
		{
			if (step == 2)
			{
				await DeferPreAuthAsync(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyPreAuthFailed(player, "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			AuntificationData auntificationData = sessionData.AuntificationData;
			EmailFixResumeKind emailFixResume = sessionData.EmailFixResume;
			if ((!auntificationData.PendingPostAuthActive || auntificationData.PendingPostAuthGate != PostAuthGate.EmailFix) && emailFixResume == EmailFixResumeKind.None)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия смены почты истекла. Войдите заново.", 4500);
				AuthEmailStep.EmailFix(player, 0, "session_expired", 0, deferrable: false, "Сессия смены почты истекла. Войдите заново.");
				return;
			}
			long identityId = auntificationData.IdentityId;
			string login = auntificationData.Login;
			if (identityId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия смены почты истекла. Войдите заново.", 4500);
				AuthEmailStep.EmailFix(player, 0, "session_expired", 0, deferrable: false, "Сессия смены почты истекла. Войдите заново.");
				return;
			}
			switch (step)
			{
			case 0:
				await SubmitNewEmail(player, sessionData, identityId, login, EmailFixContext.PreAuth, payload);
				break;
			case 1:
				await ConfirmCode(player, sessionData, identityId, EmailFixContext.PreAuth, payload);
				break;
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить код. Попробуйте позже.", 5000);
			NotifyPreAuthFailed(player, "mail_failed", "Не удалось отправить код. Попробуйте позже.");
		}
	}

	public static void BeginStandalone(ExtPlayer player, SessionData sessionData, long identityId, string login, EmailFixResumeKind resume)
	{
		AuntificationData auntificationData = sessionData.AuntificationData;
		auntificationData.IdentityId = identityId;
		auntificationData.Login = login ?? "";
		sessionData.EmailFixResume = resume;
		ClearEmailFix(sessionData);
		AuthEmailStep.EmailFix(player, 0, "required");
		ClientEvents.client_auth_emailFixRequired(player);
	}

	public static string SupportUndeliverableMessage()
	{
		return "У аккаунта указан нерабочий email. Обратитесь в поддержку для смены почты.";
	}

	public static string SupportScMismatchMessage()
	{
		return "Social Club не совпадает с привязанным к аккаунту. Восстановление без поддержки недоступно.";
	}

	public static async Task HandleInGameStep(ExtPlayer player, byte step, string payload)
	{
		_ = 1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyInGameFailed(player, "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null || accountData.IdentityId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Смена почты доступна только в игре.", 4000);
				NotifyInGameFailed(player, "mail_failed", "Смена почты доступна только в игре.");
				return;
			}
			switch (step)
			{
			case 0:
				await SubmitNewEmail(player, sessionData, accountData.IdentityId, accountData.Login, EmailFixContext.InGame, payload);
				break;
			case 1:
				await ConfirmCode(player, sessionData, accountData.IdentityId, EmailFixContext.InGame, payload);
				break;
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить код. Попробуйте позже.", 5000);
			NotifyInGameFailed(player, "mail_failed", "Не удалось отправить код. Попробуйте позже.");
		}
	}

	private static async Task DeferPreAuthAsync(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.EmailFixResume != EmailFixResumeKind.None)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала укажите рабочий email.", 4500);
			NotifyPreAuthFailed(player, "required", "Сначала укажите рабочий email.");
			return;
		}
		AuntificationData ad = sessionData?.AuntificationData;
		AutorizationEnum result = await PostAuthGateRunner.DeferEmailFixAsync(player);
		if (ad != null)
		{
			await HandleGateResult(player, ad, result);
		}
	}

	private static async Task CompletePreAuthAsync(ExtPlayer player, SessionData sessionData, string newEmail)
	{
		AuntificationData ad = sessionData.AuntificationData;
		ad.Email = newEmail;
		sessionData.EmailOwnershipProvenThisLogin = true;
		EmailFixResumeKind emailFixResume = sessionData.EmailFixResume;
		sessionData.EmailFixResume = EmailFixResumeKind.None;
		switch (emailFixResume)
		{
		case EmailFixResumeKind.Recovery:
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Email обновлён. Отправляем код восстановления.", 5000);
			AuthEmailStep.EmailFix(player, 0, "gate_complete");
			await NeptuneEvo.Accounts.Recovery.Repository.SendEmail(player, ad.Login);
			break;
		case EmailFixResumeKind.TotpRecover:
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Email обновлён. Отправляем код сброса 2FA.", 5000);
			AuthEmailStep.EmailFix(player, 0, "gate_complete");
			await NeptuneEvo.Accounts.TotpRecovery.Repository.SendRecoverEmail(player);
			break;
		default:
			await HandleGateResult(player, ad, await PostAuthGateRunner.ContinueAfterGateAsync(player, PostAuthGate.EmailFix));
			break;
		}
	}

	private static async Task SubmitNewEmail(ExtPlayer player, SessionData sessionData, long identityId, string? login, EmailFixContext context, string? rawEmail = null)
	{
		string email = (rawEmail ?? sessionData.EmailFixPending ?? "").Trim().ToLowerInvariant();
		EmailValidationCode emailValidationCode = EmailValidator.Validate(email, out string canonical);
		if (emailValidationCode != EmailValidationCode.Valid)
		{
			string text = emailValidationCode switch
			{
				EmailValidationCode.DomainNotAllowed => "Этот почтовый домен не поддерживается. Используйте Gmail, Mail.ru, Yandex и др.", 
				EmailValidationCode.MustMatchCanonical => EmailValidator.FormatMustMatchCanonicalMessage(canonical), 
				_ => "Некорректный email.", 
			};
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 5000);
			NotifyContextFailed(player, context, "mail_failed", text);
			return;
		}
		IdentityAccountSnapshot identityAccountSnapshot = await IdentityClient.LookupAccountAsync(email, forceFresh: true);
		if (identityAccountSnapshot != null && identityAccountSnapshot.AccountId != identityId)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот email уже занят другим аккаунтом.", 5000);
			NotifyContextFailed(player, context, "mail_failed", "Этот email уже занят другим аккаунтом.");
		}
		else
		{
			if (!TrySendCooldown(player, context, out string _, out int _))
			{
				return;
			}
			string code = Generate.RandomString(10);
			if (code == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сгенерировать код. Попробуйте позже.", 5000);
				NotifyContextFailed(player, context, "code_failed", "Не удалось сгенерировать код. Попробуйте позже.");
				return;
			}
			MailSendResult mailSendResult = await MailApiClient.SendAsync("email_fix.php", new Dictionary<string, string>
			{
				["email"] = email,
				["name"] = login ?? "",
				["code"] = code,
				["ip"] = sessionData.Address ?? ""
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (!mailSendResult.Ok)
			{
				string userMessage = mailSendResult.UserMessage;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, userMessage, 5000);
				NotifyContextFailed(player, context, "mail_failed", userMessage);
				return;
			}
			TotpAttemptGate.Record($"email_fix_send:{player.Value}");
			AuthEmailSendCooldown.MarkSent(player.Handle.Value);
			sessionData.EmailFixPending = email;
			sessionData.EmailFixCode = code;
			sessionData.EmailFixUntil = DateTime.Now.AddMinutes(10.0);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Код отправлен на " + Generate.ObfuscateEmail(email) + ".", 5000);
			NotifyContextStep(player, context, 1, "sent");
		}
	}

	private static bool TrySendCooldown(ExtPlayer player, EmailFixContext context, out string reason, out int waitSeconds)
	{
		reason = "";
		waitSeconds = 0;
		if (!AuthEmailSendCooldown.TryGetWaitSeconds(player.Handle.Value, 30, out waitSeconds))
		{
			string text = $"Слишком быстро! Подождите {waitSeconds} сек.";
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 3000);
			reason = "cooldown";
			NotifyContextStep(player, context, 0, reason, waitSeconds, text);
			return false;
		}
		if (!TotpAttemptGate.Peek($"email_fix_send:{player.Value}", 3, 1800, out waitSeconds))
		{
			string text2 = $"Слишком много запросов. Подождите {waitSeconds} сек.";
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text2, 4000);
			reason = "rate_limited";
			NotifyContextStep(player, context, 0, reason, waitSeconds, text2);
			return false;
		}
		return true;
	}

	private static async Task ConfirmCode(ExtPlayer player, SessionData sessionData, long identityId, EmailFixContext context, string rawCode)
	{
		if (string.IsNullOrEmpty(sessionData.EmailFixCode) || sessionData.EmailFixUntil == default(DateTime) || DateTime.Now > sessionData.EmailFixUntil || string.IsNullOrEmpty(sessionData.EmailFixPending))
		{
			ClearEmailFix(sessionData);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код истёк. Запросите новый.", 4500);
			NotifyContextFailed(player, context, "code_expired", "Код истёк. Запросите новый.");
			return;
		}
		if (!TotpAttemptGate.Allow($"email_fix_confirm:{player.Value}", 8, 600, out var waitSeconds))
		{
			string text = $"Слишком много попыток. Подождите {waitSeconds} сек.";
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 4000);
			NotifyContextKeepSent(player, context, text);
			return;
		}
		string text2 = (rawCode ?? "").Trim();
		if (text2.Length < 6)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код из письма.", 4000);
			NotifyContextKeepSent(player, context, "Введите код из письма.");
			return;
		}
		byte[] bytes = Encoding.UTF8.GetBytes(sessionData.EmailFixCode ?? "");
		byte[] bytes2 = Encoding.UTF8.GetBytes(text2);
		if (bytes.Length != bytes2.Length || !CryptographicOperations.FixedTimeEquals(bytes, bytes2))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный код. Проверьте письмо и попробуйте снова.", 4500);
			NotifyContextKeepSent(player, context, "Неверный код. Проверьте письмо и попробуйте снова.");
			return;
		}
		string newEmail = sessionData.EmailFixPending ?? "";
		if (!(await IdentityClient.SetEmailAsync(identityId, newEmail)))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить email (возможно, адрес уже занят).", 5000);
			NotifyContextFailed(player, context, "mail_failed", "Не удалось сохранить email (возможно, адрес уже занят).");
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData != null && accountData.AccountId > 0)
		{
			await using ServerBD sessionDb = ServerDb.OpenMain();
			await NeptuneEvo.Players.Session.Repository.DeleteByAccountAsync(sessionDb, accountData.AccountId);
		}
		TotpAttemptGate.Reset($"email_fix_confirm:{player.Value}");
		ClearEmailFix(sessionData);
		if (context == EmailFixContext.PreAuth)
		{
			await CompletePreAuthAsync(player, sessionData, newEmail);
		}
		else
		{
			CompleteInGame(player, newEmail);
		}
	}

	private static void CompleteInGame(ExtPlayer player, string newEmail)
	{
		AccountData accountData = player.GetAccountData();
		if (accountData != null)
		{
			accountData.Email = newEmail;
			accountData.EmailHealthOk = true;
			ClientEvents.client_accountStore_Email(player, newEmail);
		}
		if (!string.IsNullOrEmpty(accountData?.Login))
		{
			Main.LoginToEmail[accountData.Login.ToLower()] = newEmail;
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Email обновлён.", 5000);
		AuthEmailStep.EmailFixInGame(player, 3, "saved");
	}

	private static void NotifyContextStep(ExtPlayer player, EmailFixContext context, byte step, string? reason = null, int waitSeconds = 0, string? message = null)
	{
		if (context == EmailFixContext.PreAuth)
		{
			AuthEmailStep.EmailFix(player, step, reason, waitSeconds, deferrable: false, message);
		}
		else
		{
			AuthEmailStep.EmailFixInGame(player, step, reason, waitSeconds, message);
		}
	}

	private static void NotifyContextFailed(ExtPlayer player, EmailFixContext context, string reason = "mail_failed", string? message = null)
	{
		if (context == EmailFixContext.PreAuth)
		{
			NotifyPreAuthFailed(player, reason, message);
		}
		else
		{
			NotifyInGameFailed(player, reason, message);
		}
	}

	private static void NotifyContextKeepSent(ExtPlayer player, EmailFixContext context, string message)
	{
		AuthEmailStep.RejectKeepSent(player, AuthEmailGate.EmailFix, message, context == EmailFixContext.InGame);
	}

	private static async Task HandleGateResult(ExtPlayer player, AuntificationData ad, AutorizationEnum result)
	{
		DateTime loadMark = ((ad.PendingPostAuthLoadMark != DateTime.MinValue) ? ad.PendingPostAuthLoadMark : DateTime.Now);
		switch (result)
		{
		case AutorizationEnum.Authorized:
		{
			AccountData accountData = player.GetAccountData();
			bool flag = accountData != null;
			if (flag)
			{
				flag = await Ban.TryFinalizePendingIpBanAsync(player);
			}
			if (!flag)
			{
				if (accountData?.EmailHealthOk ?? false)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Email обновлён. Вход выполнен.", 5000);
				}
				NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, loadMark);
			}
			break;
		}
		case AutorizationEnum.NeedsGate:
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Продолжите вход.", 5000);
			Trigger.SetMainTask(() =>
			{
				PostAuthGateRunner.OpenGateUi(player, ad.PendingPostAuthGate);
			}, "HandleGateResult", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\EmailFix\\Repository.cs", 460);
			break;
		default:
		{
			string text = ad.LastAuthError;
			if (string.IsNullOrEmpty(text) && result == AutorizationEnum.MaxSlots)
			{
				text = NeptuneEvo.Accounts.Autorization.Repository.DescribeMaxSlots(player);
			}
			if (string.IsNullOrEmpty(text))
			{
				text = "Не удалось завершить вход. Повторите попытку.";
			}
			ad.LastAuthError = null;
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 5000);
			NotifyPreAuthFailed(player, "mail_failed", text);
			break;
		}
		}
	}
}
