using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars.Models;

public class RouletteCaseData
{
	public string? Name { get; set; }

	public int Price { get; set; }

	[JsonIgnore]
	public List<RouletteItemData>? RouletteItemsData { get; set; }

	[JsonIgnore]
	public List<RouletteItemData>? RouletteItemsDataFemale { get; set; }

	public string? Image { get; set; }

	public string? Desc { get; set; }

	public int PriceRub { get; set; }

	[JsonProperty("Rub", NullValueHandling = NullValueHandling.Ignore, DefaultValueHandling = DefaultValueHandling.Ignore)]
	public bool? DeserializeRubMarker { get; set; }

	public int CaseId { get; set; }

	public int ReturnTC { get; set; }

	public DateTime? StartsAt { get; set; }

	public DateTime? EndsAt { get; set; }

	public string Status { get; set; } = "enabled";

	public bool Main { get; set; }

	public bool IsReadonly { get; set; }

	public bool DisabledBuy { get; set; }

	public int Discount { get; set; }

	public int? Limit { get; set; }

	public int Sold { get; set; }

	public int SortOrder { get; set; }

	public int[] Servers { get; set; } = Array.Empty<int>();

	public bool Visible
	{
		get
		{
			if (!(Status != "disabled"))
			{
				return Array.IndexOf(Servers, NeptuneEvo.Main.ServerNumber) >= 0;
			}
			return true;
		}
	}

	public bool CanBuy
	{
		get
		{
			if (Visible && !DisabledBuy && (!StartsAt.HasValue || DateTime.UtcNow >= StartsAt.Value) && (!EndsAt.HasValue || DateTime.UtcNow < EndsAt.Value))
			{
				if (Limit.HasValue)
				{
					return Sold < Limit.Value;
				}
				return true;
			}
			return false;
		}
	}

	public int UnitPrice(bool rubles)
	{
		checked
		{
			return (int)unchecked(checked(unchecked((long)(rubles ? PriceRub : Price)) * unchecked((long)checked(100 - Discount))) / 100);
		}
	}

	[OnDeserialized]
	internal void OnDeserialized(StreamingContext context)
	{
		if (DeserializeRubMarker == true && PriceRub == 0 && Price > 0)
		{
			PriceRub = Price;
			Price = 0;
		}
		DeserializeRubMarker = null;
	}

	public RouletteCaseData(string Name, int Price, string? Image, string? Desc, int CaseId, int priceRub = 0, int returnTc = 0)
	{
		this.Name = Name;
		this.Price = Price;
		this.Image = Image;
		this.Desc = Desc;
		this.CaseId = CaseId;
		PriceRub = priceRub;
		ReturnTC = returnTc;
	}
}
