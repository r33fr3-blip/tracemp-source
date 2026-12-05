using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;

namespace NeptuneEvo.World.RadioPoints;

public class RadioPoints : Script
{
	private static readonly Dictionary<Vector3, (string, float)> _radioPoints = new Dictionary<Vector3, (string, float)>
	{
		[new Vector3(119.54091, -1287.8678, 28.267773)] = ("https://radiorecord.hostingradio.ru/rr_main96.aacp", 20f),
		[new Vector3(-1393.5845, -613.67633, 30.81432)] = ("https://radiorecord.hostingradio.ru/rr_main96.aacp", 30f),
		[new Vector3(-440.06192, 272.55994, 83.01594)] = ("https://radiorecord.hostingradio.ru/rr_main96.aacp", 30f)
	};

	[ServerEvent(Event.ResourceStart)]
	public void Init()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.World.RadioPoints.RadioPoints.Init", () =>
		{
			Init();
		}))
		{
			return;
		}
		foreach (KeyValuePair<Vector3, (string, float)> radioPoint in _radioPoints)
		{
			radioPoint.Deconstruct(out var key, out var value);
			(string, float) tuple = value;
			Vector3 position = key;
			string radioUrl = tuple.Item1;
			float item = tuple.Item2;
			ColShape colShape = NAPI.ColShape.CreateSphereColShape(position, item, 0u);
			colShape.OnEntityEnterColShape += (ColShape shape, Player entity) =>
			{
				if (entity is ExtPlayer player)
				{
					Sounds.Play2d(player, radioUrl, 0.02f);
				}
			};
			colShape.OnEntityExitColShape += (ColShape shape, Player entity) =>
			{
				if (entity is ExtPlayer player)
				{
					Sounds.Stop2d(player);
				}
			};
		}
	}
}
