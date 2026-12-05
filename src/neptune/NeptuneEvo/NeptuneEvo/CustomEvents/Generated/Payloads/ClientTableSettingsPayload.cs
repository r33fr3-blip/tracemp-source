using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated.Payloads;

public sealed class ClientTableSettingsPayload
{
	public bool quickSetsManage { get; set; }

	public bool quickSetsToggle { get; set; }

	public bool isLeader { get; set; }

	public int id { get; set; }

	public string name { get; set; }

	public string discord { get; set; }

	public string date { get; set; }

	public string slogan { get; set; }

	public int salary { get; set; }

	public List<int> color { get; set; }

	public string logoUrl { get; set; }

	public bool isStock { get; set; }

	public bool isAccessStock { get; set; }

	public bool orgUpgrate { get; set; }

	public bool isLog { get; set; }

	public bool setRank { get; set; }

	public bool setVehicleRank { get; set; }

	public bool invite { get; set; }

	public bool unInvite { get; set; }

	public bool tableWall { get; set; }

	public bool editAllTabletWall { get; set; }

	public bool createDepartment { get; set; }

	public bool deleteDepartment { get; set; }

	public bool reprimand { get; set; }

	public bool clothesEdit { get; set; }

	public bool isGunStock { get; set; }

	public bool isGunAccessStock { get; set; }

	public bool familyZone { get; set; }

	public bool crimeOptions { get; set; }

	public int playerRank { get; set; }

	public bool isCraftEnabled { get; set; }

	public bool hasGunStockToggle { get; set; }

	public bool inviteDepartment { get; set; }

	public bool takeMoney { get; set; }

	public bool suAccess { get; set; }

	public bool databaseAccess { get; set; }

	public bool ticketAccess { get; set; }

	public bool blacklistAccess { get; set; }

	public bool isAccessCraft { get; set; }

	public bool isAccessCraftMatrix { get; set; }

	public bool isAccessStockMatrix { get; set; }

	public int leaderRank { get; set; }
}
