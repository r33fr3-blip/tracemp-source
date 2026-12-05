using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB.Data;
using MySqlConnector;

namespace NeptuneEvo.Chars;

public static class DonateSlotSaveFence
{
	public static async Task<int[]> PreserveAsync(ServerBD db, long accountId, int[] captured, CancellationToken ct)
	{
		if (captured.Length != 3)
		{
			throw new ArgumentException("Three account slots required");
		}
		DbConnection? dbConnection = db.TryGetDbConnection();
		if (dbConnection == null || dbConnection.State != ConnectionState.Open)
		{
			await db.ExecuteAsync("SELECT 1", ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		MySqlConnection c = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Account save connection missing"));
		int[] result2;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT character1,character2,character3 FROM accounts WHERE id=@a FOR UPDATE", c, (MySqlTransaction)db.Transaction))
		{
			cmd.Parameters.AddWithValue("@a", accountId);
			int[] current;
			await using (MySqlDataReader rows = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					goto IL_038c;
				}
				current = new int[3]
				{
					rows.GetInt32(0),
					rows.GetInt32(1),
					rows.GetInt32(2)
				};
			}
			HashSet<int> existing = new HashSet<int>();
			if (Array.Exists(current, (int value) => value > 0) || Array.Exists(captured, (int value) => value > 0))
			{
				await using MySqlCommand characters = new MySqlCommand("SELECT uuid FROM characters WHERE uuid IN (@u0,@u1,@u2,@u3,@u4,@u5)", c, (MySqlTransaction)db.Transaction);
				for (int num = 0; num < 3; num++)
				{
					characters.Parameters.AddWithValue("@u" + num, current[num]);
					characters.Parameters.AddWithValue("@u" + (num + 3), captured[num]);
				}
				await using MySqlDataReader rows = await characters.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				while (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					existing.Add(rows.GetInt32(0));
				}
			}
			int[] result = (int[])captured.Clone();
			for (int num2 = 0; num2 < 3; num2++)
			{
				if (current[num2] > 0 && existing.Contains(current[num2]))
				{
					result[num2] = current[num2];
					continue;
				}
				if (captured[num2] > 0 && !existing.Contains(captured[num2]))
				{
					result[num2] = -1;
				}
				if (captured[num2] != -2 || current[num2] == -2)
				{
					continue;
				}
				await using MySqlCommand characters = new MySqlCommand("SELECT 1 FROM economy_ops WHERE op_key LIKE 'donate:slot:%' AND external_id=@a AND status='completed' AND JSON_VALID(payload_json) AND CAST(JSON_UNQUOTE(JSON_EXTRACT(payload_json,'$.Slot')) AS SIGNED)=@s LIMIT 1", c, (MySqlTransaction)db.Transaction);
				characters.Parameters.AddWithValue("@a", accountId);
				characters.Parameters.AddWithValue("@s", num2);
				if (await characters.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null)
				{
					result[num2] = ((current[num2] > 0) ? (-1) : current[num2]);
				}
			}
			result2 = result;
			goto end_IL_0169;
			IL_038c:
			result2 = captured;
			end_IL_0169:;
		}
		return result2;
	}
}
