using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class SelectData
{
	public string? SelectedStock { get; set; }

	public ExtPlayer? SelectedPlayer { get; set; }

	public int SelectedBiz { get; set; } = -1;

	public int SelectedAtm { get; set; } = -1;

	public int SelectedHouse { get; set; } = -1;

	public ExtVehicle? SelectedVeh { get; set; }

	public string? SelectedProd { get; set; }
}
