using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Accounts.Save;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Quests;

public class Zdobich : Script
{
	private static readonly nLog Log = new nLog("Quests.Zdobich");

	public static string QuestName = "npc_zdobich";

	public const int WorkQuestEarnTarget = 5000000;

	public const int GatherTarget = 5;

	public const int CasinoRouletteMinBet = 100000;

	public const int FinalStarterTc = 30000;

	public const int QuestLineMin = 100;

	public const int QuestLineMax = 121;

	private static bool _loggedRouletteCaseNames;

	public static void MigrateLegacyQuest(QuestData questData)
	{
		if (questData != null && !(questData.ActorName != QuestName) && questData.Line != -1)
		{
			if (questData.Line == 120)
			{
				questData.Line = 121;
				questData.Stage = 0;
				questData.Data = "0";
				questData.Use = true;
			}
			else if (questData.Line < 100 || questData.Line > 121)
			{
				questData.Line = 100;
				questData.Status = 0;
				questData.Complete = false;
				questData.Stage = 0;
				questData.Data = "0";
				questData.Use = true;
			}
		}
	}

	public static void AddWorkQuestEarnings(ExtPlayer earner, long payment, bool paymentAlreadyInPoints = false)
	{
		try
		{
			if (earner == null || !earner.IsCharacterData() || payment <= 0 || qMain.GetQuestsLine(earner, QuestName) != 118)
			{
				return;
			}
			int questsData = qMain.GetQuestsData(earner, QuestName, 118);
			long num = questsData;
			SessionData sessionData = earner.GetSessionData();
			if (sessionData?.WorkData != null)
			{
				if (sessionData.WorkData.PointsCount < questsData)
				{
					sessionData.WorkData.PointsCount = questsData;
				}
				if (!paymentAlreadyInPoints)
				{
					int num2 = (int)((payment > int.MaxValue) ? int.MaxValue : payment);
					if (sessionData.WorkData.PointsCount > int.MaxValue - num2)
					{
						sessionData.WorkData.PointsCount = 2147483647L;
					}
					else
					{
						sessionData.WorkData.PointsCount += num2;
					}
				}
				num = sessionData.WorkData.PointsCount;
			}
			else if (!paymentAlreadyInPoints)
			{
				int num3 = (int)((payment > int.MaxValue) ? int.MaxValue : payment);
				num = ((questsData > int.MaxValue - num3) ? int.MaxValue : (questsData + num3));
			}
			if (num >= 5000000)
			{
				qMain.UpdateQuestsData(earner, QuestName, 118, 5000000.ToString(), syncHud: false);
				TryComplete(earner, zdobich_quests.WorkEarn);
				return;
			}
			qMain.UpdateQuestsData(earner, QuestName, 118, num.ToString(), syncHud: false);
			qMain.UpdateQuestsStage(earner, QuestName, 118, 0);
			qMain.SyncQuestHud(earner);
			Trigger.SendChatMessage(earner, LangFunc.GetText(LangType.Ru, DataName.YouEarnedJob, num, 5000000 - num));
		}
		catch (Exception arg)
		{
			Log.Write($"AddWorkQuestEarnings Exception: {arg}");
		}
	}

	public static void TryComplete(ExtPlayer player, zdobich_quests expected)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData() && qMain.GetQuestsLine(player, QuestName) == (int)expected)
			{
				AdvanceQuest(player, (int)expected, syncHud: false);
				TryAutoComplete(player);
				qMain.SyncQuestHud(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryComplete Exception: {arg}");
		}
	}

	public static void AdvanceQuest(ExtPlayer player, int line, bool syncHud = true)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == QuestName && !v.Complete);
			if (questData == null || questData.Line != line)
			{
				return;
			}
			using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
			{
				if (questData.Line != line)
				{
					return;
				}
				questData.Line = -1;
			}
			zdobich_quests zdobich_quests2 = Get(player, line);
			if (zdobich_quests2 == zdobich_quests.Error)
			{
				using (PlayerSyncLocks.AcquireCharacterLock(characterData.UUID))
				{
					questData.Line = (short)line;
					return;
				}
			}
			PlayerQuestModel quest = player.GetQuest();
			if (quest != null)
			{
				quest.Line = (int)zdobich_quests2;
			}
			questData.Line = (short)zdobich_quests2;
			qMain.UpdatePerform(player, QuestName, (short)zdobich_quests2, syncHud: false);
			if (zdobich_quests2 == zdobich_quests.NoMission)
			{
				if (syncHud)
				{
					qMain.SyncQuestHud(player);
				}
				Sounds.PlayLocal(player, "quest/gtasa_mission_passed", new SoundData
				{
					volume = 0.5
				});
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Квестовая линия новичка завершена. Удачи!", 5000);
				return;
			}
			qMain.UpdateTake(player, QuestName, syncHud: false);
			if (syncHud)
			{
				qMain.SyncQuestHud(player);
			}
			Sounds.PlayLocal(player, "quest/gtasa_mission_passed", new SoundData
			{
				volume = 0.5
			});
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Квест выполнен! Награда получена. Новый квест — в F2 → Задания → Квесты.", 5000);
		}
		catch (Exception arg)
		{
			Log.Write($"AdvanceQuest Exception: {arg}");
		}
	}

	public static void TryAutoComplete(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			bool flag = false;
			for (int i = 0; i < 24; i++)
			{
				int questsLine = qMain.GetQuestsLine(player, QuestName);
				if (questsLine < 100 || questsLine > 121)
				{
					break;
				}
				zdobich_quests zdobich_quests2 = (zdobich_quests)questsLine;
				if (zdobich_quests2 == zdobich_quests.Style)
				{
					CreditOwnedStyleTattoo(player);
				}
				if (zdobich_quests2 == zdobich_quests.OpenCase)
				{
					EnsureOpenCaseStarterCase(player);
				}
				if (zdobich_quests2 == zdobich_quests.WorkEarn)
				{
					RestoreWorkProgress(player);
					if (qMain.GetQuestsLine(player, QuestName) == 118)
					{
						break;
					}
					flag = true;
					continue;
				}
				if (!IsObjectiveMet(player, zdobich_quests2))
				{
					if (zdobich_quests2 == zdobich_quests.AxePickaxe)
					{
						ApplyAxePickaxeStage(player);
					}
					break;
				}
				AdvanceQuest(player, questsLine, syncHud: false);
				flag = true;
				if (qMain.GetQuestsLine(player, QuestName) == questsLine)
				{
					break;
				}
			}
			if (flag)
			{
				qMain.SyncQuestHud(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryAutoComplete Exception: {arg}");
		}
	}

	private static bool IsObjectiveMet(ExtPlayer player, zdobich_quests quest)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		switch (quest)
		{
		case zdobich_quests.SimCard:
			if (characterData.Sim == -1)
			{
				return HasItem(player, ItemId.SimCard);
			}
			return true;
		case zdobich_quests.DriverLicense:
			return HasLicense(characterData, 1);
		case zdobich_quests.BankBronze:
			return characterData.CardType >= 1;
		case zdobich_quests.BuyHouse:
			return HouseManager.GetHouse(player, checkOwner: true) != null;
		case zdobich_quests.HouseTax:
			return IsHouseTaxFilled(player);
		case zdobich_quests.BuyCar:
			return VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0) > 0;
		case zdobich_quests.MedCard:
			return HasLicense(characterData, 7);
		case zdobich_quests.GunLicense:
			return HasLicense(characterData, 6);
		case zdobich_quests.Handshake:
			if (characterData.Friends != null)
			{
				return characterData.Friends.Count > 0;
			}
			return false;
		case zdobich_quests.Style:
		{
			int num = GetQuestStage(player, zdobich_quests.Style);
			if (HasAnyTattoo(player))
			{
				num |= 2;
			}
			return (num & 7) == 7;
		}
		case zdobich_quests.Food:
			if ((qMain.GetQuestsData(player, QuestName, 111) & 3) != 3)
			{
				return HasFoodAndDrinkInInventory(player);
			}
			return true;
		case zdobich_quests.LuckyWheel:
			return characterData.LuckyWheelLastSpin.HasValue;
		case zdobich_quests.CasinoRoulette:
			return qMain.GetQuestsData(player, QuestName, 113) >= 1;
		case zdobich_quests.AxePickaxe:
			if (HasItem(player, ItemId.WorkAxe))
			{
				return HasItem(player, ItemId.Pickaxe1);
			}
			return false;
		case zdobich_quests.ChopTrees:
		case zdobich_quests.MineStones:
			return qMain.GetQuestsData(player, QuestName, (int)quest) >= 5;
		case zdobich_quests.SellStock:
			return qMain.GetQuestsData(player, QuestName, 117) >= 1;
		case zdobich_quests.WorkEarn:
			return false;
		case zdobich_quests.OpenCase:
			return qMain.GetQuestsData(player, QuestName, 119) >= 1;
		case zdobich_quests.JoinFraction:
			return player.IsFractionMemberData();
		default:
			return false;
		}
	}

	private static bool HasLicense(CharacterData characterData, int index)
	{
		if (characterData.Licenses != null && characterData.Licenses.Count > index)
		{
			return characterData.Licenses[index];
		}
		return false;
	}

	private static bool HasItem(ExtPlayer player, ItemId itemId)
	{
		if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", itemId) == null)
		{
			return NeptuneEvo.Chars.Repository.isItem(player, "warehouse", itemId) != null;
		}
		return true;
	}

	private static bool HasFoodAndDrinkInInventory(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		string key = $"char_{characterData.UUID}";
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return false;
		}
		bool flag = false;
		bool flag2 = false;
		foreach (ConcurrentDictionary<int, InventoryItemData> value3 in value.Values)
		{
			if (value3 == null)
			{
				continue;
			}
			foreach (InventoryItemData value4 in value3.Values)
			{
				if (value4 != null && value4.ItemId != ItemId.Debug && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(value4.ItemId, out ItemsInfo value2) && value2 != null)
				{
					if (value2.functionType == newItemType.Eat)
					{
						flag = true;
					}
					else if (value2.functionType == newItemType.Water)
					{
						flag2 = true;
					}
					if (flag & flag2)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static sbyte GetQuestStage(ExtPlayer player, zdobich_quests quest)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return 0;
		}
		return characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == QuestName && (zdobich_quests)v.Line == quest && !v.Complete)?.Stage ?? 0;
	}

	private static void RestoreWorkProgress(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.WorkData != null)
		{
			int questsData = qMain.GetQuestsData(player, QuestName, 118);
			if (questsData > sessionData.WorkData.PointsCount)
			{
				sessionData.WorkData.PointsCount = questsData;
			}
			if (sessionData.WorkData.PointsCount >= 5000000)
			{
				AdvanceQuest(player, 118, syncHud: false);
			}
		}
	}

	private static bool IsHouseTaxFilled(ExtPlayer player)
	{
		House house = HouseManager.GetHouse(player, checkOwner: true);
		if (house == null)
		{
			return false;
		}
		return Bank.GetBalance(house.BankID) > 0;
	}

	public static void OnFoodOrDrinkBought(ExtPlayer player, newItemType itemType)
	{
		if (qMain.GetQuestsLine(player, QuestName) == 111)
		{
			int questsData = qMain.GetQuestsData(player, QuestName, 111);
			bool flag = (questsData & 1) != 0;
			bool flag2 = (questsData & 2) != 0;
			switch (itemType)
			{
			case newItemType.Eat:
				flag = true;
				break;
			case newItemType.Water:
				flag2 = true;
				break;
			default:
				return;
			}
			int num = (flag ? 1 : 0) | (flag2 ? 2 : 0);
			qMain.UpdateQuestsData(player, QuestName, 111, num.ToString(), syncHud: false);
			qMain.UpdateQuestsStage(player, QuestName, 111, (sbyte)num);
			if (flag & flag2)
			{
				TryComplete(player, zdobich_quests.Food);
			}
			else
			{
				qMain.SyncQuestHud(player);
			}
		}
	}

	private static int AxePickaxeFlags(ExtPlayer player)
	{
		return (HasItem(player, ItemId.WorkAxe) ? 1 : 0) | (HasItem(player, ItemId.Pickaxe1) ? 2 : 0);
	}

	private static void ApplyAxePickaxeStage(ExtPlayer player)
	{
		int num = AxePickaxeFlags(player);
		if (num != 0)
		{
			qMain.UpdateQuestsData(player, QuestName, 114, num.ToString(), syncHud: false);
			qMain.UpdateQuestsStage(player, QuestName, 114, (sbyte)num);
			qMain.SyncQuestHud(player);
		}
	}

	public static void OnAxeOrPickaxeBought(ExtPlayer player, ItemId itemId)
	{
		if (qMain.GetQuestsLine(player, QuestName) == 114 && (itemId == ItemId.WorkAxe || itemId == ItemId.Pickaxe1))
		{
			if (HasItem(player, ItemId.WorkAxe) && HasItem(player, ItemId.Pickaxe1))
			{
				TryComplete(player, zdobich_quests.AxePickaxe);
			}
			else
			{
				ApplyAxePickaxeStage(player);
			}
		}
	}

	public static void OnGatherProgress(ExtPlayer player, zdobich_quests quest, int add = 1)
	{
		try
		{
			if (player == null || !player.IsCharacterData() || qMain.GetQuestsLine(player, QuestName) != (int)quest)
			{
				return;
			}
			int num = qMain.GetQuestsData(player, QuestName, (int)quest) + add;
			if (num < 1)
			{
				num = 1;
			}
			bool flag = num >= 5;
			qMain.UpdateQuestsData(player, QuestName, (int)quest, num.ToString(), !flag);
			qMain.UpdateQuestsStage(player, QuestName, (int)quest, 0);
			if (!flag)
			{
				return;
			}
			TryComplete(player, quest);
			if (qMain.GetQuestsLine(player, QuestName) == (int)quest)
			{
				TryAutoComplete(player);
				if (qMain.GetQuestsLine(player, QuestName) == (int)quest)
				{
					qMain.SyncQuestHud(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnGatherProgress Exception: {arg}");
		}
	}

	private static bool HasAnyTattoo(ExtPlayer player)
	{
		Dictionary<int, List<Tattoo>> dictionary = player.GetCustomization()?.Tattoos;
		if (dictionary == null)
		{
			return false;
		}
		foreach (List<Tattoo> value in dictionary.Values)
		{
			if (value == null)
			{
				continue;
			}
			foreach (Tattoo item in value)
			{
				if (item != null && !string.IsNullOrEmpty(item.Dictionary) && !string.IsNullOrEmpty(item.Hash))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static void CreditOwnedStyleTattoo(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData() && qMain.GetQuestsLine(player, QuestName) == 110 && HasAnyTattoo(player))
		{
			OnStyleStep(player, 2);
		}
	}

	public static void OnStyleStep(ExtPlayer player, int stepBit)
	{
		if (qMain.GetQuestsLine(player, QuestName) != 110 || stepBit < 1 || stepBit > 4)
		{
			return;
		}
		int questStage = GetQuestStage(player, zdobich_quests.Style);
		int num = questStage | stepBit;
		if (num != questStage)
		{
			qMain.UpdateQuestsData(player, QuestName, 110, num.ToString(), syncHud: false);
			qMain.UpdateQuestsStage(player, QuestName, 110, (sbyte)num);
			if ((num & 7) == 7)
			{
				TryComplete(player, zdobich_quests.Style);
			}
			else
			{
				qMain.SyncQuestHud(player);
			}
		}
	}

	public static void MarkQuestFlag(ExtPlayer player, zdobich_quests quest)
	{
		if (qMain.GetQuestsLine(player, QuestName) == (int)quest && qMain.GetQuestsData(player, QuestName, (int)quest) < 1)
		{
			qMain.UpdateQuestsData(player, QuestName, (int)quest, "1", syncHud: false);
		}
	}

	public static void MarkAndTryComplete(ExtPlayer player, zdobich_quests quest)
	{
		MarkQuestFlag(player, quest);
		TryComplete(player, quest);
		if (qMain.GetQuestsLine(player, QuestName) == (int)quest)
		{
			qMain.SyncQuestHud(player);
		}
	}

	private static int? ResolveQuestCaseId(params string[] names)
	{
		return RouletteCaseNames.TryResolveCaseId(names);
	}

	private static void LogAvailableRouletteCaseNames(string[] triedNames)
	{
		List<RouletteCaseData> rouletteCasesData = NeptuneEvo.Chars.Repository.RouletteCasesData;
		string text = ((rouletteCasesData == null) ? "(RouletteCasesData is null)" : string.Join(", ", (from c in rouletteCasesData
			where c != null && !string.IsNullOrEmpty(c.Name)
			select c.Name).Take(40)));
		Log.Write("Quest case not found: " + string.Join("/", triedNames) + "; available: " + text, nLog.Type.Error);
		if (_loggedRouletteCaseNames)
		{
			return;
		}
		_loggedRouletteCaseNames = true;
		if (rouletteCasesData != null)
		{
			string text2 = string.Join(" | ", from c in rouletteCasesData
				where c != null && !string.IsNullOrEmpty(c.Name)
				select $"#{c.CaseId}:{c.Name}");
			Log.Write("Quest roulette cases dump: " + text2, nLog.Type.Warn);
		}
	}

	private static void GrantCaseByNames(ExtPlayer player, int count, params string[] names)
	{
		if (count > 0 && names != null && names.Length != 0)
		{
			int? num = ResolveQuestCaseId(names);
			if (!num.HasValue)
			{
				LogAvailableRouletteCaseNames(names);
				return;
			}
			byte caseId = (byte)Math.Min(num.Value, 255);
			byte amount = (byte)Math.Min(count, 255);
			NeptuneEvo.Character.Cases.Repository.Add(player, caseId, amount);
		}
	}

	private static void GrantRegularCase(ExtPlayer player, int count = 1)
	{
		GrantCaseByNames(player, count, RouletteCaseNames.RegularNames());
	}

	private static void GrantPremiumCase(ExtPlayer player, int count = 1)
	{
		GrantPremiumCarCase(player, count);
	}

	private static void GrantPremiumCarCase(ExtPlayer player, int count = 1)
	{
		GrantCaseByNames(player, count, RouletteCaseNames.PremiumCarNames());
	}

	private static void GrantAnimationsCase(ExtPlayer player, int count = 1)
	{
		GrantCaseByNames(player, count, "Кейс анимаций");
	}

	private static void GrantQuestCash(ExtPlayer player, int line, long amount)
	{
		if (amount <= 0)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uuid = characterData.UUID;
			string opKey = $"quest:zdobich:{uuid}:line{line}:a{amount}";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (!(await EconomyGrants.CreditCharacterAsync(opKey, "quest", "zdobich", uuid, amount, "zdobich_reward").ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write("Zdobich cash rejected key=" + opKey, nLog.Type.Warn);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"GrantQuestCash: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GrantQuestCash", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Main\\Zdobich.cs", 554) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Zdobich admit rejected");
			}
		}
	}

	private static void GrantQuestItems(ExtPlayer player, int line, params InventoryDomainService.WarehouseGrantLine[] items)
	{
		int uuid = player.GetUUID();
		if (uuid <= 0)
		{
			return;
		}
		string key = $"quest:zdobich:{uuid}:line{line}:items";
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			InventoryDomainService.ExecuteResult result = await InventoryDomainService.GrantInventoryOrWarehouseAsync(key, uuid, items).ConfigureAwait(continueOnCapturedContext: false);
			if (!result.Ok)
			{
				Log.Write($"Zdobich item grant pending uuid={uuid} line={line} reason={result.Error}", nLog.Type.Warn);
				return false;
			}
			await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					foreach (ItemLedger.MutationSnap snap in result.Snaps)
					{
						if (!snap.Deleted && !(snap.DataId != $"char_{uuid}"))
						{
							InventoryItemData item = new InventoryItemData(snap.AutoId, (ItemId)snap.ItemId, snap.Count, snap.Data, snap.SlotId)
							{
								Price = snap.Price
							};
							NeptuneEvo.Chars.Repository.UpdatePlayerItemData(player2, snap.DataId, snap.Location, snap.SlotId, item, isInfo: true);
							NeptuneEvo.Chars.Repository.ItemsOtherUpdate(player2, snap.DataId, snap.Location, snap.SlotId, item);
						}
					}
					if (result.Snaps.Any((ItemLedger.MutationSnap x) => x.DataId == $"warehouse_{uuid}"))
					{
						Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Предметы за задание отправлены на склад: в инвентаре не хватает места.", 5000);
					}
				}
			}, "GrantQuestItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Main\\Zdobich.cs", 592).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		});
	}

	private static bool HasAnyOwnedCase(ExtPlayer player)
	{
		Dictionary<byte, byte> dictionary = player.GetCharacterData()?.CasesData?.Cases;
		if (dictionary == null || dictionary.Count == 0)
		{
			return false;
		}
		foreach (byte value in dictionary.Values)
		{
			if (value > 0)
			{
				return true;
			}
		}
		return false;
	}

	private static void EnsureOpenCaseStarterCase(ExtPlayer player)
	{
		try
		{
			if (qMain.GetQuestsLine(player, QuestName) == 119 && qMain.GetQuestsData(player, QuestName, 119) < 1 && !HasAnyOwnedCase(player))
			{
				sbyte questStage = GetQuestStage(player, zdobich_quests.OpenCase);
				if ((questStage & 1) == 0)
				{
					qMain.UpdateQuestsStage(player, QuestName, 119, (sbyte)(questStage | 1));
					GrantRegularCase(player);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вам выдан обычный кейс для задания. Откройте его в F2 → Магазин → Кейсы.", 7000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureOpenCaseStarterCase Exception: {arg}");
		}
	}

	public static void Perform(ExtPlayer player, PlayerQuestModel playerQuestData)
	{
		try
		{
			if (player.IsCharacterData() && playerQuestData.Line == 100)
			{
				AdvanceQuest(player, 100);
				TryAutoComplete(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Perform Exception: {arg}");
		}
	}

	public static zdobich_quests Get(ExtPlayer player, int line, bool reward = false)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return zdobich_quests.Error;
		}
		_ = $"char_{characterData.UUID}";
		switch ((zdobich_quests)line)
		{
		case zdobich_quests.Start:
			GrantQuestCash(player, line, 250000L);
			return zdobich_quests.SimCard;
		case zdobich_quests.SimCard:
			GrantQuestCash(player, line, 2000000L);
			GrantQuestItems(player, line, new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = ItemId.HealthKit,
				Count = 10
			});
			return zdobich_quests.DriverLicense;
		case zdobich_quests.DriverLicense:
			GrantQuestCash(player, line, 2500000L);
			UpdateData.Exp(player, 1);
			GrantQuestItems(player, line, new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = ItemId.GasCan,
				Count = 1
			}, new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = ItemId.Wrench,
				Count = 1
			});
			return zdobich_quests.BankBronze;
		case zdobich_quests.BankBronze:
			GrantQuestCash(player, line, 35000000L);
			return zdobich_quests.BuyHouse;
		case zdobich_quests.BuyHouse:
			GrantQuestCash(player, line, 10000000L);
			GrantRegularCase(player);
			return zdobich_quests.HouseTax;
		case zdobich_quests.HouseTax:
			GrantQuestCash(player, line, 5000000L);
			return zdobich_quests.BuyCar;
		case zdobich_quests.BuyCar:
			GrantQuestCash(player, line, 2000000L);
			UpdateData.Exp(player, 1);
			GrantPremiumCarCase(player);
			return zdobich_quests.MedCard;
		case zdobich_quests.MedCard:
			GrantQuestCash(player, line, 5000000L);
			return zdobich_quests.GunLicense;
		case zdobich_quests.GunLicense:
			GrantQuestCash(player, line, 5000000L);
			UpdateData.Exp(player, 1);
			return zdobich_quests.Handshake;
		case zdobich_quests.Handshake:
			GrantQuestCash(player, line, 2000000L);
			return zdobich_quests.Style;
		case zdobich_quests.Style:
			GrantQuestCash(player, line, 5000000L);
			return zdobich_quests.Food;
		case zdobich_quests.Food:
		{
			GrantQuestCash(player, line, 2000000L);
			UpdateData.Exp(player, 2);
			int uuid2 = characterData.UUID;
			string key = $"quest:zdobich:{uuid2}:line{line}:items";
			InventoryDomainService.WarehouseGrantLine[] items = new InventoryDomainService.WarehouseGrantLine[1]
			{
				new InventoryDomainService.WarehouseGrantLine
				{
					ItemId = ItemId.LuckyPenny,
					Count = 1
				}
			};
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) => (await InventoryDomainService.GrantWarehouseAsync(key, "zdobich_penny", uuid2, items).ConfigureAwait(continueOnCapturedContext: false)).Ok);
			return zdobich_quests.LuckyWheel;
		}
		case zdobich_quests.LuckyWheel:
			GrantQuestCash(player, line, 2000000L);
			UpdateData.Exp(player, 2);
			return zdobich_quests.CasinoRoulette;
		case zdobich_quests.CasinoRoulette:
			GrantQuestCash(player, line, 2000000L);
			GrantPremiumCase(player);
			return zdobich_quests.AxePickaxe;
		case zdobich_quests.AxePickaxe:
			GrantQuestCash(player, line, 2000000L);
			GrantRegularCase(player);
			return zdobich_quests.ChopTrees;
		case zdobich_quests.ChopTrees:
			GrantQuestCash(player, line, 5000000L);
			UpdateData.Exp(player, 2);
			return zdobich_quests.MineStones;
		case zdobich_quests.MineStones:
			GrantQuestCash(player, line, 5000000L);
			UpdateData.Exp(player, 3);
			return zdobich_quests.SellStock;
		case zdobich_quests.SellStock:
			GrantQuestCash(player, line, 2000000L);
			return zdobich_quests.WorkEarn;
		case zdobich_quests.WorkEarn:
			GrantQuestCash(player, line, 10000000L);
			UpdateData.Exp(player, 6);
			GrantRegularCase(player);
			return zdobich_quests.OpenCase;
		case zdobich_quests.OpenCase:
			GrantQuestCash(player, line, 1000000L);
			GrantPremiumCase(player);
			GrantAnimationsCase(player);
			UpdateData.TraceCoins(player, 1000, "Квест Дебича: Подарок от гейба");
			return zdobich_quests.JoinFraction;
		case zdobich_quests.JoinFraction:
		{
			AccountData accountData = player.GetAccountData();
			if (accountData != null && !accountData.StarterTcClaimed)
			{
				if (!Trigger.IsOnMainThread)
				{
					throw new InvalidOperationException("Starter quest reward requires Main");
				}
				int uuid = characterData.UUID;
				long accountId = accountData.AccountId;
				if (accountId <= 0 || accountId > int.MaxValue)
				{
					return zdobich_quests.Error;
				}
				SessionData sessionData = player.GetSessionData();
				int sessionGeneration = sessionData?.SessionGeneration ?? 0;
				EconomyGrants.ScheduleCharacterCredit($"quest:zdobich:starter_tc:{accountId}", async (CancellationToken ct) =>
				{
					_ = 3;
					try
					{
						ServerBD db = ServerDb.OpenMain();
						try
						{
							await SqlSaveTransaction.RunAsync(db, async (CancellationToken token) =>
							{
								MySqlConnection connection = (MySqlConnection)(db.TryGetDbConnection() ?? throw new InvalidOperationException("Starter quest transaction connection is missing"));
								MySqlTransaction transaction = (MySqlTransaction)(db.Transaction ?? throw new InvalidOperationException("Starter quest transaction is missing"));
								if (!(await NeptuneEvo.Accounts.Save.Repository.ClaimStarterTraceCoinsInTxAsync(connection, transaction, accountId, 30000, token).ConfigureAwait(continueOnCapturedContext: false)))
								{
									throw new InvalidOperationException("Starter quest account is missing");
								}
							}, ct).ConfigureAwait(continueOnCapturedContext: false);
						}
						finally
						{
							if (db != null)
							{
								await db.DisposeAsync();
							}
						}
						Task<bool> publication = null;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (sessionData != null && sessionData.IsConnect && Trigger.TryResolvePlayer(sessionData.Value, sessionGeneration, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player.AccountData == accountData && accountData.AccountId == accountId && player.CharacterData == characterData && characterData.UUID == uuid && player.SessionData == sessionData && (sessionData?.SessionGeneration ?? 0) == sessionGeneration)
							{
								bool flag = !accountData.StarterTcClaimed;
								accountData.StarterTcClaimed = true;
								publication = UpdateData.SyncTraceCoinsFromDbAsync(player);
								if (flag)
								{
									GameLog.AccountLog(accountId, accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", $"Квест Дебича: Вместе веселее ({30000} TraceCoins)");
								}
								AdvanceQuest(player, 121);
							}
						}, ct, "Get", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Main\\Zdobich.cs", 810).ConfigureAwait(continueOnCapturedContext: false);
						if (publication != null)
						{
							await publication.ConfigureAwait(continueOnCapturedContext: false);
						}
						return true;
					}
					catch (Exception arg)
					{
						Log.Write($"JoinFraction claim uuid={uuid} account={accountId}: {arg}");
						return false;
					}
				});
				return zdobich_quests.Error;
			}
			NeptuneEvo.Premium.Repository.ApplyPromoGrant(player, PremiumTier.Bronze, 3, "zdobichVIP");
			return zdobich_quests.NoMission;
		}
		default:
			return zdobich_quests.Error;
		}
	}

	public static void Take(ExtPlayer player, int Line)
	{
		if (player.GetCharacterData() != null)
		{
			if (Line == 100)
			{
				AdvanceQuest(player, 100);
				TryAutoComplete(player);
			}
			else
			{
				TryAutoComplete(player);
			}
		}
	}

	[Interaction(ColShapeEnums.QuestZdobich, false, false)]
	private static void Open(ExtPlayer player, int index)
	{
		QuestZdobich(player, index);
	}

	private static void QuestZdobich(ExtPlayer player, int index, int speed = 0)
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
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
		}
		else if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
		}
		else
		{
			if (Main.IHaveDemorgan(player, withsmg: true) || !qMain.SetQuests(player, QuestName, isInsert: true, 0))
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == QuestName);
			MigrateLegacyQuest(questData);
			PlayerQuestModel quest = player.GetQuest();
			if (quest != null)
			{
				if (questData != null)
				{
					quest.Line = questData.Line;
				}
				TryAutoComplete(player);
				quest = player.GetQuest();
				if (quest != null)
				{
					ClientEvents.client_quest_open(player, index, QuestName, quest.Line, quest.Status, quest.Complete ? 1 : 0, speed);
				}
			}
		}
	}
}
