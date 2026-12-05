using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("map")]
public class MapSource
{
	[XmlAttribute("src")]
	public string Path { get; set; }

	[XmlAttribute("dimension")]
	public uint Dimension { get; set; }

	public MapSource()
	{
		Dimension = uint.MaxValue;
	}
}
