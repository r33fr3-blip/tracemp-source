using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Configs;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Testdrive : Script
{
	[CustomEvent("server.marketPlace.actions.testdrive")]
	public static void On(ExtPlayer player, int id)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_actions_testdriveArgs.TryParse(new object[1] { id }, out var dto, out var _))
			{
				return;
			}
			id = dto.A0;
			if (player == null || !Main.SafeEntityExists(player))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null)
			{
				return;
			}
			if (id <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный ID лота", 3000);
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(id);
			if (marketItem == null || marketItem.Type != LotType.Vehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот не найден или не является транспортным средством", 3000);
				return;
			}
			if (!int.TryParse(marketItem.Data, out var result) || result <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные транспортного средства", 3000);
				return;
			}
			if (Trigger.IsOnMainThread)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = (VehicleManager.NeedsVehicleLoadBySqlId(result) ? null : VehicleManager.GetVehicleToAutoId(result));
				bool flag = vehicleData != null && vehicleData.Components == null && string.IsNullOrEmpty(vehicleData.ComponentsJson) && vehicleData.SqlId > 0;
				if (VehicleManager.NeedsVehicleLoadBySqlId(result) | flag)
				{
					int hopId = id;
					int hopAutoId = result;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(hopAutoId).ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId2 = VehicleManager.GetVehicleToAutoId(hopAutoId);
						if (vehicleToAutoId2 != null)
						{
							await VehicleManager.EnsureComponentsLoadedAsync(vehicleToAutoId2).ConfigureAwait(continueOnCapturedContext: false);
						}
						Trigger.SetMainTask(() =>
						{
							On(live, hopId);
						}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Testdrive.cs", 82);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Testdrive.cs", 76) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return;
				}
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(result);
			if (vehicleToAutoId == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Не удалось получить данные о транспорте {marketItem.Id} (#{marketItem.Data})", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(vehicleToAutoId.Model) || !IsValidVehicleModel(vehicleToAutoId.Model))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная модель транспортного средства", 3000);
				return;
			}
			if (Manager.Config.NeedNearestAutoshopForTestdrive && !IsAllowedToStartTestdrive(player))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы должны быть у маркетплейса или в его интерьере, чтобы начать тест-драйв", 3000);
				return;
			}
			TestdrivePosition nearestTestdrivePosition = GetNearestTestdrivePosition(player.Position);
			if (nearestTestdrivePosition == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка получения данных о позициях тест-драйва", 3000);
				return;
			}
			Vector3 exteriorPos = player.Position;
			if (player.HasData(InteriorPositionConfig.Shared.IN_INTERIOR))
			{
				InteriorPositionConfig data = player.GetData<InteriorPositionConfig>(InteriorPositionConfig.Shared.IN_INTERIOR);
				if (data != null)
				{
					exteriorPos = data.ExteriorPosition;
				}
			}
			characterData.ExteriorPos = exteriorPos;
			uint num = Dimensions.RequestPrivateDimension(player.Value);
			if (num == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка создания приватного измерения", 3000);
				return;
			}
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, nearestTestdrivePosition.Position, num, instancedFullVoiceAndRadioReset: false);
			uint hashKey = NAPI.Util.GetHashKey(vehicleToAutoId.Model);
			if (hashKey == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная модель транспортного средства", 3000);
				return;
			}
			Vector3 position = nearestTestdrivePosition.Position;
			float heading = nearestTestdrivePosition.Heading;
			int uUID = player.GetUUID();
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(hashKey, position, heading, 0, 0, "TESTDRIVE", byte.MaxValue, locked: false, engine: true, num, 9999, uUID, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.AutoRoom);
			if (extVehicle == null || !Main.SafeEntityExists(extVehicle))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка создания транспортного средства", 3000);
				return;
			}
			VehicleManager.EnsureComponentsLoaded(vehicleToAutoId);
			if (vehicleToAutoId.Components == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка данных тюнинга", 3000);
				return;
			}
			VehicleManager.SetCustomization(extVehicle, vehicleToAutoId.Components);
			if (sessionData.TestDriveVehicle != null && Main.SafeEntityExists(sessionData.TestDriveVehicle))
			{
				sessionData.TestDriveVehicle.Delete();
			}
			sessionData.TestDriveVehicle = extVehicle;
			if (sessionData.TimersData == null)
			{
				return;
			}
			if (sessionData.TimersData.TestDriveTimer != null)
			{
				Timers.Stop(sessionData.TimersData.TestDriveTimer);
			}
			ClientEvents.startTestDrive(player, extVehicle);
			TeleportDetectMonitor.ResetAfterServerTeleport(player);
			TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			sessionData.TimersData.TestDriveTimer = Timers.StartOnce(Manager.Config.TestdriveTime * 1000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
				{
					CarRoom.timer_exitVehicle(player2);
				}
			}, isnapitask: true, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Testdrive.cs", 190);
			Manager.UnSubscribe(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"У вас есть {Math.Truncate((decimal)Manager.Config.TestdriveTime / 60m)} минут", 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			if (player != null && Main.SafeEntityExists(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка при запуске тест-драйва", 3000);
			}
		}
	}

	private static bool IsValidVehicleModel(string model)
	{
		if (string.IsNullOrWhiteSpace(model))
		{
			return false;
		}
		return model.All((char c) => char.IsLetterOrDigit(c) || c == '_');
	}

	public static TestdrivePosition? GetNearestTestdrivePosition(Vector3 position)
	{
		if (Manager.Config?.TestdrivePositions == null || !Manager.Config.TestdrivePositions.Any())
		{
			return null;
		}
		return Manager.Config.TestdrivePositions.OrderBy((TestdrivePosition data) => position.DistanceTo(data.Position)).FirstOrDefault();
	}

	public static bool IsAllowedToStartTestdrive(ExtPlayer player)
	{
		if (player == null || !Main.SafeEntityExists(player))
		{
			return false;
		}
		if (player.HasData(InteriorPositionConfig.Shared.IN_INTERIOR))
		{
			return true;
		}
		Vector3 position = player.Position;
		if (position == null)
		{
			return false;
		}
		if (player.Dimension != 0)
		{
			return false;
		}
		foreach (Vector3 item in Manager.Config?.InteriorPositions?.Select((InteriorPositionConfig x) => x.ExteriorPosition) ?? Enumerable.Empty<Vector3>())
		{
			if (item != null && item.DistanceTo(position) <= 15f)
			{
				return true;
			}
		}
		foreach (Vector3 item2 in Manager.Config?.TestdrivePositions?.Select((TestdrivePosition x) => x.Position) ?? Enumerable.Empty<Vector3>())
		{
			if (item2 != null && item2.DistanceTo(position) <= 15f)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsNearAutoshop(Vector3 position, float range)
	{
		if (position == null || range <= 0f)
		{
			return false;
		}
		List<Vector3> list = new List<Vector3>();
		list.AddRange(Manager.Config?.AuctionPositions?.Select((AuctionPositionConfig x) => x.Position) ?? Enumerable.Empty<Vector3>());
		if (!list.Any())
		{
			return false;
		}
		Vector3 vector = list.OrderBy((Vector3 pos) => position.DistanceTo(pos)).FirstOrDefault();
		if (vector != null)
		{
			return vector.DistanceTo(position) <= range;
		}
		return false;
	}
}
