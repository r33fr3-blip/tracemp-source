using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("include")]
public class RequiredResource
{
	[XmlAttribute("resource")]
	public string Resource { get; set; }
}
