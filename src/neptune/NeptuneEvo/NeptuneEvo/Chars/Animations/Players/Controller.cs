using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using NeptuneEvo.Chars.Animations.Players.Classes;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Chars.Animations.Players;

public class Controller
{
	public static ConcurrentDictionary<int, PlayerAnimationsData> PurchasedPlayerAnimations = new ConcurrentDictionary<int, PlayerAnimationsData>();

	public static void OnStart()
	{
		DataTable dataTable = MySQL.QueryRead("SELECT * FROM `e-dev_animations`");
		if (dataTable?.Rows == null || dataTable.Rows.Count == 0)
		{
			return;
		}
		int num = 0;
		foreach (DataRow row in dataTable.Rows)
		{
			if (row != null)
			{
				List<string> purchasedAnimations = AnimationKeyStorage.Deserialize(row["purchased"]?.ToString(), out var needsRewrite);
				List<string> favouriteAnimations = AnimationKeyStorage.Deserialize(row["favourites"]?.ToString(), out var needsRewrite2);
				PlayerAnimationsData playerAnimationsData = new PlayerAnimationsData
				{
					UUID = Convert.ToInt32(row["uuid"]?.ToString() ?? "0"),
					PurchasedAnimations = purchasedAnimations,
					FavouriteAnimations = favouriteAnimations
				};
				PurchasedPlayerAnimations.TryAdd(playerAnimationsData.UUID, playerAnimationsData);
				if (needsRewrite | needsRewrite2)
				{
					playerAnimationsData.Update();
					num++;
				}
			}
		}
		Console.WriteLine($"Loaded E-Animations System ({PurchasedPlayerAnimations.Count})" + ((num > 0) ? $", compacted {num} rows" : string.Empty));
	}

	public static bool HasAnimation(int uuid, string animationKey)
	{
		animationKey = AnimationKeyStorage.ToCanonical(animationKey);
		if (animationKey.Length == 0)
		{
			return false;
		}
		if (!PurchasedPlayerAnimations.TryGetValue(uuid, out PlayerAnimationsData value) || !value.PurchasedAnimations.Contains(animationKey))
		{
			return false;
		}
		return true;
	}

	public static void AddAnimation(int uuid, string animationKey)
	{
		animationKey = AnimationKeyStorage.ToCanonical(animationKey);
		if (animationKey.Length == 0)
		{
			return;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (!PurchasedPlayerAnimations.TryGetValue(uuid, out PlayerAnimationsData value))
			{
				value = new PlayerAnimationsData
				{
					UUID = uuid,
					PurchasedAnimations = new List<string> { animationKey }
				};
				value.Create();
			}
			else
			{
				if (!value.PurchasedAnimations.Contains(animationKey))
				{
					value.PurchasedAnimations.Add(animationKey);
				}
				value.Update();
			}
		}
	}

	public static void SetFavourite(int uuid, string animationKey)
	{
		animationKey = AnimationKeyStorage.ToCanonical(animationKey);
		if (animationKey.Length == 0)
		{
			return;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(uuid))
		{
			if (!PurchasedPlayerAnimations.TryGetValue(uuid, out PlayerAnimationsData value))
			{
				value = new PlayerAnimationsData
				{
					UUID = uuid,
					FavouriteAnimations = new List<string> { animationKey }
				};
				value.Create();
			}
			else
			{
				if (value.FavouriteAnimations.Contains(animationKey))
				{
					value.FavouriteAnimations.Remove(animationKey);
				}
				else
				{
					value.FavouriteAnimations.Add(animationKey);
				}
				value.Update();
			}
		}
	}
}
