using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace NeptuneEvo.Utils.Analytics;

public static class TraceApiAuth
{
	public static string GetToken()
	{
		string text = Main.ServerSettings?.TraceApiToken;
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim();
		}
		return Environment.GetEnvironmentVariable("TRACE_API_TOKEN") ?? string.Empty;
	}

	public static string GetUserAgent()
	{
		string token = GetToken();
		if (!string.IsNullOrEmpty(token))
		{
			return "trace-api-client/1.0 (auth: " + token + ")";
		}
		return "trace-api-client/1.0";
	}

	public static void ApplyAuth(HttpClient httpClient)
	{
		if (httpClient != null)
		{
			httpClient.DefaultRequestHeaders.UserAgent.Clear();
			httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(GetUserAgent());
			httpClient.DefaultRequestHeaders.Remove("Authorization");
			string token = GetToken();
			if (!string.IsNullOrEmpty(token))
			{
				httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
			}
		}
	}
}
