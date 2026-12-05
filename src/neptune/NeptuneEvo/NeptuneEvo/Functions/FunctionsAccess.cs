using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Functions;

internal class FunctionsAccess : Script
{
	private static readonly nLog Log = new nLog("Functions.CommandsAccess");

	private static Dictionary<string, bool> SystemState = new Dictionary<string, bool>
	{
		{ "DeleteCharacter", true },
		{ "metro", true },
		{ "PayDayBonus", false },
		{ "banktransfer", true },
		{ "atmtransfer", true },
		{ "phoneforbes", true }
	};

	private static readonly object SystemStateLock = new object();

	public void UpdateSystemState()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		Dictionary<string, bool> dictionary = new Dictionary<string, bool>();
		foreach (Systemstates item in configBD.Systemstate.ToList())
		{
			dictionary.Add(item.Name, item.Toggle);
		}
		lock (SystemStateLock)
		{
			SystemState = dictionary;
		}
	}

	[Command("refreshsystemstate")]
	public void CMD_Refreshclothes(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "refreshsystemstate"))
			{
				UpdateSystemState();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы обновили .", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Refreshclothes Exception: " + ex.ToString());
		}
	}

	[Command("enablefunc")]
	public void CMD_Enablefunc(ExtPlayer player, string name, bool toogled)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "enablefunc"))
			{
				return;
			}
			lock (SystemStateLock)
			{
				if (!SystemState.ContainsKey(name))
				{
					SystemState.Add(name, toogled);
				}
				else
				{
					SystemState[name] = toogled;
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы изменили доступ к функции {name} на {toogled}", 10000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Enablefunc Exception: " + ex.ToString());
		}
	}

	public static bool IsWorking(string name)
	{
		try
		{
			lock (SystemStateLock)
			{
				if (!SystemState.ContainsKey(name))
				{
					return true;
				}
				return SystemState[name];
			}
		}
		catch (Exception ex)
		{
			Log.Write("IsWorking Exception: " + ex.ToString());
			return false;
		}
	}
}
