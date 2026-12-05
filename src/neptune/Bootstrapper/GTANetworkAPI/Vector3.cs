using System;
using System.Runtime.InteropServices;
using Newtonsoft.Json;

namespace GTANetworkAPI;

[StructLayout(LayoutKind.Sequential)]
public class Vector3
{
	private static readonly Random randInstance = new Random();

	[JsonProperty("x")]
	public float X { get; set; }

	[JsonProperty("y")]
	public float Y { get; set; }

	[JsonProperty("z")]
	public float Z { get; set; }

	[JsonIgnore]
	public Vector3 Normalized
	{
		get
		{
			float num = Length();
			return new Vector3(X / num, Y / num, Z / num);
		}
	}

	public Vector3()
	{
		X = 0f;
		Y = 0f;
		Z = 0f;
	}

	public Vector3(float x, float y, float z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	public Vector3(double x, double y, double z)
	{
		X = (float)x;
		Y = (float)y;
		Z = (float)z;
	}

	public IntPtr ToUnmanaged()
	{
		IntPtr intPtr = Marshal.AllocHGlobal(Marshal.SizeOf(this));
		Marshal.StructureToPtr(this, intPtr, fDeleteOld: true);
		return intPtr;
	}

	public static bool operator ==(Vector3 left, Vector3 right)
	{
		if ((object)left == null && (object)right == null)
		{
			return true;
		}
		if ((object)left == null || (object)right == null)
		{
			return false;
		}
		if (left.X == right.X && left.Y == right.Y)
		{
			return left.Z == right.Z;
		}
		return false;
	}

	public static bool operator !=(Vector3 left, Vector3 right)
	{
		if ((object)left == null && (object)right == null)
		{
			return false;
		}
		if ((object)left == null || (object)right == null)
		{
			return true;
		}
		if (left.X == right.X && left.Y == right.Y)
		{
			return left.Z != right.Z;
		}
		return true;
	}

	public static Vector3 operator -(Vector3 left, Vector3 right)
	{
		if ((object)left == null || (object)right == null)
		{
			return new Vector3();
		}
		return new Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
	}

	public static Vector3 operator +(Vector3 left, Vector3 right)
	{
		if ((object)left == null || (object)right == null)
		{
			return new Vector3();
		}
		return new Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
	}

	public static Vector3 operator *(Vector3 left, float right)
	{
		if ((object)left == null)
		{
			return new Vector3();
		}
		return new Vector3(left.X * right, left.Y * right, left.Z * right);
	}

	public static Vector3 operator /(Vector3 left, float right)
	{
		if ((object)left == null)
		{
			return new Vector3();
		}
		return new Vector3(left.X / right, left.Y / right, left.Z / right);
	}

	public static Vector3 Lerp(Vector3 start, Vector3 end, float n)
	{
		return new Vector3
		{
			X = start.X + (end.X - start.X) * n,
			Y = start.Y + (end.Y - start.Y) * n,
			Z = start.Z + (end.Z - start.Z) * n
		};
	}

	public static float Distance(Vector3 a, Vector3 b)
	{
		return a.DistanceTo(b);
	}

	public static float DistanceSquared(Vector3 a, Vector3 b)
	{
		return a.DistanceToSquared(b);
	}

	public override string ToString()
	{
		return $"{X} {Y} {Z}";
	}

	public float LengthSquared()
	{
		return X * X + Y * Y + Z * Z;
	}

	public float Length()
	{
		return (float)Math.Sqrt(LengthSquared());
	}

	public void Normalize()
	{
		float num = Length();
		X /= num;
		Y /= num;
		Z /= num;
	}

	public Vector3 Add(Vector3 right)
	{
		return this + right;
	}

	public Vector3 Subtract(Vector3 right)
	{
		return this - right;
	}

	public Vector3 Multiply(float right)
	{
		return this * right;
	}

	public Vector3 Divide(float right)
	{
		return this / right;
	}

	public Vector3 Copy()
	{
		return new Vector3(X, Y, Z);
	}

	public static Vector3 RandomXy()
	{
		Vector3 vector = new Vector3();
		double num = randInstance.NextDouble() * 2.0 * Math.PI;
		vector.X = (float)Math.Cos(num);
		vector.Y = (float)Math.Sin(num);
		vector.Normalize();
		return vector;
	}

	public Vector3 Around(float distance)
	{
		return this + RandomXy() * distance;
	}

	public float DistanceToSquared(Vector3 right)
	{
		if ((object)right == null)
		{
			return 0f;
		}
		float num = X - right.X;
		float num2 = Y - right.Y;
		float num3 = Z - right.Z;
		return num * num + num2 * num2 + num3 * num3;
	}

	public float DistanceTo(Vector3 right)
	{
		if ((object)right == null)
		{
			return 0f;
		}
		return (float)Math.Sqrt(DistanceToSquared(right));
	}

	public float DistanceToSquared2D(Vector3 right)
	{
		if ((object)right == null)
		{
			return 0f;
		}
		float num = X - right.X;
		float num2 = Y - right.Y;
		return num * num + num2 * num2;
	}

	public float DistanceTo2D(Vector3 right)
	{
		if ((object)right == null)
		{
			return 0f;
		}
		return (float)Math.Sqrt(DistanceToSquared2D(right));
	}
}
