using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK.Models;

namespace Redage.SDK;

public static class MySQL
{
	private const int MaxAttempts = 3;

	private static MysqlSettings config = Settings.ReadAsync("mainDB", new MysqlSettings());

	private static nLog Log = new nLog("MySQL");

	private static string? Connection;

	private static string? LogsConnection;

	public static string LogDB = config.DataBase + "logs";

	public static bool Debug;

	public static void Init()
	{
		if (Connection == null)
		{
			Connection = BuildConnectionString(config, config.DataBase);
			LogsConnection = BuildConnectionString(config, config.DataBase + "logs");
		}
	}

	public static void RebindFromSettings()
	{
		string connection = Connection;
		string logsConnection = LogsConnection;
		config = Settings.ReadAsync("mainDB", new MysqlSettings());
		Connection = BuildConnectionString(config, config.DataBase);
		LogsConnection = BuildConnectionString(config, config.DataBase + "logs");
		LogDB = config.DataBase + "logs";
		if (!string.Equals(connection, Connection, StringComparison.Ordinal))
		{
			ClearPoolSafe(connection);
		}
		if (!string.Equals(logsConnection, LogsConnection, StringComparison.Ordinal))
		{
			ClearPoolSafe(logsConnection);
		}
	}

	public static string GetConnectionString(string database)
	{
		Init();
		return BuildConnectionString(config, database);
	}

	public static string GetMainConnectionString()
	{
		Init();
		return Connection ?? throw new InvalidOperationException("SQL connection is not configured");
	}

	public static string GetConnectionString(Mysql creds, string database)
	{
		return BuildConnectionString(creds, database);
	}

	private static string BuildConnectionString(Mysql creds, string database)
	{
		return new MySqlConnectionStringBuilder
		{
			Server = creds.Server,
			UserID = creds.User,
			Password = creds.Password,
			Database = database,
			SslMode = MySqlSslMode.None,
			Pooling = true,
			MinimumPoolSize = 0u,
			MaximumPoolSize = 100u,
			ConnectionTimeout = 15u,
			ConnectionIdleTimeout = 30u,
			ConnectionLifeTime = 120u,
			DefaultCommandTimeout = 30u,
			CancellationTimeout = 2,
			ConnectionReset = false,
			DnsCheckInterval = 0u,
			Keepalive = 10u,
			Pipelining = true,
			UseAffectedRows = true,
			AllowUserVariables = true,
			TreatTinyAsBoolean = false
		}.ConnectionString;
	}

	private static int BackoffMs(int attempt)
	{
		return Math.Min(2000, 200 * (1 << attempt));
	}

	private static MySqlCommand CloneCommand(MySqlCommand source)
	{
		MySqlCommand mySqlCommand = new MySqlCommand(source.CommandText)
		{
			CommandTimeout = source.CommandTimeout
		};
		foreach (MySqlParameter parameter in source.Parameters)
		{
			if (parameter != null)
			{
				string parameterName = parameter.ParameterName ?? string.Empty;
				mySqlCommand.Parameters.AddWithValue(parameterName, parameter.Value ?? DBNull.Value);
			}
		}
		return mySqlCommand;
	}

	private static void ClearPoolSafe(string? connectionString)
	{
		try
		{
			if (string.IsNullOrEmpty(connectionString))
			{
				return;
			}
			using MySqlConnection connection = new MySqlConnection(connectionString);
			MySqlConnection.ClearPool(connection);
		}
		catch
		{
		}
	}

	public static bool Test()
	{
		Log.Debug("Testing connection...");
		Init();
		bool flag = false;
		for (int i = 0; i < 3; i++)
		{
			try
			{
				using (MySqlConnection mySqlConnection = new MySqlConnection(Connection))
				{
					mySqlConnection.Open();
					Log.Debug("Connection is successful!", nLog.Type.Success);
					mySqlConnection.Close();
				}
				return true;
			}
			catch (ArgumentException ex)
			{
				Log.Write("Сonnection string contains an error\n" + ex.ToString(), nLog.Type.Error);
				return false;
			}
			catch (MySqlException ex2) when (!MySqlTransient.ShouldRetry(ex2))
			{
				switch (ex2.Number)
				{
				case 1042:
					Log.Write("Unable to connect to any of the specified MySQL hosts", nLog.Type.Error);
					break;
				case 0:
					Log.Write("Access denied", nLog.Type.Error);
					break;
				default:
					Log.Write($"({ex2.Number}) {ex2.Message}", nLog.Type.Error);
					break;
				}
				return false;
			}
			catch (Exception exception) when (MySqlTransient.ShouldRetry(exception) && i < 2)
			{
				if (!flag)
				{
					ClearPoolSafe(Connection);
					flag = true;
				}
				Thread.Sleep(BackoffMs(i));
			}
			catch (Exception arg)
			{
				Log.Write($"Test connection failed: {arg}", nLog.Type.Error);
				return false;
			}
		}
		return false;
	}

	public static void Query(MySqlCommand command)
	{
		try
		{
			ExecuteAsync(command).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("Query failed type=" + ex2.GetType().Name, nLog.Type.Error);
		}
	}

	public static async Task LogsQueryAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			await ExecuteLogsAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("LogsQueryAsync failed type=" + ex2.GetType().Name, nLog.Type.Error);
		}
	}

	public static async Task<int> ExecuteLogsAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken), int budgetMs = 30000)
	{
		if (command == null || string.IsNullOrWhiteSpace(command.CommandText))
		{
			throw new ArgumentException("SQL command is empty", "command");
		}
		Init();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, budgetMs);
		using MySqlCommand cmd = CloneCommand(command);
		using MySqlConnection connection = new MySqlConnection(LogsConnection);
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		cmd.Connection = connection;
		return await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async void LogsQuery(string command)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand(command);
			await LogsQueryAsync(cmd).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
		}
	}

	public static Task<DataTable> ReadLogsAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken))
	{
		Init();
		return ReadFromAsync(command, LogsConnection, cancellationToken, 15000);
	}

	public static DataTable? LogsQueryRead(MySqlCommand command)
	{
		try
		{
			Init();
			return ReadFromAsync(command, LogsConnection, default, 15000).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("LogsQueryRead failed type=" + ex2.GetType().Name, nLog.Type.Error);
			return null;
		}
	}

	public static void Query(string command)
	{
		using MySqlCommand command2 = new MySqlCommand(command);
		Query(command2);
	}

	public static async Task<int> ExecuteAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken), int budgetMs = 30000, bool? useAffectedRows = null)
	{
		if (command == null || string.IsNullOrWhiteSpace(command.CommandText))
		{
			throw new ArgumentException("SQL command is empty", "command");
		}
		Init();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, budgetMs);
		using MySqlCommand cmd = CloneCommand(command);
		string connectionString = GetMainConnectionString();
		if (useAffectedRows.HasValue)
		{
			connectionString = new MySqlConnectionStringBuilder(connectionString)
			{
				UseAffectedRows = useAffectedRows.Value
			}.ConnectionString;
		}
		using MySqlConnection connection = new MySqlConnection(connectionString);
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		cmd.Connection = connection;
		return await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task QueryAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			await ExecuteAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("QueryAsync failed type=" + ex2.GetType().Name, nLog.Type.Error);
		}
	}

	public static async Task<int> QueryAsyncAffected(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			return await ExecuteAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("QueryAsyncAffected failed type=" + ex2.GetType().Name, nLog.Type.Error);
			return 0;
		}
	}

	public static DataTable? QueryRead(MySqlCommand command)
	{
		try
		{
			return ReadAsync(command).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("QueryRead failed type=" + ex2.GetType().Name, nLog.Type.Error);
			return null;
		}
	}

	public static DataTable? QueryRead(string command)
	{
		using MySqlCommand command2 = new MySqlCommand(command);
		return QueryRead(command2);
	}

	public static void QueryReadStream(MySqlCommand command, Action<DbDataReader> processRow)
	{
		try
		{
			ReadStreamAsync(command, processRow).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("QueryReadStream failed type=" + ex2.GetType().Name, nLog.Type.Error);
		}
	}

	public static async Task ReadStreamAsync(MySqlCommand command, Action<DbDataReader> processRow, CancellationToken cancellationToken = default(CancellationToken), int budgetMs = 120000)
	{
		if (command == null || string.IsNullOrWhiteSpace(command.CommandText))
		{
			throw new ArgumentException("SQL command is empty", "command");
		}
		if (processRow == null)
		{
			throw new ArgumentNullException("processRow");
		}
		Init();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, budgetMs);
		using MySqlCommand cmd = CloneCommand(command);
		using MySqlConnection connection = new MySqlConnection(Connection);
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		cmd.Connection = connection;
		using MySqlDataReader reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
		{
			processRow(reader);
		}
	}

	public static Task<DataTable> ReadAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken), int budgetMs = 15000)
	{
		Init();
		return ReadFromAsync(command, Connection, cancellationToken, budgetMs);
	}

	private static async Task<DataTable> ReadFromAsync(MySqlCommand command, string? connectionString, CancellationToken cancellationToken, int budgetMs)
	{
		if (string.IsNullOrWhiteSpace(connectionString))
		{
			throw new InvalidOperationException("SQL connection is not configured");
		}
		if (command == null || string.IsNullOrWhiteSpace(command.CommandText))
		{
			throw new ArgumentException("SQL command is empty", "command");
		}
		Init();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, budgetMs);
		using MySqlCommand cmd = CloneCommand(command);
		int attempt = 0;
		while (true)
		{
			budget.Token.ThrowIfCancellationRequested();
			try
			{
				using MySqlConnection connection = new MySqlConnection(connectionString);
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				cmd.Connection = connection;
				using MySqlDataReader reader = await cmd.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				DataTable table = new DataTable();
				try
				{
					for (int i = 0; i < reader.FieldCount; i++)
					{
						string text = reader.GetName(i);
						string text2 = (string.IsNullOrEmpty(text) ? "Column" : text);
						int num = 0;
						if (string.IsNullOrEmpty(text))
						{
							text = text2;
						}
						while (table.Columns.Contains(text))
						{
							text = text2 + "_" + ++num;
						}
						table.Columns.Add(text, reader.GetFieldType(i));
					}
					while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
					{
						object[] values = new object[reader.FieldCount];
						reader.GetValues(values);
						table.Rows.Add(values);
					}
					return table;
				}
				catch
				{
					table.Dispose();
					throw;
				}
			}
			catch (Exception ex) when (!(ex is OperationCanceledException) && MySqlTransient.ShouldRetry(ex) && attempt < 2)
			{
				await Task.Delay(BackoffMs(attempt), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			attempt++;
		}
	}

	public static async Task<DataTable?> QueryReadAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			return await ReadAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("QueryReadAsync failed type=" + ex2.GetType().Name, nLog.Type.Error);
			return null;
		}
	}

	public static async Task<DataTable?> QueryReadAsync(string command, CancellationToken cancellationToken = default(CancellationToken))
	{
		using MySqlCommand cmd = new MySqlCommand(command);
		return await QueryReadAsync(cmd, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static int Insert(MySqlCommand command)
	{
		try
		{
			return checked((int)InsertAsync(command).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult());
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("Insert failed type=" + ex2.GetType().Name, nLog.Type.Error);
			return 0;
		}
	}

	public static async Task<long> InsertAsync(MySqlCommand command, CancellationToken cancellationToken = default(CancellationToken), int budgetMs = 30000)
	{
		if (command == null || string.IsNullOrWhiteSpace(command.CommandText))
		{
			throw new ArgumentException("SQL command is empty", "command");
		}
		Init();
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, budgetMs);
		using MySqlCommand cmd = CloneCommand(command);
		using MySqlConnection connection = new MySqlConnection(Connection);
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		cmd.Connection = connection;
		await cmd.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		return cmd.LastInsertedId;
	}

	public static string ConvertTime(DateTime dateTime)
	{
		return dateTime.ToString("s");
	}
}
