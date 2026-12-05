using System;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class DeviceTrigger
{
	private static readonly nLog Log = new nLog("Core.DeviceTrigger");

	private static bool IsNoise(string trigger)
	{
		if (string.IsNullOrEmpty(trigger))
		{
			return true;
		}
		if (!trigger.StartsWith("DEVICE_UID_MIDSESSION", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_SERIAL_MIDSESSION", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_REPLAY", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_STORE_MISMATCH", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_SERIAL_NONE", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_FP_TOO_LARGE", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_ENROLL", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_PENDING", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_RECOVER", StringComparison.Ordinal) && !trigger.StartsWith("DEVICE_NO_RESPONSE", StringComparison.Ordinal))
		{
			return trigger.StartsWith("SC_ID_UPGRADE", StringComparison.Ordinal);
		}
		return true;
	}

	public static void Report(ExtPlayer player, string trigger)
	{
		try
		{
			if (player == null || string.IsNullOrEmpty(trigger) || IsNoise(trigger))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			string triggerText = ((trigger.Length > 128) ? trigger.Substring(0, 128) : trigger);
			int uuid = characterData?.UUID ?? (-1);
			string playerName = ((characterData != null && !string.IsNullOrEmpty(characterData.FirstName)) ? (characterData.FirstName + "_" + characterData.LastName) : (sessionData?.Name ?? ""));
			long accountId = accountData?.AccountId ?? 0;
			string ip = sessionData?.Address ?? accountData?.IP ?? "";
			string hwid = sessionData?.RealHWID ?? "";
			string socialClub = sessionData?.RealSocialClub ?? accountData?.SocialClub ?? "";
			string text = sessionData?.DeviceUid ?? "";
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = " duid=" + text;
				if (triggerText.Length + text2.Length <= 128)
				{
					triggerText += text2;
				}
			}
			sbyte serverNumber = (sbyte)Main.ServerNumber;
			DateTime createdAt = DateTime.Now;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.InsertAsync(new AnticheatTriggers
					{
						Uuid = uuid,
						PlayerName = playerName,
						AccountId = ((accountId > 0) ? new long?(accountId) : ((long?)null)),
						Trigger = triggerText,
						Ip = ip,
						Hwid = hwid,
						SocialClub = socialClub,
						ServerNumber = serverNumber,
						CreatedAt = createdAt
					});
				}
				catch (Exception arg2)
				{
					Log.Write($"Report DB Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Report", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\DeviceTrigger.cs", 64) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("DeviceTrigger admit rejected");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Report Exception: {arg}");
		}
	}
}
