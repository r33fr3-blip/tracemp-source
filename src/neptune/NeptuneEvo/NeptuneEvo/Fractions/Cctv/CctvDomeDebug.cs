using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvDomeDebug
{
	private static readonly nLog Log = new nLog("Fractions.Cctv.DomeDebug");

	private static bool Enabled;

	private static readonly List<Marker> Markers = new List<Marker>();

	public static bool IsEnabled => Enabled;

	public static void Toggle(ExtPlayer player)
	{
		if (Enabled)
		{
			ClearAll();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "CCTV-купола скрыты", 4000);
		}
		else
		{
			ShowAll();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"CCTV-купола показаны ({Markers.Count}), радиус {40f:0} м", 5000);
		}
	}

	public static void SyncPlayer(ExtPlayer player)
	{
		if (!(player == null) && player.Exists && Enabled)
		{
			ClientEvents.client_cctv_domeDebug(player, BuildPayloadJson());
		}
	}

	private static void ShowAll()
	{
		ClearAll(notifyClients: false);
		try
		{
			float scale = 40f * 2f;
			Color color = new Color(77, 163, 255, 90);
			foreach (CctvSectorData allSector in Repository.GetAllSectors())
			{
				if (!CctvPointsJsonHelper.HasVec3(allSector.Dome))
				{
					continue;
				}
				CctvVec3 dome = allSector.Dome;
				if (dome != null)
				{
					Vector3 pos = new Vector3(dome.X, dome.Y, dome.Z - 1f);
					Marker marker = NAPI.Marker.CreateMarker(1, pos, new Vector3(), new Vector3(), scale, color, bobUpAndDown: false, 0u);
					if (marker != null)
					{
						Markers.Add(marker);
					}
				}
			}
			Enabled = true;
			BroadcastPayload();
		}
		catch (Exception arg)
		{
			Log.Write($"ShowAll Exception: {arg}");
			ClearAll();
		}
	}

	private static void ClearAll(bool notifyClients = true)
	{
		Enabled = false;
		foreach (Marker marker in Markers)
		{
			try
			{
				if (marker != null && marker.Exists)
				{
					marker.Delete();
				}
			}
			catch
			{
			}
		}
		Markers.Clear();
		if (notifyClients)
		{
			BroadcastClear();
		}
	}

	private static string BuildPayloadJson()
	{
		float r = 40f;
		List<object> list = new List<object>();
		foreach (CctvSectorData allSector in Repository.GetAllSectors())
		{
			if (CctvPointsJsonHelper.HasVec3(allSector.Dome))
			{
				CctvVec3 dome = allSector.Dome;
				if (dome != null)
				{
					list.Add(new
					{
						id = allSector.Id,
						name = (string.IsNullOrWhiteSpace(allSector.Name) ? $"DMV #{allSector.Id}" : allSector.Name),
						x = dome.X,
						y = dome.Y,
						z = dome.Z,
						r = r
					});
				}
			}
		}
		return JsonConvert.SerializeObject(list);
	}

	private static void BroadcastPayload()
	{
		string a = BuildPayloadJson();
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player == null) && player.Exists)
			{
				ClientEvents.client_cctv_domeDebug(player, a);
			}
		}
	}

	private static void BroadcastClear()
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player == null) && player.Exists)
			{
				ClientEvents.client_cctv_domeDebug(player, "[]");
			}
		}
	}
}
