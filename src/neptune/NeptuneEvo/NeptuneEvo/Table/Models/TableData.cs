using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Tasks.Models;

namespace NeptuneEvo.Table.Models;

public class TableData
{
	public string Discord = "";

	public List<BoardData> BoardsList = new List<BoardData>();

	public Dictionary<int, DepartmentData> Departments = new Dictionary<int, DepartmentData>();

	public TableTaskPlayerData[]? TasksData;

	public string? Name { get; set; }

	public int Id { get; set; }

	public bool IsOpenStock { get; set; }

	public bool IsCraftEnabled { get; set; } = true;

	public CraftAccessMatrixData CraftAccessMatrix { get; set; } = new CraftAccessMatrixData();

	public CraftAccessMatrixData GunStockAccessMatrix { get; set; } = new CraftAccessMatrixData();

	public int Drugs { get; set; }

	public int Materials { get; set; }

	public int MedKits { get; set; }

	public long Money { get; set; }

	public List<RankToAccess> DefaultAccess { get; set; } = new List<RankToAccess>();

	public Dictionary<int, RankData> Ranks { get; set; } = new Dictionary<int, RankData>();

	public List<WeaponSetData> WeaponSetsData { get; set; } = new List<WeaponSetData>();

	public ExtTextLabel? StockLabel { get; set; }

	public int LeaderRank()
	{
		return Ranks.Keys.OrderBy((int r) => r).LastOrDefault();
	}
}
