using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.DataProvider;
using LinqToDB.DataProvider.MySql;
using MySqlConnector;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public sealed class PayDayProgressStore
{
	private readonly Func<string> connectionString;

	public PayDayProgressStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public async Task<bool> IsAppliedAsync(string key, CancellationToken ct)
	{
		bool result;
		await using (MySqlConnection c = new MySqlConnection(connectionString()))
		{
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT status FROM economy_domain_acks WHERE ack_key=@k", c))
			{
				cmd.Parameters.AddWithValue("@k", key);
				flag = Convert.ToString(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) == "applied";
			}
			result = flag;
		}
		return result;
	}

	public async Task PersistAsync(PayDayProgressSnapshot state, CancellationToken ct)
	{
		if (state.Character == null || state.Uuid <= 0 || state.Character.Uuid != state.Uuid || state.Hour <= 0 || string.IsNullOrWhiteSpace(state.Key))
		{
			throw new ArgumentException("PayDay full character snapshot required");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			await using MySqlConnection c = new MySqlConnection(connectionString());
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await using MySqlTransaction tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				List<string> list = new List<string> { "characters", "customization", "questschar", "bindcfg", "chatcfg", "economy_domain_acks" };
				if (state.Character.BattlePass != null)
				{
					list.Add("battlepass");
				}
				if (state.Character.PhoneSettings != null)
				{
					list.Add("phoneinfo");
				}
				await SqlTransactionTables.RequireInnoDbAsync(c, tx, ct, list.ToArray()).ConfigureAwait(continueOnCapturedContext: false);
				await using (MySqlCommand owner = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@uuid FOR UPDATE", c, tx))
				{
					owner.Parameters.AddWithValue("@uuid", state.Uuid);
					if (await owner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						throw new InvalidOperationException("PayDay progress character missing");
					}
				}
				await using (MySqlCommand owner = new MySqlCommand("SELECT status FROM economy_domain_acks WHERE ack_key=@k FOR UPDATE", c, tx))
				{
					owner.Parameters.AddWithValue("@k", state.Key);
					if (!(Convert.ToString(await owner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) == "applied"))
					{
						goto end_IL_0533;
					}
					await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
					goto end_IL_0279;
					end_IL_0533:;
				}
				IDataProvider dataProvider = MySqlTools.GetDataProvider(MySqlVersion.MySql80, MySqlProvider.MySqlConnector);
				await using (ServerBD db = new ServerBD(new DataOptions().UseTransaction(dataProvider, tx)))
				{
					await NeptuneEvo.Character.Save.Repository.SaveSql(db, state.Character, markBankDirty: false).ConfigureAwait(continueOnCapturedContext: false);
				}
				await using (MySqlCommand owner = new MySqlCommand("INSERT INTO economy_domain_acks(ack_key,domain,status,payload_json,created_at,applied_at,last_error) VALUES(@k,'payday','applied',NULL,UTC_TIMESTAMP(),UTC_TIMESTAMP(),NULL) ON DUPLICATE KEY UPDATE status='applied',applied_at=UTC_TIMESTAMP(),last_error=NULL", c, tx))
				{
					owner.Parameters.AddWithValue("@k", state.Key);
					await owner.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				end_IL_0279:;
			}
			catch
			{
				try
				{
					await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				throw;
			}
		}
	}
}
