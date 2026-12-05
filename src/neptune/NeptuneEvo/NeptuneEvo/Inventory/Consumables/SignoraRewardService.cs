using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class SignoraRewardService
{
	private const int RequiredSelfRevives = 100;

	private static readonly nLog Log = new nLog("Inventory.SignoraRewardService");

	public static void RecordSuccess(int playerId, int generation, int uuid, int deathEpoch, CharacterData character, SessionData session, string selfReviveOperationKey)
	{
		if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player) || player.GetUUID() != uuid || player.GetCharacterData() != character || player.GetSessionData() != session || session.DeathData.DeathEpoch != deathEpoch || session.DeathData.InDeath || session.DeathData.IsDying || !character.IsAlive || (character.Time.SelfReviveCount >= 100 && character.Time.SignoraPicAwarded))
		{
			return;
		}
		string key = "signora:selfrevive:" + selfReviveOperationKey;
		string warehouse = $"warehouse_{uuid}";
		List<string> keys = InventoryWriteChannel.OrderedBagKeys(warehouse).ToList();
		keys.Add(EconomyWriteCoordinator.Character(uuid));
		string payload = JsonConvert.SerializeObject(new { uuid, deathEpoch, selfReviveOperationKey });
		bool finalized = false;
		Func<CancellationToken, Task<bool>> work = async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				int count = 0;
				bool awarded = false;
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "self_revive_progress", uuid, keys, async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					using MySqlCommand read = new MySqlCommand("SELECT IF(JSON_VALID(`time`) AND JSON_TYPE(`time`)='OBJECT',`time`,'{}') FROM `characters` WHERE `uuid`=@uuid FOR UPDATE", connection, transaction);
					read.Parameters.AddWithValue("@uuid", uuid);
					object obj = await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					if (obj == null)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:character_missing");
					}
					JObject jObject2 = JObject.Parse(Convert.ToString(obj));
					count = Math.Min(100, Math.Clamp(jObject2["SelfReviveCount"]?.ToObject<int>() ?? 0, 0, 100) + 1);
					awarded = jObject2["SignoraPicAwarded"]?.ToObject<bool>() ?? false;
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (count == 100 && !awarded)
					{
						ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, transaction, warehouse, "warehouse", ItemId.SignoraPic, 1, null, 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
						if (!commitPlanResult.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
						}
						snaps.AddRange(commitPlanResult.Snaps);
						awarded = true;
					}
					using MySqlCommand update = new MySqlCommand("UPDATE `characters` SET `time`=JSON_SET(IF(JSON_VALID(`time`) AND JSON_TYPE(`time`)='OBJECT',`time`,'{}'),'$.SelfReviveCount',@count,'$.SignoraPicAwarded',JSON_EXTRACT(@awarded,'$')) WHERE `uuid`=@uuid", connection, transaction);
					update.Parameters.AddWithValue("@uuid", uuid);
					update.Parameters.AddWithValue("@count", count);
					update.Parameters.AddWithValue("@awarded", awarded ? "true" : "false");
					await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, payload, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok)
				{
					return result.Error == "character_missing";
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				bool result2;
				await using (ServerBD db = ServerDb.OpenMain())
				{
					JObject jObject = JObject.Parse((await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from row in db.Characters
						where row.Uuid == uuid
						select row.Time, ct).ConfigureAwait(continueOnCapturedContext: false)) ?? "{}");
					count = jObject["SelfReviveCount"]?.ToObject<int>() ?? 0;
					awarded = jObject["SignoraPicAwarded"]?.ToObject<bool>() ?? false;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!finalized)
						{
							finalized = true;
							if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && player2.GetSessionData() == session)
							{
								character.Time.SelfReviveCount = Math.Max(character.Time.SelfReviveCount, count);
								character.Time.SignoraPicAwarded |= awarded;
								if (result.Snaps.Any((ItemLedger.MutationSnap snap) => !snap.Deleted && snap.ItemId == 647))
								{
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "За 100 успешных самореанимаций вы получили Сигнора-Пик на склад", 5000);
								}
							}
						}
					}, "RecordSuccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\SignoraRewardService.cs", 89).ConfigureAwait(continueOnCapturedContext: false);
					result2 = true;
				}
				return result2;
			}
		};
		DurableWorkOptions options = new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		};
		if (!DurableWorkRegistry.Enqueue(key, work, options))
		{
			Log.Write($"Self revival progress queue rejected uuid={uuid} operation={key}", nLog.Type.Error);
			EconomyGrants.ScheduleCharacterCredit(key, work, options);
		}
	}
}
