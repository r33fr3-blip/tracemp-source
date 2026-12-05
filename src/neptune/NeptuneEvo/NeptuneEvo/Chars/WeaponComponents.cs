using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class WeaponComponents : Script
{
	private static readonly nLog Log = new nLog("Chars.WeaponComponents");

	public static IReadOnlyDictionary<uint, wComponentsData> WeaponsComponents = WeaponModificationCatalog.Components;

	public static async Task<bool> EnsureLoadedAsync(string dataId)
	{
		if (Repository.IsLocationReady(dataId))
		{
			return true;
		}
		if (!(await LocationHydrationFlight.EnsureAsync(dataId, () => Repository.TryEnsureLoaded(dataId)).ConfigureAwait(continueOnCapturedContext: false)) || !Repository.IsLocationReady(dataId))
		{
			return false;
		}
		RefreshBag(dataId);
		return true;
	}

	public static void RefreshBag(string dataId)
	{
		if (!dataId.StartsWith("weapon_", StringComparison.Ordinal) || !int.TryParse(dataId.Substring(7), out var sqlId))
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				InventoryItemData inventoryItemData = player.GetSessionData()?.ActiveWeap?.Item;
				if (inventoryItemData != null && inventoryItemData.SqlId == sqlId)
				{
					Give(player, (uint)WeaponRepository.GetHash(inventoryItemData.ItemId.ToString()), dataId, "weapon");
				}
				for (int i = 0; i < 5; i++)
				{
					if (Repository.GetItemData(player, "fastSlots", i).SqlId == sqlId)
					{
						Controller.SyncFromFastSlots(player);
						break;
					}
				}
			}
		}, "RefreshBag", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponComponents.cs", 34);
	}

	public static List<uint> GetComponents(ExtPlayer player, InventoryItemData itemData, uint weaponHash)
	{
		return GetComponents(weaponHash, $"weapon_{itemData.SqlId}", "weapon");
	}

	private static List<uint> GetComponents(uint weaponHash, string locationName, string location)
	{
		List<uint> list = new List<uint>();
		if (!WeaponsComponents.TryGetValue(weaponHash, out wComponentsData value) || value.Components == null)
		{
			return list;
		}
		if (!Repository.IsLocationReady(locationName))
		{
			EnsureLoadedAsync(locationName);
			return list;
		}
		if (Repository.ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2 != null && value2.TryGetValue(location, out var value3))
		{
			foreach (InventoryItemData value5 in value3.Values)
			{
				if (value5.Count > 0 && value5.ItemId != ItemId.Debug && value5.Data != null)
				{
					string[] array = value5.Data.Split('_');
					if (array.Length == 2 && uint.TryParse(array[0], out var result) && result == weaponHash && uint.TryParse(array[1], out var result2) && value.Components.TryGetValue(result2, out wComponentData value4) && WeaponModificationCatalog.Matches(value5.ItemId, value4) && !list.Contains(result2))
					{
						list.Add(result2);
					}
				}
			}
		}
		return list;
	}

	public static void Give(ExtPlayer player, uint weaponHash, string locationName, string Location)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (!Trigger.IsOnMainThread)
			{
				int playerId = player.Value;
				int generation = player.GetSessionData()?.SessionGeneration ?? 0;
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2))
					{
						InventoryItemData inventoryItemData = player2.GetSessionData()?.ActiveWeap?.Item;
						if (inventoryItemData != null && locationName == $"weapon_{inventoryItemData.SqlId}")
						{
							Give(player2, weaponHash, locationName, Location);
						}
					}
				}, "Give", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponComponents.cs", 86);
			}
			else
			{
				string text = $"{weaponHash}|" + JsonConvert.SerializeObject(GetComponents(weaponHash, locationName, Location));
				if (Main.GetSharedData(player, "weaponComponents", "") != text)
				{
					player.SetSharedData("weaponComponents", text);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Give Exception: " + ex.ToString());
		}
	}

	public static void Remove(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					player.SetSharedData("weaponComponents", "null");
				}, "Remove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponComponents.cs", 110);
			}
			else
			{
				player.SetSharedData("weaponComponents", "null");
			}
		}
		catch (Exception ex)
		{
			Log.Write("Remove Exception: " + ex.ToString());
		}
	}
}
