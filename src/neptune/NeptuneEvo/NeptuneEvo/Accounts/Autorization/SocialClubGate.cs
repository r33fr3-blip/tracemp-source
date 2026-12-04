using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class SocialClubGate
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.SocialClubGate");

	public static async Task<(bool ok, SocialClubGateKind kind)> RequireMatchForLoginAsync(ServerBD db, long mainAccountId, string? storedSc, string? liveScId, string? liveScName, string? storedScName = null)
	{
		return (ok: true, kind: SocialClubGateKind.Ok);
		if (db == null || mainAccountId <= 0)
		{
			return (ok: false, kind: SocialClubGateKind.Unavailable);
		}
		string realSocialClubId = SocialClubField.ForAccounts(liveScId ?? "");
		if (!SocialClubBind.IsLiveIdValid(realSocialClubId))
		{
			return (ok: false, kind: SocialClubGateKind.InvalidLive);
		}
		string text = storedSc ?? "";
		if (string.IsNullOrEmpty(text) || !SocialClubBind.IsNumericId(text))
		{
			return (ok: false, kind: SocialClubGateKind.Unbound);
		}
		if (!SocialClubBind.Matches(text, realSocialClubId, liveScName ?? "", storedScName).ok)
		{
			return (ok: false, kind: SocialClubGateKind.Mismatch);
		}
		await SocialClubBind.SyncNameOnMainAsync(db, mainAccountId, realSocialClubId, liveScName ?? "").ConfigureAwait(continueOnCapturedContext: false);
		return (ok: true, kind: SocialClubGateKind.Ok);
	}

	public static async Task<(bool ok, SocialClubGateKind kind)> BindOnRegistrationAsync(ServerBD db, long mainAccountId, string? storedSc, string? liveScId, string? liveScName, string? storedScName = null)
	{
		return (ok: true, kind: SocialClubGateKind.Ok);
		return await EnsureLiveMatchesOrBindAsync(db, mainAccountId, storedSc, liveScId, liveScName, storedScName).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<(bool ok, SocialClubGateKind kind)> BindAfterEmailConfirmAsync(ServerBD db, long mainAccountId, string? liveScId, string? liveScName)
	{
		return (ok: true, kind: SocialClubGateKind.Ok);
		if (db == null || mainAccountId <= 0)
		{
			return (ok: false, kind: SocialClubGateKind.Unavailable);
		}
		string text = SocialClubField.ForAccounts(liveScId ?? "");
		string name = liveScName ?? "";
		if (!SocialClubBind.IsLiveIdValid(text))
		{
			return (ok: false, kind: SocialClubGateKind.InvalidLive);
		}
		return await BindUnboundLiveAsync(db, mainAccountId, text, name, "BindAfterEmailConfirm").ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<(bool ok, SocialClubGateKind kind)> EnsureLiveMatchesOrBindAsync(ServerBD db, long mainAccountId, string? storedSc, string? liveScId, string? liveScName, string? storedScName = null)
	{
		return (ok: true, kind: SocialClubGateKind.Ok);
		if (db == null || mainAccountId <= 0)
		{
			return (ok: false, kind: SocialClubGateKind.Unavailable);
		}
		string text = SocialClubField.ForAccounts(liveScId ?? "");
		string text2 = liveScName ?? "";
		if (!SocialClubBind.IsLiveIdValid(text))
		{
			return (ok: false, kind: SocialClubGateKind.InvalidLive);
		}
		string text3 = storedSc ?? "";
		if (string.IsNullOrEmpty(text3) || !SocialClubBind.IsNumericId(text3))
		{
			return await BindUnboundLiveAsync(db, mainAccountId, text, text2, "EnsureLiveMatchesOrBind").ConfigureAwait(continueOnCapturedContext: false);
		}
		(bool, bool) tuple = SocialClubBind.Matches(text3, text, text2, storedScName);
		if (!tuple.Item1)
		{
			return (ok: false, kind: SocialClubGateKind.Mismatch);
		}
		if (tuple.Item2)
		{
			(bool, SocialClubGateKind) result = await BindUnboundLiveAsync(db, mainAccountId, text, text2, "EnsureLiveMatchesOrBind").ConfigureAwait(continueOnCapturedContext: false);
			if (!result.Item1)
			{
				return result;
			}
			return (ok: true, kind: SocialClubGateKind.Upgraded);
		}
		await SocialClubBind.SyncNameOnMainAsync(db, mainAccountId, text, text2).ConfigureAwait(continueOnCapturedContext: false);
		return (ok: true, kind: SocialClubGateKind.Ok);
	}

	private static async Task<(bool ok, SocialClubGateKind kind)> BindUnboundLiveAsync(ServerBD db, long mainAccountId, string live, string name, string logTag)
	{
		(bool, SocialClubGateKind) result = MapWrite(await SocialClubOwnership.BindLiveAsync(db, mainAccountId, live, name).ConfigureAwait(continueOnCapturedContext: false));
		if (!result.Item1)
		{
			nLog.Type logType = ((result.Item2 != SocialClubGateKind.Taken) ? nLog.Type.Warn : nLog.Type.Info);
			Log.Write($"{logTag} {result.Item2} mainAccountId={mainAccountId} live={live}", logType);
		}
		return result;
	}

	private static (bool ok, SocialClubGateKind kind) MapWrite(ScBindWrite write)
	{
		return write switch
		{
			ScBindWrite.Bound => (ok: true, kind: SocialClubGateKind.Bound), 
			ScBindWrite.Taken => (ok: false, kind: SocialClubGateKind.Taken), 
			ScBindWrite.MissingAccount => (ok: false, kind: SocialClubGateKind.MissingAccount), 
			ScBindWrite.WriteFailed => (ok: false, kind: SocialClubGateKind.WriteFailed), 
			_ => (ok: false, kind: SocialClubGateKind.InvalidLive), 
		};
	}

	public static string FailMessage(SocialClubGateKind kind, string? holderLogin = null, long holderAccountId = 0L)
	{
		switch (kind)
		{
		case SocialClubGateKind.Taken:
			if (!string.IsNullOrWhiteSpace(holderLogin) || holderAccountId > 0)
			{
				return SocialClubOwnership.FormatTakenMessage(holderLogin, holderAccountId);
			}
			return "Этот Social Club уже привязан к другому аккаунту.";
		case SocialClubGateKind.InvalidLive:
			return "Не удалось получить Social Club. Перезапустите лаунчер.";
		case SocialClubGateKind.Mismatch:
			return "Social Club не совпадает с привязанным. Подтвердите смену SC кодом на почту аккаунта или обратитесь в поддержку.";
		case SocialClubGateKind.Unbound:
			return "К аккаунту не привязан Social Club. Подтвердите почту для привязки.";
		case SocialClubGateKind.Unavailable:
			return "Сессия входа повреждена. Войдите заново.";
		case SocialClubGateKind.MissingAccount:
			return "Аккаунт на сервере не найден. Войдите заново.";
		case SocialClubGateKind.WriteFailed:
			return "Не удалось записать Social Club. Нажмите Подтвердить ещё раз.";
		default:
			return $"Ошибка проверки Social Club ({kind}).";
		}
	}

	public static async Task<string> FailMessageAsync(ServerBD db, SocialClubGateKind kind, string? liveSc = null, long exceptMainAccountId = 0L)
	{
		if (kind == SocialClubGateKind.Taken)
		{
			return await SocialClubOwnership.BuildTakenMessageAsync(db, liveSc, exceptMainAccountId).ConfigureAwait(continueOnCapturedContext: false);
		}
		return FailMessage(kind, null, 0L);
	}

	public static AutorizationEnum ToAutorizationEnum(SocialClubGateKind kind)
	{
		switch (kind)
		{
		case SocialClubGateKind.InvalidLive:
			return AutorizationEnum.SclubInvalid;
		case SocialClubGateKind.Taken:
			return AutorizationEnum.SclubTaken;
		case SocialClubGateKind.Mismatch:
			return AutorizationEnum.SclubError;
		case SocialClubGateKind.Unbound:
			return AutorizationEnum.NeedsGate;
		case SocialClubGateKind.MissingAccount:
		case SocialClubGateKind.WriteFailed:
			return AutorizationEnum.Error;
		case SocialClubGateKind.Unavailable:
			return AutorizationEnum.LoadingError;
		default:
			return AutorizationEnum.Authorized;
		}
	}
}
