using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Events.Halloween;

public sealed class HalloweenEvent : Script
{
	private sealed class AnimalSpawn
	{
		public int Zone;

		public int Slot;

		public DateTime NextSpawn;

		public CursedAnimal? Animal;

		public Vector3 Position => HalloweenConfig.AnimalZones[Zone].Position + new Vector3(Slot * 8 - 4, Slot * 4 - 2, 0f);
	}

	private sealed class CursedAnimal
	{
		public ExtPed Ped;

		public AnimalSpawn Spawn;

		public string Token = Guid.NewGuid().ToString("N");

		public int Health = 100;

		public int Target = -1;

		public int KillerUuid = -1;

		public bool ColterKill;

		public bool Looted;

		public DateTime Died;
	}

	private sealed class AnimalExtraction
	{
		public CursedAnimal Animal;

		public long Generation;
	}

	private sealed class ArenaMember
	{
		public long Generation;

		public ArenaRoom? Room;

		public string Stage = "queued";

		public bool Ready;

		public bool Won;

		public DateTime LastShot;

		public DateTime LastHurt;

		public DateTime Outside;

		public DateTime Respawn;

		public DateTime Retry;

		public int Losses;

		public int Score;

		public string Weapon = "weapon_militaryrifle";

		public DateTime LastPickup;
	}

	private sealed class ArenaRoom
	{
		public string Token = Guid.NewGuid().ToString("N");

		public uint Dimension;

		public string Stage = "loading";

		public DateTime Starts;

		public DateTime Deadline;

		public DateTime NextAttack;

		public int Health;

		public int Maximum;

		public int Phase = 1;

		public int AttackId;

		public ArenaAttack? Attack;

		public bool Won;

		public DateTime Ends;

		public List<ArenaPickup> Pickups = new List<ArenaPickup>();

		public int[] Totems = new int[6];

		public HashSet<int> Members = new HashSet<int>();
	}

	private sealed class ArenaAttack
	{
		public int Id;

		public string Kind = "rock";

		public Vector3 Position = new Vector3();

		public DateTime Impact;

		public DateTime Expires;

		public DateTime Started;

		public Vector3 Origin = new Vector3();

		public float Heading;

		public HashSet<int> Hit = new HashSet<int>();

		public Dictionary<int, DateTime> HurtAt = new Dictionary<int, DateTime>();
	}

	private sealed class ArenaPickup
	{
		public int Id;

		public int Spot;

		public string Kind = "health";

		public DateTime ReadyAt;
	}

	private sealed class ArenaEnemy
	{
		public ExtPed Ped;

		public ArenaRoom Room;

		public string Weapon = "";

		public int Health;

		public DateTime Died;
	}

	private sealed class City
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public uint Dimension;

		public int Variant;

		public string Stage = "starting";

		public DateTime Deadline;

		public DateTime RetryAt;

		public DateTime OutsideAt;

		public DateTime LastHurt;

		public DateTime StartedAt;

		public bool Seated;

		public bool Success;

		public ExtVehicle? Vehicle;

		public HashSet<int> Killed = new HashSet<int>();

		public JToken Config => HalloweenConfig.CityVariants[Variant];

		public JToken[] Monsters => Config["npc"]["constructionMonsters"].ToArray();
	}

	private sealed class Delivery
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public int Route;

		public int Current;

		public DateTime Deadline;

		public DateTime ThrownAt;

		public DateTime RetryAt;

		public bool Equipped;

		public bool Saving;

		public bool Success;

		public Vector3 Target => HalloweenConfig.DeliveryRoutes[Route][Math.Min(Current, HalloweenConfig.DeliveryRoutes[Route].Length - 1)];
	}

	private sealed class Escape
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public uint Dimension;

		public string Stage = "starting";

		public DateTime Deadline;

		public DateTime RetryAt;

		public DateTime LastHurt;

		public DateTime LastHit;

		public DateTime SafeInputWindow;

		public int SafeInputs;

		public DateTime SafeStarted;

		public DateTime OpenAt;

		public bool Success;

		public bool Spawned;

		public ExtVehicle? Vehicle;

		public string SafeToken = "";

		public int[] Angles = Array.Empty<int>();

		public int[] Targets = Array.Empty<int>();

		public int[] Health = Enumerable.Repeat((int)HalloweenConfig.Escape["pedHealth"] - 100, 19).ToArray();
	}

	private sealed class Mission
	{
		public string Token = Guid.NewGuid().ToString("N");

		public int Target;

		public int Current = -1;

		public string Stage = "search";

		public DateTime Deadline;

		public DateTime ActionAt;

		public long Generation;

		public uint Dimension;

		public HashSet<int> Dug = new HashSet<int>();

		public int Wave;

		public DateTime LastHurt;
	}

	private sealed class GraffitiGhost
	{
		public int Id;

		public string Model = "";

		public Vector3 Position = new Vector3();
	}

	private sealed class Graffiti
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public int Area;

		public string Stage = "starting";

		public DateTime Deadline;

		public DateTime LastPhoto;

		public DateTime LastHurt;

		public DateTime RetryAt;

		public bool Success;

		public HashSet<int> Found = new HashSet<int>();

		public List<GraffitiGhost> Ghosts = new List<GraffitiGhost>();

		public Vector3[] Points => HalloweenConfig.Graffiti["graffitiPositions"][Area].Select(HalloweenConfig.Point).ToArray();
	}

	private sealed class MonumentEnemy
	{
		public int Id;

		public int Kind;

		public int Spawn;

		public int Health;

		public DateTime Born;

		public JToken Config => HalloweenConfig.Monument["peds"][Kind];

		public bool Runner => Config["weapon"] == null;

		public Vector3 Position => HalloweenConfig.Point(HalloweenConfig.Monument["pedsPos"][Runner ? "runners" : "angry"][Spawn]);
	}

	private sealed class MonumentDrop
	{
		public int Id;

		public int Kind;

		public int Spot;
	}

	private sealed class Monument
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public uint Dimension;

		public string Stage = "starting";

		public DateTime Deadline;

		public DateTime NextSpawn;

		public DateTime RetryAt;

		public DateTime LastHurt;

		public DateTime LastShot;

		public int Spawned;

		public int DropId;

		public int Escaped;

		public int Killed;

		public bool Success;

		public string Weapon = "weapon_pistol_mk2";

		public Dictionary<int, MonumentEnemy> Enemies = new Dictionary<int, MonumentEnemy>();

		public Dictionary<int, MonumentDrop> Drops = new Dictionary<int, MonumentDrop>();
	}

	private sealed class Photo
	{
		public string Token = Guid.NewGuid().ToString("N");

		public long Generation;

		public int Location;

		public int Slot = -1;

		public int SqlId;

		public bool Granting;

		public bool Ready;

		public bool Activated;

		public bool Viewing;

		public bool Near;

		public bool Saving;

		public bool Success;

		public bool Removing;

		public DateTime RetryAt;

		public Vector3 Area = new Vector3();

		public JToken Config => HalloweenConfig.PhotoLocations[Location];

		public Vector3 Target => HalloweenConfig.Point(Config["locationPosition"]);
	}

	private sealed class WorldRift
	{
		public int Id;

		public string Token = Guid.NewGuid().ToString("N");

		public DateTime Expires;

		public bool Spawned;

		public Vector3 Center => HalloweenConfig.RiftCenters[Id];
	}

	private sealed class RiftEnemy
	{
		public ExtPed Ped;

		public WorldRift Rift;

		public string Token = Guid.NewGuid().ToString("N");

		public int Health = 100;

		public int Target = -1;

		public DateTime Died;
	}

	private sealed class RiftReward
	{
		public bool Animal;

		public bool Arena;

		public string Completion = "";

		public int Uuid;

		public int Handle;

		public long Generation;

		public int Amount;

		public DateTime Retry;

		public bool Saving;
	}

	private static readonly List<AnimalSpawn> AnimalSpawns = new List<AnimalSpawn>();

	private static readonly ConcurrentDictionary<int, CursedAnimal> CursedAnimals = new ConcurrentDictionary<int, CursedAnimal>();

	private static readonly Dictionary<int, AnimalExtraction> AnimalExtractions = new Dictionary<int, AnimalExtraction>();

	private static readonly Dictionary<int, DateTime> AnimalLastHurt = new Dictionary<int, DateTime>();

	private static readonly string[] AnimalModels = new string[2] { "a_c_coyote", "a_c_mtlion" };

	private static readonly ConcurrentDictionary<int, ArenaMember> ArenaMembers = new ConcurrentDictionary<int, ArenaMember>();

	private static readonly List<ArenaRoom> ArenaRooms = new List<ArenaRoom>();

	private static readonly Vector3 ArenaCenter = HalloweenConfig.Point(HalloweenConfig.Arena["center"]);

	private static readonly string[] ArenaParts = new string[6] { "head", "body", "legs", "heart", "rhand", "lhand" };

	private const string ArenaWeapon = "weapon_militaryrifle";

	private static readonly string[] ArenaAttacks = new string[7] { "rock", "platform", "mine", "lightning", "fire", "toxic", "breath" };

	private static readonly Dictionary<int, ArenaEnemy> ArenaEnemies = new Dictionary<int, ArenaEnemy>();

	private static readonly Dictionary<int, City> Cities = new Dictionary<int, City>();

	private static readonly Dictionary<int, Delivery> Deliveries = new Dictionary<int, Delivery>();

	private static readonly Dictionary<int, Escape> Escapes = new Dictionary<int, Escape>();

	private static readonly nLog Log = new nLog("Halloween");

	private static readonly Dictionary<int, Mission> Missions = new Dictionary<int, Mission>();

	private static readonly Dictionary<int, (int Index, long Generation)> Collections = new Dictionary<int, (int, long)>();

	private static readonly Dictionary<int, HalloweenProgress> Progress = new Dictionary<int, HalloweenProgress>();

	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	private static readonly Dictionary<int, DateTime> LastRequest = new Dictionary<int, DateTime>();

	private static readonly Random Random = new Random();

	private static bool started;

	private static readonly Dictionary<int, Graffiti> Graffitis = new Dictionary<int, Graffiti>();

	private static readonly Dictionary<int, Monument> Monuments = new Dictionary<int, Monument>();

	private static readonly Dictionary<int, Photo> Photos = new Dictionary<int, Photo>();

	private const string PhotoDictionary = "amb@world_human_clipboard@male@base";

	private const string PhotoAnimation = "base";

	private static readonly List<WorldRift> WorldRifts = new List<WorldRift>();

	private static readonly ConcurrentDictionary<int, RiftEnemy> RiftEnemies = new ConcurrentDictionary<int, RiftEnemy>();

	private static readonly Dictionary<string, RiftReward> RiftRewards = new Dictionary<string, RiftReward>();

	private static readonly Dictionary<int, DateTime> RiftLastHurt = new Dictionary<int, DateTime>();

	private static Vector3 MonumentPortal => HalloweenConfig.Point(HalloweenConfig.Monument["portal"]);

	private static object AnimalsState(bool enabled)
	{
		return new
		{
			reward = HalloweenConfig.Settings.Reward("AnimalExtract"),
			zones = (enabled ? ((IEnumerable<HalloweenAnimalZone>)HalloweenConfig.AnimalZones).Select((Func<HalloweenAnimalZone, int, object>)((HalloweenAnimalZone zone, int index) => new
			{
				id = index,
				name = zone.Name,
				x = zone.Position.X,
				y = zone.Position.Y,
				z = zone.Position.Z
			})).ToArray() : Array.Empty<object>())
		};
	}

	private static bool AnimalHandsFree(ExtPlayer player)
	{
		SessionData? sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.LastActive.WeaponSqlId <= 0 && player.CurrentWeapon == WeaponHash.Unarmed && !WorkToolHandLogic.IsHandsBusy(player))
		{
			return !MaterialCarryService.HasCarry(player);
		}
		return false;
	}

	private static bool AnimalExtractionValid(ExtPlayer player, AnimalExtraction extraction)
	{
		if (player.GetSessionData()?.SessionGeneration == extraction.Generation && RiftParticipant(player) && extraction.Animal.Ped.Exists && extraction.Animal.Health == 0 && !extraction.Animal.Looted && CursedAnimals.TryGetValue(extraction.Animal.Ped.Value, out CursedAnimal value) && value == extraction.Animal && player.Position.DistanceTo(extraction.Animal.Ped.Position) <= 3.5f)
		{
			return AnimalHandsFree(player);
		}
		return false;
	}

	private static void DeleteAnimal(AnimalSpawn spawn)
	{
		CursedAnimal animal = spawn.Animal;
		if (animal != null)
		{
			CursedAnimals.TryRemove(animal.Ped.Value, out CursedAnimal _);
			if (animal.Ped.Exists)
			{
				animal.Ped.Delete();
			}
			spawn.Animal = null;
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void StopAnimals()
	{
		ExtPlayer[] array = (from player in NeptuneEvo.Character.Repository.GetPlayers()
			where AnimalExtractions.ContainsKey(player.GetUUID())
			select player).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			Trigger.CancelTimedUseAnimation(array[num]);
		}
		foreach (AnimalSpawn animalSpawn in AnimalSpawns)
		{
			DeleteAnimal(animalSpawn);
		}
		AnimalExtractions.Clear();
		AnimalLastHurt.Clear();
	}

	private static void TickAnimals(Dictionary<int, ExtPlayer> online)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		KeyValuePair<int, AnimalExtraction>[] array = AnimalExtractions.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, AnimalExtraction> keyValuePair = array[i];
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value) || value.GetSessionData()?.SessionGeneration != keyValuePair.Value.Generation)
			{
				AnimalExtractions.Remove(keyValuePair.Key);
				if (keyValuePair.Value.Animal.Ped.Exists)
				{
					keyValuePair.Value.Animal.Ped.SetSharedData("HW_ANIMAL_BUSY", value: false);
				}
			}
			else if (!AnimalExtractionValid(value, keyValuePair.Value))
			{
				Trigger.CancelTimedUseAnimation(value);
			}
		}
		if (AnimalSpawns.Count == 0)
		{
			for (int j = 0; j < HalloweenConfig.AnimalZones.Length; j++)
			{
				for (int k = 0; k < Math.Clamp(HalloweenConfig.Settings.AnimalsPerZone, 1, 4); k++)
				{
					AnimalSpawns.Add(new AnimalSpawn
					{
						Zone = j,
						Slot = k
					});
				}
			}
		}
		ExtPlayer[] array2 = online.Values.Where(Enabled).ToArray();
		ExtPlayer[] source = array2.Where((ExtPlayer player) => RiftParticipant(player) && !AnimalExtractions.ContainsKey(player.GetUUID())).ToArray();
		foreach (AnimalSpawn spawn in AnimalSpawns)
		{
			ExtPlayer[] array3 = source.Where((ExtPlayer player) => CityRange(player.Position, spawn.Position) <= 200.0).ToArray();
			CursedAnimal animal = spawn.Animal;
			if (animal != null && (!animal.Ped.Exists || array2.Length == 0 || (!AnimalExtractions.Values.Any((AnimalExtraction extraction) => extraction.Animal == animal) && ((animal.Health == 0 && (nowMsk - animal.Died).TotalSeconds >= (double)(animal.Looted ? 10 : 180)) || !online.Values.Any((ExtPlayer player) => player.Dimension == 0 && CityRange(player.Position, spawn.Position) <= 350.0)))))
			{
				DeleteAnimal(spawn);
				animal = null;
			}
			if (animal == null && array3.Length != 0 && nowMsk >= spawn.NextSpawn && online.Values.All((ExtPlayer player) => player.Dimension != 0 || player.Position.DistanceTo(spawn.Position) >= 35f))
			{
				string input = AnimalModels[(spawn.Zone + spawn.Slot) % AnimalModels.Length];
				ExtPed ped = (ExtPed)NAPI.Ped.CreatePed(NAPI.Util.GetHashKey(input), spawn.Position, 0f, dynamic: true, invincible: false, frozen: false, controlLocked: false, 0u);
				if (ped == null || !ped.Exists)
				{
					continue;
				}
				animal = new CursedAnimal
				{
					Ped = ped,
					Spawn = spawn
				};
				spawn.Animal = animal;
				CursedAnimals[ped.Value] = animal;
				ped.SetSharedData("HW_ANIMAL", animal.Token);
				ped.SetSharedData("HW_ANIMAL_HEALTH", animal.Health);
				ped.SetSharedData("HW_ANIMAL_TARGET", -1);
				ped.SetSharedData("HW_ANIMAL_BUSY", value: false);
				ped.SetSharedData("HW_ANIMAL_LOOTED", value: false);
				ped.Controller = array3.OrderBy((ExtPlayer player) => player.Position.DistanceTo(ped.Position)).First();
			}
			if (animal == null || !animal.Ped.Exists)
			{
				continue;
			}
			ExtPlayer extPlayer = array3.OrderBy((ExtPlayer player) => player.Position.DistanceTo(animal.Ped.Position)).FirstOrDefault();
			if (animal.Ped.Controller != extPlayer)
			{
				animal.Ped.Controller = extPlayer;
			}
			if (animal.Health > 0)
			{
				if (CityRange(animal.Ped.Position, spawn.Position) > 100.0)
				{
					animal.Ped.Position = spawn.Position;
				}
				int num = (from player in array3
					where player.Position.DistanceTo(animal.Ped.Position) <= 40f
					orderby player.Position.DistanceTo(animal.Ped.Position)
					select player).FirstOrDefault()?.Value ?? (-1);
				if (animal.Target != num)
				{
					animal.Target = num;
					animal.Ped.SetSharedData("HW_ANIMAL_TARGET", num);
				}
			}
		}
		int[] array4 = AnimalLastHurt.Keys.Where((int uuid) => !online.ContainsKey(uuid)).ToArray();
		foreach (int key in array4)
		{
			AnimalLastHurt.Remove(key);
		}
	}

	internal static bool TryDamageWorldPed(ExtPlayer player, ExtPed ped)
	{
		if (!TryDamageAnimal(player, ped))
		{
			return TryDamageRift(player, ped);
		}
		return true;
	}

	private static bool TryDamageAnimal(ExtPlayer player, ExtPed ped)
	{
		if (!CursedAnimals.TryGetValue(ped.Value, out CursedAnimal animal))
		{
			return false;
		}
		int handle = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) && RiftParticipant(player2) && !AnimalExtractions.ContainsKey(player2.GetUUID()) && ped.Exists && animal.Health > 0 && CursedAnimals.TryGetValue(ped.Value, out CursedAnimal value) && value == animal && !(CityRange(player2.Position, animal.Spawn.Position) > 200.0) && PvPDamageValidator.TryValidatePed(player2, ped, out var damage))
			{
				animal.Health = Math.Max(0, animal.Health - damage);
				ped.SetSharedData("HW_ANIMAL_HEALTH", animal.Health);
				if (animal.Health <= 0)
				{
					animal.Died = ServerTime.NowMsk;
					animal.KillerUuid = player2.GetUUID();
					animal.ColterKill = player2.CurrentWeapon == (WeaponHash)1969216953u;
					animal.Spawn.NextSpawn = animal.Died.AddMinutes(Math.Clamp(HalloweenConfig.Settings.AnimalRespawnMinutes, 1, 1440));
					animal.Target = -1;
					ped.SetSharedData("HW_ANIMAL_TARGET", -1);
				}
			}
		}, "TryDamageAnimal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenAnimals.cs", 151);
		return true;
	}

	private static void AnimalHurt(ExtPlayer player, int id, string token)
	{
		if (RiftParticipant(player) && CursedAnimals.TryGetValue(id, out CursedAnimal value) && !(value.Token != token) && value.Health > 0 && value.Ped.Exists && value.Target == player.Value && !(player.Position.DistanceTo(value.Ped.Position) > 3.5f) && (!AnimalLastHurt.TryGetValue(player.GetUUID(), out var value2) || !((ServerTime.NowMsk - value2).TotalMilliseconds < 1000.0)))
		{
			AnimalLastHurt[player.GetUUID()] = ServerTime.NowMsk;
			CustomDamage.PlayerDamage(player, null, 2725352035u, 10);
		}
	}

	private static void ExtractAnimal(ExtPlayer player, int id, string token)
	{
		int uuid = player.GetUUID();
		if (!RiftParticipant(player) || !CursedAnimals.TryGetValue(id, out CursedAnimal animal) || animal.Token != token || animal.Health != 0 || animal.Looted || !animal.Ped.Exists || AnimalExtractions.Values.Any((AnimalExtraction animalExtraction) => animalExtraction.Animal == animal) || AnimalExtractions.ContainsKey(uuid) || player.Position.DistanceTo(animal.Ped.Position) > 3.5f)
		{
			Send(player, "Сейчас нельзя извлечь модуль из этого животного.");
			return;
		}
		if (!AnimalHandsFree(player) || !string.IsNullOrEmpty(player.GetSessionData()?.TimersData.TimedUseAnimTimer))
		{
			Send(player, "Уберите оружие и освободите руки для извлечения модуля.");
			return;
		}
		AnimalExtraction extraction = new AnimalExtraction
		{
			Animal = animal,
			Generation = player.GetSessionData().SessionGeneration
		};
		AnimalExtractions[uuid] = extraction;
		animal.Ped.SetSharedData("HW_ANIMAL_BUSY", value: true);
		Send(player);
		Trigger.PlayTimedUseAnimation(player, "random@domestic", "pickup_low", 1, Math.Clamp(HalloweenConfig.Settings.AnimalExtractionMilliseconds, 1800, 10000), () =>
		{
			if (AnimalExtractions.TryGetValue(uuid, out AnimalExtraction value) && value == extraction)
			{
				bool flag = AnimalExtractionValid(player, extraction);
				AnimalExtractions.Remove(uuid);
				if (animal.Ped.Exists)
				{
					animal.Ped.SetSharedData("HW_ANIMAL_BUSY", value: false);
				}
				if (!flag)
				{
					Send(player, "Извлечение модуля прервано.");
				}
				else
				{
					animal.Looted = true;
					animal.Died = ServerTime.NowMsk;
					animal.Ped.SetSharedData("HW_ANIMAL_LOOTED", value: true);
					int amount = HalloweenConfig.Settings.Reward("AnimalExtract") * ((!animal.ColterKill || animal.KillerUuid != uuid) ? 1 : 2);
					RiftRewards[animal.Token] = new RiftReward
					{
						Uuid = uuid,
						Handle = player.Value,
						Generation = extraction.Generation,
						Amount = amount,
						Animal = true
					};
					Send(player, "Сохраняем награду за извлечение модуля…");
				}
			}
		}, null, skipPlayIfInVehicle: false, () =>
		{
			if (AnimalExtractions.TryGetValue(uuid, out AnimalExtraction value) && value == extraction)
			{
				AnimalExtractions.Remove(uuid);
				if (animal.Ped.Exists)
				{
					animal.Ped.SetSharedData("HW_ANIMAL_BUSY", value: false);
				}
				if (player.Exists && player.GetSessionData()?.SessionGeneration == extraction.Generation)
				{
					Send(player, "Извлечение модуля прервано.");
				}
			}
		}, waitForClientStart: true);
	}

	public static bool InArena(ExtPlayer player)
	{
		if (ArenaMembers.TryGetValue(player.GetUUID(), out ArenaMember value) && value.Generation == player.GetSessionData()?.SessionGeneration)
		{
			return value.Room?.Dimension == player.Dimension;
		}
		return false;
	}

	private static bool ArenaEligible(ExtPlayer player)
	{
		if (Enabled(player) && Usable(player) && player.Health > 0 && player.Dimension == 0 && Progress.TryGetValue(player.GetUUID(), out HalloweenProgress value) && !value.InMission && !Collections.ContainsKey(player.GetUUID()) && !InMission(player))
		{
			return AnimalHandsFree(player);
		}
		return false;
	}

	private static void JoinArena(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		if (ArenaMembers.ContainsKey(uUID))
		{
			Send(player, "Вы уже участвуете в арене.");
			return;
		}
		if (!ArenaEligible(player))
		{
			Send(player, "Завершите задания, уберите оружие и освободите руки для входа на арену.");
			return;
		}
		ArenaMembers[uUID] = new ArenaMember
		{
			Generation = player.GetSessionData().SessionGeneration
		};
		Send(player, "Вы в очереди на бой с Левиафаном. Для начала требуется 6–12 игроков.");
	}

	private static void ArenaAction(ExtPlayer player, string action, int index, string token)
	{
		int uUID = player.GetUUID();
		if (!ArenaMembers.TryGetValue(uUID, out ArenaMember value) || value.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (value.Stage == "queued")
		{
			if ((action == "arenaLeave" || action == "cancel") ? true : false)
			{
				ArenaMembers.TryRemove(uUID, out ArenaMember _);
				Send(player, "Вы покинули очередь.");
			}
			else
			{
				Send(player, "Ожидаем остальных участников арены.");
			}
			return;
		}
		ArenaRoom room = value.Room;
		if (room == null || room.Token != token)
		{
			return;
		}
		if ((action == "arenaLeave" || action == "cancel") ? true : false)
		{
			FinishArenaMember(player, value, room.Won);
		}
		else
		{
			if (value.Stage == "saving" || Pending.ContainsKey(uUID) || !Enabled(player) || !Usable(player) || player.Dimension != room.Dimension || player.Health <= 0)
			{
				return;
			}
			if (action == "arenaReady" && room.Stage == "loading")
			{
				value.Ready = true;
			}
			else if ((action == "arenaPedHit" || action == "arenaPedHurt") ? true : false)
			{
				ArenaEnemyAction(player, value, action, index);
			}
			else
			{
				if (room.Stage != "active" || value.Stage != "active" || CityRange(player.Position, ArenaCenter) > 150.0 || ServerTime.NowMsk >= room.Deadline || value.Respawn != default(DateTime))
				{
					return;
				}
				bool flag;
				switch (action)
				{
				case "arenaPickup":
					TakeArenaPickup(player, value, index);
					return;
				case "bossHit":
				case "totemHit":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (!flag || index >= 6 || !ArenaShot(player, value))
				{
					return;
				}
				int num = PvPWeaponDamageData.ComputePetDamage((int)NAPI.Util.GetHashKey(value.Weapon), 0, player.Position.DistanceTo(ArenaCenter));
				if (num <= 0)
				{
					return;
				}
				if (action == "totemHit")
				{
					if (room.Totems[index] > 0 && !(player.Position.DistanceTo(HalloweenConfig.Point(HalloweenConfig.Arena["totemsPositions"][index])) > 120f))
					{
						room.Totems[index] = Math.Max(0, room.Totems[index] - num);
					}
				}
				else
				{
					if (!room.Totems.All((int health) => health == 0))
					{
						return;
					}
					num = Math.Max(1, (int)Math.Round((double)num * (double)HalloweenConfig.Arena["hitboxes"][ArenaParts[index]]["damageMult"] / 3.0 * ((value.Losses > 2) ? 0.5 : 1.0)));
					value.Score += Math.Min(room.Health, num);
					room.Health = Math.Max(0, room.Health - num);
					if (room.Health == 0)
					{
						FinishArena(room, won: true);
						return;
					}
					int num2 = Math.Clamp(1 + (room.Maximum - room.Health) * 5 / room.Maximum, 1, 5);
					if (num2 > room.Phase)
					{
						room.Phase = num2;
						room.Totems = Enumerable.Repeat(150, 6).ToArray();
						SpawnArenaEnemies(room);
						SpawnArenaPickups(room);
					}
				}
			}
		}
	}

	private static void StartArena(ExtPlayer[] players)
	{
		uint num = (from index in Enumerable.Range(0, 1000)
			select (uint)(7100000 + index)).FirstOrDefault((uint value) => ArenaRooms.All((ArenaRoom arenaRoom) => arenaRoom.Dimension != value));
		if (num == 0)
		{
			return;
		}
		ArenaRoom room = new ArenaRoom
		{
			Dimension = num,
			Starts = ServerTime.NowMsk.AddSeconds(30.0),
			Health = players.Length * (int)HalloweenConfig.Arena["bossHealthPerPlayer"],
			Maximum = players.Length * (int)HalloweenConfig.Arena["bossHealthPerPlayer"]
		};
		ArenaRooms.Add(room);
		ExtPlayer[] array = players;
		foreach (ExtPlayer player in array)
		{
			int uuid = player.GetUUID();
			ArenaMember member = ArenaMembers[uuid];
			member.Room = room;
			member.Stage = "starting";
			room.Members.Add(uuid);
			Vector3 position = player.Position;
			int health = player.Health;
			int armor = player.Armor;
			Persist(player, (HalloweenProgress state) =>
			{
				state.InMission = true;
				state.ActiveActivity = "arena";
				state.ArenaReturn = position;
				state.ArenaHealth = health;
				state.ArenaArmor = armor;
			}, () =>
			{
				if (ArenaMembers.TryGetValue(uuid, out ArenaMember value) && value == member)
				{
					if (!Enabled(player) || !Usable(player) || player.Health <= 0 || player.Dimension != 0 || !AnimalHandsFree(player) || room.Stage != "loading")
					{
						FinishArenaMember(player, member, won: false);
					}
					else
					{
						JToken jToken = HalloweenConfig.Arena["spawnPoints"][Array.IndexOf(players, player)];
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Point(jToken), room.Dimension, instancedFullVoiceAndRadioReset: true, (float)jToken["r"]);
						player.SetSharedData("HW_ARENA", room.Token);
						AnticheatTac.SetPlayerHealth(player, 100);
						AnticheatTac.SetPlayerArmor(player, 0);
						GiveWeapon(player, member.Weapon, 9999);
						Send(player, "Загружаем арену. Дождитесь готовности остальных игроков.");
					}
				}
			}, () =>
			{
				room.Members.Remove(uuid);
				ArenaMembers.TryRemove(uuid, out ArenaMember _);
			});
		}
	}

	private static void TickArena(Dictionary<int, ExtPlayer> online)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		KeyValuePair<int, ArenaMember>[] array = ArenaMembers.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, ArenaMember> keyValuePair = array[i];
			ArenaMember value = keyValuePair.Value;
			ArenaMember value3;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value.Generation != value2.GetSessionData()?.SessionGeneration)
			{
				value.Room?.Members.Remove(keyValuePair.Key);
				ArenaMembers.TryRemove(keyValuePair.Key, out value3);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				if (value.Stage == "saving")
				{
					if (nowMsk >= value.Retry)
					{
						FinishArenaMember(value2, value, value.Won);
					}
					continue;
				}
				if (value.Stage == "queued")
				{
					if (!ArenaEligible(value2))
					{
						ArenaMembers.TryRemove(keyValuePair.Key, out value3);
						Send(value2, "Очередь отменена: условия входа изменились.");
					}
					continue;
				}
				ArenaRoom room = value.Room;
				if (!Enabled(value2) || !Usable(value2) || value2.Health <= 0 || value2.Dimension != room.Dimension)
				{
					FinishArenaMember(value2, value, won: false);
					continue;
				}
				if (CityRange(value2.Position, ArenaCenter) > (double)(float)HalloweenConfig.Arena["center"]["radius"])
				{
					if (value.Outside == default(DateTime))
					{
						value.Outside = nowMsk;
					}
					if ((nowMsk - value.Outside).TotalMilliseconds >= (double)(int)HalloweenConfig.Arena["outOfArenaTimeoutDuration"])
					{
						FinishArenaMember(value2, value, won: false);
						continue;
					}
				}
				else
				{
					value.Outside = default;
				}
				if (room.Stage == "active" && value.Respawn != default(DateTime) && nowMsk >= value.Respawn)
				{
					value.Respawn = default;
					JToken jToken = HalloweenConfig.Arena["spawnPoints"][0];
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(value2, HalloweenConfig.Point(jToken), room.Dimension, instancedFullVoiceAndRadioReset: true, (float)jToken["r"]);
					AnticheatTac.SetPlayerHealth(value2, 100);
					GiveWeapon(value2, value.Weapon, 9999);
				}
			}
		}
		ExtPlayer[] array2 = (from entry in ArenaMembers
			where entry.Value.Stage == "queued" && !Pending.ContainsKey(entry.Key) && online.ContainsKey(entry.Key)
			select online[entry.Key]).Take(12).ToArray();
		if (array2.Length >= 6 || (array2.Length != 0 && array2.All(Preview)))
		{
			StartArena(array2);
		}
		ArenaRoom[] array3 = ArenaRooms.ToArray();
		ExtPlayer[] array6;
		foreach (ArenaRoom arenaRoom in array3)
		{
			ExtPlayer[] array4 = (from uuid in arenaRoom.Members.Where(online.ContainsKey)
				select online[uuid]).ToArray();
			ExtPlayer[] array5 = array4.Where((ExtPlayer player) => ArenaMembers.TryGetValue(player.GetUUID(), out ArenaMember value5) && value5.Stage != "saving").ToArray();
			if (array5.Length == 0)
			{
				DeleteArenaEnemies(arenaRoom);
				ArenaRooms.Remove(arenaRoom);
				continue;
			}
			if (arenaRoom.Stage == "loading")
			{
				if ((array5.Length >= 6 || array5.All(Preview)) && array5.All((ExtPlayer player) => ArenaMembers[player.GetUUID()].Ready && !Pending.ContainsKey(player.GetUUID())))
				{
					arenaRoom.Stage = "countdown";
					arenaRoom.Starts = nowMsk.AddMilliseconds((int)HalloweenConfig.Arena["coutdownDuration"]);
				}
				if (arenaRoom.Stage == "loading" && nowMsk >= arenaRoom.Starts)
				{
					FinishArena(arenaRoom, won: false);
					continue;
				}
			}
			else if (arenaRoom.Stage == "countdown" && nowMsk >= arenaRoom.Starts)
			{
				if (array5.Length < 6 && !array5.All(Preview))
				{
					FinishArena(arenaRoom, won: false);
					continue;
				}
				arenaRoom.Stage = "active";
				arenaRoom.Deadline = nowMsk.AddMilliseconds((int)HalloweenConfig.Arena["matchDuration"]);
				arenaRoom.NextAttack = nowMsk.AddSeconds(8.0);
				array6 = array5;
				foreach (ExtPlayer extPlayer in array6)
				{
					ArenaMembers[extPlayer.GetUUID()].Stage = "active";
				}
				SpawnArenaEnemies(arenaRoom);
				SpawnArenaPickups(arenaRoom);
			}
			else if (arenaRoom.Stage == "active")
			{
				if (nowMsk >= arenaRoom.Deadline)
				{
					FinishArena(arenaRoom, won: false);
					continue;
				}
				TickArenaEnemies(arenaRoom, array5);
				TickArenaCombat(arenaRoom, array5);
			}
			else if (arenaRoom.Stage == "ending" && nowMsk >= arenaRoom.Ends)
			{
				array6 = array5;
				foreach (ExtPlayer extPlayer2 in array6)
				{
					FinishArenaMember(extPlayer2, ArenaMembers[extPlayer2.GetUUID()], arenaRoom.Won);
				}
			}
			array6 = array4;
			for (int num = 0; num < array6.Length; num++)
			{
				Send(array6[num]);
			}
		}
		array6 = array2;
		foreach (ExtPlayer extPlayer3 in array6)
		{
			if (ArenaMembers.TryGetValue(extPlayer3.GetUUID(), out ArenaMember value4) && value4.Stage == "queued")
			{
				Send(extPlayer3);
			}
		}
	}

	private static void ArenaHurt(ExtPlayer player, ArenaMember member, int damage)
	{
		if (!(member.Stage != "active") && !(member.Respawn != default(DateTime)) && damage > 0)
		{
			if (player.Health <= damage)
			{
				member.Losses++;
				member.Respawn = ServerTime.NowMsk.AddMilliseconds((int)HalloweenConfig.Arena["respawnTime"]);
				GiveWeapon(player, "weapon_unarmed", 0);
				AnticheatTac.SetPlayerHealth(player, 1);
			}
			else
			{
				AnticheatTac.SetPlayerHealth(player, player.Health - damage);
			}
		}
	}

	private static void FinishArena(ArenaRoom room, bool won)
	{
		if (room.Stage == "ending")
		{
			return;
		}
		room.Stage = "ending";
		room.Won = won;
		room.Ends = ServerTime.NowMsk.AddMilliseconds(won ? ((int)HalloweenConfig.Arena["endingSceneDuration"]) : 0);
		room.Attack = null;
		room.Pickups.Clear();
		DeleteArenaEnemies(room);
		ExtPlayer[] array = (from player in NeptuneEvo.Character.Repository.GetPlayers()
			where player.Exists && room.Members.Contains(player.GetUUID())
			select player).ToArray();
		foreach (ExtPlayer extPlayer in array)
		{
			if (ArenaMembers.TryGetValue(extPlayer.GetUUID(), out ArenaMember value) && value.Generation == extPlayer.GetSessionData()?.SessionGeneration)
			{
				if (!won)
				{
					FinishArenaMember(extPlayer, value, won: false);
					continue;
				}
				value.Respawn = default;
				GiveWeapon(extPlayer, "weapon_unarmed", 0);
				string text = "arena:" + room.Token + ":" + extPlayer.GetUUID();
				RiftRewards[text] = new RiftReward
				{
					Uuid = extPlayer.GetUUID(),
					Handle = extPlayer.Value,
					Generation = value.Generation,
					Amount = HalloweenConfig.Settings.Reward("ArenaWin"),
					Arena = true,
					Completion = "arena:" + room.Token
				};
				SaveRiftReward(text, RiftRewards[text]);
				Send(extPlayer);
			}
		}
	}

	private static void RestoreArena(ExtPlayer player, HalloweenProgress state)
	{
		player.SetSharedData("HW_ARENA", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		Vector3 vector = state.ArenaReturn ?? HalloweenConfig.Npc;
		if (!float.IsFinite(vector.X) || !float.IsFinite(vector.Y) || !float.IsFinite(vector.Z))
		{
			vector = HalloweenConfig.Npc;
		}
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, vector, 0u, instancedFullVoiceAndRadioReset: true);
		if (Usable(player, onFoot: false) && player.Health > 0)
		{
			AnticheatTac.SetPlayerHealth(player, Math.Clamp(state.ArenaHealth, 1, 100));
			AnticheatTac.SetPlayerArmor(player, Math.Clamp(state.ArenaArmor, 0, 100));
		}
	}

	private static void FinishArenaMember(ExtPlayer player, ArenaMember member, bool won)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		member.Stage = "saving";
		member.Won = won;
		member.Retry = ServerTime.NowMsk.AddSeconds(5.0);
		ArenaRoom room = member.Room;
		HalloweenProgress state = Progress[uuid];
		if (player.Dimension == room.Dimension)
		{
			RestoreArena(player, state);
		}
		else
		{
			player.SetSharedData("HW_ARENA", "");
			GiveWeapon(player, "weapon_unarmed", 0);
		}
		Persist(player, (HalloweenProgress halloweenProgress) =>
		{
			halloweenProgress.InMission = false;
			halloweenProgress.ActiveActivity = "";
			halloweenProgress.ArenaReturn = null;
			if (won && halloweenProgress.Completions.Add("arena:" + room.Token))
			{
				halloweenProgress.ArenaRuns++;
				checked
				{
					halloweenProgress.Crystals += HalloweenConfig.Settings.Reward("ArenaWin");
				}
			}
		}, () =>
		{
			room.Members.Remove(uuid);
			ArenaMembers.TryRemove(uuid, out ArenaMember _);
			Send(player, won ? string.Format("Левиафан повержен! Начислено {0} кристаллов.", HalloweenConfig.Settings.Reward("ArenaWin")) : "Бой на арене завершён без победы.");
		});
	}

	private static object ArenaState(ExtPlayer player)
	{
		ArenaMembers.TryGetValue(player.GetUUID(), out ArenaMember value);
		ArenaRoom arenaRoom = value?.Room;
		return new
		{
			queued = (value?.Stage == "queued"),
			waiting = Enumerable.Count(ArenaMembers.Values, (ArenaMember arenaMember) => arenaMember.Stage == "queued"),
			minPlayers = 6,
			maxPlayers = 12,
			reward = HalloweenConfig.Settings.Reward("ArenaWin"),
			match = ((arenaRoom == null) ? null : new
			{
				token = arenaRoom.Token,
				dimension = arenaRoom.Dimension,
				stage = ((value.Stage == "saving") ? "saving" : arenaRoom.Stage),
				startsAt = Unix(arenaRoom.Starts),
				deadline = Unix(arenaRoom.Deadline),
				health = arenaRoom.Health,
				max = arenaRoom.Maximum,
				phase = arenaRoom.Phase,
				totems = arenaRoom.Totems,
				players = arenaRoom.Members.Count,
				score = value.Score,
				losses = value.Losses,
				respawnAt = Unix(value.Respawn),
				outsideAt = Unix(value.Outside),
				weapon = value.Weapon,
				config = HalloweenConfig.Arena,
				won = arenaRoom.Won,
				endsAt = Unix(arenaRoom.Ends),
				pickups = (from pickup in arenaRoom.Pickups
					where ServerTime.NowMsk >= pickup.ReadyAt
					select new
					{
						id = pickup.Id,
						kind = pickup.Kind,
						spot = pickup.Spot
					}).ToArray(),
				attack = ((arenaRoom.Attack == null) ? null : new
				{
					id = arenaRoom.Attack.Id,
					kind = arenaRoom.Attack.Kind,
					x = arenaRoom.Attack.Position.X,
					y = arenaRoom.Attack.Position.Y,
					z = arenaRoom.Attack.Position.Z,
					impact = Unix(arenaRoom.Attack.Impact),
					expires = Unix(arenaRoom.Attack.Expires),
					started = Unix(arenaRoom.Attack.Started),
					origin = new
					{
						x = arenaRoom.Attack.Origin.X,
						y = arenaRoom.Attack.Origin.Y,
						z = arenaRoom.Attack.Origin.Z
					},
					heading = arenaRoom.Attack.Heading
				})
			})
		};
	}

	private static bool ArenaShot(ExtPlayer player, ArenaMember member)
	{
		uint hashKey = NAPI.Util.GetHashKey(member.Weapon);
		if (player.CurrentWeapon != (WeaponHash)hashKey || player.GetSharedData<int>("HW_WEAPON") != (int)hashKey)
		{
			return false;
		}
		float num = (PvPWeaponDamageData.TryGetConfig((int)hashKey, out var config) ? Math.Clamp(config.Time * 1000f, 100f, 3000f) : 150f);
		if ((ServerTime.NowMsk - member.LastShot).TotalMilliseconds < (double)num)
		{
			return false;
		}
		member.LastShot = ServerTime.NowMsk;
		return true;
	}

	private static void SpawnArenaPickups(ArenaRoom room)
	{
		room.Pickups.Clear();
		string[] array = (from property in HalloweenConfig.Arena["itemsData"].Children<JProperty>()
			where property.Name.StartsWith("weapon_", StringComparison.Ordinal)
			select property.Name).ToArray();
		int num = HalloweenConfig.Arena["weaponPos"].Count();
		for (int num2 = 0; num2 < 12; num2++)
		{
			room.Pickups.Add(new ArenaPickup
			{
				Id = num2,
				Spot = num2 * 3 % num,
				Kind = ((num2 % 3 == 0) ? "health" : array[(num2 + (room.Phase - 1) * 4) % array.Length])
			});
		}
	}

	private static void TakeArenaPickup(ExtPlayer player, ArenaMember member, int id)
	{
		ArenaPickup arenaPickup = member.Room.Pickups.FirstOrDefault((ArenaPickup value) => value.Id == id);
		if (arenaPickup == null || ServerTime.NowMsk < arenaPickup.ReadyAt || (ServerTime.NowMsk - member.LastPickup).TotalMilliseconds < 250.0 || player.Position.DistanceTo(HalloweenConfig.Point(HalloweenConfig.Arena["weaponPos"][arenaPickup.Spot])) > 2.5f)
		{
			return;
		}
		JToken jToken = HalloweenConfig.Arena["itemsData"][arenaPickup.Kind];
		if ((int)jToken["medkit"] > 0)
		{
			if (player.Health >= 100)
			{
				return;
			}
			AnticheatTac.SetPlayerHealth(player, Math.Min(100, player.Health + (int)jToken["medkit"]));
		}
		else
		{
			member.Weapon = arenaPickup.Kind;
			GiveWeapon(player, member.Weapon, (int)jToken["ammo"]);
		}
		member.LastPickup = ServerTime.NowMsk;
		arenaPickup.ReadyAt = ServerTime.NowMsk.AddSeconds(30.0);
		Send(player, "Предмет подобран.");
	}

	private static ArenaAttack NextArenaAttack(ArenaRoom room, Vector3 target)
	{
		int num = room.Phase switch
		{
			1 => 2, 
			2 => 4, 
			3 => 5, 
			4 => 6, 
			_ => 7, 
		};
		string text = ArenaAttacks[room.AttackId % num];
		int num2 = text switch
		{
			"lightning" => 4000, 
			"toxic" => 3900, 
			"breath" => 1500, 
			_ => 3000, 
		};
		int num3 = text switch
		{
			"fire" => 7000, 
			"toxic" => 10000, 
			"breath" => 4500, 
			"platform" => 2000, 
			_ => 1000, 
		};
		Vector3 vector = HalloweenConfig.Point(HalloweenConfig.Arena["bossSpawnPosition"]);
		return new ArenaAttack
		{
			Id = ++room.AttackId,
			Kind = text,
			Position = new Vector3(target.X, target.Y, target.Z),
			Origin = vector,
			Heading = (float)(Math.Atan2(0f - (target.X - vector.X), target.Y - vector.Y) * 180.0 / Math.PI),
			Started = ServerTime.NowMsk,
			Impact = ServerTime.NowMsk.AddMilliseconds(num2),
			Expires = ServerTime.NowMsk.AddMilliseconds(num2 + num3)
		};
	}

	private static bool ArenaAttackContains(ArenaAttack attack, Vector3 position, DateTime now)
	{
		if (now < attack.Impact || now >= attack.Expires)
		{
			return false;
		}
		if (attack.Kind == "fire")
		{
			double num = Math.Clamp((now - attack.Impact).TotalMilliseconds / 7000.0, 0.0, 1.0);
			Vector3 right = attack.Origin + (attack.Position - attack.Origin) * (float)num;
			return position.DistanceTo(right) <= 3f;
		}
		if (attack.Kind == "breath")
		{
			if (Math.Abs(position.Z - attack.Position.Z) > 6f || CityRange(position, attack.Origin) > 45.0)
			{
				return false;
			}
			double num2 = Math.Atan2(0f - (position.X - attack.Origin.X), position.Y - attack.Origin.Y) * 180.0 / Math.PI;
			double num3 = (double)(attack.Heading - 45f) + 90.0 * Math.Clamp((now - attack.Impact).TotalMilliseconds / 4500.0, 0.0, 1.0);
			return Math.Abs((num2 - num3 + 540.0) % 360.0 - 180.0) <= 12.0;
		}
		return position.DistanceTo(attack.Position) <= (float)((attack.Kind == "toxic") ? 3 : 4);
	}

	private static void TickArenaCombat(ArenaRoom room, ExtPlayer[] players)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		ArenaAttack attack = room.Attack;
		if (attack != null && nowMsk >= attack.Expires)
		{
			room.Attack = null;
		}
		else if (attack != null)
		{
			foreach (ExtPlayer extPlayer in players)
			{
				int uUID = extPlayer.GetUUID();
				ArenaMember arenaMember = ArenaMembers[uUID];
				if (arenaMember.Respawn != default(DateTime) || !ArenaAttackContains(attack, extPlayer.Position, nowMsk))
				{
					continue;
				}
				bool flag;
				switch (attack.Kind)
				{
				case "fire":
				case "toxic":
				case "breath":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				bool flag2 = flag;
				if ((!flag2 || !attack.HurtAt.TryGetValue(uUID, out var value) || !((nowMsk - value).TotalMilliseconds < 1000.0)) && (flag2 || attack.Hit.Add(uUID)))
				{
					attack.HurtAt[uUID] = nowMsk;
					ArenaHurt(extPlayer, arenaMember, attack.Kind switch
					{
						"fire" => 20, 
						"toxic" => 20, 
						"breath" => 30, 
						"platform" => 35, 
						_ => 65, 
					});
					if (attack.Kind == "platform" && arenaMember.Respawn == default(DateTime))
					{
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(extPlayer, new Vector3(extPlayer.Position.X, extPlayer.Position.Y, attack.Position.Z + 10f), room.Dimension, instancedFullVoiceAndRadioReset: true);
					}
				}
			}
		}
		if (room.Attack == null && !(nowMsk < room.NextAttack))
		{
			ExtPlayer[] array = players.Where((ExtPlayer player) => ArenaMembers[player.GetUUID()].Respawn == default(DateTime) && CityRange(player.Position, ArenaCenter) <= 150.0).ToArray();
			if (array.Length != 0)
			{
				room.Attack = NextArenaAttack(room, array[Random.Next(array.Length)].Position);
				room.NextAttack = room.Attack.Expires.AddSeconds(2.0);
			}
		}
	}

	private static void DeleteArenaEnemies(ArenaRoom room)
	{
		KeyValuePair<int, ArenaEnemy>[] array = ArenaEnemies.Where((KeyValuePair<int, ArenaEnemy> entry) => entry.Value.Room == room).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<int, ArenaEnemy> keyValuePair = array[num];
			ArenaEnemies.Remove(keyValuePair.Key);
			if (keyValuePair.Value.Ped.Exists)
			{
				keyValuePair.Value.Ped.Delete();
			}
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void StopArena()
	{
		ArenaRoom[] array = ArenaRooms.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			DeleteArenaEnemies(array[i]);
		}
	}

	private static void SpawnArenaEnemies(ArenaRoom room)
	{
		JToken jToken = HalloweenConfig.Arena["pedsLevels"][Math.Min(4, room.Phase).ToString()];
		JToken jToken2 = HalloweenConfig.Arena["pedsPositions"];
		int num = Math.Min(12, room.Members.Count);
		for (int i = 0; i < num; i++)
		{
			if (Enumerable.Count(ArenaEnemies.Values, (ArenaEnemy enemy) => enemy.Room == room && enemy.Health > 0) >= 12)
			{
				break;
			}
			JToken jToken3 = jToken2[i];
			ExtPed extPed = (ExtPed)NAPI.Ped.CreatePed(NAPI.Util.GetHashKey((string?)jToken["model"]), HalloweenConfig.Point(jToken3), (float)jToken3["r"], dynamic: true, invincible: false, frozen: false, controlLocked: false, room.Dimension);
			if ((object)extPed != null && extPed.Exists)
			{
				ArenaEnemy arenaEnemy = new ArenaEnemy
				{
					Ped = extPed,
					Room = room,
					Weapon = (string?)jToken["weapon"],
					Health = (int)jToken["hp"]
				};
				ArenaEnemies[extPed.Value] = arenaEnemy;
				extPed.SetSharedData("HW_ARENA", room.Token);
				extPed.SetSharedData("HW_ARENA_HEALTH", arenaEnemy.Health);
				extPed.SetSharedData("HW_ARENA_WEAPON", arenaEnemy.Weapon);
				extPed.SetSharedData("HW_ARENA_TARGET", -1);
			}
		}
	}

	private static void TickArenaEnemies(ArenaRoom room, ExtPlayer[] players)
	{
		KeyValuePair<int, ArenaEnemy>[] array = ArenaEnemies.Where((KeyValuePair<int, ArenaEnemy> entry) => entry.Value.Room == room).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<int, ArenaEnemy> keyValuePair = array[num];
			ArenaEnemy enemy = keyValuePair.Value;
			if (!enemy.Ped.Exists || (enemy.Health <= 0 && (ServerTime.NowMsk - enemy.Died).TotalSeconds >= 5.0))
			{
				ArenaEnemies.Remove(keyValuePair.Key);
				if (enemy.Ped.Exists)
				{
					enemy.Ped.Delete();
				}
			}
			else if (enemy.Health > 0)
			{
				ExtPlayer extPlayer = (from player in players
					where ArenaMembers[player.GetUUID()].Respawn == default(DateTime)
					orderby player.Position.DistanceTo(enemy.Ped.Position)
					select player).FirstOrDefault();
				if (CityRange(enemy.Ped.Position, ArenaCenter) > 180.0)
				{
					enemy.Ped.Position = ArenaCenter;
				}
				if (enemy.Ped.Controller != extPlayer)
				{
					enemy.Ped.Controller = extPlayer;
				}
				int num2 = ((extPlayer == null) ? (-1) : extPlayer.Value);
				if (enemy.Ped.GetSharedData<int>("HW_ARENA_TARGET") != num2)
				{
					enemy.Ped.SetSharedData("HW_ARENA_TARGET", num2);
				}
			}
		}
	}

	private static void ArenaEnemyAction(ExtPlayer player, ArenaMember member, string action, int index)
	{
		ArenaRoom room = member.Room;
		if (room.Stage != "active" || member.Stage != "active" || member.Respawn != default(DateTime) || !Usable(player) || player.Health <= 0 || !ArenaEnemies.TryGetValue(index, out ArenaEnemy value) || value.Room != room || !value.Ped.Exists || value.Health <= 0 || player.Position.DistanceTo(value.Ped.Position) > 120f)
		{
			return;
		}
		if (action == "arenaPedHit")
		{
			if (!ArenaShot(player, member))
			{
				return;
			}
			int num = PvPWeaponDamageData.ComputePetDamage((int)NAPI.Util.GetHashKey(member.Weapon), 0, player.Position.DistanceTo(value.Ped.Position));
			if (num > 0)
			{
				value.Health = Math.Max(0, value.Health - num);
				value.Ped.SetSharedData("HW_ARENA_HEALTH", value.Health);
				if (value.Health == 0)
				{
					value.Died = ServerTime.NowMsk;
					value.Ped.SetSharedData("HW_ARENA_TARGET", -1);
					AnticheatTac.SetPlayerHealth(player, 100);
				}
			}
		}
		else if (action == "arenaPedHurt" && value.Ped.GetSharedData<int>("HW_ARENA_TARGET") == player.Value && (ServerTime.NowMsk - member.LastHurt).TotalMilliseconds >= 500.0)
		{
			member.LastHurt = ServerTime.NowMsk;
			int value2 = PvPWeaponDamageData.ComputePetDamage((int)NAPI.Util.GetHashKey(value.Weapon), 0, player.Position.DistanceTo(value.Ped.Position));
			ArenaHurt(player, member, Math.Clamp(value2, 1, 50));
		}
	}

	private static bool BloodMoonAvailable(ExtPlayer player)
	{
		if (Enabled(player))
		{
			return HalloweenBloodMoonRules.IsNight(ServerTime.NowMsk);
		}
		return false;
	}

	private static void BloodMoonRole(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (!BloodMoonAvailable(player))
		{
			Send(player, "Активность работает с 17:00 до 05:00!");
			return;
		}
		if (!Usable(player) || player.Dimension != 0 || Progress[uuid].InMission)
		{
			Send(player, "Получение роли сейчас недоступно.");
			return;
		}
		DateTime round = HalloweenBloodMoonRules.Round(ServerTime.NowMsk);
		if (Progress[uuid].BloodMoonRound == round && Progress[uuid].BloodMoonRole != "")
		{
			Send(player, (Progress[uuid].BloodMoonRole == "neutral") ? "Вы выбыли. Дождитесь смены ролей." : "У вас уже есть роль!");
			return;
		}
		string role = ((Random.Next(2) == 0) ? "human" : "vampire");
		int uses = Math.Clamp((role == "human") ? HalloweenConfig.Settings.BloodMoonStakes : HalloweenConfig.Settings.BloodMoonBites, 1, 100);
		Persist(player, (HalloweenProgress state) =>
		{
			if (!HalloweenBloodMoonRules.IsNight(ServerTime.NowMsk) || round != HalloweenBloodMoonRules.Round(ServerTime.NowMsk))
			{
				throw new InvalidOperationException("Blood Moon round ended before role assignment");
			}
			HalloweenBloodMoonRules.Normalize(state, ServerTime.NowMsk);
			if (!(state.BloodMoonRole != ""))
			{
				state.BloodMoonRole = role;
				state.BloodMoonUses = uses;
			}
		}, () =>
		{
			ExtPlayer player2 = player;
			string message = ((Progress[uuid].BloodMoonRole == "neutral") ? "Вы выбыли. Дождитесь смены ролей." : ((Progress[uuid].BloodMoonRole == "vampire") ? "Ваша роль — вампир. Используйте G — Укусить." : "Ваша роль — человек. Используйте G — Вбить осиновый кол."));
			Send(player2, message);
		});
		Send(player);
	}

	private static bool CanBloodMoonInteract(ExtPlayer player, ExtPlayer target)
	{
		if (player != target && player.Exists && target.Exists && player.GetUUID() > 0 && target.GetUUID() > 0 && Usable(player) && Usable(target) && player.Dimension == 0 && target.Dimension == 0 && player.Position.DistanceTo(target.Position) <= 3f && player.GetSessionData().LastActive.WeaponSqlId <= 0 && !WorkToolHandLogic.IsHandsBusy(player))
		{
			return !MaterialCarryService.HasCarry(player);
		}
		return false;
	}

	private static void BloodMoonAction(ExtPlayer player, int targetId, bool bite)
	{
		int uuid = player.GetUUID();
		ExtPlayer playerByID = Main.GetPlayerByID(targetId);
		if (!BloodMoonAvailable(player))
		{
			Send(player, "Активность работает с 17:00 до 05:00!");
			return;
		}
		if (playerByID == null || !CanBloodMoonInteract(player, playerByID))
		{
			Send(player, "Подойдите к игроку пешком и освободите руки.");
			return;
		}
		int targetUuid = playerByID.GetUUID();
		if (uuid == targetUuid || !Progress.TryGetValue(targetUuid, out HalloweenProgress value) || !HalloweenBloodMoonRules.Participates(value, ServerTime.NowMsk) || value.InMission || Progress[uuid].InMission)
		{
			Send(player, "Данный игрок не участвует в активности или занят заданием.");
			return;
		}
		HalloweenProgress halloweenProgress = Progress[uuid];
		if (!HalloweenBloodMoonRules.Participates(halloweenProgress, ServerTime.NowMsk) || halloweenProgress.BloodMoonRole != (bite ? "vampire" : "human") || halloweenProgress.BloodMoonUses <= 0)
		{
			Send(player, "У вас нет нужной роли или закончились попытки.");
		}
		else
		{
			if (!Pending.TryAdd(uuid, 0))
			{
				return;
			}
			byte value2;
			if (!Pending.TryAdd(targetUuid, 0))
			{
				Pending.TryRemove(uuid, out value2);
				Send(player, "Игрок занят предыдущим действием.");
				return;
			}
			DateTime round = HalloweenBloodMoonRules.Round(ServerTime.NowMsk);
			int actorHandle = player.Value;
			int actorGeneration = player.GetSessionData().SessionGeneration;
			int targetHandle = playerByID.Value;
			int targetGeneration = playerByID.GetSessionData().SessionGeneration;
			Send(player);
			Send(playerByID);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				(HalloweenProgress Actor, HalloweenProgress Target, string TargetRole)? result = null;
				try
				{
					result = await HalloweenStore.BloodMoonActionAsync(HalloweenConfig.Settings.Season, uuid, targetUuid, round, bite).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"BloodMoon actor={uuid} target={targetUuid}: {arg}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Pending.TryRemove(uuid, out var value3);
					Pending.TryRemove(targetUuid, out value3);
					if (result.HasValue)
					{
						(HalloweenProgress, HalloweenProgress, string) valueOrDefault = result.GetValueOrDefault();
						Progress[uuid] = valueOrDefault.Item1;
						Progress[targetUuid] = valueOrDefault.Item2;
						if (Trigger.TryResolvePlayer(actorHandle, actorGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
						{
							int num = HalloweenConfig.Settings.Reward(bite ? "BloodMoonBite" : "BloodMoonStake");
							string message = ((bite && valueOrDefault.Item3 == "vampire") ? "Вы укусили вампира и выбываете до следующей смены ролей." : ((!bite && valueOrDefault.Item3 == "human") ? $"Это человек. Осталось кольев: {valueOrDefault.Item1.BloodMoonUses}." : string.Format("{0}. Начислено {1} кристаллов. Осталось попыток: {2}.", bite ? "Человек укушен" : "Вампир изгнан", num, valueOrDefault.Item1.BloodMoonUses)));
							Send(player2, message);
							Commands.RPChat("sme", player2, bite ? "кусает игрока, раскрывая свою роль вампира" : "использует осиновый кол, раскрывая свою роль охотника");
						}
						if (Trigger.TryResolvePlayer(targetHandle, targetGeneration, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == targetUuid)
						{
							ExtPlayer player4 = player3;
							string message2 = ((valueOrDefault.Item2.BloodMoonRole == "neutral") ? "Вы выбыли из «Кровавой луны» до следующей смены ролей." : (bite ? "Вас укусил другой вампир. Он сломал свои клыки и выбыл из игры." : "Вас проверили осиновым колом. Для человека это безвредно."));
							Send(player4, message2);
						}
					}
					else
					{
						Progress.Remove(uuid);
						Progress.Remove(targetUuid);
						if (Trigger.TryResolvePlayer(actorHandle, actorGeneration, requireGeneration: true, out ExtPlayer player5))
						{
							Send(player5, "Действие не подтверждено. Обновляем состояние.");
						}
						if (Trigger.TryResolvePlayer(targetHandle, targetGeneration, requireGeneration: true, out ExtPlayer player6))
						{
							Send(player6, "Обновляем состояние события.");
						}
					}
				}, "BloodMoonAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenBloodMoon.cs", 112).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BloodMoonAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenBloodMoon.cs", 107) != TaskQueueAdmitResult.Accepted)
			{
				Pending.TryRemove(uuid, out value2);
				Pending.TryRemove(targetUuid, out value2);
				Send(player, "Сервер занят. Повторите действие.");
				Send(playerByID);
			}
		}
	}

	private static void TickBloodMoon(Dictionary<int, ExtPlayer> online)
	{
		foreach (KeyValuePair<int, ExtPlayer> item in online)
		{
			ExtPlayer value = item.Value;
			bool flag = BloodMoonAvailable(value) && Progress.TryGetValue(item.Key, out HalloweenProgress value2) && HalloweenBloodMoonRules.Participates(value2, ServerTime.NowMsk) && !value2.InMission && Usable(value) && value.Dimension == 0;
			if (!value.HasSharedData("HW_BLOODMOON") || value.GetSharedData<bool>("HW_BLOODMOON") != flag)
			{
				value.SetSharedData("HW_BLOODMOON", flag);
			}
		}
	}

	internal static bool IsCombatMission(ExtPlayer player)
	{
		if (!IsEscapeMission(player) && !IsMonumentMission(player))
		{
			if (Cities.TryGetValue(player.GetUUID(), out City value) && (value.Stage == "flight" || value.Stage == "combat") && value.Generation == player.GetSessionData()?.SessionGeneration)
			{
				return value.Dimension == player.Dimension;
			}
			return false;
		}
		return true;
	}

	private static double CityRange(Vector3 left, Vector3 right)
	{
		return Math.Sqrt(Math.Pow(left.X - right.X, 2.0) + Math.Pow(left.Y - right.Y, 2.0));
	}

	private static void BeginCity(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.CityNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к Ардену Микелсу пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].CityCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторная защита города пока недоступна.");
			return;
		}
		City city = new City
		{
			Generation = player.GetSessionData().SessionGeneration,
			Dimension = (uint)(7000000 + player.Value),
			Variant = Random.Next(HalloweenConfig.CityVariants.Length)
		};
		Cities[uuid] = city;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "city";
		}, () =>
		{
			if (Cities.TryGetValue(uuid, out City value) && value == city)
			{
				if (!Enabled(player) || !Usable(player) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.CityNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
				{
					EndCity(player, city, success: false);
				}
				else
				{
					city.Stage = "flight";
					city.StartedAt = ServerTime.NowMsk;
					city.Deadline = ServerTime.NowMsk.AddMinutes(10.0);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Point(HalloweenConfig.City["teleportToStart"]["position"]), city.Dimension, instancedFullVoiceAndRadioReset: true, (float)HalloweenConfig.City["teleportToStart"]["rotation"]);
					player.SetSharedData("HW_CITY", city.Token);
					GiveWeapon(player, "weapon_unarmed", 0);
					if (!CreateCityVehicle(player, city, 1))
					{
						EndCity(player, city, success: false);
					}
					else
					{
						VehicleManager.SafeSetIntoVehicle(player, city.Vehicle);
						Send(player, "Летите на Oppressor прямо в разлом. Управление полётом: Ctrl и Shift.");
					}
				}
			}
		}, () =>
		{
			Cities.Remove(uuid);
		});
	}

	private static bool CreateCityVehicle(ExtPlayer player, City city, int stage)
	{
		DeleteCityVehicle(city);
		JToken jToken = city.Config["vehicles"][stage.ToString()];
		city.Vehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey((string?)jToken["model"]), HalloweenConfig.Point(jToken["position"]), (float)jToken["heading"], 0, 0, $"HW{player.Value}", byte.MaxValue, locked: false, engine: true, city.Dimension, 100, -1, cm: true, cd: false, cmk: false, "HalloweenCity", VehicleAccess.Event);
		if (city.Vehicle == null || !city.Vehicle.Exists)
		{
			return false;
		}
		city.Vehicle.SetSharedData("HW_CITY", city.Token);
		city.Vehicle.SetSharedData("HW_OWNER", player.Value);
		if (stage == 2)
		{
			city.Vehicle.SetMod(10, 1);
		}
		return true;
	}

	private static void DeleteCityVehicle(City city)
	{
		ExtVehicle? vehicle = city.Vehicle;
		if ((object)vehicle != null && vehicle.Exists)
		{
			VehicleStreaming.DeleteVehicle(city.Vehicle);
		}
		city.Vehicle = null;
	}

	private static void CityAction(ExtPlayer player, City city, string action, int index, string token)
	{
		if (token != city.Token || city.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (city.Stage == "saving")
		{
			Send(player, "Сохраняем результат задания…");
		}
		else if (action == "cancel")
		{
			EndCity(player, city, success: false);
		}
		else
		{
			if (!Usable(player, onFoot: false) || player.Health <= 0 || player.Dimension != city.Dimension || city.Deadline <= ServerTime.NowMsk)
			{
				return;
			}
			if (action == "cityKill" && city.Stage == "combat" && index < city.Monsters.Length && (ServerTime.NowMsk - city.StartedAt).TotalSeconds >= 2.0 && player.Position.DistanceTo(HalloweenConfig.Point(city.Monsters[index])) <= 350f && city.Killed.Add(index))
			{
				AnticheatTac.SetPlayerHealth(player, Math.Min(100, player.Health + (int)HalloweenConfig.City["hpPerKill"]));
				if (city.Killed.Count == city.Monsters.Length)
				{
					EndCity(player, city, success: true);
				}
				else
				{
					Send(player);
				}
			}
			else if (action == "cityHurt" && city.Stage == "combat" && index < city.Monsters.Length && !city.Killed.Contains(index) && (ServerTime.NowMsk - city.LastHurt).TotalMilliseconds >= 200.0 && player.Position.DistanceTo(HalloweenConfig.Point(city.Monsters[index])) <= 230f)
			{
				city.LastHurt = ServerTime.NowMsk;
				CustomDamage.PlayerDamage(player, null, NAPI.Util.GetHashKey("weapon_microsmg"), 5, PvPBoneType.Unknown, isMelee: false);
			}
			else if (action != "cityKill" && action != "cityHurt")
			{
				Send(player, "Сначала завершите защиту города.");
			}
		}
	}

	private static void TickCities(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, City>[] array = Cities.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, City> keyValuePair = array[i];
			City value = keyValuePair.Value;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value2.GetSessionData()?.SessionGeneration != value.Generation)
			{
				DeleteCityVehicle(value);
				Cities.Remove(keyValuePair.Key);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				if (value.Stage == "saving")
				{
					if (ServerTime.NowMsk >= value.RetryAt)
					{
						EndCity(value2, value, value.Success);
					}
					continue;
				}
				if (Enabled(value2) && Usable(value2, onFoot: false) && value2.Health > 0 && value2.Dimension == value.Dimension && !(value.Deadline <= ServerTime.NowMsk))
				{
					ExtVehicle? vehicle = value.Vehicle;
					if ((object)vehicle != null && vehicle.Exists)
					{
						bool flag = value2.IsInVehicle && value2.Vehicle == value.Vehicle;
						if (value.Stage == "flight")
						{
							if (flag)
							{
								value.Seated = true;
							}
							if (!flag && (value.Seated || (ServerTime.NowMsk - value.StartedAt).TotalSeconds > 15.0))
							{
								EndCity(value2, value, success: false);
							}
							else if (flag && !(CityRange(value2.Position, HalloweenConfig.Point(value.Config["rift"]["pos"])) > 10.0))
							{
								DeleteCityVehicle(value);
								TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(value2, HalloweenConfig.Point(value.Config["missionData"]["spawn"]), value.Dimension, instancedFullVoiceAndRadioReset: false);
								value.Stage = "combat";
								value.Seated = false;
								value.StartedAt = ServerTime.NowMsk;
								value.Deadline = ServerTime.NowMsk.AddMilliseconds((int)HalloweenConfig.City["duration"]);
								if (!CreateCityVehicle(value2, value, 2))
								{
									EndCity(value2, value, success: false);
									continue;
								}
								GiveWeapon(value2, "weapon_carbinerifle", 1000);
								Send(value2, "Уничтожьте монстров. Садитесь на Jetpack: ПКМ — прицел, Space — ракеты. Можно приземлиться и использовать винтовку.");
							}
							continue;
						}
						if (flag && !value.Seated)
						{
							value.Seated = true;
							Send(value2, "Управляйте полётом мышью с зажатой ЛКМ. Space — ракеты. Для стрельбы из винтовки приземлитесь и покиньте Jetpack.");
						}
						bool flag2 = CityRange(value2.Position, HalloweenConfig.Point(value.Config["missionData"]["pos"])) > (double)(float)value.Config["missionData"]["radius"];
						if (flag2 && value.OutsideAt == default(DateTime))
						{
							value.OutsideAt = ServerTime.NowMsk;
							Send(value2, "Вернитесь в зону боя: через 10 секунд вас вернёт к Jetpack.");
						}
						if (!flag2 && value.OutsideAt != default(DateTime))
						{
							value.OutsideAt = default;
							Send(value2);
						}
						if (flag2 && (ServerTime.NowMsk - value.OutsideAt).TotalSeconds >= 10.0)
						{
							Vector3 position = HalloweenConfig.Point(value.Config["vehicles"]["2"]["position"]) + new Vector3(0f, 0f, 5f);
							if (flag)
							{
								value.Vehicle.Position = position;
							}
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(value2, position, value.Dimension, instancedFullVoiceAndRadioReset: false);
							if (flag)
							{
								VehicleManager.SafeSetIntoVehicle(value2, value.Vehicle);
							}
							value.OutsideAt = default;
							Send(value2, "Вы возвращены в зону задания.");
						}
						continue;
					}
				}
				EndCity(value2, value, success: false);
			}
		}
	}

	private static void EndCity(ExtPlayer player, City city, bool success)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		city.Stage = "saving";
		city.Success = success;
		city.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
		DeleteCityVehicle(city);
		player.SetSharedData("HW_CITY", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.CityCooldown = (success ? ServerTime.NowMsk.AddHours(12.0) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.City["failCooldown"]));
			if (success && state.Completions.Add(city.Token))
			{
				state.CityRuns++;
				GrantActivityReward(state, 3, "City");
			}
		}, () =>
		{
			Cities.Remove(uuid);
			RestoreCity(player);
			Send(player, success ? "Задание «Защита города» выполнено." : "Защита города прервана. Повтор будет доступен через 3 минуты.");
		});
	}

	private static void RestoreCity(ExtPlayer player)
	{
		player.SetSharedData("HW_CITY", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.CityExit, 0u, instancedFullVoiceAndRadioReset: true, (float)HalloweenConfig.City["teleportToEnd"]["rotation"]);
	}

	private static object? CityState(City? city)
	{
		if (city != null)
		{
			return new
			{
				token = city.Token,
				stage = city.Stage,
				dimension = city.Dimension,
				deadline = Unix(city.Deadline),
				killed = city.Killed.OrderBy((int index) => index).ToArray(),
				total = city.Monsters.Length,
				outsideAt = Unix(city.OutsideAt),
				seated = city.Seated,
				config = city.Config
			};
		}
		return null;
	}

	private static double DeliveryRange(ExtPlayer player, Delivery delivery)
	{
		return Math.Sqrt(Math.Pow(player.Position.X - delivery.Target.X, 2.0) + Math.Pow(player.Position.Y - delivery.Target.Y, 2.0));
	}

	private static void BeginDelivery(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.DeliveryNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к Вирджилу Клею пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].DeliveryCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторное изгнание призраков пока недоступно.");
			return;
		}
		Delivery delivery = new Delivery
		{
			Route = Random.Next(HalloweenConfig.DeliveryRoutes.Length),
			Generation = player.GetSessionData().SessionGeneration,
			Deadline = ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Delivery["duration"])
		};
		Deliveries[uuid] = delivery;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "delivery";
		}, () =>
		{
			if (Deliveries.TryGetValue(uuid, out Delivery value) && value == delivery)
			{
				if (!Enabled(player) || !Usable(player) || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.DeliveryNpc) > 5f)
				{
					EndDelivery(player, delivery, success: false);
				}
				else
				{
					delivery.Deadline = ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Delivery["duration"]);
					player.SetSharedData("HW_DELIVERY", delivery.Token);
					Send(player, "Изгоните 10 призраков бросками тотема. Цель отмечена на карте; бросайте с расстояния не менее 15 метров.");
				}
			}
		}, () =>
		{
			Deliveries.Remove(uuid);
		});
	}

	private static void DeliveryAction(ExtPlayer player, Delivery delivery, string action, int index, string token)
	{
		if (token != delivery.Token || delivery.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (delivery.Saving)
		{
			Send(player, "Сохраняем результат задания…");
		}
		else if (action == "cancel")
		{
			EndDelivery(player, delivery, success: false);
		}
		else
		{
			if (!Usable(player) || player.Dimension != 0 || delivery.Deadline <= ServerTime.NowMsk || index != delivery.Current)
			{
				return;
			}
			float num = player.Position.DistanceTo(delivery.Target);
			if (action == "deliveryThrow")
			{
				if (delivery.Equipped && !(num < 15f) && !(DeliveryRange(player, delivery) > (double)(float)HalloweenConfig.Delivery["pointSettings"]["giveWeaponRange"]))
				{
					delivery.ThrownAt = ServerTime.NowMsk;
				}
			}
			else if (action == "deliveryHit")
			{
				double totalMilliseconds = (ServerTime.NowMsk - delivery.ThrownAt).TotalMilliseconds;
				if (!(totalMilliseconds < 100.0) && !(totalMilliseconds > 8000.0) && !(num < 15f) && !(num > 100f))
				{
					delivery.ThrownAt = default;
					delivery.Current++;
					delivery.Equipped = false;
					ClearDeliveryWeapon(player);
					if (delivery.Current >= (int)HalloweenConfig.Delivery["MIN_PROGRESS_FOR_DONE"])
					{
						EndDelivery(player, delivery, success: true);
					}
					else
					{
						Send(player, $"Призрак изгнан: {delivery.Current}/10. Следующая цель отмечена на карте.");
					}
				}
			}
			else
			{
				Send(player, "Сначала завершите текущее задание.");
			}
		}
	}

	private static void TickDeliveries(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, Delivery>[] array = Deliveries.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, Delivery> keyValuePair = array[i];
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value) || value.GetSessionData()?.SessionGeneration != keyValuePair.Value.Generation)
			{
				Deliveries.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				Delivery value2 = keyValuePair.Value;
				if (value2.Saving)
				{
					if (ServerTime.NowMsk >= value2.RetryAt)
					{
						EndDelivery(value, value2, value2.Success);
					}
					continue;
				}
				if (!Enabled(value) || !Usable(value, onFoot: false) || value.Dimension != 0 || value2.Deadline <= ServerTime.NowMsk)
				{
					EndDelivery(value, value2, success: false);
					continue;
				}
				bool flag = !value.IsInVehicle && value.GetSessionData().LastActive.WeaponSqlId == 0 && !WorkToolHandLogic.IsHandsBusy(value) && !MaterialCarryService.HasCarry(value) && DeliveryRange(value, value2) <= (double)(float)HalloweenConfig.Delivery["pointSettings"]["giveWeaponRange"];
				if (flag != value2.Equipped)
				{
					value2.Equipped = flag;
					if (flag)
					{
						value.SetSharedData("HW_DELIVERY", value2.Token);
						GiveWeapon(value, (string?)HalloweenConfig.Delivery["weaponName"], 99);
					}
					else
					{
						ClearDeliveryWeapon(value);
					}
					Send(value);
				}
			}
		}
	}

	private static void ClearDeliveryWeapon(ExtPlayer player)
	{
		player.SetSharedData("HW_DELIVERY", "");
		player.SetSharedData("HW_WEAPON", 0);
		Trigger.ClientEvent(player, "client.weapon.give", (int)NAPI.Util.GetHashKey("weapon_unarmed"), 0, false, 0, 0);
	}

	private static void EndDelivery(ExtPlayer player, Delivery delivery, bool success)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		delivery.Saving = true;
		delivery.Success = success;
		delivery.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
		if (delivery.Equipped)
		{
			ClearDeliveryWeapon(player);
		}
		else
		{
			player.SetSharedData("HW_DELIVERY", "");
		}
		delivery.Equipped = false;
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.DeliveryCooldown = (success ? ServerTime.NowMsk.AddHours((int)HalloweenConfig.Delivery["completeCooldown"]) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Delivery["failCooldown"]));
			if (success && state.Completions.Add(delivery.Token))
			{
				state.DeliveryRuns++;
				GrantActivityReward(state, 2, "Delivery");
			}
		}, () =>
		{
			Deliveries.Remove(uuid);
			Send(player, success ? "Задание «Изгнание призраков» выполнено." : "Изгнание призраков прервано. Повтор будет доступен через 3 минуты.");
		});
	}

	private static object? DeliveryState(Delivery? delivery)
	{
		if (delivery != null)
		{
			return new
			{
				token = delivery.Token,
				current = delivery.Current,
				total = (int)HalloweenConfig.Delivery["MIN_PROGRESS_FOR_DONE"],
				deadline = Unix(delivery.Deadline),
				ready = delivery.Equipped,
				saving = delivery.Saving,
				model = HalloweenConfig.DeliveryModels[delivery.Current % HalloweenConfig.DeliveryModels.Length],
				target = new
				{
					x = delivery.Target.X,
					y = delivery.Target.Y,
					z = delivery.Target.Z
				}
			};
		}
		return null;
	}

	private static bool IsEscapeMission(ExtPlayer player)
	{
		if (Escapes.TryGetValue(player.GetUUID(), out Escape value) && value.Generation == player.GetSessionData()?.SessionGeneration && value.Dimension == player.Dimension)
		{
			if (!(value.Stage == "active"))
			{
				return value.Stage == "safe";
			}
			return true;
		}
		return false;
	}

	private static void BeginEscape(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Dimension != 0 || player.Health <= 0 || player.Position.DistanceTo(HalloweenConfig.EscapeNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к организатору у бухты Палето пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].EscapeCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторный поиск тайного артефакта пока недоступен.");
			return;
		}
		Escape escape = new Escape
		{
			Generation = player.GetSessionData().SessionGeneration,
			Dimension = (uint)(7000000 + player.Value)
		};
		Escapes[uuid] = escape;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "escape";
		}, () =>
		{
			if (Escapes.TryGetValue(uuid, out Escape value) && value == escape)
			{
				if (!Enabled(player) || !Usable(player) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.EscapeNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
				{
					EndEscape(player, escape, success: false);
				}
				else
				{
					escape.Stage = "active";
					escape.Deadline = ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Escape["completeTime"]);
					JToken jToken = HalloweenConfig.Escape["teleportToStart"];
					Vector3 vector = HalloweenConfig.Point(jToken["position"]);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, vector, escape.Dimension, instancedFullVoiceAndRadioReset: true, (float)jToken["heading"]);
					player.SetSharedData("HW_ESCAPE", escape.Token);
					GiveWeapon(player, (string?)HalloweenConfig.Escape["weapon"], 1000);
					escape.Vehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey("seashark"), vector, 0f, 0, 0, $"HW{player.Value}", byte.MaxValue, locked: false, engine: true, escape.Dimension, 100, -1, cm: true, cd: false, cmk: false, "HalloweenEscape", VehicleAccess.Event);
					ExtVehicle? vehicle = escape.Vehicle;
					if ((object)vehicle == null || !vehicle.Exists)
					{
						EndEscape(player, escape, success: false);
					}
					else
					{
						escape.Vehicle.SetSharedData("HW_OWNER", player.Value);
						escape.Vehicle.SetSharedData("HW_ESCAPE", escape.Token);
						VehicleManager.SafeSetIntoVehicle(player, escape.Vehicle);
						Send(player, "Доберитесь до яхты и взломайте сейф с артефактом. На задание — 15 минут. Остерегайтесь вооружённых монстров.");
					}
				}
			}
		}, () =>
		{
			Escapes.Remove(uuid);
		});
	}

	private static void EscapeAction(ExtPlayer player, Escape escape, string action, int index, string token)
	{
		if (escape.Generation != player.GetSessionData()?.SessionGeneration || token != (action.StartsWith("safe", StringComparison.Ordinal) ? escape.SafeToken : escape.Token))
		{
			return;
		}
		if (escape.Stage == "saving")
		{
			Send(player, "Сохраняем результат задания…");
		}
		else if (action == "cancel")
		{
			EndEscape(player, escape, success: false);
		}
		else
		{
			if (!Usable(player, onFoot: false) || player.Health <= 0 || player.Dimension != escape.Dimension || ServerTime.NowMsk >= escape.Deadline)
			{
				return;
			}
			if (action == "escapeSafe" && escape.Stage == "active" && !player.IsInVehicle && player.Position.DistanceTo(HalloweenConfig.EscapeSafe) <= 1.5f)
			{
				escape.Stage = "safe";
				escape.SafeToken = Guid.NewGuid().ToString("N");
				escape.SafeStarted = ServerTime.NowMsk;
				escape.SafeInputWindow = ServerTime.NowMsk;
				escape.SafeInputs = 0;
				escape.OpenAt = default;
				escape.Angles = (from _ in Enumerable.Range(0, 3)
					select Random.Next(1, 181)).ToArray();
				escape.Targets = (from _ in Enumerable.Range(0, 3)
					select Random.Next(1, 181)).ToArray();
				Send(player);
			}
			else if (action.StartsWith("safe", StringComparison.Ordinal) && escape.Stage == "safe")
			{
				if (player.IsInVehicle || player.Position.DistanceTo(HalloweenConfig.EscapeSafe) > 2f)
				{
					CloseEscapeSafe(player, escape);
					return;
				}
				if (action == "safeExit")
				{
					CloseEscapeSafe(player, escape);
					return;
				}
				if ((ServerTime.NowMsk - escape.SafeInputWindow).TotalSeconds >= 1.0)
				{
					escape.SafeInputWindow = ServerTime.NowMsk;
					escape.SafeInputs = 0;
				}
				if (++escape.SafeInputs > 20)
				{
					return;
				}
				if (escape.OpenAt != default(DateTime))
				{
					Send(player);
					return;
				}
				if (action.Length == 5 && action[4] >= '0' && action[4] <= '2' && index < 360)
				{
					escape.Angles[action[4] - 48] = index;
				}
				else if (action == "safeOpen" && (ServerTime.NowMsk - escape.SafeStarted).TotalSeconds >= 2.0 && escape.Angles.SequenceEqual(escape.Targets))
				{
					escape.OpenAt = ServerTime.NowMsk.AddSeconds(2.0);
				}
				Send(player);
			}
			else if ((action == "escapeHit" || action == "escapeHurt") && escape.Spawned && index < escape.Health.Length && escape.Health[index] > 0 && player.Position.DistanceTo(HalloweenConfig.Point(HalloweenConfig.Escape["pedSpawnPosition"][index]["position"])) <= 150f)
			{
				if (action == "escapeHit" && (ServerTime.NowMsk - escape.LastHit).TotalMilliseconds >= 80.0 && player.HasSharedData("HW_WEAPON") && player.GetSharedData<int>("HW_WEAPON") == (int)NAPI.Util.GetHashKey((string?)HalloweenConfig.Escape["weapon"]))
				{
					escape.LastHit = ServerTime.NowMsk;
					escape.Health[index] = Math.Max(0, escape.Health[index] - 35);
					Send(player);
				}
				else if (action == "escapeHurt" && (ServerTime.NowMsk - escape.LastHurt).TotalMilliseconds >= 250.0)
				{
					escape.LastHurt = ServerTime.NowMsk;
					CustomDamage.PlayerDamage(player, null, NAPI.Util.GetHashKey((string?)HalloweenConfig.Escape["pedWeapon"]), 8, PvPBoneType.Unknown, isMelee: false);
				}
			}
			else
			{
				Send(player, "Сначала завершите поиск тайного артефакта.");
			}
		}
	}

	private static void CloseEscapeSafe(ExtPlayer player, Escape escape)
	{
		escape.Stage = "active";
		escape.SafeToken = "";
		escape.OpenAt = default;
		Send(player);
	}

	private static void TickEscapes(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, Escape>[] array = Escapes.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, Escape> keyValuePair = array[i];
			Escape value = keyValuePair.Value;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value2.GetSessionData()?.SessionGeneration != value.Generation)
			{
				DeleteEscapeVehicle(value);
				Escapes.Remove(keyValuePair.Key);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				if (value.Stage == "saving")
				{
					if (ServerTime.NowMsk >= value.RetryAt)
					{
						EndEscape(value2, value, value.Success);
					}
					continue;
				}
				if (!Enabled(value2) || !Usable(value2, onFoot: false) || value2.Health <= 0 || value2.Dimension != value.Dimension || ServerTime.NowMsk >= value.Deadline)
				{
					EndEscape(value2, value, success: false);
					continue;
				}
				if (!value.Spawned && CityRange(value2.Position, HalloweenConfig.Point(HalloweenConfig.Escape["shipBlip"]["position"])) <= 70.0)
				{
					value.Spawned = true;
					Send(value2);
				}
				if (!(value.Stage != "safe"))
				{
					if (value2.IsInVehicle || value2.Position.DistanceTo(HalloweenConfig.EscapeSafe) > 2f)
					{
						CloseEscapeSafe(value2, value);
					}
					else if (value.OpenAt != default(DateTime) && ServerTime.NowMsk >= value.OpenAt && value.Angles.SequenceEqual(value.Targets))
					{
						EndEscape(value2, value, success: true);
					}
				}
			}
		}
	}

	private static void DeleteEscapeVehicle(Escape escape)
	{
		ExtVehicle? vehicle = escape.Vehicle;
		if ((object)vehicle != null && vehicle.Exists)
		{
			VehicleStreaming.DeleteVehicle(escape.Vehicle);
		}
		escape.Vehicle = null;
	}

	private static void EndEscape(ExtPlayer player, Escape escape, bool success)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		escape.Stage = "saving";
		escape.Success = success;
		escape.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
		escape.SafeToken = "";
		DeleteEscapeVehicle(escape);
		player.SetSharedData("HW_ESCAPE", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.EscapeCooldown = (success ? ServerTime.NowMsk.AddHours((int)HalloweenConfig.Escape["completeCooldown"]) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Escape["failCooldown"]));
			if (success && state.Completions.Add(escape.Token))
			{
				state.EscapeRuns++;
				GrantActivityReward(state, 7, "Escape");
			}
		}, () =>
		{
			Escapes.Remove(uuid);
			RestoreEscape(player);
			Send(player, success ? "Тайный артефакт найден. Задание выполнено." : "Поиск артефакта прерван. Повтор будет доступен через 3 минуты.");
		});
	}

	private static void RestoreEscape(ExtPlayer player)
	{
		player.SetSharedData("HW_ESCAPE", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		JToken jToken = HalloweenConfig.Escape["teleportToEnd"];
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Point(jToken["position"]), 0u, instancedFullVoiceAndRadioReset: true, (float)jToken["heading"]);
	}

	private static void RecoverEscape(ExtPlayer player)
	{
		Escape escape = new Escape
		{
			Generation = player.GetSessionData().SessionGeneration,
			Dimension = player.Dimension
		};
		Escapes[player.GetUUID()] = escape;
		RestoreEscape(player);
		EndEscape(player, escape, success: false);
	}

	private static object? EscapeState(Escape? escape)
	{
		if (escape != null)
		{
			return new
			{
				token = escape.Token,
				stage = escape.Stage,
				dimension = escape.Dimension,
				deadline = Unix(escape.Deadline),
				spawned = escape.Spawned,
				health = escape.Health,
				config = HalloweenConfig.Escape,
				safe = ((escape.Stage != "safe") ? null : new
				{
					token = escape.SafeToken,
					angles = escape.Angles,
					targets = escape.Targets,
					opening = (escape.OpenAt != default(DateTime))
				})
			};
		}
		return null;
	}

	private static bool Preview(ExtPlayer player)
	{
		if (HalloweenConfig.Settings.AdminPreview)
		{
			return (player.GetCharacterData()?.AdminLVL ?? 0) > 0;
		}
		return false;
	}

	private static bool Enabled(ExtPlayer player)
	{
		if (HalloweenConfig.Settings.Enabled)
		{
			if (!Preview(player))
			{
				if (ServerTime.NowMsk >= HalloweenConfig.Settings.Start)
				{
					return ServerTime.NowMsk <= HalloweenConfig.Settings.End;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static long Unix(DateTime value)
	{
		if (value.Year >= 1970)
		{
			return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), TimeSpan.FromHours(3.0)).ToUnixTimeMilliseconds();
		}
		return 0L;
	}

	private static bool Usable(ExtPlayer player, bool onFoot = true)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.ArrestTime == 0 && characterData.DemorganTime == 0 && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
			{
				if (onFoot)
				{
					return !player.IsInVehicle;
				}
				return true;
			}
		}
		return false;
	}

	public static bool InMission(ExtPlayer player)
	{
		if (!InArena(player) && (!Missions.TryGetValue(player.GetUUID(), out Mission value) || value.Generation != player.GetSessionData()?.SessionGeneration || value.Dimension != player.Dimension) && (!Deliveries.TryGetValue(player.GetUUID(), out Delivery value2) || !value2.Equipped || value2.Generation != player.GetSessionData()?.SessionGeneration) && (!Cities.TryGetValue(player.GetUUID(), out City value3) || value3.Generation != player.GetSessionData()?.SessionGeneration || value3.Dimension != player.Dimension) && (!Photos.TryGetValue(player.GetUUID(), out Photo value4) || !value4.Viewing || value4.Generation != player.GetSessionData()?.SessionGeneration || player.Dimension != 0) && (!Monuments.TryGetValue(player.GetUUID(), out Monument value5) || value5.Generation != player.GetSessionData()?.SessionGeneration || player.Dimension != value5.Dimension) && !IsEscapeMission(player))
		{
			if (AnimalExtractions.TryGetValue(player.GetUUID(), out AnimalExtraction value6) && value6.Generation == player.GetSessionData()?.SessionGeneration)
			{
				return player.Dimension == 0;
			}
			return false;
		}
		return true;
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		if (!ServerBootCoordinator.DeferResourceStart("Halloween.Start", Start) && !started)
		{
			started = true;
			Timers.Start(1000, () =>
			{
				Trigger.SetMainTask(Tick, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 65);
			}, isnapitask: false, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 65);
		}
	}

	[CustomEvent("server.halloween.action")]
	public void Action(ExtPlayer player, string action, int index, string token)
	{
		bool flag = action == null || action.Length > 16 || token == null || token.Length > 32 || index < 0;
		if (!flag)
		{
			int num = index;
			bool flag2;
			switch (action)
			{
			case "moonBite":
			case "riftHurt":
			case "moonStake":
			case "animalHurt":
			case "extractAnimal":
			case "arenaPedHit":
			case "arenaPedHurt":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = num > (flag2 ? 65535 : 1000);
		}
		if (flag)
		{
			return;
		}
		int handle = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2))
			{
				Dispatch(player2, action, index, token);
			}
		}, "Action", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 75);
	}

	private static void Dispatch(ExtPlayer player, string action, int index, string token)
	{
		int uuid = player.GetUUID();
		if (uuid <= 0 || player.GetSessionData() == null)
		{
			return;
		}
		if (action == "riftHurt")
		{
			RiftHurt(player, index, token);
			return;
		}
		if (action == "animalHurt")
		{
			AnimalHurt(player, index, token);
			return;
		}
		if (ArenaMembers.ContainsKey(uuid) && action != "load" && action != "open")
		{
			ArenaAction(player, action, index, token);
			return;
		}
		int num = ((action == "deliveryHit" || action == "deliveryThrow" || action == "cityKill" || action == "cityHurt" || action == "monHit" || action == "monEscape" || action == "monHurt" || action == "escapeHit" || action == "escapeHurt" || action.StartsWith("safe", StringComparison.Ordinal)) ? 50 : 250);
		bool flag = Escapes.ContainsKey(uuid) && (action == "escapeSafe" || action == "cancel" || action.StartsWith("safe", StringComparison.Ordinal));
		if (!flag && LastRequest.TryGetValue(uuid, out var value) && (ServerTime.NowMsk - value).TotalMilliseconds < (double)num)
		{
			Send(player, "Подождите перед следующим действием.");
			return;
		}
		if (!flag)
		{
			LastRequest[uuid] = ServerTime.NowMsk;
		}
		if (!Enabled(player))
		{
			Send(player, "Ивент сейчас недоступен.");
			return;
		}
		if (Pending.ContainsKey(uuid))
		{
			Send(player, "Дождитесь завершения предыдущего действия.");
			return;
		}
		if (!Progress.ContainsKey(uuid))
		{
			Persist(player, (HalloweenProgress halloweenProgress) =>
			{
			}, () =>
			{
				if (!Missions.ContainsKey(uuid) && (Progress[uuid].InMission || (player.Dimension >= 7000000 && player.Dimension < 7010000)))
				{
					if (Progress[uuid].ActiveActivity == "photo")
					{
						RecoverPhoto(player, Progress[uuid]);
					}
					else if (Progress[uuid].ActiveActivity == "escape")
					{
						RecoverEscape(player);
					}
					else
					{
						if (Progress[uuid].ActiveActivity == "arena")
						{
							RestoreArena(player, Progress[uuid]);
						}
						else
						{
							if (Progress[uuid].ActiveActivity == "graffiti")
							{
								RecoverGraffiti(player);
								return;
							}
							if (Progress[uuid].ActiveActivity == "monument")
							{
								RestoreMonument(player);
							}
							else if (Progress[uuid].ActiveActivity == "delivery")
							{
								ClearDeliveryWeapon(player);
							}
							else if (Progress[uuid].ActiveActivity == "city")
							{
								RestoreCity(player);
							}
							else
							{
								Restore(player);
							}
						}
						Persist(player, (HalloweenProgress halloweenProgress) =>
						{
							halloweenProgress.InMission = false;
							halloweenProgress.ActiveActivity = "";
						}, () =>
						{
							Send(player, "Незавершённое задание прервано. Можно начать заново.", action == "open");
						});
					}
				}
				else
				{
					Send(player, "", action == "open");
				}
			});
			return;
		}
		if (action == "load" || action == "open")
		{
			Send(player, "", action == "open");
			return;
		}
		if (action == "arenaLeave")
		{
			Send(player, "Вы не участвуете в арене.");
			return;
		}
		if (AnimalExtractions.ContainsKey(uuid))
		{
			if (action == "cancel")
			{
				Trigger.CancelTimedUseAnimation(player);
			}
			else
			{
				Send(player, "Дождитесь завершения извлечения модуля.");
			}
			return;
		}
		if (Collections.ContainsKey(uuid))
		{
			Send(player, "Дождитесь завершения подбора артефакта.");
			return;
		}
		if (action == "extractAnimal")
		{
			ExtractAnimal(player, index, token);
			return;
		}
		if (action == "moonRole")
		{
			BloodMoonRole(player);
			return;
		}
		string text = action;
		Delivery value2;
		City value3;
		Photo value4;
		Monument value5;
		Graffiti value6;
		Escape value7;
		if ((text == "moonBite" || text == "moonStake") ? true : false)
		{
			BloodMoonAction(player, index, action == "moonBite");
		}
		else if (action == "claimCollection")
		{
			ClaimCollection(player);
		}
		else if (action == "track" || action == "trackDelivery" || action == "trackCity" || action == "trackPhoto" || action == "trackMonument" || action == "trackGraffiti" || action == "trackEscape")
		{
			Vector3 vector;
			if (action == "trackEscape")
			{
				vector = HalloweenConfig.EscapeNpc;
			}
			else if (action == "track")
			{
				vector = HalloweenConfig.Npc;
			}
			else if (action == "trackCity")
			{
				vector = HalloweenConfig.CityNpc;
			}
			else if (action == "trackPhoto")
			{
				vector = HalloweenConfig.PhotoNpc;
			}
			else if (action == "trackMonument")
			{
				vector = HalloweenConfig.MonumentNpc;
			}
			else
			{
				vector = ((action == "trackGraffiti") ? HalloweenConfig.GraffitiNpc : HalloweenConfig.DeliveryNpc);
			}
			Trigger.ClientEvent(player, "client.halloween.waypoint", vector.X, vector.Y);
			Send(player, "Место встречи отмечено на карте.");
		}
		else if (Deliveries.TryGetValue(uuid, out value2))
		{
			DeliveryAction(player, value2, action, index, token);
		}
		else if (Cities.TryGetValue(uuid, out value3))
		{
			CityAction(player, value3, action, index, token);
		}
		else if (Photos.TryGetValue(uuid, out value4))
		{
			PhotoAction(player, value4, action, token);
		}
		else if (Monuments.TryGetValue(uuid, out value5))
		{
			MonumentAction(player, value5, action, index, token);
		}
		else if (Graffitis.TryGetValue(uuid, out value6))
		{
			GraffitiAction(player, value6, action, index, token);
		}
		else if (Escapes.TryGetValue(uuid, out value7))
		{
			EscapeAction(player, value7, action, index, token);
		}
		else if (!Usable(player))
		{
			Send(player, "Действие сейчас недоступно.");
		}
		else if (action == "arenaJoin")
		{
			JoinArena(player);
		}
		else if (action == "startPhoto")
		{
			BeginPhoto(player);
		}
		else if (action == "startMonument")
		{
			BeginMonument(player);
		}
		else if (action == "startGraffiti")
		{
			BeginGraffiti(player);
		}
		else if (action == "startEscape")
		{
			BeginEscape(player);
		}
		else if (action == "startCity")
		{
			BeginCity(player);
		}
		else if (action == "startDelivery")
		{
			BeginDelivery(player);
		}
		else if (action == "collect")
		{
			HalloweenProgress state = Progress[uuid];
			if (player.Dimension != 0 || index >= HalloweenConfig.Positions.Length || !HalloweenConfig.Active(state, uuid).Contains(index) || player.Position.DistanceTo(HalloweenConfig.Positions[index]) > 3.5f)
			{
				return;
			}
			if (player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
			{
				Send(player, "Уберите оружие и освободите руки.");
				return;
			}
			int generation = player.GetSessionData().SessionGeneration;
			Collections[uuid] = (index, generation);
			Send(player);
			Trigger.PlayTimedUseAnimation(player, "random@domestic", "pickup_low", 1, 1800, () =>
			{
				if (Collections.Remove(uuid))
				{
					if (!Enabled(player) || !Usable(player) || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.Positions[index]) > 3.5f)
					{
						Send(player, "Подбор артефакта прерван.");
					}
					else
					{
						int type = HalloweenConfig.ArtifactType(index, HalloweenConfig.Day(ServerTime.NowMsk, Preview(player)));
						Persist(player, checked((HalloweenProgress halloweenProgress) =>
						{
							if (halloweenProgress.Found.Add(index))
							{
								bool flag2 = halloweenProgress.Artifacts.Add(type);
								halloweenProgress.Crystals += HalloweenConfig.Settings.Reward(flag2 ? "ArtifactNew" : "ArtifactDuplicate");
							}
						}), () =>
						{
							Send(player, "Артефакт найден. Коллекция обновлена.");
						});
					}
				}
			}, null, skipPlayIfInVehicle: false, () =>
			{
				if (Collections.TryGetValue(uuid, out (int, long) value8) && value8.Item2 == generation)
				{
					Collections.Remove(uuid);
				}
				if (player.Exists)
				{
					SessionData? sessionData = player.GetSessionData();
					if (sessionData != null && sessionData.SessionGeneration == generation)
					{
						Send(player, "Подбор артефакта прерван.");
					}
				}
			}, waitForClientStart: true);
		}
		else if (action == "start")
		{
			Begin(player);
		}
		else
		{
			if (!Missions.TryGetValue(uuid, out Mission mission) || mission.Token != token || !InMission(player))
			{
				return;
			}
			if (action == "cancel")
			{
				End(player, success: false, "Задание прервано.");
			}
			else if (mission.Deadline <= ServerTime.NowMsk)
			{
				End(player, success: false, "Время задания истекло.");
			}
			else if (action == "hurt" && (mission.Stage == "search" || mission.Stage == "digging" || mission.Stage == "burn") && (ServerTime.NowMsk - mission.LastHurt).TotalSeconds >= 1.0)
			{
				mission.LastHurt = ServerTime.NowMsk;
				CustomDamage.PlayerDamage(player, null, 2725352035u, 10);
			}
			else if (action == "dig" && mission.Stage == "search" && index < HalloweenConfig.GravePositions.Length && !mission.Dug.Contains(index) && player.Position.DistanceTo(HalloweenConfig.GravePositions[index]) <= 4f)
			{
				mission.Current = index;
				mission.Stage = "digging";
				mission.ActionAt = ServerTime.NowMsk.AddSeconds(4.0);
				GiveWeapon(player, "weapon_unarmed", 0);
				Send(player);
				Trigger.PlayTimedUseAnimation(player, "random@burial", "a_burial", 1, 4000, () =>
				{
					if (Missions.TryGetValue(uuid, out Mission value8) && value8 == mission && !(mission.Stage != "digging"))
					{
						if (!Usable(player) || !InMission(player) || player.Position.DistanceTo(HalloweenConfig.GravePositions[mission.Current]) > 4f)
						{
							CancelDig(player, mission);
						}
						else
						{
							mission.Stage = "burn";
							mission.ActionAt = ServerTime.NowMsk;
							GiveWeapon(player, "weapon_molotov", 10);
							Send(player, "Бросьте коктейль Молотова в выкопанное тело.");
						}
					}
				}, "halloween_shovel", skipPlayIfInVehicle: false, () =>
				{
					CancelDig(player, mission);
				}, waitForClientStart: true);
			}
			else if (action == "burn" && mission.Stage == "burn" && index == mission.Current && ServerTime.NowMsk >= mission.ActionAt.AddSeconds(1.0) && player.Position.DistanceTo(HalloweenConfig.GravePositions[index]) <= 20f)
			{
				mission.Dug.Add(index);
				if (index == mission.Target)
				{
					mission.Stage = "finishing";
					mission.ActionAt = ServerTime.NowMsk.AddSeconds(3.0);
					Send(player, "Нужное тело сожжено. Призрак освобождён.");
				}
				else
				{
					mission.Stage = "search";
					mission.Current = -1;
					mission.Wave++;
					GiveWeapon(player, "weapon_dbshotgun", 100);
					Send(player, "Это другая могила. Продолжайте поиск — мертвецы приближаются.");
				}
			}
		}
	}

	private static void Begin(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		HalloweenProgress halloweenProgress = Progress[uuid];
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.Npc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к Гэри Моррисону пешком и уберите оружие и переносимые предметы.");
			return;
		}
		if (!Preview(player) && halloweenProgress.Cooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторное прохождение пока недоступно.");
			return;
		}
		Mission mission = new Mission
		{
			Target = Random.Next(HalloweenConfig.Graves.Length),
			Deadline = ServerTime.NowMsk.AddMinutes(10.0),
			Generation = player.GetSessionData().SessionGeneration,
			Dimension = (uint)(7000000 + player.Value)
		};
		Missions[uuid] = mission;
		Persist(player, (HalloweenProgress progress) =>
		{
			progress.InMission = true;
			progress.ActiveActivity = "grave";
		}, () =>
		{
			if (Missions.TryGetValue(uuid, out Mission value) && value == mission)
			{
				if (!Usable(player) || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.Npc) > 5f)
				{
					End(player, success: false, "Запуск задания отменён.");
				}
				else
				{
					mission.Deadline = ServerTime.NowMsk.AddMinutes(10.0);
					Vector3 position = HalloweenConfig.Point(HalloweenConfig.Grave["teleportToStart"]["position"]);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, mission.Dimension, instancedFullVoiceAndRadioReset: false);
					player.SetSharedData("HW_MISSION", mission.Token);
					GiveWeapon(player, "weapon_dbshotgun", 100);
					Send(player, "Найдите могилу по фотографии, раскопайте её и сожгите тело.");
				}
			}
		}, () =>
		{
			Missions.Remove(uuid);
		});
	}

	private static void GiveWeapon(ExtPlayer player, string name, int ammo)
	{
		uint hashKey = NAPI.Util.GetHashKey(name);
		player.SetSharedData("HW_WEAPON", (int)hashKey);
		Trigger.ClientEvent(player, "client.weapon.give", (int)hashKey, ammo, false, 0, 0);
	}

	private static void CancelDig(ExtPlayer player, Mission mission)
	{
		if (Missions.TryGetValue(player.GetUUID(), out Mission value) && value == mission && !(mission.Stage != "digging"))
		{
			mission.Stage = "search";
			mission.Current = -1;
			GiveWeapon(player, "weapon_dbshotgun", 100);
			Send(player, "Раскопка прервана.");
		}
	}

	private static void Tick()
	{
		Dictionary<int, ExtPlayer> online = (from player in NeptuneEvo.Character.Repository.GetPlayers()
			where player.Exists
			select player).ToDictionary((ExtPlayer player) => player.GetUUID(), (ExtPlayer player) => player);
		TickDeliveries(online);
		TickCities(online);
		TickPhotos(online);
		TickMonuments(online);
		TickGraffitis(online);
		TickEscapes(online);
		TickBloodMoon(online);
		TickRifts(online);
		TickAnimals(online);
		TickArena(online);
		KeyValuePair<int, (int, long)>[] array = Collections.ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<int, (int, long)> keyValuePair = array[num];
			if (!online.TryGetValue(keyValuePair.Key, out var value) || value.GetSessionData()?.SessionGeneration != keyValuePair.Value.Item2)
			{
				Collections.Remove(keyValuePair.Key);
			}
			else if (!Enabled(value) || !Usable(value) || value.Dimension != 0 || value.Position.DistanceTo(HalloweenConfig.Positions[keyValuePair.Value.Item1]) > 3.5f)
			{
				Trigger.CancelTimedUseAnimation(value);
			}
		}
		KeyValuePair<int, Mission>[] array2 = Missions.ToArray();
		for (int num = 0; num < array2.Length; num++)
		{
			KeyValuePair<int, Mission> keyValuePair2 = array2[num];
			if (!online.TryGetValue(keyValuePair2.Key, out var value2) || value2.GetSessionData()?.SessionGeneration != keyValuePair2.Value.Generation)
			{
				Missions.Remove(keyValuePair2.Key);
				Progress.Remove(keyValuePair2.Key);
				LastRequest.Remove(keyValuePair2.Key);
				continue;
			}
			Mission value3 = keyValuePair2.Value;
			if (!Pending.ContainsKey(keyValuePair2.Key))
			{
				if (!Enabled(value2) || !Usable(value2) || value2.Dimension != value3.Dimension || value2.Position.DistanceTo(HalloweenConfig.Npc) > 600f || value3.Deadline < ServerTime.NowMsk)
				{
					End(value2, success: false, "Задание прервано: смерть, выход из зоны или истечение времени.");
				}
				else if (value3.Stage == "digging" && value2.Position.DistanceTo(HalloweenConfig.GravePositions[value3.Current]) > 4f)
				{
					Trigger.CancelTimedUseAnimation(value2);
				}
				else if (value3.Stage == "finishing" && value3.ActionAt <= ServerTime.NowMsk)
				{
					End(value2, success: true, "Задание «Похороненный заживо» выполнено.");
				}
			}
		}
		int[] array3 = Progress.Keys.Where((int uuid) => !online.ContainsKey(uuid) && !Pending.ContainsKey(uuid)).ToArray();
		foreach (int key in array3)
		{
			Progress.Remove(key);
			LastRequest.Remove(key);
		}
	}

	private static void End(ExtPlayer player, bool success, string message)
	{
		int uuid = player.GetUUID();
		if (!Missions.TryGetValue(uuid, out Mission mission) || Pending.ContainsKey(uuid))
		{
			return;
		}
		bool flag = mission.Stage == "digging";
		mission.Stage = "saving";
		if (flag)
		{
			Trigger.CancelTimedUseAnimation(player);
		}
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.Cooldown = ServerTime.NowMsk.AddMinutes(success ? 480 : 3);
			if (success && state.Completions.Add(mission.Token))
			{
				state.GraveRuns++;
				GrantActivityReward(state, 1, "Grave");
			}
		}, () =>
		{
			Missions.Remove(uuid);
			Restore(player);
			Send(player, message);
		}, () =>
		{
			mission.Stage = (success ? "finishing" : "search");
			mission.ActionAt = ServerTime.NowMsk.AddSeconds(5.0);
		});
	}

	private static void GrantActivityReward(HalloweenProgress state, int activity, string key)
	{
		bool flag = state.RewardedActivities.Add(activity);
		checked
		{
			state.Crystals += HalloweenConfig.Settings.Reward(key + (flag ? "FirstComplete" : "Complete"));
		}
	}

	private static void Restore(ExtPlayer player)
	{
		player.SetSharedData("HW_MISSION", "");
		player.SetSharedData("HW_WEAPON", 0);
		Trigger.ClientEvent(player, "client.weapon.give", (int)NAPI.Util.GetHashKey("weapon_unarmed"), 0, false, 0, 0);
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Exit, 0u, instancedFullVoiceAndRadioReset: false);
	}

	private static void ClaimCollection(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		InventoryDomainService.WarehouseGrantLine[] rewards = HalloweenConfig.CollectionRewards;
		if (Progress[uuid].CollectionClaimed)
		{
			Send(player, "Награда за коллекцию уже получена.");
		}
		else if (!Progress[uuid].CanClaimCollection)
		{
			Send(player, "Для получения награды необходимо собрать все 9 артефактов.");
		}
		else if (rewards.Length == 0)
		{
			Send(player, "Награда за коллекцию пока не настроена.");
		}
		else if (!Usable(player) || Progress[uuid].InMission || player.Dimension != 0)
		{
			Send(player, "Завершите задание и освободитесь перед получением награды.");
		}
		else if (Pending.TryAdd(uuid, 0))
		{
			int handle = player.Value;
			int generation = player.GetSessionData().SessionGeneration;
			Send(player);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				HalloweenProgress progress = null;
				try
				{
					progress = await HalloweenStore.ClaimCollectionAsync(HalloweenConfig.Settings.Season, uuid, rewards).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"Collection uuid={uuid}: {arg}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Pending.TryRemove(uuid, out var _);
					if (progress != null)
					{
						Progress[uuid] = progress;
					}
					if (!Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid)
					{
						if (progress == null)
						{
							Progress.Remove(uuid);
						}
					}
					else if (progress == null)
					{
						Send(player2, "Не удалось выдать награду. Повторите действие.");
					}
					else
					{
						Send(player2, "Награда за коллекцию добавлена в F2 — Магазин — Донат-инвентарь.");
					}
				}, "ClaimCollection", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 367).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClaimCollection", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 362) != TaskQueueAdmitResult.Accepted)
			{
				Pending.TryRemove(uuid, out var _);
				Send(player, "Сервер занят. Повторите действие.");
			}
		}
	}

	private static void Persist(ExtPlayer player, Action<HalloweenProgress> change, Action done, Action? failed = null)
	{
		int uuid = player.GetUUID();
		if (Pending.TryAdd(uuid, 0))
		{
			int handle = player.Value;
			int generation = player.GetSessionData().SessionGeneration;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				HalloweenProgress progress = null;
				Exception error = null;
				try
				{
					progress = await HalloweenStore.UpdateAsync(HalloweenConfig.Settings.Season, uuid, change).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Exception arg = (error = ex);
					Log.Write($"Progress uuid={uuid}: {arg}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Pending.TryRemove(uuid, out var _);
					if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						if (error != null || progress == null)
						{
							failed?.Invoke();
							Send(player2, "Не удалось сохранить прогресс. Повторите действие.");
						}
						else
						{
							Progress[uuid] = progress;
							done();
						}
					}
				}, "Persist", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 392).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Persist", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenEvent.cs", 386) != TaskQueueAdmitResult.Accepted)
			{
				Pending.TryRemove(uuid, out var _);
				failed?.Invoke();
				Send(player, "Сервер занят. Повторите действие.");
			}
		}
	}

	private static void Send(ExtPlayer player, string message = "", bool open = false)
	{
		int uUID = player.GetUUID();
		Progress.TryGetValue(uUID, out HalloweenProgress state);
		Missions.TryGetValue(uUID, out Mission value);
		Deliveries.TryGetValue(uUID, out Delivery value2);
		Cities.TryGetValue(uUID, out City value3);
		Photos.TryGetValue(uUID, out Photo value4);
		Monuments.TryGetValue(uUID, out Monument value5);
		Graffitis.TryGetValue(uUID, out Graffiti value6);
		Escapes.TryGetValue(uUID, out Escape value7);
		bool flag = Enabled(player);
		int day = HalloweenConfig.Day(ServerTime.NowMsk, Preview(player));
		object[] array = new object[1];
		bool enabled = flag;
		bool preview = Preview(player);
		string season = HalloweenConfig.Settings.Season;
		long now = Unix(ServerTime.NowMsk);
		long endsAt = Unix(HalloweenConfig.Settings.End);
		int day2 = day;
		bool open2 = open;
		bool busy = Pending.ContainsKey(uUID) || Collections.ContainsKey(uUID) || AnimalExtractions.ContainsKey(uUID) || (value4 != null && value4.Granting) || (value4?.Saving ?? false);
		object animals = AnimalsState(flag);
		object arena = ArenaState(player);
		int crystals = state?.Crystals ?? 0;
		int[] artifacts = state?.Artifacts.OrderBy((int type) => type).ToArray() ?? Array.Empty<int>();
		object[] rifts = (flag ? RiftsState() : Array.Empty<object>());
		bool active = BloodMoonAvailable(player);
		DateTime? dateTime = state?.BloodMoonRound;
		DateTime dateTime2 = HalloweenBloodMoonRules.Round(ServerTime.NowMsk);
		var bloodMoon = new
		{
			active = active,
			role = ((dateTime.HasValue && dateTime.GetValueOrDefault() == dateTime2 && state.BloodMoonRole != "") ? state.BloodMoonRole : null),
			uses = ((state?.BloodMoonRound == HalloweenBloodMoonRules.Round(ServerTime.NowMsk)) ? state.BloodMoonUses : 0),
			endsAt = Unix(HalloweenBloodMoonRules.Round(ServerTime.NowMsk).AddDays(1.0)),
			duration = 86400000,
			biteReward = HalloweenConfig.Settings.Reward("BloodMoonBite"),
			stakeReward = HalloweenConfig.Settings.Reward("BloodMoonStake")
		};
		bool claimed = state?.CollectionClaimed ?? false;
		HalloweenProgress halloweenProgress = state;
		var collection = new
		{
			requiredCrystals = 20000,
			claimed = claimed,
			canClaim = (halloweenProgress != null && halloweenProgress.CanClaimCollection && HalloweenConfig.CollectionRewards.Length != 0),
			rewards = HalloweenConfig.CollectionRewards.Select((InventoryDomainService.WarehouseGrantLine reward) => new
			{
				itemId = (int)reward.ItemId,
				count = reward.Count,
				name = (NeptuneEvo.Chars.Repository.ItemsInfo[reward.ItemId].Name ?? "Предмет"),
				data = (reward.Data ?? "")
			}).ToArray()
		};
		var rewards = new string[7] { "Grave", "Delivery", "City", "Photo", "Monument", "Graffiti", "Escape" }.Select((string key, int index) => new
		{
			id = index + 1,
			first = HalloweenConfig.Settings.Reward(key + "FirstComplete"),
			repeat = HalloweenConfig.Settings.Reward(key + "Complete"),
			claimed = (state?.RewardedActivities.Contains(index + 1) ?? false)
		}).ToArray();
		int found = state?.Found.Count ?? 0;
		int runs = state?.GraveRuns ?? 0;
		long cooldown = ((state == null) ? 0 : Unix(state.Cooldown));
		int deliveryRuns = state?.DeliveryRuns ?? 0;
		long deliveryCooldown = ((state == null) ? 0 : Unix(state.DeliveryCooldown));
		var deliveryNpc = new
		{
			x = HalloweenConfig.DeliveryNpc.X,
			y = HalloweenConfig.DeliveryNpc.Y,
			z = HalloweenConfig.DeliveryNpc.Z
		};
		object? delivery = DeliveryState(value2);
		int cityRuns = state?.CityRuns ?? 0;
		long cityCooldown = ((state == null) ? 0 : Unix(state.CityCooldown));
		var cityNpc = new
		{
			x = HalloweenConfig.CityNpc.X,
			y = HalloweenConfig.CityNpc.Y,
			z = HalloweenConfig.CityNpc.Z
		};
		object? city = CityState(value3);
		int photoRuns = state?.PhotoRuns ?? 0;
		long photoCooldown = ((state == null) ? 0 : Unix(state.PhotoCooldown));
		var photoNpc = new
		{
			x = HalloweenConfig.PhotoNpc.X,
			y = HalloweenConfig.PhotoNpc.Y,
			z = HalloweenConfig.PhotoNpc.Z
		};
		object? photo = PhotoState(value4);
		int monumentRuns = state?.MonumentRuns ?? 0;
		long monumentCooldown = ((state == null) ? 0 : Unix(state.MonumentCooldown));
		var monumentNpc = new
		{
			x = HalloweenConfig.MonumentNpc.X,
			y = HalloweenConfig.MonumentNpc.Y,
			z = HalloweenConfig.MonumentNpc.Z
		};
		object? monument = MonumentState(value5);
		int graffitiRuns = state?.GraffitiRuns ?? 0;
		long graffitiCooldown = ((state == null) ? 0 : Unix(state.GraffitiCooldown));
		var graffitiNpc = new
		{
			x = HalloweenConfig.GraffitiNpc.X,
			y = HalloweenConfig.GraffitiNpc.Y,
			z = HalloweenConfig.GraffitiNpc.Z
		};
		object? graffiti = GraffitiState(value6);
		int escapeRuns = state?.EscapeRuns ?? 0;
		long escapeCooldown = ((state == null) ? 0 : Unix(state.EscapeCooldown));
		var escapeNpc = new
		{
			x = HalloweenConfig.EscapeNpc.X,
			y = HalloweenConfig.EscapeNpc.Y,
			z = HalloweenConfig.EscapeNpc.Z
		};
		object? escape = EscapeState(value7);
		var npc = new
		{
			x = HalloweenConfig.Npc.X,
			y = HalloweenConfig.Npc.Y,
			z = HalloweenConfig.Npc.Z
		};
		object[] targets;
		if (!flag || state == null || value != null || value2 != null || value3 != null || value4 != null || value5 != null || value6 != null || value7 != null)
		{
			targets = Array.Empty<object>();
		}
		else
		{
			object[] array2 = (from index in HalloweenConfig.Active(state, uUID)
				select new
				{
					id = index,
					type = HalloweenConfig.ArtifactType(index, day),
					model = (string?)HalloweenConfig.Collection["Models"][HalloweenConfig.ArtifactType(index, day).ToString()],
					x = HalloweenConfig.Positions[index].X,
					y = HalloweenConfig.Positions[index].Y,
					z = HalloweenConfig.Positions[index].Z
				}).ToArray();
			targets = array2;
		}
		array[0] = JsonConvert.SerializeObject(new
		{
			enabled = enabled,
			preview = preview,
			season = season,
			now = now,
			endsAt = endsAt,
			day = day2,
			open = open2,
			message = message,
			busy = busy,
			animals = animals,
			arena = arena,
			crystals = crystals,
			artifacts = artifacts,
			rifts = rifts,
			bloodMoon = bloodMoon,
			collection = collection,
			rewards = rewards,
			found = found,
			runs = runs,
			cooldown = cooldown,
			deliveryRuns = deliveryRuns,
			deliveryCooldown = deliveryCooldown,
			deliveryNpc = deliveryNpc,
			delivery = delivery,
			cityRuns = cityRuns,
			cityCooldown = cityCooldown,
			cityNpc = cityNpc,
			city = city,
			photoRuns = photoRuns,
			photoCooldown = photoCooldown,
			photoNpc = photoNpc,
			photo = photo,
			monumentRuns = monumentRuns,
			monumentCooldown = monumentCooldown,
			monumentNpc = monumentNpc,
			monument = monument,
			graffitiRuns = graffitiRuns,
			graffitiCooldown = graffitiCooldown,
			graffitiNpc = graffitiNpc,
			graffiti = graffiti,
			escapeRuns = escapeRuns,
			escapeCooldown = escapeCooldown,
			escapeNpc = escapeNpc,
			escape = escape,
			npc = npc,
			targets = targets,
			mission = ((value == null) ? null : new
			{
				token = value.Token,
				stage = value.Stage,
				current = value.Current,
				deadline = Unix(value.Deadline),
				dimension = value.Dimension,
				photo = (string?)HalloweenConfig.Graves[value.Target]["photoUrl"],
				dug = value.Dug.ToArray(),
				wave = value.Wave,
				body = ((value.Current < 0) ? null : new
				{
					x = HalloweenConfig.GravePositions[value.Current].X,
					y = HalloweenConfig.GravePositions[value.Current].Y,
					z = HalloweenConfig.GravePositions[value.Current].Z
				}),
				graves = HalloweenConfig.GravePositions.Select((Vector3 point, int index) => new
				{
					id = index,
					x = point.X,
					y = point.Y,
					z = point.Z
				}).ToArray()
			})
		});
		Trigger.ClientEvent(player, "client.halloween.state", array);
	}

	private static void BeginGraffiti(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Dimension != 0 || player.Health <= 0 || player.Position.DistanceTo(HalloweenConfig.GraffitiNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к организатору у обсерватории пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].GraffitiCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторный поиск граффити пока недоступен.");
			return;
		}
		Graffiti graffiti = new Graffiti
		{
			Generation = player.GetSessionData().SessionGeneration,
			Area = Random.Next(HalloweenConfig.Graffiti["terrainPositions"].Count())
		};
		Graffitis[uuid] = graffiti;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "graffiti";
		}, () =>
		{
			if (!Enabled(player) || !Usable(player) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.GraffitiNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
			{
				EndGraffiti(player, graffiti, success: false);
			}
			else
			{
				graffiti.Stage = "active";
				graffiti.Deadline = ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Graffiti["completeTime"]);
				Send(player, "Область поиска отмечена на карте. Снимите телефоном 3 разных граффити за 10 минут. Для снимка подойдите ближе 10 метров и направьте камеру на рисунок.");
			}
		}, () =>
		{
			Graffitis.Remove(uuid);
		});
	}

	private static void GraffitiAction(ExtPlayer player, Graffiti graffiti, string action, int index, string token)
	{
		if (graffiti.Token != token || graffiti.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (graffiti.Stage == "saving")
		{
			Send(player, "Сохраняем результат задания…");
		}
		else if (action == "cancel")
		{
			EndGraffiti(player, graffiti, success: false);
		}
		else if (!Usable(player, onFoot: false) || player.Health <= 0 || player.Dimension != 0 || graffiti.Stage != "active" || ServerTime.NowMsk >= graffiti.Deadline)
		{
			Send(player, "Действие сейчас недоступно.");
		}
		else if (action == "graffitiPhoto")
		{
			if (player.IsInVehicle || index >= graffiti.Points.Length || player.Position.DistanceTo(graffiti.Points[index]) > 10f || graffiti.Found.Contains(index) || (ServerTime.NowMsk - graffiti.LastPhoto).TotalSeconds < 5.0)
			{
				Send(player, "Снимок не засчитан. Снимайте разные граффити пешком с расстояния до 10 метров, не чаще раза в 5 секунд.");
				return;
			}
			graffiti.LastPhoto = ServerTime.NowMsk;
			graffiti.Found.Add(index);
			if (graffiti.Found.Count >= (int)HalloweenConfig.Graffiti["MIN_PROGRESS_FOR_DONE"])
			{
				EndGraffiti(player, graffiti, success: true);
				return;
			}
			foreach (string item in HalloweenConfig.Graffiti["pedModels"].Values<string>())
			{
				graffiti.Ghosts.Add(new GraffitiGhost
				{
					Id = graffiti.Ghosts.Count,
					Model = item,
					Position = player.Position + new Vector3((Random.NextDouble() - 0.5) * (double)(int)HalloweenConfig.Graffiti["SPAWN_RADIUS"] * 2.0, (Random.NextDouble() - 0.5) * (double)(int)HalloweenConfig.Graffiti["SPAWN_RADIUS"] * 2.0, 0.0)
				});
			}
			Send(player, "Граффити заснято. Остерегайтесь появившихся призраков.");
		}
		else if (action == "graffitiHurt" && !player.IsInVehicle && index < graffiti.Ghosts.Count && (ServerTime.NowMsk - graffiti.LastHurt).TotalSeconds >= 1.0)
		{
			graffiti.LastHurt = ServerTime.NowMsk;
			CustomDamage.PlayerDamage(player, null, 2725352035u, 10);
		}
		else if (action != "graffitiHurt")
		{
			Send(player, "Сначала завершите поиск граффити.");
		}
	}

	private static void TickGraffitis(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, Graffiti>[] array = Graffitis.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, Graffiti> keyValuePair = array[i];
			Graffiti value = keyValuePair.Value;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value2.GetSessionData()?.SessionGeneration != value.Generation)
			{
				Graffitis.Remove(keyValuePair.Key);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				if (value.Stage == "saving")
				{
					if (ServerTime.NowMsk >= value.RetryAt)
					{
						EndGraffiti(value2, value, value.Success);
					}
				}
				else if (!Enabled(value2) || !Usable(value2, onFoot: false) || value2.Health <= 0 || value2.Dimension != 0 || ServerTime.NowMsk >= value.Deadline)
				{
					EndGraffiti(value2, value, success: false);
				}
			}
		}
	}

	private static void EndGraffiti(ExtPlayer player, Graffiti graffiti, bool success)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		graffiti.Stage = "saving";
		graffiti.Success = success;
		graffiti.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
		graffiti.Ghosts.Clear();
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.GraffitiCooldown = (success ? ServerTime.NowMsk.AddHours((int)HalloweenConfig.Graffiti["completeCooldown"]) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Graffiti["failCooldown"]));
			if (success && state.Completions.Add(graffiti.Token))
			{
				state.GraffitiRuns++;
				GrantActivityReward(state, 6, "Graffiti");
			}
		}, () =>
		{
			Graffitis.Remove(uuid);
			Send(player, success ? "Поиск граффити завершён." : "Поиск граффити прерван. Повтор будет доступен через 3 минуты.");
		});
	}

	private static void RecoverGraffiti(ExtPlayer player)
	{
		Graffiti graffiti = new Graffiti
		{
			Generation = player.GetSessionData().SessionGeneration
		};
		Graffitis[player.GetUUID()] = graffiti;
		EndGraffiti(player, graffiti, success: false);
	}

	private static object? GraffitiState(Graffiti? graffiti)
	{
		if (graffiti != null)
		{
			return new
			{
				token = graffiti.Token,
				stage = graffiti.Stage,
				area = graffiti.Area,
				deadline = Unix(graffiti.Deadline),
				center = HalloweenConfig.Graffiti["terrainPositions"][graffiti.Area],
				radius = 100,
				points = graffiti.Points.Select((Vector3 point) => new
				{
					x = point.X,
					y = point.Y,
					z = point.Z
				}).ToArray(),
				found = graffiti.Found.OrderBy((int index) => index).ToArray(),
				ghosts = graffiti.Ghosts.Select((GraffitiGhost ghost) => new
				{
					id = ghost.Id,
					model = ghost.Model,
					x = ghost.Position.X,
					y = ghost.Position.Y,
					z = ghost.Position.Z
				}).ToArray()
			};
		}
		return null;
	}

	internal static bool IsMonumentMission(ExtPlayer player)
	{
		if (Monuments.TryGetValue(player.GetUUID(), out Monument value) && value.Stage == "active" && value.Generation == player.GetSessionData()?.SessionGeneration)
		{
			return player.Dimension == value.Dimension;
		}
		return false;
	}

	private static void BeginMonument(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.MonumentNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к организатору защиты памятника пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].MonumentCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторная защита памятника пока недоступна.");
			return;
		}
		Monument monument = new Monument
		{
			Generation = player.GetSessionData().SessionGeneration,
			Dimension = (uint)(7000000 + player.Value)
		};
		int armor = player.Armor;
		Monuments[uuid] = monument;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "monument";
			state.MonumentArmor = armor;
		}, () =>
		{
			if (!Enabled(player) || !Usable(player) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.MonumentNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
			{
				EndMonument(player, monument, success: false);
			}
			else
			{
				monument.Stage = "active";
				monument.Deadline = ServerTime.NowMsk.AddMilliseconds((int)HalloweenConfig.Monument["duration"]);
				monument.NextSpawn = ServerTime.NowMsk.AddMilliseconds((int)HalloweenConfig.Monument["startSpawnPedsRate"]);
				JToken jToken = HalloweenConfig.Monument["startPos"][0];
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Point(jToken), monument.Dimension, instancedFullVoiceAndRadioReset: true, (float)jToken["rot"]);
				player.SetSharedData("HW_MONUMENT", monument.Token);
				GiveWeapon(player, monument.Weapon, (int)HalloweenConfig.Monument["playersWeapon"]["ammo"]);
				Send(player, "Защищайте памятник 6 минут. Не допустите 20 прорывов. Оружие, броню и аптечки подбирайте через E.");
			}
		}, () =>
		{
			Monuments.Remove(uuid);
		});
	}

	private static void MonumentAction(ExtPlayer player, Monument monument, string action, int index, string token)
	{
		if (token != monument.Token || monument.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (monument.Stage == "saving")
		{
			Send(player, "Сохраняем результат задания…");
		}
		else if (action == "cancel")
		{
			EndMonument(player, monument, success: false);
		}
		else
		{
			if (monument.Stage != "active" || !Usable(player) || player.Health <= 0 || player.Dimension != monument.Dimension || ServerTime.NowMsk >= monument.Deadline)
			{
				return;
			}
			MonumentDrop value;
			if (action == "monPickup" && !monument.Drops.ContainsKey(index))
			{
				Send(player, "Эти припасы уже недоступны.");
			}
			else if (action == "monPickup" && monument.Drops.TryGetValue(index, out value))
			{
				Vector3 right = HalloweenConfig.Point(HalloweenConfig.Monument["itemsPos"][value.Spot]);
				if ((double)player.Position.DistanceTo(right) > 3.5)
				{
					Send(player, "Подойдите к предмету ближе.");
					return;
				}
				JToken jToken = HalloweenConfig.Monument["items"][value.Kind];
				monument.Drops.Remove(index);
				if (jToken["weapon"] != null)
				{
					monument.Weapon = (string?)jToken["weapon"];
					GiveWeapon(player, monument.Weapon, (int)jToken["ammo"]);
				}
				else if (jToken["armor"] != null)
				{
					AnticheatTac.SetPlayerArmor(player, (int)jToken["armor"]);
				}
				else if (jToken["medkit"] != null)
				{
					AnticheatTac.SetPlayerHealth(player, Math.Min(100, player.Health + (int)jToken["medkit"]));
				}
				Send(player);
			}
			else if (action != "monHit" && action != "monEscape" && action != "monHurt")
			{
				Send(player, "Сначала завершите защиту памятника.");
			}
			else
			{
				if (!monument.Enemies.TryGetValue(index, out MonumentEnemy value2))
				{
					return;
				}
				if (action == "monHit" && player.Position.DistanceTo(MonumentPortal) <= (float)HalloweenConfig.Monument["portal"]["range"] + 5f && (ServerTime.NowMsk - monument.LastShot).TotalMilliseconds >= (double)((monument.Weapon == "weapon_pumpshotgun") ? 500 : 90))
				{
					monument.LastShot = ServerTime.NowMsk;
					value2.Health -= ((monument.Weapon == "weapon_pumpshotgun") ? 90 : ((monument.Weapon == "weapon_pistol_mk2") ? 35 : 40));
					if (value2.Health <= 0)
					{
						monument.Enemies.Remove(index);
						monument.Killed++;
						if (Random.Next(100) < (int)HalloweenConfig.Monument["itemsSpawnChance"])
						{
							int[] array = (from spot in Enumerable.Range(0, HalloweenConfig.Monument["itemsPos"].Count())
								where CityRange(HalloweenConfig.Point(HalloweenConfig.Monument["itemsPos"][spot]), MonumentPortal) <= (double)((float)HalloweenConfig.Monument["portal"]["range"] - 2f) && monument.Drops.Values.All((MonumentDrop monumentDrop2) => monumentDrop2.Spot != spot)
								select spot).ToArray();
							if (array.Length != 0)
							{
								MonumentDrop monumentDrop = new MonumentDrop
								{
									Id = ++monument.DropId,
									Kind = Random.Next(HalloweenConfig.Monument["items"].Count()),
									Spot = array[Random.Next(array.Length)]
								};
								monument.Drops[monumentDrop.Id] = monumentDrop;
							}
						}
					}
					Send(player);
				}
				else if (action == "monEscape" && value2.Runner && (ServerTime.NowMsk - value2.Born).TotalSeconds >= (double)Math.Max(1f, value2.Position.DistanceTo(MonumentPortal) / 4f))
				{
					monument.Enemies.Remove(index);
					monument.Escaped++;
					if (monument.Escaped >= (int)HalloweenConfig.Monument["countZombieSkipLoose"])
					{
						EndMonument(player, monument, success: false);
					}
					else
					{
						Send(player);
					}
				}
				else if (action == "monHurt" && !value2.Runner && (ServerTime.NowMsk - monument.LastHurt).TotalMilliseconds >= 300.0)
				{
					monument.LastHurt = ServerTime.NowMsk;
					CustomDamage.PlayerDamage(player, null, NAPI.Util.GetHashKey((string?)value2.Config["weapon"]), 5, PvPBoneType.Unknown, (string?)value2.Config["weapon"] == "weapon_stone_hatchet");
				}
			}
		}
	}

	private static void TickMonuments(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, Monument>[] array = Monuments.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, Monument> keyValuePair = array[i];
			Monument value = keyValuePair.Value;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value2.GetSessionData()?.SessionGeneration != value.Generation)
			{
				Monuments.Remove(keyValuePair.Key);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
			}
			else
			{
				if (Pending.ContainsKey(keyValuePair.Key))
				{
					continue;
				}
				if (value.Stage == "saving")
				{
					if (ServerTime.NowMsk >= value.RetryAt)
					{
						EndMonument(value2, value, value.Success);
					}
					continue;
				}
				if (!Enabled(value2) || !Usable(value2) || value2.Health <= 0 || value2.Dimension != value.Dimension)
				{
					EndMonument(value2, value, success: false);
					continue;
				}
				if (ServerTime.NowMsk >= value.Deadline)
				{
					EndMonument(value2, value, success: true);
					continue;
				}
				if (CityRange(value2.Position, MonumentPortal) > (double)(float)HalloweenConfig.Monument["portal"]["range"])
				{
					JToken jToken = HalloweenConfig.Monument["startPos"][0];
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(value2, HalloweenConfig.Point(jToken), value.Dimension, instancedFullVoiceAndRadioReset: false, (float)jToken["rot"]);
					Send(value2, "Вы возвращены в зону защиты памятника.");
				}
				if (ServerTime.NowMsk < value.NextSpawn)
				{
					continue;
				}
				if (value.Enemies.Count >= 60)
				{
					value.NextSpawn = ServerTime.NowMsk.AddSeconds(1.0);
					continue;
				}
				int num = 0;
				while (ServerTime.NowMsk >= value.NextSpawn && value.Enemies.Count < 60 && num++ < 3)
				{
					int num2 = Random.Next(HalloweenConfig.Monument["peds"].Count());
					JToken jToken2 = HalloweenConfig.Monument["peds"][num2];
					bool flag = jToken2["weapon"] == null;
					MonumentEnemy monumentEnemy = new MonumentEnemy
					{
						Id = ++value.Spawned,
						Kind = num2,
						Spawn = Random.Next(HalloweenConfig.Monument["pedsPos"][flag ? "runners" : "angry"].Count()),
						Born = ServerTime.NowMsk,
						Health = (((int?)jToken2["health"]) ?? 100)
					};
					monumentEnemy.Health += ((int?)jToken2["armour"]).GetValueOrDefault();
					value.Enemies[monumentEnemy.Id] = monumentEnemy;
					value.NextSpawn = value.NextSpawn.AddMilliseconds(Math.Max(500, (int)HalloweenConfig.Monument["startSpawnPedsRate"] - value.Spawned * (int)HalloweenConfig.Monument["spawnRateDecrease"]));
				}
				if (value.NextSpawn < ServerTime.NowMsk.AddSeconds(-5.0))
				{
					value.NextSpawn = ServerTime.NowMsk.AddSeconds(1.0);
				}
				Send(value2);
			}
		}
	}

	private static void EndMonument(ExtPlayer player, Monument monument, bool success)
	{
		int uuid = player.GetUUID();
		if (Pending.ContainsKey(uuid))
		{
			return;
		}
		monument.Stage = "saving";
		monument.Success = success;
		monument.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
		monument.Enemies.Clear();
		monument.Drops.Clear();
		player.SetSharedData("HW_MONUMENT", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		Send(player, "Сохраняем результат задания…");
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = false;
			state.ActiveActivity = "";
			state.MonumentCooldown = (success ? ServerTime.NowMsk.AddHours(12.0) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Monument["failCooldown"]));
			if (success && state.Completions.Add(monument.Token))
			{
				state.MonumentRuns++;
				GrantActivityReward(state, 5, "Monument");
			}
		}, () =>
		{
			Monuments.Remove(uuid);
			RestoreMonument(player);
			Send(player, success ? "Защита памятника завершена." : "Защита памятника прервана. Повтор будет доступен через 3 минуты.");
		});
	}

	private static void RestoreMonument(ExtPlayer player)
	{
		player.SetSharedData("HW_MONUMENT", "");
		GiveWeapon(player, "weapon_unarmed", 0);
		if (Progress.TryGetValue(player.GetUUID(), out HalloweenProgress value))
		{
			AnticheatTac.SetPlayerArmor(player, Math.Clamp(value.MonumentArmor, 0, 100));
		}
		JToken jToken = HalloweenConfig.Monument["tpAfterEnd"];
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HalloweenConfig.Point(jToken), 0u, instancedFullVoiceAndRadioReset: true, (float)jToken["rot"]);
	}

	private static object? MonumentState(Monument? monument)
	{
		if (monument != null)
		{
			return new
			{
				token = monument.Token,
				dimension = monument.Dimension,
				stage = monument.Stage,
				deadline = Unix(monument.Deadline),
				escaped = monument.Escaped,
				killed = monument.Killed,
				weapon = monument.Weapon,
				enemies = monument.Enemies.Values.Select((MonumentEnemy enemy) => new
				{
					id = enemy.Id,
					kind = enemy.Kind,
					spawn = enemy.Spawn,
					health = enemy.Health
				}).ToArray(),
				drops = monument.Drops.Values.Select((MonumentDrop drop) => new
				{
					id = drop.Id,
					kind = drop.Kind,
					spot = drop.Spot
				}).ToArray(),
				config = HalloweenConfig.Monument
			};
		}
		return null;
	}

	private static int FindPhotoItem(ExtPlayer player, Photo photo)
	{
		string text = HalloweenPhotoItems.Data(player.GetUUID(), photo.Token);
		for (int i = 0; i < NeptuneEvo.Chars.Repository.GetMaxSlots(player, "inventory"); i++)
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "inventory", i);
			if (itemData.ItemId == ItemId.HalloweenPhoto && itemData.SqlId > 0 && itemData.Count > 0 && itemData.Data == text && !itemData.Locked)
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData == null || sessionData.ItemsTrade?.IsSqlReserved(itemData.SqlId) != true)
				{
					return i;
				}
			}
		}
		return -1;
	}

	private static void BeginPhoto(ExtPlayer player)
	{
		int uuid = player.GetUUID();
		if (Missions.ContainsKey(uuid) || Deliveries.ContainsKey(uuid) || Cities.ContainsKey(uuid) || Photos.ContainsKey(uuid) || Monuments.ContainsKey(uuid) || Graffitis.ContainsKey(uuid) || Escapes.ContainsKey(uuid) || player.Health <= 0 || player.Dimension != 0 || player.Position.DistanceTo(HalloweenConfig.PhotoNpc) > 5f || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Подойдите к незнакомке в Палето-Бэй пешком и освободите руки.");
			return;
		}
		if (!Preview(player) && Progress[uuid].PhotoCooldown > ServerTime.NowMsk)
		{
			Send(player, "Повторный поиск по фотографии пока недоступен.");
			return;
		}
		Photo photo = new Photo
		{
			Location = Random.Next(HalloweenConfig.PhotoLocations.Length),
			Generation = player.GetSessionData().SessionGeneration,
			Granting = true
		};
		double num = Random.NextDouble();
		float num2 = (float)photo.Config["findZoneBlip"]["radius"];
		photo.Area = photo.Target + new Vector3(Math.Cos(num * Math.PI * 2.0) * (double)num2 * Math.Sqrt(num), Math.Sin(num * Math.PI * 2.0) * (double)num2 * Math.Sqrt(num), 0.0);
		Photos[uuid] = photo;
		Persist(player, (HalloweenProgress state) =>
		{
			state.InMission = true;
			state.ActiveActivity = "photo";
			state.PhotoToken = photo.Token;
			state.PhotoLocation = photo.Location;
		}, () =>
		{
			Send(player, "Подготавливаем фотографию…");
			RunPhotoItems(player, photo, grant: true);
		}, () =>
		{
			Photos.Remove(uuid);
		});
	}

	public static Task<bool> TryUsePhotoAsync(ExtPlayer player, string location, int index, InventoryItemData item)
	{
		if (item.ItemId != ItemId.HalloweenPhoto)
		{
			return Task.FromResult(result: false);
		}
		int handle = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int sqlId = item.SqlId;
		string data = item.Data;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2))
			{
				NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
				if (location != "inventory" || !Photos.TryGetValue(player2.GetUUID(), out Photo value) || !value.Ready || value.Saving || value.Generation != generation || index < 0 || index >= NeptuneEvo.Chars.Repository.GetMaxSlots(player2, "inventory"))
				{
					Send(player2, "Эта фотография не относится к вашему активному заданию. Начните поиск у незнакомки в Палето-Бэй.");
				}
				else
				{
					InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player2, "inventory", index);
					if (itemData.ItemId == ItemId.HalloweenPhoto && itemData.SqlId == sqlId && itemData.Count > 0 && !itemData.Locked && !(itemData.Data != data) && !(data != HalloweenPhotoItems.Data(player2.GetUUID(), value.Token)))
					{
						SessionData? sessionData = player2.GetSessionData();
						if (sessionData == null || sessionData.ItemsTrade?.IsSqlReserved(sqlId) != true)
						{
							ViewPhoto(player2, value, index);
							return;
						}
					}
					Send(player2, "Фотография недоступна. Обновите инвентарь.");
				}
			}
		}, "TryUsePhotoAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenPhoto.cs", 85);
		return Task.FromResult(result: true);
	}

	private static void ViewPhoto(ExtPlayer player, Photo photo, int slot)
	{
		if (photo.Viewing)
		{
			Send(player);
			return;
		}
		if (!Usable(player) || player.Health <= 0 || player.Dimension != 0 || player.GetSessionData().LastActive.WeaponSqlId > 0 || WorkToolHandLogic.IsHandsBusy(player) || MaterialCarryService.HasCarry(player))
		{
			Send(player, "Для просмотра фотографии выйдите из транспорта и освободите руки.");
			return;
		}
		photo.Slot = slot;
		photo.SqlId = NeptuneEvo.Chars.Repository.GetItemData(player, "inventory", slot).SqlId;
		photo.Activated = true;
		photo.Viewing = true;
		player.SetSharedData("HW_PHOTO", photo.Token);
		Trigger.PlayAnimation(player, "amb@world_human_clipboard@male@base", "base", 49, share: true, $"halloween_photo_{photo.Location + 1}");
		Send(player, "Найдите место, откуда сделана фотография. На карте отмечена только область поиска.");
	}

	private static void ClosePhoto(ExtPlayer player, Photo photo)
	{
		if (photo.Viewing)
		{
			Trigger.StopUpperBodyAnimation(player, "amb@world_human_clipboard@male@base", "base");
		}
		photo.Viewing = false;
		photo.Slot = -1;
		photo.SqlId = 0;
		player.SetSharedData("HW_PHOTO", "");
	}

	private static void PhotoAction(ExtPlayer player, Photo photo, string action, string token)
	{
		if (token != photo.Token || photo.Generation != player.GetSessionData()?.SessionGeneration)
		{
			return;
		}
		if (photo.Granting || photo.Saving)
		{
			Send(player, "Дождитесь сохранения задания…");
			return;
		}
		switch (action)
		{
		case "cancel":
			EndPhoto(player, photo, success: false);
			return;
		case "hidePhoto":
			ClosePhoto(player, photo);
			Send(player);
			return;
		case "viewPhoto":
		{
			int num = FindPhotoItem(player, photo);
			if (num < 0)
			{
				Send(player, "Переместите снимок в основной инвентарь. При нехватке места он находится в F2 → Магазин → Донат-инвентарь.");
			}
			else
			{
				ViewPhoto(player, photo, num);
			}
			return;
		}
		case "photoFound":
			if (photo.Activated && Usable(player, onFoot: false) && player.Health > 0 && player.Dimension == 0 && player.Position.DistanceTo(photo.Target) < 5f)
			{
				EndPhoto(player, photo, success: true);
				return;
			}
			break;
		}
		Send(player, "Сначала завершите поиск места по фотографии.");
	}

	private static void TickPhotos(Dictionary<int, ExtPlayer> online)
	{
		KeyValuePair<int, Photo>[] array = Photos.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<int, Photo> keyValuePair = array[i];
			Photo value = keyValuePair.Value;
			if (!online.TryGetValue(keyValuePair.Key, out ExtPlayer value2) || value2.GetSessionData()?.SessionGeneration != value.Generation)
			{
				Photos.Remove(keyValuePair.Key);
				Progress.Remove(keyValuePair.Key);
				LastRequest.Remove(keyValuePair.Key);
				continue;
			}
			if (Pending.ContainsKey(keyValuePair.Key) || value.Granting || value.Removing)
			{
				continue;
			}
			if (value.Saving)
			{
				if (ServerTime.NowMsk >= value.RetryAt)
				{
					EndPhoto(value2, value, value.Success);
				}
				continue;
			}
			if (!Enabled(value2) || !Usable(value2, onFoot: false) || value2.Health <= 0 || value2.Dimension != 0)
			{
				EndPhoto(value2, value, success: false);
				continue;
			}
			if (value.Viewing)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(value2, "inventory", value.Slot);
				string sharedData = Main.GetSharedData<string>(value2, "ANIM_USE");
				if (!value2.IsInVehicle && itemData.SqlId == value.SqlId && itemData.ItemId == ItemId.HalloweenPhoto && itemData.Count > 0 && !itemData.Locked && !(itemData.Data != HalloweenPhotoItems.Data(keyValuePair.Key, value.Token)))
				{
					SessionData? sessionData = value2.GetSessionData();
					if ((sessionData == null || sessionData.ItemsTrade?.IsSqlReserved(itemData.SqlId) != true) && sharedData != null && sharedData.StartsWith("amb@world_human_clipboard@male@base|base|49|halloween_photo_", StringComparison.Ordinal))
					{
						goto IL_0262;
					}
				}
				ClosePhoto(value2, value);
				Send(value2);
			}
			goto IL_0262;
			IL_0262:
			if (value.Activated && !value.Near && value2.Position.DistanceTo(value.Target) < 100f)
			{
				value.Near = true;
				Send(value2);
			}
		}
	}

	private static void EndPhoto(ExtPlayer player, Photo photo, bool success)
	{
		if (!photo.Removing && !Pending.ContainsKey(player.GetUUID()))
		{
			photo.Success = success;
			photo.Saving = true;
			photo.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
			ClosePhoto(player, photo);
			Send(player, "Сохраняем результат задания…");
			RunPhotoItems(player, photo, grant: false);
		}
	}

	private static void RunPhotoItems(ExtPlayer player, Photo photo, bool grant)
	{
		int uuid = player.GetUUID();
		int handle = player.Value;
		photo.Removing = !grant;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = false;
			try
			{
				bool flag = ((!grant) ? (await HalloweenPhotoItems.RemoveAsync(uuid, photo.Token).ConfigureAwait(continueOnCapturedContext: false)) : (await HalloweenPhotoItems.GrantAsync(uuid, photo.Token).ConfigureAwait(continueOnCapturedContext: false)));
				ok = flag;
			}
			catch (Exception arg)
			{
				Log.Write($"Photo item uuid={uuid}: {arg}");
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(handle, photo.Generation, requireGeneration: true, out ExtPlayer live) && live.GetUUID() == uuid && Photos.TryGetValue(uuid, out Photo value) && value == photo)
				{
					photo.Granting = false;
					photo.Removing = false;
					if (!ok)
					{
						if (grant)
						{
							EndPhoto(live, photo, success: false);
						}
						else
						{
							Send(live, "Не удалось сохранить фотографию. Повторяем сохранение…");
						}
					}
					else if (grant)
					{
						photo.Ready = true;
						if (!Enabled(live) || !Usable(live, onFoot: false) || live.Health <= 0 || live.Dimension != 0)
						{
							EndPhoto(live, photo, success: false);
						}
						else
						{
							Send(live, (FindPhotoItem(live, photo) >= 0) ? "Снимок встречи добавлен в инвентарь. Используйте его, чтобы начать поиск." : "Инвентарь заполнен: фотография помещена в F2 → Магазин → Донат-инвентарь.");
						}
					}
					else
					{
						Persist(live, (HalloweenProgress state) =>
						{
							state.InMission = false;
							state.ActiveActivity = "";
							state.PhotoToken = "";
							state.PhotoCooldown = (photo.Success ? ServerTime.NowMsk.AddHours(8.0) : ServerTime.NowMsk.AddMinutes((int)HalloweenConfig.Photo["failCooldown"]));
							if (photo.Success && state.Completions.Add(photo.Token))
							{
								state.PhotoRuns++;
								GrantActivityReward(state, 4, "Photo");
							}
						}, () =>
						{
							Photos.Remove(uuid);
							Send(live, photo.Success ? "Задание «Странные силуэты» выполнено." : "Поиск по фотографии прерван. Повтор будет доступен через 3 минуты.");
						});
					}
				}
			}, "RunPhotoItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenPhoto.cs", 189).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RunPhotoItems", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenPhoto.cs", 184) != TaskQueueAdmitResult.Accepted)
		{
			photo.Granting = false;
			photo.Removing = false;
			photo.Saving = true;
			if (grant)
			{
				photo.Success = false;
			}
			photo.RetryAt = ServerTime.NowMsk.AddSeconds(5.0);
			Send(player, "Сервер занят. Повторяем сохранение задания…");
		}
	}

	private static void RecoverPhoto(ExtPlayer player, HalloweenProgress state)
	{
		Photo photo = new Photo
		{
			Token = (Guid.TryParseExact(state.PhotoToken, "N", out var _) ? state.PhotoToken : Guid.NewGuid().ToString("N")),
			Generation = player.GetSessionData().SessionGeneration,
			Location = Math.Clamp(state.PhotoLocation, 0, HalloweenConfig.PhotoLocations.Length - 1)
		};
		photo.Area = photo.Target;
		Photos[player.GetUUID()] = photo;
		EndPhoto(player, photo, success: false);
	}

	private static object? PhotoState(Photo? photo)
	{
		if (photo != null)
		{
			return new
			{
				token = photo.Token,
				location = photo.Location,
				ready = photo.Ready,
				activated = photo.Activated,
				viewing = photo.Viewing,
				near = photo.Near,
				saving = photo.Saving,
				model = $"mj_event_photo_{photo.Location + 1}",
				area = new
				{
					x = photo.Area.X,
					y = photo.Area.Y,
					z = photo.Area.Z
				},
				radius = (float)photo.Config["findZoneBlip"]["radius"],
				target = new
				{
					x = photo.Target.X,
					y = photo.Target.Y,
					z = photo.Target.Z
				}
			};
		}
		return null;
	}

	private static bool RiftParticipant(ExtPlayer player)
	{
		if (Enabled(player) && Usable(player) && player.Health > 0 && player.Dimension == 0 && Progress.TryGetValue(player.GetUUID(), out HalloweenProgress value) && !value.InMission)
		{
			return !Collections.ContainsKey(player.GetUUID());
		}
		return false;
	}

	private static object[] RiftsState()
	{
		return ((IEnumerable<WorldRift>)WorldRifts).Select((Func<WorldRift, object>)((WorldRift rift) => new
		{
			id = rift.Id,
			token = rift.Token,
			x = rift.Center.X,
			y = rift.Center.Y,
			z = rift.Center.Z
		})).ToArray();
	}

	private static void DeleteRift(WorldRift rift)
	{
		KeyValuePair<int, RiftEnemy>[] array = RiftEnemies.Where((KeyValuePair<int, RiftEnemy> entry) => entry.Value.Rift == rift).ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<int, RiftEnemy> keyValuePair = array[num];
			RiftEnemies.TryRemove(keyValuePair.Key, out RiftEnemy _);
			if (keyValuePair.Value.Ped.Exists)
			{
				keyValuePair.Value.Ped.Delete();
			}
		}
		WorldRifts.Remove(rift);
	}

	[ServerEvent(Event.ResourceStop)]
	public void StopRifts()
	{
		WorldRift[] array = WorldRifts.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			DeleteRift(array[i]);
		}
	}

	private static void TickRifts(Dictionary<int, ExtPlayer> online)
	{
		DateTime nowMsk = ServerTime.NowMsk;
		ExtPlayer[] array = online.Values.Where(Enabled).ToArray();
		ExtPlayer[] source = array.Where(RiftParticipant).ToArray();
		bool flag = false;
		WorldRift[] array2 = WorldRifts.ToArray();
		foreach (WorldRift rift in array2)
		{
			if (array.Length == 0 || (nowMsk >= rift.Expires && !online.Values.Any((ExtPlayer player) => player.Dimension == 0 && CityRange(player.Position, rift.Center) <= 320.0)))
			{
				DeleteRift(rift);
				flag = true;
				continue;
			}
			ExtPlayer[] array3 = source.Where((ExtPlayer player) => CityRange(player.Position, rift.Center) <= (double)(float)HalloweenConfig.Rifts["outerRadius"]).ToArray();
			if (!rift.Spawned && array3.Length != 0 && online.Values.All((ExtPlayer player) => player.Dimension != 0 || player.Position.DistanceTo(rift.Center) >= (float)HalloweenConfig.Rifts["ped"]["minDist"]))
			{
				rift.Spawned = true;
				int num = Random.Next((int)HalloweenConfig.Rifts["ped"]["maxPeds"][0], (int)HalloweenConfig.Rifts["ped"]["maxPeds"][1] + 1);
				for (int num2 = 0; num2 < num; num2++)
				{
					ExtPed ped = (ExtPed)NAPI.Ped.CreatePed(NAPI.Util.GetHashKey((string?)HalloweenConfig.Rifts["ped"]["model"]), rift.Center + new Vector3(num2 * 2, 0f, 0f), 0f, dynamic: true, invincible: false, frozen: false, controlLocked: false, 0u);
					if (!(ped == null) && ped.Exists)
					{
						RiftEnemy riftEnemy = new RiftEnemy
						{
							Ped = ped,
							Rift = rift
						};
						RiftEnemies[ped.Value] = riftEnemy;
						ped.SetSharedData("HW_RIFT", riftEnemy.Token);
						ped.SetSharedData("HW_RIFT_HEALTH", riftEnemy.Health);
						ped.SetSharedData("HW_RIFT_TARGET", -1);
						ped.Controller = array3.OrderBy((ExtPlayer player) => player.Position.DistanceTo(ped.Position)).First();
					}
				}
			}
			KeyValuePair<int, RiftEnemy>[] array4 = RiftEnemies.Where((KeyValuePair<int, RiftEnemy> entry) => entry.Value.Rift == rift).ToArray();
			for (int num3 = 0; num3 < array4.Length; num3++)
			{
				KeyValuePair<int, RiftEnemy> keyValuePair = array4[num3];
				RiftEnemy enemy = keyValuePair.Value;
				if (!enemy.Ped.Exists || (enemy.Health <= 0 && (nowMsk - enemy.Died).TotalSeconds >= 10.0))
				{
					RiftEnemies.TryRemove(keyValuePair.Key, out RiftEnemy _);
					if (enemy.Ped.Exists)
					{
						enemy.Ped.Delete();
					}
				}
				else if (enemy.Health > 0)
				{
					if (CityRange(enemy.Ped.Position, rift.Center) > 100.0)
					{
						enemy.Ped.Position = rift.Center;
					}
					ExtPlayer extPlayer = (from player in array3
						where player.Position.DistanceTo(enemy.Ped.Position) <= 80f
						orderby player.Position.DistanceTo(enemy.Ped.Position)
						select player).FirstOrDefault();
					ExtPlayer extPlayer2 = extPlayer ?? array3.OrderBy((ExtPlayer player) => player.Position.DistanceTo(enemy.Ped.Position)).FirstOrDefault();
					if (enemy.Ped.Controller != extPlayer2)
					{
						enemy.Ped.Controller = extPlayer2;
					}
					int num4 = ((extPlayer == null) ? (-1) : extPlayer.Value);
					if (num4 != enemy.Target)
					{
						enemy.Target = num4;
						enemy.Ped.SetSharedData("HW_RIFT_TARGET", num4);
					}
				}
			}
		}
		if (array.Length != 0)
		{
			foreach (int item in (from _ in Enumerable.Range(0, HalloweenConfig.RiftCenters.Length)
				where WorldRifts.All((WorldRift worldRift) => worldRift.Id != _)
				orderby Random.Next()
				select _).ToArray().Take(Math.Max(0, (int)HalloweenConfig.Rifts["maxRifts"] - WorldRifts.Count)))
			{
				WorldRifts.Add(new WorldRift
				{
					Id = item,
					Expires = nowMsk.AddMinutes(Math.Clamp(HalloweenConfig.Settings.RiftRotationMinutes, 5, 180))
				});
				flag = true;
			}
		}
		if (flag)
		{
			foreach (ExtPlayer item2 in array.Where((ExtPlayer player) => Progress.ContainsKey(player.GetUUID())))
			{
				Send(item2);
			}
		}
		int[] array5 = RiftLastHurt.Keys.Where((int uuid) => !online.ContainsKey(uuid)).ToArray();
		foreach (int key in array5)
		{
			RiftLastHurt.Remove(key);
		}
		KeyValuePair<string, RiftReward>[] array6 = RiftRewards.ToArray();
		for (int i = 0; i < array6.Length; i++)
		{
			KeyValuePair<string, RiftReward> keyValuePair2 = array6[i];
			if (!keyValuePair2.Value.Saving && keyValuePair2.Value.Retry <= nowMsk && !Pending.ContainsKey(keyValuePair2.Value.Uuid))
			{
				SaveRiftReward(keyValuePair2.Key, keyValuePair2.Value);
			}
		}
	}

	internal static bool TryDamageRift(ExtPlayer player, ExtPed ped)
	{
		if (!RiftEnemies.TryGetValue(ped.Value, out RiftEnemy enemy))
		{
			return false;
		}
		int handle = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) && RiftParticipant(player2) && ped.Exists && enemy.Health > 0 && WorldRifts.Contains(enemy.Rift) && RiftEnemies.TryGetValue(ped.Value, out RiftEnemy value) && enemy == value && !(CityRange(player2.Position, enemy.Rift.Center) > (double)(float)HalloweenConfig.Rifts["outerRadius"]) && PvPDamageValidator.TryValidatePed(player2, ped, out var damage))
			{
				enemy.Health = Math.Max(0, enemy.Health - damage);
				ped.SetSharedData("HW_RIFT_HEALTH", enemy.Health);
				if (enemy.Health <= 0)
				{
					enemy.Died = ServerTime.NowMsk;
					ped.SetSharedData("HW_RIFT_TARGET", -1);
					int amount = (int)HalloweenConfig.Rifts["ped"]["crystalReward"] * ((player2.CurrentWeapon != (WeaponHash)NAPI.Util.GetHashKey((string?)HalloweenConfig.Rifts["ped"]["rewardMultWeapon"])) ? 1 : 2);
					RiftRewards[enemy.Token] = new RiftReward
					{
						Uuid = player2.GetUUID(),
						Handle = handle,
						Generation = generation,
						Amount = amount
					};
				}
			}
		}, "TryDamageRift", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenRifts.cs", 145);
		return true;
	}

	private static void RiftHurt(ExtPlayer player, int id, string token)
	{
		if (RiftParticipant(player) && RiftEnemies.TryGetValue(id, out RiftEnemy value) && !(value.Token != token) && value.Health > 0 && value.Ped.Exists && value.Target == player.Value && !(player.Position.DistanceTo(value.Ped.Position) > 80f) && (!RiftLastHurt.TryGetValue(player.GetUUID(), out var value2) || !((ServerTime.NowMsk - value2).TotalMilliseconds < 500.0)))
		{
			RiftLastHurt[player.GetUUID()] = ServerTime.NowMsk;
			uint hashKey = NAPI.Util.GetHashKey((string?)HalloweenConfig.Rifts["ped"]["weapon"]);
			int num = PvPWeaponDamageData.ComputePetDamage((int)hashKey, 0, player.Position.DistanceTo(value.Ped.Position));
			if (num > 0)
			{
				CustomDamage.PlayerDamage(player, null, hashKey, num, PvPBoneType.Unknown, isMelee: false);
			}
		}
	}

	private static void SaveRiftReward(string token, RiftReward reward)
	{
		if (Pending.TryAdd(reward.Uuid, 0))
		{
			reward.Saving = true;
			if (Trigger.SetDefaultTask(async (CancellationToken cancellation) =>
			{
				HalloweenProgress progress = null;
				try
				{
					progress = await HalloweenStore.UpdateAsync(HalloweenConfig.Settings.Season, reward.Uuid, (HalloweenProgress state) =>
					{
						if (state.Completions.Add((reward.Completion != "") ? reward.Completion : ((reward.Animal ? "animal:" : "rift:") + token)))
						{
							checked
							{
								state.Crystals += reward.Amount;
							}
							if (reward.Arena)
							{
								state.ArenaRuns++;
							}
						}
					}).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"Rift reward uuid={reward.Uuid} token={token}: {arg}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Pending.TryRemove(reward.Uuid, out var _);
					reward.Saving = false;
					reward.Retry = ServerTime.NowMsk.AddSeconds(5.0);
					if (progress != null)
					{
						RiftRewards.Remove(token);
						Progress.Remove(reward.Uuid);
						if (Trigger.TryResolvePlayer(reward.Handle, reward.Generation, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == reward.Uuid)
						{
							Progress[reward.Uuid] = progress;
							ExtPlayer player2 = player;
							string message = (reward.Arena ? $"За победу над Левиафаном начислено {reward.Amount} кристаллов." : (reward.Animal ? $"Вы извлекли Симбиотический модуль. За спасение проклятого животного начислено {reward.Amount} кристаллов." : $"За уничтожение существа в разломе начислено {reward.Amount} кристаллов."));
							Send(player2, message);
						}
					}
				}, "SaveRiftReward", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenRifts.cs", 191).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveRiftReward", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Halloween\\HalloweenRifts.cs", 179) != TaskQueueAdmitResult.Accepted)
			{
				Pending.TryRemove(reward.Uuid, out var _);
				reward.Saving = false;
				reward.Retry = ServerTime.NowMsk.AddSeconds(5.0);
			}
		}
	}
}
