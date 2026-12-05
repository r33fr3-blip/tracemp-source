using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Events.Halloween;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Inventory.Tent;
using NeptuneEvo.Inventory.Tent.Models;
using NeptuneEvo.Jobs.Fishing;
using NeptuneEvo.Jobs.Fishing.Classes;
using NeptuneEvo.Minigames;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Needs;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Settings;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.Voice;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Chars;

internal class Repository : Script
{
	private sealed class InventoryFanoutPending
	{
		public int PlayerId;

		public long Generation;

		public string LocationName = "";

		public string Location = "";

		public int SlotId;

		public long Revision;

		public InventoryItemData Item = new InventoryItemData();
	}

	public class ItemDropTimestamp
	{
		public long Timestamp { get; set; }
	}

	public class TrunkTakeRequestData
	{
		public ExtPlayer? RequestPlayer { get; set; }

		public string? LocationName { get; set; }

		public string? Location { get; set; }

		public int SlotId { get; set; }

		public InventoryItemData? Item { get; set; }

		public InventoryItemData? ItemLog { get; set; }

		public string? HoverLocation { get; set; }

		public int HoverSlotId { get; set; }
	}

	private static readonly nLog Log = new nLog("Chars.Repository");

	private static readonly ConcurrentDictionary<string, object> _inventoryLocks = new ConcurrentDictionary<string, object>();

	private static readonly ConcurrentDictionary<string, string> _lastUpdateSlotJson = new ConcurrentDictionary<string, string>();

	private static int _moneyAttemptSeq;

	private const int AddItemMissingRow = -2;

	private static readonly ConcurrentDictionary<long, byte> TradeConfirmBusy = new ConcurrentDictionary<long, byte>();

	public static List<RouletteCaseData> RouletteCasesData = new List<RouletteCaseData>();

	public static List<DonateCaseRow> RouletteCasesDataJson = new List<DonateCaseRow>();

	private static readonly SemaphoreSlim RouletteReloadGate = new SemaphoreSlim(1, 1);

	public static readonly RefferalData[] RefferalsData = new RefferalData[16]
	{
		new RefferalData("Время начать?", 0, 0, 0, FreeCoin: true, 200, 5),
		new RefferalData("Первые шаги", 1, 4, 1, FreeCoin: true, 250, 7),
		new RefferalData("Начинающий", 5, 4, 1, FreeCoin: true, 300, 10),
		new RefferalData("Минивэнщик", 10, 4, 1, FreeCoin: true, 375, 13),
		new RefferalData("Каптурщик младший", 15, 4, 1, FreeCoin: true, 400, 15),
		new RefferalData("Мясовозчик", 20, 4, 1, FreeCoin: true, 425, 17),
		new RefferalData("Дикий коршун", 30, 4, 1, FreeCoin: true, 500, 20),
		new RefferalData("Боевая единица", 40, 4, 1, FreeCoin: true, 550, 22),
		new RefferalData("Василий мафиозник", 50, 4, 1, FreeCoin: true, 600, 25),
		new RefferalData("Спелый торговец", 60, 4, 1, FreeCoin: true, 625, 27),
		new RefferalData("Владимир II", 70, 4, 1, FreeCoin: true, 700, 30),
		new RefferalData("Известность", 80, 4, 1, FreeCoin: true, 750, 32),
		new RefferalData("Генеральный директор", 100, 4, 1, FreeCoin: true, 800, 35),
		new RefferalData("Генералиссимус", 120, 4, 1, FreeCoin: true, 850, 37),
		new RefferalData("Вице-Эль Президенте", 150, 4, 2, FreeCoin: true, 900, 40),
		new RefferalData("Эль Президенте", 200, 4, 3, FreeCoin: true, 1000, 50)
	};

	public static readonly LazyItemStore ItemsData = CreateItemsData();

	private static readonly ConcurrentDictionary<string, object> _loadLocks = new ConcurrentDictionary<string, object>();

	private static readonly ConcurrentDictionary<int, ExtPlayer?> _refreshTarget = new ConcurrentDictionary<int, ExtPlayer>();

	private static readonly ConcurrentDictionary<int, byte> _refreshPending = new ConcurrentDictionary<int, byte>();

	private const int UnloadSweepBatch = 200;

	private static readonly string[] HiddenCharItemLocations = new string[3] { "trade", "with_trade", "tent" };

	public static ConcurrentDictionary<string, List<ExtPlayer>> InventoryOtherPlayers = new ConcurrentDictionary<string, List<ExtPlayer>>();

	private static readonly object InventoryOtherPlayersLock = new object();

	private const int InventoryFanoutBatchSize = 32;

	private static readonly ConcurrentDictionary<string, InventoryFanoutPending> InventoryFanout = new ConcurrentDictionary<string, InventoryFanoutPending>(StringComparer.Ordinal);

	private static int _inventoryFanoutScheduled;

	private static ConcurrentDictionary<int, ItemDropTimestamp> ItemDropTimestamps = new ConcurrentDictionary<int, ItemDropTimestamp>();

	public static ConcurrentDictionary<int, TrunkTakeRequestData> TrunkTakeRequests = new ConcurrentDictionary<int, TrunkTakeRequestData>();

	internal static readonly object TrunkTakeRequestsLock = new object();

	public static IReadOnlyDictionary<int, ItemId> AccessoriesInfo = new Dictionary<int, ItemId>
	{
		{
			0,
			ItemId.Hat
		},
		{
			1,
			ItemId.Mask
		},
		{
			2,
			ItemId.Ears
		},
		{
			3,
			ItemId.Glasses
		},
		{
			4,
			ItemId.Jewelry
		},
		{
			5,
			ItemId.Top
		},
		{
			6,
			ItemId.Undershit
		},
		{
			7,
			ItemId.BodyArmor
		},
		{
			8,
			ItemId.Bag
		},
		{
			9,
			ItemId.Leg
		},
		{
			10,
			ItemId.Bracelets
		},
		{
			11,
			ItemId.Watches
		},
		{
			12,
			ItemId.Gloves
		},
		{
			13,
			ItemId.Feet
		},
		{
			14,
			ItemId.Decals
		}
	};

	public static IReadOnlyDictionary<ClothesComponent, ClothesComponentId> ClothesComponentToPropId = new Dictionary<ClothesComponent, ClothesComponentId>
	{
		{
			ClothesComponent.Hat,
			new ClothesComponentId(0, ItemId.Hat, 0)
		},
		{
			ClothesComponent.Ears,
			new ClothesComponentId(2, ItemId.Ears, 2)
		},
		{
			ClothesComponent.Glasses,
			new ClothesComponentId(1, ItemId.Glasses, 3)
		},
		{
			ClothesComponent.Bracelets,
			new ClothesComponentId(7, ItemId.Bracelets, 10)
		},
		{
			ClothesComponent.Watches,
			new ClothesComponentId(6, ItemId.Watches, 11)
		}
	};

	public static IReadOnlyDictionary<ClothesComponent, ClothesComponentId> ClothesComponentToComponentId = new Dictionary<ClothesComponent, ClothesComponentId>
	{
		{
			ClothesComponent.Masks,
			new ClothesComponentId(1, ItemId.Mask, 1)
		},
		{
			ClothesComponent.Accessories,
			new ClothesComponentId(7, ItemId.Jewelry, 4)
		},
		{
			ClothesComponent.Tops,
			new ClothesComponentId(11, ItemId.Top, 5)
		},
		{
			ClothesComponent.Undershort,
			new ClothesComponentId(8, ItemId.Undershit, 6)
		},
		{
			ClothesComponent.BodyArmors,
			new ClothesComponentId(9, ItemId.BodyArmor, 7)
		},
		{
			ClothesComponent.Bugs,
			new ClothesComponentId(5, ItemId.Bag, 8)
		},
		{
			ClothesComponent.Legs,
			new ClothesComponentId(4, ItemId.Leg, 9)
		},
		{
			ClothesComponent.Torsos,
			new ClothesComponentId(3, ItemId.Gloves, 12)
		},
		{
			ClothesComponent.Shoes,
			new ClothesComponentId(6, ItemId.Feet, 13)
		},
		{
			ClothesComponent.Decals,
			new ClothesComponentId(10, ItemId.Decals, 14)
		}
	};

	public static IReadOnlyDictionary<ItemId, ItemsInfo> ItemsInfo = new Dictionary<ItemId, ItemsInfo>
	{
		{
			ItemId.GovernorAppreciationLetter,
			FractionRewardItems.Letter
		},
		{
			ItemId.LuckyPenny,
			FractionRewardItems.Penny
		},
		{
			ItemId.BodyArmorSuperHeavy,
			FractionRewardItems.Armor
		},
		{
			ItemId.FractionCertificate,
			new ItemsInfo("Служебное удостоверение", "Именной документ, подтверждающий службу во фракции. Выдаётся в Government.", "inv-item-fraction", "Документы", NAPI.Util.GetHashKey("prop_cs_business_card"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 0.1m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Parachute,
			new ItemsInfo("Парашют", "Поместите в быстрый слот перед прыжком. Раскрытие — ЛКМ. Одноразовый: расходуется при раскрытии.", "inv-item-backpack", "Снаряжение", NAPI.Util.GetHashKey("p_parachute_s"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 4m,
				Width = 2,
				Height = 3,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.AirHorn,
			new ItemsInfo("Воздушный горн", "Горн для временного оглушения людей рядом. 5 использований, расход 20%. Ремонту не подлежит.", "inv-item-Radio", "Инструменты", NAPI.Util.GetHashKey("mj_air_horn_props"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.HairStyling,
			new ItemsInfo("Стайлинг для волос", "Защищает причёску от бритья.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("prop_cs_pills"), 10, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.IdentityCream,
			new ItemsInfo("Крем-маска", "Скрывает розыск от госслужащих в зелёной зоне.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("prop_cs_pills"), 10, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.StationaryShield,
			new ItemsInfo("Стационарный щит", "Переносной щит для защиты от выстрелов.", "inv-item-medical-kit", "Инструменты", NAPI.Util.GetHashKey("mj_shield_close"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 3m,
				Width = 4,
				Height = 3,
				CanUse = false,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.CoffeeCup,
			new ItemsInfo("Стакан Кофе", "Кофейный напиток. Утоляет жажду и восстанавливает выносливость.", "inv-item-eCola", "Вода", NAPI.Util.GetHashKey("ng_proc_coffee_01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Water)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.Milk,
			new ItemsInfo("Молоко", "Молочный напиток. Снимает опьянение и наркотические эффекты.", "inv-item-eCola", "Вода", NAPI.Util.GetHashKey("prop_cs_milk_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Water)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.Meteorite,
			new ItemsInfo("Шоколад Meteorite", "Шоколадный батончик с нугой и карамелью.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_choc_meto"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 1000
			}
		},
		{
			ItemId.EgoChaser,
			new ItemsInfo("Шоколад EgoChaser", "Шоколадный батончик.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_choc_ego"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 1000
			}
		},
		{
			ItemId.ArmyRation,
			new ItemsInfo("ИРП Армии США", "Индивидуальный рацион питания для военнослужащих.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("mj_mre_pack"), 3, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Donuts,
			new ItemsInfo("Пончики", "Сладкие пончики с глазурью.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_amb_donut"), 3, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Pancakes,
			new ItemsInfo("Блинчики с сиропом", "Блинчики с сиропом.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("ng_proc_food_burg02a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.Milkshake,
			new ItemsInfo("Молочный коктейль", "Десертный напиток из молока и мороженого.", "inv-item-eCola", "Вода", NAPI.Util.GetHashKey("prop_cocktail"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Water)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.PitStopToast,
			new ItemsInfo("Тост Пит-стоп", "Тост с пепперони и сыром.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_food_bs_chips"), 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.Shawarma,
			new ItemsInfo("Шаурма", "Мясо и овощи, завёрнутые в лаваш.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_food_burg2"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.SignoraPic,
			new ItemsInfo("SignoraPic", "Капсула для длительного утоления голода и жажды.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_cs_pills"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.TacticalSMG,
			new ItemsInfo("Тактический ПП", "Тактический пистолет-пулемёт.", "inv-item-Micro-Smg", "Оружие", NAPI.Util.GetHashKey("W_PI_PistolSMG_M31"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 3,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.BattleRifle,
			new ItemsInfo("Боевая винтовка", "Боевая винтовка.", "inv-item-Assault-Rifle", "Оружие", NAPI.Util.GetHashKey("W_SL_BattleRifle_M32"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.Grenade,
			new ItemsInfo("Граната", "Осколочная ручная граната.", "inv-item-Grenade", "Оружие", NAPI.Util.GetHashKey("w_ex_grenadefrag"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.TearGas,
			new ItemsInfo("Слезоточивый газ", "Граната со слезоточивым газом.", "inv-item-Grenade", "Оружие", NAPI.Util.GetHashKey("w_ex_grenadesmoke"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.Molotov,
			new ItemsInfo("Коктейль Молотова", "Зажигательная смесь в стеклянной бутылке.", "inv-item-Grenade", "Оружие", NAPI.Util.GetHashKey("w_ex_molotov"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.SmokeGrenade,
			new ItemsInfo("Дымовая граната", "Создаёт дымовую завесу.", "inv-item-Grenade", "Оружие", NAPI.Util.GetHashKey("w_ex_maj_smokegrenade"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.Flashbang,
			new ItemsInfo("Светошумовая граната", "Временно дезориентирует людей рядом.", "inv-item-Grenade", "Оружие", NAPI.Util.GetHashKey("w_ex_maj_flashgrenade"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.AngleGrinder,
			new ItemsInfo("Болгарка", "Инструмент для распиливания металлических преград.", "inv-item-Pipe-Wrench", "Инструменты", NAPI.Util.GetHashKey("prop_tool_consaw"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 3,
				Height = 2,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = true,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Drill1500w,
			new ItemsInfo("Дрель 1500w", "Используется для взлома хранилищ.", "inv-item-Bag-drill", "Инструменты", NAPI.Util.GetHashKey("ch_prop_heist_drill_bag_01a"), 1, new Vector3(0.0, 0.0, -0.85), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 4,
				Height = 1,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = true,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Handcuffs,
			new ItemsInfo("Наручники", "Металлические наручники.", "inv-item-ties", "Инструменты", NAPI.Util.GetHashKey("prop_cs_cuffs_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.SpeedRadar,
			new ItemsInfo("Радар измерения скорости", "Позволяет измерить скорость выбранного транспорта.", "inv-item-Camera", "Инструменты", NAPI.Util.GetHashKey("w_pi_dmvradarmaj"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = true,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.StunRod,
			new ItemsInfo("Электрическая дубинка", "Электрическая дубинка для временного оглушения.", "inv-item-Nightstick", "Оружие ближнего боя", NAPI.Util.GetHashKey("w_me_rod_m41"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 3,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.HolographicSight,
			new ItemsInfo("Голографический прицел", "Голографический прицел для совместимого оружия.", "inv-item-Scopes", "Особое", NAPI.Util.GetHashKey("w_at_sights_1"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Mask,
			new ItemsInfo("Маска", "Помогает скрыть личность, но в тоже время служит украшением. Может быть сорвана полицейским.", "inv-item-mask", "Одежда", NAPI.Util.GetHashKey("q_box_m"), 1, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Gloves,
			new ItemsInfo("Перчатки", "Согреют тебя холодной зимой.", "inv-item-glove", "Одежда", NAPI.Util.GetHashKey("prop_gloves"), 1, new Vector3(0.0, 0.0, -1.0), new Vector3(90f, 0f, 0f), newItemType.Clothes)
		},
		{
			ItemId.Ears,
			new ItemsInfo("Наушники", ".", "inv-item-ears", "Одежда", NAPI.Util.GetHashKey("prop_earr"), 1, new Vector3(0.0, 0.0, -1.0), new Vector3(90f, 0f, 0f), newItemType.Clothes)
		},
		{
			ItemId.Leg,
			new ItemsInfo("Штаны", "Не дадут тебе замёрзнуть.", "inv-item-shorts", "Одежда", NAPI.Util.GetHashKey("q_box_pt"), 1, new Vector3(0.0, 0.0, -0.85), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Bag,
			new ItemsInfo("Сумка", "Позволяет переносить в себе любые предметы.", "inv-item-backpack", "Одежда", NAPI.Util.GetHashKey("vw_prop_vw_backpack_01a"), 1, new Vector3(0.0, 0.0, -0.85), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Feet,
			new ItemsInfo("Обувь", "Современная модель, которая никогда тебя не подведёт.", "inv-item-sneakers", "Одежда", NAPI.Util.GetHashKey("q_box_sh"), 1, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Jewelry,
			new ItemsInfo("Аксессуар", "Позволяет улучшить внешний вид персонажа.", "inv-item-necklace", "Одежда", NAPI.Util.GetHashKey("prop_acs"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Undershit,
			new ItemsInfo("Нижняя одежда", "Может быть надета под верхней одеждой, придаёт стильный вид твоему персонажу.", "inv-item-shirt", "Одежда", NAPI.Util.GetHashKey("q_box_cl"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.BodyArmor,
			new ItemsInfo("Бронежилет", "Элемент индивидуальной защиты, прочность до 50 единиц. Частичная защита верхней части торса.", "inv-item-armor", "Одежда", 701173564u, 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
		},
		{
			ItemId.BodyArmorLightCriminal,
			new ItemsInfo("Легкий бронежилет", "Элемент индивидуальной защиты, прочность 50 единиц. Продаётся в оружейных магазинах, также доступен к созданию у криминальных фракций и семей.", "inv-item-armor", "Амуниция", 701173564u, 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
			{
				Weight = 1m,
				Width = 2,
				Height = 3,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.BodyArmorLightService,
			new ItemsInfo("Легкий служебный бронежилет", "Элемент индивидуальной защиты человека, обеспечивающий частичную защиту верхней части торса.", "inv-item-armor", "Амуниция", 701173564u, 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
			{
				Weight = 1m,
				Width = 2,
				Height = 3,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.BodyArmorHeavyCriminal,
			new ItemsInfo("Тяжелый бронежилет", "Элемент индивидуальной защиты, прочность 100 единиц. Можно найти в AirDrop.", "inv-item-armor", "Броня", NAPI.Util.GetHashKey("prop_bodyarmour_02"), 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
		},
		{
			ItemId.BodyArmorHeavyService,
			new ItemsInfo("Тяжелый служебный бронежилет", "Элемент индивидуальной защиты человека, обеспечивающий повышенную защиту верхней части торса.", "inv-item-armor", "Броня", NAPI.Util.GetHashKey("prop_bodyarmour_02"), 1, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.Clothes)
			{
				Weight = 1m,
				Width = 3,
				Height = 3,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.ArmorPlate,
			new ItemsInfo("Бронепластина", "Восстанавливает 50 единиц прочности надетого бронежилета. Лёгкий бронежилет восстанавливается до 50, тяжёлый — до 100 (2 пластины).", "inv-item-Clips", "Амуниция", NAPI.Util.GetHashKey("mj_armour_plate"), 4, new Vector3(0.0, 0.0, -0.88), new Vector3(90f, 90f, 0f), newItemType.None)
		},
		{
			ItemId.WeaponRepairKit,
			new ItemsInfo("Ремонтный набор для оружия", "Восстанавливает активное оружие до 70% прочности, если оно ниже 70%.", "inv-item-Pipe-Wrench", "Инструменты", NAPI.Util.GetHashKey("prop_box_guncase_01a"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Decals,
			new ItemsInfo("Украшения", "Позволяют улучшить внешний вид персонажа.", "inv-item-clock", "Одежда", NAPI.Util.GetHashKey("prop_brac"), 1, new Vector3(), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Top,
			new ItemsInfo("Верхняя одежда", "Может быть надета над нижней одеждой, придаёт стильный вид твоему персонажу.", "inv-item-jacket", "Одежда", NAPI.Util.GetHashKey("q_box_cur"), 1, new Vector3(0.0, 0.0, -0.96), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Hat,
			new ItemsInfo("Головной убор", "Спасёт тебя от солнечного удара в жаркий день.", "inv-item-cap", "Одежда", NAPI.Util.GetHashKey("q_box_hat"), 1, new Vector3(0.0, 0.0, -0.93), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Glasses,
			new ItemsInfo("Очки", "Защищат от солнца в самый солнечный день.", "inv-item-glasses", "Одежда", NAPI.Util.GetHashKey("prop_glass_q"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Bracelets,
			new ItemsInfo("Браслет", "Позволяют улучшить внешний вид персонажа.", "inv-item-bracelet", "Одежда", NAPI.Util.GetHashKey("prop_brac"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Watches,
			new ItemsInfo("Часы", "Показывает статусность твоего персонажа.", "inv-item-clock", "Одежда", NAPI.Util.GetHashKey("prop_watch_q"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.Clothes)
		},
		{
			ItemId.Debug,
			new ItemsInfo("None", "", "", "", 0u, 0, new Vector3(), new Vector3(), newItemType.None)
		},
		{
			ItemId.BagWithDrill,
			new ItemsInfo("Сумка с дрелью", "Используется для взлома хранилища.", "inv-item-Bag-drill", "Остальное", NAPI.Util.GetHashKey("p_ld_heist_bag_s"), 1, new Vector3(0.0, 0.0, -0.85), new Vector3(), newItemType.None)
		},
		{
			ItemId.GasCan,
			new ItemsInfo("Канистра", "Можно заправить транспортное средство.", "inv-item-gasoline", "Инструменты", NAPI.Util.GetHashKey("w_am_jerrycan"), 2, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.None)
		},
		{
			ItemId.Crisps,
			new ItemsInfo("Чипсы", "Закуска, восстанавливает 30% здоровья и 35 сытости.", "inv-item-Chips", "Еда", 2564432314u, 4, new Vector3(0.0, 0.0, -1.0), new Vector3(90f, 90f, 0f), newItemType.Eat)
		},
		{
			ItemId.Beer,
			new ItemsInfo("Пиво Pißwasser", "Даёт 40% сопротивления урону на 30 сек.", "inv-item-beer", "Вода", NAPI.Util.GetHashKey("prop_sh_beer_pissh_01"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Water)
		},
		{
			ItemId.Pizza,
			new ItemsInfo("Пицца", "Пицца с сыром и начинкой.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_pizza_box_01"), 8, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Burger,
			new ItemsInfo("Гамбургер", "Булочка с мясной котлетой и овощами.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_cs_burger_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 400
			}
		},
		{
			ItemId.LegacyPitStopToast,
			new ItemsInfo("Тост Пит-стоп", "Тост с пепперони и сыром.", "inv-item-burger", "Еда", NAPI.Util.GetHashKey("prop_food_bs_chips"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 200
			}
		},
		{
			ItemId.Sandwich,
			new ItemsInfo("Сэндвич", "Несколько ломтиков хлеба и мяса, восстанавливает 30% здоровья и 35 сытости.", "inv-item-sandwich", "Еда", 987331897u, 7, new Vector3(0.0, 0.0, -0.99), new Vector3(), newItemType.Eat)
		},
		{
			ItemId.eCola,
			new ItemsInfo("Банка eCola", "Банка газированного безалкогольного напитка.", "inv-item-eCola", "Вода", NAPI.Util.GetHashKey("prop_ecola_can"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Water)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				ConditionMax = 2000
			}
		},
		{
			ItemId.Sprunk,
			new ItemsInfo("Sprunk", "Сильногазированный прохладительный напиток, восстанавливает 10% здоровья и 35 жажды.", "inv-item-eCola", "Вода", NAPI.Util.GetHashKey("prop_ld_can_01b"), 5, new Vector3(0.0, 0.0, -0.93), new Vector3(), newItemType.Water)
		},
		{
			ItemId.Lockpick,
			new ItemsInfo("Отмычка для замков", "Инструмент для вскрытия замков без ключа.", "inv-item-picklock", "Инструмент", 977923025u, 10, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.BagWithMoney,
			new ItemsInfo("Сумка с деньгами", "Туда можно сложить все деньги после ограбления 24/7.", "inv-item-briefcase", "Остальное", NAPI.Util.GetHashKey("p_ld_heist_bag_s_pro"), 1, new Vector3(0.0, 0.0, -1.1), new Vector3(0f, 30f, 110f), newItemType.None)
		},
		{
			ItemId.Material,
			new ItemsInfo("Оружейные материалы", "Набор компонентов для создания оружия и патронов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_weapbox"), 500, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 0.002m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.MedicalMaterial,
			new ItemsInfo("Медицинские материалы", "Набор медицинских компонентов для создания медикаментов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_medbox"), 500, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 0.002m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.TechnicalMaterial,
			new ItemsInfo("Технические материалы", "Компоненты для создания снаряжения и инструментов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_otherpbox"), 500, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 0.002m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.MilitaryBeaconBlue,
			new ItemsInfo("Синий военный маячок", "Для захвата технических материалов на Форт-Занкудо.", "inv-item-fraction", "Инструменты", NAPI.Util.GetHashKey("mj_air_lamp_blue"), 1, new Vector3(), new Vector3(), newItemType.None)
			{
				Weight = 0.05m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = true,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.MilitaryBeaconGreen,
			new ItemsInfo("Зелёный военный маячок", "Для захвата оружейных материалов на Форт-Занкудо.", "inv-item-fraction", "Инструменты", NAPI.Util.GetHashKey("mj_air_lamp_green"), 1, new Vector3(), new Vector3(), newItemType.None)
			{
				Weight = 0.05m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = true,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.MilitaryBeaconRed,
			new ItemsInfo("Красный военный маячок", "Для захвата медицинских материалов на Форт-Занкудо.", "inv-item-fraction", "Инструменты", NAPI.Util.GetHashKey("mj_air_lamp_red"), 1, new Vector3(), new Vector3(), newItemType.None)
			{
				Weight = 0.05m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = true,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.EcuProgrammer,
			new ItemsInfo("Программатор ЭБУ", "Для отключения радиовышки Форт-Занкудо на 10 минут.", "inv-item-fraction", "Инструменты", NAPI.Util.GetHashKey("lr_prop_carkey_fob"), 1, new Vector3(), new Vector3(), newItemType.None)
			{
				Weight = 0.65m,
				Width = 2,
				Height = 1,
				CanUse = false,
				CanEquip = false,
				CanConfiscate = true,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.WeaponMaterialCrate,
			new ItemsInfo("Ящик оружейных материалов", "Содержит 500 единиц оружейных материалов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_weapbox"), 1, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = true,
				DropOnLogout = true
			}
		},
		{
			ItemId.MedicalMaterialCrate,
			new ItemsInfo("Ящик медицинских материалов", "Содержит 500 единиц медицинских материалов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_medbox"), 1, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = true,
				DropOnLogout = true
			}
		},
		{
			ItemId.TechnicalMaterialCrate,
			new ItemsInfo("Ящик технических материалов", "Содержит 500 единиц технических материалов.", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_otherpbox"), 1, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = true,
				DropOnLogout = true
			}
		},
		{
			ItemId.CraftProductCrate,
			new ItemsInfo("Ящик готовой продукции", "", "inv-item-fraction", "Материалы", NAPI.Util.GetHashKey("mj_prop_addon_otherpbox"), 1, new Vector3(0.0, 0.0, -0.6), new Vector3(), newItemType.None)
			{
				Weight = 50m,
				Width = 5,
				Height = 3,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = true,
				DropOnLogout = true
			}
		},
		{
			ItemId.Drugs,
			new ItemsInfo("Наркотики", "Волшебный чай накладывает эффект наркотического опьянения.", "inv-item-marijuana", "Остальное", 4293279169u, 50, new Vector3(0.0, 0.0, -0.95), new Vector3(), newItemType.None)
		},
		{
			ItemId.HealthKit,
			new ItemsInfo("Аптечка", "Набор для оказания первой помощи.", "inv-item-medical-kit", "Медицина", 678958360u, 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanMedicalBag = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.ArmyLockpick,
			new ItemsInfo("Военная отмычка", "Инструмент для вскрытия замков военных автомобилей.", "inv-item-picklock", "Инструмент", 977923025u, 10, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.Pocket,
			new ItemsInfo("Мешок", "Обычный мешок. Говорят, его можно надеть кому-то на голову...", "inv-item-bag", "Инструмент", 3887136870u, 5, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.Cuffs,
			new ItemsInfo("Стяжки", "Позволяют связать человека с поднятыми руками.", "inv-item-stretching", "Инструмент", NAPI.Util.GetHashKey("hei_prop_zip_tie_positioned"), 5, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.CarKey,
			new ItemsInfo("Ключи от машины", "Инструмент, позволяющий открыть/закрыть автомобиль и завести его.", "inv-item-key", "Инструмент", NAPI.Util.GetHashKey("prop_cuff_keys_01"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.Present,
			new ItemsInfo("Подарок", "Содержит в себе что-то интересное! Открывай быстрее!", "inv-item-gift", "Инструмент", 1580014892u, 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.KeyRing,
			new ItemsInfo("Связка ключей", "Собирает все ключи в одну большую связку и экономит место в карманах!", "inv-item-key-2", "Инструмент", NAPI.Util.GetHashKey("prop_cuff_keys_01"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.RusDrink1,
			new ItemsInfo("Самогон Лимоновка", "Даёт 40% сопротивления урону на 60 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("p_cs_bottle_01"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.RusDrink3,
			new ItemsInfo("Премиальная водка Nogo", "Даёт 40% сопротивления урону на 120 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("prop_vodka_bottle"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.YakDrink1,
			new ItemsInfo("Пиво Stzopen", "Даёт 40% сопротивления урону на 60 сек.", "inv-item-beer", "Спиртное", NAPI.Util.GetHashKey("prop_beer_stzopen"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.LcnDrink1,
			new ItemsInfo("Испанское вино Кава", "Даёт 40% сопротивления урону на 60 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("prop_cava"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.ArmDrink2,
			new ItemsInfo("Коньяк Bourgeois", "Даёт 40% сопротивления урону на 90 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("prop_bottle_cognac"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.ArmDrink3,
			new ItemsInfo("Вино Rockford Hills Resort", "Даёт 40% сопротивления урону на 120 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("prop_wine_bot_02"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.GrandClub,
			new ItemsInfo("Текила Grand Club", "Даёт 40% сопротивления урону на 120 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("prop_tequila_bottle"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.RedneckCocktail,
			new ItemsInfo("Коктейль Реднека", "Даёт 40% сопротивления урону на 60 сек.", "inv-item-alcohol", "Спиртное", NAPI.Util.GetHashKey("p_cs_bottle_01"), 5, new Vector3(0.0, 0.0, -1.0), new Vector3(), newItemType.Alco)
		},
		{
			ItemId.Pistol,
			new ItemsInfo("Pistol", "Стандартный пистолет, обойма вмещает в себя 12 патронов.", "inv-item-Pistol", "Оружие", 1467525553u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CombatPistol,
			new ItemsInfo("Combat Pistol", "Боевой пистолет, обойма вмещает в себя 12 патронов.", "inv-item-Pistol", "Оружие", 403140669u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Pistol50,
			new ItemsInfo("Штурмовой пистолет", "Мощный пистолет 0.50 калибра, обойма вмещает в себя 9 патронов.", "inv-item-Pistol-50", "Оружие", 4116483281u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.SNSPistol,
			new ItemsInfo("SNS Pistol", "Карманный пистолет 0.25 калибра, обойма вмещает в себя 6 патронов.", "inv-item-SNS-Pistol", "Оружие", 339962010u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HeavyPistol,
			new ItemsInfo("Heavy Pistol", "Тяжелый пистолет, обойма вмещает в себя 18 патронов.", "inv-item-Heavy-Pistol", "Оружие", 1927398017u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.VintagePistol,
			new ItemsInfo("Vintage Pistol", "Винтажный пистолет, обойма вмещает в себя 7 патронов.", "inv-item-Vintage-Pistol", "Оружие", 3170921020u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.MarksmanPistol,
			new ItemsInfo("Marksman Pistol", "Марксманский пистолет, обойма вмещает в себя 1 патрон.", "inv-item-Marksman-Pistol", "Оружие", 4191177435u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Revolver,
			new ItemsInfo("Револьвер", "Револьвер, обойма вмещает в себя 6 патронов.", "inv-item-Heavy-Revolver", "Оружие", 914615883u, 1, new Vector3(0.0, 0.0, -0.95), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.APPistol,
			new ItemsInfo("AP Pistol", "Бронебойный пистолет, обойма вмещает в себя 18 патронов.", "inv-item-AP-Pistol", "Оружие", 905830540u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.StunGun,
			new ItemsInfo("Тазер", "Электрошоковое оружие, обойма вмещает в себя 1 заряд.", "inv-item-Stun-Gun", "Оружие ближнего боя", 1609356763u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.FlareGun,
			new ItemsInfo("Flare Gun", "Сигнальный пистолет.", "inv-item-Flare-Gun", "Оружие", 1349014803u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.DoubleAction,
			new ItemsInfo("Наградной револьвер", "Самовзводный револьвер, обойма вмещает в себя 6 патронов.", "inv-item-Double-Action-Revolver", "Оружие", NAPI.Util.GetHashKey("w_pi_wep1_gun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.PistolMk2,
			new ItemsInfo("Пистолет Mk2", "Улучшенная версия обычного пистолета, обойма вмещает в себя 12 патронов.", "inv-item-Pistol-Mk-II", "Оружие", 995074671u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.SNSPistolMk2,
			new ItemsInfo("SNSPistol Mk2", "Улучшенная версия карманного пистолета, обойма вмещает в себя 6 патронов.", "inv-item-SNS-Pistol-Mk-II", "Оружие", 4221916961u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.RevolverMk2,
			new ItemsInfo("Heavy Revolver Mk2", "Улучшенная версия стандартного револьвера, обойма вмещает в себя 6 патронов.", "inv-item-Heavy-Revolver-Mk-II", "Оружие", 4065179617u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.MicroSMG,
			new ItemsInfo("Микро ПП", "Малогабаритный пистолет - пулемёт, обойма вмещает в себя 16 патронов.", "inv-item-Micro-SMG", "Оружие", 3238253642u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 3,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.MachinePistol,
			new ItemsInfo("Machine Pistol", "Автоматический пистолет, обойма вмещает в себя 12 патронов.", "inv-item-Machine-Pistol", "Оружие", 3963421467u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SMG,
			new ItemsInfo("SMG", "Пистолет - пулемет, обойма вмещает в себя 30 патронов.", "inv-item-SMG", "Оружие", 3794909300u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.AssaultSMG,
			new ItemsInfo("Assault SMG", "Штурмовое автоматическое оружие, обойма вмещает в себя 30 патронов.", "inv-item-Assault-SMG", "Оружие", 3821393119u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CombatPDW,
			new ItemsInfo("Combat PDW", "Малогабаритная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Combat-PDW", "Оружие", 2901952492u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.MG,
			new ItemsInfo("MG", "Тяжелый пулемет, обойма вмещает в себя 54 патронов.", "inv-item-MG", "Оружие", 2238602894u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CombatMG,
			new ItemsInfo("Ручной пулемет", "Пулемёт специального назначения, обойма вмещает в себя 100 патронов.", "inv-item-Combat-MG", "Оружие", 3555572849u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.Gusenberg,
			new ItemsInfo("Gusenberg", "Пистолет - пулемет, обойма вмещает в себя 30 патронов.", "inv-item-Gusenberg-Sweeper", "Оружие", 574348740u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.MiniSMG,
			new ItemsInfo("Mini SMG", "Малогабаритный пистолет - пулемёт, обойма вмещает в себя 20 патронов.", "inv-item-Mini-SMG", "Оружие", 3322144245u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SMGMk2,
			new ItemsInfo("SMG Mk2", "Улучшенный пистолет-пулемёт, обойма вмещает в себя 30 патронов.", "inv-item-SMG-Mk-II", "Оружие", 2547423399u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CombatMGMk2,
			new ItemsInfo("Ручной пулемет Mk2", "Обновлённый единый пулемёт, вмещает в себя 100 патронов.", "inv-item-Combat-MG-Mk-II", "Оружие", 2969831089u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.AssaultRifle,
			new ItemsInfo("Assault Rifle", "Штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Assault-Rifle", "Оружие", 273925117u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CarbineRifle,
			new ItemsInfo("Carbine Rifle", "Американская полуавтоматическая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Carbine-Rifle", "Оружие", 1026431720u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.AdvancedRifle,
			new ItemsInfo("Advanced Rifle", "Усовершенствованная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Advanced-Rifle", "Оружие", 2587382322u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SpecialCarbine,
			new ItemsInfo("Special Carbine", "Штурмовая винтовка с меньшей отдачей, обойма вмещает в себя 30 патронов.", "inv-item-Special-Carbine", "Оружие", 2549323539u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.BullpupRifle,
			new ItemsInfo("Bullpup Rifle", "Китайская штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Bullpup-Rifle", "Оружие", 3006407723u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CompactRifle,
			new ItemsInfo("Compact Rifle", "Укороченная винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Compact-Rifle", "Оружие", 1931114084u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.AssaultRifleMk2,
			new ItemsInfo("Штурмовая винтовка Mk2", "Улучшенная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Assault-Rifle-Mk-II", "Оружие", 1762764713u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.CarbineRifleMk2,
			new ItemsInfo("Карабинная винтовка Mk2", "Улучшеная полуавтоматическая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-Carbine-Rifle-Mk-II", "Оружие", 1520780799u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.SpecialCarbineMk2,
			new ItemsInfo("Специальный карабин Mk2", "Улучшенная штурмовая винтовка с более коротким стволом, обойма вмещает в себя 30 патронов.", "inv-item-Special-Carbine-Mk-II", "Оружие", 2379721761u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.BullpupRifleMk2,
			new ItemsInfo("Bullpup Rifle Mk2", "Улучшеная штурмовая винтовка из Китая, обойма вмещает в себя 30 патронов.", "inv-item-Bullpup-Rifle-Mk-II", "Оружие", 1415744902u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.MilitaryRifle,
			new ItemsInfo("Военная винтовка", "Усовершенствованная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-militaryrifle", "Оружие", NAPI.Util.GetHashKey("w_ar_bullpuprifleh4"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.SniperRifle,
			new ItemsInfo("Sniper Rifle", "Снайперская винтовка, обойма вмещает в себя 10 патронов.", "inv-item-Sniper-Rifle", "Оружие", 346403307u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HeavySniper,
			new ItemsInfo("Тяжелая снайперская винтовка", "Крупнокалиберная снайперская винтовка, обойма вмещает в себя 6 патронов.", "inv-item-Heavy-Sniper", "Оружие", 3548001216u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.MarksmanRifle,
			new ItemsInfo("Marksman Rifle", "Марксманская снайперская винтовка, обойма вмещает в себя 8 патронов.", "inv-item-Marksman-Rifle", "Оружие", 2583718658u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HeavySniperMk2,
			new ItemsInfo("Тяжелая снайперская винтовка Mk2", "Улучшенная крупнокалиберная снайперская винтовка, обойма вмещает в себя 6 патронов.", "inv-item-Heavy-Sniper-Mk-II", "Оружие", 619715967u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.MarksmanRifleMk2,
			new ItemsInfo("Винтовка Marksman Mk2", "Улучшенная марксманская снайперская винтовка, обойма вмещает в себя 8 патронов.", "inv-item-Marksman-Rifle-Mk-II", "Оружие", 2436666926u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.PumpShotgun,
			new ItemsInfo("Pump Shotgun", "Тактический боевой помповый дробовик, обойма вмещает в себя 8 патронов.", "inv-item-Pump-Shotgun", "Оружие", 689760839u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SawnOffShotgun,
			new ItemsInfo("Короткий дробовик", "Обрез, обойма вмещает в себя 8 патронов.", "inv-item-Sawed-Off-Shotgun", "Оружие", 3619125910u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 3,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.BullpupShotgun,
			new ItemsInfo("Bullpup Shotgun", "Помповый дробовик, обойма вмещает в себя 14 патронов.", "inv-item-Bullpup-Shotgun", "Оружие", 2696754462u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.AssaultShotgun,
			new ItemsInfo("Штурмовой дробовик", "Штурмовой дробовик, обойма вмещает в себя 8 патронов.", "inv-item-Assault-Shotgun", "Оружие", 1255410010u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.Musket,
			new ItemsInfo("Musket", "Ручное огнестрельное оружие, обойма вмещает в себя 1 патрон.", "inv-item-Musket", "Оружие", 1652015642u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HeavyShotgun,
			new ItemsInfo("Тяжелый дробовик", "Тяжелый шестизарядный дробовик, обойма вмещает в себя 6 патронов.", "inv-item-Heavy-Shotgun", "Оружие", 3085098415u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.DoubleBarrelShotgun,
			new ItemsInfo("Double Barrel Shotgun", "Двуствольный дробовик, обойма вмещает в себя 2 патрона.", "inv-item-Double-Barrel-Shotgun", "Оружие", 222483357u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SweeperShotgun,
			new ItemsInfo("Sweeper Shotgun", "Компактный скорострельный дробовик, обойма вмещает в себя 10 патронов.", "inv-item-Sweeper-Shotgun", "Оружие", NAPI.Util.GetHashKey("w_sg_sweeper"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.PumpShotgunMk2,
			new ItemsInfo("Помповый дробовик Mk2", "Улучшенный помповый дробовик, обойма вмещает в себя 8 патронов.", "inv-item-Pump-Shotgun-Mk-II", "Оружие", 3194406291u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 5,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.RayPistol,
			new ItemsInfo("Up-n-Atomizer", "Футуристичный пистолет, по внешнему виду похож на инопланетный пистолет, не требует боеприпасов.", "inv-item-Vintage-Pistol", "Оружие", NAPI.Util.GetHashKey("w_pi_raygun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CeramicPistol,
			new ItemsInfo("Ceramic Pistol", "Керамический пистолет, обойма вмещает в себя 12 патронов.", "inv-item-Combat-Pistol", "Оружие", NAPI.Util.GetHashKey("w_pi_ceramic_pistol"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.NavyRevolver,
			new ItemsInfo("Navy Revolver", "Армейский револьвер, обойма вмещает в себя 6 патрон.", "inv-item-Heavy-Revolver-Mk-II", "Оружие", NAPI.Util.GetHashKey("w_pi_wep2_gun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.SupernaturalRevolver,
			new ItemsInfo("Кольтер", "Револьвер калибра .357 Magnum на 6 патронов. Удваивает кристаллы за существ в разломах и самостоятельное извлечение модулей из животных, поверженных этим оружием.", "inv-item-Heavy-Revolver-Mk-II", "Оружие", NAPI.Util.GetHashKey("w_pi_wep2_gun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 3,
				Height = 1,
				ConditionMax = 2000,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.RayCarbine,
			new ItemsInfo("Unholy Hellbringer", "Футуристичная плазменная винтовка, имеет необычный внешний вид.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_ar_srifle"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.GrenadeLauncher,
			new ItemsInfo("Grenade Launcher", "Легкий гранатомёт с полуавтоматическим функционалом, вмещает в себя до 10 боеприпасов.", "", "Оружие", NAPI.Util.GetHashKey("w_lr_grenadelauncher"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.RPG,
			new ItemsInfo("RPG", "Ручной противотанковый гранатомёт, вмещает в себя 1 боеприпас.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_lr_rpg"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Minigun,
			new ItemsInfo("Minigun", "6-стовольный пулемет, имеет очень высокую скорострельность, а также вмещает в себя 595 боеприпасов.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_mg_minigun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Firework,
			new ItemsInfo("Firework Launcher", "Пусковая установка для запуска фейерверков, поможет поднять настроение или устроить праздник.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_mg_minigun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Railgun,
			new ItemsInfo("Railgun", "Рельсовое тяжелое оружие, имеет большой урон, а также вмещает в себя до 20 боеприпасов.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_ar_railgun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HomingLauncher,
			new ItemsInfo("Homing Launcher", "Ракетная установка с инфракрасным наведением на цель, вмещает в себя 1 боеприпас.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_lr_homing"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.GrenadeLauncherSmoke,
			new ItemsInfo("Grenade Launcher Smoke", "Легкий гранатомёт, запускает вместо обычных гранат дымовые.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_lr_grenadelauncher"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CompactGrenadeLauncher,
			new ItemsInfo("Compact Grenade Launcher", "Компактный гранатомёт, вмещает в себя всего 1 боеприпас.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_lr_compactgl"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Widowmaker,
			new ItemsInfo("Widowmaker", "Футуристичный плазменый пулемет, вмещает в себя до 9999 боеприпасов.", "NEEDTEXT", "Оружие", NAPI.Util.GetHashKey("w_mg_sminigun"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Knife,
			new ItemsInfo("Нож", "Острый нож, которым можно порезаться.", "inv-item-Knife", "Оружие ближнего боя", 2312523967u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Nightstick,
			new ItemsInfo("Полицейская дубинка", "Нашли нарушителя порядка? Пора воспользоваться дубинкой.", "inv-item-Nightstick", "Оружие ближнего боя", 2659989060u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
			{
				Weight = 1m,
				Width = 1,
				Height = 3,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Hammer,
			new ItemsInfo("Молоток", "Молоток поможет вам в домашних делах.", "inv-item-Hammer", "Оружие ближнего боя", 64104227u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Bat,
			new ItemsInfo("Бита", "Бита отлично подходит для игры в бейсбол.", "inv-item-Baseball-Bat", "Оружие ближнего боя", 32653987u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Crowbar,
			new ItemsInfo("Лом", "Лом один из самых популярных инструментов.", "inv-item-crowbar", "Оружие ближнего боя", 1862268168u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.GolfClub,
			new ItemsInfo("Гольф клюшка", "Позволит отлично провести время на поле для гольфа.", "inv-item-Golf-Club", "Оружие ближнего боя", 3714771050u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Bottle,
			new ItemsInfo("Бутылка", "Розочка.", "inv-item-Broken-Bottle", "Оружие ближнего боя", 1150762982u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Dagger,
			new ItemsInfo("Кинжал", "Очень хорошо подходит для коллекционеров редким оружием.", "inv-item-Antique-Cavalry-Dagger", "Оружие ближнего боя", 601713565u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Hatchet,
			new ItemsInfo("Топор", "Нужно нарубить дров? Топор отличный помощник в этом.", "inv-item-Hatchet", "Оружие ближнего боя", NAPI.Util.GetHashKey("prop_w_me_hatchet"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.KnuckleDuster,
			new ItemsInfo("Кастет", "Отличный помощник в уличных боях.", "inv-item-Brass-Knuckles", "Оружие ближнего боя", 3005998612u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Machete,
			new ItemsInfo("Мачете", "Одно из самых эффективных оружий для выживания в диких джунглях. ", "inv-item-Machete", "Оружие ближнего боя", NAPI.Util.GetHashKey("w_me_machette_lr"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Flashlight,
			new ItemsInfo("Фонарик", "Яркий свет, поможет вам если вы потерялись в темном лесу.", "inv-item-Flashlight", "Оружие ближнего боя", 2278481040u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.SwitchBlade,
			new ItemsInfo("Швейцарский нож", "Складной нож, поможет вам в решении многих проблем.", "inv-item-Switchblade", "Оружие ближнего боя", 3331136096u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.PoolCue,
			new ItemsInfo("Кий", "Отлично подойдет для игры в бильярд", "inv-item-Pool-Cue", "Оружие ближнего боя", 1184113278u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.Wrench,
			new ItemsInfo("Гаечный ключ", "Гаечный ключ, самый верный помощник если что то сломалось.", "inv-item-Pipe-Wrench", "Оружие ближнего боя", 1959553115u, 1, new Vector3(0.0, 0.0, -0.985), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.BattleAxe,
			new ItemsInfo("Боевой топор", "Нужно нарубить врагов? Топор отличный помощник в этом.", "inv-item-Battle-Axe", "Оружие ближнего боя", 3406411762u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.MeleeWeapons)
		},
		{
			ItemId.PistolAmmo,
			new ItemsInfo("9x19mm", "Данные патроны отлично подойдут к вашему пистолету.", "inv-item-ammo-pistol", "Патроны", NAPI.Util.GetHashKey("tor_ammo_06_9x19mm"), 100, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
			{
				Weight = 0.005m
			}
		},
		{
			ItemId.RiflesAmmo,
			new ItemsInfo("7.62x39mm", "Данные патроны отлично подходят для штурмовых винтовок.", "inv-item-ammo-average", "Патроны", NAPI.Util.GetHashKey("tor_ammo_02_7_62x39mm"), 250, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
			{
				Weight = 0.009m
			}
		},
		{
			ItemId.ShotgunsAmmo,
			new ItemsInfo("12ga Buckshots", "Подходят для любого вида дробовиков.", "inv-item-ammo-shotgun", "Патроны", NAPI.Util.GetHashKey("tor_ammo_07_12gaBuckshots"), 50, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
			{
				Weight = 0.03m
			}
		},
		{
			ItemId.SMGAmmo,
			new ItemsInfo(".45ACP", "Отлично подойдут к вашему пистолету-пулемёту и другому малокалиберному оружию.", "inv-item-ammo-small", "Патроны", NAPI.Util.GetHashKey("tor_ammo_05_045ACP"), 300, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
			{
				Weight = 0.008m
			}
		},
		{
			ItemId.SniperAmmo,
			new ItemsInfo(".50 BMG", "Подходят для всех снайперских винтовок.", "inv-item-ammo-sniper", "Патроны", NAPI.Util.GetHashKey("tor_ammo_08_50BMG"), 48, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
			{
				Weight = 0.01m
			}
		},
		{
			ItemId.RifleAmmo556,
			new ItemsInfo("5.56x45mm", "Патроны калибра 5.56x45mm.", "inv-item-ammo-average", "Патроны", NAPI.Util.GetHashKey("tor_ammo_03_5_56x45mm"), 250, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
		},
		{
			ItemId.ShotgunAmmoRifled,
			new ItemsInfo("12ga Rifled", "Пулевые патроны для дробовиков.", "inv-item-ammo-shotgun", "Патроны", NAPI.Util.GetHashKey("tor_ammo_01_12gaRifled"), 50, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
		},
		{
			ItemId.MagnumAmmo,
			new ItemsInfo(".357 Magnum", "Патроны калибра .357 Magnum.", "inv-item-ammo-pistol", "Патроны", NAPI.Util.GetHashKey("tor_ammo_04_357Magnum"), 50, new Vector3(0.0, 0.0, -0.7), new Vector3(), newItemType.Ammo)
		},
		{
			ItemId.cArmorPiercingClip,
			new ItemsInfo("Магазин бронебойных патронов", "Переносит 20 процентных пунктов урона с брони на здоровье. Устанавливается в слот магазина.", "inv-item-Clips", "Особое", NAPI.Util.GetHashKey("w_ar_carbineriflemk2_mag_ap"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				CanUse = true,
				CanEquip = false,
				CanQuickSlot = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false,
				Width = 1,
				Height = 1
			}
		},
		{
			ItemId.Snowball,
			new ItemsInfo("Снежный шарик", "Кинь в кого-нибудь!", "inv-item-marijuana", "Особое", NAPI.Util.GetHashKey("w_ex_snowball"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Ball,
			new ItemsInfo("Мячик", "Для игр с питомцем", "inv-item-ball", "Особое", 1297482736u, 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.cVarmod,
			new ItemsInfo("Раскраска на оружие", "С помощью этого компонента можно разукрасить оружие, сделав его внешне более привлекательным.", "inv-item-Varmod", "Особое", NAPI.Util.GetHashKey("prop_paint_spray01a"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
		},
		{
			ItemId.cClip,
			new ItemsInfo("Увеличенный магазин", "Улучшенный магазин позволит расширить максимальный боезапас патронов в оружии.", "inv-item-Clips", "Особое", NAPI.Util.GetHashKey("w_ar_carbinerifle_mag2"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.cSuppressor,
			new ItemsInfo("Глушитель", "Глушитель, будучи установленным на оружие, приглушает звук выстрелов и позволяет совершать бесшумные убийства.", "inv-item-Suppressors", "Особое", NAPI.Util.GetHashKey("w_at_ar_supp"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.cScope,
			new ItemsInfo("Оптический прицел", "Прицел, будучи установленным, позволит владельцу оружия точнее выцеливать своих врагов (Используйте колёсико мыши)", "inv-item-Scopes", "Особое", NAPI.Util.GetHashKey("w_at_scope_macro"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.cMuzzlebrake,
			new ItemsInfo("Дульный тормоз на оружие", "Данный компонент уменьшает отдачу оружия.", "inv-item-Muzzle-Brakes", "Особое", NAPI.Util.GetHashKey("w_at_muzzle_1"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
		},
		{
			ItemId.cBarrel,
			new ItemsInfo("Ствол на оружие", "Улучшенный ствол на оружие позволяет увеличить точность и урон с оружия.", "inv-item-Barrels", "Особое", NAPI.Util.GetHashKey("w_at_sr_barrel_1"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
		},
		{
			ItemId.cFlashlight,
			new ItemsInfo("Фонарик", "Фонарик, установленный на оружие - отличный способ найти своих врагов в темноте. (Включается на Е)", "inv-item-Flashlights", "Особое", NAPI.Util.GetHashKey("w_at_ar_flsh"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.cGrip,
			new ItemsInfo("Рукоятка", "Улучшенная рукоять оружия обеспечивает более комфортную стрельбу.", "inv-item-Grips", "Особое", NAPI.Util.GetHashKey("w_at_ar_afgrip"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.cCamo,
			new ItemsInfo("Камуфляж для оружия", "С помощью расцветки можно разнообразить внешний вид оружия.", "inv-item-Varmod", "Особое", NAPI.Util.GetHashKey("prop_paint_spray01a"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.Modification)
		},
		{
			ItemId.HalloweenCoin,
			new ItemsInfo("Halloween 2025 Coin", "Хеллоуинская монета, за которую можно получить особые призы в дни проведения мероприятия.", "inv-item-EventCoin", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 999999, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Firework1,
			new ItemsInfo("Фейерверк обычный", "Красивый фейерверк.", "inv-item-Firework1", "Развлечение", NAPI.Util.GetHashKey("ind_prop_firework_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Firework2,
			new ItemsInfo("Фейерверк звезда", "Красивый фейерверк в виде звезды.", "inv-item-Firework2", "Развлечение", NAPI.Util.GetHashKey("ind_prop_firework_02"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Firework3,
			new ItemsInfo("Фейерверк взрывной", "Красивый фейерверк в виде взрыва.", "inv-item-Firework3", "Развлечение", NAPI.Util.GetHashKey("ind_prop_firework_03"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Firework4,
			new ItemsInfo("Фейерверк фонтан", "Красивый фейерверк в виде фонтана.", "inv-item-Firework4", "Развлечение", NAPI.Util.GetHashKey("ind_prop_firework_04"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.CarCoupon,
			new ItemsInfo("Купон на машину", "Содержит в себе автомобиль, который будет доставлен в гараж после активации.", "inv-item-car", "Купоны", 3125389411u, 1, new Vector3(0.0, 0.0, -1.0), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.MerryChristmasCoin,
			new ItemsInfo("Christmas 2021 Coin", "Рождественская монета, за которую можно получить особые призы в дни проведения мероприятия.", "inv-item-EventCoin", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 999999, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Bear,
			new ItemsInfo("Мишка", "Можно взять в руки и подарить другому игроку.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("v_ilev_mr_rasberryclean"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = false,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Note,
			new ItemsInfo("Записка", "С помощью записки можно оставить послание, передать какой-то секрет или другую важную информацию.", "inv-item-Note", "Особое", NAPI.Util.GetHashKey("p_amanda_note_01_s"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.HalloweenPhoto,
			new ItemsInfo("Снимок встречи", "Старый полароидный снимок. Используйте его, чтобы найти место со снимка в отмеченной области.", "inv-item-Note", "Особое", NAPI.Util.GetHashKey("mj_event_photo_1"), 1, new Vector3(), new Vector3(), newItemType.None)
			{
				Weight = 0.01m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.LoveNote,
			new ItemsInfo("Записка", "С помощью записки можно оставить послание.", "inv-item-Note", "Особое", NAPI.Util.GetHashKey("p_amanda_note_01_s"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Vape,
			new ItemsInfo("Вейп", "Напас сочного вейпика всегда поднимает настроение.", "inv-item-Vape", "Особое", NAPI.Util.GetHashKey("ba_prop_battle_vape_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Rose,
			new ItemsInfo("Роза", "Можно взять в руки и подарить другому игроку.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("prop_single_rose"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = false,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Barbell,
			new ItemsInfo("Гриф", "Для желающих подравнять свою эстетику.", "inv-item-barbell", "Особое", NAPI.Util.GetHashKey("prop_barbell_02"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Binoculars,
			new ItemsInfo("Бинокль", "Позволяет видеть обьекты на дальнем расстоянии.", "inv-item-binoculars", "Особое", NAPI.Util.GetHashKey("prop_binoc_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Bong,
			new ItemsInfo("Бонг", "Удобная штучка для употребления травки.", "inv-item-bong", "Особое", NAPI.Util.GetHashKey("prop_bong_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Umbrella,
			new ItemsInfo("Зонт", "Можно взять в руки.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("p_amb_brolly_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 3,
				CanUse = false,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.Camera,
			new ItemsInfo("Камера", "Свет... Камера... Мотор!", "inv-item-camera", "Особое", NAPI.Util.GetHashKey("prop_v_cam_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Microphone,
			new ItemsInfo("Микрофон", "Предмет настоящего оратора.", "inv-item-microphone", "Особое", NAPI.Util.GetHashKey("p_ing_microphonel_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Guitar,
			new ItemsInfo("Гитара", "Так и просится в руки... Сыграй что-нибудь!", "inv-item-guitar", "Особое", NAPI.Util.GetHashKey("prop_acc_guitar_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Pickaxe1,
			new ItemsInfo("Кирка", "Нужна, чтобы добывать камень.", "inv-item-pickaxe1", "Особое", NAPI.Util.GetHashKey("prop_tool_pickaxe"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Pickaxe2,
			new ItemsInfo("Усиленная кирка", "С помощью этой штуки можно мощно работать на шахте.", "inv-item-pickaxe2", "Особое", NAPI.Util.GetHashKey("prop_tool_pickaxe"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Pickaxe3,
			new ItemsInfo("Профессиональная кирка", "С помощью этой штуки можно профессионально работать на шахте.", "inv-item-pickaxe3", "Особое", NAPI.Util.GetHashKey("prop_tool_pickaxe"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Coal,
			new ItemsInfo("Ископаемый уголь", "Ископаемое из шахты.", "inv-item-coal", "Особое", NAPI.Util.GetHashKey("prop_rock_5_smash2"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Iron,
			new ItemsInfo("Железо", "Строительный ресурс.", "inv-item-iron", "Особое", NAPI.Util.GetHashKey("mj_metall_ore"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Sand,
			new ItemsInfo("Песок", "Строительный ресурс.", "inv-item-coal", "Особое", NAPI.Util.GetHashKey("prop_rock_5_smash2"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.PoliceDrone,
			new ItemsInfo("Полицейский дрон", "Беспилотный летательный аппарат с ночным видением и тепловизором (E — активировать).", "inv-item-drone-police", "Инфраструктура", NAPI.Util.GetHashKey("ch_prop_casino_drone_02a"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(0f, 0f, 0f), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.ScannerDrone,
			new ItemsInfo("Дрон-сканер", "Беспилотный аппарат с лазерным сканером (E — активировать) для обнаружения людей и животных в радиусе 100 м; метки видят члены группы в телефоне.", "inv-item-drone-scanner", "Инфраструктура", NAPI.Util.GetHashKey("xs_prop_arena_drone_02"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(0f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.KamikazeDrone,
			new ItemsInfo("Дрон-камикадзе", "Беспилотник со снарядом RPG: после 5 сек полёта столкновение вызывает взрыв (250 урона в радиусе 2 м).", "inv-item-drone-scanner", "Инфраструктура", NAPI.Util.GetHashKey("xs_prop_arena_drone_02"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(0f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Gold,
			new ItemsInfo("Золотая руда", "Ископаемое из шахты.", "inv-item-gold", "Особое", NAPI.Util.GetHashKey("mj_gold_ore"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Sulfur,
			new ItemsInfo("Серная руда", "Редкое ископаемое из шахты.", "inv-item-sulfur", "Особое", NAPI.Util.GetHashKey("prop_rock_5_smash2"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Emerald,
			new ItemsInfo("Изумруд", "Крайне редкое ископаемое из шахты.", "inv-item-emerald", "Особое", NAPI.Util.GetHashKey("prop_rock_5_smash2"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Ruby,
			new ItemsInfo("Рубин", "Очень редкое ископаемое из шахты.", "inv-item-ruby", "Особое", NAPI.Util.GetHashKey("prop_rock_5_smash2"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Radio,
			new ItemsInfo("Рация", "С помощью рации можно общаться с другими обладателями рации, или даже подслушать полицейскую или другую секретную волну.", "hud__icon-walkie-talkie", "Особое", NAPI.Util.GetHashKey("prop_cs_hand_radio"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.WorkAxe,
			new ItemsInfo("Рабочий топор", "Инструмент для работы лесорубом.", "inv-item-workaxe", "Особое", NAPI.Util.GetHashKey("prop_ld_fireaxe"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.WoodOak,
			new ItemsInfo("Дерево", "Строительный ресурс.", "inv-item-woodoak", "Особое", NAPI.Util.GetHashKey("prop_fncwood_16e"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.WoodMaple,
			new ItemsInfo("Клен", "Древесина.", "inv-item-woodmaple", "Особое", NAPI.Util.GetHashKey("prop_fncwood_16e"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.WoodPine,
			new ItemsInfo("Сосна", "Древесина.", "inv-item-woodpine", "Особое", NAPI.Util.GetHashKey("prop_fncwood_16e"), 250, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Boombox,
			new ItemsInfo("Бумбокс", "Позволяет проигрывать свою музыку для людей вокруг. Раскачай тусу!", "inv-item-boombox", "Особое", NAPI.Util.GetHashKey("prop_ghettoblast_01"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(0f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Hookah,
			new ItemsInfo("Кальян", "Можно установить на землю и покурить с друзьями.", "inv-item-medical-kit", "Особое", NAPI.Util.GetHashKey("prop_hookah"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 3,
				Height = 4,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.SummerCoin,
			new ItemsInfo("Jaguar Coin", "Монета, за которую можно получить особые призы в дни проведения мероприятия. НЕ ЯВЛЯЕТСЯ ДОНАТ ВАЛЮТОЙ!", "inv-item-EventCoin", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 999999, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.CandyCane,
			new ItemsInfo("Новогодний леденец", "Новогодний леденец, за который можно получить особые призы в дни проведения мероприятия.", "inv-item-EventCoin", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 999999, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Qr,
			new ItemsInfo("QR-код", "QR-код, содержащий в себе информацию о перенесенном заболевании и/или вакцинации. Предъявить по требованию.", "inv-item-QR", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.QrFake,
			new ItemsInfo("QR-код", "QR-код, содержащий в себе информацию о перенесенном заболевании и/или вакцинации. Предъявить по требованию.", "inv-item-QR", "Особое", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.SimCard,
			new ItemsInfo("Сим-карта", "Сим-карта с номером телефона. Её можно вставить в любой современный смартфон и пользоваться сотовой сетью: писать смс, звонить и многое другое.", "inv-item-SimCard", "Особое", NAPI.Util.GetHashKey("mj_qnx_simcard"), 1, new Vector3(0.0, 0.0, -0.92), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.VehicleNumber,
			new ItemsInfo("Номер на автомобиль", "Номерной знак транспортного средства. Можно установить на свою машину, продать или подарить кому-нибудь!", "inv-item-SimCard", "Особое", NAPI.Util.GetHashKey("p_num_plate_02"), 1, new Vector3(0.0, 0.0, -0.935), new Vector3(-90f, 0f, 90f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Bint,
			new ItemsInfo("Бинт", "Бинт, восстанавливает 40% здоровья. Можно использовать раз в 3 минуты. ", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bandage_shell"), 10, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Cocaine,
			new ItemsInfo("Белый порошок", "Волшебный порошочек накладывает эффект наркотического опьянения.", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bkr_prop_coke_powder_02"), 10, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Rub100,
			new ItemsInfo("100 рублей", "Этот предмет ты можешь обменять на реальные деньги у Руководителя проекта! ", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bkr_prop_money_wrapped_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Rub200,
			new ItemsInfo("200 рублей", "Этот предмет ты можешь обменять на реальные деньги у Руководителя проекта! ", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bkr_prop_money_wrapped_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Rub500,
			new ItemsInfo("500 рублей", "Этот предмет ты можешь обменять на реальные деньги у Руководителя проекта! ", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bkr_prop_money_wrapped_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Rub1000,
			new ItemsInfo("1000 рублей", "Этот предмет ты можешь обменять на реальные деньги у Руководителя проекта!", "inv-item-SimCard", "Остальное", NAPI.Util.GetHashKey("bkr_prop_money_wrapped_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Epinephrine,
			new ItemsInfo("Эпинефрин", "Стимулятор для реанимации.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("adrenalin_shell"), 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = true,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.AppleCoin,
			new ItemsInfo("Apple Coin", "Летняя монета, которую можно получить в дни проведения мероприятия. F за Apple Pay.", "inv-item-medical-kit", "Остальное", NAPI.Util.GetHashKey("ch_prop_arcade_fortune_coin_01a"), 999, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Spank,
			new ItemsInfo("SPANK", "Капсула с неизвестным веществом. Восстанавливает 75 HP и даёт сопротивление урону.", "inv-item-medical-kit", "Наркотик", NAPI.Util.GetHashKey("p_syringe_01_s"), 15, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.Eat)
		},
		{
			ItemId.Fire,
			new ItemsInfo("Костер", "Подойдет для вечерних посиделок, не обожгитесь!", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_fire"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Matras,
			new ItemsInfo("Надувной матрас", "Для пляжного отдыха и чтобы не утонуть", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_lilo_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Tent,
			new ItemsInfo("Палатка", "Для кемпинга, пикника и бурной ночи", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_skid_tent_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Lezhak,
			new ItemsInfo("Лежак", "Для пляжного отдыха, можно лечь и думать о светлом будущем", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_patio_lounger_3"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Towel,
			new ItemsInfo("Свернутое полотенце", "Для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_towel_04"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flag,
			new ItemsInfo("Флаг", "Российский флаг, не забудьте приобрести флагшток", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_us_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Barrell,
			new ItemsInfo("Бочка", "Подойдет для различных нужд", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_wooden_barrel"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Surf,
			new ItemsInfo("Доска для сёрфа", "Для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_surf_board_03"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Vedro,
			new ItemsInfo("Ведро", "Такое же большое, как киска твоей бывшей, подойдет для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_buck_spade_03"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagstok,
			new ItemsInfo("Флаг Sprunk с флагштоком", "Флагшток с прикрепленным большим флагом Sprunk", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("stt_prop_flagpole_1b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Tenttwo,
			new ItemsInfo("Палатка", "Для кемпинга, пикника и бурной ночи", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_skid_tent_01b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Polotence,
			new ItemsInfo("Пляжное полотенце", "Для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("p_cs_beachtowel_01_s"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Beachbag,
			new ItemsInfo("Пляжная сумка", "Для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_bag_03"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Zontik,
			new ItemsInfo("Зонтик", "Защитит от солнца и подойдет для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_parasol_04"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Zontiktwo,
			new ItemsInfo("Зонтик", "Защитит от солнца и подойдет для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_parasol_02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Zontikthree,
			new ItemsInfo("Зонтик", "Защитит от солнца и подойдет для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_parasol_04c"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Closedzontik,
			new ItemsInfo("Закрытый зонтик", "Не защитит от солнца, но подойдет для пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_parasol_04e"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Vball,
			new ItemsInfo("Воллейбольный мяч", "Для веселых игр и пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beach_volball01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Bball,
			new ItemsInfo("Пляжный мяч", "Для веселых игр и пляжного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beachball_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Boomboxxx,
			new ItemsInfo("Бумбокс", "Подойдет для посиделок с друзьями", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_boombox_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Table,
			new ItemsInfo("Стол", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("bkr_prop_coke_table01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Tabletwo,
			new ItemsInfo("Стол", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_ld_farm_table02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Tablethree,
			new ItemsInfo("Стол", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_proxy_chateau_table"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Tablefour,
			new ItemsInfo("Стол", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_table_03b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Chair,
			new ItemsInfo("Стул", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("hei_prop_hei_skid_chair"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Chairtwo,
			new ItemsInfo("Стул", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_chair_01b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Chaierthree,
			new ItemsInfo("Стул", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_direct_chair_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Chaierfour,
			new ItemsInfo("Стул", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_table_03_chr"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Chairtable,
			new ItemsInfo("Стол и стул", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_picnictable_01_lod"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Korzina,
			new ItemsInfo("Корзина", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_fruit_basket"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Light,
			new ItemsInfo("Освещение", "Освещение, которое пригодится в темное время суток", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_worklight_03b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Alco,
			new ItemsInfo("Бутылка бренди", "Дорогая бутылка бренди для веселья и хорошей ночи с девушкой или парнем", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_bottle_brandy"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Alcotwo,
			new ItemsInfo("Бутылка коньяка", "Дорогая бутылка коньяка для веселья и хорошей ночи с девушкой или парнем", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_bottle_cognac"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Alcothree,
			new ItemsInfo("Бутылка текилы", "Дорогая бутылка текилкы для веселья и хорошей ночи с девушкой или парнем", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_tequila_bottle"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Alcofour,
			new ItemsInfo("Бутылка пива", "Дешевое пиво, подойдет для посиделок с друзьями на природе", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_beer_am"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Cocktail,
			new ItemsInfo("Коктейль", "Смесь цитрусовых фруктов и алкоголя, идеально подойдет для твоей девушки", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_cocktail"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Cocktailtwo,
			new ItemsInfo("Коктейль", "Смесь цитрусовых фруктов и алкоголя, идеально подойдет для твоей девушки", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_cocktail_glass"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Fruit,
			new ItemsInfo("Тарелка с фруктами", "Вкусная и ароматная тарелка с фруктами", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("ex_mp_h_acc_fruitbowl_02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Fruittwo,
			new ItemsInfo("Тарелка с фруктами", "Вкусная и ароматная тарелка с фруктами", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_bar_fruit"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Packet,
			new ItemsInfo("Пакет", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_paper_bag_small"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Buter,
			new ItemsInfo("Бутерброд", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_food_bs_burg3"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Patatoes,
			new ItemsInfo("Картошка фри", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_food_bs_chips"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Coffee,
			new ItemsInfo("Горячий кофе", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_food_bs_coffee"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Podnosfood,
			new ItemsInfo("Поднос с едой", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_food_bs_tray_02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Bbqtwo,
			new ItemsInfo("Барбекю", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_bbq_4_l1"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Bbq,
			new ItemsInfo("Большое барбекю", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_bbq_5"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flowerrr,
			new ItemsInfo("Букет цветов", "Красивый букет с разноцветными цветами, который понравится вашей даме", "prop_snow_flower_02", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_snow_flower_02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Vaza,
			new ItemsInfo("Ваза с цветами", "Ваза с красивыми белыми цветами, которая понравится вашей даме", "vw_prop_flowers_vase_01a", "Размещаемые предметы", NAPI.Util.GetHashKey("vw_prop_flowers_vase_01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagwtokk,
			new ItemsInfo("Флагшток", "Подойдет для пикника или обычного отдыха", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_flagpole_2a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagau,
			new ItemsInfo("Флаг Австралии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_australia", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_australia"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagbr,
			new ItemsInfo("Флаг Бразилии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_brazil", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_brazil"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagch,
			new ItemsInfo("Флаг Китая", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_china", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_china"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagcz,
			new ItemsInfo("Флаг Чехии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_czechrep", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_czechrep"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flageng,
			new ItemsInfo("Флаг Англии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_england", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_england"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flageu,
			new ItemsInfo("Флаг Евросоюза", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_eu_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_eu_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagfin,
			new ItemsInfo("Флаг Финляндии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_finland", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_finland"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagfr,
			new ItemsInfo("Флаг Франции", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_france", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_france"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagger,
			new ItemsInfo("Флаг Германии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_german_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_german_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagire,
			new ItemsInfo("Флаг Ирландии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_ireland", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_ireland"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagisr,
			new ItemsInfo("Флаг Израиля", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_israel", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_israel"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagit,
			new ItemsInfo("Флаг Италии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_italy", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_italy"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagjam,
			new ItemsInfo("Флаг Ямайки", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_jamaica", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_jamaica"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagjap,
			new ItemsInfo("Флаг Японии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_japan_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_japan_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagmex,
			new ItemsInfo("Флаг Мексики", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_mexico_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_mexico_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagnet,
			new ItemsInfo("Флаг Нидерландов", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_netherlands", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_netherlands"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagnig,
			new ItemsInfo("Флаг Нигерии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_nigeria", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_nigeria"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagnorw,
			new ItemsInfo("Флаг Норвегии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_norway", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_norway"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagpol,
			new ItemsInfo("Флаг Польши", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_poland", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_poland"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagrus,
			new ItemsInfo("Флаг России", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_russia_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_russia_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagbel,
			new ItemsInfo("Флаг Бельгии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_belgium", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_belgium"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagscot,
			new ItemsInfo("Флаг Шотландии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_scotland_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_scotland_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagscr,
			new ItemsInfo("Флаг Скрипт", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_script", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_script"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagslov,
			new ItemsInfo("Флаг Словакии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_slovakia", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_slovakia"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagslovak,
			new ItemsInfo("Флаг Словении", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_slovenia", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_slovenia"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagsou,
			new ItemsInfo("Флаг Кореи", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_southkorea", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_southkorea"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagspain,
			new ItemsInfo("Флаг Испании", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_spain", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_spain"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagswede,
			new ItemsInfo("Флаг Швеции", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_sweden", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_sweden"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagswitz,
			new ItemsInfo("Флаг Швейцарии", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_switzerland", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_switzerland"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagturk,
			new ItemsInfo("Флаг Турции", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_turkey", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_turkey"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flaguk,
			new ItemsInfo("Флаг Великобритании", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_uk_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_uk_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagus,
			new ItemsInfo("Флаг Америки", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_us_yt", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_us_yt"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Flagwales,
			new ItemsInfo("Флаг Уэльса", "Флаг среднего размера, для крепления необходим флагшток", "apa_prop_flag_wales", "Размещаемые предметы", NAPI.Util.GetHashKey("apa_prop_flag_wales"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Konus,
			new ItemsInfo("Конус", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_byard_net02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Konuss,
			new ItemsInfo("Светящийся конус", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_air_conelight"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Otboynik1,
			new ItemsInfo("Отбойник", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_barrier_wat_03a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Otboynik2,
			new ItemsInfo("Отбойник", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_barrier_wat_03b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Dontcross,
			new ItemsInfo("Перекрытие", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_barrier_work05"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Stop,
			new ItemsInfo("Знак STOP", "Подойдет для ПДД", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_sign_road_01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.NetProezda,
			new ItemsInfo("Знак НЕТ ПРОЕЗДА", "Подойдет для ПДД", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_sign_road_03a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Zabor1,
			new ItemsInfo("Большой забор", "Подойдет для пикника", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("xm_prop_base_fence_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Kpp,
			new ItemsInfo("КПП", "Подойдет в качестве установки блок-поста", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_air_sechut_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Zabor2,
			new ItemsInfo("Маленький забор", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("xm_prop_base_fence_02"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Airlight,
			new ItemsInfo("Ночной свет", "Подойдет в качестве ограждения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_air_lights_02b"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Camera1,
			new ItemsInfo("Камера видеонаблюдения", "Подойдет для наблюдения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_cctv_cam_05a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.Camera2,
			new ItemsInfo("Камера видеонаблюдения", "Подойдет для наблюдения", "placingprop", "Размещаемые предметы", NAPI.Util.GetHashKey("prop_snow_cam_03a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.SteelMultitool,
			new ItemsInfo("Стальной мультитул", "Инструмент для взлома КПП Форт-Занкудо. Прочность 0–100%.", "inv-item-Pipe-Wrench", "Инструмент", NAPI.Util.GetHashKey("gr_prop_gr_pliers_01"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.WireCutters,
			new ItemsInfo("Кусачки", "Позволяют перерезать провода небольшого диаметра. Прочность 0–100%. Отличный инструмент для обесточивания городских камер и отключения сигнализации в доме.", "inv-item-Pipe-Wrench", "Инструмент", NAPI.Util.GetHashKey("gr_prop_gr_pliers_01"), 1, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.ScrewdriverSet,
			new ItemsInfo("Набор отверток", "В комплект входит до пяти отвёрток для закручивания и выкручивания винтов, шурупов и других резьбовых соединений.", "inv-item-modifications", "Инструмент", NAPI.Util.GetHashKey("gr_prop_gr_sdriver_01"), 5, new Vector3(0.0, 0.0, -0.98), new Vector3(), newItemType.None)
		},
		{
			ItemId.CctvSpeedCamera,
			new ItemsInfo("Камера контроля скорости", "Автоматически фиксирует превышение скорости и считывает номера проезжающих машин. Может управляться вручную, что позволяет операторам контролировать процесс наблюдения.", "inv-item-camera", "Инструменты", NAPI.Util.GetHashKey("ch_prop_ch_cctv_cam_01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.CctvDamaged,
			new ItemsInfo("Повреждённая камера", "Несмотря на полученные повреждения, остаётся ценным предметом для восстановления или повторного использования компонентов.", "inv-item-camera", "Инструменты", NAPI.Util.GetHashKey("ch_prop_ch_cctv_cam_01a"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
		},
		{
			ItemId.TacticalRifle,
			new ItemsInfo("Тактическая винтовка", "Усовершенствованная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-militaryrifle", "Оружие", NAPI.Util.GetHashKey("w_ar_carbinerifle_reh"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.PrecisionRifle,
			new ItemsInfo("Precision Rifle", "Усовершенствованная снайперская  винтовка, обойма вмещает в себя 6 патронов.", "inv-item-militaryrifle", "Оружие", NAPI.Util.GetHashKey("w_sr_precisionrifle_reh"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.CombatShotgun,
			new ItemsInfo("Combat Shotgun", "Усовершенствованный  дробовик, обойма вмещает в себя 10 патронов.", "inv-item-militaryrifle", "Оружие", NAPI.Util.GetHashKey("w_sg_pumpshotgunh4"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.HeavyRifle,
			new ItemsInfo("Тяжёлая винтовка", "Усовершенствованная штурмовая винтовка, обойма вмещает в себя 30 патронов.", "inv-item-militaryrifle", "Оружие", NAPI.Util.GetHashKey("w_ar_heavyrifleh"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
			{
				Weight = 1m,
				Width = 4,
				Height = 2,
				CanUse = true,
				CanQuickSlot = true,
				CanEquip = true,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = true
			}
		},
		{
			ItemId.NeonStick,
			new ItemsInfo("Неоновые палочки", "Палочки красного цвета, которые можно держать в руках.", "inv-item-Assault-Rifle", "Особое", 3455618605u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.GlowStick,
			new ItemsInfo("Светящиеся палочки", "Красивые светящиеся палочки, которые можно держать в руках.", "inv-item-Assault-Rifle", "Особое", NAPI.Util.GetHashKey("ba_prop_battle_glowstick_01"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
			{
				CanQuickSlot = true,
				CanEquip = true
			}
		},
		{
			ItemId.Giftcoin,
			new ItemsInfo("Подарок", "Коробка с подарком, которую запрятал для тебя Санта!", "inv-item-Assault-Rifle", "Особое", NAPI.Util.GetHashKey(""), 3000, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.CombatRifle,
			new ItemsInfo("Combat Rifle", "Сносящая все на своем пути винтовка", "inv-item-Carbine-Rifle", "Оружие", 2379721761u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.defibrillator,
			new ItemsInfo("Дефибриллятор", "Прибор для реанимации. Требуется эпинефрин.", "inv-item-defik", "Медицина", NAPI.Util.GetHashKey("prop_ecg_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.self_reanimation,
			new ItemsInfo("Набор самореанимации", "Набор для самостоятельной реанимации.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("v_ret_ta_firstaid"), 3, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.ImprovedHealthKit,
			new ItemsInfo("Улучшенная аптечка", "Улучшенный набор для оказания первой помощи.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("prop_stat_pack_01"), 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanMedicalBag = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.LargeHealthKit,
			new ItemsInfo("Большая аптечка", "Большой набор перевязочных материалов.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("v_ret_ta_firstaid"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.AntiqueHealthKit,
			new ItemsInfo("Старинная Аптечка", "Старинный набор перевязочных материалов.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("hei_prop_heist_deposit_box"), 10, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = true,
				CanQuickSlot = false,
				CanMedicalBag = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.CodeineTablets,
			new ItemsInfo("Кодеиновые таблетки", "Обезболивающее средство для лечения другого игрока.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("bkr_prop_coke_painkiller_01a"), 24, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 1,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = true,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.ExpiredEpinephrine,
			new ItemsInfo("Просроченный эпинефрин", "Просроченный стимулятор для реанимации.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("mj_qnx_old_enject"), 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = true,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.ImprovedEpinephrine,
			new ItemsInfo("Улучшенный эпинефрин", "Улучшенный стимулятор для реанимации.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("adrenalin_shell"), 5, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanMedicalBag = true,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.ExpiredDefibrillator,
			new ItemsInfo("Списанный дефибриллятор", "Списанный прибор для реанимации. Требуется эпинефрин.", "inv-item-defik", "Медицина", NAPI.Util.GetHashKey("mj_qnx_old_defib"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanEquip = false,
				CanConfiscate = true,
				CanMedicalBag = false,
				DropOnDeath = false,
				DropOnLogout = false,
				RemoveOnDemorgan = false
			}
		},
		{
			ItemId.DefibrillatorMk2,
			new ItemsInfo("Дефибриллятор Mk2", "Улучшенный прибор для реанимации. Требуется эпинефрин.", "inv-item-defik", "Медицина", NAPI.Util.GetHashKey("prop_ecg_01"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.RecoveryCapsules,
			new ItemsInfo("Капсулы восстановления", "Капсулы для постепенного восстановления здоровья.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("prop_cs_pills"), 20, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 1,
				CanUse = true,
				CanQuickSlot = true,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.HealingStimulator,
			new ItemsInfo("Стимулятор лечения", "Средство для усиления лечения.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("p_syringe_01_s"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 1,
				Height = 2,
				CanUse = true,
				CanQuickSlot = false,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.MedicalBag,
			new ItemsInfo("Медицинская сумка", "Сумка для хранения и быстрого применения медикаментов.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("v_ret_ps_toiletbag"), 1, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.ImprovedSelfReanimation,
			new ItemsInfo("Улучшенный набор самореанимации", "Улучшенный набор для самостоятельной реанимации.", "inv-item-medical-kit", "Медицина", NAPI.Util.GetHashKey("v_ret_ta_firstaid"), 3, new Vector3(0.0, 0.0, -0.9), new Vector3(), newItemType.None)
			{
				Weight = 1m,
				Width = 2,
				Height = 2,
				CanUse = false,
				CanQuickSlot = false,
				CanMedicalBag = false,
				CanConfiscate = false,
				DropOnDeath = false,
				DropOnLogout = false
			}
		},
		{
			ItemId.shaver,
			new ItemsInfo("Машинка для бритья", "Позволяет побрить человека (необходима маска) Можно купить на рынке", "inv-item-shaver", "Особое", NAPI.Util.GetHashKey("v_serv_bs_clippers"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Glock,
			new ItemsInfo("Banana Glock", "Банана Глок топ", "inv-item-Carbine-Rifle", "Оружие", 651271362u, 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.Weapons)
		},
		{
			ItemId.Rod,
			new ItemsInfo("Удочка", "Можно ловить рыбу", "inv-item-rod", "Остальное", NAPI.Util.GetHashKey("prop_fishing_rod_01"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.RodUpgraded,
			new ItemsInfo("Улучшенная удочка", "Можно ловить рыбу", "inv-item-rod", "Остальное", NAPI.Util.GetHashKey("maj_fish_rod_2"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.RodMk2,
			new ItemsInfo("Удочка MK2", "Можно ловить рыбу", "inv-item-rod", "Остальное", NAPI.Util.GetHashKey("prop_fishing_rod_02"), 1, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Bait,
			new ItemsInfo("Наживка", "С помощью ее можно ловить рыбу", "inv-item-bait", "Остальное", NAPI.Util.GetHashKey("prop_drug_package_02"), 100, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Sterlad,
			new ItemsInfo("Стерлядь", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("ribka_tor2"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Losos,
			new ItemsInfo("Лосось", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Osetr,
			new ItemsInfo("Осетр", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.BlackAmur,
			new ItemsInfo("Черный амур", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Skat,
			new ItemsInfo("Скат", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Tunec,
			new ItemsInfo("Тунец", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("ribka_tor2"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Malma,
			new ItemsInfo("Мальма", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		},
		{
			ItemId.Fugu,
			new ItemsInfo("Фугу", "Рыба", "inv-item-fish", "Остальное", NAPI.Util.GetHashKey("prop_starfish_01"), 50, new Vector3(0.0, 0.0, -0.99), new Vector3(90f, 0f, 0f), newItemType.None)
		}
	};

	public static ItemId[] StrongWeapons = new ItemId[21]
	{
		ItemId.DoubleAction,
		ItemId.PistolMk2,
		ItemId.SNSPistolMk2,
		ItemId.RevolverMk2,
		ItemId.SMGMk2,
		ItemId.CombatMGMk2,
		ItemId.AssaultRifleMk2,
		ItemId.CarbineRifleMk2,
		ItemId.SpecialCarbineMk2,
		ItemId.BullpupRifleMk2,
		ItemId.MilitaryRifle,
		ItemId.HeavySniperMk2,
		ItemId.MarksmanRifleMk2,
		ItemId.PumpShotgunMk2,
		ItemId.CeramicPistol,
		ItemId.NavyRevolver,
		ItemId.SupernaturalRevolver,
		ItemId.TacticalRifle,
		ItemId.PrecisionRifle,
		ItemId.CombatShotgun,
		ItemId.HeavyRifle
	};

	public static ItemId[] HeavyWeapons = new ItemId[13]
	{
		ItemId.RayPistol,
		ItemId.RayCarbine,
		ItemId.GrenadeLauncher,
		ItemId.RPG,
		ItemId.Minigun,
		ItemId.Firework,
		ItemId.Railgun,
		ItemId.HomingLauncher,
		ItemId.GrenadeLauncherSmoke,
		ItemId.CompactGrenadeLauncher,
		ItemId.Widowmaker,
		ItemId.Glock,
		ItemId.CombatRifle
	};

	private const int OtherPayloadCacheLimit = 2048;

	private static readonly ConcurrentDictionary<string, (long Revision, string Json, int MaxSlots)> OtherPayloadCache = new ConcurrentDictionary<string, (long, string, int)>(StringComparer.Ordinal);

	private const int OwnPayloadCacheLimit = 2048;

	private static readonly ConcurrentDictionary<string, (long Revision, string Json)> OwnPayloadCache = new ConcurrentDictionary<string, (long, string)>(StringComparer.Ordinal);

	private static readonly IReadOnlyDictionary<string, string> InventoryLocation = new Dictionary<string, string>
	{
		{ "accessories", "char" },
		{ "inventory", "char" },
		{ "fastSlots", "char" },
		{ "trade", "char" },
		{ "with_trade", "char" }
	};

	private static readonly HashSet<int> ProtectedCosmeticMaskIds = new HashSet<int>
	{
		125, 127, 196, 197, 204, 182, 183, 190, 210, 209,
		224, 223, 225, 228, 229, 230, 235, 236, 237, 238,
		239, 227, 232, 240, 241, 242, 233, 231, 215, 216,
		217, 243, 244, 212
	};

	public static IReadOnlyDictionary<string, int> InventoryMaxSlots = new Dictionary<string, int>
	{
		{ "accessories", 15 },
		{ "inventory", 35 },
		{ "carry", 1 },
		{ "backpack", 21 },
		{ "fastSlots", 5 },
		{ "trade", 8 },
		{ "vehicle", 70 },
		{ "CarKey", 38 },
		{ "Fraction", 300 },
		{ "Organization", 300 },
		{ "furniture", 25 },
		{ "tent", 16 },
		{ "Tayniki", 50 },
		{ "helicrash", 12 },
		{ "airdrop", 10 },
		{ "matwar", 10 },
		{
			"marketStorage",
			NeptuneEvo.Businesses.MarketPlace.Manager.Config.MaxSlotsInStorage
		}
	};

	public const int MaxSlotsInventory = 35;

	private static readonly IReadOnlyDictionary<ItemId, FireworkData> FireworkTypeData = new Dictionary<ItemId, FireworkData>
	{
		{
			ItemId.Firework4,
			new FireworkData("scr_indep_firework_fountain", "PLACE_FIREWORK_4_CONE", 7500)
		},
		{
			ItemId.Firework3,
			new FireworkData("scr_indep_firework_shotburst", "PLACE_FIREWORK_3_BOX", 5000)
		},
		{
			ItemId.Firework2,
			new FireworkData("scr_indep_firework_starburst", "PLACE_FIREWORK_2_CYLINDER", 5500)
		},
		{
			ItemId.Firework1,
			new FireworkData("scr_indep_firework_trailburst", "PLACE_FIREWORK_1_ROCKET", 3200)
		}
	};

	private static ItemId[] ItemsToMy = new ItemId[96]
	{
		ItemId.Hookah,
		ItemId.Fire,
		ItemId.Matras,
		ItemId.Tent,
		ItemId.Lezhak,
		ItemId.Towel,
		ItemId.Flag,
		ItemId.Barrell,
		ItemId.Surf,
		ItemId.Vedro,
		ItemId.Flagstok,
		ItemId.Tenttwo,
		ItemId.Polotence,
		ItemId.Beachbag,
		ItemId.Zontik,
		ItemId.Zontiktwo,
		ItemId.Zontikthree,
		ItemId.Closedzontik,
		ItemId.Vball,
		ItemId.Bball,
		ItemId.Boomboxxx,
		ItemId.Table,
		ItemId.Tabletwo,
		ItemId.Tablethree,
		ItemId.Tablefour,
		ItemId.Chair,
		ItemId.Chairtwo,
		ItemId.Chaierthree,
		ItemId.Chaierfour,
		ItemId.Chairtable,
		ItemId.Korzina,
		ItemId.Light,
		ItemId.Alco,
		ItemId.Alcotwo,
		ItemId.Alcothree,
		ItemId.Alcofour,
		ItemId.Cocktail,
		ItemId.Cocktailtwo,
		ItemId.Fruit,
		ItemId.Fruittwo,
		ItemId.Packet,
		ItemId.Buter,
		ItemId.Patatoes,
		ItemId.Coffee,
		ItemId.Podnosfood,
		ItemId.Bbqtwo,
		ItemId.Bbq,
		ItemId.Vaza,
		ItemId.Flagwtokk,
		ItemId.Flagau,
		ItemId.Flagbr,
		ItemId.Flagch,
		ItemId.Flagcz,
		ItemId.Flageng,
		ItemId.Flageu,
		ItemId.Flagfin,
		ItemId.Flagfr,
		ItemId.Flagger,
		ItemId.Flagire,
		ItemId.Flagisr,
		ItemId.Flagit,
		ItemId.Flagjam,
		ItemId.Flagjap,
		ItemId.Flagmex,
		ItemId.Flagnet,
		ItemId.Flagnig,
		ItemId.Flagnorw,
		ItemId.Flagpol,
		ItemId.Flagrus,
		ItemId.Flagbel,
		ItemId.Flagscot,
		ItemId.Flagscr,
		ItemId.Flagslov,
		ItemId.Flagslovak,
		ItemId.Flagsou,
		ItemId.Flagspain,
		ItemId.Flagswede,
		ItemId.Flagswitz,
		ItemId.Flagturk,
		ItemId.Flaguk,
		ItemId.Flagus,
		ItemId.Flagwales,
		ItemId.Flowerrr,
		ItemId.Konus,
		ItemId.Konuss,
		ItemId.Otboynik1,
		ItemId.Otboynik2,
		ItemId.Dontcross,
		ItemId.Stop,
		ItemId.NetProezda,
		ItemId.Kpp,
		ItemId.Zabor1,
		ItemId.Zabor2,
		ItemId.Airlight,
		ItemId.Camera1,
		ItemId.Camera2
	};

	private static readonly RandomNumberGenerator _secureRandom = RandomNumberGenerator.Create();

	private static List<float> SappeCoef = new List<float> { 1.1f, 1.2f, 1.4f, 1.6f, 2f, 2.5f, 3f };

	private static object GetInventoryLock(string locationName)
	{
		return _inventoryLocks.GetOrAdd(locationName, (string _) => new object());
	}

	private static bool IsRageMainThread()
	{
		return Trigger.IsOnMainThread;
	}

	private static int ClothesAddCount(ItemId itemId, int count)
	{
		if (count > 0)
		{
			return count;
		}
		if (ItemsInfo.TryGetValue(itemId, out ItemsInfo value) && value.functionType == newItemType.Clothes)
		{
			return 1;
		}
		return 0;
	}

	private static void DeferOffMain(Func<Task> work, string tag)
	{
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			try
			{
				await work().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"{tag} Main-defer Exception: {arg}");
			}
		}, null, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "DeferOffMain", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 105) == TaskQueueAdmitResult.Rejected)
		{
			Log.Write(tag + " DeferOffMain rejected", nLog.Type.Warn);
		}
	}

	private static Task<bool> TryAllowEquipBodyArmorAsync(ExtPlayer player, bool notify = true)
	{
		if (IsRageMainThread())
		{
			return Task.FromResult(BodyArmorCatalog.TryAllowEquipBodyArmor(player, notify));
		}
		return Trigger.RunOnMainThreadAsync(() => BodyArmorCatalog.TryAllowEquipBodyArmor(player, notify), "TryAllowEquipBodyArmorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 124);
	}

	private static Task<bool> TryIsTrunkDoorOpenAsync(ExtVehicle? vehicle)
	{
		if (vehicle == null)
		{
			return Task.FromResult(result: false);
		}
		if (IsRageMainThread())
		{
			return Task.FromResult(VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorOpen);
		}
		return Trigger.RunOnMainThreadAsync(() => VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorOpen, "TryIsTrunkDoorOpenAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 133);
	}

	internal static void RunWithInventoryLock(string? locationName, Action action)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			action();
			return;
		}
		lock (GetInventoryLock(locationName ?? ""))
		{
			action();
		}
	}

	internal static void RunWithInventoryLocks(string locationNameA, string? locationNameB, Action action)
	{
		if (string.IsNullOrEmpty(locationNameA) && string.IsNullOrEmpty(locationNameB))
		{
			action();
			return;
		}
		if (string.IsNullOrEmpty(locationNameA) || string.IsNullOrEmpty(locationNameB) || string.Equals(locationNameA, locationNameB, StringComparison.Ordinal))
		{
			RunWithInventoryLock(locationNameA ?? locationNameB, action);
			return;
		}
		string? obj = ((string.CompareOrdinal(locationNameA, locationNameB) <= 0) ? locationNameA : locationNameB);
		string locationName = ((obj == locationNameA) ? locationNameB : locationNameA);
		lock (GetInventoryLock(obj))
		{
			lock (GetInventoryLock(locationName))
			{
				action();
			}
		}
	}

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		string value = $"{playerId}|";
		foreach (string key in _lastUpdateSlotJson.Keys)
		{
			if (key != null && key.StartsWith(value, StringComparison.Ordinal))
			{
				_lastUpdateSlotJson.TryRemove(key, out string _);
			}
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void onPlayerDeathHandler(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			RouletteClose(player);
			ChangeAutoNumberClear(player);
			SessionData sessionData = player.GetSessionData();
			if ((sessionData == null || (sessionData.InAirsoftLobby < 0 && !Airsoft.ShouldSuppressWorldDeath(player))) && (sessionData?.DeathData == null || (!sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)))
			{
				NeptuneEvo.Chars.WeaponAttachments.Controller.ClearAll(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex.ToString());
		}
	}

	public static TradeCharacterResponse TradeCharacter(ExtPlayer player, ExtPlayer target, string type)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return TradeCharacterResponse.Error;
			}
			if (player.GetCharacterData() == null)
			{
				return TradeCharacterResponse.Error;
			}
			if (type == "business" && BusinessManager.GetOwnedBusinessCount(player) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
				return TradeCharacterResponse.Error;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return TradeCharacterResponse.Error;
			}
			if (target.GetCharacterData() == null)
			{
				return TradeCharacterResponse.Error;
			}
			if (type == "business" && BusinessManager.GetOwnedBusinessCount(target) == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHaveNoBusiness), 3000);
				return TradeCharacterResponse.Error;
			}
			if (sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null)
			{
				return TradeCharacterResponse.ErrorTrade;
			}
			if (TradeGet(player) || TradeGet(target))
			{
				return TradeCharacterResponse.ErrorTrade;
			}
			if (Main.IHaveDemorgan(player, withsmg: true))
			{
				return TradeCharacterResponse.Error;
			}
			sessionData.TradePropertyData = new TradePropertyData(target, DateTime.Now.AddSeconds(10.0));
			sessionData2.TradePropertyData = new TradePropertyData(player, DateTime.Now.AddSeconds(10.0));
			return TradeCharacterResponse.Fine;
		}
		catch (Exception ex)
		{
			Log.Write("TradeCharacter Exception: " + ex.ToString());
			return TradeCharacterResponse.Error;
		}
	}

	public static void TradeClear(ExtPlayer player, bool message = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			TradePropertyData tradePropertyData = sessionData.TradePropertyData;
			if (tradePropertyData == null)
			{
				return;
			}
			ExtPlayer player2 = tradePropertyData.Player;
			if (player2 == null)
			{
				return;
			}
			SessionData sessionData2 = player2.GetSessionData();
			if (sessionData2 != null && sessionData2.TradePropertyData != null)
			{
				if (message)
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancel), 3000);
				}
				sessionData2.TradePropertyData = null;
			}
			tradePropertyData = null;
		}
		catch (Exception ex)
		{
			Log.Write("TradeClear Exception: " + ex.ToString());
		}
	}

	public static bool TradeGet(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return true;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return true;
			}
			if (sessionData.TradePropertyData != null)
			{
				TradePropertyData tradePropertyData = sessionData.TradePropertyData;
				if (tradePropertyData == null)
				{
					return false;
				}
				ExtPlayer player2 = tradePropertyData.Player;
				if (player2 == null)
				{
					return false;
				}
				SessionData sessionData2 = player2.GetSessionData();
				if (sessionData2 == null || player.Position.DistanceTo(player2.Position) > 2f || DateTime.Now >= tradePropertyData.Time)
				{
					if (sessionData2 != null && sessionData2.TradePropertyData != null)
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancel), 3000);
						sessionData2.TradePropertyData = null;
					}
					tradePropertyData = null;
					return false;
				}
				return true;
			}
			if (sessionData.SellItemData.Buyer != null && (!sessionData.SellItemData.Buyer.IsCharacterData() || player.Position.DistanceTo(sessionData.SellItemData.Buyer.Position) > 2f))
			{
				sessionData.SellItemData = new SellItemData();
			}
			else if (sessionData.SellItemData.Seller != null && (!sessionData.SellItemData.Seller.IsCharacterData() || player.Position.DistanceTo(sessionData.SellItemData.Seller.Position) > 2f))
			{
				sessionData.SellItemData = new SellItemData();
			}
			else if (sessionData.SellItemData.Buyer != null || sessionData.SellItemData.Seller != null)
			{
				return true;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("TradeGet Exception: " + ex.ToString());
			return true;
		}
	}

	public static void TradeStart(ExtPlayer player, ExtPlayer target, string type)
	{
		try
		{
			if (player.IsCharacterData() && target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TradeStart Exception: " + ex.ToString());
		}
	}

	public static void TradeHouseConfirm(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				TradeClear(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.TradePropertyData == null)
			{
				return;
			}
			SessionData sessionData2 = sessionData.TradePropertyData.Player.GetSessionData();
			if (sessionData2 == null || sessionData2.TradePropertyData == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCanceled), 3000);
				TradeClear(player);
				return;
			}
			TradePropertyData tradePropertyData = sessionData.TradePropertyData;
			House house = HouseManager.GetHouse(player, checkOwner: true);
			if (house == null || !house.IsOwner(player))
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
				return;
			}
			Garage garageData = house.GetGarageData();
			if (garageData == null)
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
				return;
			}
			GarageType garageType = GarageManager.GarageTypes[garageData.BDType];
			_ = sessionData2.TradePropertyData;
			if (tradePropertyData.Player == null)
			{
				return;
			}
			House house2 = HouseManager.GetHouse(tradePropertyData.Player, checkOwner: true);
			if (house2 == null)
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonNoHome), 3000);
				return;
			}
			Garage garageData2 = house2.GetGarageData();
			if (garageData2 == null)
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonNoHome), 3000);
				return;
			}
			GarageType garageType2 = GarageManager.GarageTypes[garageData2.BDType];
			tradePropertyData.Time = DateTime.Now.AddSeconds(10.0);
			string message = ((tradePropertyData.Player == player) ? string.Format("Вы предлагаете обменять свою недвижимость №{0} ({1}, {2} г.м.) на недвижимость №{3} ({4}, {5} г.м.) человека {6}[{7}]", house.ID, HouseManager.HouseTypeList[house.Type].Name, garageType.MaxCars, house2.ID, HouseManager.HouseTypeList[house2.Type].Name, garageType2.MaxCars, tradePropertyData.Player?.Name ?? "", tradePropertyData.Player?.Value ?? 0) : string.Format("{0}[{1}] предлагает обменять свою недвижимость №{2} ({3}, {4} г.м.) на Вашу недвижимость №{5} ({6}, {7} г.м.)", tradePropertyData.Player?.Name ?? "", tradePropertyData.Player?.Value ?? 0, house2.ID, HouseManager.HouseTypeList[house2.Type].Name, garageType2.MaxCars, house.ID, HouseManager.HouseTypeList[house.Type].Name, garageType.MaxCars));
			if (!Trigger.OpenConfirmDialog(player, "CONFIRM_HOUSE_TRADE", message))
			{
				TradeClear(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TradeHouseConfirm Exception: " + ex.ToString());
		}
	}

	public static void TradeHouseConfirmed(ExtPlayer player, bool toggled)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				TradeClear(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.TradePropertyData == null)
			{
				return;
			}
			SessionData sessionData2 = sessionData.TradePropertyData.Player.GetSessionData();
			if (sessionData2 == null || sessionData2.TradePropertyData == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCanceled), 3000);
				TradeClear(player);
				return;
			}
			TradePropertyData tradePropertyData = sessionData.TradePropertyData;
			TradePropertyData tradePropertyData2 = sessionData2.TradePropertyData;
			if (!toggled)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeSucCancelled), 3000);
				TradeClear(player);
				return;
			}
			tradePropertyData.Status = TradeStage.confirmed;
			if (tradePropertyData2.Status == TradeStage.confirmed)
			{
				if (tradePropertyData2.Player == null || player.Position.DistanceTo(tradePropertyData2.Player.Position) > 3f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					TradeClear(player);
					return;
				}
				House house = HouseManager.GetHouse(player, checkOwner: true);
				if (house == null || !house.IsOwner(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoreHouse), 3000);
					TradeClear(player);
				}
				else if (!(tradePropertyData.Player == null))
				{
					House house2 = HouseManager.GetHouse(tradePropertyData.Player, checkOwner: true);
					if (house2 == null || !house2.IsOwner(tradePropertyData.Player))
					{
						Notify.Send(tradePropertyData2.Player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoreHouse), 3000);
						TradeClear(player);
						return;
					}
					TradeUpdate(player, "house", tradePropertyData2);
					TradeUpdate(tradePropertyData.Player, "house", tradePropertyData);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DealSuccess), 3000);
					Notify.Send(tradePropertyData.Player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DealSuccess), 3000);
					TradeClear(player, message: false);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeBusinessesConfirmed, tradePropertyData.Player?.Name ?? "", tradePropertyData.Player?.Value ?? 0), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("TradeHouseConfirmed Exception: " + ex.ToString());
		}
	}

	public static void TradeUpdate(ExtPlayer player, string type, TradePropertyData dataTrade)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				TradeClear(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.TradePropertyData == null)
			{
				return;
			}
			SessionData sessionData2 = dataTrade.Player.GetSessionData();
			CharacterData characterData2 = dataTrade.Player.GetCharacterData();
			if (sessionData2 == null || characterData2 == null || sessionData2.TradePropertyData == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCanceled), 3000);
				TradeClear(player);
				return;
			}
			switch (type)
			{
			case "vehicle":
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(dataTrade.Number ?? "");
				if (vehicleToNumber != null)
				{
					VehicleManager.AssignPersonalVehicleToOwner(player, vehicleToNumber);
				}
				Zdobich.TryComplete(player, zdobich_quests.BuyCar);
				break;
			}
			case "house":
			{
				if (dataTrade.Player == null)
				{
					break;
				}
				House house = HouseManager.GetHouse(dataTrade.Player, checkOwner: true);
				if (house == null)
				{
					TradeClear(player);
					break;
				}
				int fromUuid2 = dataTrade.Player.GetUUID();
				int toUuid2 = characterData.UUID;
				int houseId = house.ID;
				ExtPlayer buyer2 = player;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = await PropertyOwnershipStore.TryCommitAsync($"trade:house:{houseId}:{fromUuid2}:{toUuid2}", OwnershipAssetKind.house, houseId, fromUuid2, toUuid2, "trade_update").ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok || !Main.SafeEntityExists(buyer2))
						{
							TradeClear(buyer2);
						}
						else
						{
							MarketplaceOwnership.ProjectSet(OwnershipAssetKind.house, houseId, toUuid2, fromUuid2, buyer2);
							HouseManager.CheckAndKick(buyer2);
						}
					}, "TradeUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 817).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TradeUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 808) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				break;
			}
			case "business":
			{
				if (!int.TryParse(dataTrade.Number, out var Number))
				{
					TradeClear(player);
					break;
				}
				if (!BusinessManager.BizList.TryGetValue(Number, out NeptuneEvo.Core.Business value) || value == null)
				{
					TradeClear(player);
					break;
				}
				if (!Main.PlayerUUIDs.ContainsKey(player.Name))
				{
					TradeClear(player);
					break;
				}
				int fromUuid = value.OwnerUuid;
				int toUuid = characterData.UUID;
				ExtPlayer buyer = player;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = await PropertyOwnershipStore.TryCommitAsync($"trade:biz:{Number}:{fromUuid}:{toUuid}", OwnershipAssetKind.business, Number, fromUuid, toUuid, "trade_update").ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok || !Main.SafeEntityExists(buyer))
						{
							TradeClear(buyer);
						}
						else
						{
							MarketplaceOwnership.ProjectSet(OwnershipAssetKind.business, Number, toUuid, fromUuid, buyer);
						}
					}, "TradeUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 863).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TradeUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 854) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TradeUpdate Exception: " + ex.ToString());
		}
	}

	public static List<RouletteItemData> RouletteItemsForGender(RouletteCaseData caseData, bool genderMale)
	{
		if (caseData == null)
		{
			return new List<RouletteItemData>();
		}
		if (!genderMale && caseData.RouletteItemsDataFemale != null)
		{
			return caseData.RouletteItemsDataFemale;
		}
		return caseData.RouletteItemsData ?? new List<RouletteItemData>();
	}

	public static DonateCaseRow BuildRouletteCaseJsonEntry(RouletteCaseData caseData, int index, bool genderMale, bool includeItems = true)
	{
		return RoulettePresentation.Build(caseData, index, genderMale, includeItems);
	}

	public static List<DonateCaseRow> BuildRouletteCasesDataJson(bool genderMale, bool includeItems = true)
	{
		List<DonateCaseRow> list = new List<DonateCaseRow>();
		int num = 0;
		foreach (RouletteCaseData rouletteCasesDatum in RouletteCasesData)
		{
			list.Add(BuildRouletteCaseJsonEntry(rouletteCasesDatum, num, genderMale, includeItems));
			num++;
		}
		return list;
	}

	public static async Task<bool> InitRoulette()
	{
		await RouletteReloadGate.WaitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			List<RouletteCaseData> list = await RouletteCatalog.LoadAsync().ConfigureAwait(continueOnCapturedContext: false);
			List<DonateCaseRow> rouletteCasesDataJson = list.Select((RouletteCaseData caseData, int index) => BuildRouletteCaseJsonEntry(caseData, index, genderMale: true)).ToList();
			RouletteCasesData = list;
			RouletteCasesDataJson = rouletteCasesDataJson;
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"InitRoulette retained previous catalog: {arg}");
			if (RouletteCasesData.Count == 0)
			{
				throw;
			}
			return false;
		}
		finally
		{
			RouletteReloadGate.Release();
		}
	}

	[CustomEvent("server.donate.roulette.loadCase")]
	public void LoadCase(ExtPlayer player, int caseId)
	{
		if (!InboundArgs.server_donate_roulette_loadCaseArgs.TryParse(new object[1] { caseId }, out var dto, out var _))
		{
			return;
		}
		caseId = dto.A0;
		if (player.IsCharacterData())
		{
			CharacterData characterData = player.CharacterData;
			if (characterData != null && caseId >= 0 && caseId < RouletteCasesData.Count)
			{
				DonateCaseRow value = BuildRouletteCaseJsonEntry(RouletteCasesData[caseId], caseId, characterData.Gender);
				ClientEvents.client_donate_roulette_initCase(player, EventJson.Of(value));
			}
		}
	}

	public static bool RouletteGetWallet(ExtPlayer player, int amount, bool typeCurrency)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return false;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return false;
			}
			if (!typeCurrency && accountData.TraceCoins < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
				return false;
			}
			if (typeCurrency && accountData.RubleCoins < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно Ruble Coins", 3000);
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("RouletteGetWallet Exception: " + ex.ToString());
			return false;
		}
	}

	public static async Task RouletteBuyCase(ExtPlayer player, int caseid, int count, bool buyWithRuble = false, StorefrontPurchases.Buyer? buyer = null)
	{
		if (buyer == null)
		{
			buyer = new StorefrontPurchases.Buyer(player);
		}
		StorefrontPurchase request = await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!buyer.IsCurrent() || !FunctionsAccess.IsWorking("opencase") || caseid < 0 || caseid >= RouletteCasesData.Count || count < 1 || count > 255)
			{
				return (StorefrontPurchase)null;
			}
			RouletteCaseData rouletteCaseData = RouletteCasesData[caseid];
			if (rouletteCaseData.CaseId < 0 || rouletteCaseData.CaseId > 255 || !rouletteCaseData.CanBuy || count > 20 || rouletteCaseData.UnitPrice(buyWithRuble) <= 0)
			{
				return (StorefrontPurchase)null;
			}
			int price = StorefrontPurchase.CasePrice(count, rouletteCaseData.UnitPrice(buyWithRuble));
			return new StorefrontPurchase
			{
				Price = price,
				UseTraceCoins = !buyWithRuble,
				Name = "Кейсы",
				CaseCatalogId = rouletteCaseData.CaseId,
				Cases = { [(byte)rouletteCaseData.CaseId] = (byte)count }
			};
		}, "RouletteBuyCase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 988).ConfigureAwait(continueOnCapturedContext: false);
		if (request != null && await StorefrontPurchases.BuyAsync(buyer, request, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			await RouletteCaseStore.BoughtAsync(request.CaseCatalogId.Value, count).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task RouletteOpenCase(ExtPlayer player, int caseid, int count, bool typeCurrency = false)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("opencase"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				UnlockOpenCase();
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				UnlockOpenCase();
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				UnlockOpenCase();
				return;
			}
			if (player.GetAccountData() == null)
			{
				UnlockOpenCase();
				return;
			}
			if (caseid < 0 || caseid >= RouletteCasesData.Count || count < 1 || count > 255)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CaseNeDostupen), 3000);
				UnlockOpenCase();
				return;
			}
			RouletteCaseData caseData = RouletteCasesData[caseid];
			if (!caseData.Visible || caseData.IsReadonly)
			{
				UnlockOpenCase();
				return;
			}
			if (!characterData.CasesData.Cases.TryGetValue((byte)caseData.CaseId, out var value) || value < count)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCase), 3000);
				UnlockOpenCase();
				return;
			}
			List<RouletteData> returnPlayerData = await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.GetCharacterData() != characterData || player.GetSessionData() != sessionData)
				{
					return (List<RouletteData>)null;
				}
				int indexItem = -1;
				if (sessionData.CaseWin != byte.MaxValue && sessionData.CaseWin == caseid)
				{
					indexItem = sessionData.CaseItemWin;
					sessionData.CaseWin = byte.MaxValue;
					sessionData.CaseItemWin = byte.MaxValue;
				}
				return RouletteCreate(player, caseid, caseData, indexItem, count, typeCurrency);
			}, "RouletteOpenCase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1057);
			if (returnPlayerData == null)
			{
				UnlockOpenCase();
				return;
			}
			if (!(await NeptuneEvo.Character.Cases.Repository.Remove(player, (byte)caseData.CaseId, (byte)count, characterData.UUID)))
			{
				sessionData.RouletteData.Clear();
				UnlockOpenCase();
				return;
			}
			foreach (RouletteData item in returnPlayerData)
			{
				item.Ready = true;
			}
			int capturedCaseId = caseData.CaseId;
			string startPayload = EventJson.Of(returnPlayerData.Select((RouletteData d) => new ClientrouletteStartA0Item
			{
				Reward = RoulettePresentation.Item(d.Item, d.Amount),
				Done = d.Done,
				IndexList = d.IndexList,
				ItemIndex = d.ItemIndex,
				Index = d.Index,
				Amount = d.Amount,
				Price = d.Price,
				Text = d.Text,
				BtnTake = d.BtnTake,
				TypeCurrency = d.TypeCurrency,
				CreateTime = d.CreateTime,
				CaseID = d.CaseID,
				CaseSellGrantsFreeCase = d.CaseSellGrantsFreeCase
			}).ToList());
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (qMain.GetQuestsLine(player, Zdobich.QuestName) == 119)
					{
						Zdobich.MarkAndTryComplete(player, zdobich_quests.OpenCase);
					}
					ClientEvents.client_roulette_start(player, startPayload);
					RoulettePresentation.Record(player, returnPlayerData, capturedCaseId);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 50);
					if (capturedCaseId == 0)
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 163);
					}
					else if (capturedCaseId == 1)
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 164);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"RouletteOpenCase SetMainTask Exception: {arg}");
					UnlockOpenCase();
				}
			}, "RouletteOpenCase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1100);
		}
		catch (Exception ex)
		{
			Log.Write("RouletteOpenCase Exception: " + ex.ToString());
			UnlockOpenCase();
		}
		void UnlockOpenCase()
		{
			if (!(player == null))
			{
				ClientEvents.client_roulette_openDenied(player);
			}
		}
	}

	public static List<RouletteData>? RouletteCreate(ExtPlayer player, int caseid, RouletteCaseData caseData, int indexItem, int count = 1, bool typeCurrency = false)
	{
		return RouletteRewards.Create(player, caseid, caseData, indexItem, count);
	}

	public static void RouletteConfirmCase(ExtPlayer player, bool type, int listIndex)
	{
		RouletteRewards.Confirm(player, type, listIndex);
	}

	public static NeptuneEvo.Premium.Repository.PromoGrantResult UpdateVipStatus(ExtPlayer player, int rank, int days, bool logWrite = false, string logMessagePrefix = "RefVIP")
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return NeptuneEvo.Premium.Repository.PromoGrantResult.Invalid;
			}
			PremiumTier premiumTier = MapPromoVipToTier(rank);
			if (premiumTier == PremiumTier.None || days <= 0)
			{
				return NeptuneEvo.Premium.Repository.PromoGrantResult.Invalid;
			}
			NeptuneEvo.Premium.Repository.PromoGrantResult promoGrantResult = NeptuneEvo.Premium.Repository.ApplyPromoGrant(player, premiumTier, days, logMessagePrefix);
			if (logWrite && (promoGrantResult == NeptuneEvo.Premium.Repository.PromoGrantResult.Applied || promoGrantResult == NeptuneEvo.Premium.Repository.PromoGrantResult.Extended))
			{
				AccountData accountData = player.GetAccountData();
				NeptuneEvo.Core.GameLog.Money("server", $"player({characterData.UUID})", 1L, $"{logMessagePrefix}({(int)premiumTier}lvl, days:{days}, RefId: {accountData?.RefferalId})");
			}
			return promoGrantResult;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateVipStatus Exception: " + ex.ToString());
			return NeptuneEvo.Premium.Repository.PromoGrantResult.Invalid;
		}
	}

	public static PremiumTier MapPromoVipToTier(int lvl)
	{
		return lvl switch
		{
			1 => PremiumTier.Bronze, 
			2 => PremiumTier.Silver, 
			3 => PremiumTier.Gold, 
			4 => PremiumTier.Platinum, 
			_ => PremiumTier.None, 
		};
	}

	public static void GrantPromoPremium(ExtPlayer player, int rewardVipLvl, int rewardVipDays, string logPrefix = "bonusVIP")
	{
		PremiumTier rewardTier = MapPromoVipToTier(rewardVipLvl);
		NeptuneEvo.Premium.Repository.ApplyPromoGrant(player, rewardTier, rewardVipDays, logPrefix);
	}

	public static void RouletteClose(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.RouletteData.Count > 0)
			{
				Events.RouletteConfirm(player, type: false, -1);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RouletteClose Exception: " + ex.ToString());
		}
	}

	public static void ChangeAutoNumberInit()
	{
		NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_fiboffice_02", new Vector3(-1073.9711, -827.8887, 5.2087016), -101.304245f, 0u, null, ColShapeEnums.ChangeAutoNumber, "~y~NPC~w~ Эдвард Дэниелс\nСмена номеров");
	}

	[Interaction(ColShapeEnums.ChangeAutoNumber, false, false)]
	public static void OnChangeAutoNumber(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			List<string> vehiclesCarNumberToPlayer = VehicleManager.GetVehiclesCarNumberToPlayer(player.GetCharacterData()?.UUID ?? 0);
			if (vehiclesCarNumberToPlayer.Count == 0)
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNeedNot2Cars), 3000);
				return;
			}
			if (Trigger.IsOnMainThread && vehiclesCarNumberToPlayer.Any((string n) => VehicleManager.NeedsVehicleLoadByNumber(n)))
			{
				List<string> hopNumbers = vehiclesCarNumberToPlayer.ToList();
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					foreach (string item in hopNumbers)
					{
						await VehicleManager.EnsureVehicleLoadedAsync(item).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						OnChangeAutoNumber(live);
					}, "OnChangeAutoNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1247);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnChangeAutoNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1243) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			int num = 0;
			foreach (string item2 in vehiclesCarNumberToPlayer)
			{
				if (VehicleManager.GetVehicleToNumber(item2 ?? "") != null)
				{
					num++;
				}
			}
			if (num <= 1)
			{
				TradeClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNeedNot2CarsPremium), 3000);
				return;
			}
			string text = null;
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.ChangeAutoNumber != null)
			{
				text = sessionData.ChangeAutoNumber.Number1;
			}
			FrameListData frameListData = new FrameListData();
			frameListData.Header = "Выбор машины";
			frameListData.Callback = CallbackChangeAutoNumber;
			foreach (string item3 in vehiclesCarNumberToPlayer)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item3 ?? "");
				if (vehicleToNumber != null && !(text == item3) && item3 != null)
				{
					frameListData.List.Add(new ListData(vehicleToNumber?.Model + " - " + item3, item3));
				}
			}
			NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
		}
		catch (Exception ex)
		{
			Log.Write("OnChangeAutoNumber Exception: " + ex.ToString());
		}
	}

	private static void CallbackChangeAutoNumber(ExtPlayer player, string listItem)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				ChangeAutoNumberClear(player);
				return;
			}
			if (string.IsNullOrEmpty(listItem))
			{
				ChangeAutoNumberClear(player);
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(listItem);
			if (vehicleToNumber == null)
			{
				ChangeAutoNumberClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
				return;
			}
			ChangeAutoNumberClear(player);
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.ChangeAutoNumber == null)
			{
				sessionData.ChangeAutoNumber = new ChangeAutoNumber(listItem);
				OnChangeAutoNumber(player);
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(sessionData.ChangeAutoNumber.Number1 ?? "");
			if (vehicleToNumber2 == null)
			{
				ChangeAutoNumberClear(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarBoleeNetu), 3000);
				return;
			}
			sessionData.ChangeAutoNumber.Number2 = listItem;
			Trigger.OpenConfirmDialog(player, "ChangeAutoNumberConfirm", "Вы уверены что хотите поменять номера местами автомобилей " + vehicleToNumber.Model + " и " + vehicleToNumber2.Model + "?<br/><br/>Стоимость обмена 70.000$");
		}
		catch (Exception ex)
		{
			Log.Write("CallbackChangeAutoNumber Exception: " + ex.ToString());
		}
	}

	public static void ChangeAutoNumberConfirm(ExtPlayer player, bool toggled)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				ChangeAutoNumberClear(player);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.ChangeAutoNumber == null)
			{
				return;
			}
			if (!toggled)
			{
				ChangeAutoNumberClear(player);
				return;
			}
			ChangeAutoNumber changeAutoNumber = sessionData.ChangeAutoNumber;
			ChangeAutoNumberClear(player);
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(changeAutoNumber.Number1 ?? "");
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(changeAutoNumber.Number2 ?? "");
			if (vehicleToNumber == null || vehicleToNumber2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist), 3000);
				return;
			}
			string numSwapOp = EconomyOperationKeys.ForAttempt("chars", "number_swap", characterData.UUID, changeAutoNumber.Number1 + ":" + changeAutoNumber.Number2, Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			string n1 = changeAutoNumber.Number1;
			string n2 = changeAutoNumber.Number2;
			NeptuneEvo.VehicleData.Models.VehicleData v1 = vehicleToNumber;
			NeptuneEvo.VehicleData.Models.VehicleData v2 = vehicleToNumber2;
			int swapUuid = characterData.UUID;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(live, numSwapOp, "chars", "number_swap", 70000L, "vNumSwap").ConfigureAwait(continueOnCapturedContext: false)))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}, "ChangeAutoNumberConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1388).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						NeptuneEvo.Core.GameLog.Money($"player({swapUuid})", "system", 70000L, "vNumSwap(" + n1 + "," + v1.Model + "<->" + n2 + "," + v2.Model + ")");
						Garage garage = HouseManager.GetHouse(live, checkOwner: true)?.GetGarageData();
						if (n1 != null)
						{
							garage?.DeleteCar(n1);
						}
						if (n2 != null)
						{
							garage?.DeleteCar(n2);
						}
						if (n2 != null && v1 != null)
						{
							ChangeAutoNumberUpdate(n2, v1, garage);
						}
						if (n1 != null && v2 != null)
						{
							ChangeAutoNumberUpdate(n1, v2, garage);
						}
						Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucNumberTrade), 3000);
					}, "ChangeAutoNumberConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1394).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ChangeAutoNumberConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1384) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeAutoNumberConfirm Exception: " + ex.ToString());
		}
	}

	public static void ChangeAutoNumberUpdate(string newNum, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, Garage? garage)
	{
		try
		{
			if (VehicleManager.IsVehicleToNumber(newNum))
			{
				string number = vehicleData.Number;
				vehicleData.Number = newNum;
				if (number != null && vehicleData != null)
				{
					VehicleManager.RenameVehicle(number, vehicleData);
				}
				garage?.SpawnCar(newNum);
				VehicleManager.SaveNumber(newNum);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeAutoNumberUpdate Exception: " + ex.ToString());
		}
	}

	public static void ChangeAutoNumberClear(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.ChangeAutoNumber = null;
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeAutoNumberClear Exception: " + ex.ToString());
		}
	}

	private static LazyItemStore CreateItemsData()
	{
		return new LazyItemStore
		{
			EnsureLoadedCallback = EnsureLoaded
		};
	}

	private static bool IsLazyLocation(string locationName)
	{
		return !string.IsNullOrEmpty(locationName);
	}

	private static bool TryParseCharUuid(string locationName, out int uuid)
	{
		uuid = 0;
		if (string.IsNullOrEmpty(locationName) || !locationName.StartsWith("char_", StringComparison.Ordinal))
		{
			return false;
		}
		if (int.TryParse(locationName.Substring(5), out uuid))
		{
			return uuid > 0;
		}
		return false;
	}

	public static bool IsLocationReady(string locationName)
	{
		if (IsLazyLocation(locationName))
		{
			if (!ItemsData.Raw.ContainsKey(locationName))
			{
				return ItemsData.IsKnownEmpty(locationName);
			}
			return true;
		}
		return false;
	}

	public static LocationAccessResult TryGetLocationAccess(string locationName)
	{
		if (!IsLazyLocation(locationName))
		{
			return new LocationAccessResult(LocationAccessStatus.NotLoaded);
		}
		if (ItemsData.IsLoading(locationName))
		{
			return new LocationAccessResult(LocationAccessStatus.Loading);
		}
		if (IsLocationReady(locationName))
		{
			return new LocationAccessResult(LocationAccessStatus.Ready);
		}
		return new LocationAccessResult(LocationAccessStatus.NotLoaded);
	}

	public static bool TryGetLocation(string locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>? locations)
	{
		locations = null;
		if (!TryGetLocationAccess(locationName).Ok)
		{
			return false;
		}
		if (ItemsData.TryGetRaw(locationName, out locations))
		{
			return locations != null;
		}
		return false;
	}

	public static bool RequireLocationReady(string locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>? locations, out LocationAccessStatus status)
	{
		LocationAccessResult locationAccessResult = TryGetLocationAccess(locationName);
		status = locationAccessResult.Status;
		locations = null;
		if (!locationAccessResult.Ok)
		{
			return false;
		}
		if (ItemsData.TryGetRaw(locationName, out locations))
		{
			return locations != null;
		}
		return false;
	}

	public static bool CanMutateLocation(string? locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return false;
		}
		return TryGetLocationAccess(locationName).Ok;
	}

	public static bool EnsureSpawnInventorySnapshotsReady(int uuid)
	{
		if (uuid <= 0)
		{
			return false;
		}
		string text = $"char_{uuid}";
		if (!TryEnsureLoaded(text))
		{
			return false;
		}
		if (!IsLocationReady(text))
		{
			return false;
		}
		if (ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null)
		{
			foreach (InventoryItemData item in value.Values.SelectMany((ConcurrentDictionary<int, InventoryItemData> slots) => slots.Values))
			{
				if (item != null && item.SqlId > 0 && ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo value2) && value2.functionType == newItemType.Weapons && !TryEnsureLoaded($"weapon_{item.SqlId}"))
				{
					return false;
				}
			}
		}
		if (ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value3) && value3 != null && value3.TryGetValue("accessories", out var value4) && value4 != null && value4.TryGetValue(8, out var value5) && value5 != null && value5.ItemId == ItemId.Bag && value5.SqlId > 0)
		{
			string locationName = $"backpack_{value5.SqlId}";
			if (!TryEnsureLoaded(locationName) || !IsLocationReady(locationName))
			{
				return false;
			}
		}
		return EnsureKeyRingCarKeyLocationsReady(uuid);
	}

	private static IEnumerable<int> EnumerateKeyRingSqlIds(ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> locs)
	{
		foreach (ConcurrentDictionary<int, InventoryItemData> value in locs.Values)
		{
			if (value == null)
			{
				continue;
			}
			foreach (InventoryItemData value2 in value.Values)
			{
				if (value2 != null && value2.ItemId == ItemId.KeyRing && value2.SqlId > 0)
				{
					yield return value2.SqlId;
				}
			}
		}
	}

	private static IEnumerable<int> EnumerateKeyRingSqlIdsFromChar(int uuid)
	{
		string key = $"char_{uuid}";
		if (!ItemsData.TryGetRaw(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> locs) || locs == null)
		{
			yield break;
		}
		foreach (int item in EnumerateKeyRingSqlIds(locs))
		{
			yield return item;
		}
		if (!locs.TryGetValue("accessories", out ConcurrentDictionary<int, InventoryItemData> value) || value == null || !value.TryGetValue(8, out var value2) || value2 == null || value2.ItemId != ItemId.Bag || value2.SqlId <= 0)
		{
			yield break;
		}
		string key2 = $"backpack_{value2.SqlId}";
		if (!ItemsData.TryGetRaw(key2, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value3) || value3 == null)
		{
			yield break;
		}
		foreach (int item2 in EnumerateKeyRingSqlIds(value3))
		{
			yield return item2;
		}
	}

	private static bool EnsureKeyRingCarKeyLocationsReady(int uuid)
	{
		foreach (int item in EnumerateKeyRingSqlIdsFromChar(uuid))
		{
			string locationName = $"CarKey_{item}";
			if (!TryEnsureLoaded(locationName) || !IsLocationReady(locationName))
			{
				return false;
			}
		}
		return true;
	}

	private static bool OnlinePlayerHoldsKeyRing(int keyRingSqlId)
	{
		if (keyRingSqlId <= 0)
		{
			return false;
		}
		foreach (KeyValuePair<int, int> item in Main.PlayerUUIDToPlayerId)
		{
			foreach (int item2 in EnumerateKeyRingSqlIdsFromChar(item.Key))
			{
				if (item2 == keyRingSqlId)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool HasCarKeyInAnyKeyRing(ExtPlayer player, string needData)
	{
		try
		{
			CharacterData characterData = player?.GetCharacterData();
			if (characterData == null || string.IsNullOrEmpty(needData))
			{
				return false;
			}
			foreach (int item in EnumerateKeyRingSqlIdsFromChar(characterData.UUID))
			{
				string carKeyLoc = $"CarKey_{item}";
				if (!IsLocationReady(carKeyLoc))
				{
					if (IsRageMainThread())
					{
						LocationHydrationFlight.EnsureAsync(carKeyLoc, () => TryEnsureLoaded(carKeyLoc));
					}
					else if (!TryEnsureLoaded(carKeyLoc))
					{
						continue;
					}
				}
				if (isItemOther(carKeyLoc, ItemId.CarKey, needData) != null)
				{
					return true;
				}
			}
			return false;
		}
		catch (Exception arg)
		{
			Log.Write($"HasCarKeyInAnyKeyRing Exception: {arg}");
			return false;
		}
	}

	public static void EnsureLoaded(string locationName)
	{
		TryEnsureLoaded(locationName);
	}

	public static bool TryEnsureLoaded(string locationName)
	{
		if (!IsLazyLocation(locationName))
		{
			return false;
		}
		if (IsLocationReady(locationName))
		{
			return true;
		}
		if (IsRageMainThread())
		{
			return false;
		}
		object value = _loadLocks.GetOrAdd(locationName, (string _) => new object());
		bool lockTaken = false;
		try
		{
			Monitor.Enter(value, ref lockTaken);
			if (IsLocationReady(locationName))
			{
				return true;
			}
			ItemsData.BeginLoading(locationName);
			try
			{
				LoadLazyLocation(locationName);
			}
			finally
			{
				ItemsData.EndLoading(locationName);
			}
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(value);
			}
		}
		if (ItemsData.IsKnownEmpty(locationName) && !ItemsData.Raw.ContainsKey(locationName))
		{
			_loadLocks.TryRemove(locationName, out value);
		}
		return IsLocationReady(locationName);
	}

	private static void LoadLazyLocation(string locationName)
	{
		List<InventoryItemData> warehouseDupes = new List<InventoryItemData>();
		ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> temp = new ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>();
		try
		{
			FoodItemService.NormalizeLegacyBagAsync(locationName).GetAwaiter().GetResult();
			using (MySqlCommand mySqlCommand = new MySqlCommand())
			{
				mySqlCommand.CommandText = "SELECT auto_id, item_id, item_count, item_data, location, slotId, row_version FROM items_data WHERE data_id = @id ORDER BY auto_id";
				mySqlCommand.Parameters.AddWithValue("@id", locationName);
				MySQL.QueryReadStream(mySqlCommand, (DbDataReader reader) =>
				{
					int @int = reader.GetInt32(0);
					if (!Items.IsItemDeleted(@int))
					{
						ItemId itemId = (ItemId)((!reader.IsDBNull(1)) ? reader.GetInt16(1) : 0);
						int count = ((!reader.IsDBNull(2)) ? reader.GetInt32(2) : 0);
						string data = (reader.IsDBNull(3) ? "" : reader.GetString(3));
						string text2 = (reader.IsDBNull(4) ? "" : reader.GetString(4));
						int num2 = ((!reader.IsDBNull(5)) ? reader.GetInt16(5) : 0);
						if (itemId != ItemId.Debug)
						{
							InventoryItemData inventoryItemData = new InventoryItemData(@int, itemId, count, data, num2)
							{
								LedgerRowVersion = (reader.IsDBNull(6) ? 1 : Convert.ToUInt64(reader.GetValue(6)))
							};
							if (text2 == "tent" && !locationName.StartsWith("char_", StringComparison.Ordinal))
							{
								warehouseDupes.Add(inventoryItemData);
							}
							else
							{
								if (!temp.ContainsKey(text2))
								{
									temp.TryAdd(text2, new ConcurrentDictionary<int, InventoryItemData>());
								}
								if (!temp[text2].ContainsKey(num2))
								{
									temp[text2].TryAdd(num2, inventoryItemData);
								}
								else if (InventoryLocation.ContainsKey(text2) || text2 == "warehouse")
								{
									warehouseDupes.Add(inventoryItemData);
								}
							}
						}
					}
				});
			}
			ReclaimHiddenCharLocations(locationName, temp, warehouseDupes);
			DropUnknownClothesFromLoaded(locationName, temp, warehouseDupes);
			if (temp.Count == 0 && warehouseDupes.Count == 0)
			{
				if (!Items.HasPendingForDataId(locationName))
				{
					ItemsData.MarkKnownEmpty(locationName);
				}
				return;
			}
			if (temp.Count > 0)
			{
				if (ItemsData.Raw.TryAdd(locationName, temp))
				{
					ItemsData.MarkChanged(locationName);
				}
			}
			else if (!Items.HasPendingForDataId(locationName))
			{
				ItemsData.MarkKnownEmpty(locationName);
			}
			if (warehouseDupes.Count <= 0)
			{
				return;
			}
			string[] array = locationName.Split('_');
			string text = ((array.Length >= 2) ? ("warehouse_" + array[1]) : ("warehouse_" + locationName));
			ItemsData.ClearKnownEmpty(text);
			if (string.Equals(text, locationName, StringComparison.Ordinal))
			{
				if (!temp.ContainsKey("warehouse"))
				{
					temp.TryAdd("warehouse", new ConcurrentDictionary<int, InventoryItemData>());
				}
				if (!ItemsData.Raw.ContainsKey(locationName))
				{
					ItemsData.Raw.TryAdd(locationName, temp);
				}
				ItemsData.ClearKnownEmpty(locationName);
			}
			else
			{
				EnsureLoaded(text);
				if (!ItemsData.Raw.ContainsKey(text))
				{
					ItemsData.Raw.TryAdd(text, new ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>());
				}
				if (!ItemsData.Raw[text].ContainsKey("warehouse"))
				{
					ItemsData.Raw[text].TryAdd("warehouse", new ConcurrentDictionary<int, InventoryItemData>());
				}
			}
			ConcurrentDictionary<int, InventoryItemData> concurrentDictionary = ItemsData.Raw[text]["warehouse"];
			foreach (InventoryItemData item in warehouseDupes)
			{
				short num = 0;
				if (concurrentDictionary.Count > 0)
				{
					foreach (InventoryItemData value2 in concurrentDictionary.Values)
					{
						if (value2.ItemId != ItemId.Debug && value2.Index >= num)
						{
							num = (short)(value2.Index + 1);
						}
					}
				}
				if (concurrentDictionary.ContainsKey(num))
				{
					concurrentDictionary.TryRemove(num, out var _);
				}
				concurrentDictionary.TryAdd(num, new InventoryItemData(item.SqlId, item.ItemId, item.Count, item.Data, num));
				ScheduleLedgerPersistSqlId(text, "warehouse", num, item, recoveryMove: true);
			}
			ItemsData.MarkChanged(text);
		}
		catch (Exception arg)
		{
			Log.Write($"LoadLazyLocation({locationName}) Exception: {arg}");
		}
	}

	private static void DropUnknownClothesFromLoaded(string locationName, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> temp, List<InventoryItemData>? extras = null)
	{
		if (!ClothesComponents.HasClothesCatalog())
		{
			return;
		}
		List<(string, int, InventoryItemData)> list = new List<(string, int, InventoryItemData)>();
		foreach (KeyValuePair<string, ConcurrentDictionary<int, InventoryItemData>> item2 in temp)
		{
			foreach (KeyValuePair<int, InventoryItemData> item3 in item2.Value)
			{
				InventoryItemData value = item3.Value;
				if (value != null && value.ItemId != ItemId.Debug && !ClothesComponents.IsKnownClothesItem(value.ItemId, value.Data))
				{
					list.Add((item2.Key, item3.Key, value));
				}
			}
		}
		foreach (var item4 in list)
		{
			if (temp.TryGetValue(item4.Item1, out ConcurrentDictionary<int, InventoryItemData> value2))
			{
				value2.TryRemove(item4.Item2, out var _);
				if (value2.Count == 0)
				{
					temp.TryRemove(item4.Item1, out ConcurrentDictionary<int, InventoryItemData> _);
				}
			}
		}
		if (extras != null)
		{
			for (int num = extras.Count - 1; num >= 0; num--)
			{
				InventoryItemData inventoryItemData = extras[num];
				if (inventoryItemData != null && !ClothesComponents.IsKnownClothesItem(inventoryItemData.ItemId, inventoryItemData.Data))
				{
					list.Add(("warehouse", inventoryItemData.Index, inventoryItemData));
					extras.RemoveAt(num);
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		string locName = locationName;
		List<(string loc, int slot, InventoryItemData item)> items = list;
		Trigger.SetTask(() =>
		{
			foreach (var item5 in items)
			{
				InventoryItemData item = new InventoryItemData(item5.item.SqlId, ItemId.Debug, item5.item.Count, item5.item.Data, item5.slot);
				UpdateSqlItemData(locName, item5.loc, item5.slot, item, item5.item.ItemId);
			}
		}, "DropUnknownClothesFromLoaded", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 1812);
	}

	public static async Task SweepUnknownClothesFromDatabase()
	{
		_ = 2;
		try
		{
			if (!ClothesComponents.HasClothesCatalog())
			{
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			var list = await LinqToDBAsyncCompatibility.ToListAsync(from itemsData in db.ItemsData
				where itemsData.ItemId != (short?)null && (int?)itemsData.ItemId < (int?)0 && (int?)itemsData.ItemId != (int?)(-5) && (int?)itemsData.ItemId != (int?)(-9)
				select new { itemsData.AutoId, itemsData.ItemId, itemsData.ItemData, itemsData.DataId, itemsData.Location, itemsData.SlotId });
			List<int> bulk = new List<int>();
			int cleaned = 0;
			foreach (var item2 in list)
			{
				if (!item2.ItemId.HasValue)
				{
					continue;
				}
				ItemId value = (ItemId)item2.ItemId.Value;
				if (ClothesComponents.IsKnownClothesItem(value, item2.ItemData))
				{
					continue;
				}
				cleaned++;
				string text = item2.DataId ?? "";
				string text2 = item2.Location ?? "";
				short valueOrDefault = item2.SlotId.GetValueOrDefault();
				if (!string.IsNullOrEmpty(text) && ItemsData.Raw.ContainsKey(text))
				{
					InventoryItemData item = new InventoryItemData(item2.AutoId, ItemId.Debug, 1, item2.ItemData, valueOrDefault);
					UpdateSqlItemData(text, text2, valueOrDefault, item, value);
					if (ItemsData.Raw.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2.TryGetValue(text2, out var value3))
					{
						value3.TryRemove(valueOrDefault, out var _);
					}
				}
				else
				{
					bulk.Add(item2.AutoId);
				}
			}
			for (int i = 0; i < bulk.Count; i += 200)
			{
				List<int> chunk = bulk.Skip(i).Take(200).ToList();
				await db.ItemsData.Where((ItemsData x) => chunk.Contains(x.AutoId)).DeleteAsync();
				foreach (int item3 in chunk)
				{
					Items.MarkItemDeleted(item3);
				}
			}
			if (cleaned > 0)
			{
				Log.Write($"SweepUnknownClothes cleaned {cleaned} items");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SweepUnknownClothes Exception: {arg}");
		}
	}

	private static void ReclaimHiddenCharLocations(string locationName, ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> temp, List<InventoryItemData> warehouseDupes, List<(short Slot, InventoryItemData Item)>? persistMoves = null)
	{
		if (!TryParseCharUuid(locationName, out var _))
		{
			return;
		}
		if (!temp.ContainsKey("inventory"))
		{
			temp.TryAdd("inventory", new ConcurrentDictionary<int, InventoryItemData>());
		}
		ConcurrentDictionary<int, InventoryItemData> concurrentDictionary = temp["inventory"];
		int num = InventoryMaxSlots["inventory"];
		string[] hiddenCharItemLocations = HiddenCharItemLocations;
		foreach (string key in hiddenCharItemLocations)
		{
			if (!temp.TryGetValue(key, out ConcurrentDictionary<int, InventoryItemData> value) || value == null)
			{
				continue;
			}
			foreach (KeyValuePair<int, InventoryItemData> item in value)
			{
				InventoryItemData value2 = item.Value;
				if (value2 == null || value2.ItemId == ItemId.Debug)
				{
					continue;
				}
				int num2 = -1;
				for (int i = 0; i < num; i++)
				{
					if (!concurrentDictionary.TryGetValue(i, out var value3) || value3 == null || value3.ItemId == ItemId.Debug)
					{
						num2 = i;
						break;
					}
				}
				if (num2 >= 0)
				{
					InventoryItemData inventoryItemData = new InventoryItemData(value2.SqlId, value2.ItemId, value2.Count, value2.Data, num2);
					inventoryItemData.Price = value2.Price;
					concurrentDictionary.TryRemove(num2, out var _);
					concurrentDictionary.TryAdd(num2, inventoryItemData);
					persistMoves?.Add(((short)num2, inventoryItemData));
				}
				else
				{
					warehouseDupes.Add(value2);
				}
			}
			temp.TryRemove(key, out ConcurrentDictionary<int, InventoryItemData> _);
		}
	}

	public static void ReclaimHiddenCharLocationsLoaded(string locationName)
	{
		if (!TryParseCharUuid(locationName, out var _))
		{
			return;
		}
		EnsureLoaded(locationName);
		if (!ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return;
		}
		List<InventoryItemData> list = new List<InventoryItemData>();
		List<(short, InventoryItemData)> list2 = new List<(short, InventoryItemData)>();
		lock (GetInventoryLock(locationName))
		{
			ReclaimHiddenCharLocations(locationName, value, list, list2);
		}
		foreach (var item in list2)
		{
			ScheduleLedgerPersistSqlId(locationName, "inventory", item.Item1, item.Item2, recoveryMove: true);
		}
		if (list.Count == 0)
		{
			return;
		}
		string[] array = locationName.Split('_');
		string text = ((array.Length >= 2) ? ("warehouse_" + array[1]) : ("warehouse_" + locationName));
		ItemsData.ClearKnownEmpty(text);
		EnsureLoaded(text);
		if (!ItemsData.Raw.ContainsKey(text))
		{
			ItemsData.Raw.TryAdd(text, new ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>());
		}
		if (!ItemsData.Raw[text].ContainsKey("warehouse"))
		{
			ItemsData.Raw[text].TryAdd("warehouse", new ConcurrentDictionary<int, InventoryItemData>());
		}
		ConcurrentDictionary<int, InventoryItemData> concurrentDictionary = ItemsData.Raw[text]["warehouse"];
		foreach (InventoryItemData item2 in list)
		{
			short num = 0;
			if (concurrentDictionary.Count > 0)
			{
				foreach (InventoryItemData value3 in concurrentDictionary.Values)
				{
					if (value3.ItemId != ItemId.Debug && value3.Index >= num)
					{
						num = (short)(value3.Index + 1);
					}
				}
			}
			if (concurrentDictionary.ContainsKey(num))
			{
				concurrentDictionary.TryRemove(num, out var _);
			}
			concurrentDictionary.TryAdd(num, new InventoryItemData(item2.SqlId, item2.ItemId, item2.Count, item2.Data, num));
			ScheduleLedgerPersistSqlId(text, "warehouse", num, item2, recoveryMove: true);
		}
	}

	public static void UnloadLocation(string locationName)
	{
		if (!IsLazyLocation(locationName) || ShouldSkipUnloadBecauseOwnerOnline(locationName))
		{
			return;
		}
		lock (_loadLocks.GetOrAdd(locationName, (string _) => new object()))
		{
			if (!ShouldSkipUnloadBecauseOwnerOnline(locationName) && CanUnloadLocation(locationName))
			{
				ItemsData.TryRemove(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> _);
				_inventoryLocks.TryRemove(locationName, out object value2);
				ItemsData.ForgetMeta(locationName);
				_loadLocks.TryRemove(locationName, out value2);
				LocationHydrationFlight.Invalidate(locationName);
			}
		}
	}

	private static bool CanUnloadLocation(string locationName)
	{
		if (!string.IsNullOrEmpty(locationName) && (locationName.StartsWith("airdrop_", StringComparison.Ordinal) || locationName.StartsWith("Tayniki_", StringComparison.Ordinal)))
		{
			return false;
		}
		if (!ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return true;
		}
		foreach (ConcurrentDictionary<int, InventoryItemData> value3 in value.Values)
		{
			if (value3 == null)
			{
				continue;
			}
			foreach (InventoryItemData value4 in value3.Values)
			{
				if (value4 != null)
				{
					if (value4.SqlId <= 0)
					{
						return false;
					}
					if (Items.IsItemBusy(value4.SqlId))
					{
						return false;
					}
				}
			}
		}
		if (InventoryOtherPlayers.TryGetValue(locationName, out List<ExtPlayer> value2))
		{
			lock (InventoryOtherPlayersLock)
			{
				if (value2 != null && value2.Count > 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	public static void SweepUnload()
	{
		try
		{
			ItemsData.SweepKnownEmpty();
			int num = 0;
			foreach (string item in ItemsData.LoadedKeys.ToList())
			{
				if (num < 200)
				{
					if (!ItemsData.ConsumeRecentlyUsed(item) && !ShouldSkipUnloadBecauseOwnerOnline(item) && CanUnloadLocation(item))
					{
						UnloadLocation(item);
						num++;
					}
					continue;
				}
				break;
			}
			foreach (string knownEmptyKey in ItemsData.KnownEmptyKeys)
			{
				if (_loadLocks.ContainsKey(knownEmptyKey) && !ItemsData.Raw.ContainsKey(knownEmptyKey))
				{
					_loadLocks.TryRemove(knownEmptyKey, out object _);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SweepUnload Exception: {arg}");
		}
	}

	public static void UnloadCharacterInventory(int uuid)
	{
		if (uuid > 0)
		{
			UnloadLocation($"char_{uuid}");
		}
	}

	public static void ForceReloadLocation(string locationName)
	{
		if (string.IsNullOrEmpty(locationName) || !IsLazyLocation(locationName))
		{
			return;
		}
		lock (_loadLocks.GetOrAdd(locationName, (string _) => new object()))
		{
			ItemsData.TryRemove(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> _);
			LoadLazyLocation(locationName);
		}
	}

	private static bool ShouldSkipUnloadBecauseOwnerOnline(string locationName)
	{
		if (TryParseCharUuid(locationName, out var uuid) && Main.PlayerUUIDToPlayerId.ContainsKey(uuid))
		{
			return true;
		}
		if (locationName.StartsWith("weapon_", StringComparison.Ordinal) && int.TryParse(locationName.Substring("weapon_".Length), out var weaponSqlId) && weaponSqlId > 0)
		{
			foreach (int key2 in Main.PlayerUUIDToPlayerId.Keys)
			{
				if (ItemsData.TryGetRaw($"char_{key2}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.Values.Any((ConcurrentDictionary<int, InventoryItemData> slots) => slots.Values.Any((InventoryItemData item) => item != null && item.SqlId == weaponSqlId)))
				{
					return true;
				}
			}
		}
		if (locationName.StartsWith("backpack_", StringComparison.Ordinal) && int.TryParse(locationName.Substring("backpack_".Length), out var result) && result > 0)
		{
			foreach (KeyValuePair<int, int> item in Main.PlayerUUIDToPlayerId)
			{
				string key = $"char_{item.Key}";
				if (ItemsData.TryGetRaw(key, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2 != null && value2.TryGetValue("accessories", out var value3) && value3 != null && value3.TryGetValue(8, out var value4) && value4 != null && value4.ItemId == ItemId.Bag && value4.SqlId == result)
				{
					return true;
				}
			}
		}
		if (locationName.StartsWith("CarKey_", StringComparison.Ordinal) && int.TryParse(locationName.Substring("CarKey_".Length), out var result2) && result2 > 0 && OnlinePlayerHoldsKeyRing(result2))
		{
			return true;
		}
		if (locationName.StartsWith("vehicle_", StringComparison.Ordinal))
		{
			if (InventoryOtherPlayers.TryGetValue(locationName, out List<ExtPlayer> value5))
			{
				lock (InventoryOtherPlayersLock)
				{
					if (value5 != null)
					{
						foreach (ExtPlayer item2 in value5)
						{
							if (!(item2 == null))
							{
								CharacterData characterData = item2.GetCharacterData();
								if (characterData != null && Main.PlayerUUIDToPlayerId.ContainsKey(characterData.UUID))
								{
									return true;
								}
							}
						}
					}
				}
			}
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if ((player?.GetSessionData())?.InventoryOtherLocationName == locationName)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void AddInventoryOtherViewer(string locationName, ExtPlayer player)
	{
		if (string.IsNullOrEmpty(locationName) || player == null)
		{
			return;
		}
		lock (InventoryOtherPlayersLock)
		{
			List<ExtPlayer> orAdd = InventoryOtherPlayers.GetOrAdd(locationName, (string _) => new List<ExtPlayer>());
			orAdd.RemoveAll((ExtPlayer p) => p == null || !p.Exists);
			if (!orAdd.Contains(player))
			{
				orAdd.Add(player);
			}
		}
	}

	private static bool IsExclusiveOtherContainer(string name)
	{
		if (!(name == "airdrop") && !(name == "helicrash"))
		{
			return name == "matwar";
		}
		return true;
	}

	private static bool TryClaimExclusiveOtherViewer(string locationName, ExtPlayer player)
	{
		if (string.IsNullOrEmpty(locationName) || player == null)
		{
			return false;
		}
		lock (InventoryOtherPlayersLock)
		{
			List<ExtPlayer> orAdd = InventoryOtherPlayers.GetOrAdd(locationName, (string _) => new List<ExtPlayer>());
			orAdd.RemoveAll((ExtPlayer p) => p == null || !p.Exists || p == player);
			if (orAdd.Count > 0)
			{
				return false;
			}
			orAdd.Add(player);
			return true;
		}
	}

	private static void RemoveInventoryOtherViewer(string locationName, ExtPlayer player)
	{
		if (string.IsNullOrEmpty(locationName) || player == null)
		{
			return;
		}
		lock (InventoryOtherPlayersLock)
		{
			if (InventoryOtherPlayers.TryGetValue(locationName, out List<ExtPlayer> value))
			{
				value.Remove(player);
				if (value.Count == 0)
				{
					InventoryOtherPlayers.TryRemove(locationName, out List<ExtPlayer> _);
				}
			}
		}
	}

	private static void RemoveInventoryOtherLocation(string locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return;
		}
		lock (InventoryOtherPlayersLock)
		{
			InventoryOtherPlayers.TryRemove(locationName, out List<ExtPlayer> _);
		}
	}

	private static bool HasLiveOtherViewer(string locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return false;
		}
		lock (InventoryOtherPlayersLock)
		{
			if (!InventoryOtherPlayers.TryGetValue(locationName, out List<ExtPlayer> value) || value == null)
			{
				return false;
			}
			value.RemoveAll((ExtPlayer p) =>
			{
				if (p == null || !p.Exists)
				{
					return true;
				}
				SessionData sessionData = p.GetSessionData();
				return sessionData == null || sessionData.InventoryOtherLocationName != locationName;
			});
			if (value.Count == 0)
			{
				InventoryOtherPlayers.TryRemove(locationName, out List<ExtPlayer> _);
				return false;
			}
			return true;
		}
	}

	internal static bool IsInventoryOtherViewer(string locationName, ExtPlayer player)
	{
		if (string.IsNullOrEmpty(locationName) || player == null)
		{
			return false;
		}
		lock (InventoryOtherPlayersLock)
		{
			List<ExtPlayer> value;
			return InventoryOtherPlayers.TryGetValue(locationName, out value) && value.Contains(player);
		}
	}

	private static List<ExtPlayer>? GetInventoryOtherViewers(string locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return null;
		}
		lock (InventoryOtherPlayersLock)
		{
			List<ExtPlayer> value;
			return InventoryOtherPlayers.TryGetValue(locationName, out value) ? new List<ExtPlayer>(value) : null;
		}
	}

	public static void ClearTrunkTakeRequests(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		lock (TrunkTakeRequestsLock)
		{
			CharacterData characterData = player.GetCharacterData();
			TrunkTakeRequestData value;
			if (characterData != null)
			{
				TrunkTakeRequests.TryRemove(characterData.UUID, out value);
			}
			foreach (KeyValuePair<int, TrunkTakeRequestData> item in TrunkTakeRequests.ToList())
			{
				if (item.Value?.RequestPlayer == player)
				{
					TrunkTakeRequests.TryRemove(item.Key, out value);
				}
			}
		}
	}

	public static void ClearTrunkTakeRequestsForUuid(int uuid)
	{
		TrunkTakeRequests.TryRemove(uuid, out TrunkTakeRequestData _);
	}

	public static void SaveItemDropTimestamp(int sqlId, long timestamp)
	{
		if (sqlId > 0)
		{
			ItemDropTimestamps[sqlId] = new ItemDropTimestamp
			{
				Timestamp = timestamp
			};
		}
	}

	public static void RemoveItemDropTimestamp(int sqlId)
	{
		if (sqlId > 0)
		{
			ItemDropTimestamps.TryRemove(sqlId, out ItemDropTimestamp _);
		}
	}

	public static ItemDropTimestamp? GetItemDropTimestamp(int sqlId)
	{
		if (sqlId > 0 && ItemDropTimestamps.TryGetValue(sqlId, out ItemDropTimestamp value))
		{
			return value;
		}
		return null;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Chars.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			Timers.Start(60000, () =>
			{
				CleanupExpiredTimestamps();
			}, isnapitask: true, "OnResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 2310);
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	private static void CleanupExpiredTimestamps()
	{
		try
		{
			long num = DateTimeOffset.Now.ToUnixTimeSeconds();
			List<int> list = new List<int>();
			foreach (KeyValuePair<int, ItemDropTimestamp> itemDropTimestamp in ItemDropTimestamps)
			{
				if (num - itemDropTimestamp.Value.Timestamp >= 30)
				{
					list.Add(itemDropTimestamp.Key);
				}
			}
			foreach (int item in list)
			{
				ItemDropTimestamps.TryRemove(item, out ItemDropTimestamp _);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void SaveGroundPickupTimestamp(int sqlId, int playerId)
	{
		NeptuneEvo.Inventory.Drop.Repository.SaveGroundPickupTimestamp(sqlId, playerId);
	}

	public static NeptuneEvo.Inventory.Drop.Repository.GroundPickupTimestamp? GetGroundPickupTimestamp(int sqlId)
	{
		return NeptuneEvo.Inventory.Drop.Repository.GetGroundPickupTimestamp(sqlId);
	}

	public static void RemoveGroundPickupTimestamp(int sqlId)
	{
		NeptuneEvo.Inventory.Drop.Repository.RemoveGroundPickupTimestamp(sqlId);
	}

	private static void OnSaveJsonItemsInfo()
	{
		try
		{
			Directory.CreateDirectory("json");
			StringBuilder stringBuilder = new StringBuilder();
			AppendEnumExport(stringBuilder, "ItemType", Enum.GetValues(typeof(newItemType)));
			AppendEnumExport(stringBuilder, "ItemId", Enum.GetValues(typeof(ItemId)));
			stringBuilder.Append("export const itemsInfo = {\n");
			int num = 0;
			foreach (KeyValuePair<ItemId, ItemsInfo> item in ItemsInfo)
			{
				if (num > 0)
				{
					stringBuilder.Append(",\n");
				}
				stringBuilder.Append('\t');
				stringBuilder.Append("[ItemId.");
				stringBuilder.Append(item.Key);
				stringBuilder.Append("]: ");
				stringBuilder.Append(JsonConvert.SerializeObject(item.Value));
				num++;
			}
			if (num > 0)
			{
				stringBuilder.Append('\n');
			}
			stringBuilder.Append("}\n");
			string text = Path.Combine("json", "itemsInfo.js");
			string text2 = text + ".tmp";
			File.WriteAllText(text2, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.Copy(text2, text, overwrite: true);
			File.Delete(text2);
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaveJsonItemsInfo Exception: {arg}");
		}
	}

	private static void AppendEnumExport(StringBuilder sb, string name, Array values)
	{
		sb.Append("export const ");
		sb.Append(name);
		sb.Append(" = {\n");
		int num = 0;
		foreach (object? value in values)
		{
			if (num > 0)
			{
				sb.Append(",\n");
			}
			sb.Append('\t');
			sb.Append(value);
			sb.Append(": ");
			sb.Append(Convert.ToInt32(value));
			num++;
		}
		if (num > 0)
		{
			sb.Append('\n');
		}
		sb.Append("}\n\n");
	}

	public static void LoadOtherItemsData(ExtPlayer player, string Name, string Id, int OtherId, int MaxSlots = 0, string selectItemId = "", bool IsArmyCar = false, bool isMyTent = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			string locationName = Name + "_" + Id;
			if (MedicalBagService.IsContainer(locationName) && !MedicalBagService.CanOpen(player, locationName))
			{
				return;
			}
			if (IsLazyLocation(locationName) && !IsLocationReady(locationName))
			{
				if (IsRageMainThread())
				{
					string deferredName = Name;
					int playerId = player.Value;
					int generation = sessionData.SessionGeneration;
					long seq = InventoryOpenCoordinator.Begin(player, locationName, (ExtPlayer live) =>
					{
						LoadOtherItemsData(live, deferredName, Id, OtherId, MaxSlots, selectItemId, IsArmyCar, isMyTent);
					});
					LocationHydrationFlight.EnsureAsync(locationName, () => TryEnsureLoaded(locationName)).ContinueWith((Task<bool> t) =>
					{
						bool ok = t.Status == TaskStatus.RanToCompletion && t.Result;
						Trigger.SetMainTask(() =>
						{
							if (!ok)
							{
								InventoryOpenCoordinator.Cancel(playerId);
								if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
								{
									ReleaseOtherContainerOpen(player2);
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть инвентарь. Попробуйте ещё раз через несколько секунд.", 3000);
								}
							}
							else if (!InventoryOpenCoordinator.TryPublish(playerId, seq, locationName))
							{
								LocationHydrationFlight.NoteOpenCoalesced();
								if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player3))
								{
									ReleaseOtherContainerOpen(player3);
								}
							}
						}, "LoadOtherItemsData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 2997);
					}, TaskScheduler.Default);
					return;
				}
				if (!TryEnsureLoaded(locationName))
				{
					ReleaseOtherContainerOpen(player);
					return;
				}
			}
			string[] array = Name?.Split('_') ?? new string[1] { Name ?? "" };
			Name = ((array.Length != 0) ? array[0] : (Name ?? ""));
			if (Name == "warehouse" && sessionData.InventoryOtherLocationName == locationName)
			{
				Tuple<string, int> tuple = ClientEventLoadWarehouseItemsData(locationName, MaxSlots);
				ClientEvents.client_inventory_InitOtherDataStock(player, tuple.Item1);
				return;
			}
			OtherClose(player);
			sessionData.InventoryOtherLocationName = locationName;
			sessionData.InventoryOtherMaxSlots = MaxSlots;
			if (Name == "Tayniki")
			{
				sessionData.TaynikiInventoryGraceUntil = DateTime.Now.AddSeconds(2.0);
			}
			if (IsExclusiveOtherContainer(Name))
			{
				if (!TryClaimExclusiveOtherViewer(locationName, player))
				{
					sessionData.InventoryOtherLocationName = null;
					sessionData.InventoryOtherMaxSlots = 0;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Этот ящик уже открыт другим игроком.", 3000);
					return;
				}
			}
			else
			{
				AddInventoryOtherViewer(locationName, player);
			}
			if (Name != "warehouse")
			{
				CharacterData armorSkinOwner = (player.IsCharacterData() ? player.GetCharacterData() : null);
				Tuple<string, int> tuple2 = ClientEventLoadItemsData(locationName, Name, MaxSlots, armorSkinOwner);
				ClientEvents.client_inventory_InitOtherData(a3: sessionData.InventoryOtherMaxSlots = ClampOtherUiMaxSlots(Name, MaxSlots, tuple2.Item2), player: player, a0: OtherId, a1: Id, a2: WarehouseInventoryView.Decorate(player, locationName, tuple2.Item1), a4: selectItemId, a5: IsArmyCar, a6: isMyTent);
			}
			else
			{
				Tuple<string, int> tuple3 = ClientEventLoadWarehouseItemsData(locationName, MaxSlots);
				sessionData.InventoryOtherMaxSlots = tuple3.Item2;
				ClientEvents.client_inventory_InitOtherDataStock(player, tuple3.Item1);
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadOtherItemsData Exception: " + ex.ToString());
			ReleaseOtherContainerOpen(player);
		}
	}

	private static void ReleaseOtherContainerOpen(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.SelectData?.SelectedVeh != null)
		{
			VehicleLocalData vehicleLocalData = sessionData.SelectData.SelectedVeh?.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.BagInUse = false;
			}
			sessionData.SelectData.SelectedVeh = null;
		}
	}

	public static void ClearVehicleBagInUse(ExtVehicle? vehicle)
	{
		if (!(vehicle == null))
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				vehicleLocalData.BagInUse = false;
			}
		}
	}

	private static bool HasLiveVehicleBagClaim(ExtVehicle vehicle, string inventoryLocation, ExtPlayer? except = null)
	{
		if (HasLiveOtherViewer(inventoryLocation))
		{
			return true;
		}
		if (vehicle == null)
		{
			return false;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player == null) && !(player == except) && player.Exists && player.GetSessionData()?.SelectData?.SelectedVeh == vehicle)
			{
				return true;
			}
		}
		return false;
	}

	public static bool TryClaimVehicleBag(ExtPlayer player, ExtVehicle vehicle, string inventoryLocation)
	{
		if (player == null || vehicle == null || string.IsNullOrEmpty(inventoryLocation))
		{
			return false;
		}
		VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return false;
		}
		if (vehicleLocalData.BagInUse && !HasLiveVehicleBagClaim(vehicle, inventoryLocation, player))
		{
			vehicleLocalData.BagInUse = false;
		}
		if (vehicleLocalData.BagInUse)
		{
			return false;
		}
		ReleaseOtherContainerOpen(player);
		OtherClose(player);
		vehicleLocalData.BagInUse = true;
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.SelectData != null)
		{
			sessionData.SelectData.SelectedVeh = vehicle;
		}
		return true;
	}

	private static bool IsExpandableOtherLocation(string? location)
	{
		if (!(location == "warehouse") && !(location == "Fraction"))
		{
			return location == "Organization";
		}
		return true;
	}

	private static int ClampOtherUiMaxSlots(string? location, int configuredMax, int loadedMax)
	{
		if (IsExpandableOtherLocation(location))
		{
			return Math.Min(Math.Max(configuredMax, loadedMax), 512);
		}
		if (configuredMax > 0)
		{
			return configuredMax;
		}
		if (location != null && InventoryMaxSlots.TryGetValue(location, out var value) && value > 0)
		{
			return value;
		}
		return Math.Min(Math.Max(loadedMax, 1), 128);
	}

	public static void LoadCharItemsData(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				InitInventory(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadCharItemsData Exception: " + ex.ToString());
		}
	}

	public static string GetVehicleName(string? data)
	{
		try
		{
			string[] array = data?.Split('_') ?? new string[0];
			if (array.Length >= 2 && int.TryParse(array[0], out var result) && VehicleManager.TryGetVehicleModelBySqlId(result, out string model, out string number) && !string.IsNullOrEmpty(number))
			{
				return (model ?? "").ToUpper() + "_" + number;
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleName Exception: " + ex.ToString());
		}
		return "-_-";
	}

	public static void InitInventory(ExtPlayer player, ExtPlayer? Target = null)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (IsRageMainThread())
			{
				RequestInventoryRefresh(player, Target);
				return;
			}
			ExtPlayer getPlayer = ((Target == null) ? player : Target);
			if (!PrepareInventoryLocations(player, getPlayer))
			{
				return;
			}
			ExtPlayer target = Target;
			Trigger.SetMainTaskCoalesced($"inv-resync:{player.Value}", () =>
			{
				if (!(player == null) && player.IsCharacterData())
				{
					ApplyLoadedInventory(player, target);
				}
			}, "InitInventory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 3192);
		}
		catch (Exception ex)
		{
			Log.Write("InitInventory Exception: " + ex.ToString());
		}
	}

	private static void RequestInventoryRefresh(ExtPlayer player, ExtPlayer? target)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		if (InventoryBusy.IsBusy(player.Id))
		{
			InventoryBusy.MarkPending(player.Id);
			return;
		}
		int id = player.Value;
		_refreshTarget[id] = target;
		if (!_refreshPending.TryAdd(id, 0))
		{
			return;
		}
		Trigger.SetTask(() =>
		{
			try
			{
				_refreshPending.TryRemove(id, out var _);
				_refreshTarget.TryRemove(id, out ExtPlayer value2);
				if (!(player == null) && player.IsCharacterData())
				{
					InitInventory(player, value2);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"RequestInventoryRefresh Exception: {arg}");
			}
		}, "RequestInventoryRefresh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 3217);
	}

	private static bool PrepareInventoryLocations(ExtPlayer player, ExtPlayer getPlayer)
	{
		CharacterData characterData = getPlayer.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		string text = $"char_{characterData.UUID}";
		if (!TryEnsureLoaded(text))
		{
			return false;
		}
		ReclaimHiddenCharLocationsLoaded(text);
		string text2 = player.GetSessionData()?.InventoryOtherLocationName;
		if (!string.IsNullOrEmpty(text2) && !TryEnsureLoaded(text2))
		{
			return false;
		}
		if (ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("accessories", out var value2) && value2 != null && value2.TryGetValue(8, out var value3) && value3 != null && value3.ItemId == ItemId.Bag && !TryEnsureLoaded($"backpack_{value3.SqlId}"))
		{
			return false;
		}
		if (!EnsureKeyRingCarKeyLocationsReady(characterData.UUID))
		{
			return false;
		}
		return IsLocationReady(text);
	}

	private static void ApplyLoadedInventory(ExtPlayer player, ExtPlayer? Target = null)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtPlayer player2 = ((Target == null) ? player : Target);
			CharacterData characterData = player2.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (Target == null)
			{
				SyncEquippedBodyArmorItemData(player2);
				SyncAccessorySlot7BodyArmorSkinDisplayData(player2, persistSql: true, notifyClient: false);
			}
			else
			{
				SyncEquippedBodyArmorItemData(player2, persistSql: false);
			}
			InventoryItemData inventoryItemData = null;
			List<InventoryItemData> list = new List<InventoryItemData>();
			List<InventoryItemData> list2 = new List<InventoryItemData>();
			List<InventoryItemData> list3 = new List<InventoryItemData>();
			string text = $"char_{characterData.UUID}";
			if (!IsLocationReady(text))
			{
				return;
			}
			CharacterData characterData2 = player.GetCharacterData();
			string text2 = ((Target == null) ? $"{text}|{characterData2?.UUID ?? 0}" : null);
			string text3 = null;
			if (text2 != null)
			{
				long revision = ItemsData.GetRevision(text);
				if (OwnPayloadCache.TryGetValue(text2, out (long, string) value) && value.Item1 == revision)
				{
					LocationHydrationFlight.NotePayloadCacheHit();
					text3 = value.Item2;
				}
			}
			if (text3 == null)
			{
				lock (GetInventoryLock(text))
				{
					if (ItemsData.ContainsKey(text))
					{
						foreach (string key in ItemsData[text].Keys)
						{
							foreach (InventoryItemData item in ItemsData[text][key].Values.OrderBy((InventoryItemData i) => i.Index).ToList())
							{
								if (item.ItemId != ItemId.Debug)
								{
									InventoryItemData inventoryItemData2 = new InventoryItemData(item.SqlId, item.ItemId, item.Count, item.Data, item.Index);
									inventoryItemData2.Locked = item.Locked;
									if (inventoryItemData2.ItemId == ItemId.Bag)
									{
										inventoryItemData = inventoryItemData2;
									}
									if (inventoryItemData2.ItemId == ItemId.CarKey)
									{
										inventoryItemData2.Data = GetVehicleName(inventoryItemData2.Data);
									}
									if (characterData2 != null)
									{
										ArmorSkinInventoryDisplay.Apply(inventoryItemData2, characterData2);
									}
									switch (key)
									{
									case "accessories":
										list.Add(inventoryItemData2);
										break;
									case "inventory":
										list2.Add(inventoryItemData2);
										break;
									case "fastSlots":
										list3.Add(inventoryItemData2);
										break;
									}
								}
							}
						}
					}
				}
				text3 = JsonConvert.SerializeObject(new Dictionary<string, List<InventoryItemData>>
				{
					{ "accessories", list },
					{ "inventory", list2 },
					{ "fastSlots", list3 }
				});
				if (text2 != null)
				{
					OwnPayloadCache[text2] = (ItemsData.GetRevision(text), text3);
					TrimOwnPayloadCache();
				}
			}
			ClientEvents.client_inventory_InitData(player, text3, Target == null);
			if (Target == null)
			{
				isRadio(player);
				isBackpackItemsData(player, init: true);
			}
			else if (Target != null)
			{
				if (inventoryItemData != null)
				{
					int num = 20;
					Dictionary<string, int> data = inventoryItemData.GetData();
					CharacterData characterData3 = player.GetCharacterData();
					bool gender = true;
					if (characterData3 != null)
					{
						gender = ((player.GetSkin() != PedHash.FreemodeMale01 && player.GetSkin() != PedHash.FreemodeFemale01) ? characterData3.Gender : (player.GetSkin() == PedHash.FreemodeMale01));
					}
					ConcurrentDictionary<int, ClothesData> map = null;
					ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Bugs, out map);
					if (map != null && map.ContainsKey(data["Variation"]) && map[data["Variation"]].MaxSlots > 0)
					{
						num = map[data["Variation"]].MaxSlots;
					}
					string locationName = $"backpack_{inventoryItemData.SqlId}";
					if (!IsLocationReady(locationName))
					{
						ClientEvents.client_inventory_InitBackpack(player, num, "[]", false);
					}
					else
					{
						Tuple<string, int> tuple = ClientEventLoadItemsData(locationName, "backpack", num, player.GetCharacterData());
						ClientEvents.client_inventory_InitBackpack(player, num, tuple.Item1, false);
					}
				}
				else
				{
					ClientEvents.client_inventory_InitBackpack(player, 0, "[]", false);
				}
			}
			if (Target == null)
			{
				NeptuneEvo.Players.Needs.Repository.Sync(player);
				RefreshOpenOtherContainer(player);
			}
			PlayerStats(player, Target);
		}
		catch (Exception ex)
		{
			Log.Write("InitInventory Exception: " + ex.ToString());
		}
	}

	public static void ResyncOpenInventoryUi(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				ResyncOpenInventoryUi(player);
			}, "ResyncOpenInventoryUi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 3401);
			return;
		}
		MainThreadGuard.EnsureMain("chars.ResyncOpenInventoryUi");
		if (InventoryBusy.IsBusy(player.Id))
		{
			InventoryBusy.MarkPending(player.Id);
		}
		else
		{
			InitInventory(player);
		}
	}

	public static void ResyncTradeParticipants(ExtPlayer player)
	{
		if (!(player == null))
		{
			ResyncOpenInventoryUi(player);
			ExtPlayer extPlayer = player.GetSessionData()?.ItemsTrade?.Target;
			if (extPlayer != null && extPlayer.Exists)
			{
				ResyncOpenInventoryUi(extPlayer);
			}
		}
	}

	private static void RefreshOpenOtherContainer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		string text = sessionData?.InventoryOtherLocationName;
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string text2 = text.Split('_')[0];
		int num = sessionData.InventoryOtherMaxSlots;
		if (num <= 0)
		{
			num = GetMaxSlots(player, text2);
		}
		if (num <= 0)
		{
			return;
		}
		num = ClampOtherUiMaxSlots(text2, num, num);
		if (IsLocationReady(text) && !WarehouseInventoryView.TryRefreshItems(player, text, num))
		{
			ConcurrentDictionary<int, InventoryItemData> value = null;
			if (ItemsData.TryGetRaw(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2))
			{
				value2?.TryGetValue(text2, out value);
			}
			for (int i = 0; i < num; i++)
			{
				InventoryItemData item = ((value == null || !value.TryGetValue(i, out var value3) || value3 == null || value3.ItemId == ItemId.Debug) ? new InventoryItemData() : value3);
				UpdatePlayerItemData(player, text, "other", i, item);
			}
		}
	}

	public static void isRadio(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (isItem(player, "inventory", ItemId.Radio) != null)
			{
				if (sessionData.WalkieTalkieFrequency == -99)
				{
					sessionData.WalkieTalkieFrequency = -1;
				}
				return;
			}
			if (sessionData.WalkieTalkieFrequency != -99)
			{
				VoiceRadioService.HardDropAfterItemRemoved(player);
			}
			sessionData.WalkieTalkieFrequency = -99;
		}
		catch (Exception ex)
		{
			Log.Write("isRadio Exception: " + ex.ToString());
		}
	}

	public static int isBackpackItemsData(ExtPlayer player, bool init = false)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return 0;
			}
			InventoryItemData inventoryItemData = ((player != null) ? GetItemDataSlotOrEmpty(player, "accessories", 8) : null);
			if (inventoryItemData != null && inventoryItemData.ItemId == ItemId.Bag)
			{
				if (init)
				{
					string locationName = $"backpack_{inventoryItemData.SqlId}";
					if (!IsLocationReady(locationName))
					{
						RequestInventoryRefresh(player, null);
						return inventoryItemData.SqlId;
					}
					int num = 20;
					Dictionary<string, int> data = inventoryItemData.GetData();
					CharacterData characterData = player.GetCharacterData();
					bool gender = true;
					if (characterData != null)
					{
						gender = ((!(player != null) || (player.GetSkin() != PedHash.FreemodeMale01 && player.GetSkin() != PedHash.FreemodeFemale01)) ? characterData.Gender : (player.GetSkin() == PedHash.FreemodeMale01));
					}
					ConcurrentDictionary<int, ClothesData> map = null;
					ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Bugs, out map);
					if (map != null && map.ContainsKey(data["Variation"]) && map[data["Variation"]].MaxSlots > 0)
					{
						num = map[data["Variation"]].MaxSlots;
					}
					Tuple<string, int> tuple = ClientEventLoadItemsData(locationName, "backpack", num, characterData);
					ClientEvents.client_inventory_InitBackpack(player, num, tuple.Item1, true);
				}
				return inventoryItemData.SqlId;
			}
			if (init)
			{
				ClientEvents.client_inventory_InitBackpack(player, 0, "[]", false);
			}
			return 0;
		}
		catch (Exception ex)
		{
			Log.Write("isBackpackItemsData Exception: " + ex.ToString());
			return 0;
		}
	}

	public static int GetFreeSlot(string locationName, string Location)
	{
		try
		{
			if (ItemsData.ContainsKey(locationName) && ItemsData[locationName].ContainsKey(Location) && ItemsData[locationName][Location].Count > 0)
			{
				ConcurrentDictionary<int, InventoryItemData> concurrentDictionary = ItemsData[locationName][Location];
				InventoryItemData inventoryItemData = concurrentDictionary.Values.OrderByDescending((InventoryItemData i) => i.Index).FirstOrDefault();
				if (inventoryItemData != null)
				{
					for (int num = 0; num < inventoryItemData.Index + 10; num++)
					{
						if (!concurrentDictionary.ContainsKey(num) || concurrentDictionary[num].ItemId == ItemId.Debug)
						{
							return num;
						}
					}
				}
			}
			return 0;
		}
		catch (Exception ex)
		{
			Log.Write("GetWarehouseLastId Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int FirstEmptyBagSlot(string locationName, string location, int maxSlots)
	{
		if (maxSlots <= 0)
		{
			return -1;
		}
		if (!ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null)
		{
			return 0;
		}
		for (int i = 0; i < maxSlots; i++)
		{
			if (!value2.TryGetValue(i, out var value3) || value3 == null || value3.ItemId == ItemId.Debug)
			{
				return i;
			}
		}
		return -1;
	}

	public static int GetItemsDataLastId(string locationName, string Location)
	{
		try
		{
			int num = 0;
			if (ItemsData.ContainsKey(locationName) && ItemsData[locationName].ContainsKey(Location) && ItemsData[locationName][Location].Count > 0)
			{
				foreach (InventoryItemData item in ItemsData[locationName][Location].Values.OrderBy((InventoryItemData i) => i.Index).ToList())
				{
					if (item.ItemId != ItemId.Debug && item.Index >= num)
					{
						num = item.Index + 1;
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("GetWarehouseLastId Exception: " + ex.ToString());
			return 0;
		}
	}

	public static Tuple<string, int> ClientEventLoadWarehouseItemsData(string locationName, int MaxSlots)
	{
		try
		{
			string key = "warehouse";
			if (ItemsData.ContainsKey(locationName) && ItemsData[locationName].ContainsKey(key) && ItemsData[locationName][key].Count > 0)
			{
				List<InventoryItemData> list = new List<InventoryItemData>();
				foreach (InventoryItemData item in ItemsData[locationName][key].Values.OrderBy((InventoryItemData i) => i.Index).ToList())
				{
					if (item.ItemId != ItemId.Debug)
					{
						InventoryItemData inventoryItemData = new InventoryItemData(item.SqlId, item.ItemId, item.Count, item.Data, item.Index);
						inventoryItemData.Price = item.Price;
						if (inventoryItemData.Index >= MaxSlots)
						{
							MaxSlots = inventoryItemData.Index + 1;
						}
						if (inventoryItemData.ItemId == ItemId.CarKey)
						{
							inventoryItemData.Data = GetVehicleName(inventoryItemData.Data);
						}
						list.Add(inventoryItemData);
					}
				}
				return new Tuple<string, int>(JsonConvert.SerializeObject(list), MaxSlots);
			}
			return new Tuple<string, int>(JsonConvert.SerializeObject(new List<InventoryItemData>()), MaxSlots);
		}
		catch (Exception ex)
		{
			Log.Write("ClientEventLoadWarehouseItemsData Exception: " + ex.ToString());
			return new Tuple<string, int>(JsonConvert.SerializeObject(new List<InventoryItemData>()), MaxSlots);
		}
	}

	public static void RefreshWarehouseStockView(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null)
			{
				string text = player.GetSessionData()?.InventoryOtherLocationName;
				if (!string.IsNullOrEmpty(text) && text.StartsWith("warehouse_"))
				{
					Tuple<string, int> tuple = ClientEventLoadWarehouseItemsData(text, 100);
					ClientEvents.client_inventory_InitOtherDataStock(player, tuple.Item1);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RefreshWarehouseStockView Exception: " + ex.ToString());
		}
	}

	public static Tuple<string, int> ClientEventLoadItemsData(string locationName, string? Location, int MaxSlots, CharacterData? armorSkinOwner = null)
	{
		try
		{
			EnsureLoaded(locationName);
			if (locationName == null || !IsLocationReady(locationName))
			{
				return new Tuple<string, int>(JsonConvert.SerializeObject(new List<InventoryItemData>()), MaxSlots);
			}
			if (!ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || Location == null || !value.TryGetValue(Location, out var value2) || value2 == null || value2.Count == 0)
			{
				return new Tuple<string, int>(JsonConvert.SerializeObject(new List<InventoryItemData>()), MaxSlots);
			}
			string key = $"{locationName}|{Location}|{MaxSlots}|{armorSkinOwner?.UUID ?? 0}";
			long num = ItemsData.GetRevision(locationName);
			if (OtherPayloadCache.TryGetValue(key, out (long, string, int) value3) && value3.Item1 == num)
			{
				LocationHydrationFlight.NotePayloadCacheHit();
				return new Tuple<string, int>(value3.Item2, value3.Item3);
			}
			int num2 = MaxSlots;
			bool flag = IsExpandableOtherLocation(Location);
			InventoryItemData value5;
			if (!flag && num2 > 0)
			{
				foreach (KeyValuePair<int, InventoryItemData> item4 in value2.ToList())
				{
					InventoryItemData value4 = item4.Value;
					if (value4 != null && value4.ItemId != ItemId.Debug && (value4.Index < 0 || value4.Index >= num2) && value4.Index >= 0)
					{
						int num3 = FirstEmptyBagSlot(locationName, Location, num2);
						if (num3 >= 0 && num3 < num2)
						{
							InventoryItemData inventoryItemData = new InventoryItemData(value4.SqlId, value4.ItemId, value4.Count, value4.Data, num3);
							inventoryItemData.Price = value4.Price;
							inventoryItemData.LedgerRowVersion = value4.LedgerRowVersion;
							value2.TryRemove(item4.Key, out value5);
							value2[num3] = inventoryItemData;
							num = ItemsData.MarkChanged(locationName);
							InventoryItemData item = inventoryItemData;
							SlotRepairBatch.Enqueue(locationName, Location, num3, item, value4.Index);
						}
					}
				}
			}
			int num4 = -1;
			foreach (KeyValuePair<int, InventoryItemData> item5 in value2.ToList())
			{
				InventoryItemData value6 = item5.Value;
				if (value6 == null || value6.ItemId == ItemId.Debug || value6.Index >= 0)
				{
					continue;
				}
				num4 = ((num4 != -1) ? (num4 + 1) : GetItemsDataLastId(locationName, Location));
				if (num4 <= 0)
				{
					continue;
				}
				if (!flag && num2 > 0 && num4 >= num2)
				{
					num4 = FirstEmptyBagSlot(locationName, Location, num2);
					if (num4 < 0)
					{
						continue;
					}
				}
				MaxSlots = Math.Max(MaxSlots, num4 + 1);
				InventoryItemData inventoryItemData2 = new InventoryItemData(value6.SqlId, value6.ItemId, value6.Count, value6.Data, num4);
				inventoryItemData2.Price = value6.Price;
				inventoryItemData2.LedgerRowVersion = value6.LedgerRowVersion;
				value2.TryRemove(item5.Key, out value5);
				value2[num4] = inventoryItemData2;
				num = ItemsData.MarkChanged(locationName);
				InventoryItemData item2 = inventoryItemData2;
				SlotRepairBatch.Enqueue(locationName, Location, num4, item2, value6.Index);
			}
			List<InventoryItemData> list = new List<InventoryItemData>();
			foreach (KeyValuePair<int, InventoryItemData> item6 in value2.OrderBy((KeyValuePair<int, InventoryItemData> i) => i.Key))
			{
				InventoryItemData inventoryItemData3 = item6.Value;
				if (inventoryItemData3.ItemId != ItemId.Debug)
				{
					if (inventoryItemData3.Index != item6.Key)
					{
						InventoryItemData inventoryItemData4 = new InventoryItemData(inventoryItemData3.SqlId, inventoryItemData3.ItemId, inventoryItemData3.Count, inventoryItemData3.Data, item6.Key);
						inventoryItemData4.Price = inventoryItemData3.Price;
						inventoryItemData4.LedgerRowVersion = inventoryItemData3.LedgerRowVersion;
						int index = inventoryItemData3.Index;
						inventoryItemData3.Index = item6.Key;
						value2[item6.Key] = inventoryItemData4;
						num = ItemsData.MarkChanged(locationName);
						inventoryItemData3 = inventoryItemData4;
						InventoryItemData item3 = inventoryItemData4;
						int key2 = item6.Key;
						SlotRepairBatch.Enqueue(locationName, Location, key2, item3, index);
					}
					InventoryItemData inventoryItemData5 = new InventoryItemData(inventoryItemData3.SqlId, inventoryItemData3.ItemId, inventoryItemData3.Count, inventoryItemData3.Data, inventoryItemData3.Index);
					inventoryItemData5.Price = inventoryItemData3.Price;
					if (inventoryItemData5.Index >= MaxSlots && flag)
					{
						MaxSlots = Math.Min(inventoryItemData5.Index + 1, 512);
					}
					if (inventoryItemData5.ItemId == ItemId.CarKey)
					{
						inventoryItemData5.Data = GetVehicleName(inventoryItemData5.Data);
					}
					if (armorSkinOwner != null)
					{
						ArmorSkinInventoryDisplay.Apply(inventoryItemData5, armorSkinOwner);
					}
					list.Add(inventoryItemData5);
				}
			}
			if (!flag && num2 > 0)
			{
				MaxSlots = num2;
			}
			string text = JsonConvert.SerializeObject(list);
			OtherPayloadCache[key] = (num, text, MaxSlots);
			TrimOtherPayloadCache();
			return new Tuple<string, int>(text, MaxSlots);
		}
		catch (Exception ex)
		{
			Log.Write("ClientEventLoadItemsData Exception: " + ex.ToString());
			return new Tuple<string, int>(JsonConvert.SerializeObject(new List<InventoryItemData>()), MaxSlots);
		}
	}

	private static void TrimOtherPayloadCache()
	{
		if (OtherPayloadCache.Count <= 2048)
		{
			return;
		}
		int num = OtherPayloadCache.Count - 2048;
		foreach (string key in OtherPayloadCache.Keys)
		{
			if (num-- <= 0)
			{
				break;
			}
			OtherPayloadCache.TryRemove(key, out (long, string, int) _);
		}
	}

	private static void TrimOwnPayloadCache()
	{
		if (OwnPayloadCache.Count <= 2048)
		{
			return;
		}
		int num = OwnPayloadCache.Count - 2048;
		foreach (string key in OwnPayloadCache.Keys)
		{
			if (num-- <= 0)
			{
				break;
			}
			OwnPayloadCache.TryRemove(key, out (long, string) _);
		}
	}

	public static void InitItems()
	{
		OnSaveJsonItemsInfo();
		DateTime now = DateTime.Now;
		using (MySqlCommand command = new MySqlCommand
		{
			CommandText = "DELETE FROM `items_data` WHERE item_id=0"
		})
		{
			MySQL.Query(command);
		}
		int count = 0;
		using (MySqlCommand mySqlCommand = new MySqlCommand())
		{
			mySqlCommand.CommandText = "SELECT auto_id, data_id, item_id, item_count, item_data, location, slotId FROM `items_data` ORDER BY auto_id";
			MySQL.QueryReadStream(mySqlCommand, (DbDataReader reader) =>
			{
				count++;
				ItemId itemId = (ItemId)((!reader.IsDBNull(2)) ? reader.GetInt16(2) : 0);
				string data = (reader.IsDBNull(4) ? "" : reader.GetString(4));
				if (itemId != ItemId.Debug)
				{
					OnAddItem(itemId, data);
				}
			});
		}
		Log.Write($"[{DateTime.Now - now}] Inventory system loaded ({count}), lazy locations");
	}

	public static string GetLocationName(ExtPlayer? player, string Location)
	{
		try
		{
			if (player == null)
			{
				return Location;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null && characterData == null)
			{
				return Location;
			}
			string text = Location;
			if (Location == "other" && sessionData != null && sessionData.InventoryOtherLocationName != null)
			{
				text = sessionData.InventoryOtherLocationName ?? Location;
			}
			else if (characterData == null && sessionData != null && Location != "other" && Location != "backpack")
			{
				text = $"char_{sessionData.SelectUUID}";
			}
			else if (characterData != null && Location != "other" && Location != "backpack")
			{
				text = $"char_{characterData.UUID}";
			}
			else if (Location == "backpack")
			{
				InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(player, "accessories", 8);
				if (itemDataSlotOrEmpty != null)
				{
					text = $"backpack_{itemDataSlotOrEmpty.SqlId}";
				}
			}
			EnsureLoaded(text);
			return text;
		}
		catch (Exception ex)
		{
			Log.Write("GetLocationName Exception: " + ex.ToString());
			return Location;
		}
	}

	private static bool IsTaynikiOther(ExtPlayer player, string location)
	{
		if (location != "other")
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.InventoryOtherLocationName != null)
		{
			return sessionData.InventoryOtherLocationName.StartsWith("Tayniki_");
		}
		return false;
	}

	private static bool IsTaynikiLocationName(string? locationName)
	{
		return locationName?.StartsWith("Tayniki_") ?? false;
	}

	private static void NotifyTaynikiTakeOnly(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данный склад предназначен лишь для изъятия предметов из него.", 3000);
	}

	private static void NotifyItemAlreadyTaken(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Предмет уже забрали.", 3000);
	}

	internal static bool IsExpectedSqlMismatch(int expectedSqlId, InventoryItemData fresh)
	{
		if (expectedSqlId <= 0)
		{
			return false;
		}
		if (fresh == null)
		{
			return true;
		}
		return fresh.SqlId != expectedSqlId;
	}

	internal static bool IsStaleTake(InventoryItemData snapshot, InventoryItemData fresh, int neededCount)
	{
		if (snapshot == null || snapshot.ItemId == ItemId.Debug)
		{
			return false;
		}
		if (fresh == null)
		{
			return true;
		}
		if (fresh.SqlId != snapshot.SqlId)
		{
			return true;
		}
		if (fresh.ItemId != snapshot.ItemId)
		{
			return true;
		}
		if (fresh.Count < neededCount)
		{
			return true;
		}
		return false;
	}

	public static bool TryValidateClothesGender(ExtPlayer player, InventoryItemData item, out string? errorText)
	{
		errorText = null;
		if (item == null || item.ItemId == ItemId.Debug)
		{
			return true;
		}
		if (!ItemsInfo.ContainsKey(item.ItemId) || ItemsInfo[item.ItemId].functionType != newItemType.Clothes)
		{
			return true;
		}
		if (BodyArmorCatalog.IsBodyArmor(item.ItemId))
		{
			return true;
		}
		CharacterData characterData = player?.GetCharacterData();
		if (characterData == null)
		{
			return true;
		}
		if (characterData.Gender == item.GetGender())
		{
			return true;
		}
		string text = (item.GetGender() ? LangFunc.GetText(LangType.Ru, DataName.MansC) : LangFunc.GetText(LangType.Ru, DataName.WomansC));
		errorText = LangFunc.GetText(LangType.Ru, DataName.ErrorGender, text);
		return false;
	}

	private static void RejectStaleTakeAndRefresh(ExtPlayer player, string? locationName, string location, int slotId, InventoryItemData fresh)
	{
		NotifyItemAlreadyTaken(player);
		if (!string.IsNullOrEmpty(locationName))
		{
			UpdatePlayerItemData(player, locationName, location, slotId, fresh ?? new InventoryItemData());
		}
	}

	public static void AddInventoryArray(string locationName, string Location)
	{
		try
		{
			if (string.IsNullOrEmpty(locationName) || string.IsNullOrEmpty(Location) || !TryEnsureLoaded(locationName))
			{
				return;
			}
			if (!ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
			{
				if (ItemsData.IsLoading(locationName) || !ItemsData.IsKnownEmpty(locationName))
				{
					return;
				}
				ItemsData.ClearKnownEmpty(locationName);
				ItemsData.TryAdd(locationName, new ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>>());
				if (!ItemsData.TryGetRaw(locationName, out value) || value == null)
				{
					return;
				}
			}
			if (!value.ContainsKey(Location) && value.TryAdd(Location, new ConcurrentDictionary<int, InventoryItemData>()))
			{
				ItemsData.MarkChanged(locationName);
			}
		}
		catch (Exception ex)
		{
			Log.Write("AddInventoryArray Exception: " + ex.ToString());
		}
	}

	public static bool Remove(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int count = 1, string? data = null)
	{
		try
		{
			if (player != null && !player.IsCharacterData())
			{
				return false;
			}
			if (locationName == null)
			{
				return false;
			}
			if (count <= 0)
			{
				return false;
			}
			AddInventoryArray(locationName, Location);
			List<ItemStruct> list2;
			lock (GetInventoryLock(locationName))
			{
				if (!ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
				{
					return false;
				}
				if (!value.TryGetValue(Location, out var value2) || value2 == null)
				{
					return false;
				}
				List<ItemStruct> list = new List<ItemStruct>();
				int num = count;
				foreach (KeyValuePair<int, InventoryItemData> item in value2)
				{
					if (item.Value.ItemId == ItemId && (data == null || item.Value.Data == data))
					{
						if (ItemsInfo[ItemId].Stack > 1 && item.Value.Count - num > 0)
						{
							list.Add(new ItemStruct(Location, item.Key, new InventoryItemData(item.Value.SqlId, item.Value.ItemId, num, item.Value.Data, item.Value.Index)));
							num = 0;
						}
						else
						{
							num = ((ItemsInfo[ItemId].Stack <= 1) ? (num - 1) : (num - item.Value.Count));
							list.Add(new ItemStruct(Location, item.Key, item.Value));
						}
						if (num == 0)
						{
							break;
						}
					}
				}
				if (num != 0 || list.Count == 0)
				{
					return false;
				}
				list2 = list;
			}
			if ((ItemId == ItemId.Giftcoin || ItemId == ItemId.HalloweenCoin) && player != null)
			{
				TCoinsLogger.LogEventCoinOperation(player, "Remove", list2.Sum((ItemStruct i) => i.Item?.Count ?? 0), ItemId.ToString(), $"Удалено {list2.Sum((ItemStruct i) => i.Item?.Count ?? 0)} из {Location}");
			}
			if (IsRageMainThread())
			{
				ExtPlayer deferredPlayer = player;
				string deferredLocation = locationName;
				List<ItemStruct> deferredItems = list2;
				DeferOffMain(async () =>
				{
					await RemoveFixAsync(deferredPlayer, deferredLocation, deferredItems).ConfigureAwait(continueOnCapturedContext: false);
				}, "Remove");
				return true;
			}
			return RemoveFixAsync(player, locationName, list2).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Log.Write("Remove Exception: " + ex.ToString());
			return false;
		}
	}

	public static async Task RemoveIndexAsync(ExtPlayer player, string Location, int SlotId, int count = 1)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			string locationName = GetLocationName(player, Location);
			if (!(await Trigger.RunOnMainThreadAsync(() => FamilyWarehouses.CanUseBag(player, locationName), "RemoveIndexAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4033).ConfigureAwait(continueOnCapturedContext: false)) || locationName == null)
			{
				return;
			}
			InventoryItemData itemData = GetItemData(player, Location, SlotId);
			if (itemData.ItemId == ItemId.Debug)
			{
				return;
			}
			if (IsTradeReservedSql(player, itemData.SqlId) || itemData.Locked)
			{
				RejectReservedItem(player, Location, SlotId);
			}
			else
			{
				if (count < 1)
				{
					return;
				}
				if (count > itemData.Count)
				{
					count = itemData.Count;
				}
				string location = Location;
				if (Location == "other")
				{
					string[] array = locationName.Split('_');
					location = ((array.Length != 0) ? array[0] : "inventory");
				}
				List<ItemLedger.MutationSnap> list = await LedgerConsumeFromSlotAsync(locationName, location, (short)SlotId, count).ConfigureAwait(continueOnCapturedContext: false);
				if (list == null)
				{
					ResyncOpenInventoryUi(player);
				}
				else if (list.Count != 0)
				{
					await ApplyLedgerMoveSnapsAsync(player, list).ConfigureAwait(continueOnCapturedContext: false);
					if (Location == "fastSlots" && sessionData.ActiveWeap.Index == SlotId)
					{
						WeaponRepository.RemoveHands(player, syncAttachments: false);
					}
					if (Location == "fastSlots")
					{
						NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveIndexAsync Exception: " + ex.ToString());
		}
	}

	public static bool RemoveAllIllegal(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			bool result = false;
			List<ItemStruct> list = new List<ItemStruct>();
			if (ItemsData.ContainsKey(text))
			{
				foreach (string key in ItemsData[text].Keys)
				{
					foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text][key])
					{
						if (item.Value.ItemId == ItemId.Material || item.Value.ItemId == ItemId.Drugs || BodyArmorCatalog.IsBodyArmor(item.Value.ItemId))
						{
							list.Add(new ItemStruct(key, item.Key, item.Value));
							result = true;
						}
					}
				}
			}
			RemoveFix(player, text, list);
			int num = isBackpackItemsData(player);
			if (num != 0 && ItemsData.ContainsKey($"backpack_{num}") && ItemsData[$"backpack_{num}"].ContainsKey("backpack"))
			{
				list = new List<ItemStruct>();
				foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[$"backpack_{num}"]["backpack"])
				{
					if (item2.Value.ItemId == ItemId.Material || item2.Value.ItemId == ItemId.Drugs || BodyArmorCatalog.IsBodyArmor(item2.Value.ItemId))
					{
						list.Add(new ItemStruct("backpack", item2.Key, item2.Value));
						result = true;
					}
				}
				RemoveFix(player, $"backpack_{num}", list);
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllIllegal Exception: " + ex.ToString());
			return false;
		}
	}

	private static bool TryParseMaskConfigId(InventoryItemData item, out int maskId)
	{
		maskId = -1;
		if (item.ItemId != ItemId.Mask)
		{
			return false;
		}
		string[] array = item.Data?.Split('_');
		if (array != null && array.Length != 0)
		{
			return int.TryParse(array[0], out maskId);
		}
		return false;
	}

	public static bool IsDisguiseMask(bool gender, InventoryItemData item)
	{
		if (!TryParseMaskConfigId(item, out var maskId))
		{
			return false;
		}
		if (!ClothesComponents.ClothesComponentData.TryGetValue(gender, out ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value) || !value.TryGetValue(ClothesComponent.Masks, out var value2) || !value2.TryGetValue(maskId, out var value3))
		{
			return false;
		}
		if (value3.IsLeopold)
		{
			return false;
		}
		if (ProtectedCosmeticMaskIds.Contains(maskId))
		{
			return false;
		}
		if (value3.Price <= 0)
		{
			return false;
		}
		return true;
	}

	[Obsolete("Use IsDisguiseMask")]
	public static bool IsBeard(bool gender, InventoryItemData item)
	{
		return IsDisguiseMask(gender, item);
	}

	public static List<DemorganSeizedItem> RemoveAllWeapons(ExtPlayer player, bool ammo, bool styawki = false, bool armour = false, bool demorgan = false)
	{
		List<DemorganSeizedItem> list = new List<DemorganSeizedItem>();
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return list;
			}
			if (demorgan)
			{
				StationaryShieldService.PrepareForSeizure(player);
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			InventoryItemData inventoryItemData = null;
			Dictionary<int, int> counts = new Dictionary<int, int>();
			List<ItemStruct> list2 = new List<ItemStruct>();
			if (ItemsData.ContainsKey(text))
			{
				string[] array = new string[3] { "inventory", "fastSlots", "accessories" };
				foreach (string text2 in array)
				{
					if (!ItemsData[text].TryGetValue(text2, out ConcurrentDictionary<int, InventoryItemData> value) || value == null)
					{
						continue;
					}
					foreach (KeyValuePair<int, InventoryItemData> item in value)
					{
						if (item.Value.ItemId == ItemId.Bag)
						{
							inventoryItemData = item.Value;
						}
						if (item.Value.ItemId == ItemId.Wrench || item.Value.ItemId == ItemId.Flashlight || item.Value.ItemId == ItemId.Ball || item.Value.Data == "126_0_True")
						{
							continue;
						}
						InventoryItemData value2 = item.Value;
						ItemsInfo itemsInfo = ItemsInfo[value2.ItemId];
						if (itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons || value2.ItemId == ItemId.StunGun || IsDisguiseMask(characterData.Gender, value2) || (ammo && itemsInfo.functionType == newItemType.Ammo) || (styawki && value2.ItemId == ItemId.Cuffs) || (armour && BodyArmorCatalog.IsBodyArmor(value2.ItemId)) || (demorgan && itemsInfo.RemoveOnDemorgan == true))
						{
							if (value2.ItemId == ItemId.Mask && IsDisguiseMask(characterData.Gender, value2))
							{
								Log.Write($"[Mask] Remove disguise mask on strip: uuid={characterData.UUID}, data={value2.Data}");
							}
							list2.Add(new ItemStruct(text2, item.Key, value2));
						}
					}
				}
			}
			Accumulate(list2);
			RemoveFix(player, text, list2);
			if (inventoryItemData != null && ItemsData.ContainsKey($"backpack_{inventoryItemData.SqlId}") && ItemsData[$"backpack_{inventoryItemData.SqlId}"].ContainsKey("backpack"))
			{
				list2 = new List<ItemStruct>();
				foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[$"backpack_{inventoryItemData.SqlId}"]["backpack"])
				{
					if (item2.Value.ItemId == ItemId.Wrench || item2.Value.ItemId == ItemId.Flashlight || item2.Value.ItemId == ItemId.Ball)
					{
						continue;
					}
					InventoryItemData value3 = item2.Value;
					ItemsInfo itemsInfo2 = ItemsInfo[value3.ItemId];
					if (itemsInfo2.functionType == newItemType.Weapons || itemsInfo2.functionType == newItemType.MeleeWeapons || value3.ItemId == ItemId.StunGun || IsDisguiseMask(characterData.Gender, value3) || (ammo && itemsInfo2.functionType == newItemType.Ammo) || (styawki && value3.ItemId == ItemId.Cuffs) || (armour && BodyArmorCatalog.IsBodyArmor(value3.ItemId)) || (demorgan && itemsInfo2.RemoveOnDemorgan == true))
					{
						if (value3.ItemId == ItemId.Mask && IsDisguiseMask(characterData.Gender, value3))
						{
							Log.Write($"[Mask] Remove disguise mask on strip (backpack): uuid={characterData.UUID}, data={value3.Data}");
						}
						list2.Add(new ItemStruct("backpack", item2.Key, value3));
					}
				}
				Accumulate(list2);
				RemoveFix(player, $"backpack_{inventoryItemData.SqlId}", list2);
			}
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
			foreach (KeyValuePair<int, int> item3 in counts)
			{
				list.Add(new DemorganSeizedItem
				{
					ItemId = item3.Key,
					Count = item3.Value
				});
			}
			void Accumulate(List<ItemStruct> items)
			{
				foreach (ItemStruct item4 in items)
				{
					if (item4.Item != null)
					{
						int itemId = (int)item4.Item.ItemId;
						int num = ((item4.Item.Count <= 0) ? 1 : item4.Item.Count);
						if (counts.ContainsKey(itemId))
						{
							counts[itemId] += num;
						}
						else
						{
							counts[itemId] = num;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllWeapons Exception: " + ex.ToString());
		}
		return list;
	}

	public static Task<bool> RemoveAsync(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int count = 1, string? data = null)
	{
		if (!IsRageMainThread())
		{
			return Task.FromResult(Remove(player, locationName, Location, ItemId, count, data));
		}
		ExtPlayer deferredPlayer = player;
		string deferredLocation = locationName;
		ItemId deferredItem = ItemId;
		int deferredCount = count;
		string deferredData = data;
		TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			tcs.TrySetResult(Remove(deferredPlayer, deferredLocation, Location, deferredItem, deferredCount, deferredData));
		}, null, default, 30000, TaskQueueWorkPolicy.SingleFlightJoin, "RemoveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4270) != TaskQueueAdmitResult.Accepted)
		{
			tcs.TrySetResult(Remove(deferredPlayer, deferredLocation, Location, deferredItem, deferredCount, deferredData));
		}
		return tcs.Task;
	}

	public static void RemoveFix(ExtPlayer? player, string locationName, List<ItemStruct> Items)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			string loc = locationName;
			List<ItemStruct> items = Items;
			DeferOffMain(async () =>
			{
				await RemoveFixAsync(p, loc, items).ConfigureAwait(continueOnCapturedContext: false);
			}, "RemoveFix");
		}
		else
		{
			RemoveFixAsync(player, locationName, Items).GetAwaiter().GetResult();
		}
	}

	public static async Task<bool> RemoveFixAsync(ExtPlayer? player, string locationName, List<ItemStruct> Items)
	{
		int planned = 0;
		int committed = 0;
		List<int> accessoryRefresh = null;
		try
		{
			CharacterData characterData = (((object)player != null) ? player.GetCharacterData() : null);
			if (player != null && characterData == null)
			{
				return false;
			}
			bool UpdateClothes = false;
			if (ItemsData.ContainsKey(locationName))
			{
				foreach (ItemStruct ItemStruct in Items)
				{
					try
					{
						if (ItemStruct.Location == null || !ItemsData[locationName].ContainsKey(ItemStruct.Location) || !ItemsData[locationName][ItemStruct.Location].ContainsKey(ItemStruct.Index))
						{
							continue;
						}
						InventoryItemData inventoryItemData = ItemsData[locationName][ItemStruct.Location][ItemStruct.Index];
						if (ItemStruct.Item == null || inventoryItemData.SqlId != ItemStruct.Item.SqlId || inventoryItemData.Count < ItemStruct.Item.Count)
						{
							continue;
						}
						planned++;
						if (ItemStruct.Item.Count == inventoryItemData.Count)
						{
							ItemId itemId = inventoryItemData.ItemId;
							InventoryItemData item = new InventoryItemData(inventoryItemData.SqlId, ItemId.Debug, inventoryItemData.Count, inventoryItemData.Data, ItemStruct.Index);
							if (!(await UpdateSqlItemDataAsync(locationName, ItemStruct.Location, ItemStruct.Index, item, itemId).ConfigureAwait(continueOnCapturedContext: false)))
							{
								continue;
							}
							committed++;
							if (player != null)
							{
								UpdatePlayerItemData(player, locationName, ItemStruct.Location, ItemStruct.Index, new InventoryItemData());
							}
							ItemsOtherUpdate(player, locationName, ItemStruct.Location, ItemStruct.Index, new InventoryItemData());
							if (player != null && ItemStruct.Location == "accessories")
							{
								SessionData? sessionData = player.GetSessionData();
								if (sessionData != null && sessionData.TempBizID == -1)
								{
									if (accessoryRefresh == null)
									{
										accessoryRefresh = new List<int>();
									}
									accessoryRefresh.Add(ItemStruct.Index);
									UpdateClothes = true;
								}
							}
							ItemsData[locationName][ItemStruct.Location].TryRemove(ItemStruct.Index, out InventoryItemData _);
							if (ItemsData[locationName][ItemStruct.Location].Count < 1)
							{
								ItemsData[locationName].TryRemove(ItemStruct.Location, out ConcurrentDictionary<int, InventoryItemData> _);
							}
							continue;
						}
						InventoryItemData reduced = new InventoryItemData(inventoryItemData.SqlId, inventoryItemData.ItemId, inventoryItemData.Count - ItemStruct.Item.Count, inventoryItemData.Data, ItemStruct.Index)
						{
							Price = inventoryItemData.Price
						};
						if (!(await UpdateSqlItemDataAsync(locationName, ItemStruct.Location, ItemStruct.Index, reduced).ConfigureAwait(continueOnCapturedContext: false)))
						{
							continue;
						}
						committed++;
						ItemsData[locationName][ItemStruct.Location][ItemStruct.Index] = reduced;
						if (player != null)
						{
							UpdatePlayerItemData(player, locationName, ItemStruct.Location, ItemStruct.Index, reduced);
						}
						ItemsOtherUpdate(player, locationName, ItemStruct.Location, ItemStruct.Index, reduced);
						if (!(player != null) || !(ItemStruct.Location == "accessories"))
						{
							continue;
						}
						SessionData? sessionData2 = player.GetSessionData();
						if (sessionData2 != null && sessionData2.TempBizID == -1)
						{
							if (accessoryRefresh == null)
							{
								accessoryRefresh = new List<int>();
							}
							accessoryRefresh.Add(ItemStruct.Index);
							UpdateClothes = true;
						}
					}
					catch (Exception ex)
					{
						int num = ItemStruct.Item?.SqlId ?? 0;
						int num2 = characterData?.UUID ?? 0;
						Log.Write($"RemoveFix slot fail uuid={num2} sqlId={num} loc={ItemStruct.Location} idx={ItemStruct.Index}: {ex}");
					}
				}
			}
			if (player != null && (UpdateClothes || accessoryRefresh != null))
			{
				ExtPlayer refreshPlayer = player;
				List<int> refreshSlots = accessoryRefresh;
				bool refreshClothes = UpdateClothes;
				Trigger.SetMainTask(() =>
				{
					if (refreshSlots != null)
					{
						foreach (int item2 in refreshSlots)
						{
							AccessoriesUse(refreshPlayer, item2);
						}
					}
					if (refreshClothes)
					{
						ClothesComponents.UpdateClothes(refreshPlayer);
					}
				}, "RemoveFixAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4376);
			}
		}
		catch (Exception ex2)
		{
			Log.Write("RemoveFixAsync Exception: " + ex2.ToString());
		}
		return planned > 0 && committed == planned;
	}

	public static void RemoveAllIllegalStuff(ExtPlayer player, bool IsRemoveBag = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			InventoryItemData inventoryItemData = null;
			List<ItemStruct> list = new List<ItemStruct>();
			if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
			{
				return;
			}
			foreach (string key in value.Keys)
			{
				foreach (KeyValuePair<int, InventoryItemData> item in value[key])
				{
					if (item.Value.ItemId != ItemId.Debug)
					{
						if (item.Value.ItemId == ItemId.Bag)
						{
							inventoryItemData = item.Value;
						}
						InventoryItemData value2 = item.Value;
						ItemsInfo itemsInfo = ItemsInfo[value2.ItemId];
						if (itemsInfo.CanConfiscate != false && (itemsInfo.CanConfiscate == true || Police.IllegalsItems.ContainsKey(value2.ItemId) || itemsInfo.functionType == newItemType.Ammo))
						{
							list.Add(new ItemStruct(key, item.Key, value2));
						}
					}
				}
			}
			RemoveFix(player, text, list);
			if (IsRemoveBag && inventoryItemData != null && ItemsData.ContainsKey($"backpack_{inventoryItemData.SqlId}") && ItemsData[$"backpack_{inventoryItemData.SqlId}"].ContainsKey("backpack"))
			{
				list = new List<ItemStruct>();
				foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[$"backpack_{inventoryItemData.SqlId}"]["backpack"])
				{
					InventoryItemData value3 = item2.Value;
					ItemsInfo itemsInfo2 = ItemsInfo[value3.ItemId];
					if (itemsInfo2.CanConfiscate != false && (itemsInfo2.CanConfiscate == true || Police.IllegalsItems.ContainsKey(value3.ItemId) || itemsInfo2.functionType == newItemType.Ammo))
					{
						list.Add(new ItemStruct("backpack", item2.Key, value3));
					}
				}
				RemoveFix(player, $"backpack_{inventoryItemData.SqlId}", list);
			}
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllIllegalStuff Exception: " + ex.ToString());
		}
	}

	public static void RunGenderChangeInventoryGate(ExtPlayer player, Action onReady)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int uUID = characterData.UUID;
		string loc = $"char_{uUID}";
		if (IsRageMainThread())
		{
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				if (!TryEnsureLoaded(loc))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						InitInventory(player);
					}, "RunGenderChangeInventoryGate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4463).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ApplyGenderChangeInventoryLocked(player, onReady);
					}, "RunGenderChangeInventoryGate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4466).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, "gender-hydrate:" + loc, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "RunGenderChangeInventoryGate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4459) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else if (!TryEnsureLoaded(loc))
		{
			InitInventory(player);
		}
		else
		{
			ApplyGenderChangeInventoryLocked(player, onReady);
		}
	}

	private static void ApplyGenderChangeInventoryLocked(ExtPlayer player, Action? onReady)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		string locationName = $"char_{characterData.UUID}";
		if (!CanMutateLocation(locationName))
		{
			InitInventory(player);
			return;
		}
		lock (GetInventoryLock(locationName))
		{
			RemoveAllClothes(player, "gender_change");
			StripWrongGenderAccessories(player);
		}
		onReady?.Invoke();
	}

	public static void RemoveAllClothes(ExtPlayer player, string? reason = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Log.Write(string.Format("RemoveAllClothes uuid={0} reason={1}", characterData.UUID, reason ?? "unspecified"));
			string text = $"char_{characterData.UUID}";
			if (!CanMutateLocation(text) && !TryEnsureLoaded(text))
			{
				return;
			}
			InventoryItemData inventoryItemData = null;
			List<ItemStruct> list = new List<ItemStruct>();
			if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
			{
				return;
			}
			foreach (string key in value.Keys)
			{
				if (key == "fastSlots")
				{
					continue;
				}
				foreach (KeyValuePair<int, InventoryItemData> item in value[key])
				{
					InventoryItemData value2 = item.Value;
					if (value2.ItemId == ItemId.Bag)
					{
						inventoryItemData = value2;
					}
					if (ItemsInfo[value2.ItemId].functionType == newItemType.Clothes && value2.ItemId != ItemId.Bag && (value2.ItemId != ItemId.Mask || IsDisguiseMask(characterData.Gender, value2)))
					{
						list.Add(new ItemStruct(key, item.Key, value2));
					}
				}
			}
			RemoveFix(player, text, list);
			if (inventoryItemData != null && ItemsData.ContainsKey($"backpack_{inventoryItemData.SqlId}") && ItemsData[$"backpack_{inventoryItemData.SqlId}"].ContainsKey("backpack"))
			{
				list = new List<ItemStruct>();
				foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[$"backpack_{inventoryItemData.SqlId}"]["backpack"])
				{
					InventoryItemData value3 = item2.Value;
					if (ItemsInfo[value3.ItemId].functionType == newItemType.Clothes && (value3.ItemId != ItemId.Mask || IsDisguiseMask(characterData.Gender, value3)))
					{
						list.Add(new ItemStruct("backpack", item2.Key, value3));
					}
				}
				RemoveFix(player, $"backpack_{inventoryItemData.SqlId}", list);
			}
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllClothes Exception: " + ex.ToString());
		}
	}

	public static void RemoveBackpackByBagSqlId(int bagSqlId)
	{
		if (bagSqlId > 0)
		{
			RemoveAll($"backpack_{bagSqlId}");
		}
	}

	public static void RemoveAll(string locationName)
	{
		DeferOffMain(() => RemoveAllAsync(locationName), "RemoveAll");
	}

	public static async Task RemoveAllAsync(string locationName)
	{
		try
		{
			if (string.IsNullOrEmpty(locationName))
			{
				return;
			}
			EnsureLoaded(locationName);
			List<int> backpackIds = new List<int>();
			List<InventoryItemData> deletedItems = new List<InventoryItemData>();
			if (ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null)
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value3 in value.Values)
				{
					foreach (InventoryItemData value4 in value3.Values)
					{
						if (value4 != null && value4.ItemId != ItemId.Debug)
						{
							if (value4.ItemId == ItemId.Bag)
							{
								backpackIds.Add(value4.SqlId);
							}
							deletedItems.Add(value4);
						}
					}
				}
			}
			InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.PurgeBagAsync(locationName).ConfigureAwait(continueOnCapturedContext: false);
			if (!executeResult.Ok)
			{
				return;
			}
			if (executeResult.Ok && executeResult.Snaps != null && executeResult.Snaps.Count > 0)
			{
				await ItemRamHydrator.HydrateCommittedAsync(GroupPurgeSnaps(executeResult.Snaps)).ConfigureAwait(continueOnCapturedContext: false);
			}
			foreach (InventoryItemData item in deletedItems)
			{
				OnDellItem(item.ItemId, item.Data);
				NeptuneEvo.Core.GameLog.Items($"deletedItem({item.SqlId})", locationName, (int)item.ItemId, item.Count, item.Data ?? "");
			}
			foreach (int item2 in backpackIds)
			{
				if (item2 > 0)
				{
					await RemoveAllAsync($"backpack_{item2}").ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			ItemsData.TryRemove(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> _);
			ItemsData.ForgetMeta(locationName);
			List<ExtPlayer> inventoryOtherViewers = GetInventoryOtherViewers(locationName);
			if (inventoryOtherViewers != null && inventoryOtherViewers.Count > 0)
			{
				Trigger.SetMainTask(() =>
				{
					ItemsAllClose(locationName);
				}, "RemoveAllAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 4615);
			}
			RemoveInventoryOtherLocation(locationName);
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllAsync Exception: " + ex.ToString());
		}
	}

	private static List<(string DataId, string Location, IReadOnlyList<ItemLedger.MutationSnap> Snaps)> GroupPurgeSnaps(List<ItemLedger.MutationSnap> snaps)
	{
		Dictionary<(string, string), List<ItemLedger.MutationSnap>> dictionary = new Dictionary<(string, string), List<ItemLedger.MutationSnap>>();
		foreach (ItemLedger.MutationSnap snap in snaps)
		{
			if (snap != null && !string.IsNullOrEmpty(snap.DataId) && !string.IsNullOrEmpty(snap.Location))
			{
				(string, string) key = (snap.DataId, snap.Location);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<ItemLedger.MutationSnap>());
				}
				value.Add(snap);
			}
		}
		List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)> list2 = new List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)>(dictionary.Count);
		foreach (KeyValuePair<(string, string), List<ItemLedger.MutationSnap>> item in dictionary)
		{
			list2.Add((item.Key.Item1, item.Key.Item2, item.Value));
		}
		return list2;
	}

	public static int GetMaxSlots(ExtPlayer player, string Location)
	{
		if (Location == "backpack" && player.IsCharacterData())
		{
			InventoryItemData itemData = GetItemData(player, "accessories", 8);
			if (itemData != null && itemData.ItemId == ItemId.Bag)
			{
				int result = 20;
				Dictionary<string, int> data = itemData.GetData();
				CharacterData characterData = player.GetCharacterData();
				bool gender = true;
				if (characterData != null)
				{
					gender = ((!(player != null) || (player.GetSkin() != PedHash.FreemodeMale01 && player.GetSkin() != PedHash.FreemodeFemale01)) ? characterData.Gender : (player.GetSkin() == PedHash.FreemodeMale01));
				}
				ConcurrentDictionary<int, ClothesData> map = null;
				ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Bugs, out map);
				if (map != null && map.ContainsKey(data["Variation"]) && map[data["Variation"]].MaxSlots > 0)
				{
					result = map[data["Variation"]].MaxSlots;
				}
				return result;
			}
		}
		if (Location == "vehicle")
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.InventoryOtherMaxSlots > 0)
			{
				return sessionData.InventoryOtherMaxSlots;
			}
			ExtVehicle extVehicle = sessionData?.SelectData?.SelectedVeh;
			if ((object)extVehicle != null)
			{
				int maxSlots = vMain.GetMaxSlots(extVehicle);
				if (maxSlots > 0)
				{
					return maxSlots;
				}
			}
			if (sessionData == null)
			{
				return InventoryMaxSlots[Location];
			}
			string inventoryOtherLocationName = sessionData.InventoryOtherLocationName;
			if (string.IsNullOrEmpty(inventoryOtherLocationName))
			{
				return InventoryMaxSlots[Location];
			}
			string[] array = inventoryOtherLocationName.Split('_');
			if (array.Length < 2)
			{
				return InventoryMaxSlots[Location];
			}
			if (int.TryParse(array[1], out var result2))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(result2);
				if (vehicleToAutoId != null)
				{
					BusinessManager.VehInfoData vehInfoData = BusinessManager.GetVehInfoData(vehicleToAutoId.Model ?? "");
					if (vehInfoData != null)
					{
						return vehInfoData.kg;
					}
				}
			}
			return InventoryMaxSlots[Location];
		}
		if (InventoryMaxSlots.ContainsKey(Location))
		{
			return InventoryMaxSlots[Location];
		}
		return 35;
	}

	private static bool CanFitEntireStack(string locationName, string Location, InventoryItemData Item, int MaxSlots)
	{
		if (Item == null || Item.Count <= 0)
		{
			return true;
		}
		return CanFitNewItemCount(locationName, Location, Item.ItemId, Item.Count, Item.Price, MaxSlots, Item.Data);
	}

	internal static bool CanAddItemId(ItemId itemId)
	{
		if (itemId == ItemId.Debug)
		{
			return false;
		}
		if (ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return value.Stack > 0;
		}
		return false;
	}

	internal static bool CanFitNewItemCount(string locationName, string Location, ItemId itemId, int count, int price, int MaxSlots, string? itemData = null)
	{
		if (count <= 0)
		{
			return true;
		}
		if (!MaterialSupplyRules.CanStore(itemId, locationName, Location))
		{
			return false;
		}
		if (MaxSlots <= 0)
		{
			return false;
		}
		if (!ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			return false;
		}
		if (!ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) || value2 == null || !value2.TryGetValue(Location, out var value3) || value3 == null)
		{
			return true;
		}
		int num = count;
		int num2 = Math.Max(1, value.Stack);
		if (value.Stack > 1)
		{
			for (int i = 0; i < MaxSlots; i++)
			{
				if (value3.TryGetValue(i, out var value4) && InventorySlotPlanner.CanStackOnto(value4.ItemId, value4.Data, value4.Price, itemId, itemData, price) && value4.Count < num2)
				{
					num -= num2 - value4.Count;
					if (num <= 0)
					{
						return true;
					}
				}
			}
		}
		int num3 = 0;
		for (int j = 0; j < MaxSlots; j++)
		{
			if ((!(Location == "fastSlots") || j != 4 || itemId == ItemId.Mask) && (!value3.ContainsKey(j) || value3[j].ItemId == ItemId.Debug))
			{
				num3++;
			}
		}
		if (value.Stack <= 1)
		{
			return num3 > 0;
		}
		return num <= num3 * num2;
	}

	public static bool CanFitNewItemsTogether(ExtPlayer player, string Location, params (ItemId ItemId, int Count)[] items)
	{
		try
		{
			if (player == null || items == null || items.Length == 0)
			{
				return true;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			AddInventoryArray(text, Location);
			int maxSlots = GetMaxSlots(player, Location);
			if (maxSlots <= 0)
			{
				return false;
			}
			lock (GetInventoryLock(text))
			{
				if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(Location, out var value2) || value2 == null)
				{
					return true;
				}
				Dictionary<int, (ItemId, int, string, int)> dictionary = new Dictionary<int, (ItemId, int, string, int)>(maxSlots);
				for (int i = 0; i < maxSlots; i++)
				{
					if (value2.TryGetValue(i, out var value3) && value3.ItemId != ItemId.Debug)
					{
						dictionary[i] = (value3.ItemId, value3.Count, value3.Data, value3.Price);
					}
				}
				for (int j = 0; j < items.Length; j++)
				{
					var (itemId, num) = items[j];
					if (num <= 0)
					{
						continue;
					}
					if (!ItemsInfo.TryGetValue(itemId, out ItemsInfo value4) || value4.Stack <= 0)
					{
						return false;
					}
					int num2 = num;
					int num3 = Math.Max(1, value4.Stack);
					if (value4.Stack > 1)
					{
						for (int k = 0; k < maxSlots; k++)
						{
							if (num2 <= 0)
							{
								break;
							}
							if (dictionary.TryGetValue(k, out var value5) && InventorySlotPlanner.CanStackOnto(value5.Item1, value5.Item3, value5.Item4, itemId, null, 0) && value5.Item2 < num3)
							{
								int num4 = Math.Min(num3 - value5.Item2, num2);
								dictionary[k] = (value5.Item1, value5.Item2 + num4, value5.Item3, value5.Item4);
								num2 -= num4;
							}
						}
					}
					while (num2 > 0)
					{
						int num5 = -1;
						for (int l = 0; l < maxSlots; l++)
						{
							if ((!(Location == "fastSlots") || l != 4 || itemId == ItemId.Mask) && !dictionary.ContainsKey(l))
							{
								num5 = l;
								break;
							}
						}
						if (num5 < 0)
						{
							return false;
						}
						int num6 = ((value4.Stack <= 1) ? 1 : Math.Min(num3, num2));
						dictionary[num5] = (itemId, num6, null, 0);
						num2 -= num6;
					}
				}
				return true;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CanFitNewItemsTogether Exception: {arg}");
			return false;
		}
	}

	public static int AddItem(ExtPlayer player, string? locationName, string Location, InventoryItemData Item, int MaxSlots = 35, bool isWarehouse = false)
	{
		if (IsRageMainThread())
		{
			Log.Write("AddItem refused on Main location=" + locationName + " loc=" + Location + " item=" + ((Item != null) ? Item.ItemId.ToString() : "?"));
			return -1;
		}
		return AddItemAsync(player, locationName, Location, Item, MaxSlots, isWarehouse).GetAwaiter().GetResult();
	}

	public static async Task<int> AddItemAsync(ExtPlayer player, string? locationName, string Location, InventoryItemData Item, int MaxSlots = 35, bool isWarehouse = false)
	{
		int placed = -1;
		try
		{
			if (!player.IsCharacterData())
			{
				return -1;
			}
			if (Item == null || !CanAddItemId(Item.ItemId))
			{
				return -1;
			}
			if (locationName == null)
			{
				return -1;
			}
			Item.Count = ClothesAddCount(Item.ItemId, Item.Count);
			if (Item.Count < 1)
			{
				return -1;
			}
			EnsureLoaded(locationName);
			AddInventoryArray(locationName, Location);
			lock (GetInventoryLock(locationName))
			{
				if (!isWarehouse && !CanFitEntireStack(locationName, Location, Item, MaxSlots))
				{
					return -1;
				}
			}
			ItemLedger.PlaceStatus placeStatus = new ItemLedger.PlaceStatus();
			List<ItemLedger.MutationSnap> snaps;
			if (Item.SqlId > 0)
			{
				int sqlId = Item.SqlId;
				string itemData = Item.Data;
				int itemPrice = Item.Price;
				try
				{
					snaps = await RunLedgerTransactionAsync("add_item", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, sqlId, locationName, Location, MaxSlots, stack: true, itemData, setData: true, itemPrice, placeStatus).ConfigureAwait(continueOnCapturedContext: false);
						return (list == null) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: placeStatus.Missing ? "fail:missing" : "fail:no_space") : (Snaps: list, ResultJson: null);
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"AddItemAsync ledger Exception: {arg}");
					snaps = null;
				}
				if (placeStatus.Missing)
				{
					return -2;
				}
				if (snaps == null || snaps.Count == 0)
				{
					if (isWarehouse && Item.Count > 0 && await AddItemWarehouseAsync(player, Item, 10000).ConfigureAwait(continueOnCapturedContext: false))
					{
						return 0;
					}
					return -1;
				}
				await ApplyLedgerMoveSnapsAsync(player, snaps).ConfigureAwait(continueOnCapturedContext: false);
				foreach (ItemLedger.MutationSnap item in snaps)
				{
					if (item != null && !item.Deleted && string.Equals(item.DataId, locationName, StringComparison.Ordinal) && string.Equals(item.Location, Location, StringComparison.Ordinal))
					{
						placed = item.SlotId;
					}
				}
				Item.Count = 0;
				Item.SqlId = 0;
				if (Location == "vehicle" && placed >= 0)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 90);
				}
				if (Location == "fastSlots" && placed >= 0)
				{
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
				}
				return (placed >= 0) ? placed : 0;
			}
			try
			{
				int countToPlace = Item.Count;
				ItemId itemId = Item.ItemId;
				string itemData2 = Item.Data;
				int itemPrice2 = Item.Price;
				snaps = await RunLedgerTransactionAsync("add_item", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, locationName, Location, itemId, countToPlace, itemData2, MaxSlots, stack: true, itemPrice2, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					return (!commitPlanResult.Ok) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason) : (Snaps: commitPlanResult.Snaps, ResultJson: null);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg2)
			{
				Log.Write($"AddItemAsync new-item ledger Exception: {arg2}");
				snaps = null;
			}
			if (snaps != null && snaps.Count > 0)
			{
				await ApplyLedgerMoveSnapsAsync(player, snaps).ConfigureAwait(continueOnCapturedContext: false);
				Item.Count = 0;
				foreach (ItemLedger.MutationSnap item2 in snaps)
				{
					if (item2 != null && !item2.Deleted)
					{
						placed = item2.SlotId;
					}
				}
				if (Location == "vehicle" && placed >= 0)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 90);
				}
				if (Location == "fastSlots" && placed >= 0)
				{
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
				}
				return placed;
			}
			if (isWarehouse && Item.Count > 0 && await AddItemWarehouseAsync(player, Item, 10000).ConfigureAwait(continueOnCapturedContext: false))
			{
				return 0;
			}
			return -1;
		}
		catch (Exception ex)
		{
			Log.Write("AddItemAsync Exception: " + ex.ToString());
			return placed;
		}
	}

	public static int AddNewItem(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int count = 1, string? ItemData = "", bool stack = true, int MaxSlots = 35, bool isInfo = true, int price = 0, bool addInWarehouse = false)
	{
		int remaining;
		return AddNewItem(player, locationName, Location, ItemId, count, out remaining, ItemData, stack, MaxSlots, isInfo, price, addInWarehouse);
	}

	public static int AddNewItem(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int count, out int remaining, string? ItemData = "", bool stack = true, int MaxSlots = 35, bool isInfo = true, int price = 0, bool addInWarehouse = false)
	{
		if (IsRageMainThread())
		{
			remaining = count;
			Log.Write($"AddNewItem refused on Main location={locationName} loc={Location} item={ItemId} count={count}");
			return -1;
		}
		(int, int) result = AddNewItemAsync(player, locationName, Location, ItemId, count, ItemData, stack, MaxSlots, isInfo, price, addInWarehouse).GetAwaiter().GetResult();
		remaining = result.Item2;
		return result.Item1;
	}

	public static async Task<(int Placed, int Remaining)> AddNewItemAsync(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int count, string? ItemData = "", bool stack = true, int MaxSlots = 35, bool isInfo = true, int price = 0, bool addInWarehouse = false)
	{
		int placed = -1;
		int remaining = count;
		try
		{
			if (count < 1)
			{
				count = ClothesAddCount(ItemId, count);
			}
			remaining = count;
			if (count < 1)
			{
				return (Placed: -1, Remaining: remaining);
			}
			if (ItemId == ItemId.shaver && string.IsNullOrEmpty(ItemData))
			{
				ItemData = "75";
			}
			if (BodyArmorCatalog.IsBodyArmor(ItemId))
			{
				ItemData = BodyArmorSerial.NormalizeItemData(ItemData ?? "", ItemId);
			}
			if (!CanAddItemId(ItemId))
			{
				return (Placed: -1, Remaining: remaining);
			}
			if (player != null && !player.IsCharacterData())
			{
				return (Placed: -1, Remaining: remaining);
			}
			if (locationName == null)
			{
				return (Placed: -1, Remaining: remaining);
			}
			EnsureLoaded(locationName);
			AddInventoryArray(locationName, Location);
			if (!addInWarehouse && !CanFitNewItemCount(locationName, Location, ItemId, remaining, price, MaxSlots, ItemData))
			{
				return (Placed: -1, Remaining: remaining);
			}
			List<ItemLedger.MutationSnap> snaps;
			try
			{
				int countToPlace = remaining;
				snaps = await RunLedgerTransactionAsync("add_new_item", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, locationName, Location, ItemId, countToPlace, ItemData, MaxSlots, stack, price, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					return (!commitPlanResult.Ok) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason) : (Snaps: commitPlanResult.Snaps, ResultJson: null);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"AddNewItemAsync ledger Exception: {arg}");
				snaps = null;
			}
			if (snaps != null && snaps.Count > 0)
			{
				await ItemRamHydrator.HydrateCommittedAsync(locationName, Location, snaps).ConfigureAwait(continueOnCapturedContext: false);
				remaining = 0;
				placed = snaps[snaps.Count - 1].SlotId;
				foreach (ItemLedger.MutationSnap item2 in snaps)
				{
					if (!item2.Deleted)
					{
						if (item2.RowVersion == 1)
						{
							OnAddItem((ItemId)item2.ItemId, item2.Data ?? "");
						}
						if (player != null)
						{
							InventoryItemData item = new InventoryItemData(item2.AutoId, ItemId, item2.Count, item2.Data, item2.SlotId)
							{
								Price = item2.Price
							};
							UpdatePlayerItemData(player, locationName, Location, item2.SlotId, item, isInfo);
							ItemsOtherUpdate(player, locationName, Location, item2.SlotId, item);
						}
					}
				}
			}
			else
			{
				if (!addInWarehouse || remaining <= 0 || !(player != null))
				{
					return (Placed: -1, Remaining: remaining);
				}
				if (await AddNewItemWarehouseAsync(player, ItemId, remaining, ItemData).ConfigureAwait(continueOnCapturedContext: false))
				{
					remaining = 0;
					placed = 0;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventoryThenSclad), 10000);
				}
			}
			int num = count;
			if ((ItemId == ItemId.Giftcoin || ItemId == ItemId.HalloweenCoin) && player != null && placed != -1)
			{
				try
				{
					TCoinsLogger.LogEventCoinOperation(player, "AddNewItem", num - remaining, ItemId.ToString(), $"Добавлено {num - remaining} в {Location}");
				}
				catch (Exception arg2)
				{
					Log.Write($"AddNewItem coin log Exception: {arg2}");
				}
			}
			try
			{
				if (Location == "vehicle" && placed != -1 && player != null)
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 90);
				}
				if (ItemId == ItemId.SimCard && placed != -1 && player != null)
				{
					Zdobich.TryComplete(player, zdobich_quests.SimCard);
				}
			}
			catch (Exception arg3)
			{
				Log.Write($"AddNewItem quest Exception: {arg3}");
			}
			return (Placed: placed, Remaining: remaining);
		}
		catch (Exception ex)
		{
			Log.Write("AddNewItemAsync Exception: " + ex.ToString());
			return (Placed: -1, Remaining: remaining);
		}
	}

	public static bool AddItemWarehouse(ExtPlayer player, InventoryItemData Item, int MaxSlots = 35)
	{
		if (IsRageMainThread())
		{
			Log.Write("AddItemWarehouse refused on Main item=" + ((Item != null) ? Item.ItemId.ToString() : "?"));
			return false;
		}
		return AddItemWarehouseAsync(player, Item, MaxSlots).GetAwaiter().GetResult();
	}

	public static async Task<bool> AddItemWarehouseAsync(ExtPlayer player, InventoryItemData Item, int MaxSlots = 35)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (Item == null || !CanAddItemId(Item.ItemId))
			{
				return false;
			}
			string locationName = $"warehouse_{characterData.UUID}";
			string Location = "warehouse";
			Item.Count = ClothesAddCount(Item.ItemId, Item.Count);
			if (Item.Count < 1)
			{
				return false;
			}
			AddInventoryArray(locationName, Location);
			List<ItemLedger.MutationSnap> snaps;
			if (Item.SqlId > 0)
			{
				int sqlId = Item.SqlId;
				string itemData = Item.Data;
				int itemPrice = Item.Price;
				try
				{
					snaps = await RunLedgerTransactionAsync("add_item_warehouse", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, sqlId, locationName, Location, MaxSlots, stack: true, itemData, setData: true, itemPrice).ConfigureAwait(continueOnCapturedContext: false);
						return (list == null) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_space") : (Snaps: list, ResultJson: null);
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"AddItemWarehouseAsync ledger Exception: {arg}");
					return false;
				}
				if (snaps == null || snaps.Count == 0)
				{
					return false;
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(snaps).ConfigureAwait(continueOnCapturedContext: false);
				Item.Count = 0;
				Item.SqlId = 0;
				return true;
			}
			try
			{
				int countToPlace = Item.Count;
				ItemId itemId = Item.ItemId;
				string itemData2 = Item.Data;
				int itemPrice2 = Item.Price;
				snaps = await RunLedgerTransactionAsync("add_item_warehouse", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, locationName, Location, itemId, countToPlace, itemData2, MaxSlots, stack: true, itemPrice2, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					return (!commitPlanResult.Ok) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason) : (Snaps: commitPlanResult.Snaps, ResultJson: null);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg2)
			{
				Log.Write($"AddItemWarehouseAsync new-item ledger Exception: {arg2}");
				return false;
			}
			if (snaps == null || snaps.Count == 0)
			{
				return false;
			}
			await InventoryDomainService.ApplyLocalProjectionAsync(snaps).ConfigureAwait(continueOnCapturedContext: false);
			foreach (ItemLedger.MutationSnap item in snaps)
			{
				if (!item.Deleted && item.RowVersion == 1)
				{
					OnAddItem((ItemId)item.ItemId, item.Data ?? "");
				}
			}
			Item.Count = 0;
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("AddItemWarehouseAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool AddNewItemWarehouse(ExtPlayer? player, ItemId ItemId, int count = 1, string? ItemData = "")
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			ItemId id = ItemId;
			int cnt = count;
			string data = ItemData;
			DeferOffMain(() => AddNewItemWarehouseAsync(p, id, cnt, data), "AddNewItemWarehouse");
			Log.Write($"AddNewItemWarehouse deferred on Main item={ItemId} count={count}");
			return false;
		}
		return AddNewItemWarehouseAsync(player, ItemId, count, ItemData).GetAwaiter().GetResult();
	}

	public static async Task<bool> AddNewItemWarehouseAsync(ExtPlayer? player, ItemId ItemId, int count = 1, string? ItemData = "")
	{
		try
		{
			if (ItemId == ItemId.shaver && string.IsNullOrEmpty(ItemData))
			{
				ItemData = "75";
			}
			if (BodyArmorCatalog.IsBodyArmor(ItemId))
			{
				ItemData = BodyArmorSerial.NormalizeItemData(ItemData ?? "", ItemId);
			}
			if (!CanAddItemId(ItemId))
			{
				return false;
			}
			if (player == null)
			{
				return false;
			}
			int uUID = player.GetUUID();
			string locationName = $"warehouse_{uUID}";
			string Location = "warehouse";
			AddInventoryArray(locationName, Location);
			List<ItemLedger.MutationSnap> snaps;
			try
			{
				snaps = await RunLedgerTransactionAsync("add_new_item_warehouse", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, locationName, Location, ItemId, count, ItemData, 10000, stack: true, 0, initializeFoodData: true).ConfigureAwait(continueOnCapturedContext: false);
					return (!commitPlanResult.Ok) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason) : (Snaps: commitPlanResult.Snaps, ResultJson: null);
				}).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"AddNewItemWarehouseAsync ledger Exception: {arg}");
				return false;
			}
			if (snaps == null || snaps.Count == 0)
			{
				return false;
			}
			await ItemRamHydrator.HydrateCommittedAsync(locationName, Location, snaps).ConfigureAwait(continueOnCapturedContext: false);
			foreach (ItemLedger.MutationSnap item in snaps)
			{
				if (!item.Deleted && item.RowVersion == 1)
				{
					OnAddItem((ItemId)item.ItemId, item.Data ?? "");
				}
			}
			string text = ItemsInfo[ItemId].Name;
			if (count > 1)
			{
				text = $"{text} (x{count})";
			}
			try
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999998, LangFunc.GetText(LangType.Ru, DataName.Posilka, text), ServerTime.NowMsk);
			}
			catch (Exception arg2)
			{
				Log.Write($"AddNewItemWarehouseAsync notify Exception: {arg2}");
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("AddNewItemWarehouseAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static void AddNewItemWarehouseThread(int uuid, ItemId ItemId, int count = 1, string ItemData = "", short SlotId = 0)
	{
		try
		{
			if (ItemId == ItemId.shaver && string.IsNullOrEmpty(ItemData))
			{
				ItemData = "75";
			}
			if (BodyArmorCatalog.IsBodyArmor(ItemId))
			{
				ItemData = BodyArmorSerial.NormalizeItemData(ItemData ?? "", ItemId);
			}
			if (CanAddItemId(ItemId))
			{
				string text = $"warehouse_{uuid}";
				string text2 = "warehouse";
				if (!EnsureWarehouseSlot(text, text2, ItemId, count, ItemData, ref SlotId, out InventoryItemData _))
				{
					Log.Write($"AddNewItemWarehouseThread: slot not found (loc={text}/{text2}/{SlotId})");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AddNewItemWarehouse Exception: {arg}");
		}
	}

	public static void AddNewItemWarehouseThread(ServerBD db, int uuid, ItemId ItemId, int count = 1, string ItemData = "", short SlotId = 0)
	{
		AddNewItemWarehouseThread(uuid, ItemId, count, ItemData, SlotId);
	}

	private static bool EnsureWarehouseSlot(string locationName, string location, ItemId itemId, int count, string itemData, ref short slotId, out InventoryItemData? slot)
	{
		if (IsRageMainThread())
		{
			slot = null;
			return false;
		}
		short slotId2 = slotId;
		(bool, short, InventoryItemData) result = EnsureWarehouseSlotAsync(locationName, location, itemId, count, itemData, slotId2).GetAwaiter().GetResult();
		slotId = result.Item2;
		slot = result.Item3;
		return result.Item1;
	}

	private static async Task<(bool Ok, short SlotId, InventoryItemData? Slot)> EnsureWarehouseSlotAsync(string locationName, string location, ItemId itemId, int count, string itemData, short slotId)
	{
		try
		{
			AddInventoryArray(locationName, location);
			List<ItemLedger.MutationSnap> snaps = await RunLedgerTransactionAsync("ensure_warehouse_slot", InventoryWriteChannel.OrderedBagKeys(locationName), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, locationName, location, itemId, count, itemData, 10000, stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
				return (!commitPlanResult.Ok) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason) : (Snaps: commitPlanResult.Snaps, ResultJson: null);
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (snaps == null || snaps.Count == 0)
			{
				return (Ok: false, SlotId: slotId, Slot: null);
			}
			await ItemRamHydrator.HydrateCommittedAsync(locationName, location, snaps).ConfigureAwait(continueOnCapturedContext: false);
			ItemLedger.MutationSnap mutationSnap = null;
			foreach (ItemLedger.MutationSnap item in snaps)
			{
				if (!item.Deleted)
				{
					if (item.RowVersion == 1)
					{
						OnAddItem((ItemId)item.ItemId, item.Data ?? "");
					}
					mutationSnap = item;
				}
			}
			if (mutationSnap == null)
			{
				return (Ok: false, SlotId: slotId, Slot: null);
			}
			slotId = mutationSnap.SlotId;
			if (!ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue(location, out var value2) || value2 == null || !value2.TryGetValue(slotId, out var value3) || value3 == null)
			{
				value3 = new InventoryItemData(mutationSnap.AutoId, itemId, count, itemData, slotId);
			}
			return (Ok: true, SlotId: slotId, Slot: value3);
		}
		catch (Exception arg)
		{
			Log.Write($"EnsureWarehouseSlotAsync ledger Exception: {arg}");
			return (Ok: false, SlotId: slotId, Slot: null);
		}
	}

	public static async Task<bool> AddSqlItemAsync(ExtPlayer? player, string? locationName, string Location, ItemId ItemId, int Index, int count = 1, string? ItemData = "", int price = 0)
	{
		try
		{
			if (locationName == null)
			{
				return false;
			}
			if (ItemId == ItemId.shaver && string.IsNullOrEmpty(ItemData))
			{
				ItemData = "75";
			}
			if (BodyArmorCatalog.IsBodyArmor(ItemId))
			{
				ItemData = BodyArmorSerial.NormalizeItemData(ItemData ?? "", ItemId);
			}
			if (!CanAddItemId(ItemId))
			{
				return false;
			}
			if (count < 1)
			{
				count = ClothesAddCount(ItemId, count);
			}
			if (count < 1)
			{
				return false;
			}
			SessionData sessionData = (((object)player != null) ? player.GetSessionData() : null);
			if (sessionData != null && !string.IsNullOrEmpty(sessionData.LastCacheItemData))
			{
				sessionData.LastCacheItemData = null;
			}
			AddInventoryArray(locationName, Location);
			List<ItemLedger.MutationSnap> snaps;
			try
			{
				snaps = await RunLedgerTransactionAsync("add_sql_item", InventoryWriteChannel.OrderedBagKeys(locationName), (MySqlConnection connection, MySqlTransaction tx) => ItemLedger.InsertFixedSlotAsync(connection, tx, locationName, Location, (short)Index, ItemId, count, ItemData, price)).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"AddSqlItemAsync ledger Exception: {arg}");
				return false;
			}
			if (snaps == null || snaps.Count == 0)
			{
				return false;
			}
			await ItemRamHydrator.HydrateCommittedAsync(locationName, Location, snaps).ConfigureAwait(continueOnCapturedContext: false);
			InventoryItemData inventoryItemData = null;
			foreach (ItemLedger.MutationSnap item in snaps)
			{
				if (!item.Deleted)
				{
					if (item.RowVersion == 1)
					{
						OnAddItem((ItemId)item.ItemId, item.Data ?? "");
					}
					inventoryItemData = new InventoryItemData(item.AutoId, ItemId, item.Count, item.Data, item.SlotId)
					{
						Price = item.Price
					};
				}
			}
			if (inventoryItemData == null)
			{
				return false;
			}
			OnSqlItemPersisted(player, locationName, Location, Index, inventoryItemData);
			return true;
		}
		catch (Exception arg2)
		{
			Log.Write($"AddSqlItemAsync Exception: {arg2}");
			return false;
		}
	}

	internal static void OnSqlItemPersisted(ExtPlayer? player, string? locationName, string? Location, int Index, InventoryItemData itemData)
	{
		if (player != null && locationName != null && Location != null && itemData != null)
		{
			BroadcastNewItem(player, locationName, Location, Index, itemData);
		}
	}

	private static void BroadcastNewItem(ExtPlayer player, string locationName, string Location, int Index, InventoryItemData itemData)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.IsCharacterData())
				{
					if (InventoryLocation != null && InventoryLocation.TryGetValue(Location, out string _))
					{
						ProjectPostCommitItemData(player2, Location, Index, itemData, send: true, isInfo: true);
					}
					else
					{
						List<ExtPlayer> inventoryOtherViewers = GetInventoryOtherViewers(locationName);
						if (inventoryOtherViewers != null)
						{
							foreach (ExtPlayer item in inventoryOtherViewers)
							{
								if (!(item == null) && item.IsCharacterData())
								{
									UpdatePlayerItemData(item, locationName, Location, Index, itemData);
								}
							}
							return;
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"BroadcastNewItem Exception: {arg}");
			}
		}, "BroadcastNewItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 5556);
	}

	public static ItemStruct? isItem(ExtPlayer player, string Location, ItemId ItemId, string? Data = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (ItemsData.ContainsKey(text) && ItemsData[text].ContainsKey(Location))
			{
				foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text][Location])
				{
					if (item.Value.ItemId == ItemId && (Data == null || (Data != null && Data == item.Value.Data)))
					{
						return new ItemStruct(Location, item.Key, item.Value);
					}
				}
			}
			if (Location == "inventory" && ItemsData.ContainsKey(text))
			{
				foreach (string key in ItemsData[text].Keys)
				{
					if ((key != "accessories" && key != "fastSlots") || (key == "accessories" && ItemsInfo[ItemId].functionType != newItemType.Clothes && ((ItemId != ItemId.BagWithDrill) & (ItemId != ItemId.BagWithMoney))))
					{
						continue;
					}
					foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[text][key])
					{
						if (item2.Value.ItemId == ItemId && (Data == null || (Data != null && Data == item2.Value.Data)))
						{
							return new ItemStruct(key, item2.Key, item2.Value);
						}
					}
				}
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("isItem Exception: " + ex.ToString());
			return null;
		}
	}

	public static ItemStruct? isItemAnyBodyArmor(ExtPlayer player, string Location)
	{
		foreach (ItemId allId in BodyArmorCatalog.AllIds)
		{
			ItemStruct itemStruct = isItem(player, Location, allId);
			if (itemStruct != null)
			{
				return itemStruct;
			}
		}
		return null;
	}

	public static ItemStruct? isItem(ExtPlayer player, string Location, int sqlId)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (ItemsData.ContainsKey(text) && ItemsData[text].ContainsKey(Location))
			{
				foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text][Location])
				{
					if (item.Value.SqlId == sqlId)
					{
						return new ItemStruct(Location, item.Key, item.Value);
					}
				}
			}
			if (Location == "inventory" && ItemsData.ContainsKey(text))
			{
				foreach (string key in ItemsData[text].Keys)
				{
					if (key != "accessories" && key != "fastSlots")
					{
						continue;
					}
					foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[text][key])
					{
						if (item2.Value.SqlId == sqlId)
						{
							return new ItemStruct(key, item2.Key, item2.Value);
						}
					}
				}
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("isItem Exception: " + ex.ToString());
			return null;
		}
	}

	public static int itemCount(ExtPlayer player, string Location, ItemId ItemId, string? Data = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			int num = 0;
			if (ItemsData.ContainsKey(text) && ItemsData[text].ContainsKey(Location))
			{
				foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text][Location])
				{
					if (item.Value.ItemId == ItemId && (Data == null || (Data != null && Data == item.Value.Data)))
					{
						num++;
					}
				}
			}
			if (Location == "inventory" && ItemsData.ContainsKey(text))
			{
				foreach (string key in ItemsData[text].Keys)
				{
					if ((key != "accessories" && key != "fastSlots") || (key == "accessories" && ItemsInfo[ItemId].functionType != newItemType.Clothes && ((ItemId != ItemId.BagWithDrill) & (ItemId != ItemId.BagWithMoney))))
					{
						continue;
					}
					foreach (KeyValuePair<int, InventoryItemData> item2 in ItemsData[text][key])
					{
						if (item2.Value.ItemId == ItemId && (Data == null || (Data != null && Data == item2.Value.Data)))
						{
							num++;
						}
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("isItem Exception: " + ex.ToString());
			return 0;
		}
	}

	public static ItemStruct? isItemOther(string locationName, ItemId ItemId, string? Data = null)
	{
		try
		{
			EnsureLoaded(locationName);
			if (!ItemsData.ContainsKey(locationName))
			{
				return null;
			}
			if (!ItemsData[locationName].ContainsKey("CarKey"))
			{
				return null;
			}
			foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[locationName]["CarKey"])
			{
				if (item.Value.ItemId == ItemId && (Data == null || (Data != null && Data == item.Value.Data)))
				{
					return new ItemStruct("vehicle", item.Key, item.Value);
				}
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("isItemOther Exception: " + ex.ToString());
			return null;
		}
	}

	public static int isFreeSlots(ExtPlayer player, ItemId ItemId, int count = 1, bool send = true, string Location = "inventory")
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			string text = $"char_{characterData.UUID}";
			AddInventoryArray(text, Location);
			if (!ItemsInfo.TryGetValue(ItemId, out ItemsInfo value))
			{
				if (send)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: предмет не найден в системе", 3000);
				}
				return 0;
			}
			if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) || value2 == null || !value2.TryGetValue(Location, out var value3) || value3 == null)
			{
				if (send)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: данные инвентаря не найдены", 3000);
				}
				return 0;
			}
			int maxSlots = GetMaxSlots(player, Location);
			int num = Math.Max(1, value.Stack);
			int num2 = 0;
			int num3 = 0;
			for (int i = 0; i < maxSlots; i++)
			{
				if (!(Location == "fastSlots") || i != 4 || ItemId == ItemId.Mask)
				{
					if (!value3.TryGetValue(i, out var value4) || value4.ItemId == ItemId.Debug)
					{
						num3++;
					}
					else if (value.Stack > 1 && value4.ItemId == ItemId && value4.Count < num)
					{
						num2 += num - value4.Count;
					}
				}
			}
			int num4 = ((value.Stack <= 1) ? num3 : (num2 + num3 * num));
			int num5 = ((num4 <= 0) ? (-1) : ((num4 < count) ? num4 : 0));
			if (send && num5 != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
			}
			return num5;
		}
		catch (Exception ex)
		{
			Log.Write("isFreeSlots Exception: " + ex.ToString());
			return 0;
		}
	}

	public static InventoryItemData GetItemDataBySqlId(string locationName, string Location, int SqlId)
	{
		try
		{
			EnsureLoaded(locationName);
			if (!ItemsData.ContainsKey(locationName))
			{
				return new InventoryItemData(0, ItemId.Debug, 0, "");
			}
			if (!ItemsData[locationName].ContainsKey(Location))
			{
				return new InventoryItemData(0, ItemId.Debug, 0, "");
			}
			foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[locationName][Location])
			{
				if (item.Value.SqlId == SqlId)
				{
					return item.Value;
				}
			}
			return new InventoryItemData(0, ItemId.Debug, 0, "");
		}
		catch (Exception ex)
		{
			Log.Write("GetItemDataBySqlId Exception: " + ex.ToString());
			return new InventoryItemData(0, ItemId.Debug, 0, "");
		}
	}

	public static Tuple<string, string, int, InventoryItemData>? FindItemBySqlId(ExtPlayer player, int sqlId)
	{
		try
		{
			if (sqlId <= 0)
			{
				return null;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (!ItemsData.ContainsKey(text))
			{
				return null;
			}
			string[] array = new string[3] { "inventory", "fastSlots", "accessories" };
			foreach (string text2 in array)
			{
				if (!ItemsData[text].ContainsKey(text2))
				{
					continue;
				}
				foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text][text2])
				{
					if (item.Value.SqlId == sqlId)
					{
						return new Tuple<string, string, int, InventoryItemData>(text, text2, item.Key, item.Value);
					}
				}
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Write("FindItemBySqlId Exception: " + ex.ToString());
			return null;
		}
	}

	public static int getCountToLacationItem(string locationName, string Location, ItemId ItemId, string? data = null)
	{
		try
		{
			EnsureLoaded(locationName);
			int num = 0;
			if (ItemsData.ContainsKey(locationName) && ItemsData[locationName].ContainsKey(Location))
			{
				foreach (InventoryItemData value in ItemsData[locationName][Location].Values)
				{
					if (value.ItemId != ItemId.Debug && value.ItemId == ItemId && (data == null || !(value.Data != data)))
					{
						num += ((value.Count < 1) ? 1 : value.Count);
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("getCountToLacationItem Exception: " + ex.ToString());
			return 0;
		}
	}

	public static int getCountItem(string locationName, ItemId ItemId, bool bagsToggled = true)
	{
		try
		{
			EnsureLoaded(locationName);
			int num = 0;
			int num2 = -1;
			if (ItemsData.ContainsKey(locationName))
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value in ItemsData[locationName].Values)
				{
					foreach (InventoryItemData value2 in value.Values)
					{
						if (value2.ItemId == ItemId.Bag)
						{
							num2 = value2.SqlId;
						}
						if (value2.ItemId != ItemId.Debug && value2.ItemId == ItemId)
						{
							num += ((value2.Count < 1) ? 1 : value2.Count);
						}
					}
				}
			}
			if (bagsToggled && num2 != -1 && ItemsData.ContainsKey($"backpack_{num2}") && ItemsData[$"backpack_{num2}"].ContainsKey("backpack"))
			{
				foreach (InventoryItemData value3 in ItemsData[$"backpack_{num2}"]["backpack"].Values)
				{
					if (value3.ItemId != ItemId.Debug && value3.ItemId == ItemId)
					{
						num += ((value3.Count < 1) ? 1 : value3.Count);
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("getCountItem Exception: " + ex.ToString());
			return 0;
		}
	}

	public static int getCountItem(string locationName, List<ItemId> ItemsId, bool bagsToggled = true)
	{
		try
		{
			EnsureLoaded(locationName);
			int num = 0;
			int num2 = -1;
			if (ItemsData.ContainsKey(locationName))
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value in ItemsData[locationName].Values)
				{
					foreach (InventoryItemData value2 in value.Values)
					{
						if (value2.ItemId == ItemId.Bag)
						{
							num2 = value2.SqlId;
						}
						if (value2.ItemId != ItemId.Debug && ItemsId.Contains(value2.ItemId))
						{
							num += ((value2.Count < 1) ? 1 : value2.Count);
						}
					}
				}
			}
			if (bagsToggled && num2 != -1 && ItemsData.ContainsKey($"backpack_{num2}") && ItemsData[$"backpack_{num2}"].ContainsKey("backpack"))
			{
				foreach (InventoryItemData value3 in ItemsData[$"backpack_{num2}"]["backpack"].Values)
				{
					if (value3.ItemId != ItemId.Debug && ItemsId.Contains(value3.ItemId))
					{
						num += ((value3.Count < 1) ? 1 : value3.Count);
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("getCountItem Exception: " + ex.ToString());
			return 0;
		}
	}

	public static int getCountItems(string locationName, ItemId itemId = ItemId.Debug)
	{
		try
		{
			int num = 0;
			int num2 = -1;
			if (ItemsData.ContainsKey(locationName))
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value in ItemsData[locationName].Values)
				{
					foreach (InventoryItemData value2 in value.Values)
					{
						if (value2.ItemId == ItemId.Bag)
						{
							num2 = value2.SqlId;
						}
						if (value2.ItemId != ItemId.Debug && (itemId == ItemId.Debug || itemId == value2.ItemId))
						{
							num += ((value2.Count < 1) ? 1 : value2.Count);
						}
					}
				}
			}
			if (num2 != -1 && ItemsData.ContainsKey($"backpack_{num2}") && ItemsData[$"backpack_{num2}"].ContainsKey("backpack"))
			{
				foreach (InventoryItemData value3 in ItemsData[$"backpack_{num2}"]["backpack"].Values)
				{
					if (value3.ItemId != ItemId.Debug && (itemId == ItemId.Debug || itemId == value3.ItemId))
					{
						num += ((value3.Count < 1) ? 1 : value3.Count);
					}
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("getCountItems Exception: " + ex.ToString());
			return 0;
		}
	}

	public static string getCountToStockItems(string locationName)
	{
		try
		{
			int num = 0;
			int num2 = 0;
			if (ItemsData.ContainsKey(locationName))
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value in ItemsData[locationName].Values)
				{
					foreach (InventoryItemData value2 in value.Values)
					{
						if (value2.ItemId != ItemId.Debug)
						{
							if (ItemsInfo[value2.ItemId].functionType == newItemType.Ammo)
							{
								num += ((value2.Count < 1) ? 1 : value2.Count);
							}
							else
							{
								num2++;
							}
						}
					}
				}
			}
			return $"Оружия: {num2} шт. | Патронов: {num} шт.";
		}
		catch (Exception ex)
		{
			Log.Write("getCountToStockItems Exception: " + ex.ToString());
			return "Оружия: 0 шт. | Патронов: 0 шт.";
		}
	}

	private static void SyncEquippedBodyArmorItemDataInternal(ExtPlayer player, int currentArmor, bool persistSql, bool notifyClient)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.CharacterData;
			if (characterData == null || characterData == null)
			{
				return;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("accessories", out var value2) || value2 == null || !value2.TryGetValue(7, out var value3) || value3 == null || !BodyArmorCatalog.IsBodyArmor(value3.ItemId))
			{
				return;
			}
			int maxArmor = BodyArmorCatalog.GetMaxArmor(value3.ItemId);
			currentArmor = BodyArmorCatalog.ResolveSyncArmorHp(player, value3.ItemId, currentArmor);
			string text2 = BodyArmorSerial.DataWithArmorHp(value3.Data ?? "", Math.Clamp(currentArmor, 0, maxArmor), maxArmor);
			if (text2 == value3.Data)
			{
				return;
			}
			value3.Data = text2;
			if (persistSql && value3.SqlId != 0)
			{
				string dataCopy = value3.Data;
				string loc = text;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						List<ItemLedger.MutationSnap> list = await LedgerUpdateDataInSlotAsync(loc, "accessories", 7, dataCopy).ConfigureAwait(continueOnCapturedContext: false);
						if (list != null && list.Count > 0)
						{
							await ItemRamHydrator.HydrateCommittedAsync(loc, "accessories", list).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg)
					{
						Log.Write($"SyncEquippedBodyArmorItemData persist Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SyncEquippedBodyArmorItemDataInternal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6064) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			if (notifyClient)
			{
				UpdatePlayerItemData(player, text, "accessories", 7, value3);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncEquippedBodyArmorItemData Exception: " + ex.ToString());
		}
	}

	public static void SyncAccessorySlot7BodyArmorSkinDisplayData(ExtPlayer player, bool persistSql, bool notifyClient)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.CharacterData;
			if (characterData == null || characterData == null)
			{
				return;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("accessories", out var value2) || value2 == null || !value2.TryGetValue(7, out var value3) || value3 == null || !BodyArmorCatalog.IsBodyArmor(value3.ItemId))
			{
				return;
			}
			int maxArmor = BodyArmorCatalog.GetMaxArmor(value3.ItemId);
			string text2 = ((value3.ItemId != ItemId.BodyArmorHeavyCriminal) ? (value3.Data ?? "") : BodyArmorSerial.StripArmorSkinFromItemData(value3.Data ?? "", maxArmor));
			if (text2 != value3.Data)
			{
				value3.Data = text2;
				if (persistSql && value3.SqlId != 0)
				{
					string dataCopy = value3.Data;
					string loc = text;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							List<ItemLedger.MutationSnap> list = await LedgerUpdateDataInSlotAsync(loc, "accessories", 7, dataCopy).ConfigureAwait(continueOnCapturedContext: false);
							if (list != null && list.Count > 0)
							{
								await ItemRamHydrator.HydrateCommittedAsync(loc, "accessories", list).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						catch (Exception arg)
						{
							Log.Write($"SyncAccessorySlot7BodyArmorSkinDisplayData persist Exception: {arg}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SyncAccessorySlot7BodyArmorSkinDisplayData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6115) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
			if (notifyClient)
			{
				UpdatePlayerItemData(player, text, "accessories", 7, value3);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncAccessorySlot7BodyArmorSkinDisplayData Exception: " + ex.ToString());
		}
	}

	private static void SyncLightCivilianBodyArmorSkinDisplayInStorage(ExtPlayer player, string storageLocationName, CharacterData characterData, bool notifyClient)
	{
		if (!ItemsData.TryGetValue(storageLocationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return;
		}
		foreach (KeyValuePair<string, ConcurrentDictionary<int, InventoryItemData>> item in value)
		{
			string key = item.Key;
			ConcurrentDictionary<int, InventoryItemData> value2 = item.Value;
			if (value2 == null)
			{
				continue;
			}
			foreach (KeyValuePair<int, InventoryItemData> item2 in value2)
			{
				InventoryItemData value3 = item2.Value;
				if (value3 != null && (value3.ItemId == ItemId.BodyArmor || value3.ItemId == ItemId.BodyArmorLightCriminal))
				{
					ArmorSkinInventoryDisplay.Apply(value3, characterData);
					if (notifyClient)
					{
						UpdatePlayerItemData(player, storageLocationName, key, item2.Key, value3);
					}
				}
			}
		}
	}

	public static void SyncAllLightCivilianBodyArmorSkinDisplayData(ExtPlayer player, bool notifyClient)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.CharacterData;
			if (characterData != null && characterData != null)
			{
				string text = $"char_{characterData.UUID}";
				EnsureLoaded(text);
				SyncLightCivilianBodyArmorSkinDisplayInStorage(player, text, characterData, notifyClient);
				InventoryItemData itemData = GetItemData(player, "accessories", 8);
				if (itemData != null && itemData.ItemId == ItemId.Bag && itemData.SqlId > 0)
				{
					string storageLocationName = $"backpack_{itemData.SqlId}";
					SyncLightCivilianBodyArmorSkinDisplayInStorage(player, storageLocationName, characterData, notifyClient);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncAllLightCivilianBodyArmorSkinDisplayData Exception: " + ex.ToString());
		}
	}

	public static void SyncEquippedBodyArmorItemData(ExtPlayer player, bool persistSql = true, bool notifyClient = false)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			int playerId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.IsCharacterData())
					{
						int currentArmor = ResolveEquippedBodyArmorHp(player2, player2.Armor);
						SyncEquippedBodyArmorItemDataInternal(player2, currentArmor, persistSql, notifyClient);
					}
				}
				catch (Exception ex2)
				{
					Log.Write("SyncEquippedBodyArmorItemData Task Exception: " + ex2.ToString());
				}
			}, "SyncEquippedBodyArmorItemData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6192);
		}
		catch (Exception ex)
		{
			Log.Write("SyncEquippedBodyArmorItemData Exception: " + ex.ToString());
		}
	}

	public static void SyncEquippedBodyArmorItemData(ExtPlayer player, int currentArmor, bool persistSql = true, bool notifyClient = false)
	{
		try
		{
			SyncEquippedBodyArmorItemDataInternal(player, currentArmor, persistSql, notifyClient);
		}
		catch (Exception ex)
		{
			Log.Write("SyncEquippedBodyArmorItemData Exception: " + ex.ToString());
		}
	}

	public static int ResolveEquippedBodyArmorHp(ExtPlayer player, int nativeArmor = -1)
	{
		if (player == null || !player.IsCharacterData())
		{
			return Math.Max(0, nativeArmor);
		}
		InventoryItemData itemData = GetItemData(player, "accessories", 7);
		if (!BodyArmorCatalog.IsBodyArmor(itemData.ItemId))
		{
			return Math.Max(0, nativeArmor);
		}
		int nativeArmor2 = ((nativeArmor >= 0) ? nativeArmor : (IsRageMainThread() ? player.Armor : 0));
		return GetBodyArmorHpForUnequip(player, player.GetSessionData(), itemData, nativeArmor2);
	}

	private static int GetBodyArmorHpForUnequip(ExtPlayer player, SessionData? sessionData, InventoryItemData item, int nativeArmor)
	{
		int maxArmor = BodyArmorCatalog.GetMaxArmor(item.ItemId);
		int num = Math.Clamp(nativeArmor, 0, maxArmor);
		int num2 = BodyArmorSerial.ParseArmorHpFromItemData(item?.Data ?? "", maxArmor);
		if (sessionData != null && sessionData.ArmorHealth >= 0)
		{
			int num3 = Math.Clamp(sessionData.ArmorHealth, 0, maxArmor);
			if (num > num3)
			{
				try
				{
					AnticheatTac.LogDetect(player, "armorCheat", $"{{\"native\":{num},\"tracked\":{num3},\"src\":\"unequip\"}}");
				}
				catch
				{
				}
				RestoreNativeArmor(num3);
			}
			return num3;
		}
		if (num2 >= 0)
		{
			if (num > num2)
			{
				try
				{
					AnticheatTac.LogDetect(player, "armorCheat", $"{{\"native\":{num},\"tracked\":{num2},\"src\":\"unequipData\"}}");
				}
				catch
				{
				}
				RestoreNativeArmor(num2);
				return num2;
			}
			return Math.Min(num, num2);
		}
		return num;
		void RestoreNativeArmor(int value)
		{
			if (IsRageMainThread())
			{
				Apply();
			}
			else
			{
				Trigger.SetMainTask(Apply, "GetBodyArmorHpForUnequip", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6254);
			}
			void Apply()
			{
				try
				{
					AnticheatTac.SetPlayerArmor(player, value);
				}
				catch
				{
				}
			}
		}
	}

	public static bool TryApplyArmorPlate(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			InventoryItemData itemData = GetItemData(player, "accessories", 7);
			if (!BodyArmorCatalog.IsBodyArmor(itemData.ItemId))
			{
				return false;
			}
			int maxArmor = BodyArmorCatalog.GetMaxArmor(itemData.ItemId);
			int num = BodyArmorSerial.ParseArmorHpFromItemData(itemData.Data ?? "", maxArmor);
			if (num < 0)
			{
				num = Math.Clamp(player.Armor, 0, maxArmor);
			}
			if (num >= maxArmor)
			{
				return false;
			}
			int num2 = (sessionData.ArmorHealth = Math.Min(num + 50, maxArmor));
			AnticheatTac.SetPlayerArmor(player, num2);
			SyncEquippedBodyArmorItemData(player, num2, persistSql: true, notifyClient: true);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("TryApplyArmorPlate Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool UpdateSqlItemData(string locationName, string Location, int SlotId, InventoryItemData item, ItemId ItemIdDell = ItemId.Debug)
	{
		if (IsRageMainThread())
		{
			InventoryItemData snap = CopyItem(item);
			DeferOffMain(() => UpdateSqlItemDataAsync(locationName, Location, SlotId, snap, ItemIdDell), "UpdateSqlItemData");
			Log.Write($"UpdateSqlItemData deferred on Main loc={locationName}/{Location}:{SlotId}");
			return false;
		}
		return UpdateSqlItemDataAsync(locationName, Location, SlotId, item, ItemIdDell).GetAwaiter().GetResult();
	}

	public static void OnAddItem(ItemId itemId, string data)
	{
		if (itemId == ItemId.SimCard)
		{
			int result = 0;
			if (int.TryParse(data, out result))
			{
				NeptuneEvo.Players.Phone.Sim.Repository.Add(result);
			}
		}
		if (itemId == ItemId.VehicleNumber)
		{
			VehicleManager.AddVehicleNumber(data);
		}
	}

	public static void OnDellItem(ItemId itemId, string? data)
	{
		if (itemId == ItemId.SimCard && int.TryParse(data, out var result))
		{
			NeptuneEvo.Players.Phone.Sim.Repository.Remove(result);
		}
		if (itemId == ItemId.VehicleNumber)
		{
			VehicleManager.RemoveVehicleNumber(data ?? "");
		}
	}

	public static async Task<bool> UpdateSqlItemDataAsync(string locationName, string Location, int SlotId, InventoryItemData item, ItemId ItemIdDell = ItemId.Debug, bool slotRepair = false, int? expectedSourceSlot = null)
	{
		_ = 2;
		try
		{
			if (item.SqlId <= 0)
			{
				return false;
			}
			if (item.ItemId == ItemId.Debug)
			{
				if (ItemIdDell == ItemId.Bag)
				{
					RemoveBackpackByBagSqlId(item.SqlId);
				}
				NeptuneEvo.Core.GameLog.Items($"deletedItem({item.SqlId})", locationName, (int)ItemIdDell, item.Count, item.Data ?? "");
				List<ItemLedger.MutationSnap> list = await LedgerDeleteSqlIdAsync(item.SqlId, locationName).ConfigureAwait(continueOnCapturedContext: false);
				if (list == null)
				{
					return false;
				}
				ItemRamHydrator.ClearAppliedVersion(item.SqlId);
				if (list.Count > 0)
				{
					await ItemRamHydrator.HydrateCommittedAsync(list[0].DataId, list[0].Location, list).ConfigureAwait(continueOnCapturedContext: false);
				}
				OnDellItem(ItemIdDell, item.Data);
				return true;
			}
			NeptuneEvo.Core.GameLog.Items($"updatedItem({item.SqlId})", locationName, (int)item.ItemId, item.Count, item.Data ?? "");
			return await LedgerPersistSqlIdAsync(locationName, Location, (short)SlotId, item, recoveryMove: false, slotRepair, expectedSourceSlot).ConfigureAwait(continueOnCapturedContext: false) != null;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateSqlItemDataAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static async Task<string?> AdminDeleteItemBySqlIdAsync(int sqlId)
	{
		try
		{
			if (sqlId <= 0)
			{
				return "item_not_found";
			}
			string dataId;
			string text;
			int num;
			ItemId itemIdDell;
			int count;
			string text2;
			using (MySqlCommand mySqlCommand = new MySqlCommand("SELECT `data_id`,`location`,`slotId`,`item_id`,`item_count`,`item_data` FROM `items_data` WHERE `auto_id`=@id LIMIT 1"))
			{
				mySqlCommand.Parameters.AddWithValue("@id", sqlId);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					return "item_not_found";
				}
				DataRow dataRow = dataTable.Rows[0];
				dataId = dataRow["data_id"]?.ToString() ?? "";
				text = dataRow["location"]?.ToString() ?? "";
				num = Convert.ToInt32(dataRow["slotId"] ?? ((object)(-1)));
				itemIdDell = (ItemId)Convert.ToInt32(dataRow["item_id"] ?? ((object)0));
				count = Convert.ToInt32(dataRow["item_count"] ?? ((object)0));
				text2 = ((dataRow["item_data"] == DBNull.Value) ? null : dataRow["item_data"]?.ToString());
			}
			if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(text))
			{
				return "item_not_found";
			}
			if (!TryEnsureLoaded(dataId))
			{
				return "delete_failed";
			}
			InventoryItemData item = new InventoryItemData(sqlId, ItemId.Debug, count, text2 ?? "", num);
			if (!(await UpdateSqlItemDataAsync(dataId, text, num, item, itemIdDell).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return "delete_failed";
			}
			if (dataId.StartsWith("marketStorage_", StringComparison.Ordinal))
			{
				NeptuneEvo.Businesses.MarketPlace.Manager.OnMarketStorageItemLeft(dataId, sqlId);
			}
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"AdminDeleteItemBySqlIdAsync Exception: {arg}");
			return "exception";
		}
	}

	public static void UpdatePlayerItemData(ExtPlayer? player, string locationName, string Location, int SlotId, InventoryItemData item, bool isInfo = false)
	{
		if (!IsRageMainThread())
		{
			InventoryItemData snap = CopyItem(item);
			CharacterData originalCharacter = player?.GetCharacterData();
			SessionData originalSession = player?.GetSessionData();
			if (originalCharacter == null || originalSession == null)
			{
				return;
			}
			Trigger.SetMainTask(() =>
			{
				if (player.GetCharacterData() == originalCharacter && player.GetSessionData() == originalSession)
				{
					UpdatePlayerItemData(player, locationName, Location, SlotId, snap, isInfo);
				}
			}, "UpdatePlayerItemData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6461);
			return;
		}
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || ((Location == "inventory" || Location == "accessories") && !string.Equals(locationName, $"char_{characterData.UUID}", StringComparison.Ordinal)))
			{
				return;
			}
			if (Location == "backpack")
			{
				InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(player, "accessories", 8);
				if (itemDataSlotOrEmpty == null || !string.Equals(locationName, $"backpack_{itemDataSlotOrEmpty.SqlId}", StringComparison.Ordinal))
				{
					return;
				}
			}
			if (Location != "backpack" && !InventoryLocation.ContainsKey(Location))
			{
				Location = "other";
			}
			if (Location == "other" && !IsInventoryOtherViewer(locationName, player))
			{
				return;
			}
			InventoryItemData inventoryItemData = new InventoryItemData(item.SqlId, item.ItemId, item.Count, item.Data, item.Index);
			inventoryItemData.Price = item.Price;
			inventoryItemData.Locked = item.Locked;
			if (inventoryItemData.ItemId == ItemId.CarKey)
			{
				inventoryItemData.Data = GetVehicleName(inventoryItemData.Data);
			}
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 != null)
			{
				ArmorSkinInventoryDisplay.Apply(inventoryItemData, characterData2);
			}
			string text = JsonConvert.SerializeObject(inventoryItemData);
			if (Location == "other")
			{
				text = WarehouseInventoryView.Slot(player, locationName, text);
			}
			string key = $"{player.Value}|{Location}|{SlotId}|{isInfo}";
			bool flag = inventoryItemData.ItemId == ItemId.Debug;
			if (!(Location != "other") || flag || !_lastUpdateSlotJson.TryGetValue(key, out string value) || !(value == text))
			{
				if ((Location == "other") | flag)
				{
					_lastUpdateSlotJson.TryRemove(key, out string _);
				}
				else
				{
					_lastUpdateSlotJson[key] = text;
				}
				ClientEvents.client_inventory_UpdateSlot(player, Location, SlotId, text, isInfo);
				if (Location == "inventory" && (inventoryItemData.ItemId == ItemId.Radio || inventoryItemData.ItemId == ItemId.Debug))
				{
					isRadio(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdatePlayerItemData Exception: " + ex.ToString());
		}
	}

	public static InventoryItemData GetItemData(ExtPlayer player, string Location, int SlotId)
	{
		try
		{
			if (Location == "trade" || Location == "with_trade")
			{
				return CopyItem(GetTradeViewItem(player, Location, SlotId));
			}
			string locationName = GetLocationName(player, Location);
			if (Trigger.IsOnMainThread && !FamilyWarehouses.CanUseBag(player, locationName))
			{
				return new InventoryItemData();
			}
			if (MedicalBagService.IsContainer(locationName) && !MedicalBagService.CanOpen(player, locationName))
			{
				return new InventoryItemData();
			}
			if (locationName != null)
			{
				string text = Location;
				if (Location == "other")
				{
					string[] array = locationName?.Split('_') ?? new string[0];
					text = ((array.Length != 0) ? array[0] : "inventory");
				}
				if (ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && text != null && value.TryGetValue(text, out var value2) && value2 != null && value2.TryGetValue(SlotId, out var value3))
				{
					return CopyItem(value3);
				}
			}
			return new InventoryItemData();
		}
		catch (Exception ex)
		{
			Log.Write("GetItemData Exception: " + ex.ToString());
			return new InventoryItemData();
		}
	}

	private static InventoryItemData CopyItem(InventoryItemData? Item)
	{
		if (Item == null)
		{
			return new InventoryItemData();
		}
		return new InventoryItemData(Item.SqlId, Item.ItemId, Item.Count, Item.Data, Item.Index)
		{
			Price = Item.Price,
			Locked = Item.Locked,
			LedgerRowVersion = Item.LedgerRowVersion
		};
	}

	private static InventoryItemData GetTradeViewItem(ExtPlayer player, string Location, int SlotId)
	{
		ItemsTrade itemsTrade = player.GetSessionData()?.ItemsTrade;
		if (itemsTrade == null)
		{
			return new InventoryItemData();
		}
		TradeOfferSlot tradeOfferSlot = null;
		if (Location == "trade")
		{
			tradeOfferSlot = itemsTrade.GetOffer(SlotId);
		}
		else if (Location == "with_trade")
		{
			tradeOfferSlot = (itemsTrade.Target?.GetSessionData())?.ItemsTrade?.GetOffer(SlotId);
		}
		if (tradeOfferSlot?.Snapshot == null)
		{
			return new InventoryItemData();
		}
		InventoryItemData inventoryItemData = CopyItem(tradeOfferSlot.Snapshot);
		inventoryItemData.Index = SlotId;
		return inventoryItemData;
	}

	private static bool IsTradeReservedSql(ExtPlayer player, int sqlId)
	{
		if (sqlId <= 0)
		{
			return false;
		}
		return (player.GetSessionData()?.ItemsTrade)?.IsSqlReserved(sqlId) ?? false;
	}

	private static bool IsTradeOfferLocation(string Location)
	{
		if (!(Location == "trade"))
		{
			return Location == "with_trade";
		}
		return true;
	}

	private static bool IsTradeReservableLocation(string Location)
	{
		if (!(Location == "inventory") && !(Location == "backpack"))
		{
			return Location == "fastSlots";
		}
		return true;
	}

	private static void PushTradeOfferSlot(ExtPlayer player, ExtPlayer? partner, int offerSlot, InventoryItemData item)
	{
		string locationName = GetLocationName(player, "inventory");
		UpdatePlayerItemData(player, locationName, "trade", offerSlot, item);
		if (partner != null && partner.IsCharacterData())
		{
			UpdatePlayerItemData(partner, locationName, "with_trade", offerSlot, item);
		}
	}

	private static void SetSourceSlotLocked(ExtPlayer player, string location, int slot, bool locked)
	{
		InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(player, location, slot);
		if (itemDataSlotOrEmpty.ItemId != ItemId.Debug)
		{
			itemDataSlotOrEmpty.Locked = locked;
			string locationName = GetLocationName(player, location);
			UpdatePlayerItemData(player, locationName, location, slot, itemDataSlotOrEmpty);
		}
	}

	private static void RejectReservedItem(ExtPlayer player, string location, int slot)
	{
		InventoryItemData itemData = GetItemData(player, location, slot);
		string locationName = GetLocationName(player, location);
		UpdatePlayerItemData(player, locationName, location, slot, itemData);
	}

	private static async Task<bool> TryReserveTradeSlotAsync(ExtPlayer player, string sourceLocation, int sourceSlot, int offerSlot)
	{
		ItemsTrade trade = player.GetSessionData()?.ItemsTrade;
		if (trade == null || trade.Status != 0)
		{
			return false;
		}
		if (!IsTradeReservableLocation(sourceLocation))
		{
			return false;
		}
		if (offerSlot < 0)
		{
			offerSlot = trade.FirstFreeOfferSlot();
		}
		if (offerSlot < 0 || offerSlot >= 8)
		{
			return false;
		}
		if (trade.GetOffer(offerSlot) != null)
		{
			return false;
		}
		InventoryItemData item = GetItemDataSlotOrEmpty(player, sourceLocation, sourceSlot);
		if (item.ItemId == ItemId.Debug || item.SqlId <= 0)
		{
			return false;
		}
		if (trade.IsSqlReserved(item.SqlId))
		{
			return false;
		}
		int num = player.GetCharacterData()?.UUID ?? 0;
		if (num <= 0)
		{
			return false;
		}
		if (await TradeSessionStore.AppendItemOfferAsync(trade.SessionId, num, offerSlot, item.SqlId, (short)item.ItemId, item.Count, sourceLocation, sourceSlot).ConfigureAwait(continueOnCapturedContext: false) <= 0)
		{
			return false;
		}
		InventoryItemData inventoryItemData = CopyItem(item);
		inventoryItemData.Index = offerSlot;
		inventoryItemData.Locked = false;
		trade.Offers[offerSlot] = new TradeOfferSlot
		{
			SqlId = item.SqlId,
			SourceLocation = sourceLocation,
			SourceSlot = sourceSlot,
			Count = item.Count,
			Snapshot = inventoryItemData
		};
		SetSourceSlotLocked(player, sourceLocation, sourceSlot, locked: true);
		PushTradeOfferSlot(player, trade.Target, offerSlot, inventoryItemData);
		return true;
	}

	private static async Task UnreserveTradeSlotAsync(ExtPlayer player, int offerSlot)
	{
		ItemsTrade trade = player.GetSessionData()?.ItemsTrade;
		if (trade == null)
		{
			return;
		}
		TradeOfferSlot offer = trade.GetOffer(offerSlot);
		if (offer != null)
		{
			int num = player.GetCharacterData()?.UUID ?? 0;
			if (num > 0 && await TradeSessionStore.AppendRemoveItemOfferAsync(trade.SessionId, num, offerSlot, offer.SqlId).ConfigureAwait(continueOnCapturedContext: false) > 0)
			{
				trade.Offers[offerSlot] = null;
				SetSourceSlotLocked(player, offer.SourceLocation, offer.SourceSlot, locked: false);
				PushTradeOfferSlot(player, trade.Target, offerSlot, new InventoryItemData());
			}
		}
	}

	private static void UnlockTradeOffers(ExtPlayer player)
	{
		ItemsTrade itemsTrade = player.GetSessionData()?.ItemsTrade;
		if (itemsTrade == null)
		{
			return;
		}
		ExtPlayer target = itemsTrade.Target;
		for (int i = 0; i < 8; i++)
		{
			TradeOfferSlot tradeOfferSlot = itemsTrade.Offers[i];
			if (tradeOfferSlot != null)
			{
				SetSourceSlotLocked(player, tradeOfferSlot.SourceLocation, tradeOfferSlot.SourceSlot, locked: false);
				PushTradeOfferSlot(player, target, i, new InventoryItemData());
			}
		}
		itemsTrade.ClearOffers();
	}

	public static void DetachTradeUi(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ItemsTrade != null)
			{
				sessionData.ItemsTrade = null;
				ClientEvents.client_inventory_Close(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DetachTradeUi Exception: {arg}");
		}
	}

	public static void AbortTradeIdle(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ItemsTrade == null)
			{
				return;
			}
			ItemsTrade itemsTrade = sessionData.ItemsTrade;
			if (itemsTrade.Status == 3)
			{
				return;
			}
			ExtPlayer target = itemsTrade.Target;
			long sessionId = itemsTrade.SessionId;
			UnlockTradeOffers(player);
			sessionData.ItemsTrade = null;
			ClientEvents.client_inventory_Close(player);
			InitInventory(player);
			if (target != null && target.IsCharacterData())
			{
				SessionData sessionData2 = target.GetSessionData();
				UnlockTradeOffers(target);
				if (sessionData2 != null)
				{
					sessionData2.ItemsTrade = null;
					ClientEvents.client_inventory_Close(target);
				}
				InitInventory(target);
			}
			if (sessionId > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await TradeSessionStore.CancelAsync(sessionId, "closed").ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"AbortTradeIdle CancelAsync Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AbortTradeIdle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6734) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AbortTradeIdle Exception: {arg}");
		}
	}

	private static async Task<bool> HandleTradeMoveAsync(ExtPlayer player, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId)
	{
		if (selectLocation == "with_trade" || hoverLocation == "with_trade")
		{
			return true;
		}
		if (selectLocation != "trade" && hoverLocation != "trade")
		{
			return false;
		}
		ItemsTrade itemsTrade = player.GetSessionData()?.ItemsTrade;
		if (itemsTrade == null || itemsTrade.Status != 0)
		{
			return true;
		}
		if (selectLocation != "trade" && hoverLocation == "trade")
		{
			await TryReserveTradeSlotAsync(player, selectLocation, selectSlotId, hoverSlotId).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		if (selectLocation == "trade" && hoverLocation != "trade")
		{
			await UnreserveTradeSlotAsync(player, selectSlotId).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		TradeOfferSlot offer = itemsTrade.GetOffer(selectSlotId);
		TradeOfferSlot offer2 = itemsTrade.GetOffer(hoverSlotId);
		itemsTrade.Offers[selectSlotId] = offer2;
		itemsTrade.Offers[hoverSlotId] = offer;
		if (offer2 != null)
		{
			offer2.Snapshot.Index = selectSlotId;
		}
		if (offer != null)
		{
			offer.Snapshot.Index = hoverSlotId;
		}
		PushTradeOfferSlot(player, itemsTrade.Target, selectSlotId, offer2?.Snapshot ?? new InventoryItemData());
		PushTradeOfferSlot(player, itemsTrade.Target, hoverSlotId, offer?.Snapshot ?? new InventoryItemData());
		return true;
	}

	private static int CountInventoryOccupied(ExtPlayer player, bool excludeReserved)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return InventoryMaxSlots["inventory"];
		}
		string text = $"char_{characterData.UUID}";
		EnsureLoaded(text);
		if (!ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("inventory", out var value2) || value2 == null)
		{
			return 0;
		}
		ItemsTrade itemsTrade = player.GetSessionData()?.ItemsTrade;
		int num = 0;
		foreach (InventoryItemData value3 in value2.Values)
		{
			if (value3 != null && value3.ItemId != ItemId.Debug && (!excludeReserved || itemsTrade == null || !itemsTrade.IsSqlReserved(value3.SqlId)))
			{
				num++;
			}
		}
		return num;
	}

	private static int FindFreeInventorySlot(string locationName, HashSet<int>? reserved = null, HashSet<int>? soonFree = null)
	{
		AddInventoryArray(locationName, "inventory");
		if (!ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("inventory", out var value2) || value2 == null)
		{
			return -1;
		}
		int num = InventoryMaxSlots["inventory"];
		for (int i = 0; i < num; i++)
		{
			if (reserved == null || !reserved.Contains(i))
			{
				if (!value2.TryGetValue(i, out var value3) || value3 == null || value3.ItemId == ItemId.Debug)
				{
					return i;
				}
				if (soonFree != null && soonFree.Contains(i))
				{
					return i;
				}
			}
		}
		return -1;
	}

	private static HashSet<int> CollectSoonFreeInventorySlots(ItemsTrade trade)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (trade == null)
		{
			return hashSet;
		}
		for (int i = 0; i < 8; i++)
		{
			TradeOfferSlot offer = trade.GetOffer(i);
			if (offer != null && offer.SourceLocation == "inventory")
			{
				hashSet.Add(offer.SourceSlot);
			}
		}
		return hashSet;
	}

	private static int GetTradeBattlePassRewardId(ItemId itemId)
	{
		switch (itemId)
		{
		case ItemId.Rose:
			return 75;
		case ItemId.Pizza:
			return 52;
		case ItemId.PitStopToast:
		case ItemId.LegacyPitStopToast:
			return 122;
		case ItemId.Beer:
			return 37;
		case ItemId.eCola:
			return 139;
		case ItemId.Sprunk:
			return 140;
		case ItemId.Burger:
			return 141;
		case ItemId.Sandwich:
			return 142;
		case ItemId.HealthKit:
			return 143;
		case ItemId.Note:
			return 144;
		case ItemId.Revolver:
			return 41;
		case ItemId.Drugs:
			return 54;
		case ItemId.Wrench:
			return 131;
		default:
			return 0;
		}
	}

	private static async Task TryGrantTradeBattlePassRewardAsync(ExtPlayer player, long sessionId, string effectType, int uuid, int rewardId, int index)
	{
		if (rewardId > 0 && index >= 0 && !(await TradeSideEffectGrants.ShouldSkipForLegacyAsync(sessionId, effectType, rewardId).ConfigureAwait(continueOnCapturedContext: false)) && await TradeSideEffectGrants.TryClaimAsync(sessionId, effectType, rewardId, uuid, index).ConfigureAwait(continueOnCapturedContext: false))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, rewardId);
			}, "TryGrantTradeBattlePassRewardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6878).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task TryGrantTradeDealBattlePassRewardAsync(ExtPlayer player, long sessionId, string effectType, int uuid)
	{
		if (!(await TradeSideEffectGrants.ShouldSkipForLegacyAsync(sessionId, effectType, 72).ConfigureAwait(continueOnCapturedContext: false)) && await TradeSideEffectGrants.TryClaimDealAsync(sessionId, effectType, uuid).ConfigureAwait(continueOnCapturedContext: false))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 72);
			}, "TryGrantTradeDealBattlePassRewardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 6892).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<(bool Ok, bool Replayed, List<(TradeOfferSlot offer, int destSlot)> MovedToTarget, List<(TradeOfferSlot offer, int destSlot)> MovedToPlayer)> TryConfirmTradeAtomicAsync(ExtPlayer player, ExtPlayer target, ItemsTrade playerTrade, ItemsTrade targetTrade, long playerTradeMoney, long targetTradeMoney)
	{
		(bool, bool, List<(TradeOfferSlot, int)>, List<(TradeOfferSlot, int)>) empty = (false, false, new List<(TradeOfferSlot, int)>(), new List<(TradeOfferSlot, int)>());
		CharacterData characterData = player.GetCharacterData();
		CharacterData characterData2 = target.GetCharacterData();
		if (characterData == null || characterData2 == null)
		{
			return empty;
		}
		int playerUuid = characterData.UUID;
		int targetUuid = characterData2.UUID;
		string playerName = $"char_{playerUuid}";
		string targetName = $"char_{targetUuid}";
		AddInventoryArray(playerName, "inventory");
		AddInventoryArray(targetName, "inventory");
		List<ItemLedger.TradeTransferLeg> legs = new List<ItemLedger.TradeTransferLeg>();
		List<(TradeOfferSlot offer, int destSlot)> plannedToTarget = new List<(TradeOfferSlot, int)>();
		List<(TradeOfferSlot offer, int destSlot)> plannedToPlayer = new List<(TradeOfferSlot, int)>();
		for (int i = 0; i < 8; i++)
		{
			TradeOfferSlot offer = playerTrade.GetOffer(i);
			if (offer != null)
			{
				string text = GetLocationName(player, offer.SourceLocation) ?? playerName;
				string text2 = offer.SourceLocation;
				if (text2 == "other")
				{
					string[] array = text.Split('_');
					text2 = ((array.Length != 0) ? array[0] : "inventory");
				}
				legs.Add(new ItemLedger.TradeTransferLeg
				{
					SourceDataId = text,
					SourceLocation = text2,
					SourceSlot = (short)offer.SourceSlot,
					ExpectedSqlId = offer.SqlId,
					ExpectedCount = offer.Count,
					TargetDataId = targetName,
					TargetLocation = "inventory",
					TargetSlot = 0
				});
				plannedToTarget.Add((offer, 0));
			}
		}
		for (int j = 0; j < 8; j++)
		{
			TradeOfferSlot offer2 = targetTrade.GetOffer(j);
			if (offer2 != null)
			{
				string text3 = GetLocationName(target, offer2.SourceLocation) ?? targetName;
				string text4 = offer2.SourceLocation;
				if (text4 == "other")
				{
					string[] array2 = text3.Split('_');
					text4 = ((array2.Length != 0) ? array2[0] : "inventory");
				}
				legs.Add(new ItemLedger.TradeTransferLeg
				{
					SourceDataId = text3,
					SourceLocation = text4,
					SourceSlot = (short)offer2.SourceSlot,
					ExpectedSqlId = offer2.SqlId,
					ExpectedCount = offer2.Count,
					TargetDataId = playerName,
					TargetLocation = "inventory",
					TargetSlot = 0
				});
				plannedToPlayer.Add((offer2, 0));
			}
		}
		long sessionId = playerTrade.SessionId;
		string playerToken = playerTrade.ConfirmToken;
		string targetToken = targetTrade.ConfirmToken;
		if (sessionId <= 0 || sessionId != targetTrade.SessionId || string.IsNullOrEmpty(playerToken) || string.IsNullOrEmpty(targetToken))
		{
			return empty;
		}
		string[] keys = new string[5]
		{
			InventoryWriteChannel.BagKey(playerName),
			InventoryWriteChannel.BagKey(targetName),
			EconomyWriteCoordinator.Character(Math.Min(playerUuid, targetUuid)),
			EconomyWriteCoordinator.Character(Math.Max(playerUuid, targetUuid)),
			TradeSessionStore.SessionGate(sessionId)
		};
		(bool, bool) tuple;
		try
		{
			tuple = await EconomyWriteCoordinator.RunAsync(keys, async () =>
			{
				string text5 = await TradeSessionStore.GetStatusAsync(sessionId).ConfigureAwait(continueOnCapturedContext: false);
				if (text5 != null && TradeSessionStore.IsCommitted(text5))
				{
					await SyncTradeCashFromSqlAsync(playerUuid, targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					return (true, true);
				}
				long playerMoneyAfter = 0L;
				long targetMoneyAfter = 0L;
				bool moneyTouched = false;
				bool replayed = false;
				bool staleTrade = false;
				List<ItemLedger.MutationSnap> snaps;
				try
				{
					snaps = await RunLedgerTransactionAsync("trade_commit", InventoryWriteChannel.OrderedBagKeys(playerName, targetName), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						TradeCommitGate gate = await TradeSessionStore.BeginCommitInTxAsync(connection, tx, sessionId, playerUuid, playerToken, targetUuid, targetToken).ConfigureAwait(continueOnCapturedContext: false);
						if (!gate.Ok)
						{
							throw new InvalidOperationException("trade_gate_" + gate.Error);
						}
						if (gate.Replayed)
						{
							replayed = true;
							return new List<ItemLedger.MutationSnap>();
						}
						await Money.FlushMoneyHeldAsync(playerUuid).ConfigureAwait(continueOnCapturedContext: false);
						await Money.FlushMoneyHeldAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
						TradeSessionSnapshot snapshot = gate.Snapshot;
						if (!TradeSessionStore.LegsMatchOffers(snapshot, legs, playerUuid, targetUuid))
						{
							throw new InvalidOperationException("trade_offer_drift");
						}
						if (snapshot.MoneyOf(playerUuid) != playerTradeMoney || snapshot.MoneyOf(targetUuid) != targetTradeMoney)
						{
							throw new InvalidOperationException("trade_money_drift");
						}
						if (playerTradeMoney > 0)
						{
							PeerCashTransferOutcome peerCashTransferOutcome = await PeerTransferStore.PeerCashTransferInTx(connection, tx, playerUuid, targetUuid, playerTradeMoney, $"trade:{sessionId}:cash:{playerUuid}:{targetUuid}", "trade").ConfigureAwait(continueOnCapturedContext: false);
							if (!peerCashTransferOutcome.Ok)
							{
								throw new InvalidOperationException("soft:trade_money_player");
							}
							playerMoneyAfter = peerCashTransferOutcome.FromBalanceAfter;
							targetMoneyAfter = peerCashTransferOutcome.ToBalanceAfter;
							moneyTouched = true;
						}
						if (targetTradeMoney > 0)
						{
							PeerCashTransferOutcome peerCashTransferOutcome2 = await PeerTransferStore.PeerCashTransferInTx(connection, tx, targetUuid, playerUuid, targetTradeMoney, $"trade:{sessionId}:cash:{targetUuid}:{playerUuid}", "trade").ConfigureAwait(continueOnCapturedContext: false);
							if (!peerCashTransferOutcome2.Ok)
							{
								throw new InvalidOperationException("soft:trade_money_target");
							}
							targetMoneyAfter = peerCashTransferOutcome2.FromBalanceAfter;
							playerMoneyAfter = peerCashTransferOutcome2.ToBalanceAfter;
							moneyTouched = true;
						}
						List<ItemLedger.MutationSnap> moved;
						try
						{
							List<ItemLedger.MutationSnap> list = ((legs.Count != 0) ? (await ItemLedger.TradeTransferAsync(connection, tx, legs).ConfigureAwait(continueOnCapturedContext: false)) : new List<ItemLedger.MutationSnap>());
							moved = list;
						}
						catch (InventoryPlanFailedException ex2) when (ex2.Reason == "stale_slot")
						{
							staleTrade = true;
							throw;
						}
						string resultJson = (moneyTouched ? $"{{\"money\":{{\"{playerUuid}\":{playerMoneyAfter},\"{targetUuid}\":{targetMoneyAfter}}},\"items\":{legs.Count}}}" : $"{{\"items\":{legs.Count}}}");
						await TradeSessionStore.CompleteCommitInTxAsync(connection, tx, sessionId, moneyTouched ? ($"{{\"from\":{playerUuid},\"to\":{targetUuid}," + $"\"player_amount\":{playerTradeMoney},\"target_amount\":{targetTradeMoney}}}") : null, (legs.Count > 0) ? $"{{\"legs\":{legs.Count}}}" : null, resultJson, TradeSessionStore.BuildSideEffectPayload(playerUuid, targetUuid, playerTradeMoney, plannedToTarget.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId)), TradeSessionStore.BuildSideEffectPayload(targetUuid, playerUuid, targetTradeMoney, plannedToPlayer.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId))).ConfigureAwait(continueOnCapturedContext: false);
						return moved;
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (InvalidOperationException ex) when (ex.Message != null && ex.Message.StartsWith("soft:", StringComparison.Ordinal))
				{
					return (false, false);
				}
				catch (Exception arg2)
				{
					Log.Write($"TryConfirmTradeAtomicAsync Exception: {arg2}");
					return (false, false);
				}
				if (snaps == null)
				{
					if (staleTrade)
					{
						await RefreshLedgerBagsAsync(legs.Select((ItemLedger.TradeTransferLeg x) => (SourceDataId: x.SourceDataId, SourceLocation: x.SourceLocation))).ConfigureAwait(continueOnCapturedContext: false);
					}
					return (false, false);
				}
				if (replayed)
				{
					await SyncTradeCashFromSqlAsync(playerUuid, targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					return (true, true);
				}
				if (moneyTouched)
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(playerUuid, playerMoneyAfter);
					EconomyRamProjection.SyncMoneyFromSqlHeld(targetUuid, targetMoneyAfter);
				}
				await ApplyLedgerMoveSnapsAsync(player, snaps).ConfigureAwait(continueOnCapturedContext: false);
				await ApplyLedgerMoveSnapsAsync(target, snaps).ConfigureAwait(continueOnCapturedContext: false);
				await TradeSessionStore.MarkProjectedAsync(sessionId).ConfigureAwait(continueOnCapturedContext: false);
				return (true, false);
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryConfirmTradeAtomicAsync gate Exception: {arg}");
			tuple = (false, false);
		}
		if (!tuple.Item1)
		{
			return empty;
		}
		for (int num = 0; num < plannedToTarget.Count; num++)
		{
			plannedToTarget[num] = (plannedToTarget[num].offer, legs[num].TargetSlot);
		}
		for (int num2 = 0; num2 < plannedToPlayer.Count; num2++)
		{
			plannedToPlayer[num2] = (plannedToPlayer[num2].offer, legs[plannedToTarget.Count + num2].TargetSlot);
		}
		return (Ok: true, Replayed: tuple.Item2, MovedToTarget: plannedToTarget, MovedToPlayer: plannedToPlayer);
	}

	private static async Task SyncTradeCashFromSqlAsync(int playerUuid, int targetUuid)
	{
		using MySqlCommand read = new MySqlCommand("SELECT `uuid`,`money` FROM `characters` WHERE `uuid` IN (@a,@b)");
		read.Parameters.AddWithValue("@a", playerUuid);
		read.Parameters.AddWithValue("@b", targetUuid);
		using DataTable dataTable = await MySQL.QueryReadAsync(read).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			return;
		}
		foreach (object? row in dataTable.Rows)
		{
			if (row is DataRow dataRow)
			{
				object obj = dataRow["uuid"];
				object obj2 = dataRow["money"];
				bool flag = ((obj == null || obj is DBNull) ? true : false);
				bool flag2 = flag;
				if (!flag2)
				{
					bool flag3 = ((obj2 == null || obj2 is DBNull) ? true : false);
					flag2 = flag3;
				}
				if (!flag2)
				{
					int uuid = Convert.ToInt32(obj);
					long money = Convert.ToInt64(obj2);
					EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, money);
				}
			}
		}
	}

	private static bool CanConfirmTradeOffers(ExtPlayer player, ExtPlayer target, ItemsTrade playerTrade, ItemsTrade targetTrade)
	{
		if (CountInventoryOccupied(target, excludeReserved: true) + playerTrade.OfferCount > InventoryMaxSlots["inventory"])
		{
			return false;
		}
		if (CountInventoryOccupied(player, excludeReserved: true) + targetTrade.OfferCount > InventoryMaxSlots["inventory"])
		{
			return false;
		}
		for (int i = 0; i < 8; i++)
		{
			TradeOfferSlot offer = playerTrade.GetOffer(i);
			if (offer != null)
			{
				InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(player, offer.SourceLocation, offer.SourceSlot);
				if (itemDataSlotOrEmpty.ItemId == ItemId.Debug || itemDataSlotOrEmpty.SqlId != offer.SqlId || itemDataSlotOrEmpty.Count != offer.Count)
				{
					return false;
				}
			}
		}
		for (int j = 0; j < 8; j++)
		{
			TradeOfferSlot offer2 = targetTrade.GetOffer(j);
			if (offer2 != null)
			{
				InventoryItemData itemDataSlotOrEmpty2 = GetItemDataSlotOrEmpty(target, offer2.SourceLocation, offer2.SourceSlot);
				if (itemDataSlotOrEmpty2.ItemId == ItemId.Debug || itemDataSlotOrEmpty2.SqlId != offer2.SqlId || itemDataSlotOrEmpty2.Count != offer2.Count)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static InventoryItemData GetItemDataSlotOrEmpty(ExtPlayer player, string Location, int SlotId)
	{
		try
		{
			if (Location == "trade" || Location == "with_trade")
			{
				return GetTradeViewItem(player, Location, SlotId);
			}
			string locationName = GetLocationName(player, Location);
			if (MedicalBagService.IsContainer(locationName) && !MedicalBagService.CanOpen(player, locationName))
			{
				return new InventoryItemData();
			}
			string text = Location;
			if (Location == "other")
			{
				string[] array = locationName?.Split('_') ?? new string[0];
				text = ((array.Length != 0) ? array[0] : "inventory");
			}
			if (locationName != null && IsLocationReady(locationName) && ItemsData.TryGetRaw(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && text != null && value.TryGetValue(text, out var value2) && value2 != null && value2.TryGetValue(SlotId, out var value3))
			{
				return value3;
			}
			return new InventoryItemData();
		}
		catch (Exception ex)
		{
			Log.Write("GetItemDataSlotOrEmpty Exception: " + ex.ToString());
			return new InventoryItemData();
		}
	}

	public static List<InventoryItemData>? GetPlayerInventoryItems(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			List<InventoryItemData> list = new List<InventoryItemData>();
			if (ItemsData.ContainsKey(text) && ItemsData[text].ContainsKey("inventory"))
			{
				foreach (InventoryItemData value in ItemsData[text]["inventory"].Values)
				{
					if (value.ItemId != ItemId.Debug)
					{
						list.Add(value);
					}
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetPlayerInventoryItems Exception: " + ex.ToString());
			return null;
		}
	}

	public static List<InventoryItemData>? GetFastSlotItems(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return null;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			List<InventoryItemData> list = new List<InventoryItemData>();
			if (ItemsData.ContainsKey(text) && ItemsData[text].ContainsKey("fastSlots"))
			{
				foreach (InventoryItemData value in ItemsData[text]["fastSlots"].Values)
				{
					if (value.ItemId != ItemId.Debug)
					{
						list.Add(value);
					}
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetFastSlotItems Exception: " + ex.ToString());
			return null;
		}
	}

	public static List<InventoryItemData>? GetBackpackItems(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return null;
			}
			InventoryItemData itemData = GetItemData(player, "accessories", 8);
			if (itemData.ItemId != ItemId.Bag)
			{
				return null;
			}
			string key = $"backpack_{itemData.SqlId}";
			List<InventoryItemData> list = new List<InventoryItemData>();
			if (ItemsData.ContainsKey(key) && ItemsData[key].ContainsKey("backpack"))
			{
				foreach (InventoryItemData value in ItemsData[key]["backpack"].Values)
				{
					if (value.ItemId != ItemId.Debug)
					{
						list.Add(value);
					}
				}
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("GetBackpackItems Exception: " + ex.ToString());
			return null;
		}
	}

	public static bool IsWeapon(ItemId itemId)
	{
		try
		{
			if (itemId == ItemId.Debug)
			{
				return false;
			}
			if (!ItemsInfo.ContainsKey(itemId))
			{
				return false;
			}
			ItemsInfo itemsInfo = ItemsInfo[itemId];
			return itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons;
		}
		catch (Exception ex)
		{
			Log.Write("IsWeapon Exception: " + ex.ToString());
			return false;
		}
	}

	public static void SetItemData(ExtPlayer player, string Location, int SlotId, InventoryItemData item, bool send = false, bool check = false, bool isSqlUpdate = true, bool isInfo = false, bool isWeaponShot = false)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			string loc = Location;
			int slot = SlotId;
			InventoryItemData it = CopyItem(item);
			bool s = send;
			bool c = check;
			bool sql = isSqlUpdate;
			bool info = isInfo;
			bool weapon = isWeaponShot;
			DeferOffMain(() => SetItemDataAsync(p, loc, slot, it, s, c, sql, info, weapon), "SetItemData");
		}
		else
		{
			SetItemDataAsync(player, Location, SlotId, item, send, check, isSqlUpdate, isInfo, isWeaponShot).GetAwaiter().GetResult();
		}
	}

	public static Task SetItemDataAsync(ExtPlayer player, string Location, int SlotId, InventoryItemData item, bool send = false, bool check = false, bool isSqlUpdate = true, bool isInfo = false, bool isWeaponShot = false)
	{
		return ApplyItemDataAsync(player, Location, SlotId, item, send, check, isSqlUpdate, isInfo, isWeaponShot, allowRamProjector: false);
	}

	internal static void ProjectPostCommitItemData(ExtPlayer player, string Location, int SlotId, InventoryItemData item, bool send = true, bool isInfo = false, bool check = false)
	{
		Task task = ProjectPostCommitItemDataAsync(player, Location, SlotId, item, send, isInfo, check);
		if (!task.IsCompletedSuccessfully)
		{
			if (task.IsFaulted)
			{
				Log.Write($"ProjectPostCommitItemData Exception: {task.Exception}");
			}
			else if (IsRageMainThread())
			{
				Log.Write($"ProjectPostCommitItemData incomplete on Main loc={Location}:{SlotId}");
			}
			else
			{
				task.GetAwaiter().GetResult();
			}
		}
	}

	internal static Task ProjectPostCommitItemDataAsync(ExtPlayer player, string Location, int SlotId, InventoryItemData item, bool send = true, bool isInfo = false, bool check = false)
	{
		return ApplyItemDataAsync(player, Location, SlotId, item, send, check, isSqlUpdate: false, isInfo, isWeaponShot: false, allowRamProjector: true);
	}

	private static async Task ApplyItemDataAsync(ExtPlayer player, string Location, int SlotId, InventoryItemData item, bool send, bool check, bool isSqlUpdate, bool isInfo, bool isWeaponShot, bool allowRamProjector)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			string locationName = GetLocationName(player, Location);
			if (Location == "other")
			{
				string[] array = locationName?.Split('_') ?? new string[0];
				Location = ((array.Length != 0) ? array[0] : "inventory");
			}
			if (locationName == null || !CanMutateLocation(locationName))
			{
				return;
			}
			string locName = locationName;
			bool flag = false;
			ExtPlayer player2 = null;
			string locationName2 = null;
			string location = null;
			int slotId = -1;
			bool isInfo2 = false;
			InventoryItemData inventoryItemData = null;
			InventoryItemData inventoryItemData2 = null;
			Action action = null;
			bool flag2 = false;
			string text = null;
			string text2 = null;
			short slotId2 = 0;
			InventoryItemData persistItem = null;
			ItemId deletedItemId = ItemId.Debug;
			string deletedData = null;
			bool flag3 = false;
			bool flag4 = false;
			string textLog = "положил на склад";
			InventoryItemData itemLog = item;
			InventoryItemData previousMarket = null;
			InventoryItemData itemSnapshot = item;
			InventoryItemData value3;
			lock (GetInventoryLock(locName))
			{
				AddInventoryArray(locName, Location);
				itemLog = item;
				textLog = "положил на склад";
				if (item.ItemId == ItemId.Debug && ItemsData[locationName][Location].ContainsKey(SlotId))
				{
					textLog = "взял со склада";
					itemLog = ItemsData[locationName][Location][SlotId];
					if (Location == "vehicle" && locationName.StartsWith("vehicle_"))
					{
						string[] array2 = locationName.Split('_');
						NeptuneEvo.VehicleData.Models.VehicleData vehicleData = ((array2.Length < 2 || !int.TryParse(array2[1], out var result)) ? VehicleManager.GetVehicleToNumber(locationName.Replace("vehicle_", "")) : VehicleManager.GetVehicleToAutoId(result));
						if (vehicleData != null && vehicleData.OwnerUuid != characterData.UUID && characterData.AdminLVL <= 9 && (!sessionData.TrunkTakeAllowed || !(DateTime.Now <= sessionData.TrunkTakeAllowedTime)))
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleData.OwnerUuid);
							if (playerByUUID != null && playerByUUID.IsCharacterData())
							{
								if (playerByUUID.GetSessionData() != null && PlayerOfferGate.TryBeginRequest(playerByUUID, "TAKE_FROM_TRUNK", player, 30))
								{
									TrunkTakeRequestData value = new TrunkTakeRequestData
									{
										RequestPlayer = player,
										LocationName = locationName,
										Location = Location,
										SlotId = SlotId,
										Item = item,
										ItemLog = itemLog
									};
									CharacterData characterData2 = playerByUUID.GetCharacterData();
									lock (TrunkTakeRequestsLock)
									{
										if (characterData2 != null)
										{
											TrunkTakeRequests[characterData2.UUID] = value;
										}
									}
									string text3 = (ItemsInfo.ContainsKey(itemLog.ItemId) ? ItemsInfo[itemLog.ItemId].Name : "предмет");
									EventSys.SendCoolMsg(playerByUUID, "Багажник", "Запрос на взятие предмета", $"{player.GetName()} ({player.GetUUID()}) хочет взять {text3} (x{itemLog.Count}) из багажника вашего автомобиля. Y/N - разрешить/отклонить", "", 30000);
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Запрос отправлен владельцу автомобиля", 3000);
									flag2 = true;
								}
								else
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец автомобиля занят другим запросом", 3000);
									flag2 = true;
								}
							}
							else
							{
								ExtVehicle selectedVeh = sessionData.SelectData.SelectedVeh;
								if (selectedVeh == null)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось определить состояние багажника", 3000);
									flag2 = true;
								}
								else if (!IsRageMainThread() || VehicleStreaming.GetDoorState(selectedVeh, DoorId.DoorTrunk) != DoorState.DoorOpen)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Багажник закрыт. Невозможно взять предметы из багажника чужого автомобиля без разрешения владельца", 3000);
									flag2 = true;
								}
							}
						}
					}
					if (!flag2)
					{
						if (locationName.StartsWith("Tayniki_") && (Location == "Tayniki" || Location == "other"))
						{
							sessionData.LastCacheItemData = itemLog.Data;
							if (int.TryParse(locationName.Replace("Tayniki_", ""), out var cacheIndex))
							{
								NeptuneEvo.Events.Caches.Repository.Cache cacheByIndex = NeptuneEvo.Events.Caches.Repository.GetCacheByIndex(cacheIndex);
								if (cacheByIndex != null)
								{
									string playerName = player.GetName() ?? "";
									int playerUuid = characterData.UUID;
									string itemName = (ItemsInfo.ContainsKey(itemLog.ItemId) ? ItemsInfo[itemLog.ItemId].Name : null);
									string boxType = cacheByIndex.BoxType ?? "";
									if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
									{
										await CacheLog.LogAsync(playerUuid, playerName, cacheIndex, boxType, "take", (int)itemLog.ItemId, itemName, itemLog.Count, itemLog.Data);
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyItemDataAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 7535) != TaskQueueAdmitResult.Accepted)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
									}
								}
							}
						}
						else if (Location != "inventory" && Location != "fastSlots" && Location != "backpack")
						{
							sessionData.LastCacheItemData = null;
						}
					}
				}
				if (flag2)
				{
					return;
				}
				item.Index = SlotId;
				itemSnapshot = CopyItem(item);
				InventoryItemData inventoryItemData3 = null;
				if (ItemsData[locationName][Location].TryGetValue(SlotId, out InventoryItemData value2) && value2 != null)
				{
					inventoryItemData3 = value2;
				}
				previousMarket = null;
				if (locationName.StartsWith("marketStorage_", StringComparison.Ordinal) && Location == "marketStorage" && inventoryItemData3 != null)
				{
					previousMarket = inventoryItemData3;
				}
				InventoryItemData inventoryItemData4 = item;
				if (inventoryItemData4.ItemId == ItemId.Debug && inventoryItemData4.SqlId == 0 && itemLog.SqlId > 0)
				{
					inventoryItemData4 = new InventoryItemData(itemLog.SqlId, ItemId.Debug, itemLog.Count, itemLog.Data, SlotId);
				}
				bool flag5 = false;
				if (isSqlUpdate && inventoryItemData4.SqlId > 0)
				{
					flag4 = true;
					text = locationName;
					text2 = Location;
					slotId2 = (short)SlotId;
					persistItem = CopyItem(inventoryItemData4);
					deletedItemId = itemLog.ItemId;
					deletedData = inventoryItemData4.Data;
					flag3 = persistItem.ItemId == ItemId.Debug;
					if (Location == "vehicle" && locationName.StartsWith("vehicle_") && item.ItemId == ItemId.Debug && textLog == "взял со склада" && sessionData.TrunkTakeAllowed && DateTime.Now <= sessionData.TrunkTakeAllowedTime)
					{
						sessionData.TrunkTakeAllowed = false;
						sessionData.TrunkTakeAllowedTime = DateTime.MinValue;
					}
					if (item.ItemId != ItemId.Debug)
					{
						if (Location != "inventory" && Location != "fastSlots" && Location != "backpack" && Location != "Tayniki" && !locationName.StartsWith("Tayniki_") && !string.IsNullOrEmpty(sessionData.LastCacheItemData))
						{
							sessionData.LastCacheItemData = null;
						}
						if (Location == "Tayniki" && locationName.StartsWith("Tayniki_"))
						{
							if (int.TryParse(locationName.Replace("Tayniki_", ""), out var cacheIndex2))
							{
								NeptuneEvo.Events.Caches.Repository.Cache cacheByIndex2 = NeptuneEvo.Events.Caches.Repository.GetCacheByIndex(cacheIndex2);
								if (cacheByIndex2 != null)
								{
									string playerName2 = player.GetName() ?? "";
									int playerUuid2 = characterData.UUID;
									string itemName2 = (ItemsInfo.ContainsKey(item.ItemId) ? ItemsInfo[item.ItemId].Name : null);
									string boxType2 = cacheByIndex2.BoxType ?? "";
									ItemId putItemId = item.ItemId;
									int putCount = item.Count;
									string putData = item.Data;
									if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
									{
										await CacheLog.LogAsync(playerUuid2, playerName2, cacheIndex2, boxType2, "put", (int)putItemId, itemName2, putCount, putData);
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyItemDataAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 7623) != TaskQueueAdmitResult.Accepted)
									{
										Log.Write("Repository admit rejected");
									}
								}
							}
						}
					}
					flag5 = true;
				}
				if (!flag5)
				{
					if (!allowRamProjector)
					{
						return;
					}
					if (ItemsData[locationName][Location].ContainsKey(SlotId))
					{
						ItemsData[locationName][Location].TryRemove(SlotId, out value3);
						if (Location == "vehicle" && locationName.StartsWith("vehicle_") && item.ItemId == ItemId.Debug && textLog == "взял со склада" && sessionData.TrunkTakeAllowed && DateTime.Now <= sessionData.TrunkTakeAllowedTime)
						{
							sessionData.TrunkTakeAllowed = false;
							sessionData.TrunkTakeAllowedTime = DateTime.MinValue;
						}
					}
					if (item.ItemId != ItemId.Debug)
					{
						if (Location != "inventory" && Location != "fastSlots" && Location != "backpack" && Location != "Tayniki" && !locationName.StartsWith("Tayniki_") && !string.IsNullOrEmpty(sessionData.LastCacheItemData))
						{
							sessionData.LastCacheItemData = null;
						}
						if (Location == "Tayniki" && locationName.StartsWith("Tayniki_"))
						{
							if (int.TryParse(locationName.Replace("Tayniki_", ""), out var cacheIndex3))
							{
								NeptuneEvo.Events.Caches.Repository.Cache cacheByIndex3 = NeptuneEvo.Events.Caches.Repository.GetCacheByIndex(cacheIndex3);
								if (cacheByIndex3 != null)
								{
									string playerName3 = player.GetName() ?? "";
									int playerUuid3 = characterData.UUID;
									string itemName3 = (ItemsInfo.ContainsKey(item.ItemId) ? ItemsInfo[item.ItemId].Name : null);
									string boxType3 = cacheByIndex3.BoxType ?? "";
									if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
									{
										await CacheLog.LogAsync(playerUuid3, playerName3, cacheIndex3, boxType3, "put", (int)item.ItemId, itemName3, item.Count, item.Data);
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ApplyItemDataAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 7685) != TaskQueueAdmitResult.Accepted)
									{
										Log.Write("Repository admit rejected");
									}
								}
							}
						}
						ItemsData[locationName][Location][SlotId] = item;
					}
				}
				if (!flag4)
				{
					InventoryItemData inventoryItemData5 = item;
					InventoryItemData value4;
					if (item.ItemId == ItemId.Debug)
					{
						inventoryItemData5 = item;
					}
					else if (ItemsData[locationName][Location].TryGetValue(SlotId, out value4) && value4 != null)
					{
						inventoryItemData5 = value4;
					}
					if (locationName.StartsWith("marketStorage_", StringComparison.Ordinal) && Location == "marketStorage" && inventoryItemData5.ItemId != ItemId.Debug && inventoryItemData5.SqlId > 0)
					{
						NeptuneEvo.Businesses.MarketPlace.Manager.OnMarketStorageItemPersisted(locationName, Location, SlotId, inventoryItemData5);
					}
					if (previousMarket != null && previousMarket.SqlId > 0 && (item.ItemId == ItemId.Debug || item.SqlId != previousMarket.SqlId))
					{
						NeptuneEvo.Businesses.MarketPlace.Manager.OnMarketStorageItemLeft(locationName, previousMarket.SqlId);
					}
					if (Location == "Fraction")
					{
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeStock, string.Format("{0} {1} (x{2})", textLog, ItemsInfo[itemLog.ItemId].Name ?? "", itemLog.Count));
					}
					else if (Location == "Organization")
					{
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeStock, string.Format("{0} {1} (x{2})", textLog, ItemsInfo[itemLog.ItemId].Name ?? "", itemLog.Count));
					}
					flag = send;
					player2 = player;
					locationName2 = locationName;
					location = Location;
					slotId = SlotId;
					isInfo2 = isInfo;
					inventoryItemData = (flag ? CopyItem(inventoryItemData5) : null);
					inventoryItemData2 = CopyItem(inventoryItemData5);
					ExtPlayer fxPlayer = player;
					string fxLocation = Location;
					int fxSlot = SlotId;
					string fxTextLog = textLog;
					InventoryItemData fxItemLog = itemLog;
					bool fxCheck = check;
					bool fxIsWeaponShot = isWeaponShot;
					string fxName = player.GetName();
					int fxId = player.GetUUID();
					SessionData fxSession = sessionData;
					action = () =>
					{
						if (fxLocation == "Fraction")
						{
							int fractionId = fxPlayer.GetFractionId();
							if (fractionId > 0)
							{
								NeptuneEvo.Fractions.Manager.sendFractionMessage(fractionId, "!{#616161}[F] " + string.Format("{0} ({1}) {2} {3} (x{4}).", fxName, fxId, fxTextLog, ItemsInfo[fxItemLog.ItemId].Name ?? "", fxItemLog.Count), inChat: true);
							}
						}
						if (fxLocation == "accessories")
						{
							AccessoriesUse(fxPlayer, fxSlot);
							ClothesComponents.UpdateClothes(fxPlayer);
						}
						else if ((fxLocation == "fastSlots") & fxCheck)
						{
							WeaponRepository.RemoveHands(fxPlayer);
						}
						else if (fxLocation == "fastSlots" && fxSession.ActiveWeap.Index == fxSlot && !fxIsWeaponShot)
						{
							WeaponRepository.RemoveHands(fxPlayer);
						}
						else if (fxLocation == "vehicle")
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(fxPlayer, 90);
						}
						else if (fxLocation == "CarKey")
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(fxPlayer, 73);
						}
					};
				}
			}
			if (flag2)
			{
				return;
			}
			if (flag4 && persistItem != null && text != null && text2 != null)
			{
				List<ItemLedger.MutationSnap> list;
				if (flag3)
				{
					if (deletedItemId == ItemId.Bag)
					{
						RemoveBackpackByBagSqlId(persistItem.SqlId);
					}
					NeptuneEvo.Core.GameLog.Items($"deletedItem({persistItem.SqlId})", text, (int)deletedItemId, persistItem.Count, deletedData ?? "");
					list = await LedgerDeleteSqlIdAsync(persistItem.SqlId, text).ConfigureAwait(continueOnCapturedContext: false);
					if (list == null)
					{
						return;
					}
					ItemRamHydrator.ClearAppliedVersion(persistItem.SqlId);
					if (deletedItemId != ItemId.Debug)
					{
						OnDellItem(deletedItemId, deletedData);
					}
				}
				else
				{
					NeptuneEvo.Core.GameLog.Items($"updatedItem({persistItem.SqlId})", text, (int)persistItem.ItemId, persistItem.Count, persistItem.Data ?? "");
					list = await LedgerPersistSqlIdAsync(text, text2, slotId2, persistItem).ConfigureAwait(continueOnCapturedContext: false);
					if (list == null)
					{
						return;
					}
				}
				if (list.Count > 0)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(list).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					lock (GetInventoryLock(locName))
					{
						if (itemSnapshot.ItemId == ItemId.Debug)
						{
							ItemsData[locationName][Location].TryRemove(SlotId, out value3);
						}
						else
						{
							ItemsData[locationName][Location][SlotId] = itemSnapshot;
						}
					}
				}
				InventoryItemData inventoryItemData6 = itemSnapshot;
				lock (GetInventoryLock(locName))
				{
					InventoryItemData value5;
					if (itemSnapshot.ItemId == ItemId.Debug)
					{
						inventoryItemData6 = itemSnapshot;
					}
					else if (ItemsData[locationName][Location].TryGetValue(SlotId, out value5) && value5 != null)
					{
						inventoryItemData6 = value5;
					}
					if (locationName.StartsWith("marketStorage_", StringComparison.Ordinal) && Location == "marketStorage" && inventoryItemData6.ItemId != ItemId.Debug && inventoryItemData6.SqlId > 0)
					{
						NeptuneEvo.Businesses.MarketPlace.Manager.OnMarketStorageItemPersisted(locationName, Location, SlotId, inventoryItemData6);
					}
					if (previousMarket != null && previousMarket.SqlId > 0 && (itemSnapshot.ItemId == ItemId.Debug || itemSnapshot.SqlId != previousMarket.SqlId))
					{
						NeptuneEvo.Businesses.MarketPlace.Manager.OnMarketStorageItemLeft(locationName, previousMarket.SqlId);
					}
					if (Location == "Fraction")
					{
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeStock, string.Format("{0} {1} (x{2})", textLog, ItemsInfo[itemLog.ItemId].Name ?? "", itemLog.Count));
					}
					else if (Location == "Organization")
					{
						NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.TakeStock, string.Format("{0} {1} (x{2})", textLog, ItemsInfo[itemLog.ItemId].Name ?? "", itemLog.Count));
					}
					flag = send;
					player2 = player;
					locationName2 = locationName;
					location = Location;
					slotId = SlotId;
					isInfo2 = isInfo;
					inventoryItemData = (flag ? CopyItem(inventoryItemData6) : null);
					inventoryItemData2 = CopyItem(inventoryItemData6);
					ExtPlayer fxPlayer2 = player;
					string fxLocation2 = Location;
					int fxSlot2 = SlotId;
					string fxTextLog2 = textLog;
					InventoryItemData fxItemLog2 = itemLog;
					bool fxCheck2 = check;
					bool fxIsWeaponShot2 = isWeaponShot;
					string fxName2 = player.GetName();
					int fxId2 = player.GetUUID();
					SessionData fxSession2 = sessionData;
					action = () =>
					{
						if (fxLocation2 == "Fraction")
						{
							int fractionId = fxPlayer2.GetFractionId();
							if (fractionId > 0)
							{
								NeptuneEvo.Fractions.Manager.sendFractionMessage(fractionId, "!{#616161}[F] " + string.Format("{0} ({1}) {2} {3} (x{4}).", fxName2, fxId2, fxTextLog2, ItemsInfo[fxItemLog2.ItemId].Name ?? "", fxItemLog2.Count), inChat: true);
							}
						}
						if (fxLocation2 == "accessories")
						{
							AccessoriesUse(fxPlayer2, fxSlot2);
							ClothesComponents.UpdateClothes(fxPlayer2);
						}
						else if ((fxLocation2 == "fastSlots") & fxCheck2)
						{
							WeaponRepository.RemoveHands(fxPlayer2);
						}
						else if (fxLocation2 == "fastSlots" && fxSession2.ActiveWeap.Index == fxSlot2 && !fxIsWeaponShot2)
						{
							WeaponRepository.RemoveHands(fxPlayer2);
						}
						else if (fxLocation2 == "vehicle")
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(fxPlayer2, 90);
						}
						else if (fxLocation2 == "CarKey")
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(fxPlayer2, 73);
						}
					};
				}
			}
			if (flag && inventoryItemData != null)
			{
				UpdatePlayerItemData(player2, locationName2, location, slotId, inventoryItemData, isInfo2);
			}
			if (inventoryItemData2 != null)
			{
				ItemsOtherUpdate(player2, locationName2, location, slotId, inventoryItemData2);
			}
			if (action != null)
			{
				if (IsRageMainThread())
				{
					action();
				}
				else
				{
					Trigger.SetMainTask(action, "ApplyItemDataAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 7936);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetItemData Exception: " + ex.ToString());
		}
	}

	public static void ItemsOtherUpdate(ExtPlayer? player, string locationName, string Location, int SlotId, InventoryItemData item)
	{
		try
		{
			if (Location == "trade" || Location == "with_trade")
			{
				return;
			}
			List<ExtPlayer> inventoryOtherViewers = GetInventoryOtherViewers(locationName);
			if (inventoryOtherViewers == null)
			{
				return;
			}
			int num = player?.GetUUID() ?? 0;
			long revision = ItemsData.GetRevision(locationName);
			foreach (ExtPlayer item2 in inventoryOtherViewers)
			{
				SessionData sessionData = item2?.GetSessionData();
				if (!(item2 == null) && sessionData != null && sessionData.IsConnect && (num <= 0 || item2.GetUUID() != num))
				{
					InventoryFanoutPending inventoryFanoutPending = new InventoryFanoutPending
					{
						PlayerId = item2.Value,
						Generation = sessionData.SessionGeneration,
						LocationName = locationName,
						Location = Location,
						SlotId = SlotId,
						Revision = revision,
						Item = CopyItem(item)
					};
					InventoryFanout[$"{inventoryFanoutPending.PlayerId}:{locationName}:{Location}:{SlotId}"] = inventoryFanoutPending;
				}
			}
			ScheduleInventoryFanout();
		}
		catch (Exception ex)
		{
			Log.Write("ItemsOtherUpdate Exception: " + ex.ToString());
		}
	}

	private static void ScheduleInventoryFanout()
	{
		if (Interlocked.CompareExchange(ref _inventoryFanoutScheduled, 1, 0) == 0)
		{
			MainThreadDispatcher.EnqueueBackground("inventory-fanout", FlushInventoryFanout, "inventory-fanout", MainThreadFlightTracker.Kind.SetMainTask);
		}
	}

	private static void FlushInventoryFanout()
	{
		Interlocked.Exchange(ref _inventoryFanoutScheduled, 0);
		int num = 0;
		foreach (KeyValuePair<string, InventoryFanoutPending> item2 in InventoryFanout)
		{
			if (num >= 32)
			{
				break;
			}
			if (!((ICollection<KeyValuePair<string, InventoryFanoutPending>>)InventoryFanout).Remove(item2))
			{
				continue;
			}
			num++;
			InventoryFanoutPending value = item2.Value;
			if (!Trigger.TryGetPlayerGeneration(value.PlayerId, value.Generation, out ExtPlayer player))
			{
				continue;
			}
			InventoryItemData item = value.Item;
			if (ItemsData.GetRevision(value.LocationName) != value.Revision)
			{
				item = new InventoryItemData();
				if (ItemsData.TryGetRaw(value.LocationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2 != null && value2.TryGetValue(value.Location, out var value3) && value3 != null && value3.TryGetValue(value.SlotId, out var value4) && value4 != null)
				{
					item = CopyItem(value4);
				}
			}
			UpdatePlayerItemData(player, value.LocationName, value.Location, value.SlotId, item);
		}
		if (!InventoryFanout.IsEmpty)
		{
			ScheduleInventoryFanout();
		}
	}

	private static bool TryResolveBagKey(ExtPlayer player, string uiLocation, out string dataId, out string sqlLocation)
	{
		dataId = GetLocationName(player, uiLocation) ?? "";
		sqlLocation = uiLocation;
		if (!FamilyWarehouses.CanUseBag(player, dataId))
		{
			return false;
		}
		if (MedicalBagService.IsContainer(dataId) && !MedicalBagService.CanOpen(player, dataId))
		{
			return false;
		}
		if (uiLocation == "other")
		{
			string[] array = dataId.Split('_');
			sqlLocation = ((array.Length != 0) ? array[0] : "inventory");
		}
		return !string.IsNullOrEmpty(dataId);
	}

	private static int GetLedgerTargetMaxSlots(ExtPlayer player, string uiLocation, string sqlLocation, short targetSlot)
	{
		int num = ((!(sqlLocation == "warehouse")) ? GetMaxSlots(player, sqlLocation) : 10000);
		SessionData sessionData = player.GetSessionData();
		if (uiLocation == "other" && sessionData != null && sessionData.InventoryOtherMaxSlots > num)
		{
			num = sessionData.InventoryOtherMaxSlots;
		}
		if (targetSlot >= num)
		{
			num = targetSlot + 1;
		}
		return num;
	}

	private static void ScheduleLedgerPersistSqlId(string dataId, string location, short slotId, InventoryItemData item, bool recoveryMove = false)
	{
		InventoryItemData snap = CopyItem(item);
		DeferOffMain(async () =>
		{
			List<ItemLedger.MutationSnap> list = await LedgerPersistSqlIdAsync(dataId, location, slotId, snap, recoveryMove).ConfigureAwait(continueOnCapturedContext: false);
			if (list != null && list.Count > 0)
			{
				await ItemRamHydrator.HydrateCommittedAsync(dataId, location, list).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, "LedgerPersistSqlId");
	}

	private static async Task<List<ItemLedger.MutationSnap>?> RunLedgerTransactionAsync(string operationType, IEnumerable<string> bagKeys, Func<MySqlConnection, MySqlTransaction, Task<List<ItemLedger.MutationSnap>>> work)
	{
		return await RunLedgerTransactionAsync(operationType, bagKeys, async (MySqlConnection connection, MySqlTransaction tx) => ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: await work(connection, tx).ConfigureAwait(continueOnCapturedContext: false), ResultJson: null)).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<List<ItemLedger.MutationSnap>?> RunLedgerTransactionAsync(string operationType, IEnumerable<string> bagKeys, Func<MySqlConnection, MySqlTransaction, Task<(List<ItemLedger.MutationSnap>? Snaps, string? ResultJson)>> work)
	{
		IReadOnlyList<string> readOnlyList = (bagKeys as IReadOnlyList<string>) ?? new List<string>(bagKeys);
		List<ItemLedger.MutationSnap> produced = null;
		InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(InventoryDomainService.NewOperationKey(operationType, readOnlyList), operationType, 0, readOnlyList, async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			(List<ItemLedger.MutationSnap>, string) tuple = await work(connection, tx).ConfigureAwait(continueOnCapturedContext: false);
			List<ItemLedger.MutationSnap> item = tuple.Item1;
			string item2 = tuple.Item2;
			produced = item;
			return (Snaps: item ?? new List<ItemLedger.MutationSnap>(), ResultJson: item2);
		}, JsonConvert.SerializeObject(readOnlyList)).ConfigureAwait(continueOnCapturedContext: false);
		if (!executeResult.Ok)
		{
			return null;
		}
		if (produced != null)
		{
			return produced;
		}
		return (executeResult.Snaps.Count > 0) ? executeResult.Snaps : null;
	}

	public static void ClearDeletedBagProjection(string dataId)
	{
		EconomyWriteCoordinator.AssertHeld(InventoryWriteChannel.BagKey(dataId));
		RunWithInventoryLock(dataId, () =>
		{
			ItemsData.TryRemove(dataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> _);
			ItemsData.MarkChanged(dataId);
		});
	}

	internal static async Task RefreshLedgerBagsAsync(IEnumerable<(string DataId, string Location)> requested)
	{
		List<(string DataId, string Location)> bags = requested.Distinct().OrderBy(((string DataId, string Location) x) => x.DataId, StringComparer.Ordinal).ThenBy(((string DataId, string Location) x) => x.Location, StringComparer.Ordinal)
			.ToList();
		await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(bags.Select(((string DataId, string Location) x) => x.DataId).ToArray()), async (CancellationToken ct) =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					foreach (var bag in bags)
					{
						List<ItemLedger.SlotSnap> rows = (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag.DataId, bag.Location, includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false)).Where((ItemLedger.SlotSnap row) => !row.RamOnly).ToList();
						List<ItemLedger.MutationSnap> snaps = rows.Select((ItemLedger.SlotSnap row) => new ItemLedger.MutationSnap
						{
							AutoId = row.AutoId,
							DataId = row.DataId,
							Location = row.Location,
							SlotId = row.SlotId,
							ItemId = row.ItemId,
							Count = row.Count,
							Data = row.Data,
							Price = row.Price,
							RowVersion = row.RowVersion
						}).ToList();
						RunWithInventoryLock(bag.DataId, () =>
						{
							if (ItemsData.TryGetRaw(bag.DataId, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue(bag.Location, out var value2) && value2 != null)
							{
								KeyValuePair<int, InventoryItemData>[] array = value2.ToArray();
								for (int i = 0; i < array.Length; i++)
								{
									KeyValuePair<int, InventoryItemData> entry = array[i];
									if (entry.Value != null && entry.Value.SqlId > 0 && !rows.Any((ItemLedger.SlotSnap row) => row.AutoId == entry.Value.SqlId && row.SlotId == entry.Key))
									{
										value2.TryRemove(entry.Key, out var _);
									}
								}
							}
							ItemRamHydrator.HydrateCommittedAsync(bag.DataId, bag.Location, snaps).GetAwaiter().GetResult();
							ItemsData.MarkChanged(bag.DataId);
						});
					}
					await tx.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					flag = true;
				}
				result = flag;
			}
			return result;
		}, default, "inventory:refresh").ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<List<ItemLedger.MutationSnap>?> LedgerPersistSqlIdAsync(string dataId, string location, short slotId, InventoryItemData item, bool recoveryMove = false, bool slotRepair = false, int? expectedSourceSlot = null)
	{
		if (item == null || item.SqlId <= 0 || string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location))
		{
			return null;
		}
		try
		{
			string failure = null;
			List<ItemLedger.MutationSnap> result = await RunLedgerTransactionAsync("persist_sql_id", InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				ItemLedger.LedgerResult ledgerResult = await ItemLedger.RelocateSqlIdAsync(connection, tx, item.SqlId, dataId, location, slotId, slotRepair ? ((int?)null) : new int?(item.Count), slotRepair ? null : item.Data, !slotRepair, !recoveryMove && !slotRepair, slotRepair, slotRepair ? new ulong?(item.LedgerRowVersion) : ((ulong?)null), slotRepair ? expectedSourceSlot : ((int?)null)).ConfigureAwait(continueOnCapturedContext: false);
				if (!ledgerResult.Ok)
				{
					failure = ledgerResult.FailReason;
					return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: null, ResultJson: "fail:stale_snapshot");
				}
				return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: ledgerResult.Snaps, ResultJson: null);
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (failure == null)
			{
				return result;
			}
			Log.Write($"Inventory snapshot rejected sqlId={item.SqlId} data_id={dataId} loc={location} reason={failure}", nLog.Type.Warn);
			await RefreshLedgerBagsAsync(new (string, string)[1] { (dataId, location) }).ConfigureAwait(continueOnCapturedContext: false);
			Trigger.SetMainTask(() =>
			{
				if (TryParseCharUuid(dataId, out var uuid))
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
					if (playerByUUID != null)
					{
						ResyncOpenInventoryUi(playerByUUID);
					}
				}
			}, "LedgerPersistSqlIdAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8202);
			return slotRepair ? new List<ItemLedger.MutationSnap>() : null;
		}
		catch (Exception arg)
		{
			Log.Write($"LedgerPersistSqlIdAsync Exception: {arg}");
			return null;
		}
	}

	private static async Task<List<ItemLedger.MutationSnap>?> LedgerDeleteSqlIdAsync(int sqlId, params string?[] bagKeys)
	{
		if (sqlId <= 0)
		{
			return null;
		}
		try
		{
			return await RunLedgerTransactionAsync("delete_sql_id", InventoryWriteChannel.OrderedBagKeys(bagKeys), (MySqlConnection connection, MySqlTransaction tx) => ItemLedger.DeleteSqlIdAsync(connection, tx, sqlId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"LedgerDeleteSqlIdAsync Exception: {arg}");
			return null;
		}
	}

	private static async Task<List<ItemLedger.MutationSnap>?> LedgerUpdateDataInSlotAsync(string dataId, string location, short slotId, string? itemData)
	{
		if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location))
		{
			return null;
		}
		try
		{
			return await RunLedgerTransactionAsync("update_slot_data", InventoryWriteChannel.OrderedBagKeys(dataId), (MySqlConnection connection, MySqlTransaction tx) => ItemLedger.UpdateDataInSlotAsync(connection, tx, dataId, location, slotId, itemData)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"LedgerUpdateDataInSlotAsync Exception: {arg}");
			return null;
		}
	}

	private static async Task<List<ItemLedger.MutationSnap>?> LedgerConsumeFromSlotAsync(string dataId, string location, short slotId, int count)
	{
		if (string.IsNullOrEmpty(dataId) || string.IsNullOrEmpty(location) || count <= 0)
		{
			return null;
		}
		try
		{
			return await RunLedgerTransactionAsync("consume_slot", InventoryWriteChannel.OrderedBagKeys(dataId), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, dataId, location, slotId, count, dropGhost: true).ConfigureAwait(continueOnCapturedContext: false);
				return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))((!ledgerResult.Ok) ? (Snaps: null, ResultJson: "fail:" + ledgerResult.FailReason) : (Snaps: ledgerResult.Snaps, ResultJson: null));
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"LedgerConsumeFromSlotAsync Exception: {arg}");
			return null;
		}
	}

	private static async Task ApplyLedgerMoveSnapsAsync(ExtPlayer player, List<ItemLedger.MutationSnap> snaps, string? sourceDataId = null, string? targetDataId = null)
	{
		if (snaps == null || snaps.Count == 0)
		{
			return;
		}
		(int PlayerId, int Generation, int Uuid, int FractionId) progressActor = await Trigger.RunOnMainThreadAsync(() => (PlayerId: player.Value, Generation: player.GetSessionData()?.SessionGeneration ?? 0, Uuid: player.GetUUID(), FractionId: player.GetFractionId()), "ApplyLedgerMoveSnapsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8294).ConfigureAwait(continueOnCapturedContext: false);
		List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)> list = new List<(string, string, IReadOnlyList<ItemLedger.MutationSnap>)>();
		Dictionary<string, List<ItemLedger.MutationSnap>> dictionary = new Dictionary<string, List<ItemLedger.MutationSnap>>(StringComparer.Ordinal);
		foreach (ItemLedger.MutationSnap snap in snaps)
		{
			if (snap != null)
			{
				string key = snap.DataId + "\n" + snap.Location;
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<ItemLedger.MutationSnap>());
				}
				value.Add(snap);
			}
		}
		foreach (KeyValuePair<string, List<ItemLedger.MutationSnap>> item3 in dictionary)
		{
			int num = item3.Key.IndexOf('\n');
			list.Add((item3.Key.Substring(0, num), item3.Key.Substring(num + 1), item3.Value));
		}
		await ItemRamHydrator.HydrateCommittedAsync(list).ConfigureAwait(continueOnCapturedContext: false);
		List<string> slotOrder = new List<string>();
		Dictionary<string, ItemLedger.MutationSnap> finalBySlot = new Dictionary<string, ItemLedger.MutationSnap>(StringComparer.Ordinal);
		foreach (ItemLedger.MutationSnap snap2 in snaps)
		{
			if (snap2 != null && snap2.AutoId > 0)
			{
				if (!snap2.Deleted && !InventoryItemRetirement.IsRemoved((ItemId)snap2.ItemId) && snap2.RowVersion == 1)
				{
					OnAddItem(InventoryItemRetirement.Resolve((ItemId)snap2.ItemId), snap2.Data ?? "");
				}
				string text = snap2.DataId + "\n" + snap2.Location + "\n" + snap2.SlotId;
				if (!finalBySlot.ContainsKey(text))
				{
					slotOrder.Add(text);
				}
				finalBySlot[text] = snap2;
			}
		}
		Trigger.SetMainTask(() =>
		{
			foreach (string item4 in slotOrder)
			{
				ItemLedger.MutationSnap mutationSnap = finalBySlot[item4];
				if (mutationSnap.Deleted || InventoryItemRetirement.IsRemoved((ItemId)mutationSnap.ItemId))
				{
					InventoryItemData item = new InventoryItemData();
					UpdatePlayerItemData(player, mutationSnap.DataId, mutationSnap.Location, mutationSnap.SlotId, item);
					ItemsOtherUpdate(player, mutationSnap.DataId, mutationSnap.Location, mutationSnap.SlotId, item);
				}
				else
				{
					InventoryItemData item2 = new InventoryItemData(mutationSnap.AutoId, InventoryItemRetirement.Resolve((ItemId)mutationSnap.ItemId), mutationSnap.Count, mutationSnap.Data, mutationSnap.SlotId)
					{
						Price = mutationSnap.Price
					};
					UpdatePlayerItemData(player, mutationSnap.DataId, mutationSnap.Location, mutationSnap.SlotId, item2);
					ItemsOtherUpdate(player, mutationSnap.DataId, mutationSnap.Location, mutationSnap.SlotId, item2);
				}
			}
			if (Trigger.TryResolvePlayer(progressActor.PlayerId, progressActor.Generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == progressActor.Uuid && player2.GetFractionId() == progressActor.FractionId)
			{
				NeptuneEvo.Fractions.Progress.Repository.RecordWarehouseTake(player2, snaps, sourceDataId, targetDataId);
			}
		}, "ApplyLedgerMoveSnapsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8331);
	}

	private static async Task<bool> TryLedgerMoveAtomicAsync(ExtPlayer player, string sourceUi, short sourceSlot, string targetUi, short targetSlot, int moveCount, string? sourceDataOverride = null, int expectedSqlId = 0)
	{
		(bool, string, string, string, string) tuple = await Trigger.RunOnMainThreadAsync(() =>
		{
			bool flag = TryResolveBagKey(player, sourceUi, out string dataId, out string sqlLocation);
			bool flag2 = TryResolveBagKey(player, targetUi, out string dataId2, out string sqlLocation2);
			return (Valid: flag & flag2, SourceId: dataId, SourceLocation: sqlLocation, TargetId: dataId2, TargetLocation: sqlLocation2);
		}, "TryLedgerMoveAtomicAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8366).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1)
		{
			return false;
		}
		string item = tuple.Item2;
		string item2 = tuple.Item3;
		string item3 = tuple.Item4;
		string item4 = tuple.Item5;
		string targetLocation = item4;
		string targetDataId = item3;
		string sourceLocation = item2;
		string sourceDataId = item;
		if (targetLocation == "weapon")
		{
			return false;
		}
		if (moveCount <= 0)
		{
			return false;
		}
		int targetMax = await Trigger.RunOnMainThreadAsync(() => GetLedgerTargetMaxSlots(player, targetUi, targetLocation, targetSlot), "TryLedgerMoveAtomicAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8378).ConfigureAwait(continueOnCapturedContext: false);
		string moveFailureReason = null;
		try
		{
			List<ItemLedger.MutationSnap> list = await RunLedgerTransactionAsync("move_atomic", MedicalBagService.GetMutationBagKeys(player, sourceDataId, GetItemData(player, sourceUi, sourceSlot), targetDataId, GetItemData(player, targetUi, targetSlot)), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				int uuid = player.GetCharacterData()?.UUID ?? 0;
				bool flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, tx, uuid, sourceDataId).ConfigureAwait(continueOnCapturedContext: false));
				if (!flag)
				{
					flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, tx, uuid, targetDataId).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: null, ResultJson: "fail:medical_bag_owner");
				}
				ItemLedger.LedgerResult moved = await ItemLedger.MoveAtomicAsync(connection, tx, sourceDataId, sourceLocation, sourceSlot, moveCount, targetDataId, targetLocation, targetSlot, targetMax, stack: true, sourceDataOverride, expectedSqlId).ConfigureAwait(continueOnCapturedContext: false);
				if (!moved.Ok)
				{
					moveFailureReason = moved.FailReason;
					Log.Write($"Inventory move denied source={sourceDataId}/{sourceLocation}/{sourceSlot} target={targetDataId}/{targetLocation}/{targetSlot} reason={moved.FailReason}", (!(moved.FailReason == "no_free_slot")) ? nLog.Type.Warn : nLog.Type.Info);
					return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: null, ResultJson: "fail:" + moved.FailReason);
				}
				flag = !(await FamilyWarehouses.ValidateBagAsync(connection, tx, player, sourceDataId).ConfigureAwait(continueOnCapturedContext: false));
				if (!flag)
				{
					flag = !(await FamilyWarehouses.ValidateBagAsync(connection, tx, player, targetDataId).ConfigureAwait(continueOnCapturedContext: false));
				}
				return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(flag ? (Snaps: null, ResultJson: "fail:warehouse_access_or_capacity") : (Snaps: moved.Snaps, ResultJson: null));
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (list == null)
			{
				if (targetSlot == -1)
				{
					ExtPlayer player2 = player;
					string msg;
					if (moveFailureReason == "no_free_slot")
					{
						msg = ((targetUi == "other") ? "На складе недостаточно свободных ячеек." : "В инвентаре нет свободного места. Освободите ячейку и повторите.");
					}
					else
					{
						msg = "Не удалось перенести предмет. Обновите склад и попробуйте снова.";
					}
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
				}
				UpdatePlayerItemData(player, sourceDataId, sourceLocation, sourceSlot, GetItemData(player, sourceUi, sourceSlot));
				if (targetSlot >= 0)
				{
					UpdatePlayerItemData(player, targetDataId, targetLocation, targetSlot, GetItemData(player, targetUi, targetSlot));
				}
				return false;
			}
			await ApplyLedgerMoveSnapsAsync(player, list, sourceDataId, targetDataId).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryLedgerMoveAtomicAsync Exception: {arg}");
			if (targetSlot == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось перенести предмет. Обновите склад и попробуйте снова.", 4000);
			}
			return false;
		}
	}

	private static async Task<bool> TryLedgerSwapAtomicAsync(ExtPlayer player, string uiA, short slotA, string? dataOverrideA, string uiB, short slotB, string? dataOverrideB, int expectedSqlIdA = 0, int expectedSqlIdB = 0)
	{
		(bool, string, string, string, string) tuple = await Trigger.RunOnMainThreadAsync(() =>
		{
			bool flag = TryResolveBagKey(player, uiA, out string dataId, out string sqlLocation);
			bool flag2 = TryResolveBagKey(player, uiB, out string dataId2, out string sqlLocation2);
			return (Valid: flag & flag2, IdA: dataId, LocationA: sqlLocation, IdB: dataId2, LocationB: sqlLocation2);
		}, "TryLedgerSwapAtomicAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8448).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1)
		{
			return false;
		}
		string item = tuple.Item2;
		string item2 = tuple.Item3;
		string item3 = tuple.Item4;
		string item4 = tuple.Item5;
		string locationB = item4;
		string dataIdB = item3;
		string locationA = item2;
		string dataIdA = item;
		if (locationA == "weapon" || locationB == "weapon")
		{
			return false;
		}
		try
		{
			List<ItemLedger.MutationSnap> list = await RunLedgerTransactionAsync("swap_atomic", MedicalBagService.GetMutationBagKeys(player, dataIdA, GetItemData(player, uiA, slotA), dataIdB, GetItemData(player, uiB, slotB)), async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				int uuid = player.GetCharacterData()?.UUID ?? 0;
				bool flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, tx, uuid, dataIdA).ConfigureAwait(continueOnCapturedContext: false));
				if (!flag)
				{
					flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, tx, uuid, dataIdB).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: null, ResultJson: "fail:medical_bag_owner");
				}
				ItemLedger.LedgerResult swapped = await ItemLedger.SwapAtomicAsync(connection, tx, dataIdA, locationA, slotA, dataOverrideA, dataIdB, locationB, slotB, dataOverrideB, expectedSqlIdA, expectedSqlIdB).ConfigureAwait(continueOnCapturedContext: false);
				if (!swapped.Ok)
				{
					return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(Snaps: null, ResultJson: "fail:" + swapped.FailReason);
				}
				flag = !(await FamilyWarehouses.ValidateBagAsync(connection, tx, player, dataIdA).ConfigureAwait(continueOnCapturedContext: false));
				if (!flag)
				{
					flag = !(await FamilyWarehouses.ValidateBagAsync(connection, tx, player, dataIdB).ConfigureAwait(continueOnCapturedContext: false));
				}
				return ((List<ItemLedger.MutationSnap>? Snaps, string? ResultJson))(flag ? (Snaps: null, ResultJson: "fail:warehouse_access_or_capacity") : (Snaps: swapped.Snaps, ResultJson: null));
			}).ConfigureAwait(continueOnCapturedContext: false);
			if (list == null)
			{
				UpdatePlayerItemData(player, dataIdA, locationA, slotA, GetItemData(player, uiA, slotA));
				UpdatePlayerItemData(player, dataIdB, locationB, slotB, GetItemData(player, uiB, slotB));
				return false;
			}
			await ApplyLedgerMoveSnapsAsync(player, list, dataIdA.StartsWith("Fraction_", StringComparison.Ordinal) ? dataIdA : dataIdB, dataIdA.StartsWith("Fraction_", StringComparison.Ordinal) ? dataIdB : dataIdA).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryLedgerSwapAtomicAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task<bool> TryMoveAccessoriesToInventoryAtomicAsync(ExtPlayer player, IReadOnlyList<(short Slot, int SqlId, int Count)> accessories)
	{
		if (player == null || !player.IsCharacterData() || accessories == null || accessories.Count == 0)
		{
			return false;
		}
		if (!TryResolveBagKey(player, "accessories", out string dataId, out string sqlLocation) || !TryResolveBagKey(player, "inventory", out string dataId2, out string sqlLocation2))
		{
			return false;
		}
		List<ItemLedger.TradeTransferLeg> legs = new List<ItemLedger.TradeTransferLeg>(accessories.Count);
		foreach (var accessory in accessories)
		{
			if (accessory.SqlId <= 0 || accessory.Count <= 0 || accessory.Slot < 0)
			{
				return false;
			}
			legs.Add(new ItemLedger.TradeTransferLeg
			{
				SourceDataId = dataId,
				SourceLocation = sqlLocation,
				SourceSlot = accessory.Slot,
				ExpectedSqlId = accessory.SqlId,
				ExpectedCount = accessory.Count,
				TargetDataId = dataId2,
				TargetLocation = sqlLocation2,
				TargetSlot = 0
			});
		}
		try
		{
			List<ItemLedger.MutationSnap> list = await RunLedgerTransactionAsync("facewear_to_inventory", InventoryWriteChannel.OrderedBagKeys(dataId, dataId2), (MySqlConnection connection, MySqlTransaction tx) => ItemLedger.TradeTransferAsync(connection, tx, legs)).ConfigureAwait(continueOnCapturedContext: false);
			if (list == null)
			{
				return false;
			}
			await ApplyLedgerMoveSnapsAsync(player, list).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryMoveAccessoriesToInventoryAtomicAsync Exception: {arg}");
			return false;
		}
	}

	public static async Task ItemsMoveStackAsync(ExtPlayer player, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId, int count, int expectedSqlId = 0)
	{
		bool applyResync = true;
		try
		{
			if (!player.IsCharacterData())
			{
				applyResync = false;
			}
			else
			{
				if (!EconomyInputValidation.IsAllowedInventoryLocation(selectLocation) || !EconomyInputValidation.IsAllowedInventoryLocation(hoverLocation) || !EconomyInputValidation.IsPositiveAmount(count, 10000))
				{
					return;
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.LookingStats)
				{
					applyResync = false;
					return;
				}
				if ((hoverLocation == "backpack" || selectLocation == "backpack") && GetItemData(player, "accessories", 8).ItemId != ItemId.Bag)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет рюкзака", 1000);
					return;
				}
				if (IsTaynikiOther(player, hoverLocation))
				{
					NotifyTaynikiTakeOnly(player);
					return;
				}
				string selectLocationName = GetLocationName(player, selectLocation);
				string locationName = GetLocationName(player, hoverLocation);
				if (!CanMutateLocation(selectLocationName) || !CanMutateLocation(locationName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Инвентарь загружается. Попробуйте снова.", 2000);
					return;
				}
				InventoryItemData _sItem = GetItemDataSlotOrEmpty(player, selectLocation, selectSlotId);
				InventoryItemData _hItem = GetItemDataSlotOrEmpty(player, hoverLocation, hoverSlotId);
				if (IsTradeOfferLocation(selectLocation) || IsTradeOfferLocation(hoverLocation) || !MaterialSupplyRules.ValidateInventoryMove(player, selectLocationName, locationName, _sItem, _hItem, expectedSqlId))
				{
					return;
				}
				if (IsTradeReservedSql(player, _sItem.SqlId) || IsTradeReservedSql(player, _hItem.SqlId))
				{
					RejectReservedItem(player, selectLocation, selectSlotId);
					RejectReservedItem(player, hoverLocation, hoverSlotId);
				}
				else
				{
					if (_sItem.ItemId == ItemId.Debug || count > _sItem.Count || (selectLocation == "other" && !GunStockAccessService.TryValidateTake(player, selectLocationName, _sItem.ItemId, _sItem.Data)))
					{
						return;
					}
					bool isFromCache = IsTaynikiLocationName(selectLocationName) && (selectLocation == "other" || selectLocation == "Tayniki");
					string hoverLocationName = GetLocationName(player, hoverLocation);
					string destHoverLocation = hoverLocation;
					ExtPlayer livePlayer = player;
					bool pendingMove = false;
					int movedSqlId = 0;
					int pendingCount = count;
					bool flag = hoverLocation == "accessories" && hoverSlotId == 7 && BodyArmorCatalog.IsBodyArmor(_sItem.ItemId);
					if (flag)
					{
						flag = !(await TryAllowEquipBodyArmorAsync(livePlayer).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return;
					}
					RunWithInventoryLocks(selectLocationName ?? "", hoverLocationName, () =>
					{
						InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(livePlayer, selectLocation, selectSlotId);
						if (IsExpectedSqlMismatch(expectedSqlId, itemDataSlotOrEmpty))
						{
							RejectStaleTakeAndRefresh(livePlayer, selectLocationName ?? "", selectLocation, selectSlotId, itemDataSlotOrEmpty);
						}
						else if (_sItem.ItemId != ItemId.Debug && IsStaleTake(_sItem, itemDataSlotOrEmpty, count))
						{
							RejectStaleTakeAndRefresh(livePlayer, selectLocationName ?? "", selectLocation, selectSlotId, itemDataSlotOrEmpty);
						}
						else if (selectLocation == "other" && itemDataSlotOrEmpty.ItemId == ItemId.Debug)
						{
							UpdatePlayerItemData(livePlayer, selectLocationName ?? "", "other", selectSlotId, new InventoryItemData());
						}
						else
						{
							_sItem = itemDataSlotOrEmpty;
							_hItem = GetItemDataSlotOrEmpty(livePlayer, hoverLocation, hoverSlotId);
							if (hoverLocation == "accessories" && !TryValidateClothesGender(livePlayer, _sItem, out string errorText))
							{
								Notify.Send(livePlayer, NotifyType.Error, NotifyPosition.BottomCenter, errorText ?? "", 3000);
							}
							else if (_sItem.ItemId == _hItem.ItemId || _hItem.ItemId == ItemId.Debug)
							{
								if (hoverLocation == "other")
								{
									string[] array = hoverLocationName?.Split('_') ?? new string[0];
									destHoverLocation = ((array.Length != 0) ? array[0] : "inventory");
								}
								if (_hItem.ItemId != ItemId.Debug || count >= _sItem.Count || CanAddItemId(_sItem.ItemId))
								{
									movedSqlId = _sItem.SqlId;
									pendingCount = count;
									pendingMove = true;
								}
							}
						}
					});
					if (!pendingMove)
					{
						return;
					}
					if (!(await TryLedgerMoveAtomicAsync(livePlayer, selectLocation, (short)selectSlotId, hoverLocation, (short)hoverSlotId, pendingCount, null, expectedSqlId).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Trigger.SetMainTask(() =>
						{
							ResyncOpenInventoryUi(livePlayer);
						}, "ItemsMoveStackAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8657);
						applyResync = false;
						return;
					}
					applyResync = false;
					if (destHoverLocation == "vehicle")
					{
						Trigger.SetMainTask(() =>
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(livePlayer, 90);
						}, "ItemsMoveStackAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8664);
					}
					if (isFromCache && (hoverLocation == "inventory" || hoverLocation == "fastSlots" || hoverLocation == "backpack") && movedSqlId > 0)
					{
						SaveItemDropTimestamp(movedSqlId, DateTimeOffset.Now.ToUnixTimeSeconds());
					}
					if (selectLocation == "fastSlots" || hoverLocation == "fastSlots")
					{
						Trigger.SetMainTask(() =>
						{
							NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(livePlayer);
						}, "ItemsMoveStackAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8668);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ItemsMoveStack Exception: " + ex.ToString());
			applyResync = true;
		}
		finally
		{
			if (applyResync)
			{
				ResyncOpenInventoryUi(player);
			}
		}
	}

	public static async Task ItemsMoveAsync(ExtPlayer player, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId, int expectedSqlId = 0)
	{
		bool applyResync = true;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				applyResync = false;
				return;
			}
			if (sessionData.LookingStats)
			{
				applyResync = false;
				return;
			}
			string locationName = GetLocationName(player, selectLocation);
			string locationName2 = GetLocationName(player, hoverLocation);
			if (!CanMutateLocation(locationName) || !CanMutateLocation(locationName2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Инвентарь загружается. Попробуйте снова.", 2000);
				return;
			}
			if ((hoverLocation == "backpack" || selectLocation == "backpack") && GetItemData(player, "accessories", 8).ItemId != ItemId.Bag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет рюкзака", 1000);
				return;
			}
			InventoryItemData _sItem = GetItemDataSlotOrEmpty(player, selectLocation, selectSlotId);
			InventoryItemData _hItem = GetItemDataSlotOrEmpty(player, hoverLocation, hoverSlotId);
			ItemsInfo _hInfoItem = ItemsInfo[_hItem.ItemId];
			if (IsTradeOfferLocation(selectLocation) || IsTradeOfferLocation(hoverLocation))
			{
				await HandleTradeMoveAsync(player, selectLocation, selectSlotId, hoverLocation, hoverSlotId).ConfigureAwait(continueOnCapturedContext: false);
				applyResync = false;
				return;
			}
			if (IsTradeReservedSql(player, _sItem.SqlId) || IsTradeReservedSql(player, _hItem.SqlId))
			{
				RejectReservedItem(player, selectLocation, selectSlotId);
				RejectReservedItem(player, hoverLocation, hoverSlotId);
				return;
			}
			if (IsTaynikiOther(player, hoverLocation) && _sItem.ItemId != ItemId.Debug)
			{
				NotifyTaynikiTakeOnly(player);
				return;
			}
			string selectLocationName = GetLocationName(player, selectLocation);
			if (!MaterialSupplyRules.ValidateInventoryMove(player, selectLocationName, GetLocationName(player, hoverLocation), _sItem, _hItem, expectedSqlId) || (selectLocation == "other" && _sItem.ItemId != ItemId.Debug && (hoverLocation == "inventory" || hoverLocation == "fastSlots" || hoverLocation == "backpack") && !GunStockAccessService.TryValidateTake(player, selectLocationName, _sItem.ItemId, _sItem.Data)))
			{
				return;
			}
			if (selectLocation == "other" && selectLocationName != null && selectLocationName.StartsWith("vehicle_") && _sItem.ItemId != ItemId.Debug)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					string[] array = selectLocationName.Split('_');
					NeptuneEvo.VehicleData.Models.VehicleData vehicleData = ((array.Length < 2 || !int.TryParse(array[1], out var result)) ? VehicleManager.GetVehicleToNumber(selectLocationName.Replace("vehicle_", "")) : VehicleManager.GetVehicleToAutoId(result));
					if (vehicleData != null && vehicleData.OwnerUuid != characterData.UUID && characterData.AdminLVL <= 9 && _sItem.ItemId != ItemId.Debug)
					{
						if (!sessionData.TrunkTakeAllowed || !(DateTime.Now <= sessionData.TrunkTakeAllowedTime))
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleData.OwnerUuid);
							if (playerByUUID != null && playerByUUID.IsCharacterData())
							{
								if (playerByUUID.GetSessionData() != null && PlayerOfferGate.TryBeginRequest(playerByUUID, "TAKE_FROM_TRUNK", player, 30))
								{
									TrunkTakeRequestData value = new TrunkTakeRequestData
									{
										RequestPlayer = player,
										LocationName = selectLocationName,
										Location = "vehicle",
										SlotId = selectSlotId,
										Item = _hItem,
										ItemLog = _sItem
									};
									CharacterData characterData2 = playerByUUID.GetCharacterData();
									lock (TrunkTakeRequestsLock)
									{
										if (characterData2 != null)
										{
											TrunkTakeRequests[characterData2.UUID] = value;
										}
									}
									string text = (ItemsInfo.ContainsKey(_sItem.ItemId) ? ItemsInfo[_sItem.ItemId].Name : "предмет");
									EventSys.SendCoolMsg(playerByUUID, "Багажник", "Запрос на взятие предмета", $"{player.GetName()} ({player.GetUUID()}) хочет взять {text} (x{_sItem.Count}) из багажника вашего автомобиля. Y/N - разрешить/отклонить", "", 30000);
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Запрос отправлен владельцу автомобиля", 3000);
								}
								else
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец автомобиля занят другим запросом", 3000);
								}
								return;
							}
							ExtVehicle selectedVeh = sessionData.SelectData.SelectedVeh;
							if (selectedVeh == null)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось определить состояние багажника", 3000);
								return;
							}
							if (!(await TryIsTrunkDoorOpenAsync(selectedVeh)))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Багажник закрыт. Невозможно взять предметы из багажника чужого автомобиля без разрешения владельца", 3000);
								return;
							}
						}
						else
						{
							sessionData.TrunkTakeAllowed = false;
							sessionData.TrunkTakeAllowedTime = DateTime.MinValue;
						}
					}
				}
			}
			string hoverLocationName = GetLocationName(player, hoverLocation);
			bool isFromCache = IsTaynikiLocationName(selectLocationName) && (selectLocation == "other" || selectLocation == "Tayniki");
			ExtPlayer livePlayer = player;
			if (isFromCache && (hoverLocation == "inventory" || hoverLocation == "fastSlots" || hoverLocation == "backpack") && _hItem.ItemId != ItemId.Debug && _hItem.ItemId != _sItem.ItemId)
			{
				NotifyTaynikiTakeOnly(livePlayer);
				return;
			}
			bool moved = false;
			int movedSqlId = 0;
			int pendingKind = 0;
			int pendingMoveCount = 0;
			int pendingSqlIdA = 0;
			int pendingSqlIdB = 0;
			string sourceDataOverride = null;
			string hoverDataOverride = null;
			int? unequipNativeArmor = null;
			if ((hoverLocation == "accessories" && hoverSlotId == 7) || (selectLocation == "accessories" && selectSlotId == 7))
			{
				int value2 = ((!IsRageMainThread()) ? (await Trigger.RunOnMainThreadAsync(() => livePlayer.Armor, "ItemsMoveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8839).ConfigureAwait(continueOnCapturedContext: false)) : livePlayer.Armor);
				unequipNativeArmor = value2;
			}
			bool flag = hoverLocation == "accessories" && hoverSlotId == 7 && BodyArmorCatalog.IsBodyArmor(_sItem.ItemId);
			if (flag)
			{
				flag = !(await TryAllowEquipBodyArmorAsync(livePlayer).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return;
			}
			flag = selectLocation == "accessories" && selectSlotId == 7 && BodyArmorCatalog.IsBodyArmor(_hItem.ItemId);
			if (flag)
			{
				flag = !(await TryAllowEquipBodyArmorAsync(livePlayer).ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return;
			}
			RunWithInventoryLocks(selectLocationName ?? "", hoverLocationName, () =>
			{
				InventoryItemData itemDataSlotOrEmpty3 = GetItemDataSlotOrEmpty(livePlayer, selectLocation, selectSlotId);
				if (IsExpectedSqlMismatch(expectedSqlId, itemDataSlotOrEmpty3))
				{
					RejectStaleTakeAndRefresh(livePlayer, selectLocationName ?? "", selectLocation, selectSlotId, itemDataSlotOrEmpty3);
				}
				else if (_sItem.ItemId != ItemId.Debug && IsStaleTake(_sItem, itemDataSlotOrEmpty3, 1))
				{
					RejectStaleTakeAndRefresh(livePlayer, selectLocationName ?? "", selectLocation, selectSlotId, itemDataSlotOrEmpty3);
				}
				else if (selectLocation == "other" && itemDataSlotOrEmpty3.ItemId == ItemId.Debug)
				{
					UpdatePlayerItemData(livePlayer, selectLocationName ?? "", "other", selectSlotId, new InventoryItemData());
				}
				else
				{
					_sItem = itemDataSlotOrEmpty3;
					_hItem = GetItemDataSlotOrEmpty(livePlayer, hoverLocation, hoverSlotId);
					_hInfoItem = ItemsInfo[_hItem.ItemId];
					string errorText2;
					if (hoverLocation == "accessories" && !TryValidateClothesGender(livePlayer, _sItem, out string errorText))
					{
						Notify.Send(livePlayer, NotifyType.Error, NotifyPosition.BottomCenter, errorText ?? "", 3000);
					}
					else if (selectLocation == "accessories" && !TryValidateClothesGender(livePlayer, _hItem, out errorText2))
					{
						Notify.Send(livePlayer, NotifyType.Error, NotifyPosition.BottomCenter, errorText2 ?? "", 3000);
					}
					else
					{
						if (hoverLocation == "accessories" && hoverSlotId == 7 && BodyArmorCatalog.IsBodyArmor(_hItem.ItemId))
						{
							hoverDataOverride = BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(_hItem.Data ?? "", GetBodyArmorHpForUnequip(livePlayer, sessionData, _hItem, unequipNativeArmor.GetValueOrDefault()), BodyArmorCatalog.GetMaxArmor(_hItem.ItemId));
						}
						if (selectLocation == "accessories" && selectSlotId == 7 && BodyArmorCatalog.IsBodyArmor(_sItem.ItemId))
						{
							sourceDataOverride = BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(_sItem.Data ?? "", GetBodyArmorHpForUnequip(livePlayer, sessionData, _sItem, unequipNativeArmor.GetValueOrDefault()), BodyArmorCatalog.GetMaxArmor(_sItem.ItemId));
						}
						if (isFromCache && (hoverLocation == "inventory" || hoverLocation == "fastSlots" || hoverLocation == "backpack"))
						{
							int num = _sItem.Count;
							if (_hItem.ItemId == _sItem.ItemId && _sItem.ItemId != ItemId.Debug && ItemsInfo.ContainsKey(_sItem.ItemId) && ItemsInfo[_sItem.ItemId].Stack > 1)
							{
								int num2 = ItemsInfo[_sItem.ItemId].Stack - _hItem.Count;
								if (num2 <= 0)
								{
									return;
								}
								num = Math.Min(_sItem.Count, num2);
							}
							else if (_hItem.ItemId != ItemId.Debug && _hItem.ItemId != _sItem.ItemId)
							{
								return;
							}
							movedSqlId = _sItem.SqlId;
							pendingMoveCount = num;
							pendingKind = 1;
						}
						else if (_sItem.ItemId == _hItem.ItemId && _hInfoItem.Stack > 1 && _sItem.ItemId != ItemId.Debug)
						{
							int num3 = _hInfoItem.Stack - _hItem.Count;
							if (num3 > 0)
							{
								pendingMoveCount = Math.Min(_sItem.Count, num3);
								movedSqlId = _sItem.SqlId;
								pendingKind = 1;
							}
						}
						else if (_hItem.ItemId == ItemId.Debug || _hItem.SqlId <= 0)
						{
							if (_sItem.ItemId != ItemId.Debug)
							{
								movedSqlId = _sItem.SqlId;
								pendingMoveCount = _sItem.Count;
								pendingKind = 1;
							}
						}
						else if (_hItem.ItemId != ItemId.Debug && _sItem.ItemId != ItemId.Debug)
						{
							pendingKind = 2;
							pendingSqlIdA = ((expectedSqlId > 0) ? expectedSqlId : _sItem.SqlId);
							pendingSqlIdB = _hItem.SqlId;
						}
					}
				}
			});
			if (pendingKind == 1)
			{
				if (!(await TryLedgerMoveAtomicAsync(livePlayer, selectLocation, (short)selectSlotId, hoverLocation, (short)hoverSlotId, pendingMoveCount, sourceDataOverride).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Trigger.SetMainTask(() =>
					{
						ResyncOpenInventoryUi(livePlayer);
					}, "ItemsMoveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8945);
					applyResync = false;
					return;
				}
				moved = true;
			}
			else if (pendingKind == 2)
			{
				if (!(await TryLedgerSwapAtomicAsync(livePlayer, selectLocation, (short)selectSlotId, sourceDataOverride, hoverLocation, (short)hoverSlotId, hoverDataOverride, pendingSqlIdA, pendingSqlIdB).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Trigger.SetMainTask(() =>
					{
						NotifyItemAlreadyTaken(livePlayer);
						ResyncOpenInventoryUi(livePlayer);
					}, "ItemsMoveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 8959);
					applyResync = false;
					return;
				}
				moved = true;
			}
			if (!moved)
			{
				return;
			}
			applyResync = false;
			if (selectLocation == "fastSlots" && hoverLocation == "fastSlots")
			{
				int index = sessionData.ActiveWeap.Index;
				if (index == selectSlotId)
				{
					InventoryItemData itemDataSlotOrEmpty = GetItemDataSlotOrEmpty(livePlayer, "fastSlots", hoverSlotId);
					if (itemDataSlotOrEmpty.ItemId != ItemId.Debug)
					{
						sessionData.ActiveWeap = new ItemStruct("", hoverSlotId, itemDataSlotOrEmpty);
					}
				}
				else if (index == hoverSlotId)
				{
					InventoryItemData itemDataSlotOrEmpty2 = GetItemDataSlotOrEmpty(livePlayer, "fastSlots", selectSlotId);
					if (itemDataSlotOrEmpty2.ItemId != ItemId.Debug)
					{
						sessionData.ActiveWeap = new ItemStruct("", selectSlotId, itemDataSlotOrEmpty2);
					}
				}
			}
			if (isFromCache && (hoverLocation == "inventory" || hoverLocation == "fastSlots" || hoverLocation == "backpack") && movedSqlId > 0)
			{
				SaveItemDropTimestamp(movedSqlId, DateTimeOffset.Now.ToUnixTimeSeconds());
			}
			if (!(selectLocation == "fastSlots") && !(hoverLocation == "fastSlots") && !(selectLocation == "accessories") && !(hoverLocation == "accessories"))
			{
				return;
			}
			string sel = selectLocation;
			string hov = hoverLocation;
			int sIdx = selectSlotId;
			int hIdx = hoverSlotId;
			Trigger.SetMainTask(() =>
			{
				if (sel == "fastSlots" || hov == "fastSlots")
				{
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(livePlayer);
				}
				if (sel == "accessories" || hov == "accessories")
				{
					if (sel == "accessories")
					{
						AccessoriesUse(livePlayer, sIdx);
					}
					if (hov == "accessories")
					{
						AccessoriesUse(livePlayer, hIdx);
					}
					ClothesComponents.UpdateClothes(livePlayer);
				}
				if (livePlayer.IsCharacterData() && ((sel == "accessories" && sIdx == 7) || (hov == "accessories" && hIdx == 7)))
				{
					SyncAccessorySlot7BodyArmorSkinDisplayData(livePlayer, persistSql: true, notifyClient: true);
				}
			}, "ItemsMoveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9001);
		}
		catch (Exception ex)
		{
			Log.Write("ItemsMove Exception: " + ex.ToString());
			applyResync = true;
		}
		finally
		{
			if (applyResync)
			{
				ResyncOpenInventoryUi(player);
			}
		}
	}

	private static void StripWrongGenderAccessories(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		string locationName = $"char_{characterData.UUID}";
		EnsureLoaded(locationName);
		bool flag = false;
		for (int i = 0; i < InventoryMaxSlots["accessories"]; i++)
		{
			InventoryItemData inventoryItemData = CopyItem(GetItemDataSlotOrEmpty(player, "accessories", i));
			if (inventoryItemData.ItemId == ItemId.Debug || !ItemsInfo.ContainsKey(inventoryItemData.ItemId) || ItemsInfo[inventoryItemData.ItemId].functionType != newItemType.Clothes || BodyArmorCatalog.IsBodyArmor(inventoryItemData.ItemId) || characterData.Gender == inventoryItemData.GetGender())
			{
				continue;
			}
			inventoryItemData.Count = ClothesAddCount(inventoryItemData.ItemId, inventoryItemData.Count);
			if (inventoryItemData.Count >= 1)
			{
				if (AddItem(player, locationName, "inventory", inventoryItemData) != -1)
				{
					ClearSlotAfterSqlMove(player, "accessories", i);
					flag = true;
				}
				else if (TryDropSlot(player, "accessories", i, inventoryItemData))
				{
					flag = true;
				}
			}
		}
		if (flag)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Снята одежда другого пола", 3000);
		}
	}

	public static void LoadAccessories(ExtPlayer player, bool gender = true, bool isUpdateClothes = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			string locationName = "";
			if (characterData == null)
			{
				locationName = $"char_{sessionData.SelectUUID}";
			}
			else
			{
				gender = characterData.Gender;
				locationName = $"char_{characterData.UUID}";
			}
			if (characterData != null && IsRageMainThread())
			{
				if (IsLocationReady(locationName))
				{
					StripWrongGenderAccessories(player);
					ApplyAccessoriesVisuals(player, gender, isUpdateClothes);
					return;
				}
				ExtPlayer p = player;
				bool g = gender;
				bool upd = isUpdateClothes;
				DeferOffMain(async () =>
				{
					if (TryEnsureLoaded(locationName) && IsLocationReady(locationName))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							StripWrongGenderAccessories(p);
						}, "LoadAccessories", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9102).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ApplyAccessoriesVisuals(p, g, upd);
						}, "LoadAccessories", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9103).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, "LoadAccessories");
				return;
			}
			EnsureLoaded(locationName);
			if (characterData != null)
			{
				StripWrongGenderAccessories(player);
			}
			if (!IsRageMainThread())
			{
				ExtPlayer p2 = player;
				bool g2 = gender;
				bool upd2 = isUpdateClothes;
				Trigger.SetMainTask(() =>
				{
					ApplyAccessoriesVisuals(p2, g2, upd2);
				}, "LoadAccessories", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9116);
			}
			else
			{
				ApplyAccessoriesVisuals(player, gender, isUpdateClothes);
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadAccessories Exception: " + ex.ToString());
		}
	}

	internal static void ApplyAccessoriesVisuals(ExtPlayer player, bool gender, bool isUpdateClothes, bool persistArmorNormalization = true)
	{
		ClothesComponents.SetClothes(player, 10, Customization.EmtptySlots[gender][10], 0);
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < InventoryMaxSlots["accessories"]; i++)
		{
			if (new List<int> { 0, 1, 2, 3 }.Contains(i))
			{
				if (!flag2)
				{
					AccessoriesUse(player, i, toggled: true, gender, persistArmorNormalization);
					flag2 = true;
				}
			}
			else if (new List<int> { 5, 6, 9, 12 }.Contains(i))
			{
				if (!flag)
				{
					AccessoriesUse(player, i, toggled: true, gender, persistArmorNormalization);
					flag = true;
				}
			}
			else
			{
				AccessoriesUse(player, i, toggled: true, gender, persistArmorNormalization);
			}
		}
		if (isUpdateClothes)
		{
			ClothesComponents.UpdateClothes(player);
		}
	}

	public static bool ChangeAccessoriesItem(ExtPlayer player, int SlotId, string ItemData = "", bool UpdateSlot = false, ItemId DunamicId = ItemId.Debug)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			int slot = SlotId;
			string data = ItemData;
			bool upd = UpdateSlot;
			ItemId dyn = DunamicId;
			DeferOffMain(() => ChangeAccessoriesItemAsync(p, slot, data, upd, dyn), "ChangeAccessoriesItem");
			Log.Write($"ChangeAccessoriesItem deferred on Main slot={SlotId}");
			return false;
		}
		return ChangeAccessoriesItemAsync(player, SlotId, ItemData, UpdateSlot, DunamicId).GetAwaiter().GetResult();
	}

	public static async Task<bool> ChangeAccessoriesItemAsync(ExtPlayer player, int SlotId, string ItemData = "", bool UpdateSlot = false, ItemId DunamicId = ItemId.Debug)
	{
		_ = 3;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			ItemId ItemId = ((DunamicId == ItemId.Debug) ? AccessoriesInfo[SlotId] : DunamicId);
			bool flag = SlotId == 7 && BodyArmorCatalog.IsBodyArmor(ItemId);
			if (flag)
			{
				flag = !(await TryAllowEquipBodyArmorAsync(player));
			}
			if (flag)
			{
				return false;
			}
			if (!TryValidateClothesGender(player, new InventoryItemData(0, ItemId, 1, ItemData), out string _))
			{
				return false;
			}
			if (!UpdateSlot)
			{
				if (GetItemData(player, "accessories", SlotId).ItemId == ItemId.Debug)
				{
					if (!(await AddSqlItemAsync(player, $"char_{characterData.UUID}", "accessories", ItemId, SlotId, 1, ItemData).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return false;
					}
				}
				else if ((await AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", ItemId, 1, ItemData).ConfigureAwait(continueOnCapturedContext: false)).Item1 == -1)
				{
					return false;
				}
			}
			else
			{
				string locationName = $"char_{characterData.UUID}";
				InventoryItemData itemData = GetItemData(player, "accessories", SlotId);
				if (itemData.ItemId != ItemId.Debug)
				{
					if (AddItem(player, locationName, "inventory", itemData) == -1)
					{
						return false;
					}
					ClearSlotAfterSqlMove(player, "accessories", SlotId);
				}
				if (!(await AddSqlItemAsync(player, locationName, "accessories", ItemId, SlotId, 1, ItemData).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("ChangeAccessoriesItemAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static void AccessoriesUse(ExtPlayer player, int SlotId, bool toggled = false, bool gender = true, bool persistArmorNormalization = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (characterData == null && (!toggled || sessionData.SelectUUID <= 0)) || !ClothesComponents.ClothesComponentData.ContainsKey(gender) || (!toggled && sessionData.TempBizID != -1))
			{
				return;
			}
			if (!toggled && NeptuneEvo.AdminDuty.Repository.IsClothesSlotLocked(player, SlotId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
				return;
			}
			if (characterData != null)
			{
				gender = ((player.GetSkin() != PedHash.FreemodeMale01 && player.GetSkin() != PedHash.FreemodeFemale01) ? characterData.Gender : (player.GetSkin() == PedHash.FreemodeMale01));
			}
			InventoryItemData inventoryItemData;
			if (SlotId == 7)
			{
				InventoryItemData itemData = GetItemData(player, "accessories", 7);
				inventoryItemData = (BodyArmorCatalog.IsBodyArmor(itemData.ItemId) ? itemData : ClothesComponents.GetItemData(player, "accessories", SlotId));
			}
			else
			{
				inventoryItemData = ClothesComponents.GetItemData(player, "accessories", SlotId);
			}
			int num = 0;
			int texture = 0;
			int variation2;
			int texture3;
			if (BodyArmorCatalog.IsBodyArmor(inventoryItemData.ItemId))
			{
				if (inventoryItemData.TryGetVariationTexture(out var variation, out var texture2))
				{
					num = ((variation != -1) ? variation : 0);
					texture = ((texture2 != -1) ? texture2 : 0);
				}
			}
			else if (SlotId != 7)
			{
				Dictionary<string, int> data = inventoryItemData.GetData();
				num = ((data["Variation"] != -1) ? data["Variation"] : 0);
				texture = ((data["Texture"] != -1) ? data["Texture"] : 0);
			}
			else if (inventoryItemData.TryGetVariationTexture(out variation2, out texture3))
			{
				num = ((variation2 != -1) ? variation2 : 0);
				texture = ((texture3 != -1) ? texture3 : 0);
			}
			switch (SlotId)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				ClothesComponents.SetHat(player, gender);
				break;
			case 4:
				if (inventoryItemData.ItemId != ItemId.Debug)
				{
					num = ((!ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Accessories, out ConcurrentDictionary<int, ClothesData> map6) || !map6.ContainsKey(num)) ? Customization.EmtptySlots[gender][7] : map6[num].Variation);
				}
				else
				{
					num = Customization.EmtptySlots[gender][7];
				}
				ClothesComponents.SetClothes(player, 7, num, texture);
				break;
			case 5:
			case 6:
			case 9:
			case 12:
				ClothesComponents.SetTop(player, gender);
				break;
			case 7:
			{
				inventoryItemData = GetItemData(player, "accessories", 7);
				if (inventoryItemData.ItemId == ItemId.Debug && characterData != null)
				{
					sessionData.ArmorHealth = -1;
					AnticheatTac.SetPlayerArmor(player, 0);
				}
				ArmorSkinSlot9Resolver.ResolveForAccessoryUse(player, inventoryItemData, gender, num, texture, out int d, out int t, out string serviceSerialSlug);
				int drawable = d;
				int texture4 = t;
				CharacterData characterData2 = characterData ?? sessionData.ArmorSkinSelectPreview;
				if (characterData2 != null && BodyArmorCatalog.IsBodyArmor(inventoryItemData.ItemId))
				{
					string serviceSerialSlug2 = serviceSerialSlug ?? string.Empty;
					ArmorSkinApplying.BeginApplyContext(new ArmorSkinApplyContext(inventoryItemData.ItemId, serviceSerialSlug2));
					try
					{
						ArmorSkinApplying.TryApply(characterData2, gender, ref drawable, ref texture4);
					}
					finally
					{
						ArmorSkinApplying.EndApplyContext();
					}
				}
				else if (characterData2 != null)
				{
					ArmorSkinApplying.TryApply(characterData2, gender, ref drawable, ref texture4);
				}
				ClothesComponents.SetClothes(player, 9, drawable, texture4);
				if (inventoryItemData.ItemId == ItemId.Debug || characterData == null)
				{
					break;
				}
				bool flag = false;
				int result2;
				if (BodyArmorCatalog.IsBodyArmor(inventoryItemData.ItemId))
				{
					int maxArmor = BodyArmorCatalog.GetMaxArmor(inventoryItemData.ItemId);
					int num2 = BodyArmorSerial.ParseArmorHpFromItemData(inventoryItemData.Data ?? "", maxArmor);
					result2 = BodyArmorCatalog.ResolveAppliedArmorHp(player, inventoryItemData, (num2 >= 0) ? Math.Clamp(num2, 0, maxArmor) : 0);
					flag = num2 != result2;
					if (flag & persistArmorNormalization)
					{
						inventoryItemData.Data = BodyArmorSerial.DataWithArmorHp(inventoryItemData.Data ?? "", result2, maxArmor);
					}
				}
				else
				{
					string text = inventoryItemData.Data ?? "0";
					string[] array = text.Split('|');
					if (!int.TryParse((array.Length > 1) ? array[^1] : text, out result2))
					{
						result2 = -1;
					}
				}
				if (result2 < 0)
				{
					break;
				}
				if (flag & persistArmorNormalization)
				{
					string text2 = $"char_{characterData.UUID}";
					if (inventoryItemData.SqlId != 0)
					{
						string dataCopy = inventoryItemData.Data;
						string loc = text2;
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							_ = 1;
							try
							{
								List<ItemLedger.MutationSnap> list = await LedgerUpdateDataInSlotAsync(loc, "accessories", 7, dataCopy).ConfigureAwait(continueOnCapturedContext: false);
								if (list != null && list.Count > 0)
								{
									await ItemRamHydrator.HydrateCommittedAsync(loc, "accessories", list).ConfigureAwait(continueOnCapturedContext: false);
								}
							}
							catch (Exception arg)
							{
								Log.Write($"AccessoriesUse armor persist Exception: {arg}");
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AccessoriesUse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9390) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
					UpdatePlayerItemData(player, text2, "accessories", 7, inventoryItemData);
				}
				sessionData.ArmorHealth = result2;
				sessionData.ArmorItemSqlId = inventoryItemData.SqlId;
				AnticheatTac.SetPlayerArmor(player, result2);
				if (!toggled)
				{
					Trigger.PlayTimedUseAnimation(player, "clothingshirt", "try_shirt_positive_d", 49, 1500, null, null, skipPlayIfInVehicle: true);
				}
				break;
			}
			case 8:
				if (characterData != null && !toggled)
				{
					isBackpackItemsData(player, init: true);
				}
				if (inventoryItemData.ItemId == ItemId.BagWithMoney)
				{
					if (long.TryParse(inventoryItemData.Data, out var result))
					{
						if (result < SafeMain.MaxMoneyInBag)
						{
							ClothesComponents.SetClothes(player, 5, 44, 0);
						}
						else
						{
							ClothesComponents.SetClothes(player, 5, 45, 0);
						}
					}
					else
					{
						ClothesComponents.SetClothes(player, 5, 44, 0);
					}
				}
				else if (inventoryItemData.ItemId == ItemId.BagWithDrill)
				{
					ClothesComponents.SetClothes(player, 5, 41, 0);
				}
				else if (inventoryItemData.ItemId == ItemId.Bag)
				{
					num = ((!ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Bugs, out ConcurrentDictionary<int, ClothesData> map2) || !map2.ContainsKey(num)) ? Customization.EmtptySlots[gender][5] : map2[num].Variation);
					ClothesComponents.SetClothes(player, 5, num, texture);
				}
				else
				{
					ClothesComponents.SetClothes(player, 5, Customization.EmtptySlots[gender][5], 0);
				}
				break;
			case 10:
			{
				if (inventoryItemData.ItemId == ItemId.Debug)
				{
					ClothesComponents.ClearAccessory(player, 7, isBlock: false);
					break;
				}
				if (ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Bracelets, out ConcurrentDictionary<int, ClothesData> map4) && map4.ContainsKey(num))
				{
					num = map4[num].Variation;
				}
				ClothesComponents.SetAccessories(player, 7, num, texture);
				break;
			}
			case 11:
			{
				if (inventoryItemData.ItemId == ItemId.Debug)
				{
					ClothesComponents.ClearAccessory(player, 6, isBlock: false);
					break;
				}
				if (ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Watches, out ConcurrentDictionary<int, ClothesData> map3) && map3.ContainsKey(num))
				{
					num = map3[num].Variation;
				}
				ClothesComponents.SetAccessories(player, 6, num, texture);
				break;
			}
			case 13:
				if (inventoryItemData.ItemId != ItemId.Debug)
				{
					num = ((!ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Shoes, out ConcurrentDictionary<int, ClothesData> map5) || !map5.ContainsKey(num)) ? Customization.EmtptySlots[gender][6] : map5[num].Variation);
				}
				else
				{
					num = Customization.EmtptySlots[gender][6];
				}
				ClothesComponents.SetClothes(player, 6, num, texture);
				break;
			case 14:
			{
				if (inventoryItemData.ItemId == ItemId.Debug && ClothesComponents.TryGetClothesMap(gender, ClothesComponent.Decals, out ConcurrentDictionary<int, ClothesData> map) && map.ContainsKey(num))
				{
					num = map[num].Variation;
				}
				ClothesComponents.SetClothes(player, 10, num, texture);
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AccessoriesUse Exception: " + ex.ToString());
		}
	}

	private static bool WarsHasActiveGangCapture()
	{
		return NeptuneEvo.World.War.Repository.Wars.Values.Any((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Gangs);
	}

	private static Task RunUseMainAsync(Action action)
	{
		return Trigger.RunOnMainThreadAsync(action, "RunUseMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9522);
	}

	private static Task<T> RunUseMainAsync<T>(Func<T> func)
	{
		return Trigger.RunOnMainThreadAsync(func, "RunUseMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9524);
	}

	public static void ItemsUse(ExtPlayer player, string ArrayName, int Index, bool fastSlotsToggled = true)
	{
		DeferOffMain(() => ItemsUseAsync(player, ArrayName, Index, fastSlotsToggled), "ItemsUse");
	}

	public static async Task ItemsUseAsync(ExtPlayer player, string ArrayName, int Index, bool fastSlotsToggled = true)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.LookingStats)
			{
				return;
			}
			InventoryItemData Item = GetItemDataSlotOrEmpty(player, ArrayName, Index);
			if (Item.ItemId == ItemId.Debug)
			{
				return;
			}
			if (IsTradeReservedSql(player, Item.SqlId) || Item.Locked)
			{
				RejectReservedItem(player, ArrayName, Index);
				return;
			}
			ItemsInfo ItemInfo = ItemsInfo[Item.ItemId];
			string Name = ItemInfo.Name;
			if (await HalloweenEvent.TryUsePhotoAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false) || await CraftProductCrates.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false) || await CraftToolService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false) || await AirHornItemService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false) || await ParachuteItemService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false) || await MedicalBagService.TryOpenAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false))
			{
				return;
			}
			bool flag = ArrayName == "inventory" || ArrayName == "fastSlots" || (ArrayName == "other" && MedicalBagService.IsContainer(sessionData.InventoryOtherLocationName));
			if (flag)
			{
				flag = await MedicalItemService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag)
			{
				return;
			}
			flag = await FoodItemService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false);
			if (!flag)
			{
				flag = await FractionRewardItems.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false);
			}
			bool flag2 = flag;
			if (!flag2)
			{
				flag2 = await CosmeticItemService.TryUseAsync(player, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (flag2)
			{
				return;
			}
			if (ArrayName == "accessories")
			{
				if (Index == 8 && (Item.ItemId == ItemId.BagWithDrill || Item.ItemId == ItemId.BagWithMoney))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
					});
					return;
				}
				if (BodyArmorCatalog.IsBodyArmor(Item.ItemId))
				{
					if (sessionData.KilledData.Time > DateTime.Now)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете использовать предметы сразу после получения урона.", 3000);
						});
						return;
					}
					InventoryItemData inventoryItemData = Item;
					inventoryItemData.Data = await RunUseMainAsync(() => BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(Item.Data ?? "", GetBodyArmorHpForUnequip(player, sessionData, Item, player.Armor), BodyArmorCatalog.GetMaxArmor(Item.ItemId)));
				}
				string charLoc = $"char_{characterData.UUID}";
				int destSlot = -1;
				int moveCount = 0;
				string dataOverride = null;
				RunWithInventoryLock(charLoc, () =>
				{
					InventoryItemData itemData3 = GetItemData(player, ArrayName, Index);
					if (itemData3.SqlId == Item.SqlId && itemData3.ItemId == Item.ItemId && itemData3.ItemId != ItemId.Debug)
					{
						destSlot = FirstEmptyBagSlot(charLoc, "inventory", 35);
						moveCount = ((itemData3.Count <= 0) ? 1 : itemData3.Count);
						if (BodyArmorCatalog.IsBodyArmor(Item.ItemId))
						{
							dataOverride = Item.Data;
						}
					}
				});
				flag2 = destSlot < 0;
				if (!flag2)
				{
					flag2 = !(await TryLedgerMoveAtomicAsync(player, ArrayName, (short)Index, "inventory", (short)destSlot, moveCount, dataOverride).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag2)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					});
					return;
				}
				int unequipSlot = Index;
				await RunUseMainAsync(() =>
				{
					player.DeleteAccessories(unequipSlot);
					AccessoriesUse(player, unequipSlot);
					ClothesComponents.UpdateClothes(player);
					Sounds.PlaySelfAndNearby(player, "inventory/clothes");
				});
				return;
			}
			if ((ArrayName == "fastSlots") & fastSlotsToggled)
			{
				await WeaponRepository.ChangeWeaponFromInventoryAsync(player, Index + 1).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			if (ArrayName != "inventory" && ArrayName != "fastSlots")
			{
				if (Item.ItemId == ItemId.CarCoupon && sessionData.InventoryOtherLocationName != null && sessionData.InventoryOtherLocationName.StartsWith("warehouse_"))
				{
					if (string.IsNullOrWhiteSpace(Item.Data))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: модель автомобиля не указана", 3000);
						});
						return;
					}
					int vehiclesCarCountToPlayer = VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0);
					if (vehiclesCarCountToPlayer >= GarageManager.GetMaxOwnedVehicles(player))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxcarsCoupon), 6000);
						});
						return;
					}
					House houseWithGarageSpace = HouseManager.GetHouseWithGarageSpace(player, vehiclesCarCountToPlayer);
					if (houseWithGarageSpace != null)
					{
						Garage garageData = houseWithGarageSpace.GetGarageData();
						if (garageData == null || vehiclesCarCountToPlayer >= GarageManager.GarageTypes[garageData.Type].MaxCars)
						{
							await RunUseMainAsync(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxcarsCoupon), 6000);
							});
							return;
						}
					}
					await RunUseMainAsync(() =>
					{
						VehicleManager.Create(player, Item.Data, new Color(225, 225, 225), new Color(225, 225, 225), 1000, 100, LangFunc.GetText(LangType.Ru, DataName.CouponActivate, Item.Data), "CarCoupon(" + Item.Data, -1L);
					});
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouUsed, Name), 3000);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.GameLog.Items($"usedItem({Item.SqlId})", $"char_{characterData.UUID}", Convert.ToInt32(Item.ItemId), 1, Item.Data ?? "");
					});
					await RemoveIndexAsync(player, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
					await RunUseMainAsync(() =>
					{
						ItemsClose(player, Event: true);
					});
					return;
				}
				string destLoc = $"char_{characterData.UUID}";
				string srcLoc = GetLocationName(player, ArrayName);
				int num = -1;
				InventoryItemData freshTake = null;
				RunWithInventoryLocks(destLoc, srcLoc, () =>
				{
					InventoryItemData itemData3 = GetItemData(player, ArrayName, Index);
					if (itemData3.SqlId == Item.SqlId && itemData3.ItemId == Item.ItemId && itemData3.ItemId != ItemId.Debug)
					{
						freshTake = itemData3;
					}
				});
				if (freshTake != null)
				{
					num = await AddItemAsync(player, destLoc, "inventory", freshTake).ConfigureAwait(continueOnCapturedContext: false);
					if (num >= 0 || num == -2)
					{
						RunWithInventoryLocks(destLoc, srcLoc, () =>
						{
							ClearSlotAfterSqlMove(player, ArrayName, Index);
						});
					}
				}
				if (num < 0)
				{
					if (num == -1)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
						});
					}
				}
				else
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGot, Name), 3000);
					});
				}
				return;
			}
			bool success = false;
			if (ItemInfo.functionType == newItemType.Clothes)
			{
				if (sessionData.KilledData.Time > DateTime.Now)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете использовать предметы сразу после получения урона.", 3000);
					});
					return;
				}
				flag2 = BodyArmorCatalog.IsBodyArmor(Item.ItemId);
				if (flag2)
				{
					flag2 = !(await TryAllowEquipBodyArmorAsync(player));
				}
				if (flag2)
				{
					return;
				}
				if (!TryValidateClothesGender(player, Item, out string genderError))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, genderError ?? "", 3000);
					});
					return;
				}
				foreach (KeyValuePair<int, ItemId> key in AccessoriesInfo)
				{
					if (key.Value != Item.ItemId && (key.Key != 7 || !BodyArmorCatalog.IsBodyArmor(Item.ItemId)))
					{
						continue;
					}
					if (key.Key == 8 && Item.ItemId == ItemId.Bag && sessionData != null && NeptuneEvo.Events.HummerWars.Repository.IsInVzhZone(player))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В зоне ВЗХ запрещены: наручники, стяжки, мешки.", 3000);
						});
						return;
					}
					InventoryItemData AccessoriesItem = GetItemDataSlotOrEmpty(player, "accessories", key.Key);
					if (key.Key == 8 && (AccessoriesItem.ItemId == ItemId.BagWithDrill || AccessoriesItem.ItemId == ItemId.BagWithMoney))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
						});
						return;
					}
					if (BodyArmorCatalog.IsBodyArmor(AccessoriesItem.ItemId))
					{
						InventoryItemData inventoryItemData = AccessoriesItem;
						inventoryItemData.Data = await RunUseMainAsync(() => BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(AccessoriesItem.Data ?? "", GetBodyArmorHpForUnequip(player, sessionData, AccessoriesItem, player.Armor), BodyArmorCatalog.GetMaxArmor(AccessoriesItem.ItemId)));
					}
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/clothes");
					});
					int accessoriesSlot = key.Key;
					if (AccessoriesItem.ItemId == ItemId.Debug)
					{
						int moveCount2 = ((Item.Count <= 0) ? 1 : Item.Count);
						if (!(await TryLedgerMoveAtomicAsync(player, ArrayName, (short)Index, "accessories", (short)accessoriesSlot, moveCount2).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await RunUseMainAsync(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
							});
							return;
						}
						await RunUseMainAsync(() =>
						{
							player.DeleteAccessories(accessoriesSlot);
							AccessoriesUse(player, accessoriesSlot);
							ClothesComponents.UpdateClothes(player);
							if (BodyArmorCatalog.IsBodyArmor(Item.ItemId) && accessoriesSlot == 7)
							{
								SyncAccessorySlot7BodyArmorSkinDisplayData(player, persistSql: true, notifyClient: true);
							}
						});
						return;
					}
					if (!(await SwapSlotsAsync(player, ArrayName, Index, Item, "accessories", accessoriesSlot, AccessoriesItem).ConfigureAwait(continueOnCapturedContext: false)))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
						});
						return;
					}
					await RunUseMainAsync(() =>
					{
						player.DeleteAccessories(accessoriesSlot);
						AccessoriesUse(player, accessoriesSlot);
						ClothesComponents.UpdateClothes(player);
						if (BodyArmorCatalog.IsBodyArmor(Item.ItemId) && accessoriesSlot == 7)
						{
							SyncAccessorySlot7BodyArmorSkinDisplayData(player, persistSql: true, notifyClient: true);
						}
					});
					return;
				}
			}
			else
			{
				if (WorkToolHandLogic.IsHandPropItem(Item.ItemId) || ItemInfo.functionType == newItemType.Weapons || ItemInfo.functionType == newItemType.MeleeWeapons)
				{
					if (ItemInfo.functionType == newItemType.Weapons || ItemInfo.functionType == newItemType.MeleeWeapons)
					{
						uint hash = (uint)WeaponRepository.GetHash(Item.ItemId.ToString());
						if (WeaponComponents.WeaponsComponents.ContainsKey(hash))
						{
							if (sessionData.InventoryOtherLocationName == $"weapon_{Item.SqlId}")
							{
								OtherClose(player);
							}
							else
							{
								LoadOtherItemsData(player, "weapon", Item.SqlId.ToString(), 9, WeaponComponents.WeaponsComponents[hash].Count, $"{(int)Item.ItemId}_{Item.SqlId}");
							}
							return;
						}
					}
					string srcLoc = $"char_{characterData.UUID}";
					int num2 = -1;
					InventoryItemData freshFast = null;
					RunWithInventoryLock(srcLoc, () =>
					{
						InventoryItemData itemData3 = GetItemData(player, ArrayName, Index);
						if (itemData3.SqlId == Item.SqlId && itemData3.ItemId == Item.ItemId && itemData3.ItemId != ItemId.Debug)
						{
							freshFast = itemData3;
						}
					});
					if (freshFast != null)
					{
						num2 = await AddItemAsync(player, srcLoc, "fastSlots", freshFast, InventoryMaxSlots["fastSlots"]).ConfigureAwait(continueOnCapturedContext: false);
						if (num2 >= 0 || num2 == -2)
						{
							RunWithInventoryLock(srcLoc, () =>
							{
								ClearSlotAfterSqlMove(player, ArrayName, Index);
							});
						}
					}
					if (num2 < 0)
					{
						if (num2 == -1)
						{
							await RunUseMainAsync(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							});
						}
					}
					else
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FastSlotAdd), 3000);
						});
					}
					return;
				}
				if (Item.ItemId == ItemId.Spank)
				{
					if (sessionData.KilledData.Time > DateTime.Now)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете использовать предметы сразу после получения урона.", 3000);
						});
						return;
					}
					SpankResistData rdata = sessionData.SpankResistData;
					if (rdata.Time > 0)
					{
						string message = $"Можно использовать через {rdata.Time} сек.";
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
						});
						return;
					}
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					rdata.Time = 120;
					await RunUseMainAsync(() =>
					{
						if (!player.IsInVehicle)
						{
							Trigger.PlayAnimation(player, "mp_suicide", "pill_fp", 49);
						}
						if (player.IsCharacterData() && !sessionData.DeathData.IsDying)
						{
							AnticheatTac.AddPlayerHealth(player, 75);
							AlcoFabrication.ApplyDamageResistBuff(player, 25, rdata.Time);
							sessionData.SpankResistData.Time = rdata.Time;
							ClientEvents.client_addEffect_hud(player, "spank", rdata.Time);
							if (sessionData.TimersData.SpankResistTimer != null)
							{
								Timers.Stop(sessionData.TimersData.SpankResistTimer);
							}
							sessionData.TimersData.SpankResistTimer = Timers.Start(1000, () =>
							{
								AlcoFabrication.SpankResistTimer(player);
							}, isnapitask: true, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9843);
						}
					});
					int spankAnimPlayerId = player.Value;
					int spankAnimGeneration = sessionData.SessionGeneration;
					Timers.StartOnce(3300, () =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(spankAnimPlayerId, spankAnimGeneration, out ExtPlayer player2) && !player2.IsInVehicle)
							{
								Trigger.StopAnimation(player2);
							}
						}
						catch (Exception ex2)
						{
							Log.Write("ItemsUse Task#1 Exception: " + ex2.ToString());
						}
					}, isnapitask: true, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9847);
					DrugAddictionService.RegisterUse(player);
					success = true;
				}
				else if (Item.ItemId == ItemId.Beer || ItemInfo.functionType == newItemType.Alco)
				{
					if (sessionData.KilledData.Time > DateTime.Now)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете использовать предметы сразу после получения урона.", 3000);
						});
						return;
					}
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					AlkoResistData rdata2 = sessionData.AlkoResistData;
					if (rdata2.Time > 0)
					{
						string message2 = $"Можно использовать через {rdata2.Time} сек.";
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message2, 3000);
						});
						return;
					}
					int num3;
					switch (Item.ItemId)
					{
					case ItemId.Beer:
						num3 = 30;
						break;
					case ItemId.RusDrink1:
					case ItemId.YakDrink1:
					case ItemId.LcnDrink1:
					case ItemId.RedneckCocktail:
						num3 = 60;
						break;
					case ItemId.ArmDrink2:
						num3 = 90;
						break;
					case ItemId.RusDrink3:
					case ItemId.ArmDrink3:
					case ItemId.GrandClub:
						num3 = 120;
						break;
					default:
						num3 = 0;
						break;
					}
					int drinkTime = num3;
					if (drinkTime == 0)
					{
						return;
					}
					uint num4;
					switch (Item.ItemId)
					{
					case ItemId.Beer:
						num4 = Attachments.AttachmentsName.Beer;
						break;
					case ItemId.RusDrink1:
					case ItemId.RedneckCocktail:
						num4 = Attachments.AttachmentsName.Moonshine;
						break;
					case ItemId.RusDrink3:
						num4 = Attachments.AttachmentsName.Vodka;
						break;
					case ItemId.YakDrink1:
						num4 = Attachments.AttachmentsName.Stzopen;
						break;
					case ItemId.LcnDrink1:
						num4 = Attachments.AttachmentsName.Cava;
						break;
					case ItemId.ArmDrink2:
						num4 = Attachments.AttachmentsName.Cognac;
						break;
					default:
						num4 = Attachments.AttachmentsName.Wine;
						break;
					}
					uint drinkAttachment = num4;
					if (sessionData.TimersData.AlkoResistTimer != null)
					{
						Timers.Stop(sessionData.TimersData.AlkoResistTimer);
					}
					sessionData.TimersData.AlkoResistTimer = null;
					rdata2 = new AlkoResistData
					{
						Time = drinkTime
					};
					sessionData.AlkoResistData = rdata2;
					int drinkEpoch = sessionData.DeathData.DeathEpoch;
					await RunUseMainAsync(() =>
					{
						if (!player.IsInVehicle)
						{
							Trigger.PlayAnimation(player, "mp_player_intdrink", "loop_bottle", 49);
							Attachments.AddAttachment(player, drinkAttachment);
						}
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/drink");
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 66);
					});
					if (Item.ItemId == ItemId.Beer)
					{
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 185);
						});
					}
					if (Item.ItemId == ItemId.RusDrink3)
					{
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 149);
						});
					}
					int drinkPlayerId = player.Value;
					int drinkGeneration = sessionData.SessionGeneration;
					Timers.StartOnce(5500, () =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(drinkPlayerId, drinkGeneration, out ExtPlayer live))
							{
								SessionData sessionData2 = live.GetSessionData();
								if (sessionData2 != null && sessionData2 == sessionData && live.GetCharacterData() == characterData && sessionData2.AlkoResistData == rdata2)
								{
									Attachments.RemoveAttachment(live, drinkAttachment);
									Trigger.StopUpperBodyAnimation(live, "mp_player_intdrink", "loop_bottle");
									if (rdata2.Time <= 0 || sessionData2.DeathData.DeathEpoch != drinkEpoch || sessionData2.DeathData.IsDying || sessionData2.DeathData.InDeath || sessionData2.DeathData.HospitalTransitionStarted || live.Health <= 0)
									{
										rdata2.Time = 0;
									}
									else
									{
										ClientEvents.startScreenEffect(live, "PPFilter", drinkTime * 1000, false);
										AlcoFabrication.ApplyDamageResistBuff(live, 40, drinkTime);
										rdata2.Time = drinkTime;
										ClientEvents.client_addEffect_hud(live, "alko", drinkTime);
										if (sessionData2.TimersData.AlkoResistTimer != null)
										{
											Timers.Stop(sessionData2.TimersData.AlkoResistTimer);
										}
										sessionData2.TimersData.AlkoResistTimer = Timers.Start(1000, () =>
										{
											AlcoFabrication.AlkoResistTimer(live);
										}, isnapitask: true, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9954);
									}
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"ItemsUse alcohol Exception: {arg}");
						}
					}, isnapitask: true, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 9932);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, (Item.ItemId == ItemId.Beer) ? (LangFunc.GetText(LangType.Ru, DataName.Bahnuv) + (characterData.Gender ? "" : "а") + LangFunc.GetText(LangType.Ru, DataName.Pivka)) : ("выпил" + (characterData.Gender ? "" : "а") + " бутылку " + Name));
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.GameLog.Items($"usedItem({Item.SqlId})", $"char_{characterData.UUID}", Convert.ToInt32(Item.ItemId), 1, Item.Data ?? "");
					});
					success = true;
				}
				else if (ItemInfo.functionType == newItemType.Modification)
				{
					await CraftAttachmentService.UseAsync(player, Item, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
			}
			if (sessionData.KilledData.Time > DateTime.Now)
			{
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете использовать предметы сразу после получения урона.", 3000);
				});
				return;
			}
			switch (Item.ItemId)
			{
			case ItemId.KeyRing:
				if (sessionData.InventoryOtherLocationName == $"CarKey_{Item.SqlId}")
				{
					OtherClose(player);
				}
				else
				{
					LoadOtherItemsData(player, "CarKey", Item.SqlId.ToString(), 7, InventoryMaxSlots["CarKey"], $"{(int)Item.ItemId}_{Item.SqlId}");
				}
				return;
			case ItemId.CarKey:
			{
				ItemStruct itemStruct = isItem(player, "inventory", ItemId.KeyRing);
				if (itemStruct == null || itemStruct?.Item == null)
				{
					return;
				}
				int num8 = AddItem(player, $"CarKey_{itemStruct.Item.SqlId}", "CarKey", Item, InventoryMaxSlots["CarKey"]);
				if (num8 < 0)
				{
					if (num8 == -2)
					{
						ClearSlotAfterSqlMove(player, ArrayName, Index);
						return;
					}
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.KeyChainNoSpace), 3000);
					});
					return;
				}
				ClearSlotAfterSqlMove(player, ArrayName, Index);
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.KeyChainSucc), 3000);
				});
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 73);
				});
				return;
			}
			case ItemId.Burger:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "съел" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 140);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 1);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/eat");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.Drugs:
				if (DateTime.Now > sessionData.TimingsData.NextDrugs)
				{
					if (sessionData.InTanksLobby > -1)
					{
						return;
					}
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					await RunUseMainAsync(() =>
					{
						ClientEvents.startScreenEffect(player, "DrugsTrevorClownsFight", 90000, false);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 139);
					});
					switch (ThreadSafeRandom.Next(10))
					{
					case 0:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "задымил" + (characterData.Gender ? "" : "а") + " блант");
						});
						break;
					case 1:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "вмазал" + (characterData.Gender ? "" : "а") + " плюшку");
						});
						break;
					case 2:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "заварил" + (characterData.Gender ? "" : "а") + " плюху");
						});
						break;
					case 3:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "подкурил" + (characterData.Gender ? "" : "а") + " джоинт");
						});
						break;
					case 4:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "сделал" + (characterData.Gender ? "" : "а") + " хапку");
						});
						break;
					case 5:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "дунул" + (characterData.Gender ? "" : "а") + " трубку");
						});
						break;
					case 6:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "затянул" + (characterData.Gender ? "" : "а") + " дурь");
						});
						break;
					case 7:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "взорвал" + (characterData.Gender ? "" : "а") + " ракету");
						});
						break;
					case 8:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "хапнул" + (characterData.Gender ? "" : "а") + " шмальца");
						});
						break;
					default:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "закурил" + (characterData.Gender ? "" : "а") + " косяк");
						});
						break;
					}
					sessionData.TimingsData.NextDrugs = DateTime.Now.AddMinutes(1.5);
					await RunUseMainAsync(() =>
					{
						UseEat(player, 2);
					});
					await RunUseMainAsync(() =>
					{
						ClientEvents.client_addEffect_hud(player, "drugs", 90);
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DrugsTooMany), 3000);
				});
				return;
			case ItemId.Cocaine:
				if (DateTime.Now > sessionData.TimingsData.NextDrugs)
				{
					if (sessionData.InTanksLobby > -1)
					{
						return;
					}
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					await RunUseMainAsync(() =>
					{
						ClientEvents.startScreenEffect(player, "DrugsTrevorClownsFight", 120000, false);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 139);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 180);
					});
					switch (ThreadSafeRandom.Next(10))
					{
					case 0:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "нюхнул" + (characterData.Gender ? "" : "а") + " дорожку");
						});
						break;
					case 1:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "вмазал" + (characterData.Gender ? "" : "а") + " дорожку");
						});
						break;
					case 2:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "носиком всосал" + (characterData.Gender ? "" : "а") + " дорожку");
						});
						break;
					case 3:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "занюхнул" + (characterData.Gender ? "" : "а") + " дорогу");
						});
						break;
					case 4:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "сделал" + (characterData.Gender ? "" : "а") + " внюх");
						});
						break;
					case 5:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "дунул" + (characterData.Gender ? "" : "а") + " кокоса");
						});
						break;
					case 6:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "нюхнул" + (characterData.Gender ? "" : "а") + " дурь");
						});
						break;
					case 7:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "поднюхнул" + (characterData.Gender ? "" : "а") + " кокосик");
						});
						break;
					case 8:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "хапнул" + (characterData.Gender ? "" : "а") + " кокосик");
						});
						break;
					default:
						await RunUseMainAsync(() =>
						{
							NeptuneEvo.Core.Commands.RPChat("sme", player, "занюхнул" + (characterData.Gender ? "" : "а") + " кокс");
						});
						break;
					}
					if (sessionData.TimersData.CocaineTimer != null)
					{
						await RunUseMainAsync(() =>
						{
							Timers.Stop(sessionData.TimersData.CocaineTimer);
						});
					}
					sessionData.CocaineEffectData.Count = 0;
					await RunUseMainAsync(() =>
					{
						AlcoFabrication.ApplyDamageResistBuff(player, 30, 120);
					});
					await RunUseMainAsync(() =>
					{
						ClientEvents.client_addEffect_hud(player, "cocaine", 120);
					});
					sessionData.TimingsData.NextDrugs = DateTime.Now.AddMinutes(1.5);
					await RunUseMainAsync(() =>
					{
						UseEat(player, 9);
					});
					DrugAddictionService.RegisterUse(player);
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DrugsTooMany), 3000);
				});
				return;
			case ItemId.eCola:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.Drink) + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 136);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 3);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/drink");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.GasCan:
				switch (await RunUseMainAsync(() =>
				{
					if (!player.IsInVehicle)
					{
						return 1;
					}
					ExtVehicle extVehicle = ((player.Vehicle == null) ? null : ExtVehicle.FromVehicle(player.Vehicle));
					if (extVehicle == null || !extVehicle.Exists)
					{
						return 2;
					}
					VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
					if (vehicleLocalData == null || vehicleLocalData.Petrol <= -1)
					{
						return 2;
					}
					if (!VehicleManager.VehicleTank.TryGetValue(extVehicle.Class, out var value))
					{
						return 2;
					}
					int petrol = vehicleLocalData.Petrol;
					if (petrol >= value)
					{
						return 3;
					}
					petrol += 15;
					petrol = VehicleStreaming.SetVehiclePetrol(extVehicle, petrol);
					if (vehicleLocalData.Access == VehicleAccess.Garage || vehicleLocalData.Access == VehicleAccess.Personal)
					{
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber((player.Vehicle?.NumberPlate ?? "") ?? "");
						if (vehicleToNumber != null)
						{
							vehicleToNumber.Fuel = petrol;
						}
					}
					return 0;
				}))
				{
				case 1:
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustInCar), 3000);
					});
					await RunUseMainAsync(() =>
					{
						ItemsClose(player, Event: true);
					});
					return;
				case 3:
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FullFuel), 3000);
					});
					await RunUseMainAsync(() =>
					{
						ItemsClose(player, Event: true);
					});
					return;
				default:
					return;
				case 0:
					break;
				}
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 42);
				});
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 190);
				});
				break;
			case ItemId.Bint:
			{
				if (DateTime.Now > sessionData.TimingsData.NextMedKit)
				{
					if (await RunUseMainAsync(() => player.Health >= 100))
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFullHP), 3000);
						});
						return;
					}
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					await RunUseMainAsync(() =>
					{
						AnticheatTac.AddPlayerHealth(player, 40);
					});
					sessionData.TimingsData.NextMedKit = DateTime.Now.AddSeconds(3.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.used) + (characterData.Gender ? "" : "а") + LangFunc.GetText(LangType.Ru, DataName.bint));
					});
					await RunUseMainAsync(() =>
					{
						Main.OnAntiAnim(player);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/medkit");
					});
					await RunUseMainAsync(() =>
					{
						ClientEvents.blockMove(player, true);
					});
					await RunUseMainAsync(() =>
					{
						if (!player.IsInVehicle)
						{
							Trigger.PlayAnimation(player, "amb@code_human_wander_texting@female@enter", "enter", 49);
						}
					});
					int bintPlayerId = player.Value;
					int bintGeneration = sessionData.SessionGeneration;
					Timers.StartOnce(3000, () =>
					{
						try
						{
							if (Trigger.TryGetPlayerGeneration(bintPlayerId, bintGeneration, out ExtPlayer player2) && player2.IsCharacterData())
							{
								SessionData sessionData2 = player2.GetSessionData();
								if (sessionData2 != null)
								{
									if (!player2.IsInVehicle)
									{
										Trigger.StopAnimation(player2);
									}
									else
									{
										sessionData2.ToResetAnimPhone = true;
									}
									Main.OffAntiAnim(player2);
									ClientEvents.stopScreenEffect(player2, "PPFilter");
									ClientEvents.blockMove(player2, false);
								}
							}
						}
						catch (Exception ex2)
						{
							Log.Write("ItemsUse Task#3 Exception: " + ex2.ToString());
						}
					}, isnapitask: true, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 10246);
					break;
				}
				long num7 = sessionData.TimingsData.NextMedKit.Ticks - DateTime.Now.Ticks;
				if (num7 > 0)
				{
					DateTime g = new DateTime(num7);
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BintCooldown, g.Minute, g.Second), 3000);
					});
				}
				return;
			}
			case ItemId.ArmyLockpick:
				switch (await RunUseMainAsync(() =>
				{
					if (!player.IsInVehicle || player.Vehicle == null)
					{
						return 1;
					}
					uint model = player.Vehicle.Model;
					if (model != 3471458123u && model != 3989239879u)
					{
						return 1;
					}
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
					if (extVehicle == null || !extVehicle.Exists)
					{
						return 2;
					}
					if (VehicleStreaming.GetEngineState(extVehicle))
					{
						return 3;
					}
					if (ThreadSafeRandom.Next(0, 5) == 5)
					{
						return 4;
					}
					VehicleStreaming.SetEngineState(extVehicle, status: true);
					return 0;
				}))
				{
				case 1:
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustBeInArmyTruck), 3000);
					});
					return;
				case 3:
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarAlreadyOn), 3000);
					});
					return;
				case 4:
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ErrorCarOn), 3000);
					});
					return;
				default:
					return;
				case 0:
					break;
				}
				await RunUseMainAsync(() =>
				{
					Sounds.PlaySelfAndNearby(player, "inventory/keys");
				});
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarOn), 3000);
				});
				break;
			case ItemId.Pizza:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "съел" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 132);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 5);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/eat");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.Sandwich:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "съел" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 133);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 6);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/eat");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.Sprunk:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "выпил" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 134);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 192);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 7);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/drink");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.Crisps:
				if (DateTime.Now > sessionData.TimingsData.NextEat)
				{
					if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
					{
						WorkToolHandLogic.NotifyHandsBusy(player);
						return;
					}
					sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(5.0);
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "съел" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
					});
					await RunUseMainAsync(() =>
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 61);
					});
					await RunUseMainAsync(() =>
					{
						UseEat(player, 8);
					});
					await RunUseMainAsync(() =>
					{
						Sounds.PlaySelfAndNearby(player, "inventory/eat");
					});
					break;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				});
				return;
			case ItemId.shaver:
			{
				if (GetItemData(player, "accessories", 1).ItemId != ItemId.Mask)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для использования машинки для бритья необходима маска.", 3000);
					});
					return;
				}
				if (characterData.AdminLVL >= 1 && characterData.AdminLVL < 11)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Администраторы не могут использовать машинку для бритья.", 3000);
					});
					return;
				}
				ExtPlayer targetPlayer = await RunUseMainAsync(() =>
				{
					ExtPlayer result3 = null;
					float num9 = float.MaxValue;
					foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 2f, UpdateData.GetPlayerDimension(player)))
					{
						if (!(item == player) && item.IsCharacterData())
						{
							float num10 = player.Position.DistanceTo(item.Position);
							if (num10 < num9)
							{
								num9 = num10;
								result3 = item;
							}
						}
					}
					return result3;
				});
				if (targetPlayer == null)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Рядом нет игроков для бритья.", 3000);
					});
					return;
				}
				SessionData targetSessionData = targetPlayer.GetSessionData();
				if (targetSessionData == null)
				{
					return;
				}
				CharacterData targetCharacterData = targetPlayer.GetCharacterData();
				if (targetCharacterData == null)
				{
					return;
				}
				if (targetCharacterData.AdminLVL >= 1)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя побрить администратора.", 3000);
					});
					return;
				}
				CuffedData cuffedData = targetSessionData.CuffedData;
				if (!cuffedData.Cuffed || (!cuffedData.CuffedByMafia && !cuffedData.CuffedByCop))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок, которого вы пытаетесь подстричь, должен быть в наручниках или стяжках.", 3000);
					});
					return;
				}
				if (await CosmeticItemService.TryBlockShavingAsync(player, targetPlayer, ArrayName, Index, Item).ConfigureAwait(continueOnCapturedContext: false))
				{
					return;
				}
				DateTime lastHairChangeTime = targetSessionData.LastHairChangeTime;
				if (lastHairChangeTime == DateTime.MinValue && targetCharacterData != null)
				{
					lastHairChangeTime = targetCharacterData.LastHairChangeTime;
					targetSessionData.LastHairChangeTime = lastHairChangeTime;
				}
				TimeSpan timeSpan = DateTime.Now - lastHairChangeTime;
				if (timeSpan.TotalSeconds < 10800.0)
				{
					int num6 = 10800 - (int)timeSpan.TotalSeconds;
					int remainingHours = num6 / 3600;
					int remainingMinutes = num6 % 3600 / 60;
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок недавно менял прическу. Подождите {remainingHours}ч {remainingMinutes}м.", 3000);
					});
					return;
				}
				PlayerCustomization targetCustom = targetPlayer.GetCustomization();
				if (targetCustom == null)
				{
					break;
				}
				if (targetCharacterData != null && targetCharacterData.Gender)
				{
					if (targetCustom?.Hair != null && targetCustom.Hair.Hair == 84)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже и так побрит.", 3000);
						});
						return;
					}
				}
				else if (targetCustom?.Hair != null && targetCustom.Hair.Hair == 0)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже и так лысый.", 3000);
					});
					return;
				}
				if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
				{
					WorkToolHandLogic.NotifyHandsBusy(player);
					return;
				}
				await RunUseMainAsync(() =>
				{
					Attachments.AddAttachment(player, Attachments.AttachmentsName.HairClipper);
				});
				int shaverSqlId = Item.SqlId;
				string url = "https://cdn.trace-rp.com/cloud/sound/inventory/shaving.ogg";
				string soundId = NeptuneEvo.Audio.Controller.CreateSound(player, SoundType.Player, url, 50);
                void FinishShaver() {
                    if (player.GetSessionData() == sessionData && player.GetCharacterData() == characterData)
                        Attachments.RemoveAttachment(player, Attachments.AttachmentsName.HairClipper, true);
                    if (!string.IsNullOrEmpty(soundId)) NeptuneEvo.Audio.Controller.Destroy(soundId);
                }
				await RunUseMainAsync(() =>
				{
					Trigger.PlayTimedUseAnimation(player, "misshair_shop@hair_dressers", "keeper_idle_a", 1, 3000, () =>
					{
						try
						{
							FinishShaver();
							if (player.IsCharacterData() && targetPlayer.IsCharacterData() && player.GetCharacterData() == characterData && player.GetSessionData() == sessionData && targetPlayer.GetCharacterData() == targetCharacterData && targetPlayer.GetSessionData() == targetSessionData && player.Dimension == targetPlayer.Dimension && !(player.Position.DistanceTo(targetPlayer.Position) > 2f) && targetSessionData.CuffedData.Cuffed && (targetSessionData.CuffedData.CuffedByMafia || targetSessionData.CuffedData.CuffedByCop))
							{
								InventoryItemData itemData3 = GetItemData(player, ArrayName, Index);
								if (itemData3.SqlId == shaverSqlId && itemData3.ItemId == ItemId.shaver && !itemData3.Locked)
								{
									ItemsTrade? itemsTrade = sessionData.ItemsTrade;
									if (itemsTrade == null || !itemsTrade.IsSqlReserved(shaverSqlId))
									{
										if (CosmeticItemService.HasStyling(targetPlayer))
										{
											DeferOffMain(() => CosmeticItemService.TryBlockShavingAsync(player, targetPlayer, ArrayName, Index, Item), "StylingShaver");
										}
										else
										{
											CosmeticItemService.UseShaverAsync(player, targetPlayer, ArrayName, Index, itemData3, () =>
											{
												if (targetCustom?.Hair != null && targetCharacterData != null)
												{
													int color = targetCustom.Hair.Color;
													int highlightColor = targetCustom.Hair.HighlightColor;
													int hair = (targetCharacterData.Gender ? 84 : 0);
													targetCustom.Hair = new HairData(hair, color, highlightColor);
													ClothesComponents.SetSpecialClothes(targetPlayer, 2, targetCustom.Hair.Hair, 0);
													ClothesComponents.UpdateClothes(targetPlayer);
													DateTime now = DateTime.Now;
													targetSessionData.LastHairChangeTime = now;
													targetCharacterData.LastHairChangeTime = now;
													string hairJson = JsonConvert.SerializeObject(targetCustom.Hair);
													int hairUuid = targetCharacterData.UUID;
													Trigger.SetDefaultTask((CancellationToken ct) =>
													{
														using MySqlCommand mySqlCommand = new MySqlCommand
														{
															CommandText = "UPDATE `characters` SET `hair` = @val0 WHERE `uuid` = @val1"
														};
														mySqlCommand.Parameters.AddWithValue("@val0", hairJson);
														mySqlCommand.Parameters.AddWithValue("@val1", hairUuid);
														MySQL.Query(mySqlCommand);
														return Task.CompletedTask;
													}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ItemsUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 10576);
													NeptuneEvo.Core.Commands.RPChat("sme", player, "подстриг налысо человека");
													Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы постригли игрока " + targetPlayer.Name + " налысо.", 3000);
													Notify.Send(targetPlayer, NotifyType.Alert, NotifyPosition.BottomCenter, "Вас побрили налысо!", 3000);
												}
											});
										}
									}
								}
							}
						}
						catch (Exception ex2)
						{
							Log.Write("ItemsUse Shaver Task Exception: " + ex2.ToString());
						}
					}, null, skipPlayIfInVehicle: true, FinishShaver);
				});
				return;
			}
			case ItemId.Present:
				PromoCodesService.CheckMyBonusCode(player, Item.Data ?? "");
				return;
			case ItemId.BagWithMoney:
			case ItemId.BagWithDrill:
			{
				InventoryItemData itemData2 = GetItemData(player, "accessories", 8);
				if (itemData2.ItemId != ItemId.Debug)
				{
					await SetItemDataAsync(player, ArrayName, Index, itemData2, send: true).ConfigureAwait(continueOnCapturedContext: false);
					await SetItemDataAsync(player, "accessories", 8, Item, send: true).ConfigureAwait(continueOnCapturedContext: false);
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucWearing, ItemInfo.Name), 3000);
					});
				}
				else
				{
					await SetItemDataAsync(player, "accessories", 8, Item, send: true).ConfigureAwait(continueOnCapturedContext: false);
					ClearSlotAfterSqlMove(player, ArrayName, Index);
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucWearing, ItemInfo.Name), 3000);
					});
				}
				return;
			}
			case ItemId.CarCoupon:
			{
				if (string.IsNullOrWhiteSpace(Item.Data))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: модель автомобиля не указана", 3000);
					});
					return;
				}
				int vehiclesCarCountToPlayer2 = VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0);
				if (vehiclesCarCountToPlayer2 >= GarageManager.GetMaxOwnedVehicles(player))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxcarsCoupon), 6000);
					});
					return;
				}
				House houseWithGarageSpace2 = HouseManager.GetHouseWithGarageSpace(player, vehiclesCarCountToPlayer2);
				if (houseWithGarageSpace2 != null)
				{
					Garage garageData2 = houseWithGarageSpace2.GetGarageData();
					if (garageData2 == null || vehiclesCarCountToPlayer2 >= GarageManager.GarageTypes[garageData2.Type].MaxCars)
					{
						await RunUseMainAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxcarsCoupon), 6000);
						});
						return;
					}
				}
				await RunUseMainAsync(() =>
				{
					VehicleManager.Create(player, Item.Data, new Color(225, 225, 225), new Color(225, 225, 225), 1000, 100, LangFunc.GetText(LangType.Ru, DataName.CouponActivate, Item.Data), "CarCoupon(" + Item.Data, -1L);
				});
				break;
			}
			case ItemId.Note:
			case ItemId.LoveNote:
				await RunUseMainAsync(() =>
				{
					ItemsClose(player, Event: true);
				});
				LoadNote(player, Item);
				return;
			case ItemId.Vape:
			{
				int result2 = 0;
				if (!int.TryParse(Item.Data, out result2))
				{
					result2 = 0;
				}
				if (result2 <= 0)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VapeBroken), 3000);
					});
					await RemoveIndexAsync(player, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
				{
					WorkToolHandLogic.NotifyHandsBusy(player);
					return;
				}
				Item.Data = $"{result2 - 1}";
				await SetItemDataAsync(player, ArrayName, Index, Item, send: true).ConfigureAwait(continueOnCapturedContext: false);
				await RunUseMainAsync(() =>
				{
					UseSmoke(player);
				});
				return;
			}
			case ItemId.Hookah:
				await ItemsToputAsync(player, ArrayName, Index);
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 67);
				});
				return;
			case ItemId.Fire:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Matras:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Tent:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Lezhak:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Towel:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flag:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Barrell:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Surf:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Vedro:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagstok:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Tenttwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Polotence:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Beachbag:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Zontik:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Zontiktwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Zontikthree:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Closedzontik:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Vball:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Bball:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Boomboxxx:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Table:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Tabletwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Tablethree:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Tablefour:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Chair:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Chairtwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Chaierthree:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Chaierfour:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Chairtable:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Korzina:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Light:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Alco:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Alcotwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Alcothree:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Alcofour:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Cocktail:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Cocktailtwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Fruit:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Fruittwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Packet:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Buter:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Patatoes:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Coffee:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Podnosfood:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Bbqtwo:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Bbq:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Firework1:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Firework2:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Firework3:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Firework4:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Vaza:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagwtokk:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagau:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagbr:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagch:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagcz:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flageng:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flageu:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagfin:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagfr:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagger:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagire:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagisr:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagit:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagjam:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagjap:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagmex:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagnig:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagnorw:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagpol:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagrus:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagbel:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagscot:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagscr:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagslovak:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagslov:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagsou:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagspain:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagswede:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagswitz:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagturk:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flaguk:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagus:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flagwales:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Flowerrr:
				await ItemsToputAsync(player, ArrayName, Index);
				return;
			case ItemId.Rod:
			case ItemId.RodUpgraded:
			case ItemId.RodMk2:
				FishingManager.UseRod(player, Item);
				return;
			case ItemId.Bong:
			{
				int result2 = 0;
				if (!int.TryParse(Item.Data, out result2))
				{
					result2 = 0;
				}
				if (result2 <= 0)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VapeBroken), 3000);
					});
					await RemoveIndexAsync(player, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				Item.Data = $"{result2 - 1}";
				await SetItemDataAsync(player, ArrayName, Index, Item, send: true).ConfigureAwait(continueOnCapturedContext: false);
				await RunUseMainAsync(() =>
				{
					UseBong(player);
				});
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 69);
				});
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 181);
				});
				return;
			}
			case ItemId.ArmorPlate:
			{
				if (!GangCaptureRules.CanEquipArmor(player))
				{
					GangCaptureRules.NotifyArmorBlocked(player);
					return;
				}
				InventoryItemData inventoryItemData = GetItemData(player, "accessories", 7);
				if (!BodyArmorCatalog.IsBodyArmor(inventoryItemData.ItemId))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EquipBodyArmorFirst), 3000);
					});
					return;
				}
				if (await RunUseMainAsync(() => player.IsInVehicle))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantNadetBronikInVeh), 3000);
					});
					return;
				}
				int maxPlate = BodyArmorCatalog.GetMaxArmor(inventoryItemData.ItemId);
				int num5 = BodyArmorSerial.ParseArmorHpFromItemData(inventoryItemData.Data ?? "", maxPlate);
				if (num5 < 0)
				{
					num5 = await RunUseMainAsync(() => Math.Clamp(player.Armor, 0, maxPlate));
				}
				if (num5 >= maxPlate)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BodyArmorAlreadyFull), 3000);
					});
					return;
				}
				if (!(await RunUseMainAsync(() => TryApplyArmorPlate(player))))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
					});
					return;
				}
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "установил" + (characterData.Gender ? "" : "а") + " бронепластину");
				});
				await RunUseMainAsync(() =>
				{
					Sounds.PlaySelfAndNearby(player, "inventory/clothes");
				});
				await RunUseMainAsync(() =>
				{
					Trigger.PlayTimedUseAnimation(player, "clothingshirt", "try_shirt_positive_d", 49, 1500, null, null, skipPlayIfInVehicle: true);
				});
				break;
			}
			case ItemId.WeaponRepairKit:
			{
				if (sessionData.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index == -1)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TakeWeaponInHands), 3000);
					});
					return;
				}
				InventoryItemData itemData = GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
				if (itemData.ItemId == ItemId.Debug)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TakeWeaponInHands), 3000);
					});
					return;
				}
				if (ItemsInfo[itemData.ItemId].functionType != newItemType.Weapons)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeaponRepairKitRangedOnly), 3000);
					});
					return;
				}
				if (await RunUseMainAsync(() => player.IsInVehicle))
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
					});
					return;
				}
				WeaponRepository.WeaponRepairResult repairResult = await RunUseMainAsync(() => WeaponRepository.TryRepairActiveWeapon(player));
				if (!repairResult.Success)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeaponNoRepairNeeded), 3000);
					});
					return;
				}
				await RunUseMainAsync(() =>
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeaponRepairedSuccess, repairResult.DurabilityPercent), 5000);
				});
				await RunUseMainAsync(() =>
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "отремонтировал" + (characterData.Gender ? "" : "а") + " оружие");
				});
				await RunUseMainAsync(() =>
				{
					ClientEvents.blockMove(player, true);
				});
				await RunUseMainAsync(() =>
				{
					Trigger.PlayTimedUseAnimation(player, "anim@amb@garage@chassis_repair@", "base_amy_skater_01", 39, 3000, FinishRepair, null, skipPlayIfInVehicle: false, FinishRepair);
				});
				break;
			}
			case ItemId.SimCard:
			{
				if (int.TryParse(Item.Data, out var result))
				{
					await NeptuneEvo.Players.Phone.Settings.Repository.OnAddSimAsync(player, characterData, sessionData, result, Item.SqlId, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
				}
				return;
			}
			default:
				if (!success)
				{
					await RunUseMainAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNowv2), 3000);
					});
					return;
				}
				break;
			}
			await RunUseMainAsync(() =>
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouUsed, Name), 3000);
			});
			await RunUseMainAsync(() =>
			{
				NeptuneEvo.Core.GameLog.Items($"usedItem({Item.SqlId})", $"char_{characterData.UUID}", Convert.ToInt32(Item.ItemId), 1, Item.Data ?? "");
			});
			await RemoveIndexAsync(player, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
			await RunUseMainAsync(() =>
			{
				ItemsClose(player, Event: true);
			});
			void FinishRepair()
			{
				if (player.GetSessionData() == sessionData && player.GetCharacterData() == characterData)
				{
					ClientEvents.blockMove(player, false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ItemsUse Exception: " + ex.ToString());
		}
	}

	public static void LoadNote(ExtPlayer player, InventoryItemData Item)
	{
		try
		{
			if (player.IsCharacterData() && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await LoadNoteThread(player, Item);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LoadNote", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11117) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("LoadNoteThread SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadNote Exception: " + ex.ToString());
		}
	}

	public static async Task LoadNoteThread(ExtPlayer player, InventoryItemData Item)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			Notes notes = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Notes.Where((Notes v) => v.ItemId == Item.SqlId));
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary.Add("Type", 0);
			if (notes == null)
			{
				dictionary.Add("ItemId", Item.SqlId);
			}
			else
			{
				dictionary.Add("Name", notes.Name);
				dictionary.Add("Text", notes.Text);
			}
			ClientEvents.client_note_open(player, EventJson.Of(EventJson.From<ClientnoteOpenA0Payload>(dictionary)));
		}
		catch (Exception ex)
		{
			Log.Write("LoadNoteThread Exception: " + ex.ToString());
		}
	}

	public static void UseSmoke(ExtPlayer player, ItemId ItemId = ItemId.Vape)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			uint AttachmentsName = 0u;
			string sound = "";
			float scale = 0.5f;
			if (ItemId == ItemId.Vape && Attachments.HasAttachment(player, Attachments.AttachmentsName.Vape))
			{
				return;
			}
			if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
			{
				WorkToolHandLogic.NotifyHandsBusy(player);
				return;
			}
			WeaponRepository.RemoveHands(player);
			switch (ItemId)
			{
			case ItemId.Vape:
				if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Vape))
				{
					return;
				}
				AttachmentsName = Attachments.AttachmentsName.Vape;
				sound = "vape/one";
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 68);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 71);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 150);
				break;
			case ItemId.Hookah:
				sound = "kalik/kalik";
				scale = 0.85f;
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 67);
				break;
			}
			if (AttachmentsName != 0)
			{
				Attachments.AddAttachment(player, AttachmentsName);
			}
			int smokePlayerId = player.Value;
			int smokeGeneration = sessionData.SessionGeneration;
			int smokeUuid = characterData.UUID;
			int smokeDeathEpoch = sessionData.DeathData.DeathEpoch;
			Action action = () =>
			{
				if (player.GetSessionData() == sessionData && player.GetCharacterData() == characterData && player.GetUUID() == smokeUuid && AttachmentsName != 0)
				{
					Attachments.RemoveAttachment(player, AttachmentsName);
				}
			};
			Trigger.PlayTimedUseAnimation(player, "mp_player_inteat@burger", "mp_player_int_eat_burger", 49, 4400, action, null, skipPlayIfInVehicle: true, action);
			int smokeAnimGeneration = sessionData.TimedUseAnimGeneration;
			Timers.StartOnce(100, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(smokePlayerId, smokeGeneration, out ExtPlayer player2) && player2.GetSessionData() == sessionData && player2.GetCharacterData() == characterData && player2.GetUUID() == smokeUuid && sessionData.DeathData.DeathEpoch == smokeDeathEpoch && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && sessionData.TimedUseAnimGeneration == smokeAnimGeneration && !string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
					{
						Sounds.PlaySelfAndNearby(player2, sound, new SoundData
						{
							volume = 0.15
						});
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseSmoke Task#3 Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseSmoke", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11217);
			Timers.StartOnce(1400, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(smokePlayerId, smokeGeneration, out ExtPlayer player2) && player2.GetSessionData() == sessionData && player2.GetCharacterData() == characterData && player2.GetUUID() == smokeUuid && sessionData.DeathData.DeathEpoch == smokeDeathEpoch && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && sessionData.TimedUseAnimGeneration == smokeAnimGeneration && !string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
					{
						if (!player2.IsInVehicle)
						{
							player2.SetSharedData("ANIM_USE", "anim@heists@humane_labs@finale@keycards|ped_a_enter_loop|49|");
						}
						ParticleFx.PlayFXonEntityBone(player2.Position, 25f, player2, 20279, "core", "exp_grd_bzgas_smoke", 3400, new ParticleFxData(scale));
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseSmoke Task#3 Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseSmoke", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11237);
		}
		catch (Exception ex)
		{
			Log.Write("UseSmoke Exception: " + ex.ToString());
		}
	}

	public static void UseBong(ExtPlayer player, float scale = 0.5f)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || Attachments.HasAttachment(player, Attachments.AttachmentsName.Bong))
			{
				return;
			}
			if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
			{
				WorkToolHandLogic.NotifyHandsBusy(player);
				return;
			}
			if (getCountToLacationItem($"char_{characterData.UUID}", "inventory", ItemId.Drugs) < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NeedNarcoToUse), 3000);
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextDrugs)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BongTooMany), 3000);
				return;
			}
			ItemsClose(player, Event: true);
			WeaponRepository.RemoveHands(player);
			Main.OnAntiAnim(player);
			switch (ThreadSafeRandom.Next(10))
			{
			case 0:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "задымил" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 1:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "вмазал" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 2:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "заварил" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 3:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "подкурил" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 4:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "сделал" + (characterData.Gender ? "" : "а") + " затяжику из бонга");
				break;
			case 5:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "дунул" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 6:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "затянул" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 7:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "подолбил" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			case 8:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "хапнул" + (characterData.Gender ? "" : "а") + " шмальца из бонга");
				break;
			default:
				NeptuneEvo.Core.Commands.RPChat("sme", player, "закурил" + (characterData.Gender ? "" : "а") + " бонг");
				break;
			}
			Attachments.AddAttachment(player, Attachments.AttachmentsName.Bong);
			if (!player.IsInVehicle)
			{
				Trigger.PlayAnimation(player, "mp_player_inteat@burger", "mp_player_int_eat_burger", 49);
			}
			AnticheatTac.AddPlayerHealth(player, 50);
			Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Drugs);
			sessionData.TimingsData.NextDrugs = DateTime.Now.AddMinutes(2.5);
			ClientEvents.startScreenEffect(player, "DrugsTrevorClownsFight", 300000, false);
			int bongPlayerId = player.Value;
			int bongGeneration = sessionData.SessionGeneration;
			Timers.StartOnce(100, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(bongPlayerId, bongGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						Sounds.PlaySelfAndNearby(player2, "bong/bong", new SoundData
						{
							volume = 0.15
						});
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseBong Task#1 Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseBong", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11339);
			Timers.StartOnce(1400, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(bongPlayerId, bongGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						if (!player2.IsInVehicle)
						{
							Trigger.PlayAnimation(player2, "amb@code_human_in_car_mp_actions@smoke@std@rps@base", "idle_c", 49);
						}
						ParticleFx.PlayFXonEntityBone(player2.Position, 25f, player2, 20279, "core", "exp_grd_bzgas_smoke", 3400, new ParticleFxData(scale));
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseBong Task#2 Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseBong", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11356);
			Timers.StartOnce(4400, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(bongPlayerId, bongGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Bong);
						if (!player2.IsInVehicle)
						{
							Trigger.StopAnimation(player2);
						}
						else
						{
							Trigger.StopAnimation(player2, force: false);
						}
						Main.OffAntiAnim(player2);
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseBong Task#3 Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseBong", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11371);
		}
		catch (Exception ex)
		{
			Log.Write("UseSmoke Exception: " + ex.ToString());
		}
	}

	public static int ItemsHands(ExtPlayer player, string ArrayName, int Index, InventoryItemData Item, bool? forceEquip = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return 0;
			}
			ItemId itemId = Item.ItemId;
			ItemsInfo itemsInfo = ItemsInfo[itemId];
			if (WorkToolHandLogic.ShouldBlockHandPropEquipInVehicle(player, itemId, forceEquip))
			{
				WorkToolHandLogic.NotifyCantEquipInVehicle(player);
				return 0;
			}
			if (WorkToolHandLogic.ShouldBlockNewHandEquip(player, itemId, forceEquip))
			{
				WorkToolHandLogic.NotifyHandsBusy(player);
				return 0;
			}
			bool addWorkAxe;
			switch (itemId)
			{
			case ItemId.Vape:
			{
				int result = 0;
				if (!int.TryParse(Item.Data, out result))
				{
					result = 0;
				}
				if (result <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VapeBroken), 3000);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await RemoveIndexAsync(player, ArrayName, Index).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ItemsHands", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11423) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return -1;
				}
				if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
				{
					WorkToolHandLogic.NotifyHandsBusy(player);
					return 0;
				}
				Item.Data = $"{result - 1}";
				SetItemData(player, ArrayName, Index, Item, send: true);
				UseSmoke(player);
				return 0;
			}
			case ItemId.Rose:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Rose)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Rose);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Rose);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop", 49);
					}
				}
				break;
			case ItemId.Barbell:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Barbell)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Barbell);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@idle_a", "idle_a");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Trigger.PlayAnimation(player, "amb@world_human_muscle_free_weights@male@barbell@idle_a", "idle_a", 49, share: true, "barbell");
				}
				break;
			case ItemId.StationaryShield:
				StationaryShieldService.TryUseAsync(player, ArrayName, Index, Item);
				return 0;
			case ItemId.Bear:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Teddy)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Teddy);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "anim@heists@box_carry@", "idle");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Teddy);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
					}
				}
				break;
			case ItemId.Binoculars:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Binoculars)))
				{
					ClientEvents.binoculars_stop(player);
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Binoculars);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "oddjobs@hunter", "binoculars_loop");
					}
					break;
				}
				NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Binoculars);
				if (!player.IsInVehicle)
				{
					Trigger.PlayAnimation(player, "oddjobs@hunter", "binoculars_loop", 49);
				}
				ClientEvents.binoculars_start(player);
				break;
			case ItemId.Umbrella:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Umbrella)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Umbrella);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Umbrella);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop", 49);
					}
				}
				break;
			case ItemId.Microphone:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.News_mic)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.News_mic);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.News_mic);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop", 49);
					}
				}
				break;
			case ItemId.Guitar:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Guitar)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Guitar);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "amb@lo_res_idles@", "world_human_musician_guitar_lo_res_base");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Guitar);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "amb@lo_res_idles@", "world_human_musician_guitar_lo_res_base", 49);
					}
				}
				break;
			case ItemId.WorkAxe:
			{
				bool equip = forceEquip ?? (!Attachments.HasAttachment(player, Attachments.AttachmentsName.WorkAxeProp));
				WorkToolHandLogic.GetEquipActions(isPickaxe: false, equip, out var removePickaxe, out var removeWorkAxe, out addWorkAxe, out var addWorkAxe2);
				if (removePickaxe)
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Pickaxe);
				}
				if (removeWorkAxe)
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
				}
				if (addWorkAxe2)
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
				}
				else
				{
					Main.OffAntiAnim(player);
				}
				break;
			}
			case ItemId.Pickaxe1:
			case ItemId.Pickaxe2:
			case ItemId.Pickaxe3:
			{
				bool equip2 = forceEquip ?? (!Attachments.HasAttachment(player, Attachments.AttachmentsName.Pickaxe));
				WorkToolHandLogic.GetEquipActions(isPickaxe: true, equip2, out var removePickaxe2, out var removeWorkAxe2, out var addPickaxe, out addWorkAxe);
				if (removePickaxe2)
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Pickaxe);
				}
				if (removeWorkAxe2)
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
				}
				if (addPickaxe)
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Pickaxe);
				}
				else
				{
					Main.OffAntiAnim(player);
				}
				break;
			}
			case ItemId.Camera:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.News_camera)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.News_camera);
					if (!player.IsInVehicle)
					{
						Trigger.StopUpperBodyAnimation(player, "misscarsteal4@meltdown", "_rehearsal_camera_man");
					}
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.News_camera);
					if (!player.IsInVehicle)
					{
						Trigger.PlayAnimation(player, "misscarsteal4@meltdown", "_rehearsal_camera_man", 49);
					}
				}
				break;
			case ItemId.VehicleNumber:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.VehicleNumber)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.VehicleNumber);
					break;
				}
				NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
				Attachments.AddAttachment(player, Attachments.AttachmentsName.VehicleNumber);
				break;
			case ItemId.NeonStick:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Neonstick)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Neonstick);
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Neonstickr);
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Neonstick);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Neonstickr);
				}
				break;
			case ItemId.GlowStick:
				if (forceEquip == false || (!forceEquip.HasValue && Attachments.HasAttachment(player, Attachments.AttachmentsName.Glowstick)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Glowstick);
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Glowstickr);
					Main.OffAntiAnim(player);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Glowstick);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Glowstickr);
				}
				break;
			case ItemId.PoliceDrone:
			case ItemId.ScannerDrone:
			case ItemId.KamikazeDrone:
				if (forceEquip == false || (!forceEquip.HasValue && WorkToolHandLogic.IsHandPropEquipped(player, itemId)))
				{
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.PoliceDrone);
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.ScannerDrone);
					Attachments.RemoveAttachment(player, Attachments.AttachmentsName.KamikazeDrone);
					ClientEvents.client_drone_held(player, 0);
				}
				else
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo.Name);
					uint attachmentHash = itemId switch
					{
						ItemId.KamikazeDrone => Attachments.AttachmentsName.KamikazeDrone, 
						ItemId.ScannerDrone => Attachments.AttachmentsName.ScannerDrone, 
						_ => Attachments.AttachmentsName.PoliceDrone, 
					};
					Attachments.AddAttachment(player, attachmentHash);
					ClientEvents.client_drone_held(player, (int)itemId);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Нажмите E, чтобы использовать", 4000);
				}
				break;
			default:
				return -1;
			}
			return 1;
		}
		catch (Exception ex)
		{
			Log.Write("ItemsHands Task#3 Exception: " + ex.ToString());
		}
		return -1;
	}

	public static void NoteCreate(ExtPlayer player, int type, int ItemId, string nameValue, string textValue)
	{
		try
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucSaveLetter), 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				await using ServerBD db = ServerDb.OpenMain();
				await db.InsertAsync(new Notes
				{
					ItemId = ItemId,
					Name = nameValue,
					Text = textValue,
					Type = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(type)
				});
				NeptuneEvo.Core.GameLog.AddInfo($"(Note) player({characterData.UUID}): {textValue}");
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "NoteCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11665) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("NoteCreate Task#3 Exception: " + ex.ToString());
		}
	}

	public static void UseEat(ExtPlayer player, byte numb)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (WorkToolHandLogic.ShouldBlockConsumableUse(player))
			{
				WorkToolHandLogic.NotifyHandsBusy(player);
				return;
			}
			WeaponRepository.RemoveHands(player);
			Main.OnAntiAnim(player);
			if (!player.IsInVehicle)
			{
				sessionData.LastCoverState = player.IsInCover;
				if (!player.IsInCover)
				{
					NeptuneEvo.Core.Animations.AnimationStop(player);
					ClientEvents.blockMove(player, true);
					switch (numb)
					{
					case 1:
					case 4:
					case 5:
					case 6:
					case 8:
						Trigger.PlayAnimation(player, "amb@code_human_wander_eating_donut@male@idle_a", "idle_b", 48);
						switch (numb)
						{
						case 1:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.Burger);
							break;
						case 4:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.HotDog);
							break;
						case 5:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.Pizza);
							break;
						case 6:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.Sandwich);
							break;
						case 8:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.Crisps);
							break;
						}
						break;
					case 2:
						Trigger.PlayAnimation(player, "amb@code_human_wander_smoking@male@idle_a", "idle_a", 49);
						Attachments.AddAttachment(player, Attachments.AttachmentsName.Joint);
						break;
					case 9:
						Trigger.PlayAnimation(player, "amb@code_human_wander_smoking@male@idle_a", "idle_a", 49);
						Attachments.AddAttachment(player, Attachments.AttachmentsName.Cocaine);
						break;
					case 3:
					case 7:
						Trigger.PlayAnimation(player, "amb@code_human_wander_drinking@male@idle_a", "idle_c", 49);
						switch (numb)
						{
						case 3:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.eCola);
							break;
						case 7:
							Attachments.AddAttachment(player, Attachments.AttachmentsName.Sprunk);
							break;
						}
						break;
					}
				}
			}
			int eatPlayerId = player.Value;
			int eatGeneration = sessionData.SessionGeneration;
			byte eatNumb = numb;
			Timers.StartOnce(3000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(eatPlayerId, eatGeneration, out ExtPlayer player2))
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null)
						{
							CharacterData characterData = player2.GetCharacterData();
							if (characterData != null)
							{
								bool isInCover = player2.IsInCover;
								switch (eatNumb)
								{
								case 1:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Burger);
									break;
								case 4:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.HotDog);
									break;
								case 5:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Pizza);
									break;
								case 6:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Sandwich);
									break;
								case 8:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Crisps);
									break;
								case 2:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Joint);
									break;
								case 3:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.eCola);
									break;
								case 7:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Sprunk);
									break;
								case 9:
									Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Cocaine);
									break;
								}
								if (player2.Health > 0)
								{
									Main.OffAntiAnim(player2);
									characterData.EatTimes++;
									if (sessionData2.LastCoverState)
									{
										sessionData2.LastCoverState = false;
										if (characterData.IsAlive && !player2.IsInCover)
										{
											AnticheatTac.AddPlayerHealth(player2, 5);
											if (!characterData.Achievements[0])
											{
												characterData.Achievements[0] = true;
												Notify.Send(player2, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Ukrytiefivehp), 5000);
											}
											return;
										}
									}
									if (characterData.IsAlive)
									{
										if (!player2.IsInVehicle && !isInCover)
										{
											Trigger.StopAnimation(player2);
										}
										switch (eatNumb)
										{
										case 1:
										case 4:
										case 5:
										case 6:
										case 8:
											AnticheatTac.AddPlayerHealth(player2, 30);
											NeptuneEvo.Players.Needs.Repository.Add(player2, 35, 0);
											break;
										case 2:
											AnticheatTac.AddPlayerHealth(player2, 50);
											break;
										case 3:
										case 7:
											AnticheatTac.AddPlayerHealth(player2, 10);
											NeptuneEvo.Players.Needs.Repository.Add(player2, 0, 35);
											break;
										}
									}
									if (!sessionData2.CuffedData.Cuffed)
									{
										ClientEvents.blockMove(player2, false);
									}
								}
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("UseEat Task Exception: " + ex2.ToString());
				}
			}, isnapitask: true, "UseEat", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11765);
		}
		catch (Exception ex)
		{
			Log.Write("UseEat Exception: " + ex.ToString());
		}
	}

	public static void CocaineTimer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CocaineEffectData cocaineEffectData = sessionData.CocaineEffectData;
			cocaineEffectData.Count--;
			if (cocaineEffectData.Count <= 0)
			{
				if (sessionData.TimersData.CocaineTimer != null)
				{
					Timers.Stop(sessionData.TimersData.CocaineTimer);
				}
				sessionData.TimersData.CocaineTimer = null;
				cocaineEffectData.Count = 0;
				return;
			}
			int cocainePlayerId = player.Value;
			int cocaineGeneration = sessionData.SessionGeneration;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryGetPlayerGeneration(cocainePlayerId, cocaineGeneration, out ExtPlayer player2) && player2.Health > 0)
				{
					AnticheatTac.AddPlayerHealth(player2, -1);
				}
			}, "CocaineTimer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11886);
		}
		catch (Exception ex)
		{
			Log.Write("CocaineTimer Exception: " + ex.ToString());
		}
	}

	public static void ItemsDrops(ExtPlayer player, ItemId ItemId)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			InventoryItemData inventoryItemData = null;
			List<(string, int)> list = new List<(string, int)>();
			if (!ItemsData.ContainsKey(text))
			{
				return;
			}
			foreach (KeyValuePair<string, ConcurrentDictionary<int, InventoryItemData>> item in ItemsData[text])
			{
				if (!ItemsData[text].ContainsKey(item.Key))
				{
					continue;
				}
				foreach (KeyValuePair<int, InventoryItemData> item2 in item.Value)
				{
					if (ItemsData[text][item.Key].ContainsKey(item2.Key))
					{
						InventoryItemData value = item2.Value;
						if (value.ItemId == ItemId.Bag)
						{
							inventoryItemData = value;
						}
						if (value.ItemId == ItemId)
						{
							list.Add((item.Key, item2.Key));
						}
					}
				}
			}
			foreach (var item3 in list)
			{
				ItemsDropToIndex(player, item3.Item1, item3.Item2);
			}
			if (inventoryItemData == null || !ItemsData.ContainsKey($"backpack_{inventoryItemData.SqlId}") || !ItemsData[$"backpack_{inventoryItemData.SqlId}"].ContainsKey("backpack"))
			{
				return;
			}
			List<int> list2 = new List<int>();
			foreach (KeyValuePair<int, InventoryItemData> item4 in ItemsData[$"backpack_{inventoryItemData.SqlId}"]["backpack"])
			{
				if (item4.Value.ItemId != ItemId.Debug && item4.Value.ItemId == ItemId)
				{
					list2.Add(item4.Key);
				}
			}
			foreach (int item5 in list2)
			{
				ItemsDropToIndex(player, "backpack", item5);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ItemsDrops Exception: " + ex.ToString());
		}
	}

	public static bool ItemsDropToIndex(ExtPlayer player, string? ArrayName, int Index, bool me = false, bool check = false, float posZ = -1f)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			string arr = ArrayName;
			int idx = Index;
			bool m = me;
			bool c = check;
			float z = posZ;
			DeferOffMain(() => ItemsDropToIndexAsync(p, arr, idx, m, c, z), "ItemsDropToIndex");
			Log.Write("ItemsDropToIndex deferred on Main");
			return false;
		}
		return ItemsDropToIndexAsync(player, ArrayName, Index, me, check, posZ).GetAwaiter().GetResult();
	}

	public static async Task<bool> ItemsDropToIndexAsync(ExtPlayer player, string? ArrayName, int Index, bool me = false, bool check = false, float posZ = -1f)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.LookingStats)
			{
				return false;
			}
			InventoryItemData Item = GetItemData(player, ArrayName ?? "", Index);
			if (Item.ItemId == ItemId.Debug || Item.ItemId == ItemId.GasCan)
			{
				return false;
			}
			if (IsTradeReservedSql(player, Item.SqlId) || Item.Locked)
			{
				RejectReservedItem(player, ArrayName ?? "", Index);
				return false;
			}
			if (ArrayName == "accessories" && Index == 7 && BodyArmorCatalog.IsBodyArmor(Item.ItemId))
			{
				InventoryItemData inventoryItemData = Item;
				inventoryItemData.Data = await Trigger.RunOnMainThreadAsync(() => BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(Item.Data ?? "", GetBodyArmorHpForUnequip(player, sessionData, Item, player.Armor), BodyArmorCatalog.GetMaxArmor(Item.ItemId)), "ItemsDropToIndexAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11984).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (!(await TryDropSlotAsync(player, ArrayName ?? "", Index, Item, me, posZ, check).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			if (ArrayName == "fastSlots")
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
				}, "ItemsDropToIndexAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 11993).ConfigureAwait(continueOnCapturedContext: false);
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("ItemsDropToIndexAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool ItemsDrop(ExtPlayer player, InventoryItemData Item, bool me = false, float posZ = -1f)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			InventoryItemData item = CopyItem(Item);
			bool m = me;
			float z = posZ;
			DeferOffMain(() => ItemsDropAsync(p, item, m, z), "ItemsDrop");
			Log.Write("ItemsDrop deferred on Main");
			return false;
		}
		return ItemsDropAsync(player, Item, me, posZ).GetAwaiter().GetResult();
	}

	public static async Task<bool> ItemsDropAsync(ExtPlayer player, InventoryItemData Item, bool me = false, float posZ = -1f)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!ItemsInfo.TryGetValue(Item.ItemId, out ItemsInfo itemInfo))
			{
				Log.Write($"ItemsDrop missing ItemsInfo ItemId={(int)Item.ItemId} Count={Item.Count}");
				return false;
			}
			sessionData.TimingsData.NextDropItem = DateTime.Now.AddMilliseconds(150.0);
			Vector3 pos = new Vector3();
			Vector3 rot = new Vector3();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				pos = player.Position;
				rot = player.Rotation;
				if (me)
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "выбросил" + (characterData.Gender ? "" : "а") + " " + itemInfo.Name);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 16);
				}
			}, "ItemsDropAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12041).ConfigureAwait(continueOnCapturedContext: false);
			if (posZ != -1f)
			{
				pos.Z = posZ + 1f;
			}
			Vector3 vector = pos + itemInfo.PosOffset;
			Vector3 vector2 = rot + itemInfo.RotOffset;
			vector2.Z += 90f;
			return await NeptuneEvo.Inventory.Drop.Repository.PutToObjectAsync(player, Item, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("ItemsDrop Exception: " + ex.ToString());
			return false;
		}
	}

	private static void NotifySlotCleared(ExtPlayer player, string locationName, string location, int index, bool check)
	{
		InventoryItemData inventoryItemData = new InventoryItemData();
		inventoryItemData.Index = index;
		UpdatePlayerItemData(player, locationName, location, index, inventoryItemData);
		ItemsOtherUpdate(player, locationName, location, index, inventoryItemData);
		Trigger.SetMainTask(() =>
		{
			if (location == "accessories")
			{
				AccessoriesUse(player, index);
				ClothesComponents.UpdateClothes(player);
			}
			else if (location == "fastSlots")
			{
				SessionData sessionData = player.GetSessionData();
				if (check)
				{
					WeaponRepository.RemoveHands(player);
				}
				else if (sessionData != null && sessionData.ActiveWeap.Index == index)
				{
					WeaponRepository.RemoveHands(player);
				}
			}
		}, "NotifySlotCleared", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12072);
	}

	private static bool TryDropSlot(ExtPlayer player, string location, int index, InventoryItemData item, bool me = false, float posZ = -1f, bool check = false)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			string loc = location;
			int idx = index;
			InventoryItemData it = item;
			bool m = me;
			float z = posZ;
			bool c = check;
			DeferOffMain(() => TryDropSlotAsync(p, loc, idx, it, m, z, c), "TryDropSlot");
			Log.Write("TryDropSlot deferred on Main");
			return false;
		}
		return TryDropSlotAsync(player, location, index, item, me, posZ, check).GetAwaiter().GetResult();
	}

	private static async Task<bool> TryDropSlotAsync(ExtPlayer player, string location, int index, InventoryItemData item, bool me = false, float posZ = -1f, bool check = false)
	{
		try
		{
			string locationName = GetLocationName(player, location);
			if (item == null || item.ItemId == ItemId.Debug || string.IsNullOrEmpty(locationName))
			{
				return false;
			}
			if (!ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo itemInfo))
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.TimingsData.NextDropItem = DateTime.Now.AddMilliseconds(150.0);
			}
			CharacterData characterData = player.GetCharacterData();
			Vector3 pos = new Vector3();
			Vector3 rot = new Vector3();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				pos = player.Position;
				rot = player.Rotation;
			}, "TryDropSlotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12126).ConfigureAwait(continueOnCapturedContext: false);
			if (posZ != -1f)
			{
				pos.Z = posZ + 1f;
			}
			Vector3 vector = pos + itemInfo.PosOffset;
			Vector3 vector2 = rot + itemInfo.RotOffset;
			vector2.Z += 90f;
			if (!(await NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlotAsync(player, locationName, location, (short)index, item, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z, me).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (me && characterData != null)
				{
					NeptuneEvo.Core.Commands.RPChat("sme", player, "выбросил" + (characterData.Gender ? "" : "а") + " " + itemInfo.Name);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 16);
				}
				NotifySlotCleared(player, locationName, location, index, check);
			}, "TryDropSlotAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12142).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryDropSlotAsync Exception: {arg}");
			return false;
		}
	}

	internal static bool TryDropSlotFrom(ExtPlayer player, string locationName, string location, int index, InventoryItemData item)
	{
		if (item == null || item.ItemId == ItemId.Debug || string.IsNullOrEmpty(locationName))
		{
			return false;
		}
		if (!ItemsInfo.TryGetValue(item.ItemId, out ItemsInfo itemInfo))
		{
			return false;
		}
		if (IsRageMainThread())
		{
			Vector3 pos = player.Position;
			Vector3 rot = player.Rotation;
			DeferOffMain(() => DropFullFromCapturedAsync(player, locationName, location, index, item, itemInfo, pos, rot), "TryDropSlotFrom");
			Log.Write("TryDropSlotFrom deferred on Main");
			return false;
		}
		return DropFullFromPlayerAsync(player, locationName, location, index, item, itemInfo).GetAwaiter().GetResult();
	}

	internal static bool TryDropSlotAt(ExtPlayer player, string location, int index, InventoryItemData item, float posX, float posY, float posZ, float rotX, float rotY, float rotZ, bool isMy = false)
	{
		string locationName = GetLocationName(player, location);
		if (item == null || item.ItemId == ItemId.Debug || string.IsNullOrEmpty(locationName))
		{
			return false;
		}
		if (IsRageMainThread())
		{
			DeferOffMain(async () =>
			{
				if (await NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlotAsync(player, locationName, location, (short)index, item, posX, posY, posZ, rotX, rotY, rotZ, isMy).ConfigureAwait(continueOnCapturedContext: false))
				{
					NotifySlotCleared(player, locationName, location, index, check: false);
				}
			}, "TryDropSlotAt");
			Log.Write("TryDropSlotAt deferred on Main");
			return false;
		}
		if (!NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlot(player, locationName, location, (short)index, item, posX, posY, posZ, rotX, rotY, rotZ, isMy))
		{
			return false;
		}
		NotifySlotCleared(player, locationName, location, index, check: false);
		return true;
	}

	private static async Task<bool> DropFullFromPlayerAsync(ExtPlayer player, string locationName, string location, int index, InventoryItemData item, ItemsInfo itemInfo)
	{
		Vector3 pos = new Vector3();
		Vector3 rot = new Vector3();
		await Trigger.RunOnMainThreadAsync(() =>
		{
			pos = player.Position;
			rot = player.Rotation;
		}, "DropFullFromPlayerAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12213).ConfigureAwait(continueOnCapturedContext: false);
		return await DropFullFromCapturedAsync(player, locationName, location, index, item, itemInfo, pos, rot).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<bool> DropFullFromCapturedAsync(ExtPlayer player, string locationName, string location, int index, InventoryItemData item, ItemsInfo itemInfo, Vector3 pos, Vector3 rot)
	{
		Vector3 vector = pos + itemInfo.PosOffset;
		Vector3 vector2 = rot + itemInfo.RotOffset;
		vector2.Z += 90f;
		if (!(await NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlotAsync(player, locationName, location, (short)index, item, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		NotifySlotCleared(player, locationName, location, index, check: false);
		return true;
	}

	internal static void ClearSlotAfterSqlMove(ExtPlayer player, string location, int index)
	{
		ProjectPostCommitItemData(player, location, index, new InventoryItemData());
	}

	private static async Task<bool> SwapSlotsAsync(ExtPlayer player, string locA, int slotA, InventoryItemData itemA, string locB, int slotB, InventoryItemData itemB)
	{
		if (itemA == null || itemB == null)
		{
			return false;
		}
		if (itemA.ItemId == ItemId.Debug || itemB.ItemId == ItemId.Debug)
		{
			return false;
		}
		if (itemA.SqlId <= 0 || itemB.SqlId <= 0)
		{
			return false;
		}
		return await TryLedgerSwapAtomicAsync(player, locA, (short)slotA, null, locB, (short)slotB, null, itemA.SqlId, itemB.SqlId).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void ItemsDropToEditor(ExtPlayer player, string arrayName, int index, float posX, float posY, float posZ, float rotX, float rotY, float rotZ)
	{
		DeferOffMain(() => ItemsDropToEditorAsync(player, arrayName, index, posX, posY, posZ, rotX, rotY, rotZ), "ItemsDropToEditor");
	}

	public static async Task<bool> ItemsDropToEditorAsync(ExtPlayer player, string arrayName, int index, float posX, float posY, float posZ, float rotX, float rotY, float rotZ)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			InventoryItemData Item = GetItemData(player, arrayName, index);
			if (Item.ItemId == ItemId.Debug || Item.ItemId == ItemId.GasCan)
			{
				return false;
			}
			sessionData.TimingsData.NextDropItem = DateTime.Now.AddMilliseconds(150.0);
			ItemsInfo ItemInfo = ItemsInfo[Item.ItemId];
			if (FireworkTypeData.ContainsKey(Item.ItemId))
			{
				bool ok = false;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					uint playerDimension = UpdateData.GetPlayerDimension(player);
					GTANetworkAPI.Object obj = NAPI.Object.CreateObject(ItemInfo.Model, new Vector3(posX, posY, posZ), new Vector3(0f, 0f, rotZ), byte.MaxValue, playerDimension);
					if (!(obj == null))
					{
						SetItemData(player, arrayName, index, new InventoryItemData(Item.SqlId), send: true);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.fireworkstand), 7000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 23);
						NeptuneEvo.Core.Commands.RPChat("sme", player, "поставил" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
						Timers.StartOnce(5000, () =>
						{
							if (obj != null && obj.Exists)
							{
								obj.Delete();
							}
							ParticleFx.PlayFXonPos(new Vector3(posX, posY, posZ), 500f, posX, posY, posZ, "scr_indep_fireworks", FireworkTypeData[Item.ItemId].ParticleName ?? "", FireworkTypeData[Item.ItemId].EffectTime);
						}, isnapitask: true, "ItemsDropToEditorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12400);
						ok = true;
					}
				}, "ItemsDropToEditorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12390).ConfigureAwait(continueOnCapturedContext: false);
				return ok;
			}
			if (arrayName == "accessories" && index == 7 && BodyArmorCatalog.IsBodyArmor(Item.ItemId))
			{
				InventoryItemData inventoryItemData = Item;
				inventoryItemData.Data = await Trigger.RunOnMainThreadAsync(() => BodyArmorSerial.DataWithArmorHpLeavingBodyArmorSlot(Item.Data ?? "", GetBodyArmorHpForUnequip(player, sessionData, Item, Math.Clamp(player.Armor, 0, BodyArmorCatalog.GetMaxArmor(Item.ItemId))), BodyArmorCatalog.GetMaxArmor(Item.ItemId)), "ItemsDropToEditorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12414).ConfigureAwait(continueOnCapturedContext: false);
			}
			string locationName = GetLocationName(player, arrayName);
			if (!(await NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlotAsync(player, locationName, arrayName, (short)index, Item, posX, posY, posZ, rotX, rotY, rotZ, Enumerable.Contains(ItemsToMy, Item.ItemId)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Item.ItemId != ItemId.StationaryShield)
				{
					NotifySlotCleared(player, locationName, arrayName, index, check: false);
				}
				NeptuneEvo.Core.Commands.RPChat("sme", player, "поставил" + (characterData.Gender ? "" : "а") + " " + ItemInfo.Name);
			}, "ItemsDropToEditorAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12425).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("ItemsDropToEditorAsync Exception: " + ex.ToString());
			return false;
		}
	}

	public static void StartTrade(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsCharacterData() || !target.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				return;
			}
			if (sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || characterData.LVL < 1)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantTrade, player.Value), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
				return;
			}
			if (sessionData2.CuffedData.Cuffed || sessionData2.DeathData.InDeath || characterData2.LVL < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantTrade, player.Value), 3000);
				return;
			}
			int playerUuid = characterData.UUID;
			int targetUuid = characterData2.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					long tradeSessionId = await TradeSessionStore.OpenSessionAsync(playerUuid, targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (tradeSessionId <= 0)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
						}
						else if (player.IsCharacterData() && target.IsCharacterData())
						{
							SessionData sessionData3 = player.GetSessionData();
							SessionData sessionData4 = target.GetSessionData();
							if (sessionData3 != null && sessionData4 != null)
							{
								sessionData3.ItemsTrade = new ItemsTrade(target)
								{
									SessionId = tradeSessionId
								};
								sessionData4.ItemsTrade = new ItemsTrade(player)
								{
									SessionId = tradeSessionId
								};
								ClientEvents.client_inventory_InitTradeData(player, target.Name);
								ClientEvents.client_inventory_InitTradeData(target, player.Name);
							}
						}
					}, "StartTrade", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12482).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"StartTrade task Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartTrade", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12477) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartTrade Exception: " + ex.ToString());
		}
	}

	public static void OtherClose(ExtPlayer player)
	{
		try
		{
			InventoryOpenCoordinator.Cancel(player.Value);
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.InventoryOtherLocationName != null)
			{
				string? inventoryOtherLocationName = sessionData.InventoryOtherLocationName;
				RemoveInventoryOtherViewer(inventoryOtherLocationName, player);
				sessionData.InventoryOtherLocationName = null;
				sessionData.InventoryOtherMaxSlots = 0;
				if (inventoryOtherLocationName.StartsWith("vehicle_", StringComparison.Ordinal))
				{
					ReleaseOtherContainerOpen(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OtherClose Exception: " + ex.ToString());
		}
	}

	public static void ItemsClose(ExtPlayer player, bool Event = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || (!Event && sessionData.InventoryOtherLocationName == null && sessionData.ItemsTrade == null && !sessionData.LookingStats && (sessionData.SelectData == null || sessionData.SelectData.SelectedVeh == null)))
			{
				return;
			}
			if (Event)
			{
				ClientEvents.client_inventory_Close(player);
			}
			if (sessionData.SelectData.SelectedVeh != null)
			{
				VehicleLocalData vehicleLocalData = sessionData.SelectData.SelectedVeh.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					vehicleLocalData.BagInUse = false;
				}
				sessionData.SelectData.SelectedVeh = null;
			}
			OtherClose(player);
			if (sessionData.ItemsTrade != null)
			{
				if (sessionData.ItemsTrade.Status == 3)
				{
					DetachTradeUi(player);
					return;
				}
				AbortTradeIdle(player);
			}
			if (sessionData.LookingStats)
			{
				sessionData.LookingStats = false;
				InitInventory(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ItemsClose Exception: " + ex.ToString());
		}
	}

	public static void ItemsAllClose(string locationName)
	{
		try
		{
			List<ExtPlayer> inventoryOtherViewers = GetInventoryOtherViewers(locationName);
			if (inventoryOtherViewers == null)
			{
				return;
			}
			foreach (ExtPlayer item in inventoryOtherViewers)
			{
				if (item.IsCharacterData())
				{
					ItemsClose(item, Event: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ItemsAllClose Exception: " + ex.ToString());
		}
	}

	public static async Task ItemsTradeAsync(ExtPlayer player, int status)
	{
		try
		{
			(long, int, int, bool) tuple = await Trigger.RunOnMainThreadAsync(() =>
			{
				if (!player.IsCharacterData())
				{
					return (0L, 0, 0, false);
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null)
				{
					return (0L, 0, 0, false);
				}
				if (sessionData.ItemsTrade == null)
				{
					ItemsClose(player, Event: true);
					return (0L, 0, 0, false);
				}
				ItemsTrade itemsTrade = sessionData.ItemsTrade;
				if (itemsTrade.Status == 3)
				{
					return (0L, 0, 0, false);
				}
				ExtPlayer target = itemsTrade.Target;
				if (target == null)
				{
					return (0L, 0, 0, false);
				}
				if (!target.IsCharacterData())
				{
					ItemsClose(player, Event: true);
					return (0L, 0, 0, false);
				}
				SessionData sessionData2 = target.GetSessionData();
				if (sessionData2 == null || sessionData2.ItemsTrade == null)
				{
					ItemsClose(player, Event: true);
					return (0L, 0, 0, false);
				}
				if (sessionData2.ItemsTrade.Status == 3)
				{
					return (0L, 0, 0, false);
				}
				if (status == 1 && sessionData2.ItemsTrade.Status == 1)
				{
					int offerCount = itemsTrade.OfferCount;
					int offerCount2 = sessionData2.ItemsTrade.OfferCount;
					if (offerCount < 1 && itemsTrade.Money < 1 && offerCount2 < 1 && sessionData2.ItemsTrade.Money < 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NobodyVibral, target.Name), 3000);
						return (0L, 0, 0, false);
					}
					int num = CountInventoryOccupied(player, excludeReserved: true);
					int num2 = CountInventoryOccupied(target, excludeReserved: true);
					if (offerCount2 > InventoryMaxSlots["inventory"] - num)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNetMestaTrade, target.Name), 3000);
						return (0L, 0, 0, false);
					}
					if (offerCount > InventoryMaxSlots["inventory"] - num2)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetMestaTrade, target.Name), 3000);
						return (0L, 0, 0, false);
					}
				}
				if (status == 2)
				{
					ItemsTrade itemsTrade2 = sessionData2.ItemsTrade;
					for (int i = 0; i < 8; i++)
					{
						TradeOfferSlot offer = itemsTrade2.GetOffer(i);
						if (offer != null && offer.Snapshot.ItemId != ItemId.Debug && isFreeSlots(player, offer.Snapshot.ItemId, offer.Count) != 0)
						{
							ItemsClose(player);
							return (0L, 0, 0, false);
						}
					}
				}
				int num3 = player.GetCharacterData()?.UUID ?? 0;
				if (num3 <= 0)
				{
					return (0L, 0, 0, false);
				}
				int item2 = 0;
				bool item3 = false;
				if (status == 0 && sessionData2.ItemsTrade.Status == 2)
				{
					item3 = true;
					item2 = target.GetCharacterData()?.UUID ?? 0;
				}
				return (itemsTrade.SessionId, num3, item2, item3);
			}, "ItemsTradeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12611).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item1 <= 0 || tuple.Item2 <= 0)
			{
				return;
			}
			long sessionId = tuple.Item1;
			int item = tuple.Item2;
			int partnerUuid = tuple.Item3;
			bool needPartnerRevoke = tuple.Item4;
			string confirmToken = null;
			if (status == 2)
			{
				confirmToken = await TradeSessionStore.IssueConfirmTokenAsync(sessionId, item).ConfigureAwait(continueOnCapturedContext: false);
				if (string.IsNullOrEmpty(confirmToken))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
						ItemsClose(player, Event: true);
					}, "ItemsTradeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12704).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
			}
			else
			{
				await TradeSessionStore.RevokeConfirmationAsync(sessionId, item).ConfigureAwait(continueOnCapturedContext: false);
				if (needPartnerRevoke && partnerUuid > 0)
				{
					await TradeSessionStore.RevokeConfirmationAsync(sessionId, partnerUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					SessionData sessionData = player.GetSessionData();
					if (sessionData?.ItemsTrade != null)
					{
						ItemsTrade itemsTrade = sessionData.ItemsTrade;
						if (itemsTrade.Status != 3)
						{
							ExtPlayer target = itemsTrade.Target;
							if (!(target == null) && target.IsCharacterData())
							{
								SessionData sessionData2 = target.GetSessionData();
								if (sessionData2?.ItemsTrade != null && sessionData2.ItemsTrade.Status != 3)
								{
									if (status == 2)
									{
										itemsTrade.ConfirmToken = confirmToken;
									}
									else
									{
										itemsTrade.ConfirmToken = null;
									}
									itemsTrade.Status = status;
									if (status == 1)
									{
										ClientEvents.client_inventory_TradeUpdate(player, -1);
									}
									else if (status == 2)
									{
										ClientEvents.client_inventory_TradeUpdate(player, -2);
									}
									if (status == 0 && sessionData2.ItemsTrade.Status == 2)
									{
										sessionData2.ItemsTrade.Status = 1;
										sessionData2.ItemsTrade.ConfirmToken = null;
									}
									ClientEvents.client_inventory_TradeUpdate(target, status);
									if (status == 2 && sessionData2.ItemsTrade.Status == 2)
									{
										ConfirmTrade(player);
									}
								}
							}
						}
					}
				}
			}, "ItemsTradeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12719).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("ItemsTradeAsync Exception: " + ex.ToString());
		}
	}

	public static async Task ItemsTradeMoneyAsync(ExtPlayer player, long value)
	{
		try
		{
			(int, long, int, long) tuple = await Trigger.RunOnMainThreadAsync(() =>
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null)
				{
					return (0, 0L, 0, -1L);
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return (0, 0L, 0, -1L);
				}
				if (sessionData.ItemsTrade == null)
				{
					ItemsClose(player, Event: true);
					return (0, 0L, 0, -1L);
				}
				ItemsTrade itemsTrade = sessionData.ItemsTrade;
				ExtPlayer target = itemsTrade.Target;
				if (target == null)
				{
					return (0, 0L, 0, -1L);
				}
				if (!target.IsCharacterData())
				{
					ItemsClose(player, Event: true);
					return (0, 0L, 0, -1L);
				}
				SessionData sessionData2 = target.GetSessionData();
				if (sessionData2 == null || sessionData2.ItemsTrade == null)
				{
					ItemsClose(player, Event: true);
					return (0, 0L, 0, -1L);
				}
				if (itemsTrade.Status != 0)
				{
					ClientEvents.client_inventory_tradeMoney(player, "YourMoney", itemsTrade.Money);
					return (0, 0L, 0, -1L);
				}
				if (!EconomyInputValidation.IsPositiveAmount(value, 100000000L))
				{
					return (1, itemsTrade.SessionId, characterData.UUID, 0L);
				}
				return (characterData.Money < value) ? (2, itemsTrade.SessionId, characterData.UUID, characterData.Money) : (3, itemsTrade.SessionId, characterData.UUID, value);
			}, "ItemsTradeMoneyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12761).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item1 == 0 || tuple.Item2 <= 0 || tuple.Item3 <= 0 || tuple.Item4 < 0)
			{
				return;
			}
			int earlyUi = tuple.Item1;
			long item = tuple.Item2;
			int item2 = tuple.Item3;
			long amountToOffer = tuple.Item4;
			int seq = await TradeSessionStore.AppendMoneyOfferAsync(item, item2, amountToOffer).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SessionData sessionData = player.GetSessionData();
				CharacterData characterData = player.GetCharacterData();
				if (sessionData?.ItemsTrade != null && characterData != null)
				{
					ItemsTrade itemsTrade = sessionData.ItemsTrade;
					ExtPlayer target = itemsTrade.Target;
					if (!(target == null) && target.IsCharacterData())
					{
						if (seq <= 0)
						{
							ClientEvents.client_inventory_tradeMoney(player, "YourMoney", itemsTrade.Money);
						}
						else if (earlyUi == 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							itemsTrade.Money = 0L;
							ClientEvents.client_inventory_tradeMoney(player, "YourMoney", itemsTrade.Money);
						}
						else if (earlyUi == 2)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
							itemsTrade.Money = characterData.Money;
							ClientEvents.client_inventory_tradeMoney(target, "WithMoney", itemsTrade.Money);
							ClientEvents.client_inventory_tradeMoney(player, "YourMoney", itemsTrade.Money);
						}
						else
						{
							itemsTrade.Money = amountToOffer;
							ClientEvents.client_inventory_tradeMoney(target, "WithMoney", itemsTrade.Money);
						}
					}
				}
			}, "ItemsTradeMoneyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12809).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("ItemsTradeMoneyAsync Exception: " + ex.ToString());
		}
	}

	public static void ConfirmTrade(ExtPlayer player)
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
			if (sessionData.ItemsTrade == null)
			{
				ItemsClose(player, Event: true);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				ItemsClose(player, Event: true);
				return;
			}
			ItemsTrade itemsTrade = sessionData.ItemsTrade;
			ExtPlayer target = itemsTrade.Target;
			if (target == null)
			{
				return;
			}
			if (!target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обмен отменён", 3000);
				ItemsClose(player, Event: true);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			CharacterData characterData2 = target.GetCharacterData();
			if (sessionData2 == null || characterData2 == null || sessionData2.ItemsTrade == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
				ItemsClose(player, Event: true);
				return;
			}
			if (UpdateData.CanIChange(player, itemsTrade.Money) != byte.MaxValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DoesntHaveMoney, player.Name), 3000);
				ItemsClose(player, Event: true);
				return;
			}
			if (UpdateData.CanIChange(target, sessionData2.ItemsTrade.Money) != byte.MaxValue)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DoesntHaveMoney, target.Name), 3000);
				ItemsClose(target, Event: true);
				return;
			}
			int uUID = characterData.UUID;
			int uUID2 = characterData2.UUID;
			int id = Math.Min(uUID, uUID2);
			int id2 = Math.Max(uUID, uUID2);
			ItemsTrade itemsTrade2 = null;
			ItemsTrade itemsTrade3 = null;
			long num = 0L;
			long num2 = 0L;
			long num3 = 0L;
			using (PlayerSyncLocks.AcquireCharacterLock(id))
			{
				using (PlayerSyncLocks.AcquireCharacterLock(id2))
				{
					if (sessionData.ItemsTrade == null || sessionData2.ItemsTrade == null || sessionData.ItemsTrade.Status != 2 || sessionData2.ItemsTrade.Status != 2)
					{
						return;
					}
					if (sessionData.ItemsTrade.Target != target || sessionData2.ItemsTrade.Target != player)
					{
						ItemsClose(player, Event: true);
						return;
					}
					if (UpdateData.CanIChange(player, sessionData.ItemsTrade.Money) != byte.MaxValue || UpdateData.CanIChange(target, sessionData2.ItemsTrade.Money) != byte.MaxValue)
					{
						ItemsClose(player, Event: true);
						return;
					}
					itemsTrade = sessionData.ItemsTrade;
					ItemsTrade itemsTrade4 = sessionData2.ItemsTrade;
					num = itemsTrade.Money;
					num2 = itemsTrade4.Money;
					if (itemsTrade.SessionId <= 0 || itemsTrade.SessionId != itemsTrade4.SessionId || string.IsNullOrEmpty(itemsTrade.ConfirmToken) || string.IsNullOrEmpty(itemsTrade4.ConfirmToken))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
						Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
						ItemsClose(player, Event: true);
						return;
					}
					if (!CanConfirmTradeOffers(player, target, itemsTrade, itemsTrade4))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetMestaTrade, target.Name), 3000);
						Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetMestaTrade, player.Name), 3000);
						itemsTrade.Status = 1;
						itemsTrade4.Status = 1;
						return;
					}
					num3 = itemsTrade.SessionId;
					if (!TradeConfirmBusy.TryAdd(num3, 0))
					{
						return;
					}
					List<TradeOfferUnlockRef> list = new List<TradeOfferUnlockRef>();
					list.AddRange(TradeCommitRuntime.BuildUnlockPlan(uUID, itemsTrade));
					list.AddRange(TradeCommitRuntime.BuildUnlockPlan(uUID2, itemsTrade4));
					if (!TradeCommitRuntime.TryRegister(new TradeCommitEntry
					{
						SessionId = num3,
						FirstUuid = uUID,
						SecondUuid = uUID2,
						UnlockPlan = list
					}))
					{
						TradeConfirmBusy.TryRemove(num3, out var _);
						return;
					}
					itemsTrade.Status = 3;
					itemsTrade4.Status = 3;
					itemsTrade2 = itemsTrade;
					itemsTrade3 = itemsTrade4;
				}
			}
			if (itemsTrade2 != null && itemsTrade3 != null)
			{
				long moneyPlayer = num;
				long moneyTarget = num2;
				ItemsTrade playerTradeSnap = itemsTrade2;
				ItemsTrade targetTradeSnap = itemsTrade3;
				long busySessionId = num3;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool tradeOk = false;
					bool tradeReplayed = false;
					List<(TradeOfferSlot offer, int destSlot)> movedToTarget = new List<(TradeOfferSlot, int)>();
					List<(TradeOfferSlot offer, int destSlot)> movedToPlayer = new List<(TradeOfferSlot, int)>();
					try
					{
						(tradeOk, tradeReplayed, movedToTarget, movedToPlayer) = await TryConfirmTradeAtomicAsync(player, target, playerTradeSnap, targetTradeSnap, moneyPlayer, moneyTarget).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"ConfirmTrade task Exception: {arg}");
					}
					TradeCommitRuntime.TryPublishSettlement(busySessionId, tradeOk, tradeReplayed, moneyPlayer, moneyTarget, movedToTarget, movedToPlayer);
					await FinishTradeCommitAsync(busySessionId).ConfigureAwait(continueOnCapturedContext: false);
					TradeCommitRuntime.MarkWorkerDone(busySessionId);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfirmTrade", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 12992) != TaskQueueAdmitResult.Accepted)
				{
					RollbackTradeAdmission(busySessionId, player, target, playerTradeSnap, targetTradeSnap);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ConfirmTrade Exception: " + ex.ToString());
		}
	}

	private static void RollbackTradeAdmission(long sessionId, ExtPlayer player, ExtPlayer target, ItemsTrade playerTrade, ItemsTrade targetTrade)
	{
		if (TradeCommitRuntime.TryRemove(sessionId, out TradeCommitEntry entry))
		{
			UnlockOfferPlan(entry.UnlockPlan);
		}
		TradeConfirmBusy.TryRemove(sessionId, out var _);
		if (playerTrade.Status == 3)
		{
			playerTrade.Status = 1;
		}
		if (targetTrade.Status == 3)
		{
			targetTrade.Status = 1;
		}
		ResyncOpenInventoryUi(player);
		ResyncOpenInventoryUi(target);
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
		Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
	}

	private static void UnlockOfferPlan(IEnumerable<TradeOfferUnlockRef> plan)
	{
		if (plan == null)
		{
			return;
		}
		foreach (IGrouping<int, TradeOfferUnlockRef> item in from p in plan
			group p by p.OwnerUuid)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Key);
			if (playerByUUID == null || !playerByUUID.IsCharacterData())
			{
				continue;
			}
			foreach (TradeOfferUnlockRef item2 in item)
			{
				SetSourceSlotLocked(playerByUUID, item2.SourceLocation, item2.SourceSlot, locked: false);
			}
		}
	}

	private static async Task ApplyTradeCommitSideEffectsAsync(TradeCommitEntry entry)
	{
		if (entry != null && entry.PayloadReady && entry.Ok)
		{
			await TryDeliverTradeSideAsync(entry, first: true).ConfigureAwait(continueOnCapturedContext: false);
			await TryDeliverTradeSideAsync(entry, first: false).ConfigureAwait(continueOnCapturedContext: false);
			entry.SideEffectsApplied = entry.SideEffectsFirstApplied && entry.SideEffectsSecondApplied;
		}
	}

	private static async Task TryDeliverTradeSideAsync(TradeCommitEntry entry, bool first)
	{
		if (first ? entry.SideEffectsFirstApplied : entry.SideEffectsSecondApplied)
		{
			return;
		}
		int uUID = (first ? entry.FirstUuid : entry.SecondUuid);
		ExtPlayer player = Main.GetPlayerByUUID(uUID);
		if (player == null || player.BattlePassData == null)
		{
			return;
		}
		string effectType = (first ? "side_effects_first" : "side_effects_second");
		(bool, string) tuple = await TradeSessionStore.TryClaimSideEffectAsync(entry.SessionId, effectType).ConfigureAwait(continueOnCapturedContext: false);
		if (!tuple.Item1)
		{
			if (await TradeSessionStore.IsSideEffectAppliedAsync(entry.SessionId, effectType).ConfigureAwait(continueOnCapturedContext: false))
			{
				if (first)
				{
					entry.SideEffectsFirstApplied = true;
				}
				else
				{
					entry.SideEffectsSecondApplied = true;
				}
			}
			return;
		}
		if (!TradeSessionStore.TryParseSideEffectPayload(tuple.Item2, out int uuid, out int peerUuid, out long moneyOut, out List<int> bpItemIds) || uuid <= 0)
		{
			await TradeSessionStore.MarkSideEffectFailedAsync(entry.SessionId, effectType).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		if (bpItemIds.Count == 0)
		{
			bpItemIds = (first ? entry.MovedToTarget.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId).ToList() : entry.MovedToPlayer.Select(((TradeOfferSlot offer, int destSlot) m) => (int)m.offer.Snapshot.ItemId).ToList());
		}
		if (await DeliverClaimedTradeSideAsync(player, entry.SessionId, effectType, tuple.Item2, uuid, peerUuid, moneyOut, bpItemIds).ConfigureAwait(continueOnCapturedContext: false))
		{
			if (first)
			{
				entry.SideEffectsFirstApplied = true;
			}
			else
			{
				entry.SideEffectsSecondApplied = true;
			}
		}
	}

	private static async Task<bool> DeliverClaimedTradeSideAsync(ExtPlayer player, long sessionId, string effectType, string? payloadJson, int uuid, int peerUuid, long moneyOut, List<int> bpIds)
	{
		TradeSessionStore.ReadSideEffectReceipts(payloadJson, out var bpDelivered, out var uiDelivered);
		if (!bpDelivered)
		{
			for (int i = 0; i < bpIds.Count; i++)
			{
				await TryGrantTradeBattlePassRewardAsync(player, sessionId, effectType, uuid, GetTradeBattlePassRewardId((ItemId)bpIds[i]), i).ConfigureAwait(continueOnCapturedContext: false);
			}
			await TryGrantTradeDealBattlePassRewardAsync(player, sessionId, effectType, uuid).ConfigureAwait(continueOnCapturedContext: false);
			bpDelivered = true;
			if (!(await TradeSessionStore.WriteSideEffectReceiptsAsync(sessionId, effectType, bpDelivered, uiDelivered).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await TradeSessionStore.ReleaseSideEffectClaimAsync(sessionId, effectType).ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
		}
		if (!uiDelivered)
		{
			uiDelivered = true;
			if (!(await TradeSessionStore.WriteSideEffectReceiptsAsync(sessionId, effectType, bpDelivered, uiDelivered).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await TradeSessionStore.ReleaseSideEffectClaimAsync(sessionId, effectType).ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (moneyOut > 0)
				{
					NeptuneEvo.Core.GameLog.Money($"player({uuid})", $"player({peerUuid})", moneyOut, "trade");
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(peerUuid);
					CharacterData characterData = player.GetCharacterData();
					CharacterData characterData2 = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
					if (playerByUUID != null && characterData != null && characterData2 != null)
					{
						NeptuneEvo.Core.Commands.RPChat("sme", player, "передал" + (characterData.Gender ? "" : "а") + " " + Wallet.Format(moneyOut) + "$ {name}", playerByUUID);
					}
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DealSuccess), 3000);
			}, "DeliverClaimedTradeSideAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13173).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!(await TradeSessionStore.MarkSideEffectAppliedAsync(sessionId, effectType, bpDelivered, uiDelivered).ConfigureAwait(continueOnCapturedContext: false)))
		{
			await TradeSessionStore.ReleaseSideEffectClaimAsync(sessionId, effectType).ConfigureAwait(continueOnCapturedContext: false);
			return false;
		}
		return true;
	}

	public static async Task DeliverPendingSideEffectsForUuidAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		bool reclaimOk = false;
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				await TradeSessionStore.ReclaimStaleClaimedSideEffectsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
				reclaimOk = true;
			}
			catch (Exception arg)
			{
				Log.Write($"DeliverPendingSideEffectsForUuidAsync reclaim attempt={attempt} Exception: {arg}");
				continue;
			}
			break;
		}
		if (!reclaimOk)
		{
			return;
		}
		List<(long SessionId, string EffectType)> pending;
		try
		{
			pending = await TradeSessionStore.ListAllPendingSideEffectsForUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg2)
		{
			Log.Write($"DeliverPendingSideEffectsForUuidAsync list Exception: {arg2}");
			return;
		}
		if (pending.Count == 0)
		{
			return;
		}
		ExtPlayer player = null;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			player = Main.GetPlayerByUUID(uuid);
		}, "DeliverPendingSideEffectsForUuidAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13242).ConfigureAwait(continueOnCapturedContext: false);
		if (player == null || player.BattlePassData == null)
		{
			return;
		}
		foreach (var row in pending)
		{
			(bool, string) tuple = await TradeSessionStore.TryClaimSideEffectAsync(row.SessionId, row.EffectType).ConfigureAwait(continueOnCapturedContext: false);
			if (tuple.Item1)
			{
				if (!TradeSessionStore.TryParseSideEffectPayload(tuple.Item2, out int uuid2, out int peerUuid, out long moneyOut, out List<int> bpItemIds) || uuid2 != uuid)
				{
					await TradeSessionStore.MarkSideEffectFailedAsync(row.SessionId, row.EffectType).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					await DeliverClaimedTradeSideAsync(player, row.SessionId, row.EffectType, tuple.Item2, uuid2, peerUuid, moneyOut, bpItemIds).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
	}

	private static void SettleTradeCommitUi(TradeCommitEntry entry, bool success)
	{
		if (entry == null)
		{
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(entry.FirstUuid);
		ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(entry.SecondUuid);
		SessionData sessionData = (((object)playerByUUID != null) ? playerByUUID.GetSessionData() : null);
		SessionData sessionData2 = (((object)playerByUUID2 != null) ? playerByUUID2.GetSessionData() : null);
		if (!success)
		{
			UnlockOfferPlan(entry.UnlockPlan);
			FailSide(playerByUUID, sessionData);
			FailSide(playerByUUID2, sessionData2);
			return;
		}
		if (sessionData?.ItemsTrade != null)
		{
			sessionData.ItemsTrade.ClearOffers();
			sessionData.ItemsTrade = null;
		}
		if (sessionData2?.ItemsTrade != null)
		{
			sessionData2.ItemsTrade.ClearOffers();
			sessionData2.ItemsTrade = null;
		}
		if (playerByUUID != null)
		{
			ItemsClose(playerByUUID, Event: true);
		}
		if (playerByUUID2 != null)
		{
			ItemsClose(playerByUUID2, Event: true);
		}
		static void FailSide(ExtPlayer? p, SessionData? sd)
		{
			if (!(p == null) && sd != null)
			{
				if (sd.ItemsTrade != null)
				{
					sd.ItemsTrade.Status = 1;
					UnlockTradeOffers(p);
					sd.ItemsTrade = null;
				}
				Notify.Send(p, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TradeCancelled), 3000);
				InitInventory(p);
				ClientEvents.client_inventory_Close(p);
			}
		}
	}

	private static async Task FinishTradeCommitAsync(long sessionId)
	{
		if (!TradeCommitRuntime.TryClaimFinish(sessionId, out TradeCommitEntry entry))
		{
			return;
		}
		try
		{
			if (!entry.PayloadReady)
			{
				await TradeSessionStore.TryHydrateSideEffectsAsync(entry).ConfigureAwait(continueOnCapturedContext: false);
			}
			await ApplyTradeCommitSideEffectsAsync(entry).ConfigureAwait(continueOnCapturedContext: false);
			bool success = entry.PayloadReady && entry.Ok;
			if (!success && TradeSessionStore.IsCommitted((await TradeSessionStore.GetStatusAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false)) ?? ""))
			{
				success = true;
			}
			if (!success)
			{
				await TradeSessionStore.CancelAsync(entry.SessionId, "confirm_failed").ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SettleTradeCommitUi(entry, success);
			}, "FinishTradeCommitAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13339).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"FinishTradeCommitAsync Exception: {arg}");
		}
		finally
		{
			TradeConfirmBusy.TryRemove(sessionId, out var _);
		}
	}

	public static async Task SweepStaleTradeCommitsAsync()
	{
		List<TradeCommitEntry> list = TradeCommitRuntime.SnapshotDueSoft();
		foreach (TradeCommitEntry entry in list)
		{
			try
			{
				if (entry.WorkerAlive)
				{
					continue;
				}
				string text = await TradeSessionStore.GetStatusAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
				TradeCommitEntry entry5;
				if (string.IsNullOrEmpty(text))
				{
					if (TradeCommitRuntime.TryClaimFinish(entry.SessionId, out TradeCommitEntry entry2))
					{
						await RecoverStaleTradeCommitAsync(entry2, "cancelled").ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				else if (string.Equals(text, "open", StringComparison.Ordinal))
				{
					await TradeSessionStore.CancelAsync(entry.SessionId, "watchdog").ConfigureAwait(continueOnCapturedContext: false);
					if (TradeCommitRuntime.TryClaimFinish(entry.SessionId, out TradeCommitEntry entry3))
					{
						await RecoverStaleTradeCommitAsync(entry3, "cancelled").ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				else if (string.Equals(text, "committed", StringComparison.Ordinal))
				{
					await TradeSessionStore.MarkProjectedAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
					if (TradeCommitRuntime.TryClaimFinish(entry.SessionId, out TradeCommitEntry entry4))
					{
						await RecoverStaleTradeCommitAsync(entry4, "completed").ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				else if (TradeCommitRuntime.TryClaimFinish(entry.SessionId, out entry5))
				{
					await RecoverStaleTradeCommitAsync(entry5, text).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SweepStaleTradeCommitsAsync Exception: {arg}");
			}
		}
		List<TradeCommitEntry> list2 = (from e in TradeCommitRuntime.SnapshotDueSoft()
			where e.WorkerAlive
			select e).ToList();
		foreach (TradeCommitEntry entry in list2)
		{
			try
			{
				string a = await TradeSessionStore.GetStatusAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
				if (string.Equals(a, "open", StringComparison.Ordinal))
				{
					await TradeSessionStore.CancelAsync(entry.SessionId, "watchdog_hung").ConfigureAwait(continueOnCapturedContext: false);
				}
				else if (string.Equals(a, "committed", StringComparison.Ordinal))
				{
					await TradeSessionStore.MarkProjectedAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg2)
			{
				Log.Write($"SweepStaleTradeCommitsAsync soft alive Exception: {arg2}");
			}
		}
		List<TradeCommitEntry> list3 = TradeCommitRuntime.SnapshotDueForce();
		foreach (TradeCommitEntry entry in list3)
		{
			try
			{
				string status = await TradeSessionStore.GetStatusAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
				if (string.Equals(status, "open", StringComparison.Ordinal))
				{
					await TradeSessionStore.CancelAsync(entry.SessionId, "watchdog_force").ConfigureAwait(continueOnCapturedContext: false);
				}
				else if (string.Equals(status, "committed", StringComparison.Ordinal))
				{
					await TradeSessionStore.MarkProjectedAsync(entry.SessionId).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!entry.WorkerAlive || entry.PayloadReady)
				{
					string status2 = (string.IsNullOrEmpty(status) ? "watchdog_force" : status);
					if (TradeCommitRuntime.TryClaimFinish(entry.SessionId, out TradeCommitEntry entry6))
					{
						await RecoverStaleTradeCommitAsync(entry6, status2).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception arg3)
			{
				Log.Write($"SweepStaleTradeCommitsAsync force settle Exception: {arg3}");
			}
		}
	}

	private static async Task RecoverStaleTradeCommitAsync(TradeCommitEntry entry, string status)
	{
		try
		{
			if (!entry.PayloadReady)
			{
				await TradeSessionStore.TryHydrateSideEffectsAsync(entry).ConfigureAwait(continueOnCapturedContext: false);
			}
			await ApplyTradeCommitSideEffectsAsync(entry).ConfigureAwait(continueOnCapturedContext: false);
			bool success = entry.PayloadReady && entry.Ok;
			if (!success && TradeSessionStore.IsCommitted(status ?? ""))
			{
				success = true;
			}
			if (!success)
			{
				await TradeSessionStore.CancelAsync(entry.SessionId, string.IsNullOrEmpty(status) ? "watchdog" : status).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				SettleTradeCommitUi(entry, success);
			}, "RecoverStaleTradeCommitAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13457).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"RecoverStaleTradeCommitAsync Exception: {arg}");
		}
		finally
		{
			TradeConfirmBusy.TryRemove(entry.SessionId, out var _);
		}
	}

	private static int[] GetPlayerJobsNextLevelFromSkills(Dictionary<int, int> jobSkills)
	{
		try
		{
			int[] array = new int[8] { 700, 2000, 200, 25, 3000, 10, 30, 150 };
			if (jobSkills == null)
			{
				return array;
			}
			for (int i = 0; i <= 7; i++)
			{
				if (jobSkills.ContainsKey(i))
				{
					int num = jobSkills[i];
					int num2 = 250;
					switch (i)
					{
					case 0:
						if (num >= 700 && num <= 2099)
						{
							num2 = 2100;
						}
						else if (num >= 2100 && num <= 4499)
						{
							num2 = 4500;
						}
						else if (num >= 4500 && num <= 7499)
						{
							num2 = 7500;
						}
						else
						{
							num2 = ((num < 7500) ? 700 : 15000);
						}
						break;
					case 1:
						if (num >= 2000 && num <= 5999)
						{
							num2 = 6000;
						}
						else if (num >= 6000 && num <= 11999)
						{
							num2 = 12000;
						}
						else if (num >= 12000 && num <= 19999)
						{
							num2 = 20000;
						}
						else
						{
							num2 = ((num < 20000) ? 2000 : 40000);
						}
						break;
					case 2:
						if (num >= 200 && num <= 599)
						{
							num2 = 600;
						}
						else if (num >= 600 && num <= 1199)
						{
							num2 = 1200;
						}
						else if (num >= 1200 && num <= 1999)
						{
							num2 = 2000;
						}
						else
						{
							num2 = ((num < 2000) ? 200 : 4000);
						}
						break;
					case 3:
						if (num >= 25 && num <= 74)
						{
							num2 = 75;
						}
						else if (num >= 75 && num <= 199)
						{
							num2 = 200;
						}
						else if (num >= 200 && num <= 499)
						{
							num2 = 500;
						}
						else
						{
							num2 = ((num < 500) ? 25 : 1000);
						}
						break;
					case 4:
						if (num >= 3000 && num <= 9999)
						{
							num2 = 10000;
						}
						else if (num >= 10000 && num <= 19999)
						{
							num2 = 20000;
						}
						else if (num >= 20000 && num <= 34999)
						{
							num2 = 35000;
						}
						else
						{
							num2 = ((num < 35000) ? 3000 : 70000);
						}
						break;
					case 5:
						if (num >= 10 && num <= 24)
						{
							num2 = 25;
						}
						else if (num >= 25 && num <= 49)
						{
							num2 = 50;
						}
						else if (num >= 50 && num <= 99)
						{
							num2 = 100;
						}
						else
						{
							num2 = ((num < 100) ? 10 : 250);
						}
						break;
					case 6:
						if (num >= 30 && num <= 89)
						{
							num2 = 90;
						}
						else if (num >= 90 && num <= 199)
						{
							num2 = 200;
						}
						else if (num >= 200 && num <= 349)
						{
							num2 = 350;
						}
						else
						{
							num2 = ((num < 350) ? 30 : 700);
						}
						break;
					case 7:
						if (num >= 150 && num <= 399)
						{
							num2 = 400;
						}
						else if (num >= 400 && num <= 899)
						{
							num2 = 900;
						}
						else if (num >= 900 && num <= 1499)
						{
							num2 = 1500;
						}
						else
						{
							num2 = ((num < 1500) ? 150 : 3000);
						}
						break;
					}
					array[i] = num2;
				}
			}
			return array;
		}
		catch (Exception ex)
		{
			Log.Write("GetPlayerJobsNextLevelFromSkills Exception: " + ex.ToString());
			return new int[8] { 700, 2000, 200, 25, 3000, 10, 30, 150 };
		}
	}

	private static void ApplyFishingJobSkills(Dictionary<int, int> jobSkills, int uuid)
	{
		if (jobSkills == null)
		{
			return;
		}
		FishingPlayerData fishingPlayerByUUID = FishingPlayer.GetFishingPlayerByUUID(uuid);
		if (fishingPlayerByUUID != null)
		{
			if (!jobSkills.ContainsKey(8))
			{
				jobSkills.Add(8, fishingPlayerByUUID.Progress);
			}
			else
			{
				jobSkills[8] = fishingPlayerByUUID.Progress;
			}
		}
	}

	private static int[] BuildCurrentJobLevelsInfo(Dictionary<int, int> jobSkills, int uuid)
	{
		int[] array = new int[9];
		if (jobSkills == null)
		{
			return array;
		}
		for (int i = 0; i <= 7; i++)
		{
			if (jobSkills.ContainsKey(i))
			{
				array[i] = Main.GetPlayerJobLevelBonus((sbyte)i, jobSkills[i]).Item1;
			}
		}
		FishingPlayerData fishingPlayerByUUID = FishingPlayer.GetFishingPlayerByUUID(uuid);
		if (fishingPlayerByUUID != null)
		{
			array[8] = fishingPlayerByUUID.LVL;
		}
		return array;
	}

	private static List<object?> BuildPropertyStatsLists(int uuid, int premiumTier, out object? legacyHouseId, out object? legacyHouseType, out object? legacyHouseCash, out object? legacyHouseCopiesHour, out object? legacyHousePaid, out object? legacyMaxCars, out object? legacyBizId, out object? legacyBizCash, out object? legacyBizCopiesHour, out object? legacyBizPaid)
	{
		legacyHouseId = null;
		legacyHouseType = null;
		legacyHouseCash = null;
		legacyHouseCopiesHour = null;
		legacyHousePaid = null;
		legacyMaxCars = null;
		legacyBizId = null;
		legacyBizCash = null;
		legacyBizCopiesHour = null;
		legacyBizPaid = null;
		List<House> list = (from h in HouseManager.GetOwnedHouses(uuid)
			orderby h.ID
			select h).ToList();
		House house = list.FirstOrDefault();
		Garage garage = house?.GetGarageData();
		if (house != null)
		{
			legacyHouseId = house.ID;
			long balance = NeptuneEvo.MoneySystem.Bank.GetBalance(house.BankID);
			legacyHouseType = HouseManager.HouseTypeList[house.Type].Name;
			legacyHouseCash = ((house.Price == 0L) ? "$0 / $0" : ("$" + Wallet.Format(balance) + " / $" + Wallet.Format(GetTax(house.Price, premiumTier))));
			long num = PriceMath.SafeDoubleToInt64((double)(house.Price / 100) * 0.05);
			legacyHouseCopiesHour = ((house.Price == 0L) ? "$0" : ("$" + Wallet.Format(num)));
			legacyHousePaid = (int)((balance != 0L && num != 0L) ? Math.Min(2147483647L, balance / num) : 0);
			legacyMaxCars = ((garage != null) ? GarageManager.GarageTypes[garage.Type].MaxCars : 0);
		}
		List<object> list2 = new List<object>();
		foreach (House item in list)
		{
			Garage garageData = item.GetGarageData();
			long balance2 = NeptuneEvo.MoneySystem.Bank.GetBalance(item.BankID);
			int num2 = Convert.ToInt32((double)(item.Price / 100) * 0.05);
			int housePaid = (int)((balance2 != 0L && num2 != 0) ? Math.Min(2147483647L, balance2 / num2) : 0);
			list2.Add(new
			{
				id = item.ID,
				houseType = HouseManager.HouseTypeList[item.Type].Name,
				houseCash = ((item.Price == 0L) ? "$0 / $0" : ("$" + Wallet.Format(balance2) + " / $" + Wallet.Format(GetTax(item.Price, premiumTier)))),
				houseCopiesHour = ((item.Price == 0L) ? "$0" : ("$" + Wallet.Format(num2))),
				housePaid = housePaid,
				maxcars = ((garageData != null) ? GarageManager.GarageTypes[garageData.Type].MaxCars : 0)
			});
		}
		List<NeptuneEvo.Core.Business> list3 = (from b in BusinessManager.GetOwnedBusinesses(uuid)
			orderby b.ID
			select b).ToList();
		List<AtmData> list4 = (from a in NeptuneEvo.Atms.Repository.GetOwned(uuid)
			orderby a.AtmIndex
			select a).ToList();
		if (list3.Count > 0)
		{
			NeptuneEvo.Core.Business business = list3[0];
			legacyBizId = business.ID;
			long balance3 = NeptuneEvo.MoneySystem.Bank.GetBalance(business.BankID);
			long balance4 = NeptuneEvo.MoneySystem.Bank.GetBalance(business.CashBankId);
			legacyBizCash = ((business.SellPrice == 0L) ? "$0 / $0" : ("касса $" + Wallet.Format(balance4) + " · налог $" + Wallet.Format(balance3) + " / $" + Wallet.Format(GetTax(business.SellPrice, premiumTier, business.Tax))));
			legacyBizCopiesHour = ((business.SellPrice == 0L) ? "$0" : ("$" + Wallet.Format(PriceMath.SafeDoubleToInt64((double)business.SellPrice / 100.0 * business.Tax))));
			long num3 = ((business.SellPrice == 0L) ? 0 : PriceMath.SafeDoubleToInt64((double)business.SellPrice / 100.0 * business.Tax));
			legacyBizPaid = (int)((balance3 != 0L && num3 != 0L) ? Math.Min(2147483647L, balance3 / num3) : 0);
		}
		else if (list4.Count > 0)
		{
			AtmData atmData = list4[0];
			legacyBizId = (int)atmData.Id;
			long balance5 = NeptuneEvo.MoneySystem.Bank.GetBalance(atmData.BankId);
			long balance6 = NeptuneEvo.MoneySystem.Bank.GetBalance(atmData.CashBankId);
			long displaySellPrice = atmData.GetDisplaySellPrice();
			legacyBizCash = ((displaySellPrice == 0L) ? "$0 / $0" : ("касса $" + Wallet.Format(balance6) + " · налог $" + Wallet.Format(balance5) + " / $" + Wallet.Format(GetTax(displaySellPrice, premiumTier, atmData.Tax))));
			legacyBizCopiesHour = ((displaySellPrice == 0L) ? "$0" : ("$" + Wallet.Format(atmData.GetHourlyTax())));
			legacyBizPaid = atmData.GetTaxPaidHours();
		}
		List<object> list5 = new List<object>();
		foreach (NeptuneEvo.Core.Business item2 in list3)
		{
			long balance7 = NeptuneEvo.MoneySystem.Bank.GetBalance(item2.BankID);
			long balance8 = NeptuneEvo.MoneySystem.Bank.GetBalance(item2.CashBankId);
			long value = ((item2.SellPrice == 0L) ? 0 : PriceMath.SafeDoubleToInt64((double)item2.SellPrice / 100.0 * item2.Tax));
			list5.Add(new
			{
				id = item2.ID,
				name = BusinessManager.BusinessTypeNames[item2.Type],
				BizCash = ((item2.SellPrice == 0L) ? "$0 / $0" : ("касса $" + Wallet.Format(balance8) + " · налог $" + Wallet.Format(balance7) + " / $" + Wallet.Format(GetTax(item2.SellPrice, premiumTier, item2.Tax)))),
				BizCopiesHour = ((item2.SellPrice == 0L) ? "$0" : ("$" + Wallet.Format(value)))
			});
		}
		foreach (AtmData item3 in list4)
		{
			long balance9 = NeptuneEvo.MoneySystem.Bank.GetBalance(item3.BankId);
			long balance10 = NeptuneEvo.MoneySystem.Bank.GetBalance(item3.CashBankId);
			long displaySellPrice2 = item3.GetDisplaySellPrice();
			long hourlyTax = item3.GetHourlyTax();
			list5.Add(new
			{
				id = (int)item3.Id,
				name = $"Банкомат №{item3.AtmIndex}",
				BizCash = ((displaySellPrice2 == 0L) ? "$0 / $0" : ("касса $" + Wallet.Format(balance10) + " · налог $" + Wallet.Format(balance9) + " / $" + Wallet.Format(GetTax(displaySellPrice2, premiumTier, item3.Tax)))),
				BizCopiesHour = ((hourlyTax == 0L) ? "$0" : ("$" + Wallet.Format(hourlyTax))),
				BizPaid = item3.GetTaxPaidHours()
			});
		}
		return new List<object> { list2, list5 };
	}

	private static string? BuildPlayerStatsJson(ExtPlayer getPlayer, (int today, int week, int month, int total) dutyAggregates)
	{
		if (!getPlayer.IsCharacterData())
		{
			return null;
		}
		AccountData accountData = getPlayer.GetAccountData();
		if (accountData == null)
		{
			return null;
		}
		CharacterData characterData = getPlayer.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		List<object> list = new List<object>();
		list.Add(accountData.Login);
		list.Add(characterData.PremiumTier);
		list.Add(characterData.PremiumUntil.HasValue ? ServerTime.FormatRoundTripMsk(characterData.PremiumUntil.Value) : string.Empty);
		list.Add(characterData.Warns);
		list.Add(characterData.Unwarn);
		characterData.Time = Main.GetCurrencyTime(getPlayer, characterData.Time);
		list.Add(characterData.Time.TodayTime);
		list.Add(characterData.Time.MonthTime);
		list.Add(characterData.Time.YearTime);
		list.Add(characterData.Time.TotalTime);
		Dictionary<int, int> dictionary = characterData.JobSkills ?? new Dictionary<int, int>();
		ApplyFishingJobSkills(dictionary, characterData.UUID);
		list.Add(dictionary);
		list.Add(Main.GetPlayerJobsNextLevel(getPlayer));
		list.Add(BuildCurrentJobLevelsInfo(dictionary, characterData.UUID));
		list.Add(characterData.FirstName + " " + characterData.LastName);
		list.Add(characterData.AdminLVL > 0);
		list.Add((characterData.WeddingName.Length > 5) ? characterData.WeddingName : "Нет");
		list.Add(characterData.Gender);
		list.Add(characterData.LVL);
		list.Add(characterData.EXP);
		list.Add(characterData.Sim);
		list.Add(characterData.WorkID);
		FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(characterData.UUID);
		if (fractionMemberData != null)
		{
			list.Add(fractionMemberData.Id);
			list.Add(NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionMemberData.Id, fractionMemberData.Rank));
		}
		else
		{
			list.Add(null);
			list.Add(null);
		}
		OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(characterData.UUID);
		if (organizationMemberData != null)
		{
			list.Add(organizationMemberData.Id);
			list.Add(NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationMemberData.Id, organizationMemberData.Rank));
		}
		else
		{
			list.Add(null);
			list.Add(null);
		}
		list.Add(characterData.UUID);
		list.Add(characterData.Bank);
		list.Add(NeptuneEvo.MoneySystem.Bank.GetBalance(characterData.Bank));
		list.Add(characterData.Money);
		list.Add(characterData.CreateDate);
		List<object> list2 = BuildPropertyStatsLists(characterData.UUID, characterData.PremiumTier, out object legacyHouseId, out object legacyHouseType, out object legacyHouseCash, out object legacyHouseCopiesHour, out object legacyHousePaid, out object legacyMaxCars, out object legacyBizId, out object legacyBizCash, out object legacyBizCopiesHour, out object legacyBizPaid);
		list.Add(legacyHouseId);
		list.Add(legacyHouseType);
		list.Add(legacyHouseCash);
		list.Add(legacyHouseCopiesHour);
		list.Add(legacyHousePaid);
		list.Add(legacyMaxCars);
		list.Add(legacyBizId);
		list.Add(legacyBizCash);
		list.Add(legacyBizCopiesHour);
		list.Add(legacyBizPaid);
		list.Add(characterData.Licenses);
		list.Add((characterData.WantedLVL != null) ? characterData.WantedLVL.Level : 0);
		list.Add(characterData.FreeLuckyWheelSpins);
		list.Add(characterData.AdminLVL);
		list.Add(characterData.Time.TodayActiveMinutes);
		list.Add(list2[0]);
		list.Add(list2[1]);
		int num = 0;
		int num2 = 0;
		if (characterData.AdminLVLStored > 0)
		{
			(int today, int week, int month, int total) tuple = dutyAggregates;
			int item = tuple.today;
			int item2 = tuple.total;
			num = item;
			num2 = item2;
			SessionData sessionData = getPlayer.GetSessionData();
			if (sessionData != null && sessionData.AdminDuty)
			{
				num += sessionData.AdminDutyActiveMinutes;
				num2 += sessionData.AdminDutyActiveMinutes;
			}
		}
		list.Add(num);
		list.Add(num2);
		return JsonConvert.SerializeObject(list);
	}

	private static string GetOfflineCharLogin(int uuid)
	{
		return Main.GetLoginFromUUID(uuid) ?? "";
	}

	public static string BuildOfflinePlayerStatsJson(DataRow charRow, int uuid)
	{
		int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "premium_tier");
		DateTime dateTime = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(charRow, "premium_until", DateTime.Now);
		string offlineCharLogin = GetOfflineCharLogin(uuid);
		TimeInfo timeInfo = JsonConvert.DeserializeObject<TimeInfo>(charRow["time"]?.ToString() ?? "{}");
		if (timeInfo != null)
		{
			timeInfo = Main.GetCurrencyTime(null, timeInfo);
		}
		string text = Convert.ToString(charRow["firstname"]);
		string text2 = Convert.ToString(charRow["lastname"]);
		string text3 = Convert.ToString(charRow["WeddingName"]);
		if (!bool.TryParse(charRow["gender"]?.ToString(), out var result))
		{
			result = false;
		}
		if (!int.TryParse(charRow["lvl"]?.ToString(), out var result2))
		{
			result2 = 0;
		}
		if (!int.TryParse(charRow["exp"]?.ToString(), out var result3))
		{
			result3 = 0;
		}
		Dictionary<int, int> dictionary = CharacterJsonCodec.DeserializeJobSkills(charRow["jobskills"]?.ToString());
		ApplyFishingJobSkills(dictionary, uuid);
		List<object> list = new List<object>();
		list.Add(offlineCharLogin);
		list.Add(num);
		list.Add(dateTime);
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "warns"));
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToDateTime(charRow, "unwarn", DateTime.MinValue));
		list.Add(timeInfo?.TodayTime);
		list.Add(timeInfo?.MonthTime);
		list.Add(timeInfo?.YearTime);
		list.Add(timeInfo?.TotalTime);
		list.Add(dictionary);
		list.Add(GetPlayerJobsNextLevelFromSkills(dictionary));
		list.Add(BuildCurrentJobLevelsInfo(dictionary, uuid));
		list.Add(text + " " + text2);
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "adminlvl") > 0);
		list.Add((text3 != null && text3.Length > 5) ? text3 : "Нет");
		list.Add(result);
		list.Add(result2);
		list.Add(result3);
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "sim"));
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "work"));
		FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid);
		if (fractionMemberData != null)
		{
			list.Add(fractionMemberData.Id);
			list.Add(NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionMemberData.Id, fractionMemberData.Rank));
		}
		else
		{
			list.Add(null);
			list.Add(null);
		}
		OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid);
		if (organizationMemberData != null)
		{
			list.Add(organizationMemberData.Id);
			list.Add(NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationMemberData.Id, organizationMemberData.Rank));
		}
		else
		{
			list.Add(null);
			list.Add(null);
		}
		list.Add(uuid);
		int num2 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "bank");
		list.Add(num2);
		list.Add(NeptuneEvo.MoneySystem.Bank.GetBalance(num2));
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt64(charRow, "money", 0L));
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToDateTime(charRow, "createdate", DateTime.MinValue));
		List<object> list2 = BuildPropertyStatsLists(uuid, num, out object legacyHouseId, out object legacyHouseType, out object legacyHouseCash, out object legacyHouseCopiesHour, out object legacyHousePaid, out object legacyMaxCars, out object legacyBizId, out object legacyBizCash, out object legacyBizCopiesHour, out object legacyBizPaid);
		list.Add(legacyHouseId);
		list.Add(legacyHouseType);
		list.Add(legacyHouseCash);
		list.Add(legacyHouseCopiesHour);
		list.Add(legacyHousePaid);
		list.Add(legacyMaxCars);
		list.Add(legacyBizId);
		list.Add(legacyBizCash);
		list.Add(legacyBizCopiesHour);
		list.Add(legacyBizPaid);
		list.Add(CharacterJsonCodec.DeserializeLicenses(charRow["licenses"]?.ToString()));
		list.Add(CharacterJsonCodec.DeserializeWanted(charRow["wanted"]?.ToString())?.Level ?? 0);
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "free_lucky_wheel_spins"));
		list.Add(NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "adminlvl"));
		list.Add(timeInfo?.TodayActiveMinutes);
		list.Add(list2[0]);
		list.Add(list2[1]);
		int num3 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "adminlvl");
		int num4 = 0;
		int num5 = 0;
		if (num3 > 0)
		{
			(int today, int week, int month, int total) dutyAggregates = NeptuneEvo.AdminDuty.Repository.GetDutyAggregates(uuid);
			int item = dutyAggregates.today;
			int item2 = dutyAggregates.total;
			num4 = item;
			num5 = item2;
		}
		list.Add(num4);
		list.Add(num5);
		return JsonConvert.SerializeObject(list);
	}

	public static void SendAdminIpadStats(ExtPlayer admin, ExtPlayer target, (int today, int week, int month, int total)? dutyAggregates = null)
	{
		try
		{
			if (!admin.IsCharacterData() || target == null || !target.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVLStored > 0 && !dutyAggregates.HasValue)
			{
				int uuid = characterData.UUID;
				int targetId = target.Value;
				int targetGeneration = target.SessionData?.SessionGeneration ?? 0;
				int generation = admin.SessionData?.SessionGeneration ?? 0;
				if (Trigger.SetPlayerDefaultTask(admin, async (ExtPlayer live, CancellationToken ct) =>
				{
					(int today, int week, int month, int total) totals;
					try
					{
						totals = await NeptuneEvo.AdminDuty.Repository.GetDutyAggregatesAsync(uuid, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation))
							{
								Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
							}
						}, "SendAdminIpadStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13945).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation) && Trigger.IsPlayerGenerationAlive(targetId, targetGeneration))
						{
							CharacterData? characterData2 = target.CharacterData;
							if (characterData2 != null && characterData2.UUID == uuid)
							{
								SendAdminIpadStats(live, target, totals);
							}
						}
					}, "SendAdminIpadStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13952).ConfigureAwait(continueOnCapturedContext: false);
				}, default, 20000, TaskQueueWorkPolicy.LatestWins, "SendAdminIpadStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 13939) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
				}
			}
			else
			{
				string text = BuildPlayerStatsJson(target, dutyAggregates.GetValueOrDefault());
				if (text != null)
				{
					ClientEvents.client_ipad_openAdminStats(admin, text);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendAdminIpadStats Exception: " + ex.ToString());
		}
	}

	public static void SendAdminIpadStatsOffline(ExtPlayer admin, DataRow charRow, int uuid)
	{
		try
		{
			if (admin.IsCharacterData())
			{
				string text = BuildOfflinePlayerStatsJson(charRow, uuid);
				if (text != null)
				{
					ClientEvents.client_ipad_openAdminStats(admin, text);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendAdminIpadStatsOffline Exception: " + ex.ToString());
		}
	}

	private static string BuildInventoryInspectHeaderJson(string displayName, int uuid)
	{
		List<object> list = new List<object>();
		for (int i = 0; i < 46; i++)
		{
			list.Add(null);
		}
		list[12] = displayName;
		list[24] = uuid;
		return JsonConvert.SerializeObject(list);
	}

	public static void SendOfflineInventoryInspect(ExtPlayer admin, int uuid, string displayName)
	{
		try
		{
			if (!admin.IsCharacterData())
			{
				return;
			}
			ClientEvents.client_accountStore_otherStatsData(admin, BuildInventoryInspectHeaderJson(displayName, uuid));
			int num = 0;
			InventoryItemData inventoryItemData = null;
			List<InventoryItemData> list = new List<InventoryItemData>();
			List<InventoryItemData> list2 = new List<InventoryItemData>();
			List<InventoryItemData> list3 = new List<InventoryItemData>();
			string text = $"char_{uuid}";
			EnsureLoaded(text);
			if (ItemsData.ContainsKey(text))
			{
				foreach (string item in ItemsData[text].Keys.ToList())
				{
					foreach (InventoryItemData item2 in ItemsData[text][item].Values.OrderBy((InventoryItemData i) => i.Index).ToList())
					{
						if (item2.ItemId != ItemId.Debug)
						{
							if (item2.ItemId == ItemId.Bag)
							{
								num = item2.SqlId;
								inventoryItemData = item2;
							}
							switch (item)
							{
							case "accessories":
								list.Add(item2);
								break;
							case "inventory":
								list2.Add(item2);
								break;
							case "fastSlots":
								list3.Add(item2);
								break;
							}
						}
					}
				}
			}
			Dictionary<string, List<InventoryItemData>> value = new Dictionary<string, List<InventoryItemData>>
			{
				{ "accessories", list },
				{ "inventory", list2 },
				{ "fastSlots", list3 }
			};
			ClientEvents.client_inventory_InitData(admin, EventJson.Of(value), false);
			if (num != 0)
			{
				Tuple<string, int> tuple = ClientEventLoadItemsData($"backpack_{num}", "backpack", 0);
				int num2 = 20;
				try
				{
					int key = inventoryItemData?.GetData()["Variation"] ?? (-1);
					bool[] array = new bool[2] { true, false };
					for (int num3 = 0; num3 < array.Length; num3++)
					{
						if (ClothesComponents.TryGetClothesMap(array[num3], ClothesComponent.Bugs, out ConcurrentDictionary<int, ClothesData> map) && map.ContainsKey(key) && map[key].MaxSlots > num2)
						{
							num2 = map[key].MaxSlots;
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"SendOfflineInventoryInspect bag slots Exception: {arg}");
				}
				if (tuple.Item2 > num2)
				{
					num2 = tuple.Item2;
				}
				ClientEvents.client_inventory_InitBackpack(admin, num2, tuple.Item1, false);
			}
			else
			{
				ClientEvents.client_inventory_InitBackpack(admin, 0, "[]", false);
			}
			ClientEvents.client_inventory_Open(admin);
		}
		catch (Exception ex)
		{
			Log.Write("SendOfflineInventoryInspect Exception: " + ex.ToString());
		}
	}

	public static void PlayerStats(ExtPlayer player, ExtPlayer? target = null, (int today, int week, int month, int total)? dutyAggregates = null)
	{
		try
		{
			if (!player.IsCharacterData() || (target != null && !target.IsCharacterData()))
			{
				return;
			}
			ExtPlayer statsPlayer = target ?? player;
			CharacterData characterData = statsPlayer.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVLStored > 0 && !dutyAggregates.HasValue)
			{
				int uuid = characterData.UUID;
				int targetId = statsPlayer.Value;
				int targetGeneration = statsPlayer.SessionData?.SessionGeneration ?? 0;
				int generation = player.SessionData?.SessionGeneration ?? 0;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					(int today, int week, int month, int total) totals;
					try
					{
						totals = await NeptuneEvo.AdminDuty.Repository.GetDutyAggregatesAsync(uuid, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation))
							{
								Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
							}
						}, "PlayerStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 14100).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation) && Trigger.IsPlayerGenerationAlive(targetId, targetGeneration))
						{
							CharacterData? characterData2 = statsPlayer.CharacterData;
							if (characterData2 != null && characterData2.UUID == uuid)
							{
								PlayerStats(live, target, totals);
							}
						}
					}, "PlayerStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 14107).ConfigureAwait(continueOnCapturedContext: false);
				}, default, 20000, TaskQueueWorkPolicy.LatestWins, "PlayerStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 14094) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
				}
				return;
			}
			string text = BuildPlayerStatsJson(statsPlayer, dutyAggregates.GetValueOrDefault());
			if (text == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && (sessionData.oldPlayerStats != text || target != null))
			{
				if (target == null)
				{
					sessionData.oldPlayerStats = text;
					ClientEvents.client_inventory_stats(player, text);
				}
				else
				{
					ClientEvents.client_accountStore_otherStatsData(player, text);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerStats Exception: " + ex.ToString());
		}
	}

	public static long GetTax(long Price, int VipLevel, double Tax = 0.05)
	{
		try
		{
			if (Price == 0L)
			{
				return 0L;
			}
			int num = ((VipLevel >= 0 && VipLevel <= 4) ? VipLevel : 0);
			List<int> list = new List<int> { 7, 14, 20, 31, 45 };
			int index = num;
			double num2 = (double)(Price / 100) * Tax * 24.0 * (double)list[index];
			if (double.IsNaN(num2) || double.IsInfinity(num2) || num2 < 5.0)
			{
				num2 = 5.0;
			}
			else if (num2 > 9.223372036854776E+18)
			{
				num2 = 9.223372036854776E+18;
			}
			return (long)Math.Round(num2);
		}
		catch (Exception ex)
		{
			Log.Write("GetTax Exception: " + ex.ToString());
			return 0L;
		}
	}

	public static void DropTaynikiItemsOnDeath(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.GetSessionData() == null)
			{
				return;
			}
			long num = DateTimeOffset.Now.ToUnixTimeSeconds();
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			if (ItemsData.ContainsKey(text))
			{
				if (ItemsData[text].ContainsKey("inventory"))
				{
					List<Tuple<string, int>> list = new List<Tuple<string, int>>();
					foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text]["inventory"])
					{
						InventoryItemData value = item.Value;
						if (value.ItemId != ItemId.Debug && value.SqlId > 0 && (!ItemsInfo.TryGetValue(value.ItemId, out ItemsInfo value2) || value2.DropOnDeath != false))
						{
							ItemDropTimestamp itemDropTimestamp = GetItemDropTimestamp(value.SqlId);
							if (itemDropTimestamp != null && num - itemDropTimestamp.Timestamp < 30)
							{
								list.Add(new Tuple<string, int>("inventory", item.Key));
							}
						}
					}
					foreach (Tuple<string, int> item2 in list)
					{
						GetItemData(player, item2.Item1, item2.Item2);
						ItemsDropToIndex(player, item2.Item1, item2.Item2);
						InventoryItemData itemData = GetItemData(player, item2.Item1, item2.Item2);
						if (itemData.SqlId > 0)
						{
							RemoveItemDropTimestamp(itemData.SqlId);
						}
					}
				}
				if (ItemsData[text].ContainsKey("fastSlots"))
				{
					List<Tuple<string, int>> list2 = new List<Tuple<string, int>>();
					foreach (KeyValuePair<int, InventoryItemData> item3 in ItemsData[text]["fastSlots"])
					{
						InventoryItemData value3 = item3.Value;
						if (value3.ItemId != ItemId.Debug && value3.SqlId > 0 && (!ItemsInfo.TryGetValue(value3.ItemId, out ItemsInfo value4) || value4.DropOnDeath != false))
						{
							ItemDropTimestamp itemDropTimestamp2 = GetItemDropTimestamp(value3.SqlId);
							if (itemDropTimestamp2 != null && num - itemDropTimestamp2.Timestamp < 30)
							{
								list2.Add(new Tuple<string, int>("fastSlots", item3.Key));
							}
						}
					}
					foreach (Tuple<string, int> item4 in list2)
					{
						ItemsDropToIndex(player, item4.Item1, item4.Item2);
						InventoryItemData itemData2 = GetItemData(player, item4.Item1, item4.Item2);
						if (itemData2.SqlId > 0)
						{
							RemoveItemDropTimestamp(itemData2.SqlId);
						}
					}
				}
			}
			InventoryItemData itemData3 = GetItemData(player, "accessories", 8);
			if (itemData3.ItemId != ItemId.Bag || itemData3.SqlId <= 0)
			{
				return;
			}
			string key = $"backpack_{itemData3.SqlId}";
			if (!ItemsData.ContainsKey(key) || !ItemsData[key].ContainsKey("backpack"))
			{
				return;
			}
			List<int> list3 = new List<int>();
			foreach (KeyValuePair<int, InventoryItemData> item5 in ItemsData[key]["backpack"])
			{
				InventoryItemData value5 = item5.Value;
				if (value5.ItemId != ItemId.Debug && value5.SqlId > 0 && (!ItemsInfo.TryGetValue(value5.ItemId, out ItemsInfo value6) || value6.DropOnDeath != false))
				{
					ItemDropTimestamp itemDropTimestamp3 = GetItemDropTimestamp(value5.SqlId);
					if (itemDropTimestamp3 != null && num - itemDropTimestamp3.Timestamp < 30)
					{
						list3.Add(item5.Key);
					}
				}
			}
			foreach (int item6 in list3)
			{
				ItemsDropToIndex(player, "backpack", item6);
				InventoryItemData itemData4 = GetItemData(player, "backpack", item6);
				if (itemData4.SqlId > 0)
				{
					RemoveItemDropTimestamp(itemData4.SqlId);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public static void DropTaynikiItemsOnDisconnect(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.GetSessionData() == null)
			{
				return;
			}
			long num = DateTimeOffset.Now.ToUnixTimeSeconds();
			string text = $"char_{characterData.UUID}";
			EnsureLoaded(text);
			Vector3 position = player.Position;
			_ = player.Dimension;
			if (ItemsData.ContainsKey(text))
			{
				if (ItemsData[text].ContainsKey("inventory"))
				{
					List<Tuple<string, int>> list = new List<Tuple<string, int>>();
					foreach (KeyValuePair<int, InventoryItemData> item in ItemsData[text]["inventory"])
					{
						InventoryItemData value = item.Value;
						if (value.ItemId != ItemId.Debug && value.SqlId > 0 && (!ItemsInfo.TryGetValue(value.ItemId, out ItemsInfo value2) || value2.DropOnLogout != false))
						{
							ItemDropTimestamp itemDropTimestamp = GetItemDropTimestamp(value.SqlId);
							if (itemDropTimestamp != null && num - itemDropTimestamp.Timestamp < 30)
							{
								list.Add(new Tuple<string, int>("inventory", item.Key));
							}
						}
					}
					foreach (Tuple<string, int> item2 in list)
					{
						InventoryItemData itemData = GetItemData(player, item2.Item1, item2.Item2);
						if (itemData.ItemId != ItemId.Debug && itemData.SqlId > 0)
						{
							ItemsInfo itemsInfo = ItemsInfo[itemData.ItemId];
							Vector3 vector = position + itemsInfo.PosOffset;
							Vector3 vector2 = player.Rotation + itemsInfo.RotOffset;
							if (TryDropSlotAt(player, item2.Item1, item2.Item2, itemData, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z))
							{
								RemoveItemDropTimestamp(itemData.SqlId);
							}
						}
					}
				}
				if (ItemsData[text].ContainsKey("fastSlots"))
				{
					List<Tuple<string, int>> list2 = new List<Tuple<string, int>>();
					foreach (KeyValuePair<int, InventoryItemData> item3 in ItemsData[text]["fastSlots"])
					{
						InventoryItemData value3 = item3.Value;
						if (value3.ItemId != ItemId.Debug && value3.SqlId > 0 && (!ItemsInfo.TryGetValue(value3.ItemId, out ItemsInfo value4) || value4.DropOnLogout != false))
						{
							ItemDropTimestamp itemDropTimestamp2 = GetItemDropTimestamp(value3.SqlId);
							if (itemDropTimestamp2 != null && num - itemDropTimestamp2.Timestamp < 30)
							{
								list2.Add(new Tuple<string, int>("fastSlots", item3.Key));
							}
						}
					}
					foreach (Tuple<string, int> item4 in list2)
					{
						InventoryItemData itemData2 = GetItemData(player, item4.Item1, item4.Item2);
						if (itemData2.ItemId != ItemId.Debug && itemData2.SqlId > 0)
						{
							ItemsInfo itemsInfo2 = ItemsInfo[itemData2.ItemId];
							Vector3 vector3 = position + itemsInfo2.PosOffset;
							Vector3 vector4 = player.Rotation + itemsInfo2.RotOffset;
							if (TryDropSlotAt(player, item4.Item1, item4.Item2, itemData2, vector3.X, vector3.Y, vector3.Z, vector4.X, vector4.Y, vector4.Z))
							{
								RemoveItemDropTimestamp(itemData2.SqlId);
							}
						}
					}
				}
			}
			InventoryItemData itemData3 = GetItemData(player, "accessories", 8);
			if (itemData3.ItemId != ItemId.Bag || itemData3.SqlId <= 0)
			{
				return;
			}
			string key = $"backpack_{itemData3.SqlId}";
			if (!ItemsData.ContainsKey(key) || !ItemsData[key].ContainsKey("backpack"))
			{
				return;
			}
			List<int> list3 = new List<int>();
			foreach (KeyValuePair<int, InventoryItemData> item5 in ItemsData[key]["backpack"])
			{
				InventoryItemData value5 = item5.Value;
				if (value5.ItemId != ItemId.Debug && value5.SqlId > 0 && (!ItemsInfo.TryGetValue(value5.ItemId, out ItemsInfo value6) || value6.DropOnLogout != false))
				{
					ItemDropTimestamp itemDropTimestamp3 = GetItemDropTimestamp(value5.SqlId);
					if (itemDropTimestamp3 != null && num - itemDropTimestamp3.Timestamp < 30)
					{
						list3.Add(item5.Key);
					}
				}
			}
			foreach (int item6 in list3)
			{
				InventoryItemData itemData4 = GetItemData(player, "backpack", item6);
				if (itemData4.ItemId != ItemId.Debug && itemData4.SqlId > 0)
				{
					ItemsInfo itemsInfo3 = ItemsInfo[itemData4.ItemId];
					Vector3 vector5 = position + itemsInfo3.PosOffset;
					Vector3 vector6 = player.Rotation + itemsInfo3.RotOffset;
					if (TryDropSlotAt(player, "backpack", item6, itemData4, vector5.X, vector5.Y, vector5.Z, vector6.X, vector6.Y, vector6.Z))
					{
						RemoveItemDropTimestamp(itemData4.SqlId);
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public static void Event_PlayerDeath(ExtPlayer player)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("dropitem"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (sessionData.InAirsoftLobby < 0 && !Airsoft.ShouldSuppressWorldDeath(player)))
			{
				DropTaynikiItemsOnDeath(player);
				DropGroundPickupItemsOnDeath(player);
				if (CheckActiveWeapDrop(player) && CheckLastActive(player))
				{
					CheckAntiSave(player);
					NeptuneEvo.Chars.WeaponAttachments.Controller.ClearAll(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_PlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void DropGroundPickupItemsOnDeath(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			int value = player.Value;
			DateTime now = DateTime.Now;
			ConcurrentDictionary<int, NeptuneEvo.Inventory.Drop.Repository.GroundPickupTimestamp> allGroundPickupTimestamps = NeptuneEvo.Inventory.Drop.Repository.GetAllGroundPickupTimestamps();
			List<int> list = new List<int>();
			foreach (KeyValuePair<int, NeptuneEvo.Inventory.Drop.Repository.GroundPickupTimestamp> item4 in allGroundPickupTimestamps)
			{
				NeptuneEvo.Inventory.Drop.Repository.GroundPickupTimestamp value2 = item4.Value;
				if (value2.PlayerId == value)
				{
					double totalSeconds = (now - value2.PickupTime).TotalSeconds;
					Tuple<string, string, int, InventoryItemData> tuple = FindItemBySqlId(player, item4.Key);
					double num = 5.0;
					if (tuple?.Item4 != null && tuple.Item4.ItemId == ItemId.CctvDamaged)
					{
						num = 300.0;
					}
					if (totalSeconds < num)
					{
						list.Add(item4.Key);
					}
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			Vector3 position = player.Position;
			Vector3 rotation = player.Rotation;
			foreach (int item5 in list)
			{
				try
				{
					Tuple<string, string, int, InventoryItemData> tuple2 = FindItemBySqlId(player, item5);
					if (tuple2 == null)
					{
						RemoveGroundPickupTimestamp(item5);
						continue;
					}
					_ = tuple2.Item1;
					string item = tuple2.Item2;
					int item2 = tuple2.Item3;
					InventoryItemData item3 = tuple2.Item4;
					if (item3.ItemId != ItemId.Debug && item3.SqlId > 0 && (!ItemsInfo.TryGetValue(item3.ItemId, out ItemsInfo value3) || value3.DropOnDeath != false))
					{
						ItemsInfo itemsInfo = ItemsInfo[item3.ItemId];
						Vector3 vector = position + itemsInfo.PosOffset;
						Vector3 vector2 = rotation + itemsInfo.RotOffset;
						if (TryDropSlotAt(player, item, item2, item3, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z))
						{
							RemoveGroundPickupTimestamp(item5);
							Log.Write($"[GroundPickup] Dropped item on death: SqlId={item5}, ItemId={item3.ItemId}, Player={player.GetName()}");
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("DropGroundPickupItemsOnDeath item drop Exception: " + ex.ToString());
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("DropGroundPickupItemsOnDeath Exception: " + ex2.ToString());
		}
	}

	public static bool CheckActiveWeapDrop(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			ItemStruct activeWeap = sessionData.ActiveWeap;
			if (activeWeap == null || activeWeap.Item == null || activeWeap.Index < 0)
			{
				return true;
			}
			if (!ItemsInfo.TryGetValue(activeWeap.Item.ItemId, out ItemsInfo value))
			{
				return true;
			}
			if (value.functionType != newItemType.Weapons && value.functionType != newItemType.MeleeWeapons)
			{
				return true;
			}
			string text = (string.IsNullOrEmpty(activeWeap.Location) ? "fastSlots" : activeWeap.Location);
			InventoryItemData itemData = GetItemData(player, text, activeWeap.Index);
			if (itemData != null && itemData.ItemId != ItemId.Debug && ItemsInfo.TryGetValue(itemData.ItemId, out ItemsInfo value2) && (value2.functionType == newItemType.Weapons || value2.functionType == newItemType.MeleeWeapons))
			{
				ItemsDropToIndex(player, text, activeWeap.Index);
			}
			else
			{
				if (activeWeap.Item.SqlId <= 0)
				{
					sessionData.ActiveWeap = new ItemStruct("", -1, null);
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
					return true;
				}
				ItemStruct itemStruct = isItem(player, "inventory", activeWeap.Item.SqlId);
				if (itemStruct == null || itemStruct.Item == null || itemStruct.Item.ItemId == ItemId.Debug)
				{
					sessionData.ActiveWeap = new ItemStruct("", -1, null);
					NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
					return true;
				}
				ItemsDropToIndex(player, itemStruct.Location, itemStruct.Index);
			}
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
			sessionData.ActiveWeap = new ItemStruct("", -1, null);
			sessionData.LastActiveWeap = 0;
			WeaponRepository.OnClearTimerWeaponUpdate(player);
			NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
		}
		catch (Exception ex)
		{
			Log.Write("CheckActiveWeapDrop Exception: " + ex.ToString());
		}
		return false;
	}

	public static bool CheckAntiSave(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			WeaponData lastActive = sessionData.LastActive;
			if (lastActive.WeaponSqlId == 0)
			{
				WeaponRepository.OnClearTimerWeaponUpdate(player);
				return true;
			}
			ItemStruct itemStruct = isItem(player, "inventory", lastActive.WeaponSqlId);
			if (itemStruct == null || itemStruct.Item == null || itemStruct.Item.ItemId == ItemId.Debug)
			{
				WeaponRepository.OnClearTimerWeaponUpdate(player);
				return true;
			}
			ItemsDropToIndex(player, itemStruct.Location, itemStruct.Index, me: false, check: true);
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
			sessionData.LastActiveWeap = 0;
			WeaponRepository.OnClearTimerWeaponUpdate(player);
		}
		catch (Exception ex)
		{
			Log.Write("CheckAntiSave Exception: " + ex.ToString());
		}
		return false;
	}

	public static bool CheckLastActive(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.LastActiveWeap == 0)
			{
				return true;
			}
			ItemStruct itemStruct = isItem(player, "inventory", sessionData.LastActiveWeap);
			if (itemStruct == null || itemStruct.Item == null || itemStruct.Item.ItemId == ItemId.Debug)
			{
				sessionData.LastActiveWeap = 0;
				return true;
			}
			ItemsDropToIndex(player, itemStruct.Location, itemStruct.Index);
			ClientEvents.removeAllWeapons(player);
			player.RemoveAllWeapons();
			sessionData.LastActiveWeap = 0;
		}
		catch (Exception ex)
		{
			Log.Write("CheckLastActive Exception: " + ex.ToString());
		}
		return false;
	}

	public static void ItemBuy(ExtPlayer player, string ArrayName, int Index, int Value)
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
		InventoryItemData itemData = GetItemData(player, ArrayName ?? "", Index);
		if (itemData.ItemId == ItemId.Debug || itemData.Price == 0 || itemData.Count < Value || isFreeSlots(player, itemData.ItemId, Value) != 0)
		{
			return;
		}
		if (Value == 0)
		{
			Value = 1;
		}
		int price = itemData.Price * Value;
		string text = null;
		if (ArrayName == "other" && sessionData.InventoryOtherLocationName != null)
		{
			text = sessionData.InventoryOtherLocationName;
		}
		if (text == null)
		{
			return;
		}
		string[] array = text?.Split('_') ?? new string[0];
		if (array.Length < 2 || !int.TryParse(array[1], out var result))
		{
			return;
		}
		result = NeptuneEvo.Inventory.Tent.Repository.GetUUIDToIndex(result);
		if (!NeptuneEvo.Inventory.Tent.Repository.TentsData.ContainsKey(result))
		{
			return;
		}
		TentData tentData = NeptuneEvo.Inventory.Tent.Repository.TentsData[result];
		ExtPlayer target = tentData.player;
		if (target == null)
		{
			return;
		}
		CharacterData characterData2 = target.GetCharacterData();
		if (characterData2 != null && UpdateData.CanIChange(player, price, errortext: true) == byte.MaxValue)
		{
			int buyerUuid = characterData.UUID;
			int sellerUuid = characterData2.UUID;
			string itemName = ItemsInfo[itemData.ItemId].Name;
			string arrayName = ArrayName ?? "";
			int slotIndex = Index;
			int value = Value;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (await PeerTransferStore.TryPeerCashTransferAsync(player, target, price, "tent", "buy").ConfigureAwait(continueOnCapturedContext: false))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						NeptuneEvo.Core.GameLog.Money($"player({buyerUuid})", $"player({sellerUuid})", price, "itemTent");
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 99999994, LangFunc.GetText(LangType.Ru, DataName.YouItemBuyed, itemName, price), ServerTime.NowMsk);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 48);
					}, "ItemBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 14703).ConfigureAwait(continueOnCapturedContext: false);
					await ItemStackAsync(player, arrayName, slotIndex, 2, value, isBuy: true).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ItemBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 14698) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void ItemStack(ExtPlayer player, string ArrayName, int Index, int Id, int Value, bool isBuy = false, int expectedSqlId = 0, float posZ = -1f)
	{
		if (IsRageMainThread())
		{
			ExtPlayer p = player;
			string arr = ArrayName;
			int idx = Index;
			int id = Id;
			int val = Value;
			bool buy = isBuy;
			int sql = expectedSqlId;
			float z = posZ;
			DeferOffMain(() => ItemStackAsync(p, arr, idx, id, val, buy, sql, z), "ItemStack");
		}
		else
		{
			ItemStackAsync(player, ArrayName, Index, Id, Value, isBuy, expectedSqlId, posZ).GetAwaiter().GetResult();
		}
	}

	public static async Task ItemStackAsync(ExtPlayer player, string ArrayName, int Index, int Id, int Value, bool isBuy = false, int expectedSqlId = 0, float posZ = -1f)
	{
		bool applyResync = true;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				applyResync = false;
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				applyResync = false;
				return;
			}
			if (sessionData.LookingStats)
			{
				applyResync = false;
				return;
			}
			InventoryItemData Item = GetItemData(player, ArrayName, Index);
			if (Item.ItemId == ItemId.Debug)
			{
				if (ArrayName == "other" && sessionData.InventoryOtherLocationName != null)
				{
					UpdatePlayerItemData(player, sessionData.InventoryOtherLocationName, "other", Index, new InventoryItemData());
				}
				return;
			}
			if (ArrayName == "trade")
			{
				if (Id == 2)
				{
					await UnreserveTradeSlotAsync(player, Index).ConfigureAwait(continueOnCapturedContext: false);
				}
				applyResync = false;
				return;
			}
			if (sessionData.ItemsTrade != null && sessionData.InventoryOtherLocationName == null && IsTradeReservableLocation(ArrayName) && Id == 2)
			{
				await TryReserveTradeSlotAsync(player, ArrayName, Index, -1).ConfigureAwait(continueOnCapturedContext: false);
				applyResync = false;
				return;
			}
			if (IsTradeReservedSql(player, Item.SqlId) || Item.Locked)
			{
				RejectReservedItem(player, ArrayName, Index);
				return;
			}
			InventoryItemData itemSnapshot = new InventoryItemData(Item.SqlId, Item.ItemId, Item.Count, Item.Data, Item.Index)
			{
				Price = Item.Price
			};
			if (ArrayName == "other" && expectedSqlId > 0)
			{
				itemSnapshot.SqlId = expectedSqlId;
			}
			string otherSourceLocationName = ((ArrayName == "other") ? sessionData.InventoryOtherLocationName : null);
			string locationName = null;
			if (ArrayName == "other" && sessionData.InventoryOtherLocationName != null)
			{
				locationName = sessionData.InventoryOtherLocationName;
			}
			else if (ArrayName != "other" && ArrayName != "backpack")
			{
				locationName = $"char_{characterData.UUID}";
			}
			else if (ArrayName == "backpack")
			{
				locationName = string.Format("backpack_{0}", GetItemData(player, "accessories", 8).SqlId);
			}
			if (locationName == null)
			{
				return;
			}
			string Location = "inventory";
			if (ArrayName == "other")
			{
				string[] array = locationName.Split('_');
				Location = ((array.Length != 0) ? array[0] : "inventory");
			}
			else if (ArrayName == "backpack")
			{
				Location = "backpack";
			}
			ItemsInfo itemInfo = ItemsInfo[Item.ItemId];
			if ((Item.ItemId == ItemId.Coal || Item.ItemId == ItemId.Gold || Item.ItemId == ItemId.Sulfur || Item.ItemId == ItemId.Emerald || Item.ItemId == ItemId.Ruby) && (locationName == "vehicle" || Location == "vehicle"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantMoveItem), 3000);
				return;
			}
			if (Value < 1 || (Id == 0 && Item.Count <= Value) || (Id != 0 && Item.Count < Value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				return;
			}
			switch (Id)
			{
			case 0:
			{
				if (ArrayName == "other")
				{
					InventoryItemData itemData2 = GetItemData(player, ArrayName, Index);
					if (IsStaleTake(itemSnapshot, itemData2, Value))
					{
						RejectStaleTakeAndRefresh(player, locationName, "other", Index, itemData2);
						return;
					}
					Item = itemData2;
				}
				(int Placed, int Remaining) add = await AddNewItemAsync(player, locationName, Location, Item.ItemId, Value, Item.Data, stack: false, GetMaxSlots(player, Location)).ConfigureAwait(continueOnCapturedContext: false);
				if (add.Placed != -1)
				{
					int num2 = Value - add.Remaining;
					if (num2 > 0)
					{
						await RemoveIndexAsync(player, ArrayName, Index, num2).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				if (add.Placed == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					return;
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccSplit, itemInfo.Name), 3000);
				RefreshWarehouseStockView(player);
				applyResync = false;
				return;
			}
			case 1:
			{
				if (DateTime.Now < sessionData.TimingsData.NextDropItem)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CooldownItemDrop), 3000);
					return;
				}
				bool inVehicle = false;
				Vector3 dropPos = new Vector3();
				await RunUseMainAsync(() =>
				{
					inVehicle = player.IsInVehicle;
					dropPos = player.Position;
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (inVehicle)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDropFromCar), 3000);
					return;
				}
				float num = posZ;
				if (num != -1f)
				{
					num = Math.Clamp(num, dropPos.Z - 2f, dropPos.Z + 2f);
				}
				bool flag = Value >= Item.Count;
				if (ArrayName == "other")
				{
					InventoryItemData itemData = GetItemData(player, ArrayName, Index);
					if (IsStaleTake(itemSnapshot, itemData, Value))
					{
						RejectStaleTakeAndRefresh(player, locationName, "other", Index, itemData);
						return;
					}
					Item = itemData;
					flag = Value >= Item.Count;
				}
				bool flag2;
				if (flag)
				{
					flag2 = await TryDropSlotAsync(player, ArrayName, Index, Item, me: false, num).ConfigureAwait(continueOnCapturedContext: false);
				}
				else
				{
					Vector3 vector = dropPos;
					if (num != -1f)
					{
						vector.Z = num + 1f;
					}
					flag2 = await NeptuneEvo.Inventory.Drop.Repository.TryDropPartialFromSlotAsync(player, locationName, Location, (short)Index, Value, vector.X, vector.Y, vector.Z).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (flag2)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccDrop, itemInfo.Name), 3000);
					RefreshWarehouseStockView(player);
					applyResync = false;
				}
				return;
			}
			}
			string text = null;
			if (ArrayName == "other" && sessionData.InventoryOtherLocationName != null)
			{
				text = sessionData.InventoryOtherLocationName;
			}
			if (text != null && text.StartsWith("vehicle_") && Item.ItemId != ItemId.Debug)
			{
				string[] array2 = text.Split('_');
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = ((array2.Length < 2 || !int.TryParse(array2[1], out var result)) ? VehicleManager.GetVehicleToNumber(text.Replace("vehicle_", "")) : VehicleManager.GetVehicleToAutoId(result));
				if (vehicleData != null && vehicleData.OwnerUuid != characterData.UUID && characterData.AdminLVL <= 9 && (!sessionData.TrunkTakeAllowed || !(DateTime.Now <= sessionData.TrunkTakeAllowedTime)))
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(vehicleData.OwnerUuid);
					if (playerByUUID != null && playerByUUID.IsCharacterData())
					{
						if (playerByUUID.GetSessionData() != null && PlayerOfferGate.TryBeginRequest(playerByUUID, "TAKE_FROM_TRUNK", player, 30))
						{
							TrunkTakeRequestData value = new TrunkTakeRequestData
							{
								RequestPlayer = player,
								LocationName = text,
								Location = "vehicle",
								SlotId = Index,
								Item = new InventoryItemData(),
								ItemLog = Item
							};
							CharacterData characterData2 = playerByUUID.GetCharacterData();
							lock (TrunkTakeRequestsLock)
							{
								if (characterData2 != null)
								{
									TrunkTakeRequests[characterData2.UUID] = value;
								}
							}
							string text2 = (ItemsInfo.ContainsKey(Item.ItemId) ? ItemsInfo[Item.ItemId].Name : "предмет");
							EventSys.SendCoolMsg(playerByUUID, "Багажник", "Запрос на взятие предмета", $"{player.GetName()} ({player.GetUUID()}) хочет взять {text2} (x{Value}) из багажника вашего автомобиля. Y/N - разрешить/отклонить", "", 30000);
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Запрос отправлен владельцу автомобиля", 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец автомобиля занят другим запросом", 3000);
						}
						return;
					}
					ExtVehicle selectedVeh = sessionData.SelectData.SelectedVeh;
					if (selectedVeh == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось определить состояние багажника", 3000);
						return;
					}
					if (!(await TryIsTrunkDoorOpenAsync(selectedVeh)))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Багажник закрыт. Невозможно взять предметы из багажника чужого автомобиля без разрешения владельца", 3000);
						return;
					}
				}
			}
			string text3 = null;
			if (ArrayName == "other" || ArrayName == "backpack")
			{
				text3 = $"char_{characterData.UUID}";
			}
			else if (sessionData.InventoryOtherLocationName != null)
			{
				text3 = sessionData.InventoryOtherLocationName;
			}
			else if (sessionData.InventoryOtherLocationName == null && isBackpackItemsData(player) != 0)
			{
				text3 = $"backpack_{isBackpackItemsData(player)}";
			}
			if (text3 == null)
			{
				return;
			}
			locationName = text3;
			string text4 = null;
			if (ArrayName == "other" || ArrayName == "backpack")
			{
				text4 = "inventory";
			}
			else if (sessionData.InventoryOtherLocationName != null)
			{
				string[] array3 = locationName.Split('_');
				text4 = ((array3.Length != 0) ? array3[0] : "inventory");
			}
			else if (sessionData.InventoryOtherLocationName == null && isBackpackItemsData(player) != 0)
			{
				text4 = "backpack";
			}
			if (text4 == null)
			{
				return;
			}
			Location = text4;
			if (locationName != null && locationName.StartsWith("Tayniki_") && ArrayName != "other")
			{
				NotifyTaynikiTakeOnly(player);
				return;
			}
			if (Location == "tent")
			{
				if (sessionData.TentIndex != -1)
				{
					sessionData.InventoryTentData = new InventoryTentData
					{
						ArrayName = ArrayName,
						Index = Index,
						Value = Value
					};
					Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.ItemSell), LangFunc.GetText(LangType.Ru, DataName.ItemSellInput), 8, "sell_tent");
				}
				return;
			}
			if ((sessionData.InventoryOtherLocationName?.StartsWith("Organization_", StringComparison.Ordinal) ?? false) || (sessionData.InventoryOtherLocationName?.StartsWith("Fraction_", StringComparison.Ordinal) ?? false))
			{
				await ItemsMoveStackAsync(player, ArrayName, Index, (ArrayName == "other") ? "inventory" : "other", -1, Value, (expectedSqlId > 0) ? expectedSqlId : itemSnapshot.SqlId).ConfigureAwait(continueOnCapturedContext: false);
				RefreshWarehouseStockView(player);
				return;
			}
			if (Location == "inventory")
			{
				int num3 = isFreeSlots(player, Item.ItemId, Value, send: false);
				if (num3 == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
					RefreshWarehouseStockView(player);
					return;
				}
				if (num3 > 0)
				{
					Value = num3;
				}
			}
			bool isFromCache = ArrayName == "other" && sessionData.InventoryOtherLocationName != null && sessionData.InventoryOtherLocationName.StartsWith("Tayniki_");
			int itemPrice = Item.Price;
			Item.Price = 0;
			int num4 = GetMaxSlots(player, Location);
			if (sessionData.InventoryOtherMaxSlots > num4 && sessionData.InventoryOtherLocationName != null && locationName == sessionData.InventoryOtherLocationName)
			{
				num4 = sessionData.InventoryOtherMaxSlots;
			}
			int moveOutcome = 0;
			int addedSlotId = -1;
			int newItemSlotId = -1;
			int moveValue = Value;
			if (ArrayName == "other" && !string.IsNullOrEmpty(otherSourceLocationName))
			{
				InventoryItemData itemData3 = GetItemData(player, ArrayName, Index);
				if (IsStaleTake(itemSnapshot, itemData3, moveValue))
				{
					RejectStaleTakeAndRefresh(player, otherSourceLocationName, "other", Index, itemData3);
					moveOutcome = -3;
				}
				Item = itemData3;
				Item.Price = 0;
				if (moveValue > Item.Count)
				{
					moveValue = Item.Count;
				}
				if (moveValue < 1)
				{
					RejectStaleTakeAndRefresh(player, otherSourceLocationName, "other", Index, itemData3);
					moveOutcome = -3;
				}
			}
			if (moveOutcome != -3 && moveValue == Item.Count)
			{
				int num5;
				addedSlotId = (num5 = AddItem(player, locationName, Location, Item, num4));
				if (num5 < 0)
				{
					if (addedSlotId == -2)
					{
						ClearSlotAfterSqlMove(player, ArrayName, Index);
					}
					moveOutcome = -1;
				}
				else
				{
					if (Item.Count > 0)
					{
						if (Item.SqlId <= 0)
						{
							moveOutcome = -1;
						}
						else
						{
							Item.Index = Index;
							Item.Price = itemPrice;
							await SetItemDataAsync(player, ArrayName, Index, Item, send: true).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					else
					{
						ClearSlotAfterSqlMove(player, ArrayName, Index);
					}
					if (moveOutcome != -1)
					{
						moveOutcome = 1;
					}
				}
			}
			else if (moveOutcome != -3)
			{
				(int, int) tuple = await AddNewItemAsync(player, locationName, Location, Item.ItemId, moveValue, Item.Data, stack: true, num4).ConfigureAwait(continueOnCapturedContext: false);
				(newItemSlotId, _) = tuple;
				if (newItemSlotId == -1)
				{
					moveOutcome = -1;
				}
				else
				{
					int num6 = moveValue - tuple.Item2;
					if (num6 > 0)
					{
						await RemoveIndexAsync(player, ArrayName, Index, num6).ConfigureAwait(continueOnCapturedContext: false);
					}
					moveOutcome = 2;
				}
			}
			switch (moveOutcome)
			{
			case -3:
				RefreshWarehouseStockView(player);
				return;
			case -1:
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				RefreshWarehouseStockView(player);
				return;
			}
			Value = moveValue;
			if (moveOutcome == 1)
			{
				if (isFromCache && Location == "inventory" && addedSlotId >= 0)
				{
					int stampPlayerId = player.Value;
					int stampGeneration = sessionData.SessionGeneration;
					string stampLocation = Location;
					int stampSlotId = addedSlotId;
					Timers.StartOnce(100, () =>
					{
						if (Trigger.TryGetPlayerGeneration(stampPlayerId, stampGeneration, out ExtPlayer player2))
						{
							InventoryItemData itemData4 = GetItemData(player2, stampLocation, stampSlotId);
							if (itemData4.SqlId > 0)
							{
								long timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
								SaveItemDropTimestamp(itemData4.SqlId, timestamp);
							}
						}
					}, isnapitask: true, "ItemStackAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15137);
				}
				if (isBuy)
				{
					EventSys.SendCoolMsg(player, "Рынок", "Покупка предмета", LangFunc.GetText(LangType.Ru, DataName.YouBuy, itemInfo.Name, itemPrice), "", 5000);
				}
				else if (ArrayName != "other" && ArrayName != "backpack" && ArrayName != "trade")
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouSuccGive, itemInfo.Name), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItem, itemInfo.Name), 3000);
				}
				RefreshWarehouseStockView(player);
				applyResync = false;
				return;
			}
			if (isFromCache && Location == "inventory" && newItemSlotId >= 0)
			{
				int stampPlayerId2 = player.Value;
				int stampGeneration2 = sessionData.SessionGeneration;
				string stampLocation2 = Location;
				int stampSlotId2 = newItemSlotId;
				Timers.StartOnce(100, () =>
				{
					if (Trigger.TryGetPlayerGeneration(stampPlayerId2, stampGeneration2, out ExtPlayer player2))
					{
						InventoryItemData itemData4 = GetItemData(player2, stampLocation2, stampSlotId2);
						if (itemData4.SqlId > 0)
						{
							long timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
							SaveItemDropTimestamp(itemData4.SqlId, timestamp);
						}
					}
				}, isnapitask: true, "ItemStackAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15163);
			}
			if (isBuy)
			{
				EventSys.SendCoolMsg(player, "Рынок", "Покупка предмета", LangFunc.GetText(LangType.Ru, DataName.YouBuy, itemInfo.Name, itemPrice), "", 5000);
			}
			else if (ArrayName != "other" && ArrayName != "backpack" && ArrayName != "trade")
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouSuccGive, itemInfo.Name), 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetItem, itemInfo.Name), 3000);
			}
			if (ArrayName == "other" && sessionData.InventoryOtherLocationName != null && sessionData.InventoryOtherLocationName.StartsWith("vehicle_") && sessionData.TrunkTakeAllowed && DateTime.Now <= sessionData.TrunkTakeAllowedTime)
			{
				sessionData.TrunkTakeAllowed = false;
				sessionData.TrunkTakeAllowedTime = DateTime.MinValue;
			}
			RefreshWarehouseStockView(player);
			applyResync = false;
		}
		catch (Exception ex)
		{
			Log.Write("ItemStack Exception: " + ex.ToString());
			applyResync = true;
		}
		finally
		{
			if (applyResync)
			{
				ResyncOpenInventoryUi(player);
			}
		}
	}

	public static async Task ItemsToputAsync(ExtPlayer player, string ArrayName, int Index)
	{
		try
		{
			InventoryItemData captured = await Trigger.RunOnMainThreadAsync(() => GetItemData(player, ArrayName ?? "", Index), "ItemsToputAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15204).ConfigureAwait(continueOnCapturedContext: false);
			if (captured.ItemId == ItemId.StationaryShield)
			{
				await Trigger.RunOnMainThreadAsync(() => StationaryShieldService.TryUseAsync(player, ArrayName, Index, captured), "ItemsToputAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15207).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (player.IsCharacterData())
				{
					InventoryItemData itemData = GetItemData(player, ArrayName ?? "", Index);
					if (itemData.ItemId != ItemId.Debug)
					{
						ItemsInfo itemsInfo = ItemsInfo[itemData.ItemId];
						ClientEvents.client_inventory_objecteditor(player, (int)itemsInfo.Model, ArrayName, Index);
					}
				}
			}, "ItemsToputAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15210).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("ItemsToputAsync Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.sapper.bet")]
	public static void SappeGame(ExtPlayer player, int amount)
	{
		if (!InboundArgs.server_sapper_betArgs.TryParse(new object[1] { amount }, out var dto, out var _))
		{
			ClientEvents.client_sapper_close(player, false);
			return;
		}
		amount = dto.A0;
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				ClientEvents.client_sapper_close(player, false);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				ClientEvents.client_sapper_close(player, false);
				return;
			}
			if (sessionData.SapperGameState != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Завершите текущую игру", 3000);
				return;
			}
			if (amount < 10 || amount > 5000)
			{
				ClientEvents.client_sapper_close(player, false);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ставка", 3000);
				return;
			}
			if (accountData.TraceCoins < amount)
			{
				ClientEvents.client_sapper_close(player, false);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
				return;
			}
			if (sessionData.SapperBetPending)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Слишком часто, подождите", 2000);
				return;
			}
			sessionData.SapperBetPending = true;
			int betAmount = amount;
			int playerId = player.Value;
			int uuid = player.GetUUID();
			int gen = sessionData.SessionGeneration;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool debited = await NeptuneEvo.Minigames.Repository.MinigamesDebitTraceCoinsAsync(player, betAmount, "Мини-игра «Сапёр»").ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer player2))
					{
						if (debited)
						{
							NeptuneEvo.Minigames.Repository.MinigamesCreditTraceCoinsAsync(uuid, betAmount, "Мини-игра «Сапёр» (откат)");
						}
					}
					else
					{
						SessionData sessionData3 = player2.GetSessionData();
						if (sessionData3 == null)
						{
							if (debited)
							{
								NeptuneEvo.Minigames.Repository.MinigamesCreditTraceCoinsAsync(player2.GetUUID(), betAmount, "Мини-игра «Сапёр» (откат)");
							}
						}
						else
						{
							sessionData3.SapperBetPending = false;
							if (!debited)
							{
								ClientEvents.client_sapper_close(player2, false);
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка списания ставки", 3000);
							}
							else if (sessionData3.SapperGameState != null)
							{
								NeptuneEvo.Minigames.Repository.MinigamesCreditTraceCoinsAsync(player2.GetUUID(), betAmount, "Мини-игра «Сапёр» (откат)");
								ClientEvents.client_sapper_close(player2, false);
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Завершите текущую игру", 3000);
							}
							else
							{
								sessionData3.SapperGameState = new SapperGameState
								{
									BetAmount = betAmount,
									CurrentStep = 0,
									Field = GenerateServerField(),
									ValidMoves = new List<int>()
								};
								ClientEvents.client_sapper_start(player2, betAmount);
							}
						}
					}
				}, "SappeGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15298).ConfigureAwait(continueOnCapturedContext: false);
			}, playerId, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "SappeGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Repository.cs", 15293) != TaskQueueAdmitResult.Accepted)
			{
				sessionData.SapperBetPending = false;
				ClientEvents.client_sapper_close(player, false);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2 != null)
			{
				sessionData2.SapperBetPending = false;
			}
			ClientEvents.client_sapper_close(player, false);
			Log.Write($"SappeGame Exception: {arg}");
		}
	}

	private static List<List<int>> GenerateServerField()
	{
		List<List<int>> list = new List<List<int>>();
		byte[] array = new byte[4];
		for (int i = 0; i < 7; i++)
		{
			List<int> list2 = Enumerable.Repeat(0, 5).ToList();
			_secureRandom.GetBytes(array);
			int index = (int)(BitConverter.ToUInt32(array, 0) % 5);
			list2[index] = 1;
			list.Add(list2);
		}
		return list;
	}

	[CustomEvent("server.sapper.move")]
	public static void SappeMove(ExtPlayer player, int row, int cell)
	{
		if (!InboundArgs.server_sapper_moveArgs.TryParse(new object[2] { row, cell }, out var dto, out var _))
		{
			return;
		}
		row = dto.A0;
		cell = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.SapperGameState == null)
			{
				return;
			}
			SapperGameState sapperGameState = sessionData.SapperGameState;
			if (row < 0 || row >= 7 || row != sapperGameState.CurrentStep || cell < 0 || cell >= 5 || sapperGameState.ValidMoves.Contains(row))
			{
				return;
			}
			sapperGameState.ValidMoves.Add(row);
			if (sapperGameState.Field != null && sapperGameState.Field[row] != null && sapperGameState.Field[row][cell] == 1)
			{
				List<ClientsapperResultA3Item> list = new List<ClientsapperResultA3Item>();
				for (int i = 0; i < 7; i++)
				{
					for (int j = 0; j < 5; j++)
					{
						if (sapperGameState.Field != null && sapperGameState.Field[i] != null && sapperGameState.Field[i][j] == 1)
						{
							list.Add(new ClientsapperResultA3Item
							{
								row = i,
								cell = j
							});
						}
					}
				}
				ClientEvents.client_sapper_result(player, false, row, cell, EventJson.Of(list));
				SappeEndInternal(player, isWin: false);
			}
			else
			{
				sapperGameState.CurrentStep++;
				if (sapperGameState.CurrentStep >= 7)
				{
					ClientEvents.client_sapper_result(player, true, row, cell);
					SappeEndInternal(player, isWin: true);
				}
				else
				{
					ClientEvents.client_sapper_next(player, row, cell, sapperGameState.CurrentStep);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SappeMove Exception: {arg}");
		}
	}

	[CustomEvent("server.sapper.end")]
	public static void SappeEnd(ExtPlayer player)
	{
		try
		{
			SappeEndInternal(player, isWin: true);
		}
		catch (Exception arg)
		{
			Log.Write($"SappeEnd Exception: {arg}");
		}
	}

	private static void SappeEndInternal(ExtPlayer player, bool isWin)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			SapperGameState sapperGameState = sessionData.SapperGameState;
			if (sapperGameState != null)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 3);
				int num = 0;
				int count = sapperGameState.ValidMoves.Count;
				if (isWin && count > 0 && count <= 7 && count >= 1 && count <= SappeCoef.Count)
				{
					num = (int)((float)sapperGameState.BetAmount * SappeCoef[count - 1]);
					int uUID = player.GetUUID();
					string text = LangFunc.GetText(LangType.Ru, DataName.SapperGameWin);
					NeptuneEvo.Minigames.Repository.MinigamesCreditTraceCoinsAsync(uUID, num, text);
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.SappWin, num), ServerTime.NowMsk);
				}
				sessionData.SapperGameState = null;
				ClientEvents.client_sapper_close(player, !isWin);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SappeEndInternal Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (player.GetSessionData()?.SapperGameState != null)
			{
				SappeEndInternal(player, isWin: false);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void Sappe_PlayerDisconnected(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			sessionData.SapperBetPending = false;
			if (sessionData.SapperGameState != null)
			{
				int betAmount = sessionData.SapperGameState.BetAmount;
				int uUID = player.GetUUID();
				sessionData.SapperGameState = null;
				if (betAmount > 0)
				{
					NeptuneEvo.Minigames.Repository.MinigamesCreditTraceCoinsAsync(uUID, betAmount, LangFunc.GetText(LangType.Ru, DataName.SapperGameGetBack));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Sappe_PlayerDisconnected Exception: {arg}");
		}
	}
}
