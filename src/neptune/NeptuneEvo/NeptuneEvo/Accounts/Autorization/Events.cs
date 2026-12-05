using System;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts.AuthChallenge;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.Events");

	private static readonly Regex LoginRegex = new Regex("^[a-zA-Z0-9_]{3,20}$", RegexOptions.Compiled);

	[CustomEvent("signin")]
	private void TryAutorize(ExtPlayer player, string loginOrEmail, string password)
	{
		if (!InboundArgs.signinArgs.TryParse(new object[2] { loginOrEmail, password }, out var dto, out var error))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, string.IsNullOrEmpty(error) ? "Некорректные данные входа. Обновите клиент и попробуйте снова." : ("Некорректные данные входа (" + error + "). Обновите клиент и попробуйте снова."), 5000);
			return;
		}
		loginOrEmail = dto.A0;
		password = dto.A1;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
			return;
		}
		if (player.IsAccountData() && !Repository.IsPreSpawnAccount(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized), 5000);
			return;
		}
		if (NeptuneEvo.Players.Queue.Repository.List.Contains(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы в очереди. Дождитесь входа на сервер.", 5000);
			return;
		}
		AuntificationData auntificationData = sessionData.AuntificationData;
		if (auntificationData != null && auntificationData.PendingPostAuthActive)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Продолжите подтверждение на текущем шаге.", 4500);
			PostAuthGateRunner.OpenGateUi(player, auntificationData.PendingPostAuthGate);
			return;
		}
		string gateKey = "signin:" + (player.Address ?? player.Value.ToString());
		if (!TotpAttemptGate.Allow(gateKey, 12, 60, out var waitSeconds))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TotpTooManyAttempts, waitSeconds), 4000);
		}
		else if (Trigger.SetLifecycleTask(async (CancellationToken ct) =>
		{
			try
			{
				string text = loginOrEmail?.Trim() ?? "";
				if (string.IsNullOrWhiteSpace(text))
				{
					Trigger.SetMainTask(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите логин или email.", 5000);
					}, "TryAutorize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 86);
				}
				else if (text.IndexOf('@') < 0 && !LoginRegex.IsMatch(text))
				{
					Trigger.SetMainTask(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AuthLoginFormatInvalid), 5000);
					}, "TryAutorize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 92);
				}
				else if (string.IsNullOrEmpty(password))
				{
					Trigger.SetMainTask(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите пароль.", 5000);
					}, "TryAutorize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 99);
				}
				else
				{
					await Repository.AutorizationAccount(player, text, password);
					if (player.IsAccountData())
					{
						TotpAttemptGate.Reset(gateKey);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"TryAutorize Exception: {arg}");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Внутренняя ошибка входа. Повторите попытку.", 5000);
			}
		}, player.Value, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryAutorize", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 79) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}

	[CustomEvent("signin_totp")]
	private void TryAutorizeTotp(ExtPlayer player, string code)
	{
		if (!InboundArgs.signin_totpArgs.TryParse(new object[1] { code }, out var dto, out var error))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, string.IsNullOrEmpty(error) ? "Некорректные данные 2FA. Обновите клиент и попробуйте снова." : ("Некорректные данные 2FA (" + error + "). Обновите клиент и попробуйте снова."), 5000);
			return;
		}
		code = dto.A0;
		if (!(player == null))
		{
			if (!player.IsSessionData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 5000);
			}
			else if (player.IsAccountData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAuthorized), 5000);
			}
			else if (NeptuneEvo.Players.Queue.Repository.List.Contains(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы в очереди. Дождитесь входа на сервер.", 5000);
			}
			else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					string text = code?.Trim().Replace(" ", "") ?? "";
					if (!Regex.IsMatch(text, "^\\d{6}$"))
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код 2FA (6 цифр).", 5000);
						}, "TryAutorizeTotp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 163);
					}
					else
					{
						string gateKey = $"signin_totp:{live.Value}";
						if (!TotpAttemptGate.Allow(gateKey, 10, 60, out var waitSec))
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TotpTooManyAttempts, waitSec), 4000);
							}, "TryAutorizeTotp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 171);
						}
						else if (await Repository.AutorizationTotpComplete(live, text) == AutorizationEnum.Authorized)
						{
							TotpAttemptGate.Reset(gateKey);
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"TryAutorizeTotp Exception: {arg}");
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось проверить код 2FA. Повторите попытку.", 5000);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryAutorizeTotp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 156) == TaskQueueAdmitResult.Rejected)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
			}
		}
	}

	[CustomEvent("signin_totp_cancel")]
	private void CancelTotpSignIn(ExtPlayer player)
	{
		if (player == null || !player.IsSessionData())
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 4000);
			}
			return;
		}
		if (player.IsAccountData())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже вошли. Откройте список персонажей.", 4000);
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 4000);
			return;
		}
		Repository.ClearTotpPending(sessionData.AuntificationData);
		PostAuthGateRunner.ClearPendingPostAuth(sessionData.AuntificationData, sessionData);
		NeptuneEvo.Accounts.AuthChallenge.Repository.ClearChallenge(sessionData);
		TotpAttemptGate.Reset($"signin_totp:{player.Value}");
		Trigger.SetMainTask(() =>
		{
			Repository.OpenLoginUi(player);
		}, "CancelTotpSignIn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\Events.cs", 217);
	}
}
