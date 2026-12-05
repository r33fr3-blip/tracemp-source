using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Voice;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars.Animations;

public sealed class Carrying : Script
{
	private sealed class Pair
	{
		public ExtPlayer Carrier;

		public ExtPlayer Target;

		public int CarrierGeneration;

		public int TargetGeneration;
	}

	public const string SharedKey = "traceCarry";

	private static readonly Dictionary<ExtPlayer, Pair> Pairs = new Dictionary<ExtPlayer, Pair>();

	private static bool Live(ExtPlayer player, int generation)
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

	public static void Start(ExtPlayer carrier, ExtPlayer target, int type)
	{
		SessionData sessionData = carrier.GetSessionData();
		SessionData sessionData2 = target.GetSessionData();
		if (sessionData == null || sessionData2 == null)
		{
			throw new InvalidOperationException("Carry session expired");
		}
		Pair value = new Pair
		{
			Carrier = carrier,
			Target = target,
			CarrierGeneration = sessionData.SessionGeneration,
			TargetGeneration = sessionData2.SessionGeneration
		};
		Pairs[carrier] = value;
		Pairs[target] = value;
		try
		{
			string value2 = JsonConvert.SerializeObject(new
			{
				id = target.Value,
				type = type
			});
			carrier.SetSharedData("traceCarry", value2);
		}
		catch
		{
			Stop(carrier);
			throw;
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
			}, "Stop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\Carrying.cs", 59).GetAwaiter().GetResult();
		}
		else
		{
			if (!Pairs.TryGetValue(participant, out Pair value))
			{
				return;
			}
			Pairs.Remove(value.Carrier);
			Pairs.Remove(value.Target);
			ExtPlayer[] array = new ExtPlayer[2] { value.Carrier, value.Target };
			foreach (ExtPlayer extPlayer in array)
			{
				int generation = ((extPlayer == value.Carrier) ? value.CarrierGeneration : value.TargetGeneration);
				if (Live(extPlayer, generation))
				{
					extPlayer.GetSessionData().CarryPlayer = null;
					extPlayer.SetSharedData("traceCarry", "");
					if (extPlayer.IsCharacterData())
					{
						VoiceSession.ResetFullGameplayContext(extPlayer);
					}
				}
			}
			if (Live(value.Carrier, value.CarrierGeneration))
			{
				ClientEvents.syncCarryngInRange(value.Carrier.Position, 120f, value.Carrier);
			}
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		Timers.Start("carrySessionGuard", 1000, () =>
		{
			Pair[] array = Pairs.Values.Distinct().ToArray();
			foreach (Pair pair in array)
			{
				if (!Live(pair.Carrier, pair.CarrierGeneration) || !Live(pair.Target, pair.TargetGeneration) || pair.Carrier.GetSessionData().CarryPlayer != pair.Target || pair.Target.GetSessionData().CarryPlayer != pair.Carrier || pair.Carrier.IsInVehicle || pair.Target.IsInVehicle || pair.Carrier.GetSessionData().Following != null || pair.Carrier.GetSessionData().Follower != null || pair.Target.GetSessionData().Following != null || pair.Target.GetSessionData().Follower != null || pair.Carrier.Dimension != pair.Target.Dimension || pair.Carrier.GetSessionData().DeathData.InDeath || pair.Carrier.Position.DistanceTo(pair.Target.Position) > 10f)
				{
					Stop(pair.Carrier);
				}
			}
		}, isnapitask: true);
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnQuit(ExtPlayer player, DisconnectionType type, string reason)
	{
		Stop(player);
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnDeath(ExtPlayer player, ExtPlayer killer, uint weapon)
	{
		Stop(player);
	}
}
