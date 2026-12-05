using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.NewCasino;

public static class WheelSpinService
{
	public sealed class BeginResult
	{
		public bool Ok;

		public string? Error;

		public SpinData? Spin;
	}

	public sealed class SpinData
	{
		public string Id = "";

		public int Uuid;

		public int WheelSlot;

		public WheelPrizeService.Reward Reward;
	}

	private sealed class Actor
	{
		public int PlayerId;

		public int Generation;

		public int Uuid;

		public long AccountId;

		public int CooldownHours;
	}

	private sealed class AccountState
	{
		public DateTime? NextFreeUtc;

		public int TokenCount;

		public long SpinCount;

		public bool Pending;
	}

	private sealed class Penny
	{
		public int SqlId;

		public short Slot;

		public int Count;

		public ulong Version;
	}

	private sealed class StoredSpin
	{
		public SpinData Spin;

		public string Status = "";

		public List<ItemLedger.MutationSnap> Payment = new List<ItemLedger.MutationSnap>();
	}

	private static readonly nLog Log = new nLog("Casino.WheelSpinService");

	private static readonly ConcurrentDictionary<long, SemaphoreSlim> Gates = new ConcurrentDictionary<long, SemaphoreSlim>();

	private static readonly ConcurrentDictionary<long, AccountState> States = new ConcurrentDictionary<long, AccountState>();

	public static bool CanSpin(ExtPlayer player, out TimeSpan remaining)
	{
		remaining = TimeSpan.Zero;
		if (!Trigger.IsOnMainThread)
		{
			return false;
		}
		Actor actor = Capture(player);
		if (actor == null || !States.TryGetValue(actor.AccountId, out AccountState value))
		{
			return false;
		}
		remaining = Remaining(value);
		if (!value.Pending)
		{
			if (!(remaining == TimeSpan.Zero) && value.TokenCount <= 0)
			{
				return Pennies(player, actor).Any();
			}
			return true;
		}
		return false;
	}

	public static async Task<BeginResult> BeginAsync(ExtPlayer player, Func<ExtPlayer, bool> mainthreadValidityPredicate)
	{
		Actor actor = await Trigger.RunOnMainThreadAsync(() => Capture(player), "BeginAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 90).ConfigureAwait(continueOnCapturedContext: false);
		if (actor == null || mainthreadValidityPredicate == null)
		{
			return Fail("session_changed");
		}
		SemaphoreSlim gate = Gates.GetOrAdd(actor.AccountId, (long _) => new SemaphoreSlim(1, 1));
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		Penny penny = null;
		bool pennyReserved = false;
		StoredSpin stored = null;
		string spinId = Guid.NewGuid().ToString("N");
		try
		{
			if (!(await ValidateAsync(actor, mainthreadValidityPredicate).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return Fail("session_changed");
			}
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync("wheel:begin:" + spinId, "wheel_spin", actor.Uuid, InventoryWriteChannel.OrderedBagKeys($"char_{actor.Uuid}", AccountKey(actor.AccountId)), async (MySqlConnection mySqlConnection, MySqlTransaction tx) =>
			{
				AccountState state = await LockAccountAsync(mySqlConnection, tx, actor.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				if (state.Pending)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:spin_pending");
				}
				if (!(await ValidateAsync(actor, mainthreadValidityPredicate).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:session_changed");
				}
				DateTime now = DateTime.UtcNow;
				WheelPrizeService.Reward reward;
				string rewardJson;
				List<ItemLedger.MutationSnap> snaps;
				string item;
				checked
				{
					if (!state.NextFreeUtc.HasValue || state.NextFreeUtc.Value <= now)
					{
						state.TokenCount++;
						state.NextFreeUtc = now.AddHours(actor.CooldownHours);
					}
					reward = WheelPrizeService.Draw();
					rewardJson = JsonConvert.SerializeObject(reward);
					snaps = new List<ItemLedger.MutationSnap>();
					item = "token";
				}
				if (state.TokenCount > 0)
				{
					state.TokenCount--;
				}
				else
				{
					penny = await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!TryLive(actor, out ExtPlayer live) || !mainthreadValidityPredicate(live))
						{
							return (Penny)null;
						}
						Penny penny2 = Pennies(live, actor).FirstOrDefault();
						if (penny2 != null)
						{
							Items.MarkItemBusy(penny2.SqlId);
							pennyReserved = true;
						}
						return penny2;
					}, "BeginAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 127).ConfigureAwait(continueOnCapturedContext: false);
					if (penny == null)
					{
						return (Snaps: snaps, ResultJson: "fail:no_spins");
					}
					ItemLedger.SlotSnap slotSnap = (await ItemLedger.LoadSlotsForUpdateAsync(mySqlConnection, tx, $"char_{actor.Uuid}", "inventory", includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).SingleOrDefault((ItemLedger.SlotSnap slotSnap2) => slotSnap2.AutoId == penny.SqlId && slotSnap2.SlotId == penny.Slot);
					if (slotSnap == null || slotSnap.ItemId != 696 || slotSnap.Count != penny.Count || slotSnap.RowVersion != penny.Version || slotSnap.Count <= 0)
					{
						return (Snaps: snaps, ResultJson: "fail:inventory_changed");
					}
					ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(mySqlConnection, tx, $"char_{actor.Uuid}", "inventory", penny.Slot, 1).ConfigureAwait(continueOnCapturedContext: false);
					if (!ledgerResult.Ok)
					{
						return (Snaps: snaps, ResultJson: "fail:inventory_changed");
					}
					if (ledgerResult.Snaps.Count != 1 || ledgerResult.Snaps[0].AutoId != penny.SqlId || ledgerResult.Snaps[0].ItemId != 696)
					{
						return (Snaps: snaps, ResultJson: "fail:inventory_changed");
					}
					snaps.AddRange(ledgerResult.Snaps);
					item = "penny";
				}
				SpinData spin = new SpinData
				{
					Id = spinId,
					Uuid = actor.Uuid,
					WheelSlot = reward.WheelSlot,
					Reward = reward
				};
				await ExecuteAsync(mySqlConnection, tx, "INSERT INTO `casino_wheel_spins` (`id`,`account_id`,`uuid`,`reward_json`,`payment_json`,`status`,`source`,`created_utc`) VALUES (@id,@a,@u,@r,@p,'pending',@s,@now)", ("@id", spinId), ("@a", actor.AccountId), ("@u", actor.Uuid), ("@r", rewardJson), ("@p", JsonConvert.SerializeObject(snaps)), ("@s", item), ("@now", now)).ConfigureAwait(continueOnCapturedContext: false);
				await ExecuteAsync(mySqlConnection, tx, "UPDATE `casino_wheel_accounts` SET `next_free_utc`=@n,`token_count`=@t,`spin_count`=`spin_count`+1,`updated_utc`=@now WHERE `account_id`=@a", ("@n", state.NextFreeUtc), ("@t", state.TokenCount), ("@now", now), ("@a", actor.AccountId)).ConfigureAwait(continueOnCapturedContext: false);
				return (!(await ValidateAsync(actor, mainthreadValidityPredicate, penny).ConfigureAwait(continueOnCapturedContext: false))) ? (Snaps: snaps, ResultJson: "fail:session_changed") : (Snaps: snaps, ResultJson: JsonConvert.SerializeObject(spin));
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (result.Ok)
			{
				SpinData spinData = JsonConvert.DeserializeObject<SpinData>(result.ResultJson ?? "");
				if (spinData != null)
				{
					stored = new StoredSpin
					{
						Spin = spinData,
						Status = "pending",
						Payment = result.Snaps
					};
				}
			}
			if (stored == null)
			{
				await using MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
				stored = await ReadSpinAsync(connection, spinId, actor).ConfigureAwait(continueOnCapturedContext: false);
			}
			bool flag = stored != null;
			if (flag)
			{
				flag = await ProjectAsync(stored.Payment).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				pennyReserved = false;
			}
			if (pennyReserved && penny != null)
			{
				Items.ClearItemBusy(penny.SqlId);
				pennyReserved = false;
			}
			await RefreshLockedAsync(actor).ConfigureAwait(continueOnCapturedContext: false);
			return (stored == null) ? Fail(result.Error ?? "payment_failed") : new BeginResult
			{
				Ok = true,
				Spin = stored.Spin
			};
		}
		catch (Exception arg)
		{
			Log.Write($"BeginAsync uuid={actor.Uuid} spin={spinId}: {arg}");
			States.TryRemove(actor.AccountId, out AccountState _);
			return (stored == null) ? Fail("payment_failed") : new BeginResult
			{
				Ok = true,
				Spin = stored.Spin
			};
		}
		finally
		{
			if (pennyReserved && penny != null)
			{
				Items.ClearItemBusy(penny.SqlId);
			}
			gate.Release();
		}
	}

	public static async Task<string?> CompleteAsync(ExtPlayer player, string spinId)
	{
		if (!Guid.TryParseExact(spinId, "N", out var _))
		{
			return null;
		}
		Actor actor = await Trigger.RunOnMainThreadAsync(() => Capture(player), "CompleteAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 208).ConfigureAwait(continueOnCapturedContext: false);
		if (actor == null)
		{
			return null;
		}
		SemaphoreSlim gate = Gates.GetOrAdd(actor.AccountId, (long _) => new SemaphoreSlim(1, 1));
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			string result2;
			await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				StoredSpin stored = await ReadSpinAsync(connection, spinId, actor).ConfigureAwait(continueOnCapturedContext: false);
				if (stored == null)
				{
					result2 = null;
				}
				else if (stored.Status == "completed")
				{
					result2 = stored.Spin.Reward.Label;
				}
				else if (!(await ProjectAsync(stored.Payment).ConfigureAwait(continueOnCapturedContext: false)))
				{
					result2 = null;
				}
				else
				{
					ExtPlayer extPlayer = await Trigger.RunOnMainThreadAsync(() => (!TryLive(actor, out ExtPlayer live)) ? null : live, "CompleteAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 223).ConfigureAwait(continueOnCapturedContext: false);
					bool flag = extPlayer == null;
					if (!flag)
					{
						flag = !(await WheelPrizeService.GrantAsync(extPlayer, actor.Uuid, stored.Spin.Reward, "wheel:reward:" + spinId).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						result2 = null;
					}
					else
					{
						await ExecuteAsync(connection, null, "UPDATE `casino_wheel_spins` SET `status`='completed',`completed_utc`=@now WHERE `id`=@id AND `account_id`=@a AND `uuid`=@u AND `status`='pending'", ("@now", DateTime.UtcNow), ("@id", spinId), ("@a", actor.AccountId), ("@u", actor.Uuid)).ConfigureAwait(continueOnCapturedContext: false);
						await RefreshLockedAsync(actor).ConfigureAwait(continueOnCapturedContext: false);
						result2 = stored.Spin.Reward.Label;
					}
				}
			}
			return result2;
		}
		catch (Exception arg)
		{
			Log.Write($"CompleteAsync uuid={actor.Uuid} spin={spinId}: {arg}");
			return null;
		}
		finally
		{
			gate.Release();
		}
	}

	public static async Task RestoreAsync(ExtPlayer player)
	{
		await ConvertLegacyAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		Actor actor = await Trigger.RunOnMainThreadAsync(() => Capture(player), "RestoreAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 246).ConfigureAwait(continueOnCapturedContext: false);
		if (actor == null)
		{
			return;
		}
		try
		{
			List<string> ids = new List<string>();
			await using (MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				await using MySqlCommand command = Command(connection, null, "SELECT `id` FROM `casino_wheel_spins` WHERE `account_id`=@a AND `uuid`=@u AND `status`='pending' ORDER BY `created_utc`,`id`", ("@a", actor.AccountId), ("@u", actor.Uuid));
				await using MySqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false);
				while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
				{
					ids.Add(reader.GetString(0));
				}
			}
			foreach (string id in ids)
			{
				if (!(await ValidateAsync(actor).ConfigureAwait(continueOnCapturedContext: false)))
				{
					break;
				}
				await CompleteAsync(player, id).ConfigureAwait(continueOnCapturedContext: false);
			}
			await RefreshAsync(player).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"RestoreAsync uuid={actor.Uuid}: {arg}");
		}
	}

	public static async Task RefreshAsync(ExtPlayer player)
	{
		Actor actor = await Trigger.RunOnMainThreadAsync(() => Capture(player), "RefreshAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 275).ConfigureAwait(continueOnCapturedContext: false);
		if (actor == null)
		{
			return;
		}
		SemaphoreSlim gate = Gates.GetOrAdd(actor.AccountId, (long _) => new SemaphoreSlim(1, 1));
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			await RefreshLockedAsync(actor).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			States.TryRemove(actor.AccountId, out AccountState _);
			Log.Write($"RefreshAsync uuid={actor.Uuid}: {arg}");
		}
		finally
		{
			gate.Release();
		}
	}

	public static async Task ConvertLegacyAsync(ExtPlayer player)
	{
		Actor actor = await Trigger.RunOnMainThreadAsync(() => Capture(player), "ConvertLegacyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 297).ConfigureAwait(continueOnCapturedContext: false);
		if (actor == null)
		{
			return;
		}
		SemaphoreSlim gate = Gates.GetOrAdd(actor.AccountId, (long _) => new SemaphoreSlim(1, 1));
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"wheel:legacy:{actor.Uuid}", "wheel_legacy", actor.Uuid, InventoryWriteChannel.OrderedBagKeys($"warehouse_{actor.Uuid}", AccountKey(actor.AccountId)), async (MySqlConnection mySqlConnection, MySqlTransaction tx) =>
			{
				await LockAccountAsync(mySqlConnection, tx, actor.AccountId).ConfigureAwait(continueOnCapturedContext: false);
				string existing;
				await using (MySqlCommand command2 = Command(mySqlConnection, tx, "SELECT `projection_json` FROM `casino_wheel_legacy` WHERE `uuid`=@u FOR UPDATE", ("@u", actor.Uuid)))
				{
					existing = (await command2.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) as string;
				}
				if (existing != null)
				{
					return (Snaps: JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(existing) ?? new List<ItemLedger.MutationSnap>(), ResultJson: existing);
				}
				int count;
				await using (MySqlCommand command2 = Command(mySqlConnection, tx, "SELECT COALESCE(`free_lucky_wheel_spins`,0) FROM `characters` WHERE `uuid`=@u FOR UPDATE", ("@u", actor.Uuid)))
				{
					object obj = await command2.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					if (obj == null || obj == DBNull.Value)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:character_missing");
					}
					count = Math.Max(0, Convert.ToInt32(obj));
				}
				List<ItemLedger.MutationSnap> snaps2 = new List<ItemLedger.MutationSnap>();
				if (count > 0)
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(mySqlConnection, tx, $"warehouse_{actor.Uuid}", "warehouse", ItemId.LuckyPenny, count, null, 10000, stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
					if (!commitPlanResult.Ok)
					{
						return (Snaps: snaps2, ResultJson: "fail:" + commitPlanResult.Reason);
					}
					snaps2.AddRange(commitPlanResult.Snaps);
				}
				if (!(await ValidateAsync(actor).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: snaps2, ResultJson: "fail:session_changed");
				}
				string projection = JsonConvert.SerializeObject(snaps2);
				await ExecuteAsync(mySqlConnection, tx, "INSERT INTO `casino_wheel_legacy` (`uuid`,`account_id`,`penny_count`,`projection_json`,`converted_utc`) VALUES (@u,@a,@c,@p,@now)", ("@u", actor.Uuid), ("@a", actor.AccountId), ("@c", count), ("@p", projection), ("@now", DateTime.UtcNow)).ConfigureAwait(continueOnCapturedContext: false);
				await ExecuteAsync(mySqlConnection, tx, "UPDATE `characters` SET `free_lucky_wheel_spins`=0 WHERE `uuid`=@u", ("@u", actor.Uuid)).ConfigureAwait(continueOnCapturedContext: false);
				return (!(await ValidateAsync(actor).ConfigureAwait(continueOnCapturedContext: false))) ? (Snaps: snaps2, ResultJson: "fail:session_changed") : (Snaps: snaps2, ResultJson: projection);
			}).ConfigureAwait(continueOnCapturedContext: false);
			List<ItemLedger.MutationSnap> snaps = (result.Ok ? result.Snaps : null);
			if (snaps == null)
			{
				await using MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
				await using MySqlCommand command = Command(connection, null, "SELECT `projection_json` FROM `casino_wheel_legacy` WHERE `uuid`=@u AND `account_id`=@a", ("@u", actor.Uuid), ("@a", actor.AccountId));
				if (await command.ExecuteScalarAsync().ConfigureAwait(continueOnCapturedContext: false) is string value)
				{
					snaps = JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(value);
				}
			}
			if (snaps == null)
			{
				Log.Write($"ConvertLegacyAsync uuid={actor.Uuid}: {result.Error}");
				return;
			}
			await ProjectAsync(snaps).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (TryLive(actor, out ExtPlayer live))
				{
					live.GetCharacterData().FreeLuckyWheelSpins = 0;
				}
			}, "ConvertLegacyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 362).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"ConvertLegacyAsync uuid={actor.Uuid}: {arg}");
		}
		finally
		{
			gate.Release();
		}
	}

	private static async Task RefreshLockedAsync(Actor actor)
	{
		await using MySqlConnection connection = await OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
		AccountState state = await ReadAccountAsync(connection, null, actor.AccountId, forUpdate: false).ConfigureAwait(continueOnCapturedContext: false);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			States[actor.AccountId] = state;
			if (TryLive(actor, out ExtPlayer live))
			{
				TimeSpan timeSpan = Remaining(state);
				live.SetSharedData("LUCKY_WHEEL_STATUS", JsonConvert.SerializeObject(new
				{
					freeReady = (timeSpan == TimeSpan.Zero || state.TokenCount > 0),
					remainingSec = (long)Math.Ceiling(timeSpan.TotalSeconds),
					tokenCount = state.TokenCount,
					pennyCount = Pennies(live, actor).Sum((Func<Penny, long>)((Penny item) => item.Count)),
					streak = state.SpinCount,
					cooldownHours = actor.CooldownHours,
					prizes = WheelPrizeService.GetPreview()
				}));
			}
		}, "RefreshLockedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 382).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<AccountState> LockAccountAsync(MySqlConnection connection, MySqlTransaction tx, long accountId)
	{
		await ExecuteAsync(connection, tx, "INSERT IGNORE INTO `casino_wheel_accounts` (`account_id`,`updated_utc`) VALUES (@a,@now)", ("@a", accountId), ("@now", DateTime.UtcNow)).ConfigureAwait(continueOnCapturedContext: false);
		return await ReadAccountAsync(connection, tx, accountId, forUpdate: true).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<AccountState> ReadAccountAsync(MySqlConnection connection, MySqlTransaction? tx, long accountId, bool forUpdate)
	{
		AccountState state = new AccountState();
		await using (MySqlCommand command = Command(connection, tx, "SELECT `next_free_utc`,`token_count`,`spin_count` FROM `casino_wheel_accounts` WHERE `account_id`=@a" + (forUpdate ? " FOR UPDATE" : ""), ("@a", accountId)))
		{
			await using MySqlDataReader reader = await command.ExecuteReaderAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (await reader.ReadAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				state.NextFreeUtc = (reader.IsDBNull(0) ? ((DateTime?)null) : new DateTime?(DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc)));
				state.TokenCount = reader.GetInt32(1);
				state.SpinCount = reader.GetInt64(2);
			}
		}
		await using (MySqlCommand command = Command(connection, tx, "SELECT EXISTS(SELECT 1 FROM `casino_wheel_spins` WHERE `account_id`=@a AND `status`='pending')", ("@a", accountId)))
		{
			AccountState accountState = state;
			accountState.Pending = Convert.ToInt32(await command.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) != 0;
		}
		return state;
	}

	private static async Task<StoredSpin?> ReadSpinAsync(MySqlConnection connection, string spinId, Actor actor)
	{
		StoredSpin result;
		await using (MySqlCommand command = Command(connection, null, "SELECT `reward_json`,`payment_json`,`status` FROM `casino_wheel_spins` WHERE `id`=@id AND `account_id`=@a AND `uuid`=@u", ("@id", spinId), ("@a", actor.AccountId), ("@u", actor.Uuid)))
		{
			StoredSpin storedSpin;
			await using (MySqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false)))
				{
					storedSpin = null;
				}
				else
				{
					WheelPrizeService.Reward reward = JsonConvert.DeserializeObject<WheelPrizeService.Reward>(reader.GetString(0));
					if (reward == null)
					{
						throw new InvalidOperationException("Missing wheel reward snapshot");
					}
					storedSpin = new StoredSpin
					{
						Spin = new SpinData
						{
							Id = spinId,
							Uuid = actor.Uuid,
							WheelSlot = reward.WheelSlot,
							Reward = reward
						},
						Payment = (JsonConvert.DeserializeObject<List<ItemLedger.MutationSnap>>(reader.GetString(1)) ?? new List<ItemLedger.MutationSnap>()),
						Status = reader.GetString(2)
					};
				}
			}
			result = storedSpin;
		}
		return result;
	}

	private static Actor? Capture(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return null;
		}
		AccountData accountData = player.GetAccountData();
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (accountData == null || accountData.AccountId <= 0 || characterData == null || characterData.UUID <= 0 || sessionData == null || !sessionData.LoggedIn)
		{
			return null;
		}
		PremiumBenefits benefits = PremiumConfig.GetBenefits(characterData);
		return new Actor
		{
			PlayerId = player.Value,
			Generation = sessionData.SessionGeneration,
			Uuid = characterData.UUID,
			AccountId = accountData.AccountId,
			CooldownHours = ((benefits.Tier != PremiumTier.None && benefits.CasinoWheelCooldownHours > 0 && benefits.CasinoWheelCooldownHours <= 4) ? 4 : 6)
		};
	}

	private static bool TryLive(Actor actor, out ExtPlayer live)
	{
		if (Trigger.TryGetPlayerGeneration(actor.PlayerId, actor.Generation, out live) && live.GetUUID() == actor.Uuid)
		{
			return live.GetAccountData()?.AccountId == actor.AccountId;
		}
		return false;
	}

	private static Task<bool> ValidateAsync(Actor actor, Func<ExtPlayer, bool>? predicate = null, Penny? penny = null)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (!TryLive(actor, out ExtPlayer live) || (predicate != null && !predicate(live)))
			{
				return false;
			}
			if (penny == null)
			{
				return true;
			}
			if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue($"char_{actor.Uuid}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("inventory", out var value2) || !value2.TryGetValue(penny.Slot, out var value3))
			{
				return false;
			}
			if (value3.SqlId == penny.SqlId && value3.ItemId == ItemId.LuckyPenny && !value3.Locked)
			{
				SessionData? sessionData = live.GetSessionData();
				if (sessionData == null)
				{
					return true;
				}
				return sessionData.ItemsTrade?.IsSqlReserved(penny.SqlId) != true;
			}
			return false;
		}, "ValidateAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelSpinService.cs", 473);
	}

	private static IEnumerable<Penny> Pennies(ExtPlayer player, Actor actor)
	{
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue($"char_{actor.Uuid}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("inventory", out var value2))
		{
			return Array.Empty<Penny>();
		}
		ItemsTrade trade = player.GetSessionData()?.ItemsTrade;
		return (from pair in value2.OrderBy((KeyValuePair<int, InventoryItemData> pair) => pair.Key).Where((KeyValuePair<int, InventoryItemData> pair) =>
			{
				if (pair.Key >= 0 && pair.Key < 35 && pair.Value != null && pair.Value.ItemId == ItemId.LuckyPenny && pair.Value.SqlId > 0 && pair.Value.Count > 0 && !pair.Value.Locked && !Items.IsItemBusy(pair.Value.SqlId))
				{
					ItemsTrade itemsTrade = trade;
					if (itemsTrade == null)
					{
						return true;
					}
					return !itemsTrade.IsSqlReserved(pair.Value.SqlId);
				}
				return false;
			})
			select new Penny
			{
				SqlId = pair.Value.SqlId,
				Slot = (short)pair.Key,
				Count = pair.Value.Count,
				Version = pair.Value.LedgerRowVersion
			}).ToArray();
	}

	private static async Task<bool> ProjectAsync(List<ItemLedger.MutationSnap> snaps)
	{
		if (snaps.Count == 0)
		{
			return true;
		}
		try
		{
			await InventoryDomainService.ProjectAppearanceItemsAsync(snaps, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"Payment projection retained for replay: {arg}");
			return false;
		}
	}

	private static TimeSpan Remaining(AccountState state)
	{
		return TimeSpan.FromTicks(Math.Max(0L, (state.NextFreeUtc ?? DateTime.MinValue).Ticks - DateTime.UtcNow.Ticks));
	}

	private static BeginResult Fail(string error)
	{
		return new BeginResult
		{
			Error = error
		};
	}

	private static string AccountKey(long accountId)
	{
		return $"wheel_account_{accountId}";
	}

	private static async Task<MySqlConnection> OpenAsync()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		try
		{
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			return connection;
		}
		catch
		{
			await connection.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
			throw;
		}
	}

	private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction? tx, string sql, params (string Name, object? Value)[] parameters)
	{
		MySqlCommand mySqlCommand = new MySqlCommand(sql, connection, tx);
		for (int i = 0; i < parameters.Length; i++)
		{
			(string, object) tuple = parameters[i];
			mySqlCommand.Parameters.AddWithValue(tuple.Item1, tuple.Item2 ?? DBNull.Value);
		}
		return mySqlCommand;
	}

	private static async Task ExecuteAsync(MySqlConnection connection, MySqlTransaction? tx, string sql, params (string Name, object? Value)[] parameters)
	{
		await using MySqlCommand command = Command(connection, tx, sql, parameters);
		await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}
}
