using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.ArmorSkins;

public static class ArmorSkinPlayerStore
{
	private sealed class ArmorSkinUnlocksBlob
	{
		[JsonProperty("ids")]
		public List<int> Ids { get; set; } = new List<int>();
	}

	private static HashSet<int> ParseUnlockIds(string? json)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (string.IsNullOrWhiteSpace(json))
		{
			return hashSet;
		}
		try
		{
			ArmorSkinUnlocksBlob armorSkinUnlocksBlob = JsonConvert.DeserializeObject<ArmorSkinUnlocksBlob>(json);
			if (armorSkinUnlocksBlob?.Ids == null)
			{
				return hashSet;
			}
			foreach (int id in armorSkinUnlocksBlob.Ids)
			{
				hashSet.Add(id);
			}
		}
		catch
		{
		}
		return hashSet;
	}

	private static string SerializeUnlockIds(IEnumerable<int> ids)
	{
		return JsonConvert.SerializeObject(new ArmorSkinUnlocksBlob
		{
			Ids = (from x in ids.Distinct()
				orderby x
				select x).ToList()
		});
	}

	public static async Task LoadAsync(ServerBD db, int uuid, CharacterData ch)
	{
		ch.ArmorSkinUnlockIds.Clear();
		ch.ArmorSkinEquippedByDrawableKey.Clear();
		ArmorSkinUnlocks armorSkinUnlocks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.ArmorSkinUnlocks.Where((ArmorSkinUnlocks a) => a.CharacterUuid == uuid));
		if (armorSkinUnlocks != null)
		{
			foreach (int item in ParseUnlockIds(armorSkinUnlocks.UnlocksJson))
			{
				ch.ArmorSkinUnlockIds.Add(item);
			}
		}
		foreach (ArmorSkinEquippeds item2 in await LinqToDBAsyncCompatibility.ToListAsync(db.ArmorSkinEquipped.Where((ArmorSkinEquippeds a) => a.CharacterUuid == uuid)))
		{
			ch.ArmorSkinEquippedByDrawableKey[item2.DrawableKey] = item2.SkinId;
		}
	}

	public static string DrawableKey(bool genderMale, int drawable)
	{
		return (genderMale ? "1:" : "0:") + drawable;
	}

	public static async Task<bool> UnlockIfNewAsync(int uuid, CharacterData ch, int skinId)
	{
		(bool, bool) tuple = await EnsureUnlockedAsync(uuid, skinId).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1 || !tuple.Item2)
		{
			return false;
		}
		ch.ArmorSkinUnlockIds.Add(skinId);
		return true;
	}

	public static async Task<(bool Ok, bool Added)> EnsureUnlockedAsync(int uuid, int skinId)
	{
		if (uuid <= 0 || skinId < 0)
		{
			return (Ok: false, Added: false);
		}
		(bool Ok, bool Added) result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			using (DataConnectionTransaction tran = db.BeginTransaction(IsolationLevel.Serializable))
			{
				ArmorSkinUnlocks armorSkinUnlocks = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.ArmorSkinUnlocks.Where((ArmorSkinUnlocks a) => a.CharacterUuid == uuid));
				HashSet<int> hashSet = ParseUnlockIds(armorSkinUnlocks?.UnlocksJson);
				if (hashSet.Add(skinId))
				{
					string text = SerializeUnlockIds(hashSet);
					if (armorSkinUnlocks != null)
					{
						await db.ArmorSkinUnlocks.Where((ArmorSkinUnlocks a) => a.CharacterUuid == uuid).Set((ArmorSkinUnlocks a) => a.UnlocksJson, text).UpdateAsync();
					}
					else
					{
						await db.InsertAsync(new ArmorSkinUnlocks
						{
							CharacterUuid = uuid,
							UnlocksJson = text
						});
					}
					tran.Commit();
					goto end_IL_0099;
				}
				tran.Rollback();
				result = (Ok: true, Added: false);
				goto end_IL_0070;
				end_IL_0099:;
			}
			result = (Ok: true, Added: true);
			end_IL_0070:;
		}
		return result;
	}

	public static Task<bool> SetEquippedAsync(int uuid, CharacterData ch, ExtPlayer player, string drawableKey, int skinId, string browseMode, CancellationToken cancellationToken = default(CancellationToken))
	{
		SessionData session = player.SessionData;
		return EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			if (!(await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.GetCharacterData() != ch || player.SessionData != session || string.IsNullOrEmpty(drawableKey))
				{
					return false;
				}
				if (skinId < 0)
				{
					return true;
				}
				if (ArmorSkinVestSyntheticRegistry.IsSynthetic(skinId))
				{
					if (!ArmorSkinVestSyntheticRegistry.TryGet(skinId, out var info) || info.Kind == ArmorSkinSyntheticKind.FractionServiceDefault || info.Kind == ArmorSkinSyntheticKind.PlayerHeavyDefault || info.GenderMale != ch.Gender || drawableKey != DrawableKey(ch.Gender, info.Drawable))
					{
						return false;
					}
					int fractionId = player.GetFractionId();
					string text = ArmorSkinFractionSlug.TryGetSlug(fractionId);
					string browseMode2 = (string.IsNullOrWhiteSpace(browseMode) ? "player_light" : browseMode.Trim());
					return ArmorSkinVestSyntheticRegistry.IsSyntheticUnlocked(ch, fractionId, text ?? "", browseMode2, info);
				}
				ArmorSkinRow row;
				return ArmorSkinCatalog.TryGetRow(skinId, ch.Gender, out row) && row != null && row.Variation.HasValue && row.Texture.HasValue && !ArmorSkinCatalog.IsPlayerLightDefaultArmorSkin(row) && (ArmorSkinCatalog.IsFreeStandardSkin(row) || ch.ArmorSkinUnlockIds.Contains(skinId)) && drawableKey == DrawableKey(ch.Gender, row.Variation.Value);
			}, cancellationToken, "SetEquippedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ArmorSkins\\ArmorSkinPlayerStore.cs", 106).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			cancellationToken.ThrowIfCancellationRequested();
			bool result;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				using DataConnectionTransaction transaction = db.BeginTransaction(IsolationLevel.Serializable);
				if (skinId >= 0)
				{
					await db.ArmorSkinEquipped.Where((ArmorSkinEquippeds e) => e.CharacterUuid == uuid).DeleteAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					await db.InsertAsync(new ArmorSkinEquippeds
					{
						CharacterUuid = uuid,
						DrawableKey = drawableKey,
						SkinId = skinId
					}, null, null, null, null, TableOptions.NotSet, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await db.ArmorSkinEquipped.Where((ArmorSkinEquippeds e) => e.CharacterUuid == uuid && e.DrawableKey == drawableKey).DeleteAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() == ch && player.SessionData == session)
					{
						if (skinId < 0)
						{
							ch.ArmorSkinEquippedByDrawableKey.Remove(drawableKey);
						}
						else
						{
							ch.ArmorSkinEquippedByDrawableKey.Clear();
							ch.ArmorSkinEquippedByDrawableKey[drawableKey] = skinId;
						}
					}
				}, "SetEquippedAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\ArmorSkins\\ArmorSkinPlayerStore.cs", 141).ConfigureAwait(continueOnCapturedContext: false);
				result = true;
			}
			return result;
		}, 5000, cancellationToken);
	}
}
