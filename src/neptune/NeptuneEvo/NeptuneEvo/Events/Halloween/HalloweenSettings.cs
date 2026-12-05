using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Events.Halloween;

internal sealed class HalloweenSettings
{
	public bool Enabled;

	public bool AdminPreview;

	public string Season = "halloween-2026";

	public DateTime Start = new DateTime(2026, 10, 28, 6, 0, 0);

	public DateTime End = new DateTime(2026, 11, 10, 23, 59, 59);

	public Dictionary<string, int> Rewards = new Dictionary<string, int>();

	public int BloodMoonBites = 5;

	public int BloodMoonStakes = 5;

	public int RiftRotationMinutes = 30;

	public int AnimalsPerZone = 2;

	public int AnimalRespawnMinutes = 15;

	public int AnimalExtractionMilliseconds = 3000;

	public HalloweenAnimalZone[] AnimalZones = Array.Empty<HalloweenAnimalZone>();

	public InventoryDomainService.WarehouseGrantLine[] CollectionRewards = Array.Empty<InventoryDomainService.WarehouseGrantLine>();

	public int Reward(string key)
	{
		if (!Rewards.TryGetValue(key, out var value))
		{
			return 0;
		}
		return Math.Clamp(value, 0, 100000);
	}
}
