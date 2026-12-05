using System.Collections.Generic;
using Bootstrapper;
using RAGE;

namespace GTANetworkAPI;

public class Vehicle : Entity
{
	public Player Controller => Entities.Players.GetAt(Rage.GetVehicleController(Id));

	public int PrimaryColor
	{
		get
		{
			return NAPI.Vehicle.GetVehiclePrimaryColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehiclePrimaryColor(this, value);
		}
	}

	public int SecondaryColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleSecondaryColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleSecondaryColor(this, value);
		}
	}

	public Color CustomPrimaryColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleCustomPrimaryColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleCustomPrimaryColor(this, value.Red, value.Green, value.Blue);
		}
	}

	public Color CustomSecondaryColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleCustomSecondaryColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleCustomSecondaryColor(this, value.Red, value.Green, value.Blue);
		}
	}

	public float Health
	{
		get
		{
			return NAPI.Vehicle.GetVehicleHealth(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleHealth(this, value);
		}
	}

	public int Livery
	{
		get
		{
			return NAPI.Vehicle.GetVehicleLivery(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleLivery(this, value);
		}
	}

	public Vehicle Trailer => NAPI.Vehicle.GetVehicleTrailer(this);

	public Vehicle TraileredBy => NAPI.Vehicle.GetVehicleTraileredBy(this);

	public bool Siren => NAPI.Vehicle.GetVehicleSirenState(this);

	public string NumberPlate
	{
		get
		{
			return NAPI.Vehicle.GetVehicleNumberPlate(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleNumberPlate(this, value);
		}
	}

	public bool SpecialLight
	{
		get
		{
			return NAPI.Vehicle.GetVehicleSpecialLightStatus(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleSpecialLightStatus(this, value);
		}
	}

	public bool CustomTires
	{
		get
		{
			return NAPI.Vehicle.GetVehicleCustomTires(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleCustomTires(this, value);
		}
	}

	public bool BulletproofTyres
	{
		get
		{
			return NAPI.Vehicle.GetVehicleBulletproofTyres(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleBulletproofTyres(this, value);
		}
	}

	public int NumberPlateStyle
	{
		get
		{
			return NAPI.Vehicle.GetVehicleNumberPlateStyle(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleNumberPlateStyle(this, value);
		}
	}

	public int PearlescentColor
	{
		get
		{
			return NAPI.Vehicle.GetVehiclePearlescentColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehiclePearlescentColor(this, value);
		}
	}

	public int WheelColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleWheelColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleWheelColor(this, value);
		}
	}

	public int WheelType
	{
		get
		{
			return NAPI.Vehicle.GetVehicleWheelType(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleWheelType(this, value);
		}
	}

	public bool EngineStatus
	{
		get
		{
			return NAPI.Vehicle.GetVehicleEngineStatus(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleEngineStatus(this, value);
		}
	}

	public Color TyreSmokeColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleTyreSmokeColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleTyreSmokeColor(this, value);
		}
	}

	public VehiclePaint PrimaryPaint
	{
		get
		{
			return NAPI.Vehicle.GetVehiclePrimaryPaint(this);
		}
		set
		{
			NAPI.Vehicle.SetVehiclePrimaryPaint(this, value.Type, value.Color);
		}
	}

	public VehiclePaint SecondaryPaint
	{
		get
		{
			return NAPI.Vehicle.GetVehicleSecondaryPaint(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleSecondaryPaint(this, value.Type, value.Color);
		}
	}

	public int WindowTint
	{
		get
		{
			return NAPI.Vehicle.GetVehicleWindowTint(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleWindowTint(this, value);
		}
	}

	public float EnginePowerMultiplier
	{
		get
		{
			return NAPI.Vehicle.GetVehicleEnginePowerMultiplier(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleEnginePowerMultiplier(this, value);
		}
	}

	public float EngineTorqueMultiplier
	{
		get
		{
			return NAPI.Vehicle.GetVehicleEngineTorqueMultiplier(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleEngineTorqueMultiplier(this, value);
		}
	}

	public Color NeonColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleNeonColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleNeonColor(this, value.Red, value.Green, value.Blue);
		}
	}

	public int DashboardColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleDashboardColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleDashboardColor(this, value);
		}
	}

	public int TrimColor
	{
		get
		{
			return NAPI.Vehicle.GetVehicleTrimColor(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleTrimColor(this, value);
		}
	}

	public bool Neons
	{
		get
		{
			return NAPI.Vehicle.GetVehicleNeonState(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleNeonState(this, value);
		}
	}

	public string DisplayName => NAPI.Vehicle.GetVehicleDisplayName((VehicleHash)Model);

	public List<Entity> Occupants => NAPI.Vehicle.GetVehicleOccupants(this, 16);

	public int MaxOccupants => NAPI.Vehicle.GetVehicleMaxOccupants((VehicleHash)Model);

	public int MaxPassengers => NAPI.Vehicle.GetVehicleMaxPassengers((VehicleHash)Model);

	public float MaxSpeed => NAPI.Vehicle.GetVehicleMaxSpeed((VehicleHash)Model);

	public float MaxAcceleration => NAPI.Vehicle.GetVehicleMaxAcceleration((VehicleHash)Model);

	public float MaxTraction => NAPI.Vehicle.GetVehicleMaxTraction((VehicleHash)Model);

	public float MaxBraking => NAPI.Vehicle.GetVehicleMaxBraking((VehicleHash)Model);

	public bool Locked
	{
		get
		{
			return NAPI.Vehicle.GetVehicleLocked(this);
		}
		set
		{
			NAPI.Vehicle.SetVehicleLocked(this, value);
		}
	}

	public int Class => NAPI.Vehicle.GetVehicleClass((VehicleHash)Model);

	public int ClassName => NAPI.Vehicle.GetVehicleClass((VehicleHash)Model);

	public Vehicle(NetHandle handle)
		: base(handle)
	{
	}

	public void Repair()
	{
		NAPI.Vehicle.RepairVehicle(this);
	}

	public void Spawn(Vector3 position, float heading = 0f)
	{
		NAPI.Vehicle.SpawnVehicle(this, position, heading);
	}

	public void SetExtra(int extra, bool enabled)
	{
		NAPI.Vehicle.SetVehicleExtra(this, extra, enabled);
	}

	public bool GetExtra(int extra)
	{
		return NAPI.Vehicle.GetVehicleExtra(this, extra);
	}

	public void SetMod(int slot, int mod)
	{
		NAPI.Vehicle.SetVehicleMod(this, slot, mod);
	}

	public int GetMod(int slot)
	{
		return NAPI.Vehicle.GetVehicleMod(this, slot);
	}

	public void RemoveMod(int slot)
	{
		NAPI.Vehicle.RemoveVehicleMod(this, slot);
	}
}
