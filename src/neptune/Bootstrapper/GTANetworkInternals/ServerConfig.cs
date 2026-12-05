using System.Xml.Serialization;

namespace GTANetworkInternals;

internal class ServerConfig
{
	[XmlElement("maxplayers")]
	public int MaxPlayers { get; set; }

	[XmlElement("name")]
	public string Name { get; set; }

	[XmlElement("port")]
	public int Port { get; set; }

	[XmlElement("Password")]
	public string Password { get; set; }
}
