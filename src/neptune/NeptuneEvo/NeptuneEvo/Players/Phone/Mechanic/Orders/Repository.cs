using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Mechanic.Orders;

public class Repository
{
	public static void StartWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null || WorkManager.BlockCivilianWorkIfOnDuty(player))
		{
			return;
		}
		List<JobOrderRow> list = new List<JobOrderRow>();
		foreach (MechanicData orders in NeptuneEvo.Players.Phone.Mechanic.Repository.OrdersList)
		{
			if (orders.Driver != null)
			{
				continue;
			}
			ExtPlayer player2 = orders.Player;
			if (player2 == null || !player2.IsCharacterData())
			{
				continue;
			}
			SessionData sessionData2 = player2.GetSessionData();
			if (sessionData2 != null)
			{
				CharacterData characterData = player2.GetCharacterData();
				if (characterData != null)
				{
					list.Add(new JobOrderRow
					{
						uuid = characterData.UUID,
						name = sessionData2.Name,
						posX = player2.Position.X,
						posY = player2.Position.Y,
						posZ = player2.Position.Z
					});
				}
			}
		}
		sessionData.WorkData.OnWork = true;
		ClientEvents.client_phone_mechjob_init(player, EventJson.Of(list));
	}

	public static void EndWork(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || player.GetCharacterData() == null || !sessionData.WorkData.OnWork)
		{
			return;
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
		sessionData.WorkData.OnWork = false;
		ClientEvents.client_phone_mechjob_jobEnd(player);
		if (sessionData.WorkData.Player != null)
		{
			ExtPlayer player2 = sessionData.WorkData.Player;
			if (player2.GetSessionData() != null)
			{
				Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutomechLeave), 3000);
			}
		}
	}

	public static void GetSelect(ExtPlayer player, bool isTake = false)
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
		ClientphoneMechjobInitSelectA0Payload value = null;
		if (characterData.WorkID == 8 && (sessionData.RentData != null || sessionData.WorkData.OnWork))
		{
			MechanicData mechanicData = NeptuneEvo.Players.Phone.Mechanic.Repository.OrdersList.FirstOrDefault((MechanicData ol) => ol.Driver == player);
			if (mechanicData != null && mechanicData.Player != null)
			{
				value = new ClientphoneMechjobInitSelectA0Payload
				{
					name = mechanicData.Player.Name,
					x = mechanicData.Player.Position.X,
					y = mechanicData.Player.Position.Y,
					z = mechanicData.Player.Position.Z
				};
			}
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NotWorkTaxi), 3000);
		}
		ClientEvents.client_phone_mechjob_initSelect(player, EventJson.Of(value), isTake);
	}

	public static void OnTake(ExtPlayer player, int id)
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
		ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
		if (!(extVehicle != null) || !extVehicle.Exists || characterData.WorkID != 8 || (sessionData.RentData == null && !sessionData.WorkData.OnWork))
		{
			return;
		}
		MechanicData mechanicData = NeptuneEvo.Players.Phone.Mechanic.Repository.OrdersList.FirstOrDefault((MechanicData ol) => ol.PlayerUUID == id);
		if (mechanicData == null || !mechanicData.Player.IsCharacterData())
		{
			return;
		}
		mechanicData.Driver = player;
		GetSelect(player, isTake: true);
		ClientEvents.client_phone_mech_updateOrder(mechanicData.Player, sessionData.Name, extVehicle.NumberPlate, player.Position.X, player.Position.Y, player.Position.Z);
		mechanicData.DriverTimer = Timers.Start(2500, () =>
		{
			OnUpdatePos(player, mechanicData.Player);
		}, isnapitask: true, "OnTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Mechanic\\Orders\\Repository.cs", 148);
		foreach (ExtPlayer item in NeptuneEvo.Players.Phone.Mechanic.Repository.GetListMechanic())
		{
			if (item.IsCharacterData())
			{
				ClientEvents.client_phone_mechjob_dell(item, mechanicData.PlayerUUID);
			}
		}
	}

	public static void OnUpdatePos(ExtPlayer player, ExtPlayer target)
	{
		if (!target.IsCharacterData())
		{
			return;
		}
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
		if (player.Position.DistanceTo2D(target.Position) < 10f)
		{
			ClientEvents.phone_notify(target, 333, "Механик подъехал!", 8);
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 24);
			NeptuneEvo.Players.Phone.Mechanic.Repository.OnCancel(target, isDisconnect: false, isNotRemove: false);
			return;
		}
		ExtVehicle extVehicle = ((player.Vehicle != null) ? ExtVehicle.FromVehicle(player.Vehicle) : null);
		if (extVehicle != null && extVehicle.Exists && characterData.WorkID == 8 && (sessionData.RentData != null || sessionData.WorkData.OnWork))
		{
			ClientEvents.client_phone_mech_updatePosOrder(target, player.Position.X, player.Position.Y, player.Position.Z);
		}
	}
}
