using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Character.Load;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Core.Character.Load");

	[CustomEvent("server.characterSelector.leave")]
	private void LeaveCharacterSelector(ExtPlayer player)
	{
		if (player == null || !player.IsSessionData())
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Перезайдите на сервер.", 4000);
			}
		}
		else if (!NeptuneEvo.Accounts.Autorization.Repository.IsPreSpawnAccount(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти в авторизацию. Перезайдите на сервер.", 4000);
		}
		else if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				if (!(await NeptuneEvo.Accounts.Autorization.Repository.TryAbandonPreSpawnAuthAsync(live, openLogin: true)))
				{
					Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти в авторизацию. Попробуйте ещё раз.", 4000);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"LeaveCharacterSelector Exception: {arg}");
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти в авторизацию. Попробуйте ещё раз.", 4000);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LeaveCharacterSelector", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Events.cs", 30) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}

	[CustomEvent("selectchar")]
	public void ClientEvent_selectCharacter(ExtPlayer player, int uuid, string spawnid)
	{
		if (!InboundArgs.selectcharArgs.TryParse(new object[2] { uuid, spawnid }, out var dto, out var _))
		{
			Repository.AbortSelect(player, "Не удалось выбрать персонажа. Попробуйте ещё раз.");
			return;
		}
		uuid = dto.A0;
		spawnid = dto.A1;
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				Repository.AbortSelect(player, "Аккаунт не найден. Войдите ещё раз.");
				return;
			}
			if (!accountData.Chars.Contains(uuid))
			{
				Repository.AbortSelect(player, "Этот персонаж недоступен. Выберите другого.");
				return;
			}
			Log.Write($"{player.Name}({uuid}) select char - spawnid({spawnid}) gen={player.GetSessionData()?.SessionGeneration}");
			accountData.LastSelectCharUUID = uuid;
			if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				Log.Write($"handshake selectchar start uuid={uuid} player={live.Value}");
				await Repository.Load(live, uuid, spawnid);
				Log.Write($"handshake selectchar done uuid={uuid} player={live.Value}");
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClientEvent_selectCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Load\\Events.cs", 79) == TaskQueueAdmitResult.Rejected)
			{
				Repository.AbortSelect(player, "Сервер перегружен. Попробуйте ещё раз.");
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_selectCharacter Exception: " + ex.ToString());
			Repository.AbortSelect(player, "Не удалось выбрать персонажа. Попробуйте ещё раз.");
		}
	}
}
