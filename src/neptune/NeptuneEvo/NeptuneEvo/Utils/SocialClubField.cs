namespace NeptuneEvo.Utils;

public static class SocialClubField
{
	public const int AccountsMaxLen = 64;

	public const int LoginHistoryMaxLen = 64;

	public const int BannedMaxLen = 255;

	public const int ScIdLiveMaxLen = 32;

	public const int ScNameMaxLen = 64;

	public static string Truncate(string value, int maxLen)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		if (maxLen < 1)
		{
			return "";
		}
		if (value.Length > maxLen)
		{
			return value.Substring(0, maxLen);
		}
		return value;
	}

	public static string ForAccounts(string value)
	{
		return Truncate(value, 64);
	}

	public static string ForLoginHistory(string value)
	{
		return Truncate(value, 64);
	}

	public static string ForBanned(string value)
	{
		return Truncate(value, 255);
	}

	public static string ForScIdLive(string value)
	{
		return Truncate(value, 32);
	}

	public static string ForScName(string value)
	{
		return Truncate(value, 64);
	}

	public static string? ForScNameOrNull(string? value)
	{
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			return null;
		}
		return Truncate(text, 64);
	}
}
