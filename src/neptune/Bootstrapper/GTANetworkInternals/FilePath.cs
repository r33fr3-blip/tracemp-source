using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("file")]
public class FilePath
{
	[XmlAttribute("src")]
	public string Path { get; set; }
}
