using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Chars;

public static class StorefrontSaveFence
{
	public static async Task<CharacterSaveSnapshot> PreservePurchasedAsync(ServerBD db, CharacterSaveSnapshot snapshot, CancellationToken ct)
	{
		MySqlConnection c = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Save connection missing"));
		MySqlTransaction tx = (MySqlTransaction)db.Transaction;
		CharacterSaveSnapshot result2;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT lvl FROM characters WHERE uuid=@u AND EXISTS (SELECT 1 FROM economy_ops WHERE op_key LIKE 'storefront:purchase:%' AND actor_uuid=@u AND domain='storefront' AND op_type='purchase' AND status='completed' AND JSON_VALID(payload_json) AND CAST(JSON_UNQUOTE(JSON_EXTRACT(payload_json,'$.Levels')) AS SIGNED)>0 AND CAST(JSON_UNQUOTE(JSON_EXTRACT(payload_json,'$.BaseLevel')) AS SIGNED)+CAST(JSON_UNQUOTE(JSON_EXTRACT(payload_json,'$.Levels')) AS SIGNED)>@l) FOR UPDATE", c, tx))
		{
			cmd.Parameters.AddWithValue("@u", snapshot.Uuid);
			cmd.Parameters.AddWithValue("@l", snapshot.Lvl);
			object obj = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			JObject json = JObject.FromObject(snapshot);
			bool changed = false;
			if (obj != null && obj != DBNull.Value && Convert.ToInt32(obj) > snapshot.Lvl)
			{
				json["Lvl"] = Convert.ToInt32(obj);
				changed = true;
			}
			List<bool> licenses = CharacterJsonCodec.DeserializeBoolFlags(snapshot.Licenses, 10, 10);
			if (!licenses[9])
			{
				await using MySqlCommand license = new MySqlCommand("SELECT licenses FROM characters WHERE uuid=@u AND EXISTS (SELECT 1 FROM economy_ops WHERE op_key LIKE 'storefront:purchase:%' AND actor_uuid=@u AND domain='storefront' AND op_type='purchase' AND status='completed' AND JSON_VALID(payload_json) AND JSON_EXTRACT(payload_json,'$.MilitaryLicense')=true) FOR UPDATE", c, tx);
				license.Parameters.AddWithValue("@u", snapshot.Uuid);
				object obj2 = await license.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				if (obj2 != null && obj2 != DBNull.Value && CharacterJsonCodec.DeserializeBoolFlags(Convert.ToString(obj2), 10, 10)[9])
				{
					licenses[9] = true;
					json["Licenses"] = CharacterJsonCodec.SerializeBoolFlags(licenses);
					changed = true;
				}
			}
			CharacterSaveSnapshot characterSaveSnapshot;
			await using (MySqlCommand premium = new MySqlCommand("SELECT premium_tier,premium_until,premium_last_tc_hour FROM characters WHERE uuid=@u AND premium_until>@now AND EXISTS (SELECT 1 FROM economy_ops WHERE status='completed' AND JSON_VALID(payload_json) AND ((op_key LIKE 'storefront:purchase:%' AND actor_uuid=@u AND CAST(JSON_UNQUOTE(JSON_EXTRACT(payload_json,'$.PremiumTier')) AS SIGNED)>0) OR (op_key LIKE 'donate:slot:%' AND JSON_CONTAINS(JSON_EXTRACT(payload_json,'$.Recipients'),@recipient)))) FOR UPDATE", c, tx))
			{
				premium.Parameters.AddWithValue("@u", snapshot.Uuid);
				premium.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				premium.Parameters.AddWithValue("@recipient", snapshot.Uuid.ToString(CultureInfo.InvariantCulture));
				await using (MySqlDataReader rows = await premium.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
					{
						byte b = rows.GetByte(0);
						DateTime dateTime = rows.GetDateTime(1);
						if (StarterRewardMerge.KeepExistingPremium(b, dateTime, (byte)snapshot.PremiumTier, snapshot.PremiumUntil))
						{
							json["PremiumTier"] = b;
							json["PremiumUntil"] = dateTime;
							json["PremiumLastTcHour"] = (rows.IsDBNull(2) ? JValue.CreateNull() : new JValue(rows.GetDateTime(2)));
							changed = true;
						}
					}
				}
				byte receiptMask = 0;
				Guid result;
				if (snapshot.PendingPunishmentOperationId != null)
				{
					if (!Guid.TryParseExact(snapshot.PendingPunishmentOperationId, "N", out result))
					{
						throw new ArgumentException("Invalid pending punishment snapshot");
					}
					if (tx == null)
					{
						throw new InvalidOperationException("Punishment save protection requires a transaction");
					}
					byte b2 = StorefrontPurchaseStore.CompletedPunishment(await EconomyOps.ReadByKeyForUpdateAsync(c, tx, "storefront:purchase:" + snapshot.PendingPunishmentOperationId).ConfigureAwait(continueOnCapturedContext: false), snapshot.Uuid, snapshot.PendingPunishmentOperationId);
					if (b2 != 0)
					{
						receiptMask |= (byte)(1 << (int)b2);
					}
				}
				if (snapshot.PendingPunishmentOverride)
				{
					receiptMask &= 0xBF;
				}
				if (snapshot.PendingCustodyWriteId != null && !Guid.TryParseExact(snapshot.PendingCustodyWriteId, "N", out result))
				{
					throw new ArgumentException("Invalid pending custody write snapshot");
				}
				byte punishmentMask = (byte)(receiptMask | PlayerSaveCoordinator.GetProtectedPunishments(snapshot.Uuid, snapshot.PendingCustodyWriteId));
				if (punishmentMask != 0)
				{
					await using MySqlCommand license = new MySqlCommand("SELECT warns,warninfo,unwarn,unmute,ungunban,arrest,arrestinfo,demorgan,demorganinfo FROM characters WHERE uuid=@u FOR UPDATE", c, tx);
					license.Parameters.AddWithValue("@u", snapshot.Uuid);
					await using MySqlDataReader rows = await license.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					if (!(await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InvalidOperationException("Punishment save recipient missing");
					}
					if ((punishmentMask & 0x10) != 0)
					{
						json["Warns"] = ((!rows.IsDBNull(0)) ? rows.GetInt32(0) : 0);
						json["Warninfo"] = (rows.IsDBNull(1) ? JValue.CreateNull() : new JValue(rows.GetString(1)));
						json["Unwarn"] = (rows.IsDBNull(2) ? DateTime.MinValue : rows.GetDateTime(2));
					}
					if ((punishmentMask & 0x20) != 0)
					{
						json["Unmute"] = ((!rows.IsDBNull(3)) ? rows.GetInt32(3) : 0);
					}
					if ((punishmentMask & 0x80) != 0)
					{
						json["Ungunban"] = ((!rows.IsDBNull(4)) ? rows.GetInt32(4) : 0);
					}
					if ((punishmentMask & 0x40) != 0)
					{
						json["Arrest"] = ((!rows.IsDBNull(5)) ? rows.GetInt32(5) : 0);
						json["Arrestinfo"] = (rows.IsDBNull(6) ? JValue.CreateNull() : new JValue(rows.GetString(6)));
						json["Demorgan"] = ((!rows.IsDBNull(7)) ? rows.GetInt32(7) : 0);
						json["Demorganinfo"] = (rows.IsDBNull(8) ? JValue.CreateNull() : new JValue(rows.GetString(8)));
					}
					changed = true;
				}
				characterSaveSnapshot = (changed ? (json.ToObject<CharacterSaveSnapshot>() ?? throw new InvalidOperationException("Invalid protected snapshot")) : snapshot);
			}
			result2 = characterSaveSnapshot;
		}
		return result2;
	}
}
