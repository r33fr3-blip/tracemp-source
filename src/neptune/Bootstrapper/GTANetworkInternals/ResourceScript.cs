using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("script")]
public class ResourceScript
{
	[XmlAttribute("src")]
	public string Path { get; set; }
}
