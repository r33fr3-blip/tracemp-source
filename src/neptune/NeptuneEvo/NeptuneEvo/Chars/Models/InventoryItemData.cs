using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars.Models;

public class InventoryItemData
{
	public int SqlId { get; set; }

	public ItemId ItemId { get; set; }

	public int Count { get; set; } = 1;

	public string? Data { get; set; }

	public int Index { get; set; }

	public int Price { get; set; }

	[JsonIgnore]
	public ulong LedgerRowVersion { get; set; }

	public bool Locked { get; set; }

	public string? SkinItemsPng { get; set; }

	public string? ArmorSkinPreviewUrl { get; set; }

	public InventoryItemData(int SqlId = 0, ItemId ItemId = ItemId.Debug, int Count = 0, string? Data = "-1_-1_none", int Index = 0)
	{
		this.SqlId = SqlId;
		this.ItemId = ItemId;
		this.Count = Count;
		this.Data = Data;
		this.Index = Index;
	}

	public Dictionary<string, int> GetData()
	{
		if (!TryGetVariationTexture(out var variation, out var texture))
		{
			return new Dictionary<string, int>
			{
				{ "Variation", -1 },
				{ "Texture", -1 }
			};
		}
		return new Dictionary<string, int>
		{
			{ "Variation", variation },
			{ "Texture", texture }
		};
	}

	public bool TryGetVariationTexture(out int variation, out int texture)
	{
		variation = -1;
		texture = -1;
		if (string.IsNullOrEmpty(Data))
		{
			return false;
		}
		string[] array = Data.Split('_');
		if (array.Length < 2)
		{
			return false;
		}
		if (!int.TryParse(array[0], out variation))
		{
			return false;
		}
		if (!int.TryParse(array[1], out texture))
		{
			return false;
		}
		return true;
	}

	public bool GetGender()
	{
		if (Data == null || Data.Split('_').Length < 3)
		{
			return false;
		}
		string text = Data.Split('_')[2];
		if (!(text == "1"))
		{
			return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
