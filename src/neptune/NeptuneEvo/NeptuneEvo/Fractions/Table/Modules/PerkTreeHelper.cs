using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Table.Upgrate;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class PerkTreeHelper
{
	private static readonly int[] GangPerkThresholds = new int[4] { 3, 7, 12, 20 };

	private static readonly long[] GangPerkPrices = new long[4] { 250000L, 500000L, 1000000L, 2000000L };

	public static bool IsGangFraction(int fractionId)
	{
		if (Manager.FractionTypes.TryGetValue(fractionId, out var value))
		{
			return value == FractionsType.Gangs;
		}
		return false;
	}

	public static List<object> BuildFractionRows(ExtPlayer player, FractionData fractionData)
	{
		if (!IsGangFraction(fractionData.Id))
		{
			return new List<object>
			{
				new
				{
					title = "Дерево перков",
					subtitle = "—",
					note = "Доступно для банд",
					type = ""
				}
			};
		}
		GangPerkStorage.EnsureLoaded(fractionData);
		int num = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
		GangPerkStorage.GetReputationBank(fractionData.Id);
		int count = GangsCapture.GangPoints.Count;
		List<object> list = new List<object>
		{
			new
			{
				title = "Территории",
				type = "",
				subtitle = $"{num} / {count}",
				note = "Контроль карты"
			}
		};
		for (int num2 = 0; num2 < GangPerkThresholds.Length; num2++)
		{
			int num3 = GangPerkThresholds[num2];
			long num4 = GangPerkPrices[num2];
			bool flag = GangPerkStorage.IsPurchased(fractionData.Id, num3);
			bool flag2 = num >= num3;
			List<object> list2 = list;
			string title = $"Бонус {num3} зон";
			string type = $"gang_perk_{num3}";
			string subtitle;
			if (flag)
			{
				subtitle = "Куплено";
			}
			else
			{
				subtitle = (flag2 ? "Доступно" : $"Нужно {num3} зон");
			}
			list2.Add(new
			{
				title = title,
				type = type,
				subtitle = subtitle,
				note = num4.ToString()
			});
		}
		return list;
	}

	public static object BuildFractionEnvelope(ExtPlayer player, FractionData fractionData)
	{
		List<object> perks = BuildFractionRows(player, fractionData);
		int num = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
		int reputationBank = GangPerkStorage.GetReputationBank(fractionData.Id);
		List<object> list = new List<object>();
		List<object> list2 = new List<object>();
		if (IsGangFraction(fractionData.Id))
		{
			GangPerkStorage.EnsureLoaded(fractionData);
			list.Add(new
			{
				id = 1,
				title = "Территории",
				status = "active",
				x = 280,
				y = 80,
				width = 160,
				height = 48,
				note = $"{num} зон",
				description = "Контроль зон на карте."
			});
			for (int num2 = 0; num2 < GangPerkThresholds.Length; num2++)
			{
				int num3 = GangPerkThresholds[num2];
				bool flag = GangPerkStorage.IsPurchased(fractionData.Id, num3);
				bool flag2 = num >= num3;
				int num4 = num2 + 2;
				string status;
				if (flag)
				{
					status = "owned";
				}
				else
				{
					status = (flag2 ? "unlocked" : "locked");
				}
				list.Add(new
				{
					id = num4,
					title = $"Бонус {num3} зон",
					type = $"gang_perk_{num3}",
					status = status,
					x = 72 + num2 * 208,
					y = 200,
					width = 160,
					height = 48,
					dependencies = 1,
					note = GangPerkPrices[num2].ToString(),
					price = GangPerkPrices[num2],
					isRb = false,
					description = $"Бонус банды за контроль {num3}+ зон."
				});
				list2.Add(new
				{
					from = 1,
					to = num4,
					status = status
				});
			}
		}
		return new
		{
			reputation = reputationBank,
			reputationLabel = ((reputationBank >= 0) ? "Положительный" : "Отрицательный"),
			balance = fractionData.Money,
			canChangeDirection = false,
			perks = perks,
			treeData = new
			{
				width = 1200,
				height = 800,
				nodes = list,
				lines = list2
			}
		};
	}

	public static object BuildOrganizationEnvelope(ExtPlayer player, OrganizationData organizationData)
	{
		List<object> perks = BuildOrganizationRows(player, organizationData);
		List<OrganizationUpdateData> list = NeptuneEvo.Organizations.Table.Upgrate.Repository.Get(player, organizationData);
		List<object> nodes = new List<object>();
		List<object> lines = new List<object>();
		int nextId = 1;
		int maxX = 1230;
		int maxY = 1892;
		byte officeUpgrade = organizationData.OfficeUpgrade;
		int rootId = AddNode("Офис " + ((officeUpgrade > 0) ? officeUpgrade.ToString() : "I"), "active", 900, 1680, "", 0, isRb: false, "", $"Уровень {officeUpgrade}", 0, "Текущий уровень офиса семьи.");
		List<(string, string, string, int, bool, string, string, string)> list2 = new List<(string, string, string, int, bool, string, string, string)>();
		List<(string, string, string, int, bool, string, string, string)> list3 = new List<(string, string, string, int, bool, string, string, string)>();
		List<(string, string, string, int, bool, string, string, string)> list4 = new List<(string, string, string, int, bool, string, string, string)>();
		if (officeUpgrade >= 1)
		{
			list3.Add(("", "Офис I", "owned", 0, false, "organisationsicon-office", "Получено", "Первый уровень офиса семьи."));
		}
		if (officeUpgrade >= 2)
		{
			list3.Add(("", "Офис II", "owned", 0, false, "organisationsicon-office", "Получено", "Второй уровень офиса семьи."));
		}
		switch (officeUpgrade)
		{
		case 0:
			list3.Add(("upgrade", "Улучшение офиса", "unlocked", Main.PricesSettings.FirstOrgPrice, false, "organisationsicon-office", "", "Повышает уровень офиса семьи."));
			break;
		case 1:
			list3.Add(("upgrade", "Улучшение офиса", "unlocked", Main.PricesSettings.SecondOrgPrice, true, "organisationsicon-office", "", "Повышает уровень офиса семьи."));
			break;
		}
		if (organizationData.Stock)
		{
			list3.Add(("", "Склад", "owned", 0, false, "inv-safe", "Получено", "Склад семьи уже построен."));
		}
		else
		{
			list3.Add(("upgrades", "Построить склад", "unlocked", Main.PricesSettings.StockPrice, false, "inv-safe", "", "Строит склад семьи для хранения и выдачи предметов."));
		}
		if (organizationData.CrimeOptions)
		{
			foreach (KeyValuePair<string, bool> scheme in organizationData.Schemes)
			{
				if (!NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.ContainsKey(scheme.Key))
				{
					continue;
				}
				int item = NeptuneEvo.Organizations.Manager.WeaponsOrgPrice[scheme.Key];
				string text = "";
				try
				{
					ItemId key = ((scheme.Key == "Armor") ? ItemId.BodyArmorLightCriminal : ((ItemId)Enum.Parse(typeof(ItemId), scheme.Key)));
					if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(key, out ItemsInfo value))
					{
						text = value.Icon;
					}
				}
				catch
				{
				}
				if (scheme.Value)
				{
					list2.Add(("", "Чертёж " + scheme.Key, "owned", item, false, text ?? "", "Получено", "Открывает чертёж для крафта на складе семьи."));
				}
				else
				{
					list2.Add((scheme.Key, "Чертёж " + scheme.Key, "unlocked", item, false, text ?? "", "", "Открывает чертёж для крафта на складе семьи."));
				}
			}
		}
		foreach (OrganizationUpdateData item7 in list)
		{
			bool flag;
			switch (item7.type)
			{
			case "updtype":
			case "newleader":
			case "updname":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				string item2 = item7.type switch
				{
					"updtype" => "Меняет направление семьи: легальное или криминальное.", 
					"newleader" => "Передаёт лидерство другому участнику семьи.", 
					"updname" => "Меняет название семьи. Оплачивается Trace Coins.", 
					_ => "Улучшение семьи.", 
				};
				list4.Add((item7.type, item7.name, "unlocked", item7.price, item7.isRb, item7.icon, "", item2));
			}
		}
		PlaceBranch(list2, toLeft: true);
		PlaceBranch(list3, toLeft: false);
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		int num = 0;
		(string, string, string, int, int, int, int)[] definitions = MaterialPerks.Definitions;
		for (int i = 0; i < definitions.Length; i++)
		{
			(string, string, string, int, int, int, int) tuple = definitions[i];
			int num2 = ((tuple.Item3.Length > 0 && dictionary.TryGetValue(tuple.Item3, out var value2)) ? value2 : rootId);
			DateTime? dateTime = MaterialPerks.ReadyAt(organizationData.Id, tuple.Item1);
			bool flag2 = organizationData.OrgLevel >= tuple.Item6 && (tuple.Item3.Length == 0 || MaterialPerks.Has(organizationData.Id, tuple.Item3));
			string text2;
			if (dateTime.HasValue)
			{
				text2 = ((dateTime <= ServerTime.NowMsk) ? "owned" : "active");
			}
			else
			{
				text2 = (flag2 ? "unlocked" : "locked");
			}
			string item3 = tuple.Item2;
			string status = text2;
			int x = 900 + (1 + num % 4) * 258;
			int y = 1680 - (1 + num / 4) * 148;
			string item4 = tuple.Item1;
			int item5 = tuple.Item4;
			string note;
			if (dateTime.HasValue)
			{
				note = ((dateTime <= ServerTime.NowMsk) ? "Получено" : $"До {dateTime:dd.MM HH:mm} МСК");
			}
			else
			{
				note = ((tuple.Item5 == 0) ? "Сразу" : $"{tuple.Item5} часов");
			}
			int num3 = AddNode(item3, status, x, y, item4, item5, isRb: false, "fractionsicon-fractions", note, num2, $"Уровень {tuple.Item6}, {tuple.Item7} участников и готовый предыдущий перк. Оплата из казны семьи." + (MaterialPerks.IsTransportPerk(tuple.Item1) ? " Заменяет семейную матовозку. Перед улучшением верните её в гараж. Старая машина и всё её содержимое удаляются." : "") + ((tuple.Item1 == "attackOnTheArmy") ? (" " + MaterialInfluence.Summary(organizationData.Id)) : ""));
			Link(num2, num3, text2);
			dictionary[tuple.Item1] = num3;
			num++;
		}
		int memberSlotsLevel = organizationData.MemberSlotsLevel;
		int num4 = AddNode("Участники", "active", 900, 1532, "", 0, isRb: false, "", $"{organizationData.MaxMembers} слотов", 0, "Лимит участников семьи. Улучшения оплачиваются из казны.");
		Link(rootId, num4, "active");
		int num5 = num4;
		for (int j = 1; j <= 8; j++)
		{
			OrganizationProgress.TryGetSlotUpgrade(j, out var bonus, out var price);
			string text3;
			if (memberSlotsLevel >= j)
			{
				text3 = "owned";
			}
			else
			{
				text3 = ((memberSlotsLevel + 1 == j) ? "unlocked" : "locked");
			}
			int num6 = AddNode($"+{bonus} участников", text3, 900, 1680 - (j + 1) * 148, $"members_{j}", (int)price, isRb: false, "fractionsicon-members", (memberSlotsLevel >= j) ? "Получено" : "", num5, $"+{bonus} слотов участников. Оплата из казны семьи.");
			bool flag = ((text3 == "owned" || text3 == "active") ? true : false);
			string status2 = (flag ? "active" : text3);
			Link(num5, num6, status2);
			num5 = num6;
		}
		int y2 = 1680 + (Math.Max(Math.Max(list2.Count, list3.Count), 1) / 3 + 2) * 148;
		for (int k = 0; k < list4.Count; k++)
		{
			(string, string, string, int, bool, string, string, string) tuple2 = list4[k];
			int to = AddNode(tuple2.Item2, tuple2.Item3, 900 + (int)Math.Round(((double)k - (double)(list4.Count - 1) / 2.0) * 236.4), y2, tuple2.Item1, tuple2.Item4, tuple2.Item5, tuple2.Item6, tuple2.Item7, rootId, tuple2.Item8);
			Link(rootId, to, "unlocked");
		}
		string reputationLabel = ((organizationData.Reputation >= 0) ? "Положительный" : "Отрицательный");
		return new
		{
			reputation = organizationData.Reputation,
			reputationLabel = reputationLabel,
			balance = organizationData.Money,
			crimeOptions = organizationData.CrimeOptions,
			canChangeDirection = list4.Exists(((string type, string title, string status, int price, bool isRb, string icon, string note, string description) u) => u.type == "updtype"),
			perks = perks,
			treeData = new
			{
				width = Math.Max(2200, maxX + 400),
				height = Math.Max(1400, maxY + 400),
				nodes = nodes,
				lines = lines
			}
		};
		int AddNode(string title, string text4, int num8, int num9, string type = "", int num10 = 0, bool isRb = false, string icon = "", string text5 = "", int dependencies = 0, string description = "")
		{
			int num7 = nextId++;
			List<object> list5 = nodes;
			int id = num7;
			string title2 = title;
			string type2 = type;
			string status3 = text4;
			int x2 = num8;
			int y3 = num9;
			int dependencies2 = dependencies;
			string note2;
			if (string.IsNullOrEmpty(text5))
			{
				note2 = ((num10 > 0) ? num10.ToString() : "");
			}
			else
			{
				note2 = text5;
			}
			list5.Add(new
			{
				id = id,
				title = title2,
				type = type2,
				status = status3,
				x = x2,
				y = y3,
				width = 210,
				height = 52,
				dependencies = dependencies2,
				note = note2,
				description = description,
				isRb = isRb,
				price = num10,
				icon = icon
			});
			if (num8 + 210 + 120 > maxX)
			{
				maxX = num8 + 210 + 120;
			}
			if (num9 + 52 + 160 > maxY)
			{
				maxY = num9 + 52 + 160;
			}
			return num7;
		}
		void Link(int from, int to2, string status3)
		{
			lines.Add(new
			{
				from = from,
				to = to2,
				status = status3
			});
		}
		void PlaceBranch(List<(string type, string title, string status, int price, bool isRb, string icon, string note, string description)> branch, bool toLeft)
		{
			for (int l = 0; l < branch.Count; l++)
			{
				(string, string, string, int, bool, string, string, string) tuple3 = branch[l];
				int num7 = (toLeft ? (-1 - l % 3) : (1 + l % 3));
				int num8 = 1 + l / 3;
				int to2 = AddNode(tuple3.Item2, tuple3.Item3, 900 + num7 * 258, 1680 + num8 * 148, tuple3.Item1, tuple3.Item4, tuple3.Item5, tuple3.Item6, tuple3.Item7, rootId, tuple3.Item8);
				string item6 = tuple3.Item3;
				bool flag3 = ((item6 == "owned" || item6 == "active") ? true : false);
				string status3 = (flag3 ? "active" : tuple3.Item3);
				Link(rootId, to2, status3);
			}
		}
	}

	public static void BuyGangPerk(ExtPlayer player, FractionData fractionData, string type)
	{
		if (!IsGangFraction(fractionData.Id))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Дерево перков доступно для банд", 3000);
		}
		else if (!type.StartsWith("gang_perk_", StringComparison.Ordinal))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный перк", 3000);
		}
		else
		{
			if (!int.TryParse(type.Replace("gang_perk_", ""), out var result))
			{
				return;
			}
			int num = Array.IndexOf(GangPerkThresholds, result);
			if (num < 0)
			{
				return;
			}
			GangPerkStorage.EnsureLoaded(fractionData);
			if (GangPerkStorage.IsPurchased(fractionData.Id, result))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Перк уже куплен", 3000);
				return;
			}
			int num2 = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
			GangPerkStorage.GetReputationBank(fractionData.Id);
			if (num2 < result)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужно контролировать {result} зон (сейчас {num2})", 3000);
				return;
			}
			long num3 = GangPerkPrices[num];
			lock (Manager.GetStockLock(fractionData.Id))
			{
				if (fractionData.Money < num3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
					return;
				}
				fractionData.Money -= num3;
				fractionData.Materials += result * 100;
			}
			GangPerkStorage.MarkPurchased(fractionData, result);
			GameLog.Money($"frac({fractionData.Id})", "server", num3, "gangPerkBuy");
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, $"Перк банды {result} зон: ${Wallet.Format(num3)}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Перк активирован: +{result * 100} материалов", 3000);
		}
	}

	public static void ReturnPerk(ExtPlayer player, FractionData fractionData, string type)
	{
		if (!IsGangFraction(fractionData.Id) || string.IsNullOrWhiteSpace(type))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Возврат перка недоступен", 3000);
			return;
		}
		if (!type.StartsWith("gang_perk_", StringComparison.Ordinal) || !int.TryParse(type.Replace("gang_perk_", ""), out var result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный перк", 3000);
			return;
		}
		GangPerkStorage.EnsureLoaded(fractionData);
		if (!GangPerkStorage.IsPurchased(fractionData.Id, result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Перк не куплен", 3000);
			return;
		}
		int num = Array.IndexOf(GangPerkThresholds, result);
		if (num >= 0)
		{
			long num2 = GangPerkPrices[num] / 2;
			lock (Manager.GetStockLock(fractionData.Id))
			{
				fractionData.Money += num2;
				fractionData.Materials = Math.Max(0, fractionData.Materials - result * 100);
			}
			GangPerkStorage.UnmarkPurchased(fractionData, result);
			GameLog.Money("server", $"frac({fractionData.Id})", num2, "gangPerkReturn");
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, $"Возврат перка {result} зон: +${Wallet.Format(num2)}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Перк возвращён, возмещено $" + Wallet.Format(num2), 3000);
		}
	}

	public static void SwapReputation(ExtPlayer player, FractionData fractionData, string payload)
	{
		if (!IsGangFraction(fractionData.Id))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Обмен репутации недоступен", 3000);
			return;
		}
		int num = 0;
		if (!string.IsNullOrWhiteSpace(payload) && ModulePayloadParser.TryParse<PerkSwapReputationPayload>(payload, out PerkSwapReputationPayload result, out string _) && result != null)
		{
			num = result.Amount;
		}
		int reputationBank = GangPerkStorage.GetReputationBank(fractionData.Id);
		if (num <= 0)
		{
			num = reputationBank;
		}
		if (num <= 0 || num > reputationBank)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно репутации для обмена", 3000);
			return;
		}
		long num2 = (long)num * 25000L;
		if (num2 > int.MaxValue - fractionData.Money)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Превышен лимит казны", 3000);
			return;
		}
		if (!GangPerkStorage.TrySpendReputation(fractionData.Id, num))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обмен не выполнен", 3000);
			return;
		}
		lock (Manager.GetStockLock(fractionData.Id))
		{
			fractionData.Money += (int)num2;
		}
		GameLog.Money("server", $"frac({fractionData.Id})", num2, "reputationSwap");
		NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, $"Обмен репутации: {num} → ${Wallet.Format(num2)}");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Обменено {num} реп. → ${Wallet.Format(num2)}", 3000);
	}

	public static List<object> BuildOrganizationRows(ExtPlayer player, OrganizationData organizationData)
	{
		List<OrganizationUpdateData> list = NeptuneEvo.Organizations.Table.Upgrate.Repository.Get(player, organizationData);
		List<object> list2 = new List<object>
		{
			new
			{
				title = "Уровень офиса",
				type = "",
				subtitle = organizationData.OfficeUpgrade.ToString(),
				note = "Текущий уровень"
			},
			new
			{
				title = "Участники",
				type = "",
				subtitle = $"{organizationData.MaxMembers}",
				note = $"Слоты ур. {organizationData.MemberSlotsLevel}"
			}
		};
		foreach (OrganizationUpdateData item in list)
		{
			list2.Add(new
			{
				title = item.name,
				type = item.type,
				subtitle = (item.isRb ? "Куплено" : "Доступно"),
				note = item.price.ToString()
			});
		}
		return list2;
	}
}
