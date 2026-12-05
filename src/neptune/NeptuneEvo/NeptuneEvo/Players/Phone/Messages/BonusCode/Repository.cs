using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages.BonusCode;

public class Repository
{
	public static string Enter(ExtPlayer player, string text)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return string.Empty;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return string.Empty;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return string.Empty;
		}
		if (characterData.LVL <= Main.ServerSettings.BonusCodeLvl)
		{
			return LangFunc.GetText(LangType.Ru, DataName.Bonus1lvl);
		}
		if (DateTime.Now < sessionData.TimingsData.NextBonusCode)
		{
			return LangFunc.GetText(LangType.Ru, DataName.Bonus30minCd);
		}
		text = text.ToLower();
		if (Main.BonusCodes.ContainsKey(text))
		{
			lock (Main.BonusCodes)
			{
				if (accountData.BonusCodes != null && accountData.BonusCodes.Contains(text))
				{
					return LangFunc.GetText(LangType.Ru, DataName.BonusUsed);
				}
				if (accountData.BonusCodes == null)
				{
					accountData.BonusCodes = new List<string>();
				}
				Main.BonusCodesData pcdata = Main.BonusCodes[text];
				if (pcdata.UsedLimit == 0L || pcdata.UsedTimes < pcdata.UsedLimit)
				{
					sessionData.TimingsData.NextBonusCode = DateTime.Now.AddMinutes(30.0);
					accountData.BonusCodes.Add(text);
					GameLog.Money("server", $"player({characterData.UUID})", pcdata.RewardMoney, "BonusReward(" + text + ")");
					pcdata.UsedTimes++;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await db.Bonuscodes.Where((Bonuscodes v) => v.Code == text).Set((Bonuscodes v) => v.Used, pcdata.UsedTimes).UpdateAsync();
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\BonusCode\\Repository.cs", 59) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					if (pcdata.RewardMoney != 0)
					{
						EconomyGrants.EnqueueCharacterCredit($"bonuscode:{characterData.UUID}:{text}", "bonuscode", "reward", characterData.UUID, pcdata.RewardMoney, "BonusReward(" + text + ")");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"[BONUS] +{pcdata.RewardMoney}$", 15000);
					}
					if (pcdata.RewardVipLvl != 0)
					{
						NeptuneEvo.Chars.Repository.GrantPromoPremium(player, pcdata.RewardVipLvl, pcdata.RewardVipDays);
					}
					if (pcdata.RewardExp != 0)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"[BONUS] +{pcdata.RewardExp} EXP", 15000);
						UpdateData.Exp(player, pcdata.RewardExp);
					}
					return pcdata.RewardMessage ?? "";
				}
				if (pcdata.UsedLimit != 0L && pcdata.UsedTimes >= pcdata.UsedLimit)
				{
					return LangFunc.GetText(LangType.Ru, DataName.BonusEnd, pcdata.UsedLimit);
				}
			}
		}
		return LangFunc.GetText(LangType.Ru, DataName.NoBonusMore);
	}
}
