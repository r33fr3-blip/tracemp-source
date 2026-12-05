namespace GTANetworkAPI;

public struct Color
{
	public int Red;

	public int Green;

	public int Blue;

	public int Alpha;

	public Color(int r, int g, int b)
	{
		Red = r;
		Green = g;
		Blue = b;
		Alpha = 255;
	}

	public Color(int r, int g, int b, int a)
	{
		Red = r;
		Green = g;
		Blue = b;
		Alpha = a;
	}

	public Color(int number)
	{
		Red = number & 0xFF;
		Green = (number >> 8) & 0xFF;
		Blue = (number >> 16) & 0xFF;
		Alpha = (number >> 24) & 0xFF;
	}

	public int ToInt32()
	{
		return Red + (Green << 8) + (Blue << 16) + (Alpha << 24);
	}
}
