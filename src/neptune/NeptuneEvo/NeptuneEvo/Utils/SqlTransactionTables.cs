using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;

namespace NeptuneEvo.Utils;

public static class SqlTransactionTables
{
	public static async Task RequireInnoDbAsync(MySqlConnection connection, CancellationToken ct, params string[] tables)
	{
		await RequireInnoDbAsync(connection, null, ct, tables).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task RequireInnoDbAsync(MySqlConnection connection, MySqlTransaction? transaction, CancellationToken ct, params string[] tables)
	{
		string[] names = tables.Distinct(StringComparer.Ordinal).ToArray();
		if (names.Length == 0)
		{
			throw new ArgumentException("Transaction tables required");
		}
		string[] array = (from index in Enumerable.Range(0, names.Length)
			select "@t" + index).ToArray();
		await using MySqlCommand cmd = new MySqlCommand("SELECT TABLE_NAME,ENGINE FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME IN (" + string.Join(",", array) + ")", connection, transaction);
		for (int num = 0; num < names.Length; num++)
		{
			cmd.Parameters.AddWithValue(array[num], names[num]);
		}
		Dictionary<string, string> engines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		await using MySqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		while (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
		{
			engines[reader.GetString(0)] = (reader.IsDBNull(1) ? "unknown" : reader.GetString(1));
		}
		string[] array2 = (from name in names
			where !engines.TryGetValue(name, out string value) || !string.Equals(value, "InnoDB", StringComparison.OrdinalIgnoreCase)
			select name + "=" + (engines.TryGetValue(name, out string value) ? value : "missing")).ToArray();
		if (array2.Length != 0)
		{
			throw new InvalidOperationException("Transaction tables require InnoDB: " + string.Join(", ", array2));
		}
	}
}
