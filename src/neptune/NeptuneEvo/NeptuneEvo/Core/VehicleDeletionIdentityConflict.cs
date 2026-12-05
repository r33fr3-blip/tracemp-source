using System;

namespace NeptuneEvo.Core;

public sealed class VehicleDeletionIdentityConflict : InvalidOperationException
{
	public VehicleDeletionIdentityConflict()
		: base("Vehicle identity changed: deletion rejected")
	{
	}
}
