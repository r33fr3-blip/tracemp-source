using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace GTANetworkInternals;

[XmlRoot("config")]
public class Settings
{
	[XmlRoot("resource")]
	public class SettingsResFilepath
	{
		[XmlAttribute("src")]
		public string Path { get; set; }
	}

	[XmlElement("resource")]
	public List<SettingsResFilepath> Resources { get; set; }

	[XmlElement("acl_enabled")]
	public bool UseACL { get; set; }

	[XmlElement("log_console")]
	public bool Logs { get; set; }

	[XmlElement("log_chat")]
	public bool LogChat { get; set; }

	internal Settings()
	{
		UseACL = true;
		LogChat = true;
		Logs = true;
		Resources = new List<SettingsResFilepath>();
	}

	internal static Settings ReadSettings(string path)
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(Settings));
		Settings result;
		if (File.Exists(path))
		{
			using FileStream stream = File.OpenRead(path);
			result = (Settings)xmlSerializer.Deserialize(stream);
		}
		else
		{
			using FileStream stream2 = File.OpenWrite(path);
			xmlSerializer.Serialize(stream2, result = new Settings());
		}
		return result;
	}

	internal static void WriteSettings(string path, Settings sett)
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(Settings));
		if (File.Exists(path))
		{
			using (FileStream stream = new FileStream(path, FileMode.Truncate, FileAccess.ReadWrite))
			{
				xmlSerializer.Serialize(stream, sett);
				return;
			}
		}
		using FileStream stream2 = File.OpenWrite(path);
		xmlSerializer.Serialize(stream2, new Settings());
	}
}
