using System.Collections.Generic;
using System.Runtime.InteropServices;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;
using RAGE;

namespace GTANetworkMethods;

public class Vehicle : Clean, IVehicle
{
	public GTANetworkAPI.Vehicle CreateVehicle(uint model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		ushort id = Rage.CreateVehicle(model, pos.X, pos.Y, pos.Z, rot, numberPlate, alpha, 0, color1, color2, locked, engine, dimension);
		return Entities.Vehicles.GetAt(id);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, Color color1, Color color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return CreateVehicle((uint)model, pos, rot, color1.ToInt32(), color2.ToInt32(), numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return CreateVehicle((uint)model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return CreateVehicle((uint)model, pos, rot, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return CreateVehicle((uint)model, pos, rot.Z, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u)
	{
		return CreateVehicle((uint)model, pos, rot.Z, color1, color2, numberPlate, alpha, locked, engine, dimension);
	}

	public void RepairVehicle(NetHandle vehicle)
	{
		Rage.RepairVehicle(vehicle.Value);
	}

	public void SpawnVehicle(NetHandle vehicle, Vector3 position, float heading = 0f)
	{
		Rage.SpawnVehicle(vehicle.Value, position.X, position.Y, position.Z, heading);
	}

	public void SetVehicleHealth(NetHandle vehicle, float health)
	{
		SetVehicleBodyHealth(vehicle, health);
		SetVehicleEngineHealth(vehicle, health);
	}

	public float GetVehicleHealth(NetHandle vehicle)
	{
		return GetVehicleEngineHealth(vehicle);
	}

	public void SetVehicleBodyHealth(NetHandle vehicle, float health)
	{
		Rage.SetVehicleBodyHealth(vehicle.Value, health);
	}

	public float GetVehicleBodyHealth(NetHandle vehicle)
	{
		return Rage.GetVehicleBodyHealth(vehicle.Value);
	}

	public void SetVehicleEngineHealth(NetHandle vehicle, float health)
	{
		Rage.SetVehicleEngineHealth(vehicle.Value, health);
	}

	public float GetVehicleEngineHealth(NetHandle vehicle)
	{
		return Rage.GetVehicleEngineHealth(vehicle.Value);
	}

	public void SetVehiclePrimaryColor(NetHandle vehicle, int color)
	{
		Rage.SetVehicleColor(vehicle.Value, primary: true, color);
	}

	public void SetVehicleCustomPrimaryColor(NetHandle vehicle, int red, int green, int blue)
	{
		Rage.SetVehicleCustomColor(vehicle.Value, primary: true, new Color(red, green, blue).ToInt32());
	}

	public void SetVehicleSecondaryColor(NetHandle vehicle, int color)
	{
		Rage.SetVehicleColor(vehicle.Value, primary: false, color);
	}

	public void SetVehicleCustomSecondaryColor(NetHandle vehicle, int red, int green, int blue)
	{
		Rage.SetVehicleCustomColor(vehicle.Value, primary: false, new Color(red, green, blue).ToInt32());
	}

	public int GetVehiclePrimaryColor(NetHandle vehicle)
	{
		return Rage.GetVehicleColor(vehicle.Value, primary: true);
	}

	public Color GetVehicleCustomPrimaryColor(NetHandle vehicle)
	{
		Color result = new Color(Rage.GetVehicleCustomColor(vehicle.Value, primary: true));
		result.Alpha = 255;
		return result;
	}

	public int GetVehicleSecondaryColor(NetHandle vehicle)
	{
		return Rage.GetVehicleColor(vehicle.Value, primary: false);
	}

	public Color GetVehicleCustomSecondaryColor(NetHandle vehicle)
	{
		Color result = new Color(Rage.GetVehicleCustomColor(vehicle.Value, primary: false));
		result.Alpha = 255;
		return result;
	}

	public void ExplodeVehicle(GTANetworkAPI.Vehicle vehicle)
	{
		Rage.ExplodeVehicle(vehicle.Handle.Value);
	}

	public void SetVehicleLivery(NetHandle vehicle, int livery)
	{
		Rage.SetVehicleMod(vehicle.Value, 50, livery);
	}

	public List<GTANetworkAPI.Entity> GetVehicleOccupants(NetHandle vehicle)
	{
		int vehicleMaxPassengers = GetVehicleMaxPassengers((VehicleHash)NAPI.Entity.GetEntityModel(vehicle));
		return GetVehicleOccupants(vehicle, vehicleMaxPassengers);
	}

	public List<GTANetworkAPI.Entity> GetVehicleOccupants(NetHandle vehicle, int maxOccupants)
	{
		List<GTANetworkAPI.Entity> list = new List<GTANetworkAPI.Entity>();
		if (maxOccupants <= 0)
		{
			maxOccupants = 4;
		}
		for (int i = 0; i < maxOccupants; i++)
		{
			uint num = Rage.GetVehiclePassengerAtSeat(vehicle.Value, (byte)i);
			if (num != uint.MaxValue)
			{
				if (num < 100000)
				{
					list.Add(Entities.Players.GetAt((ushort)num));
				}
				else
				{
					list.Add(Entities.Peds.GetAt((ushort)(num - 100000)));
				}
			}
		}
		return list;
	}

	public GTANetworkAPI.Entity GetVehicleDriver(NetHandle vehicle)
	{
		uint num = Rage.GetVehiclePassengerAtSeat(vehicle.Value, 0);
		if (num == uint.MaxValue)
		{
			return null;
		}
		if (num < 100000)
		{
			return Entities.Players.GetAt((ushort)num);
		}
		return Entities.Peds.GetAt((ushort)(num - 100000));
	}

	public int GetVehicleLivery(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 50);
	}

	public void SetVehicleLocked(NetHandle vehicle, bool locked)
	{
		Rage.SetVehicleLocked(vehicle.Value, locked);
	}

	public bool GetVehicleLocked(NetHandle vehicle)
	{
		return Rage.GetVehicleLocked(vehicle.Value);
	}

	public GTANetworkAPI.Vehicle GetVehicleTrailer(NetHandle vehicle)
	{
		ushort num = Rage.GetVehicleTrailer(vehicle.Value);
		if (num == ushort.MaxValue)
		{
			return null;
		}
		NetHandle netHandle = new NetHandle(num, EntityType.Vehicle);
		return Entities.Vehicles.GetAt(netHandle.Value);
	}

	public GTANetworkAPI.Vehicle GetVehicleTraileredBy(NetHandle vehicle)
	{
		ushort num = Rage.GetVehicleTraileredBy(vehicle.Value);
		if (num == ushort.MaxValue)
		{
			return null;
		}
		NetHandle netHandle = new NetHandle(num, EntityType.Vehicle);
		return Entities.Vehicles.GetAt(netHandle.Value);
	}

	public void SetVehicleSirenState(NetHandle vehicle, bool state)
	{
		Rage.SetVehicleSirenState(vehicle.Value, state);
	}

	public bool GetVehicleSirenState(NetHandle vehicle)
	{
		return Rage.GetVehicleSirenState(vehicle.Value);
	}

	public void SetVehicleExtra(NetHandle vehicle, int slot, bool enabled)
	{
		Rage.SetVehicleExtra(vehicle.Value, slot, enabled);
	}

	public bool GetVehicleExtra(NetHandle vehicle, int slot)
	{
		return Rage.GetVehicleExtra(vehicle.Value, slot);
	}

	public void SetVehicleNumberPlate(NetHandle vehicle, string plate)
	{
		Rage.SetVehicleNumberPlate(vehicle.Value, plate);
	}

	public string GetVehicleNumberPlate(NetHandle vehicle)
	{
		return Marshal.PtrToStringUTF8(Rage.GetVehicleNumberPlate(vehicle.Value));
	}

	public void SetVehicleEngineStatus(NetHandle vehicle, bool state)
	{
		Rage.SetVehicleEngineStatus(vehicle.Value, state);
	}

	public bool GetVehicleEngineStatus(NetHandle vehicle)
	{
		return Rage.GetVehicleEngineStatus(vehicle.Value);
	}

	public void SetVehicleSpecialLightStatus(NetHandle vehicle, bool state)
	{
		Rage.SetVehicleSpecialLightStatus(vehicle.Value, state);
	}

	public bool GetVehicleSpecialLightStatus(NetHandle vehicle)
	{
		return Rage.GetVehicleSpecialLightStatus(vehicle.Value);
	}

	public void SetVehicleMod(NetHandle vehicle, int modType, int mod)
	{
		Rage.SetVehicleMod(vehicle.Value, modType, mod);
	}

	public int GetVehicleMod(NetHandle vehicle, int slot)
	{
		return Rage.GetVehicleMod(vehicle.Value, slot);
	}

	public void RemoveVehicleMod(NetHandle vehicle, int modType)
	{
		SetVehicleMod(vehicle, modType, 0);
	}

	public void SetVehicleBulletproofTyres(NetHandle vehicle, bool state)
	{
		API.NotImplementedFunc("SetVehicleBulletproofTyres");
	}

	public bool GetVehicleBulletproofTyres(NetHandle vehicle)
	{
		API.NotImplementedFunc("GetVehicleBulletproofTyres");
		return false;
	}

	public void SetVehicleNumberPlateStyle(NetHandle vehicle, int style)
	{
		Rage.SetVehicleMod(vehicle.Value, 53, style);
	}

	public int GetVehicleNumberPlateStyle(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 53);
	}

	public void SetVehiclePearlescentColor(NetHandle vehicle, int color)
	{
		Rage.SetVehicleMod(vehicle.Value, 54, color);
	}

	public int GetVehiclePearlescentColor(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 54);
	}

	public void SetVehicleWheelColor(NetHandle vehicle, int color)
	{
		Rage.SetVehicleMod(vehicle.Value, 51, color);
	}

	public int GetVehicleWheelColor(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 51);
	}

	public void SetVehicleWheelType(NetHandle vehicle, int type)
	{
		Rage.SetVehicleMod(vehicle.Value, 52, type);
	}

	public int GetVehicleWheelType(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 52);
	}

	public void SetVehiclePrimaryPaint(NetHandle vehicle, int paintType, int color)
	{
		Rage.SetVehiclePaint(vehicle.Value, primary: true, (color << 24) + (paintType << 16));
	}

	public VehiclePaint GetVehiclePrimaryPaint(NetHandle vehicle)
	{
		return new VehiclePaint(Rage.GetVehiclePaint(vehicle.Value, primary: true));
	}

	public void SetVehicleSecondaryPaint(NetHandle vehicle, int paintType, int color)
	{
		Rage.SetVehiclePaint(vehicle.Value, primary: false, (color << 24) + (paintType << 16));
	}

	public VehiclePaint GetVehicleSecondaryPaint(NetHandle vehicle)
	{
		return new VehiclePaint(Rage.GetVehiclePaint(vehicle.Value, primary: false));
	}

	public void SetVehicleTyreSmokeColor(NetHandle vehicle, Color color)
	{
		API.NotImplementedFunc("SetVehicleTyreSmokeColor");
	}

	public Color GetVehicleTyreSmokeColor(NetHandle vehicle)
	{
		API.NotImplementedFunc("GetVehicleTyreSmokeColor");
		return default;
	}

	public void SetVehicleWindowTint(NetHandle vehicle, int type)
	{
		Rage.SetVehicleMod(vehicle.Value, 55, type);
	}

	public void SetVehicleCustomTires(NetHandle vehicle, bool enable)
	{
		Rage.SetVehicleCustomTires(vehicle.Value, enable);
	}

	public bool GetVehicleCustomTires(NetHandle vehicle)
	{
		return Rage.GetVehicleCustomTires(vehicle.Value);
	}

	public int GetVehicleWindowTint(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 55);
	}

	public void SetVehicleEnginePowerMultiplier(NetHandle vehicle, float mult)
	{
		API.NotImplementedFunc("SetVehicleEnginePowerMultiplier");
	}

	public float GetVehicleEnginePowerMultiplier(NetHandle vehicle)
	{
		API.NotImplementedFunc("GetVehicleEnginePowerMultiplier");
		return 0f;
	}

	public void SetVehicleEngineTorqueMultiplier(NetHandle vehicle, float mult)
	{
		API.NotImplementedFunc("SetVehicleEngineTorqueMultiplier");
	}

	public float GetVehicleEngineTorqueMultiplier(NetHandle vehicle)
	{
		API.NotImplementedFunc("GetVehicleEngineTorqueMultiplier");
		return 0f;
	}

	public void SetVehicleNeonState(NetHandle vehicle, bool turnedOn)
	{
		Rage.SetVehicleNeonState(vehicle.Value, turnedOn);
	}

	public bool GetVehicleNeonState(NetHandle vehicle)
	{
		return Rage.GetVehicleNeonState(vehicle.Value);
	}

	public void SetVehicleNeonColor(NetHandle vehicle, int r, int g, int b)
	{
		Rage.SetVehicleNeonColor(vehicle.Value, (b << 16) + (g << 8) + r);
	}

	public Color GetVehicleNeonColor(NetHandle vehicle)
	{
		return new Color(Rage.GetVehicleNeonColor(vehicle.Value));
	}

	public void SetVehicleDashboardColor(NetHandle vehicle, int type)
	{
		Rage.SetVehicleMod(vehicle.Value, 56, type);
	}

	public int GetVehicleDashboardColor(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 56);
	}

	public void SetVehicleTrimColor(NetHandle vehicle, int type)
	{
		Rage.SetVehicleMod(vehicle.Value, 57, type);
	}

	public int GetVehicleTrimColor(NetHandle vehicle)
	{
		return Rage.GetVehicleMod(vehicle.Value, 57);
	}

	public string GetVehicleDisplayName(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).DisplayName;
	}

	public float GetVehicleMaxSpeed(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxSpeed;
	}

	public float GetVehicleMaxBraking(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxBraking;
	}

	public float GetVehicleMaxTraction(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxTraction;
	}

	public float GetVehicleMaxAcceleration(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxAcceleration;
	}

	public int GetVehicleMaxPassengers(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxNumberOfPassengers;
	}

	public int GetVehicleMaxOccupants(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).MaxOccupants;
	}

	public int GetVehicleClass(VehicleHash model)
	{
		return ConstantVehicleDataOrganizer.Get(model).VehicleClass;
	}

	public string GetVehicleClassName(int classId)
	{
		if (classId < 0 || classId >= ConstantVehicleDataOrganizer.VehicleClasses.Length)
		{
			return "";
		}
		return ConstantVehicleDataOrganizer.VehicleClasses[classId];
	}
}
