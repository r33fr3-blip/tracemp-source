using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars.Animations.Players;

public static class AnimationKeyStorage
{
	private sealed class CompactPayload
	{
		[JsonProperty("a")]
		public List<string> A { get; set; } = new List<string>();

		[JsonProperty("m")]
		public List<string> M { get; set; } = new List<string>();
	}

	public const string AnimPrefix = "animations.list.";

	public const string MediaPrefix = "mediaSounds.list.";

	public static string ToCanonical(string? key)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			return string.Empty;
		}
		key = key.Trim();
		if (key.StartsWith("animations.list.", StringComparison.Ordinal) || key.StartsWith("mediaSounds.list.", StringComparison.Ordinal))
		{
			return key;
		}
		if (key.StartsWith("m:", StringComparison.Ordinal))
		{
			return "mediaSounds.list." + key.Substring(2);
		}
		if (key.StartsWith("a:", StringComparison.Ordinal))
		{
			return "animations.list." + key.Substring(2);
		}
		return "animations.list." + key;
	}

	public static List<string> Deserialize(string? json, out bool needsRewrite)
	{
		needsRewrite = false;
		if (string.IsNullOrWhiteSpace(json))
		{
			return new List<string>();
		}
		List<string> result;
		HashSet<string> seen;
		bool rewrite;
		if (json.TrimStart().StartsWith("{", StringComparison.Ordinal))
		{
			CompactPayload compactPayload = JsonConvert.DeserializeObject<CompactPayload>(json) ?? new CompactPayload();
			result = new List<string>();
			seen = new HashSet<string>(StringComparer.Ordinal);
			rewrite = false;
			if (compactPayload.A != null)
			{
				foreach (string item2 in compactPayload.A)
				{
					Add("animations.list.", item2);
				}
			}
			if (compactPayload.M != null)
			{
				foreach (string item3 in compactPayload.M)
				{
					Add("mediaSounds.list.", item3);
				}
			}
			needsRewrite = rewrite;
			return result;
		}
		List<string> list = JsonConvert.DeserializeObject<List<string>>(json) ?? new List<string>();
		if (list.Count == 0)
		{
			return new List<string>();
		}
		needsRewrite = true;
		List<string> list2 = new List<string>(list.Count);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (string item4 in list)
		{
			string text = ToCanonical(item4);
			if (text.Length != 0 && hashSet.Add(text))
			{
				list2.Add(text);
			}
		}
		return list2;
		void Add(string prefix, string? id)
		{
			if (!string.IsNullOrWhiteSpace(id))
			{
				id = id.Trim();
				if (id.StartsWith("animations.list.", StringComparison.Ordinal) || id.StartsWith("mediaSounds.list.", StringComparison.Ordinal))
				{
					rewrite = true;
					string text2 = ToCanonical(id);
					if (text2.Length > 0 && seen.Add(text2))
					{
						result.Add(text2);
					}
				}
				else
				{
					string item = prefix + id;
					if (seen.Add(item))
					{
						result.Add(item);
					}
				}
			}
		}
	}

	public static string Serialize(IEnumerable<string> keys)
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		if (keys != null)
		{
			foreach (string key in keys)
			{
				string text = ToCanonical(key);
				if (text.Length == 0)
				{
					continue;
				}
				if (text.StartsWith("mediaSounds.list.", StringComparison.Ordinal))
				{
					string text2 = text.Substring("mediaSounds.list.".Length);
					if (text2.Length > 0 && hashSet2.Add(text2))
					{
						list2.Add(text2);
					}
				}
				else if (text.StartsWith("animations.list.", StringComparison.Ordinal))
				{
					string text3 = text.Substring("animations.list.".Length);
					if (text3.Length > 0 && hashSet.Add(text3))
					{
						list.Add(text3);
					}
				}
			}
		}
		return JsonConvert.SerializeObject(new CompactPayload
		{
			A = list,
			M = list2
		});
	}

	public static List<string> NormalizeList(IEnumerable<string>? keys)
	{
		List<string> list = new List<string>();
		if (keys == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (string key in keys)
		{
			string text = ToCanonical(key);
			if (text.Length != 0 && hashSet.Add(text))
			{
				list.Add(text);
			}
		}
		return list;
	}
}
