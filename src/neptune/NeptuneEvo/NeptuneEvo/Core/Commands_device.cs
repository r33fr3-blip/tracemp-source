using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Commands_device : Script
{
	private static readonly nLog Log = new nLog("Core.Commands_device");

	[Command("unlockdevice", GreedyArg = true)]
	public static void CMD_unlockdevice(ExtPlayer player, string login, string? deviceUid = null)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unlockdevice"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					var (ok, message) = await DeviceGate.AdminUnlockAsync(login, deviceUid);
					Trigger.SetMainTask(() =>
					{
						Notify.Send(player, (!ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, message, 5000);
					}, "CMD_unlockdevice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 36);
					if (ok)
					{
						long num = await AccountIds.ResolveByLoginAsync(login.ToLower()).ConfigureAwait(continueOnCapturedContext: false);
						GameLog.AccountLog((num > 0) ? new long?(num) : ((long?)null), "", "", "", string.Format("DEVICE_UNLOCK_ADMIN by {0} ({1}) duid={2}", player.Name, characterData.UUID, deviceUid ?? "pending"));
						Admin.AdminLog(characterData.AdminLVL, string.Format("{0} ({1}) unlockdevice {2} {3}", player.Name, player.Value, login, deviceUid ?? ""));
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_unlockdevice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 33) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Commands_device admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_unlockdevice Exception: {arg}");
		}
	}

	[Command("devices")]
	public static void CMD_devices(ExtPlayer player, string login)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "devices") && !string.IsNullOrEmpty(login) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 4;
				try
				{
					long num = await IdentityClient.ResolveAccountIdAsync(login.ToLower());
					if (num <= 0)
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден", 3000);
						}, "CMD_devices", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 75);
					}
					else
					{
						long accountId = await AccountIds.ResolveByIdentityAsync(num);
						if (accountId <= 0)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден", 3000);
							}, "CMD_devices", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 82);
						}
						else
						{
							await using ServerBD db = ServerDb.OpenMain();
							List<AccountDevices> devices = await LinqToDBAsyncCompatibility.ToListAsync((from d in db.AccountDevices
								where d.AccountId == accountId
								orderby d.LastSeen descending
								select d).Take(20));
							global::Database.Accounts account = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts, (global::Database.Accounts a) => a.Id == accountId);
							Trigger.SetMainTask(() =>
							{
								if (account == null)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден", 3000);
									return;
								}
								string arg3 = (account.DeviceLock ? ("LOCKED reason=" + (account.DeviceLockReason ?? "-")) : "unlocked");
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"{login}: {arg3}, devices={devices.Count}", 7000);
								foreach (AccountDevices item in devices)
								{
									int num2 = 0;
									if (!string.IsNullOrEmpty(item.FpHash))
									{
										num2++;
									}
									if (!string.IsNullOrEmpty(item.FpEnvHash))
									{
										num2++;
									}
									string text = (string.IsNullOrEmpty(item.DeviceUidLegacy) ? "-" : AccountLoginHistory.ToDisplayHwid(item.DeviceUidLegacy));
									string msg = $"{AccountLoginHistory.ToDisplayHwid(item.DeviceUid)} legacy={text} trusted={item.Trusted} pending={item.Pending} hwid={AccountLoginHistory.ToDisplayHwid(item.HwidLast)} fp={AccountLoginHistory.ToDisplayHwid(item.FpHash)} env={AccountLoginHistory.ToDisplayHwid(item.FpEnvHash)} last={item.LastSeen:dd.MM HH:mm}";
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, msg, 6000);
								}
							}, "CMD_devices", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 95);
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"CMD_devices async Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_devices", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 68) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Commands_device admit rejected");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_devices Exception: {arg}");
		}
	}

	[Command("links")]
	public static void CMD_links(ExtPlayer player, string login, int limit = 10)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "links") && !string.IsNullOrEmpty(login))
			{
				if (limit < 1)
				{
					limit = 10;
				}
				if (limit > 30)
				{
					limit = 30;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						long num = await IdentityClient.ResolveAccountIdAsync(login.ToLower());
						if (num <= 0)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден", 3000);
							}, "CMD_links", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 158);
						}
						else
						{
							long num2 = await AccountIds.ResolveByIdentityAsync(num);
							if (num2 <= 0)
							{
								Trigger.SetMainTask(() =>
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден", 3000);
								}, "CMD_links", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 165);
							}
							else
							{
								List<AccountLinkHit> hits = await AccountLinks.FindAsync(num2, limit);
								Trigger.SetMainTask(() =>
								{
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"links {login}: {hits.Count}", 5000);
									foreach (AccountLinkHit item in hits)
									{
										string text = (item.HardBanned ? " HARD BAN" : "");
										Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, string.Format("{0} score={1}{2} [{3}]", item.Login ?? item.AccountId.ToString(), item.Score, text, string.Join(",", item.Reasons)), 6000);
									}
								}, "CMD_links", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 171);
								Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) links {login}");
							}
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"CMD_links async Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_links", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 151) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Commands_device admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_links Exception: {arg}");
		}
	}

	[Command("devicebackfill")]
	public static void CMD_devicebackfill(ExtPlayer player, string dryArg = "")
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 9)
			{
				bool dryRun = string.Equals(dryArg, "dry", StringComparison.OrdinalIgnoreCase) || string.Equals(dryArg, "1", StringComparison.OrdinalIgnoreCase);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 3;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						HashSet<long> skipSet = new HashSet<long>(await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Select((AccountDevices d) => d.AccountId).Distinct()));
						var list = (from h in await LinqToDBAsyncCompatibility.ToListAsync(db.AccountLoginHistory.Where((AccountLoginHistories h) => h.DeviceUid != null && h.DeviceUid != ""))
							where !skipSet.Contains(h.AccountId)
							group h by new
							{
								AccountId = h.AccountId,
								DeviceUid = h.DeviceUid.Trim()
							}).ToList();
						int inserted = 0;
						int skippedAccounts = skipSet.Count;
						foreach (var item in list)
						{
							List<AccountLoginHistories> list2 = item.ToList();
							if (list2.Count != 0)
							{
								string hwidLast = list2.Select((AccountLoginHistories r) =>
								{
									string text;
									if (string.IsNullOrEmpty(r.Hwid))
									{
										text = r.SerialLive;
										if (text == null)
										{
											return "";
										}
									}
									else
									{
										text = r.Hwid;
									}
									return text;
								}).FirstOrDefault((string x) => !string.IsNullOrEmpty(x)) ?? "";
								string fpHash = list2.Select((AccountLoginHistories r) => r.FpHash ?? "").FirstOrDefault((string x) => !string.IsNullOrEmpty(x)) ?? "";
								string fpEnvHash = list2.Select((AccountLoginHistories r) => r.FpEnvHash ?? "").FirstOrDefault((string x) => !string.IsNullOrEmpty(x)) ?? "";
								string ipLast = (from r in list2
									orderby r.CreatedAt descending
									select r.Ip ?? "").FirstOrDefault() ?? "";
								string scIdLast = list2.Select((AccountLoginHistories r) => r.ScIdLive ?? "").FirstOrDefault((string x) => !string.IsNullOrEmpty(x)) ?? "";
								string scNameLast = list2.Select((AccountLoginHistories r) => r.ScNameLive ?? "").FirstOrDefault((string x) => !string.IsNullOrEmpty(x)) ?? "";
								DateTime firstSeen = list2.Min((AccountLoginHistories r) => r.CreatedAt);
								DateTime lastSeen = list2.Max((AccountLoginHistories r) => r.CreatedAt);
								int count = list2.Count;
								if (dryRun)
								{
									inserted++;
								}
								else
								{
									await db.InsertAsync(new AccountDevices
									{
										AccountId = item.Key.AccountId,
										DeviceUid = item.Key.DeviceUid,
										DeviceUidLegacy = null,
										FpHash = fpHash,
										FpEnvHash = fpEnvHash,
										HwidLast = hwidLast,
										IpLast = ipLast,
										ScIdLast = scIdLast,
										ScNameLast = scNameLast,
										FirstSeen = firstSeen,
										LastSeen = lastSeen,
										HwidSeenCount = count,
										Trusted = true,
										Pending = false,
										UnlockHash = null
									});
									inserted++;
								}
							}
						}
						string summary = (dryRun ? $"devicebackfill DRY: would insert {inserted} rows, skip {skippedAccounts} accounts with devices" : $"devicebackfill: inserted {inserted} rows, skip {skippedAccounts} accounts with devices");
						GameLog.AccountLog(null, "", "", "", summary);
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, summary, 10000);
						}, "CMD_devicebackfill", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 284);
					}
					catch (Exception arg2)
					{
						Log.Write($"CMD_devicebackfill async Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_devicebackfill", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands_device.cs", 212) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Commands_device admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_devicebackfill Exception: {arg}");
		}
	}
}
