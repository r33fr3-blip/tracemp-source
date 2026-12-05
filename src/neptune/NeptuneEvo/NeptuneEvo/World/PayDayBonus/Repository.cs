using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.World.PayDayBonus;

public class Repository : Script
{
	private static int MinTime = 30;

	private static List<ExtPlayer> AntiAfkPlayers = new List<ExtPlayer>();

	public static void AddBonus(ExtPlayer player)
	{
		if (!FunctionsAccess.IsWorking("PayDayBonus"))
		{
			return;
		}
		int hour = ServerTime.NowMsk.Hour;
		if (hour >= 0 && hour < 12)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		AfkData afkData = sessionData.AfkData;
		if (afkData.IsAfk)
		{
			afkData.PayDayMinute += (DateTime.Now - afkData.Time).Minutes + 1;
		}
		if (characterData.LastHourMin > MinTime && MinTime > afkData.PayDayMinute)
		{
			lock (SharedSyncLocks.PayDayBonusLock)
			{
				AntiAfkPlayers.Add(player);
			}
		}
		afkData.PayDayMinute = 0;
	}

	public static List<int> TakeHappyHourWinnerUuids(int numberWinners)
	{
		List<ExtPlayer> list;
		lock (SharedSyncLocks.PayDayBonusLock)
		{
			list = AntiAfkPlayers.ToList();
			AntiAfkPlayers.Clear();
		}
		List<int> list2 = new List<int>();
		if (list.Count == 0 || numberWinners <= 0)
		{
			return list2;
		}
		for (int i = 0; i < numberWinners; i++)
		{
			if (list.Count <= 0)
			{
				break;
			}
			int index = ThreadSafeRandom.Next(0, list.Count);
			ExtPlayer player = list[index];
			list.RemoveAt(index);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				list2.Add(characterData.UUID);
			}
		}
		return list2;
	}

	public static void AwardHappyHourWinners(IReadOnlyList<int> winnerUuids)
	{
		if (winnerUuids == null || winnerUuids.Count == 0)
		{
			return;
		}
		string text = "";
		foreach (int winnerUuid in winnerUuids)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(winnerUuid);
			if (!(playerByUUID == null))
			{
				SessionData sessionData = playerByUUID.GetSessionData();
				if (sessionData != null)
				{
					UpdateData.TraceCoins(playerByUUID, Main.DonateSettings.HappyHoursTC, "СЧАСТЛИВЫЕ ЧАСЫ");
					ClientEvents.hud_info(playerByUUID, "Удача на твоей стороне!", $"Поздравляем с победой в розыгрыше! {Main.DonateSettings.HappyHoursTC} Trace Coins уже зачислены на твой аккаунт.", "СЧАСТЛИВЫЕ ЧАСЫ", "https://cdn.trace-rp.com/cloud/img/time.png");
					text = text + " " + sessionData.Name;
				}
			}
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			NAPI.Chat.SendChatMessageToAll($"~o~[СЧАСТЛИВЫЕ ЧАСЫ] Розыгрыш {Main.DonateSettings.HappyHoursTC} Trace Coins проводится каждый час только среди активных игроков.");
			NAPI.Chat.SendChatMessageToAll($"~o~[СЧАСТЛИВЫЕ ЧАСЫ] Победителями этого часа становятся: {text}. Они получают по {Main.DonateSettings.HappyHoursTC}, поздравляем!");
		}
	}

	public static void Bonus()
	{
		AwardHappyHourWinners(TakeHappyHourWinnerUuids(Main.ServerSettings.NumberWinners));
	}
}
