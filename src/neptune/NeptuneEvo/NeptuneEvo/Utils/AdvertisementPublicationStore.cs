using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementPublicationStore
{
	private readonly Func<string> _connectionString;

	public AdvertisementPublicationStore(Func<string> connectionString)
	{
		_connectionString = connectionString ?? throw new ArgumentNullException("connectionString");
	}

	public async Task VerifySchemaAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("SELECT `ID`,`PublicationJson`,`PublicationNotifications`,`IsPremium`,`PublicationQueuedAt`,`PublicationPublishedAt`,`PublicationFailedAt`,`PublicationError` FROM `advertised` LIMIT 0", connection);
		using (await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
		{
		}
		using MySqlCommand engine = new MySqlCommand("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='advertised' AND ENGINE='InnoDB'", connection);
		if (Convert.ToInt32(await engine.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)) != 1)
		{
			throw new InvalidOperationException("Advertisement table must use InnoDB");
		}
		using MySqlCommand legacy = new MySqlCommand("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='advert_publications'", connection);
		if (Convert.ToInt32(await legacy.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)) != 0)
		{
			throw new InvalidOperationException("Advertisement publication migration is incomplete");
		}
	}

	public async Task<bool> ApproveAsync(int advertId, string editor, string response, DateTime closedAt, string? publicationJson, bool notifications, bool premium, CancellationToken cancellationToken = default(CancellationToken), Func<MySqlConnection, MySqlTransaction, CancellationToken, Task>? onApproved = null)
	{
		if (advertId <= 0 || string.IsNullOrWhiteSpace(editor))
		{
			throw new ArgumentException("Invalid approval");
		}
		bool commitStarted = false;
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
			using MySqlConnection connection = new MySqlConnection(_connectionString());
			await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand update = new MySqlCommand("UPDATE `advertised` SET `Editor`=@editor,`EditedAD`=@text,`Closed`=@closed,`Status`=1,`PublicationJson`=@payload,`PublicationNotifications`=@notifications,`IsPremium`=@premium,`PublicationQueuedAt`=@queued,`PublicationPublishedAt`=NULL,`PublicationFailedAt`=NULL,`PublicationError`=NULL WHERE `ID`=@id AND `Status`=0", connection, transaction);
			update.Parameters.AddWithValue("@editor", editor);
			update.Parameters.AddWithValue("@text", response);
			update.Parameters.AddWithValue("@closed", closedAt);
			update.Parameters.AddWithValue("@id", advertId);
			update.Parameters.AddWithValue("@payload", ((object)publicationJson) ?? ((object)DBNull.Value));
			update.Parameters.AddWithValue("@notifications", notifications);
			update.Parameters.AddWithValue("@premium", premium);
			update.Parameters.AddWithValue("@queued", (publicationJson == null) ? DBNull.Value : ((object)DateTime.UtcNow));
			if (await update.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				return MatchesDecision(await ReadDecisionAsync(connection, transaction, advertId, budget.Token).ConfigureAwait(continueOnCapturedContext: false), editor, response, publicationJson, notifications, premium);
			}
			if (onApproved != null)
			{
				await onApproved(connection, transaction, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			commitStarted = true;
			await transaction.CommitAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception error) when (commitStarted)
		{
			using CancellationTokenSource budget = new CancellationTokenSource(5000);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				_ = 6;
				try
				{
					return MatchesDecision(await ReadDecisionAsync(advertId, budget.Token).ConfigureAwait(continueOnCapturedContext: false), editor, response, publicationJson, notifications, premium);
				}
				catch (Exception)
				{
					throw new AdvertisementApprovalUnknownException(error);
				}
			}
		}
	}

	private static bool MatchesDecision(AdvertisementDecision? decision, string editor, string response, string? publicationJson, bool notifications, bool premium)
	{
		if (decision != null && string.Equals(decision.Editor, editor, StringComparison.Ordinal) && string.Equals(decision.Response, response, StringComparison.Ordinal))
		{
			if (publicationJson != null)
			{
				if (decision.HasPublication && string.Equals(decision.PublicationJson, publicationJson, StringComparison.Ordinal) && decision.Notifications == notifications)
				{
					return decision.Premium == premium;
				}
				return false;
			}
			return !decision.HasPublication;
		}
		return false;
	}

	public async Task<AdvertisementDecision?> ReadDecisionAsync(int advertId, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		return await ReadDecisionAsync(connection, transaction, advertId, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<AdvertisementDecision?> ReadDecisionAsync(MySqlConnection connection, MySqlTransaction transaction, int advertId, CancellationToken cancellationToken)
	{
		using MySqlCommand command = new MySqlCommand("SELECT `Editor`,`EditedAD`,`Closed`,`PublicationJson`,`PublicationNotifications`,`IsPremium` FROM `advertised` WHERE `ID`=@id AND `Status`=1 FOR UPDATE", connection, transaction);
		command.Parameters.AddWithValue("@id", advertId);
		using MySqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await reader.ReadAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) || reader.IsDBNull(0) || reader.IsDBNull(1))
		{
			return null;
		}
		return new AdvertisementDecision
		{
			Editor = reader.GetString(0),
			Response = reader.GetString(1),
			ClosedAt = reader.GetDateTime(2),
			HasPublication = !reader.IsDBNull(3),
			PublicationJson = (reader.IsDBNull(3) ? null : reader.GetString(3)),
			Notifications = reader.GetBoolean(4),
			Premium = reader.GetBoolean(5)
		};
	}

	public async Task<AdvertisementPublication?> GetNextAsync(bool notifications, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("SELECT `ID`,`PublicationJson` FROM `advertised` WHERE `Status`=1 AND `PublicationJson` IS NOT NULL AND `PublicationQueuedAt` IS NOT NULL AND `PublicationPublishedAt` IS NULL AND `PublicationFailedAt` IS NULL AND `PublicationNotifications`=@notifications ORDER BY `IsPremium` DESC,`PublicationQueuedAt`,`ID` LIMIT 1", connection);
		command.Parameters.AddWithValue("@notifications", notifications);
		using MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		if (!(await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return null;
		}
		return new AdvertisementPublication
		{
			AdvertId = reader.GetInt32(0),
			PayloadJson = reader.GetString(1)
		};
	}

	public async Task MarkPublishedAsync(int advertId, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("UPDATE `advertised` SET `PublicationPublishedAt`=@now,`PublicationError`=NULL WHERE `ID`=@id AND `Status`=1 AND `PublicationJson` IS NOT NULL AND `PublicationQueuedAt` IS NOT NULL AND `PublicationPublishedAt` IS NULL AND `PublicationFailedAt` IS NULL", connection);
		command.Parameters.AddWithValue("@now", DateTime.UtcNow);
		command.Parameters.AddWithValue("@id", advertId);
		await command.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task QuarantineAsync(int advertId, string reason, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("UPDATE `advertised` SET `PublicationFailedAt`=@now,`PublicationError`=@reason WHERE `ID`=@id AND `Status`=1 AND `PublicationJson` IS NOT NULL AND `PublicationQueuedAt` IS NOT NULL AND `PublicationPublishedAt` IS NULL", connection);
		command.Parameters.AddWithValue("@now", DateTime.UtcNow);
		command.Parameters.AddWithValue("@reason", (reason.Length > 256) ? reason.Substring(0, 256) : reason);
		command.Parameters.AddWithValue("@id", advertId);
		await command.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<(int Chat, int Notifications)> CountPendingAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("SELECT `PublicationNotifications`,COUNT(*) FROM `advertised` WHERE `Status`=1 AND `PublicationJson` IS NOT NULL AND `PublicationQueuedAt` IS NOT NULL AND `PublicationPublishedAt` IS NULL AND `PublicationFailedAt` IS NULL GROUP BY `PublicationNotifications`", connection);
		using MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		int chat = 0;
		int notifications = 0;
		while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
		{
			int num = checked((int)reader.GetInt64(1));
			if (reader.GetBoolean(0))
			{
				notifications = num;
			}
			else
			{
				chat = num;
			}
		}
		return (Chat: chat, Notifications: notifications);
	}

	public async Task<List<AdvertisementPublication>> LoadRecentAsync(DateTime sinceUtc, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(_connectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("SELECT `ID`,`PublicationJson`,`PublicationPublishedAt` FROM `advertised` WHERE `Status`=1 AND `PublicationJson` IS NOT NULL AND `PublicationPublishedAt`>=@since ORDER BY `PublicationPublishedAt`,`ID`", connection);
		command.Parameters.AddWithValue("@since", sinceUtc);
		List<AdvertisementPublication> result = new List<AdvertisementPublication>();
		using MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
		{
			result.Add(new AdvertisementPublication
			{
				AdvertId = reader.GetInt32(0),
				PayloadJson = reader.GetString(1),
				PublishedAtUtc = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc)
			});
		}
		return result;
	}
}
