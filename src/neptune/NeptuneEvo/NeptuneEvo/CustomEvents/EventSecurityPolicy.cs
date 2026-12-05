using System;
using System.Collections.Generic;
using NeptuneEvo.CustomEvents.Generated;

namespace NeptuneEvo.CustomEvents;

public static class EventSecurityPolicy
{
	public const string ActionTag = "kick_and_log";

	public const string LogOnlyActionTag = "log_only";

	public const string ReissueActionTag = "reissue_sent";

	public const string AdminSoftDropActionTag = "admin_soft_drop";

	public const string EntitySoftDropActionTag = "entity_soft_drop";

	public const string KickReason = "Event security violation";

	public const int SecurityLogThrottleSeconds = 5;

	public const int TokenResyncCooldownSeconds = 5;

	public const int TokenReissueCooldownSeconds = 3;

	public const int MismatchKickWindowSeconds = 30;

	public const int MismatchKickThreshold = 10;

	public const int UnknownEventKickThreshold = 25;

	public const int UnknownEventKickWindowSeconds = 60;

	public const int SchemaMismatchKickThreshold = 40;

	public const int SchemaMismatchKickWindowSeconds = 60;

	public const int BadBlobKickThreshold = 3;

	public const int BadBlobKickWindowSeconds = 30;

	public static bool SchemaMismatchKickEnabled = true;

	private static readonly Dictionary<string, EventSecurityAction> ReasonActions = new Dictionary<string, EventSecurityAction>(StringComparer.Ordinal)
	{
		["invalid_token"] = EventSecurityAction.Kick,
		["missing_session"] = EventSecurityAction.Kick,
		["invalid_arguments"] = EventSecurityAction.Kick,
		["mismatch_threshold"] = EventSecurityAction.Kick,
		["unknown_event_threshold"] = EventSecurityAction.Kick,
		["schema_mismatch_threshold"] = EventSecurityAction.Kick,
		["schema_mismatch"] = EventSecurityAction.LogOnly,
		["pre_auth_denied"] = EventSecurityAction.LogOnly,
		["admin_event_denied"] = EventSecurityAction.LogOnly,
		["token_reissue_empty"] = EventSecurityAction.Reissue,
		["token_resync_sent"] = EventSecurityAction.LogOnly,
		["token_mismatch_reject"] = EventSecurityAction.LogOnly,
		["unknown_event"] = EventSecurityAction.LogOnly,
		["disconnect_race"] = EventSecurityAction.LogOnly,
		["no_session_token"] = EventSecurityAction.Kick,
		["payload_decrypt"] = EventSecurityAction.Kick,
		["payload_replay"] = EventSecurityAction.Kick,
		["event_flood"] = EventSecurityAction.LogOnly,
		["event_flood_threshold"] = EventSecurityAction.Kick,
		["entity_unresolved"] = EventSecurityAction.LogOnly
	};

	public static readonly HashSet<string> AdminOnlyEventPrefixes = new HashSet<string>(StringComparer.Ordinal) { "e-dev.creator_blips.", "Spectate", "UnSpectate", "Vanish", "UnVanish", "server.marketPlace.admin_" };

	public static readonly HashSet<string> AdminOnlyExactEvents = new HashSet<string>(StringComparer.Ordinal)
	{
		"saveEspState", "agps", "saveCamCoords", "admin.tpWaypoint", "server.marketPlace.getReports", "server.marketPlace.markReportProcessed", "requestAdminReportTicket", "funcreport", "releasereport", "sendreport",
		"sendreport_image", "admin.closereport"
	};

	public static HashSet<string> PreAuthEvents => FixedBaseEvents.PreAuthLogical;

	public static EventSecurityAction GetAction(string reason)
	{
		if (string.IsNullOrEmpty(reason))
		{
			return EventSecurityAction.LogOnly;
		}
		if (!ReasonActions.TryGetValue(reason, out var value))
		{
			return EventSecurityAction.LogOnly;
		}
		return value;
	}

	public static bool ShouldKick(string reason)
	{
		return GetAction(reason) == EventSecurityAction.Kick;
	}

	public static string ActionTagFor(EventSecurityAction action, bool kicked)
	{
		if ((action == EventSecurityAction.Kick) & kicked)
		{
			return "kick_and_log";
		}
		if (action == EventSecurityAction.Reissue)
		{
			return "reissue_sent";
		}
		return "log_only";
	}

	public static bool IsAdminOnlyEvent(string eventName)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return false;
		}
		if (AdminOnlyExactEvents.Contains(eventName))
		{
			return true;
		}
		foreach (string adminOnlyEventPrefix in AdminOnlyEventPrefixes)
		{
			if (eventName.StartsWith(adminOnlyEventPrefix, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
