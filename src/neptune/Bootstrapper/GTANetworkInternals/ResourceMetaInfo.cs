using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("info")]
public class ResourceMetaInfo
{
	[XmlAttribute("author")]
	public string Author { get; set; }

	[XmlAttribute("version")]
	public string Version { get; set; }

	[XmlAttribute("type")]
	public ResourceType Type { get; set; }

	[XmlAttribute("name")]
	public string Name { get; set; }

	[XmlAttribute("description")]
	public string Description { get; set; }

	[XmlAttribute("gamemodes")]
	public string Gamemodes { get; set; }

	[XmlAttribute("shadowcopy")]
	public bool Shadowcopy { get; set; }

	public ResourceMetaInfo()
	{
		Type = ResourceType.script;
		Name = "";
		Shadowcopy = false;
	}
}
