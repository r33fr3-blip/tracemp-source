using System;
using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class CamerasHelper
{
	public static List<object> BuildRows(FractionData? fractionData)
	{
		if (fractionData != null && !AccessHelper.IsAllowedFraction(fractionData.Id))
		{
			return new List<object>
			{
				new
				{
					title = "Нет доступа",
					subtitle = "—"
				}
			};
		}
		return NeptuneEvo.Fractions.Cctv.Repository.BuildTabletRows(fractionData?.Id ?? 0);
	}

	public static void InstallCamera(ExtPlayer player, string payload)
	{
		if (!TryParseCameraSector(payload, out var sectorId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный слот", 3000);
		}
		else
		{
			CctvInstallService.TryStartInstall(player, sectorId, isReinstall: false);
		}
	}

	public static void ReinstallCamera(ExtPlayer player, string payload)
	{
		if (!TryParseCameraSector(payload, out var sectorId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный слот", 3000);
		}
		else
		{
			CctvInstallService.TryStartInstall(player, sectorId, isReinstall: true);
		}
	}

	public static void CancelInstall(ExtPlayer player)
	{
		CctvInstallService.TryCancelInstall(player);
	}

	public static void ViewCamera(ExtPlayer player, string payload)
	{
		if (!TryParseCameraSector(payload, out var sectorId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сектор не найден", 3000);
		}
		else
		{
			SessionManager.TryStart(player, sectorId);
		}
	}

	private static bool TryParseCameraSector(string payload, out uint sectorId)
	{
		sectorId = 0u;
		if (!ModulePayloadParser.TryParse<GovCameraSectorPayload>(payload, out GovCameraSectorPayload result, out string _))
		{
			return false;
		}
		if (result.SectorId == 0)
		{
			return false;
		}
		sectorId = result.SectorId;
		return true;
	}

	public static void NotifySectorStatusChanged()
	{
		BroadcastCamerasInit(isOrg: false);
	}

	public static void NotifyCamerasDataChanged(ExtPlayer? officer, bool broadcastAll)
	{
		if (broadcastAll)
		{
			BroadcastCamerasInit(isOrg: false);
		}
		else
		{
			if (!(officer != null) || !officer.IsCharacterData())
			{
				return;
			}
			FractionMemberData fractionMemberData = officer.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null)
				{
					GovModuleHelpers.LoadCamerasAsync(officer, fractionData, isOrg: false);
				}
			}
		}
	}

	private static void BroadcastCamerasInit(bool isOrg)
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (player == null || !player.IsCharacterData())
				{
					continue;
				}
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null || !AccessHelper.IsAllowedFraction(fractionMemberData.Id))
				{
					continue;
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && (sessionData.WorkData.OnDuty || !Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out var value) || value != FractionsType.Gov))
				{
					FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
					if (fractionData != null)
					{
						GovModuleHelpers.LoadCamerasAsync(player, fractionData, isOrg);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
