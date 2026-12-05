using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Quests;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

public class Builder : Script
{
	private static readonly nLog Log = new nLog("Builder");

	private static readonly int BuildColdayn = 12;

	private const int MinigameFailsafeMs = 60000;

	private static readonly List<Vector3> BuilderPoints = new List<Vector3>
	{
		new Vector3(-86.93286, -979.9549, 21.276852),
		new Vector3(-139.96124, -961.1109, 21.276848),
		new Vector3(-138.0381, -1087.5898, 21.685266),
		new Vector3(-172.504, -1051.4862, 30.137262),
		new Vector3(-175.3736, -1062.8009, 36.13934),
		new Vector3(-180.21872, -1108.7297, 42.13925),
		new Vector3(-168.6248, -1050.9879, 42.139256),
		new Vector3(-129.08174, -1027.2247, 39.259),
		new Vector3(-150.16376, -959.8959, 39.25456)
	};

	[ServerEvent(Event.ResourceStart)]
	public static void OnStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Builder.OnStart", () =>
		{
			OnStart();
		}))
		{
			return;
		}
		try
		{
			Log.Write("Load job construction work");
			NAPI.Blip.CreateBlip(478, new Vector3(-97.176506, -1013.6622, 27.275225), 0.9f, 3, "Работа строителя", byte.MaxValue, 0f, shortRange: true, 0, 0u);
			CustomColShape.CreateCylinderColShape(new Vector3(-97.176506, -1013.6622, 27.275225), 1f, 2f, 0u, ColShapeEnums.ProrabBuild);
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_m_armgoon_01", new Vector3(-97.176506, -1013.6622, 27.275225), 125.51829f, 0u, null, ColShapeEnums.None, "~y~NPC~w~ Прораб\nРабота на стройке");
			CustomColShape.CreateCylinderColShape(new Vector3(-90.806244, -1032.441, 28.018417), 1f, 2f, 0u, ColShapeEnums.ProrabDress);
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_m_armgoon_01", new Vector3(-90.806244, -1032.441, 28.018417), 90.51829f, 0u, null, ColShapeEnums.None, "~y~NPC~w~ Шнырь\nВыдает одежду");
			BuilderPoints.ForEach((Vector3 position) =>
			{
				CustomColShape.CreateCylinderColShape(position, 5f, 2f, 0u, ColShapeEnums.BuildPoint, BuilderPoints.IndexOf(position));
				NAPI.Marker.CreateMarker(MarkerType.VerticalCylinder, position - new Vector3(0f, 0f, 3f), new Vector3(), new Vector3(), 4f, new Color(255, 0, 0, 220), bobUpAndDown: false, 0u);
			});
		}
		catch (Exception ex)
		{
			Log.Write("OnStart: " + ex.ToString(), nLog.Type.Error);
		}
	}

	public static void ClearMinigame(ExtPlayer player, bool stopAnimation = true)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (player.HasData("Builder.failsafeTimer"))
			{
				string data = player.GetData<string>("Builder.failsafeTimer");
				if (!string.IsNullOrEmpty(data))
				{
					Timers.Stop(data);
				}
				player.ResetData("Builder.failsafeTimer");
			}
			if (player.HasData("Builder.isMinigame"))
			{
				player.SetData("Builder.isMinigame", value: false);
			}
			if (stopAnimation)
			{
				Trigger.StopAnimation(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearMinigame: " + ex);
		}
	}

	[Interaction(ColShapeEnums.ProrabBuild, false, false)]
	public static void StartWorkDay(ExtPlayer player)
	{
		if (player.GetData<bool>("ON_WORK"))
		{
			ClearMinigame(player);
			player.SetData("ON_WORK", value: false);
			Customization.ApplyCharacter(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Уволил тебя с работы.", 3000);
		}
		else if (!WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			player.SetData("ON_WORK", value: true);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Что-бы начать работу - переоденься, раздевалка в соседнем фургоне", 5000);
		}
	}

	[Interaction(ColShapeEnums.ProrabDress, false, false)]
	public static void ProabDress(ExtPlayer player)
	{
		if (player.GetData<bool>("ON_WORK"))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Gender)
				{
					player.SetClothes(8, 59, 0);
				}
				else
				{
					player.SetClothes(8, 36, 0);
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы одели форму. Что-бы начать работать идите по меткам", 5000);
			}
		}
		else
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы не работаете строителем. Устроится можно у прораба", 5000);
		}
	}

	[CustomEvent("Builder.EndMinigame")]
	public static void BuilderEnd(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				ClearMinigame(player);
				Log.Write("BuilderEnd: characterData is null");
				return;
			}
			if (!player.HasData("Builder.isMinigame") || !player.GetData<bool>("Builder.isMinigame"))
			{
				Log.Write("BuilderEnd: minigame not active for " + player.Name);
				return;
			}
			if (!player.GetData<bool>("ON_WORK"))
			{
				ClearMinigame(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не на работе!", 3000);
				return;
			}
			if (!player.HasData("Builder.startMinigameTime"))
			{
				ClearMinigame(player);
				Log.Write("BuilderEnd: missing start time for " + player.Name);
				return;
			}
			DateTime data = player.GetData<DateTime>("Builder.startMinigameTime");
			TimeSpan timeSpan = DateTime.Now - data;
			if (timeSpan.TotalSeconds < 10.0)
			{
				ClearMinigame(player);
				Log.Write($"BuilderEnd: too fast completion ({timeSpan.TotalSeconds}s) by {player.Name}");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком быстрое выполнение!", 3000);
				return;
			}
			if (!player.HasData("Builder.lastPoint") || !player.HasData("Builder.startPointPos"))
			{
				ClearMinigame(player);
				Log.Write("BuilderEnd: missing point data for " + player.Name);
				return;
			}
			Vector3 data2 = player.GetData<Vector3>("Builder.startPointPos");
			if (player.Position.DistanceTo(data2) > 7f)
			{
				ClearMinigame(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы отошли слишком далеко!", 3000);
				return;
			}
			if (player.HasData("Builder.timeout") && player.GetData<DateTime>("Builder.timeout") > DateTime.Now)
			{
				ClearMinigame(player);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите перед следующим заданием", 3000);
				return;
			}
			ClearMinigame(player);
			int num = 650;
			EconomyRewardTicks.CreditJobCash(player, "builder", num, "builder_pay");
			Zdobich.AddWorkQuestEarnings(player, num);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы отработали и получили $650", 5000);
			player.SetData("Builder.timeout", DateTime.Now.AddSeconds(BuildColdayn));
		}
		catch (Exception ex)
		{
			ClearMinigame(player);
			Log.Write("BuilderEnd: " + ex.ToString(), nLog.Type.Error);
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			ClearMinigame(player);
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.BuildPoint, false, false)]
	public static void InteractionBuilder(ExtPlayer player, int index)
	{
		try
		{
			if (!player.GetData<bool>("ON_WORK"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь на работу!", 3000);
				return;
			}
			if (player.HasData("Builder.timeout") && player.GetData<DateTime>("Builder.timeout") > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, string.Format("Подождите еще {0} секунд", (player.GetData<DateTime>("Builder.timeout") - DateTime.Now).Seconds), 3000);
				return;
			}
			if (player.HasData("Builder.lastPoint") && player.GetData<int>("Builder.lastPoint") == index)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы уже работали здесь!", 4000);
				return;
			}
			ClearMinigame(player);
			player.SetData("Builder.timeout", DateTime.Now.AddSeconds(BuildColdayn));
			player.SetData("Builder.lastPoint", index);
			player.SetData("Builder.startPointPos", player.Position);
			player.SetData("Builder.startMinigameTime", DateTime.Now);
			ClientEvents.client_buildermenu_start(player, "Builder.EndMinigame");
			player.SetData("Builder.isMinigame", value: true);
			Trigger.PlayAnimation(player, "amb@code_human_wander_eating_donut_fat@female@base", "car_side_attack_a", 49);
			int timerPlayerId = player.Value;
			int timerGeneration = player.SessionData?.SessionGeneration ?? 0;
			string value = Timers.StartOnce(60000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2) && player2.HasData("Builder.isMinigame") && player2.GetData<bool>("Builder.isMinigame"))
					{
						ClearMinigame(player2);
					}
				}
				catch (Exception ex2)
				{
					Log.Write("Builder failsafe: " + ex2);
				}
			}, isnapitask: true, "InteractionBuilder", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Builder.cs", 267);
			player.SetData("Builder.failsafeTimer", value);
		}
		catch (Exception ex)
		{
			Log.Write("InteractionBuilder: " + ex.ToString());
		}
	}
}
