using System;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.DeathScreens;

public static class DeathWeaponStore
{
	private static readonly string Session = Guid.NewGuid().ToString("N");

	public static async Task<int> RecordAsync(int weapon, int victim, int generation, int epoch)
	{
		if (weapon <= 0)
		{
			return 0;
		}
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		int result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			await using (MySqlCommand insert = new MySqlCommand("INSERT IGNORE INTO death_weapon_kills (event_id,weapon_sql_id) VALUES (@event,@weapon)", connection))
			{
				insert.Parameters.AddWithValue("@event", $"{Session}:{victim}:{generation}:{epoch}");
				insert.Parameters.AddWithValue("@weapon", weapon);
				await insert.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			int num;
			await using (MySqlCommand count = new MySqlCommand("SELECT COUNT(*) FROM death_weapon_kills WHERE weapon_sql_id=@weapon", connection))
			{
				count.Parameters.AddWithValue("@weapon", weapon);
				num = Convert.ToInt32(await count.ExecuteScalarAsync().ConfigureAwait(continueOnCapturedContext: false));
			}
			result = num;
		}
		return result;
	}
}
