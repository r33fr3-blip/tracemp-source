using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Classes;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public class VehicleMegaphone : Script
{
	private static readonly nLog Log = new nLog("VehicleMegaphone");

	private static readonly Dictionary<int, List<string>> _megaphones = new Dictionary<int, List<string>>
	{
		{
			6,
			new List<string> { "GOV_1", "GOV_2", "GOV_3", "GOV_4" }
		},
		{
			7,
			new List<string> { "LSPD_1", "LSPD_2", "LSPD_3", "LSPD_4" }
		},
		{
			8,
			new List<string> { "EMS_1" }
		},
		{
			9,
			new List<string> { "FIB_1", "FIB_2", "FIB_3", "FIB_4" }
		},
		{
			14,
			new List<string> { "SANG_1", "SANG_2", "SANG_3", "SANG_4" }
		},
		{
			18,
			new List<string> { "LSSD_1", "LSSD_2", "LSSD_3", "LSSD_4" }
		}
	};

	[CustomEvent("server.megaphone")]
	public static void OnEvent(ExtPlayer player, ExtVehicle vehicle, string type)
	{
		if (!InboundArgs.server_megaphoneArgs.TryParse(new object[2] { vehicle, type }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		type = dto.A1;
		try
		{
			if (!player.IsInVehicle || player.Vehicle != vehicle)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && vehicleLocalData.Access == VehicleAccess.Fraction && _megaphones.ContainsKey(vehicleLocalData.Fraction) && vehicleLocalData.Fraction == fractionData.Id && !string.IsNullOrEmpty(type) && _megaphones[vehicleLocalData.Fraction].Contains(type))
			{
				if (Controller.GetSoundByEntity(vehicle, out SoundEntity sound) && sound != null && !string.IsNullOrEmpty(sound.Id))
				{
					Controller.Destroy(sound.Id);
				}
				string url = "./assets/sounds/" + type + ".ogg";
				Controller.CreateSound(vehicle, SoundType.Object, url, 100, isLooped: false, 75);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnEvent: " + ex.ToString());
		}
	}
}
