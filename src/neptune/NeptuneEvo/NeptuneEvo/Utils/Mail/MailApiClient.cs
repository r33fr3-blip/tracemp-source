using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using NeptuneEvo.Utils.Analytics;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Utils.Mail;

public static class MailApiClient
{
	private static readonly nLog Log;

	private static readonly HttpClient HttpClient;

	private static readonly Random Jitter;

	private const int MaxAttempts = 3;

	static MailApiClient()
	{
		Log = new nLog("Utils.Mail.MailApiClient");
		Jitter = new Random();
		HttpClient = TraceHttp.CreateIdentityClient();
		TraceApiAuth.ApplyAuth(HttpClient);
		HttpClient.DefaultRequestHeaders.Accept.Clear();
		HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
	}

	public static async Task<MailSendResult> SendAsync(string script, IReadOnlyDictionary<string, string> query, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(script))
		{
			return MailSendResult.Fail("empty script");
		}
		List<string> list = new List<string> { "format=json" };
		if (query != null)
		{
			foreach (KeyValuePair<string, string> item in query)
			{
				if (!string.IsNullOrEmpty(item.Key))
				{
					list.Add(Uri.EscapeDataString(item.Key) + "=" + Uri.EscapeDataString(item.Value ?? ""));
				}
			}
		}
		string text = Main.ServerSettings?.SiteUrl ?? "";
		if (string.IsNullOrWhiteSpace(text))
		{
			return MailSendResult.Fail("SiteUrl not configured");
		}
		string fullUrl = text.TrimEnd('/') + "/" + script.TrimStart('/') + "?" + string.Join("&", list);
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, Admin.CancellationToken);
		budget.CancelAfter(TimeSpan.FromSeconds(12.0));
		MailSendResult last = MailSendResult.Fail("unknown");
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			last = await TrySendOnceAsync(fullUrl, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			if (last.Ok)
			{
				return last;
			}
			if (!last.Retryable || attempt >= 3 || budget.IsCancellationRequested)
			{
				return last;
			}
			int num = 500 * attempt;
			lock (Jitter)
			{
				num += Jitter.Next(0, 500);
			}
			try
			{
				await Task.Delay(num, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				return MailSendResult.Fail(cancellationToken.IsCancellationRequested ? "cancelled" : "timeout");
			}
			Log.Write($"Mail API retry {attempt}/{2} after transient: {last.Error}", nLog.Type.Warn);
		}
		return last;
	}

	private static async Task<MailSendResult> TrySendOnceAsync(string fullUrl, CancellationToken cancellationToken)
	{
		string route = new Uri(fullUrl).AbsolutePath;
		string requestId = Guid.NewGuid().ToString("N");
		try
		{
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { cancellationToken });
			cts.CancelAfter(TimeSpan.FromSeconds(8.0));
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, fullUrl);
			TraceHttp.ApplyAuthToRequest(request);
			request.Headers.TryAddWithoutValidation("X-Request-ID", requestId);
			using HttpResponseMessage response = await HttpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
			string text = NormalizeResponseBody(await response.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false));
			int statusCode = (int)response.StatusCode;
			bool flag = JsonText.TryParseObject(text, out JObject obj) && obj != null;
			if (response.IsSuccessStatusCode && (flag ? (obj.Value<bool?>("ok") == true) : (text.IndexOf("отправлен", StringComparison.OrdinalIgnoreCase) >= 0)))
			{
				return MailSendResult.Success;
			}
			string text2 = (flag ? (obj.Value<string>("error") ?? "") : text);
			bool flag2 = Regex.IsMatch(text2, "SMTP\\s+(?:code|error)\\s*:\\s*5\\d\\d\\b", RegexOptions.IgnoreCase) || Contains(text2, "invalid mailbox") || Contains(text2, "user not found") || Contains(text2, "user is terminated") || Contains(text2, "recipients failed");
			bool flag3 = !flag2 && (statusCode >= 500 || statusCode == 408 || statusCode == 429 || Regex.IsMatch(text2, "SMTP\\s+code\\s*:\\s*4\\d\\d\\b", RegexOptions.IgnoreCase) || Contains(text2, "temporary") || Contains(text2, "try later"));
			string text3 = (flag2 ? "recipient_unavailable" : $"mail_http_{statusCode}");
			Log.Write($"Mail API rejected route={route} request={requestId} status={statusCode} reason={text3} retryable={flag3}", (!flag2) ? nLog.Type.Warn : nLog.Type.Info);
			return MailSendResult.Fail(text3, flag3);
		}
		catch (OperationCanceledException)
		{
			bool isCancellationRequested = cancellationToken.IsCancellationRequested;
			if (!isCancellationRequested)
			{
				Log.Write("Mail API timeout route=" + route + " request=" + requestId, nLog.Type.Warn);
			}
			return MailSendResult.Fail(isCancellationRequested ? "cancelled" : "timeout", !isCancellationRequested);
		}
		catch (HttpRequestException)
		{
			Log.Write("Mail API connection failed route=" + route + " request=" + requestId, nLog.Type.Warn);
			return MailSendResult.Fail("http_request", retryable: true);
		}
		catch (Exception ex3)
		{
			Log.Write("Mail API failure route=" + route + " request=" + requestId + " type=" + ex3.GetType().Name, nLog.Type.Error);
			return MailSendResult.Fail("mail_error");
		}
	}

	private static bool Contains(string value, string text)
	{
		return value.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static string NormalizeResponseBody(string body)
	{
		if (string.IsNullOrEmpty(body))
		{
			return body ?? "";
		}
		body = body.Trim('\ufeff', '\u200b', '\0', ' ', '\t', '\r', '\n');
		int num = body.IndexOf('{');
		if (num > 0)
		{
			body = body.Substring(num);
		}
		return body;
	}

	private static string Truncate(string value, int max)
	{
		if (string.IsNullOrEmpty(value) || value.Length <= max)
		{
			return value ?? "";
		}
		return value.Substring(0, max);
	}
}
