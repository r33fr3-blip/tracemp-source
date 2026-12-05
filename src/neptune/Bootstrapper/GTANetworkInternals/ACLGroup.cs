using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

public class ACLGroup
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlElement("acl")]
	public List<ACLRightsList> ACLRights { get; set; }

	[XmlElement("object")]
	public List<ACLObject> Objects { get; set; }
}
