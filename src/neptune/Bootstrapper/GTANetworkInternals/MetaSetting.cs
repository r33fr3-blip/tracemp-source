using System.Xml.Serialization;

namespace GTANetworkInternals;

public class MetaSetting
{
	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlAttribute("value")]
	public string Value { get; set; }

	[XmlAttribute("default")]
	public string DefaultValue { get; set; }

	[XmlAttribute("description")]
	public string Description { get; set; }
}
