using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;

namespace NeptuneEvo.Core;

public sealed class PayDayBalanceStore
{
	private readonly Func<string> connectionString;

	public PayDayBalanceStore(Func<string> connectionString)
	{
		this.connectionString = connectionString;
	}

	public async Task<PayDayOrganizationBalance?> ReadOrganizationAsync(int id, CancellationToken ct)
	{
		PayDayOrganizationBalance result;
		await using (MySqlConnection c = new MySqlConnection(connectionString()))
		{
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			PayDayOrganizationBalance payDayOrganizationBalance2;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT Money,reputation FROM organizations WHERE Organization=@id", c))
			{
				cmd.Parameters.AddWithValue("@id", id);
				PayDayOrganizationBalance payDayOrganizationBalance;
				await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					payDayOrganizationBalance = ((await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) ? new PayDayOrganizationBalance
					{
						Money = (reader.IsDBNull(0) ? 0 : reader.GetInt64(0)),
						Reputation = reader.GetInt32(1)
					} : null);
				}
				payDayOrganizationBalance2 = payDayOrganizationBalance;
			}
			result = payDayOrganizationBalance2;
		}
		return result;
	}

	public async Task<long?> ReadFractionAsync(int id, CancellationToken ct)
	{
		long? result;
		await using (MySqlConnection c = new MySqlConnection(connectionString()))
		{
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			long? num;
			await using (MySqlCommand cmd = new MySqlCommand("SELECT money FROM fractions WHERE id=@id", c))
			{
				cmd.Parameters.AddWithValue("@id", id);
				object obj = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				num = ((obj == null || obj == DBNull.Value) ? ((long?)null) : new long?(Convert.ToInt64(obj)));
			}
			result = num;
		}
		return result;
	}
}
