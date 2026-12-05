using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Save;
using Newtonsoft.Json.Linq;

namespace NeptuneEvo.Chars;

public static class StarterSaveFence
{
	public static async Task<CharacterSaveSnapshot> PreservePurchasedAsync(ServerBD db, CharacterSaveSnapshot snapshot, CancellationToken ct)
	{
		MySqlConnection connection = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Character save connection missing"));
		CharacterSaveSnapshot result;
		await using (MySqlCommand cmd = new MySqlCommand("SELECT starter_packs,lvl,licenses,premium_tier,premium_until,premium_last_tc_hour FROM characters WHERE uuid=@u FOR UPDATE", connection, (MySqlTransaction)db.Transaction))
		{
			cmd.Parameters.AddWithValue("@u", snapshot.Uuid);
			CharacterSaveSnapshot characterSaveSnapshot;
			await using (MySqlDataReader rows = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (!(await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					characterSaveSnapshot = snapshot;
				}
				else
				{
					List<int> first = CharacterJsonCodec.DeserializeStarterPacks(rows.IsDBNull(0) ? null : rows.GetString(0));
					List<int> second = CharacterJsonCodec.DeserializeStarterPacks(snapshot.StarterPacks);
					if (!first.Except(second).Any())
					{
						characterSaveSnapshot = snapshot;
					}
					else
					{
						JObject jObject = JObject.FromObject(snapshot);
						jObject["StarterPacks"] = rows.GetString(0);
						jObject["Lvl"] = Math.Max(snapshot.Lvl, rows.GetInt32(1));
						List<bool> list = CharacterJsonCodec.DeserializeBoolFlags(snapshot.Licenses, 10, 10);
						List<bool> list2 = CharacterJsonCodec.DeserializeBoolFlags(rows.IsDBNull(2) ? null : rows.GetString(2), 10, 10);
						while (list.Count < list2.Count)
						{
							list.Add(item: false);
						}
						for (int i = 0; i < list2.Count; i++)
						{
							list[i] |= list2[i];
						}
						jObject["Licenses"] = CharacterJsonCodec.SerializeBoolFlags(list);
						if (!StarterRewardMerge.KeepExistingPremium((byte)snapshot.PremiumTier, snapshot.PremiumUntil, rows.GetByte(3), rows.IsDBNull(4) ? ((DateTime?)null) : new DateTime?(rows.GetDateTime(4))))
						{
							jObject["PremiumTier"] = rows.GetSByte(3);
							jObject["PremiumUntil"] = (rows.IsDBNull(4) ? JValue.CreateNull() : new JValue(rows.GetDateTime(4)));
							jObject["PremiumLastTcHour"] = (rows.IsDBNull(5) ? JValue.CreateNull() : new JValue(rows.GetDateTime(5)));
						}
						characterSaveSnapshot = jObject.ToObject<CharacterSaveSnapshot>() ?? throw new InvalidOperationException("Invalid merged character snapshot");
					}
				}
			}
			result = characterSaveSnapshot;
		}
		return result;
	}
}
