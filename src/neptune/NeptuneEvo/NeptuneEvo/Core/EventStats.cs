using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class EventStats : Script
{
	public class EventStatsData
	{
		public string? Name { get; set; }

		public string? Args { get; set; }
	}

	private class EventCallRecord
	{
		public DateTime? Time { get; set; }

		public string? Args { get; set; }
	}

	private static readonly nLog Log = new nLog("Core.EventStats");

	private static readonly HttpClient DiscordWebhookHttpClient = TraceHttp.CreateClient(TimeSpan.FromSeconds(10.0));

	public static ConcurrentDictionary<string, int> StatsClientToServer = new ConcurrentDictionary<string, int>();

	public static ConcurrentDictionary<string, int> StatsServerToClient = new ConcurrentDictionary<string, int>();

	public static bool IsDebugEvents;

	private static readonly string[] OperationalAlertPrefixes = new string[7] { "[EconomyOps]", "[EconomyIntegrity]", "[MainFreeze]", "[EconomyLedger]", "[EconomyEffects]", "[CharacterWipe]", "[Auction]" };

	private static readonly Regex _sqlCommandRegex = new Regex("\\bEXEC(UTE)?\\b|\\bTRUNCATE\\b|\\bINSERT\\b|\\bUPDATE\\b|\\bDELETE\\b|\\bDROP\\b|\\bALTER\\b|\\bCREATE\\b|\\bSELECT\\b|\\bUNION\\b|\\bFROM\\b|\\bWHERE\\b|\\b--\\b|/\\*|\\*/|xp_|char\\(|nchar\\(|@@version|waitfor|delay|cast\\(\\s*|convert\\(\\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly ConcurrentDictionary<string, List<EventCallRecord>> _playerEventHistory = new ConcurrentDictionary<string, List<EventCallRecord>>();

	private static readonly TimeSpan _eventThreshold = TimeSpan.FromMinutes(5.0);

	private const int _eventCallLimit = 25;

	public static string GetLogDirectory()
	{
		string path = DateTime.Now.ToString("yyyy-MM-dd");
		string text = Path.Combine("logs", path);
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		return text;
	}

	public static async Task SendDiscordAlert(string message)
	{
		string text = Main.ServerSettings?.DiscordAlertWebhookUrl?.Trim();
		if (string.IsNullOrEmpty(text))
		{
			Log.Write("SendDiscordAlert skipped: DiscordAlertWebhookUrl is empty in serverSettings", nLog.Type.Warn);
			return;
		}
		string value = Regex.Replace(message, "<[^>]+>", "");
		value = WebUtility.HtmlDecode(value);
		string[] array = value.Split('\n');
		string title = ((array.Length != 0) ? array[0].Trim() : "ANTI-CHEAT DETECTION");
		if (TryOperationalPrefix(title, out string prefix))
		{
			await PostDiscordWebhook(text, new
			{
				embeds = new[]
				{
					new
					{
						title = prefix,
						description = TruncateDiscord(value, 4096),
						color = 15105570,
						timestamp = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk)
					}
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = new StringBuilder();
		string value2 = "Игрок отключен от сервера";
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Contains("ИНФОРМАЦИЯ О НАРУШИТЕЛЕ"))
			{
				flag = true;
				flag2 = false;
			}
			else if (text2.Contains("ДЕТАЛИ ОБНАРУЖЕНИЯ"))
			{
				flag = false;
				flag2 = true;
			}
			else if (text2.Contains("СТАТУС:"))
			{
				value2 = text2.Replace("СТАТУС:", "").Trim();
				flag = false;
				flag2 = false;
			}
			else
			{
				if (string.IsNullOrEmpty(text2) || text2.Contains("━") || text2 == "├" || text2 == "└")
				{
					continue;
				}
				if (flag && (text2.StartsWith("├") || text2.StartsWith("└")))
				{
					string text3 = text2.Replace("├", "").Replace("└", "").Trim();
					if (!string.IsNullOrEmpty(text3))
					{
						string[] array2 = text3.Split(new string[1] { ": " }, 2, StringSplitOptions.None);
						if (array2.Length == 2)
						{
							stringBuilder.AppendLine("**" + array2[0] + ":** `" + array2[1] + "`");
						}
					}
				}
				else
				{
					if (!flag2 || (!text2.StartsWith("├") && !text2.StartsWith("└")))
					{
						continue;
					}
					string text4 = text2.Replace("├", "").Replace("└", "").Trim();
					if (!string.IsNullOrEmpty(text4))
					{
						string[] array3 = text4.Split(new string[1] { ": " }, 2, StringSplitOptions.None);
						if (array3.Length == 2)
						{
							stringBuilder2.AppendLine("**" + array3[0] + ":** " + array3[1]);
						}
						else if (!string.IsNullOrEmpty(text4))
						{
							stringBuilder2.AppendLine(text4);
						}
					}
				}
			}
		}
		var payload = new
		{
			embeds = new[]
			{
				new
				{
					title = title,
					color = 15158332,
					fields = new[]
					{
						new
						{
							name = "ИНФОРМАЦИЯ О НАРУШИТЕЛЕ",
							value = stringBuilder.ToString().TrimEnd(),
							inline = false
						},
						new
						{
							name = "ДЕТАЛИ ОБНАРУЖЕНИЯ",
							value = stringBuilder2.ToString().TrimEnd(),
							inline = false
						},
						new
						{
							name = "СТАТУС",
							value = value2,
							inline = false
						}
					},
					timestamp = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk)
				}
			}
		};
		await PostDiscordWebhook(text, payload).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool TryOperationalPrefix(string title, out string prefix)
	{
		prefix = "";
		if (string.IsNullOrEmpty(title))
		{
			return false;
		}
		string[] operationalAlertPrefixes = OperationalAlertPrefixes;
		foreach (string text in operationalAlertPrefixes)
		{
			if (title.StartsWith(text, StringComparison.Ordinal))
			{
				prefix = text;
				return true;
			}
		}
		return false;
	}

	private static string TruncateDiscord(string text, int max)
	{
		if (string.IsNullOrEmpty(text) || text.Length <= max)
		{
			return text ?? "";
		}
		return text.Substring(0, max - 1) + "…";
	}

	private static async Task PostDiscordWebhook(string webhookUrl, object payload)
	{
		string json = JsonConvert.SerializeObject(payload);
		Exception ex = null;
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			if (attempt > 1)
			{
				await Task.Delay(250 * (1 << attempt - 2)).ConfigureAwait(continueOnCapturedContext: false);
			}
			try
			{
				using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
				using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
				using HttpResponseMessage httpResponseMessage = await DiscordWebhookHttpClient.PostAsync(webhookUrl, content, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					return;
				}
				ex = new HttpRequestException($"HTTP {(int)httpResponseMessage.StatusCode}");
			}
			catch (Exception ex2) when (ex2 is TaskCanceledException || ex2 is HttpRequestException || ex2 is SocketException || ex2 is OperationCanceledException)
			{
				ex = ex2;
			}
		}
		if (ex != null)
		{
			Log.Write("Discord webhook failed after retries: " + ex.GetType().Name + ": " + ex.Message, nLog.Type.Warn);
		}
	}

	[CustomEvent("event_stats")]
	public void event_stats(ExtPlayer player, string jsonData)
	{
		if (!InboundArgs.event_statsArgs.TryParse(new object[1] { jsonData }, out var dto, out var _))
		{
			return;
		}
		jsonData = dto.A0;
		try
		{
			if (!player.IsCharacterData() || !IsDebugEvents)
			{
				return;
			}
			EventStatsData eventStatsData = JsonConvert.DeserializeObject<EventStatsData>(jsonData);
			if (eventStatsData == null || eventStatsData.Name == null)
			{
				return;
			}
			StatsClientToServer.AddOrUpdate(eventStatsData.Name, 1, (string _, int count) => count + 1);
			string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Player: {player.Name} ({player.Value}) | Event: {eventStatsData.Name} | Params: {eventStatsData.Args}";
			AsyncEventLog.Enqueue("client_events.txt", line);
			if (ContainsSqlInjection(eventStatsData.Args, eventStatsData.Name))
			{
				string text = BuildPlayerEventHistory(player.Name ?? "");
				SendDiscordAlert("\ud83d\udea8 <b>SQL INJECTION DETECTED</b>\n\ud83d\udc64 Player: <code>" + EscapeHtml(player.Name ?? "") + "</code>\n" + $"\ud83c\udd94 AccountID: {player.Value}\n" + "\ud83c\udf10 IP: " + player.Address + "\n" + $"\ud83d\udd52 Time: {DateTime.Now:HH:mm:ss}\n" + "⚡ Event: <code>" + EscapeHtml(eventStatsData.Name) + "</code>\n\ud83d\udcdd Args: <pre>" + EscapeHtml(ShortenText(eventStatsData.Args, 200)) + "</pre>\n\n\ud83d\udcdc <b>Last events:</b>\n" + text);
			}
			string key = player.Name + "_" + eventStatsData.Name;
			EventCallRecord newRecord = new EventCallRecord
			{
				Time = DateTime.Now,
				Args = eventStatsData.Args
			};
			_playerEventHistory.AddOrUpdate(key, new List<EventCallRecord> { newRecord }, (string text2, List<EventCallRecord> records) =>
			{
				records.Add(newRecord);
				records.RemoveAll((EventCallRecord r) =>
				{
					DateTime now = DateTime.Now;
					DateTime? time = r.Time;
					return now - time > _eventThreshold;
				});
				return records;
			});
			if (_playerEventHistory.Count <= 256)
			{
				return;
			}
			DateTime nowPrune = DateTime.Now;
			foreach (KeyValuePair<string, List<EventCallRecord>> item in _playerEventHistory)
			{
				item.Value.RemoveAll((EventCallRecord r) =>
				{
					DateTime value2 = nowPrune;
					DateTime? time = r.Time;
					return value2 - time > _eventThreshold;
				});
				if (item.Value.Count == 0)
				{
					_playerEventHistory.TryRemove(item.Key, out List<EventCallRecord> _);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"event_stats Exception: {arg}");
		}
	}

	public static void ClearPlayerEventHistory(string playerName)
	{
		if (string.IsNullOrEmpty(playerName) || playerName == "Unknown")
		{
			return;
		}
		string value = playerName + "_";
		foreach (string key in _playerEventHistory.Keys)
		{
			if (key != null && key.StartsWith(value, StringComparison.Ordinal))
			{
				_playerEventHistory.TryRemove(key, out List<EventCallRecord> _);
			}
		}
	}

	private static string BuildPlayerEventHistory(string playerName)
	{
		StringBuilder stringBuilder = new StringBuilder();
		DateTime now = DateTime.Now;
		foreach (KeyValuePair<string, List<EventCallRecord>> item in _playerEventHistory)
		{
			if (item.Key.StartsWith(playerName + "_"))
			{
				string text = item.Key.Split('_').Last();
				EventCallRecord eventCallRecord = (from c in item.Value
					where c.Time.HasValue && now - c.Time.Value <= _eventThreshold
					orderby c.Time descending
					select c).FirstOrDefault();
				if (eventCallRecord != null)
				{
					stringBuilder.AppendLine($"⏱ {eventCallRecord.Time:HH:mm:ss} | <b>{EscapeHtml(text)}</b>:");
					stringBuilder.AppendLine("   <pre>" + EscapeHtml(ShortenText(eventCallRecord.Args, 100)) + "</pre>");
				}
			}
		}
		if (stringBuilder.Length <= 0)
		{
			return "No recent events";
		}
		return stringBuilder.ToString();
	}

	private static string ShortenText(string? text, int maxLength)
	{
		if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
		{
			return text ?? "";
		}
		return text.Substring(0, maxLength) + "...";
	}

	private static bool ContainsSqlInjection(string? input, string? eventName = null)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(eventName) && IsSqlInjectionCheckExemptEvent(eventName))
		{
			return false;
		}
		if (input.Contains("../", StringComparison.Ordinal) || input.Contains("..\\", StringComparison.Ordinal))
		{
			return true;
		}
		if (HasSuspiciousPatterns(input))
		{
			return true;
		}
		return CheckSqlCommandInjection(input);
	}

	private static bool IsSqlInjectionCheckExemptEvent(string eventName)
	{
		if (!eventName.Contains("damage", StringComparison.OrdinalIgnoreCase) && !eventName.Contains("weapon", StringComparison.OrdinalIgnoreCase) && !eventName.Contains("voice", StringComparison.OrdinalIgnoreCase))
		{
			return eventName.Contains("greenzone", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool CheckSqlCommandInjection(string input)
	{
		if (_sqlCommandRegex.IsMatch(input))
		{
			return true;
		}
		string[] array = new string[6] { " ", ";", "'", "\"", "(", ")" };
		foreach (string text in array)
		{
			if (_sqlCommandRegex.IsMatch(text + input))
			{
				return true;
			}
			if (input.Contains(text) && _sqlCommandRegex.IsMatch(input.Substring(input.IndexOf(text) + text.Length)))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasSuspiciousPatterns(string input)
	{
		if (input.Contains("'+") || input.Contains("+\""))
		{
			return true;
		}
		if (Regex.IsMatch(input, "0x[0-9a-f]{4,}", RegexOptions.IgnoreCase))
		{
			return true;
		}
		if (Regex.IsMatch(input, "\\/\\*.*?\\*\\/|--", RegexOptions.Singleline))
		{
			return true;
		}
		return false;
	}

	public static string EscapeHtml(string? text)
	{
		return WebUtility.HtmlEncode(text ?? "");
	}

	public static void GetMemory(ExtPlayer player, string name)
	{
		try
		{
			if (IsDebugEvents)
			{
				StatsServerToClient.AddOrUpdate(name, 1, (string _, int count) => count + 1);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GetMemory Exception: {arg}");
		}
	}

	[Command("getstatsserverdata")]
	public void getstatsserverdata(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && characterData.AdminLVL >= 3)
		{
			GetStats();
		}
	}

	public static void GetStats()
	{
		try
		{
			if (IsDebugEvents)
			{
				string logDirectory = GetLogDirectory();
				string text = DateTime.Now.ToString("MM/dd/yyyy HH:mm:ss");
				KeyValuePair<string, int>[] stats = StatsClientToServer.ToArray();
				KeyValuePair<string, int>[] stats2 = StatsServerToClient.ToArray();
				File.WriteAllText(Path.Combine(logDirectory, "StatsClientToServer.txt"), text + ":\n\n" + FormatStats(stats) + "\n-----------------------------------------------\n", Encoding.UTF8);
				File.WriteAllText(Path.Combine(logDirectory, "StatsServerToClient.txt"), text + ":\n\n" + FormatStats(stats2) + "\n-----------------------------------------------\n", Encoding.UTF8);
				StatsClientToServer.Clear();
				StatsServerToClient.Clear();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GetStats Exception: {arg}");
		}
	}

	private static string FormatStats(ConcurrentDictionary<string, int> stats)
	{
		return FormatStats(stats.ToArray());
	}

	private static string FormatStats(KeyValuePair<string, int>[] stats)
	{
		return string.Join("\n", stats.Select((KeyValuePair<string, int> kvp) => $"{kvp.Key}: {kvp.Value} Count"));
	}
}
