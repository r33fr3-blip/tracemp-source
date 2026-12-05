using GTANetworkAPI;

namespace NeptuneEvo.World.CreatorBlips.Classes;

public class CustomBlipSettings
{
	public uint Sprite { get; set; } = 1u;

	public Vector3 Position { get; set; } = new Vector3(0f, 0f, 0f);

	public float Scale { get; set; } = 1f;

	public byte Color { get; set; } = 1;

	public string Name { get; set; } = "Made with CreatorBlips";

	public byte Alpha { get; set; } = byte.MaxValue;

	public bool ShortRange { get; set; } = true;

	public short Rotation { get; set; }

	public uint Dimension { get; set; }

	public CustomBlipSettings()
	{
	}

	public CustomBlipSettings(uint sprite, Vector3 pos, float scale, byte color, string name, byte alpha, bool shortrange, short rotation, uint dim)
	{
		Sprite = sprite;
		Position = pos;
		Scale = scale;
		Color = color;
		Name = name;
		Alpha = alpha;
		ShortRange = shortrange;
		Rotation = rotation;
		Dimension = dim;
	}
}
