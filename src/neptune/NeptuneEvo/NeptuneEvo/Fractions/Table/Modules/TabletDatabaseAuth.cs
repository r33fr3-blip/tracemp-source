using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class TabletDatabaseAuth
{
	private static bool TryAuthorizeBase(ExtPlayer player, RankToAccess required, string denyError, out string? error)
	{
		error = null;
		if (player == null || !player.IsCharacterData())
		{
			error = "no_character";
			return false;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "not_in_fraction";
			return false;
		}
		if (!WantedTrackingService.HasDatabaseModule(fractionMemberData.Id))
		{
			error = "no_database_module";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		if (!player.IsFractionAccess(required, notify: false))
		{
			error = denyError;
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			error = "no_session";
			return false;
		}
		if (!sessionData.WorkData.OnDuty && Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out var value) && value == FractionsType.Gov)
		{
			error = "off_duty";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
			return false;
		}
		return true;
	}

	public static bool TryAuthorizeDatabase(ExtPlayer player, out string? error)
	{
		return TryAuthorizeBase(player, RankToAccess.Database, "no_database_access", out error);
	}

	public static bool TryAuthorize(ExtPlayer player, out string? error)
	{
		return TryAuthorizeBase(player, RankToAccess.Su, "no_su_access", out error);
	}

	public static bool TryAuthorizeTicket(ExtPlayer player, out string? error)
	{
		error = null;
		if (player == null || !player.IsCharacterData())
		{
			error = "no_character";
			return false;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "not_in_fraction";
			return false;
		}
		if (!WantedTrackingService.HasDatabaseModule(fractionMemberData.Id))
		{
			error = "no_database_module";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		if (!player.IsFractionAccess(RankToAccess.Ticket, notify: false) && !player.IsFractionAccess(RankToAccess.Su, notify: false))
		{
			error = "no_ticket_access";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			error = "no_session";
			return false;
		}
		if (!sessionData.WorkData.OnDuty && Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out var value) && value == FractionsType.Gov)
		{
			error = "off_duty";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
			return false;
		}
		return true;
	}

	public static bool IsPoliceDatabaseFraction(int fractionId)
	{
		if (!Configs.IsFractionPolic(fractionId))
		{
			return fractionId == 9;
		}
		return true;
	}

	public static bool TryAuthorizePoliceDatabase(ExtPlayer player, out string? error)
	{
		if (!TryAuthorizeDatabase(player, out error))
		{
			return false;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			error = "not_in_fraction";
			return false;
		}
		if (!IsPoliceDatabaseFraction(fractionMemberData.Id))
		{
			error = "not_police_fraction";
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		return true;
	}
}
