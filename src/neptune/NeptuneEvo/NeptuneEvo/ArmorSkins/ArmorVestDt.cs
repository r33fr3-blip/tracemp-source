using System;

namespace NeptuneEvo.ArmorSkins;

public readonly struct ArmorVestDt(int drawable, int texture) : IEquatable<ArmorVestDt>
{
	public int Drawable { get; } = drawable;

	public int Texture { get; } = texture;

	public string Key => Drawable + ":" + Texture;

	public bool Equals(ArmorVestDt other)
	{
		if (Drawable == other.Drawable)
		{
			return Texture == other.Texture;
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is ArmorVestDt other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return (Drawable * 397) ^ Texture;
	}
}
