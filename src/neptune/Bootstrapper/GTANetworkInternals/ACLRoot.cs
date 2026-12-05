using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("acl")]
public class ACLRoot
{
	[XmlElement("group")]
	public List<ACLGroup> Groups { get; set; }

	[XmlElement("acl")]
	public List<ACLRightsList> RightLists { get; set; }
}
