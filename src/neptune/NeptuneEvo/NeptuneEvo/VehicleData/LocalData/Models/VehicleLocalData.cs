using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;

namespace NeptuneEvo.VehicleData.LocalData.Models;

public class VehicleLocalData
{
	public int Petrol { get; set; } = -1;

	public int Class { get; set; } = -1;

	public int MaxPetrol { get; set; }

	public ExtPlayer? Owner { get; set; }

	public int WorkDriver { get; set; } = -1;

	public bool CanMats { get; set; }

	public bool CanDrugs { get; set; }

	public bool CanMedKits { get; set; }

	public bool CutCargoLock { get; set; }

	public string By { get; set; } = "NONE";

	public VehicleAccess Access { get; set; } = VehicleAccess.None;

	public string NumberPlate { get; set; } = "null";

	public int Fraction { get; set; } = -1;

	public int MinRank { get; set; } = 100;

	public bool BagInUse { get; set; }

	public ExtPlayer? AttachToPlayer { get; set; }

	public int Number { get; set; } = -1;

	public ExtPlayer? LoaderMats { get; set; }

	public DeliveryData DeliveryData { get; set; } = new DeliveryData();

	public List<ExtPlayer> Occupants { get; set; } = new List<ExtPlayer>();

	public JobsId WorkId { get; set; }

	public bool SpecialTaxiVeh { get; set; }

	public DateTime VehHijackTime { get; set; } = DateTime.MinValue;

	public bool IsOwnerExit { get; set; }

	public DateTime RentCarDeleteTime { get; set; } = DateTime.Now;

	public int RentCarPrice { get; set; }

	public DateTime RentCarTime { get; set; } = DateTime.Now;

	public string? RentCarModel { get; set; }

	public int VehLoadedFuel { get; set; }

	public bool IsDeath { get; set; }

	public DateTime DeathTime { get; set; } = DateTime.Now;

	public bool IsFbAttach { get; set; }

	public DateTime ExitTime { get; set; } = DateTime.Now;

	public bool IsTicket { get; set; }

	public Vector3? ParkingSpawnPosition { get; set; }

	public uint Centimeters { get; set; }

	public int Mileage { get; set; }

	public int ResourceIron { get; set; }

	public int ResourceSand { get; set; }

	public int ResourceWood { get; set; }

	public int ResourceChips { get; set; }
}
