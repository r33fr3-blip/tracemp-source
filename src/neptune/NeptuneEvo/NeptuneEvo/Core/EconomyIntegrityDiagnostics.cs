using System;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class EconomyIntegrityDiagnostics
{
	private static readonly nLog Log = new nLog("Core.EconomyIntegrity");

	public static void AlertImpossible(string code, string details)
	{
		string text = "[" + code + "] " + details;
		Log.Write(text, nLog.Type.Error);
		Main.SendDiscordAlert("[EconomyIntegrity] " + text);
		try
		{
			Trigger.SendToAdmins(1, "!{#FF0000}[A][EI] " + text, 0);
		}
		catch (Exception ex)
		{
			Log.Write("AlertImpossible: " + ex.Message);
		}
	}

	public static void AlertOperational(string code, string details)
	{
		string text = "[" + code + "] " + details;
		Log.Write(text);
		Main.SendDiscordAlert("[EconomyOps] " + text);
	}
}
