using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class Lumberjack : Script
{
	private static readonly nLog Log = new nLog("Jobs.Lumberjack");

	private const int WorkAxeMaxDurability = 1250;

	private const int WorkAxeHitCost = 6;

	private const int TreeCutClicks = 4;

	private const int ChopHitCooldownMs = 900;

	private const int TreeRebirthMs = 300000;

	private const string DataChopClicks = "LUMBER_CHOPS";

	private const string DataChopTree = "LUMBER_TREE";

	private const string DataChopAt = "LUMBER_CHOP_AT";

	private const string DataChopStart = "LUMBER_CHOP_START";

	private const string DataChopAnimGen = "LUMBER_ANIM_GEN";

	private const int HitAnimStopMs = 1000;

	private const string SharedJobTree = "JOB_TREE";

	private const float PineTreeSink = 2.2f;

	private const float DefaultTreeSink = 0.45f;

	private const float MaxTreeDistance = 3f;

	private static Dictionary<int, TreesData> TreesData = new Dictionary<int, TreesData>();

	public static List<(string, Vector3)> TreesPositions = new List<(string, Vector3)>
	{
		("prop_tree_pine_02", new Vector3(-704.233f, 5325.8584f, 70.596504f)),
		("prop_tree_pine_02", new Vector3(-694.4837f, 5328.7896f, 69.63417f)),
		("prop_tree_pine_02", new Vector3(-692.9101f, 5337.2246f, 69.086845f)),
		("prop_tree_pine_02", new Vector3(-683.1245f, 5340.0083f, 67.92213f)),
		("prop_tree_pine_02", new Vector3(-677.71655f, 5345.0864f, 66.37399f)),
		("prop_tree_pine_02", new Vector3(-681.06134f, 5353.5127f, 66.05743f)),
		("prop_tree_pine_02", new Vector3(-677.79865f, 5362.12f, 63.319683f)),
		("prop_tree_pine_02", new Vector3(-680.8653f, 5366.6606f, 62.54739f)),
		("prop_tree_pine_02", new Vector3(-687.5718f, 5372.3706f, 61.405266f)),
		("prop_tree_pine_02", new Vector3(-690.6523f, 5380.9805f, 58.512245f)),
		("prop_tree_pine_02", new Vector3(-690.3154f, 5390.7974f, 55.1842f)),
		("prop_tree_pine_02", new Vector3(-693.22363f, 5395.8296f, 53.88515f)),
		("prop_tree_pine_02", new Vector3(-691.701f, 5401.9307f, 51.70739f)),
		("prop_tree_pine_02", new Vector3(-687.5034f, 5405.282f, 50.59054f)),
		("prop_tree_pine_02", new Vector3(-709.9407f, 5408.431f, 51.58621f)),
		("prop_tree_pine_02", new Vector3(-712.67053f, 5413.8613f, 49.63518f)),
		("prop_tree_pine_02", new Vector3(-706.9726f, 5423.0024f, 46.15637f)),
		("prop_tree_pine_02", new Vector3(-711.30286f, 5423.625f, 46.054394f)),
		("prop_tree_pine_02", new Vector3(-715.84534f, 5426.0083f, 45.378223f)),
		("prop_tree_pine_02", new Vector3(-719.1056f, 5427.6895f, 44.886814f)),
		("prop_tree_pine_02", new Vector3(-700.35284f, 5448.2305f, 45.214622f)),
		("prop_tree_pine_02", new Vector3(-692.20795f, 5449.8784f, 46.412914f)),
		("prop_tree_pine_02", new Vector3(-695.3328f, 5458.5493f, 45.82539f)),
		("prop_tree_pine_02", new Vector3(-696.5615f, 5463.1333f, 45.756577f)),
		("prop_tree_pine_02", new Vector3(-693.10724f, 5469.9004f, 46.736416f)),
		("prop_tree_pine_02", new Vector3(-685.2898f, 5464.219f, 47.7478f)),
		("prop_tree_pine_02", new Vector3(-679.0548f, 5458.432f, 48.018467f)),
		("prop_tree_pine_02", new Vector3(-671.55286f, 5457.155f, 49.07504f)),
		("prop_tree_pine_02", new Vector3(-670.64624f, 5453.8633f, 49.001682f)),
		("prop_tree_pine_02", new Vector3(-662.22845f, 5450.969f, 50.126457f)),
		("prop_tree_pine_02", new Vector3(-659.776f, 5453.2676f, 50.67284f)),
		("prop_tree_pine_02", new Vector3(-659.3388f, 5457.664f, 51.23523f)),
		("prop_tree_pine_02", new Vector3(-654.7445f, 5465.5254f, 52.161427f)),
		("prop_tree_pine_02", new Vector3(-656.61066f, 5469.9697f, 51.955154f)),
		("prop_tree_pine_02", new Vector3(-660.4903f, 5476.9463f, 51.223446f)),
		("prop_tree_pine_02", new Vector3(-663.6913f, 5482.79f, 50.288013f)),
		("prop_tree_pine_02", new Vector3(-663.6149f, 5487.6445f, 49.7648f)),
		("prop_tree_pine_02", new Vector3(-661.99506f, 5492.773f, 49.2454f)),
		("prop_tree_pine_02", new Vector3(-653.47656f, 5488.7754f, 50.61717f)),
		("prop_tree_pine_02", new Vector3(-646.8523f, 5493.2983f, 51.213787f)),
		("prop_tree_pine_02", new Vector3(-627.4256f, 5475.7246f, 53.3237f)),
		("prop_tree_pine_02", new Vector3(-619.49677f, 5477.3813f, 52.93917f)),
		("prop_tree_pine_02", new Vector3(-616.22687f, 5470.889f, 54.701435f)),
		("prop_tree_pine_02", new Vector3(-608.9035f, 5470.3345f, 55.901f)),
		("prop_tree_pine_02", new Vector3(-603.8147f, 5474.82f, 55.14586f)),
		("prop_tree_pine_02", new Vector3(-601.7412f, 5483.5127f, 54.00001f)),
		("prop_tree_pine_02", new Vector3(-601.20135f, 5487.905f, 53.576572f)),
		("prop_tree_pine_02", new Vector3(-600.21704f, 5493.2456f, 53.08748f)),
		("prop_tree_pine_02", new Vector3(-601.59283f, 5502.131f, 51.657875f)),
		("prop_tree_pine_02", new Vector3(-597.5577f, 5503.201f, 51.894314f)),
		("prop_tree_pine_02", new Vector3(-593.8864f, 5503.4805f, 52.3243f)),
		("prop_tree_pine_02", new Vector3(-588.3376f, 5507.2065f, 52.584114f)),
		("prop_tree_pine_02", new Vector3(-586.90625f, 5516.862f, 51.521194f)),
		("prop_tree_pine_02", new Vector3(-582.7861f, 5518.1504f, 52.23695f)),
		("prop_tree_pine_02", new Vector3(-574.1336f, 5515.801f, 54.71404f)),
		("prop_tree_pine_02", new Vector3(-566.9895f, 5509.566f, 57.331085f)),
		("prop_tree_pine_02", new Vector3(-559.4569f, 5507.576f, 59.335136f)),
		("prop_tree_pine_02", new Vector3(-558.67926f, 5517.031f, 59.002872f)),
		("prop_tree_pine_02", new Vector3(-554.54333f, 5527.7676f, 59.027023f)),
		("prop_tree_pine_02", new Vector3(-544.54504f, 5523.395f, 60.91409f))
	};

	private static float GetTreeSink(string model)
	{
		if (!(model == "prop_tree_pine_02"))
		{
			return 0.45f;
		}
		return 2.2f;
	}

	private static bool IsNearTree(ExtPlayer player, TreesData treesData)
	{
		if (player != null && treesData != null)
		{
			return player.Position.DistanceTo(treesData.TreePosition) <= 3f;
		}
		return false;
	}

	private static GTANetworkAPI.Object? SpawnTreeObject(int index)
	{
		GTANetworkAPI.Object obj = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(TreesPositions[index].Item1), GetTreeObjectPos(index), new Vector3(0f, 0f, 0f), byte.MaxValue, 0u);
		if (obj != null)
		{
			Trigger.SetSharedData(obj, "JOB_TREE", true);
		}
		return obj;
	}

	private static Vector3 GetTreeObjectPos(int index)
	{
		var (model, vector) = TreesPositions[index];
		return new Vector3(vector.X, vector.Y, vector.Z - GetTreeSink(model));
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStartHandler()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Lumberjack.onResourceStartHandler", () =>
		{
			onResourceStartHandler();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < TreesPositions.Count; num++)
			{
				TreesData.Add(num, new TreesData(num, new Vector3(TreesPositions[num].Item2.X, TreesPositions[num].Item2.Y, (double)TreesPositions[num].Item2.Z + 1.25)));
				TreesData[num].TreeShape = CustomColShape.CreateSphereColShape(new Vector3(TreesPositions[num].Item2.X, TreesPositions[num].Item2.Y, (double)TreesPositions[num].Item2.Z + 1.25), 1.75f, 0u, ColShapeEnums.LumberjackTree, num);
				TreesData[num].TreeObject = SpawnTreeObject(num);
			}
			Main.CreateBlip(new Main.BlipData(468, LangFunc.GetText(LangType.Ru, DataName.LesniyeResi), new Vector3(-704.233f, 5325.8584f, 70.596504f), 2, shortRange1: true));
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStartHandler Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.LumberjackTree, true, false)]
	public static void OnEnterTreeShape(ExtPlayer player, int TreeIndex)
	{
		try
		{
			if (player.IsCharacterData() && TreesData.ContainsKey(TreeIndex))
			{
				TreesData treesData = TreesData[TreeIndex];
				if (treesData.TreeStage <= 1 && !(treesData.TreePosition == null))
				{
					ClientEvents.lumberjackJob_setTreeInfo(player, TreeIndex, treesData.TreeStage, treesData.TreePosition.X, treesData.TreePosition.Y, treesData.TreePosition.Z, treesData.TreeHP);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnEnterTreeShape Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.LumberjackTree, false, true)]
	public static void OnExitTreeShape(ExtPlayer player, int TreeIndex)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.lumberjackJob_clearInfo(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnExitTreeShape Exception: " + ex.ToString());
		}
	}

	private static ItemStruct? GetHeldWorkAxe(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index < 0)
		{
			return null;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
		if (itemData == null || itemData.ItemId != ItemId.WorkAxe)
		{
			return null;
		}
		return new ItemStruct("fastSlots", sessionData.ActiveWeap.Index, itemData);
	}

	private static void WearWorkAxe(ExtPlayer player, ItemStruct workAxe)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || workAxe?.Item == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(workAxe.Item.Data) || !int.TryParse(workAxe.Item.Data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			result = 1250;
		}
		result -= 6;
		if (result <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AxeBroken), 3000);
			WeaponRepository.RemoveHands(player);
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", workAxe.Location ?? "fastSlots", workAxe.Item.ItemId);
			return;
		}
		workAxe.Item.Data = result.ToString(CultureInfo.InvariantCulture);
		NeptuneEvo.Chars.Repository.SetItemData(player, workAxe.Location ?? "fastSlots", workAxe.Index, workAxe.Item, send: true, check: false, isSqlUpdate: true, isInfo: false, isWeaponShot: true);
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap != null && sessionData.ActiveWeap.Index == workAxe.Index)
		{
			sessionData.ActiveWeap = new ItemStruct("fastSlots", workAxe.Index, workAxe.Item);
		}
	}

	[CustomEvent("Lumberjack_HitTree")]
	public static void Lumberjack_HitTree(ExtPlayer player, int TreeIndex)
	{
		if (!InboundArgs.Lumberjack_HitTreeArgs.TryParse(new object[1] { TreeIndex }, out var dto, out var _))
		{
			return;
		}
		TreeIndex = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("Lumberjack_HitTree"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (sessionData.AnimationUse != null || Main.IHaveDemorgan(player, withsmg: true) || WorkManager.BlockCivilianWorkIfOnDuty(player) || TreeIndex < 0 || !TreesData.ContainsKey(TreeIndex) || !TreesData.ContainsKey(TreeIndex))
				{
					return;
				}
				TreesData treesData = TreesData[TreeIndex];
				if (!IsNearTree(player, treesData) || treesData.TreeStage != 0)
				{
					return;
				}
				if (GetHeldWorkAxe(player) == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoAxe), 3000);
					return;
				}
				if (treesData.StartedTreeHitPlayerInfo != null)
				{
					if (!treesData.StartedTreeHitPlayerInfo.IsCharacterData())
					{
						treesData.StartedTreeHitPlayerInfo = null;
					}
					else
					{
						if (!(treesData.StartedTreeHitPlayerInfo.Position.DistanceTo(treesData.TreePosition) >= 3f))
						{
							if (treesData.StartedTreeHitPlayerInfo == player)
							{
								player.SetData("LUMBER_CHOPS", 0);
								player.SetData("LUMBER_TREE", TreeIndex);
								player.SetData("LUMBER_CHOP_START", DateTime.Now);
								player.ResetData("LUMBER_CHOP_AT");
								Main.OnAntiAnim(player);
								ClientEvents.lumberjackJob_startProcess(player);
							}
							else
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyCutting), 3000);
							}
							return;
						}
						treesData.StartedTreeHitPlayerInfo = null;
					}
				}
				if (treesData.LastTreeHitPlayer != null && treesData.LastTreeHitPlayer != player)
				{
					if (!treesData.LastTreeHitPlayer.IsCharacterData())
					{
						treesData.LastTreeHitPlayer = null;
					}
					else if (treesData.LastTreeHitPlayer.Position.DistanceTo(treesData.TreePosition) >= 3f)
					{
						treesData.LastTreeHitPlayer = null;
					}
					else if (treesData.LastTreeHitTime > DateTime.Now)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyCutting), 3000);
						return;
					}
				}
				treesData.StartedTreeHitPlayerInfo = player;
				treesData.LastTreeHitPlayer = player;
				treesData.LastTreeHitTime = DateTime.Now.AddSeconds(90.0);
				player.SetData("LUMBER_CHOPS", 0);
				player.SetData("LUMBER_TREE", TreeIndex);
				player.SetData("LUMBER_CHOP_START", DateTime.Now);
				player.ResetData("LUMBER_CHOP_AT");
				Main.OnAntiAnim(player);
				ClientEvents.lumberjackJob_startProcess(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_HitTree Exception: " + ex.ToString());
		}
	}

	[CustomEvent("Lumberjack_ChopHit")]
	public static void Lumberjack_ChopHit(ExtPlayer player, int TreeIndex)
	{
		if (!InboundArgs.Lumberjack_ChopHitArgs.TryParse(new object[1] { TreeIndex }, out var dto, out var _))
		{
			return;
		}
		TreeIndex = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!player.HasData("LUMBER_TREE") || player.GetData<int>("LUMBER_TREE") != TreeIndex)
			{
				ClientEvents.lumberjackJob_stopProcess(player);
				return;
			}
			if (sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || Main.IHaveDemorgan(player, withsmg: true) || TreeIndex < 0 || !TreesData.ContainsKey(TreeIndex))
			{
				AbortChopWithClientReset(player, TreeIndex);
				return;
			}
			TreesData treesData = TreesData[TreeIndex];
			if (!IsNearTree(player, treesData))
			{
				ClearChopSession(player, TreeIndex);
				ClientEvents.lumberjackJob_stopProcess(player);
				return;
			}
			if (treesData.TreeStage != 0 || treesData.StartedTreeHitPlayerInfo != player)
			{
				AbortChopWithClientReset(player, TreeIndex);
				return;
			}
			if (player.HasData("LUMBER_CHOP_AT") && !EconomyInputValidation.IsChopHitCooldownReady(DateTime.Now, player.GetData<DateTime>("LUMBER_CHOP_AT")))
			{
				int num = (player.HasData("LUMBER_CHOPS") ? player.GetData<int>("LUMBER_CHOPS") : 0);
				ClientEvents.lumberjackJob_updateTreeInfo(player, TreeIndex, treesData.TreeStage, 100 - num * 100 / 4);
				return;
			}
			ItemStruct heldWorkAxe = GetHeldWorkAxe(player);
			if (heldWorkAxe == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoAxe), 3000);
				ClearChopSession(player, TreeIndex);
				ClientEvents.lumberjackJob_stopProcess(player);
				return;
			}
			int num2 = (player.HasData("LUMBER_CHOPS") ? player.GetData<int>("LUMBER_CHOPS") : 0) + 1;
			player.SetData("LUMBER_CHOPS", num2);
			player.SetData("LUMBER_CHOP_AT", DateTime.Now.AddMilliseconds(900.0));
			WearWorkAxe(player, heldWorkAxe);
			if (GetHeldWorkAxe(player) == null)
			{
				ClearChopSession(player, TreeIndex);
				ClientEvents.lumberjackJob_stopProcess(player);
				return;
			}
			if (num2 < 4)
			{
				ClientEvents.lumberjackJob_updateTreeInfo(player, TreeIndex, treesData.TreeStage, 100 - num2 * 100 / 4);
			}
			int animGen = (player.HasData("LUMBER_ANIM_GEN") ? player.GetData<int>("LUMBER_ANIM_GEN") : 0) + 1;
			player.SetData("LUMBER_ANIM_GEN", animGen);
			Trigger.PlayAnimation(player, "melee@large_wpn@streamed_core", "car_side_attack_a", 0, share: true, null, forceReplay: true);
			Vector3 hitSoundPos = treesData.TreePosition;
			if (hitSoundPos == null)
			{
				return;
			}
			Timers.StartOnce(600, () =>
			{
				Sounds.Play3d(hitSoundPos, 20f, $"woodman_hit_{TreeIndex}", "cloud/sound/jobs/woodman/hitting.mp3", new SoundData
				{
					volume = 0.5,
					maxDistance = 18,
					fade = 0
				});
			}, isnapitask: true, "Lumberjack_ChopHit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 417);
			int chopPlayerId = player.Value;
			int chopGeneration = sessionData.SessionGeneration;
			int chopTreeIndex = TreeIndex;
			Timers.StartOnce(1000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(chopPlayerId, chopGeneration, out ExtPlayer player2) && player2.IsCharacterData() && player2.HasData("LUMBER_ANIM_GEN") && player2.GetData<int>("LUMBER_ANIM_GEN") == animGen && player2.HasData("LUMBER_TREE") && player2.GetData<int>("LUMBER_TREE") == chopTreeIndex)
					{
						Trigger.StopAnimation(player2);
						Main.OffAntiAnim(player2);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Lumberjack_ChopHit stop Exception: {arg}");
				}
			}, isnapitask: true, "Lumberjack_ChopHit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 434);
			treesData.LastTreeHitTime = DateTime.Now.AddSeconds(90.0);
			if (num2 >= 4)
			{
				TryFinishCutTree(player, TreeIndex);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_ChopHit Exception: " + ex.ToString());
			ForceStop(player);
		}
	}

	private static void ClearChopSession(ExtPlayer player, int treeIndex)
	{
		Main.OffAntiAnim(player);
		Trigger.StopAnimation(player);
		player.ResetData("LUMBER_CHOPS");
		player.ResetData("LUMBER_TREE");
		player.ResetData("LUMBER_CHOP_AT");
		player.ResetData("LUMBER_CHOP_START");
		player.ResetData("LUMBER_ANIM_GEN");
		if (TreesData.TryGetValue(treeIndex, out TreesData value) && value.StartedTreeHitPlayerInfo == player)
		{
			value.StartedTreeHitPlayerInfo = null;
		}
	}

	private static void AbortChopWithClientReset(ExtPlayer player, int treeIndex)
	{
		ClearChopSession(player, treeIndex);
		ClientEvents.lumberjackJob_stopProcess(player);
		if (TreesData.TryGetValue(treeIndex, out TreesData value))
		{
			ClientEvents.lumberjackJob_updateTreeInfo(player, treeIndex, value.TreeStage, value.TreeHP);
		}
	}

	private static bool TryFinishCutTree(ExtPlayer player, int TreeIndex)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (!FunctionsAccess.IsWorking("Lumberjack_CutTree"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			AbortChopWithClientReset(player, TreeIndex);
			return false;
		}
		if (sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || Main.IHaveDemorgan(player, withsmg: true))
		{
			AbortChopWithClientReset(player, TreeIndex);
			return false;
		}
		if ((player.HasData("LUMBER_CHOPS") ? player.GetData<int>("LUMBER_CHOPS") : 0) < 4)
		{
			return false;
		}
		if (!player.HasData("LUMBER_TREE") || player.GetData<int>("LUMBER_TREE") != TreeIndex)
		{
			return false;
		}
		if (TreeIndex < 0 || !TreesData.ContainsKey(TreeIndex))
		{
			return false;
		}
		if (!IsNearTree(player, TreesData[TreeIndex]))
		{
			AbortChopWithClientReset(player, TreeIndex);
			return false;
		}
		if (!player.HasData("LUMBER_CHOP_START") || !EconomyInputValidation.IsChopSessionMinTimeMet(DateTime.Now, player.GetData<DateTime>("LUMBER_CHOP_START"), 4, 900))
		{
			AbortChopWithClientReset(player, TreeIndex);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Рубка слишком быстрая, начните заново.", 3000);
			return false;
		}
		TreesData treesData = TreesData[TreeIndex];
		if (treesData.TreeStage != 0)
		{
			AbortChopWithClientReset(player, TreeIndex);
			return false;
		}
		if (treesData.StartedTreeHitPlayerInfo != null && treesData.StartedTreeHitPlayerInfo != player)
		{
			AbortChopWithClientReset(player, TreeIndex);
			return false;
		}
		Main.OffAntiAnim(player);
		Trigger.StopAnimation(player);
		player.ResetData("LUMBER_CHOPS");
		player.ResetData("LUMBER_TREE");
		player.ResetData("LUMBER_CHOP_AT");
		player.ResetData("LUMBER_CHOP_START");
		player.ResetData("LUMBER_ANIM_GEN");
		treesData.TreeHP = 0;
		treesData.TreeStage = 1;
		treesData.StartedTreeHitPlayerInfo = null;
		treesData.LastTreeHitPlayer = null;
		string item = TreesPositions[TreeIndex].Item1;
		Vector3 treeObjectPos = GetTreeObjectPos(TreeIndex);
		float heading = player.Heading;
		GTANetworkAPI.Object treeToRemove = treesData.TreeObject;
		ClientEvents.lumberjackJob_stopProcess(player);
		ClientEvents.lumberjackJob_treeFallInRange(treesData.TreePosition, 80f, TreeIndex, item, treeObjectPos.X, treeObjectPos.Y, treeObjectPos.Z, heading);
		ClientEvents.lumberjackJob_treeStateInRange(treesData.TreePosition, 150f, TreeIndex, treesData.TreeStage);
		Zdobich.OnGatherProgress(player, zdobich_quests.ChopTrees);
		if (treesData.TreePosition == null)
		{
			return false;
		}
		Sounds.Play3d(treesData.TreePosition, 50f, $"woodman_fall_{TreeIndex}", "cloud/sound/jobs/woodman/falling-tree.mp3", new SoundData
		{
			volume = 0.45,
			maxDistance = 50,
			fade = 0
		});
		Timers.StartOnce(6000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (treeToRemove != null && treeToRemove.Exists)
					{
						treeToRemove.Delete();
					}
					if (TreesData.TryGetValue(TreeIndex, out TreesData value) && value.TreeObject == treeToRemove)
					{
						value.TreeObject = null;
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Lumberjack_CutTree delete Exception: {arg}");
				}
			}, "TryFinishCutTree", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 573);
		}, isnapitask: true, "TryFinishCutTree", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 573);
		int uuid = characterData.UUID;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{uuid}", "inventory", ItemId.WoodOak, 1).ConfigureAwait(continueOnCapturedContext: false);
				bool granted = tuple.Item1 >= 0 && tuple.Item2 <= 0;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (granted && treesData.TreeStage == 1)
					{
						treesData.TreeStage = 2;
					}
					if (Main.SafeEntityExists(player))
					{
						if (!granted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoreLogs), 3000);
						}
						ClientEvents.lumberjackJob_updateTreeInfo(player, TreeIndex, treesData.TreeStage, treesData.TreeHP);
					}
					if (treesData.TreePosition != null)
					{
						ClientEvents.lumberjackJob_treeStateInRange(treesData.TreePosition, 150f, TreeIndex, treesData.TreeStage);
					}
				}, "TryFinishCutTree", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 596).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"Lumberjack wood grant Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryFinishCutTree", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 589) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoreLogs), 3000);
		}
		if (treesData.RebirthTimer != null)
		{
			Timers.Stop(treesData.RebirthTimer);
		}
		treesData.RebirthTimer = Timers.StartOnce($"TreeRebirthTimer{TreeIndex}", 300000, () =>
		{
			TreeRebirthTimerFunction(TreeIndex);
		}, isnapitask: true);
		return true;
	}

	[CustomEvent("Lumberjack_CutTree")]
	public static void Lumberjack_CutTree(ExtPlayer player, int TreeIndex)
	{
		if (!InboundArgs.Lumberjack_CutTreeArgs.TryParse(new object[1] { TreeIndex }, out var dto, out var _))
		{
			return;
		}
		TreeIndex = dto.A0;
		try
		{
			TryFinishCutTree(player, TreeIndex);
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_CutTree Exception: " + ex.ToString());
		}
	}

	[CustomEvent("Lumberjack_StartAnimCutTree")]
	public static void Lumberjack_StartAnimCutTree(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && player.HasData("LUMBER_TREE"))
			{
				int data = player.GetData<int>("LUMBER_TREE");
				if (data < 0 || !TreesData.ContainsKey(data) || !IsNearTree(player, TreesData[data]))
				{
					ClearChopSession(player, data);
					ClientEvents.lumberjackJob_stopProcess(player);
				}
				else
				{
					Main.OnAntiAnim(player);
					Trigger.PlayAnimation(player, "melee@large_wpn@streamed_core", "car_side_attack_a", 0, share: true, null, forceReplay: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_StartAnimCutTree Exception: " + ex.ToString());
		}
	}

	[CustomEvent("Lumberjack_StopCutTree")]
	public static void Lumberjack_StopCutTree(ExtPlayer player, int TreeIndex)
	{
		if (!InboundArgs.Lumberjack_StopCutTreeArgs.TryParse(new object[1] { TreeIndex }, out var dto, out var _))
		{
			return;
		}
		TreeIndex = dto.A0;
		try
		{
			if (player.IsCharacterData() && player.HasData("LUMBER_TREE") && player.GetData<int>("LUMBER_TREE") == TreeIndex)
			{
				ClearChopSession(player, TreeIndex);
				ClientEvents.lumberjackJob_stopProcess(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_StopCutTree Exception: " + ex.ToString());
		}
	}

	public static void ForceStop(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData() && player.HasData("LUMBER_TREE"))
			{
				int data = player.GetData<int>("LUMBER_TREE");
				ClearChopSession(player, data);
				ClientEvents.lumberjackJob_stopProcess(player);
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
		ForceStop(player);
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnDisconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		ForceStop(player);
	}

	private static List<ItemId> GetItems()
	{
		return new List<ItemId> { ItemId.WoodOak };
	}

	[CustomEvent("Lumberjack_TakeTimber")]
	public static void Lumberjack_TakeTimber(ExtPlayer player, int TreeIndex)
	{
		if (InboundArgs.Lumberjack_TakeTimberArgs.TryParse(new object[1] { TreeIndex }, out var dto, out var _))
		{
			TreeIndex = dto.A0;
			TakeTimberCore(player, TreeIndex);
		}
	}

	private static void TakeTimberCore(ExtPlayer player, int TreeIndex)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsCharacterData())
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
			else
			{
				if (sessionData.AnimationUse != null || Main.IHaveDemorgan(player, withsmg: true) || TreeIndex < 0 || !TreesData.ContainsKey(TreeIndex) || !IsNearTree(player, TreesData[TreeIndex]) || !TreesData.ContainsKey(TreeIndex))
				{
					return;
				}
				TreesData treesData = TreesData[TreeIndex];
				if (IsNearTree(player, treesData) && treesData.TreeStage == 1)
				{
					treesData.TreeStage = 2;
					int uuid = characterData.UUID;
					int treeIndex = TreeIndex;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						try
						{
							(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{uuid}", "inventory", ItemId.WoodOak, 1).ConfigureAwait(continueOnCapturedContext: false);
							bool granted = tuple.Item1 >= 0 && tuple.Item2 <= 0;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								FinishTakeTimber(player, treeIndex, treesData, granted);
							}, "TakeTimberCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 783).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"Lumberjack timber grant Exception: {arg}");
							await Trigger.RunOnMainThreadAsync(() =>
							{
								FinishTakeTimber(player, treeIndex, treesData, granted: false);
							}, "TakeTimberCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 788).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TakeTimberCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Lumberjack.cs", 777) != TaskQueueAdmitResult.Accepted)
					{
						FinishTakeTimber(player, treeIndex, treesData, granted: false);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Lumberjack_TakeTimber Exception: " + ex.ToString());
		}
	}

	private static void FinishTakeTimber(ExtPlayer player, int treeIndex, TreesData treesData, bool granted)
	{
		if (!granted && treesData.TreeStage == 2)
		{
			treesData.TreeStage = 1;
		}
		if (Main.SafeEntityExists(player))
		{
			if (granted)
			{
				Trigger.TaskPlayAnim(player, "random@domestic", "pickup_low", 39);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoreLogs), 3000);
			}
			ClientEvents.lumberjackJob_updateTreeInfo(player, treeIndex, treesData.TreeStage, treesData.TreeHP);
		}
		if (treesData.TreePosition != null)
		{
			ClientEvents.lumberjackJob_treeStateInRange(treesData.TreePosition, 150f, treeIndex, treesData.TreeStage);
		}
	}

	private static void TreeRebirthTimerFunction(int TreeIndex)
	{
		try
		{
			if (!TreesData.ContainsKey(TreeIndex))
			{
				return;
			}
			TreesData treesData = TreesData[TreeIndex];
			if (treesData.TreeStage != 0)
			{
				treesData.TreeHP = 100;
				treesData.TreeStage = 0;
				treesData.StartedTreeHitPlayerInfo = null;
				if (treesData.TreeObject != null && treesData.TreeObject.Exists)
				{
					treesData.TreeObject.Delete();
				}
				treesData.TreeObject = SpawnTreeObject(TreeIndex);
				ClientEvents.lumberjackJob_treeStateInRange(treesData.TreePosition, 150f, TreeIndex, treesData.TreeStage);
				ClientEvents.lumberjackJob_updateTreeInfoInRange(treesData.TreePosition, 2.5f, TreeIndex, treesData.TreeStage, treesData.TreeHP);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TreeRebirthTimerFunction Exception: " + ex.ToString());
		}
	}

	[CustomEvent("PlayerSellTrees")]
	public static void PlayerSellTrees(ExtPlayer player, int stock_item_index, int amount)
	{
		if (!InboundArgs.PlayerSellTreesArgs.TryParse(new object[2] { stock_item_index, amount }, out var dto, out var _))
		{
			return;
		}
		stock_item_index = dto.A0;
		amount = dto.A1;
		try
		{
			if (player.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Дерево сдавайте на склады Палето, Зерно или Ламеса.", 4000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerSellTrees Exception: " + ex.ToString());
		}
	}
}
