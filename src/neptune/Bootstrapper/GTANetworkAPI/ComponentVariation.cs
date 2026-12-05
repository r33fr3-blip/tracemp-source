namespace GTANetworkAPI;

public struct ComponentVariation
{
	public int Drawable;

	public int Texture;

	public int Palette;

	public ComponentVariation(int drawable, int texture)
	{
		Drawable = drawable;
		Texture = texture;
		Palette = 0;
	}

	public ComponentVariation(int drawable, int texture, int palette)
	{
		Drawable = drawable;
		Texture = texture;
		Palette = palette;
	}

	public ComponentVariation(int number)
	{
		Drawable = number & 0xFFFF;
		Texture = (number >> 16) & 0xFF;
		Palette = (number >> 24) & 0xFF;
	}

	public int ToInt32()
	{
		return Drawable + (Texture << 16) + (Palette << 24);
	}
}
