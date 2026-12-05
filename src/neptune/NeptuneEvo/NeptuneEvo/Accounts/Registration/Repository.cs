using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Email;
using NeptuneEvo.Accounts.Email.Models;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Accounts.Registration.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Registration;

internal class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Registration.Repository");

	public static void MessageError(ExtPlayer player, string message)
	{
		Trigger.SetMainTask(() =>
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 5000);
		}, "MessageError", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 34);
	}

	public static RegistrationEnum Fail(ExtPlayer player, RegistrationEnum code, string message)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.AuntificationData.RegistrationBusy = false;
		}
		if (!string.IsNullOrEmpty(message))
		{
			MessageError(player, message);
		}
		string errorText = message ?? "";
		Trigger.SetMainTask(() =>
		{
			ClientEvents.client_registration_error(player, errorText);
		}, "Fail", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 46);
		return code;
	}

	public static RegistrationEnum FailAccountExists(ExtPlayer player, RegistrationEnum code, string? existingLogin, string message)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.AuntificationData.RegistrationBusy = false;
		}
		string login = existingLogin?.Trim();
		if (string.IsNullOrEmpty(login) || string.Equals(login, "unknown", StringComparison.OrdinalIgnoreCase))
		{
			return Fail(player, code, message);
		}
		if (!string.IsNullOrEmpty(message))
		{
			MessageError(player, message);
		}
		Trigger.SetMainTask(() =>
		{
			ClientEvents.client_registration_accountExists(player, login);
		}, "FailAccountExists", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 62);
		return code;
	}

	public static string DescribeIdentityRegisterFail(IdentityRegisterResult reg)
	{
		string text = ((!string.IsNullOrWhiteSpace(reg.Conflict)) ? reg.Conflict : (reg.Error ?? "unknown"));
		text = text.Trim();
		switch (text.ToLowerInvariant())
		{
		case "login_taken":
			return "Данное имя пользователя уже занято!";
		case "email_taken":
			return "Данный email уже занят!";
		case "conflict":
			return "Логин или email уже заняты.";
		case "unavailable":
		case "serviceunavailable":
		case "internalservererror":
			return "Сервис авторизации временно недоступен. Попробуйте позже.";
		case "unauthorized":
			return "Сервер не смог подключиться к сервису авторизации.";
		case "invalid":
		case "badrequest":
			return "Сервис авторизации отклонил данные регистрации (логин, почта или пароль).";
		case "parse":
			return "Сервис авторизации вернул некорректный ответ.";
		default:
			return "Регистрация отклонена сервисом авторизации (" + text + ").";
		}
	}

	public static string DescribeEmailValidation(EmailValidationCode code, string canonicalEmail)
	{
		return code switch
		{
			EmailValidationCode.InvalidFormat => "Некорректный формат email!", 
			EmailValidationCode.DomainNotAllowed => "Разрешены только адреса указанных почтовых сервисов (Gmail, Mail.ru, Yandex и др.)!", 
			EmailValidationCode.MustMatchCanonical => EmailValidator.FormatMustMatchCanonicalMessage(canonicalEmail), 
			_ => "Ошибка в заполнении email.", 
		};
	}

	private static async Task RollbackAppliedAccount(ExtPlayer player, AccountData accountData, SessionData sourceSession)
	{
		using CancellationTokenSource budget = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!(player == null) && player.Exists && sourceSession.IsConnect && Main.PlayerIdToEntity.TryGetValue(player.Value, out ExtPlayer value) && (object)value == player && player.ClearAccountData(accountData, sourceSession))
			{
				string login = accountData.Login;
				if (!string.IsNullOrEmpty(login))
				{
					string key = login.ToLower();
					Main.LoginToEmail.TryRemove(key, out string _);
					Main.Usernames.TryRemove(key, out List<int> _);
				}
			}
		}, budget.Token, "RollbackAppliedAccount", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 113).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<RegistrationEnum> FinalizePendingAsync(ExtPlayer player, EmailVerification pending, string password = "")
	{
		return await Register(player, pending.Login, password ?? "", pending.Email, pending.Promo ?? "", pending.Ga ?? "", pending.IdentityAccountId);
	}

	public static async Task<RegistrationEnum> Register(ExtPlayer player, string login, string pass_, string email, string promo_, string ga, long preIdentityId = 0L)
	{
		AccountData appliedAccount = null;
		SessionData appliedSession = null;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return Fail(player, RegistrationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
			}
			int sessionGeneration = sessionData.SessionGeneration;
			if (player.IsAccountData())
			{
				await NeptuneEvo.Accounts.Autorization.Repository.TryAbandonPreSpawnAuthAsync(player, openLogin: false);
				if (player.IsAccountData())
				{
					return Fail(player, RegistrationEnum.LoadingError, "Вы уже зарегистрированы (" + player.GetLogin() + "). Если меню зависло — перезайдите на сервер.");
				}
			}
			if (sessionData.AuntificationData.RegistrationBusy)
			{
				return Fail(player, RegistrationEnum.LoadingError, "Регистрация уже выполняется. Дождитесь ответа сервера.");
			}
			sessionData.AuntificationData.RegistrationBusy = true;
			try
			{
				if (sessionData.RealHWID.Equals("NONE") || !SocialClubBind.IsLiveIdValid(sessionData.RealSocialClub))
				{
					Log.Write("Register blocked: hwid=" + TruncateId(sessionData.RealHWID) + " sc=" + TruncateId(sessionData.RealSocialClub));
					return Fail(player, RegistrationEnum.HwidReg, "Не удалось получить Social Club. Перезапустите лаунчер и попробуйте снова.");
				}
				if (login.Length < 1 || email.Length < 1)
				{
					return Fail(player, RegistrationEnum.DataError, "Заполните все обязательные поля!");
				}
				if (preIdentityId <= 0)
				{
					if (pass_.Length < 1)
					{
						return Fail(player, RegistrationEnum.DataError, "Заполните все обязательные поля!");
					}
					PasswordValidationCode passwordValidationCode = PasswordValidator.Validate(pass_, login);
					if (passwordValidationCode != PasswordValidationCode.Valid)
					{
						return Fail(player, RegistrationEnum.DataError, PasswordValidator.FormatMessage(passwordValidationCode));
					}
				}
				EmailValidationCode emailValidationCode = EmailValidator.Validate(email, out string canonical);
				if (emailValidationCode != EmailValidationCode.Valid)
				{
					return Fail(player, RegistrationEnum.DataError, DescribeEmailValidation(emailValidationCode, canonical));
				}
				login = login.ToLower();
				email = canonical;
				RegistrationEnum result;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					if (Main.ServerNumber == 0)
					{
						goto IL_0b33;
					}
					global::Database.Accounts existingByHwid = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Hwid == sessionData.RealHWID));
					if (existingByHwid != null)
					{
						IdentityAccountSnapshot existingIdentity = null;
						try
						{
							await IdentityClient.EnsureHealthyCachedAsync();
							if (IdentityClient.IsAvailable)
							{
								long num = LocalAccountLink.TraceIdOrZero(existingByHwid);
								if (num > 0)
								{
									existingIdentity = await IdentityClient.GetAccountAsync(num);
								}
							}
						}
						catch
						{
						}
						await HwidLoginLog.UpsertAsync(sessionData.RealHWID ?? "", sessionData.Address ?? "", sessionData.SocialClubName ?? "", sessionData.RealSocialClub ?? "", existingIdentity?.Email ?? "");
						DeviceTrigger.Report(player, "REG_BLOCK_HWID(" + TruncateId(sessionData.RealHWID ?? ""));
						result = FailAccountExists(player, RegistrationEnum.HwidReg, existingIdentity?.Login, "На этом устройстве уже зарегистрирован аккаунт (" + (existingIdentity?.Login ?? "unknown") + "). Войдите или восстановите пароль. Если почта не работает — смена почты при совпадении Social Club, иначе поддержка.");
					}
					else
					{
						var (existingDevice, deviceMatch) = await RegistrationDeviceGate.FindBlockingDeviceAsync(db, sessionData);
						if (existingDevice == null)
						{
							goto IL_0b33;
						}
						IdentityAccountSnapshot existingIdentity = null;
						try
						{
							await IdentityClient.EnsureHealthyCachedAsync();
							if (IdentityClient.IsAvailable)
							{
								long num2 = await AccountIds.ResolveIdentityByAccountAsync(existingDevice.AccountId);
								if (num2 > 0)
								{
									existingIdentity = await IdentityClient.GetAccountAsync(num2);
								}
							}
						}
						catch
						{
						}
						string trigger = ((deviceMatch == RegistrationDeviceGate.MatchKind.Fingerprint) ? ("REG_BLOCK_FP(" + TruncateId(sessionData.FpHash) + ")") : ("REG_BLOCK_DEVICE_UID(" + TruncateId(sessionData.DeviceUid) + ")"));
						DeviceTrigger.Report(player, trigger);
						result = FailAccountExists(player, RegistrationEnum.DeviceReg, existingIdentity?.Login, "На этом устройстве уже зарегистрирован аккаунт (" + (existingIdentity?.Login ?? "unknown") + "). Войдите или восстановите пароль. Если почта не работает — смена почты при совпадении Social Club, иначе поддержка.");
					}
					goto end_IL_049a;
					IL_17c0:
					long identityAccountId;
					int referralId;
					AccountData accountData = new AccountData
					{
						Login = login,
						IdentityId = identityAccountId,
						AccountId = 0L,
						Email = email,
						EmailHealthOk = EmailHealth.IsPolicyCompliant(email),
						PromoCodes = new List<string>(),
						BonusCodes = new List<string>(),
						Chars = new List<int> { -1, -1, -2 },
						HWID = sessionData.RealHWID,
						IP = sessionData.Address,
						SocialClub = SocialClubField.ForAccounts(sessionData.RealSocialClub),
						SocialClubName = SocialClubField.ForScName(sessionData.SocialClubName ?? ""),
						Ga = ga,
						RefferalId = referralId
					};
					accountData.TraceCoins = 0;
					accountData.RubleCoins = 0;
					accountData.StarterTcClaimed = false;
					accountData.PromoCodes.Add(promo_);
					global::Database.Accounts linked;
					IdentityAccountSnapshot regAccount;
					bool identityIsDraft;
					try
					{
						linked = await LocalAccountLink.EnsureAsync(db, regAccount, accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", accountData.SocialClubName ?? "");
						if (linked == null)
						{
							throw new Exception("LocalAccountLink.EnsureAsync returned null");
						}
						accountData.AccountId = linked.Id;
						accountData.IdentityId = identityAccountId;
						if (!SocialClubBind.IsLiveIdValid(sessionData.RealSocialClub))
						{
							goto IL_1ed4;
						}
						var (flag, scKind) = await SocialClubGate.BindOnRegistrationAsync(db, linked.Id, linked.Socialclub, sessionData.RealSocialClub, sessionData.SocialClubName, linked.SocialclubName);
						if (flag)
						{
							linked = (await LocalAccountLink.FindByIdAsync(db, linked.Id)) ?? linked;
							if (!string.IsNullOrEmpty(linked.Socialclub))
							{
								accountData.SocialClub = linked.Socialclub;
							}
							if (!string.IsNullOrEmpty(linked.SocialclubName))
							{
								accountData.SocialClubName = linked.SocialclubName;
							}
							goto IL_1ed4;
						}
						if (identityIsDraft)
						{
							await IdentityClient.AbandonAccountAsync(identityAccountId);
							try
							{
								await db.Accounts.Where((global::Database.Accounts a) => a.Id == linked.Id).DeleteAsync();
							}
							catch
							{
							}
						}
						string message = await SocialClubGate.FailMessageAsync(db, scKind, sessionData.RealSocialClub, linked.Id);
						result = ((scKind != SocialClubGateKind.Taken) ? Fail(player, RegistrationEnum.HwidReg, message) : Fail(player, RegistrationEnum.SocialReg, message));
						goto end_IL_049a;
						IL_1ed4:
						if (referralId != 0 || (accountData.PromoCodes != null && accountData.PromoCodes.Count > 0))
						{
							await db.Accounts.Where((global::Database.Accounts a) => a.Id == linked.Id).Set((global::Database.Accounts a) => a.RefferalId, referralId).Set((global::Database.Accounts a) => a.Promocodes, AccountJsonCodec.SerializeStringList(accountData.PromoCodes))
								.Set((global::Database.Accounts a) => a.Ga, AccountJsonCodec.NullIfEmpty(ga))
								.UpdateAsync();
						}
					}
					catch (Exception ex)
					{
						Log.Write("Register MainDB ensure failed: " + ex.Message);
						if (identityIsDraft)
						{
							await IdentityClient.AbandonAccountAsync(identityAccountId);
						}
						result = Fail(player, RegistrationEnum.Error, "Не удалось создать аккаунт на этом сервере (ошибка базы). Попробуйте снова.");
						goto end_IL_049a;
					}
					if (sessionData.DeviceReceived && DeviceIdentity.ValidateUid(sessionData.DeviceUid))
					{
						await DeviceGate.EnrollTrustedAsync(db, sessionData, linked.Id);
					}
					string promoToBump;
					if (!(await Trigger.RunOnMainThreadAsync(() =>
					{
						if (player == null || !player.Exists || player.SessionData != sessionData || sessionData.SessionGeneration != sessionGeneration || !player.SetAccountData(accountData, sessionData))
						{
							return false;
						}
						Main.LoginToEmail[accountData.Login.ToLower()] = accountData.Email ?? "";
						Main.Usernames[accountData.Login.ToLower()] = accountData.Chars;
						return true;
					}, "Register", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 484)))
					{
						Log.Write("Register blocked: apply account on player failed");
						result = Fail(player, RegistrationEnum.LoadingError, "Вход временно недоступен. Повторите регистрацию позже.");
					}
					else
					{
						appliedAccount = accountData;
						appliedSession = sessionData;
						if (!string.IsNullOrEmpty(promoToBump))
						{
							try
							{
								ulong usedTimes = await PromoCodesService.IncrementUsedAsync(promoToBump);
								await PromoCodeLogger.LogActivationAsync(player, promoToBump, usedTimes);
							}
							catch (Exception ex2)
							{
								Log.Write("Register promo bump failed: " + ex2.Message);
							}
						}
						long logAccountId = linked.Id;
						string logIp = sessionData.Address ?? "";
						string logHw = sessionData.RealHWID ?? "";
						string logSc = SocialClubField.ForLoginHistory(accountData.SocialClub ?? "");
						string logDuid = sessionData.DeviceUid ?? "";
						string logFp = sessionData.FpHash ?? "";
						string logFpEnv = sessionData.FpEnvHash ?? "";
						string logScName = SocialClubField.ForScName(sessionData.SocialClubName ?? "");
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							try
							{
								await AccountLoginHistory.AppendAsync(logAccountId, logIp, logHw, logSc, logDuid, logFp, logSc, logScName, logHw, logFpEnv);
							}
							catch
							{
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Register", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 521) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Repository admit rejected");
						}
						if (await Ban.TryFinalizePendingIpBanAsync(player))
						{
							result = RegistrationEnum.Registered;
						}
						else
						{
							DateTime now = DateTime.Now;
							if (WhiteList.Check(player, accountData.Login))
							{
								NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, now, isReg: true);
								await Trigger.RunOnMainThreadAsync(() =>
								{
									Main.SetUpEverything(player);
								}, "Register", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Registration\\Repository.cs", 542).ConfigureAwait(continueOnCapturedContext: false);
							}
							result = RegistrationEnum.Registered;
						}
					}
					goto end_IL_049a;
					IL_124b:
					if (sessionData.TimersData.AutoDCTimer != null)
					{
						Timers.Stop(sessionData.TimersData.AutoDCTimer);
						sessionData.TimersData.AutoDCTimer = null;
					}
					identityAccountId = 0L;
					identityIsDraft = true;
					regAccount = null;
					await IdentityClient.EnsureHealthyCachedAsync();
					bool flag2;
					if (!IdentityClient.IsAvailable)
					{
						Log.Write("Register blocked: Identity unavailable");
						result = Fail(player, RegistrationEnum.HwidReg, "Сервис авторизации временно недоступен. Попробуйте позже.");
					}
					else
					{
						flag2 = preIdentityId <= 0;
						if (preIdentityId <= 0)
						{
							goto IL_1611;
						}
						regAccount = await IdentityClient.GetAccountAsync(preIdentityId, forceFresh: true);
						if (regAccount == null || regAccount.AccountId <= 0)
						{
							regAccount = await IdentityClient.LookupAccountAsync(login, forceFresh: true);
							if (regAccount == null || regAccount.AccountId <= 0)
							{
								regAccount = await IdentityClient.LookupAccountAsync(email, forceFresh: true);
							}
						}
						if (regAccount != null && regAccount.AccountId > 0)
						{
							identityAccountId = regAccount.AccountId;
							flag2 = false;
							goto IL_1611;
						}
						if (pass_.Length > 0)
						{
							flag2 = true;
							goto IL_1611;
						}
						Log.Write($"Register draft missing: preIdentityId={preIdentityId} login={login}");
						await NeptuneEvo.Accounts.Email.Repository.DeletePendingForCredentialsAsync(sessionData.RealSocialClub ?? "", login, email);
						result = Fail(player, RegistrationEnum.Error, "Черновик регистрации не найден. Начните регистрацию заново.");
					}
					goto end_IL_049a;
					IL_0b33:
					if (DeviceIdentity.IsDeviceLockEnabled() && sessionData.DeviceReceived && DeviceIdentity.ValidateUid(sessionData.DeviceUid) && (await LinqToDBAsyncCompatibility.ToListAsync(db.Banned.Where((Banneds b) => b.Until > ServerTime.NowMsk && b.Ishard > 0 && ((b.DeviceUid ?? "") == sessionData.DeviceUid || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && (b.DeviceUid ?? "") == sessionData.DeviceUidLegacy) || (!string.IsNullOrEmpty(sessionData.FpHash) && (b.FpHash ?? "") == sessionData.FpHash))))).FirstOrDefault((Banneds b) => DeviceIdentity.IsHardBanLinkedToSession(b.DeviceUid, b.FpHash, b.Hwid, b.Socialclub, sessionData)) != null)
					{
						DeviceTrigger.Report(player, "DEVICE_BAN_HIT_REG");
						result = Fail(player, RegistrationEnum.DeviceReg, "Регистрация с этого устройства запрещена.");
					}
					else if (Main.ServerNumber != 0 && (await SocialClubOwnership.ClassifyLiveTakenAsync(db, sessionData.RealSocialClub, 0L)).Item1 == ScTakenDisposition.Alive)
					{
						ExtPlayer player2 = player;
						result = Fail(player2, RegistrationEnum.SocialReg, await SocialClubOwnership.BuildTakenMessageAsync(db, sessionData.RealSocialClub, 0L));
					}
					else
					{
						promo_ = promo_?.ToLower() ?? "noref";
						if (string.IsNullOrEmpty(promo_))
						{
							promo_ = "noref";
						}
						referralId = 0;
						promoToBump = null;
						if (!(promo_ != "noref"))
						{
							goto IL_124b;
						}
						if (Main.PromoCodes.TryGetValue(promo_, out Main.PromoCodesData value))
						{
							lock (Main.PromoCodes)
							{
								if (!Main.PromoCodes.TryGetValue(promo_, out value))
								{
									result = Fail(player, RegistrationEnum.PromoError, "Такого промокода на данный момент не существует, введите верный или очистите поле!");
								}
								else
								{
									if (value.RewardLimit == 0L || value.RewardReceived < value.RewardLimit)
									{
										goto end_IL_1126;
									}
									result = Fail(player, RegistrationEnum.PromoLimitError, "Сожалеем, но промокод превысил лимит активаций, введите другой!");
								}
								goto end_IL_049a;
								end_IL_1126:;
							}
							promoToBump = promo_;
							goto IL_124b;
						}
						if (int.TryParse(promo_, out var result2))
						{
							if (Main.ContainsUuid(result2))
							{
								referralId = result2;
								goto IL_124b;
							}
							result = Fail(player, RegistrationEnum.ReffError, "Мы видим, что Вы ввели реф.код друга заместо промокода стримера, поэтому просим Вас сейчас оставить поле промокода пустым, а после создания персонажа найти нужное меню в телефоне.");
						}
						else
						{
							result = Fail(player, RegistrationEnum.PromoError, "Такого промокода на данный момент не существует, введите верный или очистите поле!");
						}
					}
					goto end_IL_049a;
					IL_1611:
					if (!flag2)
					{
						goto IL_17c0;
					}
					IdentityRegisterResult identityRegisterResult = await IdentityClient.RegisterOrResumeAsync(login, email, pass_);
					if (identityRegisterResult.Ok && identityRegisterResult.Account != null && identityRegisterResult.Account.AccountId > 0)
					{
						regAccount = identityRegisterResult.Account;
						identityAccountId = identityRegisterResult.Account.AccountId;
						identityIsDraft = identityRegisterResult.Draft;
						goto IL_17c0;
					}
					string message2 = DescribeIdentityRegisterFail(identityRegisterResult);
					Log.Write("Register Identity refused: conflict=" + identityRegisterResult.Conflict + " error=" + identityRegisterResult.Error);
					if (string.Equals(identityRegisterResult.Conflict, "login_taken", StringComparison.OrdinalIgnoreCase))
					{
						result = Fail(player, RegistrationEnum.UserReg, message2);
					}
					else
					{
						result = ((!string.Equals(identityRegisterResult.Conflict, "email_taken", StringComparison.OrdinalIgnoreCase) && !string.Equals(identityRegisterResult.Conflict, "conflict", StringComparison.OrdinalIgnoreCase)) ? Fail(player, RegistrationEnum.Error, message2) : Fail(player, RegistrationEnum.EmailReg, message2));
					}
					end_IL_049a:;
				}
				return result;
			}
			finally
			{
				sessionData.AuntificationData.RegistrationBusy = false;
			}
		}
		catch (Exception ex3)
		{
			Log.Write("Register Exception: " + ex3.ToString());
			if (appliedAccount != null && appliedSession != null)
			{
				try
				{
					await RollbackAppliedAccount(player, appliedAccount, appliedSession).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"Register rollback Exception: {arg}");
				}
			}
			return Fail(player, RegistrationEnum.Error, "Внутренняя ошибка регистрации. Повторите попытку.");
		}
	}

	private static string TruncateId(string? s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Length > 12)
		{
			return s.Substring(0, 12);
		}
		return s;
	}
}
