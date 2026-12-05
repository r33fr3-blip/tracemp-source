using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Table.Stock;

public static class AdminMaterialStock
{
	public static void Change(ExtPlayer player, int fractionId, string type, int amount, bool add)
	{
		FractionData stock = Manager.GetFractionData(fractionId);
		SessionData sessionData = player.GetSessionData();
		if (stock == null || sessionData == null || !MaterialSupplyRules.IsType(type) || amount < 0 || amount > Stocks.GetMaxStock(fractionId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "РќРµРІРµСЂРЅРѕРµ РєРѕР»РёС‡РµСЃС‚РІРѕ РјР°С‚РµСЂРёР°Р»РѕРІ РёР»Рё СЃРєР»Р°Рґ С„СЂР°РєС†РёРё.", 4000);
			return;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		int uuid = player.GetUUID();
		string bag = $"Fraction_{fractionId}";
		string key = $"admin:materials:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await LocationHydrationFlight.EnsureAsync(bag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(bag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				InventoryDomainService.ExecuteResult result = await FractionCraftService.ExecuteAsync(key, uuid, fractionId, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemId resource = MaterialSupplyRules.Resource(type);
					string column = FractionCraftService.GetColumn(resource);
					ItemLedger.SlotSnap[] matching = (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "Fraction").ConfigureAwait(continueOnCapturedContext: false)).Where((ItemLedger.SlotSnap row) => !row.RamOnly && row.Count > 0 && MaterialSupplyRules.IsCargo((ItemId)row.ItemId) && MaterialSupplyRules.Type((ItemId)row.ItemId) == type).ToArray();
					using MySqlCommand read = new MySqlCommand("SELECT `" + column + "` FROM fractions WHERE id=@id FOR UPDATE", connection, tx);
					read.Parameters.AddWithValue("@id", fractionId);
					int num = Math.Max(0, Convert.ToInt32(await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)));
					if ((add ? (num + matching.Sum((ItemLedger.SlotSnap row) => (long)row.Count * (long)MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data))) : 0) + amount > Stocks.GetMaxStock(fractionId))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stock_full");
					}
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (!add)
					{
						ItemLedger.SlotSnap[] array = matching;
						foreach (ItemLedger.SlotSnap slotSnap in array)
						{
							ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, bag, "Fraction", slotSnap.SlotId, slotSnap.Count).ConfigureAwait(continueOnCapturedContext: false);
							if (!ledgerResult.Ok)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
							}
							snaps.AddRange(ledgerResult.Snaps);
						}
						using MySqlCommand reset = new MySqlCommand("UPDATE fractions SET `" + column + "`=0 WHERE id=@id", connection, tx);
						reset.Parameters.AddWithValue("@id", fractionId);
						await reset.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					HashSet<int> released = (add ? null : matching.Select((ItemLedger.SlotSnap row) => row.AutoId).ToHashSet());
					(int Count, int Units)[] array2 = new (int, int)[2]
					{
						(amount / 500, 500),
						((amount % 500 > 0) ? 1 : 0, amount % 500)
					};
					for (int num2 = 0; num2 < array2.Length; num2++)
					{
						(int, int) tuple = array2[num2];
						if (tuple.Item1 != 0)
						{
							ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, "Fraction", MaterialSupplyRules.Crate(type), tuple.Item1, MaterialSupplyRules.PartialCrateData(tuple.Item2, ""), NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"], stack: false, 0, initializeFoodData: false, released).ConfigureAwait(continueOnCapturedContext: false);
							if (!commitPlanResult.Ok)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
							}
							snaps.AddRange(commitPlanResult.Snaps);
						}
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, ct, "admin_material_stock").ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						if (result.Ok)
						{
							stock.UpdateLabel();
							foreach (ExtPlayer player4 in NeptuneEvo.Character.Repository.GetPlayers())
							{
								if (player4.GetSessionData()?.InventoryOtherLocationName == bag)
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player4);
								}
							}
							GameLog.Admin(uuid, $"changeStock(fraction={fractionId},type={type},amount={amount},add={add})");
						}
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
						{
							ExtPlayer player3 = player2;
							int type2 = ((!result.Ok) ? 1 : 2);
							string msg = (result.Ok ? "РЎРєР»Р°Рґ С„СЂР°РєС†РёРё РѕР±РЅРѕРІР»С‘РЅ." : ((result.Error == "stock_full") ? "РџСЂРµРІС‹С€РµРЅР° РІРјРµСЃС‚РёРјРѕСЃС‚СЊ СЃРєР»Р°РґР°." : ((result.Error == "no_free_slot") ? "РќР° СЃРєР»Р°РґРµ РЅРµС‚ СЃРІРѕР±РѕРґРЅС‹С… СЏС‡РµРµРє. РњР°С‚РµСЂРёР°Р»С‹ РЅРµ РёР·РјРµРЅРµРЅС‹." : "РќРµ СѓРґР°Р»РѕСЃСЊ РёР·РјРµРЅРёС‚СЊ РјР°С‚РµСЂРёР°Р»С‹ РЅР° СЃРєР»Р°РґРµ.")));
							Notify.Send(player3, (NotifyType)type2, NotifyPosition.BottomCenter, msg, 4000);
						}
					}
				}, ct, "Change", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Stock\\AdminMaterialStock.cs", 78).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			MaxAttempts = int.MaxValue
		});
	}
}
