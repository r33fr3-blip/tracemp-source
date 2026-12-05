using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public sealed class DonateCurrency : Script
{
	private sealed class Intent
	{
		public string Id = "";

		public string Message = "";

		public int AccountId;

		public int Delta;

		public AccountCurrency Currency;
	}

	private static readonly DurableOperationJournal Journal = new DurableOperationJournal(Path.Combine(Environment.GetEnvironmentVariable("TRACE_DURABLE_STATE_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "durable-state"), "donate-currency"));

	private static readonly ConcurrentDictionary<string, byte> Active = new ConcurrentDictionary<string, byte>();

	private static readonly nLog Log = new nLog("DonateCurrency");

	private static Timer? retry;

	private static int recovering;

	public static string Metrics => $"donateCurrencyPending={Journal.PendingCount} donateCurrencyActive={Active.Count}";

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		retry = new Timer((object? _) =>
		{
			Schedule();
		}, null, 1000, 1000);
	}

	private static void Schedule()
	{
		if (Interlocked.CompareExchange(ref recovering, 1, 0) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			try
			{
				foreach (JournalOperation row in await Journal.ReadPendingAsync(32, ct, rotate: true).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (Active.TryAdd(row.OperationId, 0))
					{
						try
						{
							Intent p = JsonConvert.DeserializeObject<Intent>(row.PayloadJson) ?? throw new InvalidDataException("Invalid donate intent");
							if (p.Id != row.OperationId || p.AccountId <= 0 || p.Delta == int.MinValue)
							{
								throw new InvalidDataException("Invalid donate identity");
							}
							await EconomyWriteCoordinator.RunAsync(new string[1] { "account:" + p.AccountId }, async () =>
							{
								if (await ApplyAsync(p, ct).ConfigureAwait(continueOnCapturedContext: false) && p.Delta < 0)
								{
									await RefundAsync(p, ct).ConfigureAwait(continueOnCapturedContext: false);
								}
								await Journal.AcknowledgeAsync(p.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
								return true;
							}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (OperationCanceledException) when (ct.IsCancellationRequested)
						{
							throw;
						}
						catch (Exception ex2)
						{
							Log.Write("Donate intent retained id=" + row.OperationId + ": " + ex2.GetType().Name, nLog.Type.Warn);
						}
						finally
						{
							Active.TryRemove(row.OperationId, out var _);
						}
					}
				}
			}
			finally
			{
				Interlocked.Exchange(ref recovering, 0);
			}
		}, "donate-currency-recovery", -1, default, 60000, TaskQueueWorkPolicy.MustRun, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateCurrency.cs", 29) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref recovering, 0);
		}
	}

	private static Task<bool> ApplyAsync(Intent p, CancellationToken ct)
	{
		return AccountCurrencyEngine.TryApplyAsync("donate:currency:" + p.Id, "donate", "currency", p.AccountId, p.Currency, p.Delta, JsonConvert.SerializeObject(p), ct);
	}

	private static async Task RefundAsync(Intent p, CancellationToken ct)
	{
		if (!(await AccountCurrencyEngine.TryApplyAsync("donate:refund:" + p.Id, "donate", "session_refund", p.AccountId, p.Currency, checked(-p.Delta), null, ct).ConfigureAwait(continueOnCapturedContext: false)))
		{
			throw new InvalidOperationException("Donate refund refused");
		}
	}

	public static async Task<bool> TryApplyAsync(StorefrontPurchases.Buyer buyer, AccountCurrency currency, int delta, string msg)
	{
		if (buyer.Account == null || delta == int.MinValue || delta == 0)
		{
			return false;
		}
		Intent p = new Intent
		{
			Id = Guid.NewGuid().ToString("N"),
			AccountId = checked((int)buyer.Account.AccountId),
			Currency = currency,
			Delta = delta,
			Message = msg
		};
		Active.TryAdd(p.Id, 0);
		try
		{
			return await EconomyWriteCoordinator.RunAsync(new string[1] { "account:" + p.AccountId }, async () =>
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
				using (SqlExecutionScope.Enter(budget.Token))
				{
					bool flag = delta < 0;
					if (flag)
					{
						flag = !(await Trigger.RunOnMainThreadAsync((Func<bool>)buyer.IsUnchanged, budget.Token, "TryApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateCurrency.cs", 73).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return false;
					}
					await Journal.PutAsync(p.Id, JsonConvert.SerializeObject(p), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await ApplyAsync(p, budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await Journal.AcknowledgeAsync(p.Id, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						return false;
					}
					bool result;
					await using (MySqlConnection c = new MySqlConnection(MySQL.GetMainConnectionString()))
					{
						await c.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						bool flag3;
						await using (MySqlCommand cmd = new MySqlCommand("SELECT TraceCoins,RubleCoins FROM accounts WHERE id=@a", c))
						{
							cmd.Parameters.AddWithValue("@a", p.AccountId);
							int tc;
							int rc;
							await using (MySqlDataReader rows = await cmd.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await rows.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Donate account missing");
								}
								tc = rows.GetInt32(0);
								rc = rows.GetInt32(1);
							}
							bool flag2 = await Trigger.RunOnMainThreadAsync(() =>
							{
								buyer.Account.TraceCoins = tc;
								buyer.Account.RubleCoins = rc;
								if (!buyer.IsUnchanged())
								{
									return false;
								}
								ClientEvents.client_accountStore_TraceCoins(buyer.Player, tc);
								ClientEvents.client_accountStore_RubleCoins(buyer.Player, rc);
								return true;
							}, budget.Token, "TryApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\DonateCurrency.cs", 79).ConfigureAwait(continueOnCapturedContext: false);
							if (delta < 0 && !flag2)
							{
								await RefundAsync(p, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								await Journal.AcknowledgeAsync(p.Id, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								flag3 = false;
							}
							else
							{
								await Journal.AcknowledgeAsync(p.Id, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								try
								{
									GameLog.AccountLog(p.AccountId, buyer.Account.HWID ?? "", buyer.Account.IP ?? "", buyer.Account.SocialClub ?? "", $"{msg} ({delta} {currency})");
								}
								catch (Exception ex2)
								{
									Log.Write("Donate audit log failed: " + ex2.GetType().Name, nLog.Type.Warn);
								}
								flag3 = true;
							}
						}
						result = flag3;
					}
					return result;
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("Donate currency recovery pending id=" + p.Id + ": " + ex.GetType().Name, nLog.Type.Error);
			return false;
		}
		finally
		{
			Active.TryRemove(p.Id, out var _);
		}
	}

	public static Task<bool> TryApplyRublesAsync(StorefrontPurchases.Buyer buyer, int value, string msg)
	{
		return TryApplyAsync(buyer, AccountCurrency.RubleCoins, value, msg);
	}

	public static async Task<(bool ok, int balanceAfter)> TryApplyTraceAsync(StorefrontPurchases.Buyer buyer, int value, string msg)
	{
		return (ok: await TryApplyAsync(buyer, AccountCurrency.TraceCoins, value, msg).ConfigureAwait(continueOnCapturedContext: false), balanceAfter: buyer.Account?.TraceCoins ?? 0);
	}
}
