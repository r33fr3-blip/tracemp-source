using System.Collections.Generic;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars;

internal class ClothesData
{
	public int Variation { get; set; }

	public int Torso { get; set; }

	[JsonIgnore]
	public bool IsHair { get; set; }

	[JsonIgnore]
	public bool IsHat { get; set; }

	[JsonIgnore]
	public bool IsGlasses { get; set; }

	[JsonIgnore]
	public int MaxSlots { get; set; }

	public string TName { get; set; } = "";

	public string? Name { get; set; }

	public List<int>? Textures { get; set; }

	[JsonIgnore]
	public int Similar { get; set; }

	[JsonIgnore]
	public int Type { get; set; }

	[JsonIgnore]
	public int Undershirt { get; set; }

	[JsonIgnore]
	public int UndershirtButtoned { get; set; }

	[JsonIgnore]
	public int UndershirtTorso { get; set; }

	[JsonIgnore]
	public int UndershirtButtonedTorso { get; set; }

	[JsonIgnore]
	public bool IsClearLegs { get; set; }

	public int Price { get; set; }

	public bool IsLeopold { get; set; }

	public ClothesShopCurrency? CurrencyType { get; set; }

	[JsonIgnore]
	public uint? Supply { get; set; }

	[JsonIgnore]
	public sbyte Gender { get; set; } = -1;

	public Dictionary<int, int>? Torsos { get; set; }
}
