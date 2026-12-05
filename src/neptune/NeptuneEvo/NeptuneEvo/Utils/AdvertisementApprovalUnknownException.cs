using System;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementApprovalUnknownException : InvalidOperationException
{
	public AdvertisementApprovalUnknownException(Exception error)
		: base("Advertisement approval outcome is unknown", error)
	{
	}
}
