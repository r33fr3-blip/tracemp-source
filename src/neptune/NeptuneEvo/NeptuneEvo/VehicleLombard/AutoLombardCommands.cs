using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.VehicleLombard;

internal class AutoLombardCommands : Script
{
	private static readonly nLog Log = new nLog("AutoLombard.Commands");

	[Command("lombardlist")]
	public void CMD_LombardList(ExtPlayer player, int uuid = 0)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "lombardlist"))
			{
				return;
			}
			List<VehicleLombardEntry> activeEntriesForAdmin = VehicleLombardRepository.GetActiveEntriesForAdmin(uuid);
			if (activeEntriesForAdmin.Count == 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Нет активных записей АвтоЛомбарда.", 4000);
				return;
			}
			foreach (VehicleLombardEntry item in activeEntriesForAdmin.Take(15))
			{
				int minutesLeft = VehicleLombardRepository.GetMinutesLeft(item);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"#{item.Id} uuid:{item.SellerUuid} {item.Model} ({item.Number}) ${item.Payout} — {minutesLeft} мин.", 8000);
			}
			if (activeEntriesForAdmin.Count > 15)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"... и ещё {activeEntriesForAdmin.Count - 15}", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_LombardList Exception: {arg}");
		}
	}

	[Command("lombardforceexpire")]
	public void CMD_LombardForceExpire(ExtPlayer player, uint id)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "lombardforceexpire"))
			{
				if (id == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /lombardforceexpire [id]", 3000);
					return;
				}
				VehicleLombardRepository.ForceExpire(id);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Запись #{id} принудительно истекла.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_LombardForceExpire Exception: {arg}");
		}
	}

	[Command("lombardwarn")]
	public void CMD_LombardWarn(ExtPlayer player, uint id)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "lombardwarn"))
			{
				if (id == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /lombardwarn [id]", 3000);
				}
				else if (!VehicleLombardRepository.ForceBuybackWarning(id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Активная запись #{id} не найдена.", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Напоминание по записи #{id} отправлено.", 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_LombardWarn Exception: {arg}");
		}
	}

	[Command("lombardsetexpire")]
	public void CMD_LombardSetExpire(ExtPlayer player, uint id, int minutes = -1)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "lombardsetexpire"))
			{
				if (id == 0 || minutes < 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /lombardsetexpire [id] [minutes]", 3000);
				}
				else if (!VehicleLombardRepository.TrySetExpireMinutes(id, minutes))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Активная запись #{id} не найдена.", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Запись #{id}: expires через {minutes} мин.", 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_LombardSetExpire Exception: {arg}");
		}
	}
}
