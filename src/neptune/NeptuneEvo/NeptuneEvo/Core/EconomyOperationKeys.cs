using System;

namespace NeptuneEvo.Core;

public static class EconomyOperationKeys
{
	public static string ForActorAction(string domain, string type, int actorUuid, string businessId)
	{
		if (string.IsNullOrWhiteSpace(domain))
		{
			throw new ArgumentException("domain required", "domain");
		}
		if (string.IsNullOrWhiteSpace(type))
		{
			throw new ArgumentException("type required", "type");
		}
		if (actorUuid <= 0)
		{
			throw new ArgumentException("actorUuid required", "actorUuid");
		}
		if (string.IsNullOrWhiteSpace(businessId))
		{
			throw new ArgumentException("businessId required", "businessId");
		}
		return $"{domain}:{type}:{actorUuid}:{businessId}";
	}

	public static string ForAttempt(string domain, string type, int actorUuid, string businessId, string attemptTicket)
	{
		if (string.IsNullOrWhiteSpace(attemptTicket))
		{
			throw new ArgumentException("attemptTicket required", "attemptTicket");
		}
		return ForActorAction(domain, type, actorUuid, businessId) + ":" + attemptTicket;
	}
}
