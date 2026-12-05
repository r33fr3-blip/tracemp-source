using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Organizations.Models;

public class OrgColorSchemaData
{
	[JsonProperty("mainColor")]
	public string MainColor { get; set; } = "#FFC130";

	[JsonProperty("theme")]
	public string Theme { get; set; } = "black";

	[JsonProperty("backgroundColor")]
	public string BackgroundColor { get; set; } = "#090909";

	[JsonProperty("chatColor")]
	public string ChatColor { get; set; } = "#456dcb";

	public static OrgColorSchemaData Default()
	{
		return new OrgColorSchemaData();
	}

	public static OrgColorSchemaData FromJson(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return Default();
		}
		try
		{
			JObject jObject = JObject.Parse(json);
			OrgColorSchemaData orgColorSchemaData = jObject.ToObject<OrgColorSchemaData>() ?? Default();
			if (string.IsNullOrWhiteSpace(orgColorSchemaData.ChatColor))
			{
				string text = (string?)jObject["blipColor"];
				if (!string.IsNullOrWhiteSpace(text))
				{
					orgColorSchemaData.ChatColor = text;
				}
				else
				{
					orgColorSchemaData.ChatColor = "#456dcb";
				}
			}
			return orgColorSchemaData;
		}
		catch
		{
			return Default();
		}
	}
}
