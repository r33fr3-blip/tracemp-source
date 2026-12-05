using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class ImageDeleteHelper
{
	private sealed class DeleteSettings
	{
		public string Token { get; set; } = "";
	}

	private static readonly nLog Log = new nLog("Utils.ImageDeleteHelper");

	private static readonly CloudImageDeleteClient? Client = LoadClient();

	private static CloudImageDeleteClient? LoadClient()
	{
		try
		{
			string text = Environment.GetEnvironmentVariable("TRACE_IMAGE_DELETE_TOKEN");
			if (string.IsNullOrWhiteSpace(text))
			{
				string text2 = Environment.GetEnvironmentVariable("TRACE_IMAGE_DELETE_CONFIG");
				if (string.IsNullOrWhiteSpace(text2))
				{
					text2 = Path.Combine("settings", "cloudImageDelete.json");
				}
				if (File.Exists(text2))
				{
					text = JsonConvert.DeserializeObject<DeleteSettings>(File.ReadAllText(text2))?.Token;
				}
			}
			if (string.IsNullOrWhiteSpace(text))
			{
				Log.Write("Image deletion configuration is missing", nLog.Type.Warn);
				return null;
			}
			return new CloudImageDeleteClient(new HttpClient(new HttpClientHandler
			{
				AllowAutoRedirect = false
			})
			{
				Timeout = TimeSpan.FromSeconds(30.0),
				DefaultRequestHeaders = { { "User-Agent", "NeptuneEvo ImageDelete Client 1.0" } }
			}, text);
		}
		catch (Exception ex)
		{
			Log.Write("Image deletion configuration failed: " + ex.GetType().Name, nLog.Type.Error);
			return null;
		}
	}

	public static void DeleteImage(string imageUrl)
	{
		if (Client != null && CloudImageDeleteClient.IsUploadUrl(imageUrl) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				if (!(await Client.DeleteAsync(imageUrl, ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Log.Write("Image deletion was refused by remote service", nLog.Type.Warn);
				}
			}
			catch (OperationCanceledException)
			{
				Log.Write("Image deletion cancelled or timed out", nLog.Type.Warn);
			}
			catch (Exception ex2)
			{
				Log.Write("Image deletion failed: " + ex2.GetType().Name, nLog.Type.Error);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\ImageDeleteHelper.cs", 76) == TaskQueueAdmitResult.Rejected)
		{
			Log.Write("Image deletion admission rejected", nLog.Type.Warn);
		}
	}
}
