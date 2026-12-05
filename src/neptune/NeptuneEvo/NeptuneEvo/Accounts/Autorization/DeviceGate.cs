using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts.Autorization.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class DeviceGate
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.DeviceGate");

	private static Task ReportOnMainAsync(ExtPlayer player, string trigger)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			DeviceTrigger.Report(player, trigger);
		}, "ReportOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\DeviceGate.cs", 23);
	}

	public static async Task<(bool ok, PostAuthGate gate, string? reason)> EvaluatePostAuthAsync(ExtPlayer player, SessionData sessionData, global::Database.Accounts account)
	{
		try
		{
			if (!DeviceIdentity.IsDeviceLockEnabled())
			{
				return (ok: true, gate: PostAuthGate.None, reason: null);
			}
			if (sessionData == null || account == null)
			{
				return (ok: true, gate: PostAuthGate.None, reason: null);
			}
			(bool, PostAuthGate None, string?) result;
			if (sessionData.TotpVerifiedThisLogin)
			{
				await using (ServerBD dbTotp = ServerDb.OpenMain())
				{
					long totpAccountId = account.Id;
					EnsureEnrollUid(sessionData);
					List<AccountDevices> list = await LinqToDBAsyncCompatibility.ToListAsync(dbTotp.AccountDevices.Where((AccountDevices d) => d.AccountId == totpAccountId));
					AccountDevices accountDevices = FindUidMatch(list, sessionData);
					if (list.Count == 0)
					{
						await EnrollTrustedAsync(dbTotp, sessionData, totpAccountId);
					}
					else if (accountDevices == null)
					{
						await InsertPendingAsync(dbTotp, sessionData, totpAccountId);
						await TrustDeviceAsync(dbTotp, totpAccountId, sessionData.DeviceUid ?? "", sessionData);
					}
					else
					{
						await TrustDeviceAsync(dbTotp, totpAccountId, sessionData.DeviceUid ?? "", sessionData);
					}
					sessionData.DeviceTrusted = true;
					result = (true, None: PostAuthGate.None, null);
				}
				return result;
			}
			if (!sessionData.DeviceReceived || !DeviceIdentity.ValidateUid(sessionData.DeviceUid))
			{
				await ReportOnMainAsync(player, "DEVICE_ID_MISSING");
				if (DeviceIdentity.IsDeviceLockHard())
				{
					return (ok: false, gate: PostAuthGate.None, reason: "missing");
				}
				return (ok: true, gate: PostAuthGate.None, reason: null);
			}
			await using (ServerBD db = ServerDb.OpenMain())
			{
				EnsureEnrollUid(sessionData);
				long accountId = account.Id;
				if (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && DeviceIdentity.IsSignedUid(sessionData.DeviceUid))
				{
					await DeviceIdentity.MigrateLegacyUidAsync(db, accountId, sessionData.DeviceUid, sessionData.DeviceUidLegacy);
				}
				foreach (Banneds b in await LinqToDBAsyncCompatibility.ToListAsync(db.Banned.Where((Banneds banneds) => banneds.Until > ServerTime.NowMsk && banneds.Ishard > 0 && ((banneds.DeviceUid ?? "") == sessionData.DeviceUid || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && (banneds.DeviceUid ?? "") == sessionData.DeviceUidLegacy) || (!string.IsNullOrEmpty(sessionData.FpHash) && (banneds.FpHash ?? "") == sessionData.FpHash)))))
				{
					if (!DeviceIdentity.IsHardBanLinkedToSession(b.DeviceUid, b.FpHash, b.Hwid, b.Socialclub, sessionData))
					{
						continue;
					}
					await ReportOnMainAsync(player, "DEVICE_BAN_LINK");
					if (!DeviceIdentity.IsDeviceLockHard())
					{
						continue;
					}
					Banneds banCopy = b;
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (player != null && player.IsSessionData())
							{
								player.setHardBan(banCopy);
							}
						}
						catch
						{
						}
					}, "EvaluatePostAuthAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\DeviceGate.cs", 94);
					result = (false, None: PostAuthGate.None, "banned_device");
					goto end_IL_0712;
				}
				AccountDevices match;
				if (account.DeviceLock && DeviceIdentity.IsDeviceLockHard())
				{
					string text = account.DeviceLockReason ?? "";
					if (text.IndexOf("ban", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						await ReportOnMainAsync(player, "DEVICE_LOCKED(" + text + ")");
						result = (false, None: PostAuthGate.None, "locked");
					}
					else
					{
						await ReportOnMainAsync(player, "DEVICE_LOCKED(" + text + ")");
						result = (false, None: PostAuthGate.EmailCode, "locked");
					}
				}
				else
				{
					List<AccountDevices> devices = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId));
					if (devices.Count == 0)
					{
						if (await ShouldTrustFirstDeviceAsync(db, accountId, sessionData))
						{
							await EnrollTrustedAsync(db, sessionData, accountId);
							await ReportOnMainAsync(player, "DEVICE_ENROLL");
							sessionData.DeviceTrusted = true;
							result = (true, None: PostAuthGate.None, null);
						}
						else
						{
							await InsertPendingAsync(db, sessionData, accountId);
							await ReportOnMainAsync(player, "DEVICE_ENROLL_PENDING");
							if (DeviceIdentity.IsDeviceLockHard())
							{
								await SetDeviceLockAsync(db, accountId, "First device mismatch with login history");
								result = (false, None: PostAuthGate.EmailCode, "unknown");
							}
							else
							{
								result = (true, None: PostAuthGate.None, null);
							}
						}
					}
					else
					{
						match = FindUidMatch(devices, sessionData);
						if (match != null && match.Pending && !match.Trusted)
						{
							AccountDevices accountDevices2 = await TryRecoverByFpHwidAsync(db, accountId, sessionData, devices, match);
							if (accountDevices2 != null)
							{
								match = accountDevices2;
								devices = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId));
								match = FindUidMatch(devices, sessionData) ?? match;
							}
						}
						if (match == null)
						{
							if (await TryRecoverByFpHwidAsync(db, accountId, sessionData, devices, null) != null)
							{
								sessionData.DeviceTrusted = true;
								result = (true, None: PostAuthGate.None, null);
							}
							else
							{
								await ReportOnMainAsync(player, "DEVICE_UNKNOWN");
								await InsertPendingAsync(db, sessionData, accountId);
								if (DeviceIdentity.IsDeviceLockHard())
								{
									await SetDeviceLockAsync(db, accountId, "Unknown device");
									result = (false, None: PostAuthGate.EmailCode, "unknown");
								}
								else
								{
									result = (true, None: PostAuthGate.None, null);
								}
							}
						}
						else
						{
							if (!match.Pending || match.Trusted)
							{
								goto IL_17e0;
							}
							await ReportOnMainAsync(player, "DEVICE_PENDING");
							if (!DeviceIdentity.IsDeviceLockHard())
							{
								goto IL_17e0;
							}
							result = (false, None: PostAuthGate.EmailCode, "pending");
						}
					}
				}
				goto end_IL_0712;
				IL_17e0:
				if (!string.IsNullOrEmpty(match.HwidLast) && !string.Equals(match.HwidLast, sessionData.RealHWID, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(sessionData.RealHWID) && sessionData.RealHWID != "NONE")
				{
					await ReportOnMainAsync(player, "DEVICE_HWID_CHANGED(" + Truncate(match.HwidLast, 12) + "->" + Truncate(sessionData.RealHWID, 12) + ")");
					await db.AccountDevices.Where((AccountDevices d) => d.Id == match.Id).Set((AccountDevices d) => d.HwidSeenCount, match.HwidSeenCount + 1).Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
						.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
						.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
						.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
						.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
						.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
						.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
						.UpdateAsync();
					sessionData.DeviceHwidSoftWarnThisLogin = true;
					sessionData.DeviceTrusted = match.Trusted && !match.Pending;
					result = (true, None: PostAuthGate.None, null);
				}
				else
				{
					await db.AccountDevices.Where((AccountDevices d) => d.Id == match.Id).Set((AccountDevices d) => d.LastSeen, DateTime.Now).Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
						.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
						.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
						.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
						.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
						.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
						.UpdateAsync();
					sessionData.DeviceTrusted = match.Trusted && !match.Pending;
					result = (true, None: PostAuthGate.None, null);
				}
				end_IL_0712:;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"EvaluatePostAuthAsync Exception: {arg}");
			return (ok: false, gate: PostAuthGate.EmailCode, reason: "error");
		}
	}

	public static async Task<(bool allowed, string? reason)> EvaluateAsync(ExtPlayer player, SessionData sessionData, global::Database.Accounts account)
	{
		try
		{
			if (!DeviceIdentity.IsDeviceLockEnabled())
			{
				return (allowed: true, reason: null);
			}
			if (sessionData == null || account == null)
			{
				return (allowed: true, reason: null);
			}
			if (!sessionData.DeviceReceived || !DeviceIdentity.ValidateUid(sessionData.DeviceUid))
			{
				await ReportOnMainAsync(player, "DEVICE_ID_MISSING");
				if (DeviceIdentity.IsDeviceLockHard())
				{
					return (allowed: false, reason: "missing");
				}
				return (allowed: true, reason: null);
			}
			(bool allowed, string? reason) result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				EnsureEnrollUid(sessionData);
				long accountId = account.Id;
				if (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && DeviceIdentity.IsSignedUid(sessionData.DeviceUid))
				{
					await DeviceIdentity.MigrateLegacyUidAsync(db, accountId, sessionData.DeviceUid, sessionData.DeviceUidLegacy);
				}
				List<Banneds> list = await LinqToDBAsyncCompatibility.ToListAsync(db.Banned.Where((Banneds b) => b.Until > ServerTime.NowMsk && b.Ishard > 0 && ((b.DeviceUid ?? "") == sessionData.DeviceUid || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && (b.DeviceUid ?? "") == sessionData.DeviceUidLegacy) || (!string.IsNullOrEmpty(sessionData.FpHash) && (b.FpHash ?? "") == sessionData.FpHash))));
				Banneds bannedOnDevice = null;
				foreach (Banneds item in list)
				{
					if (DeviceIdentity.IsHardBanLinkedToSession(item.DeviceUid, item.FpHash, item.Hwid, item.Socialclub, sessionData))
					{
						bannedOnDevice = item;
						break;
					}
				}
				if (bannedOnDevice == null)
				{
					goto IL_07e2;
				}
				await ReportOnMainAsync(player, "DEVICE_BAN_LINK");
				if (!DeviceIdentity.IsDeviceLockHard())
				{
					goto IL_07e2;
				}
				Banneds banCopy = bannedOnDevice;
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (player != null && player.IsSessionData())
						{
							player.setHardBan(banCopy);
						}
					}
					catch
					{
					}
				}, "EvaluateAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Autorization\\DeviceGate.cs", 292);
				result = (allowed: false, reason: "banned_device");
				goto end_IL_021f;
				IL_07e2:
				AccountDevices match;
				if (account.DeviceLock && DeviceIdentity.IsDeviceLockHard())
				{
					await ReportOnMainAsync(player, "DEVICE_LOCKED(" + account.DeviceLockReason + ")");
					result = (allowed: false, reason: "locked");
				}
				else
				{
					List<AccountDevices> devices = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId));
					if (devices.Count == 0)
					{
						if (await ShouldTrustFirstDeviceAsync(db, accountId, sessionData))
						{
							await EnrollTrustedAsync(db, sessionData, accountId);
							await ReportOnMainAsync(player, "DEVICE_ENROLL");
							sessionData.DeviceTrusted = true;
							result = (allowed: true, reason: null);
						}
						else
						{
							await InsertPendingAsync(db, sessionData, accountId);
							await ReportOnMainAsync(player, "DEVICE_ENROLL_PENDING");
							if (DeviceIdentity.IsDeviceLockHard())
							{
								await SetDeviceLockAsync(db, accountId, "First device mismatch with login history");
								result = (allowed: false, reason: "unknown");
							}
							else
							{
								result = (allowed: true, reason: null);
							}
						}
					}
					else
					{
						match = FindUidMatch(devices, sessionData);
						if (match != null && match.Pending && !match.Trusted)
						{
							AccountDevices accountDevices = await TryRecoverByFpHwidAsync(db, accountId, sessionData, devices, match);
							if (accountDevices != null)
							{
								match = accountDevices;
								devices = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId));
								match = FindUidMatch(devices, sessionData) ?? match;
							}
						}
						if (match == null)
						{
							if (await TryRecoverByFpHwidAsync(db, accountId, sessionData, devices, null) != null)
							{
								sessionData.DeviceTrusted = true;
								result = (allowed: true, reason: null);
							}
							else
							{
								await ReportOnMainAsync(player, "DEVICE_UNKNOWN");
								await InsertPendingAsync(db, sessionData, accountId);
								if (DeviceIdentity.IsDeviceLockHard())
								{
									await SetDeviceLockAsync(db, accountId, "Unknown device");
									result = (allowed: false, reason: "unknown");
								}
								else
								{
									result = (allowed: true, reason: null);
								}
							}
						}
						else
						{
							if (!match.Pending || match.Trusted)
							{
								goto IL_11d8;
							}
							await ReportOnMainAsync(player, "DEVICE_PENDING");
							if (!DeviceIdentity.IsDeviceLockHard())
							{
								goto IL_11d8;
							}
							result = (allowed: false, reason: "pending");
						}
					}
				}
				goto end_IL_021f;
				IL_11d8:
				if (!string.IsNullOrEmpty(match.HwidLast) && !string.Equals(match.HwidLast, sessionData.RealHWID, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(sessionData.RealHWID) && sessionData.RealHWID != "NONE")
				{
					await ReportOnMainAsync(player, "DEVICE_HWID_CHANGED(" + Truncate(match.HwidLast, 12) + "->" + Truncate(sessionData.RealHWID, 12) + ")");
					await db.AccountDevices.Where((AccountDevices d) => d.Id == match.Id).Set((AccountDevices d) => d.HwidSeenCount, match.HwidSeenCount + 1).Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
						.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
						.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
						.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
						.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
						.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
						.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
						.UpdateAsync();
					sessionData.DeviceHwidSoftWarnThisLogin = true;
					sessionData.DeviceTrusted = match.Trusted && !match.Pending;
					result = (allowed: true, reason: null);
				}
				else
				{
					await db.AccountDevices.Where((AccountDevices d) => d.Id == match.Id).Set((AccountDevices d) => d.LastSeen, DateTime.Now).Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
						.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
						.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
						.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
						.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
						.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
						.UpdateAsync();
					sessionData.DeviceTrusted = match.Trusted && !match.Pending;
					result = (allowed: true, reason: null);
				}
				end_IL_021f:;
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"EvaluateAsync Exception: {arg}");
			return (allowed: false, reason: "error");
		}
	}

	public static async Task<bool> IsTrustedForTotpSkipAsync(SessionData sessionData, global::Database.Accounts account)
	{
		if (sessionData == null || account == null || account.Id <= 0)
		{
			return false;
		}
		try
		{
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				List<AccountDevices> list = await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.AccountId == account.Id && d.Trusted));
				result = list.Count != 0 && (FindUidMatch(list, sessionData) != null || (FindFpHwidCandidate(list, sessionData)?.Trusted ?? false));
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"IsTrustedForTotpSkipAsync Exception: {arg}");
			return false;
		}
	}

	private static AccountDevices? FindUidMatch(List<AccountDevices> devices, SessionData sessionData)
	{
		return devices.FirstOrDefault((AccountDevices d) => string.Equals(d.DeviceUid, sessionData.DeviceUid, StringComparison.OrdinalIgnoreCase) || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && string.Equals(d.DeviceUid, sessionData.DeviceUidLegacy, StringComparison.OrdinalIgnoreCase)) || (!string.IsNullOrEmpty(d.DeviceUidLegacy) && string.Equals(d.DeviceUidLegacy, sessionData.DeviceUid, StringComparison.OrdinalIgnoreCase)));
	}

	private static AccountDevices? FindFpHwidCandidate(List<AccountDevices> devices, SessionData sessionData)
	{
		string fp = sessionData.FpHash ?? "";
		string hwid = sessionData.RealHWID ?? "";
		if (string.IsNullOrEmpty(fp) || string.IsNullOrEmpty(hwid) || hwid == "NONE")
		{
			return null;
		}
		List<AccountDevices> list = devices.Where((AccountDevices d) => string.Equals(d.FpHash ?? "", fp, StringComparison.OrdinalIgnoreCase) && string.Equals(d.HwidLast ?? "", hwid, StringComparison.OrdinalIgnoreCase)).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		return list.FirstOrDefault((AccountDevices d) => d.Trusted && !d.Pending) ?? list.FirstOrDefault((AccountDevices d) => d.Trusted) ?? list[0];
	}

	private static async Task<AccountDevices?> TryRecoverByFpHwidAsync(ServerBD db, long accountId, SessionData sessionData, List<AccountDevices> devices, AccountDevices? signedRow)
	{
		string fp = sessionData.FpHash ?? "";
		string hwid = sessionData.RealHWID ?? "";
		if (string.IsNullOrEmpty(fp) || string.IsNullOrEmpty(hwid) || hwid == "NONE")
		{
			return null;
		}
		AccountDevices accountDevices = devices.FirstOrDefault((AccountDevices d) => d.Trusted && string.Equals(d.FpHash ?? "", fp, StringComparison.OrdinalIgnoreCase) && string.Equals(d.HwidLast ?? "", hwid, StringComparison.OrdinalIgnoreCase));
		AccountDevices candidate = accountDevices ?? FindFpHwidCandidate(devices, sessionData);
		if (candidate == null)
		{
			return null;
		}
		if (!candidate.Trusted && !DeviceIdentity.IsLegacyUid(candidate.DeviceUid))
		{
			return null;
		}
		string signedUid = sessionData.DeviceUid ?? "";
		if (!DeviceIdentity.IsSignedUid(signedUid) && !DeviceIdentity.IsLegacyUid(signedUid))
		{
			return null;
		}
		AccountDevices rowSigned = signedRow ?? devices.FirstOrDefault((AccountDevices d) => string.Equals(d.DeviceUid, signedUid, StringComparison.OrdinalIgnoreCase));
		string legacyUid = sessionData.DeviceUidLegacy ?? "";
		if (string.IsNullOrEmpty(legacyUid) && DeviceIdentity.IsLegacyUid(candidate.DeviceUid))
		{
			legacyUid = candidate.DeviceUid;
		}
		if (string.IsNullOrEmpty(legacyUid) && DeviceIdentity.IsLegacyUid(candidate.DeviceUidLegacy))
		{
			legacyUid = candidate.DeviceUidLegacy;
		}
		if (rowSigned != null && candidate.Id != rowSigned.Id)
		{
			if (!string.IsNullOrEmpty(legacyUid) && DeviceIdentity.IsSignedUid(signedUid))
			{
				await DeviceIdentity.MigrateLegacyUidAsync(db, accountId, signedUid, legacyUid);
			}
			else
			{
				await db.AccountDevices.Where((AccountDevices d) => d.Id == candidate.Id).DeleteAsync();
				if (DeviceIdentity.IsLegacyUid(candidate.DeviceUid))
				{
					await db.Banned.Where((Banneds b) => (b.DeviceUid ?? "") == candidate.DeviceUid).Set((Banneds b) => b.DeviceUid, signedUid).UpdateAsync();
				}
			}
			await TouchAndTrustAsync(db, accountId, signedUid, sessionData, legacyUid);
			rowSigned.Trusted = true;
			rowSigned.Pending = false;
			return rowSigned;
		}
		if (rowSigned != null)
		{
			if (!rowSigned.Trusted && accountDevices == null && !DeviceIdentity.IsLegacyUid(legacyUid))
			{
				return null;
			}
			await TouchAndTrustAsync(db, accountId, signedUid, sessionData, legacyUid);
			rowSigned.Trusted = true;
			rowSigned.Pending = false;
			return rowSigned;
		}
		if (DeviceIdentity.IsSignedUid(signedUid) && DeviceIdentity.IsLegacyUid(legacyUid))
		{
			await DeviceIdentity.MigrateLegacyUidAsync(db, accountId, signedUid, legacyUid);
			await TouchAndTrustAsync(db, accountId, signedUid, sessionData, legacyUid);
			candidate.DeviceUid = signedUid;
			candidate.DeviceUidLegacy = legacyUid;
			candidate.Trusted = true;
			candidate.Pending = false;
			return candidate;
		}
		if (DeviceIdentity.IsSignedUid(signedUid) && !string.Equals(candidate.DeviceUid, signedUid, StringComparison.OrdinalIgnoreCase))
		{
			if (devices.Any((AccountDevices d) => string.Equals(d.DeviceUid, signedUid, StringComparison.OrdinalIgnoreCase)))
			{
				return null;
			}
			string oldUid = candidate.DeviceUid;
			string newLegacy;
			if (DeviceIdentity.IsLegacyUid(oldUid))
			{
				newLegacy = oldUid;
			}
			else
			{
				newLegacy = (string.IsNullOrEmpty(candidate.DeviceUidLegacy) ? null : candidate.DeviceUidLegacy);
			}
			await db.AccountDevices.Where((AccountDevices d) => d.Id == candidate.Id).Set((AccountDevices d) => d.DeviceUid, signedUid).Set((AccountDevices d) => d.DeviceUidLegacy, newLegacy)
				.Set((AccountDevices d) => d.Trusted, value: true)
				.Set((AccountDevices d) => d.Pending, value: false)
				.Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
				.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
				.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
				.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
				.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
				.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
				.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
				.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
				.UpdateAsync();
			if (DeviceIdentity.IsLegacyUid(oldUid))
			{
				await db.Banned.Where((Banneds b) => (b.DeviceUid ?? "") == oldUid).Set((Banneds b) => b.DeviceUid, signedUid).UpdateAsync();
			}
			await ClearDeviceLockAsync(db, accountId);
			candidate.DeviceUid = signedUid;
			candidate.DeviceUidLegacy = newLegacy;
			candidate.Trusted = true;
			candidate.Pending = false;
			return candidate;
		}
		if (!candidate.Trusted)
		{
			return null;
		}
		await TouchAndTrustAsync(db, accountId, candidate.DeviceUid, sessionData, candidate.DeviceUidLegacy);
		return candidate;
	}

	private static async Task TouchAndTrustAsync(ServerBD db, long accountId, string deviceUid, SessionData sessionData, string legacyUid)
	{
		IQueryable<AccountDevices> source = db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && d.DeviceUid == deviceUid);
		if (string.IsNullOrEmpty(legacyUid) || !DeviceIdentity.IsLegacyUid(legacyUid))
		{
			await source.Set((AccountDevices d) => d.Trusted, value: true).Set((AccountDevices d) => d.Pending, value: false).Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
				.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
				.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
				.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
				.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
				.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
				.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
				.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
				.UpdateAsync();
		}
		else
		{
			await source.Set((AccountDevices d) => d.Trusted, value: true).Set((AccountDevices d) => d.Pending, value: false).Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
				.Set((AccountDevices d) => d.DeviceUidLegacy, legacyUid)
				.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
				.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
				.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
				.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
				.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
				.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
				.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
				.UpdateAsync();
		}
		await ClearDeviceLockAsync(db, accountId);
	}

	private static void EnsureEnrollUid(SessionData sessionData)
	{
		if (sessionData != null && DeviceIdentity.IsLegacyUid(sessionData.DeviceUid) && DeviceIdentity.IsSignedUid(sessionData.DeviceIssuedUid))
		{
			if (string.IsNullOrEmpty(sessionData.DeviceUidLegacy))
			{
				sessionData.DeviceUidLegacy = sessionData.DeviceUid;
			}
			sessionData.DeviceUid = sessionData.DeviceIssuedUid;
		}
	}

	private static async Task<bool> ShouldTrustFirstDeviceAsync(ServerBD db, long accountId, SessionData sessionData)
	{
		List<AccountLoginHistories> list = await LinqToDBAsyncCompatibility.ToListAsync((from h in db.AccountLoginHistory
			where h.AccountId == accountId
			orderby h.Id descending
			select h).Take(50));
		if (list.Count == 0)
		{
			return true;
		}
		string hwid = sessionData.RealHWID ?? "";
		string fp = sessionData.FpHash ?? "";
		if (string.IsNullOrEmpty(hwid) || hwid == "NONE")
		{
			return false;
		}
		if (!list.Any((AccountLoginHistories h) => string.Equals(h.Hwid, hwid, StringComparison.OrdinalIgnoreCase) || string.Equals(h.SerialLive, hwid, StringComparison.OrdinalIgnoreCase)))
		{
			return false;
		}
		if (!list.Any((AccountLoginHistories h) => !string.IsNullOrEmpty(h.FpHash)))
		{
			return true;
		}
		if (string.IsNullOrEmpty(fp))
		{
			return false;
		}
		return list.Any((AccountLoginHistories h) => string.Equals(h.FpHash ?? "", fp, StringComparison.OrdinalIgnoreCase));
	}

	public static async Task EnrollTrustedAsync(ServerBD db, SessionData sessionData, long accountId)
	{
		EnsureEnrollUid(sessionData);
		DateTime now = DateTime.Now;
		await db.InsertAsync(new AccountDevices
		{
			AccountId = accountId,
			DeviceUid = (sessionData.DeviceUid ?? ""),
			DeviceUidLegacy = (string.IsNullOrEmpty(sessionData.DeviceUidLegacy) ? null : sessionData.DeviceUidLegacy),
			FpHash = (sessionData.FpHash ?? ""),
			FpEnvHash = (sessionData.FpEnvHash ?? ""),
			HwidLast = (sessionData.RealHWID ?? ""),
			IpLast = (sessionData.Address ?? ""),
			ScIdLast = (sessionData.RealSocialClub ?? ""),
			ScNameLast = (sessionData.SocialClubName ?? ""),
			FirstSeen = now,
			LastSeen = now,
			HwidSeenCount = 1,
			Trusted = true,
			Pending = false,
			UnlockHash = null
		});
	}

	private static async Task InsertPendingAsync(ServerBD db, SessionData sessionData, long accountId)
	{
		EnsureEnrollUid(sessionData);
		DateTime now = DateTime.Now;
		if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == accountId && d.DeviceUid == sessionData.DeviceUid)))
		{
			await db.InsertAsync(new AccountDevices
			{
				AccountId = accountId,
				DeviceUid = (sessionData.DeviceUid ?? ""),
				DeviceUidLegacy = (string.IsNullOrEmpty(sessionData.DeviceUidLegacy) ? null : sessionData.DeviceUidLegacy),
				FpHash = (sessionData.FpHash ?? ""),
				FpEnvHash = (sessionData.FpEnvHash ?? ""),
				HwidLast = (sessionData.RealHWID ?? ""),
				IpLast = (sessionData.Address ?? ""),
				ScIdLast = (sessionData.RealSocialClub ?? ""),
				ScNameLast = (sessionData.SocialClubName ?? ""),
				FirstSeen = now,
				LastSeen = now,
				HwidSeenCount = 1,
				Trusted = false,
				Pending = true,
				UnlockHash = null
			});
		}
	}

	public static async Task SetDeviceLockAsync(ServerBD db, long accountId, string reason)
	{
		await db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Set((global::Database.Accounts a) => a.DeviceLock, value: true).Set((global::Database.Accounts a) => a.DeviceLockAt, DateTime.Now)
			.Set((global::Database.Accounts a) => a.DeviceLockReason, Truncate(reason, 190))
			.UpdateAsync();
	}

	public static async Task ClearDeviceLockAsync(ServerBD db, long accountId)
	{
		await db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Set((global::Database.Accounts a) => a.DeviceLock, value: false).Set((Expression<Func<global::Database.Accounts, DateTime?>>)((global::Database.Accounts a) => a.DeviceLockAt), (DateTime?)null)
			.Set((Expression<Func<global::Database.Accounts, string>>)((global::Database.Accounts a) => a.DeviceLockReason), (string)null)
			.UpdateAsync();
	}

	public static async Task TrustDeviceAsync(ServerBD db, long accountId, string deviceUid, SessionData? sessionData = null)
	{
		IQueryable<AccountDevices> source = db.AccountDevices.Where((AccountDevices d) => d.AccountId == accountId && d.DeviceUid == deviceUid);
		if (sessionData == null)
		{
			await source.Set((AccountDevices d) => d.Trusted, value: true).Set((AccountDevices d) => d.Pending, value: false).Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
				.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
				.UpdateAsync();
		}
		else
		{
			await source.Set((AccountDevices d) => d.Trusted, value: true).Set((AccountDevices d) => d.Pending, value: false).Set((Expression<Func<AccountDevices, string>>)((AccountDevices d) => d.UnlockHash), (string)null)
				.Set((AccountDevices d) => d.LastSeen, DateTime.Now)
				.Set((AccountDevices d) => d.IpLast, sessionData.Address ?? "")
				.Set((AccountDevices d) => d.HwidLast, sessionData.RealHWID ?? "")
				.Set((AccountDevices d) => d.FpHash, sessionData.FpHash ?? "")
				.Set((AccountDevices d) => d.FpEnvHash, sessionData.FpEnvHash ?? "")
				.Set((AccountDevices d) => d.ScIdLast, sessionData.RealSocialClub ?? "")
				.Set((AccountDevices d) => d.ScNameLast, sessionData.SocialClubName ?? "")
				.UpdateAsync();
		}
		await ClearDeviceLockAsync(db, accountId);
	}

	private static string Truncate(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Length > max)
		{
			return s.Substring(0, max);
		}
		return s;
	}

	public static async Task<(bool ok, string message)> AdminUnlockAsync(string login, string? deviceUid = null)
	{
		try
		{
			if (string.IsNullOrEmpty(login))
			{
				return (ok: false, message: "empty login");
			}
			login = login.ToLower();
			await IdentityClient.EnsureHealthyCachedAsync();
			if (!IdentityClient.IsAvailable)
			{
				return (ok: false, message: "identity unavailable");
			}
			long num = (await IdentityClient.LookupAccountAsync(login))?.AccountId ?? 0;
			if (num <= 0)
			{
				return (ok: false, message: "account not found");
			}
			(bool ok, string message) result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				global::Database.Accounts account = await LocalAccountLink.FindByTraceIdAsync(db, num);
				if (account == null)
				{
					result = (ok: false, message: "account not found");
				}
				else if (!string.IsNullOrEmpty(deviceUid))
				{
					if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.AccountDevices, (AccountDevices d) => d.AccountId == account.Id && d.DeviceUid == deviceUid)))
					{
						result = (ok: false, message: "device not found");
					}
					else
					{
						await TrustDeviceAsync(db, account.Id, deviceUid);
						result = (ok: true, message: "device " + deviceUid + " trusted, lock cleared");
					}
				}
				else
				{
					AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from d in db.AccountDevices
						where d.AccountId == account.Id && d.Pending
						orderby d.LastSeen descending
						select d);
					if (accountDevices == null)
					{
						await ClearDeviceLockAsync(db, account.Id);
					}
					else
					{
						await TrustDeviceAsync(db, account.Id, accountDevices.DeviceUid);
					}
					result = (ok: true, message: "device lock cleared");
				}
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write($"AdminUnlockAsync Exception: {ex}");
			return (ok: false, message: ex.Message);
		}
	}
}
