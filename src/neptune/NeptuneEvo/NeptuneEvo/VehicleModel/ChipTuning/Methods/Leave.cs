using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.VehicleModel.ChipTuning.Methods;

public class Leave : Script
{
	[CustomEvent("e-dev.chipTuning.leave")]
	public void OnEvent(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		ExtVehicle extVehicle = null;
		if (player.Vehicle != null)
		{
			extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle != null && !extVehicle.Exists)
			{
				extVehicle = null;
			}
		}
		On(player, extVehicle);
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void PlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
	{
		if (player == null)
		{
			return;
		}
		ExtVehicle extVehicle = null;
		if (vehicle != null)
		{
			extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle != null && !extVehicle.Exists)
			{
				extVehicle = null;
			}
		}
		On(player, extVehicle);
	}

	[ServerEvent(Event.PlayerDeath)]
	public void PlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		if (player == null)
		{
			return;
		}
		ExtVehicle extVehicle = null;
		if (player.Vehicle != null)
		{
			extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle != null && !extVehicle.Exists)
			{
				extVehicle = null;
			}
		}
		On(player, extVehicle);
	}

	public void On(ExtPlayer player, ExtVehicle? vehicle)
	{
		try
		{
			if (player == null || !player.HasData("chipTuning"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (vehicle == null && player.Vehicle != null)
			{
				vehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (vehicle != null && !vehicle.Exists)
				{
					vehicle = null;
				}
			}
			if (vehicle != null && vehicle.Exists)
			{
				VehicleSlapperDetectMonitor.MoveVehicleArmed(vehicle, characterData.ExteriorPos, null, 0u);
			}
			TeleportDetectMonitor.ChangeDimensionArmed(player);
			TeleportDetectMonitor.SetEntityPositionWithReset(player, characterData.ExteriorPos);
			if (vehicle != null && vehicle.Exists)
			{
				VehicleManager.SafeSetIntoVehicle(player, vehicle);
				VehicleManager.ApplyCustomization(vehicle);
			}
			characterData.ExteriorPos = new Vector3();
			player.ResetData("chipTuning");
			ClientEvents.e_dev_chipTuning_close(player);
		}
		catch (Exception ex)
		{
			Console.WriteLine(ex.ToString());
		}
	}
}
