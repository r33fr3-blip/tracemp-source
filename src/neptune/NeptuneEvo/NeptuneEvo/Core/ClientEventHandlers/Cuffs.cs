using System;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Cuffs : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.Cuffs");

	[CustomEvent("playerPressCuffBut")]
	public void ClientEvent_playerPressCuffBut(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && (characterData.AdminLVL != 0 || player.IsFractionAccess(RankToAccess.Cuff, notify: false) || (player.IsOrganizationAccess(RankToAccess.Cuff) && !GovCrimeRestrictions.BlocksPlayerCrime(player))))
			{
				FractionCommands.playerPressCuffBut(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_playerPressCuffBut Exception: " + ex.ToString());
		}
	}

	[CustomEvent("cuffUpdate")]
	public void ClientEvent_cuffUpdate(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.CuffedData != null && sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !(sessionData.AttachToVehicle != null) && !(player.Vehicle != null))
			{
				if (sessionData.Following != null)
				{
					FractionCommands.EnsureCuffClientLocks(player);
				}
				else
				{
					FractionCommands.ApplyCuffPresentation(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_cuffUpdate Exception: " + ex.ToString());
		}
	}
}
