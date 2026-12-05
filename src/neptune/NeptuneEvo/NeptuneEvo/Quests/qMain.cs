using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events.Fensy;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.ChipRepair;
using NeptuneEvo.Jobs.Fishing.Store;
using NeptuneEvo.Jobs.Glassblower;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.Jobs.Sawmill;
using NeptuneEvo.Jobs.Supplier;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.Players;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Quests;

internal class qMain : Script
{
	private static readonly nLog Log = new nLog("Quests.Main");

	private static string[] DefaultQuests = new string[1] { Zdobich.QuestName };

	[CustomEvent("server.quest.perform")]
	public static void QuestPerform(ExtPlayer player, bool isClose)
	{
		if (!InboundArgs.server_quest_performArgs.TryParse(new object[1] { isClose }, out var dto, out var _))
		{
			return;
		}
		isClose = dto.A0;
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			PlayerQuestModel quest = player.GetQuest();
			if (quest == null)
			{
				return;
			}
			if (isClose)
			{
				player.ClearQuest();
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 97);
			}
			switch (quest.ActorName)
			{
			case "npc_oressale":
				Miner.Perform(player);
				return;
			case "npc_fracpolic":
				Police.Performs(player);
				return;
			case "npc_fracsheriff":
				Sheriff.Perform(player);
				return;
			case "npc_premium":
				BusinessManager.OpenClothes(player, null, isDonate: true, isGloves: false, null, new List<string>
				{
					ClothesComponent.Bugs.ToString(),
					ClothesComponent.Masks.ToString()
				});
				return;
			case "npc_stock":
				Stock.Perform(player, 0);
				return;
			case "npc_fracems":
				Ems.Perform(player);
				return;
			case "npc_fracnews":
				NeptuneEvo.Fractions.Manager.OpenFractionSM(player, "medical");
				return;
			case "npc_pet":
				NeptuneEvo.PedSystem.Pet.Repository.RespawnPet(player);
				return;
			case "npc_petshop":
				NeptuneEvo.PedSystem.Pet.Repository.OpenPetShop(player);
				return;
			case "npc_FishBuyMarket":
				StorePlace.Perform(player, 1);
				return;
			case "npc_FishSellMarket":
				StorePlace.Perform(player, 2);
				return;
			case "npc_wedding":
				Wedding.Perform(player);
				return;
			case "npc_rieltor":
				NeptuneEvo.Houses.Rieltagency.Repository.OnOpen(player);
				return;
			case "npc_org":
				NeptuneEvo.Organizations.Manager.Perform(player);
				return;
			case "npc_zdobich":
				Zdobich.Perform(player, quest);
				return;
			case "npc_kachalka":
				Kachalka.Perform(player);
				return;
			case "npc_arenda":
			{
				int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.RentCar);
				if (dataToEnum != -99)
				{
					Rentcar.OnRentMenu(player, dataToEnum);
				}
				return;
			}
			}
			if (quest.ActorName == MotorsAutoRoom.NpcName)
			{
				MotorsAutoRoom.Perform(player);
			}
			else if (quest.ActorName == MotorsDonateAutoRoom.NpcName)
			{
				MotorsDonateAutoRoom.Perform(player);
			}
			else if (quest.ActorName == AirAutoRoom.NpcName)
			{
				AirAutoRoom.Perform(player);
			}
			else if (quest.ActorName == PassengerAutoRoom.NpcName)
			{
				PassengerAutoRoom.Perform(player);
			}
			else if (quest.ActorName == CargoAutoRoom.NpcName)
			{
				CargoAutoRoom.Perform(player);
			}
			else if (quest.ActorName == BicycleAutoRoom.NpcName)
			{
				BicycleAutoRoom.Perform(player);
			}
			else if (quest.ActorName == MotoAutoRoom.NpcName)
			{
				MotoAutoRoom.Perform(player);
			}
			else if (quest.ActorName == FurnitureManager.QuestName)
			{
				HouseManager.OpenFurniture(player);
			}
			else if (quest.ActorName == Ticket.QuestName)
			{
				Ticket.OpenTickets(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("QuestPerform Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.quest.take")]
	public static void QuestTake(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_quest_takeArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			PlayerQuestModel quest = player.GetQuest();
			if (quest == null)
			{
				return;
			}
			player.ClearQuest();
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 97);
			switch (quest.ActorName)
			{
			case "npc_stock":
				Stock.Perform(player, 1);
				break;
			case "npc_org":
				NeptuneEvo.Organizations.Manager.Take(player);
				break;
			case "npc_petshop":
				switch (index)
				{
				case 0:
					NeptuneEvo.PedSystem.Pet.Repository.OpenPetMenu(player);
					break;
				case 1:
					NeptuneEvo.PedSystem.Pet.Repository.Sell(player);
					break;
				}
				break;
			case "npc_fracpolic":
			case "npc_fracsheriff":
				switch (index)
				{
				case 0:
					Police.PlayerSoloArrest(player);
					break;
				case 1:
					Police.TakeIllegalStuff(player);
					break;
				}
				break;
			case "npc_zdobich":
				Zdobich.Take(player, quest.Line);
				break;
			case "npc_shaxta":
				Shaxta.Take(player, index);
				break;
			case "npc_glass":
				NeptuneEvo.Jobs.Glassblower.Repository.Take(player, index);
				break;
			case "npc_iron":
				NeptuneEvo.Jobs.Metalworking.Repository.Take(player, index);
				break;
			case "npc_sawmill":
				NeptuneEvo.Jobs.Sawmill.Repository.Take(player, index);
				break;
			case "npc_trucker_rent":
				Truckers.Take(player, index);
				break;
			case "npc_supplier_rent":
				NeptuneEvo.Jobs.Supplier.Repository.Take(player, index);
				break;
			case "npc_gopostal":
				Gopostal.Take(player, index);
				break;
			case "npc_taxi":
				Taxi.Take(player, index);
				break;
			case "npc_bus":
				Bus.Take(player, index);
				break;
			case "npc_lawnmower":
				Lawnmower.Take(player, index);
				break;
			case "npc_collector":
				Collector.Take(player, index);
				break;
			case "npc_automechanic":
				AutoMechanic.Take(player, index);
				break;
			case "npc_chip":
				NeptuneEvo.Jobs.ChipRepair.Repository.Take(player, index);
				break;
			case "zadanie2":
				if (index == 0)
				{
					ElfQuestSystem.StartQuest(player, 1);
				}
				break;
			}
			UpdateTake(player, quest.ActorName);
		}
		catch (Exception ex)
		{
			Log.Write("QuestTake Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.quest.action")]
	public static void QuestAction(ExtPlayer player, bool isClose)
	{
		if (!InboundArgs.server_quest_actionArgs.TryParse(new object[1] { isClose }, out var dto, out var _))
		{
			return;
		}
		isClose = dto.A0;
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			PlayerQuestModel quest = player.GetQuest();
			if (quest != null)
			{
				if (isClose)
				{
					player.ClearQuest();
				}
				if (quest.ActorName == "npc_fracems")
				{
					Ems.PerformDrugAddictionCure(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("QuestAction Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.quest.clear")]
	public static void QuestClear(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 97);
				player.ClearQuest();
			}
		}
		catch (Exception ex)
		{
			Log.Write("QuestClear Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.quest.activeCancel")]
	public static void QuestActiveCancel(ExtPlayer player, string actorName, int line)
	{
		if (!InboundArgs.server_quest_activeCancelArgs.TryParse(new object[2] { actorName, line }, out var dto, out var _))
		{
			return;
		}
		actorName = dto.A0;
		line = dto.A1;
		try
		{
			if (player.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Отмена задания из меню: функция в разработке.", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"QuestActiveCancel Exception: {arg}");
		}
	}

	public static bool SetQuests(ExtPlayer player, string ActorName, bool isInsert = false, sbyte Status = 0, bool isReturn = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			player.ClearQuest();
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
			if (questData == null)
			{
				DateTime QuestTime = DateTime.Now;
				questData = new QuestData
				{
					ActorName = ActorName,
					Line = 0,
					Status = Status,
					Time = QuestTime,
					Data = "0",
					Use = true
				};
				characterData.QuestsData.Add(questData);
				if (isInsert && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						int autoId = await db.InsertWithInt32IdentityAsync(new Questschars
						{
							QActorName = ActorName,
							QStatus = Status,
							QTime = QuestTime,
							CharId = characterData.UUID,
							QData = "0",
							QUse = true
						});
						questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
						if (questData == null)
						{
							return;
						}
						questData.AutoId = autoId;
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetQuests", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\qMain.cs", 351) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("qMain admit rejected");
				}
				if (isReturn)
				{
					player.SelectQuest(new PlayerQuestModel(ActorName, (!isInsert) ? (-1) : 0, 0, Complete: false, QuestTime));
				}
				return true;
			}
			if (isReturn)
			{
				player.SelectQuest(new PlayerQuestModel(ActorName, questData.Line, questData.Status, questData.Complete, questData.Time));
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("SetQuests Exception: " + ex.ToString());
			return false;
		}
	}

	public static async Task<List<QuestData>> Load(ServerBD db, int uuid)
	{
		try
		{
			List<Questschars> list = await LinqToDBAsyncCompatibility.ToListAsync(db.Questschar.Where((Questschars v) => v.CharId == uuid));
			List<QuestData> list2 = new List<QuestData>();
			foreach (Questschars item2 in list)
			{
				QuestData item = new QuestData
				{
					AutoId = item2.QAutoId,
					ActorName = item2.QActorName,
					Line = item2.QLine,
					Status = item2.QStatus,
					Time = item2.QTime,
					Complete = item2.QComplete,
					Stage = item2.QStage,
					Data = item2.QData,
					Use = item2.QUse
				};
				list2.Add(item);
			}
			return list2;
		}
		catch (Exception ex)
		{
			Log.Write("Load Exception: " + ex.ToString());
		}
		return new List<QuestData>();
	}

	public static async Task Save(ServerBD db, ExtPlayer player, int uuid)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				await Save(db, uuid, Capture(characterData.QuestsData));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	public static string Capture(IEnumerable<QuestData>? quests)
	{
		return JsonConvert.SerializeObject((quests ?? Enumerable.Empty<QuestData>()).Select((QuestData questData) => new QuestSaveSnapshot
		{
			ActorName = (questData.ActorName ?? ""),
			Line = questData.Line,
			Status = questData.Status,
			Time = questData.Time,
			Complete = questData.Complete,
			Stage = questData.Stage,
			Data = (questData.Data ?? "0"),
			Use = questData.Use
		}).ToArray());
	}

	public static async Task Save(ServerBD db, int uuid, string snapshotJson)
	{
		try
		{
			QuestSaveSnapshot[] array = JsonConvert.DeserializeObject<QuestSaveSnapshot[]>(snapshotJson) ?? Array.Empty<QuestSaveSnapshot>();
			QuestSaveSnapshot[] array2 = array;
			foreach (QuestSaveSnapshot questData in array2)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Questschar.Where((Questschars q) => q.CharId == uuid && q.QActorName == questData.ActorName).Set((Questschars q) => q.QLine, questData.Line).Set((Questschars q) => q.QStatus, questData.Status)
					.Set((Questschars q) => q.QTime, questData.Time)
					.Set((Questschars q) => q.QComplete, questData.Complete)
					.Set((Questschars q) => q.QStage, questData.Stage)
					.Set((Questschars q) => q.QData, questData.Data)
					.Set((Questschars q) => q.QUse, questData.Use));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
			throw;
		}
	}

	public static void InitQuests(ExtPlayer player, List<QuestData> questsData, bool isSpawn = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (isSpawn)
			{
				string[] defaultQuests = DefaultQuests;
				foreach (string questName in defaultQuests)
				{
					if (!questsData.Any((QuestData q) => q.ActorName == questName))
					{
						SetQuests(player, questName, isInsert: true, 0, isReturn: false);
					}
				}
				QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData qd) => qd.ActorName == Zdobich.QuestName);
				if (questData != null)
				{
					Zdobich.MigrateLegacyQuest(questData);
				}
				if (questData != null && questData.Line >= 100 && questData.Line <= 121)
				{
					Zdobich.TryAutoComplete(player);
				}
				ClientEvents.client_quest_selectedQuest(player, characterData.SelectedQuest);
			}
			questsData = characterData.QuestsData.Where((QuestData q) => q.Use).ToList();
			string a = JsonConvert.SerializeObject(questsData);
			ClientEvents.client_questStore_init(player, a, player.GetAccountData()?.StarterTcClaimed ?? true);
		}
		catch (Exception ex)
		{
			Log.Write("InitQuests Exception: " + ex.ToString());
		}
	}

	public static bool UpdateQuestsStage(ExtPlayer player, string ActorName, int Line, sbyte Stage, bool isUpdateHud = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line);
			if (questData == null)
			{
				return false;
			}
			questData.Stage = Stage;
			if (isUpdateHud)
			{
				SyncQuestHud(player);
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsStage Exception: " + ex.ToString());
		}
		return false;
	}

	public static bool UpdateQuestsStage(ExtPlayer player, string ActorName, int Line, sbyte oldStage, sbyte newStage, bool isUpdateHud = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line && v.Stage == oldStage);
			if (questData == null)
			{
				return false;
			}
			questData.Stage = newStage;
			if (isUpdateHud)
			{
				SyncQuestHud(player);
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsStage Exception: " + ex.ToString());
		}
		return false;
	}

	public static void UpdateQuestsComplete(ExtPlayer player, string ActorName, int Line, bool Complete)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line);
				if (questData != null)
				{
					questData.Complete = Complete;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsComplete Exception: " + ex.ToString());
		}
	}

	public static void UpdateQuestsLine(ExtPlayer player, string ActorName, int Line, int newLine)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				PlayerQuestModel quest = player.GetQuest();
				if (quest != null)
				{
					quest.Line = newLine;
				}
				if (characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line) != null)
				{
					UpdatePerform(player, ActorName, newLine, syncHud: false);
					SyncQuestHud(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsLine Exception: " + ex.ToString());
		}
	}

	public static int GetQuestsLine(ExtPlayer player, string ActorName)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return -9999;
			}
			return characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && !v.Complete)?.Line ?? (-9999);
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsLine Exception: " + ex.ToString());
		}
		return -9999;
	}

	public static void UpdateQuestsStatus(ExtPlayer player, string ActorName, int Line, short Status)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line);
				if (questData != null)
				{
					questData.Status = (sbyte)Status;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsStatus Exception: " + ex.ToString());
		}
	}

	public static void UpdateQuestsData(ExtPlayer player, string ActorName, int Line, string Data, bool syncHud = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line);
			if (questData != null)
			{
				questData.Data = Data;
				if (syncHud)
				{
					SyncQuestHud(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsData Exception: " + ex.ToString());
		}
	}

	public static int GetQuestsData(ExtPlayer player, string ActorName)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
			if (questData == null)
			{
				return 0;
			}
			int result;
			return int.TryParse(questData.Data, out result) ? result : 0;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsData Exception: " + ex.ToString());
		}
		return 0;
	}

	public static int GetQuestsData(ExtPlayer player, string ActorName, int Line)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName && v.Line == Line);
			if (questData == null)
			{
				return 0;
			}
			int result;
			return int.TryParse(questData.Data, out result) ? result : 0;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateQuestsData Exception: " + ex.ToString());
		}
		return 0;
	}

	public static void SyncQuestHud(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					InitQuests(player, characterData.QuestsData);
					string text = characterData.SelectedQuest;
					if (string.IsNullOrEmpty(text))
					{
						QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData q) => q.Use && !q.Complete);
						if (questData != null)
						{
							text = questData.ActorName;
						}
					}
					if (!string.IsNullOrEmpty(text))
					{
						ClientEvents.client_quest_selectedQuest(player, text);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SyncQuestHud Exception: {arg}");
			}
		}, "SyncQuestHud", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\qMain.cs", 777);
	}

	public static void UpdatePerform(ExtPlayer player, string ActorName, int Line, bool syncHud = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
			if (questData != null)
			{
				questData.Line = (short)Line;
				questData.Status = 0;
				questData.Complete = false;
				questData.Stage = 0;
				questData.Data = "0";
				if (questData.Line == -1)
				{
					questData.Use = false;
				}
				if (syncHud)
				{
					SyncQuestHud(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdatePerform Exception: " + ex.ToString());
		}
	}

	public static void UpdateDisplayInHood(ExtPlayer player, string ActorName, bool isUse)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
			if (questData != null)
			{
				questData.Use = isUse;
				if (isUse)
				{
					SyncQuestHud(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdatePerform Exception: " + ex.ToString());
		}
	}

	public static void UpdateTake(ExtPlayer player, string ActorName, bool syncHud = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			QuestData questData = characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == ActorName);
			if (questData != null)
			{
				questData.Status = 1;
				questData.Complete = false;
				questData.Use = true;
				if (syncHud)
				{
					SyncQuestHud(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdatePerform Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.quest.selectQuest")]
	public static void SelectQuest(ExtPlayer player, string actorName)
	{
		if (InboundArgs.server_quest_selectQuestArgs.TryParse(new object[1] { actorName }, out var dto, out var _))
		{
			actorName = dto.A0;
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.SelectedQuest = actorName;
			}
		}
	}

	[CustomEvent("server.quest.waypoint")]
	public static void QuestWaypoint(ExtPlayer player, string actorName, int line = -1, int stage = -1, bool questComplete = true)
	{
		if (!InboundArgs.server_quest_waypointArgs.TryParse(new object[4] { actorName, line, stage, questComplete }, out var dto, out var _))
		{
			return;
		}
		actorName = dto.A0;
		line = dto.A1;
		stage = dto.A2;
		questComplete = dto.A3;
		if (player == null || string.IsNullOrEmpty(actorName))
		{
			return;
		}
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (player.IsCharacterData())
				{
					CharacterData characterData = player.GetCharacterData();
					if (characterData != null)
					{
						Vector3 position = player.Position;
						if (!(actorName == Zdobich.QuestName) || questComplete || !TryZdobichWaypoint(player, position, line, stage, characterData))
						{
							ExtPed extPed = null;
							float num = float.MaxValue;
							foreach (ExtPed item in NeptuneEvo.PedSystem.Repository.PedsData.Keys.ToList())
							{
								if (!(item == null) && item.Exists && item.HasSharedData("questName"))
								{
									string text = Main.GetSharedData(item, "questName", string.Empty) ?? string.Empty;
									if (!string.IsNullOrEmpty(text) && text.Length > 3 && !(text != actorName))
									{
										float num2 = position.DistanceTo(item.Position);
										if (num2 < num)
										{
											num = num2;
											extPed = item;
										}
									}
								}
							}
							if (extPed != null)
							{
								Vector3 position2 = extPed.Position;
								ClientEvents.client_quest_waypoint(player, position2.X, position2.Y);
							}
							else
							{
								ClientEvents.client_quest_waypointFail(player);
							}
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"QuestWaypoint Exception: {arg}");
			}
		}, "QuestWaypoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\qMain.cs", 921);
	}

	private static bool TryNearestBiz(ExtPlayer player, Vector3 playerPos, params int[] types)
	{
		float num = float.MaxValue;
		bool flag = false;
		float value = 0f;
		float value2 = 0f;
		foreach (Business value3 in BusinessManager.BizList.Values)
		{
			if (Array.IndexOf(types, value3.Type) >= 0)
			{
				Vector3 enterPoint = value3.EnterPoint;
				float num2 = playerPos.DistanceTo(enterPoint);
				if (!(num2 >= num))
				{
					num = num2;
					value = enterPoint.X;
					value2 = enterPoint.Y;
					flag = true;
				}
			}
		}
		if (!flag)
		{
			return false;
		}
		ClientEvents.client_quest_waypoint(player, value, value2);
		return true;
	}

	private static bool TryNearestPos(ExtPlayer player, Vector3 playerPos, IEnumerable<Vector3> positions)
	{
		float num = float.MaxValue;
		bool flag = false;
		float value = 0f;
		float value2 = 0f;
		foreach (Vector3 position in positions)
		{
			float num2 = playerPos.DistanceTo(position);
			if (!(num2 >= num))
			{
				num = num2;
				value = position.X;
				value2 = position.Y;
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		ClientEvents.client_quest_waypoint(player, value, value2);
		return true;
	}

	private static bool TryZdobichWaypoint(ExtPlayer player, Vector3 playerPos, int line, int stage, CharacterData characterData)
	{
		switch ((zdobich_quests)line)
		{
		case zdobich_quests.SimCard:
		case zdobich_quests.AxePickaxe:
			if (TryNearestBiz(player, playerPos, default(int)))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.Food:
			if (TryNearestBiz(player, playerPos, 8) || TryNearestBiz(player, playerPos, default(int)))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.BuyCar:
			if (TryNearestBiz(player, playerPos, 2, 3, 4, 5, 15))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.DriverLicense:
			ClientEvents.client_quest_waypoint(player, DrivingSchool.enterSchool.X, DrivingSchool.enterSchool.Y);
			return true;
		case zdobich_quests.BankBronze:
			if (TryNearestPos(player, playerPos, BankSystem.BankPositions))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.HouseTax:
			if (TryNearestPos(player, playerPos, ATM.ATMs))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.MedCard:
		{
			Vector3 vector3 = Ems.emsCheckpoints[0];
			ClientEvents.client_quest_waypoint(player, vector3.X, vector3.Y);
			return true;
		}
		case zdobich_quests.GunLicense:
			ClientEvents.client_quest_waypoint(player, Police.DutyNpcPosition.X, Police.DutyNpcPosition.Y);
			return true;
		case zdobich_quests.LuckyWheel:
		case zdobich_quests.CasinoRoulette:
		{
			Vector3 vector = Casino.casinoChecks[0];
			ClientEvents.client_quest_waypoint(player, vector.X, vector.Y);
			return true;
		}
		case zdobich_quests.ChopTrees:
			if (TryNearestPos(player, playerPos, Lumberjack.TreesPositions.Select(((string, Vector3) t) => t.Item2)))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.MineStones:
			ClientEvents.client_quest_waypoint(player, NeptuneEvo.Jobs.ResourceGather.Config.StonesAreaBlip.X, NeptuneEvo.Jobs.ResourceGather.Config.StonesAreaBlip.Y);
			return true;
		case zdobich_quests.SellStock:
			if (TryNearestPos(player, playerPos, NeptuneEvo.Jobs.ResourceGather.Config.PedKeys.Select((string k) => Points.Stocks[k].Pos)))
			{
				return true;
			}
			ClientEvents.client_quest_waypointFail(player);
			return true;
		case zdobich_quests.WorkEarn:
			if (characterData.WorkID == 0)
			{
				Vector3 vector2 = WorkManager.Points[1];
				ClientEvents.client_quest_waypoint(player, vector2.X, vector2.Y);
				return true;
			}
			return false;
		case zdobich_quests.Style:
		{
			sbyte b = (sbyte)(((int?)characterData.QuestsData.FirstOrDefault((QuestData v) => v.ActorName == Zdobich.QuestName && v.Line == 110 && !v.Complete)?.Stage) ?? ((stage >= 0) ? ((sbyte)stage) : 0));
			int? num;
			if ((b & 1) != 0)
			{
				if ((b & 2) != 0)
				{
					num = (((b & 4) == 0) ? new int?(7) : ((int?)null));
				}
				else
				{
					num = 9;
				}
			}
			else
			{
				num = 10;
			}
			if (num.HasValue)
			{
				if (TryNearestBiz(player, playerPos, num.Value))
				{
					return true;
				}
				ClientEvents.client_quest_waypointFail(player);
				return true;
			}
			return false;
		}
		case zdobich_quests.BuyHouse:
		case zdobich_quests.Handshake:
		case zdobich_quests.OpenCase:
		case zdobich_quests.JoinFraction:
			TryQuestPedWaypoint(player, playerPos, Zdobich.QuestName);
			return true;
		default:
			return false;
		}
	}

	private static bool TryQuestPedWaypoint(ExtPlayer player, Vector3 playerPos, string actorName)
	{
		ExtPed extPed = null;
		float num = float.MaxValue;
		foreach (ExtPed item in NeptuneEvo.PedSystem.Repository.PedsData.Keys.ToList())
		{
			if (item == null || !item.Exists || !item.HasSharedData("questName"))
			{
				continue;
			}
			string text = Main.GetSharedData(item, "questName", string.Empty) ?? string.Empty;
			if (!string.IsNullOrEmpty(text) && text.Length > 3 && !(text != actorName))
			{
				float num2 = playerPos.DistanceTo(item.Position);
				if (!(num2 >= num))
				{
					num = num2;
					extPed = item;
				}
			}
		}
		if (extPed == null)
		{
			return false;
		}
		Vector3 position = extPed.Position;
		ClientEvents.client_quest_waypoint(player, position.X, position.Y);
		return true;
	}

	[Command("skipquest")]
	public static void SkipQuest(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "skipquest") || player.GetCharacterData() == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			CharacterData targetCharacterData = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
			if (playerByID == null || targetCharacterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			QuestData questData = targetCharacterData.QuestsData.FirstOrDefault((QuestData q) => q.ActorName == targetCharacterData.SelectedQuest);
			if (questData != null)
			{
				questData.Status = 1;
				questData.Complete = true;
				if (!string.IsNullOrEmpty(questData.ActorName))
				{
					UpdateQuestsStage(playerByID, questData.ActorName, questData.Line, 1, isUpdateHud: true);
					UpdateQuestsComplete(playerByID, questData.ActorName, questData.Line, Complete: true);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы пропустили квест " + questData.ActorName + " игроку " + playerByID.Name, 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Clear Exception: " + ex.ToString());
		}
	}

	[Command("resetquestcooldown")]
	public static void ResetQuestCooldown(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "resetquestcooldown"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			CharacterData characterData2 = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
			if (playerByID == null || characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			int num = 0;
			foreach (QuestData questsDatum in characterData2.QuestsData)
			{
				if (questsDatum.Time != DateTime.MinValue)
				{
					questsDatum.Time = DateTime.MinValue;
					num++;
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы сбросили кулдаун на {num} заданий игроку {playerByID.Name}", 3000);
			Notify.Send(playerByID, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + player.Name + " сбросил кулдаун на все задания", 3000);
			GameLog.Admin(characterData.UUID, "resetquestcooldown", characterData2.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("ResetQuestCooldown Exception: " + ex.ToString());
		}
	}
}
