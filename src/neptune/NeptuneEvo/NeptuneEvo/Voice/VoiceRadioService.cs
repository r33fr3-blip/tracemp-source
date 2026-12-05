using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using Redage.SDK;

namespace NeptuneEvo.Voice;

public static class VoiceRadioService
{
	private static readonly nLog Log = new nLog("Voice.Radio");

	private const int NoFrequency = -99;

	private const int CivilianGovOnlyFrequency = -1;

	private static readonly ConcurrentDictionary<int, ConcurrentDictionary<int, byte>> _byFrequency = new ConcurrentDictionary<int, ConcurrentDictionary<int, byte>>();

	private static readonly ConcurrentDictionary<int, byte> _activeTalkers = new ConcurrentDictionary<int, byte>();

	public static int DangerButtonChecker { get; set; } = -1;

	public static bool IsGov(int fracId)
	{
		if (fracId != 6 && fracId != 7 && fracId != 8 && fracId != 9 && fracId != 14 && fracId != 17 && fracId != 18)
		{
			return fracId == 15;
		}
		return true;
	}

	private static bool IsPanicButtonFraction(int fracId)
	{
		if (fracId != 7 && fracId != 9)
		{
			return fracId == 18;
		}
		return true;
	}

	public static void OnFrequencyChanged(ExtPlayer player, int oldFreq, int newFreq)
	{
		if (player == null || oldFreq == newFreq)
		{
			return;
		}
		int value = player.Value;
		if (oldFreq != -99 && oldFreq != -1 && _byFrequency.TryGetValue(oldFreq, out ConcurrentDictionary<int, byte> value2))
		{
			value2.TryRemove(value, out var _);
			if (value2.IsEmpty)
			{
				_byFrequency.TryRemove(oldFreq, out ConcurrentDictionary<int, byte> _);
			}
		}
		if (newFreq != -99 && newFreq != -1)
		{
			_byFrequency.GetOrAdd(newFreq, (int _) => new ConcurrentDictionary<int, byte>())[value] = 1;
		}
	}

	private static void RemoveFromIndex(int playerId, int freq)
	{
		if (freq != -99 && freq != -1 && _byFrequency.TryGetValue(freq, out ConcurrentDictionary<int, byte> value))
		{
			value.TryRemove(playerId, out var _);
			if (value.IsEmpty)
			{
				_byFrequency.TryRemove(freq, out ConcurrentDictionary<int, byte> _);
			}
		}
	}

	private static IEnumerable<ExtPlayer> EnumerateRadioListeners(ExtPlayer talker, int talkerFreq, int talkerFracId, bool isGovFrac)
	{
		if (talkerFreq != -99 && talkerFreq != -1 && _byFrequency.TryGetValue(talkerFreq, out ConcurrentDictionary<int, byte> value))
		{
			foreach (KeyValuePair<int, byte> item in value)
			{
				if (item.Key != talker.Value)
				{
					ExtPlayer playerByID = Main.GetPlayerByID(item.Key);
					if (!(playerByID == null) && playerByID.GetSessionData() != null)
					{
						yield return playerByID;
					}
				}
			}
		}
		if (!isGovFrac || talkerFracId <= 0)
		{
			yield break;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player.Value == talker.Value)
			{
				continue;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && fractionMemberData.Id == talkerFracId)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.WalkieTalkieFrequency == talkerFreq && (talkerFreq == -99 || talkerFreq == -1 || !_byFrequency.TryGetValue(talkerFreq, out ConcurrentDictionary<int, byte> value2) || !value2.ContainsKey(player.Value)))
				{
					yield return player;
				}
			}
		}
	}

	public static void PressedDangerButton(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null || !IsPanicButtonFraction(fractionMemberData.Id))
			{
				return;
			}
			if (DangerButtonChecker != -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Panic15sec), 3000);
				return;
			}
			DangerButtonChecker = player.Value;
			sessionData.IsPressedDangerButton = true;
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
				if (fractionMemberData2 != null)
				{
					if (IsPanicButtonFraction(fractionMemberData2.Id))
					{
						ClientEvents.createWaypoint(player2, player.Position.X, player.Position.Y);
						ClientEvents.StartDangerButtonSound_client(player2, "https://cdn.trace-rp.com/sounds/panic.ogg");
						Trigger.SendChatMessage(player2, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.PanicActivator, player.Name, player.Value));
					}
					else if (player2.Position.DistanceTo(player.Position) < 3f)
					{
						Sounds.Play2d(player2, "https://cdn.trace-rp.com/sounds/panic.ogg", 0.4f);
					}
				}
			}
			Timers.StartOnce(15000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						DangerButtonChecker = -1;
					}
					catch (Exception arg2)
					{
						Log.Write($"PressedDangerButton Task Exception: {arg2}");
					}
				}, "PressedDangerButton", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceRadioService.cs", 156);
			}, isnapitask: true, "PressedDangerButton", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Voice\\VoiceRadioService.cs", 156);
		}
		catch (Exception arg)
		{
			Log.Write($"PressedDangerButton Exception: {arg}");
		}
	}

	public static void TakeWalkieTalkieServer(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.CuffedData != null && sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			int num = 0;
			if (fractionMemberData != null && IsGov(fractionMemberData.Id))
			{
				num = 1;
			}
			else if (sessionData.WalkieTalkieFrequency != -99)
			{
				num = 2;
			}
			if (num > 0)
			{
				ClientEvents.openWalkieTalkieMenu(player, num == 1, sessionData.WalkieTalkieFrequency);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoWalkieTalkie), 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TakeWalkieTalkieServer Exception: {arg}");
		}
	}

	public static void UpdateWalkieTalkieFrequency(ExtPlayer player, int value)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.CuffedData != null && sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
					return;
				}
				int walkieTalkieFrequency = sessionData.WalkieTalkieFrequency;
				DisableRadio(player);
				ClientEvents.LeaveRadio(player);
				LeaveAsListener(player);
				sessionData.WalkieTalkieFrequency = value;
				OnFrequencyChanged(player, walkieTalkieFrequency, value);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WalkieWave, value), 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"UpdateWalkieTalkieFrequency Exception: {arg}");
		}
	}

	public static void AddRadio(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("radio"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.CuffedData != null && sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				return;
			}
			int num = player.GetFractionMemberData()?.Id ?? 0;
			int walkieTalkieFrequency = sessionData.WalkieTalkieFrequency;
			bool flag = IsGov(num);
			if ((!flag && walkieTalkieFrequency == -1) || walkieTalkieFrequency == -99)
			{
				return;
			}
			ClientEvents.PlayAnimToKeyInRange(player.Position, 80f, player, true, "radio");
			Main.OnAntiAnim(player);
			_activeTalkers[player.Value] = 1;
			List<int> list = new List<int>();
			foreach (ExtPlayer item in EnumerateRadioListeners(player, walkieTalkieFrequency, num, flag))
			{
				ClientEvents.AddRadio(item, player.Value);
				VoicePeerRegistry.Connect(player, item, VoiceEdgeKind.Radio);
				list.Add(item.Value);
			}
			ClientEvents.StartRadio(player, EventJson.Of(list));
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 74);
		}
		catch (Exception arg)
		{
			Log.Write($"AddRadio Exception: {arg}");
		}
	}

	public static void DisableRadio(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("radio"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			int num = player.GetFractionMemberData()?.Id ?? 0;
			int walkieTalkieFrequency = sessionData.WalkieTalkieFrequency;
			bool flag = IsGov(num);
			if ((!flag && walkieTalkieFrequency == -1) || walkieTalkieFrequency == -99)
			{
				return;
			}
			ClientEvents.PlayAnimToKeyInRange(player.Position, 250f, player, false, "radio");
			Main.OffAntiAnim(player);
			_activeTalkers.TryRemove(player.Value, out var _);
			LeaveAsTalker(player);
			foreach (ExtPlayer item in EnumerateRadioListeners(player, walkieTalkieFrequency, num, flag))
			{
				ClientEvents.RemoveRadio(item, player.Value);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DisableRadio Exception: {arg}");
		}
	}

	public static void LeaveAsTalker(ExtPlayer talker)
	{
		if (talker == null)
		{
			return;
		}
		int value = talker.Value;
		_activeTalkers.TryRemove(value, out var _);
		List<int> listenersFor = VoicePeerRegistry.GetListenersFor(value, VoiceEdgeKind.Radio);
		for (int i = 0; i < listenersFor.Count; i++)
		{
			ExtPlayer playerByIDv = Main.GetPlayerByIDv2(listenersFor[i]);
			if (playerByIDv != null && playerByIDv.Exists)
			{
				ClientEvents.RemoveRadio(playerByIDv, value);
			}
		}
		VoicePeerRegistry.DropOutgoingByKind(value, VoiceEdgeKind.Radio);
	}

	public static void LeaveAsListener(ExtPlayer listener)
	{
		if (listener == null)
		{
			return;
		}
		int value = listener.Value;
		List<int> speakersFor = VoicePeerRegistry.GetSpeakersFor(value, VoiceEdgeKind.Radio);
		for (int i = 0; i < speakersFor.Count; i++)
		{
			int num = speakersFor[i];
			VoicePeerRegistry.Disconnect(num, value, VoiceEdgeKind.Radio);
			ExtPlayer playerByIDv = Main.GetPlayerByIDv2(num);
			if (playerByIDv != null && playerByIDv.Exists)
			{
				ClientEvents.RemoveRadio(playerByIDv, value);
			}
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		if (!(player == null))
		{
			int value = player.Value;
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				RemoveFromIndex(value, sessionData.WalkieTalkieFrequency);
			}
			_activeTalkers.TryRemove(value, out var _);
			LeaveAsTalker(player);
			LeaveAsListener(player);
		}
	}

	public static void HardDropAfterItemRemoved(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int walkieTalkieFrequency = sessionData.WalkieTalkieFrequency;
			if (walkieTalkieFrequency == -99)
			{
				return;
			}
			int num = (player.IsCharacterData() ? player.GetFractionMemberData() : null)?.Id ?? 0;
			bool isGovFrac = IsGov(num);
			if (walkieTalkieFrequency != -1 && player.Exists)
			{
				foreach (ExtPlayer item in EnumerateRadioListeners(player, walkieTalkieFrequency, num, isGovFrac))
				{
					if (item != null && item.Exists)
					{
						ClientEvents.RemoveRadio(item, player.Value);
					}
				}
			}
			_activeTalkers.TryRemove(player.Value, out var _);
			LeaveAsTalker(player);
			LeaveAsListener(player);
			if (player.Exists)
			{
				ClientEvents.LeaveRadio(player);
			}
			sessionData.WalkieTalkieFrequency = -99;
			OnFrequencyChanged(player, walkieTalkieFrequency, -99);
		}
		catch (Exception arg)
		{
			Log.Write($"HardDropAfterItemRemoved Exception: {arg}");
		}
	}

	public static void CmdTo(ExtPlayer player, int sender_id)
	{
		try
		{
			if (player == null || !player.Exists || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null || !IsPanicButtonFraction(fractionMemberData.Id))
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(sender_id);
			if (playerByID == null)
			{
				return;
			}
			SessionData sessionData2 = playerByID.GetSessionData();
			if (sessionData2 == null || !sessionData2.IsPressedDangerButton)
			{
				return;
			}
			ClientEvents.createWaypoint(player, playerByID.Position.X, playerByID.Position.Y);
			if (sessionData.AcceptedDangerCall == sender_id)
			{
				return;
			}
			sessionData.AcceptedDangerCall = sender_id;
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
				if (fractionMemberData2 != null && IsPanicButtonFraction(fractionMemberData2.Id))
				{
					Trigger.SendChatMessage(player2, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.Code0accept, player.Name, player.Value, sender_id));
				}
			}
			player.AddTableScore(TableTaskId.Item5);
			player.AddTableScore(TableTaskId.Item6);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_to Exception: {arg}");
		}
	}
}
