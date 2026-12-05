using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Core;

public sealed class VehicleDeletionStore
{
	private readonly Func<string> _connectionString;

	public VehicleDeletionStore(Func<string> connectionString)
	{
		_connectionString = connectionString;
	}

	public async Task<bool> DeleteAsync(VehicleDeleteRequest request, CancellationToken ct)
	{
		Validate(request);
		bool result;
		await using (MySqlConnection c = new MySqlConnection(_connectionString()))
		{
			await c.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await SqlTransactionTables.RequireInnoDbAsync(c, ct, "vehicles", "items_data", "e-dev_chiptuning").ConfigureAwait(continueOnCapturedContext: false);
			bool flag5;
			await using (MySqlTransaction tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				await CheckIdentityAsync(c, tx, request, ct).ConfigureAwait(continueOnCapturedContext: false);
				bool flag4;
				await using (MySqlCommand reusedPlate = new MySqlCommand("SELECT COUNT(*) FROM vehicles WHERE number=@n AND auto_id<>@i", c, tx))
				{
					Bind(reusedPlate, request);
					bool plateReused = Convert.ToInt64(await reusedPlate.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) != 0;
					bool flag3;
					await using (MySqlCommand items = new MySqlCommand("DELETE FROM items_data WHERE data_id=@bag " + (plateReused ? "" : "OR data_id=@oldbag"), c, tx))
					{
						items.Parameters.AddWithValue("@bag", "vehicle_" + request.SqlId);
						items.Parameters.AddWithValue("@oldbag", "vehicle_" + request.Number);
						await items.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						bool flag2;
						await using (MySqlCommand chip = new MySqlCommand("DELETE FROM `e-dev_chiptuning` WHERE vehicleId=@i", c, tx))
						{
							Bind(chip, request);
							await chip.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							bool flag;
							await using (MySqlCommand vehicle = new MySqlCommand("DELETE FROM vehicles WHERE auto_id=@i", c, tx))
							{
								Bind(vehicle, request);
								await vehicle.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								ct.ThrowIfCancellationRequested();
								await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
								flag = !plateReused;
							}
							flag2 = flag;
						}
						flag3 = flag2;
					}
					flag4 = flag3;
				}
				flag5 = flag4;
			}
			result = flag5;
		}
		return result;
	}

	private static void Validate(VehicleDeleteRequest request)
	{
		if (request == null || !Guid.TryParseExact(request.Id, "N", out var _) || request.SqlId <= 0 || string.IsNullOrWhiteSpace(request.Number) || request.Number.Length > 64 || string.IsNullOrWhiteSpace(request.Model) || request.Model.Length > 64 || request.OwnerUuid < 0)
		{
			throw new ArgumentException("Invalid vehicle deletion request");
		}
	}

	private static void Bind(MySqlCommand cmd, VehicleDeleteRequest request)
	{
		cmd.Parameters.AddWithValue("@i", request.SqlId);
		cmd.Parameters.AddWithValue("@n", request.Number);
		cmd.Parameters.AddWithValue("@m", request.Model);
		cmd.Parameters.AddWithValue("@u", request.OwnerUuid);
	}

	private static async Task CheckIdentityAsync(MySqlConnection c, MySqlTransaction tx, VehicleDeleteRequest request, CancellationToken ct)
	{
		await using MySqlCommand cmd = new MySqlCommand("SELECT number,model,owner_uuid FROM vehicles WHERE auto_id=@i FOR UPDATE", c, tx);
		Bind(cmd, request);
		await using MySqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		if (await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false) && (reader.GetString(0) != request.Number || reader.GetString(1) != request.Model || reader.GetInt32(2) != request.OwnerUuid))
		{
			throw new VehicleDeletionIdentityConflict();
		}
	}
}
