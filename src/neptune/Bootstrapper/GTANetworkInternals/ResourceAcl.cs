using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("acl")]
public class ResourceAcl
{
	[XmlAttribute("src")]
	public string Path { get; set; }
}
