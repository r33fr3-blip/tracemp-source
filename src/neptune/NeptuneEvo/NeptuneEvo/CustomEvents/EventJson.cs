using NeptuneEvo.Utils;
using Newtonsoft.Json;

namespace NeptuneEvo.CustomEvents;

public static class EventJson
{
	public static string Of<TPayload>(TPayload value)
	{
		return JsonConvert.SerializeObject(value);
	}

	public static string Of<TPayload>(TPayload value, JsonSerializerSettings settings)
	{
		return JsonConvert.SerializeObject(value, JsonDefaults.Apply(settings));
	}

	public static T? Parse<T>(string json)
	{
		if (!string.IsNullOrEmpty(json))
		{
			return JsonConvert.DeserializeObject<T>(json);
		}
		return default;
	}

	public static TPayload? From<TPayload>(object value) where TPayload : class
	{
		if (value is TPayload result)
		{
			return result;
		}
		return JsonConvert.DeserializeObject<TPayload>(JsonConvert.SerializeObject(value));
	}
}
