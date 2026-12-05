using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using NeptuneEvo.Utils.Analytics.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Utils.Analytics;

public class HelperThread
{
	private static readonly nLog Log;

	private static readonly HttpClient HttpClient;

	private static readonly ConcurrentQueue<string> UrlQueue;

	private static readonly ConcurrentQueue<AnalyticsEvent> EventQueue;

	private static int _eventQueueCount;

	private static readonly SemaphoreSlim Semaphore;

	private const int MaxEventQueueSize = 10000;

	private const int BatchSize = 50;

	private const int BatchIntervalMs = 5000;

	private static readonly object UrlQueueLock;

	private static readonly object EventQueueLock;

	static HelperThread()
	{
		Log = new nLog("Utils.Analytics.HelperThread");
		UrlQueue = new ConcurrentQueue<string>();
		EventQueue = new ConcurrentQueue<AnalyticsEvent>();
		Semaphore = new SemaphoreSlim(5, 5);
		UrlQueueLock = new object();
		EventQueueLock = new object();
		HttpClient = TraceHttp.CreateClient(TimeSpan.FromSeconds(15.0), applyAuthDefaults: true);
	}

	public static void AddUrl(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return;
		}
		lock (UrlQueueLock)
		{
			if (UrlQueue.Count < 1000)
			{
				UrlQueue.Enqueue(url);
			}
		}
	}

	public static void AddEvent(string eventName, object? value = null)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return;
		}
		if (Interlocked.Increment(ref _eventQueueCount) > 10000)
		{
			Interlocked.Decrement(ref _eventQueueCount);
			return;
		}
		try
		{
			AnalyticsEvent item = new AnalyticsEvent
			{
				EventName = eventName,
				Value = value,
				Timestamp = DateTime.Now,
				ServerNumber = Main.ServerNumber
			};
			lock (EventQueueLock)
			{
				EventQueue.Enqueue(item);
			}
		}
		catch
		{
			Interlocked.Decrement(ref _eventQueueCount);
		}
	}

	public static void Start()
	{
		Thread thread = new Thread(async () =>
		{
			await Worker();
		});
		thread.IsBackground = true;
		thread.Name = "HelperThread";
		thread.Start();
		Thread thread2 = new Thread(async () =>
		{
			await EventWorker();
		});
		thread2.IsBackground = true;
		thread2.Name = "AnalyticsEventWorker";
		thread2.Start();
	}

	private static async Task Worker()
	{
		while (true)
		{
			try
			{
				List<string> list = new List<string>();
				for (int i = 0; i < 5; i++)
				{
					if (!UrlQueue.TryDequeue(out string result))
					{
						break;
					}
					if (result != null)
					{
						list.Add(result);
					}
				}
				if (list.Count > 0)
				{
					List<Task> list2 = new List<Task>();
					foreach (string item in list)
					{
						list2.Add(ProcessUrlAsync(item));
					}
					try
					{
						await Task.WhenAll(list2);
					}
					catch (Exception ex)
					{
						Log.Write("Ошибка при выполнении задач: " + ex.Message);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Критическая ошибка в Worker: {arg}");
			}
			await Task.Delay(2000);
		}
	}

	private static async Task ProcessUrlAsync(string url)
	{
		await Semaphore.WaitAsync();
		try
		{
			await TrackEvent(HttpClient, url);
		}
		catch (Exception ex)
		{
			Log.Write("Ошибка TrackEvent для URL " + url + ": " + ex.Message);
		}
		finally
		{
			Semaphore.Release();
		}
	}

	public static async Task TrackEvent(HttpClient httpClient, string url)
	{
		if (Admin.IsServerStoping)
		{
			return;
		}
		string fullUrl = Main.ServerSettings.SiteUrl + url;
		Exception ex = null;
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			if (Admin.IsServerStoping)
			{
				return;
			}
			if (attempt > 1)
			{
				await Task.Delay(250 * (1 << attempt - 2)).ConfigureAwait(continueOnCapturedContext: false);
			}
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.CancellationToken });
			cts.CancelAfter(TimeSpan.FromSeconds(10.0));
			try
			{
				using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, fullUrl);
				TraceHttp.ApplyAuthToRequest(request);
				using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					return;
				}
				ex = new HttpRequestException($"HTTP {(int)httpResponseMessage.StatusCode}");
			}
			catch (Exception ex2) when (ex2 is TaskCanceledException || ex2 is HttpRequestException || ex2 is OperationCanceledException)
			{
				ex = ex2;
			}
		}
		if (ex != null && !Admin.IsServerStoping)
		{
			Log.Write("Analytics GET failed after retries (URL: " + fullUrl + "): " + ex.GetType().Name + ": " + ex.Message, nLog.Type.Warn);
		}
	}

	private static async Task EventWorker()
	{
		DateTime lastBatchTime = DateTime.Now;
		List<AnalyticsEvent> events = new List<AnalyticsEvent>();
		while (true)
		{
			try
			{
				DateTime now = DateTime.Now;
				double totalMilliseconds = (now - lastBatchTime).TotalMilliseconds;
				AnalyticsEvent result;
				while (EventQueue.TryDequeue(out result))
				{
					Interlocked.Decrement(ref _eventQueueCount);
					events.Add(result);
				}
				if ((events.Count >= 50 || (events.Count > 0 && totalMilliseconds >= 5000.0)) && events.Count > 0)
				{
					List<AnalyticsEvent> events2 = new List<AnalyticsEvent>(events);
					events.Clear();
					lastBatchTime = now;
					await SendEventsBatchAsync(events2);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Критическая ошибка в EventWorker: {arg}");
			}
			await Task.Delay(1000);
		}
	}

	private static async Task SendEventsBatchAsync(List<AnalyticsEvent> events)
	{
		if (events == null || events.Count == 0 || Admin.IsServerStoping)
		{
			return;
		}
		await Semaphore.WaitAsync();
		try
		{
			var value = new
			{
				events = events.Select((AnalyticsEvent e) => new
				{
					event_name = e.EventName,
					value = e.Value,
					timestamp = e.Timestamp.ToString("yyyy-MM-ddTHH:mm:ss"),
					server_number = e.ServerNumber
				}).ToList()
			};
			string json = JsonConvert.SerializeObject(value);
			string apiUrl = "https://api.trace-rp.com/analytics/trace_game.php";
			Exception ex = null;
			for (int attempt = 1; attempt <= 3; attempt++)
			{
				if (Admin.IsServerStoping)
				{
					return;
				}
				if (attempt > 1)
				{
					await Task.Delay(250 * (1 << attempt - 2)).ConfigureAwait(continueOnCapturedContext: false);
				}
				using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
				using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, apiUrl)
				{
					Content = content
				};
				TraceHttp.ApplyAuthToRequest(request);
				using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.CancellationToken });
				cts.CancelAfter(TimeSpan.FromSeconds(10.0));
				try
				{
					using HttpResponseMessage httpResponseMessage = await HttpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (httpResponseMessage.IsSuccessStatusCode)
					{
						return;
					}
					ex = new HttpRequestException($"HTTP {(int)httpResponseMessage.StatusCode}");
				}
				catch (Exception ex2) when (ex2 is TaskCanceledException || ex2 is HttpRequestException || ex2 is OperationCanceledException)
				{
					ex = ex2;
				}
			}
			if (ex != null && !Admin.IsServerStoping)
			{
				Log.Write($"Analytics batch failed after retries (events={events.Count}): {ex.GetType().Name}: {ex.Message}", nLog.Type.Warn);
			}
		}
		finally
		{
			Semaphore.Release();
		}
	}
}
