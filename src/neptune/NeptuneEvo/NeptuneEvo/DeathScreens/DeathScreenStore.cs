using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MySqlConnector;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.DeathScreens;

public static class DeathScreenStore
{
	private static MySqlConnection Connection()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		return new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
	}

	public static async Task<DeathSkinState> LoadAsync(int uuid)
	{
		DeathSkinState state = new DeathSkinState();
		DeathSkinState result;
		await using (MySqlConnection connection = Connection())
		{
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			DeathSkinState deathSkinState2;
			await using (MySqlCommand command = new MySqlCommand("SELECT entity_name,skin_id,equipped FROM character_death_skins WHERE character_uuid=@uuid", connection))
			{
				command.Parameters.AddWithValue("@uuid", uuid);
				DeathSkinState deathSkinState;
				await using (MySqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
				{
					while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
					{
						string text = reader.GetString(0);
						int @int = reader.GetInt32(1);
						if (DeathScreenCatalog.IsValid(text, @int))
						{
							if (!state.Owned.TryGetValue(text, out HashSet<int> value))
							{
								value = (state.Owned[text] = new HashSet<int>());
							}
							value.Add(@int);
							if (reader.GetBoolean(2))
							{
								state.Equipped[text] = @int;
							}
						}
					}
					deathSkinState = state;
				}
				deathSkinState2 = deathSkinState;
			}
			result = deathSkinState2;
		}
		return result;
	}

	public static async Task<bool> UnlockAsync(int uuid, string entity, int id)
	{
		if (uuid <= 0 || !DeathScreenCatalog.IsValid(entity, id))
		{
			return false;
		}
		bool result;
		await using (MySqlConnection connection = Connection())
		{
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			bool flag;
			await using (MySqlCommand command = new MySqlCommand("INSERT IGNORE INTO character_death_skins (character_uuid,entity_name,skin_id,equipped) VALUES (@uuid,@entity,@id,0)", connection))
			{
				command.Parameters.AddWithValue("@uuid", uuid);
				command.Parameters.AddWithValue("@entity", entity);
				command.Parameters.AddWithValue("@id", id);
				flag = await command.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false) == 1;
			}
			result = flag;
		}
		return result;
	}

	public static async Task<bool> EquipAsync(int uuid, string entity, int id)
	{
		if (uuid <= 0 || !DeathScreenCatalog.IsEntity(entity) || (id != -1 && !DeathScreenCatalog.IsValid(entity, id)))
		{
			return false;
		}
		bool result;
		await using (MySqlConnection connection = Connection())
		{
			await connection.OpenAsync().ConfigureAwait(continueOnCapturedContext: false);
			bool flag3;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.Serializable).ConfigureAwait(continueOnCapturedContext: false))
			{
				bool flag2;
				await using (MySqlCommand owned = new MySqlCommand("SELECT skin_id FROM character_death_skins WHERE character_uuid=@uuid AND entity_name=@entity FOR UPDATE", connection, tx))
				{
					owned.Parameters.AddWithValue("@uuid", uuid);
					owned.Parameters.AddWithValue("@entity", entity);
					bool found = id == -1;
					bool flag;
					await using (MySqlDataReader reader = await owned.ExecuteReaderAsync().ConfigureAwait(continueOnCapturedContext: false))
					{
						while (await reader.ReadAsync().ConfigureAwait(continueOnCapturedContext: false))
						{
							found |= reader.GetInt32(0) == id;
						}
						if (!found)
						{
							flag = false;
							goto IL_0436;
						}
					}
					goto end_IL_01fa;
					IL_0436:
					flag2 = flag;
					goto IL_0508;
					end_IL_01fa:;
				}
				await using (MySqlCommand owned = new MySqlCommand("UPDATE character_death_skins SET equipped=(skin_id=@id) WHERE character_uuid=@uuid AND entity_name=@entity", connection, tx))
				{
					owned.Parameters.AddWithValue("@uuid", uuid);
					owned.Parameters.AddWithValue("@entity", entity);
					owned.Parameters.AddWithValue("@id", id);
					await owned.ExecuteNonQueryAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
				flag3 = true;
				goto end_IL_01bb;
				IL_0508:
				flag3 = flag2;
				end_IL_01bb:;
			}
			result = flag3;
		}
		return result;
	}
}
