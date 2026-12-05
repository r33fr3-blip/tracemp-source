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
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Clothes;

public class Repository
{
	private static void ClearTempClothingData(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.TempClothingData.NewName = null;
			sessionData.TempClothingData.Gender = true;
			sessionData.TempClothingData.Rank = 0;
		}
	}

	public static void RestoreAfterFractionClothesEdit(ExtPlayer player)
	{
		if (player.GetSessionData()?.TempClothingData.NewName != null)
		{
			player.SetDefaultSkin();
			ClearTempClothingData(player);
		}
	}

	private static List<FractionSetData> EnsureGenderSets(NeptuneEvo.Fractions.Models.Fractions fraction, bool gender)
	{
		if (!FractionClothingSets.FractionSets.TryGetValue(fraction, out Dictionary<bool, List<FractionSetData>> value) || value == null)
		{
			value = new Dictionary<bool, List<FractionSetData>>();
			FractionClothingSets.FractionSets[fraction] = value;
		}
		if (!value.TryGetValue(gender, out var value2) || value2 == null)
		{
			value2 = (value[gender] = new List<FractionSetData>());
		}
		if (!value.ContainsKey(!gender))
		{
			value[!gender] = new List<FractionSetData>();
		}
		return value2;
	}

	private static bool IsNearCloakroom(ExtPlayer player, int fracId)
	{
		if (FractionClothingSets.FractionMainCloakrooms.TryGetValue(fracId, out Vector3 value) && player.Position.DistanceTo(value) < 10f)
		{
			return true;
		}
		if (FractionClothingSets.FractionSecondCloakrooms.TryGetValue(fracId, out Vector3 value2) && player.Position.DistanceTo(value2) < 10f)
		{
			return true;
		}
		return false;
	}

	private static bool HasCloakroom(int fracId)
	{
		if (!FractionClothingSets.FractionMainCloakrooms.ContainsKey(fracId))
		{
			return FractionClothingSets.FractionSecondCloakrooms.ContainsKey(fracId);
		}
		return true;
	}

	private static void QueueSaveSets(ExtPlayer player, int fracId)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await Stocks.SaveFractionClothingSets(fracId);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueSaveSets", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Clothes\\Repository.cs", 78) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void OpenEditFromWardrobe(ExtPlayer player, string name)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.ClothesEdit))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			if (!HasCloakroom(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			int id = fractionData.Id;
			if (id == 0)
			{
				return;
			}
			if (!IsNearCloakroom(player, id))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			string setName = FractionClothingSets.NormalizeSetName(name);
			if (!string.IsNullOrEmpty(setName))
			{
				bool gender = characterData.Gender;
				FractionSetData fractionSetData = EnsureGenderSets((NeptuneEvo.Fractions.Models.Fractions)id, gender).FirstOrDefault((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), setName, StringComparison.OrdinalIgnoreCase));
				if (fractionSetData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FormError), 3000);
				}
				else
				{
					OpenFractionClothesShop(player, id, gender, fractionSetData.SetName ?? setName, fractionSetData.Rank);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void OpenFractionClothesShop(ExtPlayer player, int fracId, bool gender, string setName, int rank)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		sessionData.TempClothingData.NewName = setName;
		sessionData.TempClothingData.Gender = gender;
		sessionData.TempClothingData.Rank = rank;
		TeleportDetectMonitor.ChangeDimensionArmed(player, 10u);
		FractionClothingSets.SetPlayerFactionClothingSet(player, fracId, setName, gender);
		sessionData.WorkData.OnDuty = false;
		sessionData.WorkData.OnDutyName = string.Empty;
		List<string> list = new List<string>();
		List<KeyValuePair<ClothesComponent, List<FractionClothesData>>> list2 = FractionClothingSets.FractionAvailableSets[gender][(NeptuneEvo.Fractions.Models.Fractions)fracId].ToList();
		Dictionary<string, List<ClientshopOpenA3Item>> dictionary = new Dictionary<string, List<ClientshopOpenA3Item>>();
		foreach (KeyValuePair<ClothesComponent, List<FractionClothesData>> item in list2)
		{
			string text = item.Key.ToString();
			List<ClientshopOpenA3Item> list3 = new List<ClientshopOpenA3Item>();
			foreach (FractionClothesData item2 in item.Value)
			{
				list3.Add(new ClientshopOpenA3Item
				{
					id = item2.DrawableId,
					price = item2.Textures
				});
			}
			dictionary[text] = list3;
			list.Add(text);
		}
		TeleportDetectMonitor.ResetAfterServerTeleport(player);
		TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
		ClientEvents.client_ipad_close(player);
		ClientEvents.client_shop_open(player, "clothes", gender, EventJson.Of(list), EventJson.Of(dictionary), 2, setName);
	}

	public static void ClothesLoad(ExtPlayer player)
	{
		if (!player.IsFractionAccess(RankToAccess.ClothesEdit))
		{
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null)
		{
			return;
		}
		List<object> clothesList = new List<object>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (FractionClothingSets.FractionSets.TryGetValue((NeptuneEvo.Fractions.Models.Fractions)fractionData.Id, out Dictionary<bool, List<FractionSetData>> value) && value != null)
		{
			if (value.TryGetValue(key: true, out var value2) && value2 != null)
			{
				foreach (FractionSetData item in value2.ToList())
				{
					AddSet(gender: true, item);
				}
			}
			if (value.TryGetValue(key: false, out var value3) && value3 != null)
			{
				foreach (FractionSetData item2 in value3.ToList())
				{
					AddSet(gender: false, item2);
				}
			}
		}
		ClientEvents.client_frac_main_clothes(player, JsonConvert.SerializeObject(new RowsOnlyPayload
		{
			Rows = clothesList
		}));
		void AddSet(bool gender, FractionSetData fractionSet)
		{
			string text = FractionClothingSets.NormalizeSetName(fractionSet.SetName);
			if (seen.Add((gender ? "m" : "f") + ":" + text))
			{
				string rankName = ((fractionData.Ranks != null && fractionData.Ranks.TryGetValue(fractionSet.Rank, out RankData value4)) ? value4.Name : fractionSet.Rank.ToString());
				clothesList.Add(new
				{
					gender = gender,
					name = fractionSet.SetName,
					rank = fractionSet.Rank,
					rankName = rankName,
					active = fractionSet.IsActive
				});
			}
		}
	}

	public static void ClothesUpdate(ExtPlayer player, string oldName, string newName, int rank, bool gender)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.ClothesEdit) || player.GetSessionData() == null || player.GetCharacterData() == null)
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			if (!HasCloakroom(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			int id = fractionData.Id;
			if (id == 0)
			{
				return;
			}
			if (!IsNearCloakroom(player, id))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			if (!FractionClothingSets.FractionAvailableSets.TryGetValue(gender, out Dictionary<NeptuneEvo.Fractions.Models.Fractions, Dictionary<ClothesComponent, List<FractionClothesData>>> value) || value == null || !value.ContainsKey((NeptuneEvo.Fractions.Models.Fractions)id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			newName = FractionClothingSets.NormalizeSetName(Main.BlockSymbols(newName));
			if (string.IsNullOrEmpty(newName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите название формы", 3000);
				return;
			}
			List<FractionSetData> source = EnsureGenderSets((NeptuneEvo.Fractions.Models.Fractions)id, gender);
			string oldNorm = FractionClothingSets.NormalizeSetName(oldName);
			if (!string.Equals(oldNorm, newName, StringComparison.OrdinalIgnoreCase))
			{
				if (source.Any((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), newName, StringComparison.OrdinalIgnoreCase)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, gender ? LangFunc.GetText(LangType.Ru, DataName.ThisNameMaleFormUsed) : LangFunc.GetText(LangType.Ru, DataName.ThisNameFemaleFormUsed), 3000);
					return;
				}
				bool flag = false;
				foreach (FractionSetData item in source.Where((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), oldNorm, StringComparison.OrdinalIgnoreCase)))
				{
					item.SetName = newName;
					item.Rank = rank;
					flag = true;
				}
				if (flag)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucEditFormName), 5000);
					QueueSaveSets(player, id);
					ClothesLoad(player);
				}
			}
			else
			{
				bool flag2 = false;
				foreach (FractionSetData item2 in source.Where((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), oldNorm, StringComparison.OrdinalIgnoreCase)))
				{
					item2.Rank = rank;
					flag2 = true;
				}
				if (flag2)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucEditFormName), 5000);
					QueueSaveSets(player, id);
					ClothesLoad(player);
				}
			}
			OpenFractionClothesShop(player, id, gender, newName, rank);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void ClothesDelete(ExtPlayer player, string name, bool gender)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.ClothesEdit))
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			if (!HasCloakroom(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			int id = fractionData.Id;
			if (id == 0)
			{
				return;
			}
			if (!IsNearCloakroom(player, id))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
				return;
			}
			string setName = FractionClothingSets.NormalizeSetName(name);
			if (string.IsNullOrEmpty(setName))
			{
				return;
			}
			List<FractionSetData> list = EnsureGenderSets((NeptuneEvo.Fractions.Models.Fractions)id, gender);
			List<FractionSetData> list2 = list.Where((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), setName, StringComparison.OrdinalIgnoreCase)).ToList();
			if (list2.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FormError), 3000);
				return;
			}
			foreach (FractionSetData item in list2)
			{
				list.Remove(item);
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.TempClothingData.NewName != null && string.Equals(FractionClothingSets.NormalizeSetName(sessionData.TempClothingData.NewName), setName, StringComparison.OrdinalIgnoreCase) && sessionData.TempClothingData.Gender == gender)
			{
				ClearTempClothingData(player);
				player.SetDefaultSkin();
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Форма удалена", 3000);
			QueueSaveSets(player, id);
			ClothesLoad(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void ClothesSetActive(ExtPlayer player, string name, bool gender, bool active)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.ClothesEdit))
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			if (!HasCloakroom(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			int id = fractionData.Id;
			if (id == 0)
			{
				return;
			}
			string setName = FractionClothingSets.NormalizeSetName(name);
			if (string.IsNullOrEmpty(setName))
			{
				return;
			}
			List<FractionSetData> list = (from f in EnsureGenderSets((NeptuneEvo.Fractions.Models.Fractions)id, gender)
				where string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), setName, StringComparison.OrdinalIgnoreCase)
				select f).ToList();
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FormError), 3000);
				return;
			}
			foreach (FractionSetData item in list)
			{
				item.Active = active;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, active ? "Форма доступна в гардеробе" : "Форма скрыта из гардероба", 3000);
			QueueSaveSets(player, id);
			ClothesLoad(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void EditClothingSet(ExtPlayer player, string name, int id, int texture)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.ClothesEdit))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (!HasCloakroom(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantEditForm), 3000);
				return;
			}
			if (sessionData.TempClothingData.NewName == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FormEditError), 3000);
				return;
			}
			int id2 = fractionData.Id;
			if (id2 == 0)
			{
				return;
			}
			if (!IsNearCloakroom(player, id2))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
			}
			else
			{
				if (!Enum.TryParse(typeof(ClothesComponent), name, ignoreCase: true, out object result) || !(result is ClothesComponent))
				{
					return;
				}
				ClothesComponent dictionary = (ClothesComponent)result;
				int rank = ((sessionData.TempClothingData.Rank > 0) ? sessionData.TempClothingData.Rank : fractionMemberData.Rank);
				bool gender = sessionData.TempClothingData.Gender;
				string setName = FractionClothingSets.NormalizeSetName(sessionData.TempClothingData.NewName);
				List<FractionSetData> list = EnsureGenderSets((NeptuneEvo.Fractions.Models.Fractions)fractionData.Id, gender);
				if (list.RemoveAll((FractionSetData f) => !FractionClothingSets.TryGetAvailableSet(f.ClothingIndex, out ClothingSetData _)) > 0)
				{
					QueueSaveSets(player, fractionData.Id);
				}
				if (id == -1 && texture == 0)
				{
					foreach (FractionSetData item in list.Where((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), setName, StringComparison.OrdinalIgnoreCase)).ToList())
					{
						if (FractionClothingSets.TryGetAvailableSet(item.ClothingIndex, out ClothingSetData set) && set != null && set.Component == dictionary)
						{
							list.Remove(item);
							FractionClothingSets.SetPlayerFactionClothingSet(player, fractionData.Id, setName, gender);
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucDeleteFormComponent), 3000);
							QueueSaveSets(player, fractionData.Id);
							ClothesLoad(player);
							return;
						}
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FormError), 3000);
					return;
				}
				(ClothingSetData, int) tuple = FractionClothingSetsData.AvailableSets.Select((ClothingSetData value, int i) => (value: value, i: i)).FirstOrDefault(((ClothingSetData value, int i) f) => f.value.Gender == Convert.ToByte(gender) && f.value.Fraction == (NeptuneEvo.Fractions.Models.Fractions)fractionData.Id && f.value.Component == dictionary && f.value.Variation == id && f.value.Color == texture);
				if (tuple.Item1 != null)
				{
					List<FractionSetData> list2 = list.Where((FractionSetData f) => string.Equals(FractionClothingSets.NormalizeSetName(f.SetName), setName, StringComparison.OrdinalIgnoreCase)).ToList();
					List<FractionSetData> list3 = list2.Where((FractionSetData f) => FractionClothingSets.TryGetAvailableSet(f.ClothingIndex, out ClothingSetData set2) && set2 != null && set2.Component == dictionary).ToList();
					if (list3.Count > 0)
					{
						foreach (FractionSetData item2 in list3)
						{
							item2.ClothingIndex = tuple.Item2;
							item2.Rank = rank;
						}
						foreach (FractionSetData item3 in list2)
						{
							item3.Rank = rank;
						}
					}
					else
					{
						list.Add(new FractionSetData(rank, setName, tuple.Item2));
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucEditForm), 8000);
					FractionClothingSets.SetPlayerFactionClothingSet(player, fractionData.Id, setName, gender);
					QueueSaveSets(player, fractionData.Id);
					ClothesLoad(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantEditThisForm), 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
