using System;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Commands_new_shardban : Script
{
	public static readonly nLog Log = new nLog("Core.Commands_new_shardban");

	[Command("shardban", GreedyArg = true)]
	public static void CMD_shardban(ExtPlayer player, int id, int time, string reason)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !CommandsAccess.CanUseCmd(player, "shardban"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null || player == playerByID)
			{
				return;
			}
			string login = playerByID.GetLogin();
			int adminLVL = characterData2.AdminLVL;
			switch (adminLVL)
			{
			case 9:
				Trigger.SendToAdmins(1, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался забанить хардом {playerByID.Name} ({playerByID.Value}).", 0);
				Admin.BanMe(player, 0);
				return;
			default:
				if (adminLVL >= characterData.AdminLVL)
				{
					Trigger.SendToAdmins(3, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) забанил хардом {playerByID.Name} ({playerByID.Value}) и был забанен системой.", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(playerByID);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
					Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.Center, "Вы получили банхаммер навсегда администратором " + player.Name + ".", 30000);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.Center, "Вы получили банхаммер навсегда системой за бан администратора " + playerByID.Name + ".", 30000);
					int uUID = characterData.UUID;
					Ban.EnforceOnlineHardBan(playerByID, DateTime.MaxValue, reason, player.Name, uUID);
					Ban.EnforceOnlineHardBan(player, DateTime.MaxValue, "Забанен системой за бан администратора " + playerByID.Name, "server", -2);
					return;
				}
				break;
			case 0:
				break;
			}
			if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
				NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
			}
			else if (NeptuneEvo.Character.Repository.LoginsBlck.Contains(login))
			{
				Trigger.SendToAdmins(3, "!{#FF0000}" + $"[A] {player.Name} ({player.Value}) попытался забанить хардом {playerByID.Name} ({playerByID.Value}).", 0);
				Admin.BanMe(player, 0);
			}
			else if (Admin.CheckMe(player, 4))
			{
				DateTime dateTime = ((time >= 3650) ? DateTime.MaxValue : ServerTime.NowMsk.AddDays(time));
				if (time >= 3650)
				{
					Trigger.SendToAdmins(1, "!{#FFB833}[A] " + player.Name + " пожизненно забанил игрока " + playerByID.Name + " без лишнего шума. Причина: " + reason, 0);
				}
				else
				{
					Trigger.SendToAdmins(1, "!{#FFB833}" + $"[A] {player.Name} забанил игрока {playerByID.Name} на {time}д без лишнего шума. Причина: {reason}", 0);
				}
				Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.Center, "Вы получили банхаммер до " + ((dateTime.Year >= 3000) ? ServerTime.FormatBanUntilBody(dateTime) : ServerTime.FormatPlayer(dateTime)), 30000);
				Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.Center, "Причина: " + reason, 30000);
				Ban.EnforceOnlineHardBan(playerByID, dateTime, reason, player.Name, characterData.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_shardban Exception: " + ex.ToString());
		}
	}
}
