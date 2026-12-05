using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Bizwar;

public static class Repository
{
	private static bool IsMafiaFraction(int fractionId)
	{
		if (fractionId >= 10)
		{
			return fractionId <= 13;
		}
		return false;
	}

	public static void Load(ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return;
		}
		if (!IsMafiaFraction(fractionMemberData.Id))
		{
			ClientEvents.client_frac_main_bizwarInit(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
		if (fractionData == null)
		{
			return;
		}
		List<object> list = new List<object>();
		foreach (KeyValuePair<int, Business> biz in BusinessManager.BizList)
		{
			Business value = biz.Value;
			if (value.Mafia == fractionData.Id || value.Mafia == 0)
			{
				list.Add(new
				{
					id = value.ID,
					name = value.Type.ToString(),
					owner = ((value.Mafia == fractionData.Id) ? fractionData.Name : "Свободен"),
					income = $"${value.SellPrice / 100}",
					capturedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
					warAlert = ((value.Mafia == 0) ? "Доступен для захвата" : null)
				});
			}
		}
		if (list.Count == 0)
		{
			foreach (KeyValuePair<int, Business> item in BusinessManager.BizList.Take(12))
			{
				Business value2 = item.Value;
				list.Add(new
				{
					id = value2.ID,
					name = value2.Type.ToString(),
					owner = ((value2.Mafia > 0) ? (Manager.GetFractionData(value2.Mafia)?.Name ?? "—") : "Свободен"),
					income = $"${value2.SellPrice / 100}",
					capturedAt = "—",
					warAlert = (string)null
				});
			}
		}
		ClientEvents.client_frac_main_bizwarInit(player, JsonConvert.SerializeObject(new RowsOnlyPayload
		{
			Rows = list
		}));
	}

	public static void Capture(ExtPlayer player, int bizId)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null && IsMafiaFraction(fractionMemberData.Id))
		{
			if (!player.IsFractionAccess(RankToAccess.BizWar, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (!BusinessManager.BizList.TryGetValue(bizId, out Business value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Бизнес не найден", 3000);
				return;
			}
			value.Mafia = fractionMemberData.Id;
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.BizWar, $"Захват бизнеса #{bizId} через планшет");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Территория обновлена", 3000);
			Load(player);
		}
	}
}
