using System;
using System.Data;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Players.Phone.Messages;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public sealed class PhoneMessageStore
{
	private readonly Func<string> _connectionString;

	public PhoneMessageStore(Func<string> connectionString)
	{
		_connectionString = connectionString ?? throw new ArgumentNullException("connectionString");
	}

	public async Task<int> PersistAsync(PhoneMessageSnapshot message, CancellationToken cancellationToken = default(CancellationToken), SmsBattlePassIntent? battlePass = null)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		if (battlePass != null)
		{
			battlePass.Validate();
			if (battlePass.CharacterUuid != message.FromUuid || message.ToUuid <= 0 || battlePass.DayTicks != message.Date.Date.Ticks)
			{
				throw new ArgumentException("SMS BattlePass intent does not match the message");
			}
		}
		message = message.CopyForPersistence();
		if (message.FromUuid < 0 || message.ToUuid < 0 || (message.FromUuid == 0 && message.ToUuid == 0) || message.Date.Year < 1000 || message.Type < 0 || message.Type > 3 || message.Text == null || Encoding.UTF8.GetByteCount(message.Text) > 65535)
		{
			throw new ArgumentException("Invalid SMS snapshot", "message");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using (SqlExecutionScope.Enter(budget.Token))
		{
			using MySqlConnection connection = new MySqlConnection(_connectionString());
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, budget.Token, "phonemessage").ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand insert = new MySqlCommand("INSERT INTO `phonemessage` (`fromUuid`,`fromPhone`,`toUuid`,`toPhone`,`date`,`type`,`text`,`fromStatus`,`toStatus`) VALUES (@fromUuid,@fromPhone,@toUuid,@toPhone,@date,@type,@text,@fromStatus,@toStatus)", connection, transaction);
			insert.Parameters.AddWithValue("@fromUuid", message.FromUuid);
			insert.Parameters.AddWithValue("@fromPhone", message.FromPhone);
			insert.Parameters.AddWithValue("@toUuid", message.ToUuid);
			insert.Parameters.AddWithValue("@toPhone", message.ToPhone);
			insert.Parameters.AddWithValue("@date", message.Date);
			insert.Parameters.AddWithValue("@type", message.Type);
			insert.Parameters.AddWithValue("@text", message.Text);
			insert.Parameters.AddWithValue("@fromStatus", message.FromStatus);
			insert.Parameters.AddWithValue("@toStatus", message.ToStatus);
			await insert.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			int id = checked((int)insert.LastInsertedId);
			if (id <= 0)
			{
				throw new InvalidOperationException("phonemessage.autoId must generate a positive AUTO_INCREMENT identity");
			}
			if (battlePass != null)
			{
				await SmsBattlePassProgressStore.EnqueueInTransactionAsync(connection, transaction, battlePass, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			return id;
		}
	}
}
