using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class DeviceSecret
{
	private static readonly nLog Log = new nLog("Core.DeviceSecret");

	private const string Path = "settings/deviceSecret.txt";

	private static byte[]? _secret;

	private static readonly object Lock = new object();

	public static byte[] Get()
	{
		if (_secret != null)
		{
			return _secret;
		}
		lock (Lock)
		{
			if (_secret != null)
			{
				return _secret;
			}
			try
			{
				if (File.Exists("settings/deviceSecret.txt"))
				{
					string text = File.ReadAllText("settings/deviceSecret.txt").Trim();
					if (!string.IsNullOrEmpty(text) && text.Length >= 32)
					{
						_secret = Encoding.UTF8.GetBytes(text);
						return _secret;
					}
				}
				byte[] array = new byte[32];
				RandomNumberGenerator.Fill(array);
				string text2 = ToHex(array);
				string directoryName = System.IO.Path.GetDirectoryName("settings/deviceSecret.txt");
				if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				File.WriteAllText("settings/deviceSecret.txt", text2);
				_secret = Encoding.UTF8.GetBytes(text2);
				Log.Write("Generated settings/deviceSecret.txt");
				return _secret;
			}
			catch (Exception arg)
			{
				Log.Write($"Get Exception: {arg}");
				_secret = Encoding.UTF8.GetBytes("fallback-device-secret-do-not-use");
				return _secret;
			}
		}
	}

	public static string HmacHex(string data, int hexChars)
	{
		using HMACSHA256 hMACSHA = new HMACSHA256(Get());
		string text = ToHex(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(data ?? "")));
		if (hexChars <= 0 || hexChars >= text.Length)
		{
			return text;
		}
		return text.Substring(0, hexChars);
	}

	public static string RandomHex(int bytes)
	{
		byte[] array = new byte[bytes];
		RandomNumberGenerator.Fill(array);
		return ToHex(array);
	}

	private static string ToHex(byte[] bytes)
	{
		StringBuilder stringBuilder = new StringBuilder(bytes.Length * 2);
		foreach (byte b in bytes)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}
}
