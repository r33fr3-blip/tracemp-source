using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Clothes;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public class FractionClothingSets : Script
{
	public static readonly nLog Log = new nLog("Fractions.FractionClothingSets");

	public static Dictionary<int, Vector3> FractionMainCloakrooms = new Dictionary<int, Vector3>
	{
		{
			6,
			Cityhall.CloakroomPosition
		},
		{
			7,
			Police.CloakroomPosition
		},
		{
			8,
			Ems.emsCheckpoints[4]
		},
		{
			9,
			Fbi.fbiCheckpoints[0]
		},
		{
			14,
			Army.ArmyCheckpoints[1]
		},
		{
			15,
			LsNewsSystem.LSNewsCoords[0]
		},
		{
			18,
			Sheriff.CloakroomPosition
		}
	};

	public static Dictionary<int, Vector3> FractionSecondCloakrooms = new Dictionary<int, Vector3> { 
	{
		9,
		Fbi.fbiCheckpoints[0]
	} };

	public static Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<bool, List<FractionSetData>>> FractionSets = new Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<bool, List<FractionSetData>>>();

	public static Dictionary<bool, Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<ClothesComponent, List<FractionClothesData>>>> FractionAvailableSets = new Dictionary<bool, Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<ClothesComponent, List<FractionClothesData>>>>();

	public static string NormalizeSetName(string? s)
	{
		return s?.Trim() ?? "";
	}

	public static bool TryGetAvailableSet(int clothingIndex, out ClothingSetData? set)
	{
		set = null;
		IReadOnlyList<ClothingSetData> availableSets = FractionClothingSetsData.AvailableSets;
		if (availableSets == null || clothingIndex < 0 || clothingIndex >= availableSets.Count)
		{
			return false;
		}
		set = availableSets[clothingIndex];
		return set != null;
	}

	public static int ScrubInvalidClothingIndices()
	{
		List<int> affectedFractionIds;
		return ScrubInvalidClothingIndices(out affectedFractionIds);
	}

	public static int ScrubInvalidClothingIndices(out List<int> affectedFractionIds)
	{
		affectedFractionIds = new List<int>();
		if (!ClothesComponents.HasClothesCatalog())
		{
			Log.Write("ScrubInvalidClothingIndices skipped: clothes catalog not loaded");
			return 0;
		}
		int removedIndex = 0;
		int removedCatalog = 0;
		int removedTexture = 0;
		foreach (KeyValuePair<NeptuneEvo.Fractions.Models.Fractions, Dictionary<bool, List<FractionSetData>>> fractionSet in FractionSets)
		{
			Dictionary<bool, List<FractionSetData>> value = fractionSet.Value;
			if (value == null)
			{
				continue;
			}
			bool flag = false;
			foreach (KeyValuePair<bool, List<FractionSetData>> item in value)
			{
				bool gender = item.Key;
				List<FractionSetData> value2 = item.Value;
				if (value2 == null || value2.Count == 0)
				{
					continue;
				}
				int count = value2.Count;
				value2.RemoveAll((FractionSetData f) =>
				{
					if (!TryGetAvailableSet(f.ClothingIndex, out ClothingSetData set) || set == null)
					{
						int num2 = removedIndex;
						removedIndex = num2 + 1;
						return true;
					}
					if (!ClothesComponents.TryGetClothesCatalogEntry(gender, set.Component, set.Variation, out ClothesData entry))
					{
						int num2 = removedCatalog;
						removedCatalog = num2 + 1;
						return true;
					}
					if (!ClothesComponents.IsKnownClothesTexture(entry, set.Color))
					{
						int num2 = removedTexture;
						removedTexture = num2 + 1;
						return true;
					}
					return false;
				});
				if (value2.Count != count)
				{
					flag = true;
				}
			}
			if (flag)
			{
				affectedFractionIds.Add((int)fractionSet.Key);
			}
		}
		int num = removedIndex + removedCatalog + removedTexture;
		if (num > 0)
		{
			Log.Write($"ScrubInvalidClothingIndices removed={num} index={removedIndex} catalog={removedCatalog} texture={removedTexture} fractions={affectedFractionIds.Count}");
		}
		return num;
	}

	public static void ScrubAndPersistInvalidClothingIndices()
	{
		int num = ScrubInvalidClothingIndices(out List<int> affectedFractionIds);
		if (num <= 0)
		{
			return;
		}
		Log.Write($"Scrubbed {num} invalid fraction clothing set index(es)");
		foreach (int item in affectedFractionIds)
		{
			int id = item;
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Stocks.SaveFractionClothingSets(id);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ScrubAndPersistInvalidClothingIndices", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionClothingSets.cs", 149);
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.FractionClothingSets.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			FractionAvailableSets.Add(key: true, new Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<ClothesComponent, List<FractionClothesData>>>());
			FractionAvailableSets.Add(key: false, new Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<ClothesComponent, List<FractionClothesData>>>());
			foreach (ClothingSetData availableSet in FractionClothingSetsData.AvailableSets)
			{
				if (availableSet.Component != ClothesComponent.None)
				{
					bool key = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(availableSet.Gender);
					if (!FractionAvailableSets[key].ContainsKey(availableSet.Fraction))
					{
						FractionAvailableSets[key][availableSet.Fraction] = new Dictionary<ClothesComponent, List<FractionClothesData>>();
					}
					if (!FractionAvailableSets[key][availableSet.Fraction].ContainsKey(availableSet.Component))
					{
						FractionAvailableSets[key][availableSet.Fraction][availableSet.Component] = new List<FractionClothesData>();
					}
					int num = FractionAvailableSets[key][availableSet.Fraction][availableSet.Component].FindIndex((FractionClothesData cd) => cd.DrawableId == availableSet.Variation);
					if (num != -1)
					{
						FractionAvailableSets[key][availableSet.Fraction][availableSet.Component][num].Textures.Add(availableSet.Color);
						continue;
					}
					FractionAvailableSets[key][availableSet.Fraction][availableSet.Component].Add(new FractionClothesData
					{
						DrawableId = availableSet.Variation,
						Textures = new List<int> { availableSet.Color }
					});
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	public static void OpenFractionClothingSetsMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			if (!FractionMainCloakrooms.ContainsKey(memberFractionData.Id) && !FractionSecondCloakrooms.ContainsKey(memberFractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantGetForm), 3000);
				return;
			}
			List<object> list = new List<object>();
			FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
			if (FractionSets.ContainsKey((NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id) && FractionSets[(NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id].ContainsKey(characterData.Gender))
			{
				List<FractionSetData> list2 = (from f in FractionSets[(NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id][characterData.Gender]
					where f.IsActive
					where f.Rank <= memberFractionData.Rank
					select f).ToList();
				List<string> list3 = new List<string>();
				foreach (FractionSetData item in list2)
				{
					string n = NormalizeSetName(item.SetName);
					if (!list3.Any((string x) => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
					{
						string rankName = ((fractionData?.Ranks != null && fractionData.Ranks.TryGetValue(item.Rank, out RankData value)) ? value.Name : item.Rank.ToString());
						list.Add(new
						{
							name = (item.SetName ?? ""),
							rank = item.Rank,
							rankName = rankName
						});
						list3.Add(n);
					}
				}
			}
			if (list.Count == 0 && !sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Нет активных комплектов формы", 3000);
			}
			var value2 = new
			{
				title = LangFunc.GetText(LangType.Ru, DataName.WorkClothes),
				onDuty = sessionData.WorkData.OnDuty,
				canEdit = player.IsFractionAccess(RankToAccess.ClothesEdit, notify: false),
				current = (sessionData.WorkData.OnDutyName ?? ""),
				kits = list
			};
			ClientEvents.client_frac_wardrobe_open(player, JsonConvert.SerializeObject(value2));
		}
		catch (Exception ex)
		{
			Log.Write("OpenFractionClothingSetsMenu Exception: " + ex.ToString());
		}
	}

	public static void WardrobeSelect(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem) || listItem == "null")
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			if (!FractionMainCloakrooms.ContainsKey(memberFractionData.Id) && !FractionSecondCloakrooms.ContainsKey(memberFractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantGetForm), 3000);
				return;
			}
			if ((!FractionMainCloakrooms.ContainsKey(memberFractionData.Id) || !(player.Position.DistanceTo(FractionMainCloakrooms[memberFractionData.Id]) < 5f)) && (!FractionSecondCloakrooms.ContainsKey(memberFractionData.Id) || !(player.Position.DistanceTo(FractionSecondCloakrooms[memberFractionData.Id]) < 5f)))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			if (listItem.StartsWith("edit:", StringComparison.Ordinal))
			{
				NeptuneEvo.Fractions.Table.Clothes.Repository.OpenEditFromWardrobe(player, listItem.Substring(5));
				return;
			}
			if (listItem == "takeoff")
			{
				if (sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EndWorkDay), 3000);
					sessionData.WorkData.OnDuty = false;
					sessionData.WorkData.OnDutyName = string.Empty;
					player.ClearAccessories();
					Customization.ApplyCharacter(player);
				}
				return;
			}
			if (FractionSets.ContainsKey((NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id) && FractionSets[(NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id].ContainsKey(characterData.Gender))
			{
				string typeNorm = NormalizeSetName(listItem);
				if ((from f in FractionSets[(NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id][characterData.Gender]
					where f.IsActive
					where f.Rank <= memberFractionData.Rank
					where string.Equals(NormalizeSetName(f.SetName), typeNorm, StringComparison.OrdinalIgnoreCase)
					select f).ToList().Count > 0)
				{
					sessionData.WorkData.OnDutyName = listItem;
					if (SetPlayerFactionClothingSet(player, memberFractionData.Id, listItem, characterData.Gender, isDutySet: true))
					{
						sessionData.WorkData.OnDutyName = listItem;
					}
					return;
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUseThisForm), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("WardrobeSelect Exception: " + ex.ToString());
		}
	}

	public static bool SetPlayerFactionClothingSet(ExtPlayer player, int fracid, string setname, bool gender, bool isDutySet = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return false;
			}
			if (FractionSets.ContainsKey((NeptuneEvo.Fractions.Models.Fractions)fracid) && FractionSets[(NeptuneEvo.Fractions.Models.Fractions)memberFractionData.Id].ContainsKey(gender))
			{
				string setnameNorm = NormalizeSetName(setname);
				List<FractionSetData> list = (from f in FractionSets[(NeptuneEvo.Fractions.Models.Fractions)fracid][gender]
					where f.Rank <= memberFractionData.Rank
					where string.Equals(NormalizeSetName(f.SetName), setnameNorm, StringComparison.OrdinalIgnoreCase)
					select f).ToList();
				if (list.Count > 0)
				{
					bool onDuty = sessionData.WorkData.OnDuty;
					sessionData.WorkData.OnDuty = false;
					player.ClearAccessories();
					ClothesComponents.ClearClothes(player, gender);
					foreach (FractionSetData item in list)
					{
						if (TryGetAvailableSet(item.ClothingIndex, out ClothingSetData set) && set != null && set.Fraction == (NeptuneEvo.Fractions.Models.Fractions)fracid)
						{
							if (NeptuneEvo.Chars.Repository.ClothesComponentToComponentId.ContainsKey(set.Component))
							{
								ClothesComponents.SetSpecialClothesFromCatalog(player, set.Component, set.Variation, set.Color);
							}
							if (NeptuneEvo.Chars.Repository.ClothesComponentToPropId.ContainsKey(set.Component))
							{
								ClothesComponents.SetSpecialAccessoriesFromCatalog(player, set.Component, set.Variation, set.Color);
							}
						}
					}
					NeptuneEvo.Chars.Repository.LoadAccessories(player, gender, isUpdateClothes: false);
					ClothesComponents.UpdateClothes(player, force: true);
					sessionData.WorkData.OnDuty = onDuty;
					if (isDutySet && !onDuty)
					{
						if (sessionData.WorkData.OnWork)
						{
							NeptuneEvo.Jobs.Repository.JobEnd(player);
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartWorkDay), 3000);
						sessionData.WorkData.OnDuty = true;
					}
					if (isDutySet)
					{
						NeptuneEvo.Fractions.Progress.Repository.Record(player, "wear_uniform", 1, "uniform");
					}
					return true;
				}
			}
			if (isDutySet)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUseThisForm), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetPlayerFactionClothingSet Exception: " + ex.ToString());
		}
		return false;
	}
}
