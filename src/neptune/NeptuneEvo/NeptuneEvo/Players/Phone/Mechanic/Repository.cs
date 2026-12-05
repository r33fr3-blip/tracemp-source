using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Mechanic;

public class Repository
{
	public static List<MechanicData> OrdersList = new List<MechanicData>();

	public static List<ExtPlayer> GetListMechanic()
	{
		List<ExtPlayer> list = new List<ExtPlayer>();
		foreach (ExtPlayer item in Main.CapturePeriodicCharacters().Players)
		{
			SessionData sessionData = item.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.WorkID == 8 && sessionData.WorkData.OnWork)
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	public static void OnOrder(ExtPlayer player)
	{
		if (player.GetSessionData() == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!FunctionsAccess.IsWorking("phonemechanic"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		if (OrdersList.Any((MechanicData ol) => ol.Player == player || ol.Driver == player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyCallMechanik), 3000);
			return;
		}
		int num = 0;
		foreach (ExtPlayer item in GetListMechanic())
		{
			if (item.IsCharacterData())
			{
				num++;
				ClientEvents.client_phone_mechjob_add(item, characterData.UUID, player.Name, player.Position.X, player.Position.Y, player.Position.Z);
			}
		}
		if (num > 0)
		{
			MechanicData mechanicData = new MechanicData();
			mechanicData.Player = player;
			mechanicData.PlayerUUID = characterData.UUID;
			mechanicData.Driver = null;
			mechanicData.DriverTimer = null;
			OrdersList.Add(mechanicData);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WaitMechanikCall, num), 3000);
			ClientEvents.client_phone_mech_successOrder(player);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 65);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMechanikNear), 3000);
		}
	}

	public static void OnCancel(ExtPlayer player, bool isDisconnect = false, bool isNotRemove = true)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		MechanicData mechanicData = OrdersList.FirstOrDefault((MechanicData ol) => ol.Player == player || ol.Driver == player);
		if (mechanicData == null)
		{
			if (!isDisconnect)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не вызывали автомеханика", 3000);
			}
			return;
		}
		ExtPlayer extPlayer = ((mechanicData.Player == player) ? mechanicData.Driver : mechanicData.Player);
		bool flag = mechanicData.Driver == player;
		if (mechanicData.DriverTimer != null)
		{
			Timers.Stop(mechanicData.DriverTimer);
		}
		if (!isNotRemove)
		{
			OrdersList.Remove(mechanicData);
		}
		if (flag)
		{
			if (isNotRemove)
			{
				mechanicData.Driver = null;
				mechanicData.DriverTimer = null;
				if (!isDisconnect)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TripCanceled), 3000);
				}
			}
			if (!isDisconnect)
			{
				ClientEvents.client_phone_mechjob_successCancel(player);
			}
		}
		else
		{
			if (isNotRemove)
			{
				OrdersList.Remove(mechanicData);
				foreach (ExtPlayer item in GetListMechanic())
				{
					if (item.IsCharacterData())
					{
						ClientEvents.client_phone_mechjob_dell(item, characterData.UUID);
					}
				}
				if (!isDisconnect)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelTripMech), 3000);
				}
			}
			if (!isDisconnect)
			{
				ClientEvents.client_phone_mech_successCancel(player);
			}
		}
		if (!(extPlayer != null))
		{
			return;
		}
		CharacterData characterData2 = extPlayer.GetCharacterData();
		if (characterData2 == null)
		{
			return;
		}
		if (flag)
		{
			if (isNotRemove)
			{
				foreach (ExtPlayer item2 in GetListMechanic())
				{
					if (item2.IsCharacterData())
					{
						ClientEvents.client_phone_mechjob_add(item2, characterData2.UUID, extPlayer.Name, extPlayer.Position.X, extPlayer.Position.Y, extPlayer.Position.Z);
					}
				}
				Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DriverCancelTrip), 3000);
				ClientEvents.client_phone_mech_successOrder(extPlayer);
			}
			else
			{
				ClientEvents.client_phone_mech_successCancel(extPlayer);
			}
		}
		else
		{
			if (isNotRemove)
			{
				Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PassengerCancel), 3000);
			}
			ClientEvents.client_phone_mechjob_successCancel(extPlayer);
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		OnCancel(player, isDisconnect: true);
	}
}
