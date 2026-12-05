using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace NeptuneEvo.Identity;

public static class IdentityMetrics
{
	private sealed class EndpointCounters
	{
		public long Calls;

		public long Ok;

		public long Status4xx;

		public long Status429;

		public long Status5xx;

		public long Timeouts;
	}

	public static long HealthFailures;

	public static long AuthFailures;

	public static long CacheHits;

	public static long CacheMisses;

	public static long CircuitOpens;

	private static readonly ConcurrentDictionary<string, EndpointCounters> Endpoints = new ConcurrentDictionary<string, EndpointCounters>(StringComparer.Ordinal);

	private const int LatencyCap = 256;

	private static readonly long[] LatencyRing = new long[256];

	private static int _latencyWrite;

	private static int _latencyCount;

	public static void BumpHealthFailure()
	{
		Interlocked.Increment(ref HealthFailures);
	}

	public static void BumpAuthFailure()
	{
		Interlocked.Increment(ref AuthFailures);
	}

	public static void BumpCacheHit()
	{
		Interlocked.Increment(ref CacheHits);
	}

	public static void BumpCacheMiss()
	{
		Interlocked.Increment(ref CacheMisses);
	}

	public static void BumpCircuitOpen()
	{
		Interlocked.Increment(ref CircuitOpens);
	}

	public static void RecordCall(string endpoint, int statusCode, long elapsedMs, bool timeout)
	{
		string key = NormalizeEndpoint(endpoint);
		EndpointCounters orAdd = Endpoints.GetOrAdd(key, (string _) => new EndpointCounters());
		Interlocked.Increment(ref orAdd.Calls);
		if (timeout)
		{
			Interlocked.Increment(ref orAdd.Timeouts);
		}
		else if (statusCode >= 200 && statusCode < 300)
		{
			Interlocked.Increment(ref orAdd.Ok);
		}
		else if (statusCode == 429)
		{
			Interlocked.Increment(ref orAdd.Status429);
		}
		else if (statusCode >= 500)
		{
			Interlocked.Increment(ref orAdd.Status5xx);
		}
		else if (statusCode >= 400)
		{
			Interlocked.Increment(ref orAdd.Status4xx);
		}
		if (elapsedMs < 0)
		{
			elapsedMs = 0L;
		}
		int num = Interlocked.Increment(ref _latencyWrite) - 1;
		LatencyRing[num & 0xFF] = elapsedMs;
		int num2 = Volatile.Read(in _latencyCount);
		if (num2 < 256)
		{
			Interlocked.CompareExchange(ref _latencyCount, Math.Min(256, num2 + 1), num2);
		}
	}

	public static string FormatReport()
	{
		StringBuilder stringBuilder = new StringBuilder(1024);
		stringBuilder.AppendLine($"Identity metrics IsAvailable={IdentityClient.IsAvailable} breaker={IdentityClient.BreakerState}");
		stringBuilder.AppendLine($"healthFail={HealthFailures} authFail={AuthFailures} circuitOpens={CircuitOpens}");
		stringBuilder.AppendLine($"cache hits={CacheHits} miss={CacheMisses}");
		var (num, num2) = LatencyPercentiles();
		stringBuilder.AppendLine($"latencyMs p50={num} p95={num2} samples={Volatile.Read(in _latencyCount)}");
		foreach (KeyValuePair<string, EndpointCounters> endpoint in Endpoints)
		{
			EndpointCounters value = endpoint.Value;
			stringBuilder.AppendLine($"  {endpoint.Key}: calls={value.Calls} ok={value.Ok} 4xx={value.Status4xx} 429={value.Status429} 5xx={value.Status5xx} timeout={value.Timeouts}");
		}
		return stringBuilder.ToString().TrimEnd();
	}

	private static (long p50, long p95) LatencyPercentiles()
	{
		int num = Volatile.Read(in _latencyCount);
		if (num <= 0)
		{
			return (p50: 0L, p95: 0L);
		}
		long[] array = new long[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = LatencyRing[i];
		}
		Array.Sort(array);
		return (p50: array[(num - 1) / 2], p95: array[Math.Min(num - 1, (int)((double)(num - 1) * 0.95))]);
	}

	private static string NormalizeEndpoint(string endpoint)
	{
		if (string.IsNullOrEmpty(endpoint))
		{
			return "/";
		}
		int num = endpoint.IndexOf('?', StringComparison.Ordinal);
		if (num >= 0)
		{
			endpoint = endpoint.Substring(0, num);
		}
		if (endpoint.StartsWith("/game/v1/accounts/", StringComparison.Ordinal) && endpoint.Length > "/game/v1/accounts/".Length && char.IsDigit(endpoint["/game/v1/accounts/".Length]))
		{
			return "/game/v1/accounts/{id}";
		}
		return endpoint;
	}
}
