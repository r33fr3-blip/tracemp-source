using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.VehicleMarket.Classes;

public class Place
{
	public class Shared
	{
		public const string INSTANCE = "VEHICLE:MARKET::PLACE";

		public const string SELECTED = "VEHICLE:MARKET::SELECTED";
	}

	private static int _moneyAttemptSeq;

	public Area? Area { get; set; }

	public Position? Position { get; set; }

	public int OwnerId { get; set; }

	public int SqlId { get; set; } = -1;

	public ExtVehicle? Vehicle { get; set; }

	public long Price { get; set; }

	public ExtPlayer? Owner => Main.GetPlayerByUUID(OwnerId);

	private Object? _nameplate { get; set; }

	private ExtColShape? _colShape { get; set; }

	public Place(Area area, Position position)
	{
		Area = area;
		Position = position;
	}

	private void CreateNameplate()
	{
		if (Position == null)
		{
			return;
		}
		Vector3 offsetPosition = Controller.GetOffsetPosition(Position.GetVector3(), Position.Heading + 90f, 4.5f);
		_nameplate = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_forsale_sign_fs"), offsetPosition - new Vector3(0f, 0f, 0.25f), new Vector3(0f, 0f, Position.Heading + 180f), byte.MaxValue, 0u);
		_colShape = CustomColShape.CreateCylinderColShape(offsetPosition, 2f, 2f, 0u, ColShapeEnums.VehicleMarket);
		_colShape.OnEntityEnterColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer extPlayer)
			{
				extPlayer.SetData("VEHICLE:MARKET::PLACE", this);
			}
		};
		_colShape.OnEntityExitColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer extPlayer)
			{
				extPlayer.ResetData("VEHICLE:MARKET::PLACE");
			}
		};
	}

	private void DestroyNameplate()
	{
		if (_nameplate != null)
		{
			_nameplate.Delete();
		}
		_nameplate = null;
		if (_colShape != null)
		{
			CustomColShape.DeleteColShape(_colShape);
		}
		_colShape = null;
	}

	public bool Subscribe(ExtPlayer player, ExtVehicle vehicle, long price)
	{
		if (Vehicle != null)
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
		if (vehicleToNumber == null)
		{
			return false;
		}
		if (vehicleToNumber.OwnerUuid != (player.GetCharacterData()?.UUID ?? 0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это не ваше авто!", 3000);
			return false;
		}
		if (Position == null)
		{
			return false;
		}
		SqlId = vehicleToNumber.SqlId;
		Vehicle = vehicle;
		OwnerId = player.GetUUID();
		Price = price;
		Position.Set(vehicle);
		ClientEvents.e_dev_vehicleMarket_freezeInRange(Position.GetVector3(), 200f, Vehicle, true);
		Trigger.SetSharedData(vehicle, "VEHICLE:MARKET::IS_ENTITY", true);
		CreateNameplate();
		return true;
	}

	public void UnSubscribe()
	{
		if (Vehicle != null && Position != null)
		{
			Trigger.SetSharedData(Vehicle, "VEHICLE:MARKET::IS_ENTITY", false);
			ClientEvents.e_dev_vehicleMarket_freezeInRange(Position.GetVector3(), 200f, Vehicle, false);
		}
		Vehicle = null;
		SqlId = -1;
		OwnerId = -1;
		Price = -1L;
		DestroyNameplate();
	}

	private void RestoreListing(ExtVehicle vehicle, int sqlId, int ownerId, long price)
	{
		Vehicle = vehicle;
		SqlId = sqlId;
		OwnerId = ownerId;
		Price = price;
		if (Vehicle != null && Position != null)
		{
			Trigger.SetSharedData(Vehicle, "VEHICLE:MARKET::IS_ENTITY", true);
			ClientEvents.e_dev_vehicleMarket_freezeInRange(Position.GetVector3(), 200f, Vehicle, true);
		}
		CreateNameplate();
	}

	public void Interaction(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread)
		{
			bool flag = VehicleManager.NeedsVehicleLoadBySqlId(SqlId);
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = (flag ? null : VehicleManager.GetVehicleToAutoId(SqlId));
			bool flag2 = vehicleData != null && vehicleData.Components == null && string.IsNullOrEmpty(vehicleData.ComponentsJson) && vehicleData.SqlId > 0;
			if (flag | flag2)
			{
				int hopSqlId = SqlId;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(hopSqlId).ConfigureAwait(continueOnCapturedContext: false);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId2 = VehicleManager.GetVehicleToAutoId(hopSqlId);
					if (vehicleToAutoId2 != null)
					{
						await VehicleManager.EnsureComponentsLoadedAsync(vehicleToAutoId2).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						Interaction(live);
					}, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Place.cs", 163);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Place.cs", 157) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(SqlId);
		if (vehicleToAutoId != null)
		{
			player.SetData("VEHICLE:MARKET::SELECTED", this);
			BusinessManager.BusProductData busProductData = BusinessManager.GetBusProductData(vehicleToAutoId.Model ?? "");
			string text = "Regular";
			BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleToAutoId.Model ?? "");
			VehicleManager.EnsureComponentsLoaded(vehicleToAutoId);
			VehicleCustomization components = vehicleToAutoId.Components;
			if (components != null)
			{
				ClientEvents.e_dev_vehicleMarket_open(player, EventJson.Of(new EDevVehicleMarketOpenA0Payload
				{
					Number = vehicleToAutoId.Number,
					Model = vehicleToAutoId.Model,
					Name = ((vehInfoData == null) ? vehicleToAutoId.Model : vehInfoData.name),
					Price = Price,
					GovPrice = (busProductData?.Price ?? 0),
					Owner = new EDevVehicleMarketOpenOwnerPayload
					{
						Id = OwnerId,
						Name = (Main.TryGetPlayerName(OwnerId, out string name) ? name : "Unknown")
					},
					FuelType = ((vehInfoData == null) ? text : vehInfoData.fuel),
					Capacity = (vehInfoData?.kg ?? 70),
					Mileage = 0,
					Components = new EDevVehicleMarketOpenComponentsPayload
					{
						Engine = components.Engine,
						Transmission = components.Transmission,
						Brakes = components.Brakes,
						Turbo = components.Turbo
					}
				}));
			}
		}
	}

	public void Cancel(ExtPlayer player, bool isRejected = true)
	{
		player.ResetData("VEHICLE:MARKET::SELECTED");
		if (isRejected)
		{
			SendOwnerNotify(NotifyType.Info, player.GetName().Replace("_", " ") + " отказался от покупки вашего авто");
		}
	}

	public async Task Buy(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread && VehicleManager.NeedsVehicleLoadBySqlId(SqlId))
		{
			int hopSqlId = SqlId;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(hopSqlId).ConfigureAwait(continueOnCapturedContext: false);
				Trigger.SetMainTask(() =>
				{
					Buy(live);
				}, "Buy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Place.cs", 226);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Buy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\VehicleMarket\\Classes\\Place.cs", 223) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		ExtVehicle claimedVehicle;
		int claimedSqlId;
		int claimedOwnerId;
		long claimedPrice;
		ExtPlayer seller;
		lock (this)
		{
			if (Vehicle == null || Price <= 0 || SqlId < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неудалось совершить покупку", 3000);
				return;
			}
			claimedVehicle = Vehicle;
			claimedSqlId = SqlId;
			claimedOwnerId = OwnerId;
			claimedPrice = Price;
			seller = Owner;
			if (Vehicle != null && Position != null)
			{
				Trigger.SetSharedData(Vehicle, "VEHICLE:MARKET::IS_ENTITY", false);
				ClientEvents.e_dev_vehicleMarket_freezeInRange(Position.GetVector3(), 200f, Vehicle, false);
			}
			Vehicle = null;
			SqlId = -1;
			OwnerId = -1;
			Price = -1L;
			DestroyNameplate();
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToAutoId(claimedSqlId);
		if (vehicleData == null || (object)seller == null)
		{
			RestoreListing(claimedVehicle, claimedSqlId, claimedOwnerId, claimedPrice);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неудалось совершить покупку", 3000);
			return;
		}
		if (vehicleData.OwnerUuid == (player.GetCharacterData()?.UUID ?? 0))
		{
			RestoreListing(claimedVehicle, claimedSqlId, claimedOwnerId, claimedPrice);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Это ваша машина", 3000);
			return;
		}
		CharacterData playerCharacterData = player.GetCharacterData();
		if (playerCharacterData == null)
		{
			RestoreListing(claimedVehicle, claimedSqlId, claimedOwnerId, claimedPrice);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка получения данных персонажа", 3000);
			return;
		}
		string buyOp = EconomyOperationKeys.ForAttempt("vmarket", "buy_car", playerCharacterData.UUID, $"{claimedSqlId}:{claimedPrice}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
		if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, buyOp, "vmarket", "buy_car", claimedPrice, $"buyCar({claimedSqlId})")))
		{
			RestoreListing(claimedVehicle, claimedSqlId, claimedOwnerId, claimedPrice);
			long value = claimedPrice - playerCharacterData.Money;
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств! Не хватает: " + Wallet.Format(value) + "$", 3000);
			return;
		}
		long num = (long)((double)claimedPrice * 0.1);
		long num2 = claimedPrice - num;
		if (VehicleManager.AssignPersonalVehicleToOwner(player, vehicleData) == VehicleManager.PersonalVehicleAssignResult.Failed)
		{
			EconomyMoneyDebit.EnqueueRefund(buyOp, "vmarket", playerCharacterData.UUID, claimedPrice, "buyCarRefund");
			RestoreListing(claimedVehicle, claimedSqlId, claimedOwnerId, claimedPrice);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неудалось совершить покупку", 3000);
			return;
		}
		CharacterData characterData = seller.GetCharacterData();
		if (characterData != null && num2 > 0)
		{
			EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("vmarket", "sell_car", characterData.UUID, playerCharacterData.UUID, buyOp), "vmarket", "sell_car", characterData.UUID, num2, $"sellCar({claimedSqlId})");
		}
		Notify.Send(seller, NotifyType.Info, NotifyPosition.BottomCenter, player.GetName() + " купил ваше авто за " + Wallet.Format(claimedPrice) + "$. Вы получили " + Wallet.Format(num2) + "$ (комиссия " + Wallet.Format(num) + "$ - 10%)", 3000);
		long amount = claimedPrice - num;
		GameLog.Money($"player({player.GetUUID()})", $"player({claimedOwnerId})", amount, "buyCar(" + vehicleData.Model + ", " + vehicleData.Number + ")");
		if (num > 0)
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно приобрели авто за " + Wallet.Format(claimedPrice) + "$ (комиссия продавца: " + Wallet.Format(num) + "$)", 3000);
		}
		else
		{
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно приобрели авто за " + Wallet.Format(claimedPrice) + "$", 3000);
		}
		Cancel(player, isRejected: false);
	}

	public void SendOwnerNotify(NotifyType type, string text, int time = 3000)
	{
		if ((object)Owner != null)
		{
			Notify.Send(Owner, type, NotifyPosition.BottomCenter, text, time);
		}
	}
}
