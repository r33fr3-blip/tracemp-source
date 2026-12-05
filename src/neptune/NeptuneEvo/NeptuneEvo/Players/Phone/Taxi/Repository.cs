using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Taxi.Models;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Taxi;

public class Repository
{
	public static List<NeptuneEvo.Players.Phone.Taxi.Models.TaxiData> OrdersList = new List<NeptuneEvo.Players.Phone.Taxi.Models.TaxiData>();

	public static List<ExtPlayer> GetListTaxi()
	{
		List<ExtPlayer> list = new List<ExtPlayer>();
		List<ExtVehicle> item = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles;
		for (int i = 0; i < item.Count; i++)
		{
			VehicleLocalData vehicleLocalData = item[i]?.VehicleLocalData;
			if (vehicleLocalData != null && vehicleLocalData.WorkDriver != -1 && vehicleLocalData.WorkId == JobsId.Taxi)
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleLocalData.WorkDriver);
				if (playerByUUID.IsCharacterData())
				{
					list.Add(playerByUUID);
				}
			}
		}
		return list;
	}

	public static void OnOrder(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (!FunctionsAccess.IsWorking("phonetaxi"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
		}
		else
		{
			if (sessionData.TaxiData.Driver != null || sessionData.TaxiData.Passager != null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (OrdersList.Any((NeptuneEvo.Players.Phone.Taxi.Models.TaxiData ol) => ol.Player == player || ol.Driver == player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTaxiOrdered), 3000);
				return;
			}
			int num = 0;
			foreach (ExtPlayer item in GetListTaxi())
			{
				if (item.IsCharacterData())
				{
					num++;
					ClientEvents.client_phone_taxijob_add(item, characterData.UUID, player.Name, player.Position.X, player.Position.Y, player.Position.Z);
				}
			}
			if (num > 0)
			{
				NeptuneEvo.Players.Phone.Taxi.Models.TaxiData taxiData = new NeptuneEvo.Players.Phone.Taxi.Models.TaxiData();
				taxiData.Player = player;
				taxiData.PlayerUUID = characterData.UUID;
				taxiData.Driver = null;
				taxiData.DriverTimer = null;
				OrdersList.Add(taxiData);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WaitForTaxi, num), 3000);
				ClientEvents.client_phone_taxi_successOrder(player);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 62);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoTaxiHere), 3000);
			}
		}
	}

	public static void OnCancel(ExtPlayer player, bool isDisconnect = false, bool isNotRemove = true)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		NeptuneEvo.Players.Phone.Taxi.Models.TaxiData taxiData = OrdersList.FirstOrDefault((NeptuneEvo.Players.Phone.Taxi.Models.TaxiData ol) => ol.Player == player || ol.Driver == player);
		if (taxiData == null)
		{
			if (!isDisconnect)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouDoesntCallTaxi), 3000);
			}
			return;
		}
		ExtPlayer extPlayer = ((taxiData.Player == player) ? taxiData.Driver : taxiData.Player);
		bool flag = taxiData.Driver == player;
		if (taxiData.DriverTimer != null)
		{
			Timers.Stop(taxiData.DriverTimer);
		}
		if (!isNotRemove)
		{
			OrdersList.Remove(taxiData);
		}
		if (flag)
		{
			if (isNotRemove)
			{
				taxiData.Driver = null;
				taxiData.DriverTimer = null;
				if (!isDisconnect)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TripCanceled), 3000);
				}
			}
			if (!isDisconnect)
			{
				ClientEvents.client_phone_taxijob_successCancel(player);
			}
		}
		else
		{
			if (isNotRemove)
			{
				OrdersList.Remove(taxiData);
				foreach (ExtPlayer item in GetListTaxi())
				{
					if (item.IsCharacterData())
					{
						ClientEvents.client_phone_taxijob_dell(item, characterData.UUID);
					}
				}
				if (!isDisconnect)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCancelTrip), 3000);
				}
			}
			if (!isDisconnect)
			{
				ClientEvents.client_phone_taxi_successCancel(player);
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
				foreach (ExtPlayer item2 in GetListTaxi())
				{
					if (item2.IsCharacterData())
					{
						ClientEvents.client_phone_taxijob_add(item2, characterData2.UUID, extPlayer.Name, extPlayer.Position.X, extPlayer.Position.Y, extPlayer.Position.Z);
					}
				}
				Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DriverCancelTrip), 3000);
				ClientEvents.client_phone_taxi_successOrder(extPlayer);
			}
			else
			{
				ClientEvents.client_phone_taxi_successCancel(extPlayer);
			}
		}
		else
		{
			if (isNotRemove)
			{
				Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PassengerCancel), 3000);
			}
			ClientEvents.client_phone_taxijob_successCancel(extPlayer);
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		OnCancel(player, isDisconnect: true);
	}
}
