using System;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class VehicleControls : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.VehicleControls");

	[CustomEvent("syncWaypoint")]
	public void ClientEvent_SyncWP(ExtPlayer player, float X, float Y)
	{
		if (!InboundArgs.syncWaypointArgs.TryParse(new object[2] { X, Y }, out var dto, out var _))
		{
			return;
		}
		X = dto.A0;
		Y = dto.A1;
		try
		{
			if (!player.IsCharacterData() || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			Entity vehicleDriver = NAPI.Vehicle.GetVehicleDriver(player.Vehicle);
			if (!(vehicleDriver == player) && !(vehicleDriver == null))
			{
				ExtPlayer extPlayer = ExtPlayer.FromEntity(vehicleDriver);
				if (!(extPlayer == null) && extPlayer.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VoditeluPeredalDannie), 3000);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 126);
					ClientEvents.syncWP(extPlayer, X, Y, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_SyncWP Exception: " + ex.ToString());
		}
	}

	[CustomEvent("syncSirenSound")]
	public void ClientEvent_SyncWP(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (!player.IsInVehicle || player.Vehicle == null || (Manager.FractionTypes[fractionId] != FractionsType.Gov && characterData.AdminLVL == 0))
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && Main.SafeEntityExists(extVehicle) && !(NAPI.Vehicle.GetVehicleDriver(extVehicle) != player))
			{
				if (Main.GetSharedData(extVehicle, "SIRENSOUND", defaultValue: false))
				{
					ClientEvents.VehStream_SetSirenSoundInDimension(UpdateData.GetPlayerDimension(player), extVehicle, false);
					extVehicle.SetSharedData("SIRENSOUND", false);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeeWeeOn), 1000);
				}
				else
				{
					ClientEvents.VehStream_SetSirenSoundInDimension(UpdateData.GetPlayerDimension(player), extVehicle, true);
					extVehicle.SetSharedData("SIRENSOUND", true);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeeWeeOff), 1000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_SyncWP Exception: " + ex.ToString());
		}
	}

	[CustomEvent("VehStream_updateSirenStatus")]
	public void VehStream_updateSirenStatus(ExtPlayer player, ExtVehicle veh, bool status)
	{
		if (!InboundArgs.VehStream_updateSirenStatusArgs.TryParse(new object[2] { veh, status }, out var dto, out var _))
		{
			return;
		}
		veh = (ExtVehicle)dto.A0;
		status = dto.A1;
		try
		{
			if (player.IsCharacterData() && veh.IsVehicleLocalData())
			{
				veh.SetSharedData("isSirenOn", status);
			}
		}
		catch (Exception ex)
		{
			Log.Write("VehStream_updateSirenStatus Exception: " + ex.ToString());
		}
	}

	[CustomEvent("StartPushVehicle")]
	public void StartPushVehicle(ExtPlayer player, ExtVehicle vehicle)
	{
		if (!InboundArgs.StartPushVehicleArgs.TryParse(new object[1] { vehicle }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		try
		{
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
			if (!FunctionsAccess.IsWorking("StartPushVehicle"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (sessionData.AnimationUse != null || Spawn.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else
				{
					if (VehicleManager.IsVehicleDeath(vehicle) || vehicle == null || player.Position.DistanceTo(vehicle.Position) > 3f || characterData.ArrestTime >= 1 || vehicle.GetVehicleLocalData() == null)
					{
						return;
					}
					if (!VehicleManager.canAccessByNumber(player, vehicle.NumberPlate) && characterData.AdminLVL < 3)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						return;
					}
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
					if (vehicleToNumber != null && vehicleToNumber.Health == 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDead), 3000);
						return;
					}
					Main.OnAntiAnim(player);
					ClientEvents.StartPushVehicle_client(player, vehicle);
					ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, true, "pushVeh");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartPushVehicle Exception: " + ex.ToString());
		}
	}

	[CustomEvent("StopPushVehicle")]
	public void StopPushVehicle(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StopPushVehicle Exception: " + ex.ToString());
		}
	}

	[CustomEvent("engineCarPressed")]
	public void ClientEvent_engineCarPressed(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				VehicleManager.onClientEvent(player, "engineCarPressed");
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_engineCarPressed Exception: " + ex.ToString());
		}
	}

	[CustomEvent("lockCarPressed")]
	public void ClientEvent_lockCarPressed(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			int houseId = CustomColShape.GetStandingHouseId(player);
			if (houseId == -1)
			{
				int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.ExitHouse);
				if (dataToEnum != -99)
				{
					houseId = dataToEnum;
				}
			}
			if (houseId != -1)
			{
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
				CharacterData characterData = player.GetCharacterData();
				if (house != null && characterData != null && (house.IsOwner(characterData.UUID) || house.Roommates.ContainsKey(characterData.UUID)))
				{
					house.SetLock(!house.Locked);
					if (house.Locked)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HouseClosed), 3000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 125);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HouseOpened), 3000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 124);
					}
					return;
				}
			}
			VehicleManager.onClientEvent(player, "lockCarPressed");
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_lockCarPressed Exception: " + ex.ToString());
		}
	}
}
