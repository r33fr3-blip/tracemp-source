using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Merryweather : Script
{
	private static readonly nLog Log = new nLog("Fractions.Merryweather");

	public static Vector3[] Coords = new Vector3[3]
	{
		new Vector3(2036.511, 2941.482, -63.021739),
		new Vector3(2157.496, 2921.067, -82.19534),
		new Vector3(2038.304, 2935.693, -62.90551)
	};

	public static Vector3[] CoordsToLift = new Vector3[4]
	{
		new Vector3(-144.151, -576.9016, 31.42646),
		new Vector3(2151.268, 2920.965, -62.899879),
		new Vector3(-133.7187, -584.309, 200.7373),
		new Vector3(1048.357, -3097.174, -39.99794)
	};

	public static void OpenLiftMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.openlift(player, 1, "fraction.lift.merryweather");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenLiftMenu Exception: " + ex.ToString());
		}
	}

	[CustomEvent("fraction.lift.merryweather")]
	public static void callback_lift(ExtPlayer player, int floor)
	{
		if (!InboundArgs.fraction_lift_merryweatherArgs.TryParse(new object[1] { floor }, out var dto, out var _))
		{
			return;
		}
		floor = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle)
			{
				return;
			}
			if (sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 5000);
				return;
			}
			string data = (characterData.Gender ? "128_0_true" : "98_0_false");
			if (player.GetFractionId() != 17 && NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Jewelry, data) == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsBadgeFIBorPD), 5000);
				return;
			}
			TeleportDetectMonitor.SetEntityPositionWithReset(player, CoordsToLift[floor] + new Vector3(0.0, 0.0, 1.12));
			Main.PlayerEnterInterior(player, CoordsToLift[floor] + new Vector3(0.0, 0.0, 1.12));
		}
		catch (Exception ex)
		{
			Log.Write("callback_lift Exception: " + ex.ToString());
		}
	}
}
