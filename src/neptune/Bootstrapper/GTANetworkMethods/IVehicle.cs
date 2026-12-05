using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IVehicle
{
	GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	GTANetworkAPI.Vehicle CreateVehicle(int model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	GTANetworkAPI.Vehicle CreateVehicle(uint model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, Color color1, Color color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	GTANetworkAPI.Vehicle CreateVehicle(VehicleHash model, Vector3 pos, Vector3 rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = true, uint dimension = 0u);

	void ExplodeVehicle(GTANetworkAPI.Vehicle vehicle);

	float GetVehicleBodyHealth(NetHandle vehicle);

	bool GetVehicleBulletproofTyres(NetHandle vehicle);

	int GetVehicleClass(VehicleHash model);

	string GetVehicleClassName(int classId);

	Color GetVehicleCustomPrimaryColor(NetHandle vehicle);

	Color GetVehicleCustomSecondaryColor(NetHandle vehicle);

	int GetVehicleDashboardColor(NetHandle vehicle);

	string GetVehicleDisplayName(VehicleHash model);

	GTANetworkAPI.Entity GetVehicleDriver(NetHandle vehicle);

	float GetVehicleEngineHealth(NetHandle vehicle);

	float GetVehicleEnginePowerMultiplier(NetHandle vehicle);

	bool GetVehicleEngineStatus(NetHandle vehicle);

	float GetVehicleEngineTorqueMultiplier(NetHandle vehicle);

	bool GetVehicleExtra(NetHandle vehicle, int slot);

	float GetVehicleHealth(NetHandle vehicle);

	int GetVehicleLivery(NetHandle vehicle);

	bool GetVehicleLocked(NetHandle vehicle);

	float GetVehicleMaxAcceleration(VehicleHash model);

	float GetVehicleMaxBraking(VehicleHash model);

	int GetVehicleMaxPassengers(VehicleHash model);

	float GetVehicleMaxSpeed(VehicleHash model);

	float GetVehicleMaxTraction(VehicleHash model);

	int GetVehicleMod(NetHandle vehicle, int slot);

	Color GetVehicleNeonColor(NetHandle vehicle);

	bool GetVehicleNeonState(NetHandle vehicle);

	string GetVehicleNumberPlate(NetHandle vehicle);

	int GetVehicleNumberPlateStyle(NetHandle vehicle);

	List<GTANetworkAPI.Entity> GetVehicleOccupants(NetHandle vehicle);

	int GetVehiclePearlescentColor(NetHandle vehicle);

	int GetVehiclePrimaryColor(NetHandle vehicle);

	VehiclePaint GetVehiclePrimaryPaint(NetHandle vehicle);

	int GetVehicleSecondaryColor(NetHandle vehicle);

	VehiclePaint GetVehicleSecondaryPaint(NetHandle vehicle);

	bool GetVehicleSirenState(NetHandle vehicle);

	bool GetVehicleSpecialLightStatus(NetHandle vehicle);

	GTANetworkAPI.Vehicle GetVehicleTrailer(NetHandle vehicle);

	GTANetworkAPI.Vehicle GetVehicleTraileredBy(NetHandle vehicle);

	int GetVehicleTrimColor(NetHandle vehicle);

	Color GetVehicleTyreSmokeColor(NetHandle vehicle);

	int GetVehicleWheelColor(NetHandle vehicle);

	int GetVehicleWheelType(NetHandle vehicle);

	int GetVehicleWindowTint(NetHandle vehicle);

	void RemoveVehicleMod(NetHandle vehicle, int modType);

	void RepairVehicle(NetHandle vehicle);

	void SpawnVehicle(NetHandle vehicle, Vector3 position, float heading = 0f);

	void SetVehicleBodyHealth(NetHandle vehicle, float health);

	void SetVehicleBulletproofTyres(NetHandle vehicle, bool state);

	void SetVehicleCustomPrimaryColor(NetHandle vehicle, int red, int green, int blue);

	void SetVehicleCustomSecondaryColor(NetHandle vehicle, int red, int green, int blue);

	void SetVehicleDashboardColor(NetHandle vehicle, int type);

	void SetVehicleEngineHealth(NetHandle vehicle, float health);

	void SetVehicleEnginePowerMultiplier(NetHandle vehicle, float mult);

	void SetVehicleEngineStatus(NetHandle vehicle, bool turnedOn);

	void SetVehicleEngineTorqueMultiplier(NetHandle vehicle, float mult);

	void SetVehicleExtra(NetHandle vehicle, int slot, bool enabled);

	void SetVehicleHealth(NetHandle vehicle, float health);

	void SetVehicleLivery(NetHandle vehicle, int livery);

	void SetVehicleLocked(NetHandle vehicle, bool locked);

	void SetVehicleMod(NetHandle vehicle, int modType, int mod);

	void SetVehicleCustomTires(NetHandle vehicle, bool enable);

	bool GetVehicleCustomTires(NetHandle vehicle);

	void SetVehicleNeonColor(NetHandle vehicle, int r, int g, int b);

	void SetVehicleNeonState(NetHandle vehicle, bool turnedOn);

	void SetVehicleNumberPlate(NetHandle vehicle, string plate);

	void SetVehicleNumberPlateStyle(NetHandle vehicle, int style);

	void SetVehiclePearlescentColor(NetHandle vehicle, int color);

	void SetVehiclePrimaryColor(NetHandle vehicle, int color);

	void SetVehiclePrimaryPaint(NetHandle vehicle, int paintType, int color);

	void SetVehicleSecondaryColor(NetHandle vehicle, int color);

	void SetVehicleSecondaryPaint(NetHandle vehicle, int paintType, int color);

	void SetVehicleSirenState(NetHandle vehicle, bool state);

	void SetVehicleSpecialLightStatus(NetHandle vehicle, bool turnedOn);

	void SetVehicleTrimColor(NetHandle vehicle, int type);

	void SetVehicleTyreSmokeColor(NetHandle vehicle, Color color);

	void SetVehicleWheelColor(NetHandle vehicle, int color);

	void SetVehicleWheelType(NetHandle vehicle, int type);

	void SetVehicleWindowTint(NetHandle vehicle, int type);
}
