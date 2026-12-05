using System;
using System.Diagnostics.CodeAnalysis;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Needs;

internal class NeedsAdmin : Script
{
	private static readonly nLog Log = new nLog("Players.NeedsAdmin");

	[Command("needs")]
	public static void CMD_Needs(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "needs"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				CharacterData characterData = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
				if (playerByID == null || characterData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"{playerByID.Name}: голод {characterData.Hunger}, жажда {characterData.Thirst}", 5000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Needs Exception: {arg}");
		}
	}

	[Command("sethunger")]
	public static void CMD_Sethunger(ExtPlayer player, int id, int value)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sethunger") && TryGetTarget(player, id, out ExtPlayer target, out CharacterData characterData))
			{
				value = Repository.Clamp(value);
				Repository.Set(target, value, characterData.Thirst);
				ResetStarveTimer(target);
				GameLog.Admin(player.GetCharacterData()?.UUID, "sethunger", characterData.UUID);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{target.Name}: голод = {value}", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Sethunger Exception: {arg}");
		}
	}

	[Command("setthirst")]
	public static void CMD_Setthirst(ExtPlayer player, int id, int value)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setthirst") && TryGetTarget(player, id, out ExtPlayer target, out CharacterData characterData))
			{
				value = Repository.Clamp(value);
				Repository.Set(target, characterData.Hunger, value);
				ResetStarveTimer(target);
				GameLog.Admin(player.GetCharacterData()?.UUID, "setthirst", characterData.UUID);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{target.Name}: жажда = {value}", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Setthirst Exception: {arg}");
		}
	}

	[Command("setneeds")]
	public static void CMD_Setneeds(ExtPlayer player, int id, int hunger, int thirst)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setneeds") && TryGetTarget(player, id, out ExtPlayer target, out CharacterData characterData))
			{
				hunger = Repository.Clamp(hunger);
				thirst = Repository.Clamp(thirst);
				Repository.Set(target, hunger, thirst);
				ResetStarveTimer(target);
				GameLog.Admin(player.GetCharacterData()?.UUID, "setneeds", characterData.UUID);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"{target.Name}: голод {hunger}, жажда {thirst}", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Setneeds Exception: {arg}");
		}
	}

	private static bool TryGetTarget(ExtPlayer player, int id, [NotNullWhen(true)] out ExtPlayer? target, [NotNullWhen(true)] out CharacterData? characterData)
	{
		target = Main.GetPlayerByID(id);
		ExtPlayer? obj = target;
		characterData = (((object)obj != null) ? obj.GetCharacterData() : null);
		if (target == null || characterData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден.", 3000);
			return false;
		}
		return true;
	}

	private static void ResetStarveTimer(ExtPlayer target)
	{
		SessionData sessionData = target.GetSessionData();
		if (sessionData != null)
		{
			sessionData.TimingsData.LastNeedsDamage = DateTime.MinValue;
		}
	}
}
