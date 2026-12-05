using System.Collections.Generic;
using NeptuneEvo.Businesses.Containers.Classes;

namespace NeptuneEvo.Businesses.Containers.Data;

public class ContainerSettingsData
{
	public string? Name { get; set; }

	public List<PrizeData> Prizes { get; set; } = new List<PrizeData>();

	public bool IsDonate { get; set; }

	public string? ContainerModel { get; set; }

	public string? LeftDoorModel { get; set; }

	public string? RightDoorModel { get; set; }

	public ContainerSettingsData(string name, List<PrizeData> prizes, bool isDonate, string containerModel, string leftDoorModel, string rightDoorModel)
	{
		Name = name;
		Prizes = prizes;
		IsDonate = isDonate;
		ContainerModel = containerModel;
		LeftDoorModel = leftDoorModel;
		RightDoorModel = rightDoorModel;
	}
}
