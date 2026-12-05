using GTANetworkAPI;

namespace NeptuneEvo.Core.FakeCars;

public class FakeCarInfo
{
	public uint Model { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public float Rotation { get; set; }

	public int Color1 { get; set; }

	public int Color2 { get; set; }

	public string? PlateNumber { get; set; }

	public FakeCarInfo()
	{
	}

	public FakeCarInfo(uint model, Vector3 pos, float rot, int color1, int color2, string plate)
	{
		Model = model;
		Position = pos;
		Rotation = rot;
		Color1 = color1;
		Color2 = color2;
		PlateNumber = plate;
	}

	public FakeCarInfo(string model, Vector3 pos, float rot, int color1, int color2, string plate)
	{
		uint hashKey = NAPI.Util.GetHashKey(model);
		Model = hashKey;
		Position = pos;
		Rotation = rot;
		Color1 = color1;
		Color2 = color2;
		PlateNumber = plate;
	}
}
