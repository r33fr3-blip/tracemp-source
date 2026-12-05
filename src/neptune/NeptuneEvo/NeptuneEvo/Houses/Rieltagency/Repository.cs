using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Houses.Rieltagency;

public class Repository
{
	private static int _moneyAttemptSeq;

	private static readonly List<ExtPlayer> OpenInterfacePlayer = new List<ExtPlayer>();

	private static readonly Dictionary<int, HashSet<int>> ShownHouseIds = new Dictionary<int, HashSet<int>>();

	private static readonly Dictionary<int, HashSet<string>> ShownBizKeys = new Dictionary<int, HashSet<string>>();

	private static int BuyPrice = 500;

	private const int CatalogBatchSize = 75;

	private const string EmptyCatalogJson = "[]";

	private static Dictionary<int, int> HouseInfoPrices = new Dictionary<int, int>
	{
		{ 0, 250000 },
		{ 1, 350000 },
		{ 2, 350000 },
		{ 3, 500000 },
		{ 4, 600000 },
		{ 5, 750000 },
		{ 6, 850000 },
		{ 8, 1000000 },
		{ 9, 1500000 }
	};

	private static Dictionary<int, int> BusinessInfoPrices = new Dictionary<int, int>
	{
		{ 0, 250000 },
		{ 1, 250000 },
		{ 6, 750000 },
		{ 7, 500000 },
		{ 9, 350000 },
		{ 10, 350000 },
		{ 11, 500000 },
		{ 12, 750000 },
		{ 16, 500000 }
	};

	private static string BizKey(object type, object id)
	{
		return $"{type}:{id}";
	}

	private static void RememberCatalog(ExtPlayer player, List<RieltHouseRow>? housesData, List<RieltBizRow>? businessesData)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int uUID = characterData.UUID;
		if (!ShownHouseIds.TryGetValue(uUID, out HashSet<int> value))
		{
			value = new HashSet<int>();
			ShownHouseIds[uUID] = value;
		}
		if (!ShownBizKeys.TryGetValue(uUID, out HashSet<string> value2))
		{
			value2 = new HashSet<string>();
			ShownBizKeys[uUID] = value2;
		}
		if (housesData != null)
		{
			foreach (RieltHouseRow housesDatum in housesData)
			{
				if (housesDatum != null && housesDatum.id != null)
				{
					value.Add(Convert.ToInt32(housesDatum.id));
				}
			}
		}
		if (businessesData == null)
		{
			return;
		}
		foreach (RieltBizRow businessesDatum in businessesData)
		{
			if (businessesDatum != null && businessesDatum.id != null && businessesDatum.type != null)
			{
				value2.Add(BizKey(businessesDatum.type, businessesDatum.id));
			}
		}
	}

	private static void ClearCatalog(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			ClearCatalogForUuid(characterData.UUID);
		}
	}

	public static void ClearCatalogForUuid(int uuid)
	{
		ShownHouseIds.Remove(uuid);
		ShownBizKeys.Remove(uuid);
	}

	public static void OnResourceStart()
	{
		Main.CreateBlip(new Main.BlipData(374, LangFunc.GetText(LangType.Ru, DataName.Rieltorskoye), new Vector3(-1085.0887, -247.78531, 37.76319), 2, shortRange1: true));
		NeptuneEvo.PedSystem.Repository.CreateQuest("a_m_y_business_02", new Vector3(-1085.0887, -247.78531, 37.76319), -160.21002f, 0u, null, ColShapeEnums.Rieltagency, "~y~NPC~w~ Илон Таск\nРиэлтор");
	}

	[Interaction(ColShapeEnums.Rieltagency, false, false)]
	public void OnRieltagency(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_rieltor", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_rieltor", 0, 0, 0);
			}
		}
	}

	public static void OnOpen(ExtPlayer player)
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		List<RieltHouseRow> list = new List<RieltHouseRow>();
		foreach (House house in HouseManager.Houses)
		{
			if (!house.IsOwned && house.Type != 7 && house.Price > 0)
			{
				RieltHouseRow houseData = GetHouseData(house);
				if (houseData != null && house.CanBuyProperty())
				{
					list.Add(houseData);
				}
			}
		}
		List<RieltBizRow> list2 = new List<RieltBizRow>();
		foreach (Business value in BusinessManager.BizList.Values)
		{
			if (!value.IsOwner() && !value.IsAuction && value.SellPrice > 0)
			{
				RieltBizRow businessData = GetBusinessData(value);
				if (businessData != null && value.CanBuyProperty())
				{
					list2.Add(businessData);
				}
			}
		}
		foreach (AtmData item in from a in NeptuneEvo.Atms.Repository.GetAll()
			where !a.IsOwner() && a.CanBuyProperty()
			select a)
		{
			long displaySellPrice = item.GetDisplaySellPrice();
			if (displaySellPrice > 0)
			{
				list2.Add(new RieltBizRow
				{
					id = (int)item.Id,
					type = 16,
					price = displaySellPrice,
					tax = (int)Math.Min(2147483647L, item.GetHourlyTax()),
					infoPrice = (BusinessInfoPrices.ContainsKey(16) ? BusinessInfoPrices[16] : 500000)
				});
			}
		}
		if (!OpenInterfacePlayer.Contains(player))
		{
			OpenInterfacePlayer.Add(player);
		}
		ClearCatalog(player);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 147);
		ClientEvents.client_rieltagency_open(player, BuyPrice, "[]", list.Count, "[]", list2.Count);
		SendCatalogBatches(player, list, list2);
	}

	private static void SendCatalogBatches(ExtPlayer player, List<RieltHouseRow> housesData, List<RieltBizRow> businessesData)
	{
		int num = 0;
		int num2 = 0;
		while (num < housesData.Count || num2 < businessesData.Count)
		{
			List<RieltHouseRow> list = null;
			List<RieltBizRow> list2 = null;
			if (num < housesData.Count)
			{
				int num3 = Math.Min(75, housesData.Count - num);
				list = housesData.GetRange(num, num3);
				num += num3;
			}
			if (num2 < businessesData.Count)
			{
				int num4 = Math.Min(75, businessesData.Count - num2);
				list2 = businessesData.GetRange(num2, num4);
				num2 += num4;
			}
			ClientEvents.client_rieltagency_addRange(player, (list != null) ? EventJson.Of(list) : "[]", (list2 != null) ? EventJson.Of(list2) : "[]");
			RememberCatalog(player, list, list2);
		}
	}

	[Interaction(ColShapeEnums.Rieltagency, false, true)]
	public static void OutRieltagency(ExtPlayer player)
	{
		if (OnClose(player))
		{
			ClientEvents.client_rieltagency_close(player, false);
		}
	}

	public static bool OnClose(ExtPlayer player)
	{
		if (!player.IsCharacterData())
		{
			return false;
		}
		if (OpenInterfacePlayer.Contains(player))
		{
			OpenInterfacePlayer.Remove(player);
			ClearCatalog(player);
			return true;
		}
		return false;
	}

	private static RieltHouseRow? GetHouseData(House? house)
	{
		if (house == null)
		{
			return null;
		}
		Garage garageData = house.GetGarageData();
		int num = 0;
		if (garageData != null && GarageManager.GarageTypes.ContainsKey(garageData.Type))
		{
			num = GarageManager.GarageTypes[garageData.Type].MaxCars;
		}
		int num2 = (HouseInfoPrices.ContainsKey(house.Type) ? HouseInfoPrices[house.Type] : Convert.ToInt32(BuyPrice * (house.Type + 1)));
		return new RieltHouseRow
		{
			id = house.ID,
			type = house.Type,
			price = house.Price,
			tax = PriceMath.SafeDoubleToInt64((double)(house.Price / 100) * 0.05),
			cars = num,
			infoPrice = num2
		};
	}

	private static RieltBizRow? GetBusinessData(Business? business)
	{
		if (business == null)
		{
			return null;
		}
		int num = (BusinessInfoPrices.ContainsKey(business.Type) ? BusinessInfoPrices[business.Type] : BuyPrice);
		return new RieltBizRow
		{
			id = business.ID,
			type = business.Type,
			price = business.SellPrice,
			tax = PriceMath.SafeDoubleToInt64((double)business.SellPrice / 100.0 * business.Tax),
			infoPrice = num
		};
	}

	public static void OnPayDay(List<House> houses, List<Business> businesses)
	{
		if (OpenInterfacePlayer.Count == 0)
		{
			return;
		}
		List<RieltHouseRow> list = new List<RieltHouseRow>();
		foreach (House house in houses)
		{
			if (house.Type != 7)
			{
				RieltHouseRow houseData = GetHouseData(house);
				if (houseData != null)
				{
					list.Add(houseData);
				}
			}
		}
		List<RieltBizRow> list2 = new List<RieltBizRow>();
		foreach (Business business in businesses)
		{
			RieltBizRow businessData = GetBusinessData(business);
			if (businessData != null)
			{
				list2.Add(businessData);
			}
		}
		if (list.Count == 0 && list2.Count == 0)
		{
			return;
		}
		foreach (ExtPlayer item in OpenInterfacePlayer.Distinct().ToList())
		{
			if (!item.IsCharacterData())
			{
				continue;
			}
			CharacterData characterData = item.GetCharacterData();
			if (characterData != null)
			{
				ShownHouseIds.TryGetValue(characterData.UUID, out HashSet<int> shownHouses);
				ShownBizKeys.TryGetValue(characterData.UUID, out HashSet<string> shownBiz);
				List<RieltHouseRow> list3 = list.Where((RieltHouseRow h) => h != null && h.id != null && (shownHouses == null || !shownHouses.Contains(Convert.ToInt32(h.id)))).ToList();
				List<RieltBizRow> list4 = list2.Where((RieltBizRow b) => b != null && b.id != null && b.type != null && (shownBiz == null || !shownBiz.Contains(BizKey(b.type, b.id)))).ToList();
				if (list3.Count != 0 || list4.Count != 0)
				{
					ClientEvents.client_rieltagency_addRange(item, (list3.Count > 0) ? EventJson.Of(list3) : "[]", (list4.Count > 0) ? EventJson.Of(list4) : "[]");
					RememberCatalog(item, list3, list4);
				}
			}
		}
	}

	public static async Task OnBuy(ExtPlayer player, int id, int type)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await OnBuy(live, id, type);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\Rieltagency\\Repository.cs", 368) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int price;
		if (type == 0)
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == id);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFindHome), 3000);
				return;
			}
			if (house.IsOwned)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HomeAlreadyBought), 3000);
				return;
			}
			price = (HouseInfoPrices.ContainsKey(house.Type) ? HouseInfoPrices[house.Type] : Convert.ToInt32(BuyPrice * (house.Type + 1)));
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				return;
			}
			string operationKey = EconomyOperationKeys.ForAttempt("rieltagency", "buy_info", characterData.UUID, $"{type}:{id}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "rieltagency", "buy_info", price, $"buyRieltagency({id},{type})")))
			{
				return;
			}
			ClientEvents.client_rieltagency_addBlip(player, 374, 82, id, house.Position.X, house.Position.Y, LangFunc.GetText(LangType.Ru, DataName.Rieltorskoye));
		}
		else if (type == 16)
		{
			AtmData atm = NeptuneEvo.Atms.Repository.GetById((uint)id);
			if (atm == null || atm.IsOwner() || atm.Position == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFindBiz), 3000);
				return;
			}
			price = (BusinessInfoPrices.ContainsKey(16) ? BusinessInfoPrices[16] : BuyPrice);
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				return;
			}
			string operationKey2 = EconomyOperationKeys.ForAttempt("rieltagency", "buy_info", characterData.UUID, $"{type}:{id}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey2, "rieltagency", "buy_info", price, $"buyRieltagency({id},{type})")))
			{
				return;
			}
			ClientEvents.client_rieltagency_addBlip(player, 464, 82, id, atm.Position.X, atm.Position.Y, LangFunc.GetText(LangType.Ru, DataName.Rieltorskoye));
		}
		else
		{
			if (!BusinessManager.BizList.ContainsKey(id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotFindBiz), 3000);
				return;
			}
			Business business = BusinessManager.BizList[id];
			if (business.IsOwner())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizAlreadyBought), 3000);
				return;
			}
			price = (BusinessInfoPrices.ContainsKey(business.Type) ? BusinessInfoPrices[business.Type] : BuyPrice);
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				return;
			}
			string operationKey3 = EconomyOperationKeys.ForAttempt("rieltagency", "buy_info", characterData.UUID, $"{type}:{id}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey3, "rieltagency", "buy_info", price, $"buyRieltagency({id},{type})")))
			{
				return;
			}
			ClientEvents.client_rieltagency_addBlip(player, 464, 82, id, business.EnterPoint.X, business.EnterPoint.Y, LangFunc.GetText(LangType.Ru, DataName.Rieltorskoye));
		}
		EventSys.SendCoolMsg(player, "Риэлтор", "Покупка информации", LangFunc.GetText(LangType.Ru, DataName.YouBoughtInfo) ?? "", "", 15000);
		NeptuneEvo.BattlePass.Repository.UpdateReward(player, 43);
		GameLog.Money($"player({characterData.UUID})", $"buyRieltagency({type})", price, $"buyRieltagency({id},{type}))");
	}
}
