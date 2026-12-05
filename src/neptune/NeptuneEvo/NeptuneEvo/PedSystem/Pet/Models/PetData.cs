using System;
using GTANetworkAPI;

namespace NeptuneEvo.PedSystem.Pet.Models;

public class PetData
{
	public int AutoId { get; set; }

	public string? Name { get; set; }

	public int OwnerUUID { get; set; }

	public uint Model { get; set; }

	public int Health { get; set; } = 100;

	public DateTime Death { get; set; } = DateTime.MinValue;

	public bool InGame { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public Vector3 Rotation { get; set; } = new Vector3();

	public float Heading { get; set; }

	public uint Dimension { get; set; }
}
