using System;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.AuthChallenge;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Accounts.EmailFix;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class PostAuthGateRunner
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.PostAuthGateRunner");

	public static void ClearPendingPostAuth(AuntificationData? ad, SessionData? sessionData = null)
	{
		if (ad != null)
		{
			ad.PendingPostAuthActive = false;
			ad.PendingPostAuthGate = PostAuthGate.None;
			ad.PendingPostAuthLoadMark = DateTime.MinValue;
		}
		if (sessionData != null)
		{
			sessionData.SkipEmailFixThisLogin = false;
			sessionData.EmailFixDeferredThisLogin = false;
			sessionData.TotpVerifiedThisLogin = false;
			sessionData.EmailOwnershipProvenThisLogin = false;
			sessionData.PendingScBindAction = false;
			sessionData.PendingDeviceTrustAction = false;
			sessionData.PendingScRebindAction = false;
			sessionData.AuthCodeAutoSentThisGate = false;
			sessionData.EmailFixResume = EmailFixResumeKind.None;
			NeptuneEvo.Accounts.EmailFix.Repository.ClearEmailFix(sessionData);
			NeptuneEvo.Accounts.AuthChallenge.Repository.ClearChallenge(sessionData);
		}
	}

	public static AutorizationEnum ParkGate(AuntificationData ad, PostAuthGate gate, IdentityAccountSnapshot identitySnapshot, DateTime loadMark)
	{
		ad.PendingPostAuthActive = true;
		ad.PendingPostAuthGate = gate;
		ad.PendingPostAuthLoadMark = loadMark;
		ad.Login = identitySnapshot.Login;
		ad.Email = identitySnapshot.Email ?? string.Empty;
		ad.IdentityId = identitySnapshot.AccountId;
		return AutorizationEnum.NeedsGate;
	}

	public static void OpenGateUi(ExtPlayer player, PostAuthGate gate)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			switch (gate)
			{
			case PostAuthGate.EmailFix:
			{
				bool flag = sessionData != null && EmailHealth.IsDeliverable(sessionData.AuntificationData?.Email);
				AuthEmailStep.EmailFix(player, 0, flag ? "" : "required", 0, flag);
				ClientEvents.client_auth_emailFixRequired(player);
				break;
			}
			case PostAuthGate.EmailCode:
			{
				string purpose = ((sessionData != null) ? NeptuneEvo.Accounts.AuthChallenge.Repository.ResolvePurpose(sessionData.PendingScBindAction, sessionData.PendingDeviceTrustAction, sessionData.PendingScRebindAction) : "account_verify");
				if (sessionData?.AuthChallenge != null)
				{
					sessionData.AuthChallenge.Purpose = purpose;
				}
				ClientEvents.client_auth_codeRequired(player);
				AuthEmailChallengeState authEmailChallengeState = sessionData?.AuthChallenge;
				if (authEmailChallengeState != null && !string.IsNullOrEmpty(authEmailChallengeState.Code) && authEmailChallengeState.Until != default(DateTime) && DateTime.Now <= authEmailChallengeState.Until)
				{
					AuthEmailStep.AuthCode(player, 1, "sent", 0, purpose);
				}
				else if (sessionData != null && !sessionData.AuthCodeAutoSentThisGate)
				{
					AuthEmailStep.AuthCode(player, 0, "opening", 0, purpose);
					sessionData.AuthCodeAutoSentThisGate = true;
					if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await NeptuneEvo.Accounts.AuthChallenge.Repository.SendCode(live, countTowardRateLimit: false);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OpenGateUi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\PostAuthGateRunner.cs", 107) == TaskQueueAdmitResult.Rejected)
					{
						Log.Write("OpenGateUi SendCode rejected by lifecycle lane", nLog.Type.Warn);
					}
				}
				else
				{
					AuthEmailStep.AuthCode(player, 0, "opening", 0, purpose);
				}
				break;
			}
			default:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть подтверждение. Войдите ещё раз.", 5000);
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenGateUi Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть подтверждение. Войдите ещё раз.", 5000);
		}
	}

	public static async Task<(bool ok, AutorizationEnum failCode, string failMessage)> ExecutePendingActionsAsync(ExtPlayer player, SessionData sessionData, global::Database.Accounts account, ServerBD db)
	{
		if (sessionData.PendingScBindAction || sessionData.PendingScRebindAction)
		{
			account = (await LocalAccountLink.FindByIdAsync(db, account.Id)) ?? account;
		}
		if (sessionData.PendingScBindAction)
		{
			if ((await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName)).Item1)
			{
				sessionData.PendingScBindAction = false;
			}
			else
			{
				var (flag, socialClubGateKind) = await SocialClubGate.BindAfterEmailConfirmAsync(db, account.Id, sessionData.RealSocialClub, sessionData.SocialClubName);
				if (!flag)
				{
					Log.Write($"AuthGate sc bind failed after proof localId={account.Id} traceId={account.TraceId} kind={socialClubGateKind}", nLog.Type.Warn);
					AutorizationEnum item = SocialClubGate.ToAutorizationEnum(socialClubGateKind);
					return (ok: false, failCode: item, failMessage: await SocialClubGate.FailMessageAsync(db, socialClubGateKind, sessionData.RealSocialClub, account.Id));
				}
				Log.Write($"AuthGate sc bind after proof localId={account.Id} traceId={account.TraceId} kind={socialClubGateKind}");
				sessionData.PendingScBindAction = false;
				account = (await LocalAccountLink.FindByIdAsync(db, account.Id)) ?? account;
			}
		}
		if (sessionData.PendingScRebindAction)
		{
			if ((await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName)).Item1)
			{
				sessionData.PendingScRebindAction = false;
			}
			else
			{
				var (flag2, socialClubGateKind2) = await SocialClubGate.BindAfterEmailConfirmAsync(db, account.Id, sessionData.RealSocialClub, sessionData.SocialClubName);
				if (!flag2)
				{
					Log.Write($"AuthGate sc rebind failed localId={account.Id} traceId={account.TraceId} kind={socialClubGateKind2}", nLog.Type.Warn);
					AutorizationEnum item = SocialClubGate.ToAutorizationEnum(socialClubGateKind2);
					return (ok: false, failCode: item, failMessage: await SocialClubGate.FailMessageAsync(db, socialClubGateKind2, sessionData.RealSocialClub, account.Id));
				}
				Log.Write($"AuthGate sc rebind after email proof localId={account.Id} traceId={account.TraceId} kind={socialClubGateKind2}");
				sessionData.PendingScRebindAction = false;
			}
		}
		if (sessionData.PendingDeviceTrustAction)
		{
			await DeviceGate.TrustDeviceAsync(db, account.Id, sessionData.DeviceUid ?? "", sessionData);
			sessionData.PendingDeviceTrustAction = false;
		}
		return (ok: true, failCode: AutorizationEnum.Authorized, failMessage: "");
	}

	public static async Task<AutorizationEnum> ContinueAfterGateAsync(ExtPlayer player, PostAuthGate completedGate)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return Repository.FailPublic(player, AutorizationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
		}
		AuntificationData ad = sessionData.AuntificationData;
		if (!ad.PendingPostAuthActive || ad.IdentityId <= 0)
		{
			return Repository.FailPublic(player, AutorizationEnum.Refused, "Сессия входа истекла. Войдите заново.");
		}
		if (completedGate == PostAuthGate.EmailCode && !sessionData.EmailOwnershipProvenThisLogin)
		{
			return Repository.FailPublic(player, AutorizationEnum.Refused, "Подтвердите вход кодом из письма.");
		}
		if (completedGate == PostAuthGate.EmailFix)
		{
			sessionData.EmailOwnershipProvenThisLogin = true;
		}
		DateTime loadMark = ((ad.PendingPostAuthLoadMark != DateTime.MinValue) ? ad.PendingPostAuthLoadMark : DateTime.Now);
		IdentityAccountSnapshot identitySnapshot = await IdentityClient.GetAccountAsync(ad.IdentityId, forceFresh: true);
		if (identitySnapshot == null)
		{
			return Repository.FailPublic(player, AutorizationEnum.IdentityUnavailable, "Не удалось загрузить аккаунт из сервиса идентификации.");
		}
		AutorizationEnum result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			global::Database.Accounts accounts = await LocalAccountLink.FindByTraceIdAsync(db, ad.IdentityId);
			if (accounts == null)
			{
				accounts = await LocalAccountLink.EnsureAsync(db, identitySnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
			}
			global::Database.Accounts accounts2 = accounts;
			if (accounts2 == null)
			{
				result = Repository.FailPublic(player, AutorizationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова.");
			}
			else
			{
				ad.Login = identitySnapshot.Login;
				ad.Email = identitySnapshot.Email ?? string.Empty;
				ad.IdentityId = identitySnapshot.AccountId;
				result = await RunPostAuthGatesAsync(player, sessionData, accounts2, identitySnapshot, loadMark, fromSession: false);
			}
		}
		return result;
	}

	public static async Task<AutorizationEnum> DeferEmailFixAsync(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return Repository.FailPublic(player, AutorizationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
		}
		AuntificationData ad = sessionData.AuntificationData;
		if (!ad.PendingPostAuthActive || ad.PendingPostAuthGate != PostAuthGate.EmailFix)
		{
			return Repository.FailPublic(player, AutorizationEnum.Refused, "Сессия входа истекла. Войдите заново.");
		}
		if (!EmailHealth.IsDeliverable(ad.Email))
		{
			return Repository.FailPublic(player, AutorizationEnum.Refused, "Укажите рабочий email для продолжения входа.");
		}
		sessionData.SkipEmailFixThisLogin = true;
		NeptuneEvo.Accounts.EmailFix.Repository.ClearEmailFix(sessionData);
		DateTime loadMark = ((ad.PendingPostAuthLoadMark != DateTime.MinValue) ? ad.PendingPostAuthLoadMark : DateTime.Now);
		IdentityAccountSnapshot identitySnapshot = await IdentityClient.GetAccountAsync(ad.IdentityId, forceFresh: true);
		if (identitySnapshot == null)
		{
			return Repository.FailPublic(player, AutorizationEnum.IdentityUnavailable, "Не удалось загрузить аккаунт из сервиса идентификации.");
		}
		AutorizationEnum result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			global::Database.Accounts accounts = await LocalAccountLink.FindByTraceIdAsync(db, ad.IdentityId);
			if (accounts == null)
			{
				accounts = await LocalAccountLink.EnsureAsync(db, identitySnapshot, sessionData.RealHWID ?? "", sessionData.Address ?? "", SocialClubField.ForAccounts(sessionData.RealSocialClub), SocialClubField.ForScName(sessionData.SocialClubName ?? ""));
			}
			global::Database.Accounts accounts2 = accounts;
			if (accounts2 == null)
			{
				result = Repository.FailPublic(player, AutorizationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова.");
			}
			else
			{
				ad.Login = identitySnapshot.Login;
				ad.Email = identitySnapshot.Email ?? string.Empty;
				ad.IdentityId = identitySnapshot.AccountId;
				result = await RunPostAuthGatesAsync(player, sessionData, accounts2, identitySnapshot, loadMark, fromSession: false, skipEmailFix: true);
			}
		}
		return result;
	}

	public static async Task<AutorizationEnum> RunPostAuthGatesAsync(ExtPlayer player, SessionData sessionData, global::Database.Accounts account, IdentityAccountSnapshot identitySnapshot, DateTime loadMark, bool fromSession, bool skipEmailFix = false)
	{
		AuntificationData ad = sessionData.AuntificationData;
		string trace = (ad.AuthTraceId = ad.AuthTraceId ?? Guid.NewGuid().ToString("N").Substring(0, 8));
		if (!EmailHealth.IsDeliverable(identitySnapshot.Email))
		{
			if (!skipEmailFix)
			{
				Log.Write("AuthGate[" + trace + "] emailFix mandatory login=" + identitySnapshot.Login);
				return ParkGate(ad, PostAuthGate.EmailFix, identitySnapshot, loadMark);
			}
			sessionData.EmailFixDeferredThisLogin = true;
			Log.Write("AuthGate[" + trace + "] emailFix deferred login=" + identitySnapshot.Login);
		}
		else if (!EmailHealth.IsPolicyCompliant(identitySnapshot.Email))
		{
			sessionData.EmailFixDeferredThisLogin = true;
			Log.Write("AuthGate[" + trace + "] emailFix policy soft login=" + identitySnapshot.Login);
		}
		ad.Email = identitySnapshot.Email ?? string.Empty;
		AutorizationEnum result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			account = (await LocalAccountLink.FindByIdAsync(db, account.Id)) ?? account;
			sessionData.PendingScBindAction = false;
			sessionData.PendingDeviceTrustAction = false;
			sessionData.PendingScRebindAction = false;
			var (flag, socialClubGateKind) = await SocialClubGate.RequireMatchForLoginAsync(db, account.Id, account.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, account.SocialclubName);
			if (!flag && socialClubGateKind == SocialClubGateKind.Unbound)
			{
				string live = SocialClubField.ForAccounts(sessionData.RealSocialClub ?? "");
				if (!SocialClubBind.IsLiveIdValid(live) || (await SocialClubOwnership.ClassifyLiveTakenAsync(db, live, account.Id)).Item1 != ScTakenDisposition.Alive)
				{
					sessionData.PendingScBindAction = true;
					goto IL_071f;
				}
				ExtPlayer player2 = player;
				AutorizationEnum code = SocialClubGate.ToAutorizationEnum(SocialClubGateKind.Taken);
				result = Repository.FailPublic(player2, code, await SocialClubGate.FailMessageAsync(db, SocialClubGateKind.Taken, live, account.Id));
			}
			else if (!flag && socialClubGateKind == SocialClubGateKind.Mismatch)
			{
				string live = SocialClubField.ForAccounts(sessionData.RealSocialClub ?? "");
				if (EmailHealth.IsDeliverable(identitySnapshot.Email) && SocialClubBind.IsLiveIdValid(live))
				{
					if ((await SocialClubOwnership.ClassifyLiveTakenAsync(db, live, account.Id)).Item1 != ScTakenDisposition.Alive)
					{
						sessionData.PendingScRebindAction = true;
						Log.Write("AuthGate[" + trace + "] sc rebind pending login=" + identitySnapshot.Login);
						goto IL_071f;
					}
					ExtPlayer player2 = player;
					AutorizationEnum code = SocialClubGate.ToAutorizationEnum(SocialClubGateKind.Taken);
					result = Repository.FailPublic(player2, code, await SocialClubGate.FailMessageAsync(db, SocialClubGateKind.Taken, live, account.Id));
				}
				else
				{
					result = Repository.FailPublic(player, SocialClubGate.ToAutorizationEnum(socialClubGateKind), SocialClubGate.FailMessage(socialClubGateKind, null, 0L));
				}
			}
			else
			{
				if (flag)
				{
					goto IL_071f;
				}
				result = Repository.FailPublic(player, SocialClubGate.ToAutorizationEnum(socialClubGateKind), SocialClubGate.FailMessage(socialClubGateKind, null, 0L));
			}
			goto end_IL_01ec;
			IL_09b3:
			var (flag2, postAuthGate, text2) = await DeviceGate.EvaluatePostAuthAsync(player, sessionData, account);
			if (flag2)
			{
				goto IL_0b1d;
			}
			bool hasProof;
			if (postAuthGate == PostAuthGate.EmailCode)
			{
				if (hasProof)
				{
					Log.Write("AuthGate[" + trace + "] device skip after proof reason=" + text2 + " login=" + identitySnapshot.Login);
				}
				else
				{
					sessionData.PendingDeviceTrustAction = true;
					Log.Write("AuthGate[" + trace + "] emailCode device login=" + identitySnapshot.Login + " reason=" + text2);
				}
				goto IL_0b1d;
			}
			result = Repository.FailPublic(player, AutorizationEnum.DeviceLocked, Repository.DescribeDeviceGateFailPublic(text2));
			goto end_IL_01ec;
			IL_0d4a:
			if (NeptuneEvo.Players.Queue.Repository.AddQueue(player))
			{
				result = AutorizationEnum.MaxSlots;
			}
			else
			{
				if (sessionData.TimersData.AutoDCTimer != null)
				{
					Timers.Stop(sessionData.TimersData.AutoDCTimer);
					sessionData.TimersData.AutoDCTimer = null;
				}
				bool softEmailWarn = sessionData.EmailFixDeferredThisLogin && EmailHealth.IsDeliverable(identitySnapshot.Email) && !EmailHealth.IsPolicyCompliant(identitySnapshot.Email);
				ClearPendingPostAuth(ad, sessionData);
				AutorizationEnum autorizationEnum = await Repository.FinalizeAuthorizedLoginPublic(player, sessionData, account, fromSession, loadMark, identitySnapshot, skipDeviceGate: true);
				if (autorizationEnum == AutorizationEnum.Authorized)
				{
					if (softEmailWarn)
					{
						Trigger.SetMainTask(() =>
						{
							NeptuneEvo.Accounts.EmailFix.Repository.TryNotifyEmailHealthPending(player);
						}, "RunPostAuthGatesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\PostAuthGateRunner.cs", 465);
					}
					if (sessionData.DeviceHwidSoftWarnThisLogin)
					{
						sessionData.DeviceHwidSoftWarnThisLogin = false;
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обнаружена смена железа на известном устройстве. Если это были не вы — смените пароль.", 8000);
						}, "RunPostAuthGatesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\PostAuthGateRunner.cs", 469);
					}
				}
				result = autorizationEnum;
			}
			goto end_IL_01ec;
			IL_071f:
			if (identitySnapshot.TotpEnabled && sessionData.TotpVerifiedThisLogin)
			{
				Log.Write("AuthGate[" + trace + "] totp verified login=" + identitySnapshot.Login);
			}
			hasProof = sessionData.TotpVerifiedThisLogin || sessionData.EmailOwnershipProvenThisLogin;
			bool hasEmailProof = sessionData.EmailOwnershipProvenThisLogin;
			if (hasProof && !sessionData.PendingScRebindAction)
			{
				var (flag3, code2, message) = await ExecutePendingActionsAsync(player, sessionData, account, db);
				if (flag3)
				{
					goto IL_09b3;
				}
				result = Repository.FailPublic(player, code2, message);
			}
			else
			{
				if (!hasEmailProof || !sessionData.PendingScRebindAction)
				{
					goto IL_09b3;
				}
				var (flag4, code3, message2) = await ExecutePendingActionsAsync(player, sessionData, account, db);
				if (flag4)
				{
					goto IL_09b3;
				}
				result = Repository.FailPublic(player, code3, message2);
			}
			goto end_IL_01ec;
			IL_0b1d:
			account = (await LocalAccountLink.FindByIdAsync(db, account.Id)) ?? account;
			if (account.DeviceLock && DeviceIdentity.IsDeviceLockHard() && !hasProof)
			{
				sessionData.PendingDeviceTrustAction = true;
			}
			if (sessionData.PendingScRebindAction && !hasEmailProof)
			{
				Log.Write("AuthGate[" + trace + "] emailCode sc_rebind login=" + identitySnapshot.Login);
				result = ParkGate(ad, PostAuthGate.EmailCode, identitySnapshot, loadMark);
			}
			else if ((sessionData.PendingScBindAction || sessionData.PendingDeviceTrustAction) && !hasProof)
			{
				Log.Write($"AuthGate[{trace}] emailCode login={identitySnapshot.Login} sc={sessionData.PendingScBindAction} device={sessionData.PendingDeviceTrustAction}");
				result = ParkGate(ad, PostAuthGate.EmailCode, identitySnapshot, loadMark);
			}
			else
			{
				if (!Main.ServerSettings.IsCheckOnlineLogin || Main.ServerNumber == 0)
				{
					goto IL_0d4a;
				}
				ExtPlayer extPlayer = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(account.Id), "RunPostAuthGatesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\PostAuthGateRunner.cs", 441);
				if (!(extPlayer != null) || !(extPlayer != player))
				{
					goto IL_0d4a;
				}
				result = Repository.FailPublic(player, AutorizationEnum.Already, "Этот аккаунт уже в игре.");
			}
			end_IL_01ec:;
		}
		return result;
	}
}
