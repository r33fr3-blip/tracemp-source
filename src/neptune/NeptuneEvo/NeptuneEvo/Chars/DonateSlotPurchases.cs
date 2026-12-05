using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Premium;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class DonateSlotPurchases : Script
{
	private static readonly DonateSlotStore Store = new DonateSlotStore(MySQL.GetMainConnectionString);

	private static readonly nLog Log = new nLog("DonateSlotPurchases");

	[ServerEvent(Event.ResourceStart)]
	public void Register()
	{
		EconomyEffects.Register("donate:slot-projection:", ProjectAsync);
	}

	private static string[] Keys(DonateSlotPurchase p)
	{
		return p.Recipients.Select(EconomyWriteCoordinator.Character).Concat(new string[1] { "account:" + p.AccountId }).ToArray();
	}

	public static async Task<bool> BuyAsync(StorefrontPurchases.Buyer buyer, int slot, CancellationToken ct)
	{
		DonateSlotPurchase p = await Trigger.RunOnMainThreadAsync(() => (!buyer.IsUnchanged() || slot < 0 || slot > 2 || buyer.Account.Chars.Count <= slot) ? null : new DonateSlotPurchase
		{
			AccountId = checked((int)buyer.Account.AccountId),
			ActorUuid = (buyer.Character?.UUID ?? 0),
			Slot = slot,
			Recipients = ((buyer.Character == null) ? (from x in buyer.Account.Chars.Where((int x) => x > 0).Distinct()
				orderby x
				select x).ToArray() : new int[1] { buyer.Character.UUID })
		}, ct, "BuyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateSlotPurchases.cs", 25).ConfigureAwait(continueOnCapturedContext: false);
		if (p == null)
		{
			return false;
		}
		bool ok = await EconomyWriteCoordinator.RunAsync(Keys(p), async () =>
		{
			if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)buyer.IsUnchanged, ct, "BuyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateSlotPurchases.cs", 33).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			bool bought = await Store.PurchaseAsync(p, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (bought)
			{
				try
				{
					await ProjectHeldAsync(p, ct, buyer).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write("Slot committed; projection pending id=" + p.Id + ": " + ex.GetType().Name, nLog.Type.Warn);
				}
			}
			return bought;
		}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (ok)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(p.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
		}
		return ok;
	}

	private static async Task ProjectAsync(string? json)
	{
		DonateSlotPurchase p = JsonConvert.DeserializeObject<DonateSlotPurchase>(json ?? "") ?? throw new ArgumentException("Slot projection missing");
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				(ExtPlayer? Player, long Generation) recipient = default;
				await EconomyWriteCoordinator.RunAsync(Keys(p), async () =>
				{
					recipient = await ProjectHeldAsync(p, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (recipient.Player == null)
				{
					throw new EconomyEffectDeferredException("Slot recipient offline");
				}
				if (!(await CurrencyHudReceipts.PublishAsync(recipient.Player, rubles: false, budget.Token, recipient.Generation).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new EconomyEffectDeferredException("Slot currency HUD unconfirmed");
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

	private static async Task<(ExtPlayer? Player, long Generation)> ProjectHeldAsync(DonateSlotPurchase p, CancellationToken ct, StorefrontPurchases.Buyer? fallback = null)
	{
		using MySqlCommand cmd = new MySqlCommand("SELECT character1,character2,character3,TraceCoins,RubleCoins FROM accounts WHERE id=@a");
		cmd.Parameters.AddWithValue("@a", p.AccountId);
		DataTable accountRows = await MySQL.ReadAsync(cmd, ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (accountRows.Rows.Count != 1)
			{
				throw new InvalidOperationException("Slot account missing");
			}
			Dictionary<int, (byte Tier, DateTime? Until, DateTime? Hour)> premium = new Dictionary<int, (byte, DateTime?, DateTime?)>();
			int[] recipients = p.Recipients;
			foreach (int uuid in recipients)
			{
				using MySqlCommand read = new MySqlCommand("SELECT premium_tier,premium_until,premium_last_tc_hour FROM characters WHERE uuid=@u");
				read.Parameters.AddWithValue("@u", uuid);
				using (DataTable dataTable = await MySQL.ReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (dataTable.Rows.Count == 0)
					{
						goto end_IL_0226;
					}
					DataRow dataRow = dataTable.Rows[0];
					premium[uuid] = (Convert.ToByte(dataRow[0]), (dataRow[1] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(dataRow[1])), (dataRow[2] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(dataRow[2])));
					goto end_IL_018e;
					end_IL_0226:;
				}
				end_IL_018e:;
			}
			return await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer extPlayer = NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(p.AccountId);
				AccountData accountData = extPlayer?.GetAccountData();
				if (accountData == null || accountData.AccountId != p.AccountId)
				{
					accountData = fallback?.Account;
					extPlayer = null;
				}
				if (accountData == null || accountData.AccountId != p.AccountId)
				{
					throw new EconomyEffectDeferredException("Slot account offline");
				}
				DataRow dataRow2 = accountRows.Rows[0];
				accountData.Chars = new List<int>
				{
					Convert.ToInt32(dataRow2[0]),
					Convert.ToInt32(dataRow2[1]),
					Convert.ToInt32(dataRow2[2])
				};
				accountData.TraceCoins = Convert.ToInt32(dataRow2[3]);
				accountData.RubleCoins = Convert.ToInt32(dataRow2[4]);
				if (!string.IsNullOrEmpty(accountData.Login))
				{
					Main.Usernames[accountData.Login.ToLowerInvariant()] = accountData.Chars;
				}
				foreach (KeyValuePair<int, (byte, DateTime?, DateTime?)> item in premium)
				{
					NeptuneEvo.Premium.Repository.ClearMaxSlotsCache(item.Key);
					ExtPlayer extPlayer2 = Main.GetPlayerByUUID(item.Key);
					CharacterData characterData = extPlayer2?.GetCharacterData();
					if (extPlayer2?.GetAccountData()?.AccountId != p.AccountId)
					{
						characterData = ((fallback?.Character?.UUID == item.Key) ? fallback.Character : null);
						extPlayer2 = null;
					}
					if (characterData != null)
					{
						if (!StarterRewardMerge.KeepExistingPremium(characterData.PremiumTier, characterData.PremiumUntil, item.Value.Item1, item.Value.Item2))
						{
							characterData.PremiumTier = item.Value.Item1;
							characterData.PremiumUntil = item.Value.Item2;
							characterData.PremiumLastTcHour = item.Value.Item3;
						}
						if (extPlayer2 != null)
						{
							NeptuneEvo.Premium.Repository.SyncClient(extPlayer2);
							PropertyOverflowService.OnPremiumRenewed(extPlayer2);
						}
					}
				}
				if (extPlayer != null)
				{
					ClientEvents.unlockSlot(extPlayer, p.Slot);
				}
				return ((ExtPlayer live, long))(live: extPlayer, extPlayer?.GetSessionData()?.SessionGeneration ?? 0);
			}, ct, "ProjectHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateSlotPurchases.cs", 61).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			if (accountRows != null)
			{
				((IDisposable)accountRows).Dispose();
			}
		}
	}
}
