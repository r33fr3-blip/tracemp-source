using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Utils;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class TclSessionStats
{
	private static readonly ConcurrentDictionary<int, int> Kills = new ConcurrentDictionary<int, int>();

	private static readonly ConcurrentDictionary<int, int> Deaths = new ConcurrentDictionary<int, int>();

	private static readonly object SessionLock = new object();

	private static DateTime? _sessionStartMsk;

	private static int _sessionAccumulatedSeconds;

	public static void ResetSession()
	{
		Kills.Clear();
		Deaths.Clear();
		lock (SessionLock)
		{
			_sessionStartMsk = null;
			_sessionAccumulatedSeconds = 0;
		}
	}

	public static void StartSession()
	{
		lock (SessionLock)
		{
			_sessionStartMsk = ServerTime.NowMsk;
			_sessionAccumulatedSeconds = 0;
		}
	}

	public static void StopSession()
	{
		lock (SessionLock)
		{
			if (_sessionStartMsk.HasValue)
			{
				int num = (int)Math.Max(0.0, (ServerTime.NowMsk - _sessionStartMsk.Value).TotalSeconds);
				_sessionAccumulatedSeconds += num;
				_sessionStartMsk = null;
			}
		}
	}

	public static int GetSessionSeconds()
	{
		lock (SessionLock)
		{
			if (!_sessionStartMsk.HasValue)
			{
				return Math.Max(0, _sessionAccumulatedSeconds);
			}
			int num = (int)Math.Max(0.0, (ServerTime.NowMsk - _sessionStartMsk.Value).TotalSeconds);
			return Math.Max(0, _sessionAccumulatedSeconds + num);
		}
	}

	public static void RegisterDeath(ExtPlayer victim, ExtPlayer? killer)
	{
		if (!TclFamilyAccess.IsTclModeEnabled())
		{
			return;
		}
		TclSettings tclSettings = Main.TclSettings;
		if (tclSettings == null)
		{
			return;
		}
		List<int> familyOrganizationIds = tclSettings.FamilyOrganizationIds;
		if (familyOrganizationIds == null || familyOrganizationIds.Count == 0)
		{
			return;
		}
		CharacterData characterData = victim?.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		OrganizationMemberData organizationMemberData = Manager.GetOrganizationMemberData(characterData.UUID);
		if (organizationMemberData == null || !familyOrganizationIds.Contains(organizationMemberData.Id))
		{
			return;
		}
		Deaths.AddOrUpdate(organizationMemberData.Id, 1, (int _, int v) => v + 1);
		if (killer == null || killer == victim || !killer.IsCharacterData())
		{
			return;
		}
		CharacterData characterData2 = killer.GetCharacterData();
		if (characterData2 == null)
		{
			return;
		}
		OrganizationMemberData organizationMemberData2 = Manager.GetOrganizationMemberData(characterData2.UUID);
		if (organizationMemberData2 != null && familyOrganizationIds.Contains(organizationMemberData2.Id))
		{
			Kills.AddOrUpdate(organizationMemberData2.Id, 1, (int _, int v) => v + 1);
		}
	}

	public static int GetKills(int organizationId)
	{
		if (!Kills.TryGetValue(organizationId, out var value))
		{
			return 0;
		}
		return value;
	}

	public static int GetDeaths(int organizationId)
	{
		if (!Deaths.TryGetValue(organizationId, out var value))
		{
			return 0;
		}
		return value;
	}
}
