using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Fractions.FortMaterials;

public static class FortBattleRoster
{
	public static readonly Vector3 Center = new Vector3(-2144.5466, 3079.7632, 42.7867);

	private static readonly Dictionary<int, List<int>> Claimed = new Dictionary<int, List<int>>
	{
		[1] = new List<int>(),
		[2] = new List<int>()
	};

	private static readonly Dictionary<int, List<int>> Waiting = new Dictionary<int, List<int>>
	{
		[1] = new List<int>(),
		[2] = new List<int>()
	};

	private static readonly Dictionary<int, int> Deaths = new Dictionary<int, int>();

	private static readonly HashSet<int> AwaitingHospital = new HashSet<int>();

	private static string window = "";

	private static int Side(ExtPlayer player)
	{
		if (!NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(player.GetFractionId()))
		{
			return 2;
		}
		return 1;
	}

	private static bool Eligible(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.IsConnect && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.DemorganTime == 0 && characterData.ArrestTime == 0)
			{
				if (!NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(player.GetFractionId()))
				{
					if (!MaterialSupplyRules.IsGang(player.GetFractionId()))
					{
						OrganizationData organizationData = player.GetOrganizationData();
						if (organizationData != null && MaterialPerks.CanAttack(organizationData))
						{
							return player.IsOrganizationAccess(RankToAccess.OrgCrime, notify: false);
						}
						return false;
					}
					return player.IsFractionAccess(RankToAccess.SupplyParticipant, notify: false);
				}
				return player.IsFractionAccess(RankToAccess.SupplyParticipant, notify: false);
			}
		}
		return false;
	}

	private static bool InZone(ExtPlayer player)
	{
		if (Repository.IsActive && player.Dimension == 0)
		{
			return player.Position.DistanceTo(Center) <= 800f;
		}
		return false;
	}

	internal static bool IsParticipant(ExtPlayer player, int side)
	{
		if (window == Repository.Window(ServerTime.NowMsk) && InZone(player) && Eligible(player) && Side(player) == side && Claimed.TryGetValue(side, out List<int> value) && value.Contains(player.GetUUID()))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.IsConnect && sessionData.IsFortParticipant)
			{
				return !sessionData.IsFortPassive;
			}
			return false;
		}
		return false;
	}

	private static void Flags(ExtPlayer player, bool participant, bool passive)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && (sessionData.IsFortParticipant != participant || sessionData.IsFortPassive != passive))
		{
			sessionData.IsFortParticipant = participant;
			sessionData.IsFortPassive = passive;
			NeptuneEvo.Fractions.SupplyCombat.Repository.SyncFlags(player);
		}
	}

	public static void Update()
	{
		string text = Repository.Window(ServerTime.NowMsk);
		if (window != text)
		{
			window = text;
			Deaths.Clear();
			AwaitingHospital.Clear();
			foreach (List<int> item in Claimed.Values.Concat(Waiting.Values))
			{
				item.Clear();
			}
		}
		ExtPlayer[] array = (from p in NeptuneEvo.Character.Repository.GetPlayers()
			where p.Exists && p.GetSessionData() != null && p.GetUUID() > 0
			select p).ToArray();
		ExtPlayer[] array2 = array;
		foreach (ExtPlayer extPlayer in array2)
		{
			SessionData sessionData = extPlayer.GetSessionData();
			if (!sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)
			{
				AwaitingHospital.Remove(extPlayer.GetUUID());
			}
			else if (sessionData.IsFortParticipant)
			{
				AwaitingHospital.Add(extPlayer.GetUUID());
			}
		}
		int[] array3 = new int[2] { 1, 2 };
		foreach (int side in array3)
		{
			Dictionary<int, ExtPlayer> eligible = array.Where((ExtPlayer p) => InZone(p) && Eligible(p) && Side(p) == side && (!Main.ServerSettings.SupplyRkEnabled || !Deaths.TryGetValue(p.GetUUID(), out var value) || value <= Main.ServerSettings.SupplyRkLimit)).ToDictionary((ExtPlayer p) => p.GetUUID());
			Claimed[side].RemoveAll((int uuid) => !eligible.ContainsKey(uuid));
			Waiting[side].RemoveAll((int uuid) => !eligible.ContainsKey(uuid));
			int limit;
			if (Main.ServerSettings.SupplyParticipantLimit > 0)
			{
				limit = Main.ServerSettings.SupplyParticipantLimit;
			}
			else
			{
				limit = ((side == 1) ? Main.ServerSettings.SupplyGovParticipantLimit : Main.ServerSettings.SupplyCrimeParticipantLimit);
			}
			foreach (int item2 in eligible.Keys.Where((int uuid) => !Claimed[side].Contains(uuid)))
			{
				RosterLogic.EnqueueWaiting(Waiting[side], item2);
			}
			int promotedUuid;
			while (RosterLogic.TryPromoteFromWaiting(Waiting[side], Claimed[side], limit, eligible.ContainsKey, out promotedUuid))
			{
			}
		}
		array2 = array;
		foreach (ExtPlayer extPlayer2 in array2)
		{
			bool flag = Claimed[Side(extPlayer2)].Contains(extPlayer2.GetUUID());
			Flags(extPlayer2, flag, InZone(extPlayer2) && !flag);
		}
	}

	public static void OnDeath(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		SessionData? sessionData = player.GetSessionData();
		if ((sessionData != null && sessionData.IsFortParticipant) || AwaitingHospital.Remove(uUID))
		{
			AwaitingHospital.Remove(uUID);
			Deaths[uUID] = ((!Deaths.TryGetValue(uUID, out var value)) ? 1 : (value + 1));
			Claimed[Side(player)].Remove(uUID);
			Waiting[Side(player)].Remove(uUID);
			Flags(player, participant: false, InZone(player));
		}
	}

	public static void Disconnect(ExtPlayer player)
	{
		foreach (List<int> item in Claimed.Values.Concat(Waiting.Values))
		{
			item.Remove(player.GetUUID());
		}
	}
}
