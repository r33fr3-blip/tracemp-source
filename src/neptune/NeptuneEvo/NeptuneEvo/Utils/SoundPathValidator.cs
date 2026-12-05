using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.RegularExpressions;

namespace NeptuneEvo.Utils;

public static class SoundPathValidator
{
	private static readonly Regex SafePathRegex = new Regex("^[a-zA-Z0-9][a-zA-Z0-9_\\-./]{0,127}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly string[] AllowedExtensions = new string[3] { ".ogg", ".mp3", ".wav" };

	public static bool TryValidateSoundRelativePath(string input, [NotNullWhen(true)] out string? safePath)
	{
		safePath = null;
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		string text = input.Trim().Replace('\\', '/');
		if (text.StartsWith("/", StringComparison.Ordinal) || text.Contains("..", StringComparison.Ordinal) || text.Contains("://", StringComparison.Ordinal) || text.Contains(':'))
		{
			return false;
		}
		if (!SafePathRegex.IsMatch(text))
		{
			return false;
		}
		string extension = Path.GetExtension(text);
		if (string.IsNullOrEmpty(extension))
		{
			return false;
		}
		extension = extension.ToLowerInvariant();
		bool flag = false;
		string[] allowedExtensions = AllowedExtensions;
		foreach (string text2 in allowedExtensions)
		{
			if (extension == text2)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return false;
		}
		safePath = text;
		return true;
	}
}
