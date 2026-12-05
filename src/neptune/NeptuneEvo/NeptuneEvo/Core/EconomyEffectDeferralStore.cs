using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Core;

public sealed class EconomyEffectDeferralStore
{
	private readonly Func<string> connectionString;

	public EconomyEffectDeferralStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public async Task<bool> DeferAsync(ulong id, string owner, string reason, DateTime next, CancellationToken ct)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		bool result;
		await using (MySqlConnection c = new MySqlConnection(connectionString()))
		{
			await c.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlCommand cmd = new MySqlCommand("UPDATE economy_effects SET status='pending',attempts=IF(attempts>0,attempts-1,0),next_attempt_at=@next,last_error=@reason,lease_owner=NULL,lease_until=NULL WHERE id=@id AND lease_owner=@owner AND status='running'", c))
			{
				cmd.Parameters.AddWithValue("@next", next);
				cmd.Parameters.AddWithValue("@reason", reason);
				cmd.Parameters.AddWithValue("@id", id);
				cmd.Parameters.AddWithValue("@owner", owner);
				flag = await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) == 1;
			}
			result = flag;
		}
		return result;
	}
}
