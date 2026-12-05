using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Colorful;

namespace GTANetworkInternals;

internal class Program
{
	internal static object SWriterLockObject = new object();

	private static FileStream FStream = new FileStream(GameServer.BridgeFolder + "server_logs.txt", FileMode.Append, FileAccess.Write, FileShare.Read, 4096, useAsync: false);

	private static StreamWriter SWriter = new StreamWriter(FStream);

	private static FileStream FStreamEx = new FileStream(GameServer.BridgeFolder + "server_exceptions.txt", FileMode.Append, FileAccess.Write, FileShare.Read, 4096, useAsync: false);

	private static StreamWriter SWriterEx = new StreamWriter(FStreamEx);

	internal static string ServerFolder => Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory + ".." + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar);

	internal static string BridgeFolder => ServerFolder + "dotnet" + Path.DirectorySeparatorChar;

	internal static string RuntimeFolder => AppDomain.CurrentDomain.BaseDirectory;

	internal static void Output(string str)
	{
		System.Console.WriteLine(str);
		try
		{
			Log(str);
		}
		catch (Exception)
		{
		}
	}

	internal static void Output(string str, Color textColor, string target, Color targetColor)
	{
		StyleSheet styleSheet = new StyleSheet(textColor);
		styleSheet.AddStyle(target, targetColor);
		Colorful.Console.WriteLineStyled(str, styleSheet);
		Log(str);
	}

	internal static void Output(string str, Color textColor, string target, Color targetColor, string target2, Color target2Color)
	{
		StyleSheet styleSheet = new StyleSheet(textColor);
		styleSheet.AddStyle(target, targetColor);
		styleSheet.AddStyle(target2, target2Color);
		Colorful.Console.WriteLineStyled(str, styleSheet);
		Log(str);
	}

	internal static void Output(string str, Color textColor, string[] target, Color targetColor)
	{
		StyleSheet styleSheet = new StyleSheet(textColor);
		foreach (string target2 in target)
		{
			styleSheet.AddStyle(target2, targetColor);
		}
		Colorful.Console.WriteLineStyled(str, styleSheet);
		Log(str);
	}

	internal static void Output(string str, Color textColor, string[] target, Color targetColor, string[] target2, Color target2Color)
	{
		StyleSheet styleSheet = new StyleSheet(textColor);
		string[] array = target;
		foreach (string target3 in array)
		{
			styleSheet.AddStyle(target3, targetColor);
		}
		array = target2;
		foreach (string target4 in array)
		{
			styleSheet.AddStyle(target4, target2Color);
		}
		Colorful.Console.WriteLineStyled(str, styleSheet);
		Log(str);
	}

	internal static void Output(string str, ConsoleColor textColor)
	{
		System.Console.ForegroundColor = textColor;
		System.Console.WriteLine(str);
		System.Console.ResetColor();
		Log(str);
	}

	internal static void LogException(string str)
	{
		if (!GameServer.Logs)
		{
			return;
		}
		Task.Factory.StartNew(() =>
		{
			lock (SWriterLockObject)
			{
				FileWriteSyncException(str);
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	internal static void Log(string str, string filename = "server_logs.txt")
	{
		if (filename == "server_logs.txt")
		{
			if (!GameServer.Logs)
			{
				return;
			}
			Task.Factory.StartNew(() =>
			{
				lock (SWriterLockObject)
				{
					FileWriteSyncDefault(str);
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			FileWriteAsync(GameServer.BridgeFolder + filename, str);
		}
	}

	private static async void FileWriteSyncDefault(string messaage)
	{
		SWriter.WriteLine(messaage);
	}

	private static async void FileWriteSyncException(string messaage)
	{
		SWriterEx.WriteLine(messaage);
	}

	private static async void FileWriteAsync(string filePath, string messaage)
	{
		using FileStream stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read, 4096, useAsync: true);
		using StreamWriter sw = new StreamWriter(stream);
		await sw.WriteLineAsync(messaage).ConfigureAwait(continueOnCapturedContext: false);
	}
}
