using System;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Character.Cases;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Core.Character.Cases.Events");

	[CustomEvent("CasesUpdate")]
	public async Task CasesUpdate(ExtPlayer player, byte caseId, byte amount)
	{
		if (!InboundArgs.CasesUpdateArgs.TryParse(new object[2] { caseId, amount }, out var dto, out var _))
		{
			return;
		}
		caseId = (byte)dto.A0;
		amount = (byte)dto.A1;
		try
		{
			if (amount >= 1 && amount <= 50)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.CasesData.Cases.ContainsKey(caseId))
				{
					await Repository.Remove(player, caseId, amount);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CasesUpdate Exception: {arg}");
		}
	}
}
