namespace NeptuneEvo.VehicleModel.Models;

public class VehicleInfo
{
	public string Class;

	public int MaxSlots;

	public int Price;

	public string Name;

	public VehicleInfo(string Class, int MaxSlots, int Price, string? Name = null)
	{
		this.Class = Class;
		this.MaxSlots = MaxSlots;
		this.Price = Price;
		this.Name = Name ?? "";
	}
}
