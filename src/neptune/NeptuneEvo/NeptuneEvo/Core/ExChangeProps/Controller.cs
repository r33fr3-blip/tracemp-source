using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core.ExChangeProps.Classes;
using NeptuneEvo.Core.ExChangeProps.Enums;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Premium;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core.ExChangeProps;

public class Controller : Script
{
	private sealed class ExchangePlan
	{
		public OwnershipLegSpec[] Legs = Array.Empty<OwnershipLegSpec>();

		public PropertyEconomyCreditSpec[] Credits = Array.Empty<PropertyEconomyCreditSpec>();

		public PropertyEconomyDebitSpec[] Debits = Array.Empty<PropertyEconomyDebitSpec>();

		public List<Action> VehicleActions = new List<Action>();
	}

	private static readonly nLog Log = new nLog("ExChange");

	private static Dictionary<string, ExChangeData> _exChanges = new Dictionary<string, ExChangeData>();

	public static void ConfirmRequest(ExtPlayer target)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(target, (ExtPlayer live, CancellationToken ct) =>
			{
				ConfirmRequest(live);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfirmRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ExChangeProps\\Controller.cs", 40) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			if (!target.HasData("exchange.owner"))
			{
				return;
			}
			ExtPlayer data = target.GetData<ExtPlayer>("exchange.owner");
			if ((object)data == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			CharacterData characterData2 = data.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(data) || NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(target))
			{
				Notify.Send(data, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
				data.ResetData("exchange.target");
				target.ResetData("exchange.owner");
				return;
			}
			ExChangeData value = new ExChangeData
			{
				Owner = characterData2.UUID,
				Target = characterData.UUID
			};
			string text = $"{characterData2.UUID}_exchange_{characterData.UUID}";
			data.SetData("exchange.key", text);
			target.SetData("exchange.key", text);
			_exChanges.TryAdd(text, value);
			object props = GetProps(data);
			object props2 = GetProps(target);
			if (props != null && props2 != null)
			{
				ClientEvents.client_exChange_open(data, target.GetName(), true, EventJson.Of(EventJson.From<ClientexChangeOpenA2Payload>(props)));
				ClientEvents.client_exChange_open(target, data.GetName(), false, EventJson.Of(EventJson.From<ClientexChangeOpenA2Payload>(props2)));
			}
		}
		catch (Exception ex)
		{
			Log.Write("ConfirmRequest: " + ex.ToString());
		}
	}

	public static void RefusalRequest(ExtPlayer target)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(target, (ExtPlayer live, CancellationToken ct) =>
			{
				RefusalRequest(live);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RefusalRequest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ExChangeProps\\Controller.cs", 100) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			ExtPlayer data = target.GetData<ExtPlayer>("exchange.owner");
			data.ResetData("exchange.target");
			target.ResetData("exchange.owner");
			Notify.Send(data, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок отказался от вашего предложения обмена...", 3000);
			Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Вы отказались от обмена", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("RefusalRequest: " + ex.ToString());
		}
	}

	public static void ResetData(ExtPlayer player, ExtPlayer? target, bool isCancel)
	{
		try
		{
			string data = player.GetData<string>("exchange.key");
			player.ResetData("exchange.target");
			player.ResetData("exchange.owner");
			player.ResetData("exchange.key");
			if (target != null)
			{
				target.ResetData("exchange.target");
				target.ResetData("exchange.owner");
				target.ResetData("exchange.key");
			}
			if (isCancel)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Обмен отменен!", 3000);
				if (target != null)
				{
					Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Обмен отменен!", 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Обмен прошел успешно!", 3000);
				if (target != null)
				{
					Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Обмен прошел успешно!", 3000);
				}
			}
			ClientEvents.client_exChange_close(player);
			if (target != null)
			{
				ClientEvents.client_exChange_close(target);
			}
			if (data != null)
			{
				_exChanges.Remove(data);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResetData: " + ex.ToString());
		}
	}

	[CustomEvent("server.exChange.changeData")]
	public static void UpdateExChange(ExtPlayer player, int type, int indexData, bool isReady, long surcharge)
	{
		try
		{
			if (!GetChangeData(player, out ExChangeData data) || data == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Enum.IsDefined(typeof(PropertyType), type))
			{
				Log.Write($"Некорректный тип имущества: {type} от {player.SocialClubName}");
				return;
			}
			if (indexData < 0 || surcharge < 0)
			{
				Log.Write($"Отрицательные значения в обмене: index={indexData} surcharge={surcharge}");
				return;
			}
			ExtPlayer extPlayer = null;
			if (player.HasData("exchange.owner"))
			{
				if (data.Target != characterData.UUID)
				{
					Log.Write($"Попытка обхода трейда: {player.SocialClubName} | {player.Name} | #{characterData.UUID}");
					player.Kick("Обнаружен абуз трейдов");
					return;
				}
				data.TargetPropType = (PropertyType)type;
				data.TargetPropIndex = indexData;
				data.TargetReady = isReady;
				data.TargetSurcharge = surcharge;
				extPlayer = player.GetData<ExtPlayer>("exchange.owner");
			}
			if (player.HasData("exchange.target"))
			{
				if (data.Owner != characterData.UUID)
				{
					Log.Write($"Попытка обхода трейда: {player.SocialClubName} | {player.Name} | #{characterData.UUID}");
					player.Kick("Обнаружен абуз трейдов");
					return;
				}
				data.OwnerPropType = (PropertyType)type;
				data.OwnerPropIndex = indexData;
				data.OwnerReady = isReady;
				data.OwnerSurcharge = surcharge;
				extPlayer = player.GetData<ExtPlayer>("exchange.target");
			}
			if ((object)extPlayer != null && extPlayer.Exists)
			{
				ClientEvents.client_exChange_update(extPlayer, EventJson.Of(new ClientexChangeUpdateA0Payload
				{
					PlayerName = player.GetName().Replace("_", " "),
					Ready = isReady,
					Data = GetDataInExchange(player, (PropertyType)type, indexData),
					Type = type,
					Surcharge = surcharge
				}));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"UpdateExChange Exception: {arg}");
		}
	}

	[CustomEvent("server.exChange.success")]
	public static void SuccessExChange(ExtPlayer player)
	{
		try
		{
			if (!GetChangeData(player, out ExChangeData data) || data == null || !player.HasData("exchange.target"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				return;
			}
			ExtPlayer data2 = player.GetData<ExtPlayer>("exchange.target");
			if (data2 != null && NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(data2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
			}
			else
			{
				if (data.Owner != characterData.UUID)
				{
					return;
				}
				ExtPlayer owner = player;
				ExtPlayer target = player.GetData<ExtPlayer>("exchange.target");
				if ((object)target == null || !target.Exists)
				{
					return;
				}
				if (owner.Position.DistanceTo(target.Position) > 15f || owner.Dimension != target.Dimension)
				{
					Notify.Send(owner, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else if (!data.OwnerReady || !data.TargetReady)
				{
					Notify.Send(owner, NotifyType.Error, NotifyPosition.BottomCenter, "Оба игрока должны подтвердить обмен", 3000);
				}
				else if (data.OwnerPropType == PropertyType.None || data.TargetPropType == PropertyType.None)
				{
					Notify.Send(owner, NotifyType.Error, NotifyPosition.BottomCenter, "Не выбрано имущество для обмена", 3000);
				}
				else
				{
					if (!CanMakeExChange(owner, data.TargetPropType, data.OwnerPropType, data.OwnerSurcharge) || !CanMakeExChange(target, data.OwnerPropType, data.TargetPropType, data.TargetSurcharge) || !player.HasData("exchange.key"))
					{
						return;
					}
					string data3 = player.GetData<string>("exchange.key");
					if (_exChanges.Remove(data3))
					{
						if (!TryBuildExchangePlan(owner, target, data.OwnerPropType, data.OwnerPropIndex, data.OwnerSurcharge, data.TargetPropType, data.TargetPropIndex, data.TargetSurcharge, data3, out ExchangePlan plan, out string error))
						{
							Notify.Send(owner, NotifyType.Error, NotifyPosition.BottomCenter, string.IsNullOrEmpty(error) ? "Не удалось подготовить обмен" : error, 3000);
							ResetData(owner, target, isCancel: true);
						}
						else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							bool flag = plan.Legs.Length == 0 && plan.Debits.Length == 0 && plan.Credits.Length == 0;
							if (!flag)
							{
								flag = await PropertyOwnershipStore.TryCommitMultiAsync("exchange", plan.Legs, null, plan.Credits, plan.Debits).ConfigureAwait(continueOnCapturedContext: false);
							}
							bool ok = flag;
							if (ok)
							{
								PropertyEconomyCreditSpec[] credits = plan.Credits;
								for (int i = 0; i < credits.Length; i++)
								{
									PropertyEconomyCreditSpec propertyEconomyCreditSpec = credits[i];
									if (propertyEconomyCreditSpec.Amount > 0 && propertyEconomyCreditSpec.TargetType == "character")
									{
										await EconomyLedger.DrainCharacterAsync(propertyEconomyCreditSpec.TargetId).ConfigureAwait(continueOnCapturedContext: false);
									}
								}
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!ok)
								{
									if (Main.SafeEntityExists(owner))
									{
										Notify.Send(owner, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выполнить обмен. Попробуйте позже.", 3000);
									}
									if (Main.SafeEntityExists(target))
									{
										Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выполнить обмен. Попробуйте позже.", 3000);
									}
									ResetData(owner, target, isCancel: true);
								}
								else
								{
									OwnershipLegSpec[] legs = plan.Legs;
									for (int j = 0; j < legs.Length; j++)
									{
										OwnershipLegSpec ownershipLegSpec = legs[j];
										MarketplaceOwnership.ProjectSet(ownershipLegSpec.PropertyType, ownershipLegSpec.PropertyId, ownershipLegSpec.ToOwner, ownershipLegSpec.FromOwner, (ownershipLegSpec.ToOwner == owner.GetUUID()) ? owner : target);
									}
									foreach (Action vehicleAction in plan.VehicleActions)
									{
										vehicleAction();
									}
									ResetData(owner, target, isCancel: false);
								}
							}, "SuccessExChange", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ExChangeProps\\Controller.cs", 404).ConfigureAwait(continueOnCapturedContext: false);
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SuccessExChange", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ExChangeProps\\Controller.cs", 385) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Controller admit rejected");
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SuccessExChange: " + ex.ToString());
			if (player != null && player.HasData("exchange.target"))
			{
				ExtPlayer data4 = player.GetData<ExtPlayer>("exchange.target");
				ResetData(player, data4, isCancel: true);
			}
		}
	}

	private static bool TryBuildExchangePlan(ExtPlayer owner, ExtPlayer target, PropertyType ownerType, int ownerIndex, long ownerSurcharge, PropertyType targetType, int targetIndex, long targetSurcharge, string exchangeKey, out ExchangePlan plan, out string error)
	{
		plan = new ExchangePlan();
		error = "";
		CharacterData characterData = owner.GetCharacterData();
		CharacterData characterData2 = target.GetCharacterData();
		if (characterData == null || characterData2 == null)
		{
			error = "Игрок не найден";
			return false;
		}
		List<OwnershipLegSpec> list = new List<OwnershipLegSpec>();
		List<Action> list2 = new List<Action>();
		if (!TryResolveExchangeAsset(owner, target, ownerType, ownerIndex, exchangeKey, "owner", list, list2, out error))
		{
			return false;
		}
		if (!TryResolveExchangeAsset(target, owner, targetType, targetIndex, exchangeKey, "target", list, list2, out error))
		{
			return false;
		}
		if (list.Count == 0 && list2.Count == 0)
		{
			error = "Не выбрано имущество для обмена";
			return false;
		}
		List<PropertyEconomyDebitSpec> list3 = new List<PropertyEconomyDebitSpec>();
		List<PropertyEconomyCreditSpec> list4 = new List<PropertyEconomyCreditSpec>();
		AppendSurchargeSpecs(exchangeKey, "owner", characterData.UUID, characterData2.UUID, ownerSurcharge, list3, list4);
		AppendSurchargeSpecs(exchangeKey, "target", characterData2.UUID, characterData.UUID, targetSurcharge, list3, list4);
		plan.Legs = list.ToArray();
		plan.Credits = list4.ToArray();
		plan.Debits = list3.ToArray();
		plan.VehicleActions = list2;
		return true;
	}

	private static void AppendSurchargeSpecs(string exchangeKey, string side, int fromUuid, int toUuid, long money, List<PropertyEconomyDebitSpec> debits, List<PropertyEconomyCreditSpec> credits)
	{
		if (money == 0L)
		{
			return;
		}
		if (money > 0)
		{
			long num = (long)((double)money * 0.1);
			long num2 = money - num;
			debits.Add(new PropertyEconomyDebitSpec(exchangeKey + ":" + side + ":debit", "character", fromUuid, money));
			if (num2 > 0)
			{
				credits.Add(new PropertyEconomyCreditSpec(exchangeKey + ":" + side + ":credit", "character", toUuid, num2, "exchange"));
			}
		}
		else
		{
			long amount = -money;
			debits.Add(new PropertyEconomyDebitSpec(exchangeKey + ":" + side + ":debit", "character", toUuid, amount));
			credits.Add(new PropertyEconomyCreditSpec(exchangeKey + ":" + side + ":credit", "character", fromUuid, amount, "exchange"));
		}
	}

	private static bool TryResolveExchangeAsset(ExtPlayer from, ExtPlayer to, PropertyType type, int index, string exchangeKey, string side, List<OwnershipLegSpec> legs, List<Action> vehicleActions, out string error)
	{
		error = "";
		CharacterData characterData = from.GetCharacterData();
		CharacterData characterData2 = to.GetCharacterData();
		if (characterData == null || characterData2 == null)
		{
			error = "Игрок не найден";
			return false;
		}
		switch (type)
		{
		case PropertyType.Vehicle:
		{
			if (!(GetVehicles(from).ElementAtOrDefault(index) is VehicleProperty vehicleProperty))
			{
				error = "ТС не найдено";
				return false;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(vehicleProperty.Number);
			if (vehicleData == null || !vehicleData.CanBuyProperty(from))
			{
				error = "ТС недоступно для обмена";
				return false;
			}
			vehicleActions.Add(() =>
			{
				VehicleManager.AssignPersonalVehicleToOwner(to, vehicleData);
			});
			return true;
		}
		case PropertyType.House:
		{
			HouseProperty houseData = GetHouses(from).ElementAtOrDefault(index) as HouseProperty;
			if (houseData == null)
			{
				error = "Дом не найден";
				return false;
			}
			House house = HouseManager.Houses.Find((House x) => x.ID == houseData.Id);
			if (house == null || !house.CanBuyProperty(from) || house.OwnerUuid != characterData.UUID)
			{
				error = "Дом недоступен для обмена";
				return false;
			}
			legs.Add(new OwnershipLegSpec($"{exchangeKey}:{side}:house:{house.ID}:{characterData.UUID}", OwnershipAssetKind.house, house.ID, characterData.UUID, characterData2.UUID));
			return true;
		}
		case PropertyType.Business:
		{
			if (!(GetBusinesses(from).ElementAtOrDefault(index) is BusinessProprety businessProprety))
			{
				error = "Бизнес не найден";
				return false;
			}
			if (businessProprety.Type == 16)
			{
				AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)businessProprety.Id);
				if (byId == null || !byId.CanBuyProperty(from) || byId.OwnerUuid != characterData.UUID)
				{
					error = "Банкомат недоступен для обмена";
					return false;
				}
				legs.Add(new OwnershipLegSpec($"{exchangeKey}:{side}:atm:{byId.Id}:{characterData.UUID}", OwnershipAssetKind.atm, (int)byId.Id, characterData.UUID, characterData2.UUID));
				return true;
			}
			if (!BusinessManager.BizList.TryGetValue(businessProprety.Id, out Business value) || value == null || !value.CanBuyProperty(from) || value.OwnerUuid != characterData.UUID)
			{
				error = "Бизнес недоступен для обмена";
				return false;
			}
			legs.Add(new OwnershipLegSpec($"{exchangeKey}:{side}:biz:{value.ID}:{characterData.UUID}", OwnershipAssetKind.business, value.ID, characterData.UUID, characterData2.UUID));
			return true;
		}
		default:
			error = "Неизвестный тип имущества";
			return false;
		}
	}

	[CustomEvent("server.exChange.cancel")]
	public static void CancelExChange(ExtPlayer player)
	{
		try
		{
			if (GetChangeData(player, out ExChangeData data) && data != null && player.GetCharacterData() != null)
			{
				ExtPlayer target = null;
				if (player.HasData("exchange.owner"))
				{
					target = player.GetData<ExtPlayer>("exchange.owner");
				}
				if (player.HasData("exchange.target"))
				{
					target = player.GetData<ExtPlayer>("exchange.target");
				}
				ResetData(player, target, isCancel: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CancelExChange: " + ex.ToString());
		}
	}

	public static bool CanMakeExChange(ExtPlayer player, PropertyType type, PropertyType exChangeType, long surcharge)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (characterData.Money < surcharge)
			{
				long value = surcharge - characterData.Money;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно средств для совершения обмена! Не хватает: " + Wallet.Format(value) + "$", 3000);
				return false;
			}
			if (exChangeType == type)
			{
				return true;
			}
			House house = HouseManager.GetHouse(player, checkOwner: true);
			switch (type)
			{
			case PropertyType.Vehicle:
			{
				int num = 1;
				if (house != null)
				{
					num += (GarageManager.Garages.ContainsKey(house.GarageID) ? GarageManager.GarageTypes[GarageManager.Garages[house.GarageID].Type].MaxCars : 0);
				}
				if (VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0) >= num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас максимальное количество машин", 3000);
					return false;
				}
				break;
			}
			case PropertyType.House:
				if (HouseManager.GetOwnedHouses(player).Count >= NeptuneEvo.Premium.Repository.GetMaxHouseSlots(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете иметь больше недвижимости", 3000);
					return false;
				}
				break;
			case PropertyType.Business:
			{
				int maxBusinessSlots = NeptuneEvo.Premium.Repository.GetMaxBusinessSlots(player);
				if (BusinessManager.GetOwnedBusinessCount(player) >= maxBusinessSlots)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы не можете иметь больше {maxBusinessSlots} бизнеса", 3000);
					return false;
				}
				break;
			}
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("CanMakeExChange: " + ex.ToString());
			return false;
		}
	}

	public static bool GetChangeData(ExtPlayer player, out ExChangeData? data)
	{
		data = null;
		if (!player.HasData("exchange.key"))
		{
			return false;
		}
		string data2 = player.GetData<string>("exchange.key");
		if (data2 == null || !_exChanges.TryGetValue(data2, out data))
		{
			return false;
		}
		return true;
	}

	public static object? GetDataInExchange(ExtPlayer player, PropertyType type, int index)
	{
		try
		{
			if (index < 0)
			{
				return null;
			}
			switch (type)
			{
			case PropertyType.Vehicle:
			{
				List<object> vehicles = GetVehicles(player);
				if (vehicles == null || index > vehicles.Count - 1)
				{
					return null;
				}
				return vehicles.ElementAt(index);
			}
			case PropertyType.House:
			{
				List<object> houses = GetHouses(player);
				if (houses == null || index > houses.Count - 1)
				{
					return null;
				}
				return houses.ElementAt(index);
			}
			case PropertyType.Business:
			{
				List<object> businesses = GetBusinesses(player);
				if (businesses == null || index > businesses.Count - 1)
				{
					return null;
				}
				return businesses.ElementAt(index);
			}
			default:
				return null;
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetDataInExchange: " + ex.ToString());
			return null;
		}
	}

	public static object? GetProps(ExtPlayer player)
	{
		try
		{
			return new
			{
				Vehicles = GetVehicles(player),
				Businesses = GetBusinesses(player),
				Houses = GetHouses(player)
			};
		}
		catch (Exception ex)
		{
			Log.Write("GetProps (" + player.GetName() + "): " + ex.ToString());
			return null;
		}
	}

	private static List<object> GetBusinesses(ExtPlayer player)
	{
		try
		{
			List<object> list = new List<object>();
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return list;
			}
			foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(player))
			{
				if (ownedBusiness.OwnerUuid == characterData.UUID)
				{
					BusinessProprety item = new BusinessProprety
					{
						Name = BusinessManager.BusinessTypeNames[ownedBusiness.Type],
						Id = ownedBusiness.ID,
						Type = ownedBusiness.Type,
						Price = ownedBusiness.SellPrice
					};
					list.Add(item);
				}
			}
			foreach (AtmData item3 in NeptuneEvo.Atms.Repository.GetOwned(player))
			{
				if (item3.OwnerUuid == characterData.UUID)
				{
					BusinessProprety item2 = new BusinessProprety
					{
						Name = "Банкомат",
						Id = (int)item3.Id,
						Type = 16,
						Price = item3.GetDisplaySellPrice()
					};
					list.Add(item2);
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetBusinesses: " + ex.ToString());
			return new List<object>();
		}
	}

	private static List<object> GetHouses(ExtPlayer player)
	{
		try
		{
			List<object> list = new List<object>();
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return list;
			}
			foreach (House ownedHouse in HouseManager.GetOwnedHouses(player))
			{
				if (ownedHouse.OwnerUuid == characterData.UUID)
				{
					HouseProperty item = new HouseProperty
					{
						Name = "Дом",
						Id = ownedHouse.ID,
						Garage = (GarageManager.Garages.ContainsKey(ownedHouse.GarageID) ? GarageManager.GarageTypes[GarageManager.Garages[ownedHouse.GarageID].Type].MaxCars : 0),
						Price = ownedHouse.Price,
						TypeId = ownedHouse.Type,
						Type = HouseManager.HouseTypeList[ownedHouse.Type].Name
					};
					list.Add(item);
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetHouses: " + ex.ToString());
			return new List<object>();
		}
	}

	private static List<object> GetVehicles(ExtPlayer player)
	{
		try
		{
			List<object> list = new List<object>();
			foreach (string item2 in VehicleManager.GetVehiclesCarNumberToPlayer(player.GetCharacterData()?.UUID ?? 0))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item2);
				if (vehicleToNumber != null)
				{
					VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
					string text = "";
					BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleToNumber.Model ?? "");
					text = ((vehInfoData != null) ? (vehInfoData.name ?? vehicleToNumber.Model ?? "") : (vehicleToNumber.Model ?? ""));
					VehicleCustomization components = vehicleToNumber.Components;
					if (components != null)
					{
						VehicleProperty item = new VehicleProperty
						{
							Model = vehicleToNumber.Model,
							Name = text,
							Number = item2,
							Mile = 0,
							Tun = new VehicleProperty.TuningData
							{
								Engine = components.Engine + 1,
								Turbo = components.Turbo + 1,
								Suspension = components.Suspension + 1,
								Transmission = components.Transmission + 1
							}
						};
						list.Add(item);
					}
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicles: " + ex.ToString());
			return new List<object>();
		}
	}
}
