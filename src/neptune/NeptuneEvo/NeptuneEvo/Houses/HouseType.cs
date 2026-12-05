using GTANetworkAPI;

namespace NeptuneEvo.Houses;

public class HouseType
{
	public string Name { get; }

	public Vector3 Position { get; }

	public string? IPL { get; set; }

	public Vector3 PetPosition { get; }

	public float PetRotation { get; }

	public Vector3? CraftPosition { get; set; }

	public Vector3? StoragePosition { get; set; }

	public HouseType(string name, Vector3 position, Vector3 petpos, float rotation, string ipl = "", Vector3? storage = null, Vector3? craft = null)
	{
		Name = name;
		Position = position;
		IPL = ipl;
		PetPosition = petpos;
		PetRotation = rotation;
		StoragePosition = storage;
		CraftPosition = craft;
	}
}
