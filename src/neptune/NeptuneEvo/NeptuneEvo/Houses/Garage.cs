using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.VehicleData.Data;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

public class Garage
{
	[JsonIgnore]
	private ExtColShape? Shape;

	[JsonIgnore]
	private ExtColShape? IntShape;

	[JsonIgnore]
	private ExtMarker? IntMarker;

	[JsonIgnore]
	public ConcurrentDictionary<int, int> CarSlots = new ConcurrentDictionary<int, int>();

	[JsonIgnore]
	private bool Locked;

	[JsonIgnore]
	private bool _isSave;

	public int Id { get; }

	[JsonIgnore]
	public int BDType { get; set; }

	[JsonIgnore]
	public bool Upgraded { get; set; }

	public int Type { get; set; }

	public Vector3 Position { get; }

	public Vector3 Rotation { get; }

	[JsonIgnore]
	public int Dimension { get; set; }

	[JsonIgnore]
	public bool IsSave
	{
		get
		{
			return _isSave;
		}
		set
		{
			_isSave = value;
			if (value)
			{
				GarageManager.DirtyGarages[Id] = this;
			}
			else
			{
				GarageManager.DirtyGarages.TryRemove(Id, out Garage _);
			}
		}
	}

	public Garage(int id, int type, Vector3 position, Vector3 rotation)
	{
		Id = id;
		Type = type;
		Position = position;
		Rotation = rotation;
	}

	public bool InGarage(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (Type == -1)
		{
			if (player.Position.DistanceTo(Position) < 4f)
			{
				return true;
			}
		}
		else if (Type == 6)
		{
			if (player.Position.DistanceTo(Position) < 4f)
			{
				return true;
			}
		}
		else if (Id == characterData.InsideGarageID)
		{
			return true;
		}
		return false;
	}

	public void DelCarSlotMarker(int autoId)
	{
		int key = (from cs in CarSlots
			where cs.Value == autoId
			select cs.Key).FirstOrDefault();
		if (CarSlots.ContainsKey(key))
		{
			CarSlots.TryRemove(key, out var _);
			IsSave = true;
		}
	}

	public int UpdateCarSlot(int autoId)
	{
		try
		{
			bool flag = CarSlots.Values.Contains(autoId);
			int num = (from cs in CarSlots
				where cs.Value == autoId
				select cs.Key).FirstOrDefault();
			GarageType garageType = GarageManager.GarageTypes[Type];
			if (flag && num >= garageType.MaxCars)
			{
				return num;
			}
			if (num == -1 || !CarSlots.ContainsKey(num) || !flag)
			{
				num = -1;
				for (int num2 = 0; num2 < garageType.MaxCars; num2++)
				{
					if (!CarSlots.ContainsKey(num2))
					{
						num = num2;
						break;
					}
				}
				if (num == -1)
				{
					return -1;
				}
				CarSlots[num] = autoId;
				IsSave = true;
				return num;
			}
			return num;
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("UpdateCarSlot Exception: " + ex.ToString());
			return -1;
		}
	}

	public void DeleteCarToName(string name)
	{
		if (string.IsNullOrEmpty(name) || !Main.PlayerUUIDs.TryGetValue(name, out var value) || value <= 0)
		{
			return;
		}
		bool flag = false;
		foreach (KeyValuePair<int, int> item in CarSlots.ToList())
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(item.Value);
			if (vehicleToAutoId != null && vehicleToAutoId.OwnerUuid == value)
			{
				DestroyCar(vehicleToAutoId.Number);
				CarSlots.TryRemove(item.Key, out var _);
				flag = true;
			}
		}
		if (flag)
		{
			IsSave = true;
		}
	}

	public bool IsOverflowStored(int autoId)
	{
		if (Type != -1 && Type != 6 && GarageManager.GarageTypes.TryGetValue(Type, out GarageType layout))
		{
			return CarSlots.Any((KeyValuePair<int, int> slot) => slot.Value == autoId && slot.Key >= layout.MaxCars && slot.Key < ((Type == 8) ? 23 : ((Type == 9) ? 38 : layout.MaxCars)));
		}
		return false;
	}

	public bool IsGarageToNumber(int autoId)
	{
		if (!CarSlots.Values.Contains(autoId))
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(autoId);
		if (vehicleToAutoId == null)
		{
			return false;
		}
		ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, vehicleToAutoId.Number ?? string.Empty);
		if (vehicleToNumber == null)
		{
			if (string.IsNullOrEmpty(vehicleToAutoId.Position))
			{
				return IsOverflowStored(autoId);
			}
			return false;
		}
		VehicleLocalData vehicleLocalData = vehicleToNumber.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		return vehicleLocalData.Access == VehicleAccess.Garage;
	}

	public bool IsCarNumber(int autoId)
	{
		if (Type == -1 || Type == 6)
		{
			return true;
		}
		return CarSlots.Values.Contains(autoId);
	}

	public void Lock(bool toggled)
	{
		Locked = toggled;
	}

	public void DeleteCar(string number, bool resetPosition = true, bool isRevive = false)
	{
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (isRevive && vehicleToNumber != null)
			{
				DelCarSlotMarker(vehicleToNumber.SqlId);
			}
			ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (vehicleToNumber2 != null)
			{
				VehicleManager.WarpOccupantsOutAndDelete(vehicleToNumber2);
			}
			if (resetPosition && vehicleToNumber != null)
			{
				vehicleToNumber.Position = null;
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("DeleteCar Exception: " + ex.ToString());
		}
	}

	public void CreateShape()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				CreateShape();
			}, "CreateShape", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 280).GetAwaiter().GetResult();
			return;
		}
		try
		{
			if (!(Shape != null))
			{
				Shape = CustomColShape.CreateCylinderColShape(Position - new Vector3(0f, 0f, 1f), 2f, 4f, 0u, ColShapeEnums.EnterGarage, Id);
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("CreateShape Exception: " + ex.ToString());
		}
	}

	public void Create()
	{
		try
		{
			using ServerBD dataContext = ServerDb.OpenMain();
			dataContext.Insert(new Garages
			{
				Id = Id,
				Type = Type,
				Position = JsonConvert.SerializeObject(Position),
				Rotation = JsonConvert.SerializeObject(Rotation),
				Upgraded = -1,
				CarSlots = JsonConvert.SerializeObject(new ConcurrentDictionary<int, int>())
			});
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("Create Exception: " + ex.ToString());
		}
	}

	public async Task Save(ServerBD db)
	{
		try
		{
			IsSave = false;
			await db.Garages.Where((Garages g) => g.Id == Id).Set((Garages g) => g.Upgraded, Upgraded ? Type : (-1)).Set((Garages g) => g.Type, Upgraded ? Type : BDType)
				.Set((Garages g) => g.CarSlots, JsonConvert.SerializeObject(CarSlots))
				.UpdateAsync(SqlExecutionScope.CurrentToken);
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			IsSave = true;
			throw;
		}
		catch (Exception ex2)
		{
			GarageManager.Log.Write("Save Exception: " + ex2.ToString());
			IsSave = true;
		}
	}

	public void Delete()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Garages.Where((Garages g) => g.Id == Id).DeleteAsync();
			}
			catch (Exception ex)
			{
				GarageManager.Log.Write("Delete Exception: " + ex.ToString());
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Delete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 340) != TaskQueueAdmitResult.Accepted)
		{
			GarageManager.Log.Write("GarageManager SetDefaultTask admit rejected");
		}
	}

	public void Destroy(bool withShape = true)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				Destroy(withShape);
			}, "Destroy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 365).GetAwaiter().GetResult();
			return;
		}
		try
		{
			if (withShape)
			{
				CustomColShape.DeleteColShape(Shape);
				Shape = null;
			}
			CustomColShape.DeleteColShape(IntShape);
			IntShape = null;
			if (IntMarker != null && IntMarker.Exists)
			{
				IntMarker.Delete();
			}
			IntMarker = null;
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("Destroy Exception: " + ex.ToString());
		}
	}

	public void SpawnCar(string? number, bool check = false)
	{
		if (!Trigger.IsOnMainThread)
		{
			if (!string.IsNullOrEmpty(number))
			{
				VehicleManager.EnsureVehicleLoadedAsync(number).GetAwaiter().GetResult();
				VehicleManager.EnsureComponentsLoadedAsync(VehicleManager.GetVehicleToNumberCached(number)).GetAwaiter().GetResult();
				Trigger.RunOnMainThreadAsync(() =>
				{
					SpawnCar(number, check);
				}, "SpawnCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 399).GetAwaiter().GetResult();
			}
			return;
		}
		try
		{
			if (string.IsNullOrEmpty(number))
			{
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber == null || VehicleManager.IsPersonalVehicleDestroyed(vehicleToNumber) || AirAutoRoom.isAirCar(vehicleToNumber.Model ?? string.Empty) || Ticket.IsVehicleTickets(vehicleToNumber.SqlId))
			{
				return;
			}
			int num = UpdateCarSlot(vehicleToNumber.SqlId);
			if (num == -1)
			{
				return;
			}
			GarageType garageType = GarageManager.GarageTypes[Type];
			if (num >= 0 && num < garageType.MaxCars && num < garageType.VehiclesPositions.Count && num < garageType.VehiclesRotations.Count)
			{
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber.Model ?? string.Empty), garageType.VehiclesPositions[num], garageType.VehiclesRotations[num].Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, (uint)Dimension, vehicleToNumber.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Garage, -1, -1, JobsId.None, vehicleToNumber.Dirt);
				vehicleToNumber.Position = null;
				if (extVehicle != null)
				{
					VehicleManager.ApplyCustomization(extVehicle);
				}
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SpawnCar Exception: " + ex.ToString());
		}
	}

	public void SpawnCars(List<string> vehiclesNumber, House? house = null)
	{
		try
		{
			if (house != null)
			{
				bool flag = false;
				foreach (KeyValuePair<int, int> item in CarSlots.ToList())
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(item.Value);
					if (vehicleToAutoId == null || vehicleToAutoId.Number == null || !vehiclesNumber.Contains(vehicleToAutoId.Number) || vehicleToAutoId.HomeId != house.ID || (vehicleToAutoId.OwnerUuid != house.OwnerUuid && !house.Roommates.ContainsKey(vehicleToAutoId.OwnerUuid)))
					{
						if (vehicleToAutoId != null)
						{
							DestroyCar(vehicleToAutoId.Number);
						}
						CarSlots.TryRemove(item.Key, out var _);
						flag = true;
					}
				}
				if (flag)
				{
					IsSave = true;
				}
			}
			foreach (string item2 in vehiclesNumber)
			{
				SpawnCarToPos(item2, house);
				if (Type == -1 || Type == 6)
				{
					break;
				}
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SpawnCars Exception: " + ex.ToString());
		}
	}

	public void SpawnCarToPos(string vehicleNumber, House? house = null)
	{
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(vehicleNumber);
			if (vehicleToNumber != null && !VehicleManager.IsPersonalVehicleDestroyed(vehicleToNumber) && (house == null || vehicleToNumber.HomeId == house.ID) && !NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Personal, vehicleToNumber.Number ?? string.Empty) && (house == null || !house.Roommates.ContainsKey(vehicleToNumber.OwnerUuid) || CarSlots.Values.Contains(vehicleToNumber.SqlId)))
			{
				if (!string.IsNullOrEmpty(vehicleToNumber.Position))
				{
					Vector3 position = JsonConvert.DeserializeObject<Vector3>(vehicleToNumber.Position) ?? new Vector3();
					Vector3 rotation = JsonConvert.DeserializeObject<Vector3>(vehicleToNumber.Rotation ?? "{}") ?? new Vector3();
					SpawnCarAtPosition(vehicleToNumber.Number ?? string.Empty, position, rotation);
				}
				else if (Type != -1 && Type != 6)
				{
					SpawnCar(vehicleToNumber.Number);
				}
				else
				{
					GetVehicleFromGarage(vehicleToNumber.Number ?? string.Empty);
				}
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SpawnCarToPos Exception: " + ex.ToString());
		}
	}

	public void DestroyCars(List<string> vehiclesNumber)
	{
		foreach (string item in vehiclesNumber)
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item);
			if (vehicleToNumber != null)
			{
				DestroyCar(vehicleToNumber.Number);
			}
		}
	}

	public void DestroyCar(string? number)
	{
		if (!Trigger.IsOnMainThread)
		{
			if (!string.IsNullOrEmpty(number))
			{
				VehicleManager.EnsureVehicleLoadedAsync(number).GetAwaiter().GetResult();
				Trigger.RunOnMainThreadAsync(() =>
				{
					DestroyCar(number);
				}, "DestroyCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 538).GetAwaiter().GetResult();
			}
		}
		else
		{
			if (string.IsNullOrEmpty(number))
			{
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (!(vehicleToNumber == null))
			{
				VehicleLocalStateData vehicleLocalStateData = vehicleToNumber.GetVehicleLocalStateData();
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(number);
				if (vehicleToNumber2 != null && vehicleLocalStateData != null)
				{
					vehicleToNumber2.Dirt = vehicleLocalStateData.Dirt;
				}
				VehicleManager.WarpOccupantsOutAndDelete(vehicleToNumber);
			}
		}
	}

	public void SpawnCarAtPosition(string number, Vector3 position, Vector3 rotation)
	{
		if (!Trigger.IsOnMainThread)
		{
			if (!string.IsNullOrEmpty(number))
			{
				VehicleManager.EnsureVehicleLoadedAsync(number).GetAwaiter().GetResult();
				VehicleManager.EnsureComponentsLoadedAsync(VehicleManager.GetVehicleToNumberCached(number)).GetAwaiter().GetResult();
				Trigger.RunOnMainThreadAsync(() =>
				{
					SpawnCarAtPosition(number, position, rotation);
				}, "SpawnCarAtPosition", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 563).GetAwaiter().GetResult();
			}
			return;
		}
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber == null || VehicleManager.IsPersonalVehicleDestroyed(vehicleToNumber) || AirAutoRoom.isAirCar(vehicleToNumber.Model ?? string.Empty) || Ticket.IsVehicleTickets(vehicleToNumber.SqlId))
			{
				return;
			}
			if (Type != -1 && Type != 6 && (PersonalGarageLayouts.IsRetiredInteriorPosition(Type, position) || GarageManager.GarageTypes[Type].Position.DistanceTo(position) <= 50f || GarageManager.GarageTypes[Type].VehiclesPositions.Any((Vector3 slot) => slot.DistanceTo(position) < 12f)))
			{
				vehicleToNumber.Position = null;
				SpawnCar(number);
			}
			else if (UpdateCarSlot(vehicleToNumber.SqlId) != -1)
			{
				ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber.Model ?? string.Empty), position, rotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleToNumber.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleToNumber.Dirt);
				if (extVehicle != null)
				{
					VehicleManager.ApplyCustomization(extVehicle);
				}
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SpawnCarAtPosition Exception: " + ex.ToString());
		}
	}

	public void GetVehicleFromGarage(string number, ExtPlayer? sender = null)
	{
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber == null || VehicleManager.IsPersonalVehicleDestroyed(vehicleToNumber) || AirAutoRoom.isAirCar(vehicleToNumber.Model ?? string.Empty) || Ticket.IsVehicleTickets(vehicleToNumber.SqlId))
			{
				return;
			}
			if (Type != -1 && Type != 6)
			{
				UpdateCarSlot(vehicleToNumber.SqlId);
				ExtVehicle extVehicle = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
				if (extVehicle == null)
				{
					if (!CarSlots.Values.Contains(vehicleToNumber.SqlId) || !string.IsNullOrEmpty(vehicleToNumber.Position))
					{
						return;
					}
					extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber.Model ?? string.Empty), Position + new Vector3(0.0, 0.0, 0.3), Rotation.Z, 0, 0, number, byte.MaxValue, locked: true, engine: false, 0u, vehicleToNumber.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleToNumber.Dirt);
					if (extVehicle == null)
					{
						return;
					}
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					if (NAPI.Vehicle.GetVehicleDriver(extVehicle) != null || vehicleLocalData.Occupants.Count > 0)
					{
						return;
					}
					vehicleLocalData.Access = VehicleAccess.Personal;
					VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(extVehicle);
					extVehicle.Position = Position;
					extVehicle.Rotation = Rotation;
					extVehicle.Dimension = 0u;
					VehicleManager.ApplyCustomization(extVehicle);
					VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle);
				}
				if (sender != null)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(sender);
				}
			}
			else
			{
				ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(vehicleToNumber.Model ?? string.Empty), Position + new Vector3(0.0, 0.0, 0.3), Rotation.Z, 0, 0, number, byte.MaxValue, locked: false, engine: false, 0u, vehicleToNumber.Fuel, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.Personal, -1, -1, JobsId.None, vehicleToNumber.Dirt);
				if (extVehicle2 != null)
				{
					VehicleStreaming.SetLockStatus(extVehicle2, status: true);
					VehicleManager.ApplyCustomization(extVehicle2);
				}
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("GetVehicleFromGarage Exception: " + ex.ToString());
		}
	}

	public void SendVehicleIntoGarage(string number)
	{
		try
		{
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber == null || vehicleToNumber.Health == 0)
			{
				return;
			}
			vehicleToNumber.Position = null;
			ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (vehicleToNumber2 != null)
			{
				VehicleLocalData vehicleLocalData = vehicleToNumber2.GetVehicleLocalData();
				if (vehicleLocalData != null && (NAPI.Vehicle.GetVehicleDriver(vehicleToNumber2) != null || vehicleLocalData.Occupants.Count > 0))
				{
					return;
				}
				VehicleStreaming.DeleteVehicle(vehicleToNumber2);
			}
			if (Type != -1 && Type != 6)
			{
				SpawnCar(number);
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SendVehicleIntoGarage Exception: " + ex.ToString());
		}
	}

	public void SendPlayer(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				SendPlayer(player);
			}, "SendPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 705).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !Locked)
			{
				GarageType garageType = GarageManager.GarageTypes[Type];
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, garageType.EntryPosition, Convert.ToUInt32(Dimension), instancedFullVoiceAndRadioReset: false);
				ClientEvents.world_scene(player, garageType.Scene);
				player.Rotation = new Vector3(0f, 0f, garageType.EntryHeading);
				characterData.InsideGarageID = Id;
				characterData.InsideHouseID = -1;
				characterData.InsideOrganizationID = -1;
				player.ResetData("_garage.isHouse");
				CustomColShape.ClearPlayerInteractionState(player);
				CustomColShape.BindInteraction(player, ColShapeEnums.ExitGarage);
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SendPlayer Exception: " + ex.ToString());
		}
	}

	public void RemovePlayer(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				RemovePlayer(player);
			}, "RemovePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 736).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, Position, 0u, instancedFullVoiceAndRadioReset: false);
				characterData.InsideGarageID = -1;
				CustomColShape.ClearPlayerInteractionState(player);
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("RemovePlayer Exception: " + ex.ToString());
		}
	}

	public void SendVehiclesInsteadNearest(List<string> vehiclesNumber)
	{
		try
		{
			foreach (string item in vehiclesNumber)
			{
				ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, item);
				if (!(vehicleToNumber == null))
				{
					vehicleToNumber.SavePosition();
					VehicleStreaming.DeleteVehicle(vehicleToNumber);
				}
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					foreach (string item2 in vehiclesNumber)
					{
						await VehicleManager.SaveSql(db, item2);
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SendVehiclesInsteadNearest", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 766) != TaskQueueAdmitResult.Accepted)
			{
				GarageManager.Log.Write("GarageManager SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("SendVehiclesInsteadNearest Exception: " + ex.ToString());
		}
	}

	public void CreateInterior()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				CreateInterior();
			}, "CreateInterior", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\GarageManager.cs", 795).GetAwaiter().GetResult();
			return;
		}
		try
		{
			if (IntShape != null && IntShape.Exists)
			{
				CustomColShape.DeleteColShape(IntShape);
			}
			IntMarker = (ExtMarker)NAPI.Marker.CreateMarker(1, GarageManager.GarageTypes[Type].Position - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 2f, new Color(255, 255, 255, 220), bobUpAndDown: false, (uint)Dimension);
			IntShape = CustomColShape.CreateCylinderColShape(GarageManager.GarageTypes[Type].Position - new Vector3(0.0, 0.0, 1.12), 2f, 4f, (uint)Dimension, ColShapeEnums.ExitGarage);
		}
		catch (Exception ex)
		{
			GarageManager.Log.Write("CreateInterior Exception: " + ex.ToString());
		}
	}
}
