using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Needs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Consumables;

public static class FoodItemService
{
	private static (int Hunger, int Thirst, int Duration) Profile(ItemId item)
	{
		switch (item)
		{
		case ItemId.CoffeeCup:
			return (Hunger: 0, Thirst: 20, Duration: 5000);
		case ItemId.Burger:
			return (Hunger: 50, Thirst: -10, Duration: 4000);
		case ItemId.Milk:
			return (Hunger: 5, Thirst: 15, Duration: 5000);
		case ItemId.eCola:
			return (Hunger: 0, Thirst: 55, Duration: 5000);
		case ItemId.Meteorite:
			return (Hunger: 38, Thirst: -5, Duration: 4000);
		case ItemId.EgoChaser:
			return (Hunger: 30, Thirst: -10, Duration: 4000);
		case ItemId.ArmyRation:
			return (Hunger: 80, Thirst: 75, Duration: 4000);
		case ItemId.Donuts:
			return (Hunger: 15, Thirst: -20, Duration: 4000);
		case ItemId.Pancakes:
			return (Hunger: 15, Thirst: -10, Duration: 5000);
		case ItemId.Milkshake:
			return (Hunger: 20, Thirst: 35, Duration: 5000);
		case ItemId.PitStopToast:
		case ItemId.LegacyPitStopToast:
			return (Hunger: 20, Thirst: -10, Duration: 4000);
		case ItemId.Shawarma:
			return (Hunger: 50, Thirst: -10, Duration: 4000);
		case ItemId.Pizza:
			return (Hunger: 50, Thirst: -15, Duration: 4000);
		case ItemId.SignoraPic:
			return (Hunger: 100, Thirst: 100, Duration: 5000);
		default:
			return (Hunger: 0, Thirst: 0, Duration: 0);
		}
	}

	public static bool IsFood(ItemId item)
	{
		return Profile(item).Duration > 0;
	}

	public static int GetConditionLimit(ItemId item)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item, out ItemsInfo value))
		{
			return 0;
		}
		return value.ConditionMax.GetValueOrDefault();
	}

	public static string? InitializeGrantData(ItemId item, string? data)
	{
		switch (item)
		{
		case ItemId.AirHorn:
		{
			if (string.IsNullOrWhiteSpace(data))
			{
				return "100";
			}
			if (int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) && result2 >= 0 && result2 <= 100 && result2 % 20 == 0)
			{
				return result2.ToString(CultureInfo.InvariantCulture);
			}
			throw new InventoryPlanFailedException("invalid_charges", "invalid_charges");
		}
		case ItemId.StationaryShield:
		{
			if (string.IsNullOrWhiteSpace(data) || !int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0 || result > 20000)
			{
				return 20000.ToString(CultureInfo.InvariantCulture);
			}
			break;
		}
		}
		if (item == ItemId.Hookah && string.IsNullOrWhiteSpace(data))
		{
			return 1000.ToString(CultureInfo.InvariantCulture);
		}
		int conditionLimit = GetConditionLimit(item);
		if (conditionLimit == 0)
		{
			return data;
		}
		if (string.IsNullOrEmpty(data))
		{
			return SerializeCondition(conditionLimit, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
		}
		if (int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) && result3 >= 0 && result3 <= conditionLimit)
		{
			return SerializeCondition(result3, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
		}
		if (!TryGetConditionPercent(item, data, DateTime.UtcNow, out var _))
		{
			throw new InventoryPlanFailedException("invalid_food_data", "invalid_food_data");
		}
		return data;
	}

	private static string SerializeCondition(int condition, long created)
	{
		return JsonConvert.SerializeObject(new
		{
			c = condition,
			t = created
		});
	}

	public static async Task NormalizeLegacyBagAsync(string dataId)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			throw new InvalidOperationException("Food normalization cannot run on Main");
		}
		if (string.IsNullOrEmpty(dataId))
		{
			return;
		}
		string ids = string.Join(",", from entry in NeptuneEvo.Chars.Repository.ItemsInfo
			where GetConditionLimit(entry.Key) > 0 || entry.Key == ItemId.AirHorn || entry.Key == ItemId.StationaryShield
			select (int)entry.Key);
		if (ids.Length == 0)
		{
			return;
		}
		long started = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(InventoryDomainService.NewOperationKey("food_age", new string[1] { dataId }), "food_age", 0, InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction transaction) =>
		{
			List<(int Id, ItemId Item, string? Data, ulong Version)> rows = new List<(int, ItemId, string, ulong)>();
			await using (MySqlCommand command = new MySqlCommand("SELECT `auto_id`,`item_id`,`item_data`,`row_version` FROM `items_data` WHERE `data_id`=@data AND `item_count`>0 AND `item_id` IN (" + ids + ") FOR UPDATE", connection, transaction))
			{
				command.Parameters.AddWithValue("@data", dataId);
				await using MySqlDataReader reader = await command.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					rows.Add((reader.GetInt32(0), (ItemId)reader.GetInt16(1), reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetUInt64(3)));
				}
			}
			foreach (var item in rows)
			{
				int result = GetConditionLimit(item.Item);
				string value;
				if (item.Item == ItemId.AirHorn || item.Item == ItemId.StationaryShield)
				{
					int result2 = 100;
					if (!string.IsNullOrWhiteSpace(item.Data))
					{
						string[] array = item.Data.Split('_');
						if (array.Length != 2 || !long.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) || result3 < 0 || !int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2) || result2 < 0 || result2 > 100 || (item.Item == ItemId.AirHorn && result2 % 20 != 0))
						{
							continue;
						}
					}
					value = ((item.Item == ItemId.AirHorn) ? result2.ToString(CultureInfo.InvariantCulture) : InitializeGrantData(item.Item, null));
				}
				else
				{
					if (!string.IsNullOrEmpty(item.Data) && (!int.TryParse(item.Data, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) || result < 0 || result > GetConditionLimit(item.Item)))
					{
						continue;
					}
					value = SerializeCondition(result, started);
				}
				await using MySqlCommand command = new MySqlCommand("UPDATE `items_data` SET `item_data`=@next,`row_version`=`row_version`+1 WHERE `auto_id`=@id AND `row_version`=@version AND `item_data`<=>@previous", connection, transaction);
				command.Parameters.AddWithValue("@next", value);
				command.Parameters.AddWithValue("@id", item.Id);
				command.Parameters.AddWithValue("@version", item.Version);
				command.Parameters.AddWithValue("@previous", ((object)item.Data) ?? ((object)DBNull.Value));
				if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					throw new InventoryPlanFailedException("stale_slot", "Food state changed during normalization");
				}
			}
			return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (executeResult.Ok)
		{
			return;
		}
		throw new InventoryPlanFailedException(executeResult.Error ?? "food_age", "Food normalization failed");
	}

	public static bool TryGetConditionPercent(ItemId item, string? data, DateTime nowUtc, out int percent)
	{
		percent = 100;
		int conditionLimit = GetConditionLimit(item);
		if (conditionLimit == 0 || string.IsNullOrEmpty(data))
		{
			return true;
		}
		if (int.TryParse(data, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			if (result < 0 || result > conditionLimit)
			{
				return false;
			}
			percent = (int)Math.Round((double)result * 100.0 / (double)conditionLimit, MidpointRounding.AwayFromZero);
			return true;
		}
		try
		{
			JObject jObject = JObject.Parse(data);
			JToken jToken = jObject["c"] ?? jObject["condition"];
			JToken jToken2 = jObject["createdAtUtc"];
			if (jToken == null || jToken.Type != JTokenType.Integer)
			{
				return false;
			}
			JToken? jToken3 = jObject["t"];
			DateTime result2;
			if (jToken3 != null && jToken3.Type == JTokenType.Integer)
			{
				result2 = DateTimeOffset.FromUnixTimeSeconds(jObject["t"].Value<long>()).UtcDateTime;
			}
			else if (jToken2 != null && jToken2.Type == JTokenType.Date)
			{
				result2 = jToken2.Value<DateTime>().ToUniversalTime();
			}
			else if (jToken2 == null || jToken2.Type != JTokenType.String || !DateTime.TryParse(jToken2.Value<string>(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out result2))
			{
				return false;
			}
			int num = jToken.Value<int>();
			if (num < 0 || num > conditionLimit || result2 > nowUtc.AddMinutes(1.0))
			{
				return false;
			}
			double num2 = Math.Max(0.0, (double)num - Math.Floor(Math.Max(0.0, (nowUtc - result2).TotalMinutes)));
			percent = (int)Math.Round(num2 * 100.0 / (double)conditionLimit, MidpointRounding.AwayFromZero);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int index, InventoryItemData expected)
	{
		ItemId item = expected.ItemId;
		if (!IsFood(item))
		{
			return false;
		}
		(int Hunger, int Thirst, int Duration) profile = Profile(item);
		string data = expected.Data;
		DateTime until = DateTime.UtcNow.AddDays(3.0);
		await ConsumeAndApplyAsync(player, location, index, expected, profile.Duration, (ExtPlayer current, SessionData session) =>
		{
			CharacterData characterData = current.GetCharacterData();
			if (characterData != null)
			{
				session.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
				if (item == ItemId.SignoraPic)
				{
					characterData.Time.SignoraPicUntilUtc = until;
					session.SignoraPicUntilUtc = until;
					ClientEvents.client_addEffect_hud(current, "biolink", (int)(until - DateTime.UtcNow).TotalSeconds);
				}
			}
		}, (ExtPlayer current, SessionData session) => session.TimingsData.NextEat <= DateTime.Now && (item != ItemId.SignoraPic || session.SignoraPicUntilUtc <= DateTime.UtcNow) && TryGetConditionPercent(item, data, DateTime.UtcNow, out var _), (item == ItemId.SignoraPic) ? ((Func<MySqlConnection, MySqlTransaction, int, Task>)((MySqlConnection connection, MySqlTransaction transaction, int uuid) => PersistSignoraAsync(connection, transaction, uuid, until))) : null, (ExtPlayer current, SessionData session) =>
		{
			CharacterData characterData = current.GetCharacterData();
			if (characterData != null && TryGetConditionPercent(item, data, DateTime.UtcNow, out var percent))
			{
				int hungerDelta = ((profile.Hunger > 0) ? ((int)Math.Round((double)(profile.Hunger * percent) / 100.0, MidpointRounding.AwayFromZero)) : profile.Hunger);
				int thirstDelta = ((profile.Thirst > 0) ? ((int)Math.Round((double)(profile.Thirst * percent) / 100.0, MidpointRounding.AwayFromZero)) : profile.Thirst);
				NeptuneEvo.Players.Needs.Repository.Add(current, hungerDelta, thirstDelta);
				characterData.EatTimes++;
				int num;
				switch (item)
				{
				case ItemId.Pizza:
					num = 132;
					break;
				case ItemId.PitStopToast:
				case ItemId.LegacyPitStopToast:
					num = 135;
					break;
				case ItemId.eCola:
					num = 136;
					break;
				case ItemId.Burger:
					num = 138;
					break;
				default:
					num = 0;
					break;
				}
				int num2 = num;
				if (num2 > 0)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(current, num2);
				}
				if (item == ItemId.Milk)
				{
					DispelDrugs(current, session);
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	private static async Task PersistSignoraAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, DateTime until)
	{
		await using MySqlCommand command = new MySqlCommand("UPDATE `characters` SET `time`=JSON_SET(IF(JSON_VALID(`time`) AND JSON_TYPE(`time`)='OBJECT',`time`,'{}'),'$.SignoraPicUntilUtc',@until) WHERE `uuid`=@uuid", connection, transaction);
		command.Parameters.AddWithValue("@until", until.ToString("O", CultureInfo.InvariantCulture));
		command.Parameters.AddWithValue("@uuid", uuid);
		if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			throw new InventoryPlanFailedException("character_missing", "character_missing");
		}
	}

	public static void RestoreEffects(ExtPlayer player)
	{
		FractionRewardItems.RestoreEffect(player);
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			sessionData.SignoraPicUntilUtc = characterData.Time.SignoraPicUntilUtc;
			if (sessionData.SignoraPicUntilUtc > DateTime.UtcNow)
			{
				ClientEvents.client_addEffect_hud(player, "biolink", (int)(sessionData.SignoraPicUntilUtc - DateTime.UtcNow).TotalSeconds);
			}
		}
	}

	private static bool CanAct(ExtPlayer player, SessionData session)
	{
		if (session.IsConnect && !session.CuffedData.Cuffed && !session.DeathData.IsDying && !session.DeathData.InDeath && !session.DeathData.HospitalTransitionStarted && !session.AntiAnimDown)
		{
			return player.Health > 0;
		}
		return false;
	}

	public static async Task<bool> ConsumeAndApplyAsync(ExtPlayer player, string location, int index, InventoryItemData expected, int durationMs, Action<ExtPlayer, SessionData> apply, Func<ExtPlayer, SessionData, bool>? validate = null, Func<MySqlConnection, MySqlTransaction, int, Task>? persist = null, Action<ExtPlayer, SessionData>? afterDuration = null)
	{
		SessionData session = null;
		CharacterData character = null;
		int uuid = 0;
		int playerId = 0;
		int generation = 0;
		int epoch = 0;
		int revision = 0;
		ItemId item = expected.ItemId;
		int sqlId = expected.SqlId;
		string data = expected.Data;
		if (!(await Main.RunOnMainAsync(() =>
		{
			session = player.GetSessionData();
			character = player.GetCharacterData();
			if (session == null || character == null || !CanAct(player, session) || session.ConsumableUsePending || session.MedicalUsePending || index < 0 || index > 32767 || (location != "inventory" && location != "fastSlots") || !NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item, out ItemsInfo value) || value.CanUse == false || (location == "fastSlots" && value.CanQuickSlot == false))
			{
				return false;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, location, index);
			if (itemData.SqlId > 0 && itemData.SqlId == sqlId && itemData.ItemId == item && itemData.Count >= 1 && !(itemData.Data != data) && !itemData.Locked)
			{
				ItemsTrade? itemsTrade = session.ItemsTrade;
				if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemData.SqlId))
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return false;
					}
					if (validate != null && !validate(player, session))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет сейчас нельзя использовать", 3000);
						return false;
					}
					uuid = character.UUID;
					playerId = player.Value;
					generation = session.SessionGeneration;
					epoch = session.DeathData.DeathEpoch;
					revision = ++session.ConsumableUseRevision;
					session.ConsumableUsePending = true;
					return true;
				}
			}
			return false;
		}, "ConsumeAndApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FoodItemService.cs", 270).ConfigureAwait(continueOnCapturedContext: false)) || session == null)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Acknowledge(player, location, index);
			}, "ConsumeAndApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FoodItemService.cs", 302).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		SessionData captured = session;
		bool finalized = false;
		string key = $"consumable:use:{uuid}:{Guid.NewGuid():N}";
		string payload = JsonConvert.SerializeObject(new
		{
			item = item,
			SqlId = sqlId,
			location = location,
			index = index
		});
		bool queued = DurableWorkRegistry.Enqueue(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				List<string> list = InventoryWriteChannel.OrderedBagKeys($"char_{uuid}").ToList();
				if (persist != null)
				{
					list.Add(EconomyWriteCoordinator.Character(uuid));
				}
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "consumable_use", uuid, list, async (MySqlConnection connection, MySqlTransaction transaction) =>
				{
					if (!(await Main.RunOnMainAsync((Func<bool>)ValidateConsumption, "ConsumeAndApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FoodItemService.cs", 330).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled");
					}
					if (persist != null)
					{
						await persist(connection, transaction, uuid).ConfigureAwait(continueOnCapturedContext: false);
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(await MedicalItemService.ConsumeDoseAsync(connection, transaction, $"char_{uuid}", location, (short)index, sqlId, item, 0, 0, null, ValidateConsumption, (ItemLedger.SlotSnap row) => (row.Data ?? "") == (data ?? "")).ConfigureAwait(continueOnCapturedContext: false));
				}, payload, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "stale_slot" && result.Error != "cancelled" && result.Error != "character_missing" && result.Error != "invalid_item" && result.Error != "unknown_item")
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
						if (IsCurrent(out var current))
						{
							bool flag = false;
							try
							{
								uint attachment;
								if (result.Ok && (persist != null || (captured.DeathData.DeathEpoch == epoch && CanAct(current, captured))))
								{
									apply(current, captured);
									if (captured.DeathData.DeathEpoch == epoch && CanAct(current, captured))
									{
										flag = afterDuration != null;
										ClientEvents.blockMove(current, true);
										if (IsFood(item))
										{
											WeaponRepository.RemoveHands(current);
										}
										uint num;
										switch (item)
										{
										case ItemId.CoffeeCup:
											num = Attachments.AttachmentsName.CoffeeCup;
											break;
										case ItemId.Milk:
											num = Attachments.AttachmentsName.Milk;
											break;
										case ItemId.eCola:
										case ItemId.SignoraPic:
											num = Attachments.AttachmentsName.eCola;
											break;
										case ItemId.Meteorite:
											num = Attachments.AttachmentsName.Meteorite;
											break;
										case ItemId.EgoChaser:
										case ItemId.ArmyRation:
											num = Attachments.AttachmentsName.EgoChaser;
											break;
										case ItemId.Donuts:
											num = Attachments.AttachmentsName.Donuts;
											break;
										case ItemId.Pancakes:
											num = Attachments.AttachmentsName.Pancakes;
											break;
										case ItemId.Milkshake:
											num = Attachments.AttachmentsName.Milkshake;
											break;
										case ItemId.Burger:
											num = Attachments.AttachmentsName.Burger;
											break;
										case ItemId.Pizza:
											num = Attachments.AttachmentsName.Pizza;
											break;
										case ItemId.PitStopToast:
										case ItemId.LegacyPitStopToast:
											num = Attachments.AttachmentsName.PitStopToast;
											break;
										case ItemId.Shawarma:
											num = Attachments.AttachmentsName.Shawarma;
											break;
										default:
											num = 0u;
											break;
										}
										attachment = num;
										if (attachment != 0 && !current.IsInVehicle)
										{
											Attachments.AddAttachment(current, attachment);
										}
										(string, string) tuple;
										switch (item)
										{
										case ItemId.CoffeeCup:
											tuple = ("amb@world_human_drinking@coffee@male@idle_a", "idle_a");
											break;
										case ItemId.Milk:
										case ItemId.Milkshake:
											tuple = ("mp_player_intdrink", "loop");
											break;
										case ItemId.eCola:
										case ItemId.SignoraPic:
											tuple = ("amb@code_human_wander_drinking@male@idle_a", "idle_c");
											break;
										case ItemId.Pizza:
										case ItemId.Burger:
										case ItemId.PitStopToast:
										case ItemId.Meteorite:
										case ItemId.EgoChaser:
										case ItemId.ArmyRation:
										case ItemId.Donuts:
										case ItemId.Pancakes:
										case ItemId.LegacyPitStopToast:
										case ItemId.Shawarma:
											tuple = ("mp_player_inteat@burger", "mp_player_int_eat_burger");
											break;
										default:
											tuple = (IsFood(item) ? ("amb@code_human_wander_eating_donut@male@idle_a", "idle_b") : ("amb@code_human_wander_texting_fat@female@enter", "enter"));
											break;
										}
										(string, string) tuple2 = tuple;
										Trigger.PlayTimedUseAnimation(current, tuple2.Item1, tuple2.Item2, 49, durationMs, () =>
										{
											FinishUse(completed: true);
										}, null, skipPlayIfInVehicle: true, () =>
										{
											FinishUse(completed: false);
										});
									}
									GameLog.Items($"usedItem({sqlId})", $"char_{uuid}", (int)item, 1, data ?? "");
								}
								else if (!result.Ok)
								{
									Notify.Send(current, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось использовать предмет", 3000);
								}
								return;
								void FinishUse(bool completed)
								{
									bool flag2 = Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == captured;
									if (attachment != 0)
									{
										if (flag2 && player2.GetCharacterData() == character && captured.ConsumableUseRevision == revision)
										{
											Attachments.RemoveAttachment(player2, attachment);
										}
										else if (!flag2)
										{
											captured.Attachments.Remove(attachment);
										}
									}
									if (!IsSessionCurrent(out var current2))
									{
										if (!flag2 && captured.ConsumableUseRevision == revision)
										{
											captured.ConsumableUsePending = false;
										}
										return;
									}
									try
									{
										if (completed && captured.DeathData.DeathEpoch == epoch && CanAct(current2, captured))
										{
											afterDuration?.Invoke(current2, captured);
										}
									}
									finally
									{
										captured.ConsumableUsePending = false;
										ClientEvents.blockMove(current2, false);
										Acknowledge(current2, location, index);
									}
								}
							}
							finally
							{
								if (!flag)
								{
									captured.ConsumableUsePending = false;
								}
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(current);
								Acknowledge(current, location, index);
							}
						}
						if (captured.ConsumableUseRevision == revision)
						{
							captured.ConsumableUsePending = false;
						}
					}
				}, "ConsumeAndApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FoodItemService.cs", 340).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		if (!queued)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (IsCurrent(out var current))
				{
					captured.ConsumableUsePending = false;
					Acknowledge(current, location, index);
				}
			}, "ConsumeAndApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Consumables\\FoodItemService.cs", 438).ConfigureAwait(continueOnCapturedContext: false);
		}
		return queued;
		bool IsCurrent(out ExtPlayer current)
		{
			if (IsSessionCurrent(out current))
			{
				return captured.ConsumableUsePending;
			}
			return false;
		}
		bool IsSessionCurrent(out ExtPlayer current)
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out current) && current.GetUUID() == uuid && current.GetSessionData() == captured && current.GetCharacterData() == character)
			{
				return captured.ConsumableUseRevision == revision;
			}
			return false;
		}
		bool ValidateConsumption()
		{
			if (!IsCurrent(out var current) || !CanAct(current, captured) || captured.DeathData.DeathEpoch != epoch || (validate != null && !validate(current, captured)))
			{
				return false;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(current, location, index);
			if (itemData.SqlId == sqlId && itemData.ItemId == item && itemData.Count > 0 && itemData.Data == data && !itemData.Locked)
			{
				return !(captured.ItemsTrade?.IsSqlReserved(sqlId) ?? false);
			}
			return false;
		}
	}

	private static void Acknowledge(ExtPlayer player, string location, int index)
	{
		if (player.IsCharacterData() && index >= 0 && index <= 32767)
		{
			ClientEvents.client_inventory_UpdateSlot(player, location, index, JsonConvert.SerializeObject(NeptuneEvo.Chars.Repository.GetItemData(player, location, index)), false);
		}
	}

	private static void DispelDrugs(ExtPlayer player, SessionData session)
	{
		if (session.TimersData.CocaineTimer != null)
		{
			Timers.Stop(session.TimersData.CocaineTimer);
		}
		if (session.TimersData.AlkoResistTimer != null)
		{
			Timers.Stop(session.TimersData.AlkoResistTimer);
		}
		if (session.TimersData.SpankResistTimer != null)
		{
			Timers.Stop(session.TimersData.SpankResistTimer);
		}
		if (session.TimersData.DamageResistTimer != null)
		{
			Timers.Stop(session.TimersData.DamageResistTimer);
		}
		session.TimersData.CocaineTimer = null;
		session.TimersData.AlkoResistTimer = null;
		session.TimersData.SpankResistTimer = null;
		session.TimersData.DamageResistTimer = null;
		session.CocaineEffectData.Count = 0;
		session.AlkoResistData.Time = 0;
		session.SpankResistData.Time = 0;
		session.DamageResistBuff.Percent = 0;
		session.DamageResistBuff.TimeLeft = 0;
		DamageResistHelper.ClearClient(player);
		ClientEvents.stopScreenEffect(player, "PPFilter");
		ClientEvents.stopScreenEffect(player, "DrugsTrevorClownsFight");
		ClientEvents.stopScreenEffect(player, "DrugsMichaelAliensFight");
		ClientEvents.client_removeEffect_Hud(player, "spank");
		ClientEvents.client_removeEffect_Hud(player, "drugs");
		ClientEvents.client_removeEffect_Hud(player, "cocaine");
		ClientEvents.client_removeEffect_Hud(player, "alko");
	}
}
