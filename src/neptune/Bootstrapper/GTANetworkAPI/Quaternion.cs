using System;
using Newtonsoft.Json;

namespace GTANetworkAPI;

public struct Quaternion
{
	[JsonProperty("x")]
	public float X { get; set; }

	[JsonProperty("y")]
	public float Y { get; set; }

	[JsonProperty("z")]
	public float Z { get; set; }

	[JsonProperty("w")]
	public float W { get; set; }

	[JsonIgnore]
	public Quaternion Normalized
	{
		get
		{
			float num = Length();
			return new Quaternion(X / num, Y / num, Z / num, W / num);
		}
	}

	public Quaternion(float x, float y, float z, float w)
	{
		X = x;
		Y = y;
		Z = z;
		W = w;
	}

	public Quaternion(double x, double y, double z, double w)
	{
		X = (float)x;
		Y = (float)y;
		Z = (float)z;
		W = (float)w;
	}

	public override string ToString()
	{
		return $"X: {X} Y: {Y} Z: {Z} W: {W}";
	}

	public float Length()
	{
		return (float)Math.Sqrt(LengthSquared());
	}

	public float LengthSquared()
	{
		return X * X + Y * Y + Z * Z + W * W;
	}
}
