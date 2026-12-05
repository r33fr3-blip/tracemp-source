using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World.ActivityWar;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars.Animations;

public sealed class HoldingHands : Script
{
	private sealed class Pair
	{
		public ExtPlayer Leader;

		public ExtPlayer Follower;

		public int LeaderGeneration;

		public int FollowerGeneration;

		public int Token;
	}

	private static readonly nLog Log = new nLog("HoldingHands");

	public const string SharedKey = "traceHoldingHands";

	private static readonly ConcurrentDictionary<ExtPlayer, Pair> Pairs = new ConcurrentDictionary<ExtPlayer, Pair>();

	private static int nextToken;

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		Timers.Start("holdingHandsSessionGuard", 1000, () =>
		{
			Pair[] array = Pairs.Values.Distinct().ToArray();
			foreach (Pair pair in array)
			{
				if (!IsLive(pair.Leader, pair.LeaderGeneration) || !IsLive(pair.Follower, pair.FollowerGeneration) || !CanWalk(pair.Leader) || !CanWalk(pair.Follower) || pair.Leader.Dimension != pair.Follower.Dimension || pair.Leader.Position.DistanceTo(pair.Follower.Position) > 5f)
				{
					Stop(pair.Leader);
				}
			}
		}, isnapitask: true);
	}

	private static bool IsLive(ExtPlayer player, int generation)
	{
		if (player != null && player.Exists)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			return sessionData.SessionGeneration == generation;
		}
		return false;
	}

	private static bool CanWalk(ExtPlayer player)
	{
		if (player == null || !player.Exists || player.IsInVehicle)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null && characterData.DemorganTime <= 0 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.AntiAnimDown && !sessionData.DrugWithdrawalData.Active && sessionData.Following == null && sessionData.Follower == null && sessionData.CarryPlayer == null)
		{
			return !Manager.IsPlayerCaptured(player);
		}
		return false;
	}

	public static bool CanOffer(ExtPlayer leader, ExtPlayer follower)
	{
		if (leader != follower && CanWalk(leader) && CanWalk(follower) && !Pairs.ContainsKey(leader) && !Pairs.ContainsKey(follower) && leader.Dimension == follower.Dimension)
		{
			return leader.Position.DistanceTo(follower.Position) <= 3f;
		}
		return false;
	}

	public static void Start(ExtPlayer leader, ExtPlayer follower)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				Start(leader, follower);
			}, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\HoldingHands.cs", 67).GetAwaiter().GetResult();
			return;
		}
		if (!CanOffer(leader, follower))
		{
			Notify.Send(follower, NotifyType.Error, NotifyPosition.BottomCenter, "Сейчас нельзя пойти за руку. Подойдите друг к другу и завершите другие взаимодействия.", 4000);
			return;
		}
		AnimationsManager.StopAnimation(leader);
		AnimationsManager.StopAnimation(follower);
		SessionData sessionData = leader.GetSessionData();
		SessionData sessionData2 = follower.GetSessionData();
		if (sessionData == null || sessionData2 == null)
		{
			return;
		}
		Pair pair = new Pair
		{
			Leader = leader,
			Follower = follower,
			LeaderGeneration = sessionData.SessionGeneration,
			FollowerGeneration = sessionData2.SessionGeneration,
			Token = Interlocked.Increment(ref nextToken)
		};
		Pairs[leader] = pair;
		Pairs[follower] = pair;
		try
		{
			float z = leader.Rotation.Z;
			double num = (double)z * Math.PI / 180.0;
			Vector3 position = leader.Position;
			Vector3 position2 = new Vector3(position.X + (float)(Math.Cos(num) * 0.65 + Math.Sin(num) * 0.005), position.Y + (float)(Math.Sin(num) * 0.65 - Math.Cos(num) * 0.005), position.Z);
			TeleportDetectMonitor.ArmServerTeleport(leader);
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(follower, position2, leader.Dimension, instancedFullVoiceAndRadioReset: false);
			follower.Rotation = new Vector3(0f, 0f, z);
			string value = JsonConvert.SerializeObject(new
			{
				leader = leader.Value,
				follower = follower.Value,
				token = pair.Token
			});
			leader.SetSharedData("traceHoldingHands", value);
			follower.SetSharedData("traceHoldingHands", value);
		}
		catch (Exception arg)
		{
			Stop(leader);
			Log.Write($"Start: {arg}");
		}
	}

	public static void Stop(ExtPlayer participant)
	{
		if (participant == null)
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				Stop(participant);
			}, "Stop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\HoldingHands.cs", 113).GetAwaiter().GetResult();
		}
		else
		{
			if (!Pairs.TryRemove(participant, out Pair value))
			{
				return;
			}
			ExtPlayer[] array = new ExtPlayer[2] { value.Leader, value.Follower };
			foreach (ExtPlayer extPlayer in array)
			{
				if (Pairs.TryGetValue(extPlayer, out Pair value2) && value2 == value)
				{
					Pairs.TryRemove(extPlayer, out Pair _);
				}
				int generation = ((extPlayer == value.Leader) ? value.LeaderGeneration : value.FollowerGeneration);
				if (IsLive(extPlayer, generation))
				{
					extPlayer.SetSharedData("traceHoldingHands", "");
				}
			}
		}
	}
}
