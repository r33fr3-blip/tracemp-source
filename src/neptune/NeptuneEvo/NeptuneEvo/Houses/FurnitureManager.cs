using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class FurnitureManager : Script
{
	public static readonly nLog Log = new nLog("Houses.HouseFurniture");

	public static bool LazyFurniture = true;

	public static Dictionary<int, Dictionary<int, HouseFurniture>> HouseFurnitures = new Dictionary<int, Dictionary<int, HouseFurniture>>();

	private static readonly object HouseFurnitureLock = new object();

	public static string QuestName = "npc_furniture";

	public static Vector3 FurnitureBuyPos = new Vector3(2747.5063, 3472.907, 55.671207);

	public static Dictionary<string, ShopFurnitureBuy> NameModels = new Dictionary<string, ShopFurnitureBuy>
	{
		{
			"Оружейный сейф",
			new ShopFurnitureBuy("prop_ld_int_safe_01", "Хранилища", 0, new Dictionary<ItemId, int>
			{
				{
					ItemId.Iron,
					200
				},
				{
					ItemId.Ruby,
					5
				},
				{
					ItemId.Gold,
					5
				}
			})
		},
		{
			"Шкаф с одеждой",
			new ShopFurnitureBuy("bkr_prop_biker_garage_locker_01", "Хранилища", 1, new Dictionary<ItemId, int>
			{
				{
					ItemId.WoodOak,
					44
				},
				{
					ItemId.WoodMaple,
					20
				},
				{
					ItemId.WoodPine,
					10
				}
			})
		},
		{
			"Шкаф с предметами",
			new ShopFurnitureBuy("hei_heist_bed_chestdrawer_04", "Хранилища", 2, new Dictionary<ItemId, int>
			{
				{
					ItemId.WoodOak,
					44
				},
				{
					ItemId.WoodMaple,
					20
				},
				{
					ItemId.WoodPine,
					10
				}
			})
		},
		{
			"Взломостойкий сейф",
			new ShopFurnitureBuy("p_secret_weapon_02", "Хранилища", 3, new Dictionary<ItemId, int>
			{
				{
					ItemId.Iron,
					1000
				},
				{
					ItemId.Gold,
					200
				},
				{
					ItemId.Ruby,
					70
				}
			})
		},
		{
			"Пинг-понг",
			new ShopFurnitureBuy("ch_prop_vault_painting_01a", "Картины", 5, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodOak,
				80
			} })
		},
		{
			"Стримснайперы",
			new ShopFurnitureBuy("ch_prop_vault_painting_01b", "Картины", 6, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodMaple,
				40
			} })
		},
		{
			"Завод",
			new ShopFurnitureBuy("ch_prop_vault_painting_01f", "Картины", 7, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodPine,
				25
			} })
		},
		{
			"Переговоры",
			new ShopFurnitureBuy("ch_prop_vault_painting_01h", "Картины", 8, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodOak,
				80
			} })
		},
		{
			"Девчонки",
			new ShopFurnitureBuy("ch_prop_vault_painting_01j", "Картины", 9, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodMaple,
				40
			} })
		},
		{
			"DAB",
			new ShopFurnitureBuy("vw_prop_casino_art_statue_01a", "Статуи", 10, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodPine,
				250
			} })
		},
		{
			"Twerk",
			new ShopFurnitureBuy("vw_prop_casino_art_statue_02a", "Статуи", 11, new Dictionary<ItemId, int> { 
			{
				ItemId.Ruby,
				150
			} })
		},
		{
			"Монахиня",
			new ShopFurnitureBuy("vw_prop_casino_art_statue_04a", "Статуи", 12, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				1000
			} })
		},
		{
			"Paul Ridor",
			new ShopFurnitureBuy("hei_prop_drug_statue_01", "Фигурки", 13, new Dictionary<ItemId, int> { 
			{
				ItemId.Ruby,
				7
			} })
		},
		{
			"Оскар",
			new ShopFurnitureBuy("ex_prop_exec_award_gold", "Фигурки", 14, new Dictionary<ItemId, int> { 
			{
				ItemId.Emerald,
				13
			} })
		},
		{
			"Monkey King",
			new ShopFurnitureBuy("vw_prop_vw_pogo_gold_01a", "Фигурки", 15, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				100
			} })
		},
		{
			"Авария",
			new ShopFurnitureBuy("xs_prop_trophy_goldbag_01a", "Фигурки", 16, new Dictionary<ItemId, int> { 
			{
				ItemId.Ruby,
				7
			} })
		},
		{
			"Кубок FIFA",
			new ShopFurnitureBuy("sum_prop_ac_wifaaward_01a", "Фигурки", 17, new Dictionary<ItemId, int> { 
			{
				ItemId.Emerald,
				13
			} })
		},
		{
			"Шампанское",
			new ShopFurnitureBuy("xs_prop_trophy_champ_01a", "Фигурки", 18, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				100
			} })
		},
		{
			"Пальма",
			new ShopFurnitureBuy("prop_fbibombplant", "Растения", 19, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodMaple,
				27
			} })
		},
		{
			"Маленькое дерево",
			new ShopFurnitureBuy("prop_plant_int_01a", "Растения", 20, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodPine,
				20
			} })
		},
		{
			"Круглое дерево",
			new ShopFurnitureBuy("prop_plant_int_02b", "Растения", 21, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodPine,
				20
			} })
		},
		{
			"Папоротник",
			new ShopFurnitureBuy("prop_plant_int_03b", "Растения", 22, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodOak,
				60
			} })
		},
		{
			"Денежное дерево",
			new ShopFurnitureBuy("prop_plant_int_04b", "Растения", 23, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodMaple,
				40
			} })
		},
		{
			"Кактус",
			new ShopFurnitureBuy("vw_prop_casino_art_plant_12a", "Растения", 24, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodMaple,
				27
			} })
		},
		{
			"Ёлка",
			new ShopFurnitureBuy("prop_xmas_tree_int", "Ёлки", 25, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodPine,
				60
			} })
		},
		{
			"Бриллиантовая ёлка",
			new ShopFurnitureBuy("ch_prop_ch_diamond_xmastree", "Ёлки", 26, new Dictionary<ItemId, int> { 
			{
				ItemId.Ruby,
				150
			} })
		},
		{
			"Счётная машинка",
			new ShopFurnitureBuy("bkr_prop_money_counter", "Драгоценности", 27, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				200
			} })
		},
		{
			"Горка денег",
			new ShopFurnitureBuy("bkr_prop_moneypack_03a", "Драгоценности", 28, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				1000
			} })
		},
		{
			"Гора денег",
			new ShopFurnitureBuy("ba_prop_battle_moneypack_02a", "Драгоценности", 29, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				3000
			} })
		},
		{
			"Ящик денег",
			new ShopFurnitureBuy("ex_prop_crate_money_bc", "Драгоценности", 30, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				5000
			} })
		},
		{
			"Ящик с золотом",
			new ShopFurnitureBuy("prop_ld_gold_chest", "Драгоценности", 31, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				300
			} })
		},
		{
			"Тележка с золотом",
			new ShopFurnitureBuy("p_large_gold_s", "Драгоценности", 32, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				10000
			} })
		},
		{
			"Кейс с деньгами",
			new ShopFurnitureBuy("prop_cash_case_02", "Драгоценности", 33, new Dictionary<ItemId, int> { 
			{
				ItemId.Gold,
				1700
			} })
		},
		{
			"Ящик пива",
			new ShopFurnitureBuy("hei_heist_cs_beer_box", "Алкоголь", 34, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				50
			} })
		},
		{
			"Романтический набор",
			new ShopFurnitureBuy("ba_prop_club_champset", "Алкоголь", 35, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodOak,
				110
			} })
		},
		{
			"Фигурная",
			new ShopFurnitureBuy("vw_prop_casino_art_vase_08a", "Вазы", 36, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				100
			} })
		},
		{
			"Кувшин",
			new ShopFurnitureBuy("vw_prop_casino_art_vase_08a", "Вазы", 37, new Dictionary<ItemId, int> { 
			{
				ItemId.Emerald,
				13
			} })
		},
		{
			"Дутая",
			new ShopFurnitureBuy("vw_prop_casino_art_vase_05a", "Вазы", 38, new Dictionary<ItemId, int> { 
			{
				ItemId.Ruby,
				7
			} })
		},
		{
			"Симметричная",
			new ShopFurnitureBuy("apa_mp_h_acc_vase_06", "Вазы", 39, new Dictionary<ItemId, int> { 
			{
				ItemId.WoodOak,
				40
			} })
		},
		{
			"Зеркальная",
			new ShopFurnitureBuy("apa_mp_h_acc_vase_05", "Вазы", 40, new Dictionary<ItemId, int> { 
			{
				ItemId.Iron,
				100
			} })
		}
	};

	public static void Init()
	{
		try
		{
			if (!LazyFurniture)
			{
				using MySqlCommand command = new MySqlCommand
				{
					CommandText = "SELECT * FROM `furniture`"
				};
				using DataTable dataTable = MySQL.QueryRead(command);
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					Log.Write("DB return null result.", nLog.Type.Warn);
				}
				else
				{
					int num = 0;
					foreach (DataRow row in dataTable.Rows)
					{
						try
						{
							if (row != null)
							{
								num = Convert.ToInt32(row["uuid"]?.ToString());
								string value = row["furniture"]?.ToString();
								Dictionary<int, HouseFurniture> dictionary = ((!string.IsNullOrEmpty(value)) ? JsonConvert.DeserializeObject<Dictionary<int, HouseFurniture>>(value) : new Dictionary<int, HouseFurniture>());
								HouseFurnitures[num] = dictionary ?? new Dictionary<int, HouseFurniture>();
							}
						}
						catch (Exception ex)
						{
							Log.Write("FurnitureManager Foreach Exception: " + ex.ToString());
						}
					}
					Log.Write($"Loaded {HouseFurnitures.Count} players furnitures.", nLog.Type.Success);
				}
			}
			else
			{
				Log.Write("Furniture lazy mode", nLog.Type.Success);
			}
			Main.CreateBlip(new Main.BlipData(779, "Мебельный магазин", FurnitureBuyPos, 17, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_mp_agent14", FurnitureBuyPos, -110.48303f, 0u, null, ColShapeEnums.FurnitureBuy, "~y~NPC~w~ Иван\nПродавец мебели");
		}
		catch (Exception ex2)
		{
			Log.Write("FurnitureManager Exception: " + ex2.ToString());
		}
	}

	public static void EnsureHouseFurniture(int houseId)
	{
		if (houseId <= 0 || HouseFurnitures.ContainsKey(houseId))
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				EnsureHouseFurniture(houseId);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "EnsureHouseFurniture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseFurniture.cs", 155) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write($"EnsureHouseFurniture admit rejected house={houseId}");
			}
			return;
		}
		lock (HouseFurnitureLock)
		{
			if (HouseFurnitures.ContainsKey(houseId))
			{
				return;
			}
			try
			{
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "SELECT furniture FROM furniture WHERE uuid=@id"
				};
				mySqlCommand.Parameters.AddWithValue("@id", houseId);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				Dictionary<int, HouseFurniture> value;
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					value = new Dictionary<int, HouseFurniture>();
				}
				else
				{
					string value2 = dataTable.Rows[0]["furniture"]?.ToString();
					value = ((!string.IsNullOrEmpty(value2)) ? (JsonConvert.DeserializeObject<Dictionary<int, HouseFurniture>>(value2) ?? new Dictionary<int, HouseFurniture>()) : new Dictionary<int, HouseFurniture>());
				}
				HouseFurnitures[houseId] = value;
			}
			catch (Exception ex)
			{
				Log.Write("EnsureHouseFurniture Exception: " + ex.ToString());
				HouseFurnitures[houseId] = new Dictionary<int, HouseFurniture>();
			}
		}
	}

	[Interaction(ColShapeEnums.FurnitureBuy, false, false)]
	private static void Open(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.IsCharacterData())
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel(QuestName, 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, QuestName, 0, 0, 0);
			}
		}
	}

	public static async Task Save(ServerBD db, int houseId)
	{
		try
		{
			if (HouseFurnitures.ContainsKey(houseId))
			{
				await db.Furniture.Where((Furnitures f) => f.Uuid == houseId).Set((Furnitures f) => f.Furniture, JsonConvert.SerializeObject(HouseFurnitures[houseId])).UpdateAsync(SqlExecutionScope.CurrentToken);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
			throw;
		}
	}

	public static void Create(int id)
	{
		try
		{
			if (!HouseFurnitures.ContainsKey(id))
			{
				using (MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "INSERT IGNORE INTO `furniture`(`uuid`,`furniture`,`access`) VALUES (@val0,@val1,@val3)"
				})
				{
					mySqlCommand.Parameters.AddWithValue("@val0", id);
					mySqlCommand.Parameters.AddWithValue("@val1", JsonConvert.SerializeObject(new Dictionary<int, HouseFurniture>()));
					mySqlCommand.Parameters.AddWithValue("@val3", JsonConvert.SerializeObject(new List<string>()));
					MySQL.Query(mySqlCommand);
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Create Exception: " + ex.ToString());
		}
	}

	public static void NewFurniture(int id, string name)
	{
		try
		{
			if (!HouseFurnitures.ContainsKey(id))
			{
				Create(id);
			}
			Dictionary<int, HouseFurniture> dictionary = HouseFurnitures[id];
			int i;
			for (i = 0; dictionary.ContainsKey(i); i++)
			{
			}
			HouseFurniture value = new HouseFurniture(i, name, NameModels[name].Prop);
			dictionary.Add(i, value);
			if (NameModels[name].Type.Equals("Хранилища"))
			{
				NeptuneEvo.Chars.Repository.RemoveAll($"furniture_{id}_{i}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("newFurniture Exception: " + ex.ToString());
		}
	}

	[CustomEvent("acceptEdit")]
	public void ClientEvent_acceptEdit(ExtPlayer player, float X, float Y, float Z, float XX, float YY, float ZZ)
	{
		if (!InboundArgs.acceptEditArgs.TryParse(new object[6] { X, Y, Z, XX, YY, ZZ }, out var dto, out var _))
		{
			return;
		}
		X = dto.A0;
		Y = dto.A1;
		Z = dto.A2;
		XX = dto.A3;
		YY = dto.A4;
		ZZ = dto.A5;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || !sessionData.HouseData.Editing)
			{
				return;
			}
			sessionData.HouseData.Editing = false;
			House house = HouseManager.GetHouse(player, checkOwner: true);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
				return;
			}
			Vector3 vector = new Vector3(X, Y, Z);
			if (player.Position.DistanceTo(vector) >= 6f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelDomTooFar), 5000);
				return;
			}
			if (!HouseFurnitures.ContainsKey(house.ID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelError), 5000);
				return;
			}
			Dictionary<int, HouseFurniture> dictionary = HouseFurnitures[house.ID];
			foreach (HouseFurniture value in dictionary.Values)
			{
				if (value != null && value.IsSet && value.Position != null && value.Position.DistanceTo(vector) <= 0.5f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelTooNear), 3000);
					return;
				}
			}
			int editID = sessionData.HouseData.EditID;
			dictionary[editID].IsSet = true;
			Vector3 rotation = new Vector3(XX, YY, ZZ);
			dictionary[editID].Position = vector;
			dictionary[editID].Rotation = rotation;
			house.UpdateFurniture(dictionary[editID]);
			house.IsFurnitureSave = true;
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_acceptEdit Exception: " + ex.ToString());
		}
	}

	[CustomEvent("cancelEdit")]
	public void ClientEvent_cancelEdit(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.HouseData.Editing = false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_cancelEdit Exception: " + ex.ToString());
		}
	}
}
