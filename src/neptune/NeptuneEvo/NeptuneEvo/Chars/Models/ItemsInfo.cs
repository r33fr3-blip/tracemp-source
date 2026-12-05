using GTANetworkAPI;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars.Models;

public class ItemsInfo
{
	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public decimal? Weight { get; set; } = 1m;

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public int? Width { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public int? Height { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public int? ConditionMax { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? CanUse { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? CanQuickSlot { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? CanEquip { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? RemoveOnDemorgan { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? CanMedicalBag { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? CanConfiscate { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? DropOnDeath { get; set; }

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public bool? DropOnLogout { get; set; }

	public string? Name { get; set; }

	public string? Description { get; set; }

	public string? Icon { get; set; }

	public string? Type { get; set; }

	[JsonIgnore]
	public uint Model { get; set; }

	public int Stack { get; set; }

	[JsonIgnore]
	public Vector3 PosOffset { get; set; }

	[JsonIgnore]
	public Vector3 RotOffset { get; set; }

	public newItemType functionType { get; set; }

	public ItemsInfo(string Name, string Description, string Icon, string Type, uint Model, int Stack, Vector3 PosOffset, Vector3 RotOffset, newItemType functionType)
	{
		this.Name = Name;
		this.Description = Description;
		this.Icon = Icon;
		this.Type = Type;
		this.Model = Model;
		this.Stack = Stack;
		this.PosOffset = PosOffset;
		this.RotOffset = RotOffset;
		this.functionType = functionType;
	}
}
