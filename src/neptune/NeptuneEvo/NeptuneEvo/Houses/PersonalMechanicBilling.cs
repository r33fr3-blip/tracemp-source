using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

public static class PersonalMechanicBilling
{
	private sealed class MechanicOutcome
	{
		[JsonProperty("ownerUuid")]
		public int OwnerUuid { get; set; }

		[JsonProperty("houseId")]
		public int HouseId { get; set; }

		[JsonProperty("price")]
		public long Price { get; set; }

		[JsonProperty("lastPay")]
		public DateTime LastPay { get; set; }

		[JsonProperty("chargeDay")]
		public DateTime ChargeDay { get; set; }
	}

	private sealed class MechanicPayload
	{
		public int HouseId;

		public int OwnerUuid;

		public int BankId;

		public bool Charged;

		public bool Removed;

		public DateTime LastPay;
	}

	private static readonly nLog Log = new nLog("Houses.PersonalMechanicBilling");

	public static void ProcessDailyCharges()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await ProcessDailyChargesAsync(ServerTime.NowMsk.Date).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ProcessDailyCharges Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ProcessDailyCharges", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 27) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("PersonalMechanicBilling SetDefaultTask admit rejected");
		}
	}

	public static async Task ProcessDailyChargesAsync(DateTime? statDate = null)
	{
		DateTime today = (statDate ?? ServerTime.NowMsk).Date;
		DateTime nowMsk = ServerTime.NowMsk;
		DateTime now = new DateTime(nowMsk.Year, nowMsk.Month, nowMsk.Day, nowMsk.Hour, nowMsk.Minute, nowMsk.Second, nowMsk.Kind);
		string scope = $"daily:{today:yyyy-MM-dd}";
		long price = 35000000L;
		List<(int, int, DateTime, int)> list = await Trigger.RunOnMainThreadAsync(() => (from h in HouseManager.Houses
			where h.PersonalMechanic && h.IsOwned
			select (ID: h.ID, OwnerUuid: h.OwnerUuid, PersonalMechanicLastPay: h.PersonalMechanicLastPay, BankID: h.BankID)).ToList(), "ProcessDailyChargesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 53).ConfigureAwait(continueOnCapturedContext: false);
		List<Exception> errors = new List<Exception>();
		foreach (var houseSnap in list)
		{
			try
			{
				if (houseSnap.Item3.Date >= today)
				{
					continue;
				}
				if (houseSnap.Item2 <= 0)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseSnap.Item1);
						if (house != null)
						{
							RemovePersonalMechanic(house, notifyOnline: false);
						}
					}, "ProcessDailyChargesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 70).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				int bankId = await ResolveOwnerBankIdAsync(houseSnap.Item2).ConfigureAwait(continueOnCapturedContext: false);
				List<string> list2 = new List<string> { EconomyWriteCoordinator.House(houseSnap.Item1) };
				if (bankId > 0)
				{
					list2.Add(EconomyWriteCoordinator.Bank(bankId));
				}
				EffectExecutionResult effectExecutionResult = await PayDayEffectStore.ExecuteAsync(scope, $"mechanic:house:{houseSnap.Item1}", list2, async (MySqlConnection conn, MySqlTransaction tx) =>
				{
					if (bankId <= 0)
					{
						EffectResult result;
						await using (MySqlCommand disable = new MySqlCommand("UPDATE `houses` SET `personal_mechanic`=0, `personal_mechanic_last_pay`=NULL WHERE `id`=@id AND `personal_mechanic`=1 AND (`personal_mechanic_last_pay` IS NULL OR `personal_mechanic_last_pay`<@today)", conn, tx))
						{
							disable.Parameters.AddWithValue("@id", houseSnap.Item1);
							disable.Parameters.AddWithValue("@today", today);
							int num = await disable.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							result = new EffectResult
							{
								Status = ((num > 0) ? "applied" : "skipped"),
								PayloadJson = JsonConvert.SerializeObject(new MechanicPayload
								{
									HouseId = houseSnap.Item1,
									OwnerUuid = houseSnap.Item2,
									Charged = false,
									Removed = (num > 0)
								}),
								OutboxActions = ((num > 0) ? new List<EconomyOutboxAction>
								{
									new EconomyOutboxAction
									{
										ActionKey = $"notify:mechanic:{houseSnap.Item1}",
										PayloadJson = JsonConvert.SerializeObject(new
										{
											ownerUuid = houseSnap.Item2,
											houseId = houseSnap.Item1,
											removed = true,
											price = price
										})
									}
								} : new List<EconomyOutboxAction>())
							};
						}
						return result;
					}
					await using (MySqlCommand disable = new MySqlCommand("SELECT `id` FROM `houses` WHERE `id`=@id AND `personal_mechanic`=1 AND (`personal_mechanic_last_pay` IS NULL OR `personal_mechanic_last_pay`<@today) LIMIT 1 FOR UPDATE", conn, tx))
					{
						disable.Parameters.AddWithValue("@id", houseSnap.Item1);
						disable.Parameters.AddWithValue("@today", today);
						object obj = await disable.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						if (obj == null || obj == DBNull.Value)
						{
							return new EffectResult
							{
								Status = "skipped",
								PayloadJson = JsonConvert.SerializeObject(new MechanicPayload
								{
									HouseId = houseSnap.Item1,
									OwnerUuid = houseSnap.Item2,
									BankId = bankId,
									Charged = false
								})
							};
						}
					}
					string payloadJson = JsonConvert.SerializeObject(new
					{
						ownerUuid = houseSnap.Item2,
						houseId = houseSnap.Item1,
						price = price,
						lastPay = now,
						chargeDay = today
					});
					await EconomyLedger.EnqueueInTransaction(conn, tx, $"{scope}:mechanic:house:{houseSnap.Item1}", "bank", bankId, -price, "mechanic", requireFunds: true, new EconomyOutboxAction
					{
						ActionKey = $"mechanic:charged:{scope}:{houseSnap.Item1}",
						PayloadJson = payloadJson
					}, new EconomyOutboxAction
					{
						ActionKey = $"mechanic:unpaid:{scope}:{houseSnap.Item1}",
						PayloadJson = payloadJson
					}).ConfigureAwait(continueOnCapturedContext: false);
					return new EffectResult
					{
						Status = "applied",
						PayloadJson = JsonConvert.SerializeObject(new MechanicPayload
						{
							HouseId = houseSnap.Item1,
							OwnerUuid = houseSnap.Item2,
							BankId = bankId,
							Charged = true,
							LastPay = now
						})
					};
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (string.IsNullOrEmpty(effectExecutionResult.PayloadJson))
				{
					continue;
				}
				MechanicPayload payload = JsonConvert.DeserializeObject<MechanicPayload>(effectExecutionResult.PayloadJson);
				if (payload != null && !payload.Charged)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						SyncMechanicRam(payload);
					}, "ProcessDailyChargesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 203).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				errors.Add(ex);
				Log.Write($"ProcessDailyChargesAsync house {houseSnap.Item1} Exception: {ex}");
			}
		}
		if (errors.Count > 0)
		{
			throw new AggregateException("PersonalMechanicBilling failed", errors);
		}
	}

	public static void RegisterOutboxHandlers()
	{
		EconomyEffects.Register("mechanic:charged:", HandleMechanicChargedAsync);
		EconomyEffects.Register("mechanic:unpaid:", HandleMechanicUnpaidAsync);
	}

	private static async Task HandleMechanicChargedAsync(string effectKey, string? payloadJson)
	{
		MechanicOutcome outcome = ParseOutcome(payloadJson);
		if (outcome == null || outcome.LastPay == default(DateTime))
		{
			return;
		}
		DateTime chargeDay = ((outcome.ChargeDay != default(DateTime)) ? outcome.ChargeDay.Date : outcome.LastPay.Date);
		await using (ServerBD db = ServerDb.OpenMain())
		{
			await db.Houses.Where((global::Database.Houses h) => h.Id == outcome.HouseId && h.PersonalMechanic && (h.PersonalMechanicLastPay == null || h.PersonalMechanicLastPay < chargeDay)).Set((global::Database.Houses h) => h.PersonalMechanicLastPay, outcome.LastPay).UpdateAsync()
				.ConfigureAwait(continueOnCapturedContext: false);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == outcome.HouseId);
			if (house != null && house.PersonalMechanic)
			{
				house.PersonalMechanicLastPay = outcome.LastPay;
				house.IsSave = true;
			}
		}, "HandleMechanicChargedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 242).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await EconomyEffectDelivery.TryClaimAsync(effectKey, outcome.OwnerUuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		string message = LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicDailyCharged, outcome.Price, outcome.HouseId);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			GameLog.Money($"player({outcome.OwnerUuid})", "server", outcome.Price, $"personalMechanicDaily({outcome.HouseId})");
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessageToUuid(outcome.OwnerUuid, 4386, message, ServerTime.NowMsk);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(outcome.OwnerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, message, 6000);
			}
		}, "HandleMechanicChargedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 257).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task HandleMechanicUnpaidAsync(string effectKey, string? payloadJson)
	{
		MechanicOutcome outcome = ParseOutcome(payloadJson);
		if (outcome == null)
		{
			return;
		}
		DateTime chargeDay;
		if (outcome.ChargeDay != default(DateTime))
		{
			chargeDay = outcome.ChargeDay.Date;
		}
		else
		{
			chargeDay = ((outcome.LastPay != default(DateTime)) ? outcome.LastPay.Date : default(DateTime));
		}
		if (chargeDay == default(DateTime))
		{
			return;
		}
		bool dbPersonalMechanic = false;
		DateTime? dbLastPay = null;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			await db.Houses.Where((global::Database.Houses h) => h.Id == outcome.HouseId && h.PersonalMechanic && (h.PersonalMechanicLastPay == null || h.PersonalMechanicLastPay < chargeDay)).Set((global::Database.Houses h) => h.PersonalMechanic, value: false).Set((Expression<Func<global::Database.Houses, DateTime?>>)((global::Database.Houses h) => h.PersonalMechanicLastPay), (DateTime?)null)
				.UpdateAsync()
				.ConfigureAwait(continueOnCapturedContext: false);
			var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from h in db.Houses
				where h.Id == outcome.HouseId
				select new { h.PersonalMechanic, h.PersonalMechanicLastPay }).ConfigureAwait(continueOnCapturedContext: false);
			if (anon != null)
			{
				dbPersonalMechanic = anon.PersonalMechanic;
				dbLastPay = anon.PersonalMechanicLastPay;
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == outcome.HouseId);
			if (house != null && house.PersonalMechanic && (!(house.PersonalMechanicLastPay.Date >= chargeDay) || !(house.PersonalMechanicLastPay != DateTime.MinValue)))
			{
				if (!dbPersonalMechanic)
				{
					RemovePersonalMechanic(house, notifyOnline: true);
				}
				else if (!dbLastPay.HasValue || dbLastPay.Value < chargeDay)
				{
					RemovePersonalMechanic(house, notifyOnline: true);
				}
			}
		}, "HandleMechanicUnpaidAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 309).ConfigureAwait(continueOnCapturedContext: false);
		await EconomyEffectDelivery.TryClaimAsync(effectKey, outcome.OwnerUuid).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static MechanicOutcome? ParseOutcome(string? payloadJson)
	{
		if (string.IsNullOrEmpty(payloadJson))
		{
			return null;
		}
		try
		{
			MechanicOutcome mechanicOutcome = JsonConvert.DeserializeObject<MechanicOutcome>(payloadJson);
			return (mechanicOutcome != null && mechanicOutcome.HouseId > 0) ? mechanicOutcome : null;
		}
		catch (Exception ex)
		{
			Log.Write("ParseOutcome Exception: " + ex.Message);
			return null;
		}
	}

	private static void SyncMechanicRam(MechanicPayload payload)
	{
		House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == payload.HouseId);
		if (house != null && payload.Removed)
		{
			RemovePersonalMechanic(house, notifyOnline: false);
		}
	}

	public static void RemovePersonalMechanic(House house, bool notifyOnline)
	{
		if (house == null || !house.PersonalMechanic)
		{
			return;
		}
		house.PersonalMechanic = false;
		house.PersonalMechanicLastPay = DateTime.MinValue;
		house.IsSave = true;
		if (notifyOnline && house.OwnerUuid > 0)
		{
			string text = LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicRemovedNonPayment, house.ID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessageToUuid(house.OwnerUuid, 4386, text, ServerTime.NowMsk);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(house.OwnerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, text, 8000);
			}
			else
			{
				QueueOfflineRemovalNotify(house.OwnerUuid, house.ID);
			}
		}
	}

	public static void TryFlushPendingRemovalNotify(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			int? num = (from c in serverBD.Characters
				where c.Uuid == characterData.UUID
				select c.PersonalMechanicRemovedHouse).FirstOrDefault();
			if (num.HasValue && !(num <= 0))
			{
				serverBD.Characters.Where((Characters c) => c.Uuid == characterData.UUID).Set((Expression<Func<Characters, int?>>)((Characters c) => c.PersonalMechanicRemovedHouse), (int?)null).Update();
				string text = LangFunc.GetText(LangType.Ru, DataName.PersonalMechanicRemovedNonPaymentOffline, num.Value);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text, 8000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryFlushPendingRemovalNotify Exception: {arg}");
		}
	}

	private static void QueueOfflineRemovalNotify(int ownerUuid, int houseId)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Characters.Where((Characters c) => c.Uuid == ownerUuid).Set((Characters c) => c.PersonalMechanicRemovedHouse, houseId).UpdateAsync();
			}
			catch (Exception arg)
			{
				Log.Write($"QueueOfflineRemovalNotify Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueOfflineRemovalNotify", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 438) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("PersonalMechanicBilling SetDefaultTask admit rejected");
		}
	}

	private static async Task<int> ResolveOwnerBankIdAsync(int ownerUuid)
	{
		int num = await Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				CharacterData characterData = playerByUUID.GetCharacterData();
				if (characterData != null && characterData.Bank > 0)
				{
					return characterData.Bank;
				}
			}
			return 0;
		}, "ResolveOwnerBankIdAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\PersonalMechanicBilling.cs", 462).ConfigureAwait(continueOnCapturedContext: false);
		if (num > 0)
		{
			return num;
		}
		try
		{
			int valueOrDefault;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				valueOrDefault = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
					where c.Uuid == ownerUuid
					select c.Bank).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
			}
			return valueOrDefault;
		}
		catch (Exception arg)
		{
			Log.Write($"ResolveOwnerBankIdAsync Exception: {arg}");
			return 0;
		}
	}
}
