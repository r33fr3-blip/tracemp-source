using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Shaxta : Script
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

	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("Jobs.Shaxta");

	private const string DataHitAnimGen = "SHAXT_ANIM_GEN";

	private const int HitAnimStopMs = 1000;

	private static List<Checkpoint> Checkpoints = new List<Checkpoint>
	{
		new Checkpoint(new Vector3(1411.1045, -292.22626, 84.70663), 46.6621),
		new Checkpoint(new Vector3(1409.5, -288.74435, 84.8992), 176.74068),
		new Checkpoint(new Vector3(1406.3845, -287.95016, 85.03753), 97.666794),
		new Checkpoint(new Vector3(1404.7992, -290.73813, 85.25065), 60.355797),
		new Checkpoint(new Vector3(1405.7875, -294.29123, 85.22089), -153.62675),
		new Checkpoint(new Vector3(1408.3539, -295.96304, 84.8243), 178.92366),
		new Checkpoint(new Vector3(1410.4233, -298.2593, 84.81634), 67.196915)
	};

	private static List<Checkpoint> SellCheckpoints = new List<Checkpoint>
	{
		new Checkpoint(new Vector3(1374.0671, -273.87424, 88.614365), -46.18571),
		new Checkpoint(new Vector3(1375.1088, -270.00677, 88.81005), -154.7211),
		new Checkpoint(new Vector3(1377.6061, -273.25192, 88.4909), 79.30924),
		new Checkpoint(new Vector3(1377.0012, -274.03156, 88.429146), 43.379047),
		new Checkpoint(new Vector3(1377.5669, -270.01636, 88.60035), -128.69736)
	};

	private static readonly Dictionary<int, DateTime> _lastBetTime = new Dictionary<int, DateTime>();

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Shaxta.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			Main.CreateBlip(new Main.BlipData(351, "Шахтер", new Vector3(1353.0763, -257.55453, 94.15909), 2, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", new Vector3(1353.0763, -257.55453, 94.15909), 174.32854f, 0u, null, ColShapeEnums.NPC_Shaxta, "~y~NPC~w~ Yannis White\nРуководитель стройки");
			int num = 0;
			foreach (Checkpoint checkpoint in Checkpoints)
			{
				CustomColShape.CreateCylinderColShape(checkpoint.Position, 1f, 2f, 0u, ColShapeEnums.ShaxtaPoint, num);
				num++;
			}
			num = 0;
			foreach (Checkpoint sellCheckpoint in SellCheckpoints)
			{
				CustomColShape.CreateCylinderColShape(sellCheckpoint.Position, 1f, 2f, 0u, ColShapeEnums.ShaxtaSellPoint, num);
				num++;
			}
			Log.Write("Работа Шахтер | Успешно загружена! ");
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.NPC_Shaxta, false, false)]
	public static void OnShaxta(ExtPlayer player, int index)
	{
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
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				if (characterData.WorkID == 1 && sessionData.WorkData.OnWork)
				{
					player.SelectQuest(new PlayerQuestModel("npc_shaxta", -1, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_shaxta", -1, 0, 0);
				}
				else
				{
					player.SelectQuest(new PlayerQuestModel("npc_shaxta", 0, 0, Complete: false, DateTime.Now));
					ClientEvents.client_quest_open(player, index, "npc_shaxta", 0, 0, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartWorkDay Exception: " + ex.ToString());
		}
	}

	public static void Take(ExtPlayer player, int index)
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
		switch (index)
		{
		case 1:
			if (characterData.WorkID == 1 && sessionData.WorkData.OnWork)
			{
				player.SelectQuest(new PlayerQuestModel("npc_shaxta", -1, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_shaxta", -1, 0, 0);
			}
			else
			{
				player.SelectQuest(new PlayerQuestModel("npc_shaxta", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_shaxta", 0, 0, 0);
			}
			break;
		case 2:
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Квестовая линия будет переработана после работ :)", 3000);
			break;
		case 3:
			if (characterData.WorkID == 0)
			{
				WorkManager.JobJoin(player, 1);
			}
			if (characterData.WorkID == 1)
			{
				StartWork(player);
			}
			break;
		case 4:
		{
			if (characterData.WorkID == 0)
			{
				WorkManager.JobJoin(player, 1);
			}
			if (characterData.WorkID != 1)
			{
				break;
			}
			if (sessionData.WorkData.WorkBuyUpgrade > 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уже купили улучшение.", 3000);
				break;
			}
			int num = 5000;
			if (UpdateData.CanIChange(player, num, errortext: true) == byte.MaxValue)
			{
				string shaxtaOp = EconomyOperationKeys.ForAttempt("job", "shaxta_permit", characterData.UUID, $"cost:{num}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				int shaxtaPrice = num;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(live, shaxtaOp, "job", "shaxta_permit", shaxtaPrice, "shaxtaPermit").ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							StartWork(live, upgrade: true);
						}, "Take", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 184).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Take", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 180) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			break;
		}
		case 5:
			EndWork(player);
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				long pointsCount2 = sessionData.WorkData.PointsCount;
				if (pointsCount2 > 0)
				{
					sessionData.WorkData.PointsCount = 0L;
					EconomyRewardTicks.CreditJobCash(player, "shaxta", pointsCount2, "shaxta_pay");
				}
			}
			if (characterData.WorkID == 1 && !sessionData.WorkData.OnWork)
			{
				WorkManager.Layoff(player);
			}
			break;
		case 6:
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				long pointsCount = sessionData.WorkData.PointsCount;
				if (pointsCount != 0L)
				{
					sessionData.WorkData.PointsCount = 0L;
					EconomyRewardTicks.CreditJobCash(player, "shaxta", pointsCount, "shaxta_pay");
				}
				break;
			}
		}
	}

	public static void StartWork(ExtPlayer player, bool upgrade = false)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && !WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			if (characterData.Gender)
			{
				player.SetClothes(8, 59, 0);
			}
			else
			{
				player.SetClothes(8, 36, 0);
			}
			int num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1);
			sessionData.WorkData.WorkCheck = num;
			sessionData.WorkData.OnWork = true;
			EconomyRewardTicks.BeginWorkSession(sessionData.WorkData);
			ClientEvents.createCheckpoint(player, 15.ToString(), 1, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z, 1f, 0, 255, 0, 0);
			ClientEvents.createWorkBlip(player, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z);
			if (upgrade)
			{
				sessionData.WorkData.WorkBuyUpgrade = 1;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы купили оборудование для шахтёра! Теперь Вы будете получать несколько точек для добычи руды, что сэкономит ваше время, тем самым увеличив зарплату.", 3000);
			}
			else
			{
				sessionData.WorkData.WorkBuyUpgrade = 0;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Идите к чекпоинту и начните добывать руды.", 3000);
			}
		}
	}

	public static bool EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.WorkData.OnWork)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
			ForceStop(player);
			sessionData.WorkData.OnWork = false;
			Customization.ApplyCharacter(player);
			ClientEvents.deleteCheckpoint(player, 15.ToString());
			ClientEvents.deleteWorkBlip(player);
			return true;
		}
		return false;
	}

	private static void StripWorkAttachments(ExtPlayer player)
	{
		if (!(player == null))
		{
			WeaponRepository.RemoveHands(player);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Pickaxe);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.prop_wheelbarrow01a);
		}
	}

	private static void ReleaseWorkLocks(ExtPlayer player)
	{
		if (!(player == null))
		{
			ClientEvents.blockMove(player, false);
			ClientEvents.freeze(player, false);
		}
	}

	private static void StopWorkAnim(ExtPlayer player)
	{
		if (!(player == null))
		{
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
		}
	}

	public static void ForceStop(ExtPlayer player, bool fromDeath = false)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			bool flag = characterData != null && sessionData != null && characterData.WorkID == 1 && sessionData.WorkData.OnWork;
			if (sessionData != null)
			{
				sessionData.WorkData.Packages = 0;
			}
			bool flag2 = Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe) || Attachments.HasAttachment(player, Attachments.AttachmentsName.prop_wheelbarrow01a);
			if (flag || flag2)
			{
				bool num = fromDeath || (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath));
				StripWorkAttachments(player);
				if (!num)
				{
					ReleaseWorkLocks(player);
					StopWorkAnim(player);
				}
				if (flag)
				{
					ClientEvents.client_shaxta_forceStop(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ForceStop Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			ForceStop(player, fromDeath: true);
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnDisconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			ForceStop(player);
		}
		catch (Exception ex)
		{
			Log.Write("OnDisconnect Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ShaxtaPoint, true, false)]
	public void InShaxtaPoint(ExtPlayer player, int shapeId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.WorkID == 1 && sessionData.WorkData.OnWork && shapeId == sessionData.WorkData.WorkCheck && shapeId >= 0 && shapeId < Checkpoints.Count && !(Checkpoints[shapeId].Position.DistanceTo(player.Position) > 3f))
			{
				InventoryItemData inventoryItemData = ((sessionData.ActiveWeap?.Item != null && sessionData.ActiveWeap.Index >= 0) ? NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index) : null);
				if (inventoryItemData == null || (inventoryItemData.ItemId != ItemId.Pickaxe1 && inventoryItemData.ItemId != ItemId.Pickaxe2 && inventoryItemData.ItemId != ItemId.Pickaxe3))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPickaxe), 3000);
					return;
				}
				TeleportDetectMonitor.SetEntityPositionWithReset(player, Checkpoints[shapeId].Position + new Vector3(0.0, 0.0, 1.2));
				NAPI.Entity.SetEntityRotation(player, new Vector3(0.0, 0.0, Checkpoints[shapeId].Heading));
				Main.OnAntiAnim(player);
				sessionData.WorkData.WorkCheck = shapeId;
				sessionData.WorkData.TacShaxtaStageStart = ServerTime.NowMsk;
				ClientEvents.freeze(player, true);
				ClientEvents.client_shaxta_open_progress_bar(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint Exception: " + ex.ToString());
		}
	}

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		lock (_lastBetTime)
		{
			_lastBetTime.Remove(playerId);
		}
	}

	[CustomEvent("shaxta.clicksync")]
	public void InShaxtaClick(ExtPlayer player)
	{
		try
		{
			int value = player.Handle.Value;
			if (_lastBetTime.TryGetValue(value, out var value2))
			{
				double totalMilliseconds = (DateTime.Now - value2).TotalMilliseconds;
				if (totalMilliseconds < 800.0)
				{
					AdminConsole.AntiCheatLog(player, $"подозревается в использовании читов: Слишком высокая частота вызовов события шахты (добыча камня). Интервал: {Math.Round(1000.0 - totalMilliseconds)} мс быстрее нормы.");
					return;
				}
			}
			_lastBetTime[value] = DateTime.Now;
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int workCheck = sessionData.WorkData.WorkCheck;
			if (characterData.WorkID != 1 || !sessionData.WorkData.OnWork || workCheck < 0 || workCheck >= Checkpoints.Count || Checkpoints[workCheck].Position.DistanceTo(player.Position) > 3f || sessionData.WorkData.Packages >= 14)
			{
				return;
			}
			sessionData.WorkData.Packages++;
			if (sessionData.WorkData.Packages >= 14 && sessionData.WorkData.TacShaxtaStageStart.HasValue)
			{
				double totalMilliseconds2 = (ServerTime.NowMsk - sessionData.WorkData.TacShaxtaStageStart.Value).TotalMilliseconds;
				if (totalMilliseconds2 < 10000.0)
				{
					string meta = $"{{\"work\":\"shaxta\",\"timeDiff\":{(int)totalMilliseconds2},\"stage\":\"packages14\"}}";
					AnticheatTac.LogDetect(player, "work", meta);
				}
				sessionData.WorkData.TacShaxtaStageStart = null;
			}
			int animGen = (player.HasData("SHAXT_ANIM_GEN") ? player.GetData<int>("SHAXT_ANIM_GEN") : 0) + 1;
			player.SetData("SHAXT_ANIM_GEN", animGen);
			Trigger.PlayAnimation(player, "melee@large_wpn@streamed_core", "car_side_attack_a", 0, share: true, null, forceReplay: true);
			int hitPlayerId = player.Value;
			int hitGeneration = sessionData.SessionGeneration;
			int hitShapeId = workCheck;
			Timers.StartOnce(600, () =>
			{
				if (Trigger.TryGetPlayerGeneration(hitPlayerId, hitGeneration, out ExtPlayer player2))
				{
					Sounds.PlaySelfAndNearby(player2, "cloud/sound/jobs/shaxta/kirka2.ogg");
				}
			}, isnapitask: true, "InShaxtaClick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 517);
			Timers.StartOnce(1000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(hitPlayerId, hitGeneration, out ExtPlayer player2) && player2.HasData("SHAXT_ANIM_GEN") && player2.GetData<int>("SHAXT_ANIM_GEN") == animGen)
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null)
						{
							if (sessionData2.WorkData.Packages >= 14)
							{
								player2.ResetData("SHAXT_ANIM_GEN");
								ClientEvents.client_shaxta_minigame(player2);
							}
							else
							{
								Trigger.StopAnimation(player2);
								TeleportDetectMonitor.SetEntityPositionWithReset(player2, Checkpoints[hitShapeId].Position + new Vector3(0.0, 0.0, 1.2));
								NAPI.Entity.SetEntityRotation(player2, new Vector3(0.0, 0.0, Checkpoints[hitShapeId].Heading));
								Main.OnAntiAnim(player2);
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("PlayerEnterCheckpoint Task Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "InShaxtaClick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 522);
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint Exception: " + ex.ToString());
		}
	}

	[CustomEvent("shaxta.close_minigame")]
	public void CloseMinigame(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int workCheck = sessionData.WorkData.WorkCheck;
			if (characterData.WorkID != 1 || !sessionData.WorkData.OnWork || workCheck < 0 || workCheck >= Checkpoints.Count || Checkpoints[workCheck].Position.DistanceTo(player.Position) > 3f || sessionData.WorkData.Packages < 14)
			{
				return;
			}
			player.ResetData("SHAXT_ANIM_GEN");
			int closePlayerId = player.Value;
			int closeGeneration = sessionData.SessionGeneration;
			int closeShapeId = workCheck;
			Timers.StartOnce(100, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(closePlayerId, closeGeneration, out ExtPlayer player2))
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null)
						{
							CharacterData characterData2 = player2.GetCharacterData();
							if (characterData2 != null)
							{
								Trigger.StopAnimation(player2);
								ClientEvents.freeze(player2, false);
								if (characterData2.JobSkills.ContainsKey(0))
								{
									if (characterData2.JobSkills[0] < 15000)
									{
										characterData2.JobSkills[0]++;
									}
								}
								else
								{
									characterData2.JobSkills.Add(0, 1);
								}
								NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 22);
								if (sessionData2.WorkData.WorkBuyUpgrade == 1)
								{
									sessionData2.WorkData.WorkBuyUpgrade = 2;
									int num;
									for (num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1); num == closeShapeId; num = ThreadSafeRandom.Next(0, Checkpoints.Count - 1))
									{
									}
									sessionData2.WorkData.WorkCheck = num;
									sessionData2.WorkData.Packages = 0;
									ClientEvents.createCheckpoint(player2, 15.ToString(), 1, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z, 1f, 0, 255, 0, 0);
									ClientEvents.createWorkBlip(player2, Checkpoints[num].Position.X, Checkpoints[num].Position.Y, Checkpoints[num].Position.Z);
									Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Добудьте еще руды", 3000);
								}
								else
								{
									int num2;
									for (num2 = ThreadSafeRandom.Next(0, SellCheckpoints.Count - 1); num2 == closeShapeId; num2 = ThreadSafeRandom.Next(0, SellCheckpoints.Count - 1))
									{
									}
									sessionData2.WorkData.WorkCheck = -1;
									sessionData2.WorkData.Packages = 0;
									sessionData2.WorkData.WorkWay = num2;
									ClientEvents.createCheckpoint(player2, 15.ToString(), 1, SellCheckpoints[num2].Position.X, SellCheckpoints[num2].Position.Y, SellCheckpoints[num2].Position.Z, 1f, 0, 255, 0, 0);
									ClientEvents.createWorkBlip(player2, SellCheckpoints[num2].Position.X, SellCheckpoints[num2].Position.Y, SellCheckpoints[num2].Position.Z);
									Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Отнесите добытую руду в кучу", 3000);
									Attachments.AddAttachment(player2, Attachments.AttachmentsName.prop_wheelbarrow01a);
									Main.OnAntiAnim(player2);
									ClientEvents.PlayAnimToKeyInRange(player2.Position, 80f, player2, true, "ShaxtaJob");
									ClientEvents.blockMove(player2, true);
								}
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("PlayerEnterCheckpoint Task Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "CloseMinigame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 574);
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ShaxtaSellPoint, true, false)]
	public void InSellShaxtaPoint(ExtPlayer player, int shapeId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.WorkID != 1 || !sessionData.WorkData.OnWork || shapeId != sessionData.WorkData.WorkWay || shapeId < 0 || shapeId >= SellCheckpoints.Count || SellCheckpoints[shapeId].Position.DistanceTo(player.Position) > 3f)
			{
				return;
			}
			int num = Convert.ToInt32((float)EconomyConfig.ShaxtaPayment * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player) * (float)Main.ServerSettings.MoneyMultiplier);
			(byte, float) tuple = ((byte, float))(characterData.JobSkills.ContainsKey(0) ? (((int, float))Main.GetPlayerJobLevelBonus(0, characterData.JobSkills[0])) : (0, 1f));
			if (tuple.Item1 >= 1)
			{
				num = Convert.ToInt32((float)num * tuple.Item2);
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(player, SellCheckpoints[shapeId].Position + new Vector3(0.0, 0.0, 1.2));
			NAPI.Entity.SetEntityRotation(player, new Vector3(0.0, 0.0, SellCheckpoints[shapeId].Heading));
			if (sessionData.WorkData.WorkBuyUpgrade == 2)
			{
				num *= 2;
				sessionData.WorkData.WorkBuyUpgrade = 1;
			}
			sessionData.WorkData.PointsCount += num;
			Zdobich.AddWorkQuestEarnings(player, num, paymentAlreadyInPoints: true);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"+${num}.00 (Заработано всего: ${sessionData.WorkData.PointsCount})", 3000);
			ClientEvents.blockMove(player, false);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.prop_wheelbarrow01a);
			ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, false, "ShaxtaJob");
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
			int sellPlayerId = player.Value;
			int sellGeneration = sessionData.SessionGeneration;
			int sellShapeId = shapeId;
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(sellPlayerId, sellGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null)
						{
							int num2;
							for (num2 = ThreadSafeRandom.Next(0, Checkpoints.Count - 1); num2 == sellShapeId; num2 = ThreadSafeRandom.Next(0, Checkpoints.Count - 1))
							{
							}
							sessionData2.WorkData.WorkWay = -1;
							sessionData2.WorkData.WorkCheck = num2;
							ClientEvents.createCheckpoint(player2, 15.ToString(), 1, Checkpoints[num2].Position.X, Checkpoints[num2].Position.Y, Checkpoints[num2].Position.Z, 1f, 0, 255, 0, 0);
							ClientEvents.createWorkBlip(player2, Checkpoints[num2].Position.X, Checkpoints[num2].Position.Y, Checkpoints[num2].Position.Z);
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("PlayerEnterCheckpoint Task Exception: " + ex2.ToString());
				}
			}, "InSellShaxtaPoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Shaxta.cs", 688);
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterCheckpoint Exception: " + ex.ToString());
		}
	}
}
