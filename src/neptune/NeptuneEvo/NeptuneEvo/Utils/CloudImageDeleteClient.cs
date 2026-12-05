using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Utils;

internal sealed class CloudImageDeleteClient
{
	private readonly HttpClient _http;

	private readonly string _token;

	public CloudImageDeleteClient(HttpClient http, string token)
	{
		_http = http ?? throw new ArgumentNullException("http");
		if (string.IsNullOrWhiteSpace(token))
		{
			throw new ArgumentException("Image deletion token is missing", "token");
		}
		_token = token;
	}

	public static bool IsUploadUrl(string value)
	{
		if (Uri.TryCreate(value, UriKind.Absolute, out Uri result) && result.Scheme == Uri.UriSchemeHttps && result.Port == 443 && string.IsNullOrEmpty(result.UserInfo) && string.Equals(result.Host, "cloud.trace-rp.com", StringComparison.OrdinalIgnoreCase))
		{
			return result.AbsolutePath.StartsWith("/uploads/", StringComparison.Ordinal);
		}
		return false;
	}

	public async Task<bool> DeleteAsync(string imageUrl, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!IsUploadUrl(imageUrl))
		{
			return false;
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using StringContent content = new StringContent(JsonConvert.SerializeObject(new
		{
			token = _token,
			url = imageUrl
		}), Encoding.UTF8, "application/json");
		using HttpResponseMessage httpResponseMessage = await _http.PostAsync("https://cloud.trace-rp.com/delete.php", content, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		return httpResponseMessage.IsSuccessStatusCode;
	}
}
