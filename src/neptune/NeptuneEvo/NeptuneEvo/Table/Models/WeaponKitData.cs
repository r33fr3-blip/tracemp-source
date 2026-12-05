using System.Collections.Generic;

namespace NeptuneEvo.Table.Models;

public class WeaponKitData
{
	public int Id;

	public string Name = "Общий";

	public int MinRank = 1;

	public List<string> Weapons = new List<string>();

	public List<RankToAccess> Access = new List<RankToAccess>();

	public bool QuickSet;

	public string Mode = "issuance";

	public bool Enabled;

	public List<int> Ranks = new List<int>();

	public List<int> Departments = new List<int>();

	public List<WeaponKitItem> Items = new List<WeaponKitItem>();

	public int CooldownSeconds;

	public int PerPlayerLimit;

	public int TotalLimit;

	public int TotalTaken;

	public Dictionary<int, WeaponKitUsage> Usage = new Dictionary<int, WeaponKitUsage>();
}
