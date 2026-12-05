using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public static class GovCrimeRestrictions
{
	public static bool IsGovFractionMember(ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return false;
		}
		if (Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out var value))
		{
			return value == FractionsType.Gov;
		}
		return false;
	}

	public static bool BlocksPlayerCrime(ExtPlayer player)
	{
		if (!IsGovFractionMember(player))
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVL == 0;
		}
		return true;
	}

	public static bool NotifyIfBlocked(ExtPlayer player)
	{
		if (!BlocksPlayerCrime(player))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GovCannotUseOrgCrime), 3000);
		return true;
	}
}
