using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Localization;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class CommandArgs
{
	private static readonly Regex MultiSpace = new Regex("\\s+", RegexOptions.Compiled);

	public static string Normalize(string? raw)
	{
		if (!string.IsNullOrWhiteSpace(raw))
		{
			return MultiSpace.Replace(raw.Trim(), " ");
		}
		return "";
	}

	public static string[] Split(string? raw)
	{
		string text = Normalize(raw);
		if (text.Length != 0)
		{
			return text.Split(' ');
		}
		return Array.Empty<string>();
	}

	public static bool TryParseInt(string? token, out int value)
	{
		return int.TryParse(token?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
	}

	public static bool TryTakeInt(string[] parts, ref int index, out int value)
	{
		value = 0;
		if (index < 0 || index >= parts.Length)
		{
			return false;
		}
		if (!TryParseInt(parts[index], out value))
		{
			return false;
		}
		index++;
		return true;
	}

	public static string JoinFrom(string[] parts, int index)
	{
		if (parts == null || index < 0 || index >= parts.Length)
		{
			return "";
		}
		return string.Join(" ", parts, index, parts.Length - index);
	}

	public static bool TryResolveOnlinePlayer(ExtPlayer player, string? token, out ExtPlayer? target)
	{
		target = null;
		if (!TryParseInt(token, out var value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный ID игрока.", 3000);
			return false;
		}
		target = Main.GetPlayerByID(value);
		if (target == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			return false;
		}
		return true;
	}

	public static void NotifyUsage(ExtPlayer player, string usage)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, usage, 4000);
	}
}
