using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Common;
using LinqToDB.Data;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Atms;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.Core.FakeCars;
using NeptuneEvo.Core.Identity;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Events.SpawnedProps;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Fractions.EternalFactions.Arrest;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Identity;
using NeptuneEvo.Inventory;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Fishing;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.PedSystem.Pet.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Connect;
using NeptuneEvo.Players.Disconnect;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Needs;
using NeptuneEvo.Players.Phone.Forbes;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Messages.Models;
using NeptuneEvo.Players.Phone.Settings;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Players.Phone.Tinder;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.Quests;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.World.Creator;
using NeptuneEvo.World.Weather;
using Newtonsoft.Json.Linq;
using RAGE;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo;

public class Main : Script
{
	public class BlipData
	{
		public int id { get; set; }

		public string? name { get; set; }

		public Vector3 position { get; set; }

		public int color { get; set; }

		public bool shortRange { get; set; }

		public float scale { get; set; }

		public BlipData(int id1, string name1, Vector3 position1, int color1, bool shortRange1, float scale1 = 1f)
		{
			id = id1;
			name = name1;
			position = position1;
			color = color1;
			shortRange = shortRange1;
			scale = scale1;
		}
	}

	public class BonusCodesData
	{
		public ulong UsedTimes { get; set; }

		public ulong UsedLimit { get; set; }

		public string? RewardMessage { get; set; }

		public uint RewardMoney { get; set; }

		public byte RewardExp { get; set; }

		public byte RewardVipLvl { get; set; }

		public ushort RewardVipDays { get; set; }

		public BonusCodesData(ulong used, ulong limit, string msg, byte exp, uint money, byte vip, ushort days)
		{
			UsedTimes = used;
			UsedLimit = limit;
			RewardMessage = msg;
			RewardExp = exp;
			RewardMoney = money;
			RewardVipLvl = vip;
			RewardVipDays = days;
		}
	}

	public class PromoCodesData
	{
		public uint CreatorUUID { get; set; }

		public ulong UsedTimes { get; set; }

		public ulong RewardReceived { get; set; }

		public ulong RewardLimit { get; set; }

		public string? RewardMessage { get; set; }

		public uint RewardMoney { get; set; }

		public byte RewardVipLvl { get; set; }

		public ushort RewardVipDays { get; set; }

		public double DonatePercent { get; set; }

		public double DonatePercentTC { get; set; }

		public double DonatePercentRubles { get; set; }

		public long DonateAccountId { get; set; }

		public ulong DonateReceivedByStreamer { get; set; }

		public PromoCodesData(uint uuid, ulong used, ulong received, ulong limit, string msg, uint money, byte vip, ushort days, double donate, long donateAccountId, ulong donate2)
		{
			CreatorUUID = uuid;
			UsedTimes = used;
			RewardReceived = received;
			RewardLimit = limit;
			RewardMessage = msg;
			RewardMoney = money;
			RewardVipLvl = vip;
			RewardVipDays = days;
			DonatePercent = donate;
			DonatePercentTC = 0.0;
			DonatePercentRubles = 0.0;
			DonateAccountId = donateAccountId;
			DonateReceivedByStreamer = donate2;
		}

		public PromoCodesData(uint uuid, ulong used, ulong received, ulong limit, string msg, uint money, byte vip, ushort days, double donate, long donateAccountId, ulong donate2, double donateTC, double donateRubles)
		{
			CreatorUUID = uuid;
			UsedTimes = used;
			RewardReceived = received;
			RewardLimit = limit;
			RewardMessage = msg;
			RewardMoney = money;
			RewardVipLvl = vip;
			RewardVipDays = days;
			DonatePercent = donate;
			DonatePercentTC = donateTC;
			DonatePercentRubles = donateRubles;
			DonateAccountId = donateAccountId;
			DonateReceivedByStreamer = donate2;
		}
	}

	public static ServerSettings ServerSettings = new ServerSettings();

	public static TclSettings TclSettings = new TclSettings();

	public static PlayersOnlineSettings PlayersOnlineSettings = new PlayersOnlineSettings();

	public static byte ServerNumber = ServerSettings.ServerId;

	public static MoneySettings MoneySettings = new MoneySettings();

	public static PremiumSettings PremiumSettings = new PremiumSettings();

	public static DonationsSettings DonateSettings = new DonationsSettings();

	public static PricesSettings PricesSettings = new PricesSettings();

	private static int _lastBroadcastOnlineCount = -1;

	private static int _onlineCountBroadcastPending;

	private static int _onlineCountBroadcastDirty;

	private static readonly HttpClient OnlineStatusHttpClient = TraceHttp.CreateTelemetryClient();

	private static int _onlineStatusInFlight;

	private static long _onlineStatusNextAllowedTick;

	private static int _onlineStatusFailStreak;

	private static int _onlineStatusWasFailing;

	public static bool AutoRestart = true;

	public static ConcurrentDictionary<string, byte> TodayUniqueHWIDs = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	public static int PlayersAtOnce;

	public static bool LazyIdentityPreload = true;

	public static List<ExtPlayer> Characters = new List<ExtPlayer>();

	internal static readonly object CharactersLock = new object();

	private static List<ExtPlayer>? _periodicCharacters;

	private static long _periodicCharactersAt;

	private static int _periodicCharactersGen;

	private const int PeriodicCharactersRefreshMs = 250;

	private static List<ExtPlayer>? _periodicPoolPlayers;

	private static long _periodicPoolPlayersAt;

	private static int _periodicPoolPlayersGen;

	public static ConcurrentDictionary<int, ExtPlayer> PlayerIdToEntity = new ConcurrentDictionary<int, ExtPlayer>();

	public static ConcurrentDictionary<int, int> PlayerUUIDToPlayerId = new ConcurrentDictionary<int, int>();

	public static DateTime NextFixcarPlane = DateTime.Now;

	public static DateTime NextFixcarVeh = DateTime.Now;

	public static DateTime NextFixcarPoliceVeh = DateTime.Now;

	public static DateTime NextFixcarSheriffVeh = DateTime.Now;

	public static DateTime NextFixcarFIBVeh = DateTime.Now;

	public static Dictionary<int, DateTime> NextCarRespawn = new Dictionary<int, DateTime>
	{
		{
			0,
			DateTime.Now
		},
		{
			1,
			DateTime.Now
		},
		{
			2,
			DateTime.Now
		},
		{
			3,
			DateTime.Now
		},
		{
			4,
			DateTime.Now
		},
		{
			5,
			DateTime.Now
		},
		{
			6,
			DateTime.Now
		},
		{
			7,
			DateTime.Now
		},
		{
			8,
			DateTime.Now
		},
		{
			9,
			DateTime.Now
		},
		{
			10,
			DateTime.Now
		},
		{
			11,
			DateTime.Now
		},
		{
			12,
			DateTime.Now
		},
		{
			13,
			DateTime.Now
		},
		{
			14,
			DateTime.Now
		},
		{
			15,
			DateTime.Now
		},
		{
			16,
			DateTime.Now
		},
		{
			17,
			DateTime.Now
		},
		{
			18,
			DateTime.Now
		}
	};

	public static List<int> Media = new List<int>();

	public static ConcurrentDictionary<string, List<int>> Usernames = new ConcurrentDictionary<string, List<int>>();

	public static List<ExtPlayer> PlayersOnLogin = new List<ExtPlayer>();

	public static ConcurrentDictionary<string, string> LoginToEmail = new ConcurrentDictionary<string, string>();

	public static readonly string[] LicWords = new string[10] { "A", "B", "C", "V", "LV", "LS", "G", "MED", "PM", "MB" };

	public static ConcurrentDictionary<string, BonusCodesData> BonusCodes = new ConcurrentDictionary<string, BonusCodesData>();

	public static ConcurrentDictionary<string, PromoCodesData> PromoCodes = new ConcurrentDictionary<string, PromoCodesData>();

	public static List<ExtPlayer> AllAdminsOnline = new List<ExtPlayer>();

	internal static readonly object AllAdminsOnlineLock = new object();

	public static List<string> MediaSocials = new List<string>();

	public static readonly nLog Log = new nLog("Main");

	private static bool DeferredCoreInitialized;

	private static int DeferredCoreStep;

	private static Task? DeferredInitItemsTask;

	private static Task? DeferredPreStartCleanupTask;

	private static bool DeferredRuntimeInitialized;

	private static bool DeferredWorldInitialized;

	private static bool DeferredWorldBootStarted;

	private static long DeferredWorldBootDeadline;

	private static int DeferredWorldBootStep;

	private static DataTable? WorldBootFractionRows;

	private static DataTable? WorldBootFracMemberRows;

	private static List<Configs.FractionVehicleBootRow>? WorldBootFractionVehicleRows;

	private static DataTable? WorldBootFractionRankRows;

	private static DataTable? WorldBootFractionAccessRows;

	private static List<NeptuneEvo.Organizations.Manager.OrganizationBootRow>? WorldBootOrgRows;

	private static List<NeptuneEvo.Organizations.Manager.OrgVehicleBootRow>? WorldBootOrgVehicleRows;

	private static DataTable? WorldBootOrgMemberRows;

	private static bool DeferredFlushInitialized;

	private static bool DeferredFlushEntered;

	private static int DeferredFlushStep;

	private static bool DeferredResourcesStarted;

	private static Task? FlushPendingTask;

	private static Action? FlushPendingAfter;

	private const int OrphanItemsCleanupBatchSize = 10000;

	private const int AnticheatIntervalMs = 500;

	private const int AnticheatBudgetMs = 40;

	private static int _anticheatBusy;

	private static int _anticheatPending;

	private static List<ExtPlayer>? _anticheatPlayers;

	private static int _anticheatCursor;

	private static long _anticheatStarted;

	private static long _anticheatQueueDelayMs;

	private static bool _anticheatCycleOpen;

	private static bool IsStartGameMode;

	private static bool NapiGameplayTimersStarted;

	private static readonly TimeSpan StaleFreezeReportMaxAge = TimeSpan.FromHours(12.0);

	private static long _lastMainFreezeAlertTick;

	public static DateTime ServerDateTime = ServerTime.NowMsk;

	public static string Codename { get; } = "Trace Project";

	public static string Full { get; } = Codename ?? "";

	public static DateTime StartDate { get; } = DateTime.Now;

	public static DateTime CompileDate { get; } = new FileInfo(Assembly.GetExecutingAssembly().Location ?? ".").LastWriteTime;

	public static string BuildIdentity { get; } = $"build evoMvid={typeof(Main).Module.ModuleVersionId:N} sdkMvid={typeof(MainThreadDispatcher).Module.ModuleVersionId:N} dllWriteUtc={CompileDate.ToUniversalTime():O}";

	public static int WeekInfo { get; set; } = CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(ServerTime.NowMsk, CalendarWeekRule.FirstDay, DayOfWeek.Monday);

	public static float BusinessMinPrice
	{
		get
		{
			return EconomyConfig.BusinessMinPrice;
		}
		set
		{
			EconomyConfig.BusinessMinPrice = value;
		}
	}

	public static float BusinessMaxPrice
	{
		get
		{
			return EconomyConfig.BusinessMaxPrice;
		}
		set
		{
			EconomyConfig.BusinessMaxPrice = value;
		}
	}

	public static int DrugsPrice
	{
		get
		{
			return EconomyConfig.DrugsPrice;
		}
		set
		{
			EconomyConfig.DrugsPrice = value;
		}
	}

	public static int[] BuswaysPayments
	{
		get
		{
			return EconomyConfig.BuswaysPayments;
		}
		set
		{
			EconomyConfig.BuswaysPayments = value;
		}
	}

	public static int CollectorPayment
	{
		get
		{
			return EconomyConfig.CollectorPayment;
		}
		set
		{
			EconomyConfig.CollectorPayment = value;
		}
	}

	public static int ShaxtaPayment
	{
		get
		{
			return EconomyConfig.ShaxtaPayment;
		}
		set
		{
			EconomyConfig.ShaxtaPayment = value;
		}
	}

	public static int PostalPayment
	{
		get
		{
			return EconomyConfig.PostalPayment;
		}
		set
		{
			EconomyConfig.PostalPayment = value;
		}
	}

	public static int LawnmowerPayment
	{
		get
		{
			return EconomyConfig.LawnmowerPayment;
		}
		set
		{
			EconomyConfig.LawnmowerPayment = value;
		}
	}

	public static int GangCarDelivery
	{
		get
		{
			return EconomyConfig.GangCarDelivery;
		}
		set
		{
			EconomyConfig.GangCarDelivery = value;
		}
	}

	public static int MafAntiCheatarDelivery
	{
		get
		{
			return EconomyConfig.MafAntiCheatarDelivery;
		}
		set
		{
			EconomyConfig.MafAntiCheatarDelivery = value;
		}
	}

	public static int PoliceAward
	{
		get
		{
			return EconomyConfig.PoliceAward;
		}
		set
		{
			EconomyConfig.PoliceAward = value;
		}
	}

	public static int MinGunLic
	{
		get
		{
			return EconomyConfig.MinGunLic;
		}
		set
		{
			EconomyConfig.MinGunLic = value;
		}
	}

	public static int MaxGunLic
	{
		get
		{
			return EconomyConfig.MaxGunLic;
		}
		set
		{
			EconomyConfig.MaxGunLic = value;
		}
	}

	public static int MinPMLic
	{
		get
		{
			return EconomyConfig.MinPMLic;
		}
		set
		{
			EconomyConfig.MinPMLic = value;
		}
	}

	public static int MaxPMLic
	{
		get
		{
			return EconomyConfig.MaxPMLic;
		}
		set
		{
			EconomyConfig.MaxPMLic = value;
		}
	}

	public static int TicketLimit
	{
		get
		{
			return EconomyConfig.TicketLimit;
		}
		set
		{
			EconomyConfig.TicketLimit = value;
		}
	}

	public static int MinHealLimit
	{
		get
		{
			return EconomyConfig.MinHealLimit;
		}
		set
		{
			EconomyConfig.MinHealLimit = value;
		}
	}

	public static int MaxHealLimit
	{
		get
		{
			return EconomyConfig.MaxHealLimit;
		}
		set
		{
			EconomyConfig.MaxHealLimit = value;
		}
	}

	public static int CaptureWin
	{
		get
		{
			return EconomyConfig.CaptureWin;
		}
		set
		{
			EconomyConfig.CaptureWin = value;
		}
	}

	public static int BizwarWin
	{
		get
		{
			return EconomyConfig.BizwarWin;
		}
		set
		{
			EconomyConfig.BizwarWin = value;
		}
	}

	public static int MafiaForBiz
	{
		get
		{
			return EconomyConfig.MafiaForBiz;
		}
		set
		{
			EconomyConfig.MafiaForBiz = value;
		}
	}

	public static int GangForPoint
	{
		get
		{
			return EconomyConfig.GangForPoint;
		}
		set
		{
			EconomyConfig.GangForPoint = value;
		}
	}

	public static int[] LicPrices
	{
		get
		{
			return EconomyConfig.LicPrices;
		}
		set
		{
			EconomyConfig.LicPrices = value;
		}
	}

	public static int HotelRent
	{
		get
		{
			return EconomyConfig.HotelRent;
		}
		set
		{
			EconomyConfig.HotelRent = value;
		}
	}

	public static int SMSCost
	{
		get
		{
			return EconomyConfig.SMSCost;
		}
		set
		{
			EconomyConfig.SMSCost = value;
		}
	}

	public static int AdSymbCost
	{
		get
		{
			return EconomyConfig.AdSymbCost;
		}
		set
		{
			EconomyConfig.AdSymbCost = value;
		}
	}

	public static int EvacCar
	{
		get
		{
			return EconomyConfig.EvacCar;
		}
		set
		{
			EconomyConfig.EvacCar = value;
		}
	}

	public static float AdEditorCost
	{
		get
		{
			return EconomyConfig.AdEditorCost;
		}
		set
		{
			EconomyConfig.AdEditorCost = value;
		}
	}

	public static int MinDice
	{
		get
		{
			return EconomyConfig.MinDice;
		}
		set
		{
			EconomyConfig.MinDice = value;
		}
	}

	public static int MaxDice
	{
		get
		{
			return EconomyConfig.MaxDice;
		}
		set
		{
			EconomyConfig.MaxDice = value;
		}
	}

	public static int BlackMarketDrill
	{
		get
		{
			return EconomyConfig.BlackMarketDrill;
		}
		set
		{
			EconomyConfig.BlackMarketDrill = value;
		}
	}

	public static int BlackMarketLockPick
	{
		get
		{
			return EconomyConfig.BlackMarketLockPick;
		}
		set
		{
			EconomyConfig.BlackMarketLockPick = value;
		}
	}

	public static int BlackMarketArmyLockPick
	{
		get
		{
			return EconomyConfig.BlackMarketArmyLockPick;
		}
		set
		{
			EconomyConfig.BlackMarketArmyLockPick = value;
		}
	}

	public static int BlackMarketCuffs
	{
		get
		{
			return EconomyConfig.BlackMarketCuffs;
		}
		set
		{
			EconomyConfig.BlackMarketCuffs = value;
		}
	}

	public static int BlackMarketPocket
	{
		get
		{
			return EconomyConfig.BlackMarketPocket;
		}
		set
		{
			EconomyConfig.BlackMarketPocket = value;
		}
	}

	public static int BlackMarketWanted
	{
		get
		{
			return EconomyConfig.BlackMarketWanted;
		}
		set
		{
			EconomyConfig.BlackMarketWanted = value;
		}
	}

	public static int BusPay
	{
		get
		{
			return EconomyConfig.BusPay;
		}
		set
		{
			EconomyConfig.BusPay = value;
		}
	}

	public static int BlackMarketUnCuff
	{
		get
		{
			return EconomyConfig.BlackMarketUnCuff;
		}
		set
		{
			EconomyConfig.BlackMarketUnCuff = value;
		}
	}

	public static int BlackMarketGunLic
	{
		get
		{
			return EconomyConfig.BlackMarketGunLic;
		}
		set
		{
			EconomyConfig.BlackMarketGunLic = value;
		}
	}

	public static int BlackMarketMedCard
	{
		get
		{
			return EconomyConfig.BlackMarketMedCard;
		}
		set
		{
			EconomyConfig.BlackMarketMedCard = value;
		}
	}

	public static int BlackQrFake
	{
		get
		{
			return EconomyConfig.BlackQrFake;
		}
		set
		{
			EconomyConfig.BlackQrFake = value;
		}
	}

	public static int BlackMarketCctvTools
	{
		get
		{
			return EconomyConfig.BlackMarketCctvTools;
		}
		set
		{
			EconomyConfig.BlackMarketCctvTools = value;
		}
	}

	public static int BlackMarketCctvDamaged
	{
		get
		{
			return EconomyConfig.BlackMarketCctvDamaged;
		}
		set
		{
			EconomyConfig.BlackMarketCctvDamaged = value;
		}
	}

	public static int UuidCount => UuidRegistry.Count;

	public static ConcurrentDictionary<string, int> RefCodes
	{
		get
		{
			return IdentityLookup.RefCodes;
		}
		set
		{
			IdentityLookup.RefCodes.Clear();
			foreach (KeyValuePair<string, int> item in value)
			{
				IdentityLookup.RefCodes[item.Key] = item.Value;
			}
		}
	}

	public static ConcurrentDictionary<int, string> PlayerNames
	{
		get
		{
			return IdentityLookup.PlayerNames;
		}
		set
		{
			IdentityLookup.PlayerNames.Clear();
			foreach (KeyValuePair<int, string> item in value)
			{
				IdentityLookup.PlayerNames[item.Key] = item.Value;
			}
		}
	}

	public static ConcurrentDictionary<int, int> PlayerBankAccs
	{
		get
		{
			return IdentityLookup.PlayerBankAccs;
		}
		set
		{
			IdentityLookup.PlayerBankAccs.Clear();
			foreach (KeyValuePair<int, int> item in value)
			{
				IdentityLookup.PlayerBankAccs[item.Key] = item.Value;
			}
		}
	}

	public static ConcurrentDictionary<int, int> BankIdToUuid
	{
		get
		{
			return IdentityLookup.BankIdToUuid;
		}
		set
		{
			IdentityLookup.BankIdToUuid.Clear();
			foreach (KeyValuePair<int, int> item in value)
			{
				IdentityLookup.BankIdToUuid[item.Key] = item.Value;
			}
		}
	}

	public static ConcurrentDictionary<string, int> PlayerUUIDs
	{
		get
		{
			return IdentityLookup.PlayerUUIDs;
		}
		set
		{
			IdentityLookup.PlayerUUIDs.Clear();
			foreach (KeyValuePair<string, int> item in value)
			{
				IdentityLookup.PlayerUUIDs[item.Key] = item.Value;
			}
		}
	}

	public static ConcurrentDictionary<int, int> SimCards
	{
		get
		{
			return IdentityLookup.SimCards;
		}
		set
		{
			IdentityLookup.SimCards.Clear();
			foreach (KeyValuePair<int, int> item in value)
			{
				IdentityLookup.SimCards[item.Key] = item.Value;
			}
		}
	}

	public static bool IsWorldBootReady => WorldBootGate.IsReady;

	public static string[] stringDefaultBlock => ChatFilter.stringDefaultBlock;

	public static string[] stringGlobalBlock => ChatFilter.stringGlobalBlock;

	public static char[] stringBlock => ChatFilter.stringBlock;

	public static char[] chatForbiddenChars => ChatFilter.chatForbiddenChars;

	public static ConcurrentDictionary<string, bool> DoorsControl
	{
		get
		{
			return Doors.DoorsControl;
		}
		set
		{
			Doors.DoorsControl = value;
		}
	}

	private static string CleanShutdownMarkerPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "neptuneevo.clean-shutdown");

	public static ConcurrentDictionary<string, int> StatsClientToServer => EventStats.StatsClientToServer;

	public static ConcurrentDictionary<string, int> StatsServerToClient => EventStats.StatsServerToClient;

	public static bool IsDebugEvents
	{
		get
		{
			return EventStats.IsDebugEvents;
		}
		set
		{
			EventStats.IsDebugEvents = value;
		}
	}

	private static HttpClient CreateSharedHttpClient(TimeSpan timeout)
	{
		return TraceHttp.CreateClient(timeout);
	}

	public static void IncrementLoggedIn()
	{
		ServerTimers.IncrementLoggedIn();
	}

	public static void IncrementReturned()
	{
		ServerTimers.IncrementReturned();
	}

	public static void TryUpdatePlayersAtOnce(int currentOnline)
	{
		int playersAtOnce;
		do
		{
			playersAtOnce = PlayersAtOnce;
		}
		while (currentOnline > playersAtOnce && Interlocked.CompareExchange(ref PlayersAtOnce, currentOnline, playersAtOnce) != playersAtOnce);
	}

	[CustomEvent("server.events.detected")]
	public static void CustomEvent_Detect(ExtPlayer player, string reason)
	{
		if (!InboundArgs.server_events_detectedArgs.TryParse(new object[1] { reason }, out var dto, out var _))
		{
			return;
		}
		reason = dto.A0;
		if (!(player != null))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || accountData == null || sessionData == null)
		{
			player.Kick();
			return;
		}
		reason = reason ?? "";
		if (!sessionData.AccBanned && (characterData.AdminLVL < 1 || ServerNumber == 0))
		{
			AnticheatTac.Bootstrap();
			string reason2;
			if (!reason.StartsWith("call:") && !reason.StartsWith("call(mp.events)") && !reason.StartsWith("call(mp._events)"))
			{
				if (!reason.StartsWith("callRemote:") && !reason.StartsWith("callRemote(mp.events)") && !reason.StartsWith("callRemote(mp._events)"))
				{
					reason2 = ((!reason.Contains("Change events") && !reason.Contains("Change mp._events") && !reason.Contains("mp._events")) ? "eventsGeneric" : "eventsChange");
				}
				else
				{
					reason2 = "eventsCallRemote";
				}
			}
			else
			{
				reason2 = "eventsCall";
			}
			if (TacRules.IsEnabled(reason2))
			{
				string meta = ((reason.Length > 400) ? reason.Substring(0, 400) : reason);
				TacRules.TryHandleConfigured(player, reason2, meta, "server");
			}
		}
	}

	public static void LoadServerSettings()
	{
		ServerSettings = Settings.ReadAsync("serverSettings", ServerSettings);
		ServerNumber = ServerSettings.ServerId;
		TaskQueue.ConfigureMaxInFlight(ServerSettings.TaskQueueMaxInFlight);
		TaskQueue.ConfigureFaultControls(ServerNumber == 0);
		MainThreadLagTracker.Configure(ServerSettings.MainThreadWarningMs, ServerSettings.MainThreadCriticalMs, ServerSettings.MainThreadLogEnabled);
		MainThreadDispatcher.Configure(ServerSettings.MainThreadBudgetMs, ServerSettings.MainThreadMaxCallbacks, ServerSettings.MainThreadCriticalSoftLimit, 0, ServerSettings.MainThreadCriticalHardLimit, ServerSettings.MainThreadRecoveryBudgetMs, ServerSettings.MainThreadRecoveryMaxCallbacks);
		string path = AppDomain.CurrentDomain.BaseDirectory ?? ".";
		MainThreadFreezeWatchdog.Configure(ServerSettings.MainThreadWatchdogEnabled, ServerSettings.MainThreadWatchdogIntervalMs, ServerSettings.MainThreadFreezeThresholdMs, ServerSettings.MainThreadFreezeConfirmCount, ServerSettings.MainThreadWatchdogAlertCooldownMs, Path.Combine(path, "neptuneevo.health.json"), Path.Combine(path, "neptuneevo.freeze-report.json"));
		DonateSettings = Settings.ReadAsync("donationsSettings", DonateSettings);
		MoneySettings = Settings.ReadAsync("moneySettings", MoneySettings);
		PremiumSettings = Settings.ReadAsync("premiumSettings", PremiumSettings);
		BusinessManager.AmmoPrices = Settings.ReadAsync("ammoPrices", BusinessManager.AmmoPrices);
		PricesSettings = Settings.ReadAsync("pricesSettings", PricesSettings);
		int num = 0;
		foreach (ShopFurnitureBuy value in FurnitureManager.NameModels.Values)
		{
			value.Price = PricesSettings.FurtinurePrices[num];
			num++;
		}
		NeptuneEvo.Fractions.Manager.FractionDataMats[70].Price = $"{PricesSettings.FireworkPrices[0]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[71].Price = $"{PricesSettings.FireworkPrices[1]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[72].Price = $"{PricesSettings.FireworkPrices[2]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[73].Price = $"{PricesSettings.FireworkPrices[3]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[74].Price = $"{PricesSettings.InstrumentPrices[0]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[75].Price = $"{PricesSettings.InstrumentPrices[1]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[76].Price = $"{PricesSettings.InstrumentPrices[2]}$";
		NeptuneEvo.Fractions.Manager.FractionDataMats[77].Price = $"{PricesSettings.InstrumentPrices[3]}$";
		List<int> list = Settings.ReadAsync("rentCarsPrice", new List<int>());
		bool flag = list.Count != Rentcar.RentCarsData.Length;
		for (int i = 0; i < list.Count; i++)
		{
			if (i < Rentcar.RentCarsData.Length)
			{
				Rentcar.RentCarsData[i].Price = list[i];
			}
		}
		if (flag)
		{
			for (int j = 0; j < Rentcar.RentCarsData.Length; j++)
			{
				if (list.Count <= j)
				{
					list.Add(Rentcar.RentCarsData[j].Price);
				}
			}
			Settings.Save("rentCarsPrice", list);
		}
		Dictionary<int, PetShop> dictionary = Settings.ReadAsync("petsShop", new Dictionary<int, PetShop>());
		if (dictionary.Count == 0)
		{
			Settings.Save("petsShop", NeptuneEvo.PedSystem.Pet.Repository.PetsShop);
		}
		else
		{
			NeptuneEvo.PedSystem.Pet.Repository.PetsShop = dictionary;
		}
		SortedList<int, int> sortedList = Settings.ReadAsync("jobsMinLvl", new SortedList<int, int>());
		if (sortedList.Count == 0)
		{
			Settings.Save("jobsMinLvl", WorkManager.JobsMinLvl);
		}
		else
		{
			bool flag2 = false;
			foreach (KeyValuePair<int, int> item in WorkManager.JobsMinLvl)
			{
				if (!sortedList.ContainsKey(item.Key))
				{
					sortedList[item.Key] = item.Value;
					flag2 = true;
				}
			}
			WorkManager.JobsMinLvl = sortedList;
			if (flag2)
			{
				Settings.Save("jobsMinLvl", sortedList);
			}
		}
		Donate.DonatesPremiumData = Settings.ReadAsync("donatesPremiumData", Donate.DonatesPremiumData);
		bool flag3 = WhiteList.Logins.Count > 0;
		WhiteList.Logins = Settings.ReadAsync("whiteList", WhiteList.Logins);
		if (flag3 && WhiteList.Logins.Count == 0)
		{
			foreach (ExtPlayer foreachPlayer in Entities.Players.All.Cast<ExtPlayer>())
			{
				SessionData sessionData = foreachPlayer.GetSessionData();
				if (sessionData == null)
				{
					continue;
				}
				AuntificationData auntificationData = sessionData.AuntificationData;
				if (auntificationData != null && auntificationData.IsBlockAuth)
				{
					ClientEvents.client_init(foreachPlayer, ServerSettings.ServerId, ServerSettings.ServerName, DonateSettings.Multiplier, DonateSettings.Convert);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						await NeptuneEvo.Players.Connect.Repository.PlayerToAuntidication(foreachPlayer);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadServerSettings", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 314) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Main admit rejected");
					}
				}
			}
		}
		else if (!flag3 && WhiteList.Logins.Count > 0)
		{
			foreach (ExtPlayer item2 in Entities.Players.All.Cast<ExtPlayer>())
			{
				SessionData sessionData2 = item2.GetSessionData();
				if (sessionData2 != null)
				{
					AuntificationData auntificationData2 = sessionData2.AuntificationData;
					if (auntificationData2 != null && auntificationData2.IsBlockAuth)
					{
						WhiteList.Check(item2, auntificationData2.Login);
					}
				}
			}
		}
		LoadTclSettings();
		LoadPlayersOnlineSettings();
		ArmorSkinVestReference.Reload();
		SaveServerSettings();
	}

	public static void LoadTclSettings()
	{
		TclSettings = Settings.ReadAsync("TCL_Settings", TclSettings);
		if (TclSettings == null)
		{
			TclSettings = new TclSettings();
		}
		if (TclSettings.FamilyOrganizationIds == null)
		{
			TclSettings.FamilyOrganizationIds = new List<int>();
		}
		try
		{
			string path = Path.Combine("settings", "TCL_Settings.json");
			if (File.Exists(path))
			{
				JObject jObject = JObject.Parse(File.ReadAllText(path));
				if (jObject["TclModeEnabled"] != null)
				{
					TclSettings.TclModeEnabled = jObject["TclModeEnabled"].Value<bool>();
				}
				else if (jObject["FamilyWhitelistEnabled"] != null)
				{
					TclSettings.TclModeEnabled = jObject["FamilyWhitelistEnabled"].Value<bool>();
				}
				if (jObject["TclBanOnDeathEnabled"] != null)
				{
					TclSettings.TclBanOnDeathEnabled = jObject["TclBanOnDeathEnabled"].Value<bool>();
				}
				else
				{
					TclSettings.TclBanOnDeathEnabled = true;
				}
				if (jObject["TclMapSyncEnabled"] != null)
				{
					TclSettings.TclMapSyncEnabled = jObject["TclMapSyncEnabled"].Value<bool>();
				}
				else
				{
					TclSettings.TclMapSyncEnabled = false;
				}
				if (jObject["TclMapSyncUrl"] != null)
				{
					TclSettings.TclMapSyncUrl = jObject["TclMapSyncUrl"].Value<string>() ?? "";
				}
				if (string.IsNullOrWhiteSpace(TclSettings.TclMapSyncUrl))
				{
					TclSettings.TclMapSyncUrl = "https://api.trace-rp.com/tcl/TclMap.php";
				}
				if (jObject["TclStatsSyncEnabled"] != null)
				{
					TclSettings.TclStatsSyncEnabled = jObject["TclStatsSyncEnabled"].Value<bool>();
				}
				else
				{
					TclSettings.TclStatsSyncEnabled = false;
				}
				if (jObject["TclStatsSyncUrl"] != null)
				{
					TclSettings.TclStatsSyncUrl = jObject["TclStatsSyncUrl"].Value<string>() ?? "";
				}
				if (string.IsNullOrWhiteSpace(TclSettings.TclStatsSyncUrl))
				{
					TclSettings.TclStatsSyncUrl = "https://api.trace-rp.com/tcl/TclStats.php";
				}
				if (jObject["TclSyncKey"] != null)
				{
					TclSettings.TclSyncKey = jObject["TclSyncKey"].Value<string>() ?? "";
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadTclSettings parse: " + ex.Message, nLog.Type.Warn);
		}
		if (TclSettings.TclSyncKey == null)
		{
			TclSettings.TclSyncKey = "";
		}
		bool flag = !string.IsNullOrWhiteSpace(TclSettings.TclSyncKey);
		Log.Write(string.Format("TCL settings loaded: mode={0} mapSync={1} statsSync={2} key={3}", TclSettings.TclModeEnabled, TclSettings.TclMapSyncEnabled, TclSettings.TclStatsSyncEnabled, flag ? "set" : "EMPTY"));
	}

	public static void LoadPlayersOnlineSettings()
	{
		PlayersOnlineSettings = Settings.ReadAsync("PlayersOnline_Settings", PlayersOnlineSettings);
		if (PlayersOnlineSettings.SyncUrl == null)
		{
			PlayersOnlineSettings.SyncUrl = "https://api.trace-rp.com/tcl/PlayersOnline.php";
		}
		if (PlayersOnlineSettings.SyncKey == null)
		{
			PlayersOnlineSettings.SyncKey = "";
		}
	}

	public static void SaveServerSettings()
	{
		Settings.Save("serverSettings", ServerSettings);
		Settings.Save("donationsSettings", DonateSettings);
		Settings.Save("moneySettings", MoneySettings);
		Settings.Save("pricesSettings", PricesSettings);
		Settings.Save("donatesPremiumData", Donate.DonatesPremiumData);
	}

	public static long LongRandom(long min, long max)
	{
		byte[] array = new byte[8];
		ThreadSafeRandom.NextBytes(array);
		return Math.Abs(BitConverter.ToInt64(array, 0) % (max - min)) + min;
	}

	public static bool ContainsUuid(int uuid)
	{
		return UuidRegistry.Contains(uuid);
	}

	public static bool TryAddUuid(int uuid)
	{
		return UuidRegistry.TryAdd(uuid);
	}

	public static bool TryRemoveUuid(int uuid)
	{
		return UuidRegistry.TryRemove(uuid);
	}

	public static void TryAddUniqueHwid(string hwid)
	{
		if (!string.IsNullOrEmpty(hwid))
		{
			TodayUniqueHWIDs.TryAdd(hwid, 0);
		}
	}

	public static bool IsKnownPlayerName(string name)
	{
		return IdentityLookup.IsKnownPlayerName(name);
	}

	public static string? GetPlayerName(int uuid)
	{
		return IdentityLookup.GetPlayerName(uuid);
	}

	public static bool TryGetPlayerName(int uuid, out string? name)
	{
		return IdentityLookup.TryGetPlayerName(uuid, out name);
	}

	public static bool TryGetUuidByName(string name, out int uuid)
	{
		return IdentityLookup.TryGetUuidByName(name, out uuid);
	}

	public static bool TryGetSimUuid(int sim, out int uuid)
	{
		return IdentityLookup.TryGetSimUuid(sim, out uuid);
	}

	public static bool TryGetSimByUuid(int uuid, out int sim)
	{
		return IdentityLookup.TryGetSimByUuid(uuid, out sim);
	}

	public static bool TryGetBankId(int uuid, out int bankId)
	{
		return IdentityLookup.TryGetBankId(uuid, out bankId);
	}

	public static bool TryGetUuidByBankId(int bankId, out int uuid)
	{
		return IdentityLookup.TryGetUuidByBankId(bankId, out uuid);
	}

	public static bool TryGetRefCodeUuid(string code, out int uuid)
	{
		return IdentityLookup.TryGetRefCodeUuid(code, out uuid);
	}

	public static void RegisterPersonalBank(int uuid, int bankId)
	{
		IdentityLookup.RegisterPersonalBank(uuid, bankId);
	}

	public static void UnregisterPersonalBank(int uuid)
	{
		IdentityLookup.UnregisterPersonalBank(uuid);
	}

	public static bool TryGetEmail(string login, out string? email)
	{
		email = null;
		if (string.IsNullOrEmpty(login))
		{
			return false;
		}
		login = login.ToLower();
		if (LoginToEmail.TryGetValue(login, out email) && !string.IsNullOrEmpty(email))
		{
			return true;
		}
		return false;
	}

	public static bool TryGetUsernames(string login, out List<int>? slots)
	{
		slots = null;
		if (string.IsNullOrEmpty(login))
		{
			return false;
		}
		login = login.ToLower();
		if (Usernames.TryGetValue(login, out slots) && slots != null)
		{
			return true;
		}
		if (Trigger.IsOnMainThread)
		{
			return false;
		}
		try
		{
			long result = AccountIds.ResolveByLoginAsync(login).GetAwaiter().GetResult();
			if (result <= 0)
			{
				slots = null;
				return false;
			}
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "SELECT `character1`,`character2`,`character3` FROM `accounts` WHERE `id`=@id LIMIT 1"
			};
			mySqlCommand.Parameters.AddWithValue("@id", result);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				slots = null;
				return false;
			}
			DataRow row = dataTable.Rows[0];
			slots = new List<int>
			{
				NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "character1", -2),
				NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "character2", -2),
				NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "character3", -2)
			};
			Usernames[login] = slots;
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryGetUsernames Exception: {arg}");
			slots = null;
			return false;
		}
	}

	private static void LoadIdentityLazyBootstrap()
	{
		try
		{
			using (MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT `uuid`,`sim` FROM `characters` WHERE `sim` IS NOT NULL AND `sim`<>-1"
			})
			{
				using DataTable dataTable = MySQL.QueryRead(command);
				if (dataTable != null)
				{
					foreach (DataRow row in dataTable.Rows)
					{
						if (row != null)
						{
							int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "uuid");
							int num2 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "sim", -1);
							if (num > 0 && num2 != -1)
							{
								NeptuneEvo.Players.Phone.Sim.Repository.Add(num2);
								SimCards.TryAdd(num2, num);
							}
						}
					}
				}
			}
			Log.Write($"Identity lazy bootstrap: sims={SimCards.Count}", nLog.Type.Success);
		}
		catch (Exception arg)
		{
			Log.Write($"LoadIdentityLazyBootstrap Exception: {arg}");
		}
	}

	public static List<ExtPlayer> GetCharactersSnapshot()
	{
		lock (CharactersLock)
		{
			return Characters.ToList();
		}
	}

	public static (int Generation, List<ExtPlayer> Players) CapturePeriodicCharacters()
	{
		long tickCount = Environment.TickCount64;
		if (_periodicCharacters != null && tickCount - _periodicCharactersAt < 250)
		{
			return (Generation: _periodicCharactersGen, Players: _periodicCharacters);
		}
		_periodicCharactersGen++;
		lock (CharactersLock)
		{
			_periodicCharacters = Characters.ToList();
		}
		_periodicCharactersAt = tickCount;
		return (Generation: _periodicCharactersGen, Players: _periodicCharacters);
	}

	public static (int Generation, List<ExtPlayer> Players) CapturePeriodicPoolPlayers()
	{
		long tickCount = Environment.TickCount64;
		if (_periodicPoolPlayers != null && tickCount - _periodicPoolPlayersAt < 250)
		{
			return (Generation: _periodicPoolPlayersGen, Players: _periodicPoolPlayers);
		}
		_periodicPoolPlayersGen++;
		_periodicPoolPlayers = PlayerIdToEntity.Values.ToList();
		_periodicPoolPlayersAt = tickCount;
		return (Generation: _periodicPoolPlayersGen, Players: _periodicPoolPlayers);
	}

	public static void CreateBlip(BlipData blipData)
	{
		NAPI.Blip.CreateBlip(blipData.id, blipData.position, blipData.scale, (byte)blipData.color, blipData.name, byte.MaxValue, 0f, blipData.shortRange, 0);
	}

	public static string BlockSymbols(string check)
	{
		return ChatFilter.BlockSymbols(check);
	}

	public static bool TryAcceptPlayerChat(ExtPlayer player, [NotNullWhen(true)] ref string? message)
	{
		return ChatFilter.TryAcceptPlayerChat(player, ref message);
	}

	public static List<ExtPlayer> GetAllAdminsOnlineSnapshot()
	{
		lock (AllAdminsOnlineLock)
		{
			return AllAdminsOnline.ToList();
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.BeginBootstrap())
		{
			try
			{
				InitializeMinimalHandshake();
				ServerBootCoordinator.WaitForEngine(() =>
				{
					Trigger.QueueMainTask(() =>
					{
						InitializeBootstrapSettings();
						Trigger.QueueMainTask(() =>
						{
							InitializeBootstrapEvents();
							Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 915);
						}, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 912);
					}, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 909);
				});
				return;
			}
			catch (Exception exception)
			{
				ServerBootCoordinator.Fail("bootstrap", exception);
				throw;
			}
		}
		ServerBootPhase phase = ServerBootCoordinator.Phase;
		if (phase != ServerBootPhase.CoreInitializing && phase != ServerBootPhase.ResourceHandlers)
		{
			return;
		}
		try
		{
			if (!DeferredCoreInitialized)
			{
				if (DeferredCoreStep == 0)
				{
					ServerBootCoordinator.Stage("core.begin");
				}
				try
				{
					if (!RunCoreInitializeStep(DeferredCoreStep))
					{
						DeferredCoreStep++;
						MainThreadFlightTracker.TouchMainHeartbeat();
						Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 945);
						return;
					}
				}
				catch (Exception ex)
				{
					Log.Write($"core.init Exception: {ex}");
					ServerBootCoordinator.Fail("coreInit", ex);
					throw;
				}
				DeferredCoreInitialized = true;
				NeptuneEvo.Players.Connect.Events.FlushPendingConnectHandshakes();
				MemoryProbe.Checkpoint("Initialize.done");
				Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 959);
				return;
			}
			if (!DeferredRuntimeInitialized)
			{
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-358.4868, -52.37103, 53.29886), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(22.71732, -1737.653, 28.18297), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-1646.822, -228.72, 55.92), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-2025.384, -469.42, 11.42), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1188.66, -1548.76, 39.37), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-975.0394, -1474.377, 5.020052), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-39.57354, 211.735, 106.1348), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-740.8164, -67.55, 41.75), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-927.72, -164.84, 41.87), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1032.372, -771.5231, 56.94999), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1151.805, -477.1126, 65.16711), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1230.796, -435.7309, 66.61465), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1096.052, -335.8769, 66.10432), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(1142.26, -392.178, 65.92946), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-2162.425, -399.813, 12.26453), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-1245.905, -1413.595, 4.322968), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(281.2544, -194.9666, 61.57069), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-204.1797, 308.1642, 96.94662), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(267, LangFunc.GetText(LangType.Ru, DataName.Parking), new Vector3(-354.1708, 286.2279, 84.74282), 38, shortRange1: true, 0.5f));
				CreateBlip(new BlipData(304, LangFunc.GetText(LangType.Ru, DataName.Theather), new Vector3(683.739, 570.4, 130.46), 7, shortRange1: true));
				CreateBlip(new BlipData(455, LangFunc.GetText(LangType.Ru, DataName.Yacht), new Vector3(-2070.151, -1023.134, 11.9), 81, shortRange1: true));
				NAPI.World.SetTime(ServerTime.NowMsk.Hour, ServerTime.NowMsk.Minute, 0);
				Trigger.SetTask(() =>
				{
					try
					{
						LoadIdentityLazyBootstrap();
					}
					catch (Exception arg)
					{
						Log.Write($"LoadIdentityLazyBootstrap task Exception: {arg}");
					}
				}, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1002);
				MemoryProbe.Checkpoint("identity.lazy.bootstrap");
				if (!LazyIdentityPreload)
				{
					Log.Write("Accounts login preload skipped (Identity SoT); slots resolve via TryGetUsernames.", nLog.Type.Success);
					using MySqlCommand command = new MySqlCommand
					{
						CommandText = "SELECT `uuid`,`firstname`,`lastname`,`sim`,`bank`,`refcode` FROM `characters`"
					};
					new List<List<object>>();
					using DataTable dataTable = MySQL.QueryRead(command);
					if (dataTable != null)
					{
						foreach (DataRow row in dataTable.Rows)
						{
							try
							{
								if (row == null)
								{
									continue;
								}
								int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "uuid");
								string? text = Convert.ToString(row["firstname"]);
								string text2 = Convert.ToString(row["lastname"]);
								int num2 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "bank");
								int num3 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "sim", -1);
								string text3 = CharacterJsonCodec.NullIfEmptyRefcode(Convert.ToString(row["refcode"]));
								string text4 = text + "_" + text2;
								TryAddUuid(num);
								if (text3 != null && !RefCodes.ContainsKey(text3))
								{
									RefCodes.TryAdd(text3, num);
								}
								if (num3 != -1)
								{
									NeptuneEvo.Players.Phone.Sim.Repository.Add(num3);
									if (!SimCards.ContainsKey(num3))
									{
										SimCards.TryAdd(num3, num);
									}
								}
								if (!PlayerNames.ContainsKey(num))
								{
									PlayerNames.TryAdd(num, text4);
								}
								if (!PlayerUUIDs.ContainsKey(text4))
								{
									PlayerUUIDs.TryAdd(text4, num);
								}
								if (num2 > 0)
								{
									RegisterPersonalBank(num, num2);
								}
							}
							catch (Exception ex2)
							{
								Log.Write("onResourceStart Foreach#1 Exception: " + ex2.ToString());
							}
						}
						Log.Write("Characters loaded.", nLog.Type.Success);
						MemoryProbe.Checkpoint("characters.loaded");
					}
					else
					{
						Log.Write("DB `characters` return null result", nLog.Type.Warn);
					}
				}
				foreach (DefaultNumber item in Enum.GetValues(typeof(DefaultNumber)).Cast<DefaultNumber>())
				{
					NeptuneEvo.Players.Phone.Sim.Repository.Add((int)item);
				}
				MainThreadDispatcher.WaitWithPump(Ban.Delete());
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await PayDayRunLedger.AbandonAllRunning().ConfigureAwait(continueOnCapturedContext: false);
						PayDayDaily.TryRunPending();
					}
					catch (Exception arg)
					{
						Log.Write($"PayDay startup recover Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1103) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Main admit rejected");
				}
				DateTime nowMsk = ServerTime.NowMsk;
				int num4 = 3600 - nowMsk.Minute * 60 - nowMsk.Second;
				Timers.StartOnce("paydayFirst", num4 * 1000, () =>
				{
					Timers.Start("payday", 3600000, () =>
					{
						payDayTrigger(withlottery: true);
					}, isnapitask: true);
					payDayTrigger(withlottery: true);
				}, isnapitask: true);
				Timers.Start("paydayDaily", 60000, () =>
				{
					PayDayDaily.TryRunPending();
				}, isnapitask: true);
				Timers.Start("hourlyAirDrop", 60000, () =>
				{
					if (Schedule.DueHourly("airdrop.start", 0) && NeptuneEvo.Events.AirDrop.Repository.AirDropEventStatus == 0)
					{
						NeptuneEvo.Events.AirDrop.Repository.StartEvent();
					}
				}, isnapitask: true);
				Timers.Start("hourlySpawnBlips", 60000, () =>
				{
					if (Schedule.DueHourly("spawn.blips.online", 0))
					{
						NeptuneEvo.Events.SpawnedProps.Repository.SpawnBlipsBasedOnOnline(NeptuneEvo.Character.Repository.GetPlayers().Count);
					}
				}, isnapitask: true);
				Trigger.SetTask(() =>
				{
					try
					{
						NeptuneEvo.Players.Phone.Tinder.Repository.Init();
					}
					catch (Exception arg)
					{
						Log.Write($"Tinder.Init task Exception: {arg}");
					}
				}, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1207);
				NeptuneEvo.AdminDuty.Repository.CloseOrphanDutySessions();
				Timers.Start("savedb", 480000, () =>
				{
					NeptuneEvo.Core.Admin.SaveServer();
				}, isnapitask: true);
				Timers.Start("identityTick", 2000, () =>
				{
					IdentityBootstrap.OnTick();
				}, isnapitask: true);
				Timers.Start("AutoBizProd", 3600000, () =>
				{
					NeptuneEvo.Core.Admin.AutoBizProd();
				}, isnapitask: true);
				Timers.Start("playedMins", 60000, () =>
				{
					ServerTimers.PlayedMinutesTrigger();
				}, isnapitask: true);
				SniperSafeZonesRepository.CreateDefaultZones();
				Lottery.OnResourceStart();
				Timers.Start("AllRespawnCars", 1800000, () =>
				{
					NeptuneEvo.Core.Admin.RespawnAllUnoccupiedVehiclesWithDelay();
				}, isnapitask: true);
				Timers.Start("UpdateOnlineStatus", 10000, () =>
				{
					UpdateOnlineStatus();
				}, isnapitask: true);
				Timers.Start("CRecordCleanup", 1800000, () =>
				{
					NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.RunCleanup();
				}, isnapitask: true);
				NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.RunCleanup();
				DateTime nowMsk2 = ServerTime.NowMsk;
				NeptuneEvo.World.Weather.Repository.Init(1, nowMsk2.Hour, nowMsk2.Minute);
				Donations.Start();
				AdminCommandQueue.Start();
				FishingManager.Initialize();
				MinigamesLogger.InitAsync();
				Log.Write($"Server time: local={DateTime.Now:o} msk={ServerTime.NowMsk:o} tz={TimeZoneInfo.Local.Id}");
				DeferredRuntimeInitialized = true;
				Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1239);
				return;
			}
			if (!DeferredWorldInitialized)
			{
				if (!DeferredWorldBootStarted)
				{
					ServerBootCoordinator.Stage("world.begin");
					WorldBootGate.EnterBlockingBoot();
					DeferredWorldBootStarted = true;
					DeferredWorldBootStep = 0;
					DeferredWorldBootDeadline = Environment.TickCount64 + 1200000;
					Log.Write("World boot blocking begin (fractions/orgs/houses before accept).");
				}
				if (ServerBootCoordinator.IsCancelled)
				{
					WorldBootGate.ExitBlockingBoot();
				}
				else if (DeferredWorldBootStep < 3)
				{
					try
					{
						if (!RunWorldBootStep(DeferredWorldBootStep))
						{
							DeferredWorldBootStep++;
							MainThreadFlightTracker.TouchMainHeartbeat();
							Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1269);
							return;
						}
					}
					catch (Exception ex3)
					{
						Log.Write($"world.boot Exception: {ex3}");
						ServerBootCoordinator.Fail("worldBlocking", ex3);
						WorldBootGate.ExitBlockingBoot();
						throw;
					}
					DeferredWorldBootStep = 3;
					MainThreadFlightTracker.TouchMainHeartbeat();
					Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1283);
				}
				else if (WorldBootGate.HasPendingExcept("serverInit"))
				{
					if (Environment.TickCount64 >= DeferredWorldBootDeadline)
					{
						string text5 = string.Join(",", WorldBootGate.SnapshotPending());
						ServerBootCoordinator.Fail("worldPending:" + text5);
						WorldBootGate.ExitBlockingBoot();
					}
					else
					{
						MainThreadDispatcher.WaitWithPump(Task.Delay(50));
						MainThreadFlightTracker.TouchMainHeartbeat();
						Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1299);
					}
				}
				else
				{
					Log.Write("World dependencies ready pending=[" + string.Join(",", WorldBootGate.SnapshotPending()) + "]", nLog.Type.Success);
					WorldBootGate.ExitBlockingBoot();
					DeferredWorldInitialized = true;
					Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1306);
				}
				return;
			}
			if (!DeferredFlushInitialized)
			{
				if (!DeferredFlushEntered)
				{
					DeferredFlushEntered = true;
					ServerBootCoordinator.Stage("world.flush");
					WorldBootGate.EnterBlockingBoot();
					Log.Write("Deferred startup flush begin (Clothes/MarketPlace/ATM/FakeCars/CCTV/GreenZone/Promo/Orphan/Tainiki/ResourceGather/Supply).");
				}
				try
				{
					bool? flag = RunFlushDeferredStep(DeferredFlushStep);
					if (!flag.HasValue)
					{
						MainThreadFlightTracker.TouchMainHeartbeat();
						Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1326);
						return;
					}
					if (flag == false)
					{
						DeferredFlushStep++;
						MainThreadFlightTracker.TouchMainHeartbeat();
						Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1333);
						return;
					}
				}
				catch (Exception ex4)
				{
					Log.Write($"world.flush Exception: {ex4}");
					ServerBootCoordinator.Fail("worldFlush", ex4);
					while (WorldBootGate.IsBlockingBoot)
					{
						WorldBootGate.ExitBlockingBoot();
					}
					throw;
				}
				while (WorldBootGate.IsBlockingBoot)
				{
					WorldBootGate.ExitBlockingBoot();
				}
				DeferredFlushInitialized = true;
				Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1349);
				return;
			}
			ServerBootCoordinator.ThrowIfCancelled("resources");
			if (!DeferredResourcesStarted)
			{
				ServerBootCoordinator.Stage("resources.begin");
				DeferredResourcesStarted = true;
			}
			if (!ServerBootCoordinator.RunNextResourceStart())
			{
				MainThreadFlightTracker.TouchMainHeartbeat();
				Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1362);
				return;
			}
			if (!Spawner.BootBatch())
			{
				MainThreadFlightTracker.TouchMainHeartbeat();
				Trigger.QueueMainTask(onResourceStart, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1368);
				return;
			}
			if (ServerBootCoordinator.Phase == ServerBootPhase.ResourceHandlers || ServerBootCoordinator.Phase == ServerBootPhase.Ready)
			{
				if (ServerBootCoordinator.Phase == ServerBootPhase.ResourceHandlers)
				{
					ServerBootCoordinator.Complete();
				}
				WorldBootGate.Signal("serverInit");
				Task.Delay(1500).ContinueWith((Task _) =>
				{
					Trigger.QueueMainTask(ServerBootCoordinator.ReleaseBootQuiet, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1378);
				});
			}
			MemoryProbe.Checkpoint("onResourceStart.end");
			Timers.StartOnce(15000, () =>
			{
				Trigger.QueueMainTask(() =>
				{
					try
					{
						TeleportDetectMonitor.ResetAllOnlinePlayersAfterMassSync();
					}
					catch (Exception arg)
					{
						Log.Write($"TeleportDetect post-restart mass grace Exception: {arg}");
					}
				}, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1384);
			}, isnapitask: true, "onResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1382);
		}
		catch (Exception ex5)
		{
			Log.Write("onResourceStart Exception: " + ex5.ToString());
			ServerBootCoordinator.Fail("startup", ex5);
			throw;
		}
	}

	[ServerEvent(Event.ResourceStartEx)]
	public void OnResourceStartCompleted(string resourceName)
	{
		ServerBootCoordinator.ReleaseAfterResourceStart(resourceName);
	}

	private static async Task UpdateOnlineStatus()
	{
		_ = 2;
		try
		{
			if (ServerNumber == 0 || NeptuneEvo.Core.Admin.IsServerStoping)
			{
				return;
			}
			BroadcastCharacterOnlineCount();
			if (Environment.TickCount64 < Volatile.Read(in _onlineStatusNextAllowedTick) || Interlocked.CompareExchange(ref _onlineStatusInFlight, 1, 0) != 0)
			{
				return;
			}
			try
			{
				int count = NAPI.Pools.GetAllPlayers().Count;
				byte serverNumber = ServerNumber;
				string arg = "ru" + serverNumber;
				string url = $"https://api.trace-rp.com/meta/update_online_push.php?server={arg}&online={count}";
				using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { NeptuneEvo.Core.Admin.CancellationToken });
				budget.CancelAfter(TimeSpan.FromSeconds(8.0));
				int attempt = 1;
				while (true)
				{
					using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
					{
						TraceHttp.ApplyAuthToRequest(request);
						request.Headers.TryAddWithoutValidation("X-Request-ID", Guid.NewGuid().ToString("N"));
						using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { budget.Token });
						cts.CancelAfter(TimeSpan.FromSeconds(4.0));
						try
						{
							using HttpResponseMessage response = await OnlineStatusHttpClient.SendAsync(request, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
							if (attempt < 2 && (response.StatusCode >= HttpStatusCode.InternalServerError || response.StatusCode == HttpStatusCode.TooManyRequests || response.StatusCode == HttpStatusCode.RequestTimeout))
							{
								await Task.Delay(250, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								goto IL_0406;
							}
							response.EnsureSuccessStatusCode();
						}
						catch (Exception ex) when (attempt < 2 && !budget.IsCancellationRequested && (ex is HttpRequestException || ex is OperationCanceledException))
						{
							await Task.Delay(250, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							goto IL_0406;
						}
					}
					break;
					IL_0406:
					attempt++;
				}
				Interlocked.Exchange(ref _onlineStatusFailStreak, 0);
				Volatile.Write(ref _onlineStatusNextAllowedTick, 0L);
				if (Interlocked.Exchange(ref _onlineStatusWasFailing, 0) == 1)
				{
					Log.Write("UpdateOnlineStatus recovered");
				}
			}
			finally
			{
				Interlocked.Exchange(ref _onlineStatusInFlight, 0);
			}
		}
		catch (OperationCanceledException) when (NeptuneEvo.Core.Admin.IsServerStoping || NeptuneEvo.Core.Admin.CancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception ex3) when (ex3 is HttpRequestException || ex3 is OperationCanceledException || ex3 is SocketException || ex3.InnerException is SocketException)
		{
			int num = Interlocked.Increment(ref _onlineStatusFailStreak);
			int num2 = Math.Min(300, 10 * (1 << Math.Min(num - 1, 4)));
			Volatile.Write(ref _onlineStatusNextAllowedTick, Environment.TickCount64 + (long)num2 * 1000L);
			if (Interlocked.Exchange(ref _onlineStatusWasFailing, 1) == 0 && !NeptuneEvo.Core.Admin.IsServerStoping)
			{
				Log.Write($"UpdateOnlineStatus route=/meta/update_online_push.php failure={ex3.GetType().Name} (backoff {num2}s)", nLog.Type.Warn);
			}
		}
		catch (Exception ex4)
		{
			Log.Write("UpdateOnlineStatus Exception: " + ex4.ToString());
		}
	}

	public static Task PerformPreStartCleanup()
	{
		return PreStartCleanup.PerformPreStartCleanup();
	}

	private static bool RunWorldBootStep(int step)
	{
		switch (step)
		{
		case 0:
		{
			TaskCompletionSource<bool> prefetchTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					WorldBootFractionRows = MySQL.QueryRead(new MySqlCommand
					{
						CommandText = "SELECT * FROM fractions"
					});
					if (!NeptuneEvo.Fractions.Manager.LazyFracMembers)
					{
						WorldBootFracMemberRows = MySQL.QueryRead(new MySqlCommand
						{
							CommandText = "SELECT * FROM `fracranks`"
						});
					}
					DataTable? dataTable = MySQL.QueryRead(new MySqlCommand
					{
						CommandText = "SELECT * FROM `fractionvehicles`"
					});
					WorldBootFractionVehicleRows = Configs.ParseFractionVehicleBootRows(dataTable);
					dataTable?.Dispose();
					WorldBootFractionRankRows = MySQL.QueryRead(new MySqlCommand
					{
						CommandText = "SELECT * FROM `fractionranks`"
					});
					WorldBootFractionAccessRows = MySQL.QueryRead(new MySqlCommand
					{
						CommandText = "SELECT * FROM `fractionaccess`"
					});
					WorldBootOrgRows = NeptuneEvo.Organizations.Manager.PrefetchAndParseOrganizations();
					DataTable? dataTable2 = MySQL.QueryRead(new MySqlCommand
					{
						CommandText = "SELECT * FROM `orgvehicles`"
					});
					WorldBootOrgVehicleRows = NeptuneEvo.Organizations.Manager.ParseOrgVehicleBootRows(dataTable2);
					dataTable2?.Dispose();
					if (!NeptuneEvo.Organizations.Manager.LazyOrgMembers)
					{
						WorldBootOrgMemberRows = MySQL.QueryRead(new MySqlCommand
						{
							CommandText = "SELECT * FROM `orgranks`"
						});
					}
					prefetchTcs.TrySetResult(result: true);
				}
				catch (Exception exception)
				{
					prefetchTcs.TrySetException(exception);
				}
			}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "RunWorldBootStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1497) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("world boot prefetch SetBulkTask admit rejected", nLog.Type.Error);
				prefetchTcs.TrySetException(new InvalidOperationException("world boot prefetch admit rejected"));
			}
			MainThreadDispatcher.WaitWithPump(prefetchTcs.Task);
			MemoryProbe.Checkpoint("world.boot.prefetch");
			return false;
		}
		case 1:
			Configs.LoadFractionConfigs(WorldBootFractionRows, WorldBootFracMemberRows, WorldBootFractionVehicleRows, WorldBootFractionRankRows, WorldBootFractionAccessRows, () =>
			{
				WorldBootGate.Signal("fractionSpawn");
			});
			WorldBootFractionRows = null;
			WorldBootFracMemberRows = null;
			WorldBootFractionVehicleRows = null;
			WorldBootFractionRankRows = null;
			WorldBootFractionAccessRows = null;
			MainThreadDispatcher.WaitWithPump(Ticket.OnResourceStart());
			QuickSetService.Register();
			Log.Write("Fractions loaded." + MemoryProbe.TakeStepMsSuffix(), nLog.Type.Success);
			return false;
		default:
			NeptuneEvo.Organizations.Manager.onResourceStart(WorldBootOrgRows, WorldBootOrgVehicleRows, WorldBootOrgMemberRows, () =>
			{
				try
				{
					Log.Write("Organizations loaded.", nLog.Type.Success);
					MemoryProbe.Checkpoint("organizations.loaded");
					List<Garages> garageRows = null;
					List<HouseManager.HouseBootRow> houseRows = null;
					TaskCompletionSource<bool> housesBootTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
					if (Trigger.SetBulkTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await HouseManager.PreStartValidateOwnersInDatabase().ConfigureAwait(continueOnCapturedContext: false);
							await BusinessManager.PreStartValidateOwnersInDatabase().ConfigureAwait(continueOnCapturedContext: false);
							garageRows = GarageManager.PrefetchGarages();
							houseRows = HouseManager.PrefetchAndParseHouses();
							housesBootTcs.TrySetResult(result: true);
						}
						catch (Exception exception)
						{
							housesBootTcs.TrySetException(exception);
						}
					}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "RunWorldBootStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1564) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("houses boot SetBulkTask admit rejected", nLog.Type.Error);
						housesBootTcs.TrySetException(new InvalidOperationException("houses boot admit rejected"));
					}
					MainThreadDispatcher.WaitWithPump(housesBootTcs.Task);
					FurnitureManager.Init();
					MemoryProbe.Checkpoint("furniture.loaded");
					GarageManager.Init(garageRows, () =>
					{
						MemoryProbe.Checkpoint("garages.loaded");
						HouseManager.Init(houseRows, () =>
						{
							MemoryProbe.Checkpoint("houses.loaded");
							WorldBootGate.Signal("houses");
						});
					});
				}
				catch (Exception ex)
				{
					Log.Write($"Organizations/houses boot complete Exception: {ex}");
					ServerBootCoordinator.Fail("organizationsHouses", ex);
				}
			});
			WorldBootOrgRows = null;
			WorldBootOrgVehicleRows = null;
			WorldBootOrgMemberRows = null;
			return true;
		}
	}

	private static bool? PollFlushBulk(Action work, string name, Action? afterOnMain = null)
	{
		if (FlushPendingTask == null)
		{
			MemoryProbe.Checkpoint("FlushDeferred." + name + ".begin");
			TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				try
				{
					work();
					tcs.TrySetResult(result: true);
				}
				catch (Exception exception)
				{
					tcs.TrySetException(exception);
				}
			}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "PollFlushBulk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1621) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write(name + " SetBulkTask admit rejected", nLog.Type.Warn);
				tcs.TrySetException(new InvalidOperationException(name + " admit rejected"));
			}
			FlushPendingTask = tcs.Task;
			FlushPendingAfter = afterOnMain;
		}
		if (!FlushPendingTask.IsCompleted)
		{
			MainThreadDispatcher.PumpFromMain(32, 128);
			MainThreadFlightTracker.TouchMainHeartbeat();
			return null;
		}
		try
		{
			MainThreadDispatcher.WaitWithPump(FlushPendingTask);
			FlushPendingAfter?.Invoke();
			MemoryProbe.Checkpoint("FlushDeferred." + name + ".end");
		}
		finally
		{
			FlushPendingTask = null;
			FlushPendingAfter = null;
		}
		return false;
	}

	private static bool? PollFlushTask(Func<Task> start, string name)
	{
		if (FlushPendingTask == null)
		{
			MemoryProbe.Checkpoint("FlushDeferred." + name + ".begin");
			try
			{
				FlushPendingTask = start() ?? Task.CompletedTask;
			}
			catch (Exception arg)
			{
				Log.Write($"{name} start Exception: {arg}");
				return false;
			}
		}
		if (!FlushPendingTask.IsCompleted)
		{
			MainThreadDispatcher.PumpFromMain(32, 128);
			MainThreadFlightTracker.TouchMainHeartbeat();
			return null;
		}
		try
		{
			MainThreadDispatcher.WaitWithPump(FlushPendingTask);
			MemoryProbe.Checkpoint("FlushDeferred." + name + ".end");
		}
		finally
		{
			FlushPendingTask = null;
		}
		return false;
	}

	private static bool? RunFlushDeferredStep(int step)
	{
		switch (step)
		{
		case 0:
			return PollFlushBulk(() =>
			{
				ClothesComponents.BootBlocking();
			}, "Clothes");
		case 1:
			return PollFlushBulk(() =>
			{
				NeptuneEvo.Businesses.MarketPlace.Manager.BootBlocking();
			}, "MarketPlace");
		case 2:
			if (FlushPendingTask == null)
			{
				MemoryProbe.Checkpoint("FlushDeferred.Atm.begin");
				AtmManager.BootLoadOffMain();
				FlushPendingTask = AtmManager.BootLoadTask ?? Task.CompletedTask;
			}
			if (!FlushPendingTask.IsCompleted)
			{
				MainThreadDispatcher.PumpFromMain(32, 128);
				MainThreadFlightTracker.TouchMainHeartbeat();
				return null;
			}
			try
			{
				MainThreadDispatcher.WaitWithPump(FlushPendingTask);
				AtmManager.BootFinishOnMain();
				MemoryProbe.Checkpoint("FlushDeferred.Atm.end");
			}
			finally
			{
				FlushPendingTask = null;
			}
			return false;
		case 3:
			return false;
		case 4:
			return PollFlushBulk(() =>
			{
				NeptuneEvo.Fractions.Cctv.Repository.BootBlocking();
			}, "Cctv");
		case 5:
			try
			{
				MemoryProbe.Checkpoint("FlushDeferred.GreenZone.begin");
				GreenZoneGeometry.EnsureLoaded();
				MemoryProbe.Checkpoint("FlushDeferred.GreenZone.end");
			}
			catch (Exception arg4)
			{
				Log.Write($"GreenZone EnsureLoaded Exception: {arg4}");
			}
			return false;
		case 6:
			return PollFlushTask(() => Task.WhenAll(SyncThread.PromoSync(), SyncThread.BonusSync()), "PromoBonus");
		case 7:
			return PollFlushTask(() => PreStartCleanup.PerformOrphanItemsCleanup(), "Orphan");
		default:
			try
			{
				MemoryProbe.Checkpoint("FlushDeferred.Tainiki.begin");
				NeptuneEvo.Events.Caches.Repository.BootBlocking();
				MemoryProbe.Checkpoint("FlushDeferred.Tainiki.end");
			}
			catch (Exception arg)
			{
				Log.Write($"Tainiki BootBlocking Exception: {arg}");
			}
			try
			{
				MemoryProbe.Checkpoint("FlushDeferred.ResourceGather.begin");
				NeptuneEvo.Jobs.ResourceGather.Repository.BootBlocking();
				MemoryProbe.Checkpoint("FlushDeferred.ResourceGather.end");
			}
			catch (Exception arg2)
			{
				Log.Write($"ResourceGather BootBlocking Exception: {arg2}");
			}
			try
			{
				MemoryProbe.Checkpoint("FlushDeferred.Supply.begin");
				NeptuneEvo.Fractions.SupplyRequests.Repository.BootBlocking();
				MemoryProbe.Checkpoint("FlushDeferred.Supply.end");
			}
			catch (Exception arg3)
			{
				Log.Write($"Supply BootBlocking Exception: {arg3}");
			}
			Log.Write("Deferred startup flush done before accept.", nLog.Type.Success);
			return true;
		}
	}

	public static void StartNapiGameplayTimers()
	{
		if (NapiGameplayTimersStarted)
		{
			return;
		}
		MemoryProbe.Checkpoint("highFreqTimers.begin");
		Timers.Start("PlayersOnlineSync", 1000, () =>
		{
			if (NapiGameplayTimersStarted)
			{
				PlayersOnlineSync.Tick();
			}
		}, isnapitask: true);
		Timers.StartOnce(60, () =>
		{
			Timers.Start("TclMapSync", 1000, () =>
			{
				if (NapiGameplayTimersStarted)
				{
					TclMapSync.Tick();
				}
			}, isnapitask: true);
		}, isnapitask: true, "StartNapiGameplayTimers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1786);
		Timers.StartOnce(120, () =>
		{
			Timers.Start("envTimer", 1000, () =>
			{
				if (NapiGameplayTimersStarted)
				{
					ServerTimers.EnviromentChangeTrigger();
				}
			}, isnapitask: true);
		}, isnapitask: true, "StartNapiGameplayTimers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1794);
		Timers.StartOnce(240, () =>
		{
			Timers.Start("PlayerNeeds", 1000, () =>
			{
				if (NapiGameplayTimersStarted)
				{
					NeptuneEvo.Players.Needs.Repository.OnTick();
				}
			}, isnapitask: true);
		}, isnapitask: true, "StartNapiGameplayTimers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1802);
		Timers.StartOnce(360, () =>
		{
			Timers.Start("SniperProtected", 1000, () =>
			{
				if (NapiGameplayTimersStarted)
				{
					SafeZones.UpdateSniperProtectedForAll();
				}
			}, isnapitask: true);
		}, isnapitask: true, "StartNapiGameplayTimers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1810);
		Timers.StartOnce(480, () =>
		{
			Timers.Start("TclStatsSync", 1000, () =>
			{
				if (NapiGameplayTimersStarted)
				{
					TclStatsSync.Tick();
				}
			}, isnapitask: true);
		}, isnapitask: true, "StartNapiGameplayTimers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 1818);
		NapiGameplayTimersStarted = true;
		MemoryProbe.Checkpoint("highFreqTimers.started");
	}

	private static async Task CleanupOrphanVehicleItems()
	{
		try
		{
			DateTime started = DateTime.Now;
			long totalDeleted = 0L;
			int batches = 0;
			string sql = "DELETE FROM `items_data` WHERE `auto_id` IN (SELECT `auto_id` FROM (SELECT i.`auto_id` FROM `items_data` i LEFT JOIN `vehicles` v ON v.`auto_id` = CAST(SUBSTRING(i.`data_id`, 9) AS UNSIGNED) LEFT JOIN `orgvehicles` ov ON ov.`number` = SUBSTRING(i.`data_id`, 9) WHERE i.`data_id` LIKE 'vehicle\\_%' AND v.`auto_id` IS NULL AND ov.`number` IS NULL " + $"LIMIT {10000}" + ") t)";
			while (true)
			{
				int num;
				try
				{
					num = await MySQL.QueryAsyncAffected(new MySqlCommand(sql));
				}
				catch (Exception ex)
				{
					Log.Write("CleanupOrphanVehicleItems batch error: " + ex.Message, nLog.Type.Warn);
					break;
				}
				if (num <= 0)
				{
					break;
				}
				totalDeleted += num;
				batches++;
				Log.Write($"CleanupOrphanVehicleItems batch #{batches}: deleted {num} (total {totalDeleted})");
			}
			Log.Write($"CleanupOrphanVehicleItems done. Batches: {batches}, deleted: {totalDeleted}, elapsed: {DateTime.Now - started}");
		}
		catch (Exception ex2)
		{
			Log.Write("CleanupOrphanVehicleItems Exception: " + ex2.Message, nLog.Type.Warn);
		}
	}

	private static async Task CleanupOrphanBackpackItems()
	{
		try
		{
			DateTime started = DateTime.Now;
			long totalDeleted = 0L;
			int batches = 0;
			string sql = "DELETE FROM `items_data` WHERE `auto_id` IN (SELECT `auto_id` FROM (SELECT i.`auto_id` FROM `items_data` i LEFT JOIN `items_data` b ON b.`auto_id` = CAST(SUBSTRING(i.`data_id`, 10) AS UNSIGNED) AND b.`item_id` = -5 WHERE i.`data_id` LIKE 'backpack\\_%' AND b.`auto_id` IS NULL " + $"LIMIT {10000}" + ") t)";
			while (true)
			{
				int num;
				try
				{
					num = await MySQL.QueryAsyncAffected(new MySqlCommand(sql));
				}
				catch (Exception ex)
				{
					Log.Write("CleanupOrphanBackpackItems batch error: " + ex.Message, nLog.Type.Warn);
					break;
				}
				if (num <= 0)
				{
					break;
				}
				totalDeleted += num;
				batches++;
				Log.Write($"CleanupOrphanBackpackItems batch #{batches}: deleted {num} (total {totalDeleted})");
			}
			Log.Write($"CleanupOrphanBackpackItems done. Batches: {batches}, deleted: {totalDeleted}, elapsed: {DateTime.Now - started}");
		}
		catch (Exception ex2)
		{
			Log.Write("CleanupOrphanBackpackItems Exception: " + ex2.Message, nLog.Type.Warn);
		}
	}

	public static bool SyncCharactersAutoIncrement()
	{
		try
		{
			DataTable dataTable = MySQL.QueryRead("SELECT IFNULL(MAX(`uuid`), 0) AS max_uuid FROM `characters`");
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return false;
			}
			int num = Convert.ToInt32(dataTable.Rows[0]["max_uuid"]);
			DataTable dataTable2 = MySQL.QueryRead("SELECT AUTO_INCREMENT AS ai FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'characters'");
			if (dataTable2 == null || dataTable2.Rows.Count == 0)
			{
				return false;
			}
			object obj = dataTable2.Rows[0]["ai"];
			long num2 = ((obj == null || obj == DBNull.Value) ? 0 : Convert.ToInt64(obj));
			if (num2 > num)
			{
				return true;
			}
			Log.Write($"SyncCharactersAutoIncrement: schema mismatch ai={num2} maxUuid={num}", nLog.Type.Error);
			return false;
		}
		catch (Exception arg)
		{
			Log.Write($"SyncCharactersAutoIncrement Exception: {arg}");
			return false;
		}
	}

	public static string? GetLoginFromUUID(int uuid)
	{
		try
		{
			if (uuid < 0)
			{
				return null;
			}
			foreach (KeyValuePair<string, List<int>> username in Usernames)
			{
				if (username.Value == null)
				{
					continue;
				}
				for (int i = 0; i < username.Value.Count; i++)
				{
					if (username.Value[i] == uuid)
					{
						return username.Key;
					}
				}
			}
			if (Trigger.IsOnMainThread)
			{
				return null;
			}
			return GetLoginFromUUIDAsync(uuid).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Log.Write("ReturnLoginFromUUID Exception: " + ex.ToString());
			return null;
		}
	}

	public static async Task<string?> GetLoginFromUUIDAsync(int uuid)
	{
		if (uuid < 0)
		{
			return null;
		}
		foreach (KeyValuePair<string, List<int>> username in Usernames)
		{
			if (username.Value == null)
			{
				continue;
			}
			for (int i = 0; i < username.Value.Count; i++)
			{
				if (username.Value[i] == uuid)
				{
					return username.Key;
				}
			}
		}
		long num = await AccountIds.ResolveByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
		if (num <= 0)
		{
			return null;
		}
		return (await AccountIds.ResolveLoginAsync(num).ConfigureAwait(continueOnCapturedContext: false))?.ToLower();
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			if (player.HasData("HouseRobberyID"))
			{
				try
				{
					HouseRobbery.RemoveRobberyMarker(player.GetData<int>("HouseRobberyID"));
					player.ResetData("HouseRobberyID");
				}
				catch (Exception ex)
				{
					Log.Write("OnPlayerDisconnected HouseRobberyID Exception: " + ex.ToString());
				}
			}
			if (player.HasData("HouseRobbery.Hacking"))
			{
				try
				{
					player.ResetData("HouseRobbery.Hacking");
				}
				catch (Exception ex2)
				{
					Log.Write("OnPlayerDisconnected HouseRobbery.Hacking Exception: " + ex2.ToString());
				}
			}
		}
		catch (Exception ex3)
		{
			Log.Write("OnPlayerDisconnected HouseRobbery Exception: " + ex3.ToString());
		}
		NeptuneEvo.Players.Disconnect.Repository.OnPlayerDisconnect(player, type, reason);
	}

	public static void SetUpEverything(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
			{
				player2.SetSharedData("FacialClipset", 0);
				player2.SetSharedData("WalkStyle", 0);
				player2.SetSharedData("isDeaf", false);
				player2.SetSharedData("weaponComponents", "null");
				player2.SetSharedData("weapon.attachments", "[]");
				player2.SetSharedData("leader", false);
				player2.SetSharedData("organization", 0);
				player2.SetSharedData("fraction", 0);
				player2.SetSharedData("VoiceZone", 0);
				player2.SetSharedData("PlayerAirsoftTeam", -1);
				player2.SetSharedData("killsWeapon", 0);
				player2.SetSharedData("weaponLevel", 0);
			}
		}, "SetUpEverything", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2129);
	}

	public static void PushCharacterOnlineCount(ExtPlayer player)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		try
		{
			ClientEvents.hud_setServerOnline(player, NAPI.Pools.GetAllPlayers().Count);
		}
		catch (Exception arg)
		{
			Log.Write($"PushCharacterOnlineCount Exception: {arg}");
		}
	}

	public static void BroadcastCharacterOnlineCount()
	{
		Interlocked.Exchange(ref _onlineCountBroadcastDirty, 1);
		if (Interlocked.CompareExchange(ref _onlineCountBroadcastPending, 1, 0) == 0)
		{
			ScheduleOnlineCountBroadcast();
		}
	}

	private static void ScheduleOnlineCountBroadcast()
	{
		Timers.StartOnce(1500, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					Interlocked.Exchange(ref _onlineCountBroadcastDirty, 0);
					int value = (_lastBroadcastOnlineCount = NAPI.Pools.GetAllPlayers().Count);
					foreach (ExtPlayer item in GetCharactersSnapshot())
					{
						try
						{
							if (item != null && item.Exists)
							{
								ClientEvents.hud_setServerOnline(item, value);
							}
						}
						catch
						{
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"BroadcastCharacterOnlineCount Exception: {arg}");
				}
				finally
				{
					if (Interlocked.Exchange(ref _onlineCountBroadcastDirty, 0) == 1)
					{
						ScheduleOnlineCountBroadcast();
					}
					else
					{
						Interlocked.Exchange(ref _onlineCountBroadcastPending, 0);
						if (Interlocked.CompareExchange(ref _onlineCountBroadcastDirty, 0, 1) == 1 && Interlocked.CompareExchange(ref _onlineCountBroadcastPending, 1, 0) == 0)
						{
							ScheduleOnlineCountBroadcast();
						}
					}
				}
			}, "ScheduleOnlineCountBroadcast", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2177);
		}, isnapitask: true, "ScheduleOnlineCountBroadcast", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2175);
	}

	public static void HelloText(ExtPlayer player)
	{
		if (!(player == null))
		{
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Greetings1));
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Greetings2));
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Greetings3));
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Greetings4));
		}
	}

	public static (byte, float) GetPlayerJobLevelBonus(sbyte jobId, int points)
	{
		return JobLevelBonus.GetPlayerJobLevelBonus(jobId, points);
	}

	public static int[] GetPlayerJobsNextLevel(ExtPlayer player)
	{
		return JobLevelBonus.GetPlayerJobsNextLevel(player);
	}

	public static void InitDoorsControl()
	{
		MainThreadDispatcher.WaitWithPump(Doors.InitDoorsControl());
	}

	public static Task SaveDoorsControl(ServerBD db)
	{
		return Doors.SaveDoorsControl(db);
	}

	public static void ClientEvent_Spawn(ExtPlayer player, string id)
	{
		Spawn.ClientEvent_Spawn(player, id);
	}

	public static string RgbaToHex(int red, int green, int blue, string Name)
	{
		return Spawn.RgbaToHex(red, green, blue, Name);
	}

	public static bool IHaveDemorgan(ExtPlayer player, bool withsmg = false)
	{
		return Spawn.IHaveDemorgan(player, withsmg);
	}

	public static string RainbowExploit(string message)
	{
		return Spawn.RainbowExploit(message);
	}

	private static void StartAnticheatLoop()
	{
		if (Trigger.SetLifecycleTask(async (CancellationToken ct) =>
		{
			while (!ct.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(500, ct);
					RequestAnticheatTick();
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch (Exception arg)
				{
					Log.Write($"Anticheat loop exception: {arg}");
				}
			}
		}, -1, NeptuneEvo.Core.Admin.LifetimeToken, 0, TaskQueueWorkPolicy.DropTelemetry, "StartAnticheatLoop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2263) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Anticheat loop SetLifecycleTask admit rejected");
		}
	}

	private static void RequestAnticheatTick()
	{
		if (!WorldBootGate.ShouldPauseBackgroundWorkers)
		{
			if (Interlocked.CompareExchange(ref _anticheatBusy, 1, 0) != 0)
			{
				Interlocked.Exchange(ref _anticheatPending, 1);
			}
			else
			{
				Trigger.SetMainTaskCoalesced("anticheat.tick", AnticheatDrain, "RequestAnticheatTick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2298);
			}
		}
	}

	private static void AnticheatDrain()
	{
		bool flag = false;
		try
		{
			if (_anticheatPlayers == null)
			{
				_anticheatStarted = Environment.TickCount64;
				long num = MainThreadLagTracker.HeartbeatAgeMs();
				_anticheatQueueDelayMs = ((num > 0) ? Math.Max(0L, num - 500) : 0);
				long epochAtCycleStart = MainThreadLagTracker.BeginAnticheatCycle(_anticheatQueueDelayMs);
				MainThreadLagTracker.Heartbeat();
				TeleportDetectMonitor.BeginAnticheatTickCycle(_anticheatQueueDelayMs, epochAtCycleStart);
				_anticheatCycleOpen = true;
				_anticheatPlayers = CapturePeriodicPoolPlayers().Players;
				_anticheatCursor = 0;
			}
			List<ExtPlayer> anticheatPlayers = _anticheatPlayers;
			long num2 = Environment.TickCount64 + 40;
			while (_anticheatCursor < anticheatPlayers.Count)
			{
				AnticheatTickPlayer(anticheatPlayers[_anticheatCursor++]);
				if (Environment.TickCount64 >= num2 && _anticheatCursor < anticheatPlayers.Count)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				if (_anticheatCycleOpen)
				{
					TeleportDetectMonitor.EndAnticheatTickCycle();
					VehicleSlapperDetectMonitor.Tick();
					long durationMs = Environment.TickCount64 - _anticheatStarted;
					MainThreadLagTracker.EndAnticheatCycle(_anticheatQueueDelayMs, durationMs);
					MainThreadLagTracker.ClearAnticheatCycleSuppress();
					_anticheatCycleOpen = false;
				}
				_anticheatPlayers = null;
				_anticheatCursor = 0;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Anticheat drain exception: {arg}");
			if (_anticheatCycleOpen)
			{
				try
				{
					TeleportDetectMonitor.EndAnticheatTickCycle();
				}
				catch
				{
				}
				try
				{
					long durationMs2 = Environment.TickCount64 - _anticheatStarted;
					MainThreadLagTracker.EndAnticheatCycle(_anticheatQueueDelayMs, durationMs2);
					MainThreadLagTracker.ClearAnticheatCycleSuppress();
				}
				catch
				{
				}
				_anticheatCycleOpen = false;
			}
			_anticheatPlayers = null;
			_anticheatCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				MainThreadDispatcher.EnqueueBackground("anticheat.drain", AnticheatDrain, "anticheat.drain");
			}
			else
			{
				Interlocked.Exchange(ref _anticheatBusy, 0);
				if (Interlocked.Exchange(ref _anticheatPending, 0) == 1)
				{
					RequestAnticheatTick();
				}
			}
		}
	}

	private static void AnticheatTickPlayer(ExtPlayer player)
	{
		try
		{
			if (!SafeEntityExists(player))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (player.Dimension == 0 && player.CharacterData == null && player.Position.X != 0f)
			{
				if (sessionData == null || !sessionData.LoggedIn || player.IsAccountData())
				{
					return;
				}
				NAPI.Util.ConsoleOutput($"[ANTICHEAT] Suspicious player: {player.Name} ({player.Id}), kicked.");
				Trigger.Kick(player);
			}
			StationaryShieldService.TrackVehicleMovement(player);
			TeleportDetectMonitor.Tick(player);
			if (sessionData != null)
			{
				DeviceIdentity.TickSerialCheck(player, sessionData);
				DeviceIdentity.TickDeviceRecheck(player, sessionData);
			}
			if (sessionData != null && sessionData.AdminData.VanishMode && !sessionData.AdminData.VanishFreeFly)
			{
				AdminVanish.FollowTick(player);
			}
			if (sessionData != null && sessionData.AdminData.SpMode)
			{
				AdminSP.FollowTick(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Anticheat check exception for player: {arg}");
		}
	}

	private static void InitializeMinimalHandshake()
	{
		JsonDefaults.Install();
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		HostNoise.Install();
		HostNoise.TrySetConsoleUtf8Encoding();
		Thread.CurrentThread.Name = "Main";
		Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
		Entities.Players.CreateEntity = (NetHandle netHandle) => new ExtPlayer(netHandle);
		Entities.Vehicles.CreateEntity = (NetHandle netHandle) =>
		{
			ExtVehicle extVehicle = new ExtVehicle(netHandle);
			VehicleWorldSnapshotCache.Register(extVehicle);
			return extVehicle;
		};
		Entities.Peds.CreateEntity = (NetHandle netHandle) => new ExtPed(netHandle);
		Entities.Objects.CreateEntity = (NetHandle netHandle) => new ExtObject(netHandle);
		Entities.Colshapes.CreateEntity = (NetHandle netHandle) => new ExtColShape(netHandle);
		Entities.Blips.CreateEntity = (NetHandle netHandle) => new ExtBlip(netHandle);
		Entities.Checkpoints.CreateEntity = (NetHandle netHandle) => new ExtCheckpoint(netHandle);
		Entities.DummyEntities.CreateEntity = (NetHandle netHandle) => new ExtDummyEntity(netHandle);
		Entities.Markers.CreateEntity = (NetHandle netHandle) => new ExtMarker(netHandle);
		Entities.Pickups.CreateEntity = (NetHandle netHandle) => new ExtPickup(netHandle);
		Entities.TextLabels.CreateEntity = (NetHandle netHandle) => new ExtTextLabel(netHandle);
		NAPI.Server.SetAutoSpawnOnConnect(value: false);
		NAPI.Server.SetAutoRespawnAfterDeath(value: false);
		WorldBootGate.Begin("serverInit", "fractionSpawn", "houses");
		MemoryProbe.Checkpoint("handshake.end");
	}

	private static void InitializeBootstrapSettings()
	{
		LoadServerSettings();
		Log.Write(BuildIdentity + " evoPath=" + typeof(Main).Assembly.Location + " sdkPath=" + typeof(MainThreadDispatcher).Assembly.Location);
		NAPI.Server.SetCommandErrorMessage("Команда не найдена!");
		NAPI.Server.SetGlobalDefaultCommandMessages(value: true);
		NAPI.Server.SetDefaultSpawnLocation(new Vector3(385.223755, -752.47345, 26.4760361));
		NAPI.Server.SetGlobalServerChat(value: false);
		MemoryProbe.LogGcMode();
	}

	private static void InitializeBootstrapEvents()
	{
		MemoryProbe.Checkpoint("events.discovery.begin");
		CustomEventManager.Initialize();
		MemoryProbe.Checkpoint("events.discovery.end");
		MemoryProbe.Checkpoint("bootstrap.end");
		if (Trigger.SetDefaultTask((CancellationToken ct) =>
		{
			CheckPreviousShutdown();
			return Task.CompletedTask;
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InitializeBootstrapEvents", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2469) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("CheckPreviousShutdown admit rejected");
		}
	}

	private static bool RunCoreInitializeStep(int step)
	{
		try
		{
			switch (step)
			{
			case 0:
			{
				StartAnticheatLoop();
				Library.Init();
				IdentityBootstrap.Init();
				NeptuneEvo.VehicleData.LocalData.Repository.Init();
				MysqlSettings mainDB = Settings.ReadAsync("mainDB", new MysqlSettings());
				Task.Factory.StartNew(() =>
				{
					DateTime utcNow = DateTime.UtcNow;
					try
					{
						Log.Write("SQL boot backup begin");
						BackupSql.Backup(mainDB);
						Log.Write($"SQL boot backup end elapsed={(DateTime.UtcNow - utcNow).TotalSeconds:0.0}s");
					}
					catch (Exception arg)
					{
						Log.Write($"SQL boot backup Exception: {arg}");
					}
				}, TaskCreationOptions.LongRunning);
				MySQL.Init();
				LinqServerDbFactory.ConfigureFromMysqlSettings(mainDB);
				Configuration.RetryPolicy.Factory = (DataConnection _) => new MySqlRetryPolicy();
				DataConnection.TurnTraceSwitchOn();
				DataConnection.WriteTraceLine = (string message, string category, TraceLevel level) =>
				{
					if (IsStartGameMode && Thread.CurrentThread.Name == "Main")
					{
						try
						{
							using StreamWriter streamWriter = new StreamWriter("mainDB.txt", append: true, Encoding.UTF8);
							streamWriter.Write($"[{DateTime.Now}] 1-----------------1\r\n");
							streamWriter.Write(message + "\r\n");
							streamWriter.Write($"[{DateTime.Now}] 2-----------------2\r\n\n");
							streamWriter.Close();
						}
						catch (Exception ex4)
						{
							Timers.Log.Write("SaveMainDB Exception: " + ex4.ToString());
						}
					}
				};
				using (ServerBD serverBD = ServerDb.OpenMain())
				{
					try
					{
						Log.Write($"Connect to Main DataBase - {serverBD.Accounts.Count()}");
						SyncCharactersAutoIncrement();
						MainThreadDispatcher.WaitWithPump(Customization.RepairIsCreatedFlags(serverBD));
					}
					catch
					{
						Log.Write("No Connect To Main DataBase");
					}
				}
				foreach (Mysql other in mainDB.OtherList)
				{
					using ServerBD serverBD2 = ServerDb.Open(other.Name);
					try
					{
						Log.Write($"Connect to {other.Name} DataBase - {serverBD2.Accounts.Count()}");
					}
					catch
					{
						Log.Write("No Connect To " + other.Name + " DataBase");
					}
				}
				using (ConfigBD configBD = ServerDb.OpenConfig())
				{
					try
					{
						Log.Write($"Connect to Main Config - {configBD.ClothesFemaleTops.Count()}");
					}
					catch
					{
						Log.Write("No Connect To Main Config");
					}
				}
				Log.Write("Initiating pre-start database cleanup...");
				MemoryProbe.Checkpoint("PreStartCleanup.begin");
				TaskCompletionSource<bool> preStartTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
				if (Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						await PerformPreStartCleanup().ConfigureAwait(continueOnCapturedContext: false);
						preStartTcs.TrySetResult(result: true);
					}
					catch (Exception exception)
					{
						preStartTcs.TrySetException(exception);
					}
				}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "RunCoreInitializeStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2587) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("PreStartCleanup SetBulkTask admit rejected", nLog.Type.Error);
					preStartTcs.TrySetException(new InvalidOperationException("PreStartCleanup admit rejected"));
				}
				DeferredPreStartCleanupTask = preStartTcs.Task;
				using (WebSiteBD webSiteBD = ServerDb.OpenWebSite())
				{
					try
					{
						Log.Write($"Connect to WebSiteBD - {webSiteBD.Verifyconfirm.Count()}");
						webSiteBD.Verifyconfirm.Where((Verifyconfirms vc) => vc.ServerId == ServerNumber).Delete();
						webSiteBD.Execute("DELETE h FROM verifyconfirmhandler h\r\nLEFT JOIN verifyconfirm v ON v.hash = h.hash\r\nWHERE v.hash IS NULL");
					}
					catch
					{
						Log.Write("No Connect To Main Config");
					}
				}
				Timers.Init();
				HelperThread.Start();
				NeptuneEvo.Core.GameLog.DisconnectAll();
				try
				{
					MainThreadDispatcher.WaitWithPump(EconomySchemaValidator.ValidateOrThrowAsync());
				}
				catch (Exception ex2)
				{
					Log.Write("Economy schema validation failed: " + ex2.Message, nLog.Type.Error);
					throw;
				}
				Economy.Init();
				Economy.ApplyJobPayoutNorms();
				return false;
			}
			case 1:
				MainThreadDispatcher.WaitWithPump(DeferredPreStartCleanupTask ?? Task.CompletedTask);
				DeferredPreStartCleanupTask = null;
				MemoryProbe.Checkpoint("PreStartCleanup.done");
				Log.Write("Pre-start required deletes finished. Proceeding with server startup..." + MemoryProbe.TakeStepMsSuffix());
				return false;
			case 2:
			{
				ServerBootCoordinator.Stage("inventory.begin");
				MemoryProbe.Checkpoint("InitItems.begin");
				TaskCompletionSource<bool> initItemsTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
				if (Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						await InventoryItemRetirement.NormalizeAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.Chars.Repository.InitItems();
						initItemsTcs.TrySetResult(result: true);
					}
					catch (Exception exception)
					{
						initItemsTcs.TrySetException(exception);
					}
				}, null, default, 2700000, TaskQueueWorkPolicy.SingleFlightJoin, "RunCoreInitializeStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2688) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("InitItems SetBulkTask admit rejected", nLog.Type.Error);
					initItemsTcs.TrySetException(new InvalidOperationException("InitItems admit rejected"));
				}
				DeferredInitItemsTask = initItemsTcs.Task;
				BusinessManager.InitVehInfo();
				ClothesComponents.BootBlocking();
				MainThreadDispatcher.WaitWithPump(NeptuneEvo.Chars.Repository.InitRoulette());
				MemoryProbe.Checkpoint("InitRoulette.done");
				MainThreadDispatcher.WaitWithPump(DeferredInitItemsTask ?? Task.CompletedTask);
				DeferredInitItemsTask = null;
				MemoryProbe.Checkpoint("InitItems.done");
				NeptuneEvo.Players.Queue.Repository.Start();
				MainThreadDispatcher.WaitWithPump(Task.Run(() => DisconnectSaveJournal.RecoverBeforeLoginAsync()));
				MainThreadDispatcher.WaitWithPump(NeptuneEvo.MoneySystem.Bank.Init());
				MemoryProbe.Checkpoint("Bank.Init.done");
				try
				{
					PlayerSaveCoordinator.StartProjectionRetries();
					PayDay.RegisterOutboxHandlers();
					InventoryDomainService.Register();
					FamilyWarehouses.Register();
					PoliceEvidenceService.Register();
					NeptuneEvo.Players.Phone.Settings.Repository.RegisterSimEffects();
					CreatorManager.RegisterAppearanceEffects();
					NeptuneEvo.Character.Change.Repository.RegisterNameEffects();
					NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.RegisterPledgeEffects();
					Wedding.RegisterEffects();
					SmsBattlePassDelivery.Register();
					EconomyEffects.Start();
					EconomyLedger.Start();
					PropertyOwnershipRecovery.Start();
					ItemDropStore.StartExpiryWorker();
					TradeSessionStore.StartExpiryWorker();
					EconomyReconciliation.Start();
					EconomyOpsRetention.Start();
					CharacterWipeExecutor.Register();
					CharacterWipeJobs.Start();
					BetEscrow.StartRecovery();
				}
				catch (Exception ex)
				{
					Log.Write("Economy recovery start failed: " + ex.Message, nLog.Type.Error);
					throw;
				}
				BusinessManager.InitBusProducts();
				BusinessManager.GenerateVehiclesJson();
				NeptuneEvo.ShopSupply.Repository.EnsureCurrentPeriod();
				return false;
			}
			default:
			{
				ServerBootCoordinator.Stage("business.begin");
				BusinessManager.Init();
				MemoryProbe.Checkpoint("BusinessManager.Init.done");
				TaskCompletionSource<bool> reconcileTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
				if (Trigger.SetBulkTask(async (CancellationToken ct) =>
				{
					try
					{
						PropertyOwnerHelper.ReconcileAllDisplayOwners();
						reconcileTcs.TrySetResult(result: true);
					}
					catch (Exception exception)
					{
						reconcileTcs.TrySetException(exception);
					}
				}, null, default, 600000, TaskQueueWorkPolicy.SingleFlightJoin, "RunCoreInitializeStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 2767) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("ReconcileAllDisplayOwners SetBulkTask admit rejected", nLog.Type.Warn);
					reconcileTcs.TrySetException(new InvalidOperationException("ReconcileAllDisplayOwners admit rejected"));
				}
				MainThreadDispatcher.WaitWithPump(reconcileTcs.Task);
				VehicleManager.Init();
				VehicleManager.StartVehicleDeletionRetries();
				MemoryProbe.Checkpoint("VehicleManager.Init.done");
				ServerBootCoordinator.Stage("runtime.begin");
				NeptuneEvo.Players.Phone.Forbes.Repository.UpdateData();
				ReportSys.Init();
				MainThreadDispatcher.WaitWithPump(LsNewsSystem.Init());
				EventSys.Init();
				Festive.Init();
				NeptuneEvo.Events.SpawnedProps.Repository.Initialize();
				fTable.Init();
				Casino.OnResourceStart();
				TraceCoinsExchange.OnResourceStart();
				Blackjack.Init();
				Horses.init();
				LuckyWheel.Init();
				NeptuneEvo.Chars.Repository.ChangeAutoNumberInit();
				ElectionsSystem.OnResourceStart();
				Island.Init();
				InitDoorsControl();
				NeptuneEvo.Database.Models.Repository.InitSave();
				InventoryWriteChannel.Start();
				TaskQueue.Start();
				MainThreadFreezeWatchdog.SetQueueDepthProviders(() => TaskQueue.Depth, () => InventoryWriteChannel.Depth);
				MainThreadFreezeWatchdog.SetTransitionHandler(OnMainThreadHealthTransition);
				MainThreadFreezeWatchdog.Start();
				Timers.Start("mainSchedulerPulse", 1000, () =>
				{
					MainThreadFlightTracker.TouchSchedulerPulse();
				}, isnapitask: true);
				StartQueueDepthLogger();
				WorldBootGate.RunWhenReady(() =>
				{
					Timers.StartOnce("bootQueueTopDump", 30000, () =>
					{
						try
						{
							MainThreadLagTracker.LogTopQueueDelays();
						}
						catch (Exception arg)
						{
							Log.Write($"bootQueueTopDump Exception: {arg}");
						}
					});
				});
				IsStartGameMode = true;
				MemoryProbe.Checkpoint("Initialize.end");
				AppDomain.CurrentDomain.ProcessExit += (object? o, EventArgs e) =>
				{
					try
					{
						if (NeptuneEvo.Core.Admin.AllowCleanShutdownMarker && WorkerLifecycle.ActiveCount == 0 && PlayerSaveCoordinator.ProjectionPendingCount == 0 && PlayerSaveCoordinator.ProjectionInFlightCount == 0 && !PlayerSaveCoordinator.ProjectionRetryWorkerRunning && Wedding.PendingOperationCount == 0 && NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount == 0 && DurableDisconnectSave.PendingCount == 0 && DurableDisconnectSave.InFlightCount == 0 && DurableWorkRegistry.PendingCount == 0 && DurableWorkRegistry.LoginPendingCount == 0 && DurableWorkRegistry.TerminalCount == 0 && TaskQueue.Depth == 0 && TaskQueue.AsyncInFlight == 0)
						{
							WriteCleanShutdownMarker();
						}
					}
					catch (Exception ex4)
					{
						Log.Write("OnProcessExit: " + ex4.ToString());
					}
				};
				return true;
			}
			}
		}
		catch (Exception ex3)
		{
			Log.Write("Main Exception: " + ex3.ToString());
			throw;
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void OnResourceStopWriteCleanShutdown()
	{
		try
		{
			ServerBootCoordinator.Stop();
			NeptuneEvo.Core.Admin.CancelLifetimeWorkers();
			PayDay.StopDeferredDrains();
			ServerTimers.StopDeferredDrains();
			LsNewsSystem.StopDeferredDrains();
			Trigger.StopRangeEventDrain();
			SlotRepairBatch.StopRetryTimer();
			DurableDisconnectSave.StopRetryTimer();
			PlayerSaveCoordinator.StopProjectionRetries();
			if (DurableDisconnectSave.ReportShutdownUnsaved() > 0 || WorkerLifecycle.ActiveCount > 0 || PlayerSaveCoordinator.ProjectionPendingCount > 0 || PlayerSaveCoordinator.ProjectionInFlightCount > 0 || PlayerSaveCoordinator.ProjectionRetryWorkerRunning || Wedding.PendingOperationCount > 0 || NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount > 0 || DurableDisconnectSave.InFlightCount > 0 || DurableWorkRegistry.PendingCount > 0 || DurableWorkRegistry.LoginPendingCount > 0 || DurableWorkRegistry.TerminalCount > 0 || TaskQueue.Depth > 0 || TaskQueue.AsyncInFlight > 0)
			{
				NeptuneEvo.Core.Admin.AllowCleanShutdownMarker = false;
			}
			if (PlayerSaveCoordinator.ProjectionPendingCount > 0 || WorkerLifecycle.ActiveCount > 0 || PlayerSaveCoordinator.ProjectionInFlightCount > 0 || PlayerSaveCoordinator.ProjectionRetryWorkerRunning || Wedding.PendingOperationCount > 0 || NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount > 0)
			{
				Log.Write($"ResourceStop character operations workers={WorkerLifecycle.ActiveCount} projections={PlayerSaveCoordinator.ProjectionPendingCount} inFlight={PlayerSaveCoordinator.ProjectionInFlightCount} worker={PlayerSaveCoordinator.ProjectionRetryWorkerRunning} weddings={Wedding.PendingOperationCount} pledges={NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.PendingPledgeOperationCount}", nLog.Type.Warn);
			}
			if (NeptuneEvo.Core.Admin.AllowCleanShutdownMarker)
			{
				WriteCleanShutdownMarker();
			}
		}
		catch (Exception arg)
		{
			NeptuneEvo.Core.Admin.AllowCleanShutdownMarker = false;
			Log.Write($"OnResourceStopWriteCleanShutdown Exception: {arg}");
		}
	}

	private static void CheckPreviousShutdown()
	{
		try
		{
			string path = AppDomain.CurrentDomain.BaseDirectory ?? ".";
			string text = Path.Combine(path, "neptuneevo.freeze-report.json");
			string path2 = Path.Combine(path, "neptuneevo.health.json");
			string cleanShutdownMarkerPath = CleanShutdownMarkerPath;
			if (File.Exists(cleanShutdownMarkerPath))
			{
				File.Delete(cleanShutdownMarkerPath);
				if (File.Exists(text))
				{
					Log.Write("Previous freeze report kept after clean marker: " + text, nLog.Type.Warn);
				}
				try
				{
					if (File.Exists(path2))
					{
						File.Delete(path2);
					}
					return;
				}
				catch
				{
					return;
				}
			}
			if (File.Exists(text))
			{
				string text2 = "(unreadable)";
				try
				{
					text2 = File.ReadAllText(text);
				}
				catch
				{
				}
				if (TryGetFreezeReportAge(text2, out var age) && age > StaleFreezeReportMaxAge)
				{
					Log.Write($"Stale previous freeze report ignored age={age.TotalHours:0.0}h report={text} body={TruncateForLog(text2, 400)}");
				}
				else
				{
					Log.Write("Previous run ended via watchdog freeze report=" + text + " body=" + TruncateForLog(text2, 800), nLog.Type.Error);
					SendDiscordAlert("[MainFreeze] recovered after watchdog freeze; report=" + text);
				}
				try
				{
					string text3 = text + ".prev";
					if (File.Exists(text3))
					{
						File.Delete(text3);
					}
					File.Move(text, text3);
				}
				catch
				{
					try
					{
						File.Delete(text);
					}
					catch
					{
					}
				}
				try
				{
					if (File.Exists(path2))
					{
						File.Delete(path2);
					}
					return;
				}
				catch
				{
					return;
				}
			}
			string text4 = null;
			try
			{
				if (File.Exists(path2))
				{
					text4 = File.ReadAllText(path2);
				}
			}
			catch
			{
			}
			string text5 = "";
			long num = -1L;
			try
			{
				if (!string.IsNullOrEmpty(text4))
				{
					JObject jObject = JObject.Parse(text4);
					text5 = jObject.Value<string>("State") ?? "";
					num = jObject.Value<long?>("MainHeartbeatAgeMs") ?? (-1);
				}
			}
			catch
			{
			}
			try
			{
				if (File.Exists(path2))
				{
					File.Delete(path2);
				}
			}
			catch
			{
			}
			if (string.Equals(text5, "Frozen", StringComparison.OrdinalIgnoreCase))
			{
				Log.Write($"Previous run left Frozen health without freeze-report (mainHbAge={num}ms). Treating as unclean freeze stop.", nLog.Type.Error);
			}
			else if (!string.IsNullOrEmpty(text5))
			{
				Log.Write($"Previous run stopped without clean-shutdown marker (unclean stop, not freeze; lastHealth={text5} mainHbAge={num}ms).");
			}
			else
			{
				Log.Write("Previous run stopped without clean-shutdown marker and without health file.", nLog.Type.Warn);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CheckPreviousShutdown Exception: {arg}");
		}
	}

	private static bool TryGetFreezeReportAge(string body, out TimeSpan age)
	{
		age = TimeSpan.Zero;
		if (string.IsNullOrWhiteSpace(body))
		{
			return false;
		}
		try
		{
			string text = JObject.Parse(body).Value<string>("Utc");
			if (string.IsNullOrEmpty(text) || !DateTime.TryParse(text, null, DateTimeStyles.RoundtripKind, out var result))
			{
				return false;
			}
			if (result.Kind == DateTimeKind.Unspecified)
			{
				result = DateTime.SpecifyKind(result, DateTimeKind.Utc);
			}
			age = DateTime.UtcNow - result.ToUniversalTime();
			return age >= TimeSpan.Zero;
		}
		catch
		{
			return false;
		}
	}

	private static string TruncateForLog(string text, int max)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		text = text.Replace('\r', ' ').Replace('\n', ' ');
		if (text.Length > max)
		{
			return text.Substring(0, max) + "…";
		}
		return text;
	}

	private static void OnMainThreadHealthTransition(MainThreadHealthState from, MainThreadHealthState to, string detail)
	{
		switch (to)
		{
		case MainThreadHealthState.Frozen:
			MainThreadDispatcher.SetRecoveryDrain(active: true);
			MaybeSendMainFreezeDiscordAlert($"[MainFreeze] FROZEN from={from} {detail} flight={MainThreadFlightTracker.CurrentFlight()}");
			return;
		default:
			if (from != MainThreadHealthState.Frozen || to != MainThreadHealthState.Healthy)
			{
				break;
			}
			goto case MainThreadHealthState.Recovered;
		case MainThreadHealthState.Recovered:
			MainThreadDispatcher.SetRecoveryDrain(active: false);
			MaybeSendMainFreezeDiscordAlert($"[MainFreeze] RECOVERED from={from} to={to} {detail}");
			return;
		}
		if (to == MainThreadHealthState.Healthy)
		{
			MainThreadDispatcher.SetRecoveryDrain(active: false);
			if (from != MainThreadHealthState.Healthy)
			{
				MainThreadLagTracker.ResetWindow();
			}
		}
	}

	private static void MaybeSendMainFreezeDiscordAlert(string message)
	{
		long tickCount = Environment.TickCount64;
		long num = Interlocked.Read(in _lastMainFreezeAlertTick);
		if (tickCount - num >= MainThreadFreezeWatchdog.AlertCooldownMs && Interlocked.CompareExchange(ref _lastMainFreezeAlertTick, tickCount, num) == num)
		{
			SendDiscordAlert(message);
		}
	}

	private static void WriteCleanShutdownMarker()
	{
		try
		{
			File.WriteAllText(CleanShutdownMarkerPath, ServerTime.NowMsk.ToString("o"));
		}
		catch
		{
		}
	}

	private static void StartQueueDepthLogger()
	{
		Timers.Start("queueDepthLog", 60000, () =>
		{
			try
			{
				int depth = TaskQueue.Depth;
				int depth2 = InventoryWriteChannel.Depth;
				string text = MainThreadLagTracker.ExportWindowSummary(resetWindow: false);
				string text2 = MainThreadLagTracker.FormatTopQueueSources();
				string text3 = MainThreadLagTracker.FormatTopDurationSources();
				MainThreadDispatcher.DispatcherWindowSnapshot dispatcherWindowSnapshot = MainThreadDispatcher.ExportWindowAndReset();
				InventoryWriteChannel.InventoryChannelWindowSnapshot inventoryChannelWindowSnapshot = InventoryWriteChannel.ExportWindowAndReset();
				string text4 = PlayerWorldSnapshotCache.ExportStaleWindowAndReset();
				string text5 = VehicleWorldSnapshotCache.ExportStaleWindowAndReset();
				long droppedCount = AsyncEventLog.DroppedCount;
				long logTruncatedCount = AsyncEventLog.LogTruncatedCount;
				long transportChunkedCount = AsyncEventLog.TransportChunkedCount;
				long transportDroppedCount = AsyncEventLog.TransportDroppedCount;
				if (MainThreadLagTracker.LogEnabled && (depth > 0 || depth2 > 0 || MainThreadLagTracker.LagActive || droppedCount > 0 || logTruncatedCount > 0 || transportChunkedCount > 0 || transportDroppedCount > 0 || dispatcherWindowSnapshot.CriticalDepth > 0 || dispatcherWindowSnapshot.BackgroundDepth > 0 || dispatcherWindowSnapshot.OverloadAdmissionsWindow > 0 || dispatcherWindowSnapshot.ThrottledProducersWindow > 0 || dispatcherWindowSnapshot.OverflowDepth > 0 || dispatcherWindowSnapshot.OverflowRejectedWindow > 0 || dispatcherWindowSnapshot.BackgroundRejectedWindow > 0 || inventoryChannelWindowSnapshot.TimeoutCount > 0))
				{
					Log.Write($"QueueDepth boot={ServerBootCoordinator.Phase} task={depth} sync={TaskQueue.SyncDepth} asyncQ={TaskQueue.AsyncDepth} busy={TaskQueue.BusyWorkers}/{TaskQueue.AliveWorkers} async={TaskQueue.AsyncInFlightWork}/{TaskQueue.MaxInFlight} {TaskQueue.FormatLaneSummary()} {TaskQueue.FormatInFlightSummary()} {TaskQueue.FormatTopCallers()} {LocationHydrationFlight.FormatMetrics()} durableSave={DurableDisconnectSave.FormatMetrics()} durableWork={DurableWorkRegistry.FormatMetrics()} sqlItems={depth2} droppedEvents={droppedCount} log_truncated={logTruncatedCount} transport_chunked={transportChunkedCount} transport_dropped={transportDroppedCount} mainHbAge={MainThreadFlightTracker.MainHeartbeatAgeMs()} health={MainThreadFreezeWatchdog.State} {text} {text2} {text3} {dispatcherWindowSnapshot} {inventoryChannelWindowSnapshot} {text4} {text5}", MainThreadLagTracker.LagActive ? nLog.Type.Warn : nLog.Type.Info);
				}
				MainThreadLagTracker.ResetWindow();
			}
			catch (Exception arg)
			{
				Log.Write($"QueueDepthLogger Exception: {arg}");
			}
		});
	}

	private static Vector3 ResolveVoidRescueSafe(CharacterData characterData, SessionData sessionData)
	{
		return SpawnPlacementResolver.ResolveVoidRescuePosition(characterData, sessionData?.LastVerifiedWorldPosition);
	}

	[CustomEvent("server.player.voidRescue")]
	public static void PlayerVoidRescue(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !characterData.IsSpawned)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.LoggedIn)
			{
				if (Spawn.IsSpawnHandshakeActive(sessionData))
				{
					Spawn.CompleteSpawnDuringHandshake(player, sessionData, characterData, "voidRescueDuringSpawn");
					return;
				}
				Vector3 position = (characterData.CurPosition = ResolveVoidRescueSafe(characterData, sessionData));
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, player.Dimension, instancedFullVoiceAndRadioReset: false);
				TeleportDetectMonitor.SetLastVerifiedWorldPosition(player, position);
				sessionData.LastVoidRescueAt = ServerTime.NowMsk;
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerVoidRescue Exception: " + ex.ToString());
		}
	}

	[CustomEvent("IsCompensation")]
	public static void Compensation(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			string coalesceKey = $"compensation:{characterData.UUID}";
			if (Trigger.SetDurabilityTask(async (CancellationToken ct) =>
			{
				_ = 7;
				try
				{
					AccountData accountData = player.GetAccountData();
					if (accountData != null)
					{
						characterData = player.GetCharacterData();
						if (characterData != null)
						{
							await using ServerBD db = ServerDb.OpenMain();
							int uuid = characterData.UUID;
							Compensations compensations = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from bc in db.Compensation
								where bc.UUID == uuid || (bc.AccountId ?? 0) == accountData.AccountId
								where bc.Toggled == true
								select bc);
							if (compensations != null)
							{
								int compensationId = compensations.AutoId;
								int money = compensations.Money;
								int donate = compensations.Donate;
								int itemId = compensations.ItemID;
								string itemData = compensations.Data;
								string title = compensations.Title;
								string text = compensations.Text;
								if ((money > 0 && !(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"compensation:money:{compensationId}", "compensation", "money", "character", uuid, money, $"Compensation({compensationId})").ConfigureAwait(continueOnCapturedContext: false))) || (donate > 0 && (accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue || !(await EconomyTraceCoins.TryApplyByAccountIdAsync($"compensation:tc:{compensationId}", "compensation", "donate", (int)accountData.AccountId, donate, player).ConfigureAwait(continueOnCapturedContext: false)))) || await db.Compensation.Where((Compensations bc) => bc.AutoId == compensationId && bc.Toggled == true).Set((Compensations bc) => bc.Toggled, value: false).UpdateAsync() != 1)
								{
									return;
								}
								if (itemId != 0)
								{
									if (!BodyArmorCatalog.IsBodyArmor((ItemId)itemId))
									{
										await NeptuneEvo.Chars.Repository.AddNewItemWarehouseAsync(player, (ItemId)itemId, 1, itemData).ConfigureAwait(continueOnCapturedContext: false);
									}
									else
									{
										int hp = 100;
										if (!string.IsNullOrEmpty(itemData) && int.TryParse(itemData, out var result))
										{
											hp = result;
										}
										ItemId itemId2 = (ItemId)itemId;
										await NeptuneEvo.Chars.Repository.AddNewItemWarehouseAsync(player, itemId2, 1, BodyArmorSerial.DonatePack(hp, BodyArmorCatalog.GetMaxArmor(itemId2))).ConfigureAwait(continueOnCapturedContext: false);
									}
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (itemId != 0)
									{
										NeptuneEvo.Core.GameLog.Money("system", $"player({characterData.UUID})", 1L, $"CompensationItem({itemId},{itemData})");
									}
									Dictionary<string, object> value = new Dictionary<string, object>
									{
										{ "Type", 0 },
										{ "Name", title },
										{ "Text", text }
									};
									ClientEvents.client_note_open(player, EventJson.Of(EventJson.From<ClientnoteOpenA0Payload>(value)));
								}, "Compensation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3267);
							}
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("Compensation Exception: " + ex.ToString());
				}
			}, coalesceKey, -1, default, 0, TaskQueueWorkPolicy.MustRun, "Compensation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3189) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void OnlineReward(ExtPlayer player, byte hours, int TraceCoinses)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				UpdateData.TraceCoins(player, TraceCoinses, "Вознаграждение за дневной онлайн");
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.BonusEverdayOnline, hours, TraceCoinses), ServerTime.NowMsk);
				EventSys.SendCoolMsg(player, "Система", "Награда за онлайн", LangFunc.GetText(LangType.Ru, DataName.BonusEverdayOnline, hours, TraceCoinses) ?? "", "", 10000);
				while (characterData.Achievements.Count <= 3)
				{
					characterData.Achievements.Add(item: false);
				}
				if (!characterData.Achievements[3])
				{
					characterData.Achievements[3] = true;
					Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TCBonus1), 30000);
					Notify.SendToKey(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TCBonus2), 30000, 21);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnlineReward Exception: " + ex.ToString());
		}
	}

	public static TimeInfo GetCurrencyTime(ExtPlayer? player, TimeInfo? Time)
	{
		if (Time == null)
		{
			return new TimeInfo();
		}
		AccountData accountData = ((player != null) ? player.GetAccountData() : null);
		DateTime nowMsk = ServerTime.NowMsk;
		int day = nowMsk.Day;
		int month = nowMsk.Month;
		int year = nowMsk.Year;
		if (Time.Year != year)
		{
			Time.Year = year;
			Time.YearTime = 0uL;
		}
		if (Time.Month != month)
		{
			Time.Month = month;
			Time.MonthTime = 0;
		}
		if (Time.Day != day)
		{
			Time.Day = day;
			Time.TodayTime = 0;
			Time.TodayActiveMinutes = 0;
			Time.FiveHourProgressMinutes = 0;
			if (player != null)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					characterData.PremiumDailyCaseDay = 0;
				}
				if (accountData != null)
				{
					NeptuneEvo.BattlePass.Repository.UpdateDay(player);
				}
			}
		}
		if (Time.Week != WeekInfo)
		{
			Time.Week = WeekInfo;
			Time.WeekTime = 0;
		}
		return Time;
	}

	public static void CheckMyBonusCode(ExtPlayer player, string bonuscode)
	{
		PromoCodesService.CheckMyBonusCode(player, bonuscode);
	}

	public static void CheckMyPromoCode(ExtPlayer player, bool sendstats = true)
	{
		PromoCodesService.CheckMyPromoCode(player, sendstats);
	}

	public static void payDayTrigger(bool withlottery)
	{
		PayDay.Run(withlottery);
	}

	[Command("heli")]
	public static void CMD_heli(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 8)
			{
				if (NeptuneEvo.Events.HeliCrash.Repository.IsHeliCrashActive())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "HeliCrash ещё активен — дождись конца ивента.", 4000);
				}
				else
				{
					NeptuneEvo.Events.HeliCrash.Repository.Create();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_heli Exception: " + ex.ToString());
		}
	}

	[Command("autorestart")]
	public void CMD_AutoRestart(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 6)
			{
				AutoRestart = !AutoRestart;
				if (!AutoRestart)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.AutoRRoff), 1500);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.AutoRRon), 1500);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_AutoRestart Exception: " + ex.ToString());
		}
	}

	[Command("build")]
	public void CMD_BUILD(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				Trigger.SendChatMessage(player, $"Сборка !{{#f39c12}}{Full}!{{#FFF}} запущена !{{#f39c12}}{StartDate}");
				Trigger.SendChatMessage(player, $"Дата компиляции: !{{#f39c12}}{CompileDate}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_BUILD Exception: " + ex.ToString());
		}
	}

	public static string StringToU16(string utf8String)
	{
		return utf8String;
	}

	public static List<ExtPlayer> GetPlayersInRadiusOfPosition(Vector3 position, float radius, uint dimension = 39999999u)
	{
		return PlayerLookup.GetPlayersInRadiusOfPosition(position, radius, dimension);
	}

	public static ExtPlayer? GetNearestPlayer(ExtPlayer player, int radius)
	{
		return PlayerLookup.GetNearestPlayer(player, radius);
	}

	public static ExtPlayer? GetPlayerByID(int id)
	{
		return PlayerLookup.GetPlayerByID(id);
	}

	public static ExtPlayer? GetPlayerByIDv2(int id)
	{
		return PlayerLookup.GetPlayerByIDv2(id);
	}

	public static ExtPlayer? GetPlayerByUUID(int UUID)
	{
		return PlayerLookup.GetPlayerByUUID(UUID);
	}

	public static void PlayerEnterInterior(ExtPlayer player, Vector3 pos)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.Follower != null)
			{
				ExtPlayer follower = sessionData.Follower;
				if (follower.IsCharacterData())
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(follower, pos);
					FractionCommands.ApplyCuffPresentation(follower);
					ClientEvents.setFollow(follower, true, player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayerEnterInterior Exception: " + ex.ToString());
		}
	}

	public static void OnAntiAnim(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.AntiAnimDown = true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnAntiAnim Exception: " + ex.ToString());
		}
	}

	[CustomEvent("OffAnim")]
	public static void OffAntiAnim(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData())
			{
				sessionData.AntiAnimDown = false;
				VoiceData voiceData = sessionData.VoiceData;
				if (voiceData.CallingState != "callMe" && voiceData.Target != null)
				{
					Trigger.PlayAnimation(player, "anim@cellphone@in_car@ds", "cellphone_call_listen_base", 49);
					Attachments.AddAttachment(player, Attachments.AttachmentsName.PhoneCall);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffAntiAnim Exception: " + ex.ToString());
		}
	}

	public static string GetLogDirectory()
	{
		return EventStats.GetLogDirectory();
	}

	public static Task SendDiscordAlert(string message)
	{
		return EventStats.SendDiscordAlert(message);
	}

	public static void ClearPlayerEventHistory(string playerName)
	{
		EventStats.ClearPlayerEventHistory(playerName);
	}

	public static string EscapeHtml(string text)
	{
		return EventStats.EscapeHtml(text);
	}

	public static void GetMemory(ExtPlayer player, string name)
	{
		EventStats.GetMemory(player, name);
	}

	public static void GetStats()
	{
		EventStats.GetStats();
	}

	public static bool SafeEntityExists([NotNullWhen(true)] Entity? entity)
	{
		if (entity == null)
		{
			return false;
		}
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("SafeEntityExists requires Main; use ExistsOnMainAsync");
		}
		try
		{
			return entity.Exists;
		}
		catch
		{
			return false;
		}
	}

	public static Task<bool> ExistsOnMainAsync(Entity? entity)
	{
		if (entity == null)
		{
			return Task.FromResult(result: false);
		}
		if (Trigger.IsOnMainThread)
		{
			return Task.FromResult(SafeEntityExists(entity));
		}
		return Trigger.RunOnMainThreadAsync(() => SafeEntityExists(entity), "ExistsOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3595);
	}

	public static Task RunOnMainAsync(Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return Trigger.RunOnMainThreadAsync(action, callerMember, callerFile, callerLine);
	}

	public static Task<T> RunOnMainAsync<T>(Func<T> func, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return Trigger.RunOnMainThreadAsync(func, callerMember, callerFile, callerLine);
	}

	public static Task<(bool Ok, string Name)> TryGetNameOnMainAsync(ExtPlayer? player)
	{
		if (player == null)
		{
			return Task.FromResult((false, string.Empty));
		}
		return Trigger.RunOnMainThreadAsync(() => (!SafeEntityExists(player)) ? (false, string.Empty) : (true, player.Name ?? string.Empty), "TryGetNameOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3616);
	}

	public static Task<(bool Ok, Vector3 Position)> TryGetPositionOnMainAsync(Entity? entity)
	{
		if (entity == null)
		{
			return Task.FromResult((false, new Vector3()));
		}
		return Trigger.RunOnMainThreadAsync(() => (!SafeEntityExists(entity)) ? (false, new Vector3()) : (true, entity.Position), "TryGetPositionOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3628);
	}

	public static Task<(bool Ok, bool InVehicle, ExtVehicle? Vehicle, string NumberPlate, float Health)> TryGetPlayerVehicleSnapshotOnMainAsync(ExtPlayer? player)
	{
		if (player == null)
		{
			return Task.FromResult<(bool, bool, ExtVehicle, string, float)>((false, false, null, string.Empty, 0f));
		}
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (!SafeEntityExists(player) || !player.IsInVehicle || player.Vehicle == null)
			{
				return ((bool, bool, ExtVehicle, string, float))(false, false, null, string.Empty, 0f);
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			return (extVehicle == null || !SafeEntityExists(extVehicle)) ? (false, true, null, string.Empty, 0f) : (true, true, extVehicle, extVehicle.NumberPlate ?? string.Empty, extVehicle.Health);
		}, "TryGetPlayerVehicleSnapshotOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3640);
	}

	public static T GetSharedData<T>(Entity entity, string key, T defaultValue = default(T))
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("GetSharedData requires Main; use GetSharedDataOnMainAsync");
		}
		try
		{
			if (entity == null)
			{
				return defaultValue;
			}
			if (!entity.Exists)
			{
				return defaultValue;
			}
			if (!entity.HasSharedData(key))
			{
				return defaultValue;
			}
			object sharedData = entity.GetSharedData<object>(key);
			if (sharedData == null)
			{
				return defaultValue;
			}
			if (sharedData is T result)
			{
				return result;
			}
			T val = NeptuneEvo.Utils.Repository.SafeConvert(sharedData, defaultValue);
			return (val != null) ? val : defaultValue;
		}
		catch
		{
			return defaultValue;
		}
	}

	public static Task<T> GetSharedDataOnMainAsync<T>(Entity entity, string key, T defaultValue = default(T))
	{
		if (Trigger.IsOnMainThread)
		{
			return Task.FromResult(GetSharedData(entity, key, defaultValue));
		}
		return Trigger.RunOnMainThreadAsync(() => GetSharedData(entity, key, defaultValue), "GetSharedDataOnMainAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Main.cs", 3677);
	}
}
