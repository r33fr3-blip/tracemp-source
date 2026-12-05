using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class ImageUploadHelper
{
	private static readonly nLog Log;

	private static readonly HttpClient HttpClient;

	private const string UploadApiUrl = "https://cloud.trace-rp.com/upload.php";

	public const int MaxBase64Length = 30000;

	static ImageUploadHelper()
	{
		Log = new nLog("Utils.ImageUploadHelper");
		HttpClient = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(30.0)
		};
		HttpClient.DefaultRequestHeaders.Add("User-Agent", "NeptuneEvo ImageUpload Client 1.0");
	}

	public static bool IsCompleteImageBase64(string base64Image)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(base64Image))
			{
				return false;
			}
			if (base64Image.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
			{
				int num = base64Image.IndexOf(',');
				if (num < 0)
				{
					return false;
				}
				base64Image = base64Image.Substring(num + 1);
			}
			byte[] array = Convert.FromBase64String(base64Image);
			if (array.Length < 32)
			{
				return false;
			}
			if (array[0] == 137 && array[1] == 80 && array[2] == 78 && array[3] == 71)
			{
				for (int i = 0; i < array.Length - 3; i++)
				{
					if (array[i] == 73 && array[i + 1] == 69 && array[i + 2] == 78 && array[i + 3] == 68)
					{
						return true;
					}
				}
				return false;
			}
			if (array[0] == byte.MaxValue && array[1] == 216)
			{
				return array[^2] == byte.MaxValue && array[^1] == 217;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static async Task<(bool Ok, string UrlOrError)> UploadAsync(string base64Image)
	{
		_ = 1;
		try
		{
			if (string.IsNullOrWhiteSpace(base64Image))
			{
				return (Ok: false, UrlOrError: "Пустое изображение");
			}
			if (base64Image.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
			{
				int num = base64Image.IndexOf(',');
				if (num < 0)
				{
					return (Ok: false, UrlOrError: "Некорректные данные изображения");
				}
				base64Image = base64Image.Substring(num + 1);
			}
			if (base64Image.Length > 30000)
			{
				return (Ok: false, UrlOrError: "Изображение слишком большое");
			}
			if (!IsCompleteImageBase64(base64Image))
			{
				return (Ok: false, UrlOrError: "Повреждённое изображение, попробуйте другой файл");
			}
			string content = JsonConvert.SerializeObject(new
			{
				image = base64Image
			});
			using StringContent content2 = new StringContent(content, Encoding.UTF8, "application/json");
			using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { Admin.LifetimeToken });
			cts.CancelAfter(TimeSpan.FromSeconds(30.0));
			using HttpResponseMessage response = await HttpClient.PostAsync("https://cloud.trace-rp.com/upload.php", content2, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
			string s = await response.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
			if (!response.IsSuccessStatusCode)
			{
				Log.Write($"Upload failed status={response.StatusCode} body={JsonText.Preview(s)}");
				return (Ok: false, UrlOrError: "Облако отклонило изображение");
			}
			if (!JsonText.TryParseObject(s, out JObject obj) || obj == null)
			{
				Log.Write($"Upload non-json status={response.StatusCode} preview={JsonText.Preview(s)}");
				return (Ok: false, UrlOrError: "Облако вернуло некорректный ответ");
			}
			string text = obj.Value<string>("url");
			if (string.IsNullOrWhiteSpace(text))
			{
				string text2 = obj.Value<string>("error");
				return (Ok: false, UrlOrError: string.IsNullOrWhiteSpace(text2) ? "Ошибка загрузки" : text2);
			}
			if (!Uri.TryCreate(text, UriKind.Absolute, out Uri result) || result.Scheme != Uri.UriSchemeHttps)
			{
				return (Ok: false, UrlOrError: "Облако вернуло некорректную ссылку");
			}
			string text3 = result.Host ?? "";
			if (!text3.Equals("trace-rp.com", StringComparison.OrdinalIgnoreCase) && !text3.EndsWith(".trace-rp.com", StringComparison.OrdinalIgnoreCase))
			{
				return (Ok: false, UrlOrError: "Облако вернуло чужой хост");
			}
			return (Ok: true, UrlOrError: text);
		}
		catch (TaskCanceledException)
		{
			return (Ok: false, UrlOrError: "Таймаут загрузки в облако");
		}
		catch (Exception arg)
		{
			Log.Write($"UploadAsync Exception: {arg}");
			return (Ok: false, UrlOrError: "Не удалось загрузить изображение");
		}
	}
}
