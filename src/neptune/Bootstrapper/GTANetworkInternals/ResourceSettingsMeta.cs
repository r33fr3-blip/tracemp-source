using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("settings")]
public class ResourceSettingsMeta
{
	[XmlAttribute("src")]
	public string Path { get; set; }

	[XmlElement("setting")]
	public List<MetaSetting> Settings { get; set; }
}
