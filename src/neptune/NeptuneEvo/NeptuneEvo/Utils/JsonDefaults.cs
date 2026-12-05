using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace NeptuneEvo.Utils;

public static class JsonDefaults
{
	public static readonly RageEntityJsonConverter EntityConverter = new RageEntityJsonConverter();

	public static JsonSerializerSettings Create()
	{
		return new JsonSerializerSettings
		{
			Converters = { (JsonConverter)EntityConverter },
			ReferenceLoopHandling = ReferenceLoopHandling.Ignore
		};
	}

	public static JsonSerializerSettings Apply(JsonSerializerSettings settings)
	{
		if (settings == null)
		{
			return Create();
		}
		if (settings.Converters == null)
		{
			settings.Converters = new List<JsonConverter>();
		}
		if (!settings.Converters.Any((JsonConverter c) => c is RageEntityJsonConverter))
		{
			settings.Converters.Add(EntityConverter);
		}
		return settings;
	}

	public static void Install()
	{
		JsonConvert.DefaultSettings = Create;
	}
}
