using System;

namespace GTANetworkAPI;

public class Matrix4
{
	private float _m00;

	private float _m01;

	private float _m02;

	private float _m03;

	private float _m10;

	private float _m11;

	private float _m12;

	private float _m13;

	private float _m20;

	private float _m21;

	private float _m22;

	private float _m23;

	private float _m30;

	private float _m31;

	private float _m32;

	private float _m33;

	public static Matrix4 Identity => new Matrix4(1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f);

	public Matrix4()
	{
	}

	public Matrix4(float v)
	{
		_m00 = (_m01 = (_m02 = (_m03 = v)));
		_m10 = (_m11 = (_m12 = (_m13 = v)));
		_m20 = (_m21 = (_m22 = (_m23 = v)));
		_m30 = (_m31 = (_m32 = (_m33 = v)));
	}

	public Matrix4(double v)
	{
		_m00 = (_m01 = (_m02 = (_m03 = (float)v)));
		_m10 = (_m11 = (_m12 = (_m13 = (float)v)));
		_m20 = (_m21 = (_m22 = (_m23 = (float)v)));
		_m30 = (_m31 = (_m32 = (_m33 = (float)v)));
	}

	public Matrix4(float m00, float m01, float m02, float m03, float m10, float m11, float m12, float m13, float m20, float m21, float m22, float m23, float m30, float m31, float m32, float m33)
	{
		_m00 = m00;
		_m01 = m01;
		_m02 = m02;
		_m03 = m03;
		_m10 = m10;
		_m11 = m11;
		_m12 = m12;
		_m13 = m13;
		_m20 = m20;
		_m21 = m21;
		_m22 = m22;
		_m23 = m23;
		_m30 = m30;
		_m31 = m31;
		_m32 = m32;
		_m33 = m33;
	}

	public Vector3 Transform(float x, float y, float z)
	{
		return new Vector3(_m00 * x + _m01 * y + _m02 * z + _m03, _m10 * x + _m11 * y + _m12 * z + _m13, _m20 * x + _m21 * y + _m22 * z + _m23);
	}

	public Vector3 Transform(double x, double y, double z)
	{
		return new Vector3((double)_m00 * x + (double)_m01 * y + (double)_m02 * z + (double)_m03, (double)_m10 * x + (double)_m11 * y + (double)_m12 * z + (double)_m13, (double)_m20 * x + (double)_m21 * y + (double)_m22 * z + (double)_m23);
	}

	public Vector3 Transform(Vector3 v)
	{
		return Transform(v.X, v.Y, v.Z);
	}

	public Matrix4 Multiply(Matrix4 other)
	{
		return this * other;
	}

	public override string ToString()
	{
		return "{{" + _m00 + ", " + _m01 + ", " + _m02 + ", " + _m03 + "}, {" + _m10 + ", " + _m11 + ", " + _m12 + ", " + _m13 + "}, {" + _m20 + ", " + _m21 + ", " + _m22 + ", " + _m23 + "}, {" + _m30 + ", " + _m31 + ", " + _m32 + ", " + _m33 + "}}";
	}

	public static Matrix4 operator *(Matrix4 l, Matrix4 r)
	{
		return new Matrix4
		{
			_m00 = l._m00 * r._m00 + l._m01 * r._m10 + l._m02 * r._m20 + l._m03 * r._m30,
			_m01 = l._m00 * r._m01 + l._m01 * r._m11 + l._m02 * r._m21 + l._m03 * r._m31,
			_m02 = l._m00 * r._m02 + l._m01 * r._m12 + l._m02 * r._m22 + l._m03 * r._m32,
			_m03 = l._m00 * r._m03 + l._m01 * r._m13 + l._m02 * r._m23 + l._m03 * r._m33,
			_m10 = l._m10 * r._m00 + l._m11 * r._m10 + l._m12 * r._m20 + l._m13 * r._m30,
			_m11 = l._m10 * r._m01 + l._m11 * r._m11 + l._m12 * r._m21 + l._m13 * r._m31,
			_m12 = l._m10 * r._m02 + l._m11 * r._m12 + l._m12 * r._m22 + l._m13 * r._m32,
			_m13 = l._m10 * r._m03 + l._m11 * r._m13 + l._m12 * r._m23 + l._m13 * r._m33,
			_m20 = l._m20 * r._m00 + l._m21 * r._m10 + l._m22 * r._m20 + l._m23 * r._m30,
			_m21 = l._m20 * r._m01 + l._m21 * r._m11 + l._m22 * r._m21 + l._m23 * r._m31,
			_m22 = l._m20 * r._m02 + l._m21 * r._m12 + l._m22 * r._m22 + l._m23 * r._m32,
			_m23 = l._m20 * r._m03 + l._m21 * r._m13 + l._m22 * r._m23 + l._m23 * r._m33,
			_m30 = l._m30 * r._m00 + l._m31 * r._m10 + l._m32 * r._m20 + l._m33 * r._m30,
			_m31 = l._m30 * r._m01 + l._m31 * r._m11 + l._m32 * r._m21 + l._m33 * r._m31,
			_m32 = l._m30 * r._m02 + l._m31 * r._m12 + l._m32 * r._m22 + l._m33 * r._m32,
			_m33 = l._m30 * r._m03 + l._m31 * r._m13 + l._m32 * r._m23 + l._m33 * r._m33
		};
	}

	public static Matrix4 CreateRotationX(double rot)
	{
		return CreateRotationX((float)rot);
	}

	public static Matrix4 CreateRotationX(float rot)
	{
		Matrix4 identity = Identity;
		identity._m11 = (float)Math.Cos(rot);
		identity._m12 = (float)(0.0 - Math.Sin(rot));
		identity._m21 = (float)Math.Sin(rot);
		identity._m22 = (float)Math.Cos(rot);
		return identity;
	}

	public static Matrix4 CreateRotationY(double rot)
	{
		return CreateRotationY((float)rot);
	}

	public static Matrix4 CreateRotationY(float rot)
	{
		Matrix4 identity = Identity;
		identity._m00 = (float)Math.Cos(rot);
		identity._m02 = (float)Math.Sin(rot);
		identity._m20 = (float)(0.0 - Math.Sin(rot));
		identity._m22 = (float)Math.Cos(rot);
		return identity;
	}

	public static Matrix4 CreateRotationZ(double rot)
	{
		return CreateRotationZ((float)rot);
	}

	public static Matrix4 CreateRotationZ(float rot)
	{
		Matrix4 identity = Identity;
		identity._m00 = (float)Math.Cos(rot);
		identity._m01 = (float)Math.Sin(rot);
		identity._m10 = (float)(0.0 - Math.Sin(rot));
		identity._m11 = (float)Math.Cos(rot);
		return identity;
	}

	public static Matrix4 CreateScale(double v)
	{
		return CreateScale((float)v);
	}

	public static Matrix4 CreateScale(float v)
	{
		return CreateScale(v, v, v);
	}

	public static Matrix4 CreateScale(double x, double y, double z)
	{
		return CreateScale((float)x, (float)y, (float)z);
	}

	public static Matrix4 CreateScale(float x, float y, float z)
	{
		Matrix4 identity = Identity;
		identity._m00 = x;
		identity._m11 = y;
		identity._m22 = z;
		return identity;
	}

	public static Matrix4 CreateTranslation(double x, double y, double z)
	{
		return CreateTranslation((float)x, (float)y, (float)z);
	}

	public static Matrix4 CreateTranslation(float x, float y, float z)
	{
		Matrix4 identity = Identity;
		identity._m03 = x;
		identity._m13 = y;
		identity._m23 = z;
		return identity;
	}
}
