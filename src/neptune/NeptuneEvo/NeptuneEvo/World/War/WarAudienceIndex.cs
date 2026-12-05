using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.World.War.Models;

namespace NeptuneEvo.World.War;

public static class WarAudienceIndex
{
	private sealed class WarAudienceState
	{
		public readonly HashSet<int> InZonePlayerIds = new HashSet<int>();

		public readonly HashSet<int> OnlineAttackRoster = new HashSet<int>();

		public readonly HashSet<int> OnlineDefendRoster = new HashSet<int>();

		public int GracePendingAttack;

		public int GracePendingDefend;
	}

	private static readonly ConcurrentDictionary<ushort, WarAudienceState> ByWar = new ConcurrentDictionary<ushort, WarAudienceState>();

	private static readonly ConcurrentDictionary<int, ushort> PlayerIdToWar = new ConcurrentDictionary<int, ushort>();

	private static WarAudienceState GetOrCreate(ushort warId)
	{
		return ByWar.GetOrAdd(warId, (ushort _) => new WarAudienceState());
	}

	public static void ClearWar(ushort warId)
	{
		if (!ByWar.TryRemove(warId, out WarAudienceState value))
		{
			return;
		}
		foreach (int inZonePlayerId in value.InZonePlayerIds)
		{
			PlayerIdToWar.TryRemove(inZonePlayerId, out var _);
		}
	}

	public static void OnEnteredZone(ExtPlayer player, WarData war)
	{
		if (!(player == null) && war != null)
		{
			GetOrCreate(war.Id).InZonePlayerIds.Add(player.Id);
			PlayerIdToWar[player.Id] = war.Id;
		}
	}

	public static void OnExitedZone(ExtPlayer player, WarData war)
	{
		if (!(player == null) && war != null && ByWar.TryGetValue(war.Id, out WarAudienceState value))
		{
			value.InZonePlayerIds.Remove(player.Id);
			PlayerIdToWar.TryRemove(player.Id, out var _);
		}
	}

	public static void OnGraceBegin(WarData war, bool isAttacking)
	{
		if (war != null)
		{
			WarAudienceState orCreate = GetOrCreate(war.Id);
			if (isAttacking)
			{
				orCreate.GracePendingAttack++;
			}
			else
			{
				orCreate.GracePendingDefend++;
			}
		}
	}

	public static void OnGraceEnd(WarData war, bool isAttacking)
	{
		if (war == null || !ByWar.TryGetValue(war.Id, out WarAudienceState value))
		{
			return;
		}
		if (isAttacking)
		{
			if (value.GracePendingAttack > 0)
			{
				value.GracePendingAttack--;
			}
		}
		else if (value.GracePendingDefend > 0)
		{
			value.GracePendingDefend--;
		}
	}

	public static int CountGracePending(ushort warId, bool isAttack)
	{
		if (!ByWar.TryGetValue(warId, out WarAudienceState value))
		{
			return 0;
		}
		if (!isAttack)
		{
			return value.GracePendingDefend;
		}
		return value.GracePendingAttack;
	}

	public static void ForEachInZone(ushort warId, Action<ExtPlayer> action)
	{
		if (action == null || !ByWar.TryGetValue(warId, out WarAudienceState value))
		{
			return;
		}
		int[] array = value.InZonePlayerIds.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			ExtPlayer playerByID = PlayerLookup.GetPlayerByID(array[i]);
			if (!(playerByID == null) && playerByID.Exists)
			{
				action(playerByID);
			}
		}
	}

	public static void ForEachOnlineRoster(ushort warId, Action<ExtPlayer> action)
	{
		if (action == null || !ByWar.TryGetValue(warId, out WarAudienceState value))
		{
			return;
		}
		int[] array = value.OnlineAttackRoster.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(array[i]);
			if (!(playerByUUID == null) && playerByUUID.Exists)
			{
				action(playerByUUID);
			}
		}
		array = value.OnlineDefendRoster.ToArray();
		foreach (int num in array)
		{
			if (!value.OnlineAttackRoster.Contains(num))
			{
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(num);
				if (!(playerByUUID2 == null) && playerByUUID2.Exists)
				{
					action(playerByUUID2);
				}
			}
		}
	}

	public static void ForEachOnlineWarSide(WarData war, Action<ExtPlayer> action)
	{
		if (war == null || action == null)
		{
			return;
		}
		if (war.Type == WarType.Gangs || war.Type == WarType.Mafia)
		{
			if (war.AttackingId > 0)
			{
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(war.AttackingId, action);
			}
			if (war.ProtectingId > 0 && war.ProtectingId != war.AttackingId)
			{
				NeptuneEvo.Fractions.Manager.ForEachOnlineFractionMember(war.ProtectingId, action);
			}
			return;
		}
		if (war.AttackingId > 0)
		{
			foreach (ExtPlayer item in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(war.AttackingId))
			{
				action(item);
			}
		}
		if (war.ProtectingId <= 0 || war.ProtectingId == war.AttackingId)
		{
			return;
		}
		foreach (ExtPlayer item2 in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(war.ProtectingId))
		{
			action(item2);
		}
	}

	public static void RebuildOnlineRoster(WarData war)
	{
		if (war == null)
		{
			return;
		}
		WarAudienceState orCreate = GetOrCreate(war.Id);
		orCreate.OnlineAttackRoster.Clear();
		orCreate.OnlineDefendRoster.Clear();
		if (war.Type == WarType.Gangs)
		{
			if (CaptureMapGangActions.TryGetExtras(war.Id, out CaptureMapGangActions.GangWarExtras extras) && extras != null)
			{
				AddOnlineUuids(orCreate.OnlineAttackRoster, extras.SelectedMemberUuids);
				AddOnlineUuids(orCreate.OnlineDefendRoster, extras.DefenderMemberUuids);
			}
		}
		else if (war.Type == WarType.OrgWarZone)
		{
			if (FamilyCaptureConfig.IsLimitedComposition(war.Composition))
			{
				FamilyWarExtrasStore.Extras orEmpty = FamilyWarExtrasStore.GetOrEmpty(war);
				AddOnlineUuids(orCreate.OnlineAttackRoster, orEmpty.SelectedMemberUuids);
				AddOnlineUuids(orCreate.OnlineDefendRoster, orEmpty.DefenderMemberUuids);
			}
			else
			{
				AddOnlineOrgMembers(orCreate.OnlineAttackRoster, war.AttackingId);
				AddOnlineOrgMembers(orCreate.OnlineDefendRoster, war.ProtectingId);
			}
		}
	}

	public static void OnPlayerSpawn(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		int uUID = player.GetUUID();
		if (uUID <= 0)
		{
			return;
		}
		foreach (WarData value in Repository.Wars.Values)
		{
			if (value.Type == WarType.Gangs)
			{
				if (CaptureMapGangActions.TryGetExtras(value.Id, out CaptureMapGangActions.GangWarExtras extras) && extras != null)
				{
					WarAudienceState orCreate = GetOrCreate(value.Id);
					if ((extras.SelectedMemberUuids ?? Array.Empty<int>()).Contains(uUID))
					{
						orCreate.OnlineAttackRoster.Add(uUID);
					}
					if ((extras.DefenderMemberUuids ?? Array.Empty<int>()).Contains(uUID))
					{
						orCreate.OnlineDefendRoster.Add(uUID);
					}
				}
			}
			else
			{
				if (value.Type != WarType.OrgWarZone)
				{
					continue;
				}
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData != null && (organizationMemberData.Id == value.AttackingId || organizationMemberData.Id == value.ProtectingId) && FamilyWarExtrasStore.IsPlayerInFamilyWarRoster(player, value))
				{
					WarAudienceState orCreate2 = GetOrCreate(value.Id);
					if (organizationMemberData.Id == value.AttackingId)
					{
						orCreate2.OnlineAttackRoster.Add(uUID);
					}
					else
					{
						orCreate2.OnlineDefendRoster.Add(uUID);
					}
				}
			}
		}
	}

	public static void OnPlayerDisconnect(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int uUID = player.GetUUID();
		if (uUID <= 0)
		{
			return;
		}
		foreach (WarAudienceState value in ByWar.Values)
		{
			value.OnlineAttackRoster.Remove(uUID);
			value.OnlineDefendRoster.Remove(uUID);
		}
	}

	public static void OnPlayerSideChanged(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int uUID = player.GetUUID();
		if (uUID > 0)
		{
			foreach (WarAudienceState value in ByWar.Values)
			{
				value.OnlineAttackRoster.Remove(uUID);
				value.OnlineDefendRoster.Remove(uUID);
			}
		}
		if (player.IsCharacterData())
		{
			OnPlayerSpawn(player);
		}
	}

	private static void AddOnlineUuids(HashSet<int> target, int[]? uuids)
	{
		if (uuids == null || uuids.Length == 0)
		{
			return;
		}
		foreach (int num in uuids)
		{
			if (num > 0 && !(Main.GetPlayerByUUID(num) == null))
			{
				target.Add(num);
			}
		}
	}

	private static void AddOnlineOrgMembers(HashSet<int> target, int orgId)
	{
		if (orgId <= 0)
		{
			return;
		}
		foreach (ExtPlayer item in NeptuneEvo.Organizations.Manager.GetMembersInOrganization(orgId))
		{
			int uUID = item.GetUUID();
			if (uUID > 0)
			{
				target.Add(uUID);
			}
		}
	}
}
