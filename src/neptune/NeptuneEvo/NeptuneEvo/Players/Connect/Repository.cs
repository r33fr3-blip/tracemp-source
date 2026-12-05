using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Accounts.Email.Registration;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Players.Session.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Connect;

internal class Repository
{
	private static readonly nLog Log = new nLog("Players.Connect.Repository");

	public static async Task<bool> TrySendHardBanOnConnect(ExtPlayer player, string serial, string socialclub)
	{
		_ = 1;
		try
		{
			if (player == null)
			{
				return false;
			}
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				Banneds banneds = await Ban.FindActiveHardBanForConnectAsync(db, serial, socialclub);
				if (banneds == null)
				{
					result = false;
				}
				else
				{
					player.setHardBan(banneds);
					result = true;
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("TrySendHardBanOnConnect Exception: " + ex.ToString());
			return false;
		}
	}

	public static async Task OnPlayerConnected(ExtPlayer player, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				player.setKick("Сессия не найдена. Перезайдите.");
				return;
			}
			using (sessionData.ConnectFlow?.EnterScope())
			{
				sessionData.ConnectFlow?.EnsureActive(cancellationToken);
				sessionData.ConnectFlow?.Stage("ban_checks");
				string playerSerial = sessionData.RealHWID;
				string socialClubName = sessionData.SocialClubName;
				string realSocialClub = sessionData.RealSocialClub;
				string playerAddress = sessionData.Address;
				if (DeviceIdentity.IsDeviceLockEnabled())
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (player != null && player.IsSessionData())
							{
								DeviceIdentity.RequestDevice(player, sessionData);
							}
						}
						catch
						{
						}
					}, "OnPlayerConnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\Repository.cs", 75);
				}
				await using ServerBD db = ServerDb.OpenMain();
				Banneds banneds = await Ban.FindActiveHardBanForConnectAsync(db, playerSerial, realSocialClub);
				sessionData.ConnectFlow?.EnsureActive(cancellationToken);
				if (banneds != null)
				{
					player.setHardBan(banneds);
					return;
				}
				sessionData.ConnectFlow?.Stage("ip_checks");
				BannedIps ipBan = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.BannedIps.Where((BannedIps b) => b.Ip == playerAddress && b.Until > ServerTime.NowMsk), cancellationToken);
				sessionData.ConnectFlow?.EnsureActive(cancellationToken);
				if (ipBan != null)
				{
					bool flag = await LinqToDBAsyncCompatibility.AnyAsync(db.IpWhitelist, (IpWhitelists w) => w.Ip == playerAddress, cancellationToken);
					sessionData.ConnectFlow?.EnsureActive(cancellationToken);
					if (!flag)
					{
						sessionData.PendingIpBanUntil = ipBan.Until;
						sessionData.PendingIpBanSourceBannedId = ipBan.IdBanned;
					}
				}
				sessionData.ConnectFlow?.Stage("device_check");
				await DeviceIdentity.WaitForDeviceAsync(player, sessionData, cancellationToken);
				if (cancellationToken.IsCancellationRequested || player == null || !player.IsSessionData() || !sessionData.IsConnect)
				{
					return;
				}
				sessionData.ConnectFlow?.Stage("session_lookup");
				SessionEnum sessionEnum = await NeptuneEvo.Players.Session.Repository.GetSession(db, player, cancellationToken);
				sessionData.ConnectFlow?.EnsureActive(cancellationToken);
				switch (sessionEnum)
				{
				case SessionEnum.Error:
				case SessionEnum.NoAccount:
				{
					Task<global::Database.Accounts> task = SocialClubBind.FindBySessionAsync(db, realSocialClub ?? "", socialClubName);
					if (task == null)
					{
						sessionData.ConnectFlow?.Fail("account_lookup_invalid", "Не удалось проверить аккаунт. Переподключитесь.");
						return;
					}
					sessionData.ConnectFlow?.Stage("account_lookup");
					global::Database.Accounts account = await task;
					sessionData.ConnectFlow?.EnsureActive(cancellationToken);
					if (account == null)
					{
						break;
					}
					string banSc = account.Socialclub ?? "";
					Banneds banneds2 = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Banned
						where (v.AccountId ?? 0) == account.Id || (!string.IsNullOrEmpty(banSc) && v.Socialclub == banSc)
						where v.Until > ServerTime.NowMsk
						where v.Ishard > 0
						select v, cancellationToken);
					sessionData.ConnectFlow?.EnsureActive(cancellationToken);
					if (banneds2 != null && Ban.MatchesConnectIdentity(banneds2, playerSerial, realSocialClub, account.Id))
					{
						player.setHardBan(banneds2);
						return;
					}
					if (banneds2 != null)
					{
						Log.Write($"Skip account hardban near-miss account={account.Id} banId={banneds2.Id} banSc={banneds2.Socialclub} liveSc={realSocialClub}", nLog.Type.Warn);
					}
					long identityId = LocalAccountLink.TraceIdOrZero(account);
					IdentityAccountSnapshot identityAccountSnapshot = null;
					if (identityId > 0)
					{
						sessionData.ConnectFlow?.Stage("identity_lookup");
						identityAccountSnapshot = await IdentityClient.GetAccountAsync(identityId);
						sessionData.ConnectFlow?.EnsureActive(cancellationToken);
						if (identityAccountSnapshot == null)
						{
							sessionData.ConnectFlow?.Fail("identity_unavailable", "Сервис аккаунтов временно недоступен. Переподключитесь через минуту.");
							return;
						}
					}
					sessionData.Name = identityAccountSnapshot?.Login ?? sessionData.Name;
					sessionData.AuntificationData = new AuntificationData
					{
						Login = (identityAccountSnapshot?.Login ?? ""),
						IdentityId = identityId,
						Email = "",
						IsCreateAccount = true
					};
					break;
				}
				case SessionEnum.Ban:
					return;
				}
				Main.TryUpdatePlayersAtOnce(Main.PlayerIdToEntity.Count);
				sessionData.ConnectFlow?.EnsureActive(cancellationToken);
				sessionData.ConnectFlow?.Stage("queue_admission");
				if (!NeptuneEvo.Players.Queue.Repository.AddQueue(player))
				{
					await PlayerToAuntidication(player);
				}
				else
				{
					sessionData.ConnectFlow?.Handoff("player_queue");
				}
			}
		}
		catch (OperationCanceledException)
		{
			player?.SessionData?.ConnectFlow?.Stage("cancelled");
		}
		catch (Exception ex2)
		{
			Log.Write("Event_OnPlayerConnected Exception: " + ex2.ToString());
			if (!(player != null) || !player.IsSessionData())
			{
				return;
			}
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2 != null && sessionData2.IsConnect)
			{
				if (sessionData2.ConnectFlow != null)
				{
					sessionData2.ConnectFlow.Fail("exception", "Не удалось начать вход. Перезайдите.");
				}
				else
				{
					player.setKick("Не удалось начать вход. Перезайдите.");
				}
			}
		}
	}

	public static async Task PlayerToAuntidication(ExtPlayer player)
	{
		try
		{
			await PrepareAuthorization(player).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception arg)
		{
			Log.Write($"PrepareAuthorization Exception: {arg}");
			player?.SessionData?.ConnectFlow?.Fail("authorization_exception", "Не удалось подготовить вход. Перезайдите.");
		}
	}

	private static async Task PrepareAuthorization(ExtPlayer player)
	{
		if (player == null || player.IsAccountData())
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Log.Write("PlayerToAuntidication error: sessionData is null.");
			player.setKick("Сессия не найдена. Перезайдите.");
		}
		else
		{
			if ((sessionData.ConnectFlow?.Failed ?? false) || sessionData.LifecycleToken.IsCancellationRequested)
			{
				return;
			}
			sessionData.ConnectFlow?.BeginAuthorization();
			using (sessionData.ConnectFlow?.EnterScope())
			{
				sessionData.ConnectFlow?.EnsureActive();
				AuntificationData auntificationData = sessionData.AuntificationData;
				Log.Write(sessionData.Name + " (" + sessionData.SocialClubName + " | " + sessionData.RealSocialClub + ") joining the server.");
				if (auntificationData == null)
				{
					Log.Write("PlayerToAuntidication error: AuntificationData is null (" + sessionData.Name + " | " + sessionData.SocialClubName + " | " + sessionData.RealSocialClub + ").");
					player.setKick("Не удалось начать вход. Перезайдите.");
					return;
				}
				if (auntificationData.IsBlockAuth)
				{
					sessionData.ConnectFlow?.Handoff("auth_blocked");
					return;
				}
				if (!WhiteList.Check(player, auntificationData.Login))
				{
					sessionData.ConnectFlow?.Handoff("whitelist_denied");
					return;
				}
				auntificationData.IsBlockAuth = false;
				if (sessionData.IsSession)
				{
					sessionData.ConnectFlow?.Stage("session_autologin");
					AutorizationEnum autorizationEnum = await NeptuneEvo.Accounts.Autorization.Repository.AutorizationAccount(player, auntificationData.Login, null, fromSession: true);
					ConnectFlow.EnsureCurrentActive();
					if (player.IsAccountData() || autorizationEnum == AutorizationEnum.NeedsTotp || autorizationEnum == AutorizationEnum.NeedsGate)
					{
						if (autorizationEnum == AutorizationEnum.NeedsTotp || autorizationEnum == AutorizationEnum.NeedsGate)
						{
							ArmAuthorizationTimeout(player);
						}
						sessionData.ConnectFlow?.Handoff("autologin_or_gate");
						return;
					}
				}
				if (!player.IsAccountData())
				{
					sessionData.ConnectFlow?.Stage("pending_registration");
					bool flag = await NeptuneEvo.Accounts.Email.Registration.Repository.TryFinalizePendingOnConnectAsync(player);
					ConnectFlow.EnsureCurrentActive();
					if (flag)
					{
						sessionData.ConnectFlow?.Handoff("registration_handoff");
						return;
					}
				}
				sessionData.ConnectFlow?.EnsureActive();
				sessionData.ConnectFlow?.Stage("login_ui_queued");
				int generation = sessionData.SessionGeneration;
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(sessionData.Value, generation, out ExtPlayer player2))
					{
						NeptuneEvo.Accounts.Autorization.Repository.OpenLoginUi(player2);
					}
				}, "PrepareAuthorization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\Repository.cs", 324);
				ArmAuthorizationTimeout(player);
			}
		}
	}

	public static void ArmAuthorizationTimeout(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.TimersData == null)
		{
			return;
		}
		if (!string.IsNullOrEmpty(sessionData.TimersData.AutoDCTimer))
		{
			Timers.Stop(sessionData.TimersData.AutoDCTimer);
			sessionData.TimersData.AutoDCTimer = null;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		sessionData.TimersData.AutoDCTimer = Timers.StartOnce(600000, () =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
			{
				SessionData sessionData2 = player2.GetSessionData();
				if (sessionData2?.TimersData != null)
				{
					sessionData2.TimersData.AutoDCTimer = null;
					if (!player2.IsAccountData())
					{
						if (!IdentityClient.IsAvailable)
						{
							Log.Write($"AuthorizationTimeout deferred: identity down id={player2.Value}");
							ArmAuthorizationTimeout(player2);
						}
						else
						{
							string arg = sessionData2.AuntificationData?.Login ?? "N/A";
							string arg2 = sessionData2.SocialClubName ?? "N/A";
							Log.Write($"AuthorizationTimeout plaque: id={player2.Value} login={arg} sc={arg2}");
							if (!player2.IsAccountData())
							{
								player2.ShowKickPlaque(LangFunc.GetText(LangType.Ru, DataName.AuthorizationTimeout));
							}
						}
					}
				}
			}
		}, isnapitask: true, "ArmAuthorizationTimeout", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Connect\\Repository.cs", 346);
	}
}
