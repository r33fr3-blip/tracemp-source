using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Jobs.Fishing.Classes;

public class FishSpot
{
	public string? Name { get; set; }

	public float Radius { get; set; }

	public List<ItemId>? Fish { get; set; }

	public Vector3 Center { get; set; }

	public List<SpotPosition> Spots { get; set; } = new List<SpotPosition>();

	public FishSpot(string name, float radius, Vector3 center, List<SpotPosition> spots, List<ItemId> fish)
	{
		Name = name;
		Radius = radius;
		Center = center;
		Spots = spots;
		Fish = fish;
	}

	public void GTAElements()
	{
		NAPI.Blip.CreateBlip(68, Center, 0.77f, 4, Name, byte.MaxValue, 0f, shortRange: true, 0, 0u);
		ExtColShape extColShape = CustomColShape.CreateSphereColShape(Center, Radius, 0u);
		extColShape.OnEntityEnterColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer extPlayer)
			{
				extPlayer.SetData("fish.spot", this);
				NAPI.ClientEvent.TriggerClientEvent(extPlayer, "client::addEffect:hud", "fish", 0);
			}
		};
		extColShape.OnEntityExitColShape += (ColShape s, Player e) =>
		{
			if (e is ExtPlayer extPlayer)
			{
				extPlayer.ResetData("fish.spot");
				NAPI.ClientEvent.TriggerClientEvent(extPlayer, "client::removeEffect:Hud", "fish");
			}
		};
	}
}
