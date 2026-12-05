using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Models;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Table.Hub;

public static class Repository
{
	private static readonly string[] PoliceCats = new string[11]
	{
		"members", "access", "database", "calls", "fines", "blacklist", "balance", "bonuses", "store", "cameras",
		"deliveries"
	};

	private static readonly string[] MedicCats = new string[9] { "members", "access", "database", "calls", "blacklist", "balance", "bonuses", "store", "deliveries" };

	private static readonly string[] FibCats = new string[10] { "members", "access", "database", "cameras", "laws", "blacklist", "balance", "bonuses", "store", "deliveries" };

	private static readonly string[] ArmyCats = new string[8] { "members", "access", "database", "deliveries", "balance", "bonuses", "blacklist", "store" };

	private static readonly string[] GovCats = new string[13]
	{
		"members", "access", "database", "blacklist", "laws", "news", "taxation", "balance", "store", "financing",
		"cameras", "deliveries", "dispatcher"
	};

	private static readonly string[] MediaCats = new string[8] { "members", "access", "database", "news", "blacklist", "balance", "bonuses", "store" };

	private static readonly string[] GangCats = new string[9] { "members", "access", "captureMap", "perkTree", "store", "balance", "bonuses", "blacklist", "contracts" };

	private static readonly string[] FamilyCats = new string[10] { "familyInfo", "members", "access", "store", "balance", "bonuses", "contracts", "blacklist", "perkTree", "captureMap" };

	public static string[] GetFractionCategories(int fractionId)
	{
		switch (fractionId)
		{
		case 7:
		case 18:
			return PoliceCats;
		case 8:
			return MedicCats;
		case 9:
			return FibCats;
		case 6:
			return GovCats;
		case 14:
		case 17:
			return ArmyCats;
		case 15:
			return MediaCats;
		case 1:
		case 2:
		case 3:
		case 4:
		case 5:
		case 10:
		case 11:
		case 12:
		case 13:
		case 16:
			return GangCats;
		default:
			return PoliceCats;
		}
	}

	public static JObject GetFractionColorSchema(int fractionId)
	{
		switch (fractionId)
		{
		case 7:
		case 18:
			return Schema("#1A6FC4", "white", "#f5f5f5");
		case 8:
			return Schema("#C0392B", "white", "#f8f8f8");
		case 9:
			return Schema("#6B8CAE", "black", "#1a1a1a");
		case 6:
			return Schema("#2C3E50", "white", "#f0f0f0");
		case 14:
			return Schema("#4A6741", "white", "#eef2ea");
		case 15:
			return Schema("#f22e2e", "white", "#f5f5f5");
		case 1:
			return Schema("#27AE60", "black", "#081208");
		case 2:
			return Schema("#7B2D8E", "black", "#120818");
		case 3:
			return Schema("#F1C40F", "black", "#1a1500");
		case 4:
			return Schema("#3498DB", "black", "#081018");
		case 5:
			return Schema("#C0392B", "black", "#180808");
		case 11:
			return Schema("#C0392B", "black", "#180808");
		case 10:
			return Schema("#2C2C2C", "black", "#0a0a0a");
		case 12:
			return Schema("#8B0000", "black", "#120808");
		case 13:
			return Schema("#5D4037", "black", "#140e0c");
		case 16:
			return Schema("#6B6B6B", "black", "#101010");
		case 17:
			return Schema("#556B2F", "white", "#eef2ea");
		default:
			return Schema("#1A6FC4", "white", "#f5f5f5");
		}
	}

	public static JObject GetFamilyColorSchema()
	{
		return Schema("#FFC130", "black", "#090909");
	}

	public static JObject GetFamilyColorSchema(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return GetFamilyColorSchema();
		}
		OrgColorSchemaData orgColorSchemaData;
		if (organizationData.HasCustomColorSchema && organizationData.ColorSchema != null)
		{
			orgColorSchemaData = organizationData.ColorSchema;
		}
		else
		{
			string text = (organizationData.IpadTheme ?? "black").ToLower();
			if (text != "white")
			{
				text = "black";
			}
			string mainColor = "#FFC130";
			if (organizationData.Color.Red != 0 || organizationData.Color.Green != 0 || organizationData.Color.Blue != 0)
			{
				mainColor = $"#{organizationData.Color.Red:X2}{organizationData.Color.Green:X2}{organizationData.Color.Blue:X2}";
			}
			orgColorSchemaData = new OrgColorSchemaData
			{
				MainColor = mainColor,
				Theme = text,
				BackgroundColor = Config.ThemeBackground(text),
				ChatColor = (organizationData.ColorSchema?.ChatColor ?? "#456dcb")
			};
		}
		string text2 = orgColorSchemaData.Theme ?? "black";
		if (text2 != "white")
		{
			text2 = "black";
		}
		string backgroundColor;
		if (string.IsNullOrWhiteSpace(orgColorSchemaData.BackgroundColor))
		{
			backgroundColor = ((text2 == "white") ? "#f5f5f5" : "#090909");
		}
		else
		{
			backgroundColor = orgColorSchemaData.BackgroundColor;
		}
		JObject jObject = Schema(string.IsNullOrWhiteSpace(orgColorSchemaData.MainColor) ? "#FFC130" : orgColorSchemaData.MainColor, text2, backgroundColor);
		if (!string.IsNullOrWhiteSpace(orgColorSchemaData.ChatColor))
		{
			jObject["chatColor"] = orgColorSchemaData.ChatColor;
		}
		return jObject;
	}

	public static string[] GetFamilyCategories()
	{
		return FamilyCats;
	}

	public static string[] GetFamilyCategories(OrganizationData organizationData)
	{
		return FamilyCats;
	}

	private static JObject Schema(string mainColor, string theme, string backgroundColor)
	{
		return new JObject
		{
			["mainColor"] = mainColor,
			["theme"] = theme,
			["backgroundColor"] = backgroundColor
		};
	}

	public static string BuildHubMetaJson(bool isOrganization, int fractionId)
	{
		string[] o = (isOrganization ? GetFamilyCategories() : GetFractionCategories(fractionId));
		JObject value = (isOrganization ? GetFamilyColorSchema() : GetFractionColorSchema(fractionId));
		return new JObject
		{
			["categories"] = JArray.FromObject(o),
			["colorSchema"] = value
		}.ToString();
	}

	public static string BuildHubMetaJson(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return BuildHubMetaJson(isOrganization: true, 0);
		}
		return new JObject
		{
			["categories"] = JArray.FromObject(GetFamilyCategories(organizationData)),
			["colorSchema"] = GetFamilyColorSchema(organizationData)
		}.ToString();
	}
}
