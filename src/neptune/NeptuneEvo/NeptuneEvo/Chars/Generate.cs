using System;
using System.Linq;
using System.Text.RegularExpressions;
using NeptuneEvo.Utils.Sync;
using OtpNet;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class Generate
{
	private static readonly nLog Log = new nLog("Chars.Generate");

	private const string DefaultPassword = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz1234567890";

	private const string OneTimePassword = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

	public static string? RandomString(int length, bool type = false)
	{
		try
		{
			if (!type)
			{
				return new string((from s in Enumerable.Repeat("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz1234567890", length)
					select s[ThreadSafeRandom.Next(s.Length)]).ToArray());
			}
			return new string((from s in Enumerable.Repeat("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz", length)
				select s[ThreadSafeRandom.Next(s.Length)]).ToArray());
		}
		catch (Exception ex)
		{
			Log.Write("RandomString Exception: " + ex.ToString());
			return null;
		}
	}

	public static string? RandomOneTimePassword()
	{
		try
		{
			string text = RandomString(ThreadSafeRandom.Next(6, 10), type: true);
			if (text == null)
			{
				return null;
			}
			return new Totp(Base32Encoding.ToBytes(text)).ComputeTotp();
		}
		catch (Exception ex)
		{
			Log.Write("RandomOneTimePassword Exception: " + ex.ToString());
			return null;
		}
	}

	public static string ObfuscateEmail(string email)
	{
		try
		{
			string text = email;
			string value = Regex.Match(text, "[^@]*").Value;
			if (value.Length - 3 > 0)
			{
				string text2 = "";
				for (int i = 0; i < value.Length - 3; i++)
				{
					text2 += "*";
				}
				text = $"{text[0]}{text[1]}{text2}{text.Substring(value.Length - 1)}";
			}
			else if (value.Length - 3 == 0)
			{
				text = $"{text[0]}*{text.Substring(2)}";
			}
			return text;
		}
		catch (Exception ex)
		{
			Log.Write("ObfuscateEmail Exception: " + ex.ToString());
			return "error";
		}
	}
}
