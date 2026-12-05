namespace GTANetworkAPI;

public struct VehiclePaint
{
	public int Type;

	public int Color;

	public VehiclePaint(int paintType, int paintColor)
	{
		Type = paintType;
		Color = paintColor;
	}

	public VehiclePaint(int number)
	{
		Type = (number >> 8) & 0xFF;
		Color = number & 0xFF;
	}

	public int ToInt32()
	{
		return (Color << 24) + (Type << 16);
	}
}
