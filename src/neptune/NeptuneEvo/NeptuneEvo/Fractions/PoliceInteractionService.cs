using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class PoliceInteractionService
{
	public static bool CanInteract(ExtPlayer player)
	{
		if (player.Exists)
		{
			CharacterData? characterData = player.GetCharacterData();
			if (characterData != null && characterData.IsAlive && NeptuneEvo.Fractions.Progress.Repository.Branch(player.GetFractionId()) == "police")
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.WorkData.OnDuty && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)
				{
					return !sessionData.CuffedData.Cuffed;
				}
			}
		}
		return false;
	}

	public static void CheckIdentikit(ExtPlayer player, ExtPlayer target)
	{
		if (!CanInteract(player) || target == player || !target.Exists || target.Dimension != player.Dimension || player.Position.DistanceTo(target.Position) > 3f)
		{
			return;
		}
		CharacterData characterData = target.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		SessionData sessionData = target.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		WantedLevel wantedLVL = characterData.WantedLVL;
		if (wantedLVL != null && wantedLVL.Level > 0)
		{
			if (Main.GetSharedData(target, "IS_MASK", defaultValue: false) || sessionData.IdentityCreamUntil > ServerTime.NowMsk)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно сверить фоторобот: лицо скрыто", 3000);
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Фоторобот совпадает: {target.GetName().Replace('_', ' ')}. Розыск: {wantedLVL.Level}. Причина: {wantedLVL.Reason}", 7000);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_identikit", 1, $"identikit:{characterData.UUID}");
		}
	}

	public static void CheckVin(ExtPlayer player, ExtVehicle vehicle)
	{
		VehicleLocalData vehicleLocalData = default;
		int num;
		if (CanInteract(player) && vehicle.Exists && vehicle.Dimension == player.Dimension && !(player.Position.DistanceTo(vehicle.Position) > 5f))
		{
			vehicleLocalData = vehicle.GetVehicleLocalData();
			num = ((vehicleLocalData == null) ? 1 : 0);
		}
		else
		{
			num = 1;
		}
		bool flag = (byte)num != 0;
		if (!flag)
		{
			VehicleAccess access = vehicleLocalData.Access;
			bool flag2 = (uint)access <= 1u;
			flag = !flag2;
		}
		if (flag)
		{
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData data = VehicleManager.GetVehicleToNumberCached(vehicleLocalData.NumberPlate);
		if (data != null && data.SqlId > 0 && data.OwnerUuid > 0)
		{
			string text = $"NEPT{data.SqlId:D13}";
			int num2 = Enumerable.Count(Ticket.VehicleTickets, (VehicleTicket ticket) => ticket.VehAutoId == data.SqlId && ticket.Type == VehicleTicketType.Player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"VIN: {text}. Владелец: {data.Holder.Replace('_', ' ')} #{data.OwnerUuid}. Неоплаченных штрафов: {num2}", 7000);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_vin", 1, $"vin:{data.SqlId}");
		}
	}
}
