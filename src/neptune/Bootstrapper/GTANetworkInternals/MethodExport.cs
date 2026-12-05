using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("export")]
public class MethodExport
{
	[XmlAttribute("class")]
	public string Path { get; set; }

	[XmlAttribute("function")]
	public string Name { get; set; }

	[XmlAttribute("event")]
	public string EventName { get; set; }
}
