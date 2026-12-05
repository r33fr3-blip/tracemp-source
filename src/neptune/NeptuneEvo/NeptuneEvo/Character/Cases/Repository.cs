using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using MySqlConnector;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Character.Cases;

public class Repository
{
	private sealed class CaseLease
	{
		private readonly int uuid;

		private IDisposable? held;

		public CaseLease(int uuid)
		{
			this.uuid = uuid;
		}

		public async Task WaitAsync(CancellationToken ct = default(CancellationToken))
		{
			held = (await SaveGates.TryAcquireAsync(uuid.ToString(), 30000, ct).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new TimeoutException("Case save gate busy");
		}

		public void Release()
		{
			held?.Dispose();
			held = null;
		}
	}

	private static readonly nLog Log = new nLog("Core.Character.Cases.Repository");

	private static readonly AsyncKeyedGate SaveGates = new AsyncKeyedGate();

	private static CaseLease LockFor(int uuid)
	{
		return new CaseLease(uuid);
	}

	public static void ClearSaveLock(int uuid)
	{
	}

	public static async Task<T> RunExclusiveAsync<T>(int uuid, Func<Task<T>> action, CancellationToken ct)
	{
		CaseLease gate = LockFor(uuid);
		await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			return await action().ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			gate.Release();
		}
	}

	public static async Task<CasesData> Load(ServerBD db, int uuid)
	{
		try
		{
			global::Database.Cases cases = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Cases.Where((global::Database.Cases c) => c.Uuid == uuid));
			if (cases != null && !string.IsNullOrWhiteSpace(cases.CasesColumn))
			{
				Dictionary<byte, byte> dictionary = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(cases.CasesColumn);
				return new CasesData
				{
					Cases = (dictionary ?? new Dictionary<byte, byte>())
				};
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Load Exception: {arg}");
		}
		return new CasesData();
	}

	public static void Init(ExtPlayer player, CasesData? casesData)
	{
		try
		{
			ClientEvents.loadCasesCharacters(player, EventJson.Of(EventJson.From<LoadCasesCharactersA0Payload>(casesData ?? new CasesData())));
		}
		catch (Exception arg)
		{
			Log.Write($"Init Exception: {arg}");
		}
	}

	public static async Task<bool> Add(ExtPlayer player, byte caseId, byte amount = 1)
	{
		if (amount == 0)
		{
			return true;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			CharacterData originalCharacter = characterData;
			int uuid = player.GetUUID();
			CaseLease gate = LockFor(uuid);
			await gate.WaitAsync();
			try
			{
				characterData = player.GetCharacterData();
				if (characterData == null || characterData != originalCharacter || characterData.UUID != uuid)
				{
					return false;
				}
				Dictionary<byte, byte> cases = characterData.CasesData?.Cases;
				if (cases == null)
				{
					return false;
				}
				cases.TryGetValue(caseId, out var current);
				int num = current + amount;
				if (num > 255)
				{
					return false;
				}
				cases[caseId] = (byte)num;
				try
				{
					await SaveCore(player, uuid, characterData);
					return true;
				}
				catch
				{
					if (current == 0)
					{
						cases.Remove(caseId);
					}
					else
					{
						cases[caseId] = current;
					}
					throw;
				}
			}
			finally
			{
				gate.Release();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Add Exception: {arg}");
			return false;
		}
	}

	public static async Task<(bool Ok, bool Added)> AddByUuidIdempotentAsync(string operationKey, int uuid, byte caseId, byte amount, string domain, string kind)
	{
		if (string.IsNullOrWhiteSpace(operationKey) || uuid <= 0 || amount == 0)
		{
			return (Ok: false, Added: false);
		}
		if (string.IsNullOrWhiteSpace(domain) || string.IsNullOrWhiteSpace(kind))
		{
			return (Ok: false, Added: false);
		}
		string payload = JsonConvert.SerializeObject(new { uuid, caseId, amount });
		CaseLease gate = LockFor(uuid);
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			int attempt = 1;
			while (true)
			{
				try
				{
					return await AddByUuidIdempotentCoreAsync(operationKey, uuid, caseId, amount, domain, kind, payload).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception exception) when (attempt < 3 && MySqlTransient.ShouldRetry(exception))
				{
					await Task.Delay(50 * attempt).ConfigureAwait(continueOnCapturedContext: false);
				}
				attempt++;
			}
		}
		finally
		{
			gate.Release();
		}
	}

	private static async Task<(bool Ok, bool Added)> AddByUuidIdempotentCoreAsync(string operationKey, int uuid, byte caseId, byte amount, string domain, string kind, string payload)
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		(bool Ok, bool Added) result;
		await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			(bool Ok, bool Added) tuple;
			await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					EconomyOpRow op = await EconomyOps.EnsureInTransaction(connection, tx, operationKey, domain, kind, payload, uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (op == null)
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						tuple = (Ok: false, Added: false);
					}
					else if (EconomyOps.IsTerminalSuccess(op.Status))
					{
						await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
						tuple = (Ok: true, Added: false);
					}
					else
					{
						bool exists = false;
						Dictionary<byte, byte> cases;
						await using (MySqlCommand select = new MySqlCommand("SELECT `cases` FROM `cases` WHERE `uuid`=@u LIMIT 1 FOR UPDATE", connection, tx))
						{
							select.Parameters.AddWithValue("@u", uuid);
							object obj = await select.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							exists = obj != null && obj != DBNull.Value;
							cases = (exists ? (JsonConvert.DeserializeObject<Dictionary<byte, byte>>(Convert.ToString(obj) ?? "") ?? new Dictionary<byte, byte>()) : new Dictionary<byte, byte>());
						}
						cases.TryGetValue(caseId, out var value);
						int num = value + amount;
						if (num > 255)
						{
							await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
							tuple = (Ok: false, Added: false);
						}
						else
						{
							cases[caseId] = (byte)num;
							string value2 = JsonConvert.SerializeObject(cases);
							await using (MySqlCommand select = new MySqlCommand(exists ? "UPDATE `cases` SET `cases`=@c WHERE `uuid`=@u" : "INSERT INTO `cases` (`uuid`,`cases`) VALUES (@u,@c)", connection, tx))
							{
								select.Parameters.AddWithValue("@u", uuid);
								select.Parameters.AddWithValue("@c", value2);
								await select.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							if (!(await EconomyOps.MarkStatusInTransaction(connection, tx, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
							{
								await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (Ok: false, Added: false);
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								tuple = (Ok: true, Added: true);
							}
						}
					}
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
			result = tuple;
		}
		return result;
	}

	public static async Task<bool> Remove(ExtPlayer player, byte caseId, byte amount = 1, int? expectedUuid = null)
	{
		_ = 1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !characterData.CasesData.Cases.ContainsKey(caseId))
			{
				return false;
			}
			CharacterData originalCharacter = characterData;
			int uuid = player.GetUUID();
			if (expectedUuid.HasValue && expectedUuid != uuid)
			{
				return false;
			}
			CaseLease gate = LockFor(uuid);
			await gate.WaitAsync();
			try
			{
				characterData = player.GetCharacterData();
				if (characterData == null || characterData != originalCharacter || characterData.UUID != uuid || !characterData.CasesData.Cases.ContainsKey(caseId))
				{
					return false;
				}
				byte current = characterData.CasesData.Cases[caseId];
				if (amount == 0 || amount > current)
				{
					return false;
				}
				if (amount == current)
				{
					characterData.CasesData.Cases.Remove(caseId);
				}
				else
				{
					characterData.CasesData.Cases[caseId] = (byte)(current - amount);
				}
				try
				{
					await SaveCore(player, uuid, characterData);
					return true;
				}
				catch
				{
					characterData.CasesData.Cases[caseId] = current;
					throw;
				}
			}
			finally
			{
				gate.Release();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Remove Exception: {arg}");
			return false;
		}
	}

	public static async Task Save(ExtPlayer player)
	{
		_ = 1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uuid = player.GetUUID();
			CaseLease gate = LockFor(uuid);
			await gate.WaitAsync();
			try
			{
				characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				await SaveCore(player, uuid, characterData);
			}
			finally
			{
				gate.Release();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Save Exception: {arg}");
		}
	}

	private static async Task SaveCore(ExtPlayer player, int uuid, CharacterData characterData)
	{
		await using ServerBD db = ServerDb.OpenMain();
		Dictionary<byte, byte> dictionary = characterData.CasesData?.Cases;
		if (dictionary == null || dictionary.Count == 0)
		{
			await db.Cases.Where((global::Database.Cases c) => c.Uuid == uuid).DeleteAsync();
			Init(player, new CasesData
			{
				Cases = new Dictionary<byte, byte>()
			});
		}
		else
		{
			string cases = JsonConvert.SerializeObject(dictionary);
			await db.ExecuteAsync("INSERT INTO `cases` (`uuid`,`cases`) VALUES (@uuid, @cases) ON DUPLICATE KEY UPDATE `cases` = VALUES(`cases`)", new { uuid, cases });
			Init(player, characterData.CasesData);
		}
	}
}
