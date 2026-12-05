namespace NeptuneEvo.Fractions.Cctv;

public static class CctvStateHelper
{
	public static string ToDb(CctvSectorState state)
	{
		return state switch
		{
			CctvSectorState.Installing => "installing", 
			CctvSectorState.Setup => "setup", 
			CctvSectorState.Active => "active", 
			CctvSectorState.PowerCut => "power_cut", 
			CctvSectorState.Broken => "broken", 
			_ => "slot", 
		};
	}

	public static CctvSectorState FromDb(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return CctvSectorState.Slot;
		}
		return value.Trim().ToLowerInvariant() switch
		{
			"installing" => CctvSectorState.Installing, 
			"setup" => CctvSectorState.Setup, 
			"active" => CctvSectorState.Active, 
			"power_cut" => CctvSectorState.PowerCut, 
			"broken" => CctvSectorState.Broken, 
			_ => CctvSectorState.Slot, 
		};
	}

	public static bool CountsTowardActiveLimit(CctvSectorState state)
	{
		if ((uint)(state - 1) <= 2u)
		{
			return true;
		}
		return false;
	}
}
