using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.World;

public static class PlaceIpls
{
	public static void Initialize(ExtPlayer player, string group, IEnumerable<string> variants)
	{
		if (string.IsNullOrWhiteSpace(group))
		{
			throw new ArgumentException("IPL group is required", "group");
		}
		string[] array = variants.Distinct().ToArray();
		if (array.Any(string.IsNullOrWhiteSpace))
		{
			throw new ArgumentException("IPL names are required", "variants");
		}
		Trigger.ClientEvent(player, "placeIpls.init", group, JsonConvert.SerializeObject(array));
	}

	public static void Request(ExtPlayer player, string group, string name)
	{
		if (string.IsNullOrWhiteSpace(group) || string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("IPL group and name are required");
		}
		Trigger.ClientEvent(player, "placeIpls.request", group, name);
	}

	public static void ResetContext(ExtPlayer player)
	{
		CustomColShape.ClearPlayerInteractionState(player);
		Trigger.ClientEvent(player, "client.interaction.dimReset");
	}

	public static void SetScene(ExtPlayer player, string scene)
	{
		Trigger.ClientEvent(player, "world.scene", scene);
	}

	public static void Unload(ExtPlayer player, string group)
	{
		Trigger.ClientEvent(player, "placeIpls.unloadAll", group);
	}
}
