using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Autorization.Models;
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

namespace NeptuneEvo.Accounts.AuthChallenge;

internal class Repository
{
	private const int SendCooldownSeconds = 30;

	private const string SendGateKeyPrefix = "auth_code_send:";

	public static void ClearChallenge(SessionData? sessionData)
	{
		if (sessionData != null)
		{
			sessionData.AuthChallenge = null;
		}
	}

	public static void ClearPlayerCooldown(ExtPlayer player)
	{
		AuthEmailSendCooldown.ClearForPlayer(player);
	}

	public static string ResolvePurpose(bool scBind, bool deviceTrust, bool scRebind = false)
	{
		if (scRebind)
		{
			return "sc_rebind";
		}
		if (scBind & deviceTrust)
		{
			return "account_verify";
		}
		if (scBind)
		{
			return "sc_bind";
		}
		return "device_unlock";
	}

	public static string ResolveMailScript(string purpose)
	{
		if (!(purpose == "sc_bind") && !(purpose == "sc_rebind"))
		{
			return "device_unlock.php";
		}
		return "sc_bind.php";
	}

	private static void NotifyFailed(ExtPlayer player, string purpose, string reason = "mail_failed", string? message = null)
	{
		AuthEmailStep.AuthCode(player, 2, reason, 0, purpose, message);
	}

	public static async Task SendCode(ExtPlayer player, bool countTowardRateLimit = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyFailed(player, "", "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			AuntificationData auntificationData = sessionData.AuntificationData;
			if (!auntificationData.PendingPostAuthActive || auntificationData.PendingPostAuthGate != PostAuthGate.EmailCode || auntificationData.IdentityId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия подтверждения истекла. Войдите заново.", 4500);
				AuthEmailStep.AuthCode(player, 0, "session_expired", 0, sessionData.AuthChallenge?.Purpose ?? "", "Сессия подтверждения истекла. Войдите заново.");
				return;
			}
			string email = auntificationData.Email ?? "";
			if (!EmailHealth.IsDeliverable(email))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите рабочий email перед подтверждением.", 5000);
				NotifyFailed(player, sessionData.AuthChallenge?.Purpose ?? "", "mail_failed", "Укажите рабочий email перед подтверждением.");
				return;
			}
			int playerHandle = player.Handle.Value;
			if (!AuthEmailSendCooldown.TryGetWaitSeconds(playerHandle, 30, out var waitSeconds))
			{
				string text = $"Слишком быстро! Подождите {waitSeconds} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 3000);
				AuthEmailStep.AuthCode(player, 0, "cooldown", waitSeconds, sessionData.AuthChallenge?.Purpose ?? "", text);
				return;
			}
			string gateKey = "auth_code_send:" + player.Value;
			if (countTowardRateLimit && !TotpAttemptGate.Peek(gateKey, 3, 1800, out var waitSeconds2))
			{
				string text2 = $"Слишком много запросов. Подождите {waitSeconds2} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text2, 4000);
				AuthEmailStep.AuthCode(player, 0, "rate_limited", waitSeconds2, sessionData.AuthChallenge?.Purpose ?? "", text2);
				return;
			}
			string purpose = sessionData.AuthChallenge?.Purpose ?? ResolvePurpose(sessionData.PendingScBindAction, sessionData.PendingDeviceTrustAction, sessionData.PendingScRebindAction);
			string code = Generate.RandomString(10);
			if (code == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сгенерировать код. Попробуйте позже.", 5000);
				NotifyFailed(player, purpose, "code_failed", "Не удалось сгенерировать код. Попробуйте позже.");
				return;
			}
			MailSendResult mailSendResult = await MailApiClient.SendAsync(ResolveMailScript(purpose), new Dictionary<string, string>
			{
				["email"] = email,
				["name"] = auntificationData.Login ?? "",
				["code"] = code,
				["ip"] = sessionData.Address ?? ""
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (!mailSendResult.Ok)
			{
				string userMessage = mailSendResult.UserMessage;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, userMessage, 5000);
				NotifyFailed(player, purpose, "mail_failed", userMessage);
				return;
			}
			if (countTowardRateLimit)
			{
				TotpAttemptGate.Record(gateKey);
			}
			AuthEmailSendCooldown.MarkSent(playerHandle);
			sessionData.AuthChallenge = new AuthEmailChallengeState
			{
				Code = code,
				Until = DateTime.Now.AddMinutes(10.0),
				Purpose = purpose
			};
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Код отправлен на " + Generate.ObfuscateEmail(email) + ".", 5000);
			AuthEmailStep.AuthCode(player, 1, "sent", 0, purpose);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			SessionData sessionData2 = player.GetSessionData();
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить код. Попробуйте позже.", 5000);
			NotifyFailed(player, sessionData2?.AuthChallenge?.Purpose ?? "", "mail_failed", "Не удалось отправить код. Попробуйте позже.");
		}
	}

	public static async Task ConfirmCode(ExtPlayer player, string code)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
				NotifyFailed(player, "", "session_expired", "Сессия не найдена. Перезайдите на сервер.");
				return;
			}
			AuntificationData ad = sessionData.AuntificationData;
			AuthEmailChallengeState challenge = sessionData.AuthChallenge;
			if (!ad.PendingPostAuthActive || ad.PendingPostAuthGate != PostAuthGate.EmailCode || ad.IdentityId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия подтверждения истекла. Войдите заново.", 4500);
				AuthEmailStep.AuthCode(player, 0, "session_expired", 0, challenge?.Purpose ?? "", "Сессия подтверждения истекла. Войдите заново.");
				return;
			}
			if (challenge == null || string.IsNullOrEmpty(challenge.Code) || challenge.Until == default(DateTime))
			{
				if (sessionData.EmailOwnershipProvenThisLogin)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтверждение уже принято. Войдите заново.", 4500);
					AuthEmailStep.AuthCode(player, 1, "confirm_rejected", 0, "", "Подтверждение уже принято. Войдите заново.");
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Дождитесь письма.", 4500);
					string purpose = challenge?.Purpose ?? ResolvePurpose(sessionData.PendingScBindAction, sessionData.PendingDeviceTrustAction, sessionData.PendingScRebindAction);
					AuthEmailStep.AuthCode(player, 0, "awaiting_mail", 0, purpose, "Дождитесь письма.");
				}
				return;
			}
			if (DateTime.Now > challenge.Until)
			{
				ClearChallenge(sessionData);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код истёк. Запросите новый.", 4500);
				NotifyFailed(player, challenge.Purpose, "code_expired", "Код истёк. Запросите новый.");
				return;
			}
			if (!TotpAttemptGate.Allow($"auth_code_confirm:{player.Value}", 8, 600, out var waitSeconds))
			{
				string text = $"Слишком много попыток. Подождите {waitSeconds} сек.";
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 4000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, text, inGame: false, challenge.Purpose);
				return;
			}
			code = (code ?? "").Trim();
			if (code.Length < 6)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код из письма.", 4000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, "Введите код из письма.", inGame: false, challenge.Purpose);
				return;
			}
			byte[] bytes = Encoding.UTF8.GetBytes(challenge.Code ?? "");
			byte[] bytes2 = Encoding.UTF8.GetBytes(code);
			if (bytes.Length != bytes2.Length || !CryptographicOperations.FixedTimeEquals(bytes, bytes2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный код. Проверьте письмо и попробуйте снова.", 4500);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, "Неверный код. Проверьте письмо и попробуйте снова.", inGame: false, challenge.Purpose);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts account = await LocalAccountLink.FindByTraceIdAsync(db, ad.IdentityId);
			if (account == null)
			{
				IdentityAccountSnapshot identityAccountSnapshot = await IdentityClient.GetAccountAsync(ad.IdentityId, forceFresh: true);
				if (identityAccountSnapshot != null && !identityAccountSnapshot.Draft)
				{
					account = await LocalAccountLink.EnsureAsync(db, identityAccountSnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
				}
			}
			if (account == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден на сервере.", 4500);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, "Аккаунт не найден на сервере.", inGame: false, challenge.Purpose);
				return;
			}
			if (sessionData.PendingDeviceTrustAction && (account.DeviceLockReason ?? "").IndexOf("ban", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разблокировка этого устройства недоступна.", 5000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, "Разблокировка этого устройства недоступна.", inGame: false, challenge.Purpose);
				return;
			}
			var (flag, _, text2) = await PostAuthGateRunner.ExecutePendingActionsAsync(player, sessionData, account, db);
			if (!flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text2, 5000);
				AuthEmailStep.RejectKeepSent(player, AuthEmailGate.AuthCode, text2, inGame: false, challenge.Purpose);
				return;
			}
			TotpAttemptGate.Reset($"auth_code_confirm:{player.Value}");
			ClearChallenge(sessionData);
			sessionData.EmailOwnershipProvenThisLogin = true;
			AutorizationEnum autorizationEnum = await PostAuthGateRunner.ContinueAfterGateAsync(player, PostAuthGate.EmailCode);
			DateTime loadMark = ((ad.PendingPostAuthLoadMark != DateTime.MinValue) ? ad.PendingPostAuthLoadMark : DateTime.Now);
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
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Подтверждение выполнено. Вход выполнен.", 5000);
					NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, loadMark);
					return;
				}
				return;
			}
			case AutorizationEnum.NeedsGate:
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Подтверждение выполнено. Продолжите вход.", 5000);
				AuthEmailStep.GateComplete(player, AuthEmailGate.AuthCode, inGame: false, challenge.Purpose);
				Trigger.SetMainTask(() =>
				{
					PostAuthGateRunner.OpenGateUi(player, ad.PendingPostAuthGate);
				}, "ConfirmCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\AuthChallenge\\Repository.cs", 302);
				return;
			}
			string text3 = ad.LastAuthError;
			if (string.IsNullOrEmpty(text3) && autorizationEnum == AutorizationEnum.MaxSlots)
			{
				text3 = NeptuneEvo.Accounts.Autorization.Repository.DescribeMaxSlots(player);
			}
			if (string.IsNullOrEmpty(text3))
			{
				text3 = "Не удалось завершить вход. Повторите попытку.";
			}
			ad.LastAuthError = null;
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text3, 5000);
			AuthEmailStep.AuthCode(player, 1, "confirm_rejected", 0, challenge.Purpose, text3);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			string purpose2 = player.GetSessionData()?.AuthChallenge?.Purpose ?? "";
			AuthEmailStep.AuthCode(player, 1, "confirm_rejected", 0, purpose2, "Не удалось завершить вход. Повторите попытку.");
		}
	}

	public static void Cancel(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			ClearChallenge(sessionData);
			sessionData.PendingScBindAction = false;
			sessionData.PendingDeviceTrustAction = false;
			sessionData.PendingScRebindAction = false;
			PostAuthGateRunner.ClearPendingPostAuth(sessionData.AuntificationData, sessionData);
			AuthEmailStep.AuthCode(player, 0, "cancelled", 0, "");
			Trigger.SetMainTask(() =>
			{
				NeptuneEvo.Accounts.Autorization.Repository.OpenLoginUi(player);
			}, "Cancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\AuthChallenge\\Repository.cs", 336);
		}
	}
}
