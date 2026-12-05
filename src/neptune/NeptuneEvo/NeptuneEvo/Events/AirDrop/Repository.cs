using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.AirDrop.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Events.AirDrop;

public class Repository : Script
{
	private sealed class Participant
	{
		public int Actor;

		public string Name = "";

		public int Generation;

		public DateTime Joined;

		public DateTime ImmuneUntil;

		public bool Eliminated;

		public bool PersonalRewardRolled;

		public DateTime OutsideSince;
	}

	private sealed class RewardLine
	{
		public ItemId Item;

		public int Count;

		public string Data = "";
	}

	private sealed class FortWinnerReward
	{
		public string Key = "";

		public int Uuid;

		public string Bag = "";

		public string Location = "";

		public int Count;

		public ItemId[] Items = Array.Empty<ItemId>();

		public RewardLine[] Loot = Array.Empty<RewardLine>();
	}

	private static readonly Dictionary<int, Participant> Participants = new Dictionary<int, Participant>();

	private static readonly HashSet<uint> ScoutHelicopters = new string[48]
	{
		"akula", "annihilator", "annihilator2", "buzzard", "buzzard2", "cargobob", "cargobob2", "cargobob3", "cargobob4", "frogger",
		"frogger2", "havok", "hunter", "maverick", "savage", "skylift", "supervolito", "supervolito2", "swift", "swift2",
		"valkyrie", "valkyrie2", "volatus", "seasparrow2", "seasparrow3", "conada", "conada2", "ec120", "r66", "ec135",
		"bell429", "ah6", "polmav", "polbuz", "polbuz1", "polbuz2", "polbuz3", "polbuz4", "polbuz5", "polbuz6",
		"buzzard2c", "froggerc", "maverickc", "supervolitoc", "supervolito2c", "swiftc", "volatusc", "sparrowc"
	}.Select(NAPI.Util.GetHashKey).ToHashSet();

	private static readonly Dictionary<int, (ExtVehicle Vehicle, int Seat)> Spectators = new Dictionary<int, (ExtVehicle, int)>();

	private static string? BattleTimer;

	private static DateTime LastBattleTick;

	private static DateTime OpenedAt;

	private static DateTime OpeningAt;

	private static bool Finishing;

	private static bool OpeningAccelerated;

	private static Guid BattleId;

	private static int BattleHour;

	private static float BattleRadius = 300f;

	private const float InnerRadius = 150f;

	private static readonly (ItemId Item, int Weight, int Min, int Max, bool Packed, bool? Government)[] RewardPool = new (ItemId, int, int, int, bool, bool?)[33]
	{
		(ItemId.AssaultRifleMk2, 1500, 5, 20, true, null),
		(ItemId.BullpupRifleMk2, 1500, 5, 20, true, null),
		(ItemId.PrecisionRifle, 150, 1, 1, false, null),
		(ItemId.APPistol, 600, 1, 1, false, null),
		(ItemId.CombatShotgun, 150, 1, 1, false, null),
		(ItemId.TearGas, 800, 10, 10, true, null),
		(ItemId.SmokeGrenade, 800, 10, 10, true, null),
		(ItemId.Flashbang, 800, 10, 10, true, null),
		(ItemId.BodyArmorHeavyCriminal, 4500, 1, 3, true, false),
		(ItemId.BodyArmorLightCriminal, 4500, 5, 15, true, false),
		(ItemId.BodyArmorHeavyService, 4500, 1, 3, true, true),
		(ItemId.BodyArmorLightService, 4500, 5, 15, true, true),
		(ItemId.ExpiredEpinephrine, 2250, 5, 25, true, false),
		(ItemId.ExpiredDefibrillator, 2250, 1, 3, true, false),
		(ItemId.Epinephrine, 2250, 5, 25, true, true),
		(ItemId.defibrillator, 2250, 1, 3, true, true),
		(ItemId.MilitaryBeaconBlue, 700, 1, 1, false, true),
		(ItemId.MilitaryBeaconGreen, 700, 1, 1, false, true),
		(ItemId.MilitaryBeaconRed, 700, 1, 1, false, true),
		(ItemId.MedicalMaterial, 500, 1000, 2500, false, null),
		(ItemId.TechnicalMaterial, 500, 1000, 2500, false, null),
		(ItemId.Material, 500, 1000, 2500, false, null),
		(ItemId.cClip, 1200, 20, 20, true, null),
		(ItemId.cGrip, 1200, 20, 20, true, null),
		(ItemId.cScope, 1200, 20, 20, true, null),
		(ItemId.cSuppressor, 1200, 20, 20, true, null),
		(ItemId.cFlashlight, 1200, 20, 20, true, null),
		(ItemId.EcuProgrammer, 420, 1, 4, false, false),
		(ItemId.WireCutters, 420, 1, 1, false, false),
		(ItemId.MilitaryBeaconBlue, 420, 3, 3, false, false),
		(ItemId.MilitaryBeaconGreen, 420, 3, 3, false, false),
		(ItemId.MilitaryBeaconRed, 420, 3, 3, false, false),
		(ItemId.Cocaine, 600, 20, 40, false, null)
	};

	private static readonly nLog Log = new nLog("Events.AirDrop");

	private const float ZoneRadius = 300f;

	private const float ZoneEnterSlack = 5f;

	private const float InteractDistance = 3f;

	private const uint AirDropDimension = 100u;

	private const int DimensionChangeCooldownMs = 2000;

	private static Dictionary<string, TeamData> TeamsInfo = new Dictionary<string, TeamData>();

	private static List<AirDropData> AirDropsData = new List<AirDropData>();

	public static byte AirDropEventStatus;

	private static uint CurrentAirDropEventId;

	private static DateTime AirDropEndEventTime = DateTime.Now;

	private static string? AirdropEndTimer;

	private static readonly Vector3[] AirDropsCentralPosition = new Vector3[16]
	{
		new Vector3(533.8417f, -2853.9033f, 5.0439f),
		new Vector3(-94.7341f, -2742.3428f, 5.0776f),
		new Vector3(583.1868f, -1886.0044f, 24.4381f),
		new Vector3(1547.1428f, -2124.2637f, 76.1501f),
		new Vector3(2355.1912f, 3160.8f, 47.1179f),
		new Vector3(-1103.4989f, -514.2198f, 34.2616f),
		new Vector3(-415.7538f, 1572.5934f, 354.3237f),
		new Vector3(2128.0352f, 2010.145f, 94.5839f),
		new Vector3(988.1143f, 2373.6924f, 50.2183f),
		new Vector3(2039.156f, 3428.6638f, 43.1077f),
		new Vector3(722.9143f, 4171.53f, 39.704f),
		new Vector3(2994.7253f, 4402.0615f, 68.9216f),
		new Vector3(746.6374f, 1199.8813f, 325.3085f),
		new Vector3(-414.9495f, 1162.6285f, 324.8367f),
		new Vector3(2770.312f, 1482.0264f, 23.5114f),
		new Vector3(-1.5429f, -1514.5319f, 28.6337f)
	};

	private static readonly IReadOnlyDictionary<int, Vector3[]> AirDropsPosition = AirDropsCentralPosition.Select((Vector3 position, int index) => (position: position, index: index)).ToDictionary(((Vector3 position, int index) point) => point.index, ((Vector3 position, int index) point) => new Vector3[1] { point.position });

	private const int notificationMinutes = 0;

	private static ExtBlip? warblip;

	public static List<ItemId> BadWeaponIds = new List<ItemId>
	{
		ItemId.SniperRifle,
		ItemId.MarksmanRifle,
		ItemId.MarksmanRifleMk2,
		ItemId.PrecisionRifle,
		ItemId.HeavySniper,
		ItemId.HeavySniperMk2
	};

	private const int SoundDevAdminLevel = 12;

	private const int SoundDevCooldownSeconds = 8;

	private static readonly Dictionary<int, DateTime> _soundDevCooldowns = new Dictionary<int, DateTime>();

	private static readonly object _soundDevCooldownLock = new object();

	private static int ParticipantLimit => Math.Clamp(Main.ServerSettings.AirDropParticipantLimit, 1, 1000);

	private static int FallingSeconds => Math.Clamp(Main.ServerSettings.AirDropFallingSeconds, 10, 600);

	private static int OpeningSeconds => Math.Clamp(Main.ServerSettings.AirDropAutoOpeningSeconds, 10, 1200);

	private static int ActivationSeconds => Math.Clamp(Main.ServerSettings.AirDropActivationSeconds, 10, OpeningSeconds);

	private static int OuterShrinkingSeconds => Math.Clamp(Main.ServerSettings.AirDropOuterShrinkingSeconds, 60, 1800);

	private static int ShrinkingSeconds => Math.Clamp(Main.ServerSettings.AirDropShrinkingSeconds, 60, 1800);

	public static bool AllowsRejoin(int hour)
	{
		return (Main.ServerSettings.AirDropRejoinHours ?? Array.Empty<int>()).Contains(hour);
	}

	public static bool IsSpectator(ExtPlayer player)
	{
		return Spectators.ContainsKey(player.GetUUID());
	}

	private static bool TrySpectate(ExtPlayer player)
	{
		if (IsPlayerToEvents(player) && AirDropEventStatus != 0 && AirDropsData.Count != 0 && player.Dimension == 0 && player.IsInVehicle && player.VehicleSeat == 0)
		{
			Vehicle vehicle = player.Vehicle;
			ExtVehicle vehicle2 = vehicle as ExtVehicle;
			if ((object)vehicle2 != null && vehicle2.Exists && ScoutHelicopters.Contains(vehicle2.Model))
			{
				VehicleLocalData? vehicleLocalData = vehicle2.GetVehicleLocalData();
				if (vehicleLocalData != null && !vehicleLocalData.IsDeath && IsNearCentralZone(player, AirDropsData[0].CentralPosition))
				{
					vehicle2.Dimension = 100u;
					vehicle2.SetSharedData("AIR_DROP_SPEC", true);
					foreach (ExtPlayer item in from occupant in NeptuneEvo.Character.Repository.GetPlayers()
						where occupant.Vehicle == vehicle2
						select occupant)
					{
						Spectators[item.GetUUID()] = (vehicle2, item.VehicleSeat);
						TeleportDetectMonitor.ChangeDimensionArmed(item, 100u);
						ClientEvents.client_AirDrop_isZone(item, new
						{
							inZone = true,
							spectator = true,
							radius = BattleRadius,
							opened = (OpenedAt != DateTime.MinValue)
						});
					}
					return true;
				}
			}
		}
		return false;
	}

	private static void LeaveSpectators(ExtVehicle vehicle)
	{
		foreach (ExtPlayer item in from occupant in NeptuneEvo.Character.Repository.GetPlayers()
			where Spectators.TryGetValue(occupant.GetUUID(), out (ExtVehicle, int) value) && value.Item1 == vehicle
			select occupant)
		{
			Spectators.Remove(item.GetUUID());
			if (item.Dimension == 100)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(item);
			}
			ClientEvents.client_AirDrop_isZone(item, new
			{
				inZone = false
			});
		}
		if (vehicle.Exists)
		{
			vehicle.Dimension = 0u;
			vehicle.ResetSharedData("AIR_DROP_SPEC");
		}
	}

	private static void UpdateSpectators()
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!Spectators.TryGetValue(player.GetUUID(), out (ExtVehicle, int) value))
			{
				continue;
			}
			if (value.Item1.Exists)
			{
				VehicleLocalData? vehicleLocalData = value.Item1.GetVehicleLocalData();
				if (vehicleLocalData != null && !vehicleLocalData.IsDeath)
				{
					CharacterData? characterData = player.GetCharacterData();
					if (characterData != null && characterData.IsAlive)
					{
						SessionData sessionData = player.GetSessionData();
						if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)
						{
							if (player.Vehicle != value.Item1)
							{
								VehicleManager.SafeSetIntoVehicle(player, value.Item1, value.Item2);
							}
							ClientEvents.client_AirDrop_isZone(player, new
							{
								inZone = true,
								spectator = true,
								radius = BattleRadius,
								opened = (OpenedAt != DateTime.MinValue)
							});
							continue;
						}
					}
				}
			}
			LeaveSpectators(value.Item1);
		}
	}

	public static bool IsScheduledHour(int hour)
	{
		if (hour >= 0 && hour < 24)
		{
			return hour % 4 == 0;
		}
		return false;
	}

	public static float RadiusAt(double elapsedSeconds, int shrinkingSeconds)
	{
		if (!(elapsedSeconds <= (double)OuterShrinkingSeconds))
		{
			return Math.Clamp(150f * (1f - (float)((elapsedSeconds - (double)OuterShrinkingSeconds) / (double)Math.Clamp(shrinkingSeconds, 60, 1800))), 5f, 150f);
		}
		return 300f - 150f * (float)Math.Clamp(elapsedSeconds / (double)OuterShrinkingSeconds, 0.0, 1.0);
	}

	private static bool CanJoinFraction(ExtPlayer player)
	{
		return MaterialSupplyRules.IsMajesticFraction(player.GetFractionId());
	}

	private static bool CanJoinFamily(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null && organizationData.Status && !organizationData.IsFrozen() && MaterialPerks.Has(organizationData.Id, "airDropCapture"))
		{
			return MaterialPerks.Has(organizationData.Id, "vehicleMaterials-bobcatxl");
		}
		return false;
	}

	private static string ParticipantName(ExtPlayer player)
	{
		if (!Participants.TryGetValue(player.GetUUID(), out Participant value))
		{
			return "";
		}
		return value.Name;
	}

	public static bool IsImmune(ExtPlayer player)
	{
		if (!IsSpectator(player))
		{
			if (player.Dimension == 100 && Participants.TryGetValue(player.GetUUID(), out Participant value) && !value.Eliminated)
			{
				return value.ImmuneUntil > DateTime.UtcNow;
			}
			return false;
		}
		return true;
	}

	public static bool IsWeaponAllowed(ExtPlayer player, int weapon)
	{
		if (!IsSpectator(player))
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.IsInAirDropZone)
			{
				return !WeaponRepository.IsSniperCaliberWeapon(weapon);
			}
			return true;
		}
		return false;
	}

	public static void OnAttack(ExtPlayer player)
	{
		if (Participants.TryGetValue(player.GetUUID(), out Participant value))
		{
			value.ImmuneUntil = DateTime.MinValue;
		}
	}

	private static void ResetBattle()
	{
		ExtVehicle[] array = Spectators.Values.Select(((ExtVehicle Vehicle, int Seat) spec) => spec.Vehicle).Distinct().ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			LeaveSpectators(array[num]);
		}
		Spectators.Clear();
		Participants.Clear();
		LastBattleTick = DateTime.MinValue;
		OpenedAt = DateTime.MinValue;
		OpeningAt = DateTime.MinValue;
		Finishing = false;
		OpeningAccelerated = false;
		BattleRadius = 300f;
		BattleId = Guid.NewGuid();
		BattleHour = ServerTime.NowMsk.Hour;
	}

	private static bool TryJoin(ExtPlayer player, int state)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.LoggedIn && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && player.Health > 0)
		{
			CharacterData? characterData = player.GetCharacterData();
			if (characterData != null && characterData.IsAlive && !MaterialCarryService.HasCarry(player) && !player.IsInVehicle && player.Dimension == 0 && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
			{
				CharacterData characterData2 = player.GetCharacterData();
				if (characterData2 != null && characterData2.DemorganTime == 0 && characterData2.ArrestTime == 0 && !Finishing)
				{
					Participants.TryGetValue(player.GetUUID(), out Participant value);
					bool flag = AllowsRejoin(BattleHour);
					if (OpenedAt != DateTime.MinValue || (!flag && (sessionData.AirDropLeftEventId == CurrentAirDropEventId || (value != null && value.Eliminated))))
					{
						ClientEvents.client_AirDrop_isZone(player, new
						{
							inZone = false,
							denied = true
						});
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вход в ВЗА закрыт; повторный вход после выхода или смерти запрещён", 5000);
						return false;
					}
					if (!IsNearCentralZone(player, AirDropsData[0].CentralPosition))
					{
						return false;
					}
					Vector3 centralPosition = AirDropsData[0].CentralPosition;
					float num = player.Position.X - centralPosition.X;
					float num2 = player.Position.Y - centralPosition.Y;
					if (num * num + num2 * num2 < 22500f)
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Войдите в ВЗА через внешнюю зону между 150 и 300 метрами", 5000);
						return false;
					}
					string text = "char_" + player.GetUUID();
					int num3 = NeptuneEvo.Chars.Repository.isBackpackItemsData(player);
					if (new string[2]
					{
						text,
						"backpack_" + num3
					}.Any((string id) => NeptuneEvo.Chars.Repository.ItemsData.Raw.TryGetValue(id, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2.Values.Any((ConcurrentDictionary<int, InventoryItemData> slots) => slots.Values.Any((InventoryItemData item) => item != null && item.Count > 0 && IsBannedEntryItem(item.ItemId)))))
					{
						ClientEvents.client_AirDrop_isZone(player, new
						{
							inZone = false,
							denied = true
						});
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для входа уберите снайперские винтовки, тепловизор и дрон из инвентаря", 5000);
						return false;
					}
					bool flag2 = CanJoinFraction(player);
					bool flag3 = CanJoinFamily(player);
					if ((state == 1 && value == null) & flag2 & flag3)
					{
						Trigger.OpenConfirmDialog(player, "AIR_DROP_SIDE", "Участвовать за семью? Подтвердить — семья, отменить — фракция.");
						return false;
					}
					int actor;
					if (value == null)
					{
						actor = ((state != 3 && (state != 1 || flag2)) ? (flag2 ? player.GetFractionId() : 0) : (flag3 ? (-player.GetOrganizationData().Id) : 0));
					}
					else
					{
						actor = ((value.Actor <= 0) ? ((flag3 && player.GetOrganizationData().Id == -value.Actor) ? value.Actor : 0) : ((flag2 && player.GetFractionId() == value.Actor) ? value.Actor : 0));
					}
					if (actor == 0)
					{
						return false;
					}
					if (Enumerable.Count(Participants.Values, (Participant participant) => participant.Actor == actor && !participant.Eliminated) >= ParticipantLimit && (value == null || value.Eliminated))
					{
						ClientEvents.client_AirDrop_isZone(player, new
						{
							inZone = false,
							denied = true
						});
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Лимит ВЗА: {ParticipantLimit} участников вашей стороны", 4000);
						return false;
					}
					Participants[player.GetUUID()] = new Participant
					{
						Actor = actor,
						Name = (Participants.Values.FirstOrDefault((Participant participant) => participant.Actor == actor)?.Name ?? ((actor > 0) ? player.GetFractionName() : (player.GetOrganizationData().Name + " [семья №" + -actor + "]"))),
						Generation = sessionData.SessionGeneration,
						Joined = DateTime.UtcNow,
						ImmuneUntil = DateTime.UtcNow.AddSeconds(5.0),
						PersonalRewardRolled = (value?.PersonalRewardRolled ?? false)
					};
					if (actor < 0 && Enumerable.Count(Participants.Values, (Participant participant) => participant.Actor == actor && !participant.Eliminated) == 11)
					{
						MaterialInfluence.Queue(actor, 5, "airdrop:team:" + BattleId.ToString("N"), "Более 10 участников семьи в ВЗА");
					}
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsBannedEntryItem(ItemId item)
	{
		bool flag = BadWeaponIds.Contains(item);
		if (!flag)
		{
			bool flag2 = (uint)(item - 617) <= 2u;
			flag = flag2;
		}
		return flag;
	}

	private static void Eliminate(ExtPlayer player)
	{
		if (Participants.TryGetValue(player.GetUUID(), out Participant value))
		{
			TryPersonalReward(player, value);
			value.Eliminated = true;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.AirDropLeftEventId = CurrentAirDropEventId;
			ClearAirDropHackSession(player, sessionData);
		}
	}

	private static void SendBattleState(ExtPlayer player)
	{
		ClientEvents.client_AirDrop_isZone(player, new
		{
			inZone = true,
			radius = BattleRadius,
			innerRadius = ((OpenedAt == DateTime.MinValue || (DateTime.UtcNow - OpenedAt).TotalSeconds < (double)OuterShrinkingSeconds) ? 150f : 0f),
			opened = (OpenedAt != DateTime.MinValue),
			openingSeconds = ((!(OpeningAt == DateTime.MinValue)) ? Math.Max(0, (int)(OpeningAt - DateTime.UtcNow).TotalSeconds) : 0)
		});
	}

	private static void ActivateOpening(ExtPlayer player, int dropId)
	{
		AirDropData drop = AirDropsData.FirstOrDefault((AirDropData airDropData) => airDropData.DropId == dropId);
		if (!CanActivateOpening(player, drop))
		{
			return;
		}
		Participant participant = Participants[player.GetUUID()];
		if (OpeningAt == DateTime.MinValue || OpeningAt > DateTime.UtcNow.AddSeconds(ActivationSeconds))
		{
			OpeningAt = DateTime.UtcNow.AddSeconds(ActivationSeconds);
			OpeningAccelerated = true;
			foreach (ExtPlayer item in from observer in NeptuneEvo.Character.Repository.GetPlayers()
				where observer.Dimension == 100
				select observer)
			{
				ClientEvents.client_updateAirdropHackStatus(item, false, 0);
			}
			MaterialInfluence.Queue(participant.Actor, 5, "airdrop:activate:" + BattleId.ToString("N"), "Активация ВЗА");
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Открытие ускорено. Награду получит последняя оставшаяся сторона", 5000);
	}

	private static bool CanActivateOpening(ExtPlayer player, AirDropData? drop)
	{
		if (drop != null && drop.Status == 2 && !OpeningAccelerated && OpenedAt == DateTime.MinValue && !Finishing && IsNearDrop(player, drop) && player.Dimension == 100 && player.Health > 0)
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && Participants.TryGetValue(player.GetUUID(), out Participant value) && !value.Eliminated)
			{
				return DateTime.UtcNow >= drop.DateTime.ToUniversalTime().AddSeconds(FallingSeconds);
			}
		}
		return false;
	}

	private static void BattleTick()
	{
		if (AirDropEventStatus == 0 || AirDropsData.Count == 0 || Finishing || (DateTime.UtcNow - LastBattleTick).TotalSeconds < 1.0)
		{
			return;
		}
		LastBattleTick = DateTime.UtcNow;
		AirDropData airDropData = AirDropsData[0];
		if (airDropData.Status == 2 && OpeningAt == DateTime.MinValue)
		{
			OpeningAt = airDropData.DateTime.ToUniversalTime().AddSeconds(FallingSeconds + OpeningSeconds);
		}
		if (OpenedAt == DateTime.MinValue && OpeningAt != DateTime.MinValue && DateTime.UtcNow >= OpeningAt)
		{
			OpenedAt = DateTime.UtcNow;
			AirDropEventStatus = 3;
			airDropData.AirdropLockHealth = 0;
		}
		BattleRadius = ((OpenedAt == DateTime.MinValue) ? 300f : RadiusAt((DateTime.UtcNow - OpenedAt).TotalSeconds, ShrinkingSeconds));
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!Participants.TryGetValue(player.GetUUID(), out Participant value) || value.Eliminated)
			{
				continue;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.SessionGeneration == value.Generation && player.Dimension == 100)
			{
				CharacterData? characterData = player.GetCharacterData();
				if (characterData != null && characterData.IsAlive && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && player.Health > 0 && !((value.Actor > 0) ? (player.GetFractionId() != value.Actor) : (player.GetOrganizationData()?.Id != -value.Actor)))
				{
					TryPersonalReward(player, value);
					if (OpenedAt != DateTime.MinValue)
					{
						float num = player.Position.X - airDropData.CentralPosition.X;
						float num2 = player.Position.Y - airDropData.CentralPosition.Y;
						if (num * num + num2 * num2 > BattleRadius * BattleRadius)
						{
							if (value.OutsideSince == DateTime.MinValue)
							{
								value.OutsideSince = DateTime.UtcNow;
							}
							if ((DateTime.UtcNow - value.OutsideSince).TotalSeconds >= 5.0)
							{
								AnticheatTac.SetPlayerHealth(player, Math.Max(0, player.Health - 20));
							}
						}
						else
						{
							value.OutsideSince = DateTime.MinValue;
						}
					}
					SendBattleState(player);
					continue;
				}
			}
			Eliminate(player);
			if (player.Dimension == 100)
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player);
			}
			if (sessionData != null)
			{
				sessionData.IsInAirDropZone = false;
			}
			ClientEvents.client_AirDrop_isZone(player, new
			{
				inZone = false
			});
		}
		UpdateSpectators();
		BroadcastAirDropTeamsInfo();
		if (OpenedAt != DateTime.MinValue)
		{
			if (Participants.Values.Any((Participant p) => !p.Eliminated))
			{
				TryFinishWinner();
			}
			else
			{
				StopAirDropEvent();
			}
		}
	}

	private static void TryPersonalReward(ExtPlayer player, Participant participant)
	{
		if (participant.PersonalRewardRolled || (DateTime.UtcNow - participant.Joined).TotalMinutes < 5.0)
		{
			return;
		}
		participant.PersonalRewardRolled = true;
		if (ThreadSafeRandom.Next(100) >= Math.Clamp(Main.ServerSettings.AirDropPersonalRewardChance, 0, 100))
		{
			return;
		}
		int uuid = player.GetUUID();
		string key = "fort:airdrop_winner:personal:" + BattleId.ToString("N") + ":" + uuid;
		FortWinnerReward reward = new FortWinnerReward
		{
			Key = key,
			Uuid = uuid,
			Bag = "warehouse_" + uuid,
			Location = "warehouse",
			Loot = new RewardLine[1]
			{
				new RewardLine
				{
					Item = ItemId.HealthKit,
					Count = 10
				}
			}
		};
		string payload = JsonConvert.SerializeObject(reward);
		EconomyGrants.ScheduleCharacterCredit(key + ":queue", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				return (await InventoryDomainService.ExecuteAsync(key + ":queue", "airdrop_personal_reward", uuid, InventoryWriteChannel.OrderedBagKeys(reward.Bag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "airdrop_personal_reward", key, payload).ConfigureAwait(continueOnCapturedContext: false);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
				}, payload, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false)).Ok;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	private static bool TryFinishWinner()
	{
		if (Finishing)
		{
			return true;
		}
		if (OpenedAt == DateTime.MinValue)
		{
			return false;
		}
		IGrouping<int, ExtPlayer>[] array = (from player in NeptuneEvo.Character.Repository.GetPlayers().Where((ExtPlayer player) =>
			{
				if (player.Exists && player.Dimension == 100 && player.Health > 0)
				{
					CharacterData? characterData = player.GetCharacterData();
					if (characterData != null && characterData.IsAlive)
					{
						SessionData sessionData = player.GetSessionData();
						if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && Participants.TryGetValue(player.GetUUID(), out Participant value))
						{
							return !value.Eliminated;
						}
					}
				}
				return false;
			})
			group player by Participants[player.GetUUID()].Actor).ToArray();
		if (array.Length != 1)
		{
			return false;
		}
		Finishing = true;
		int actor = array[0].Key;
		ExtPlayer extPlayer = array[0].First();
		string name = Participants[extPlayer.GetUUID()].Name;
		string bag = ((actor > 0) ? ("Fraction_" + actor) : ("Organization_" + -actor));
		string key = "fort:airdrop_winner:" + BattleId.ToString("N") + ":" + actor;
		FortWinnerReward reward = new FortWinnerReward
		{
			Key = key,
			Uuid = extPlayer.GetUUID(),
			Bag = bag,
			Location = ((actor > 0) ? "Fraction" : "Organization"),
			Loot = GenerateLoot(actor, EnsureTeam(name)?.TeamFrags ?? 0)
		};
		Guid battle = BattleId;
		string payload = JsonConvert.SerializeObject(reward);
		EconomyGrants.ScheduleCharacterCredit(key + ":queue", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await InventoryDomainService.ExecuteAsync(key + ":queue", "airdrop_winner_reward", reward.Uuid, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "airdrop_fort_beacons", key, payload).ConfigureAwait(continueOnCapturedContext: false);
					if (actor < 0)
					{
						await MaterialInfluence.Enqueue(connection, tx, actor, 20, "airdrop:win:" + battle.ToString("N"), "Победа в ВЗА").ConfigureAwait(continueOnCapturedContext: false);
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
				}, payload, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false)).Ok)
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!(BattleId != battle))
					{
						NAPI.Chat.SendChatMessageToAll("!{#ffb74d}[ВЗА] Победитель: " + name + ". Награда отправлена на склад.");
						StopAirDropEvent();
					}
				}, "TryFinishWinner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\AirDrop\\AirDropBattle.cs", 350).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = reward.Uuid,
			MaxAttempts = int.MaxValue
		});
		return true;
	}

	private static async Task DeliverRewardAsync(FortWinnerReward reward, string? payload)
	{
		int actor = ((reward.Location == "Fraction" && int.TryParse(reward.Bag.Substring(9), out var result)) ? result : ((reward.Location == "Organization" && int.TryParse(reward.Bag.Substring(13), out var result2)) ? (-result2) : 0));
		InventoryDomainService.ExecuteResult executeResult = ((actor <= 0) ? (await InventoryDomainService.ExecuteAsync(reward.Key, "airdrop_fort_beacons", reward.Uuid, InventoryWriteChannel.OrderedBagKeys(reward.Bag), Commit, payload, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false)) : (await FractionCraftService.ExecuteAsync(reward.Key, reward.Uuid, actor, InventoryWriteChannel.OrderedBagKeys(reward.Bag), Commit, SqlExecutionScope.CurrentToken, "airdrop_fort_beacons", payload).ConfigureAwait(continueOnCapturedContext: false)));
		InventoryDomainService.ExecuteResult executeResult2 = executeResult;
		if (!executeResult2.Ok)
		{
			throw new InvalidOperationException("AirDrop reward pending: " + executeResult2.Error);
		}
		if (actor <= 0)
		{
			await InventoryDomainService.ApplyLocalProjectionAsync(executeResult2.Snaps).ConfigureAwait(continueOnCapturedContext: false);
		}
		async Task<(List<ItemLedger.MutationSnap>, string?)> Commit(MySqlConnection connection, MySqlTransaction tx)
		{
			List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
			RewardLine[] lines = reward.Loot.Concat(reward.Items.Select((ItemId item) => new RewardLine
			{
				Item = item,
				Count = reward.Count
			})).ToArray();
			if (actor < 0)
			{
				int slot = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Organizations.Manager.GetOrganizationData(-actor)?.WarehouseSlot ?? 0, "DeliverRewardAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\AirDrop\\AirDropRewards.cs", 30).ConfigureAwait(continueOnCapturedContext: false);
				FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(slot);
				bool flag = building == null;
				if (!flag)
				{
					flag = !(await FamilyWarehouses.OwnsSlotAsync(connection, tx, -actor, slot).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					return (snaps, "fail:stock_unavailable");
				}
				if (await FamilyWarehouses.WeightAsync(connection, tx, await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, reward.Bag, reward.Location, includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false) + lines.Sum((RewardLine line) => CraftProductCrates.Weight(line.Item, line.Data, line.Count)) > (decimal)building.Capacity)
				{
					return (snaps, "fail:stock_full");
				}
			}
			RewardLine[] array = lines;
			foreach (RewardLine rewardLine in array)
			{
				if (actor > 0 && MaterialSupplyRules.IsResource(rewardLine.Item))
				{
					string column = FractionCraftService.GetColumn(rewardLine.Item);
					using MySqlCommand update = new MySqlCommand("UPDATE fractions SET " + column + "=" + column + "+@count WHERE id=@id AND " + column + "<=@capacity-@count", connection, tx);
					update.Parameters.AddWithValue("@id", actor);
					update.Parameters.AddWithValue("@count", rewardLine.Count);
					update.Parameters.AddWithValue("@capacity", Stocks.GetMaxStock(actor));
					if (await update.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						return (new List<ItemLedger.MutationSnap>(), "fail:stock_full");
					}
				}
				else
				{
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, reward.Bag, reward.Location, rewardLine.Item, rewardLine.Count, rewardLine.Data, (reward.Location == "warehouse") ? 10000 : NeptuneEvo.Chars.Repository.InventoryMaxSlots[reward.Location], MaterialSupplyRules.IsResource(rewardLine.Item), 0).ConfigureAwait(continueOnCapturedContext: false);
					if (!commitPlanResult.Ok)
					{
						return (new List<ItemLedger.MutationSnap>(), "fail:" + commitPlanResult.Reason);
					}
					snaps.AddRange(commitPlanResult.Snaps);
				}
			}
			return (snaps, null);
		}
	}

	private static RewardLine[] GenerateLoot(int actor, int activity)
	{
		bool government = actor > 0 && NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(actor);
		(ItemId, int, int, int, bool, bool?)[] array = RewardPool.Where(((ItemId Item, int Weight, int Min, int Max, bool Packed, bool? Government) tuple) => !tuple.Government.HasValue || tuple.Government == government).ToArray();
		int maxValue = array.Sum(((ItemId Item, int Weight, int Min, int Max, bool Packed, bool? Government) tuple) => tuple.Weight);
		int num = Math.Clamp(Main.ServerSettings.AirDropRewardMinRolls, 1, 100);
		int num2 = Math.Clamp(Main.ServerSettings.AirDropRewardMaxRolls, num, 100);
		int num3 = num + Math.Clamp(activity / 5, 0, num2 - num);
		List<RewardLine> list = new List<RewardLine>();
		for (int num4 = 0; num4 < num3; num4++)
		{
			int num5 = ThreadSafeRandom.Next(maxValue);
			(ItemId, int, int, int, bool, bool?)[] array2 = array;
			for (int num6 = 0; num6 < array2.Length; num6++)
			{
				(ItemId Item, int Weight, int Min, int Max, bool Packed, bool? Government) entry = array2[num6];
				num5 -= entry.Weight;
				if (num5 < 0)
				{
					int num7 = (MaterialSupplyRules.IsResource(entry.Item) ? (ThreadSafeRandom.Next(entry.Min / 500, entry.Max / 500 + 1) * 500) : ThreadSafeRandom.Next(entry.Min, entry.Max + 1));
					bool item = entry.Packed;
					bool flag = NeptuneEvo.Chars.Repository.ItemsInfo[entry.Item].functionType == newItemType.Weapons;
					string[] array3 = (flag ? (from _ in Enumerable.Range(0, num7)
						select string.Format("{0}_{1}", "AIR" + Guid.NewGuid().ToString("N"), CustomDamage.WeaponsHP.GetValueOrDefault(entry.Item, 100))).ToArray() : null);
					string text = ((entry.Item == ItemId.defibrillator || entry.Item == ItemId.ExpiredDefibrillator) ? MedicalItemService.GetInitialDefibrillatorCharges(entry.Item).ToString() : "");
					string data;
					if (item)
					{
						data = CraftProductCrates.Pack(entry.Item, num7, text, actor, 0, array3);
					}
					else
					{
						data = (flag ? array3[0] : text);
					}
					list.Add(new RewardLine
					{
						Item = (item ? ItemId.CraftProductCrate : entry.Item),
						Count = (item ? 1 : num7),
						Data = data
					});
					break;
				}
			}
		}
		return list.ToArray();
	}

	private static bool IsNearCentralZone(ExtPlayer player, Vector3 central)
	{
		if (player != null)
		{
			return player.Position.DistanceTo(central) <= 305f;
		}
		return false;
	}

	private static bool IsNearDrop(ExtPlayer player, AirDropData drop)
	{
		if (player != null && drop != null)
		{
			return player.Position.DistanceTo(drop.Position) <= 3f;
		}
		return false;
	}

	private static bool IsInAirDropDimension(ExtPlayer player)
	{
		if (player != null)
		{
			return player.Dimension == 100;
		}
		return false;
	}

	private static void ClearAirDropHackSession(ExtPlayer player, SessionData sessionData)
	{
		if (sessionData != null)
		{
			bool isAirDropHacking = sessionData.IsAirDropHacking;
			sessionData.IsAirDropHacking = false;
			sessionData.AirDropHackStartedAt = DateTime.MinValue;
			if (isAirDropHacking && player != null)
			{
				Trigger.StopAnimation(player);
			}
		}
	}

	private static void RecountTeammatesInZone()
	{
		foreach (TeamData value in TeamsInfo.Values)
		{
			value.TeammatesInZone = 0;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (IsPlayerToEvents(player) && player.Dimension == 100)
			{
				TeamData teamData = EnsureTeam(ParticipantName(player));
				if (teamData != null)
				{
					teamData.TeammatesInZone++;
				}
			}
		}
	}

	private static void BroadcastAirDropTeamsInfo()
	{
		RecountTeammatesInZone();
		string a = JsonConvert.SerializeObject(TeamsInfo.OrderBy((KeyValuePair<string, TeamData> u) => u.Value.TeamFrags).Reverse());
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (IsPlayerToEvents(player) && player.Dimension == 100)
			{
				ClientEvents.airdrop_updateTeamsInfo(player, a);
			}
		}
	}

	private static TeamData? EnsureTeam(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (TeamsInfo.TryGetValue(name, out TeamData value))
		{
			return value;
		}
		value = new TeamData(0, 0)
		{
			ParticipantLimit = ParticipantLimit
		};
		TeamsInfo[name] = value;
		return value;
	}

	public static void StartEvent(bool needStart = false, bool needStop = false, bool instant = false)
	{
		try
		{
			int hour = ServerTime.NowMsk.Hour;
			if (needStop)
			{
				StopAirDropEvent();
			}
			if (!(IsScheduledHour(hour) | needStart))
			{
				return;
			}
			if (AirDropEventStatus > 0)
			{
				StopAirDropEvent();
			}
			ResetBattle();
			CurrentAirDropEventId++;
			if (CurrentAirDropEventId == 0)
			{
				CurrentAirDropEventId = 1u;
			}
			AirDropsData = new List<AirDropData>();
			AirDropEventStatus = 1;
			int num = 1;
			int num2 = ThreadSafeRandom.Next(0, AirDropsCentralPosition.Length);
			List<int> list = Enumerable.Range(0, AirDropsPosition[num2].Length).ToList();
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				Trigger.SendChatMessage(player, "~o~" + LangFunc.GetText(LangType.Ru, DataName.AirDropZakazan));
				if (IsPlayerToEvents(player))
				{
					EventSys.SendCoolMsg(player, "AirDrop", "Скоро начнётся!", LangFunc.GetText(LangType.Ru, DataName.AirDropZakazan), "", 10000);
					if (instant)
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "[AirDrop] Тест: зона сейчас, сброс ящиков через несколько секунд. /airdrop", 5000);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "[AirDrop] Воздушный груз сбрасывается. /airdrop", 3000);
					}
				}
			}
			List<int> list2 = new List<int>(num);
			for (int i = 0; i < num; i++)
			{
				AirDropData airDropData = new AirDropData(i);
				if (instant)
				{
					airDropData.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
					airDropData.DateTime = DateTime.Now.AddSeconds(15 + i * 20);
				}
				else
				{
					airDropData.DateTime = DateTime.Now;
					airDropData.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
				}
				int index = ThreadSafeRandom.Next(0, list.Count);
				airDropData.Position = AirDropsPosition[num2][list[index]];
				list.Remove(list[index]);
				airDropData.CentralPosition = AirDropsCentralPosition[num2];
				AirDropsData.Add(airDropData);
				list2.Add(i);
			}
			if (AirdropEndTimer != null)
			{
				Timers.Stop(AirdropEndTimer);
			}
			int num3 = (instant ? 15 : 0) + FallingSeconds + OpeningSeconds + OuterShrinkingSeconds + ShrinkingSeconds + 300;
			AirdropEndTimer = Timers.StartOnce("AirdropEndTimer", num3 * 1000, () =>
			{
				StopAirDropEvent(awardWinner: true);
			}, isnapitask: true);
			AirDropEndEventTime = DateTime.Now.AddSeconds(num3);
			BattleTimer = Timers.Start("airdrop.battle", 1000, CreateEvent, isnapitask: true);
		}
		catch (Exception ex)
		{
			Log.Write("StartEvent Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void RegisterFortRewards()
	{
		if (!ServerBootCoordinator.DeferResourceStart("Events.AirDrop.RegisterFortRewards", RegisterFortRewards))
		{
			EconomyEffects.Register("fort:airdrop_winner:", async (string? payload) =>
			{
				await DeliverRewardAsync(JsonConvert.DeserializeObject<FortWinnerReward>(payload ?? "") ?? throw new InvalidOperationException("Invalid AirDrop reward"), payload).ConfigureAwait(continueOnCapturedContext: false);
			});
		}
	}

	public static void StopAirDropEvent(bool awardWinner = false)
	{
		try
		{
			if (awardWinner && TryFinishWinner())
			{
				return;
			}
			if (BattleTimer != null)
			{
				Timers.Stop(BattleTimer);
			}
			BattleTimer = null;
			if (AirdropEndTimer != null)
			{
				Timers.Stop(AirdropEndTimer);
			}
			AirdropEndTimer = null;
			ClientEvents.client_blipZone_removeForAll();
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					SessionData sessionData = player.GetSessionData();
					if (sessionData == null)
					{
						continue;
					}
					foreach (AirDropData airDropsDatum in AirDropsData)
					{
						ClientEvents.client_fight_dell(player, airDropsDatum.DropId);
					}
					if (IsPlayerToEvents(player))
					{
						ClientEvents.phone_notify(player, 99999999, "Хола! По моим каналам прошла инфа, что AirDrop закончился. Надеюсь, у тебя всё чики-пуки, до новых встреч!", 5);
					}
					sessionData.AirDropLeftEventId = 0u;
					if (player.Dimension == 100)
					{
						TeleportDetectMonitor.ChangeDimensionArmed(player);
						sessionData.IsInAirDropZone = false;
						ClientEvents.client_AirDrop_isZone(player, new
						{
							inZone = false
						});
					}
				}
				catch (Exception ex)
				{
					Log.Write("StopAirDropEvent Players-foreach Exception: " + ex.ToString());
				}
			}
			ResetBattle();
			AirDropsData.Clear();
			TeamsInfo.Clear();
			AirDropEventStatus = 0;
			if (warblip != null && warblip.Exists)
			{
				warblip.Delete();
			}
		}
		catch (Exception ex2)
		{
			Log.Write("StopAirDropEvent Exception: " + ex2.ToString());
		}
	}

	public static void CreateEvent()
	{
		try
		{
			BattleTick();
			foreach (AirDropData airDropsDatum in AirDropsData)
			{
				if (airDropsDatum.Status == 2 || (airDropsDatum.Status == 0 && airDropsDatum.DateTimeNotification > DateTime.Now) || (airDropsDatum.Status == 1 && airDropsDatum.DateTime > DateTime.Now))
				{
					continue;
				}
				airDropsDatum.Status++;
				try
				{
					if (warblip != null && warblip.Exists)
					{
						warblip.Delete();
					}
					warblip = (ExtBlip)NAPI.Blip.CreateBlip(94, airDropsDatum.CentralPosition, 1f, 1, Main.StringToU16("AirDrop"), byte.MaxValue, 0f, shortRange: true, 0, 0u);
				}
				catch (Exception arg)
				{
					Log.Write($"CreateEvent blip Exception: {arg}");
					warblip = null;
				}
				foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
				{
					if (!CanReceiveAirdropZone(player))
					{
						continue;
					}
					if (airDropsDatum.Status == 1)
					{
						ClientEvents.client_airdropZone_create(player, airDropsDatum.CentralPosition.X, airDropsDatum.CentralPosition.Y, airDropsDatum.CentralPosition.Z, 300, 1, 0);
						continue;
					}
					SessionData sessionData = player.GetSessionData();
					if (player.Dimension == 100 || (sessionData != null && sessionData.IsInAirDropZone))
					{
						ClientEvents.client_fight_create(player, airDropsDatum.DropId, 0, airDropsDatum.Position.X, airDropsDatum.Position.Y, airDropsDatum.Position.Z, FallingSeconds);
					}
				}
				if (airDropsDatum.Status == 2 && AirDropEventStatus < 2)
				{
					AirDropEventStatus = 2;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateEvent Exception: " + ex.ToString());
		}
	}

	public static bool IsPlayerToEvents(ExtPlayer player)
	{
		if (player != null && player.Exists)
		{
			if (!CanJoinFraction(player))
			{
				return CanJoinFamily(player);
			}
			return true;
		}
		return false;
	}

	private static bool CanReceiveAirdropZone(ExtPlayer player, ExtPlayer? forceAdmin = null)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return false;
			}
			if (forceAdmin != null && player == forceAdmin)
			{
				return true;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 1)
			{
				return true;
			}
			return IsPlayerToEvents(player);
		}
		catch (Exception arg)
		{
			Log.Write($"CanReceiveAirdropZone Exception: {arg}");
			return false;
		}
	}

	public static void SyncLandedDropsForPlayer(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || !IsPlayerToEvents(player) || player.Dimension != 100 || AirDropEventStatus <= 0 || AirDropsData.Count == 0)
			{
				return;
			}
			foreach (AirDropData item in AirDropsData.Where((AirDropData d) => d != null && d.Status == 2))
			{
				ClientEvents.client_fight_create(player, item.DropId, 0, item.Position.X, item.Position.Y, item.Position.Z, Math.Max(0, (int)Math.Ceiling((item.DateTime.AddSeconds(FallingSeconds) - DateTime.Now).TotalSeconds)));
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncLandedDropsForPlayer Exception: " + ex.ToString());
		}
	}

	public static void OnPlayerSpawn(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists || AirDropEventStatus <= 0 || AirDropsData.Count == 0 || !CanReceiveAirdropZone(player))
			{
				return;
			}
			AirDropData airDropData = AirDropsData.FirstOrDefault((AirDropData d) => d != null && d.Status >= 1);
			if (airDropData != null)
			{
				ClientEvents.client_airdropZone_create(player, airDropData.CentralPosition.X, airDropData.CentralPosition.Y, airDropData.CentralPosition.Z, 300, 1, 0);
				if (player.Dimension == 100)
				{
					SyncLandedDropsForPlayer(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerSpawn Exception: " + ex.ToString());
		}
	}

	[CustomEvent("AirdropChangePlayerDimension")]
	public static void AirdropChangePlayerDimension(ExtPlayer player, int state)
	{
		if (!InboundArgs.AirdropChangePlayerDimensionArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (sessionData.AirDropDimensionCdUntil > DateTime.Now && (state != 1 || player.Dimension == 100)))
			{
				return;
			}
			switch (state)
			{
			case 1:
			case 3:
			case 4:
			{
				if (AirDropEventStatus <= 0 || AirDropsData.Count == 0 || IsSpectator(player) || (player.Dimension != 100 && TrySpectate(player)) || (player.Dimension != 100 && !TryJoin(player, state)))
				{
					break;
				}
				AirDropData airDropData = AirDropsData[0];
				if (airDropData != null && IsNearCentralZone(player, airDropData.CentralPosition))
				{
					if (CurrentAirDropEventId != 0 && sessionData.AirDropLeftEventId == CurrentAirDropEventId)
					{
						ClientEvents.client_AirDrop_isZone(player, new
						{
							inZone = false,
							denied = true
						});
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AirDropReentryDenied), 5000);
						break;
					}
					if (player.Dimension == 100)
					{
						SyncLandedDropsForPlayer(player);
						break;
					}
					sessionData.AirDropDimensionCdUntil = DateTime.Now.AddMilliseconds(2000.0);
					TeleportDetectMonitor.ChangeDimensionArmed(player, 100u);
					sessionData.IsInAirDropZone = true;
					ClientEvents.client_AirDrop_isZone(player, new
					{
						inZone = true
					});
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AirGo), 15000);
					EnsureTeam(ParticipantName(player));
					SendBattleState(player);
					BroadcastAirDropTeamsInfo();
					SyncLandedDropsForPlayer(player);
				}
				break;
			}
			case 2:
			{
				if (Spectators.TryGetValue(player.GetUUID(), out (ExtVehicle, int) value))
				{
					LeaveSpectators(value.Item1);
				}
				else
				{
					if (!sessionData.IsInAirDropZone && player.Dimension != 100)
					{
						break;
					}
					ClearAirDropHackSession(player, sessionData);
					foreach (AirDropData airDropsDatum in AirDropsData)
					{
						if (airDropsDatum != null && airDropsDatum.AirdropHackPlayerInfo == player)
						{
							airDropsDatum.AirdropHackPlayerInfo = null;
						}
					}
					sessionData.AirDropDimensionCdUntil = DateTime.Now.AddMilliseconds(2000.0);
					if (player.Dimension == 100)
					{
						TeleportDetectMonitor.ChangeDimensionArmed(player);
					}
					if (CurrentAirDropEventId != 0 && player.Health > 0)
					{
						sessionData.AirDropLeftEventId = CurrentAirDropEventId;
					}
					sessionData.IsInAirDropZone = false;
					Eliminate(player);
					ClientEvents.client_AirDrop_isZone(player, new
					{
						inZone = false
					});
					BroadcastAirDropTeamsInfo();
					if (AirDropEventStatus > 0)
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeaveAirTer), 3000);
					}
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("AirdropChangePlayerDimension Exception: " + ex.ToString());
		}
	}

	[CustomEvent("CheckAirdropLockStatus")]
	public static void CheckAirdropLockStatus(ExtPlayer player, int ShapeId)
	{
		ClientEvents.client_updateAirdropHackStatus(player, CanActivateOpening(player, AirDropsData.FirstOrDefault((AirDropData drop) => drop.DropId == ShapeId)), 0);
	}

	[CustomEvent("AirdropChangeLockStatus")]
	public static void AirdropChangeLockStatus(ExtPlayer player, int ShapeId, int health)
	{
	}

	[CustomEvent("server.fight.open")]
	public static void OpenInventory(ExtPlayer player, int ShapeId)
	{
		ActivateOpening(player, ShapeId);
	}

	[CustomEvent("server.fight.player.start.hack")]
	public static void StartedHack(ExtPlayer player, int ShapeId)
	{
		ActivateOpening(player, ShapeId);
	}

	public static void AirDropDeathHandler(ExtPlayer player, ExtPlayer? entityKiller)
	{
		if (!Participants.TryGetValue(player.GetUUID(), out Participant value) || value.Eliminated)
		{
			return;
		}
		if (entityKiller != null && Participants.TryGetValue(entityKiller.GetUUID(), out Participant value2) && !value2.Eliminated && entityKiller.Dimension == 100 && value2.Actor != value.Actor)
		{
			TeamData teamData = EnsureTeam(value2.Name);
			if (teamData != null)
			{
				teamData.TeamFrags++;
				if (teamData.TeamFrags == 11)
				{
					MaterialInfluence.Queue(value2.Actor, 10, "airdrop:kills:" + BattleId.ToString("N"), "Более 10 убийств противников в ВЗА");
				}
			}
			if (AirDropEventStatus > 0 && !Finishing && player.Dimension == 100)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.SessionGeneration == value.Generation)
				{
					SessionData sessionData2 = entityKiller.GetSessionData();
					if (sessionData2 != null && sessionData2.SessionGeneration == value2.Generation && value2.Actor == entityKiller.GetFractionId() && value.Actor == ((value.Actor > 0) ? player.GetFractionId() : (-(player.GetOrganizationData()?.Id ?? 0))) && NeptuneEvo.Fractions.Progress.Repository.Branch(value2.Actor) != null)
					{
						NeptuneEvo.Fractions.Progress.Repository.Record(entityKiller, "kill_airdrop", 1, $"airdrop:{BattleId:N}:{player.GetUUID()}:{value.Generation}:{sessionData.DeathData.DeathEpoch}");
					}
				}
			}
		}
		Eliminate(player);
		if (player.Dimension == 100)
		{
			TeleportDetectMonitor.ChangeDimensionArmed(player);
		}
		SessionData sessionData3 = player.GetSessionData();
		if (sessionData3 != null)
		{
			sessionData3.IsInAirDropZone = false;
		}
		ClientEvents.client_AirDrop_isZone(player, new
		{
			inZone = false
		});
		BroadcastAirDropTeamsInfo();
	}

	public static void onPlayerDisconnectedhandler(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null)
			{
				if (Spectators.TryGetValue(player.GetUUID(), out (ExtVehicle, int) value))
				{
					LeaveSpectators(value.Item1);
				}
				if (player.Dimension == 100)
				{
					Eliminate(player);
					TeleportDetectMonitor.ChangeDimensionArmed(player);
					BroadcastAirDropTeamsInfo();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnectedhandler Exception: " + ex.ToString());
		}
	}

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		lock (_soundDevCooldownLock)
		{
			_soundDevCooldowns.Remove(playerId);
		}
	}

	private static bool TryConsumeSoundDevCooldown(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		int value = player.Value;
		DateTime nowMsk = ServerTime.NowMsk;
		lock (_soundDevCooldownLock)
		{
			if (_soundDevCooldowns.TryGetValue(value, out var value2) && (nowMsk - value2).TotalSeconds < 8.0)
			{
				return false;
			}
			_soundDevCooldowns[value] = nowMsk;
			return true;
		}
	}

	[Command("fensymusic", GreedyArg = true)]
	public static void CMD_fensymusic(ExtPlayer player, string args)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 12)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужен AdminLVL {12}+.", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(args))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Использование: /fensymusic [дистанция] [громкость 0-1] [файл]", 5000);
				return;
			}
			string[] array = args.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /fensymusic [дистанция] [громкость 0-1] [файл]", 5000);
				return;
			}
			if (!int.TryParse(array[0], out var result))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дистанция должна быть числом (5-250).", 3000);
				return;
			}
			if (!float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Громкость должна быть числом 0.0-1.0 (например 0.5 или 1).", 4000);
				return;
			}
			string input = ((array.Length == 3) ? array[2] : string.Join(" ", array.Skip(2)));
			Vehicle vehicle = player.Vehicle;
			if (vehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужно сидеть в машине.", 3000);
				return;
			}
			if (!SoundPathValidator.TryValidateSoundRelativePath(input, out string safePath))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недопустимый путь к файлу (только .ogg/.mp3/.wav, без http/..).", 5000);
				return;
			}
			if (!TryConsumeSoundDevCooldown(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Кулдаун {8} сек.", 3000);
				return;
			}
			if (result < 5)
			{
				result = 5;
			}
			else if (result > 250)
			{
				result = 250;
			}
			if (result2 < 0f)
			{
				result2 = 0f;
			}
			else if (result2 > 1f)
			{
				result2 = 1f;
			}
			string sound = "sound_downloads/" + safePath;
			Sounds.PlayPlayer3d(vehicle, sound, new SoundData
			{
				maxDistance = result,
				volume = result2,
				pannerAttr = new PannerAttr
				{
					panningModel = "HRTF",
					distanceModel = "inverse"
				},
				rolloffFactor = 2,
				refDistance = 5
			}, result);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Музыка: {safePath} | dist={result} vol={result2:0.##}", 5000);
			Log.Write($"CMD_fensymusic: {player.Name} ({player.Value}) url={safePath} dist={result} vol={result2}");
		}
		catch (Exception ex)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка /fensymusic — смотри лог сервера.", 4000);
			Log.Write("CMD_fensymusic Exception: " + ex.ToString());
		}
	}

	[Command("t2")]
	public static void CMD_t2(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 12 && TryConsumeSoundDevCooldown(player))
			{
				Vehicle vehicle = player.Vehicle;
				if (!(vehicle == null))
				{
					Sounds.PlayPlayer3d(vehicle, "https://cdn.trace-rp.com/sounds/pd.ogg", new SoundData
					{
						maxDistance = 35,
						volume = 1.0
					}, 250f);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_t2 Exception: " + ex.ToString());
		}
	}

	[Command("airlist")]
	public static void CMD_airlist(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 1)
			{
				return;
			}
			if (AirDropEventStatus == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AirNeZapushen), 3000);
				return;
			}
			Trigger.SendChatMessage(player, "=== AIRLIST ===");
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				SessionData sessionData = player2.GetSessionData();
				if (sessionData != null && IsPlayerToEvents(player2) && sessionData.IsInAirDropZone)
				{
					Trigger.SendChatMessage(player, $"[{player2.Value}] {player2.Name}");
				}
			}
			Trigger.SendChatMessage(player, "=== AIRLIST ===");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_airlist Exception: " + ex.ToString());
		}
	}

	[Command("startairdrop")]
	public static void CMD_startairdrop(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 8)
			{
				return;
			}
			StartEvent(needStart: true, needStop: true);
			foreach (AirDropData airDropsDatum in AirDropsData)
			{
				if (airDropsDatum != null)
				{
					airDropsDatum.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
				}
			}
			CreateEvent();
			PushAirdropZone(player, forceAdmin: true);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "[AirDrop] Запущен, зона на карте. Ящики по таймеру.", 5000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_startairdrop Exception: " + ex.ToString());
		}
	}

	[Command("airdropnow")]
	public static void CMD_airdropnow(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 8)
			{
				StartEvent(needStart: true, needStop: true, instant: true);
				CreateEvent();
				PushAirdropZone(player, forceAdmin: true);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "[AirDrop] Тест: зона создана, ящики через ~15–55 сек. /airdropzone — обновить зону, /airdropland — сбросить ящики сейчас.", 7000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_airdropnow Exception: " + ex.ToString());
		}
	}

	[Command("airdropzone")]
	public static void CMD_airdropzone(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 8)
			{
				return;
			}
			if (AirDropEventStatus <= 0 || AirDropsData.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "AirDrop не запущен. Сначала /airdropnow или /startairdrop.", 4000);
				return;
			}
			AirDropData airDropData = AirDropsData.FirstOrDefault((AirDropData d) => d != null && d.Status >= 1) ?? AirDropsData.FirstOrDefault((AirDropData d) => d != null);
			if (airDropData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет данных AirDrop.", 3000);
				return;
			}
			if (airDropData.Status < 1)
			{
				airDropData.Status = 1;
				airDropData.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
			}
			if (warblip != null && warblip.Exists)
			{
				warblip.Delete();
			}
			warblip = (ExtBlip)NAPI.Blip.CreateBlip(94, airDropData.CentralPosition, 1f, 1, Main.StringToU16("AirDrop"), byte.MaxValue, 0f, shortRange: true, 0, 0u);
			PushAirdropZone(player, forceAdmin: true);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "[AirDrop] Зона обновлена (remove + create).", 4000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_airdropzone Exception: " + ex.ToString());
		}
	}

	[Command("airdropland")]
	public static void CMD_airdropland(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 8)
			{
				return;
			}
			if (AirDropEventStatus <= 0 || AirDropsData.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "AirDrop не запущен. Сначала /airdropnow.", 4000);
				return;
			}
			List<AirDropData> list = AirDropsData.Where((AirDropData d) => d != null && d.Status < 2).ToList();
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Все ящики уже сброшены.", 3000);
				return;
			}
			foreach (AirDropData item in list)
			{
				item.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
				item.DateTime = DateTime.Now.AddSeconds(-1.0);
			}
			CreateEvent();
			CreateEvent();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"[AirDrop] Форс сброса: {list.Count} ящик(ов).", 4000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_airdropland Exception: " + ex.ToString());
		}
	}

	private static void PushAirdropZone(ExtPlayer admin, bool forceAdmin)
	{
		AirDropData airDropData = AirDropsData.FirstOrDefault((AirDropData d) => d != null && d.Status >= 1) ?? AirDropsData.FirstOrDefault((AirDropData d) => d != null);
		if (airDropData == null)
		{
			return;
		}
		if (airDropData.Status < 1)
		{
			airDropData.Status = 1;
			airDropData.DateTimeNotification = DateTime.Now.AddSeconds(-1.0);
		}
		try
		{
			if (warblip != null && warblip.Exists)
			{
				warblip.Delete();
			}
			warblip = (ExtBlip)NAPI.Blip.CreateBlip(94, airDropData.CentralPosition, 1f, 1, Main.StringToU16("AirDrop"), byte.MaxValue, 0f, shortRange: true, 0, 0u);
		}
		catch (Exception arg)
		{
			Log.Write($"PushAirdropZone blip Exception: {arg}");
			warblip = null;
		}
		ClientEvents.client_blipZone_removeForAll();
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (CanReceiveAirdropZone(player, forceAdmin ? admin : null))
			{
				ClientEvents.client_airdropZone_create(player, airDropData.CentralPosition.X, airDropData.CentralPosition.Y, airDropData.CentralPosition.Z, 300, 1, 0);
			}
		}
	}

	[Command("stopairdrop")]
	public static void CMD_stopairdrop(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 8)
			{
				StopAirDropEvent();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Adminstopped), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stopairdrop Exception: " + ex.ToString());
		}
	}

	[Command("airdrop")]
	public static void CMD_airdrop(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (!IsPlayerToEvents(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoUchastnik), 3000);
				return;
			}
			List<DateTime> list = new List<DateTime>();
			foreach (AirDropData airDropsDatum in AirDropsData)
			{
				list.Add(airDropsDatum.DateTime);
			}
			list = list.OrderBy((DateTime x) => x.TimeOfDay).ToList();
			if (list.Count > 0)
			{
				Trigger.SendChatMessage(player, "=== AIRDROP TIME ===");
				for (int num = 0; num < list.Count; num++)
				{
					Trigger.SendChatMessage(player, $"№{num + 1} | " + ((list[num].Hour < 10) ? $"0{list[num].Hour}" : $"{list[num].Hour}") + ":" + ((list[num].Minute < 10) ? $"0{list[num].Minute}" : $"{list[num].Minute}"));
				}
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Air1));
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Air2));
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.Air3));
				Trigger.SendChatMessage(player, "=== AIRDROP TIME ===");
			}
			else
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoInfo), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_airdrop Exception: " + ex.ToString());
		}
	}
}
