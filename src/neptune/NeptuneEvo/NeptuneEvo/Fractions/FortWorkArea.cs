using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Fractions;

public static class FortWorkArea
{
	private static readonly (Vector3 Start, Vector3 End, float Width)[] Areas = new (Vector3, Vector3, float)[14]
	{
		(new Vector3(-1773.944, 3287.3342, 30.0), new Vector3(-2029.7765, 2845.0833, 250.0), 255f),
		(new Vector3(-2725.8894, 3291.0986, 30.0), new Vector3(-2009.1815, 2879.8352, 250.0), 180f),
		(new Vector3(-2442.0261, 3326.6987, 30.0), new Vector3(-2033.9279, 3089.0488, 250.0), 205f),
		(new Vector3(-1917.1654, 3374.209, 30.0), new Vector3(-2016.7909, 3195.058, 250.0), 86.25f),
		(new Vector3(-2192.753, 3373.2778, 30.0), new Vector3(-2191.5444, 3150.4165, 250.0), 150.5f),
		(new Vector3(-2077.6633, 3344.5142, 30.0), new Vector3(-2191.5444, 3150.4165, 250.0), 140.5f),
		(new Vector3(-2861.7554, 3352.6606, 30.0), new Vector3(-2715.8708, 3269.9155, 250.0), 90f),
		(new Vector3(-2005.5745, 3364.5327, 30.0), new Vector3(-1977.5688, 3330.8882, 250.0), 100f),
		(new Vector3(-1682.235, 3004.2852, 30.0), new Vector3(-1942.747, 2947.4412, 250.0), 248.75f),
		(new Vector3(-2393.2954, 2936.406, 31.680103), new Vector3(-2453.0366, 3006.863, 52.310028), 128f),
		(new Vector3(-2347.1848, 3023.8298, 31.56573), new Vector3(-2517.3298, 2989.0635, 49.956444), 140f),
		(new Vector3(-2259.9219, 3358.0398, 29.999718), new Vector3(-2299.772, 3385.79, 38.060143), 16f),
		(new Vector3(-2476.3093, 3363.914, 31.679329), new Vector3(-2431.9807, 3287.6694, 39.978264), 214.25f),
		(new Vector3(-2103.0813, 2797.7834, 29.37864), new Vector3(-2096.8213, 2874.4233, 57.80989), 65.75f)
	};

	public static bool Contains(Vector3 position)
	{
		if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
		{
			return false;
		}
		(Vector3, Vector3, float)[] areas = Areas;
		for (int i = 0; i < areas.Length; i++)
		{
			(Vector3, Vector3, float) tuple = areas[i];
			if (!(position.Z < Math.Min(tuple.Item1.Z, tuple.Item2.Z)) && !(position.Z > Math.Max(tuple.Item1.Z, tuple.Item2.Z)))
			{
				double num = (double)tuple.Item2.X - (double)tuple.Item1.X;
				double num2 = (double)tuple.Item2.Y - (double)tuple.Item1.Y;
				double num3 = (double)position.X - (double)tuple.Item1.X;
				double num4 = (double)position.Y - (double)tuple.Item1.Y;
				double num5 = num * num + num2 * num2;
				double num6 = num3 * num + num4 * num2;
				double num7 = num3 * num2 - num4 * num;
				if (num6 >= 0.0 && num6 <= num5 && num7 * num7 <= (double)(tuple.Item3 * tuple.Item3) * num5 / 4.0)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static void RecordMinute(ExtPlayer player, long bucket)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null && sessionData.IsConnect && !sessionData.AfkData.IsAfk && sessionData.WorkData.OnDuty && characterData.IsAlive && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && player.GetFractionId() == 14 && player.Dimension == 0 && Contains(player.Position))
		{
			bool flag = player.IsInVehicle && player.Vehicle != null;
			if (flag)
			{
				int vehicleClass = NAPI.Vehicle.GetVehicleClass((VehicleHash)player.Vehicle.Model);
				bool flag2 = (uint)(vehicleClass - 15) <= 1u;
				flag = flag2;
			}
			if (!flag && !ParachuteItemService.IsDeployed(player))
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "in_work_area", 1, $"fort_minute:{characterData.UUID}:{bucket}");
			}
		}
	}
}
