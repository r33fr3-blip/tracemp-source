using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;

namespace NeptuneEvo.Utils.Analytics;

public static class TraceHttp
{
	private static readonly SocketsHttpHandler SharedHandler = new SocketsHttpHandler
	{
		PooledConnectionLifetime = TimeSpan.FromMinutes(5.0),
		PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2.0),
		MaxConnectionsPerServer = 20,
		AllowAutoRedirect = true,
		UseCookies = false
	};

	public static HttpClient CreateIdentityClient()
	{
		return new HttpClient(new SocketsHttpHandler
		{
			PooledConnectionLifetime = TimeSpan.FromMinutes(5.0),
			PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2.0),
			MaxConnectionsPerServer = 32,
			ConnectTimeout = TimeSpan.FromSeconds(4.0),
			AllowAutoRedirect = false,
			UseCookies = false
		})
		{
			Timeout = Timeout.InfiniteTimeSpan
		};
	}

	public static HttpClient CreateTelemetryClient()
	{
		return new HttpClient(new SocketsHttpHandler
		{
			PooledConnectionLifetime = TimeSpan.FromMinutes(2.0),
			PooledConnectionIdleTimeout = TimeSpan.FromSeconds(30.0),
			MaxConnectionsPerServer = 4,
			ConnectTimeout = TimeSpan.FromSeconds(3.0),
			AllowAutoRedirect = false,
			UseCookies = false
		})
		{
			Timeout = Timeout.InfiniteTimeSpan
		};
	}

	public static HttpClient CreateClient(TimeSpan timeout, bool applyAuthDefaults = false)
	{
		HttpClient httpClient = new HttpClient(SharedHandler, disposeHandler: false)
		{
			Timeout = timeout
		};
		if (applyAuthDefaults)
		{
			TraceApiAuth.ApplyAuth(httpClient);
		}
		return httpClient;
	}

	public static void ApplyAuthToRequest(HttpRequestMessage request)
	{
		if (request != null)
		{
			request.Headers.UserAgent.Clear();
			request.Headers.UserAgent.ParseAdd(TraceApiAuth.GetUserAgent());
			request.Headers.Remove("Authorization");
			string token = TraceApiAuth.GetToken();
			if (!string.IsNullOrEmpty(token))
			{
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			}
		}
	}
}
