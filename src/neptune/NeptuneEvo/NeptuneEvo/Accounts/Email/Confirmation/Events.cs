using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts.Email.Confirmation.Models;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Email.Confirmation;

public class Events : Script
{
	private readonly ConcurrentDictionary<int, DateTime> _lastemailconfirmTime = new ConcurrentDictionary<int, DateTime>();

	[Command("emailconfirm")]
	public void emailconfirm(ExtPlayer player, string email)
	{
		EmailConfirm(player, email);
	}

	[CustomEvent("server.email.confirm")]
	public void EmailConfirm(ExtPlayer player, string email)
	{
		if (!InboundArgs.server_email_confirmArgs.TryParse(new object[1] { email }, out var dto, out var _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные. Повторите попытку.", 4000);
			return;
		}
		email = dto.A0;
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала войдите в аккаунт.", 4000);
			return;
		}
		DateTime now = DateTime.Now;
		TimeSpan timeSpan = TimeSpan.FromSeconds(30.0);
		if (_lastemailconfirmTime.TryGetValue(player.Id, out var value) && now - value < timeSpan)
		{
			double totalSeconds = (timeSpan - (now - value)).TotalSeconds;
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Слишком быстро! Подождите {totalSeconds:F1} сек.", 3000);
			return;
		}
		_lastemailconfirmTime[player.Id] = now;
		if (new Regex("[0-9]{8,11}[.][0-9]{8,11}", RegexOptions.IgnoreCase).IsMatch(accountData.Ga ?? ""))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже подтвердили почту!", 3000);
		}
		else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				var (emailConfirmEnum, text) = await Repository.Confirm(live, email);
				switch (emailConfirmEnum)
				{
				case EmailConfirmEnum.Error:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, text switch
					{
						"save" => "Не удалось сохранить запрос подтверждения почты. Попробуйте снова.", 
						"no_account" => "Аккаунт не привязан к сервису авторизации.", 
						"identity" => "Сервис авторизации временно недоступен. Попробуйте позже.", 
						"recipient_unavailable" => "Почтовый ящик недоступен или не существует. Проверьте адрес почты.", 
						_ => "Не удалось отправить письмо подтверждения. Повторите попытку.", 
					}, 5000);
					break;
				case EmailConfirmEnum.LoadingError:
				{
					string msg = ((text == "not_logged_in") ? "Сначала войдите в аккаунт." : "Сессия не найдена. Перезайдите на сервер.");
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
					break;
				}
				case EmailConfirmEnum.EmailReg:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Данный email уже занят!", 5000);
					break;
				case EmailConfirmEnum.DataError:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите email.", 5000);
					break;
				case EmailConfirmEnum.InvalidEmailFormat:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный формат email!", 5000);
					break;
				case EmailConfirmEnum.InvalidEmailDomain:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Разрешены только адреса указанных почтовых сервисов (Gmail, Mail.ru, Yandex и др.)!", 5000);
					break;
				case EmailConfirmEnum.InvalidEmailCanonical:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, EmailValidator.FormatMustMatchCanonicalMessage(text ?? ""), 5000);
					break;
				case EmailConfirmEnum.Success:
					Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, "На почту отправлено письмо со ссылкой для подтверждения аккаунта, которая будет действительна 15 минут.", 5000);
					break;
				default:
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить письмо подтверждения. Повторите попытку.", 5000);
					break;
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отправить письмо подтверждения. Повторите попытку.", 5000);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EmailConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Confirmation\\Events.cs", 72) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}
}
