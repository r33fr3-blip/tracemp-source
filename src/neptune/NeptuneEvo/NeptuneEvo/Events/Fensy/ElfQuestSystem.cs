using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events.Fensy;

public class ElfQuestSystem : Script
{
	public class ElfQuestData
	{
		public int QuestType { get; set; }

		public uint Dimension { get; set; }

		public int TotalElves { get; set; }

		public int CollectedElves { get; set; }

		public DateTime StartTime { get; set; }

		public string? TimerId { get; set; }

		public string? UpdateTimerId { get; set; }

		public List<ExtPed> Elves { get; set; } = new List<ExtPed>();

		public Vector3 OriginalPosition { get; set; } = new Vector3();

		public uint OriginalDimension { get; set; }

		public ExtColShape? QuestArea { get; set; }

		public Vector3 QuestPosition { get; set; } = new Vector3();
	}

	public class SavedQuestData
	{
		public uint Dimension { get; set; }

		public int TotalElves { get; set; }

		public int CollectedElves { get; set; }

		public DateTime StartTime { get; set; }

		public Vector3 QuestPosition { get; set; } = new Vector3();

		public Vector3 OriginalPosition { get; set; } = new Vector3();

		public uint OriginalDimension { get; set; }
	}

	private static readonly nLog Log = new nLog("ElfQuestSystem");

	public static Dictionary<int, ElfQuestData> ActiveQuests = new Dictionary<int, ElfQuestData>();

	public static void StartQuest(ExtPlayer player, int questType)
	{
		ElfQuestData elfQuestData = null;
		bool flag = false;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (ActiveQuests.ContainsKey(player.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть активное задание на поиск эльфов", 3000);
				return;
			}
			string questName = "zadanie2";
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
			if (questData != null && questData.Time != DateTime.MinValue)
			{
				TimeSpan timeSpan = DateTime.Now - questData.Time;
				if (timeSpan.TotalHours < 3.0)
				{
					int num = (int)((3.0 - timeSpan.TotalHours) * 60.0);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Кулдаун еще не прошел! Осталось: {num} минут", 5000);
					return;
				}
			}
			uint num2 = (uint)(1500 + player.Id);
			Vector3 position = player.Position;
			uint dimension = sessionData.Dimension;
			int num3 = ThreadSafeRandom.Next(8, 13);
			Vector3 vector = new Vector3(3551.1416f, -4691.849f, 114.378746f);
			elfQuestData = new ElfQuestData
			{
				QuestType = questType,
				Dimension = num2,
				TotalElves = num3,
				CollectedElves = 0,
				StartTime = DateTime.Now,
				OriginalPosition = position,
				OriginalDimension = dimension,
				QuestPosition = vector
			};
			ActiveQuests[player.Id] = elfQuestData;
			flag = true;
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, vector, num2, instancedFullVoiceAndRadioReset: false);
			int iplPlayerId = player.Value;
			int iplGen = player.SessionData?.SessionGeneration ?? 0;
			bool iplRequireGen = player.SessionData != null;
			Timers.StartOnce(150, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(iplPlayerId, iplGen, iplRequireGen, out ExtPlayer player2) && (player2.Dimension == 66 || (player2.Dimension >= 1500 && player2.Dimension < 2500)))
						{
							ClientEvents.client_xmas_loadIpls(player2);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("Load IPL in StartQuest Exception: " + ex2.ToString());
					}
				}, "StartQuest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 236);
			}, isnapitask: true, "StartQuest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 236);
			ExtColShape extColShape = (ExtColShape)NAPI.ColShape.CreateSphereColShape(vector, 100f, num2);
			extColShape.OnEntityExitColShape += (ColShape shape, Player entity) =>
			{
				try
				{
					if (entity is ExtPlayer extPlayer && extPlayer.Id == player.Id && ActiveQuests.ContainsKey(extPlayer.Id) && ActiveQuests[extPlayer.Id].QuestArea == shape)
					{
						Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Вы покинули зону мероприятия! Задание провалено.", 5000);
						CompleteQuest(extPlayer, success: false);
					}
				}
				catch (Exception ex2)
				{
					Log.Write("QuestArea OnEntityExitColShape Exception: " + ex2.ToString());
				}
			};
			elfQuestData.QuestArea = extColShape;
			ClientEvents.client_elfQuestZone_create(player, vector.X, vector.Y, vector.Z, 100f);
			List<ExtPed> elves = ElfNPCs.SpawnElvesInDimension(num2, num3, player);
			elfQuestData.Elves = elves;
			if (questData == null)
			{
				qMain.SetQuests(player, questName, isInsert: true, 1);
				questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
			}
			else
			{
				questData.Status = 1;
				questData.Data = $"0/{num3}";
			}
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			string timerId = Timers.StartOnce(600000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
				{
					OnQuestTimeout(player2);
				}
			}, isnapitask: true, "StartQuest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 332);
			elfQuestData.TimerId = timerId;
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Задание начато! Найдите {num3} эльфов за 10 минут", 5000);
			StartTimerUpdate(player, 600);
			ClientEvents.client_elfQuest_updateProgress(player, 0, num3);
		}
		catch (Exception ex)
		{
			Log.Write("StartQuest Exception: " + ex.ToString());
			if (flag && elfQuestData != null)
			{
				DestroyQuestResources(elfQuestData);
				ActiveQuests.Remove(player.Id);
				ClientEvents.client_elfQuestZone_remove(player);
				StopTimerUpdate(player);
			}
		}
	}

	private static void DestroyQuestResources(ElfQuestData questData)
	{
		if (questData == null)
		{
			return;
		}
		if (!string.IsNullOrEmpty(questData.TimerId))
		{
			Timers.Stop(questData.TimerId);
			questData.TimerId = null;
		}
		if (!string.IsNullOrEmpty(questData.UpdateTimerId))
		{
			Timers.Stop(questData.UpdateTimerId);
			questData.UpdateTimerId = null;
		}
		if (questData.QuestArea != null && questData.QuestArea.Exists)
		{
			questData.QuestArea.Delete();
			questData.QuestArea = null;
		}
		if (questData.Elves == null)
		{
			return;
		}
		foreach (ExtPed item in questData.Elves.ToList())
		{
			if (item == null || !item.Exists)
			{
				continue;
			}
			if (item.HasData("ElfSoundId"))
			{
				string data = item.GetData<string>("ElfSoundId");
				if (!string.IsNullOrEmpty(data))
				{
					Controller.Destroy(data);
				}
			}
			if (item.HasData("ElfColShape"))
			{
				ExtColShape data2 = item.GetData<ExtColShape>("ElfColShape");
				if (data2 != null && data2.Exists)
				{
					CustomColShape.DeleteColShape(data2);
				}
			}
			item.Delete();
		}
		questData.Elves.Clear();
	}

	public static void CollectElf(ExtPlayer player, ExtPed elf)
	{
		try
		{
			if (!ActiveQuests.ContainsKey(player.Id))
			{
				return;
			}
			ElfQuestData elfQuestData = ActiveQuests[player.Id];
			if (!elfQuestData.Elves.Contains(elf))
			{
				return;
			}
			elfQuestData.CollectedElves++;
			elfQuestData.Elves.Remove(elf);
			Trigger.TaskPlayAnim(player, "majestic_animations", "i_heart_you", 0);
			string value = Controller.CreateSound(player, SoundType.Player, "https://cdn.trace-rp.com/cloud/sound/events/anim_shows_heart.ogg", 80);
			if (!string.IsNullOrEmpty(value))
			{
				player.SetSharedData("ElfQuestCollectSoundId", value);
			}
			if (elf != null && elf.Exists)
			{
				ParticleFxData data = new ParticleFxData
				{
					rgb = new ParticleFxColor
					{
						r = 0,
						g = 0,
						b = 0
					}
				};
				ParticleFx.PlayFXonPos(elf.Position, 50f, elf.Position.X, elf.Position.Y, elf.Position.Z, "core", "ent_amb_tnl_bubbles_lge", 5000, data);
				ClientEvents.client_elfQuest_fadeOutElf(player, elf.Value);
			}
			int collectPlayerId = player.Value;
			int collectGen = player.SessionData?.SessionGeneration ?? 0;
			bool collectRequireGen = player.SessionData != null;
			Timers.StartOnce(7000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(collectPlayerId, collectGen, collectRequireGen, out ExtPlayer player2))
						{
							if (player2.HasSharedData("ElfQuestCollectSoundId"))
							{
								string sharedData = Main.GetSharedData<string>(player2, "ElfQuestCollectSoundId");
								if (!string.IsNullOrEmpty(sharedData))
								{
									Controller.Destroy(sharedData);
									player2.ResetSharedData("ElfQuestCollectSoundId");
								}
							}
							Trigger.StopAnimation(player2);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("CollectElf Sound Task Exception: " + ex2.ToString());
					}
				}, "CollectElf", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 554);
			}, isnapitask: true, "CollectElf", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 554);
			Timers.StartOnce(5000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (elf != null && elf.Exists)
						{
							if (elf.HasData("ElfSoundId"))
							{
								string data2 = elf.GetData<string>("ElfSoundId");
								if (!string.IsNullOrEmpty(data2))
								{
									Controller.Destroy(data2);
								}
							}
							if (elf.HasData("ElfColShape"))
							{
								ExtColShape data3 = elf.GetData<ExtColShape>("ElfColShape");
								if (data3 != null && data3.Exists)
								{
									CustomColShape.DeleteColShape(data3);
								}
							}
							elf.Delete();
						}
					}
					catch (Exception ex2)
					{
						Log.Write("CollectElf Elf Delete Task Exception: " + ex2.ToString());
					}
				}, "CollectElf", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 578);
			}, isnapitask: true, "CollectElf", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 578);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string questName = "zadanie2";
				QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
				if (questData != null)
				{
					questData.Data = $"{elfQuestData.CollectedElves}/{elfQuestData.TotalElves}";
					SaveQuestData(player, elfQuestData);
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Эльф собран! ({elfQuestData.CollectedElves}/{elfQuestData.TotalElves})", 3000);
				ClientEvents.client_elfQuest_updateProgress(player, elfQuestData.CollectedElves, elfQuestData.TotalElves);
				if (elfQuestData.CollectedElves >= elfQuestData.TotalElves)
				{
					CompleteQuest(player, success: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CollectElf Exception: " + ex.ToString());
		}
	}

	private static void OnQuestTimeout(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && ActiveQuests.ContainsKey(player.Id))
			{
				CompleteQuest(player, success: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnQuestTimeout Exception: " + ex.ToString());
		}
	}

	public static void CompleteQuest(ExtPlayer player, bool success)
	{
		try
		{
			if (!ActiveQuests.ContainsKey(player.Id))
			{
				return;
			}
			ElfQuestData elfQuestData = ActiveQuests[player.Id];
			DestroyQuestResources(elfQuestData);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string questName = "zadanie2";
				QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
				long num = questData?.Time.Ticks ?? 0;
				if (questData != null)
				{
					questData.Status = 0;
					questData.Time = DateTime.Now;
					questData.Data = "0";
				}
				if (player.GetSessionData() != null)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, elfQuestData.OriginalPosition, elfQuestData.OriginalDimension, instancedFullVoiceAndRadioReset: false);
				}
				ActiveQuests.Remove(player.Id);
				if (success)
				{
					long num2 = 75000000L;
					EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("elfquest", "complete", characterData.UUID, characterData.UUID, (num > 0) ? $"t{num}" : $"run{player.Id}"), "elfquest", "complete", characterData.UUID, num2, "elfquest_complete");
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Задание выполнено! Вы получили ${num2:N0}", 5000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Задание провалено.", 5000);
				}
				ClientEvents.client_elfQuest_stopTimer(player);
				ClientEvents.client_elfQuest_updateProgress(player, 0, 0);
				ClientEvents.client_elfQuestZone_remove(player);
				StopTimerUpdate(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CompleteQuest Exception: " + ex.ToString());
		}
	}

	private static void StartTimerUpdate(ExtPlayer player, int initialSeconds)
	{
		try
		{
			if (!ActiveQuests.ContainsKey(player.Id))
			{
				return;
			}
			ClientEvents.client_elfQuest_updateTimer(player, initialSeconds);
			string updateTimerId = null;
			updateTimerId = Timers.Start(1000, () =>
			{
				if (!ActiveQuests.ContainsKey(player.Id))
				{
					if (updateTimerId != null)
					{
						Timers.Stop(updateTimerId);
					}
				}
				else
				{
					ElfQuestData elfQuestData = ActiveQuests[player.Id];
					int num = 600 - (int)(DateTime.Now - elfQuestData.StartTime).TotalSeconds;
					if (num <= 0)
					{
						if (updateTimerId != null)
						{
							Timers.Stop(updateTimerId);
						}
						ClientEvents.client_elfQuest_updateTimer(player, 0);
					}
					else
					{
						ClientEvents.client_elfQuest_updateTimer(player, num);
					}
				}
			}, isnapitask: true, "StartTimerUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 821);
			if (ActiveQuests.ContainsKey(player.Id))
			{
				ActiveQuests[player.Id].UpdateTimerId = updateTimerId;
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartTimerUpdate Exception: " + ex.ToString());
		}
	}

	private static void StopTimerUpdate(ExtPlayer player)
	{
		try
		{
			ClientEvents.client_elfQuest_updateTimer(player, 0);
		}
		catch (Exception ex)
		{
			Log.Write("StopTimerUpdate Exception: " + ex.ToString());
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		try
		{
			if (ActiveQuests.ContainsKey(player.Id))
			{
				ElfQuestData questData = ActiveQuests[player.Id];
				if (player.GetCharacterData() != null)
				{
					SaveQuestData(player, questData);
				}
				DestroyQuestResources(questData);
				ActiveQuests.Remove(player.Id);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDisconnect Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (ActiveQuests.ContainsKey(player.Id))
			{
				ElfQuestData questData = ActiveQuests[player.Id];
				SaveQuestData(player, questData);
				DestroyQuestResources(questData);
				ActiveQuests.Remove(player.Id);
				ClientEvents.client_elfQuest_stopTimer(player);
				ClientEvents.client_elfQuest_updateProgress(player, 0, 0);
				ClientEvents.client_elfQuestZone_remove(player);
				StopTimerUpdate(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	private static void SaveQuestData(ExtPlayer player, ElfQuestData questData)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string questName = "zadanie2";
				QuestData questData2 = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
				if (questData2 != null)
				{
					long num = new DateTimeOffset(questData.StartTime).ToUnixTimeSeconds();
					string data = $"{questData.Dimension}:{questData.TotalElves}:{questData.CollectedElves}:{num}:" + $"{questData.QuestPosition.X:F1}:{questData.QuestPosition.Y:F1}:{questData.QuestPosition.Z:F1}:" + $"{questData.OriginalPosition.X:F1}:{questData.OriginalPosition.Y:F1}:{questData.OriginalPosition.Z:F1}:" + $"{questData.OriginalDimension}";
					questData2.Data = data;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveQuestData Exception: " + ex.ToString());
		}
	}

	public static bool IsWinterIslandPosition(Vector3 position)
	{
		if (position == null)
		{
			return false;
		}
		if (position.X >= 2538.7634f && position.X <= 5907.7627f && position.Y >= -5468.068f && position.Y <= -4408.3843f && position.Z >= 78.698006f)
		{
			return position.Z <= 111.154915f;
		}
		return false;
	}

	public static void RestoreWinterIslandDimension(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !(characterData.CurPosition == null) && IsWinterIslandPosition(characterData.CurPosition) && player.GetSessionData() != null)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player, 66u);
				ClientEvents.client_xmas_loadIpls(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RestoreWinterIslandDimension Exception: " + ex.ToString());
		}
	}

	public static void RestoreQuestAfterRelog(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || ActiveQuests.ContainsKey(player.Id))
			{
				return;
			}
			string questName = "zadanie2";
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == questName);
			if (questData == null || questData.Status != 1 || string.IsNullOrEmpty(questData.Data) || questData.Data == "0")
			{
				return;
			}
			SavedQuestData savedQuestData = null;
			if (questData.Data.Contains(":") && questData.Data.Split(':').Length == 11)
			{
				try
				{
					string[] array = questData.Data.Split(':');
					if (array.Length == 11 && uint.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2) && int.TryParse(array[2], out var result3) && long.TryParse(array[3], out var result4) && float.TryParse(array[4], out var result5) && float.TryParse(array[5], out var result6) && float.TryParse(array[6], out var result7) && float.TryParse(array[7], out var result8) && float.TryParse(array[8], out var result9) && float.TryParse(array[9], out var result10) && uint.TryParse(array[10], out var result11))
					{
						DateTime dateTime = DateTimeOffset.FromUnixTimeSeconds(result4).DateTime;
						savedQuestData = new SavedQuestData
						{
							Dimension = result,
							TotalElves = result2,
							CollectedElves = result3,
							StartTime = dateTime,
							QuestPosition = new Vector3(result5, result6, result7),
							OriginalPosition = new Vector3(result8, result9, result10),
							OriginalDimension = result11
						};
					}
				}
				catch
				{
				}
			}
			if (savedQuestData == null)
			{
				try
				{
					savedQuestData = JsonConvert.DeserializeObject<SavedQuestData>(questData.Data);
					if (savedQuestData == null)
					{
						savedQuestData = null;
					}
				}
				catch
				{
				}
			}
			if (savedQuestData == null && questData.Data.Contains("/"))
			{
				string[] array2 = questData.Data.Split('/');
				if (array2.Length == 2 && int.TryParse(array2[0], out var result12) && int.TryParse(array2[1], out var result13))
				{
					savedQuestData = new SavedQuestData
					{
						Dimension = 66u,
						TotalElves = result13,
						CollectedElves = result12,
						StartTime = DateTime.Now.AddMinutes(-5.0),
						QuestPosition = new Vector3(3551.1416f, -4691.849f, 114.378746f),
						OriginalPosition = player.Position,
						OriginalDimension = 0u
					};
				}
			}
			if (savedQuestData == null)
			{
				Log.Write($"Failed to parse quest data for player {player.Name} (ID: {player.Id}), Data: {questData.Data}");
				return;
			}
			uint num;
			Vector3 questPosition;
			if (savedQuestData.Dimension == 66 || (savedQuestData.Dimension >= 1500 && savedQuestData.Dimension < 2500))
			{
				num = savedQuestData.Dimension;
				questPosition = savedQuestData.QuestPosition;
			}
			else
			{
				num = 66u;
				questPosition = savedQuestData.QuestPosition;
			}
			ElfQuestData elfQuestData = new ElfQuestData
			{
				QuestType = 1,
				Dimension = num,
				TotalElves = savedQuestData.TotalElves,
				CollectedElves = savedQuestData.CollectedElves,
				StartTime = savedQuestData.StartTime,
				OriginalPosition = savedQuestData.OriginalPosition,
				OriginalDimension = savedQuestData.OriginalDimension,
				QuestPosition = savedQuestData.QuestPosition
			};
			ActiveQuests[player.Id] = elfQuestData;
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, questPosition, num, instancedFullVoiceAndRadioReset: false);
			int restoreIplPlayerId = player.Value;
			int restoreIplGen = player.SessionData?.SessionGeneration ?? 0;
			bool restoreIplRequireGen = player.SessionData != null;
			Timers.StartOnce(150, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(restoreIplPlayerId, restoreIplGen, restoreIplRequireGen, out ExtPlayer player2) && (player2.Dimension == 66 || (player2.Dimension >= 1500 && player2.Dimension < 2500)))
						{
							ClientEvents.client_xmas_loadIpls(player2);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("Load IPL in RestoreQuestAfterRelog Exception: " + ex2.ToString());
					}
				}, "RestoreQuestAfterRelog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 1440);
			}, isnapitask: true, "RestoreQuestAfterRelog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 1440);
			ExtColShape extColShape = (ExtColShape)NAPI.ColShape.CreateSphereColShape(questPosition, 100f, num);
			extColShape.OnEntityExitColShape += (ColShape shape, Player entity) =>
			{
				try
				{
					if (entity is ExtPlayer extPlayer && extPlayer.Id == player.Id && ActiveQuests.ContainsKey(extPlayer.Id) && ActiveQuests[extPlayer.Id].QuestArea == shape)
					{
						Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Вы покинули зону мероприятия! Задание провалено.", 5000);
						CompleteQuest(extPlayer, success: false);
					}
				}
				catch (Exception ex2)
				{
					Log.Write("QuestArea OnEntityExitColShape Exception: " + ex2.ToString());
				}
			};
			elfQuestData.QuestArea = extColShape;
			ClientEvents.client_elfQuestZone_create(player, questPosition.X, questPosition.Y, questPosition.Z, 100f);
			int num2 = savedQuestData.TotalElves - savedQuestData.CollectedElves;
			if (num2 > 0)
			{
				List<ExtPed> elves = ElfNPCs.SpawnElvesInDimension(num, num2, player);
				elfQuestData.Elves = elves;
			}
			int num3 = 600 - (int)(DateTime.Now - savedQuestData.StartTime).TotalSeconds;
			if (num3 > 0)
			{
				int timerPlayerId = player.Value;
				int timerGeneration = sessionData.SessionGeneration;
				string timerId = Timers.StartOnce(num3 * 1000, () =>
				{
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
					{
						OnQuestTimeout(player2);
					}
				}, isnapitask: true, "RestoreQuestAfterRelog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Fensy\\ElfQuestSystem.cs", 1530);
				elfQuestData.TimerId = timerId;
				StartTimerUpdate(player, num3);
			}
			else
			{
				OnQuestTimeout(player);
				StartTimerUpdate(player, 0);
			}
			ClientEvents.client_elfQuest_updateProgress(player, savedQuestData.CollectedElves, savedQuestData.TotalElves);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Квест восстановлен! Осталось найти {num2} эльфов", 5000);
		}
		catch (Exception ex)
		{
			Log.Write("RestoreQuestAfterRelog Exception: " + ex.ToString());
		}
	}
}
