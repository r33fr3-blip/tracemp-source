using System;
using GTANetworkAPI;
using Newtonsoft.Json;

namespace NeptuneEvo.Utils;

public sealed class RageEntityJsonConverter : JsonConverter
{
	public override bool CanConvert(Type objectType)
	{
		return typeof(Entity).IsAssignableFrom(objectType);
	}

	public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
	{
		if (value == null)
		{
			writer.WriteNull();
			return;
		}
		writer.WriteStartObject();
		if (value is Player player)
		{
			writer.WritePropertyName("t");
			writer.WriteValue("p");
			writer.WritePropertyName("id");
			writer.WriteValue(player.Value);
			writer.WritePropertyName("n");
			writer.WriteValue(player.Name);
		}
		else if (value is Vehicle vehicle)
		{
			writer.WritePropertyName("t");
			writer.WriteValue("v");
			writer.WritePropertyName("id");
			writer.WriteValue(vehicle.Value);
			writer.WritePropertyName("n");
			writer.WriteValue(vehicle.NumberPlate);
		}
		else if (value is Entity entity)
		{
			writer.WritePropertyName("t");
			writer.WriteValue("e");
			writer.WritePropertyName("id");
			writer.WriteValue(entity.Value);
		}
		else
		{
			writer.WritePropertyName("t");
			writer.WriteValue("e");
			writer.WritePropertyName("id");
			writer.WriteValue(0);
		}
		writer.WriteEndObject();
	}

	public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
	{
		if (reader.TokenType != JsonToken.Null)
		{
			reader.Skip();
		}
		return null;
	}
}
