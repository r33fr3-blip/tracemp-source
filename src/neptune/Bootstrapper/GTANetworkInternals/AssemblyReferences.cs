using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("assembly")]
public class AssemblyReferences
{
	[XmlAttribute("ref")]
	public string Name { get; set; }
}
