using System;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts.Registration;
using NeptuneEvo.Accounts.Registration.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Email.Registration;

public class Events : Script
{
	private static readonly Regex LoginRegex = new Regex("^[a-zA-Z0-9_]{3,20}$", RegexOptions.Compiled);

	private static readonly Regex PromoRegex = new Regex("^[a-zA-Z0-9\\-]{0,20}$", RegexOptions.Compiled);

	[CustomEvent("signup")]
	public void ClientEvent_signup(ExtPlayer player, string login_, string pass_, string email_, string promo_)
	{
		if (!InboundArgs.signupArgs.TryParse(new object[4] { login_, pass_, email_, promo_ }, out var dto, out var _))
		{
			NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.DataError, "Некорректные данные регистрации. Обновите клиент и попробуйте снова.");
			return;
		}
		login_ = dto.A0;
		pass_ = dto.A1;
		email_ = dto.A2;
		promo_ = dto.A3;
		if (NeptuneEvo.Players.Queue.Repository.List.Contains(player))
		{
			NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.LoadingError, "Вы в очереди. Дождитесь входа на сервер и повторите регистрацию.");
		}
		else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (string.IsNullOrWhiteSpace(login_) || string.IsNullOrWhiteSpace(pass_) || string.IsNullOrWhiteSpace(email_))
				{
					NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, "Заполните все обязательные поля!");
				}
				else if (!IsValidLogin(login_))
				{
					NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, "Некорректный логин! Разрешены латинские буквы, цифры и _ (3-20 символов)");
				}
				else
				{
					PasswordValidationCode passwordValidationCode = PasswordValidator.Validate(pass_, login_);
					if (passwordValidationCode != PasswordValidationCode.Valid)
					{
						NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, PasswordValidator.FormatMessage(passwordValidationCode));
					}
					else
					{
						string canonical;
						switch (EmailValidator.Validate(email_, out canonical))
						{
						case EmailValidationCode.InvalidFormat:
							NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, "Некорректный формат email!");
							break;
						case EmailValidationCode.DomainNotAllowed:
							NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, "Разрешены только адреса указанных почтовых сервисов (Gmail, Mail.ru, Yandex и др.)!");
							break;
						case EmailValidationCode.MustMatchCanonical:
							NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, EmailValidator.FormatMustMatchCanonicalMessage(canonical));
							break;
						default:
							if (!IsValidPromo(promo_))
							{
								NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.DataError, "Некорректный промокод! Разрешены латинские буквы, цифры и дефис");
							}
							else if (live.GetSessionData() == null)
							{
								NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.LoadingError, "Сессия не найдена. Перезайдите на сервер.");
							}
							else if (!Main.ServerSettings.IsEmailConfirmed)
							{
								await NeptuneEvo.Accounts.Registration.Repository.Register(live, login_, pass_, canonical, promo_, "", 0L);
							}
							else
							{
								await Repository.Verification(live, login_, pass_, canonical, promo_);
							}
							break;
						}
					}
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				NeptuneEvo.Accounts.Registration.Repository.Fail(live, RegistrationEnum.Error, "Внутренняя ошибка регистрации. Повторите попытку.");
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_signup", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Registration\\Events.cs", 42) == TaskQueueAdmitResult.Rejected)
		{
			NeptuneEvo.Accounts.Registration.Repository.Fail(player, RegistrationEnum.LoadingError, "Сервер занят. Попробуйте ещё раз.");
		}
	}

	[CustomEvent("registration_cancel")]
	public void ClientEvent_registration_cancel(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.AuntificationData.RegistrationBusy = false;
		}
		NeptuneEvo.Accounts.Email.Repository.CancelPendingForPlayer(player);
		Repository.ClearCooldown(player);
	}

	private bool IsValidLogin(string login)
	{
		return LoginRegex.IsMatch(login);
	}

	private bool IsValidPromo(string promo)
	{
		if (!string.IsNullOrEmpty(promo))
		{
			return PromoRegex.IsMatch(promo);
		}
		return true;
	}
}
