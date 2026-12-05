using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NeptuneEvo.Utils;

public static class ServerTime
{
	private static readonly TimeZoneInfo MoscowTimeZone = TimeZoneInfo.FindSystemTimeZoneById(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Russian Standard Time" : "Europe/Moscow");

	private static readonly TimeSpan MskStandardOffset = TimeSpan.FromHours(3.0);

	private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

	public static DateTime NowMsk => TimeZoneInfo.ConvertTime(DateTime.Now.ToUniversalTime(), MoscowTimeZone);

	public static DateTimeOffset NowMskOffset => new DateTimeOffset(DateTime.SpecifyKind(NowMsk, DateTimeKind.Unspecified), MskStandardOffset);

	public static bool IsBanActive(DateTime until)
	{
		return until > NowMsk;
	}

	public static string FormatPlayer(DateTime dt)
	{
		return dt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
	}

	public static string FormatBanUntilBody(DateTime until)
	{
		if (until.Year >= 3000)
		{
			return "навсегда";
		}
		return until.ToString("d MMMM yyyy'г.' HH:mm:ss '(МСК)'", RuCulture);
	}

	public static string FormatRoundTripMsk(DateTime mskLocalWall)
	{
		return new DateTimeOffset(DateTime.SpecifyKind(mskLocalWall, DateTimeKind.Unspecified), MskStandardOffset).ToString("o", CultureInfo.InvariantCulture);
	}

	public static bool TryParseMskWall(string? raw, out DateTime result, out string? error)
	{
		error = null;
		result = default;
		if (string.IsNullOrWhiteSpace(raw))
		{
			error = "Укажите дату и время";
			return false;
		}
		string[] formats = new string[4] { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "dd.MM.yyyy HH:mm", "dd.MM.yyyy H:mm" };
		if (!DateTime.TryParseExact(raw.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result) && !DateTime.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
		{
			error = "Некорректная дата и время";
			return false;
		}
		result = DateTime.SpecifyKind(result, DateTimeKind.Unspecified);
		return true;
	}
}
