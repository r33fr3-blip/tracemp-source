using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Zakladchik : Script
{
	internal class Checkpoint
	{
		public Vector3 Position { get; }

		public double Heading { get; }

		public Checkpoint(Vector3 pos, double rot)
		{
			Position = pos;
			Heading = rot;
		}
	}

	private static nLog Log = new nLog("DrugNarko");

	private static List<Checkpoint> Checkpoints = new List<Checkpoint>
	{
		new Checkpoint(new Vector3(-1720.888, -881.53455, 6.9480996), 1.5015624),
		new Checkpoint(new Vector3(-248.72652, -714.0451, 32.523888), 25.285046),
		new Checkpoint(new Vector3(-745.5576, 303.56512, 85.23073), -13.246372),
		new Checkpoint(new Vector3(888.91455, -15.0545435, 77.89402), 138.37546),
		new Checkpoint(new Vector3(-757.32935, -2301.6958, 12.10437), 173.30295),
		new Checkpoint(new Vector3(761.95123, -923.4997, 24.362192), -113.27333),
		new Checkpoint(new Vector3(-68.28776, -1088.0028, 25.746466), -98.35924),
		new Checkpoint(new Vector3(121.78772, -411.0969, 40.13163), -145.1527),
		new Checkpoint(new Vector3(-501.77853, -243.45905, 34.88468), -177.91443),
		new Checkpoint(new Vector3(-1332.608, 13.486752, 52.25055), 137.57329),
		new Checkpoint(new Vector3(-256.17447, -2051.4907, 27.655596), 104.08392),
		new Checkpoint(new Vector3(-997.71466, -2736.163, 19.019257), -4.233747),
		new Checkpoint(new Vector3(-3064.412, 1781.5765, 33.17357), 52.706806),
		new Checkpoint(new Vector3(-161.80298, 1032.352, 230.89272), -125.21378),
		new Checkpoint(new Vector3(1283.6132, 1122.5652, 106.55312), 107.45293),
		new Checkpoint(new Vector3(41.68593, -1908.2638, 20.686323), 122.04614),
		new Checkpoint(new Vector3(509.02573, -1510.7236, 28.472271), -164.90256),
		new Checkpoint(new Vector3(1349.4539, -1534.4247, 53.164402), -71.71671),
		new Checkpoint(new Vector3(933.87164, -2188.6392, 29.500654), -129.7917),
		new Checkpoint(new Vector3(70.162415, 84.386345, 77.63562), 3.6329637),
		new Checkpoint(new Vector3(1895.1923, 2664.4724, 44.940453), 57.57121),
		new Checkpoint(new Vector3(2561.1396, 2720.536, 42.17933), -118.29817),
		new Checkpoint(new Vector3(1333.8872, 3680.872, 32.034008), -68.87484),
		new Checkpoint(new Vector3(2366.961, 4865.319, 40.39724), 95.24317),
		new Checkpoint(new Vector3(-101.13352, 6332.532, 30.490356), 108.19203),
		new Checkpoint(new Vector3(3370.9138, 4959.8726, 31.541183), -103.95704),
		new Checkpoint(new Vector3(-346.60205, -139.64598, 38.009632), 140.03128),
		new Checkpoint(new Vector3(-3188.8274, -1230.2562, 6.845165), 132.93234),
		new Checkpoint(new Vector3(-480.78793, -1703.8278, 17.721075), 37.815628),
		new Checkpoint(new Vector3(285.72577, -581.8615, 42.37848), -134.97125),
		new Checkpoint(new Vector3(472.95834, -124.88315, 63.367027), 53.463097),
		new Checkpoint(new Vector3(732.2885, -914.5905, 23.842093), 48.793503),
		new Checkpoint(new Vector3(-423.60275, 302.4734, 82.229195), 8.268203)
	};

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Zakladchik.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(496, "Работа закладчиком", new Vector3(145.50154, -2428.2964, 6.144908), 39, shortRange1: true));
			CustomColShape.CreateCylinderColShape(new Vector3(145.50154, -2428.2964, 6.144908), 1f, 2f, 0u, ColShapeEnums.DrugNarko);
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_m_armgoon_01", new Vector3(145.50154, -2428.2964, 6.144908), 125.51829f, 0u, null, ColShapeEnums.None, "~y~NPC~w~ Valery\nСмотрящий за кладмэнами");
			int num = 0;
			foreach (Checkpoint checkpoint in Checkpoints)
			{
				CustomColShape.CreateCylinderColShape(checkpoint.Position, 1f, 2f, 0u, ColShapeEnums.DrugNarkoPoints, num);
				num++;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ResourceStart: " + ex.Message, nLog.Type.Error);
		}
	}

	[Interaction(ColShapeEnums.DrugNarko, false, false)]
	public static void StartWorkDay(ExtPlayer player)
	{
		if (player.GetSessionData() == null)
		{
			return;
		}
		int fractionId = player.GetFractionId();
		if (Manager.FractionTypes[fractionId] != FractionsType.Gangs && Manager.FractionTypes[fractionId] != FractionsType.Mafia)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Задания доступны только для банд и мафий!", 3000);
			return;
		}
		if (player.GetData<bool>("ON_WORK"))
		{
			Customization.ApplyCharacter(player);
			player.SetData("ON_WORK", value: false);
			ClientEvents.deleteCheckpoint(player, 15.ToString());
			ClientEvents.deleteWorkBlip(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Ты свободен. Расскажешь про нас ментам Valery тебя - убьёт!", 3000);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (characterData.Gender)
			{
				player.SetClothes(3, 85, 0);
				player.SetClothes(11, 42, 0);
				player.SetClothes(4, 41, 0);
				player.SetClothes(6, 37, 0);
			}
			else
			{
				player.SetClothes(3, 17, 0);
				player.SetClothes(11, 150, 1);
				player.SetClothes(4, 1, 5);
				player.SetClothes(6, 52, 0);
			}
			int num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1);
			player.SetData("WORKCHECK", num);
			ClientEvents.createCheckpoint(player, 15.ToString(), 1, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z, 1f, 0, 255, 0, 0);
			ClientEvents.createWorkBlip(player, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z);
			player.SetData("ON_WORK", value: true);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Отметил тебе на карте координаты, иди туда и раскинь клад. Только смотри, ментам не попадись!", 7000);
		}
	}

	[Interaction(ColShapeEnums.DrugNarkoPoints, false, false)]
	private static void PlayerEnterCheckpoint(ExtPlayer player, int value)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.GetData<bool>("ON_WORK") || value != player.GetData<int>("WORKCHECK") || Checkpoints[value].Position.DistanceTo(player.Position) > 3f)
			{
				return;
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(player, Checkpoints[value].Position + new Vector3(0.0, 0.0, 1.2));
			NAPI.Entity.SetEntityRotation(player, new Vector3(0.0, 0.0, Checkpoints[value].Heading));
			Main.OnAntiAnim(player);
			Trigger.PlayAnimation(player, "anim@mp_snowball", "pickup_snowball", 39);
			player.SetData("WORKCHECK", -1);
			int workPlayerId = player.Value;
			int workGen = sessionData.SessionGeneration;
			Timers.StartOnce(4000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(workPlayerId, workGen, requireGeneration: true, out ExtPlayer player2))
						{
							Trigger.StopAnimation(player2);
							Trigger.StopAnimation(player2);
							Main.OffAntiAnim(player2);
							if (player2.GetCharacterData() != null)
							{
								EconomyRewardTicks.CreditJobCash(player2, "zakladchik", 6500000L, "zakladchik_pay");
								Zdobich.AddWorkQuestEarnings(player2, 6500000L);
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно заложили закладку и получили $6.500.000!", 6000);
								int num;
								for (num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1); num == value; num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1))
								{
								}
								player2.SetData("WORKCHECK", num);
								ClientEvents.createCheckpoint(player2, 15.ToString(), 1, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z, 1f, 0, 255, 0, 0);
								ClientEvents.createWorkBlip(player2, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z);
							}
						}
					}
					catch
					{
					}
				}, "PlayerEnterCheckpoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Zakladchiknight.cs", 130);
			}, isnapitask: true, "PlayerEnterCheckpoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Zakladchiknight.cs", 130);
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint: " + ex.Message, nLog.Type.Error);
		}
	}
}
