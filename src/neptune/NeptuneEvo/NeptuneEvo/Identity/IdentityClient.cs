using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Identity;

public static class IdentityClient
{
	private enum RequestKind
	{
		Read,
		Auth
	}

	private static readonly nLog Log = new nLog("Identity.Client");

	private static readonly HttpClient Http = TraceHttp.CreateIdentityClient();

	private static readonly Random Jitter = new Random();

	private static readonly IdentityHealthReadCooldown HealthReadCooldown = new IdentityHealthReadCooldown();

	private static IdentitySettings _settings = new IdentitySettings();

	private static int _available = 1;

	private static long _lastHealthTicks;

	private static int _breakerFailures;

	private static long _breakerOpenUntilTicks;

	private static int _breakerProbeInFlight;

	private static long _lastTransportLogTicks;

	private const int TransportLogThrottleSeconds = 30;

	public static IdentitySettings Settings => _settings;

	public static bool IsAvailable
	{
		get
		{
			if (Volatile.Read(in _available) == 1 && !IsBreakerOpen())
			{
				return !HealthReadCooldown.IsActive;
			}
			return false;
		}
	}

	public static string BreakerState
	{
		get
		{
			if (IsBreakerOpen())
			{
				return "open";
			}
			if (Volatile.Read(in _breakerFailures) > 0)
			{
				return "half";
			}
			return "closed";
		}
	}

	public static void Configure(IdentitySettings settings)
	{
		_settings = settings ?? new IdentitySettings();
		HealthReadCooldown.Reset();
	}

	public static async Task<bool> RefreshHealthAsync()
	{
		if (Admin.IsServerStoping)
		{
			return false;
		}
		if (!_settings.Enabled || string.IsNullOrWhiteSpace(_settings.BaseUrl) || string.IsNullOrWhiteSpace(_settings.ServerSecret))
		{
			SetAvailable(ok: false);
			return false;
		}
		bool item = (await SendAsync(HttpMethod.Get, "/game/v1/health", null, RequestKind.Read, retryable: true).ConfigureAwait(continueOnCapturedContext: false)).Item1;
		SetAvailable(item);
		Interlocked.Exchange(ref _lastHealthTicks, ServerTime.NowMsk.Ticks);
		if (!item)
		{
			IdentityMetrics.BumpHealthFailure();
		}
		return item;
	}

	public static async Task EnsureHealthyCachedAsync()
	{
		DateTime dateTime = new DateTime(Interlocked.Read(in _lastHealthTicks), DateTimeKind.Unspecified);
		if (!((ServerTime.NowMsk - dateTime).TotalSeconds < 5.0) || !IsAvailable)
		{
			await RefreshHealthAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task<IdentityAuthResult> AuthenticateAsync(string loginOrEmail, string password)
	{
		var body = new { loginOrEmail, password };
		var (flag, jObject, text, _) = await PostAsync("/game/v1/authenticate", body, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return new IdentityAuthResult
			{
				Ok = false,
				Error = (text ?? "unavailable")
			};
		}
		return ParseAuthResult(jObject, text, 0L);
	}

	public static async Task<IdentityAuthResult> AuthenticateTotpAsync(string challengeId, string code)
	{
		var (flag, jObject, text, _) = await PostAsync("/game/v1/authenticate/totp", new { challengeId, code }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return new IdentityAuthResult
			{
				Ok = false,
				Error = (text ?? "totp_failed")
			};
		}
		IdentityAccountSnapshot identityAccountSnapshot = ParseAuthAccount(jObject);
		if (identityAccountSnapshot != null)
		{
			IdentityCache.Put(identityAccountSnapshot);
		}
		return new IdentityAuthResult
		{
			Ok = (identityAccountSnapshot != null),
			Account = identityAccountSnapshot,
			AccountId = (identityAccountSnapshot?.AccountId ?? 0),
			Login = identityAccountSnapshot?.Login,
			Error = ((identityAccountSnapshot == null) ? (text ?? "totp_failed") : null)
		};
	}

	public static async Task<IdentityAuthResult> StartSessionTotpAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return new IdentityAuthResult
			{
				Ok = false,
				Error = "not_found"
			};
		}
		var (flag, jObject, text, _) = await PostAsync("/game/v1/authenticate/session", new { accountId }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return new IdentityAuthResult
			{
				Ok = false,
				Error = (text ?? "unavailable")
			};
		}
		return ParseAuthResult(jObject, text, accountId);
	}

	public static async Task<IdentityRegisterResult> RegisterOrResumeAsync(string login, string email, string password)
	{
		var (flag, jObject, text, _) = await PostAsync("/game/v1/register", new { login, email, password }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (flag && jObject != null)
		{
			IdentityAccountSnapshot identityAccountSnapshot = ParseAccount(jObject);
			if (identityAccountSnapshot == null)
			{
				return new IdentityRegisterResult
				{
					Ok = false,
					Error = "parse"
				};
			}
			IdentityCache.Put(identityAccountSnapshot);
			bool valueOrDefault = jObject.Value<bool?>("resumed") == true;
			return new IdentityRegisterResult
			{
				Ok = true,
				Resumed = valueOrDefault,
				Draft = (jObject.Value<bool?>("draft") ?? (!valueOrDefault)),
				Account = identityAccountSnapshot
			};
		}
		string text2 = text ?? "";
		if (string.Equals(text2, "login_taken", StringComparison.OrdinalIgnoreCase) || string.Equals(text2, "email_taken", StringComparison.OrdinalIgnoreCase) || string.Equals(text2, "conflict", StringComparison.OrdinalIgnoreCase))
		{
			return new IdentityRegisterResult
			{
				Ok = false,
				Conflict = text2
			};
		}
		return new IdentityRegisterResult
		{
			Ok = false,
			Error = text2
		};
	}

	public static async Task<IdentityAbandonResult> AbandonAccountAsync(long accountId)
	{
		var (flag, jObject, text, _) = await PostAsync("/game/v1/accounts/abandon", new { accountId }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		IdentityCache.InvalidateAccount(accountId);
		if (!flag || jObject == null)
		{
			return new IdentityAbandonResult
			{
				Ok = false,
				Reason = (text ?? "unavailable")
			};
		}
		return new IdentityAbandonResult
		{
			Ok = (jObject.Value<bool?>("ok") == true),
			Abandoned = (jObject.Value<bool?>("abandoned") == true),
			Reason = jObject.Value<string>("reason")
		};
	}

	public static async Task<IdentityAccountSnapshot?> RegisterAsync(string login, string email, string password)
	{
		IdentityRegisterResult identityRegisterResult = await RegisterOrResumeAsync(login, email, password).ConfigureAwait(continueOnCapturedContext: false);
		return identityRegisterResult.Ok ? identityRegisterResult.Account : null;
	}

	public static async Task<bool> SetPasswordAsync(long accountId, string password)
	{
		bool item = (await PostAsync("/game/v1/password/set", new { accountId, password }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false)).Item1;
		IdentityCache.InvalidateAccount(accountId);
		return item;
	}

	public static async Task<(bool ok, string? secret, string? uri)> TotpBeginAsync(long accountId)
	{
		var (flag, jObject, _, _) = await PostAsync("/game/v1/totp/begin", new { accountId }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		IdentityCache.InvalidateAccount(accountId);
		if (!flag || jObject == null)
		{
			return (ok: false, secret: null, uri: null);
		}
		return (ok: true, secret: jObject.Value<string>("secret"), uri: jObject.Value<string>("uri"));
	}

	public static async Task<bool> TotpConfirmAsync(long accountId, string code)
	{
		code = (code ?? "").Trim().Replace(" ", "");
		var (httpOk, json, err, _) = await PostAsync("/game/v1/totp/confirm", new { accountId, code }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		IdentityCache.InvalidateAccount(accountId);
		return InterpretOkBody(httpOk, json, err).ok;
	}

	public static async Task<(bool ok, string? error)> TotpDisableAsync(long accountId, string password, string code)
	{
		code = (code ?? "").Trim().Replace(" ", "");
		var (httpOk, json, err, _) = await PostAsync("/game/v1/totp/disable", new { accountId, password, code }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		IdentityCache.InvalidateAccount(accountId);
		return InterpretOkBody(httpOk, json, err);
	}

	private static (bool ok, string? error) InterpretOkBody(bool httpOk, JObject? json, string? err)
	{
		if (httpOk)
		{
			if (json != null && json["ok"] != null && json.Value<bool?>("ok") != true)
			{
				return (ok: false, error: IdentityErrorCode(json, err) ?? "totp_failed");
			}
			return (ok: true, error: null);
		}
		return (ok: false, error: IdentityErrorCode(json, err) ?? err ?? "unavailable");
	}

	private static string? IdentityErrorCode(JObject? json, string? fallback)
	{
		string text = json?["error"]?.ToString() ?? json?["data"]?["error"]?.ToString();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (!string.IsNullOrEmpty(fallback))
		{
			return fallback;
		}
		return null;
	}

	public static async Task<IdentityTotpRecoverBeginResult> TotpRecoverBeginAsync(long accountId)
	{
		if (accountId <= 0)
		{
			return new IdentityTotpRecoverBeginResult
			{
				Ok = false,
				Error = "invalid"
			};
		}
		var (flag, jObject, text, _) = await PostAsync("/game/v1/totp/recover/begin", new { accountId }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return new IdentityTotpRecoverBeginResult
			{
				Ok = false,
				Error = (text ?? "unavailable")
			};
		}
		if (jObject.Value<bool?>("ok") != true)
		{
			return new IdentityTotpRecoverBeginResult
			{
				Ok = false,
				Error = (text ?? "totp_recover_failed")
			};
		}
		return new IdentityTotpRecoverBeginResult
		{
			Ok = true,
			ChallengeId = jObject.Value<string>("challengeId"),
			Code = jObject.Value<string>("code"),
			Email = jObject.Value<string>("email"),
			Login = jObject.Value<string>("login")
		};
	}

	public static async Task<IdentityAuthResult> TotpRecoverConfirmAsync(string challengeId, string code, string password)
	{
		var (flag, jObject, text, _) = await PostAsync("/game/v1/totp/recover/confirm", new { challengeId, code, password }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return new IdentityAuthResult
			{
				Ok = false,
				Error = (text ?? "totp_recover_failed")
			};
		}
		IdentityAccountSnapshot identityAccountSnapshot = ParseAuthAccount(jObject);
		if (identityAccountSnapshot != null)
		{
			IdentityCache.Put(identityAccountSnapshot);
		}
		return new IdentityAuthResult
		{
			Ok = (identityAccountSnapshot != null),
			Account = identityAccountSnapshot,
			AccountId = (identityAccountSnapshot?.AccountId ?? 0),
			Login = identityAccountSnapshot?.Login,
			Error = ((identityAccountSnapshot == null) ? (text ?? "totp_recover_failed") : null)
		};
	}

	public static Task<IdentityAccountSnapshot?> LookupAccountAsync(string loginOrEmail, bool forceFresh = false)
	{
		return IdentityCache.GetOrLoadByLoginAsync(loginOrEmail, () => LookupAccountRawAsync(loginOrEmail), forceFresh);
	}

	public static async Task<long> ResolveAccountIdAsync(string loginOrEmail, bool forceFresh = false)
	{
		if (string.IsNullOrWhiteSpace(loginOrEmail))
		{
			return 0L;
		}
		string loginOrEmail2 = loginOrEmail.Trim().ToLowerInvariant();
		if (!forceFresh && IdentityCache.TryGetAccountIdByLogin(loginOrEmail2, out var accountId) && accountId > 0)
		{
			return accountId;
		}
		return (await LookupAccountAsync(loginOrEmail2, forceFresh).ConfigureAwait(continueOnCapturedContext: false))?.AccountId ?? 0;
	}

	public static async Task<string?> ResolveLoginAsync(long accountId, bool forceFresh = false)
	{
		if (accountId <= 0)
		{
			return null;
		}
		if (!forceFresh && IdentityCache.TryGetById(accountId, out IdentityAccountSnapshot snap) && snap != null)
		{
			return snap.Login;
		}
		return (await GetAccountAsync(accountId, forceFresh).ConfigureAwait(continueOnCapturedContext: false))?.Login;
	}

	public static async Task<IReadOnlyList<IdentityAccountSnapshot>> LookupAccountsBatchAsync(IReadOnlyList<long>? accountIds = null, IReadOnlyList<string>? logins = null)
	{
		var body = new
		{
			accountIds = (accountIds ?? Array.Empty<long>()),
			logins = (logins ?? Array.Empty<string>())
		};
		var (flag, jObject, _, _) = await PostAsync("/game/v1/accounts/lookup/batch", body, RequestKind.Read, retryable: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return Array.Empty<IdentityAccountSnapshot>();
		}
		List<IdentityAccountSnapshot> list = new List<IdentityAccountSnapshot>();
		JArray jArray = (jObject["accounts"] as JArray) ?? (jObject["items"] as JArray);
		if (jArray == null)
		{
			return list;
		}
		foreach (JToken item in jArray)
		{
			IdentityAccountSnapshot identityAccountSnapshot = ParseAccount(item as JObject);
			if (identityAccountSnapshot != null)
			{
				IdentityCache.Put(identityAccountSnapshot);
				list.Add(identityAccountSnapshot);
			}
		}
		return list;
	}

	public static async Task<bool> SetEmailAsync(long accountId, string email)
	{
		bool item = (await PostAsync("/game/v1/email/set", new { accountId, email }, RequestKind.Auth).ConfigureAwait(continueOnCapturedContext: false)).Item1;
		IdentityCache.InvalidateAccount(accountId);
		return item;
	}

	public static Task<IdentityAccountSnapshot?> GetAccountAsync(long accountId, bool forceFresh = false)
	{
		return IdentityCache.GetOrLoadByIdAsync(accountId, () => GetAccountRawAsync(accountId), forceFresh);
	}

	private static async Task<IdentityAccountSnapshot?> LookupAccountRawAsync(string loginOrEmail)
	{
		var (flag, jObject, _, _) = await PostAsync("/game/v1/accounts/lookup", new { loginOrEmail }, RequestKind.Read, retryable: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return null;
		}
		return ParseAccount(jObject);
	}

	private static async Task<IdentityAccountSnapshot?> GetAccountRawAsync(long accountId)
	{
		var (flag, jObject, _, _) = await SendAsync(HttpMethod.Get, $"/game/v1/accounts/{accountId}", null, RequestKind.Read, retryable: true).ConfigureAwait(continueOnCapturedContext: false);
		if (!flag || jObject == null)
		{
			return null;
		}
		return ParseAccount(jObject);
	}

	private static IdentityAuthResult ParseAuthResult(JObject json, string? err, long fallbackAccountId = 0L)
	{
		if (json.Value<bool?>("needsTotp") == true)
		{
			return new IdentityAuthResult
			{
				Ok = true,
				NeedsTotp = true,
				ChallengeId = json.Value<string>("challengeId"),
				AccountId = (json.Value<long?>("accountId") ?? fallbackAccountId),
				Login = json.Value<string>("login")
			};
		}
		IdentityAccountSnapshot identityAccountSnapshot = ParseAuthAccount(json);
		if (identityAccountSnapshot != null)
		{
			IdentityCache.Put(identityAccountSnapshot);
		}
		return new IdentityAuthResult
		{
			Ok = (identityAccountSnapshot != null),
			NeedsTotp = false,
			Account = identityAccountSnapshot,
			AccountId = (identityAccountSnapshot?.AccountId ?? 0),
			Login = identityAccountSnapshot?.Login,
			Error = ((identityAccountSnapshot == null) ? (err ?? "invalid") : null)
		};
	}

	private static bool IsBreakerOpen()
	{
		long num = Interlocked.Read(in _breakerOpenUntilTicks);
		if (num <= 0)
		{
			return false;
		}
		if (ServerTime.NowMsk.Ticks >= num)
		{
			Interlocked.Exchange(ref _breakerOpenUntilTicks, 0L);
			return false;
		}
		return true;
	}

	private static bool TryEnterBreakerProbe()
	{
		if (!IsBreakerOpen())
		{
			return true;
		}
		return Interlocked.CompareExchange(ref _breakerProbeInFlight, 1, 0) == 0;
	}

	private static void NoteSuccess()
	{
		Interlocked.Exchange(ref _breakerFailures, 0);
		Interlocked.Exchange(ref _breakerOpenUntilTicks, 0L);
		Interlocked.Exchange(ref _breakerProbeInFlight, 0);
		SetAvailable(ok: true);
	}

	private static void NoteFailure()
	{
		Interlocked.Exchange(ref _breakerProbeInFlight, 0);
		int num = Interlocked.Increment(ref _breakerFailures);
		int num2 = Math.Max(2, _settings.BreakerFailureThreshold);
		if (num >= num2)
		{
			TimeSpan value = TimeSpan.FromSeconds((double)Math.Max(5, _settings.BreakerOpenSeconds));
			Interlocked.Exchange(ref _breakerOpenUntilTicks, ServerTime.NowMsk.Add(value).Ticks);
			Interlocked.Exchange(ref _breakerFailures, 0);
			IdentityMetrics.BumpCircuitOpen();
			SetAvailable(ok: false);
		}
	}

	private static void SetAvailable(bool ok)
	{
		Volatile.Write(ref _available, ok ? 1 : 0);
	}

	private static int TimeoutFor(RequestKind kind)
	{
		if (kind == RequestKind.Auth)
		{
			return Math.Max(1000, (_settings.AuthTimeoutMs > 0) ? _settings.AuthTimeoutMs : _settings.TimeoutMs);
		}
		return Math.Max(1000, (_settings.ReadTimeoutMs > 0) ? _settings.ReadTimeoutMs : _settings.TimeoutMs);
	}

	private static async Task<(bool ok, JObject? json, string? error, int status)> PostAsync(string path, object body, RequestKind kind, bool retryable = false)
	{
		return await SendAsync(HttpMethod.Post, path, body, kind, retryable).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<(bool ok, JObject? json, string? error, int status)> SendAsync(HttpMethod method, string path, object? body, RequestKind kind, bool retryable)
	{
		if (!_settings.Enabled)
		{
			return (ok: false, json: null, error: "unavailable", status: 0);
		}
		if (Admin.IsServerStoping || Admin.LifetimeToken.IsCancellationRequested)
		{
			return (ok: false, json: null, error: "shutdown", status: 0);
		}
		if (kind == RequestKind.Read && HealthReadCooldown.IsActive)
		{
			return (ok: false, json: null, error: "unavailable", status: 0);
		}
		if (IsBreakerOpen() && !TryEnterBreakerProbe())
		{
			return (ok: false, json: null, error: "unavailable", status: 0);
		}
		string requestId = Guid.NewGuid().ToString("N");
		Stopwatch requestClock = Stopwatch.StartNew();
		int totalBudgetMs = (retryable ? Math.Min(16000, TimeoutFor(kind) * 3 + 500) : TimeoutFor(kind));
		int maxAttempts = ((!retryable) ? 1 : 3);
		TimeSpan? retryAfter = null;
		for (int attempt = 1; attempt <= maxAttempts; attempt++)
		{
			if (attempt > 1)
			{
				int num;
				lock (Jitter)
				{
					num = Jitter.Next(0, 50);
				}
				double val = retryAfter?.TotalMilliseconds ?? (100.0 * Math.Pow(2.0, attempt - 2) + (double)num);
				try
				{
					await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(2000.0, val)), Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
					return (ok: false, json: null, error: "shutdown", status: 0);
				}
				retryAfter = null;
			}
			int num2 = totalBudgetMs - (int)requestClock.ElapsedMilliseconds;
			if (num2 <= 0)
			{
				Log.Write($"request={requestId} connect={ConnectFlow.CurrentId} method={method} route={DiagnosticRoute(path)} result=budget_exhausted elapsedMs={requestClock.ElapsedMilliseconds}", nLog.Type.Warn);
				return (ok: false, json: null, error: "unavailable", status: 0);
			}
			Stopwatch sw = Stopwatch.StartNew();
			bool timedOut = false;
			try
			{
				using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
				cts.CancelAfter(Math.Min(TimeoutFor(kind), num2));
				using HttpRequestMessage req = CreateRequest(method, path);
				req.Headers.TryAddWithoutValidation("X-Request-ID", requestId);
				if (body != null)
				{
					req.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
				}
				using HttpResponseMessage resp = await Http.SendAsync(req, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
				int status = (int)resp.StatusCode;
				HealthReadCooldown.Observe(path, status);
				if (path == "/game/v1/health" && (status == 401 || status == 403))
				{
					SetAvailable(ok: false);
					Log.Write("Identity health authorization denied; reads paused for 30s. Check API routing/WAF and server-secret configuration.", nLog.Type.Warn);
				}
				string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
				sw.Stop();
				IdentityMetrics.RecordCall(path, status, sw.ElapsedMilliseconds, timeout: false);
				if (!resp.IsSuccessStatusCode || attempt > 1)
				{
					Log.Write($"request={requestId} connect={ConnectFlow.CurrentId} method={method} route={DiagnosticRoute(path)} attempt={attempt}/{maxAttempts} status={status} elapsedMs={sw.ElapsedMilliseconds} totalMs={requestClock.ElapsedMilliseconds}", nLog.Type.Warn);
				}
				JObject obj = null;
				if (!string.IsNullOrWhiteSpace(text) && !JsonText.TryParseObject(text, out obj))
				{
					LogNonJson(path, status, text);
					obj = null;
					if (resp.IsSuccessStatusCode)
					{
						NoteFailure();
						return (ok: false, json: null, error: "protocol", status: status);
					}
				}
				if (resp.IsSuccessStatusCode)
				{
					NoteSuccess();
					return (ok: true, json: obj, error: null, status: status);
				}
				if (status == 429)
				{
					TimeSpan? timeSpan = resp.Headers.RetryAfter?.Delta;
					if (timeSpan.HasValue)
					{
						TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
						retryAfter = valueOrDefault;
					}
				}
				if (status >= 500 || status == 503 || status == 429)
				{
					NoteFailure();
				}
				else
				{
					Interlocked.Exchange(ref _breakerProbeInFlight, 0);
				}
				string item = PickIdentityError(obj, resp.StatusCode.ToString());
				if (path.Contains("/authenticate", StringComparison.Ordinal) || path.Contains("/register", StringComparison.Ordinal))
				{
					IdentityMetrics.BumpAuthFailure();
				}
				if (retryable && (status == 429 || status >= 500) && attempt < maxAttempts)
				{
					continue;
				}
				return (ok: false, json: obj, error: item, status: status);
			}
			catch (OperationCanceledException)
			{
				if (Admin.IsServerStoping || Admin.LifetimeToken.IsCancellationRequested)
				{
					return (ok: false, json: null, error: "shutdown", status: 0);
				}
				Log.Write($"request={requestId} connect={ConnectFlow.CurrentId} method={method} route={DiagnosticRoute(path)} attempt={attempt}/{maxAttempts} result=timeout elapsedMs={sw.ElapsedMilliseconds} totalMs={requestClock.ElapsedMilliseconds}", nLog.Type.Warn);
				sw.Stop();
				IdentityMetrics.RecordCall(path, 0, sw.ElapsedMilliseconds, timeout: true);
				NoteFailure();
				if (retryable && attempt < maxAttempts)
				{
					continue;
				}
				return (ok: false, json: null, error: "unavailable", status: 0);
			}
			catch (Exception ex3)
			{
				sw.Stop();
				IdentityMetrics.RecordCall(path, 0, sw.ElapsedMilliseconds, timedOut);
				Log.Write($"request={requestId} connect={ConnectFlow.CurrentId} method={method} route={DiagnosticRoute(path)} attempt={attempt}/{maxAttempts} result=transport_error type={ex3.GetType().Name} elapsedMs={sw.ElapsedMilliseconds} totalMs={requestClock.ElapsedMilliseconds}", nLog.Type.Warn);
				NoteFailure();
				if (retryable && attempt < maxAttempts)
				{
					continue;
				}
				return (ok: false, json: null, error: "unavailable", status: 0);
			}
		}
		return (ok: false, json: null, error: "unavailable", status: 0);
	}

	private static string DiagnosticRoute(string path)
	{
		return Regex.Replace(path.Split('?')[0], "(?<=/)\\d+(?=/|$)", ":id");
	}

	private static bool TryLogTransportFailure()
	{
		long ticks = ServerTime.NowMsk.Ticks;
		long num = Interlocked.Read(in _lastTransportLogTicks);
		if (num != 0L && ticks - num < TimeSpan.FromSeconds(30.0).Ticks)
		{
			return false;
		}
		Interlocked.Exchange(ref _lastTransportLogTicks, ticks);
		return true;
	}

	private static void LogNonJson(string path, int status, string text)
	{
		if (TryLogTransportFailure())
		{
			Log.Write($"non-json response route={DiagnosticRoute(path)} status={status} length={text?.Length ?? 0}", nLog.Type.Warn);
		}
	}

	private static HttpRequestMessage CreateRequest(HttpMethod method, string path)
	{
		string requestUri = _settings.BaseUrl.TrimEnd('/') + path;
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(method, requestUri);
		httpRequestMessage.Headers.TryAddWithoutValidation("X-Game-Server-Secret", _settings.ServerSecret);
		return httpRequestMessage;
	}

	private static string PickIdentityError(JObject? json, string fallback)
	{
		string text = json?["error"]?.ToString() ?? json?["data"]?["error"]?.ToString();
		string text2 = json?["message"]?.ToString() ?? json?["data"]?["message"]?.ToString();
		if (!string.IsNullOrEmpty(text2) && (string.IsNullOrEmpty(text) || !string.Equals(text2, text, StringComparison.OrdinalIgnoreCase)))
		{
			return text2;
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return fallback;
	}

	private static IdentityAccountSnapshot? ParseAuthAccount(JObject json)
	{
		return ParseAccount(json["account"] as JObject) ?? ParseAccount(json);
	}

	private static IdentityAccountSnapshot? ParseAccount(JObject? json)
	{
		if (json == null)
		{
			return null;
		}
		long valueOrDefault = json.Value<long?>("accountId").GetValueOrDefault();
		string text = json.Value<string>("login");
		if (valueOrDefault <= 0 || string.IsNullOrEmpty(text))
		{
			return null;
		}
		return new IdentityAccountSnapshot
		{
			AccountId = valueOrDefault,
			Login = text,
			Email = (json.Value<string>("email") ?? ""),
			TotpEnabled = (json.Value<bool?>("totpEnabled") == true),
			Draft = (json.Value<bool?>("draft") == true)
		};
	}
}
