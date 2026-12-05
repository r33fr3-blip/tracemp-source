using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel.ChipTuning.Configs;
using NeptuneEvo.VehicleModel.ChipTuning.Methods;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning.Classes;

public class ChipPlace
{
	public int Id { get; set; }

	public ExtPosition Position { get; set; }

	public ChipPlace(int id, ExtPosition position)
	{
		Id = id;
		Position = position;
	}

	public void GTAElements()
	{
		Vector3 vector = Position.GetVector3();
		NAPI.Blip.CreateBlip(Controller.Config.BlipSprite, vector, 1f, Controller.Config.BlipColor, "Чип-тюнинг", byte.MaxValue, 0f, shortRange: true, 0, 0u);
		CustomColShape.CreateCylinderColShape(vector, 4f, 4f, 0u, ColShapeEnums.ChipTuning, Id);
		NAPI.Marker.CreateMarker(MarkerType.VerticalCylinder, vector, new Vector3(), new Vector3(), 3f, new Color(77, 255, 212), bobUpAndDown: false, 0u);
	}

	public void Interaction(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if ((object)extVehicle == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находится в авто!", 3000);
			return;
		}
		string numberPlate = extVehicle.NumberPlate;
		if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
		{
			string hopPlate = numberPlate;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(hopPlate);
				if (vehicleToNumber2 != null && Controller.NeedsChipLoad(vehicleToNumber2.SqlId))
				{
					Controller.GetChipVehicleData(vehicleToNumber2.SqlId);
				}
				Trigger.SetMainTask(() =>
				{
					Interaction(live);
				}, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Classes\\ChipPlace.cs", 125);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Classes\\ChipPlace.cs", 113) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
		if (ChipTuningAccess.DenyAndNotify(player, vehicleToNumber) || vehicleToNumber == null)
		{
			return;
		}
		if (Controller.NeedsChipLoad(vehicleToNumber.SqlId) && Trigger.IsOnMainThread)
		{
			int hopSqlId = vehicleToNumber.SqlId;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
			{
				Controller.GetChipVehicleData(hopSqlId);
				Trigger.SetMainTask(() =>
				{
					Interaction(live);
				}, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Classes\\ChipPlace.cs", 163);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Interaction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleModel\\ChipTuning\\Classes\\ChipPlace.cs", 157) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		ChipVehicleData chipVehicleData = Controller.GetChipVehicleData(vehicleToNumber.SqlId);
		if (chipVehicleData == null)
		{
			chipVehicleData = new ChipVehicleData();
		}
		uint num = Dimensions.RequestPrivateDimension(player.Value);
		TeleportDetectMonitor.ChangeDimensionArmed(player, num);
		VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, extVehicle.Position, extVehicle.Rotation, num);
		VehicleManager.SafeSetIntoVehicle(player, extVehicle);
		player.SetData("chipTuning", this);
		characterData.ExteriorPos = Position.GetVector3() + new Vector3(0.0, 0.0, 1.12);
		TeleportDetectMonitor.ResetAfterServerTeleport(player);
		TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
		int value = VehiclePrice.Get(vehicleToNumber.Model);
		int salon = VehiclePrice.GetSalon(vehicleToNumber.Model);
		ClientEvents.e_dev_chipTuning_open(player, EventJson.Of(Controller.Config.HandlingSettings.Select((HandlingSettingsData x) => x.HandlingParam)), EventJson.Of(chipVehicleData.Handlings), EventJson.Of(chipVehicleData.Controllers), value, salon);
	}
}
