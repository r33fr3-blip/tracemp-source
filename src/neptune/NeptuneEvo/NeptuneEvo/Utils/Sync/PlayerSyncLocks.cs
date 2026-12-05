using System;
using System.Globalization;
using Redage.SDK;

namespace NeptuneEvo.Utils.Sync;

public static class PlayerSyncLocks
{
	private static readonly SyncKeyedGate Gates = new SyncKeyedGate();

	private static string Key(string domain, int id)
	{
		return domain + ":" + id.ToString(CultureInfo.InvariantCulture);
	}

	private static string AccountKey(string login)
	{
		return "account:" + (login ?? "").ToLowerInvariant();
	}

	public static IDisposable AcquirePlayerRemoteLock(int id)
	{
		return Gates.Acquire(Key("remote", id));
	}

	public static IDisposable AcquireCharacterLock(int id)
	{
		return Gates.Acquire(Key("character", id));
	}

	public static IDisposable AcquireAccountLock(string login)
	{
		return Gates.Acquire(AccountKey(login));
	}

	public static IDisposable AcquireDailyLimitLock(int id)
	{
		return Gates.Acquire(Key("daily", id));
	}

	public static void ClearPlayerRemote(int id)
	{
		Gates.TryRetire(Key("remote", id));
	}

	public static void ClearCharacter(int id)
	{
		Gates.TryRetire(Key("character", id));
	}

	public static void ClearAccount(string login)
	{
		Gates.TryRetire(AccountKey(login));
	}

	public static void ClearDailyLimit(int id)
	{
		Gates.TryRetire(Key("daily", id));
	}
}
