using System;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;

namespace NeptuneEvo.CustomEvents;

public static class EventPrivilegedAccess
{
	public const string CanUseInvisibleSharedKey = "CANUSEINVISIBLE";

	public static bool CanUseInvisible(ExtPlayer? player)
	{
		if (player == null)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.AdminLVL >= 1)
		{
			return true;
		}
		if (characterData.CamAccess)
		{
			return true;
		}
		return NeptuneEvo.Premium.Repository.GetTier(player) == PremiumTier.Platinum;
	}

	public static void SyncClient(ExtPlayer? player)
	{
		if (player == null)
		{
			return;
		}
		bool flag = CanUseInvisible(player);
		Trigger.SetSharedData(player, "CANUSEINVISIBLE", flag);
		SessionData session = player.GetSessionData();
		AdminData adminData = session?.AdminData;
		if (flag || adminData == null || (!adminData.VanishMode && !adminData.SpMode && (!adminData.IsolationActive || !AdminWorldIsolation.IsFlyKind(adminData.IsolationKind))))
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			AdminWorldIsolation.ForceExitGameplayGhost(player);
			return;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int uuid = player.GetUUID();
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && !CanUseInvisible(player2))
			{
				AdminData adminData2 = player2.GetSessionData()?.AdminData;
				if (adminData2 != null && (adminData2.VanishMode || adminData2.SpMode || (adminData2.IsolationActive && AdminWorldIsolation.IsFlyKind(adminData2.IsolationKind))))
				{
					AdminWorldIsolation.ForceExitGameplayGhost(player2);
				}
			}
		}, "SyncClient", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\CustomEvents\\EventPrivilegedAccess.cs", 46);
	}

	public static bool TryAuthorize(ExtPlayer? player, string eventName, out string? reasonDetail)
	{
		reasonDetail = null;
		if (string.IsNullOrEmpty(eventName))
		{
			return true;
		}
		if (eventName.Equals("invisible", StringComparison.Ordinal) || eventName.Equals("invisible.pos", StringComparison.Ordinal) || eventName.Equals("admin.worldFly.exit", StringComparison.Ordinal))
		{
			if (CanUseInvisible(player))
			{
				return true;
			}
			reasonDetail = "invisible_denied";
			return false;
		}
		if (!EventSecurityPolicy.IsAdminOnlyEvent(eventName))
		{
			return true;
		}
		if ((player?.GetCharacterData()?.AdminLVL).GetValueOrDefault() >= 1)
		{
			return true;
		}
		reasonDetail = "admin_event_denied";
		return false;
	}
}
