using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Config;
using NeptuneEvo.Character.Config.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Property.House;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Cars;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Phone.Cars");

	private const float VehicleCallPointRadius = 10f;

	private const int PhoneCarFavoritesMax = 40;

	public static void GetCarData(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				GetCarData(player);
			}, "GetCarData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Repository.cs", 38);
		}
		else
		{
			GetCarData(player, prepared: false);
		}
	}

	private static void GetCarData(ExtPlayer player, bool prepared)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (player.GetAccountData() == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		string empty = string.Empty;
		List<string> list = CollectPhoneVehicleNumbers(characterData.UUID);
		if (list.Any((string number) =>
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(number);
			return (vehicleToNumberCached != null) ? (vehicleToNumberCached.Components == null) : VehicleManager.IsVehicleToNumber(number);
		}))
		{
			if (prepared)
			{
				ClientEvents.client_phone_cars_error(player);
				return;
			}
			List<string> numbers = list.ToList();
			int value = player.Value;
			int sessionGeneration = sessionData.SessionGeneration;
			Func<CancellationToken, Task> action = async (CancellationToken ct) =>
			{
				bool succeeded = false;
				try
				{
					foreach (string number in numbers)
					{
						ct.ThrowIfCancellationRequested();
						await VehicleManager.EnsureVehicleLoadedAsync(number).ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.VehicleData.Models.VehicleData data = VehicleManager.GetVehicleToNumberCached(number);
						if (data == null)
						{
							if (VehicleManager.IsVehicleToNumber(number))
							{
								throw new InvalidOperationException("Phone vehicle could not be loaded");
							}
						}
						else
						{
							await VehicleManager.EnsureComponentsLoadedAsync(data).ConfigureAwait(continueOnCapturedContext: false);
							if (data.Components == null)
							{
								throw new InvalidOperationException("Phone vehicle components could not be loaded");
							}
						}
					}
					ct.ThrowIfCancellationRequested();
					succeeded = true;
				}
				catch (Exception ex)
				{
					Log.Write("Phone vehicle preparation failed: " + ex.GetType().Name);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.Exists && player.GetSessionData() == sessionData && player.GetCharacterData() == characterData)
					{
						if (succeeded)
						{
							GetCarData(player, prepared: true);
						}
						else
						{
							ClientEvents.client_phone_cars_error(player);
						}
					}
				}, "GetCarData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Repository.cs", 109).ConfigureAwait(continueOnCapturedContext: false);
			};
			string coalesceKey = $"phone-cars:{value}:{sessionGeneration}:{characterData.UUID}";
			if (TaskQueue.EnqueueDefault(action, null, value, sessionGeneration, default, 30000, TaskQueueWorkPolicy.SingleFlightJoin, "GetCarData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Repository.cs", 85, coalesceKey) == TaskQueueAdmitResult.Rejected)
			{
				ClientEvents.client_phone_cars_error(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			House house = HouseManager.ResolveGarageContextHouse(player);
			Garage garage = house?.GetGarageData();
			bool inPark = false;
			bool flag = false;
			if (house != null)
			{
				empty = house.Owner;
				inPark = garage != null && (garage.Type == -1 || garage.Type == 6);
				flag = garage?.InGarage(player) ?? false;
			}
			else
			{
				empty = sessionData.Name;
			}
			List<PhoneCarRow> list2 = new List<PhoneCarRow>();
			RentData rentData = sessionData.RentData;
			List<string> list3 = PhoneCarFavoritesOf(player);
			if (rentData != null)
			{
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(rentData.Model ?? "");
				list2.Add(new PhoneCarRow
				{
					category = "rent",
					model = rentData.Model,
					name = ((vehInfoData == null) ? rentData.Model : vehInfoData.name),
					number = rentData.Number,
					date = rentData.Date,
					rentPrice = Rentcar.GetRentCarCash((int)NeptuneEvo.Premium.Repository.GetTier(player), characterData.LVL, rentData.Price),
					isJob = rentData.IsJob,
					fuel = (vehInfoData?.fuel ?? "Regular"),
					isFavorite = IsPhoneCarFavorite(list3, rentData.Number)
				});
			}
			list2.AddRange(GetCarToHouse(player, empty, list, garage, inPark, holderOnly: true, list3));
			ClientphoneCarsInitA3Payload clientphoneCarsInitA3Payload = AppendOrganizationPhoneVehicles(player, list2, list3);
			if (garage != null && garage.Type >= 0 && garage.Type < GarageManager.GarageTypes.Count)
			{
				clientphoneCarsInitA3Payload.totalSlots = GarageManager.GarageTypes[garage.Type].MaxCars;
			}
			else
			{
				clientphoneCarsInitA3Payload.totalSlots = 0;
			}
			clientphoneCarsInitA3Payload.nearCallPoint = flag || IsNearVehicleCallPoint(player, garage);
			ClientEvents.client_phone_cars_init(player, EventJson.Of(list2), flag, empty == sessionData.Name, EventJson.Of(clientphoneCarsInitA3Payload));
		}
	}

	public static void SendCallContext(ExtPlayer player)
	{
		if (!(player == null))
		{
			SessionData? sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null)
			{
				House? house = HouseManager.ResolveGarageContextHouse(player);
				Garage garage = house?.GetGarageData();
				bool flag = house != null && garage != null && garage.InGarage(player);
				bool value = flag || IsNearVehicleCallPoint(player, garage);
				ClientEvents.client_phone_cars_callContext(player, flag, value);
			}
		}
	}

	private static bool IsNearVehicleCallPoint(ExtPlayer player, Garage? garage)
	{
		if (player == null)
		{
			return false;
		}
		Vector3 position = player.Position;
		if (garage != null && Vector3.Distance(position, garage.Position) <= 10f)
		{
			return true;
		}
		ParkingZoneData closestParkingBot = Rentcar.GetClosestParkingBot(position);
		if (closestParkingBot != null && Vector3.Distance(position, closestParkingBot.Position) <= 10f)
		{
			return true;
		}
		return false;
	}

	private static List<string> PhoneCarFavoritesOf(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return new List<string>();
		}
		CharacterData characterData2 = characterData;
		if (characterData2.ChatData == null)
		{
			ChatData chatData = (characterData2.ChatData = new ChatData());
		}
		characterData.ChatData.NormalizeVoiceVolumes();
		List<string> list = (from item in characterData.ChatData.PhoneCarFavorites
			where !string.IsNullOrWhiteSpace(item)
			select item.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(40).ToList();
		characterData.ChatData.PhoneCarFavorites = list;
		return list;
	}

	private static bool IsPhoneCarFavorite(List<string> favorites, string? number)
	{
		if (favorites == null || favorites.Count == 0 || string.IsNullOrWhiteSpace(number))
		{
			return false;
		}
		return favorites.Any((string item) => string.Equals(item, number, StringComparison.OrdinalIgnoreCase));
	}

	public static void ToggleFavorite(ExtPlayer player, string number)
	{
		if (string.IsNullOrWhiteSpace(number))
		{
			return;
		}
		number = number.Trim();
		if (number.Length > 16)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<string> list = PhoneCarFavoritesOf(player);
		int num = list.FindIndex((string item) => string.Equals(item, number, StringComparison.OrdinalIgnoreCase));
		if (num >= 0)
		{
			list.RemoveAt(num);
		}
		else
		{
			if (list.Count >= 40)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Список избранного заполнен", 3000);
				return;
			}
			if (!player.IsTimeouted("phone.car.favorite", 1))
			{
				return;
			}
			list.Add(number);
		}
		characterData.ChatData.PhoneCarFavorites = list;
		int uuid = characterData.UUID;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await NeptuneEvo.Character.Config.Repository.Save(db, player, uuid);
			}
			catch (Exception arg)
			{
				Log.Write($"PhoneCarFavoritesToggle DB Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ToggleFavorite", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Repository.cs", 266) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		else
		{
			GetCarData(player);
		}
	}

	public static void MergeFavorites(ExtPlayer player, string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return;
		}
		List<string> list;
		try
		{
			list = JsonConvert.DeserializeObject<List<string>>(json);
		}
		catch
		{
			return;
		}
		if (list == null || list.Count == 0)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<string> list2 = PhoneCarFavoritesOf(player);
		bool flag = false;
		foreach (string item in list)
		{
			if (string.IsNullOrWhiteSpace(item))
			{
				continue;
			}
			string text = item.Trim();
			if (text.Length <= 16 && !IsPhoneCarFavorite(list2, text))
			{
				if (list2.Count >= 40)
				{
					break;
				}
				list2.Add(text);
				flag = true;
			}
		}
		if (flag)
		{
			characterData.ChatData.PhoneCarFavorites = list2;
			int uuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await NeptuneEvo.Character.Config.Repository.Save(db, player, uuid);
				}
				catch (Exception arg)
				{
					Log.Write($"PhoneCarFavoritesMerge DB Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MergeFavorites", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Cars\\Repository.cs", 331) == TaskQueueAdmitResult.Accepted)
			{
				GetCarData(player);
			}
		}
	}

	private static ClientphoneCarsInitA3Payload BuildFamilyTabMeta(ExtPlayer player)
	{
		ClientphoneCarsInitA3Payload clientphoneCarsInitA3Payload = new ClientphoneCarsInitA3Payload
		{
			inOrg = false,
			totalCount = 0,
			visibleCount = 0,
			familyEmptyReason = null
		};
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = "no_org";
			return clientphoneCarsInitA3Payload;
		}
		clientphoneCarsInitA3Payload.inOrg = true;
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = "no_org";
			return clientphoneCarsInitA3Payload;
		}
		int count = organizationData.Vehicles.Count;
		clientphoneCarsInitA3Payload.totalCount = count;
		if (count == 0)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = "no_vehicles";
			return clientphoneCarsInitA3Payload;
		}
		int num = 0;
		int num2 = 0;
		foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in organizationData.Vehicles)
		{
			if (organizationMemberData.Rank >= vehicle.Value.rank)
			{
				num++;
				if (Ticket.IsVehicleTickets(vehicle.Key, VehicleTicketType.Organization))
				{
					num2++;
				}
			}
		}
		if (num == 0)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = "rank_blocked";
			return clientphoneCarsInitA3Payload;
		}
		if (num2 == num)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = "all_ticketed";
			return clientphoneCarsInitA3Payload;
		}
		return clientphoneCarsInitA3Payload;
	}

	private static ClientphoneCarsInitA3Payload AppendOrganizationPhoneVehicles(ExtPlayer player, List<PhoneCarRow> carsOwnerData, List<string>? favoriteKeys = null)
	{
		ClientphoneCarsInitA3Payload clientphoneCarsInitA3Payload = BuildFamilyTabMeta(player);
		int num = 0;
		if (favoriteKeys == null)
		{
			favoriteKeys = new List<string>();
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			clientphoneCarsInitA3Payload.visibleCount = 0;
			return clientphoneCarsInitA3Payload;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			clientphoneCarsInitA3Payload.visibleCount = 0;
			return clientphoneCarsInitA3Payload;
		}
		foreach (KeyValuePair<string, OrganizationVehicleData> vehicle in organizationData.Vehicles)
		{
			string key = vehicle.Key;
			OrganizationVehicleData value = vehicle.Value;
			if (organizationMemberData.Rank >= value.rank && !Ticket.IsVehicleTickets(key, VehicleTicketType.Organization))
			{
				ExtVehicle extVehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, key);
				ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.OrganizationGarage, key);
				if ((object)extVehicle == null)
				{
					extVehicle = vehicleToNumber;
				}
				ExtVehicle extVehicle2 = extVehicle;
				VehicleLocalData? obj = (((object)extVehicle2 != null) ? extVehicle2.GetVehicleLocalData() : null);
				bool flag = obj != null && obj.Access == VehicleAccess.OrganizationGarage;
				bool flag2 = extVehicle != null;
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(value.model);
				string name = vehInfoData?.name ?? value.model;
				string fuel = vehInfoData?.fuel ?? "Regular";
				carsOwnerData.Add(new PhoneCarRow
				{
					category = "family",
					model = value.model,
					name = name,
					number = key,
					rank = value.rank,
					isCreate = flag2,
					ticket = false,
					fuel = fuel,
					inGarage = flag,
					isFavorite = IsPhoneCarFavorite(favoriteKeys, key)
				});
				num++;
			}
		}
		clientphoneCarsInitA3Payload.visibleCount = num;
		if (num > 0)
		{
			clientphoneCarsInitA3Payload.familyEmptyReason = null;
		}
		return clientphoneCarsInitA3Payload;
	}

	private static List<string> CollectPhoneVehicleNumbers(int ownerUuid)
	{
		return VehicleManager.GetVehiclesCarAndAirNumberToPlayer(ownerUuid);
	}

	public static void SpawnFamilyVehicle(ExtPlayer player, string number)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семейный транспорт можно взять только у парковщика.", 4000);
		ClientEvents.client_phone_cars_error(player);
	}

	public static void SetFamilyVehicleGps(ExtPlayer player, string number)
	{
		if (string.IsNullOrEmpty(number))
		{
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData != null && organizationData.Vehicles.ContainsKey(number) && organizationMemberData.Rank >= organizationData.Vehicles[number].rank)
		{
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, number);
			if (vehicleToNumber == null || !Main.SafeEntityExists(vehicleToNumber))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist), 3000);
				return;
			}
			ClientEvents.createWaypoint(player, vehicleToNumber.Position.X, vehicleToNumber.Position.Y);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GPSOtmechenoCarFraction), 3000);
		}
	}

	public static List<PhoneCarRow> GetCarToHouse(ExtPlayer player, string ownerName, List<string> vehiclesNumber, Garage? garage = null, bool inPark = false, bool holderOnly = false, List<string>? favoriteKeys = null)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return new List<PhoneCarRow>();
			}
			CharacterData characterData = player.GetCharacterData();
			if (favoriteKeys == null)
			{
				favoriteKeys = new List<string>();
			}
			List<PhoneCarRow> list = new List<PhoneCarRow>();
			foreach (string item in vehiclesNumber)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(item);
				if (vehicleData == null || (holderOnly && (characterData == null || vehicleData.OwnerUuid != characterData.UUID)))
				{
					continue;
				}
				House house = ((vehicleData.HomeId > 0) ? HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId) : null);
				Garage garage2 = house?.GetGarageData() ?? garage;
				int num = -1;
				if (garage2 != null)
				{
					num = (from cs in garage2.CarSlots
						where cs.Value == vehicleData.SqlId
						select cs.Key).FirstOrDefault();
				}
				if (garage2 == null || !garage2.CarSlots.ContainsKey(num) || garage2.CarSlots[num] != vehicleData.SqlId)
				{
					num = -1;
				}
				if (inPark)
				{
					num = 0;
				}
				bool flag = house != null && house.PersonalMechanic && garage2 != null && garage2.IsCarNumber(vehicleData.SqlId) && house.CanUsePersonalMechanic(player) && characterData != null && vehicleData.OwnerUuid == characterData.UUID;
				BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleData.Model ?? "");
				string name = ((vehInfoData != null) ? (vehInfoData.name ?? vehicleData.Model ?? "") : (vehicleData.Model ?? ""));
				string fuel = vehInfoData?.fuel ?? "Regular";
				VehicleManager.EnsureComponentsLoaded(vehicleData);
				if (vehicleData.Components == null && vehicleData.SqlId > 0 && !Trigger.IsOnMainThread)
				{
					VehicleManager.EnsureComponentsLoadedAsync(vehicleData).GetAwaiter().GetResult();
				}
				VehicleCustomization components = vehicleData.Components;
				if (components != null)
				{
					object color;
					if (components.ColorAdditional > 0)
					{
						color = components.ColorAdditional;
					}
					else
					{
						color = ((components.PrimModColor == -1) ? ((object)components.PrimColor) : ((object)components.PrimModColor));
					}
					long num2 = 0L;
					string key = vehicleData.Model ?? "";
					if (BusinessManager.VehInfosData.ContainsKey(key))
					{
						num2 = Wallet.GetPriceToVip(player, BusinessManager.VehInfosData[key].price);
					}
					bool flag2 = Ticket.IsVehicleTickets(vehicleData.SqlId);
					bool flag3 = VehicleManager.IsVehicleLockedForPlayer(player, vehicleData);
					bool flag4 = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(garage2?.IsGarageToNumber(vehicleData.SqlId));
					bool flag5 = !flag4 && NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Personal, item);
					string text = null;
					if (VehicleManager.IsPersonalVehicleDestroyed(vehicleData))
					{
						text = "destroyed";
					}
					else if ((flag3 | flag2) || vehicleData.Impounded)
					{
						text = VehicleManager.GetVehicleLockReasonCode(player, vehicleData);
					}
					list.Add(new PhoneCarRow
					{
						category = "personal",
						sqlId = vehicleData.SqlId,
						model = vehicleData.Model,
						name = name,
						number = item,
						isCarGarage = flag4,
						place = num,
						ticket = Ticket.IsVehicleTickets(vehicleData.SqlId),
						isAir = AirAutoRoom.isAirCar(vehicleData.Model ?? ""),
						isCreate = flag5,
						color = color,
						sell = num2,
						fuel = fuel,
						homeId = vehicleData.HomeId,
						isLocked = (flag3 || text == "destroyed"),
						personalMechanicSpawn = flag,
						impounded = vehicleData.Impounded,
						lockReason = text,
						isFavorite = IsPhoneCarFavorite(favoriteKeys, item)
					});
				}
			}
			return list;
		}
		catch
		{
		}
		return new List<PhoneCarRow>();
	}

	public static string GetTransferTargetsJson(ExtPlayer player, int autoId)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return "[]";
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(autoId);
		if (vehicleToAutoId == null || vehicleToAutoId.OwnerUuid != characterData.UUID)
		{
			return "[]";
		}
		if (AirAutoRoom.isAirCar(vehicleToAutoId.Model ?? ""))
		{
			return "[]";
		}
		List<object> list = new List<object>();
		foreach (House item in from h in HouseManager.GetOwnedHouses(player)
			orderby h.ID
			select h)
		{
			if (item.ID != vehicleToAutoId.HomeId)
			{
				Garage garageData = item.GetGarageData();
				if (garageData != null && garageData.Type >= 0 && garageData.Type < GarageManager.GarageTypes.Count)
				{
					int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
					int vehicleCountForHouse = VehicleManager.GetVehicleCountForHouse(item.ID, item.GetResidentUuids());
					list.Add(new
					{
						id = item.ID,
						houseType = item.Type,
						maxcars = maxCars,
						used = vehicleCountForHouse,
						free = Math.Max(0, maxCars - vehicleCountForHouse),
						disabled = (vehicleCountForHouse >= maxCars)
					});
				}
			}
		}
		return JsonConvert.SerializeObject(list);
	}

	public static void TransferToHouse(ExtPlayer player, int autoId, int targetHouseId)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(autoId);
		if (vehicleToAutoId == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (vehicleToAutoId.OwnerUuid != characterData.UUID)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (VehicleManager.IsVehicleLockedForPlayer(player, vehicleToAutoId))
		{
			DataName vehicleLockReason = VehicleManager.GetVehicleLockReason(player, vehicleToAutoId);
			string msg = ((vehicleLockReason == DataName.VehicleLockPremiumLimit) ? LangFunc.GetText(LangType.Ru, vehicleLockReason, GarageManager.GetParkingCallLimit(player)) : LangFunc.GetText(LangType.Ru, vehicleLockReason));
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		House houseByIdForOwner = HouseManager.GetHouseByIdForOwner(targetHouseId, characterData.UUID);
		if (houseByIdForOwner == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (!VehicleManager.TryTransferVehicleHome(vehicleToAutoId, houseByIdForOwner, player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		VehicleManager.TryUnimpoundForPlayer(player);
		int num = ((sessionData.SelectData.SelectedHouse > 0) ? sessionData.SelectData.SelectedHouse : targetHouseId);
		NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, num);
		GetCarData(player);
		ClientEvents.client_phone_cars_transferDone(player, num);
	}

	public static string GetArrestedCarsJson(ExtPlayer player)
	{
		if (player.GetSessionData() == null)
		{
			return "[]";
		}
		List<object> list = new List<object>();
		foreach (NeptuneEvo.VehicleData.Models.VehicleData item in VehicleManager.GetArrestedVehiclesForPlayer(player))
		{
			string name = BusinessManager.GetVehInfoData(item.Model ?? "")?.name ?? item.Model ?? "";
			list.Add(new
			{
				sqlId = item.SqlId,
				model = item.Model,
				name = name,
				number = item.Number,
				homeId = 0,
				isLocked = true,
				sell = 1L,
				isAir = false,
				isRent = false
			});
		}
		return JsonConvert.SerializeObject(list);
	}

	public static string GetArrestedTransferTargetsJson(ExtPlayer player)
	{
		if (player.GetCharacterData() == null)
		{
			return "[]";
		}
		int count = VehicleManager.GetArrestedVehiclesForPlayer(player).Count;
		if (count == 0)
		{
			return "[]";
		}
		List<object> list = new List<object>();
		foreach (House item in from h in HouseManager.GetOwnedHouses(player)
			orderby h.ID
			select h)
		{
			Garage garageData = item.GetGarageData();
			if (garageData != null && garageData.Type >= 0 && garageData.Type < GarageManager.GarageTypes.Count)
			{
				int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
				int vehicleCountForHouse = VehicleManager.GetVehicleCountForHouse(item.ID, item.GetResidentUuids());
				int num = Math.Max(0, maxCars - vehicleCountForHouse);
				list.Add(new
				{
					id = item.ID,
					houseType = item.Type,
					maxcars = maxCars,
					used = vehicleCountForHouse,
					free = num,
					required = count,
					disabled = (num < count)
				});
			}
		}
		return JsonConvert.SerializeObject(list);
	}

	public static string GetArrestedSingleTransferTargetsJson(ExtPlayer player)
	{
		if (player.GetCharacterData() == null)
		{
			return "[]";
		}
		List<object> list = new List<object>();
		foreach (House item in from h in HouseManager.GetOwnedHouses(player)
			orderby h.ID
			select h)
		{
			Garage garageData = item.GetGarageData();
			if (garageData != null && garageData.Type >= 0 && garageData.Type < GarageManager.GarageTypes.Count)
			{
				int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
				int vehicleCountForHouse = VehicleManager.GetVehicleCountForHouse(item.ID, item.GetResidentUuids());
				int num = Math.Max(0, maxCars - vehicleCountForHouse);
				list.Add(new
				{
					id = item.ID,
					houseType = item.Type,
					maxcars = maxCars,
					used = vehicleCountForHouse,
					free = num,
					required = 1,
					disabled = (num < 1)
				});
			}
		}
		return JsonConvert.SerializeObject(list);
	}

	public static void SendArrestedList(ExtPlayer player)
	{
		ClientEvents.client_phone_cars_arrestedList(player, GetArrestedCarsJson(player));
	}

	public static void SyncAfterHouseOwnershipLost(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			SendArrestedList(player);
			GetCarData(player);
		}
	}

	public static void NotifyAndSyncHouseLossArrested(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			int count = VehicleManager.GetArrestedVehiclesForPlayer(player).Count;
			if (count > 0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HouseSoldVehiclesArrested, count), 6000);
				SyncAfterHouseOwnershipLost(player);
				sessionData.HouseData.HouseLossArrestedNotified = true;
			}
		}
	}

	public static void TransferArrestedAll(ExtPlayer player, int targetHouseId)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		List<NeptuneEvo.VehicleData.Models.VehicleData> arrestedVehiclesForPlayer = VehicleManager.GetArrestedVehiclesForPlayer(player);
		if (arrestedVehiclesForPlayer.Count == 0)
		{
			SendArrestedList(player);
			return;
		}
		House houseByIdForOwner = HouseManager.GetHouseByIdForOwner(targetHouseId, characterData.UUID);
		if (houseByIdForOwner == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		Garage garageData = houseByIdForOwner.GetGarageData();
		if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
		int num = Math.Max(0, maxCars - VehicleManager.GetVehicleCountForHouse(houseByIdForOwner.ID, houseByIdForOwner.GetResidentUuids()));
		if (num < arrestedVehiclesForPlayer.Count)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ArrestedGarageNotEnoughSlots, arrestedVehiclesForPlayer.Count, num), 5000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		int num2 = VehicleManager.TryRestoreAllArrestedToHouse(player, targetHouseId);
		if (num2 <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ArrestedVehiclesTransferred, num2, targetHouseId), 5000);
		SendArrestedList(player);
		int houseId = ((sessionData.SelectData.SelectedHouse > 0) ? sessionData.SelectData.SelectedHouse : targetHouseId);
		NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, houseId);
		GetCarData(player);
	}

	public static void TransferArrestedToHouse(ExtPlayer player, int autoId, int targetHouseId)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(autoId);
		if (vehicleToAutoId == null || !VehicleManager.IsArrestedHouseLossVehicle(vehicleToAutoId, characterData.UUID))
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		House houseByIdForOwner = HouseManager.GetHouseByIdForOwner(targetHouseId, characterData.UUID);
		if (houseByIdForOwner == null)
		{
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		if (!VehicleManager.TryRestoreArrestedToHouse(vehicleToAutoId, houseByIdForOwner, player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GarageError), 3000);
			ClientEvents.client_phone_cars_error(player);
			return;
		}
		SendArrestedList(player);
		int houseId = ((sessionData.SelectData.SelectedHouse > 0) ? sessionData.SelectData.SelectedHouse : targetHouseId);
		NeptuneEvo.Players.Phone.Property.House.Repository.GetHouseData(player, houseId);
		GetCarData(player);
	}
}
