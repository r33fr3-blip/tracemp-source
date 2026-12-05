using System;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Animations;
using NeptuneEvo.Players.Phone.Call.Models;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Recents;
using NeptuneEvo.Players.Phone.Settings;
using NeptuneEvo.Voice;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Call;

public class Repository
{
	public static void OnCall(ExtPlayer player, int number)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.Sim == -1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSimcard), 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData == null || phoneData.Call != null)
		{
			return;
		}
		DateTime now = DateTime.Now;
		if (characterData.Unmute > 0)
		{
			NeptuneEvo.Players.Phone.Recents.Repository.Add(player, number, isCall: true, now, 0);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			ClientEvents.client_phone_callError(player);
		}
		else if (Main.IHaveDemorgan(player, withsmg: true))
		{
			NeptuneEvo.Players.Phone.Recents.Repository.Add(player, number, isCall: true, now, 0);
			ClientEvents.client_phone_callError(player);
		}
		else
		{
			if (!Main.SimCards.ContainsKey(number))
			{
				return;
			}
			CallData callData = new CallData();
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(Main.SimCards[number]);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				CharacterData characterData2 = playerByUUID.GetCharacterData();
				if (characterData2 != null)
				{
					if (characterData.Sim == characterData2.Sim)
					{
						NeptuneEvo.Players.Phone.Recents.Repository.Add(player, number, isCall: true, now, 0);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя позвонить самому себе", 3000);
						ClientEvents.client_phone_callError(player);
						return;
					}
					PhoneData phoneData2 = playerByUUID.getPhoneData();
					if (phoneData2 != null && !phoneData2.BlackList.Contains(characterData.Sim) && !NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData2.Settings))
					{
						if (phoneData2.Call != null)
						{
							NeptuneEvo.Players.Phone.Recents.Repository.Add(player, number, isCall: true, now, 0);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Абонент занят", 3000);
							ClientEvents.client_phone_callError(player);
							return;
						}
						ClientEvents.client_phone_bell(playerByUUID, characterData.Sim);
						phoneData2.Call = new CallData
						{
							IsCall = false,
							Number = characterData.Sim,
							Type = CallType.Call,
							Target = player
						};
						callData.Target = playerByUUID;
						NeptuneEvo.Players.Phone.Settings.Repository.PlayCall(playerByUUID);
						NeptuneEvo.Players.Phone.Recents.Repository.Add(playerByUUID, characterData.Sim, isCall: false, now);
					}
				}
			}
			callData.IsCall = true;
			callData.Number = number;
			callData.Type = CallType.Calling;
			phoneData.Call = callData;
			WeaponRepository.RemoveHands(player);
			NeptuneEvo.Players.Animations.Repository.PlayScenario(player, "cphone_call");
			ClientEvents.client_phone_callStart(player);
			NeptuneEvo.Players.Phone.Recents.Repository.Add(player, number, isCall: true, now);
		}
	}

	public static void OnTake(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.Sim == -1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSimcard), 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData == null || phoneData.Call == null)
		{
			return;
		}
		CallData call = phoneData.Call;
		if (call.Type != CallType.Call || call.IsCall)
		{
			return;
		}
		ExtPlayer target = call.Target;
		if (target == null || !target.IsCharacterData())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Абонент недоступен", 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		if (target.GetCharacterData() == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Абонент недоступен", 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		PhoneData phoneData2 = target.getPhoneData();
		if (phoneData2 == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Абонент недоступен", 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		CallData call2 = phoneData2.Call;
		if (call2 == null || call2.Target != player)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Звонок уже завершён", 3000);
			ClientEvents.client_phone_callError(player);
			return;
		}
		NeptuneEvo.Players.Phone.Settings.Repository.StopCall(player);
		NeptuneEvo.Players.Phone.Settings.Repository.StopCall(target);
		call.Type = CallType.Talk;
		call2.Type = CallType.Talk;
		TalkPhone(player, target);
		TalkPhone(target, player);
		WeaponRepository.RemoveHands(player);
		NeptuneEvo.Players.Animations.Repository.PlayScenario(player, "cphone_call");
	}

	public static void TalkPhone(ExtPlayer player, ExtPlayer target)
	{
		NeptuneEvo.Voice.Voice.LinkCallVoice(player, target);
	}

	public static void OnPut(ExtPlayer player)
	{
		if (player.GetCharacterData() == null)
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData == null || phoneData.Call == null)
		{
			return;
		}
		CallData call = phoneData.Call;
		Clear(call.Target, isClear: true);
		Clear(player);
		bool flag = call.Type == CallType.Talk;
		DateTime now = DateTime.Now;
		if (flag)
		{
			if (call.Target != null)
			{
				NeptuneEvo.Players.Phone.Recents.Repository.UpdateConfirm(call.Target, now);
			}
			NeptuneEvo.Players.Phone.Recents.Repository.UpdateConfirm(player, now);
		}
		else
		{
			if (call.Target != null)
			{
				NeptuneEvo.Players.Phone.Recents.Repository.UpdateEnd(call.Target);
			}
			NeptuneEvo.Players.Phone.Recents.Repository.UpdateEnd(player);
		}
	}

	public static void Clear(ExtPlayer? player, bool isClear = false)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Call != null)
		{
			if (isClear)
			{
				ClientEvents.client_phone_callError(player);
			}
			CallData call = phoneData.Call;
			if (call.Type == CallType.Talk)
			{
				VoicePhoneService.HardDropFor(player);
			}
			if (call.Type == CallType.Talk || call.Type == CallType.Calling)
			{
				NeptuneEvo.Players.Animations.Repository.PlayScenario(player, "cphone_base");
			}
			NeptuneEvo.Players.Phone.Settings.Repository.StopCall(player);
			phoneData.Call = null;
		}
	}
}
