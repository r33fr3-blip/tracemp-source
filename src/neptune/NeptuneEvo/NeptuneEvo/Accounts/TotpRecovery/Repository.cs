using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Accounts.EmailFix;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.TotpRecovery;

internal class Repository
{
	private static readonly nLog Log = new nLog("Accounts.TotpRecovery.Repository");

	private const int SendCooldownSeconds = 30;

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

	private static void NotifyTotpRecoverFailed(ExtPlayer player, string reason = "mail_failed", string? message = null)
	{
		AuthEmailStep.TotpRecover(player, 2, reason, 0, message);
	}

	public static async Task SendRecoverEmail(ExtPlayer player)
	{
		_ = 4;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyTotpRecoverFailed(player, "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			AuntificationData ad = sessionData.AuntificationData;
			if (string.IsNullOrEmpty(ad.PendingTotpLogin) || ad.PendingTotpUntilUtc < ServerTime.NowMsk)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия 2FA истекла. Войдите заново.", 4500);
				AuthEmailStep.TotpRecover(player, 0, "session_expired", 0, "Сессия 2FA истекла. Войдите заново.");
				return;
			}
			if (ad.PendingIdentityAccountId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия 2FA не найдена. Войдите заново.", 4500);
				AuthEmailStep.TotpRecover(player, 0, "session_expired", 0, "Сессия 2FA не найдена. Войдите заново.");
				return;
			}
			int playerHandle = player.Handle.Value;
			if (!AuthEmailSendCooldown.TryGetWaitSeconds(playerHandle, 30, out var waitSeconds))
			{
				string text = $"Слишком быстро! Подождите {waitSeconds} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 3000);
				AuthEmailStep.TotpRecover(player, 0, "cooldown", waitSeconds, text);
				return;
			}
			string gateKey = $"totp_recover_send:{player.Value}";
			if (!TotpAttemptGate.Peek(gateKey, 3, 1800, out var waitSeconds2))
			{
				string text2 = $"Слишком много запросов. Подождите {waitSeconds2} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text2, 4000);
				AuthEmailStep.TotpRecover(player, 0, "rate_limited", waitSeconds2, text2);
				return;
			}
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис идентификации недоступен. Попробуйте позже.", 4500);
				NotifyTotpRecoverFailed(player, "mail_failed", "Сервис идентификации недоступен. Попробуйте позже.");
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts mainAcc = await LocalAccountLink.FindByTraceIdAsync(db, ad.PendingIdentityAccountId);
			if (mainAcc == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт ещё не создан на этом сервере. Войдите один раз логином и паролем.", 5500);
				NotifyTotpRecoverFailed(player, "account_not_found", "Аккаунт ещё не создан на этом сервере. Войдите один раз логином и паролем.");
				return;
			}
			if (Main.ServerNumber != 0 && !RecoverySocialClubMatches(mainAcc.Socialclub, mainAcc.SocialclubName, sessionData))
			{
				string text3 = NeptuneEvo.Accounts.EmailFix.Repository.SupportScMismatchMessage();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 4500);
				NotifyTotpRecoverFailed(player, "sc_mismatch", text3);
				return;
			}
			IdentityTotpRecoverBeginResult begin = await IdentityClient.TotpRecoverBeginAsync(ad.PendingIdentityAccountId);
			if (!begin.Ok || string.IsNullOrEmpty(begin.ChallengeId) || string.IsNullOrEmpty(begin.Code))
			{
				string text4 = NeptuneEvo.Accounts.Autorization.Repository.DescribeIdentityAuthFail(new IdentityAuthResult
				{
					Error = (begin.Error ?? "totp_recover_failed")
				});
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text4, 5000);
				NotifyTotpRecoverFailed(player, "mail_failed", text4);
				return;
			}
			if (string.IsNullOrEmpty(begin.Email) || !begin.Email.Contains("@"))
			{
				if (RecoverySocialClubMatches(mainAcc.Socialclub, mainAcc.SocialclubName, sessionData))
				{
					NeptuneEvo.Accounts.EmailFix.Repository.BeginStandalone(player, sessionData, ad.PendingIdentityAccountId, begin.Login ?? ad.PendingTotpLogin, EmailFixResumeKind.TotpRecover);
					return;
				}
				string text5 = NeptuneEvo.Accounts.EmailFix.Repository.SupportUndeliverableMessage();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text5, 5000);
				NotifyTotpRecoverFailed(player, "mail_failed", text5);
				return;
			}
			if (!EmailHealth.IsDeliverable(begin.Email))
			{
				if (RecoverySocialClubMatches(mainAcc.Socialclub, mainAcc.SocialclubName, sessionData))
				{
					NeptuneEvo.Accounts.EmailFix.Repository.BeginStandalone(player, sessionData, ad.PendingIdentityAccountId, begin.Login ?? ad.PendingTotpLogin, EmailFixResumeKind.TotpRecover);
					return;
				}
				string text6 = NeptuneEvo.Accounts.EmailFix.Repository.SupportUndeliverableMessage();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text6, 5500);
				NotifyTotpRecoverFailed(player, "mail_failed", text6);
				return;
			}
			string value = sessionData.Address ?? "";
			string value2 = begin.Login ?? ad.PendingTotpLogin;
			MailSendResult mailSendResult = await MailApiClient.SendAsync("totp_recover.php", new Dictionary<string, string>
			{
				["email"] = begin.Email,
				["name"] = value2,
				["code"] = begin.Code,
				["ip"] = value
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (!mailSendResult.Ok)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, mailSendResult.UserMessage, 5000);
				NotifyTotpRecoverFailed(player, "mail_failed", mailSendResult.UserMessage);
				return;
			}
			TotpAttemptGate.Record(gateKey);
			AuthEmailSendCooldown.MarkSent(playerHandle);
			sessionData.TotpRecoverChallengeId = begin.ChallengeId;
			sessionData.TotpRecoverUntil = DateTime.Now.AddMinutes(10.0);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Код отправлен на " + Generate.ObfuscateEmail(begin.Email) + ".", 5000);
			AuthEmailStep.TotpRecover(player, 1, "sent");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить код. Попробуйте позже.", 5000);
			NotifyTotpRecoverFailed(player, "mail_failed", "Не удалось отправить код. Попробуйте позже.");
		}
	}

	public static async Task ConfirmRecover(ExtPlayer player, string code, string password)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyTotpRecoverFailed(player, "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			if (string.IsNullOrEmpty(sessionData.TotpRecoverChallengeId) || sessionData.TotpRecoverUntil == default(DateTime) || DateTime.Now > sessionData.TotpRecoverUntil)
			{
				sessionData.TotpRecoverChallengeId = null;
				sessionData.TotpRecoverUntil = default;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код истёк. Запросите новый.", 4500);
				NotifyTotpRecoverFailed(player, "code_expired", "Код истёк. Запросите новый.");
				return;
			}
			if (!TotpAttemptGate.Allow($"totp_recover_confirm:{player.Value}", 8, 600, out var waitSeconds))
			{
				string text = $"Слишком много попыток. Подождите {waitSeconds} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 4000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, text);
				return;
			}
			code = (code ?? "").Trim();
			password = password ?? "";
			if (code.Length < 6 || string.IsNullOrEmpty(password))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код из письма и пароль от аккаунта.", 4000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, "Введите код из письма и пароль от аккаунта.");
				return;
			}
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис идентификации недоступен. Попробуйте позже.", 4500);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, "Сервис идентификации недоступен. Попробуйте позже.");
				return;
			}
			IdentityAuthResult confirm = await IdentityClient.TotpRecoverConfirmAsync(sessionData.TotpRecoverChallengeId, code, password);
			if (!confirm.Ok || confirm.Account == null)
			{
				string text2 = NeptuneEvo.Accounts.Autorization.Repository.DescribeIdentityAuthFail(confirm);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text2, 4500);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, text2);
				return;
			}
			TotpAttemptGate.Reset($"totp_recover_confirm:{player.Value}");
			sessionData.TotpRecoverChallengeId = null;
			sessionData.TotpRecoverUntil = default;
			sessionData.EmailOwnershipProvenThisLogin = true;
			await using (ServerBD bindDb = ServerDb.OpenMain())
			{
				global::Database.Accounts mainAcc = await LocalAccountLink.FindByTraceIdAsync(bindDb, confirm.Account.AccountId);
				if (mainAcc != null && (string.IsNullOrEmpty(mainAcc.Socialclub) || !SocialClubBind.IsNumericId(mainAcc.Socialclub)))
				{
					var (flag, kind) = await SocialClubGate.BindAfterEmailConfirmAsync(bindDb, mainAcc.Id, sessionData.RealSocialClub, sessionData.SocialClubName);
					if (!flag)
					{
						string text3 = await SocialClubGate.FailMessageAsync(bindDb, kind, sessionData.RealSocialClub, mainAcc.Id);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 5000);
						AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, text3);
						return;
					}
				}
			}
			AuntificationData ad = sessionData.AuntificationData;
			DateTime loadMark = ((ad.PendingTotpSpeedLoad != DateTime.MinValue) ? ad.PendingTotpSpeedLoad : DateTime.Now);
			AutorizationEnum autorizationEnum = await NeptuneEvo.Accounts.Autorization.Repository.ResumeLoginAfterTotpRecover(player, confirm.Account);
			switch (autorizationEnum)
			{
			case AutorizationEnum.Authorized:
			{
				bool flag2 = player.GetAccountData() != null;
				if (flag2)
				{
					flag2 = await Ban.TryFinalizePendingIpBanAsync(player);
				}
				if (!flag2)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "2FA отключена. Вход выполнен.", 5000);
					NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, loadMark);
				}
				break;
			}
			case AutorizationEnum.NeedsGate:
			{
				PostAuthGate gate = ad?.PendingPostAuthGate ?? PostAuthGate.None;
				AuthEmailStep.GateComplete(player, AuthEmailGate.TotpRecover);
				Trigger.SetMainTask(() =>
				{
					PostAuthGateRunner.OpenGateUi(player, gate);
				}, "ConfirmRecover", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\TotpRecovery\\Repository.cs", 315);
				break;
			}
			default:
			{
				string text4 = ad?.LastAuthError;
				if (string.IsNullOrEmpty(text4))
				{
					text4 = ((autorizationEnum != AutorizationEnum.MaxSlots) ? "Не удалось завершить вход. Повторите попытку." : NeptuneEvo.Accounts.Autorization.Repository.DescribeMaxSlots(player));
				}
				else
				{
					ad.LastAuthError = null;
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text4, 5000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, text4);
				break;
			}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			AuthEmailStep.RejectKeepSent(player, AuthEmailGate.TotpRecover, "Не удалось завершить вход. Повторите попытку.");
		}
	}
}
