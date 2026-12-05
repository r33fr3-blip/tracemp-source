using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class MarketPlaceReport
{
	public int Id { get; set; }

	public int ReporterUuid { get; set; }

	public string? ReporterName { get; set; }

	public int LotId { get; set; }

	public string? LotType { get; set; }

	public string? Description { get; set; }

	public DateTime CreateDate { get; set; }

	public bool IsProcessed { get; set; }

	public int? ProcessedBy { get; set; }

	public DateTime? ProcessedDate { get; set; }

	public static async Task<List<MarketPlaceReport>> ReadPendingAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("\r\n                SELECT id,reporter_uuid,reporter_name,lot_id,lot_type,description,\r\n                       create_date,is_processed,processed_by,processed_date\r\n                FROM marketplace_reports WHERE is_processed=0\r\n                ORDER BY create_date ASC,id ASC LIMIT 100", connection);
		using MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		List<MarketPlaceReport> reports = new List<MarketPlaceReport>();
		while (await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
		{
			reports.Add(new MarketPlaceReport
			{
				Id = reader.GetInt32(0),
				ReporterUuid = reader.GetInt32(1),
				ReporterName = (reader.IsDBNull(2) ? null : reader.GetString(2)),
				LotId = reader.GetInt32(3),
				LotType = (reader.IsDBNull(4) ? null : reader.GetString(4)),
				Description = (reader.IsDBNull(5) ? null : reader.GetString(5)),
				CreateDate = reader.GetDateTime(6),
				IsProcessed = reader.GetBoolean(7),
				ProcessedBy = (reader.IsDBNull(8) ? ((int?)null) : new int?(reader.GetInt32(8))),
				ProcessedDate = (reader.IsDBNull(9) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(9)))
			});
		}
		return reports;
	}

	public static async Task LogAsync(int reporterUuid, string reporterName, int lotId, string lotType, string description, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (reporterUuid <= 0 || lotId <= 0 || string.IsNullOrWhiteSpace(description))
		{
			throw new ArgumentException("Invalid marketplace report");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("\r\n                INSERT INTO marketplace_reports\r\n                (reporter_uuid,reporter_name,lot_id,lot_type,description,create_date,is_processed)\r\n                VALUES (@reporterUuid,@reporterName,@lotId,@lotType,@description,@createDate,0)", connection);
		command.Parameters.AddWithValue("@reporterUuid", reporterUuid);
		command.Parameters.AddWithValue("@reporterName", reporterName ?? "");
		command.Parameters.AddWithValue("@lotId", lotId);
		command.Parameters.AddWithValue("@lotType", lotType ?? "");
		command.Parameters.AddWithValue("@description", description);
		command.Parameters.AddWithValue("@createDate", DateTime.Now);
		await command.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<ReportProcessResult> MarkAsProcessed(int reportId, int adminUuid, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (reportId <= 0 || adminUuid <= 0)
		{
			throw new ArgumentOutOfRangeException("reportId");
		}
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
		using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
		await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		using MySqlCommand command = new MySqlCommand("\r\n                UPDATE marketplace_reports\r\n                SET is_processed=1,processed_by=@adminUuid,processed_date=@processedDate\r\n                WHERE id=@reportId AND is_processed=0", connection);
		command.Parameters.AddWithValue("@reportId", reportId);
		command.Parameters.AddWithValue("@adminUuid", adminUuid);
		command.Parameters.AddWithValue("@processedDate", DateTime.Now);
		if (await command.ExecuteNonQueryAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false) > 0)
		{
			return ReportProcessResult.Changed;
		}
		using MySqlCommand status = new MySqlCommand("SELECT is_processed FROM marketplace_reports WHERE id=@reportId", connection);
		status.Parameters.AddWithValue("@reportId", reportId);
		object obj = await status.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		if (obj == null)
		{
			return ReportProcessResult.NotFound;
		}
		if (Convert.ToBoolean(obj))
		{
			return ReportProcessResult.AlreadyProcessed;
		}
		throw new InvalidOperationException("Report status changed concurrently; refresh before retry");
	}
}
