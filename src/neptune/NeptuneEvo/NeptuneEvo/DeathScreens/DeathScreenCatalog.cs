using System.IO;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.DeathScreens;

public static class DeathScreenCatalog
{
	public const string Design = "death_screen_design";

	public const string Emoji = "death_screen_emoji";

	public const string Phrase = "death_screen_phrase";

	public static bool IsEntity(string? entity)
	{
		switch (entity)
		{
		case "death_screen_design":
		case "death_screen_emoji":
		case "death_screen_phrase":
			return true;
		default:
			return false;
		}
	}

	public static bool IsValid(string? entity, int id)
	{
		if (IsEntity(entity) && id >= 1)
		{
			return id <= ((entity == "death_screen_phrase") ? 15 : 7);
		}
		return false;
	}

	public static (string Entity, int Id) Read(JToken data)
	{
		string text = (string?)data["entityName"];
		JToken? jToken = data["skinId"];
		if (jToken == null || jToken.Type != JTokenType.Integer || !int.TryParse(data["skinId"].ToString(), out var result) || !IsValid(text, result))
		{
			throw new InvalidDataException("Invalid death screen entityName or skinId");
		}
		return (Entity: text, Id: result);
	}

	public static string Image(string entity, int id)
	{
		return $"deathScreen^{entity}-{id}";
	}
}
