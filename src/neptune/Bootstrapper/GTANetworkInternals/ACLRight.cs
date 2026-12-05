using System.Xml.Serialization;

namespace GTANetworkInternals;

public class ACLRight
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlAttribute("access")]
	public bool Access { get; set; }
}
