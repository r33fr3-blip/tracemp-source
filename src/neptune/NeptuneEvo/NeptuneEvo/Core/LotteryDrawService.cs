using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class LotteryDrawService
{
	public sealed class DrawPayload
	{
		public uint LotteryId;

		public int WinnerUuid;

		public uint TicketNo;

		public ulong Jackpot;

		public int TicketCount;

		public double WinChance;

		public string Status = "applied";
	}

	private static readonly nLog Log = new nLog("Core.LotteryDrawService");

	public static void RegisterOutboxHandlers()
	{
		EconomyEffects.Register("notify:lottery:", HandleLotteryNotifyAsync);
	}

	public static async Task<DrawPayload?> RunForHourAsync(DateTime hourBucket)
	{
		DateTime hour = PayDayRunLedger.TruncateHour(hourBucket);
		string scope = PayDayRunLedger.HourScope(hour);
		var (drawPayload, drawFresh) = await RunDrawAsync(scope, hour).ConfigureAwait(continueOnCapturedContext: false);
		if (drawPayload == null)
		{
			return null;
		}
		bool payoutFresh = false;
		if (drawPayload.Status == "applied" && drawPayload.Jackpot != 0 && drawPayload.WinnerUuid > 0)
		{
			payoutFresh = await RunPayoutAsync(scope, drawPayload).ConfigureAwait(continueOnCapturedContext: false);
		}
		await PayDayRunLedger.SetLotteryDone(hour).ConfigureAwait(continueOnCapturedContext: false);
		if (drawPayload.Status == "applied" && drawPayload.Jackpot != 0)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SyncLotteryState(drawPayload);
				if ((drawFresh | payoutFresh) && drawPayload.WinnerUuid > 0)
				{
					AnnounceLottery(drawPayload);
					string text = LangFunc.GetText(LangType.Ru, DataName.LotteryWinner);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessageToUuid(drawPayload.WinnerUuid, 4386, text, ServerTime.NowMsk);
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(drawPayload.WinnerUuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData())
					{
						Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, text, 5000);
					}
				}
			}, "RunForHourAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\LotteryDrawService.cs", 59).ConfigureAwait(continueOnCapturedContext: false);
			if ((drawFresh | payoutFresh) && drawPayload.WinnerUuid > 0)
			{
				await EconomyEffectDelivery.TryClaimAsync($"notify:lottery:{drawPayload.LotteryId}", drawPayload.WinnerUuid).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		else if (drawFresh)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.LotteryAnnouncer));
			}, "RunForHourAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\LotteryDrawService.cs", 86).ConfigureAwait(continueOnCapturedContext: false);
		}
		return drawPayload;
	}

	private static async Task<(DrawPayload? Payload, bool Fresh)> RunDrawAsync(string scope, DateTime hour)
	{
		if (await PayDayRunLedger.IsLotteryDone(hour).ConfigureAwait(continueOnCapturedContext: false))
		{
			(string, string)? tuple = await PayDayEffectStore.TryGetAsync(scope, "lottery:draw").ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.HasValue && !string.IsNullOrEmpty(tuple.Value.Item2))
			{
				return (Payload: JsonConvert.DeserializeObject<DrawPayload>(tuple.Value.Item2), Fresh: false);
			}
			return (Payload: new DrawPayload
			{
				Status = "skipped"
			}, Fresh: false);
		}
		(string, string)? tuple2 = await PayDayEffectStore.TryGetAsync(scope, "lottery:draw").ConfigureAwait(continueOnCapturedContext: false);
		if (tuple2.HasValue && (tuple2.Value.Item1 == "applied" || tuple2.Value.Item1 == "skipped") && !string.IsNullOrEmpty(tuple2.Value.Item2))
		{
			return (Payload: JsonConvert.DeserializeObject<DrawPayload>(tuple2.Value.Item2), Fresh: false);
		}
		EffectExecutionResult effectExecutionResult = await PayDayEffectStore.ExecuteAsync(scope, "lottery:draw", new string[1] { "lottery" }, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			EffectResult result;
			await using (MySqlCommand lockLottery = new MySqlCommand("SELECT `number` FROM `lottery` LIMIT 1 FOR UPDATE", conn, tx))
			{
				object obj = await lockLottery.ExecuteScalarAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (obj == null || obj == DBNull.Value)
				{
					result = new EffectResult
					{
						Status = "skipped",
						PayloadJson = JsonConvert.SerializeObject(new DrawPayload
						{
							Status = "skipped"
						})
					};
				}
				else
				{
					uint lotteryId = Convert.ToUInt32(obj);
					EffectResult effectResult;
					await using (MySqlCommand ticketsCmd = new MySqlCommand("SELECT `ticket`, `player` FROM `lottery_players` WHERE `number`=@id FOR UPDATE", conn, tx))
					{
						ticketsCmd.Parameters.AddWithValue("@id", lotteryId);
						List<(uint Ticket, int Player)> tickets = new List<(uint, int)>();
						await using (MySqlDataReader reader = await ticketsCmd.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
						{
							while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
							{
								tickets.Add((Convert.ToUInt32(reader.GetValue(0)), reader.GetInt32(1)));
							}
						}
						if (tickets.Count == 0)
						{
							effectResult = new EffectResult
							{
								Status = "skipped",
								PayloadJson = JsonConvert.SerializeObject(new DrawPayload
								{
									LotteryId = lotteryId,
									Status = "skipped"
								})
							};
						}
						else
						{
							int index = ThreadSafeRandom.Next(0, tickets.Count);
							(uint, int) tuple3 = tickets[index];
							uint ticketNo = tuple3.Item1;
							int winUuid = tuple3.Item2;
							ulong jackpot = (uint)(350 * tickets.Count);
							double winChance = (double)tickets.FindAll(((uint Ticket, int Player) t) => t.Player == winUuid).Count * 100.0 / (double)tickets.Count;
							DateTime nowMsk = ServerTime.NowMsk;
							await using (MySqlCommand insertDraw = new MySqlCommand("INSERT INTO `economy_ops` (`op_key`,`domain`,`op_type`,`status`,`peer_uuid`,`external_id`,`payload_json`,`result_json`,`created_at`,`updated_at`,`completed_at`) VALUES (@k,'payday','lottery','completed',@w,@lid,JSON_OBJECT('hour_start',@h),JSON_OBJECT('winner_uuid',@w,'ticket_no',@t,'jackpot',@j),@now,@now,@now) ON DUPLICATE KEY UPDATE `peer_uuid`=VALUES(`peer_uuid`), `result_json`=VALUES(`result_json`), `updated_at`=VALUES(`updated_at`), `completed_at`=VALUES(`completed_at`)", conn, tx))
							{
								insertDraw.Parameters.AddWithValue("@k", $"payday:lottery:{lotteryId}");
								insertDraw.Parameters.AddWithValue("@lid", lotteryId);
								insertDraw.Parameters.AddWithValue("@h", hour.ToString("yyyy-MM-ddTHH:mm:ss"));
								insertDraw.Parameters.AddWithValue("@w", winUuid);
								insertDraw.Parameters.AddWithValue("@t", ticketNo);
								insertDraw.Parameters.AddWithValue("@j", jackpot);
								insertDraw.Parameters.AddWithValue("@now", nowMsk);
								await insertDraw.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
							}
							await using (MySqlCommand insertDraw = new MySqlCommand("DELETE FROM `lottery_players` WHERE `number`=@id", conn, tx))
							{
								insertDraw.Parameters.AddWithValue("@id", lotteryId);
								await insertDraw.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
							}
							await using (MySqlCommand insertDraw = new MySqlCommand("UPDATE `lottery` SET `number`=`number`+1", conn, tx))
							{
								await insertDraw.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
							}
							await PayDayRunLedger.SetLotteryDoneInTx(conn, tx, hour).ConfigureAwait(continueOnCapturedContext: false);
							DrawPayload value = new DrawPayload
							{
								LotteryId = lotteryId,
								WinnerUuid = winUuid,
								TicketNo = ticketNo,
								Jackpot = jackpot,
								TicketCount = tickets.Count,
								WinChance = winChance,
								Status = "applied"
							};
							effectResult = new EffectResult
							{
								Status = "applied",
								PayloadJson = JsonConvert.SerializeObject(value),
								OutboxActions = 
								{
									new EconomyOutboxAction
									{
										ActionKey = $"notify:lottery:{lotteryId}",
										PayloadJson = JsonConvert.SerializeObject(value)
									}
								}
							};
						}
					}
					result = effectResult;
				}
			}
			return result;
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(effectExecutionResult.PayloadJson))
		{
			return (Payload: null, Fresh: false);
		}
		return (Payload: JsonConvert.DeserializeObject<DrawPayload>(effectExecutionResult.PayloadJson), Fresh: !effectExecutionResult.AlreadyApplied);
	}

	private static async Task<bool> RunPayoutAsync(string scope, DrawPayload draw)
	{
		string[] entityKeys = new string[1] { EconomyWriteCoordinator.Character(draw.WinnerUuid) };
		EffectExecutionResult exec = await PayDayEffectStore.ExecuteAsync(scope, $"lottery:payout:{draw.LotteryId}", entityKeys, async (MySqlConnection conn, MySqlTransaction tx) =>
		{
			await EconomyLedger.EnqueueInTransaction(conn, tx, $"{scope}:lottery:payout:{draw.LotteryId}", "character", draw.WinnerUuid, (long)draw.Jackpot, "lottery").ConfigureAwait(continueOnCapturedContext: false);
			return new EffectResult
			{
				Status = "applied",
				PayloadJson = JsonConvert.SerializeObject(new
				{
					WinnerUuid = draw.WinnerUuid,
					Amount = (long)draw.Jackpot
				})
			};
		}).ConfigureAwait(continueOnCapturedContext: false);
		if (draw.Jackpot != 0)
		{
			await EconomyLedger.DrainCharacterAsync(draw.WinnerUuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		return !exec.AlreadyApplied;
	}

	private static void SyncLotteryState(DrawPayload payload)
	{
		lock (Lottery.LotteryLock)
		{
			uint num = payload.LotteryId + 1;
			if (Lottery.ID <= num && Lottery.ID != num)
			{
				Lottery.ID = num;
				Lottery.Price = 0u;
				Lottery.LotteryBought = new Dictionary<uint, int>();
			}
		}
	}

	private static void AnnounceLottery(DrawPayload payload)
	{
		GameLog.Money("server", $"player({payload.WinnerUuid})", (long)payload.Jackpot, $"LotteryWin({payload.LotteryId})");
		if (Main.PlayerNames.ContainsKey(payload.WinnerUuid))
		{
			NAPI.Chat.SendChatMessageToAll("~g~[ЛОТЕРЕЯ] " + Main.PlayerNames[payload.WinnerUuid] + " сорвал джекпот в размере " + Wallet.Format((long)payload.Jackpot) + "$ с шансом " + payload.WinChance.ToString("0.##", CultureInfo.InvariantCulture) + "%.");
			NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.LotteryTicketSold, payload.TicketCount, (int)payload.TicketNo));
		}
		else
		{
			NAPI.Chat.SendChatMessageToAll("~g~[ЛОТЕРЕЯ] Из-за технической ошибки, розыгрыш будет проведён через час.");
		}
	}

	private static async Task HandleLotteryNotifyAsync(string effectKey, string? payloadJson)
	{
		if (string.IsNullOrEmpty(payloadJson))
		{
			return;
		}
		DrawPayload payload = JsonConvert.DeserializeObject<DrawPayload>(payloadJson);
		if (payload != null && !(payload.Status != "applied"))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SyncLotteryState(payload);
			}, "HandleLotteryNotifyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\LotteryDrawService.cs", 303).ConfigureAwait(continueOnCapturedContext: false);
			if (payload.WinnerUuid > 0)
			{
				await EconomyEffectDelivery.TryClaimAsync(effectKey, payload.WinnerUuid).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}
}
