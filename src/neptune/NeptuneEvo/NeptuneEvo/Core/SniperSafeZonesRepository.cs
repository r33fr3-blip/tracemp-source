using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class SniperSafeZonesRepository : Script
{
	public struct SniperSafeZoneConfig
	{
		public Vector3 Position;

		public float Radius;

		public float Height;
	}

	private static readonly nLog Log = new nLog("Core.SniperSafeZones");

	private static readonly List<SniperSafeZoneConfig> ZoneConfigs = new List<SniperSafeZoneConfig>();

	private static readonly List<ExtColShape> ZoneColShapes = new List<ExtColShape>();

	public static void AddZone(Vector3 position, float radius, float height = 10f)
	{
		ZoneConfigs.Add(new SniperSafeZoneConfig
		{
			Position = position,
			Radius = radius,
			Height = height
		});
		ExtColShape item = CustomColShape.CreateCylinderColShape(position, radius, height, 0u, ColShapeEnums.SniperSafeZone, ZoneColShapes.Count + 1);
		ZoneColShapes.Add(item);
	}

	public static void CreateDefaultZones()
	{
		if (ZoneColShapes.Count <= 0)
		{
			for (int i = 0; i < ZoneConfigs.Count; i++)
			{
				SniperSafeZoneConfig sniperSafeZoneConfig = ZoneConfigs[i];
				ExtColShape item = CustomColShape.CreateCylinderColShape(sniperSafeZoneConfig.Position, sniperSafeZoneConfig.Radius, sniperSafeZoneConfig.Height, 0u, ColShapeEnums.SniperSafeZone, i + 1);
				ZoneColShapes.Add(item);
			}
		}
	}

	[Interaction(ColShapeEnums.SniperSafeZone, true, false)]
	public void InSniperSafeZone(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.InsideSniperSafeZone = index;
			SafeZones.UpdateSniperProtected(player);
		}
	}

	[Interaction(ColShapeEnums.SniperSafeZone, false, true)]
	public void OutSniperSafeZone(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			if (sessionData.InsideSniperSafeZone == index)
			{
				sessionData.InsideSniperSafeZone = -1;
			}
			SafeZones.UpdateSniperProtected(player);
		}
	}

	[CustomEvent("inSniperSafeZone")]
	public void ClientInSniperSafeZone(ExtPlayer player, int zoneId)
	{
		if (!InboundArgs.inSniperSafeZoneArgs.TryParse(new object[1] { zoneId }, out var dto, out var _))
		{
			return;
		}
		zoneId = dto.A0;
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && zoneId >= 0 && zoneId <= 64)
		{
			sessionData.InsideRedZone = zoneId;
			SafeZones.UpdateSniperProtected(player);
			NeptuneEvo.Events.HummerWars.Repository.SyncVzhFlag(player);
			if (zoneId == 1)
			{
				WeaponRepository.TryHolsterIfEventBanned(player);
			}
		}
	}

	[CustomEvent("outSniperSafeZone")]
	public void ClientOutSniperSafeZone(ExtPlayer player, int zoneId)
	{
		if (!InboundArgs.outSniperSafeZoneArgs.TryParse(new object[1] { zoneId }, out var dto, out var _))
		{
			return;
		}
		zoneId = dto.A0;
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			if (sessionData.InsideRedZone == zoneId)
			{
				sessionData.InsideRedZone = -1;
			}
			if (zoneId == 1 && sessionData.InsideSniperSafeZone == 1)
			{
				sessionData.InsideSniperSafeZone = -1;
			}
			SafeZones.UpdateSniperProtected(player);
			NeptuneEvo.Events.HummerWars.Repository.SyncVzhFlag(player);
		}
	}
}
