using System;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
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

internal class AdminConsole : Script
{
	public static readonly nLog Log = new nLog("AdminConsole");

	public static void PlayerLog(ExtPlayer player)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					CharacterData characterData = player2.GetCharacterData();
					SessionData sessionData = player2.GetSessionData();
					if (characterData != null && sessionData != null)
					{
						Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {player2.Name} | " + $"UUID: {characterData.UUID} | ID: {player2.Value} | " + "SC: " + sessionData.SocialClubName + " | IP: " + sessionData.Address + " зашёл на сервер.");
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"PlayerLog Exception: {arg}");
			}
		}, "PlayerLog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminConsole.cs", 23);
	}

	private static async Task WriteAnticheatTriggerAsync(int uuid, string playerName, long? accountId, string triggerText, string? ip, string? hwid, string? socialClub, sbyte serverNumber, DateTime createdAt)
	{
		await using ServerBD db = ServerDb.OpenMain();
		await db.InsertAsync(new AnticheatTriggers
		{
			Uuid = uuid,
			PlayerName = playerName,
			AccountId = accountId,
			Trigger = triggerText,
			Ip = ip,
			Hwid = hwid,
			SocialClub = socialClub,
			ServerNumber = serverNumber,
			CreatedAt = createdAt
		});
	}

	public static void AntiCheatLog(ExtPlayer player, string trigger)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null)
					{
						string triggerText = trigger ?? "";
						if (characterData.AdminLVL <= 0 || Main.ServerNumber == 0)
						{
							if (triggerText.Length > 128)
							{
								triggerText = triggerText.Substring(0, 128);
							}
							AccountData accountData = player2.GetAccountData();
							SessionData sessionData = player2.GetSessionData();
							int uuid = characterData.UUID;
							string playerName = player2.Name ?? "";
							long? accountId = accountData?.AccountId;
							string ip = sessionData?.Address ?? accountData?.IP;
							string hwid;
							try
							{
								hwid = player2.Serial ?? sessionData?.RealHWID ?? accountData?.HWID;
							}
							catch
							{
								hwid = sessionData?.RealHWID ?? accountData?.HWID;
							}
							string socialClub = sessionData?.RealSocialClub ?? accountData?.SocialClub;
							string text = sessionData?.DeviceUid;
							if (!string.IsNullOrEmpty(text) && triggerText.Length + 20 <= 128)
							{
								triggerText = triggerText + " d=" + text.Substring(0, Math.Min(8, text.Length));
							}
							sbyte serverNumber = (sbyte)Main.ServerNumber;
							DateTime createdAt = DateTime.Now;
							if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
							{
								try
								{
									await WriteAnticheatTriggerAsync(uuid, playerName, accountId, triggerText, ip, hwid, socialClub, serverNumber, createdAt);
								}
								catch (Exception arg2)
								{
									Log.Write($"AntiCheatLog DB Exception: {arg2}");
								}
							}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AntiCheatLog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminConsole.cs", 108) != TaskQueueAdmitResult.Accepted)
							{
								Log.Write("AdminConsole SetDefaultTask admit rejected");
							}
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"AntiCheatLog Exception: {arg}");
			}
		}, "AntiCheatLog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminConsole.cs", 76);
	}

	public static void AntiCheatTriggerDatabaseOnly(ExtPlayer player, string trigger)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null && (characterData.AdminLVL <= 0 || Main.ServerNumber == 0))
					{
						AccountData accountData = player2.GetAccountData();
						SessionData sessionData = player2.GetSessionData();
						int uuid = characterData.UUID;
						string playerName = player2.Name ?? "";
						string triggerText = trigger ?? "";
						if (triggerText.Length > 128)
						{
							triggerText = triggerText.Substring(0, 128);
						}
						long? accountId = accountData?.AccountId;
						string ip = sessionData?.Address ?? accountData?.IP;
						string hwid;
						try
						{
							hwid = player2.Serial ?? sessionData?.RealHWID ?? accountData?.HWID;
						}
						catch
						{
							hwid = sessionData?.RealHWID ?? accountData?.HWID;
						}
						string socialClub = sessionData?.RealSocialClub ?? accountData?.SocialClub;
						sbyte serverNumber = (sbyte)Main.ServerNumber;
						DateTime createdAt = DateTime.Now;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							try
							{
								await WriteAnticheatTriggerAsync(uuid, playerName, accountId, triggerText, ip, hwid, socialClub, serverNumber, createdAt);
							}
							catch (Exception arg2)
							{
								Log.Write($"AntiCheatTriggerDatabaseOnly DB Exception: {arg2}");
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AntiCheatTriggerDatabaseOnly", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminConsole.cs", 164) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("AdminConsole SetDefaultTask admit rejected");
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"AntiCheatTriggerDatabaseOnly Exception: {arg}");
			}
		}, "AntiCheatTriggerDatabaseOnly", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminConsole.cs", 138);
	}

	public static void AdminCLog(string Admin, string Action, string Player)
	{
	}
}
