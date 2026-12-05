using System;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Jobs.Fishing.Classes;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing;

public sealed class FishingProgressStore
{
	private readonly Func<string> connectionString;

	public FishingProgressStore(Func<string> connectionString)
	{
		this.connectionString = connectionString ?? throw new ArgumentNullException("connectionString");
	}

	public async Task<FishingPlayerData> LoadAsync(int uuid, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uuid <= 0)
		{
			throw new ArgumentOutOfRangeException("uuid");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		budget.Token.ThrowIfCancellationRequested();
		using MySqlConnection connection = new MySqlConnection(connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		FishingPlayerData fishingPlayerData = await ReadAsync(connection, uuid, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		if (fishingPlayerData != null)
		{
			return fishingPlayerData;
		}
		using MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO `fishing_job` (`uuid`,`lvl`,`progress`,`total`) VALUES (@uuid,1,0,0)", connection);
		insert.Parameters.AddWithValue("@uuid", uuid);
		await insert.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		return (await ReadAsync(connection, uuid, budget.Token).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Fishing progress missing after creation");
	}

	private static async Task<FishingPlayerData?> ReadAsync(MySqlConnection connection, int uuid, CancellationToken token)
	{
		using MySqlCommand command = new MySqlCommand("SELECT `lvl`,`progress`,`total` FROM `fishing_job` WHERE `uuid`=@uuid LIMIT 1", connection);
		command.Parameters.AddWithValue("@uuid", uuid);
		using MySqlDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await reader.ReadAsync(token).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		FishingPlayerData fishingPlayerData = new FishingPlayerData
		{
			LVL = reader.GetInt32(0),
			Progress = reader.GetInt32(1),
			Total = reader.GetInt32(2)
		};
		if (fishingPlayerData.LVL < 1 || fishingPlayerData.Progress < 0 || fishingPlayerData.Total < 0)
		{
			throw new InvalidOperationException("Invalid persisted fishing progress");
		}
		return fishingPlayerData;
	}
}
