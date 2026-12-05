using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;

namespace NeptuneEvo.Events.Halloween;

internal sealed class HalloweenProgress
{
	public HashSet<int> Found = new HashSet<int>();

	public HashSet<int> Artifacts = new HashSet<int>();

	public HashSet<string> Completions = new HashSet<string>();

	public HashSet<int> RewardedActivities = new HashSet<int>();

	public int Crystals;

	public DateTime BloodMoonRound;

	public string BloodMoonRole = "";

	public int BloodMoonUses;

	public bool CollectionClaimed;

	public int GraveRuns;

	public int DeliveryRuns;

	public int CityRuns;

	public int PhotoRuns;

	public int MonumentRuns;

	public int GraffitiRuns;

	public int EscapeRuns;

	public int ArenaRuns;

	public Vector3? ArenaReturn;

	public int ArenaHealth = 100;

	public int ArenaArmor;

	public DateTime EscapeCooldown;

	public DateTime GraffitiCooldown;

	public int MonumentArmor;

	public DateTime MonumentCooldown;

	public DateTime PhotoCooldown;

	public string PhotoToken = "";

	public int PhotoLocation;

	public DateTime CityCooldown;

	public DateTime DeliveryCooldown;

	public string ActiveActivity = "";

	public DateTime Cooldown;

	public bool InMission;

	internal bool CanClaimCollection
	{
		get
		{
			if (!CollectionClaimed)
			{
				return Enumerable.Range(1, 9).All(Artifacts.Contains);
			}
			return false;
		}
	}

	internal void UpdateCollection()
	{
		if (Crystals >= 20000 || CollectionClaimed)
		{
			Artifacts.Add(9);
		}
		else
		{
			Artifacts.Remove(9);
		}
	}
}
