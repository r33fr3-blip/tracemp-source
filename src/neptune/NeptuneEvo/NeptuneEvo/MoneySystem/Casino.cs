using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class Casino : Script
{
	private static readonly nLog Log = new nLog("MoneySystem.Casino");

	public static int[] rednums = new int[18]
	{
		1, 3, 5, 7, 9, 12, 14, 16, 18, 19,
		21, 23, 25, 27, 30, 32, 34, 36
	};

	private static Vector3 blipPosition = new Vector3(924.85016, 46.60077, 81.10634);

	public static Vector3[] casinoChecks = new Vector3[7]
	{
		new Vector3(924.85016, 46.60077, 81.10634),
		new Vector3(1090.358, 206.7677, -50.11972),
		new Vector3(1110.729, 225.6086, -50.56078),
		new Vector3(964.423, 58.9255, 111.4331),
		new Vector3(1085.918, 214.6145, -50.32042),
		new Vector3(967.8069, 63.79589, 111.433),
		new Vector3(969.7232, 63.0152, 111.4363)
	};

	public static void OnResourceStart()
	{
		try
		{
			CustomColShape.CreateCylinderColShape(casinoChecks[0], 1f, 2f, 0u, ColShapeEnums.Casino, 2);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(casinoChecks[0].X, casinoChecks[0].Y, casinoChecks[0].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
			NAPI.Marker.CreateMarker(21, casinoChecks[0] + new Vector3(0f, 0f, 0f), new Vector3(), new Vector3(), 0.8f, new Color(255, 255, 255, 60));
			CustomColShape.CreateCylinderColShape(casinoChecks[1], 1f, 2f, 0u, ColShapeEnums.Casino, 3);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Нажмите\n~g~'Взаимодействие'"), new Vector3(casinoChecks[1].X, casinoChecks[1].Y, casinoChecks[1].Z + 1f), 5f, 0.3f, 0, new Color(255, 255, 255));
			NAPI.Marker.CreateMarker(21, casinoChecks[1] + new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 0.8f, new Color(255, 255, 255, 60));
			Main.CreateBlip(new Main.BlipData(679, "Казино", blipPosition, 4, shortRange1: true));
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.Casino, false, false)]
	public static void OnCasino(ExtPlayer player, int interact)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				OnCasino(player, interact);
			}, "OnCasino", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Casino.cs", 85).GetAwaiter().GetResult();
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			switch (interact)
			{
			case 2:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					characterData.InCasino = true;
					TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[1] + new Vector3(0.0, 0.0, 1.12));
					PlaceIpls.SetScene(player, "casino");
				}
				break;
			case 3:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					characterData.InCasino = false;
					PlaceIpls.SetScene(player, string.Empty);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[0] + new Vector3(0.0, 0.0, 1.12));
				}
				break;
			case 4:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					characterData.InCasino = true;
					TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[4] + new Vector3(0.0, 0.0, 1.12));
					PlaceIpls.SetScene(player, "casino");
				}
				break;
			case 5:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					characterData.InCasino = false;
					PlaceIpls.SetScene(player, string.Empty);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[3] + new Vector3(0.0, 0.0, 1.12));
				}
				break;
			case 6:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
						break;
					}
					if ((!Main.DoorsControl.ContainsKey("am_3") || Main.DoorsControl["am_3"]) && player.GetFractionId() != 13)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
						break;
					}
					ClientEvents.pentload(player);
					TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[6] + new Vector3(0.0, 0.0, 1.12));
				}
				break;
			case 7:
				if (!player.IsInVehicle)
				{
					if (sessionData.Following != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyYouFollow), 3000);
					}
					else if ((!Main.DoorsControl.ContainsKey("am_3") || Main.DoorsControl["am_3"]) && player.GetFractionId() != 13)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ClubDoorClosed), 3000);
					}
					else
					{
						TeleportDetectMonitor.SetEntityPositionWithReset(player, casinoChecks[5] + new Vector3(0.0, 0.0, 1.12));
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Interact Exception: " + ex.ToString());
		}
	}
}
