namespace NeptuneEvo.Players.Models;

public class OrderData
{
	public int WarehouseId { get; set; } = -1;

	public int CargoIron { get; set; }

	public int CargoWood { get; set; }

	public int CargoSand { get; set; }

	public int RemainingIron { get; set; }

	public int RemainingWood { get; set; }

	public int RemainingSand { get; set; }

	public bool GotProduct { get; set; }
}
