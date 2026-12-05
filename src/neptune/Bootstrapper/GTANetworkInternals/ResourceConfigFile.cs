using System.Xml.Serialization;

namespace GTANetworkInternals;

public class ResourceConfigFile
{
	[XmlAttribute("src")]
	public string Path { get; set; }
}
