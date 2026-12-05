using System;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;

namespace NeptuneEvo.Fractions.Cctv;

public static class VehicleFineResolver
{
	public static CctvFineTarget Resolve(ExtVehicle vehicle, string? plateHint)
	{
		CctvFineTarget cctvFineTarget = new CctvFineTarget
		{
			Success = false
		};
		if (vehicle == null || !vehicle.Exists)
		{
			cctvFineTarget.Error = "ТС не найдено";
			return cctvFineTarget;
		}
		VehicleLocalData vehicleLocalData = vehicle.VehicleLocalData;
		if (vehicleLocalData == null)
		{
			cctvFineTarget.Error = "Нет данных ТС";
			return cctvFineTarget;
		}
		if (vehicleLocalData.Access != VehicleAccess.Garage && vehicleLocalData.Access != VehicleAccess.Personal)
		{
			cctvFineTarget.Error = "Штраф только на личные ТС";
			return cctvFineTarget;
		}
		string text = ((!string.IsNullOrWhiteSpace(vehicleLocalData.NumberPlate) && !vehicleLocalData.NumberPlate.Equals("null", StringComparison.OrdinalIgnoreCase)) ? vehicleLocalData.NumberPlate : plateHint);
		if (!FineService.IsValidPlate(text))
		{
			cctvFineTarget.Error = "Машина без номеров — штраф выписать нельзя";
			return cctvFineTarget;
		}
		cctvFineTarget.Plate = (text ?? "").Trim().ToUpperInvariant();
		return ResolvePersonal(cctvFineTarget, vehicleLocalData, cctvFineTarget.Plate);
	}

	private static CctvFineTarget ResolvePersonal(CctvFineTarget result, VehicleLocalData local, string plate)
	{
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(plate);
		int ownerUuid;
		string playerName;
		if (vehicleToNumberCached != null)
		{
			ownerUuid = vehicleToNumberCached.OwnerUuid;
			playerName = vehicleToNumberCached.Holder ?? "";
		}
		else
		{
			if (!VehicleManager.TryGetVehicleMeta(plate, out VehicleMeta meta) || meta == null)
			{
				result.Error = "ТС не найдено в базе";
				return result;
			}
			ownerUuid = meta.OwnerUuid;
			playerName = (Main.PlayerNames.TryGetValue(ownerUuid, out string value) ? value : "");
		}
		if (ownerUuid <= 0)
		{
			result.Error = "Владелец ТС не найден";
			return result;
		}
		if (!IsOwnerInVehicle(local, ownerUuid))
		{
			result.Error = "Владелец должен быть в ТС";
			return result;
		}
		result.Success = true;
		result.Type = CctvChargeTargetType.Player;
		result.PlayerUuid = ownerUuid;
		result.PlayerName = playerName;
		return result;
	}

	private static bool IsOwnerInVehicle(VehicleLocalData local, int ownerUuid)
	{
		if (local?.Occupants == null || ownerUuid <= 0)
		{
			return false;
		}
		foreach (ExtPlayer occupant in local.Occupants)
		{
			if (!(occupant == null) && occupant.Exists)
			{
				CharacterData characterData = occupant.GetCharacterData();
				if (characterData != null && characterData.UUID == ownerUuid)
				{
					return true;
				}
			}
		}
		return false;
	}
}
