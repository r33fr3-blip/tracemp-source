using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace Redage.SDK;

public class Settings
{
	public static T ReadAsync<T>(string filePath, T config)
	{
		string path = "settings/" + filePath + ".json";
		if (!File.Exists(path))
		{
			using StreamWriter streamWriter = File.CreateText(path);
			streamWriter.Write(JsonConvert.SerializeObject(config, Formatting.Indented));
			streamWriter.Flush();
			streamWriter.Close();
		}
		else
		{
			using StreamReader streamReader = new StreamReader(path);
			string text = streamReader.ReadToEnd();
			streamReader.Close();
			if (string.IsNullOrWhiteSpace(text) || !LooksLikeJson(text))
			{
				File.WriteAllText(path, JsonConvert.SerializeObject(config, Formatting.Indented), Encoding.UTF8);
				return config;
			}
			try
			{
				T val = JsonConvert.DeserializeObject<T>(text);
				if (val != null)
				{
					config = val;
				}
			}
			catch
			{
				File.WriteAllText(path, JsonConvert.SerializeObject(config, Formatting.Indented), Encoding.UTF8);
			}
		}
		return config;
	}

	private static bool LooksLikeJson(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return false;
		}
		char c = s.TrimStart()[0];
		if (c != '{')
		{
			return c == '[';
		}
		return true;
	}

	public static void Save<T>(string filePath, T config)
	{
		string path = "settings/" + filePath + ".json";
		File.WriteAllText(path, string.Empty);
		using StreamWriter streamWriter = new StreamWriter(path, append: true, Encoding.UTF8);
		streamWriter.Write(JsonConvert.SerializeObject(config, Formatting.Indented));
		streamWriter.Close();
	}
}
