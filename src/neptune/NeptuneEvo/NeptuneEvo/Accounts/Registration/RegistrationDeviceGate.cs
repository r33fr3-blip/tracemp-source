using System;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Accounts.Registration;

public static class RegistrationDeviceGate
{
	public enum MatchKind
	{
		None,
		DeviceUid,
		Fingerprint
	}

	public static async Task<(AccountDevices? Device, MatchKind Kind)> FindBlockingDeviceAsync(ServerBD db, SessionData sessionData)
	{
		if (db == null || sessionData == null)
		{
			return (Device: null, Kind: MatchKind.None);
		}
		if (!DeviceIdentity.IsDeviceLockEnabled() || !sessionData.DeviceReceived || !DeviceIdentity.ValidateUid(sessionData.DeviceUid))
		{
			return (Device: null, Kind: MatchKind.None);
		}
		AccountDevices accountDevices = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.AccountDevices.Where((AccountDevices d) => d.DeviceUid == sessionData.DeviceUid || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && d.DeviceUid == sessionData.DeviceUidLegacy) || (!string.IsNullOrEmpty(sessionData.DeviceUidLegacy) && d.DeviceUidLegacy == sessionData.DeviceUidLegacy)));
		if (accountDevices != null)
		{
			return (Device: accountDevices, Kind: MatchKind.DeviceUid);
		}
		if (string.IsNullOrEmpty(sessionData.FpHash))
		{
			return (Device: null, Kind: MatchKind.None);
		}
		AccountDevices accountDevices2 = (await LinqToDBAsyncCompatibility.ToListAsync(db.AccountDevices.Where((AccountDevices d) => d.Trusted && d.FpHash == sessionData.FpHash).Take(10))).FirstOrDefault((AccountDevices d) => (!string.IsNullOrEmpty(d.HwidLast) && string.Equals(d.HwidLast, sessionData.RealHWID, StringComparison.OrdinalIgnoreCase)) || (!string.IsNullOrEmpty(d.ScIdLast) && string.Equals(d.ScIdLast, sessionData.RealSocialClub, StringComparison.Ordinal)));
		if (accountDevices2 != null)
		{
			return (Device: accountDevices2, Kind: MatchKind.Fingerprint);
		}
		return (Device: null, Kind: MatchKind.None);
	}
}
