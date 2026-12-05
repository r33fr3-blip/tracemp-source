using NeptuneEvo.Core.ExChangeProps.Enums;

namespace NeptuneEvo.Core.ExChangeProps.Classes;

public class ExChangeData
{
	public int Owner { get; set; }

	public int Target { get; set; }

	public PropertyType OwnerPropType { get; set; }

	public PropertyType TargetPropType { get; set; }

	public int OwnerPropIndex { get; set; }

	public int TargetPropIndex { get; set; }

	public long OwnerSurcharge { get; set; }

	public long TargetSurcharge { get; set; }

	public bool OwnerReady { get; set; }

	public bool TargetReady { get; set; }
}
