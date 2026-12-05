using System;

namespace NeptuneEvo.VehicleData.Models;

public class VehicleData
{
	public int SqlId { get; set; }

	public string? Number { get; set; }

	public int OwnerUuid { get; set; }

	public string Holder
	{
		get
		{
			if (OwnerUuid <= 0 || !Main.PlayerNames.TryGetValue(OwnerUuid, out string value))
			{
				return string.Empty;
			}
			return value;
		}
	}

	public string? Model { get; set; }

	public int Health { get; set; }

	public int Fuel { get; set; }

	public VehicleCustomization? Components { get; set; }

	public string? ComponentsJson { get; set; }

	public string? Position { get; set; }

	public string? Rotation { get; set; }

	public int KeyNum { get; set; }

	public float Dirt { get; set; }

	public int Mileage { get; set; }

	public bool Impounded { get; set; }

	public int HomeId { get; set; }

	public int ResourceIron { get; set; }

	public int ResourceSand { get; set; }

	public int ResourceWood { get; set; }

	public int ResourceChips { get; set; }

	public DateTime HijackTime { get; set; } = DateTime.MinValue;
}
