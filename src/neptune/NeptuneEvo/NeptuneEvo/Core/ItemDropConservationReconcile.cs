using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class ItemDropConservationReconcile
{
	public static async Task<int> ReconcileUnambiguousGroundLinkageAsync()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		int result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			int num2;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					int num;
					await using (MySqlCommand fix = new MySqlCommand("UPDATE `items_data` i JOIN `item_drops` d ON d.`active_item_sql_id`=i.`auto_id` AND d.`status`='ground' LEFT JOIN `item_drops` d2 ON d2.`active_item_sql_id`=i.`auto_id` AND d2.`status`='ground' AND d2.`id`<>d.`id` SET i.`location`='ground', i.`data_id`=CONCAT('drop_', d.`id`) WHERE d2.`id` IS NULL AND NOT (i.`location`='ground' AND i.`data_id`=CONCAT('drop_', d.`id`))", connection, tx))
					{
						int fixedRows = await fix.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
						num = fixedRows;
					}
					num2 = num;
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
			result = num2;
		}
		return result;
	}
}
