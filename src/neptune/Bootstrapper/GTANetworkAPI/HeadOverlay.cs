using System.Runtime.InteropServices;

namespace GTANetworkAPI;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct HeadOverlay
{
	public byte Index;

	public float Opacity;

	public byte Color;

	public byte SecondaryColor;
}
