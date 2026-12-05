using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Email.Models;
using NeptuneEvo.Accounts.LoadCharacter;
using NeptuneEvo.Accounts.Registration;
using NeptuneEvo.Accounts.Registration.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Email.Registration;

public class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Email.Registration.Repository");

	private static Dictionary<int, DateTime> LastEmailSentTime = new Dictionary<int, DateTime>();

	private const int EmailCooldownSeconds = 60;

	public static async Task<RegistrationEnum> Verification(ExtPlayer player, string login, string password, string email, string promo)
	{
		bool emailDispatched = false;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
			}
			if (player.IsAccountData())
			{
				await NeptuneEvo.Accounts.Autorization.Repository.TryAbandonPreSpawnAuthAsync(player, openLogin: false);
				if (player.IsAccountData())
				{
					return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.LoadingError, "Вы уже зарегистрированы (" + player.GetLogin() + "). Если меню зависло — перезайдите на сервер.");
				}
			}
			if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(email))
			{
				return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.DataError, "Заполните все обязательные поля!");
			}
			PasswordValidationCode passwordValidationCode = PasswordValidator.Validate(password, login);
			if (passwordValidationCode != PasswordValidationCode.Valid)
			{
				return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.DataError, PasswordValidator.FormatMessage(passwordValidationCode));
			}
			EmailValidationCode emailValidationCode = EmailValidator.Validate(email, out string canonical);
			if (emailValidationCode != EmailValidationCode.Valid)
			{
				return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.DataError, NeptuneEvo.Accounts.Registration.Repository.DescribeEmailValidation(emailValidationCode, canonical));
			}
			promo = promo.ToLower();
			login = login.ToLower();
			email = canonical;
			EmailVerification activePending = await NeptuneEvo.Accounts.Email.Repository.FindActiveForSocialclubAsync(sessionData.RealSocialClub ?? "");
			if (activePending == null && sessionData.AuntificationData.RegistrationEmailConfirmed && !string.IsNullOrEmpty(sessionData.AuntificationData.RegistrationVerifyHash))
			{
				activePending = NeptuneEvo.Accounts.Email.Repository.TryPendingFromSession(sessionData, sessionData.AuntificationData.RegistrationVerifyHash, "", email, sessionData.RealSocialClub, sessionData.AuntificationData.RegistrationVerifyExpires);
			}
			if ((activePending?.EmailConfirmed ?? false) && string.Equals(activePending.Login, login, StringComparison.OrdinalIgnoreCase) && string.Equals(activePending.Email, email, StringComparison.OrdinalIgnoreCase))
			{
				sessionData.AuntificationData.RegistrationBusy = false;
				RegistrationEnum finResult = await NeptuneEvo.Accounts.Registration.Repository.FinalizePendingAsync(player, activePending, password);
				if (finResult == RegistrationEnum.Registered)
				{
					await NeptuneEvo.Accounts.Email.Repository.DeletePendingAsync(activePending.Hash);
				}
				return finResult;
			}
			if (sessionData.AuntificationData.RegistrationBusy)
			{
				return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.LoadingError, "Регистрация уже выполняется. Дождитесь ответа сервера.");
			}
			sessionData.AuntificationData.RegistrationBusy = true;
			try
			{
				if (sessionData.RealHWID.Equals("NONE") || !SocialClubBind.IsLiveIdValid(sessionData.RealSocialClub))
				{
					return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.HwidReg, "Не удалось получить Social Club. Перезапустите лаунчер и попробуйте снова.");
				}
				await IdentityClient.EnsureHealthyCachedAsync();
				if (!IdentityClient.IsAvailable)
				{
					return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.HwidReg, "Сервис авторизации временно недоступен. Попробуйте позже.");
				}
				if (login.Length > 24 || password.Length > 128 || email.Length > 254 || promo.Length > 20)
				{
					return NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.DataError, "Слишком длинные данные: логин до 24, пароль до 128, промокод до 20 символов.");
				}
				if (LastEmailSentTime.ContainsKey(player.Value))
				{
					TimeSpan timeSpan = DateTime.Now - LastEmailSentTime[player.Value];
					if (timeSpan.TotalSeconds < 60.0)
					{
						int num = (int)(60.0 - timeSpan.TotalSeconds);
						string waitMsg = $"Письмо уже отправлено. Повтор можно будет отправить через {num} сек.";
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, waitMsg, 3000);
						}, "Verification", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 125);
						return RegistrationEnum.Registered;
					}
				}
				RegistrationEnum finResult;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					if (Main.ServerNumber == 0)
					{
						goto IL_0ed8;
					}
					global::Database.Accounts existingByHwid = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Hwid == sessionData.RealHWID));
					if (existingByHwid != null)
					{
						IdentityAccountSnapshot existingIdentitySnap = null;
						try
						{
							await IdentityClient.EnsureHealthyCachedAsync();
							if (IdentityClient.IsAvailable)
							{
								long num2 = LocalAccountLink.TraceIdOrZero(existingByHwid);
								if (num2 > 0)
								{
									existingIdentitySnap = await IdentityClient.GetAccountAsync(num2);
								}
							}
						}
						catch
						{
						}
						await HwidLoginLog.UpsertAsync(sessionData.RealHWID ?? "", sessionData.Address ?? "", sessionData.SocialClubName ?? "", sessionData.RealSocialClub ?? "", existingIdentitySnap?.Email ?? "");
						DeviceTrigger.Report(player, "REG_BLOCK_HWID(" + TruncateId(sessionData.RealHWID ?? ""));
						finResult = NeptuneEvo.Accounts.Registration.Repository.FailAccountExists(player, RegistrationEnum.HwidReg, existingIdentitySnap?.Login, "На этом устройстве уже зарегистрирован аккаунт (" + (existingIdentitySnap?.Login ?? "unknown") + "). Войдите или восстановите пароль. Если почта не работает — смена почты при совпадении Social Club, иначе поддержка.");
					}
					else
					{
						var (existingDevice, deviceMatch) = await RegistrationDeviceGate.FindBlockingDeviceAsync(db, sessionData);
						if (existingDevice == null)
						{
							goto IL_0ed8;
						}
						IdentityAccountSnapshot existingIdentitySnap = null;
						try
						{
							await IdentityClient.EnsureHealthyCachedAsync();
							if (IdentityClient.IsAvailable)
							{
								long num3 = await AccountIds.ResolveIdentityByAccountAsync(existingDevice.AccountId);
								if (num3 > 0)
								{
									existingIdentitySnap = await IdentityClient.GetAccountAsync(num3);
								}
							}
						}
						catch
						{
						}
						string trigger = ((deviceMatch == RegistrationDeviceGate.MatchKind.Fingerprint) ? ("REG_BLOCK_FP(" + TruncateId(sessionData.FpHash) + ")") : ("REG_BLOCK_DEVICE_UID(" + TruncateId(sessionData.DeviceUid) + ")"));
						DeviceTrigger.Report(player, trigger);
						finResult = NeptuneEvo.Accounts.Registration.Repository.FailAccountExists(player, RegistrationEnum.DeviceReg, existingIdentitySnap?.Login, "На этом устройстве уже зарегистрирован аккаунт (" + (existingIdentitySnap?.Login ?? "unknown") + "). Войдите или восстановите пароль. Если почта не работает — смена почты при совпадении Social Club, иначе поддержка.");
					}
					goto end_IL_07f0;
					IL_0ed8:
					if (await IdentityClient.LookupAccountAsync(login, forceFresh: true) != null && (activePending == null || !string.Equals(activePending.Login, login, StringComparison.OrdinalIgnoreCase)))
					{
						finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.UserReg, "Данное имя пользователя уже занято!");
					}
					else if (await IdentityClient.LookupAccountAsync(email, forceFresh: true) != null && (activePending == null || !string.Equals(activePending.Email, email, StringComparison.OrdinalIgnoreCase)))
					{
						finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.EmailReg, "Данный email уже занят!");
					}
					else if (Main.ServerNumber != 0 && (await SocialClubOwnership.ClassifyLiveTakenAsync(db, sessionData.RealSocialClub, 0L)).Item1 == ScTakenDisposition.Alive)
					{
						ExtPlayer player2 = player;
						finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player2, RegistrationEnum.SocialReg, await SocialClubOwnership.BuildTakenMessageAsync(db, sessionData.RealSocialClub, 0L));
					}
					else
					{
						if (string.IsNullOrEmpty(promo))
						{
							goto IL_12e4;
						}
						if (Main.PromoCodes.ContainsKey(promo))
						{
							lock (Main.PromoCodes)
							{
								if (!Main.PromoCodes.TryGetValue(promo, out Main.PromoCodesData value))
								{
									finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.PromoError, "Такого промокода на данный момент не существует, введите верный или очистите поле!");
								}
								else
								{
									if (value.RewardLimit == 0L || value.RewardReceived < value.RewardLimit)
									{
										goto end_IL_11d6;
									}
									finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.PromoLimitError, "Сожалеем, но промокод превысил лимит активаций, введите другой!");
								}
								goto end_IL_07f0;
								end_IL_11d6:;
							}
							goto IL_12e4;
						}
						if (int.TryParse(promo, out var result))
						{
							finResult = (Main.ContainsUuid(result) ? NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.PromoError, "Такого промокода на данный момент не существует, введите верный или очистите поле!") : NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.ReffError, "Мы видим, что Вы ввели реф.код друга заместо промокода стримера, поэтому просим Вас сейчас оставить поле промокода пустым, а после создания персонажа найти нужное меню в телефоне."));
						}
						else
						{
							finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.PromoError, "Такого промокода на данный момент не существует, введите верный или очистите поле!");
						}
					}
					goto end_IL_07f0;
					IL_12e4:
					string value2 = await NeptuneEvo.Accounts.Email.Repository.Add(player, login, email, promo);
					if (string.IsNullOrEmpty(value2))
					{
						finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, "Не удалось сохранить запрос подтверждения почты. Попробуйте снова.");
					}
					else
					{
						MailSendResult mailSendResult = await MailApiClient.SendAsync("verify.php", new Dictionary<string, string>
						{
							["email"] = email,
							["name"] = login,
							["hash"] = value2,
							["sid"] = Main.ServerNumber.ToString()
						}).ConfigureAwait(continueOnCapturedContext: false);
						if (!mailSendResult.Ok)
						{
							finResult = NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, mailSendResult.UserMessage);
						}
						else
						{
							emailDispatched = true;
							string notifyEmail = email;
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Письмо с подтверждением отправлено на ваш email (" + notifyEmail + "). Пожалуйста, проверьте почту и подтвердите.", 60000);
								ClientEvents.client_registration_sendEmail(player);
							}, "Verification", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 263);
							try
							{
								LastEmailSentTime[player.Value] = DateTime.Now;
							}
							catch (Exception ex)
							{
								Log.Write("Verification cooldown update: " + ex.Message);
							}
							finResult = RegistrationEnum.Registered;
						}
					}
					end_IL_07f0:;
				}
				return finResult;
			}
			finally
			{
				sessionData.AuntificationData.RegistrationBusy = false;
			}
		}
		catch (Exception ex2)
		{
			Log.Write("Verification Exception: " + ex2.Message);
			return (!emailDispatched) ? NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, "Внутренняя ошибка регистрации. Повторите попытку.") : RegistrationEnum.Registered;
		}
	}

	public static void CleanupCooldowns()
	{
		DateTime now = DateTime.Now;
		foreach (int item in (from kvp in LastEmailSentTime
			where (now - kvp.Value).TotalSeconds >= 60.0
			select kvp.Key).ToList())
		{
			LastEmailSentTime.Remove(item);
		}
	}

	public static void ClearCooldown(ExtPlayer player)
	{
		if (!(player == null))
		{
			LastEmailSentTime.Remove(player.Value);
		}
	}

	public static void VerificationConfirm(string hash, string ga)
	{
		if (Trigger.SetLifecycleTask(async (CancellationToken ct) =>
		{
			await VerificationConfirmAsync(hash, ga, null);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "VerificationConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 316) == TaskQueueAdmitResult.Rejected)
		{
			Log.Write("VerificationConfirm rejected by lifecycle lane", nLog.Type.Warn);
		}
	}

	public static async Task VerificationConfirmAsync(string hash, string ga, Verifyconfirms? verifyRow, ExtPlayer? playerHint = null)
	{
		if (string.IsNullOrWhiteSpace(hash) || hash.Length != 128)
		{
			return;
		}
		ExtPlayer player = NeptuneEvo.Accounts.Email.Repository.LiveRegistrationPlayer(playerHint) ?? NeptuneEvo.Accounts.Email.Repository.ResolvePendingPlayer(hash);
		EmailVerification pending = ((verifyRow == null) ? (await NeptuneEvo.Accounts.Email.Repository.ConfirmEmailAsync(hash, ga)) : (await NeptuneEvo.Accounts.Email.Repository.ConfirmEmailFromVerifyAsync(hash, ga, verifyRow.Email, verifyRow.Socialclub, verifyRow.Data, verifyRow.Type)));
		string email = pending?.Email ?? verifyRow?.Email ?? "";
		string socialclub = pending?.Socialclub ?? verifyRow?.Socialclub ?? "";
		if (player == null)
		{
			player = NeptuneEvo.Accounts.Email.Repository.FindOnlinePlayerForRegistration(hash, socialclub, email);
		}
		else
		{
			player = NeptuneEvo.Accounts.Email.Repository.LiveRegistrationPlayer(player);
		}
		if (pending == null && player != null)
		{
			NeptuneEvo.Accounts.Email.Repository.PrepSessionForConfirmHash(player, hash, verifyRow);
			pending = NeptuneEvo.Accounts.Email.Repository.TryPendingFromSession(player.GetSessionData(), hash, ga, verifyRow?.Email, verifyRow?.Socialclub, verifyRow?.Data);
		}
		if (pending == null)
		{
			if (player != null)
			{
				NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, "Не удалось найти запрос подтверждения. Нажмите «Отправить письмо снова».");
			}
			return;
		}
		pending.EmailConfirmed = true;
		if (player == null || !player.IsSessionData())
		{
			return;
		}
		NeptuneEvo.Accounts.Email.Repository.BindRegistrationSession(player, pending);
		if (player.IsAccountData())
		{
			string accountLogin = player.GetLogin();
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Почта подтверждена. Загружаем персонажа.", 5000);
			Trigger.SetMainTask(() =>
			{
				if (!string.IsNullOrEmpty(accountLogin) && WhiteList.Check(player, accountLogin))
				{
					NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, DateTime.Now, isReg: true);
				}
			}, "VerificationConfirmAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 386);
			await NeptuneEvo.Accounts.Email.Repository.DeletePendingAsync(pending.Hash);
			NeptuneEvo.Accounts.Email.Repository.ClearRegistrationSession(player);
			return;
		}
		if (pending.IdentityAccountId > 0)
		{
			try
			{
				if (await NeptuneEvo.Accounts.Registration.Repository.FinalizePendingAsync(player, pending) == RegistrationEnum.Registered)
				{
					await NeptuneEvo.Accounts.Email.Repository.DeletePendingAsync(pending.Hash);
					NeptuneEvo.Accounts.Email.Repository.ClearRegistrationSession(player);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Почта подтверждена. Загружаем персонажа.", 5000);
					Trigger.SetMainTask(() =>
					{
						if (player.IsAccountData())
						{
							string login = player.GetLogin();
							if (!string.IsNullOrEmpty(login) && WhiteList.Check(player, login))
							{
								NeptuneEvo.Accounts.LoadCharacter.Repository.Schedule(player, DateTime.Now, isReg: true);
							}
						}
					}, "VerificationConfirmAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 407);
				}
				return;
			}
			catch (Exception)
			{
				NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, "Внутренняя ошибка регистрации. Повторите попытку.");
				return;
			}
		}
		Trigger.SetMainTask(() =>
		{
			ClientEvents.client_registration_emailConfirmed(player);
		}, "VerificationConfirmAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Repository.cs", 424);
	}

	public static async Task<bool> TryFinalizePendingOnConnectAsync(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.IsAccountData())
		{
			return false;
		}
		EmailVerification pending = await NeptuneEvo.Accounts.Email.Repository.FindConfirmedForConnectAsync(sessionData.RealSocialClub ?? "", sessionData.DeviceUid);
		if (pending == null && sessionData.AuntificationData.RegistrationEmailConfirmed && !string.IsNullOrEmpty(sessionData.AuntificationData.RegistrationVerifyHash))
		{
			pending = NeptuneEvo.Accounts.Email.Repository.TryPendingFromSession(sessionData, sessionData.AuntificationData.RegistrationVerifyHash, "", sessionData.AuntificationData.Email, sessionData.RealSocialClub, sessionData.AuntificationData.RegistrationVerifyExpires);
		}
		if (pending == null)
		{
			return false;
		}
		NeptuneEvo.Accounts.Email.Repository.BindRegistrationSession(player, pending);
		if (pending.IdentityAccountId <= 0)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Почта подтверждена. Введите данные ещё раз, чтобы закончить регистрацию.", 6000);
			return false;
		}
		try
		{
			if (await NeptuneEvo.Accounts.Registration.Repository.FinalizePendingAsync(player, pending) != RegistrationEnum.Registered)
			{
				return false;
			}
			await NeptuneEvo.Accounts.Email.Repository.DeletePendingAsync(pending.Hash);
			NeptuneEvo.Accounts.Email.Repository.ClearRegistrationSession(player);
			return true;
		}
		catch
		{
			NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.Error, "Внутренняя ошибка регистрации. Повторите попытку.");
			return false;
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
