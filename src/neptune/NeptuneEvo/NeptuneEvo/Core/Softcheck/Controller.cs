using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core.Softcheck;

public class Controller : Script
{
	public const string DefaultDiscordInvite = "discord.gg/trace-rp";

	private static readonly nLog Log = new nLog("Core.Softcheck.Controller");

	private static readonly ConcurrentDictionary<int, int> AdminUuidByTargetSessionId = new ConcurrentDictionary<int, int>();

	public static void Open(ExtPlayer admin, ExtPlayer target)
	{
		try
		{
			if (admin == null || target == null)
			{
				return;
			}
			CharacterData characterData = admin.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			string text = OpenByMeta(characterData.UUID, admin.Name, characterData.AdminLVL, admin, target);
			if (text != null)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, text switch
				{
					"target_invalid" => LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 
					"target_is_self" => "Нельзя вызвать самого себя", 
					"already_in_softcheck" => "Игрок уже вызван на проверку", 
					_ => text, 
				}, 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Softcheck.Open Exception: {arg}");
		}
	}

	public static string? OpenByMeta(int adminUuid, string adminName, int adminLvl, ExtPlayer? adminOrNull, ExtPlayer target)
	{
		try
		{
			if (adminUuid <= 0 || target == null)
			{
				return "target_invalid";
			}
			if (!target.IsCharacterData())
			{
				return "target_invalid";
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return "target_invalid";
			}
			if (characterData.UUID == adminUuid)
			{
				return "target_is_self";
			}
			int value = target.Value;
			if (AdminUuidByTargetSessionId.ContainsKey(value))
			{
				return "already_in_softcheck";
			}
			if (!AdminUuidByTargetSessionId.TryAdd(value, adminUuid))
			{
				return "already_in_softcheck";
			}
			Admin.freezeTargetForSoftcheck(adminUuid, adminName, adminLvl, target);
			string nickname = (adminName ?? "").Replace("_", " ");
			DateTime now = DateTime.Now;
			CultureInfo cultureInfo = CultureInfo.GetCultureInfo("ru-RU");
			string dateTime = now.ToString("dd.MM.yyyy", cultureInfo) + " " + now.ToString("HH:mm", cultureInfo);
			string a = JsonConvert.SerializeObject(new
			{
				nickname = nickname,
				discordLink = "discord.gg/trace-rp",
				dateTime = dateTime
			});
			ClientEvents.e_dev_softcheck_open(target, a);
			if (adminOrNull != null && adminOrNull.IsCharacterData())
			{
				Notify.Send(adminOrNull, NotifyType.Success, NotifyPosition.BottomCenter, "Вызов на проверку отправлен игроку " + target.Name.Replace("_", " "), 4000);
			}
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"Softcheck.OpenByMeta Exception: {arg}");
			return "exception";
		}
	}

	[CustomEvent("e-dev.softcheck.stop")]
	public static void OnStop(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			int value = player.Value;
			if (AdminUuidByTargetSessionId.TryRemove(value, out var value2))
			{
				ClientEvents.freeze(player, false);
				string text = player.Name?.Replace("_", " ") ?? "?";
				Log.Write("Softcheck: игрок " + text + " закрыл окно проверки (ESC)");
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(value2);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, text + " закрыл окно проверки (ESC)", 5000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Softcheck.OnStop Exception: {arg}");
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			AdminUuidByTargetSessionId.TryRemove(player.Value, out var value);
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			KeyValuePair<int, int>[] array = AdminUuidByTargetSessionId.ToArray();
			for (value = 0; value < array.Length; value++)
			{
				KeyValuePair<int, int> keyValuePair = array[value];
				if (keyValuePair.Value == uUID && AdminUuidByTargetSessionId.TryRemove(keyValuePair.Key, out var _))
				{
					ExtPlayer playerByID = Main.GetPlayerByID(keyValuePair.Key);
					if (!(playerByID == null))
					{
						ClientEvents.freeze(playerByID, false);
						ClientEvents.e_dev_softcheck_close(playerByID);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Softcheck.OnPlayerDisconnected Exception: {arg}");
		}
	}
}
