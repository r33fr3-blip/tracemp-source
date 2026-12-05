using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

public class ACLRightsList
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlElement("right")]
	public List<ACLRight> Rights { get; set; }
}
