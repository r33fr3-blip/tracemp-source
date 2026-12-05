using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning.Methods;

public static class ChipTuningAccess
{
	public static bool DenyAndNotify(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData? vehicleData)
	{
		if (vehicleData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот номер не числится как личное ТС. Чип-тюнинг доступен только для своего авто из реестра.", 7000);
			return true;
		}
		if (!VehicleManager.CanAccessVehicleByKeysOrOwner(player, vehicleData))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа: вы не владелец этой машины и нет ключа в инвентаре или на ключнице (нужен ключ с этим номером).", 7000);
			return true;
		}
		return false;
	}
}
