using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Events.Fensy;

public class ElfNPCs : Script
{
	private static readonly nLog Log = new nLog("ElfNPCs");

	public static readonly Vector3[] ElfPositions = new Vector3[29]
	{
		new Vector3(3566.6826f, -4689.495f, 115.451614f),
		new Vector3(3574.7224f, -4665.2773f, 114.46978f),
		new Vector3(3555.0754f, -4680.799f, 114.22268f),
		new Vector3(3532.9485f, -4664.765f, 114.49034f),
		new Vector3(3516.7698f, -4656.0737f, 114.52096f),
		new Vector3(3518.8894f, -4678.5205f, 114.59097f),
		new Vector3(3543.1035f, -4644.899f, 114.41138f),
		new Vector3(3539.48f, -4653.2686f, 115.126045f),
		new Vector3(3552.5007f, -4661.122f, 114.20876f),
		new Vector3(3567.7844f, -4697.2056f, 114.71091f),
		new Vector3(3579.1743f, -4695.4727f, 114.40841f),
		new Vector3(3563.7366f, -4664.1235f, 117.251f),
		new Vector3(3532.5745f, -4694.386f, 114.262215f),
		new Vector3(3523.114f, -4690.903f, 114.05662f),
		new Vector3(3489.3987f, -4663.683f, 115.127045f),
		new Vector3(3510.5312f, -4654.715f, 114.09984f),
		new Vector3(3529.7493f, -4693.9556f, 114.18183f),
		new Vector3(3557.8262f, -4681.7197f, 114.625885f),
		new Vector3(3552.3076f, -4691.3965f, 114.461945f),
		new Vector3(3586.5789f, -4679.6523f, 114.58666f),
		new Vector3(3550.666f, -4698.865f, 114.36509f),
		new Vector3(3542.262f, -4643.44f, 114.54733f),
		new Vector3(3558.3494f, -4663.3867f, 115.081215f),
		new Vector3(3530.4988f, -4663.683f, 114.24783f),
		new Vector3(3518.6006f, -4660.51f, 115.42454f),
		new Vector3(3519.8125f, -4675.015f, 114.734406f),
		new Vector3(3565.701f, -4664.7354f, 114.99558f),
		new Vector3(3565.3804f, -4704.3833f, 114.69461f),
		new Vector3(3567.5818f, -4674.538f, 114.69649f)
	};

	public static readonly float[] ElfHeadings = new float[29]
	{
		-51.20482f, 171.21164f, 54.15639f, 162.29071f, -6.370872f, 121.81698f, -95.482994f, -139.95598f, -165.28644f, -150.50412f,
		-30.985138f, 169.37247f, -83.43942f, -45.257515f, -118.344f, -99.65413f, 77.298134f, 92.54456f, 139.04007f, -9.195552f,
		-67.45963f, -13.114591f, 157.47212f, 112.197014f, -162.51906f, -42.9485f, -154.82423f, -53.891994f, 42.897766f
	};

	public static List<ExtPed> SpawnElvesInDimension(uint dimension, int count, ExtPlayer? player = null)
	{
		try
		{
			uint hashKey = NAPI.Util.GetHashKey("elffirst");
			List<ExtPed> list = new List<ExtPed>();
			List<Vector3> list2 = ElfPositions.ToList();
			List<float> list3 = ElfHeadings.ToList();
			for (int i = 0; i < count; i++)
			{
				if (list2.Count <= 0)
				{
					break;
				}
				int index = ThreadSafeRandom.Next(0, list2.Count);
				Vector3 vector = list2[index];
				float heading = list3[index];
				list2.RemoveAt(index);
				list3.RemoveAt(index);
				ExtPed extPed = (ExtPed)NAPI.Ped.CreatePed(hashKey, vector, heading, dynamic: false, invincible: true, frozen: true, controlLocked: true, dimension);
				ExtColShape value = CustomColShape.CreateCylinderColShape(vector, 2f, 2f, dimension, ColShapeEnums.ElfNPC, extPed.Value);
				extPed.SetData("ElfColShape", value);
				string value2 = Controller.CreateSound(extPed, SoundType.Ambient, "https://cdn.trace-rp.com/cloud/animations/music/waterworks.ogg", 80, isLooped: true, 1);
				if (!string.IsNullOrEmpty(value2))
				{
					extPed.SetData("ElfSoundId", value2);
				}
				if (player != null)
				{
					ClientEvents.client_elfQuest_initElf(player, extPed.Value, vector.X, vector.Y, vector.Z);
				}
				list.Add(extPed);
			}
			Log.Write($"Spawned {list.Count} elves in dimension {dimension}");
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("SpawnElvesInDimension Exception: " + ex.ToString());
			return new List<ExtPed>();
		}
	}

	[Interaction(ColShapeEnums.ElfNPC, false, false)]
	public static void ElfNPCInteraction(ExtPlayer player, int index)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете взаимодействовать, будучи в наручниках", 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете взаимодействовать, будучи мертвым", 3000);
			}
			else
			{
				if (!ElfQuestSystem.ActiveQuests.ContainsKey(player.Id))
				{
					return;
				}
				ElfQuestSystem.ElfQuestData elfQuestData = ElfQuestSystem.ActiveQuests[player.Id];
				ExtPed extPed = null;
				foreach (Ped allPed in NAPI.Pools.GetAllPeds())
				{
					if (allPed != null && allPed.Exists && allPed.Value == index && allPed.Dimension == player.Dimension)
					{
						extPed = (ExtPed)allPed;
						break;
					}
				}
				if (!(extPed == null) && extPed.Exists && elfQuestData.Elves.Contains(extPed))
				{
					ElfQuestSystem.CollectElf(player, extPed);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ElfNPCInteraction Exception: " + ex.ToString());
		}
	}
}
