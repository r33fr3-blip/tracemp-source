using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Utils;

public static class JsonText
{
	public static bool LooksLikeJson(string s)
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

	public static string Preview(string? s, int maxLen = 64)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		string text = s.TrimStart();
		if (text.Length <= maxLen)
		{
			return text;
		}
		return text.Substring(0, maxLen) + "…";
	}

	public static bool TryParseObject(string s, out JObject? obj)
	{
		obj = null;
		if (!LooksLikeJson(s) || s.TrimStart()[0] != '{')
		{
			return false;
		}
		try
		{
			obj = JObject.Parse(s);
			return obj != null;
		}
		catch
		{
			obj = null;
			return false;
		}
	}

	public static bool TryDeserialize<T>(string s, out T? value) where T : class
	{
		value = null;
		if (!LooksLikeJson(s))
		{
			return false;
		}
		try
		{
			value = JsonConvert.DeserializeObject<T>(s);
			return value != null;
		}
		catch
		{
			value = null;
			return false;
		}
	}
}
