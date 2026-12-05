using System;
using System.Linq;
using System.Threading;
using Localization;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Atms;

public static class ChecksRepossessService
{
	public const int RepossessHours = 72;

	public static void SyncChecksEmptyTracking(AtmData atm)
	{
		if (atm == null)
		{
			return;
		}
		if (!atm.IsOwner() || atm.ChecksLeft > 0)
		{
			if (atm.ChecksEmptySince.HasValue)
			{
				atm.ChecksEmptySince = null;
				atm.IsSave = true;
			}
		}
		else if (!atm.ChecksEmptySince.HasValue)
		{
			atm.ChecksEmptySince = DateTime.Now;
			atm.IsSave = true;
		}
	}

	public static bool IsEmptyTooLong(AtmData atm)
	{
		if (atm == null || !atm.IsOwner() || atm.ChecksLeft > 0 || !atm.ChecksEmptySince.HasValue)
		{
			return false;
		}
		return DateTime.Now >= atm.ChecksEmptySince.Value.AddHours(72.0);
	}

	public static int GetHoursLeft(AtmData atm)
	{
		if (atm == null || !atm.ChecksEmptySince.HasValue)
		{
			return 72;
		}
		TimeSpan timeSpan = atm.ChecksEmptySince.Value.AddHours(72.0) - DateTime.Now;
		if (timeSpan <= TimeSpan.Zero)
		{
			return 0;
		}
		return (int)Math.Ceiling(timeSpan.TotalHours);
	}

	public static string GetDisplayNumber(AtmData atm)
	{
		return (atm.AtmIndex + 1).ToString();
	}

	public static bool TryRepossess(AtmData atm)
	{
		if (!IsEmptyTooLong(atm))
		{
			return false;
		}
		int previousOwnerUuid = atm.OwnerUuid;
		string displayNumber = GetDisplayNumber(atm);
		int atmId = (int)atm.Id;
		return DurableWorkRegistry.Enqueue($"atm:checks-repossess:{atmId}:{previousOwnerUuid}", async (CancellationToken ct) =>
		{
			if (!(await PropertyOwnershipStore.TryCommitAsync($"atm:checks_repossess:{atmId}:{previousOwnerUuid}", OwnershipAssetKind.atm, atmId, previousOwnerUuid, 0, "checks_repossess").ConfigureAwait(continueOnCapturedContext: false)))
			{
				AtmManager.Log.Write($"ATM #{displayNumber} (id={atmId}) repossess CAS failed", nLog.Type.Warn);
				return false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				ProjectRepossessed(atmId, previousOwnerUuid);
			}, "TryRepossess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\ChecksRepossessService.cs", 94).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		});
	}

	public static void ProjectRepossessed(int atmId, int previousOwnerUuid)
	{
		AtmData byId = Repository.GetById(atmId);
		string text = ((byId == null) ? atmId.ToString() : GetDisplayNumber(byId));
		MarketplaceOwnership.ProjectClear(OwnershipAssetKind.atm, atmId, previousOwnerUuid);
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(previousOwnerUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AtmChecksEmptyRepossessed, text), 8000);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 4386, LangFunc.GetText(LangType.Ru, DataName.AtmChecksEmptyRepossessed, text), ServerTime.NowMsk);
			NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(playerByUUID);
			NeptuneEvo.Chars.Repository.PlayerStats(playerByUUID);
		}
		AtmManager.Log.Write($"ATM #{text} (id={atmId}) repossessed: no checks for {72}h", nLog.Type.Warn);
	}

	public static void ProcessAll()
	{
		foreach (AtmData item in Repository.GetAll().ToList())
		{
			try
			{
				TryRepossess(item);
			}
			catch (Exception arg)
			{
				AtmManager.Log.Write($"ProcessAll Exception atm={item?.Id}: {arg}");
			}
		}
	}

	public static void ProcessPlayerLogin(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		foreach (AtmData item in Repository.GetOwned(player).ToList())
		{
			try
			{
				if (!TryRepossess(item) && item.ChecksLeft <= 0)
				{
					SyncChecksEmptyTracking(item);
					string displayNumber = GetDisplayNumber(item);
					int hoursLeft = GetHoursLeft(item);
					string text = LangFunc.GetText(LangType.Ru, DataName.AtmChecksEmptyLoginWarn, displayNumber, hoursLeft);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 8000);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 4386, text, ServerTime.NowMsk);
				}
			}
			catch (Exception arg)
			{
				AtmManager.Log.Write($"ProcessPlayerLogin Exception atm={item?.Id}: {arg}");
			}
		}
	}
}
