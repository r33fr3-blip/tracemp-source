using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.CustomEvents;

public static class EventCatalog
{
	public sealed class ArgSchema
	{
		public string? Ts { get; set; }

		public string? Cs { get; set; }

		public bool Optional { get; set; }

		public string? Payload { get; set; }

		public string? Raw { get; set; }
	}

	public sealed class EventSchemaEntry
	{
		public string? Name { get; set; }

		public string? Id { get; set; }

		public string? Dir { get; set; }

		public ArgSchema[]? Args { get; set; }
	}

	private static readonly object Gate = new object();

	private static bool _loaded;

	private static HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);

	private static Dictionary<string, EventSchemaEntry> _byName = new Dictionary<string, EventSchemaEntry>(StringComparer.Ordinal);

	private static string _lastSource = "none";

	public static string LastSource
	{
		get
		{
			Load();
			return _lastSource;
		}
	}

	public static int Count
	{
		get
		{
			Load();
			return _names.Count;
		}
	}

	public static void Reload()
	{
		lock (Gate)
		{
			_loaded = false;
		}
		Load();
	}

	public static void Load()
	{
		lock (Gate)
		{
			if (!_loaded)
			{
				if (TryLoadFromDisk())
				{
					_loaded = true;
					return;
				}
				TryLoadFromEmbed();
				_loaded = true;
			}
		}
	}

	private static bool TryLoadFromDisk()
	{
		try
		{
			string path = AppDomain.CurrentDomain.BaseDirectory ?? string.Empty;
			string text = Path.Combine(path, "events.schema.json");
			if (!File.Exists(text))
			{
				text = Path.Combine(path, "CustomEvents", "Generated", "events.schema.json");
			}
			if (!File.Exists(text))
			{
				return false;
			}
			ApplyJson(File.ReadAllText(text));
			_lastSource = text;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void TryLoadFromEmbed()
	{
		Assembly assembly = typeof(EventCatalog).Assembly;
		string text = assembly.GetManifestResourceNames().FirstOrDefault((string n) => n.EndsWith("events.schema.json", StringComparison.OrdinalIgnoreCase)) ?? "NeptuneEvo.CustomEvents.Generated.events.schema.json";
		using Stream stream = assembly.GetManifestResourceStream(text);
		if (stream == null)
		{
			_lastSource = "missing";
			return;
		}
		using StreamReader streamReader = new StreamReader(stream);
		ApplyJson(streamReader.ReadToEnd());
		_lastSource = "embedded:" + text;
	}

	private static void ApplyJson(string json)
	{
		JArray jArray = JObject.Parse(json)["events"] as JArray;
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		Dictionary<string, EventSchemaEntry> dictionary = new Dictionary<string, EventSchemaEntry>(StringComparer.Ordinal);
		if (jArray != null)
		{
			foreach (JToken item in jArray)
			{
				string text = item.Value<string>("name");
				if (string.IsNullOrEmpty(text))
				{
					continue;
				}
				JArray jArray2 = item["args"] as JArray;
				ArgSchema[] args = Array.Empty<ArgSchema>();
				if (jArray2 != null)
				{
					args = jArray2.Select((JToken t) => new ArgSchema
					{
						Ts = t.Value<string>("ts"),
						Cs = t.Value<string>("cs"),
						Optional = (t.Value<bool?>("optional") ?? true),
						Payload = t.Value<string>("payload"),
						Raw = t.Value<string>("raw")
					}).ToArray();
				}
				EventSchemaEntry value = new EventSchemaEntry
				{
					Name = text,
					Id = item.Value<string>("id"),
					Dir = item.Value<string>("dir"),
					Args = args
				};
				hashSet.Add(text);
				dictionary[text] = value;
			}
		}
		_names = hashSet;
		_byName = dictionary;
	}

	public static bool Contains(string eventName)
	{
		Load();
		if (!string.IsNullOrEmpty(eventName))
		{
			return _names.Contains(eventName);
		}
		return false;
	}

	public static bool TryGet(string eventName, out EventSchemaEntry? entry)
	{
		Load();
		if (string.IsNullOrEmpty(eventName))
		{
			entry = null;
			return false;
		}
		return _byName.TryGetValue(eventName, out entry);
	}

	public static bool IsKnownC2S(string eventName)
	{
		if (TryGet(eventName, out EventSchemaEntry entry) && entry != null)
		{
			return string.Equals(entry.Dir, "c2s", StringComparison.Ordinal);
		}
		return false;
	}

	public static IEnumerable<string> EnumerateC2SNames()
	{
		Load();
		foreach (KeyValuePair<string, EventSchemaEntry> item in _byName)
		{
			if (string.Equals(item.Value.Dir, "c2s", StringComparison.Ordinal) && !string.IsNullOrEmpty(item.Key))
			{
				yield return item.Key;
			}
		}
	}

	public static IEnumerable<string> EnumerateAllNames()
	{
		Load();
		foreach (string name in _names)
		{
			if (!string.IsNullOrEmpty(name))
			{
				yield return name;
			}
		}
	}
}
