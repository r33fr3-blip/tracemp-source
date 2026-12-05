using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("settings")]
public class ResourceSettingsFile
{
	[XmlElement("setting")]
	public List<MetaSetting> Settings { get; set; }
}
