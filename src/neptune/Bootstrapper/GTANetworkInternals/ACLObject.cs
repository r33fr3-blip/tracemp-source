using System.Xml.Serialization;

namespace GTANetworkInternals;

public class ACLObject
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlAttribute("password")]
	public string Password { get; set; }
}
