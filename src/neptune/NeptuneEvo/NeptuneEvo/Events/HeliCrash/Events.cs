using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Events.HeliCrash.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Events.HeliCrash;

public class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.HeliCrash.Events.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Repository.OnResourceStart();
		}
	}

	[Command("helicrashstart")]
	public static void StartCrash(ExtPlayer player, string type = "random")
	{
		if ((player.GetCharacterData()?.AdminLVL ?? 0) >= 8)
		{
			HeliType? type2 = type.ToLowerInvariant() switch
			{
				"army" => (HeliType?)HeliType.Army, 
				"medical" => HeliType.Medical, 
				"technical" => HeliType.Technical, 
				_ => null, 
			};
			if (!type2.HasValue && type != "random")
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Используйте /helicrashstart army|medical|technical|random", 5000);
				return;
			}
			if (Repository.IsHeliCrashActive())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала завершите текущее крушение.", 4000);
				return;
			}
			Repository.Start(type2, manual: true);
			GameLog.Admin(player.GetUUID(), "helicrashstart " + type);
		}
	}

	[Command("helicrashland")]
	public static void LandCrash(ExtPlayer player)
	{
		if ((player.GetCharacterData()?.AdminLVL ?? 0) >= 8)
		{
			Repository.ForceCrash();
			GameLog.Admin(player.GetUUID(), "helicrashland");
		}
	}

	[Command("helicrashstop")]
	public static void StopCrash(ExtPlayer player)
	{
		if ((player.GetCharacterData()?.AdminLVL ?? 0) >= 8)
		{
			Repository.Stop();
			GameLog.Admin(player.GetUUID(), "helicrashstop");
		}
	}

	[Command("t1c")]
	public void CMD_animplayer(ExtPlayer player)
	{
		if (Main.ServerNumber == 0)
		{
			Repository.Create();
		}
	}

	[Command("t1")]
	public static void CMD_t1(ExtPlayer player, string name)
	{
		if (Main.ServerNumber != 0)
		{
			return;
		}
		ExtVehicle veh = ExtVehicle.CreateExtVehicle(NAPI.Util.GetHashKey("adder"), new Vector3(-4f, 15f, 71f), 0f, 1, 1, "numberPlate", 0, locked: true, engine: true);
		Timers.StartOnce(1, () =>
		{
			Trigger.SetMainTask(() =>
			{
				veh?.Delete();
				NAPI.Vehicle.CreateVehicle(NAPI.Util.GetHashKey("adder"), new Vector3(7f, 15f, 71f), 0f, 33, 33, "numberPlate", 0, locked: true);
			}, "CMD_t1", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Events.cs", 72);
		}, isnapitask: true, "CMD_t1", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Events.cs", 72);
	}

	[Command("zvuk228")]
	public static void CMD_zvuk228(ExtPlayer player, int dist)
	{
		if (Main.ServerNumber == 0)
		{
			Sounds.Play3d(player.Position, dist, "heliCrash", "cloud/sound/heliCrash.ogg", new SoundData
			{
				maxDistance = dist,
				fade = 1000,
				volume = 1.0
			});
		}
	}
}
