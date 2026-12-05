using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public sealed class FractionIdentityService : Script
{
	public static readonly Vector3 Position = new Vector3(-542.65, -194.75, 38.219616);

	private static readonly HashSet<int> Pending = new HashSet<int>();

	private static string Identity(int uuid, int fractionId)
	{
		return $"{uuid}:{fractionId}";
	}

	public static bool HasCertificate(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		int fractionId = player.GetFractionId();
		if (uUID <= 0 || !Manager.GovIds.Contains(fractionId))
		{
			return false;
		}
		string[] array = new string[2] { "inventory", "fastSlots" };
		foreach (string location in array)
		{
			for (int j = 0; j < NeptuneEvo.Chars.Repository.GetMaxSlots(player, location); j++)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, j);
				if (itemData.ItemId == ItemId.FractionCertificate && itemData.SqlId > 0 && itemData.Count > 0 && !itemData.Locked && itemData.Data == Identity(uUID, fractionId))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool CanIssue(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		float num = player.Position.DistanceTo(Position);
		if (player.Exists && sessionData != null && sessionData.IsConnect && sessionData.LoggedIn && characterData != null && characterData.IsAlive && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && !player.IsInVehicle && player.Dimension == 0 && float.IsFinite(num) && num <= 2f)
		{
			return Manager.GovIds.Contains(player.GetFractionId());
		}
		return false;
	}

	[Interaction(ColShapeEnums.FractionCertificate, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		if (!CanIssue(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Удостоверения выдаются действующим сотрудникам государственных фракций", 4000);
		}
		else
		{
			Trigger.OpenConfirmDialog(player, "IssueFractionCertificate", "Получить именное служебное удостоверение?");
		}
	}

	public static void Issue(ExtPlayer player)
	{
		AccountData account = player.GetAccountData();
		CharacterData character = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (account == null || account.AccountId <= 0 || character == null || session == null || !CanIssue(player))
		{
			return;
		}
		if (HasCertificate(player))
		{
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "get_id_card", 1, "fraction_certificate:" + Identity(character.UUID, player.GetFractionId()));
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У вас уже есть действующее служебное удостоверение", 4000);
			return;
		}
		int uuid = character.UUID;
		if (!Pending.Add(uuid))
		{
			return;
		}
		int fractionId = player.GetFractionId();
		string branch = NeptuneEvo.Fractions.Progress.Repository.Branch(fractionId);
		long accountId = account.AccountId;
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int inventorySlots = NeptuneEvo.Chars.Repository.GetMaxSlots(player, "inventory");
		string dataId = $"char_{uuid}";
		string identity = Identity(uuid, fractionId);
		string operation = $"fraction_certificate:{uuid}:{fractionId}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(operation, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operation, "fraction_certificate", uuid, InventoryWriteChannel.OrderedBagKeys(dataId, $"fraction_progress_{accountId}:{branch}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)Valid, ct, "Issue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionIdentityService.cs", 97).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:actor_changed");
					}
					string[] array = new string[2] { "inventory", "fastSlots" };
					foreach (string location in array)
					{
						if ((await ItemLedger.LoadSlotsForUpdateAsync(connection, transaction, dataId, location).ConfigureAwait(continueOnCapturedContext: false)).Exists((ItemLedger.SlotSnap row) => !row.RamOnly && row.ItemId == 693 && row.Count > 0 && row.Data == identity))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:already_issued");
						}
					}
					ItemLedger.CommitPlanResult grant = await ItemLedger.TryCommitPlanAsync(connection, transaction, dataId, "inventory", ItemId.FractionCertificate, 1, identity, inventorySlots, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
					if (!grant.Ok)
					{
						return (Snaps: grant.Snaps, ResultJson: "fail:" + grant.Reason);
					}
					if (branch != null)
					{
						await NeptuneEvo.Fractions.Progress.Repository.RecordInTransactionAsync(connection, transaction, accountId, branch, "get_id_card", 1, operation, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: grant.Snaps, ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "actor_changed" && result.Error != "already_issued" && result.Error != "no_free_slot" && result.Error != "invalid_item" && result.Error != "unknown_item")
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						Pending.Remove(uuid);
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetCharacterData() == character)
						{
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							ExtPlayer player3 = player2;
							int type = ((!result.Ok) ? 1 : 2);
							string msg = (result.Ok ? "Служебное удостоверение выдано" : ((result.Error == "already_issued") ? "У вас уже есть действующее служебное удостоверение" : "Не удалось выдать удостоверение. Проверьте место в инвентаре и повторите попытку."));
							Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 4000);
						}
					}
				}, "Issue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionIdentityService.cs", 116).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		bool Valid()
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetAccountData() == account && player2.GetCharacterData() == character && player2.GetSessionData() == session && player2.GetFractionId() == fractionId)
			{
				return CanIssue(player2);
			}
			return false;
		}
	}
}
