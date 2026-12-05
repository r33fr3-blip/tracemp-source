using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core.Demorgan;

public class Repository : Script
{
	private static readonly nLog Log = new nLog("Core.Demorgan");

	private const string DataWorkIndex = "Demorgan.WorkIndex";

	private const string DataMinigame = "Demorgan.isMinigame";

	private const int WorkCheckpointUid = 1337;

	private const string CleanAnimDict = "timetable@maid@cleaning_surface@base";

	private const string CleanAnimName = "base";

	private const int CleanAnimFlag = 1;

	private const string FinishSoundPath = "cloud/sound/minigames/toilet/finish.mp3";

	private const float FinishSoundRange = 20f;

	private static readonly ConcurrentDictionary<int, byte> InDemorganPlayers = new ConcurrentDictionary<int, byte>();

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Demorgan.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < DemorganConfig.WorkPoints.Length; num++)
			{
				CustomColShape.CreateCylinderColShape(DemorganConfig.WorkPoints[num].Pos, 1.2f, 2f, 1337u, ColShapeEnums.DemorganWork, num);
			}
			PeriodicZoneWatchHub.Register(WatchKupol);
			Log.Write("Demorgan system started", nLog.Type.Success);
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	public static bool IsInDemorgan(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData != null)
		{
			return characterData.DemorganTime >= 1;
		}
		return false;
	}

	public static void ApplyWeaponStrip(ExtPlayer player, bool styawki, bool persistAndLog)
	{
		if (player == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		DemorganInfo demorganInfo = characterData.DemorganInfo;
		if (demorganInfo.Items == null)
		{
			List<DemorganSeizedItem> list = (demorganInfo.Items = new List<DemorganSeizedItem>());
		}
		bool flag = characterData.DemorganInfo.Items.Count > 0;
		List<DemorganSeizedItem> list3 = NeptuneEvo.Chars.Repository.RemoveAllWeapons(player, ammo: true, styawki, armour: true, demorgan: true);
		if (persistAndLog)
		{
			characterData.DemorganInfo.Items = list3;
			if (list3.Count > 0)
			{
				LogSeizedItems(player, list3);
			}
		}
		else if (!flag && list3.Count > 0)
		{
			characterData.DemorganInfo.Items = list3;
			LogSeizedItems(player, list3);
		}
	}

	private static void LogSeizedItems(ExtPlayer player, List<DemorganSeizedItem> seized)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && seized != null && seized.Count != 0)
		{
			string text = characterData.DemorganInfo?.Admin ?? "-1";
			int? adminUuid = null;
			if (!string.IsNullOrEmpty(text) && text != "-1" && !text.Equals("Server", StringComparison.OrdinalIgnoreCase) && Main.PlayerUUIDs.TryGetValue(text, out var value))
			{
				adminUuid = value;
			}
			var value2 = seized.Select((DemorganSeizedItem i) =>
			{
				string name = (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue((ItemId)i.ItemId, out ItemsInfo value3) ? value3.Name : ((ItemId)i.ItemId/*cast due to constrained. prefix*/).ToString());
				return new
				{
					ItemId = i.ItemId,
					Count = i.Count,
					Name = name
				};
			});
			GameLog.DemorganItems(text, adminUuid, player.Name, characterData.UUID, JsonConvert.SerializeObject(value2));
		}
	}

	private static string SeizedItemsJson(DemorganInfo info)
	{
		List<DemorganSeizedItem> list = info?.Items;
		if (list == null || list.Count == 0)
		{
			return "[]";
		}
		return JsonConvert.SerializeObject(list.Select((DemorganSeizedItem i) => new { i.ItemId, i.Count }));
	}

	public static void EnterDemorgan(ExtPlayer player, string adminName, string reason, int seconds, bool applyPremiumReduction = true, bool persist = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminVanish.ForceExitIfVanish(player);
				VehicleManager.WarpPlayerOutOfVehicle(player, withtimer: false);
				characterData.DemorganInfo.Admin = adminName ?? "-1";
				characterData.DemorganInfo.Reason = reason ?? "-1";
				characterData.ArrestTime = 0;
				characterData.ArrestType = 0;
				if (applyPremiumReduction)
				{
					characterData.DemorganTime = NeptuneEvo.Premium.Repository.ApplyPunishmentReduction(player, seconds);
				}
				else
				{
					characterData.DemorganTime = Math.Max(0, seconds);
				}
				FractionCommands.unCuffPlayer(player);
				sessionData.CuffedData.CuffedByCop = false;
				sessionData.CuffedData.CuffedByMafia = false;
				PlaceInKupol(player);
				ApplyWeaponStrip(player, styawki: true, persistAndLog: true);
				InDemorganPlayers[player.Value] = 1;
				StartDemorganTimer(player);
				ClientEvents.start_JailBar_client(player, characterData.DemorganInfo.Admin, characterData.DemorganInfo.Reason, characterData.DemorganTime, SeizedItemsJson(characterData.DemorganInfo));
				ClientEvents.client_demorgan(player, true);
				ScheduleAssignWork(player);
				if (persist)
				{
					NeptuneEvo.Character.Save.Repository.SaveCustody(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterDemorgan Exception: {arg}");
		}
	}

	public static void EnterOnReconnect(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.DemorganTime > 0)
			{
				PlaceInKupol(player);
				ApplyWeaponStrip(player, styawki: false, persistAndLog: false);
				InDemorganPlayers[player.Value] = 1;
				if (sessionData.TimersData.ArrestTimer == null)
				{
					StartDemorganTimer(player);
				}
				ClientEvents.start_JailBar_client(player, characterData.DemorganInfo.Admin, characterData.DemorganInfo.Reason, characterData.DemorganTime, SeizedItemsJson(characterData.DemorganInfo));
				ClientEvents.client_demorgan(player, true);
				ScheduleAssignWork(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnterOnReconnect Exception: {arg}");
		}
	}

	public static void ReleaseFromDemorgan(ExtPlayer player, bool notify = true, bool persist = true)
	{
		try
		{
			if (!persist && !Trigger.IsOnMainThread)
			{
				throw new InvalidOperationException("Custody projection requires Main thread");
			}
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
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
				sessionData.TimersData.ArrestTimer = null;
			}
			ClearWork(player);
			player.ResetData("Demorgan.isMinigame");
			Trigger.StopAnimation(player);
			ClientEvents.client_demorgan_toiletStop(player);
			InDemorganPlayers.TryRemove(player.Value, out var _);
			characterData.DemorganInfo = new DemorganInfo();
			characterData.DemorganTime = 0;
			characterData.ArrestTime = 0;
			characterData.ArrestType = 0;
			characterData.ArrestInfo = new ArrestInfo();
			if (persist)
			{
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
			ClientEvents.client_demorgan(player, false);
			int playerId = player.Value;
			int gen = sessionData.SessionGeneration;
			if (persist)
			{
				Timers.StartOnce(500, () =>
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(playerId, gen, out ExtPlayer player2) && player2.GetSessionData() == sessionData && player2.GetCharacterData() == characterData && characterData.DemorganTime <= 0 && characterData.ArrestTime <= 0 && sessionData.TimersData.ArrestTimer == null)
							{
								ClientEvents.stop_JailBar_client(player2);
							}
						}
						catch (Exception arg2)
						{
							Log.Write($"ReleaseFromDemorgan stop bar Exception: {arg2}");
						}
					}, "ReleaseFromDemorgan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Demorgan\\Repository.cs", 222);
				}, isnapitask: true, "ReleaseFromDemorgan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Demorgan\\Repository.cs", 222);
			}
			Vector3 exitPrisonPosition = Police.ExitPrisonPosition;
			bool propagateFailure = !persist;
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, exitPrisonPosition, 0u, instancedFullVoiceAndRadioReset: false, null, propagateFailure);
			if (!persist)
			{
				ClientEvents.stop_JailBar_client(player);
			}
			if (notify)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы вышли из тюрьмы. Больше не нарушайте закон!", 3000);
			}
		}
		catch (Exception arg)
		{
			if (!persist)
			{
				throw;
			}
			Log.Write($"ReleaseFromDemorgan Exception: {arg}");
		}
	}

	public static void PlaceInKupol(ExtPlayer player)
	{
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, DemorganConfig.KupolMiddle, 1337u, instancedFullVoiceAndRadioReset: false, -172.07599f);
	}

	public static void InstantRespawn(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.DemorganTime >= 1)
			{
				if (sessionData.TimersData.DeathTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DeathTimer);
					sessionData.TimersData.DeathTimer = null;
				}
				sessionData.DeathData.IsDying = false;
				sessionData.DeathData.InDeath = false;
				characterData.IsAlive = true;
				player.SetSharedData("InDeath", false);
				player.SetSharedData("IsDying", false);
				player.SetSharedData("AirsoftWaitingRespawn", false);
				Airsoft.MarkSuppressWorldDeath(player, 4000);
				ClientEvents.client_death_revive(player);
				ClientEvents.freeze(player, false);
				ClientEvents.DeathTimer(player, 0);
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
				if (player.HasData("Demorgan.isMinigame") && player.GetData<bool>("Demorgan.isMinigame"))
				{
					player.SetData("Demorgan.isMinigame", value: false);
					ClientEvents.client_portmenu_close(player);
				}
				TeleportDetectMonitor.SpawnPlayerAtWithDimensionAndVoiceReset(player, DemorganConfig.KupolMiddle, 1337u, instancedFullVoiceAndRadioReset: false, -172.07599f);
				AnticheatTac.SetPlayerHealth(player, 100);
				Controller.SyncFromFastSlots(player);
				ScheduleAssignWork(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"InstantRespawn Exception: {arg}");
		}
	}

	private static void StartDemorganTimer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
			}
			int playerId = player.Value;
			int generation = sessionData.SessionGeneration;
			string timerId = Guid.NewGuid().ToString();
			sessionData.TimersData.ArrestTimer = timerId;
			if (Timers.Start(timerId, 1000, () =>
			{
				TimerTick(playerId, generation, sessionData, characterData, timerId);
			}, isnapitask: true) == null && string.Equals(sessionData.TimersData.ArrestTimer, timerId, StringComparison.Ordinal))
			{
				sessionData.TimersData.ArrestTimer = null;
			}
		}
	}

	private static void TimerTick(int playerId, int generation, SessionData sessionData, CharacterData characterData, string timerId)
	{
		try
		{
			if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player) || player.GetSessionData() != sessionData || player.GetCharacterData() != characterData || !string.Equals(sessionData.TimersData.ArrestTimer, timerId, StringComparison.Ordinal) || PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID))
			{
				return;
			}
			if (characterData.DemorganTime < 1)
			{
				ReleaseFromDemorgan(player);
				return;
			}
			if (--characterData.DemorganTime <= 0)
			{
				ReleaseFromDemorgan(player);
				return;
			}
			if (characterData.DemorganTime % 60 == 0)
			{
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
			if (characterData.DemorganTime % 5 == 0 || characterData.DemorganTime <= 5)
			{
				ClientEvents.update_JailTime_client(player, characterData.DemorganTime);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TimerTick Exception: {arg}");
		}
	}

	private static void WatchKupol()
	{
		try
		{
			foreach (int key in InDemorganPlayers.Keys)
			{
				ExtPlayer playerByID = PlayerLookup.GetPlayerByID(key);
				byte value;
				if (playerByID == null || !playerByID.Exists)
				{
					InDemorganPlayers.TryRemove(key, out value);
				}
				else if (!IsInDemorgan(playerByID))
				{
					InDemorganPlayers.TryRemove(key, out value);
				}
				else if ((!playerByID.HasData("Demorgan.isMinigame") || !playerByID.GetData<bool>("Demorgan.isMinigame")) && (playerByID.Dimension != 1337 || DemorganConfig.IsOutsideKupol(playerByID.Position)))
				{
					PlaceInKupol(playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"WatchKupol Exception: {arg}");
		}
	}

	private static void ScheduleAssignWork(ExtPlayer player, int exclude = -1)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(750, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						AssignWorkPoint(player2, exclude);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ScheduleAssignWork Exception: {arg}");
				}
			}, "ScheduleAssignWork", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Demorgan\\Repository.cs", 384);
		}, isnapitask: true, "ScheduleAssignWork", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Demorgan\\Repository.cs", 384);
	}

	public static void AssignWorkPoint(ExtPlayer player, int exclude = -1)
	{
		try
		{
			if (IsInDemorgan(player))
			{
				int num = DemorganConfig.WorkPoints.Length;
				if (num > 0)
				{
					int num2 = ((exclude < 0 || num <= 1) ? ThreadSafeRandom.Next(num) : ((exclude + 1 + ThreadSafeRandom.Next(num - 1)) % num));
					player.SetData("Demorgan.WorkIndex", num2);
					Vector3 item = DemorganConfig.WorkPoints[num2].Pos;
					ClientEvents.createCheckpoint(player, 1337.ToString(), 1, (item - new Vector3(0f, 0f, 1.2f)).X, (item - new Vector3(0f, 0f, 1.2f)).Y, (item - new Vector3(0f, 0f, 1.2f)).Z, 1f, 1337, 77, 123, 255);
					ClientEvents.createWorkBlip(player, item.X, item.Y, item.Z, 26, 1337);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Подойдите к унитазу (метка) и нажмите E, чтобы сократить срок.", 5000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AssignWorkPoint Exception: {arg}");
		}
	}

	private static void ClearWork(ExtPlayer player)
	{
		try
		{
			player.ResetData("Demorgan.WorkIndex");
			ClientEvents.deleteCheckpoint(player, 1337.ToString());
			ClientEvents.deleteWorkBlip(player);
		}
		catch (Exception arg)
		{
			Log.Write($"ClearWork Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.DemorganWork, false, false)]
	public static void OnWorkInteract(ExtPlayer player, int index)
	{
		try
		{
			if (IsInDemorgan(player))
			{
				if (!player.HasData("Demorgan.WorkIndex"))
				{
					AssignWorkPoint(player);
				}
				else if (player.GetData<int>("Demorgan.WorkIndex") != index)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Идите к своей метке на карте.", 3000);
				}
				else if (!player.HasData("Demorgan.isMinigame") || !player.GetData<bool>("Demorgan.isMinigame"))
				{
					float item = DemorganConfig.WorkPoints[index].Heading;
					NAPI.Entity.SetEntityRotation(player, new Vector3(0f, 0f, item));
					Trigger.PlayAnimation(player, "timetable@maid@cleaning_surface@base", "base", 1);
					player.SetData("Demorgan.isMinigame", value: true);
					ClientEvents.client_portmenu_start(player, EventJson.Of(new ClientportmenuStartA0Payload
					{
						callback = "Demorgan.EndMinigame",
						requirementScore = 100
					}));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWorkInteract Exception: {arg}");
		}
	}

	[CustomEvent("Demorgan.EndMinigame")]
	public static void EndMinigame(ExtPlayer player)
	{
		try
		{
			if (player.HasData("Demorgan.isMinigame") && player.GetData<bool>("Demorgan.isMinigame"))
			{
				Trigger.StopAnimation(player);
				ClientEvents.client_demorgan_toiletStop(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndMinigame Exception: {arg}");
		}
	}

	[CustomEvent("Demorgan.EndMinigameY")]
	public static void EndMinigameY(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && IsInDemorgan(player) && player.HasData("Demorgan.isMinigame") && player.GetData<bool>("Demorgan.isMinigame") && !Admin.RejectPendingPunishment(player, characterData.UUID))
			{
				player.SetData("Demorgan.isMinigame", value: false);
				Trigger.StopAnimation(player);
				ClientEvents.client_demorgan_toiletStop(player);
				Sounds.Play3d(player.Position, 20f, $"demorgan_toilet_finish_{player.Value}_{Environment.TickCount}", "cloud/sound/minigames/toilet/finish.mp3", new SoundData
				{
					volume = 0.55,
					maxDistance = 20,
					fade = 0,
					loop = false,
					looped = false,
					dimension = (int)player.Dimension
				});
				int exclude = (player.HasData("Demorgan.WorkIndex") ? player.GetData<int>("Demorgan.WorkIndex") : (-1));
				characterData.DemorganTime = DemorganConfig.ClampWorkReduce(characterData.DemorganTime);
				ClientEvents.update_JailTime_client(player, characterData.DemorganTime);
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
				if (characterData.DemorganTime <= 0)
				{
					ReleaseFromDemorgan(player);
					return;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"-{15} сек. к сроку.", 3000);
				AssignWorkPoint(player, exclude);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndMinigameY Exception: {arg}");
		}
	}

	[CustomEvent("Demorgan.NoEnd")]
	public static void NoEnd(ExtPlayer player)
	{
		try
		{
			player.SetData("Demorgan.isMinigame", value: false);
			Trigger.StopAnimation(player);
			ClientEvents.client_demorgan_toiletStop(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось почистить. Попробуйте ещё раз.", 3000);
		}
		catch (Exception arg)
		{
			Log.Write($"NoEnd Exception: {arg}");
		}
	}

	[CustomEvent("Demorgan.FailMinigame")]
	public static void FailMinigame(ExtPlayer player)
	{
		try
		{
			player.SetData("Demorgan.isMinigame", value: false);
			Trigger.StopAnimation(player);
			ClientEvents.client_demorgan_toiletStop(player);
		}
		catch (Exception arg)
		{
			Log.Write($"FailMinigame Exception: {arg}");
		}
	}
}
