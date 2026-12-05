using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Weapons;

public static class Repository
{
	private static readonly Dictionary<(TableSideKind Side, int OwnerId), List<WeaponKitData>> KitsByOwner = new Dictionary<(TableSideKind, int), List<WeaponKitData>>();

	private static int _nextKitIdFraction = 1;

	private static int _nextKitIdOrganization = 1000;

	private static int PeekNextKitId(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return _nextKitIdOrganization;
		}
		return _nextKitIdFraction;
	}

	private static int AllocateKitId(TableSideKind side)
	{
		if (side != TableSideKind.Fraction)
		{
			return _nextKitIdOrganization++;
		}
		return _nextKitIdFraction++;
	}

	private static void BumpNextKitId(TableSideKind side, int id)
	{
		if (side == TableSideKind.Fraction)
		{
			if (id >= _nextKitIdFraction)
			{
				_nextKitIdFraction = id + 1;
			}
		}
		else if (id >= _nextKitIdOrganization)
		{
			_nextKitIdOrganization = id + 1;
		}
	}

	private static bool CanManage(ExtPlayer player, TableSideKind side, int ownerId)
	{
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(ownerId);
			if (fractionData == null)
			{
				return false;
			}
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				return player.IsFractionAccess(RankToAccess.OpenWeaponStock);
			}
			return true;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(ownerId);
		if (organizationData == null)
		{
			return false;
		}
		if (!organizationData.IsLeader(player.GetUUID()))
		{
			return player.IsOrganizationAccess(RankToAccess.OpenWeaponStock);
		}
		return true;
	}

	private static bool TryResolve(ExtPlayer player, TableSideKind side, out int ownerId, out Dictionary<int, RankData>? ranks, out List<RankToAccess>? defaultAccess)
	{
		ownerId = 0;
		ranks = null;
		defaultAccess = null;
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return false;
			}
			ownerId = fractionData.Id;
			ranks = fractionData.Ranks;
			defaultAccess = fractionData.DefaultAccess;
			return true;
		}
		if (player.GetOrganizationMemberData() == null)
		{
			return false;
		}
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null)
		{
			return false;
		}
		ownerId = organizationData.Id;
		ranks = organizationData.Ranks;
		defaultAccess = organizationData.DefaultAccess;
		return true;
	}

	private static void EnsureKits(TableSideKind side, int ownerId, List<RankToAccess>? defaultAccess)
	{
		if (defaultAccess == null)
		{
			defaultAccess = new List<RankToAccess>();
		}
		(TableSideKind, int) key = (side, ownerId);
		if (KitsByOwner.ContainsKey(key))
		{
			return;
		}
		if (WeaponKitPersistence.TryLoad(side, ownerId, out List<WeaponKitData> kits) && kits.Count > 0)
		{
			KitsByOwner[key] = kits;
			{
				foreach (WeaponKitData item2 in kits)
				{
					BumpNextKitId(side, item2.Id);
				}
				return;
			}
		}
		int num = 1;
		List<string> list;
		if (side == TableSideKind.Fraction)
		{
			list = new List<string>();
			num = 100;
			if (Configs.FractionWeapons.TryGetValue(ownerId, out Dictionary<string, int> value))
			{
				foreach (KeyValuePair<string, int> item3 in value)
				{
					list.Add(item3.Key);
					if (item3.Value < num)
					{
						num = item3.Value;
					}
				}
			}
			if (list.Count == 0)
			{
				num = 1;
			}
		}
		else
		{
			list = NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.Keys.ToList();
		}
		WeaponKitData item = new WeaponKitData
		{
			Id = AllocateKitId(side),
			Name = "Общий",
			MinRank = num,
			Weapons = list,
			Access = ((defaultAccess != null) ? new List<RankToAccess>(defaultAccess) : new List<RankToAccess>())
		};
		KitsByOwner[key] = new List<WeaponKitData> { item };
		WeaponKitPersistence.Save(side, ownerId, KitsByOwner[key], PeekNextKitId(side));
	}

	private static WeaponKitData? FindKit(TableSideKind side, int ownerId, int kitId)
	{
		if (!KitsByOwner.TryGetValue((side, ownerId), out List<WeaponKitData> value))
		{
			return null;
		}
		return value.FirstOrDefault((WeaponKitData k) => k.Id == kitId);
	}

	private static string WeaponDisplayName(string weaponKey)
	{
		if (Enum.TryParse<ItemId>(weaponKey, ignoreCase: true, out var result) && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(result, out ItemsInfo value))
		{
			return value.Name ?? weaponKey;
		}
		return weaponKey;
	}

	private static string WeaponTypeLabel(string weaponKey)
	{
		if (Enum.TryParse<ItemId>(weaponKey, ignoreCase: true, out var result) && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(result, out ItemsInfo value))
		{
			return value.Type ?? "Оружие";
		}
		return "Оружие";
	}

	private static HashSet<string> AllowedWeaponKeys(TableSideKind side, int ownerId)
	{
		if (side == TableSideKind.Fraction)
		{
			if (!Configs.FractionWeapons.TryGetValue(ownerId, out Dictionary<string, int> value))
			{
				return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			}
			return new HashSet<string>(value.Keys, StringComparer.OrdinalIgnoreCase);
		}
		return new HashSet<string>(NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.Keys, StringComparer.OrdinalIgnoreCase);
	}

	private static int CountMembersAtRank(TableSideKind side, int ownerId, int minRank)
	{
		if (side == TableSideKind.Fraction)
		{
			NeptuneEvo.Fractions.Manager.EnsureFracMembers(ownerId);
			if (NeptuneEvo.Fractions.Manager.AllMembers.ContainsKey(ownerId))
			{
				return Enumerable.Count(NeptuneEvo.Fractions.Manager.AllMembers[ownerId], (FractionMemberData m) => m.Rank >= minRank);
			}
			return 0;
		}
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(ownerId);
		if (NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(ownerId))
		{
			return Enumerable.Count(NeptuneEvo.Organizations.Manager.AllMembers[ownerId], (OrganizationMemberData m) => m.Rank >= minRank);
		}
		return 0;
	}

	public static void WeaponsLoad(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			QuickSetService.Manage(player);
			return;
		}
		try
		{
			if (!TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> ranks, out List<RankToAccess> defaultAccess))
			{
				return;
			}
			EnsureKits(side, ownerId, defaultAccess);
			var value = KitsByOwner[(side, ownerId)].Select((WeaponKitData kit) =>
			{
				string rank = "—";
				if (ranks != null && ranks.TryGetValue(kit.MinRank, out RankData value2))
				{
					rank = value2.Name;
				}
				return new
				{
					id = kit.Id,
					name = kit.Name,
					rank = rank,
					items = Enumerable.Range(1, Math.Min(5, Math.Max(kit.Weapons.Count, 1))).ToList(),
					members = CountMembersAtRank(side, ownerId, kit.MinRank)
				};
			}).ToList();
			Trigger.ClientEvent(player, TableSideEvents.WeaponsInit(side), JsonConvert.SerializeObject(value));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void WeaponKitLoad(ExtPlayer player, TableSideKind side, int kitId)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			QuickSetService.Manage(player);
			return;
		}
		try
		{
			if (!TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> _, out List<RankToAccess> defaultAccess))
			{
				return;
			}
			EnsureKits(side, ownerId, defaultAccess);
			WeaponKitData weaponKitData = FindKit(side, ownerId, kitId);
			if (weaponKitData != null)
			{
				var value = new
				{
					id = weaponKitData.Id,
					name = weaponKitData.Name,
					weapons = weaponKitData.Weapons.Select((string w) => new
					{
						name = WeaponDisplayName(w),
						type = WeaponTypeLabel(w)
					}).ToList()
				};
				Trigger.ClientEvent(player, TableSideEvents.WeaponKitInit(side), JsonConvert.SerializeObject(value));
				Trigger.ClientEvent(player, TableSideEvents.RankAccessInit(side), JsonConvert.SerializeObject(NeptuneEvo.Table.Repository.GetAccess(weaponKitData.Access)));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateKitName(ExtPlayer player, TableSideKind side, int kitId, string name)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			return;
		}
		try
		{
			if (!TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> _, out List<RankToAccess> defaultAccess) || !CanManage(player, side, ownerId))
			{
				return;
			}
			EnsureKits(side, ownerId, defaultAccess);
			WeaponKitData weaponKitData = FindKit(side, ownerId, kitId);
			if (weaponKitData != null)
			{
				name = Main.BlockSymbols(name)?.Trim() ?? "";
				if (!string.IsNullOrEmpty(name) && name.Length <= 36)
				{
					weaponKitData.Name = name;
					WeaponKitLoad(player, side, kitId);
					WeaponsLoad(player, side);
					WeaponKitPersistence.Save(side, ownerId, KitsByOwner[(side, ownerId)], PeekNextKitId(side));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateKitAccess(ExtPlayer player, TableSideKind side, int kitId, string json)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			return;
		}
		try
		{
			if (!TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> _, out List<RankToAccess> defaultAccess) || !CanManage(player, side, ownerId))
			{
				return;
			}
			EnsureKits(side, ownerId, defaultAccess);
			WeaponKitData weaponKitData = FindKit(side, ownerId, kitId);
			if (weaponKitData == null)
			{
				return;
			}
			Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<int, int> item in dictionary)
			{
				RankToAccess key = (RankToAccess)item.Key;
				AccessType value = (AccessType)item.Value;
				if (value == AccessType.Add && !weaponKitData.Access.Contains(key))
				{
					weaponKitData.Access.Add(key);
				}
				else if (value == AccessType.Remove && weaponKitData.Access.Contains(key))
				{
					weaponKitData.Access.Remove(key);
				}
			}
			WeaponKitPersistence.Save(side, ownerId, KitsByOwner[(side, ownerId)], PeekNextKitId(side));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateKitWeapons(ExtPlayer player, TableSideKind side, int kitId, string json)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			return;
		}
		try
		{
			if (!TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> _, out List<RankToAccess> defaultAccess) || !CanManage(player, side, ownerId))
			{
				return;
			}
			EnsureKits(side, ownerId, defaultAccess);
			WeaponKitData weaponKitData = FindKit(side, ownerId, kitId);
			if (weaponKitData == null)
			{
				return;
			}
			HashSet<string> source = AllowedWeaponKeys(side, ownerId);
			List<string>? obj = JsonConvert.DeserializeObject<List<string>>(json) ?? new List<string>();
			List<string> list = new List<string>();
			foreach (string selected in obj)
			{
				string text = source.FirstOrDefault((string k) => string.Equals(k, selected, StringComparison.OrdinalIgnoreCase) || string.Equals(WeaponDisplayName(k), selected, StringComparison.OrdinalIgnoreCase));
				if (text != null && !list.Contains(text, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(text);
				}
			}
			weaponKitData.Weapons = list;
			WeaponKitLoad(player, side, kitId);
			WeaponsLoad(player, side);
			WeaponKitPersistence.Save(side, ownerId, KitsByOwner[(side, ownerId)], PeekNextKitId(side));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void CreateWeaponKit(ExtPlayer player, TableSideKind side, string name)
	{
		if (side == TableSideKind.Organization || QuickSetService.Applies(player.GetFractionId()))
		{
			return;
		}
		try
		{
			if (TryResolve(player, side, out int ownerId, out Dictionary<int, RankData> _, out List<RankToAccess> defaultAccess) && CanManage(player, side, ownerId))
			{
				EnsureKits(side, ownerId, defaultAccess);
				name = Main.BlockSymbols(name)?.Trim() ?? "";
				if (string.IsNullOrEmpty(name))
				{
					name = "Новый набор";
				}
				if (name.Length > 36)
				{
					name = name.Substring(0, 36);
				}
				KitsByOwner[(side, ownerId)].Add(new WeaponKitData
				{
					Id = AllocateKitId(side),
					Name = name,
					MinRank = 1,
					Access = ((defaultAccess != null) ? new List<RankToAccess>(defaultAccess) : new List<RankToAccess>())
				});
				WeaponsLoad(player, side);
				WeaponKitPersistence.Save(side, ownerId, KitsByOwner[(side, ownerId)], PeekNextKitId(side));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
