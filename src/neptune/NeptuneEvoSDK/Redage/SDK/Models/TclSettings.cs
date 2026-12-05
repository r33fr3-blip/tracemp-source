using System.Collections.Generic;

namespace Redage.SDK.Models;

public class TclSettings
{
	public bool TclModeEnabled;

	public bool TclBanOnDeathEnabled = true;

	public List<int> FamilyOrganizationIds = new List<int>();

	public bool TclMapSyncEnabled;

	public string TclMapSyncUrl = "https://api.trace-rp.com/tcl/TclMap.php";

	public bool TclStatsSyncEnabled;

	public string TclStatsSyncUrl = "https://api.trace-rp.com/tcl/TclStats.php";

	public string TclSyncKey = "";
}
