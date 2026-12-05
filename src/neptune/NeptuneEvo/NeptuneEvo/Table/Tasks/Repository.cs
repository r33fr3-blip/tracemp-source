using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using Localization;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Tasks;

public class Repository
{
	public static byte MaxCountPlayerSuccess = 10;

	public static IReadOnlyDictionary<TableTaskId, TableTaskData> TasksList = new Dictionary<TableTaskId, TableTaskData>
	{
		{
			TableTaskId.Item1,
			new TableTaskData
			{
				Desc = "Заправить рабочую машину",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item2,
			new TableTaskData
			{
				Desc = "Помыть рабочую машину.",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item3,
			new TableTaskData
			{
				Desc = "Успешно завершить патруль на автомобиле",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item4,
			new TableTaskData
			{
				Desc = "Успешно завершить патруль на вертолёте",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item5,
			new TableTaskData
			{
				Desc = "Принять любой вызов",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item6,
			new TableTaskData
			{
				Desc = "Прибыть на вызов по CODE 0",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item7,
			new TableTaskData
			{
				Desc = "Прибыть на вызов о взломе сейфа",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item8,
			new TableTaskData
			{
				Desc = "Прибыть на вызов о взломе транспорта",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item9,
			new TableTaskData
			{
				Desc = "Выписать штраф любому нарушителю",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item10,
			new TableTaskData
			{
				Desc = "Изъять наркотики у любого нарушителя",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item11,
			new TableTaskData
			{
				Desc = "Изъять оружие у любого нарушителя",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item12,
			new TableTaskData
			{
				Desc = "Проверить документы у любого человека",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item13,
			new TableTaskData
			{
				Desc = "Обыскать любого человека",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item14,
			new TableTaskData
			{
				Desc = "Выдать лицензию на оружие любому человеку",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item15,
			new TableTaskData
			{
				Desc = "Эвакуировать автомобиль нарушителя",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item16,
			new TableTaskData
			{
				Desc = "Доставить материалы на свою базу",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item17,
			new TableTaskData
			{
				Desc = "Загрузить материалы в Порту",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item18,
			new TableTaskData
			{
				Desc = "Вернуть бронежилет на склад",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item19,
			new TableTaskData
			{
				Desc = "Добыть на гос. шахте любую руду",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item20,
			new TableTaskData
			{
				Desc = "Выдать таблетку находясь в больнице",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item21,
			new TableTaskData
			{
				Desc = "Реанимировать игрока используя аптечку",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item22,
			new TableTaskData
			{
				Desc = "Доставить аптечку на свой склад",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item23,
			new TableTaskData
			{
				Desc = "Выдать QR код любому человеку",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item24,
			new TableTaskData
			{
				Desc = "Принять участие в бизваре",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item25,
			new TableTaskData
			{
				Desc = "Сделать убийство на бизваре",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item26,
			new TableTaskData
			{
				Desc = "Ограбить любого человека",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item27,
			new TableTaskData
			{
				Desc = "Выполнить любую миссию по доставке",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item28,
			new TableTaskData
			{
				Desc = "Взломать любую машину",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item29,
			new TableTaskData
			{
				Desc = "Ограбить любую мебель в любом доме",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item30,
			new TableTaskData
			{
				Desc = "Принять участие в капте",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item31,
			new TableTaskData
			{
				Desc = "Сделать убийство на капте",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item32,
			new TableTaskData
			{
				Desc = "Ограбить магазин 24/7",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item33,
			new TableTaskData
			{
				Desc = "Доставить наркотики на склад",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		},
		{
			TableTaskId.Item34,
			new TableTaskData
			{
				Desc = "Отредактировать любое объявление",
				MaxCount = 1,
				PersonExp = 1,
				OrgExp = 1,
				Awards = new List<TableTaskAwards>
				{
					new TableTaskAwards(BattlePassRewardType.Money, 0, 500)
				}
			}
		}
	};

	private static int MaxTableTask = 3;

	public static IReadOnlyDictionary<NeptuneEvo.Fractions.Models.Fractions, TableTaskId[]> FractionTaskIds = new Dictionary<NeptuneEvo.Fractions.Models.Fractions, TableTaskId[]>
	{
		{
			NeptuneEvo.Fractions.Models.Fractions.FAMILY,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item28,
				TableTaskId.Item29,
				TableTaskId.Item30,
				TableTaskId.Item31,
				TableTaskId.Item32,
				TableTaskId.Item33
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.BALLAS,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item28,
				TableTaskId.Item29,
				TableTaskId.Item30,
				TableTaskId.Item31,
				TableTaskId.Item32,
				TableTaskId.Item33
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.VAGOS,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item28,
				TableTaskId.Item29,
				TableTaskId.Item30,
				TableTaskId.Item31,
				TableTaskId.Item32,
				TableTaskId.Item33
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.MARABUNTA,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item28,
				TableTaskId.Item29,
				TableTaskId.Item30,
				TableTaskId.Item31,
				TableTaskId.Item32,
				TableTaskId.Item33
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.BLOOD,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item28,
				TableTaskId.Item29,
				TableTaskId.Item30,
				TableTaskId.Item31,
				TableTaskId.Item32,
				TableTaskId.Item33
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.CITY,
			new TableTaskId[4]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item3,
				TableTaskId.Item4
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.POLICE,
			new TableTaskId[15]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item3,
				TableTaskId.Item4,
				TableTaskId.Item5,
				TableTaskId.Item6,
				TableTaskId.Item7,
				TableTaskId.Item8,
				TableTaskId.Item9,
				TableTaskId.Item10,
				TableTaskId.Item11,
				TableTaskId.Item12,
				TableTaskId.Item13,
				TableTaskId.Item14,
				TableTaskId.Item15
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.EMS,
			new TableTaskId[6]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item20,
				TableTaskId.Item21,
				TableTaskId.Item22,
				TableTaskId.Item23
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.FIB,
			new TableTaskId[13]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item3,
				TableTaskId.Item4,
				TableTaskId.Item5,
				TableTaskId.Item6,
				TableTaskId.Item7,
				TableTaskId.Item8,
				TableTaskId.Item9,
				TableTaskId.Item10,
				TableTaskId.Item11,
				TableTaskId.Item12,
				TableTaskId.Item13
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.LCN,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item24,
				TableTaskId.Item25,
				TableTaskId.Item26,
				TableTaskId.Item27,
				TableTaskId.Item28,
				TableTaskId.Item29
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.RUSSIAN,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item24,
				TableTaskId.Item25,
				TableTaskId.Item26,
				TableTaskId.Item27,
				TableTaskId.Item28,
				TableTaskId.Item29
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.YAKUZA,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item24,
				TableTaskId.Item25,
				TableTaskId.Item26,
				TableTaskId.Item27,
				TableTaskId.Item28,
				TableTaskId.Item29
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.ARMENIAN,
			new TableTaskId[8]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item24,
				TableTaskId.Item25,
				TableTaskId.Item26,
				TableTaskId.Item27,
				TableTaskId.Item28,
				TableTaskId.Item29
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.ARMY,
			new TableTaskId[6]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item16,
				TableTaskId.Item17,
				TableTaskId.Item18,
				TableTaskId.Item19
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.LSNEWS,
			new TableTaskId[3]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item34
			}
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.THELOST,
			new TableTaskId[1] { TableTaskId.Item1 }
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.MERRYWEATHER,
			new TableTaskId[1] { TableTaskId.Item1 }
		},
		{
			NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
			new TableTaskId[15]
			{
				TableTaskId.Item1,
				TableTaskId.Item2,
				TableTaskId.Item3,
				TableTaskId.Item4,
				TableTaskId.Item5,
				TableTaskId.Item6,
				TableTaskId.Item7,
				TableTaskId.Item8,
				TableTaskId.Item9,
				TableTaskId.Item10,
				TableTaskId.Item11,
				TableTaskId.Item12,
				TableTaskId.Item13,
				TableTaskId.Item14,
				TableTaskId.Item15
			}
		}
	};

	public static void GiveBonus(ExtPlayer player, TableTaskAwards award, bool isMessage = true, TableTaskId? taskId = null)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			switch (award.Type)
			{
			case BattlePassRewardType.Item:
			{
				int num = 100;
				if (!string.IsNullOrEmpty(award.Data) && int.TryParse(award.Data, out var result))
				{
					num = result;
				}
				if (award.Count > 1)
				{
					for (int num2 = 0; num2 < award.Count; num2++)
					{
						if (CustomDamage.WeaponsHP.ContainsKey((ItemId)award.ItemId))
						{
							NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, 1, $"{GetSerial()}_{CustomDamage.WeaponsHP[(ItemId)award.ItemId]}");
						}
						else if (BodyArmorCatalog.IsBodyArmor((ItemId)award.ItemId))
						{
							(ItemId Id, int MaxHp) tuple = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)award.ItemId, num);
							ItemId item = tuple.Id;
							int item2 = tuple.MaxHp;
							int hp = Math.Clamp(num, 1, item2);
							NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, item, 1, BodyArmorSerial.DonatePack(hp, item2));
						}
						else
						{
							NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, 1, award.Data);
						}
					}
				}
				else if (CustomDamage.WeaponsHP.ContainsKey((ItemId)award.ItemId))
				{
					NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, 1, $"{GetSerial()}_{CustomDamage.WeaponsHP[(ItemId)award.ItemId]}");
				}
				else if (BodyArmorCatalog.IsBodyArmor((ItemId)award.ItemId))
				{
					(ItemId Id, int MaxHp) tuple2 = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)award.ItemId, num);
					ItemId item3 = tuple2.Id;
					int item4 = tuple2.MaxHp;
					int hp2 = Math.Clamp(num, 1, item4);
					NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, item3, 1, BodyArmorSerial.DonatePack(hp2, item4));
				}
				else
				{
					NeptuneEvo.Chars.Repository.AddNewItemWarehouse(player, (ItemId)award.ItemId, 1, award.Data);
				}
				GameLog.Money("system", $"player({player.GetUUID()})", 1L, $"TSGiveBonus({award.ItemId},{award.Data})");
				if (isMessage)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItemSklad, NeptuneEvo.Chars.Repository.ItemsInfo[(ItemId)award.ItemId].Name), 6000);
				}
				break;
			}
			case BattlePassRewardType.Money:
			{
				int uuid = player.GetUUID();
				int count = award.Count;
				string arg = (taskId.HasValue ? taskId.Value.ToString() : "bonus");
				string opKey = $"table:task:{arg}:{uuid}:{count}";
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						if (await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(opKey, "table", "task", "character", uuid, count, "table_task").ConfigureAwait(continueOnCapturedContext: false))
						{
							GameLog.Money("system", $"player({uuid})", count, "TSGiveBonus");
						}
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GiveBonus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Tasks\\Repository.cs", 532) != TaskQueueAdmitResult.Accepted)
				{
					Main.Log.Write("Repository admit rejected");
				}
				if (isMessage)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWonMoneyAmount, Wallet.Format(award.Count)), 6000);
				}
				break;
			}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static string GetSerial()
	{
		try
		{
			int num = ThreadSafeRandom.Next(100000, 999999);
			return $"TS{num}";
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return "TS000000";
		}
	}

	public static TableTaskPlayerData[]? GetData(string? json, List<TableTaskId> taskIds, bool isUpdate = false)
	{
		try
		{
			if (taskIds == null || taskIds.Count == 0)
			{
				return null;
			}
			int time = GetTime();
			TableTaskPlayerData[] array = null;
			if (!string.IsNullOrEmpty(json) && !json.Equals("-1", StringComparison.Ordinal))
			{
				array = CharacterJsonCodec.DeserializeFractionTasks(json);
				if (array == null || array.Length == 0)
				{
					array = null;
				}
			}
			if (array == null || array.Length == 0)
			{
				array = new TableTaskPlayerData[MaxTableTask];
			}
			else if (array.Length < MaxTableTask)
			{
				Array.Resize(ref array, MaxTableTask);
			}
			List<TableTaskId> list = new List<TableTaskId>(taskIds);
			for (int i = 0; i < MaxTableTask; i++)
			{
				if (list.Count <= 0)
				{
					break;
				}
				if (!isUpdate && array[i] != null && array[i].Time == time)
				{
					list.Remove(array[i].Id);
					continue;
				}
				if (!isUpdate && array[i] != null && taskIds.Contains(array[i].Id))
				{
					list.Remove(array[i].Id);
					continue;
				}
				TableTaskId tableTaskId = Horses.Shuffle(list)[0];
				array[i] = new TableTaskPlayerData
				{
					Id = tableTaskId,
					Count = 0,
					Success = false,
					Time = time
				};
				list.Remove(tableTaskId);
			}
			return array;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return null;
		}
	}

	public static TableTaskPlayerData[]? GetData(TableTaskPlayerData[]? tasks, TableTaskPlayerData[]? staticTasks, bool isUpdate = false)
	{
		try
		{
			TableTaskPlayerData[] array = new TableTaskPlayerData[MaxTableTask];
			if (staticTasks == null || staticTasks.Length < MaxTableTask)
			{
				return null;
			}
			if (!isUpdate && tasks != null && tasks.Length != 0)
			{
				for (int i = 0; i < MaxTableTask; i++)
				{
					if (i >= tasks.Length)
					{
						continue;
					}
					TableTaskPlayerData taskItem = tasks[i];
					if (taskItem != null)
					{
						int num = Array.FindIndex(staticTasks, (TableTaskPlayerData t) => t != null && t.Id == taskItem.Id);
						if (num != -1)
						{
							array[num] = taskItem;
						}
						else
						{
							array[i] = taskItem;
						}
					}
				}
			}
			for (int num2 = 0; num2 < MaxTableTask; num2++)
			{
				TableTaskPlayerData tableTaskPlayerData = array[num2];
				TableTaskPlayerData tableTaskPlayerData2 = staticTasks[num2];
				if (isUpdate || tableTaskPlayerData == null || tableTaskPlayerData2 == null || tableTaskPlayerData.Id != tableTaskPlayerData2.Id || tableTaskPlayerData.Time != tableTaskPlayerData2.Time)
				{
					if (tableTaskPlayerData2 != null)
					{
						array[num2] = new TableTaskPlayerData
						{
							Id = tableTaskPlayerData2.Id,
							Count = 0,
							Success = false,
							Time = tableTaskPlayerData2.Time
						};
					}
					else
					{
						array[num2] = new TableTaskPlayerData();
					}
				}
			}
			return array;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return null;
	}

	public static int GetTime(int addDay = 0, bool isRealTime = false)
	{
		DateTime dateTime = ServerTime.NowMsk;
		if (!isRealTime)
		{
			dateTime = ServerTime.NowMsk.AddDays(addDay);
		}
		return (int)new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, isRealTime ? dateTime.Hour : 0, isRealTime ? dateTime.Minute : 0, isRealTime ? dateTime.Second : 0).Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
	}

	public static void UpdateOrg()
	{
		try
		{
			Dictionary<int, TableTaskPlayerData[]> dictionary = new Dictionary<int, TableTaskPlayerData[]>();
			foreach (FractionData value in Manager.Fractions.Values)
			{
				List<TableTaskId> taskIds = new List<TableTaskId>();
				NeptuneEvo.Fractions.Models.Fractions id = (NeptuneEvo.Fractions.Models.Fractions)value.Id;
				if (id != NeptuneEvo.Fractions.Models.Fractions.None && FractionTaskIds.ContainsKey(id))
				{
					taskIds = FractionTaskIds[id].ToList();
				}
				dictionary[(int)id] = value.TasksData;
				value.TasksData = GetData(null, taskIds);
				value.SaveTasksData();
			}
			List<List<object>> userOfflineBonus = new List<List<object>>();
			foreach (int item5 in Manager.AllMembers.Keys.ToList())
			{
				if (!Manager.AllMembers.ContainsKey(item5))
				{
					continue;
				}
				foreach (FractionMemberData item6 in Manager.AllMembers[item5].ToList())
				{
					if (item6.TasksData == null)
					{
						continue;
					}
					FractionData fractionData = Manager.GetFractionData(item6.Id);
					if (fractionData == null)
					{
						continue;
					}
					List<TableTaskId> taskIds2 = new List<TableTaskId>();
					NeptuneEvo.Fractions.Models.Fractions id2 = (NeptuneEvo.Fractions.Models.Fractions)fractionData.Id;
					if (id2 != NeptuneEvo.Fractions.Models.Fractions.None && FractionTaskIds.ContainsKey(id2))
					{
						taskIds2 = FractionTaskIds[id2].ToList();
					}
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(item6.UUID);
					TableTaskPlayerData[] tasksData = item6.TasksData;
					foreach (TableTaskPlayerData taskData in tasksData)
					{
						if (!taskData.Success || !TasksList.ContainsKey(taskData.Id))
						{
							continue;
						}
						TableTaskPlayerData tableTaskPlayerData = dictionary[(int)id2].FirstOrDefault((TableTaskPlayerData t) => t != null && t.Id == taskData.Id);
						if (tableTaskPlayerData == null || !tableTaskPlayerData.Success)
						{
							continue;
						}
						TableTaskData tableTaskData = TasksList[taskData.Id];
						if (playerByUUID == null)
						{
							List<object> list = new List<object>();
							list.Add(item6.UUID);
							list.Add(taskData.Id);
							userOfflineBonus.Add(list);
							continue;
						}
						ClientEvents.client_battlepass_missionComplite(playerByUUID, "Фракционное задание выполнено", tableTaskData.Name ?? "");
						foreach (TableTaskAwards award2 in tableTaskData.Awards)
						{
							GiveBonus(playerByUUID, award2, isMessage: true, taskData.Id);
						}
					}
					item6.TasksData = GetData(JsonConvert.SerializeObject(fractionData.TasksData), taskIds2, isUpdate: true);
					if (playerByUUID != null)
					{
						playerByUUID.InitTableFraction(null, isMyUpdate: true, isUpdate: true);
					}
				}
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					foreach (List<object> item7 in userOfflineBonus)
					{
						int uuid = Convert.ToInt32(item7[0]);
						TableTaskId taskId = (TableTaskId)Convert.ToByte(item7[1]);
						if (TasksList.ContainsKey(taskId))
						{
							TableTaskData tableTaskData2 = TasksList[taskId];
							foreach (TableTaskAwards award in tableTaskData2.Awards)
							{
								if (award.Type == BattlePassRewardType.Money)
								{
									if (await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"table:task:{taskId}:{uuid}:{award.Count}", "table", "task_offline", "character", uuid, award.Count, "table_task_offline").ConfigureAwait(continueOnCapturedContext: false))
									{
										GameLog.Money("system", $"player({uuid})", award.Count, "TSGiveBonusOffline");
									}
								}
								else if (award.Type == BattlePassRewardType.Item)
								{
									int num = 100;
									if (!string.IsNullOrEmpty(award.Data) && int.TryParse(award.Data, out var result))
									{
										num = result;
									}
									if (award.Count > 1)
									{
										for (int j = 0; j < award.Count; j++)
										{
											if (CustomDamage.WeaponsHP.ContainsKey((ItemId)award.ItemId))
											{
												NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, (ItemId)award.ItemId, 1, $"{GetSerial()}_{CustomDamage.WeaponsHP[(ItemId)award.ItemId]}", 0);
											}
											else if (BodyArmorCatalog.IsBodyArmor((ItemId)award.ItemId))
											{
												(ItemId Id, int MaxHp) tuple = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)award.ItemId, num);
												ItemId item = tuple.Id;
												int item2 = tuple.MaxHp;
												int hp = Math.Clamp(num, 1, item2);
												NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, item, 1, BodyArmorSerial.DonatePack(hp, item2), 0);
											}
											else
											{
												NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, (ItemId)award.ItemId, 1, award.Data ?? string.Empty, 0);
											}
										}
									}
									else if (CustomDamage.WeaponsHP.ContainsKey((ItemId)award.ItemId))
									{
										NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, (ItemId)award.ItemId, 1, $"{GetSerial()}_{CustomDamage.WeaponsHP[(ItemId)award.ItemId]}", 0);
									}
									else if (BodyArmorCatalog.IsBodyArmor((ItemId)award.ItemId))
									{
										(ItemId Id, int MaxHp) tuple2 = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)award.ItemId, num);
										ItemId item3 = tuple2.Id;
										int item4 = tuple2.MaxHp;
										int hp2 = Math.Clamp(num, 1, item4);
										NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, item3, 1, BodyArmorSerial.DonatePack(hp2, item4), 0);
									}
									else
									{
										NeptuneEvo.Chars.Repository.AddNewItemWarehouseThread(db, uuid, (ItemId)award.ItemId, 1, award.Data ?? string.Empty, 0);
									}
									GameLog.Money("system", $"player({uuid})", 1L, $"TSGiveBonusOffline({award.ItemId},{award.Data})");
								}
							}
						}
					}
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateOrg", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Tasks\\Repository.cs", 1034) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Repository admit rejected");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
