using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Redage.SDK;

namespace NeptuneEvo.Identity;

public static class IdentityCache
{
	private static readonly BoundedTtlCache<long, IdentityAccountSnapshot> ById = new BoundedTtlCache<long, IdentityAccountSnapshot>(8192);

	private static readonly BoundedTtlCache<string, long> LoginToId = new BoundedTtlCache<string, long>(8192, StringComparer.OrdinalIgnoreCase);

	private static readonly ConcurrentDictionary<string, Lazy<Task<IdentityAccountSnapshot?>>> InflightId = new ConcurrentDictionary<string, Lazy<Task<IdentityAccountSnapshot>>>(StringComparer.Ordinal);

	private static readonly ConcurrentDictionary<string, Lazy<Task<IdentityAccountSnapshot?>>> InflightLogin = new ConcurrentDictionary<string, Lazy<Task<IdentityAccountSnapshot>>>(StringComparer.OrdinalIgnoreCase);

	private static TimeSpan SnapshotTtl => TimeSpan.FromSeconds((double)Math.Max(5, IdentityClient.Settings.CacheSnapshotSeconds));

	private static TimeSpan LoginTtl => TimeSpan.FromSeconds((double)Math.Max(30, IdentityClient.Settings.CacheLoginSeconds));

	public static void Put(IdentityAccountSnapshot snap)
	{
		if (snap != null && snap.AccountId > 0 && !string.IsNullOrEmpty(snap.Login))
		{
			ById.Put(snap.AccountId, snap, SnapshotTtl);
			LoginToId.Put(snap.Login.Trim().ToLowerInvariant(), snap.AccountId, LoginTtl);
		}
	}

	public static void InvalidateAccount(long accountId)
	{
		if (accountId > 0 && ById.TryRemove(accountId, out IdentityAccountSnapshot value) && value != null && !string.IsNullOrEmpty(value.Login))
		{
			LoginToId.RemoveIfValue(value.Login.Trim().ToLowerInvariant(), accountId);
		}
	}

	public static void InvalidateLogin(string? loginOrEmail)
	{
		if (!string.IsNullOrWhiteSpace(loginOrEmail))
		{
			string key = loginOrEmail.Trim().ToLowerInvariant();
			if (LoginToId.TryRemove(key, out var value))
			{
				ById.TryRemove(value, out IdentityAccountSnapshot _);
			}
		}
	}

	public static bool TryGetById(long accountId, out IdentityAccountSnapshot? snap)
	{
		snap = null;
		if (accountId <= 0)
		{
			return false;
		}
		if (!ById.TryGet(accountId, out IdentityAccountSnapshot value))
		{
			IdentityMetrics.BumpCacheMiss();
			return false;
		}
		IdentityMetrics.BumpCacheHit();
		snap = value;
		return true;
	}

	public static bool TryGetAccountIdByLogin(string loginOrEmail, out long accountId)
	{
		accountId = 0L;
		if (string.IsNullOrWhiteSpace(loginOrEmail))
		{
			return false;
		}
		string key = loginOrEmail.Trim().ToLowerInvariant();
		if (!LoginToId.TryGet(key, out var value))
		{
			IdentityMetrics.BumpCacheMiss();
			return false;
		}
		IdentityMetrics.BumpCacheHit();
		accountId = value;
		return accountId > 0;
	}

	public static Task<IdentityAccountSnapshot?> GetOrLoadByIdAsync(long accountId, Func<Task<IdentityAccountSnapshot?>> loader, bool forceFresh)
	{
		if (accountId <= 0)
		{
			return Task.FromResult<IdentityAccountSnapshot>(null);
		}
		if (!forceFresh && TryGetById(accountId, out IdentityAccountSnapshot snap))
		{
			return Task.FromResult(snap);
		}
		string key = "id:" + accountId;
		return AwaitInflight(InflightId.GetOrAdd(key, (string _) => new Lazy<Task<IdentityAccountSnapshot>>(() => LoadAndCacheAsync(loader), LazyThreadSafetyMode.ExecutionAndPublication)), InflightId, key);
	}

	public static Task<IdentityAccountSnapshot?> GetOrLoadByLoginAsync(string loginOrEmail, Func<Task<IdentityAccountSnapshot?>> loader, bool forceFresh)
	{
		if (string.IsNullOrWhiteSpace(loginOrEmail))
		{
			return Task.FromResult<IdentityAccountSnapshot>(null);
		}
		string text = loginOrEmail.Trim().ToLowerInvariant();
		if (!forceFresh && TryGetAccountIdByLogin(text, out var accountId) && TryGetById(accountId, out IdentityAccountSnapshot snap))
		{
			return Task.FromResult(snap);
		}
		string key = "login:" + text;
		return AwaitInflight(InflightLogin.GetOrAdd(key, (string _) => new Lazy<Task<IdentityAccountSnapshot>>(() => LoadAndCacheAsync(loader), LazyThreadSafetyMode.ExecutionAndPublication)), InflightLogin, key);
	}

	private static async Task<IdentityAccountSnapshot?> LoadAndCacheAsync(Func<Task<IdentityAccountSnapshot?>> loader)
	{
		IdentityAccountSnapshot identityAccountSnapshot = await loader().ConfigureAwait(continueOnCapturedContext: false);
		if (identityAccountSnapshot != null)
		{
			Put(identityAccountSnapshot);
		}
		return identityAccountSnapshot;
	}

	private static async Task<IdentityAccountSnapshot?> AwaitInflight(Lazy<Task<IdentityAccountSnapshot?>> lazy, ConcurrentDictionary<string, Lazy<Task<IdentityAccountSnapshot?>>> map, string key)
	{
		try
		{
			return await lazy.Value.ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			((ICollection<KeyValuePair<string, Lazy<Task<IdentityAccountSnapshot>>>>)map).Remove(new KeyValuePair<string, Lazy<Task<IdentityAccountSnapshot>>>(key, lazy));
		}
	}
}
