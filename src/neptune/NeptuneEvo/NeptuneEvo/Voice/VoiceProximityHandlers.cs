using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public class VoiceProximityHandlers : Script
{
	private static readonly nLog Log = new nLog("Voice.ProximityHandlers");

	private const float ValidationRange = 60f;

	private const float ValidationRangeSq = 3600f;

	private static int TryReadVoiceZone(ExtPlayer p)
	{
		return Main.GetSharedData(p, "VoiceZone", 0);
	}

	internal static ExtPlayer ListeningAnchor(ExtPlayer listener)
	{
		AdminData adminData = listener.GetSessionData()?.AdminData;
		CharacterData? characterData = listener.GetCharacterData();
		if (characterData != null && characterData.AdminLVL > 0 && adminData != null)
		{
			int num;
			if (adminData.SpMode)
			{
				num = adminData.SPPlayer;
			}
			else
			{
				num = ((adminData.VanishMode && !adminData.VanishFreeFly) ? adminData.VanishTarget : (-1));
			}
			ExtPlayer extPlayer = ((num >= 0) ? Main.GetPlayerByID(num) : null);
			if (extPlayer != null && extPlayer.Exists && extPlayer.IsCharacterData())
			{
				return extPlayer;
			}
		}
		return listener;
	}

	private static bool IsValidProximityPair(ExtPlayer a, ExtPlayer b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (!a.Exists || !b.Exists)
		{
			return false;
		}
		b = ListeningAnchor(b);
		if (a.Dimension != b.Dimension)
		{
			return false;
		}
		Vector3 position = a.Position;
		Vector3 position2 = b.Position;
		float num = position.X - position2.X;
		float num2 = position.Y - position2.Y;
		float num3 = position.Z - position2.Z;
		if (num * num + num2 * num2 + num3 * num3 > 3600f)
		{
			return false;
		}
		if (!VoiceSession.IsInVoiceTpGrace(a) && !VoiceSession.IsInVoiceTpGrace(b) && Main.GetSharedData(b, "ALVL", 0) <= 0)
		{
			int num4 = TryReadVoiceZone(a);
			int num5 = TryReadVoiceZone(b);
			if ((num4 != 0 || num5 != 0) && num4 != num5)
			{
				return false;
			}
		}
		return true;
	}

	private static void NotifyConnectRejected(ExtPlayer requester, ExtPlayer target)
	{
		try
		{
			if (!(requester == null) && requester.Exists && requester.IsCharacterData() && !(target == null))
			{
				ClientEvents.voice_peerInvalidated(requester, target.Value);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyConnectRejected Exception: {arg}");
		}
	}

	[CustomEvent("voice_diff")]
	public static void voice_diff(ExtPlayer player, string addsJson, string removesJson)
	{
		if (!InboundArgs.voice_diffArgs.TryParse(new object[2] { addsJson, removesJson }, out var dto, out var _))
		{
			return;
		}
		addsJson = dto.A0;
		removesJson = dto.A1;
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			HashSet<int> hashSet = ParseIds(addsJson);
			HashSet<int> hashSet2 = ParseIds(removesJson);
			if (hashSet.Count > 0 && hashSet2.Count > 0)
			{
				hashSet2.ExceptWith(hashSet);
			}
			foreach (int item in hashSet2)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(item);
				if (!(playerByID == null) && playerByID.Exists)
				{
					DisconnectProximity(player, playerByID);
				}
			}
			foreach (int item2 in hashSet)
			{
				ExtPlayer playerByID2 = Main.GetPlayerByID(item2);
				if (!(playerByID2 == null) && playerByID2.Exists)
				{
					ConnectProximity(player, playerByID2);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"voice_diff Exception: {arg}");
		}
	}

	[CustomEvent("add_voice_listener")]
	public static void add_voice_listener(ExtPlayer player, ExtPlayer target)
	{
		ConnectProximity(player, target);
	}

	[CustomEvent("remove_voice_listener")]
	public static void remove_voice_listener(ExtPlayer player, ExtPlayer target)
	{
		DisconnectProximity(player, target);
	}

	[CustomEvent("add_voice_listeners")]
	public static void add_voice_listeners(ExtPlayer player, string jsonIds)
	{
		if (InboundArgs.add_voice_listenersArgs.TryParse(new object[1] { jsonIds }, out var dto, out var _))
		{
			jsonIds = dto.A0;
			ApplyDiff(player, jsonIds, isAdd: true);
		}
	}

	[CustomEvent("remove_voice_listeners")]
	public static void remove_voice_listeners(ExtPlayer player, string jsonIds)
	{
		if (InboundArgs.remove_voice_listenersArgs.TryParse(new object[1] { jsonIds }, out var dto, out var _))
		{
			jsonIds = dto.A0;
			ApplyDiff(player, jsonIds, isAdd: false);
		}
	}

	[CustomEvent("set_polygon")]
	public static void set_polygon(ExtPlayer player, int idPolygon)
	{
		if (!InboundArgs.set_polygonArgs.TryParse(new object[1] { idPolygon }, out var dto, out var _))
		{
			return;
		}
		idPolygon = dto.A0;
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData() && (TryReadVoiceZone(player) < 10000 || idPolygon <= 0 || idPolygon >= 10000))
			{
				player.SetSharedData("VoiceZone", idPolygon);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"set_polygon Exception: {arg}");
		}
	}

	[CustomEvent("set_whisper")]
	public static void set_whisper(ExtPlayer player, bool toggled)
	{
		if (!InboundArgs.set_whisperArgs.TryParse(new object[1] { toggled }, out var dto, out var _))
		{
			return;
		}
		toggled = dto.A0;
		try
		{
			if (!(player == null) && player.Exists && player.IsCharacterData())
			{
				player.SetSharedData("isWhisper", toggled);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"set_whisper Exception: {arg}");
		}
	}

	private static HashSet<int> ParseIds(string jsonIds)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (string.IsNullOrEmpty(jsonIds))
		{
			return hashSet;
		}
		try
		{
			JArray jArray = JArray.Parse(jsonIds);
			for (int i = 0; i < jArray.Count; i++)
			{
				hashSet.Add(jArray[i].Value<int>());
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ParseIds Exception: {arg}");
		}
		return hashSet;
	}

	private static void ApplyDiff(ExtPlayer player, string jsonIds, bool isAdd)
	{
		if (player == null || !player.Exists || !player.IsCharacterData() || string.IsNullOrEmpty(jsonIds))
		{
			return;
		}
		try
		{
			JArray jArray = JArray.Parse(jsonIds);
			for (int i = 0; i < jArray.Count; i++)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(jArray[i].Value<int>());
				if (!(playerByID == null) && playerByID.Exists)
				{
					if (isAdd)
					{
						ConnectProximity(player, playerByID);
					}
					else
					{
						DisconnectProximity(player, playerByID);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyDiff Exception: {arg}");
		}
	}

	private static void RunConnectOnMain(Action action)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			action();
		}
		else
		{
			Trigger.SetMainTask(action, "RunConnectOnMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceProximityHandlers.cs", 246);
		}
	}

	private static void ConnectProximity(ExtPlayer player, ExtPlayer target)
	{
		if (player == null || target == null || !player.IsCharacterData() || !target.IsCharacterData())
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.LoggedIn)
		{
			return;
		}
		RunConnectOnMain(() =>
		{
			try
			{
				if (!IsValidProximityPair(target, player))
				{
					NotifyConnectRejected(player, target);
				}
				else
				{
					VoicePeerRegistry.Connect(target, player, VoiceEdgeKind.Proximity);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ConnectProximity validate Exception: {arg}");
			}
		});
	}

	private static void DisconnectProximity(ExtPlayer player, ExtPlayer target)
	{
		if (!(player == null) && !(target == null))
		{
			VoicePeerRegistry.Disconnect(target, player, VoiceEdgeKind.Proximity);
		}
	}
}
