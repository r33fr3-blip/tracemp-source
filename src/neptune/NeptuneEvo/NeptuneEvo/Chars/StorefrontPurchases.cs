using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class StorefrontPurchases : Script
{
	public sealed class Buyer
	{
		public readonly ExtPlayer Player;

		public readonly CharacterData Character;

		public readonly AccountData Account;

		public readonly SessionData Session;

		public readonly long Generation;

		public Buyer(ExtPlayer player)
		{
			Player = player;
			Character = player.GetCharacterData();
			Account = player.GetAccountData();
			Session = player.GetSessionData();
			Generation = Session?.SessionGeneration ?? 0;
		}

		public bool IsUnchanged()
		{
			if (Account != null && Session != null && Session.IsConnect && Session.SessionGeneration == Generation && Player.GetCharacterData() == Character && Player.GetAccountData() == Account)
			{
				return Player.GetSessionData() == Session;
			}
			return false;
		}

		public bool IsCurrent()
		{
			if (Character != null)
			{
				return IsUnchanged();
			}
			return false;
		}
	}

	private sealed class PunishmentPurchase
	{
		internal readonly Buyer Buyer;

		internal readonly StorefrontPurchase Request;

		internal readonly int PlayerId;

		internal CharacterSaveSnapshot? Snapshot;

		internal long SaveGeneration;

		internal int SqlStarted;

		internal int SqlFinished;

		internal int Ready;

		internal int Committed;

		internal int Applied;

		internal int Terminal;

		internal string? FailureMessage;

		internal PunishmentPurchase(Buyer buyer, StorefrontPurchase request)
		{
			Buyer = buyer;
			Request = request;
			PlayerId = buyer.Player.Value;
		}

		internal bool IsCurrent()
		{
			if (Trigger.TryResolvePlayer(PlayerId, Buyer.Generation, requireGeneration: true, out ExtPlayer player) && (object)player == Buyer.Player && Buyer.IsCurrent() && Buyer.Character.UUID == Request.Uuid && Buyer.Account.AccountId == Request.AccountId)
			{
				return string.Equals(PlayerSaveCoordinator.GetPendingPunishmentOperation(Request.Uuid), Request.Id, StringComparison.Ordinal);
			}
			return false;
		}
	}

	private static readonly nLog Log = new nLog("StorefrontPurchases");

	private static readonly StorefrontPurchaseStore Store = new StorefrontPurchaseStore(MySQL.GetMainConnectionString);

	private static readonly StarterPurchaseStore ItemReader = new StarterPurchaseStore(MySQL.GetMainConnectionString);

	private static readonly ConcurrentDictionary<string, PunishmentPurchase> PunishmentPurchases = new ConcurrentDictionary<string, PunishmentPurchase>();

	private static readonly KeyedRetryBuffer<PunishmentPurchase> PunishmentRetries = new KeyedRetryBuffer<PunishmentPurchase>(1024, 2);

	private static readonly SemaphoreSlim PunishmentRecoverySlots = new SemaphoreSlim(1024, 1024);

	[ServerEvent(Event.ResourceStart)]
	public void Register()
	{
		EconomyEffects.Register("storefront:projection:", ProjectAsync);
		StartPunishmentRecovery();
	}

	public static async Task<bool> BuyAsync(Buyer buyer, StorefrontPurchase request, CancellationToken ct)
	{
		if (buyer.Character == null || buyer.Account == null)
		{
			return false;
		}
		request.Uuid = buyer.Character.UUID;
		request.AccountId = checked((int)buyer.Account.AccountId);
		bool ok = await WithGates(request, async () =>
		{
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!buyer.IsCurrent())
				{
					return false;
				}
				request.BaseLevel = buyer.Character.LVL;
				if (request.Inventory)
				{
					request.InventorySlots = Repository.GetMaxSlots(buyer.Player, "inventory");
				}
				return true;
			}, ct, "BuyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.cs", 45).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			if (request.PayWithCash || request.Cash > 0)
			{
				if (!(await EconomyLedger.DrainCharacterAsync(request.Uuid).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
				if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
				{
					return false;
				}
			}
			bool bought = await Store.PurchaseAsync(request, async (MySqlConnection c, MySqlTransaction tx, CancellationToken t) =>
			{
				request.Snaps.Clear();
				foreach (StorefrontItem item in request.Items)
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(c, tx, request.BagData, request.BagLocation, (ItemId)item.Id, item.Count, item.Data, request.Inventory ? request.InventorySlots : 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!commitPlanResult.Ok)
					{
						throw new InvalidOperationException("Purchase inventory capacity or item validation failed");
					}
					request.Snaps.AddRange(commitPlanResult.Snaps);
				}
			}, async (MySqlConnection c, MySqlTransaction tx, CancellationToken t) =>
			{
				bool flag = request.Cash > 0;
				if (flag)
				{
					flag = !(await EconomyMoneyDebit.TryCreditInTx(c, tx, "character", request.Uuid, request.Cash).ConfigureAwait(continueOnCapturedContext: false)).Ok;
				}
				if (flag)
				{
					throw new InvalidOperationException("Purchase cash credit failed");
				}
			}, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (bought)
			{
				try
				{
					await ProjectHeldAsync(request, ct, buyer).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write("Committed purchase projection pending id=" + request.Id + ": " + ex.GetType().Name, nLog.Type.Warn);
				}
			}
			return bought;
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (ok)
		{
			await EconomyLedger.DrainCharacterAsync(request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
			await EconomyEffects.DispatchCommittedSafeAsync(request.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (buyer.IsCurrent())
			{
				Notify.Send(buyer.Player, (!ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, ok ? "Покупка оплачена, награды сохранены." : "Покупка не выполнена: проверьте баланс и доступное место.", 4000);
			}
		}, ct, "BuyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.cs", 78).ConfigureAwait(continueOnCapturedContext: false);
		return ok;
	}

	private static Task<bool> WithGates(StorefrontPurchase p, Func<Task<bool>> action, CancellationToken ct)
	{
		return InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(p.BagData), (CancellationToken token) => EconomyWriteCoordinator.RunAsync(new string[2]
		{
			EconomyWriteCoordinator.Character(p.Uuid),
			"account:" + p.AccountId
		}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(p.Uuid, action, token), 5000, token), ct, "storefront:" + p.Uuid);
	}

	private static async Task ProjectAsync(string? json)
	{
		StorefrontPurchase p = JsonConvert.DeserializeObject<StorefrontPurchase>(json ?? "") ?? throw new ArgumentException("Purchase projection missing");
		if (p.Punishment > 0)
		{
			await ProjectPunishmentAsync(p).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				(ExtPlayer? Hud, long Generation) publication = default;
				await WithGates(p, async () =>
				{
					publication = await ProjectHeldAsync(p, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				bool flag = publication.Hud != null;
				if (flag)
				{
					bool flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Hud, rubles: false, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag2)
					{
						flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Hud, rubles: true, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
					}
					flag = flag2;
				}
				if (flag)
				{
					throw new EconomyEffectDeferredException("Purchase HUD unconfirmed");
				}
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task<(ExtPlayer? Hud, long Generation)> ProjectHeldAsync(StorefrontPurchase p, CancellationToken ct, Buyer? fallback = null)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT c.firstname,c.lastname,c.WeddingUUID,c.licenses,c.lvl,c.money,c.premium_tier,c.premium_until,c.premium_last_tc_hour,k.`cases`,a.TraceCoins,a.RubleCoins FROM characters c JOIN accounts a ON a.id=@a LEFT JOIN `cases` k ON k.uuid=c.uuid WHERE c.uuid=@u");
		cmd.Parameters.AddWithValue("@a", p.AccountId);
		cmd.Parameters.AddWithValue("@u", p.Uuid);
		using DataTable rows = await MySQL.ReadAsync(cmd, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (rows.Rows.Count != 1)
		{
			throw new InvalidOperationException("Purchase projection recipient missing");
		}
		DataRow row = rows.Rows[0];
		List<ItemLedger.MutationSnap> snaps = await ItemReader.ReadCurrentItemsAsync(p.BagData, p.BagLocation, p.Snaps, ct).ConfigureAwait(continueOnCapturedContext: false);
		await ItemRamHydrator.HydrateCommittedAsync(p.BagData, p.BagLocation, snaps).ConfigureAwait(continueOnCapturedContext: false);
		ExtPlayer hud = null;
		long generation = 0L;
		bool applied = false;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			ExtPlayer extPlayer = Main.GetPlayerByUUID(p.Uuid);
			CharacterData characterData = extPlayer?.GetCharacterData();
			AccountData accountData = extPlayer?.GetAccountData();
			if (characterData == null || accountData?.AccountId != p.AccountId)
			{
				characterData = fallback?.Character;
				accountData = fallback?.Account;
				extPlayer = null;
			}
			if (characterData != null && accountData?.AccountId == p.AccountId)
			{
				if (p.MilitaryLicense)
				{
					List<bool> list = CharacterJsonCodec.DeserializeBoolFlags(Convert.ToString(row["licenses"]), 10, 10);
					while (characterData.Licenses.Count < 10)
					{
						characterData.Licenses.Add(item: false);
					}
					characterData.Licenses[9] = list[9];
				}
				if (p.NewName.Length > 0)
				{
					string newName = Convert.ToString(row["firstname"]) + "_" + Convert.ToString(row["lastname"]);
					int weddingUuid = ((!row.IsNull("WeddingUUID")) ? Convert.ToInt32(row["WeddingUUID"]) : 0);
					if (extPlayer != null)
					{
						NeptuneEvo.Character.Change.Repository.ApplyCommittedName(extPlayer, newName, p.OldName, weddingUuid);
					}
					else
					{
						NeptuneEvo.Character.Change.Repository.ApplyCommittedName(p.Uuid, newName, p.OldName, weddingUuid);
						characterData.FirstName = Convert.ToString(row["firstname"]);
						characterData.LastName = Convert.ToString(row["lastname"]);
					}
				}
				if (p.PayWithCash || p.Cash > 0)
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(p.Uuid, Convert.ToInt64(row["money"]));
				}
				if (p.PremiumTier > 0)
				{
					byte b = Convert.ToByte(row["premium_tier"]);
					DateTime? dateTime = ((row["premium_until"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["premium_until"])));
					if (!StarterRewardMerge.KeepExistingPremium(characterData.PremiumTier, characterData.PremiumUntil, b, dateTime))
					{
						characterData.PremiumTier = b;
						characterData.PremiumUntil = dateTime;
						characterData.PremiumLastTcHour = ((row["premium_last_tc_hour"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["premium_last_tc_hour"])));
					}
					NeptuneEvo.Premium.Repository.ClearMaxSlotsCache(p.Uuid);
					if (extPlayer != null)
					{
						NeptuneEvo.Premium.Repository.SyncClient(extPlayer);
						PropertyOverflowService.OnPremiumRenewed(extPlayer);
					}
				}
				if (p.Levels > 0)
				{
					characterData.LVL = Math.Max(characterData.LVL, Convert.ToInt32(row["lvl"]));
				}
				if (p.Cases.Count > 0)
				{
					characterData.CasesData.Cases = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(row["cases"]?.ToString() ?? "{}") ?? new Dictionary<byte, byte>();
				}
				accountData.TraceCoins = Convert.ToInt32(row["TraceCoins"]);
				accountData.RubleCoins = Convert.ToInt32(row["RubleCoins"]);
				applied = true;
				if (!(extPlayer == null))
				{
					if (p.Inventory)
					{
						foreach (ItemLedger.MutationSnap item in snaps)
						{
							Repository.UpdatePlayerItemData(extPlayer, p.BagData, p.BagLocation, item.SlotId, Repository.GetItemDataBySqlId(p.BagData, p.BagLocation, item.AutoId));
						}
					}
					hud = extPlayer;
					generation = extPlayer.GetSessionData()?.SessionGeneration ?? 0;
					if (p.Cases.Count > 0)
					{
						NeptuneEvo.Character.Cases.Repository.Init(extPlayer, characterData.CasesData);
					}
					if (p.Levels > 0)
					{
						ClientEvents.client_charStore_LVL(extPlayer, characterData.LVL);
						Airsoft.RefreshCombatLevelProtection(extPlayer);
						if (characterData.LVL >= 6)
						{
							Trigger.SetSharedData(extPlayer, "NewUser", false);
						}
					}
				}
			}
		}, ct, "ProjectHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.cs", 110).ConfigureAwait(continueOnCapturedContext: false);
		if (!applied)
		{
			throw new EconomyEffectDeferredException("Purchase recipient offline");
		}
		return (Hud: hud, Generation: generation);
	}

	private static void StartPunishmentRecovery()
	{
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			WorkerLifecycle.Start("PunishmentPurchaseRecovery", async (CancellationToken ct) =>
			{
				while (!ct.IsCancellationRequested)
				{
					await PunishmentRetries.DrainAsync(RetryPunishmentAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			});
		}
	}

	public static void BuyPunishmentRemoval(ExtPlayer player, byte punishment)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Punishment purchase requires Main");
		}
		Buyer buyer = new Buyer(player);
		if (!buyer.IsCurrent() || buyer.Character.UUID <= 0 || buyer.Account.AccountId <= 0 || buyer.Account.AccountId > int.MaxValue)
		{
			return;
		}
		int num = punishment switch
		{
			7 => 150, 
			6 => 750, 
			5 => 250, 
			4 => 350, 
			_ => 0, 
		};
		if (num == 0)
		{
			return;
		}
		int num2;
		if (punishment != 4)
		{
			num2 = punishment switch
			{
				6 => (buyer.Character.DemorganTime > 1) ? 1 : 0, 
				5 => (buyer.Character.Unmute > 1) ? 1 : 0, 
				_ => (buyer.Character.Ungunban > 1) ? 1 : 0, 
			};
		}
		else
		{
			if (buyer.Character.Warns <= 0)
			{
				goto IL_00ea;
			}
			num2 = ((buyer.Character.Warns <= 3) ? 1 : 0);
		}
		if (num2 != 0)
		{
			if (buyer.Account.RubleCoins < num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Ruble Coins!", 3000);
				return;
			}
			if (!PunishmentRecoverySlots.Wait(0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			StorefrontPurchase storefrontPurchase = new StorefrontPurchase
			{
				Uuid = buyer.Character.UUID,
				AccountId = checked((int)buyer.Account.AccountId),
				Price = num,
				Punishment = punishment,
				Name = "Снятие наказания"
			};
			if (!PlayerSaveCoordinator.TryBeginPunishment(storefrontPurchase.Uuid, storefrontPurchase.Id))
			{
				PunishmentRecoverySlots.Release();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
				return;
			}
			PunishmentPurchase context = new PunishmentPurchase(buyer, storefrontPurchase);
			if (!PunishmentRetries.TryAdd(storefrontPurchase.Id, context))
			{
				PlayerSaveCoordinator.EndPunishment(storefrontPurchase.Uuid, storefrontPurchase.Id);
				PunishmentRecoverySlots.Release();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			PunishmentPurchases[storefrontPurchase.Id] = context;
			if (Trigger.SetDurabilityTask((CancellationToken ct) => CompletePunishmentPurchaseAsync(context, ct), null, -1, default, 60000, TaskQueueWorkPolicy.MustRun, "BuyPunishmentRemoval", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.Punishments.cs", 107) != TaskQueueAdmitResult.Accepted)
			{
				RejectPunishment(context, "Сервис перегружен, попробуйте ещё раз");
			}
			return;
		}
		goto IL_00ea;
		IL_00ea:
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет этого наказания", 3000);
	}

	private static CharacterSaveSnapshot FreezePunishment(PunishmentPurchase context)
	{
		if (!context.IsCurrent())
		{
			throw new InvalidOperationException("Punishment purchase source changed");
		}
		CharacterSaveSnapshot characterSaveSnapshot = NeptuneEvo.Character.Save.Repository.Capture(context.Buyer.Player) ?? throw new InvalidOperationException("Punishment purchase snapshot missing");
		JObject jObject = JObject.FromObject(characterSaveSnapshot);
		switch (context.Request.Punishment)
		{
		case 4:
		{
			if (characterSaveSnapshot.Warns < 1 || characterSaveSnapshot.Warns > 3)
			{
				throw new InvalidOperationException("Punishment warning missing");
			}
			WarnInfo warnInfo = CharacterJsonCodec.DeserializeWarn(characterSaveSnapshot.Warninfo);
			warnInfo.Admin[characterSaveSnapshot.Warns - 1] = "-1";
			warnInfo.Reason[characterSaveSnapshot.Warns - 1] = "-1";
			jObject["Warns"] = characterSaveSnapshot.Warns - 1;
			jObject["Warninfo"] = CharacterJsonCodec.SerializeWarn(warnInfo, characterSaveSnapshot.Warns - 1);
			break;
		}
		case 5:
			if (characterSaveSnapshot.Unmute <= 1)
			{
				throw new InvalidOperationException("Punishment mute missing");
			}
			jObject["Unmute"] = 0;
			break;
		case 6:
			if (characterSaveSnapshot.Demorgan <= 1)
			{
				throw new InvalidOperationException("Punishment demorgan missing");
			}
			jObject["Demorgan"] = 0;
			jObject["Demorganinfo"] = null;
			jObject["Arrest"] = 0;
			jObject["Arrestinfo"] = null;
			break;
		case 7:
			if (characterSaveSnapshot.Ungunban <= 1)
			{
				throw new InvalidOperationException("Punishment gunban missing");
			}
			jObject["Ungunban"] = 0;
			break;
		default:
			throw new InvalidOperationException("Invalid punishment purchase");
		}
		return jObject.ToObject<CharacterSaveSnapshot>() ?? throw new InvalidOperationException("Invalid punishment snapshot");
	}

	private static async Task CompletePunishmentPurchaseAsync(PunishmentPurchase context, CancellationToken ct)
	{
		(bool Committed, bool OutcomeKnown) outcome = (Committed: false, OutcomeKnown: true);
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys("char_" + context.Request.Uuid), (CancellationToken token) => EconomyWriteCoordinator.RunAsync(new string[2]
				{
					"account:" + context.Request.AccountId,
					EconomyWriteCoordinator.Character(context.Request.Uuid)
				}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(context.Request.Uuid, async () =>
				{
					context.SaveGeneration = PlayerSaveCoordinator.Begin(context.Request.Uuid);
					await PlayerSaveCoordinator.RunAsync(context.Request.Uuid, context.SaveGeneration, async (CancellationToken saveToken) =>
					{
						PunishmentPurchase punishmentPurchase = context;
						punishmentPurchase.Snapshot = await Trigger.RunOnMainThreadAsync(() => FreezePunishment(context), saveToken, "CompletePunishmentPurchaseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.Punishments.cs", 163).ConfigureAwait(continueOnCapturedContext: false);
						saveToken.ThrowIfCancellationRequested();
						Volatile.Write(ref context.SqlStarted, 1);
						outcome = await Store.PurchasePunishmentAsync(context.Request, context.Snapshot, saveToken).ConfigureAwait(continueOnCapturedContext: false);
						Volatile.Write(ref context.SqlFinished, 1);
						if (!outcome.Committed)
						{
							throw new InvalidOperationException("Punishment purchase not committed");
						}
					}, token, 30000, null, context.Request.Id, 0).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}, token), 5000, token), budget.Token, "punishment:" + context.Request.Id).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write($"Punishment purchase account={context.Request.AccountId} uuid={context.Request.Uuid}: {ex.GetType().Name}");
		}
		if (Volatile.Read(in context.SqlStarted) != 0 && Volatile.Read(in context.SqlFinished) == 0 && !outcome.Committed)
		{
			outcome.OutcomeKnown = false;
		}
		if (outcome.Committed)
		{
			Volatile.Write(ref context.Committed, 1);
			PlayerSaveCoordinator.ConfirmPunishmentCommit(context.Request.Uuid, context.Request.Id, context.SaveGeneration);
		}
		Volatile.Write(ref context.Ready, 1);
		if (outcome.OutcomeKnown && !outcome.Committed)
		{
			RejectPunishment(context, "Покупка не выполнена. Проверьте баланс и попробуйте ещё раз.");
		}
		else if (outcome.Committed)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(context.Request.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void RejectPunishment(PunishmentPurchase context, string message)
	{
		Interlocked.CompareExchange(ref context.FailureMessage, message, null);
		Volatile.Write(ref context.Ready, 1);
		if (Trigger.IsOnMainThread)
		{
			ApplyPunishmentRejection(context, message);
		}
	}

	private static void ApplyPunishmentRejection(PunishmentPurchase context, string message)
	{
		if (Volatile.Read(in context.Terminal) == 0 && Volatile.Read(in context.Committed) == 0)
		{
			if (context.IsCurrent())
			{
				Notify.Send(context.Buyer.Player, NotifyType.Error, NotifyPosition.BottomCenter, message, 4000);
			}
			FinishPunishment(context);
		}
	}

	private static void FinishPunishment(PunishmentPurchase context)
	{
		if (Interlocked.Exchange(ref context.Terminal, 1) == 0)
		{
			PlayerSaveCoordinator.EndPunishment(context.Request.Uuid, context.Request.Id);
			PunishmentPurchases.TryRemove(context.Request.Id, out PunishmentPurchase _);
			PunishmentRetries.Remove(context.Request.Id);
			PunishmentRecoverySlots.Release();
		}
	}

	private static async Task<bool> RetryPunishmentAsync(PunishmentPurchase context, CancellationToken ct)
	{
		if (Volatile.Read(in context.Terminal) != 0)
		{
			return true;
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				string failure = Volatile.Read(in context.FailureMessage);
				if (failure != null && Volatile.Read(in context.Committed) == 0)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ApplyPunishmentRejection(context, failure);
					}, budget.Token, "RetryPunishmentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.Punishments.cs", 226).ConfigureAwait(continueOnCapturedContext: false);
					return Volatile.Read(in context.Terminal) != 0;
				}
				if (Volatile.Read(in context.Ready) == 0 || context.Snapshot == null)
				{
					return false;
				}
				if (Volatile.Read(in context.Committed) == 0)
				{
					(bool, bool) tuple = await EconomyWriteCoordinator.RunAsync(new string[2]
					{
						"account:" + context.Request.AccountId,
						EconomyWriteCoordinator.Character(context.Request.Uuid)
					}, () => Store.ResolvePunishmentAsync(context.Request, context.Snapshot, budget.Token), 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!tuple.Item2)
					{
						return false;
					}
					if (!tuple.Item1)
					{
						RejectPunishment(context, "Покупка не выполнена. Попробуйте ещё раз.");
						return false;
					}
					Volatile.Write(ref context.Committed, 1);
					PlayerSaveCoordinator.ConfirmPunishmentCommit(context.Request.Uuid, context.Request.Id, context.SaveGeneration);
				}
				await EconomyEffects.DispatchCommittedByEffectKeyAsync(context.Request.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
				return Volatile.Read(in context.Terminal) != 0;
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task ProjectPunishmentAsync(StorefrontPurchase request)
	{
		if (!Guid.TryParseExact(request.Id, "N", out var _) || request.Uuid <= 0 || request.AccountId <= 0 || request.Punishment < 4 || request.Punishment > 7)
		{
			throw new ArgumentException("Invalid punishment projection");
		}
		PunishmentPurchases.TryGetValue(request.Id, out PunishmentPurchase context);
		if (context != null)
		{
			if (context.Request.Uuid != request.Uuid || context.Request.AccountId != request.AccountId || context.Request.Punishment != request.Punishment)
			{
				throw new InvalidOperationException("Punishment projection identity mismatch");
			}
			Volatile.Write(ref context.Committed, 1);
			PlayerSaveCoordinator.ConfirmPunishmentCommit(request.Uuid, request.Id, context.SaveGeneration);
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				Buyer publication = null;
				await EconomyWriteCoordinator.RunAsync(new string[2]
				{
					"account:" + request.AccountId,
					EconomyWriteCoordinator.Character(request.Uuid)
				}, async () =>
				{
					Buyer target = await Trigger.RunOnMainThreadAsync(() =>
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.Uuid);
						if ((((object)playerByUUID == null) ? ((int?)null) : playerByUUID.GetCharacterData()?.UUID) != request.Uuid || playerByUUID.GetAccountData()?.AccountId != request.AccountId)
						{
							return (Buyer)null;
						}
						Buyer buyer = new Buyer(playerByUUID);
						return (!buyer.IsCurrent()) ? null : buyer;
					}, budget.Token, "ProjectPunishmentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.Punishments.cs", 265).ConfigureAwait(continueOnCapturedContext: false);
					using MySqlCommand read = new MySqlCommand("SELECT TraceCoins,RubleCoins FROM accounts WHERE id=@a");
					read.Parameters.AddWithValue("@a", request.AccountId);
					using DataTable rows = await MySQL.ReadAsync(read, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (rows.Rows.Count != 1)
					{
						throw new InvalidOperationException("Punishment account missing");
					}
					int tc = Convert.ToInt32(rows.Rows[0]["TraceCoins"]);
					int rc = Convert.ToInt32(rows.Rows[0]["RubleCoins"]);
					using MySqlCommand punishmentRead = new MySqlCommand("SELECT warns,warninfo,unwarn,unmute,ungunban,arrest,arrestinfo,demorgan,demorganinfo FROM characters WHERE uuid=@u");
					punishmentRead.Parameters.AddWithValue("@u", request.Uuid);
					DataTable dataTable = ((context != null) ? (await MySQL.ReadAsync(punishmentRead, budget.Token).ConfigureAwait(continueOnCapturedContext: false)) : null);
					DataTable punishmentRows = dataTable;
					try
					{
						if (context != null)
						{
							DataTable dataTable2 = punishmentRows;
							if (dataTable2 == null || dataTable2.Rows.Count != 1)
							{
								throw new InvalidOperationException("Punishment character missing");
							}
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Buyer buyer = target;
							if (buyer != null && buyer.IsCurrent() && target.Character.UUID == request.Uuid && target.Account.AccountId == request.AccountId)
							{
								target.Account.TraceCoins = tc;
								target.Account.RubleCoins = rc;
								publication = target;
							}
							if (context != null && Volatile.Read(in context.Terminal) == 0)
							{
								if (!string.Equals(PlayerSaveCoordinator.GetPendingPunishmentOperation(request.Uuid), request.Id, StringComparison.Ordinal))
								{
									throw new InvalidOperationException("Punishment projection operation changed");
								}
								if (context.IsCurrent() && Volatile.Read(in context.Applied) == 0)
								{
									ApplyCommittedPunishment(context);
									Volatile.Write(ref context.Applied, 1);
								}
								else
								{
									Buyer buyer2 = target;
									if (buyer2 != null && buyer2.IsCurrent() && Volatile.Read(in context.Applied) == 0)
									{
										ApplyCanonicalPunishment(context, target, punishmentRows.Rows[0]);
										Volatile.Write(ref context.Applied, 1);
									}
								}
								FinishPunishment(context);
							}
						}, budget.Token, "ProjectPunishmentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\StorefrontPurchases.Punishments.cs", 282).ConfigureAwait(continueOnCapturedContext: false);
						return true;
					}
					finally
					{
						if (punishmentRows != null)
						{
							((IDisposable)punishmentRows).Dispose();
						}
					}
				}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				bool flag = publication != null;
				if (flag)
				{
					bool flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: false, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag2)
					{
						flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: true, budget.Token, publication.Generation).ConfigureAwait(continueOnCapturedContext: false));
					}
					flag = flag2;
				}
				if (flag)
				{
					throw new EconomyEffectDeferredException("Punishment purchase HUD unconfirmed");
				}
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static void ApplyCanonicalPunishment(PunishmentPurchase context, Buyer buyer, DataRow row)
	{
		switch (context.Request.Punishment)
		{
		case 4:
			buyer.Character.Warns = ((!row.IsNull("warns")) ? Convert.ToInt32(row["warns"]) : 0);
			buyer.Character.WarnInfo = CharacterJsonCodec.DeserializeWarn(row.IsNull("warninfo") ? null : Convert.ToString(row["warninfo"]));
			buyer.Character.Unwarn = (row.IsNull("unwarn") ? DateTime.MinValue : Convert.ToDateTime(row["unwarn"]));
			break;
		case 5:
			Admin.ApplyMuteToOnline(context.Request.Uuid, (!row.IsNull("unmute")) ? Convert.ToInt32(row["unmute"]) : 0);
			break;
		case 6:
			if (PlayerSaveCoordinator.IsPunishmentOverride(context.Request.Uuid, context.Request.Id))
			{
				buyer.Character.DemorganTime = context.Buyer.Character.DemorganTime;
				buyer.Character.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(CharacterJsonCodec.SerializeDemorgan(context.Buyer.Character.DemorganInfo));
				buyer.Character.ArrestTime = context.Buyer.Character.ArrestTime;
				buyer.Character.ArrestInfo = CharacterJsonCodec.DeserializeArrest(CharacterJsonCodec.SerializeArrest(context.Buyer.Character.ArrestInfo));
				buyer.Character.ArrestType = context.Buyer.Character.ArrestType;
			}
			else
			{
				buyer.Character.DemorganTime = ((!row.IsNull("demorgan")) ? Convert.ToInt32(row["demorgan"]) : 0);
				buyer.Character.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(row.IsNull("demorganinfo") ? null : Convert.ToString(row["demorganinfo"]));
				buyer.Character.ArrestTime = ((!row.IsNull("arrest")) ? Convert.ToInt32(row["arrest"]) : 0);
				buyer.Character.ArrestInfo = CharacterJsonCodec.DeserializeArrest(row.IsNull("arrestinfo") ? null : Convert.ToString(row["arrestinfo"]));
				if (buyer.Character.ArrestTime == 0)
				{
					buyer.Character.ArrestType = 0;
				}
			}
			Spawn.ApplyCustodyToOnline(context.Request.Uuid);
			break;
		case 7:
			Admin.ApplyGunbanToOnline(context.Request.Uuid, (!row.IsNull("ungunban")) ? Convert.ToInt32(row["ungunban"]) : 0);
			break;
		}
	}

	private static void ApplyCommittedPunishment(PunishmentPurchase context)
	{
		Buyer buyer = context.Buyer;
		CharacterSaveSnapshot characterSaveSnapshot = context.Snapshot ?? throw new InvalidOperationException("Committed punishment snapshot missing");
		switch (context.Request.Punishment)
		{
		case 4:
			buyer.Character.Warns = characterSaveSnapshot.Warns;
			buyer.Character.WarnInfo = CharacterJsonCodec.DeserializeWarn(characterSaveSnapshot.Warninfo);
			buyer.Character.Unwarn = characterSaveSnapshot.Unwarn;
			break;
		case 5:
			if (buyer.Session.TimersData.MuteTimer != null)
			{
				Timers.Stop(buyer.Session.TimersData.MuteTimer);
			}
			buyer.Session.TimersData.MuteTimer = null;
			buyer.Character.Unmute = 0;
			buyer.Character.VoiceMuted = false;
			buyer.Player.SetSharedData("vmuted", false);
			break;
		case 6:
			if (!PlayerSaveCoordinator.IsPunishmentOverride(context.Request.Uuid, context.Request.Id))
			{
				NeptuneEvo.Core.Demorgan.Repository.ReleaseFromDemorgan(buyer.Player, notify: false, persist: false);
			}
			break;
		case 7:
			if (buyer.Session.TimersData.GunBanTimer != null)
			{
				Timers.Stop(buyer.Session.TimersData.GunBanTimer);
			}
			buyer.Session.TimersData.GunBanTimer = null;
			buyer.Character.Ungunban = 0;
			ClientEvents.client_removeEffect_Hud(buyer.Player, "gunban");
			break;
		}
		Notify.Send(buyer.Player, NotifyType.Success, NotifyPosition.BottomCenter, "Наказание снято, покупка сохранена.", 4000);
	}
}
