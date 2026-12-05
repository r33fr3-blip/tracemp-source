using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Property.House;

public class Repository
{
	public static void GetHouseData(ExtPlayer player, int houseId = 0)
	{
		SessionData sessionData = player.GetSessionData();
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || accountData == null || characterData == null)
		{
			ClientEvents.client_phone_house_init(player, EventJson.Of(new List<string>()), EventJson.Of(new List<PhoneCarRow>()), EventJson.Of(new Dictionary<string, ClientphoneHouseInitA2Item>()), EventJson.Of(new ClientphoneHouseInitA3Payload()), EventJson.Of(new ClientphoneHouseInitA4Payload
			{
				X = 0,
				Y = 0,
				Z = 0
			}), EventJson.Of(new Dictionary<int, ClientphoneHouseInitA5Item>()), EventJson.Of(new List<ClientphoneHouseInitA6Item>()));
			return;
		}
		List<string> list = new List<string> { "Garage" };
		Dictionary<string, ClientphoneHouseInitA2Item> dictionary = new Dictionary<string, ClientphoneHouseInitA2Item>();
		ClientphoneHouseInitA3Payload clientphoneHouseInitA3Payload = new ClientphoneHouseInitA3Payload();
		Vector3 vector = new Vector3();
		Dictionary<int, ClientphoneHouseInitA5Item> value = new Dictionary<int, ClientphoneHouseInitA5Item>();
		string ownerName = string.Empty;
		List<ClientphoneHouseInitA6Item> list2 = new List<ClientphoneHouseInitA6Item>();
		List<string> list3 = new List<string>();
		NeptuneEvo.Houses.House house = null;
		if (houseId > 0)
		{
			house = HouseManager.GetHouseByIdForOwner(houseId, characterData.UUID);
		}
		if (house == null)
		{
			house = HouseManager.GetHouseFromInsideGarage(player);
		}
		if (house == null)
		{
			house = (from h in HouseManager.GetOwnedHouses(player)
				orderby h.ID
				select h).FirstOrDefault();
		}
		if (house == null)
		{
			house = HouseManager.GetHouse(player);
		}
		sessionData.SelectData.SelectedHouse = house?.ID ?? (-1);
		Garage garage = house?.GetGarageData();
		bool inPark = false;
		bool flag = false;
		ResidentData residentData = new ResidentData();
		if (house != null)
		{
			list3 = house.GetVehiclesCarAndAirNumber();
			ownerName = house.Owner;
			flag = house.IsOwner(player);
			clientphoneHouseInitA3Payload.id = house.ID;
			clientphoneHouseInitA3Payload.isOwner = flag;
			bool flag2 = garage?.InGarage(player) ?? false;
			if (!flag && house.Roommates.ContainsKey(characterData.UUID))
			{
				residentData = house.Roommates[characterData.UUID];
			}
			if ((garage != null && (flag || residentData.isPark)) & flag2)
			{
				list.Add("inGarage");
				if (garage.Type != 6)
				{
					if (house.OpenInterface == string.Empty)
					{
						list.Add("inPark");
						house.OpenInterface = sessionData.Name;
					}
					else
					{
						clientphoneHouseInitA3Payload.useGarage = house.OpenInterface;
					}
				}
			}
			if (garage != null)
			{
				clientphoneHouseInitA3Payload.garageType = garage.Type;
				value = GarageManager.GarageTypes.ToDictionary((KeyValuePair<int, GarageType> kv) => kv.Key, (KeyValuePair<int, GarageType> kv) => new ClientphoneHouseInitA5Item
				{
					MaxCars = kv.Value.MaxCars,
					Price = kv.Value.Price,
					IsDonate = kv.Value.IsDonate
				});
			}
		}
		else
		{
			list3 = VehicleManager.GetVehiclesCarAndAirNumberToPlayer(characterData.UUID);
		}
		if (house != null)
		{
			inPark = garage != null && (garage.Type == -1 || garage.Type == 6);
			bool flag3 = house.ID == characterData.InsideHouseID;
			if (flag3 && !FurnitureManager.HouseFurnitures.ContainsKey(house.ID))
			{
				if (Trigger.IsOnMainThread)
				{
					int hid = house.ID;
					_ = characterData.UUID;
					if (Trigger.SetDefaultTask((CancellationToken ct) =>
					{
						FurnitureManager.EnsureHouseFurniture(hid);
						Trigger.SetMainTask(() =>
						{
							GetHouseData(player, houseId);
						}, "GetHouseData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 144);
						return Task.CompletedTask;
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetHouseData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 141) == TaskQueueAdmitResult.Accepted)
					{
						return;
					}
				}
				else
				{
					FurnitureManager.EnsureHouseFurniture(house.ID);
				}
			}
			if (flag3 && FurnitureManager.HouseFurnitures.ContainsKey(house.ID))
			{
				foreach (HouseFurniture value3 in FurnitureManager.HouseFurnitures[house.ID].Values)
				{
					list2.Add(new ClientphoneHouseInitA6Item
					{
						Id = value3.Id,
						Name = value3.Name,
						IsSet = value3.IsSet,
						Model = value3.Model
					});
				}
			}
			if (!flag)
			{
				list.Add("leavehouse");
			}
			vector = house.Position;
			clientphoneHouseInitA3Payload.price = house.Price;
			clientphoneHouseInitA3Payload.sellPrice = Wallet.GetPriceToVip(player, house.Price);
			if (flag)
			{
				list.Add("upgrades");
			}
			if (flag3 && (flag || residentData.isFurniture))
			{
				list.Add("furniture");
			}
			if (flag3 & flag)
			{
				list.Add("removeall");
			}
			if (flag || house.Roommates.ContainsKey(characterData.UUID))
			{
				list.Add("lock");
			}
			if (flag)
			{
				list.Add("roommates");
				foreach (KeyValuePair<int, ResidentData> roommate in house.Roommates)
				{
					if (Main.PlayerNames.TryGetValue(roommate.Key, out string value2) && !string.IsNullOrEmpty(value2))
					{
						dictionary[value2] = new ClientphoneHouseInitA2Item
						{
							isFurniture = roommate.Value.isFurniture,
							isPark = roommate.Value.isPark,
							Date = roommate.Value.Date
						};
					}
				}
				list.Add("sell");
			}
			clientphoneHouseInitA3Payload.Healkit = house.Healkit;
			clientphoneHouseInitA3Payload.Alarm = house.Alarm;
			clientphoneHouseInitA3Payload.PersonalMechanic = house.PersonalMechanic;
			clientphoneHouseInitA3Payload.Locked = house.Locked;
			long num = ((house.Price == 0L) ? 0 : PriceMath.SafeDoubleToInt64((double)house.Price / 100.0 * 0.05));
			if (house.BankID > 0 && !Bank.Accounts.ContainsKey(house.BankID) && Trigger.IsOnMainThread)
			{
				int bankId = house.BankID;
				if (Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					Bank.EnsureAccountLoaded(bankId);
					Trigger.SetMainTask(() =>
					{
						GetHouseData(player, houseId);
					}, "GetHouseData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 216);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetHouseData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 213) == TaskQueueAdmitResult.Accepted)
				{
					return;
				}
			}
			long balance = Bank.GetBalance(house.BankID);
			clientphoneHouseInitA3Payload.taxHour = num;
			clientphoneHouseInitA3Payload.housePaid = (int)((balance != 0L && num != 0L) ? Math.Min(2147483647L, balance / num) : 0);
			OrganizationData organizationData = player.GetOrganizationData();
			bool flag4 = false;
			bool flag5 = false;
			if (flag && organizationData != null && organizationData.IsLeader(characterData.UUID) && house.Type >= 0 && house.Type < HouseManager.HouseTypeList.Count)
			{
				HouseType houseType = HouseManager.HouseTypeList[house.Type];
				if (houseType.CraftPosition != null && houseType.StoragePosition != null)
				{
					flag4 = true;
				}
				flag5 = organizationData.HouseId == house.ID;
			}
			clientphoneHouseInitA3Payload.canSetOrgHouse = flag4;
			clientphoneHouseInitA3Payload.isOrgHq = flag5;
			if (flag && house.PersonalMechanic)
			{
				clientphoneHouseInitA3Payload.personalMechanicActive = true;
			}
		}
		List<PhoneCarRow> carToHouse = NeptuneEvo.Players.Phone.Cars.Repository.GetCarToHouse(player, ownerName, list3, garage, inPark, holderOnly: true);
		ClientEvents.client_phone_house_init(player, EventJson.Of(list), EventJson.Of(carToHouse), EventJson.Of(dictionary), EventJson.Of(clientphoneHouseInitA3Payload), EventJson.Of(new ClientphoneHouseInitA4Payload
		{
			X = vector.X,
			Y = vector.Y,
			Z = vector.Z
		}), EventJson.Of(value), EventJson.Of(list2));
	}

	public static void MoneyOperation(ExtPlayer player, string type, long amount)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int selectedHouse = sessionData.SelectData.SelectedHouse;
		NeptuneEvo.Houses.House house = HouseManager.ResolveOwnedHouse(player, selectedHouse);
		if (house == null || !house.IsOwner(player) || house.BankID <= 0 || characterData.Bank <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
			return;
		}
		if (Trigger.IsOnMainThread && (!Bank.Accounts.ContainsKey(house.BankID) || !Bank.Accounts.ContainsKey(characterData.Bank)))
		{
			int houseBank = house.BankID;
			int playerBank = characterData.Bank;
			string hopType = type;
			long hopAmount = amount;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				Bank.EnsureAccountLoaded(houseBank);
				Bank.EnsureAccountLoaded(playerBank);
				Trigger.SetMainTask(() =>
				{
					MoneyOperation(player, hopType, hopAmount);
				}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 280);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 276) == TaskQueueAdmitResult.Accepted)
			{
				return;
			}
		}
		type = (type ?? string.Empty).Trim().ToLowerInvariant();
		if (type != "tax")
		{
			return;
		}
		int days = (int)amount;
		if (days < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
			return;
		}
		int maxDays = ATM.GetMaxDays(player);
		if (days > maxDays)
		{
			days = maxDays;
		}
		long num = ((house.Price == 0L) ? 0 : Convert.ToInt64((double)house.Price / 100.0 * 0.05));
		if (num <= 0)
		{
			return;
		}
		long payAmount = num * 24 * days;
		long balance = Bank.GetBalance(house.BankID);
		long num2 = (long)((double)house.Price / 100.0 * 0.05 * 24.0 * (double)maxDays);
		if (balance + payAmount > num2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
			return;
		}
		int fromBank = characterData.Bank;
		int toBank = house.BankID;
		int hid = house.ID;
		int ownerUuid = characterData.UUID;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = await PropertyOwnershipStore.PayPropertyTaxAsync(OwnershipAssetKind.house, hid, ownerUuid, toBank, fromBank, () => BankTransferStore.TryTransferAsync(fromBank, toBank, payAmount, 0L, player)).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!ok)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				}
				else
				{
					GameLog.Money($"bank({fromBank})", $"bank({toBank})", payAmount, $"houseTaxPay({hid})");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за дом #{hid} на {days} д. ({Wallet.Format(payAmount)}$)", 3000);
					GetHouseData(player, hid);
				}
			}, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 324).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MoneyOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Property\\Houses\\Repository.cs", 319) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}
}
