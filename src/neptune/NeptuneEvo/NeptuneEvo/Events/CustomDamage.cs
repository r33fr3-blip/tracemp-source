using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.DeathScreens;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Events.Halloween;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.PedSystem.Pet.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class CustomDamage : Script
{
	private readonly struct WeaponShotWireEntry(int id, int count, bool hasItemId)
	{
		public readonly int Id = id;

		public readonly int Count = count;

		public readonly bool HasItemId = hasItemId;
	}

	private static readonly nLog Log = new nLog("Functions.CommandsAccess");

	private static readonly Dictionary<int, List<DateTime>> _playerToPetCalls = new Dictionary<int, List<DateTime>>();

	private static readonly object _playerToPetLock = new object();

	private const int PlayerToPetMaxCallsPerSecond = 10;

	private static readonly Dictionary<int, List<DateTime>> _weaponShotCalls = new Dictionary<int, List<DateTime>>();

	private static readonly object _weaponShotLock = new object();

	private const int WeaponShotMaxCallsPerSecond = 8;

	private const int WeaponShotBatchMaxEntries = 8;

	private const int FastSlotsScanCount = 5;

	private static readonly Dictionary<string, DateTime> _vehicleTyreNotifyCooldown = new Dictionary<string, DateTime>();

	private static readonly object _vehicleTyreNotifyLock = new object();

	private static readonly Dictionary<int, DateTime> _armorPiercingTyreUntil = new Dictionary<int, DateTime>();

	private static readonly Dictionary<int, DateTime> _combatRestrictedNotifyAt = new Dictionary<int, DateTime>();

	private static readonly object _combatRestrictedNotifyLock = new object();

	private static readonly TimeSpan CombatRestrictedNotifyCooldown = TimeSpan.FromSeconds(10.0);

	public static IReadOnlyDictionary<ItemId, int> WeaponsHP = new Dictionary<ItemId, int>
	{
		{
			ItemId.TacticalSMG,
			3000
		},
		{
			ItemId.BattleRifle,
			6000
		},
		{
			ItemId.StunRod,
			100
		},
		{
			ItemId.Pistol,
			500
		},
		{
			ItemId.CombatPistol,
			500
		},
		{
			ItemId.Pistol50,
			500
		},
		{
			ItemId.SNSPistol,
			500
		},
		{
			ItemId.HeavyPistol,
			500
		},
		{
			ItemId.VintagePistol,
			500
		},
		{
			ItemId.MarksmanPistol,
			500
		},
		{
			ItemId.Revolver,
			500
		},
		{
			ItemId.APPistol,
			1000
		},
		{
			ItemId.StunGun,
			500
		},
		{
			ItemId.FlareGun,
			500
		},
		{
			ItemId.DoubleAction,
			1000
		},
		{
			ItemId.PistolMk2,
			500
		},
		{
			ItemId.SNSPistolMk2,
			1000
		},
		{
			ItemId.RevolverMk2,
			1000
		},
		{
			ItemId.MicroSMG,
			3000
		},
		{
			ItemId.MachinePistol,
			3000
		},
		{
			ItemId.SMG,
			3000
		},
		{
			ItemId.AssaultSMG,
			6000
		},
		{
			ItemId.CombatPDW,
			3000
		},
		{
			ItemId.MG,
			9000
		},
		{
			ItemId.CombatMG,
			9000
		},
		{
			ItemId.Gusenberg,
			6000
		},
		{
			ItemId.MiniSMG,
			3000
		},
		{
			ItemId.SMGMk2,
			3000
		},
		{
			ItemId.CombatMGMk2,
			9000
		},
		{
			ItemId.AssaultRifle,
			6000
		},
		{
			ItemId.CarbineRifle,
			6000
		},
		{
			ItemId.AdvancedRifle,
			6000
		},
		{
			ItemId.SpecialCarbine,
			6000
		},
		{
			ItemId.BullpupRifle,
			6000
		},
		{
			ItemId.CompactRifle,
			6000
		},
		{
			ItemId.AssaultRifleMk2,
			6000
		},
		{
			ItemId.CarbineRifleMk2,
			6000
		},
		{
			ItemId.SpecialCarbineMk2,
			6000
		},
		{
			ItemId.BullpupRifleMk2,
			6000
		},
		{
			ItemId.MilitaryRifle,
			6000
		},
		{
			ItemId.TacticalRifle,
			6000
		},
		{
			ItemId.HeavyRifle,
			6000
		},
		{
			ItemId.CombatRifle,
			4000
		},
		{
			ItemId.SniperRifle,
			500
		},
		{
			ItemId.HeavySniper,
			500
		},
		{
			ItemId.MarksmanRifle,
			1000
		},
		{
			ItemId.HeavySniperMk2,
			500
		},
		{
			ItemId.MarksmanRifleMk2,
			1000
		},
		{
			ItemId.PrecisionRifle,
			500
		},
		{
			ItemId.PumpShotgun,
			500
		},
		{
			ItemId.SawnOffShotgun,
			500
		},
		{
			ItemId.BullpupShotgun,
			400
		},
		{
			ItemId.AssaultShotgun,
			1000
		},
		{
			ItemId.Musket,
			500
		},
		{
			ItemId.HeavyShotgun,
			1000
		},
		{
			ItemId.DoubleBarrelShotgun,
			200
		},
		{
			ItemId.SweeperShotgun,
			500
		},
		{
			ItemId.PumpShotgunMk2,
			500
		},
		{
			ItemId.CombatShotgun,
			500
		},
		{
			ItemId.RayPistol,
			9999
		},
		{
			ItemId.CeramicPistol,
			9999
		},
		{
			ItemId.NavyRevolver,
			500
		},
		{
			ItemId.SupernaturalRevolver,
			2000
		},
		{
			ItemId.RayCarbine,
			9999
		},
		{
			ItemId.GrenadeLauncher,
			9999
		},
		{
			ItemId.RPG,
			9999
		},
		{
			ItemId.Minigun,
			10000
		},
		{
			ItemId.Firework,
			9999
		},
		{
			ItemId.Railgun,
			9999
		},
		{
			ItemId.HomingLauncher,
			9999
		},
		{
			ItemId.GrenadeLauncherSmoke,
			9999
		},
		{
			ItemId.CompactGrenadeLauncher,
			9999
		},
		{
			ItemId.Widowmaker,
			9999
		},
		{
			ItemId.Glock,
			9999
		}
	};

	private static int GetArmorPiercing(ExtPlayer? attacker, uint weaponHash)
	{
		ItemStruct itemStruct = attacker?.GetSessionData()?.ActiveWeap;
		if (attacker == null || itemStruct?.Item == null || itemStruct.Index < 0)
		{
			return 0;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(attacker, "fastSlots", itemStruct.Index);
		if (itemData == null || WeaponRepository.GetHash(itemData.ItemId.ToString()) != (WeaponRepository.Hash)weaponHash)
		{
			return 0;
		}
		return CraftAttachmentService.GetArmorPiercing(itemData);
	}

	private static int ComputeRecordedHpDamage(ExtPlayer player, int damage, SessionData sessionData, int boneId = 0, bool isMelee = false, int armorPiercing = 0)
	{
		if (player == null || sessionData == null || damage <= 0)
		{
			return 0;
		}
		PvPBoneType boneType = PvPWeaponDamageData.GetBoneType(boneId);
		return DamageResistHelper.ComputeHpDamageDealt(damage, player.Armor, DamageResistHelper.GetPercent(sessionData), boneType, isMelee, armorPiercing);
	}

	internal static int PlayerDamage(ExtPlayer player, ExtPlayer? attackPlayer, uint weapon, int damage, PvPBoneType boneType = PvPBoneType.Unknown, bool isMelee = true, bool isHeadshot = false)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || damage <= 0)
		{
			return 0;
		}
		if (attackPlayer != null && (HalloweenEvent.InArena(player) || HalloweenEvent.InArena(attackPlayer)))
		{
			return 0;
		}
		lock (sessionData)
		{
			if (NeptuneEvo.Events.AirDrop.Repository.IsImmune(player))
			{
				return 0;
			}
			if (attackPlayer != null && !NeptuneEvo.Events.AirDrop.Repository.IsWeaponAllowed(attackPlayer, (int)weapon))
			{
				return 0;
			}
			if (attackPlayer != null)
			{
				NeptuneEvo.Events.AirDrop.Repository.OnAttack(attackPlayer);
			}
			if (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath || player.Health <= 0 || sessionData.KillData.DamageDisabled)
			{
				return 0;
			}
			if (attackPlayer != null && (attackPlayer.Dimension != player.Dimension || UpdateData.IsCombatRestricted(attackPlayer) || NeptuneEvo.Fractions.SupplyCombat.Repository.TryGetDamageBlock(attackPlayer, player, out var _) || NeptuneEvo.Events.HummerWars.Repository.BlocksAcrossBoundary(attackPlayer, player) || !FamilyCaptureRules.IsWeaponHashAllowed(attackPlayer, (int)weapon)))
			{
				return 0;
			}
			if (sessionData.IsSafeZone && SafeZones.RevalidatePlayerSafeZone(player))
			{
				return 0;
			}
			int health = player.Health;
			bool flag = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7).ItemId == ItemId.BodyArmorSuperHeavy;
			int num = (flag ? NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player, player.Armor) : player.Armor);
			DamageResistHelper.ComputeAppliedDamage(damage, health, num, DamageResistHelper.GetPercent(sessionData), boneType, isMelee, out var healthDamage, out var armorDamage, (!isMelee) ? GetArmorPiercing(attackPlayer, weapon) : 0);
			DeathScreenService.RecordHit(player, attackPlayer, weapon, healthDamage);
			if (armorDamage > 0)
			{
				int num2 = (sessionData.ArmorHealth = Math.Max(0, num - armorDamage));
				AnticheatTac.SetPlayerArmor(player, num2);
				NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, num2, (num2 <= 0) | flag, notifyClient: true);
			}
			if (healthDamage > 0)
			{
				sessionData.KilledData.Killed = attackPlayer;
				sessionData.KilledData.Weapon = weapon;
				sessionData.KilledData.IsHeadshot = isHeadshot;
				sessionData.KilledData.Time = DateTime.Now.AddSeconds(2.0);
				AnticheatTac.SetPlayerHealth(player, health - healthDamage);
			}
			int num4 = Math.Min(healthDamage, Math.Max(0, health - player.Health));
			int num5 = Math.Min(armorDamage, Math.Max(0, num - player.Armor));
			if (attackPlayer != null)
			{
				GangCaptureHistory.RecordDamage(player, attackPlayer, num4);
				FamilyCaptureHistory.RecordDamage(player, attackPlayer, num4 + num5);
			}
			if (num4 > 0 && player.Health <= 0 && FamilyCaptureHistory.TryGetActiveWar(player, out NeptuneEvo.World.War.Models.WarData war))
			{
				FamilyCaptureHistory.RecordKill(player, attackPlayer, war);
			}
			return num4;
		}
	}

	[CustomEvent("server.damage.playerToPet")]
	public void server_weapon_damage_playerToPet(ExtPlayer player, ExtPed target, int unused1)
	{
		if (!InboundArgs.server_damage_playerToPetArgs.TryParse(new object[2] { target, unused1 }, out var dto, out var _))
		{
			return;
		}
		target = (ExtPed)dto.A0;
		unused1 = dto.A1;
		if ((player != null && target != null && HalloweenEvent.TryDamageWorldPed(player, target)) || player == null || target == null || player.GetSessionData() == null || AirHornItemService.IsAffected(player) || player.Dimension != target.Dimension || player.Position.DistanceTo(target.Position) > 80f)
		{
			return;
		}
		int value = player.Value;
		DateTime cutoff = DateTime.Now.AddSeconds(-1.0);
		lock (_playerToPetLock)
		{
			if (!_playerToPetCalls.TryGetValue(value, out List<DateTime> value2))
			{
				value2 = new List<DateTime>();
				_playerToPetCalls[value] = value2;
			}
			value2.RemoveAll((DateTime t) => t < cutoff);
			if (value2.Count >= 10)
			{
				return;
			}
			value2.Add(DateTime.Now);
		}
		int num = PvPWeaponDamageData.ComputePetDamage((int)player.CurrentWeapon);
		if (num > 0)
		{
			NeptuneEvo.PedSystem.Pet.Repository.AttackPlayerToPet(target, player);
			NeptuneEvo.PedSystem.Pet.Repository.Damage(target, -num);
		}
	}

	[CustomEvent("server.damage.petToPet")]
	public void server_weapon_damage_petToPet(ExtPlayer player, ExtPed target, ExtPed ped, int unused2)
	{
		if (!InboundArgs.server_damage_petToPetArgs.TryParse(new object[3] { target, ped, unused2 }, out var dto, out var _))
		{
			return;
		}
		target = (ExtPed)dto.A0;
		ped = (ExtPed)dto.A1;
		unused2 = dto.A2;
		if (!(ped == null) && !(target == null) && ped.Dimension == target.Dimension && !(ped.Position.DistanceTo(target.Position) > 80f))
		{
			int num = PvPWeaponDamageData.ComputePetDamage((int)ped.Model);
			if (num > 0)
			{
				NeptuneEvo.PedSystem.Pet.Repository.Damage(target, -num);
			}
		}
	}

	[CustomEvent("server.damage.petToPlayer")]
	public void server_weapon_damage_petToPlayer(ExtPlayer player, ExtPlayer target, ExtPed ped, int unused2)
	{
		if (!InboundArgs.server_damage_petToPlayerArgs.TryParse(new object[3] { target, ped, unused2 }, out var dto, out var _))
		{
			return;
		}
		Entity entity = dto.A0 as Entity;
		if (entity == null)
		{
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			return;
		}
		target = extPlayer;
		ped = (ExtPed)dto.A1;
		unused2 = dto.A2;
		if (ped == null || target == null || ped.Dimension != target.Dimension || ped.Position.DistanceTo(target.Position) > 80f)
		{
			return;
		}
		SessionData sessionData = target.GetSessionData();
		if (sessionData == null || (sessionData.IsSafeZone && SafeZones.RevalidatePlayerSafeZone(target)) || NeptuneEvo.Events.HummerWars.Repository.BlocksAcrossBoundary(player, target))
		{
			return;
		}
		int model = (int)ped.Model;
		int num = PvPWeaponDamageData.ComputePetDamage(model);
		if (num <= 0 || !NeptuneEvo.PedSystem.Pet.Repository.PetsData.TryGetValue(ped, out PetData value) || value.Health <= 0 || ped.Controller != player)
		{
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(value.OwnerUUID);
		if (playerByUUID == null)
		{
			return;
		}
		SessionData? sessionData2 = playerByUUID.GetSessionData();
		if (sessionData2 != null && !sessionData2.DeathData.InDeath)
		{
			SessionData? sessionData3 = playerByUUID.GetSessionData();
			if (sessionData3 != null && !sessionData3.DeathData.IsDying && playerByUUID.Health > 0)
			{
				PlayerDamage(target, playerByUUID, (uint)model, num);
			}
		}
	}

	[CustomEvent("server.damage.PlayerToPlayer")]
	public async Task server_weapon_damage_PlayerToPlayer(ExtPlayer player, ExtPlayer target, int damage, string weapon, int boneId = 0, bool isHead = false, bool predictedDead = false, bool showHit = false)
	{
		if (!InboundArgs.server_damage_PlayerToPlayerArgs.TryParse(new object[7] { target, damage, weapon, boneId, isHead, predictedDead, showHit }, out var dto, out var _))
		{
			return;
		}
		Entity entity = dto.A0 as Entity;
		if (entity == null)
		{
			await Task.CompletedTask;
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			await Task.CompletedTask;
			return;
		}
		target = extPlayer;
		damage = dto.A1;
		weapon = dto.A2;
		boneId = dto.A3;
		isHead = dto.A4;
		predictedDead = dto.A5;
		showHit = dto.A6;
		if (player == null || target == null)
		{
			await Task.CompletedTask;
			return;
		}
		if (player.GetCharacterData() == null)
		{
			await Task.CompletedTask;
			return;
		}
		SessionData playerSessionData = player.GetSessionData();
		if (playerSessionData == null || playerSessionData.DeathData.InDeath || playerSessionData.DeathData.IsDying || player.Health <= 0)
		{
			return;
		}
		bool isRk;
		if (UpdateData.IsCombatRestricted(player) && !Airsoft.IsAirsoftCombatActive(player))
		{
			NotifyCombatRestrictedThrottled(player);
			await Task.CompletedTask;
		}
		else if (NeptuneEvo.Fractions.SupplyCombat.Repository.TryGetDamageBlock(player, target, out isRk))
		{
			await Task.CompletedTask;
		}
		else if (NeptuneEvo.Events.HummerWars.Repository.BlocksAcrossBoundary(player, target))
		{
			await Task.CompletedTask;
		}
		else
		{
			if (WeaponRepository.TryParseWeaponHash(weapon, out var weaponHash) && !NeptuneEvo.Events.AirDrop.Repository.IsWeaponAllowed(player, weaponHash))
			{
				return;
			}
			NeptuneEvo.Events.AirDrop.Repository.OnAttack(player);
			if (NeptuneEvo.Events.AirDrop.Repository.IsImmune(target))
			{
				return;
			}
			SessionData targetSessionData = target.GetSessionData();
			if (targetSessionData != null && targetSessionData.IsSafeZone && SafeZones.RevalidatePlayerSafeZone(target))
			{
				await Task.CompletedTask;
				return;
			}
			if (targetSessionData != null && targetSessionData.KillData.DamageDisabled)
			{
				await Task.CompletedTask;
				return;
			}
			if (WeaponRepository.IsInEventWeaponBanZone(player) && WeaponRepository.TryParseWeaponHash(weapon, out var weaponHash2) && WeaponRepository.IsEventBannedWeaponHash(weaponHash2))
			{
				WeaponRepository.NotifyEventWeaponBanned(player);
				await Task.CompletedTask;
				return;
			}
			if (WeaponRepository.TryParseWeaponHash(weapon, out var weaponHash3) && !GangCaptureRules.IsWeaponHashAllowed(player, weaponHash3))
			{
				GangCaptureRules.NotifyWeaponBlocked(player);
				await Task.CompletedTask;
				return;
			}
			if (WeaponRepository.TryParseWeaponHash(weapon, out var weaponHash4) && !FamilyCaptureRules.IsWeaponHashAllowed(player, weaponHash4))
			{
				FamilyCaptureRules.NotifyWeaponBlocked(player);
				await Task.CompletedTask;
				return;
			}
			if (WeaponRepository.TryParseWeaponHash(weapon, out var weaponHash5) && WeaponRepository.IsSniperCaliberWeapon(weaponHash5) && targetSessionData != null)
			{
				bool flag = false;
				if (NeptuneEvo.Events.HeliCrash.Repository.IsHeliCrashActive())
				{
					Vector3 heliCrashDomeCenter = NeptuneEvo.Events.HeliCrash.Repository.GetHeliCrashDomeCenter();
					if (heliCrashDomeCenter != null && (target.Position.DistanceTo(heliCrashDomeCenter) <= 125f || player.Position.DistanceTo(heliCrashDomeCenter) <= 125f))
					{
						flag = true;
					}
				}
				if (NeptuneEvo.Events.Caches.Repository.IsPlayerNearAnyCache(target, 10f) | flag)
				{
					string msg = (flag ? "В зоне HeliCrash запрещена стрельба из снайперского оружия." : "В зоне тайника запрещена стрельба из снайперского оружия.");
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
					await Task.CompletedTask;
					return;
				}
			}
			if (!PvPDamageValidator.TryValidate(player, target, damage, weapon, boneId, out var approvedDamage, out var weaponHash6))
			{
				await Task.CompletedTask;
				return;
			}
			if (playerSessionData != null)
			{
				playerSessionData.LastShootTime = DateTime.Now;
				playerSessionData.LastShotWeaponHash = (int)weaponHash6;
			}
			if (targetSessionData != null && (targetSessionData.DeathData.InDeath || targetSessionData.DeathData.IsDying))
			{
				if (Airsoft.IsInAirsoftMatch(target))
				{
					if (targetSessionData.DeathData.IsDying || Airsoft.IsAirsoftWaitingRespawn(target))
					{
						await Task.CompletedTask;
					}
					else if (targetSessionData.DeathData.InDeath)
					{
						ExtPlayer killer = targetSessionData.KilledData.Killed ?? player;
						uint weapon2 = ((targetSessionData.KilledData.Weapon != 0) ? targetSessionData.KilledData.Weapon : weaponHash6);
						bool isHeadshot = targetSessionData.KilledData.IsHeadshot;
						targetSessionData.KilledData.Killed = null;
						targetSessionData.KilledData.Weapon = 0u;
						targetSessionData.KilledData.IsHeadshot = false;
						Airsoft.ClearDownedState(target);
						targetSessionData.DeathData.IsDying = true;
						Airsoft.SetDyingShared(target, dying: true);
						target.SetSharedData("AirsoftWaitingRespawn", true);
						Airsoft.DeathCheck(target, killer, weapon2, isHeadshot);
						if (showHit)
						{
							ClientEvents.client_addHit(player, "DOWN", target.Value, boneId, false, false, true);
						}
						await Task.CompletedTask;
					}
					else
					{
						await Task.CompletedTask;
					}
				}
				else if (targetSessionData.DeathData.IsDying && !targetSessionData.DeathData.InDeath)
				{
					Ems.DeathConfirm(target);
					await Task.CompletedTask;
				}
				else if (!targetSessionData.DeathData.InDeath || approvedDamage <= 0)
				{
					await Task.CompletedTask;
				}
				else
				{
					targetSessionData.DeathData.NokHp -= approvedDamage;
					if (targetSessionData.DeathData.NokHp < 0)
					{
						targetSessionData.DeathData.NokHp = 0;
					}
					target.SetSharedData("NokHp", targetSessionData.DeathData.NokHp);
					bool value = PvPDamageCalculator.IsHeadBone(boneId);
					ClientEvents.client_addHit(player, approvedDamage.ToString(), target.Value, boneId, value, false, true);
					if (targetSessionData.DeathData.NokHp <= 0)
					{
						Ems.FinishToHospital(target);
					}
					await Task.CompletedTask;
				}
				return;
			}
			NeptuneEvo.World.War.Models.WarData war;
			if (target != null && target.Health <= 0)
			{
				if (FamilyCaptureHistory.TryGetActiveWar(target, out war))
				{
					return;
				}
				if (targetSessionData != null && !targetSessionData.DeathData.InDeath && !targetSessionData.DeathData.IsDying)
				{
					await server_weapon_damage_PlayerToPlayerDeath(player, target, weaponHash6, PvPDamageCalculator.IsHeadBone(boneId));
					if (Airsoft.IsInAirsoftMatch(target))
					{
						targetSessionData.DeathData.IsDying = true;
						Airsoft.SetDyingShared(target, dying: true);
					}
					AnticheatTac.SetPlayerHealth(target, 0);
					if (showHit)
					{
						ClientEvents.client_addHit(player, "DOWN", target.Value, boneId, false, false, true);
					}
				}
				await Task.CompletedTask;
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if (playerSessionData != null)
			{
				playerSessionData.LastCombatAt = nowMsk;
				BasicSync.ClearInvisibleIfNotAdmin(player);
			}
			if (targetSessionData != null && target != null)
			{
				targetSessionData.LastCombatAt = nowMsk;
				BasicSync.ClearInvisibleIfNotAdmin(target);
			}
			if (weaponHash6 == 911657153 || weaponHash6 == 3670016037u)
			{
				if (targetSessionData != null)
				{
					targetSessionData.TaserStunUntilMsk = ServerTime.NowMsk.AddSeconds(5.0);
				}
				ClientEvents.client_server_damage_PlayerToPlayer(target, player, weapon, 0, boneId);
				await Task.CompletedTask;
				return;
			}
			bool isHeadHit = PvPDamageCalculator.IsHeadBone(boneId);
			bool isMeleeHit = PvPWeaponDamageData.TryGetConfig((int)weaponHash6, out var config) && config.IsMelee;
			PvPBoneType boneType = PvPWeaponDamageData.GetBoneType(boneId);
			int armorPiercing = ((!isMeleeHit) ? GetArmorPiercing(player, weaponHash6) : 0);
			if (target == null)
			{
				await Task.CompletedTask;
				return;
			}
			if (FamilyCaptureHistory.TryGetActiveWar(target, out war) || NeptuneEvo.Chars.Repository.GetItemData(target, "accessories", 7).ItemId == ItemId.BodyArmorSuperHeavy)
			{
				int num = NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(target, target.Armor);
				int num2 = PlayerDamage(target, player, weaponHash6, approvedDamage, boneType, isMeleeHit, isHeadHit);
				int num3 = Math.Max(0, num - NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(target, target.Armor));
				ClientEvents.client_server_damage_PlayerToPlayer(target, player, weapon, approvedDamage, boneId, target.Health, target.Armor);
				if (num2 + num3 > 0)
				{
					ClientEvents.client_combat_hit(player, num2 + num3, target.Value, boneId, isHeadHit, target.Health <= 0, showHit, false);
				}
				if (target.Health <= 0)
				{
					AnticheatTac.ScheduleLethalGodmodeCheck(player, target);
				}
				return;
			}
			DamageResistHelper.ComputeAppliedDamage(approvedDamage, target.Health, target.Armor, (targetSessionData != null) ? DamageResistHelper.GetPercent(targetSessionData) : 0, boneType, isMeleeHit, out var healthDamage, out var armorDamage, armorPiercing);
			DeathScreenService.RecordHit(target, player, weaponHash6, healthDamage);
			await server_weapon_damage_PlayerToPlayerDeath(player, target, weaponHash6, isHeadHit);
			if (approvedDamage > 0 && targetSessionData != null && BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(target, "accessories", 7).ItemId))
			{
				int num4 = ((targetSessionData.ArmorHealth >= 0) ? targetSessionData.ArmorHealth : NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(target, target.Armor));
				DamageResistHelper.SplitArmorHealthDamage(boneType, approvedDamage, num4, isMeleeHit, out armorDamage, out var armorDamage2, armorPiercing);
				if (armorDamage2 > 0)
				{
					int currentArmor = (targetSessionData.ArmorHealth = Math.Max(0, num4 - armorDamage2));
					NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(target, currentArmor, persistSql: true, notifyClient: true);
				}
			}
			if (targetSessionData != null && playerSessionData != null)
			{
				int num6 = ComputeRecordedHpDamage(target, approvedDamage, targetSessionData, boneId, isMeleeHit, armorPiercing);
				if (num6 > 0)
				{
					GangCaptureHistory.RecordDamage(target, player, num6);
				}
			}
			ClientEvents.client_server_damage_PlayerToPlayer(target, player, weapon, approvedDamage, boneId);
			if (approvedDamage > 0)
			{
				int resistPercent = ((targetSessionData != null) ? DamageResistHelper.GetPercent(targetSessionData) : 0);
				int num7 = DamageResistHelper.ComputeHpDamageDealt(approvedDamage, target.Armor, resistPercent, boneType, isMeleeHit, armorPiercing);
				int value2 = DamageResistHelper.ComputeDisplayedDamage(approvedDamage, target.Armor, resistPercent, boneType, isMeleeHit, armorPiercing);
				bool value3 = predictedDead;
				if (target.Health > 0)
				{
					value3 = num7 >= target.Health;
				}
				ClientEvents.client_combat_hit(player, value2, target.Value, boneId, isHeadHit, value3, showHit, false);
				if (predictedDead)
				{
					AnticheatTac.ScheduleLethalGodmodeCheck(player, target);
				}
			}
			await Task.CompletedTask;
		}
	}

	public async Task server_weapon_damage_PlayerToPlayerDeath(ExtPlayer player, ExtPlayer target, uint weaponHash = 0u, bool isHeadshot = false)
	{
		if (player == null || target == null)
		{
			await Task.CompletedTask;
			return;
		}
		SessionData sessionData = target.GetSessionData();
		if (sessionData == null)
		{
			await Task.CompletedTask;
			return;
		}
		sessionData.KilledData.Killed = player;
		sessionData.KilledData.Weapon = ((weaponHash != 0) ? weaponHash : ((uint)player.CurrentWeapon));
		sessionData.KilledData.IsHeadshot = isHeadshot;
		sessionData.KilledData.Time = DateTime.Now.AddSeconds(2.0);
		await Task.CompletedTask;
	}

	[CustomEvent("server.damage.vehicleTyrePunctured")]
	public void server_damage_vehicleTyrePunctured(ExtPlayer player, ExtVehicle vehicle, int wheelIndex, int weaponHash = 0)
	{
		if (!InboundArgs.server_damage_vehicleTyrePuncturedArgs.TryParse(new object[3] { vehicle, wheelIndex, weaponHash }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		wheelIndex = dto.A1;
		weaponHash = dto.A2;
		try
		{
			if (player == null || vehicle == null || !vehicle.Exists || wheelIndex < 0 || wheelIndex > 5 || player.GetCharacterData() == null || AirHornItemService.IsAffected(player) || player.Dimension != vehicle.Dimension)
			{
				return;
			}
			bool vehicleBulletproofTyres = VehicleStreaming.GetVehicleBulletproofTyres(vehicle);
			if (((weaponHash == 0) & vehicleBulletproofTyres) || player.Position.DistanceTo(vehicle.Position) > 200f || (player.IsInVehicle && player.Vehicle == vehicle && player.VehicleSeat == 0))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			int num = Main.GetSharedData(vehicle, "tyreBurstMask", 0);
			if (weaponHash != 0)
			{
				if (!vehicleBulletproofTyres || (num & (1 << wheelIndex)) != 0)
				{
					return;
				}
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null || player.Health <= 0 || sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.KillData.DamageDisabled || UpdateData.IsCombatRestricted(player) || (sessionData.IsSafeZone && SafeZones.RevalidatePlayerSafeZone(player)) || (GreenZoneGeometry.TryGetZoneAt(player.Position, out var zoneId) && SafeZones.IsSafeZoneProtectionActive(zoneId)) || (GreenZoneGeometry.TryGetZoneAt(vehicle.Position, out var zoneId2) && SafeZones.IsSafeZoneProtectionActive(zoneId2)))
				{
					return;
				}
				ItemStruct activeWeap = sessionData.ActiveWeap;
				if (activeWeap?.Item == null || activeWeap.Index < 0)
				{
					return;
				}
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", activeWeap.Index);
				if (itemData == null || itemData.SqlId <= 0 || itemData.SqlId != activeWeap.Item.SqlId || WeaponRepository.GetHash(itemData.ItemId.ToString()) != (WeaponRepository.Hash)weaponHash || player.CurrentWeapon != (WeaponHash)weaponHash || GetArmorPiercing(player, (uint)weaponHash) <= 0 || !sessionData.SavedWeaponClipAmmo.TryGetValue(itemData.SqlId, out var value) || value <= 0 || !PvPWeaponDamageData.TryGetConfig(weaponHash, out var config) || config.IsMelee || config.IsPet || config.Time <= 0f || player.Position.DistanceTo(vehicle.Position) > PvPWeaponDamageData.GetMaxRange(weaponHash))
				{
					return;
				}
				lock (_vehicleTyreNotifyLock)
				{
					if (_armorPiercingTyreUntil.TryGetValue(player.Value, out var value2) && nowMsk < value2)
					{
						return;
					}
					_armorPiercingTyreUntil[player.Value] = nowMsk.AddMilliseconds(Math.Max(50f, config.Time * 1000f));
				}
				if (ThreadSafeRandom.Next(0, 100) >= 5)
				{
					return;
				}
				num |= 1 << wheelIndex;
				vehicle.SetSharedData("tyreBurstMask", num);
			}
			string key = $"{player.Value}_{vehicle.Value}";
			lock (_vehicleTyreNotifyLock)
			{
				foreach (string item in _vehicleTyreNotifyCooldown.Keys.ToList())
				{
					if (_vehicleTyreNotifyCooldown[item] <= nowMsk)
					{
						_vehicleTyreNotifyCooldown.Remove(item);
					}
				}
				if (_vehicleTyreNotifyCooldown.TryGetValue(key, out var value3) && nowMsk < value3)
				{
					return;
				}
				_vehicleTyreNotifyCooldown[key] = nowMsk.AddSeconds(2.5);
			}
			if (weaponHash == 0)
			{
				num |= 1 << wheelIndex;
				vehicle.SetSharedData("tyreBurstMask", num);
			}
			string text = LangFunc.GetText(LangType.Ru, DataName.TyrePuncturedByPlayer, player.GetUUID());
			HashSet<int> hashSet = new HashSet<int>();
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData?.Occupants != null)
			{
				foreach (ExtPlayer occupant in vehicleLocalData.Occupants)
				{
					if (!(occupant == null) && occupant.Exists && !(occupant == player) && occupant.GetCharacterData() != null && !(occupant.Vehicle != vehicle) && hashSet.Add(occupant.Value))
					{
						Notify.Send(occupant, NotifyType.Warning, NotifyPosition.BottomCenter, text, 6000);
					}
				}
			}
			ExtPlayer extPlayer = ExtPlayer.FromEntity(NAPI.Vehicle.GetVehicleDriver(vehicle));
			if (extPlayer != null && extPlayer.Exists && extPlayer != player && extPlayer.GetCharacterData() != null && !hashSet.Contains(extPlayer.Value))
			{
				Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, text, 6000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"server_damage_vehicleTyrePunctured Exception: {arg}");
		}
	}

	[CustomEvent("deletearmor")]
	public void ClientEvent_DeleteArmor(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7).ItemId))
				{
					AnticheatTac.SetPlayerArmor(player, 0);
					sessionData.ArmorHealth = 0;
					NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, 0, persistSql: true, notifyClient: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_DeleteArmor Exception: " + ex.ToString());
		}
	}

	private static bool TryConsumeWeaponShotRateLimit(int playerId)
	{
		DateTime now = ServerTime.NowMsk;
		lock (_weaponShotLock)
		{
			if (!_weaponShotCalls.TryGetValue(playerId, out List<DateTime> value))
			{
				value = new List<DateTime>();
				_weaponShotCalls[playerId] = value;
			}
			value.RemoveAll((DateTime t) => (now - t).TotalSeconds > 1.0);
			if (value.Count >= 8)
			{
				return false;
			}
			value.Add(now);
			return true;
		}
	}

	public static void ClearPlayerRateLimits(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		lock (_playerToPetLock)
		{
			_playerToPetCalls.Remove(playerId);
		}
		lock (_weaponShotLock)
		{
			_weaponShotCalls.Remove(playerId);
		}
		lock (_combatRestrictedNotifyLock)
		{
			_combatRestrictedNotifyAt.Remove(playerId);
		}
		lock (_vehicleTyreNotifyLock)
		{
			_armorPiercingTyreUntil.Remove(playerId);
		}
	}

	private static void NotifyCombatRestrictedThrottled(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			lock (_combatRestrictedNotifyLock)
			{
				if (_combatRestrictedNotifyAt.TryGetValue(player.Value, out var value) && nowMsk - value < CombatRestrictedNotifyCooldown)
				{
					return;
				}
				_combatRestrictedNotifyAt[player.Value] = nowMsk;
				foreach (KeyValuePair<int, DateTime> item in _combatRestrictedNotifyAt.ToList())
				{
					if (nowMsk - item.Value >= CombatRestrictedNotifyCooldown)
					{
						_combatRestrictedNotifyAt.Remove(item.Key);
					}
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"PvP доступен с {0} уровня (или в составе банды).", 3000);
		}
		catch (Exception arg)
		{
			Log.Write($"NotifyCombatRestrictedThrottled Exception: {arg}");
		}
	}

	private static bool TryFindFastSlotWeapon(ExtPlayer player, int id, bool hasItemId, out InventoryItemData? item, out int slotIndex)
	{
		item = null;
		slotIndex = -1;
		for (int i = 0; i < 5; i++)
		{
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", i);
			if (itemData == null || itemData.ItemId == ItemId.Debug)
			{
				continue;
			}
			if (hasItemId)
			{
				if (itemData.ItemId != (ItemId)id)
				{
					continue;
				}
			}
			else if (itemData.SqlId != id)
			{
				continue;
			}
			item = itemData;
			slotIndex = i;
			return true;
		}
		return false;
	}

	private static void ApplyWeaponShotToItem(ExtPlayer player, InventoryItemData item, int slotIndex, int ammoShotCount)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null || item == null || slotIndex < 0 || ammoShotCount < 1)
		{
			return;
		}
		if (ThrowableItemService.IsThrowable(item.ItemId))
		{
			ThrowableItemService.Consume(player, item, slotIndex);
			return;
		}
		int hash = (int)WeaponRepository.GetHash(item.ItemId.ToString());
		sessionData.LastShootTime = DateTime.Now;
		sessionData.LastShotWeaponHash = hash;
		if (item.SqlId > 0 && sessionData.SavedWeaponClipAmmo.TryGetValue(item.SqlId, out var value) && value > 0)
		{
			sessionData.SavedWeaponClipAmmo[item.SqlId] = Math.Max(0, value - ammoShotCount);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "weapon_shot", Math.Min(value, ammoShotCount));
		}
		if (string.IsNullOrEmpty(item.Data) || !item.Data.Contains("_"))
		{
			int num = (WeaponsHP.ContainsKey(item.ItemId) ? WeaponsHP[item.ItemId] : 100);
			item.Data += $"_{num}";
			NeptuneEvo.Chars.Repository.SetItemData(player, "fastSlots", slotIndex, item, send: true, check: false, isSqlUpdate: true, isInfo: false, isWeaponShot: true);
			return;
		}
		string text = item.Data;
		bool flag = item.Data.Contains("_CACHE");
		if (flag)
		{
			text = item.Data.Replace("_CACHE", "");
		}
		string[] array = text.Split('_');
		if (array.Length < 2 || !int.TryParse(array[1], out var result) || result < 1)
		{
			return;
		}
		result = Math.Min(result, WeaponsHP.GetValueOrDefault(item.ItemId, result)) - ammoShotCount;
		if (result <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваше оружие сломалось.", 3000);
			NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "fastSlots", item.ItemId);
			WeaponRepository.RemoveHands(player);
			return;
		}
		item.Data = $"{array[0]}_{result}";
		if (flag)
		{
			item.Data += "_CACHE";
		}
		NeptuneEvo.Chars.Repository.SetItemData(player, "fastSlots", slotIndex, item, send: true, check: false, isSqlUpdate: true, isInfo: false, isWeaponShot: true);
	}

	private static bool TryParseWeaponShotBatch(string json, out List<WeaponShotWireEntry> entries, out string? reject)
	{
		entries = null;
		reject = null;
		JArray jArray;
		try
		{
			jArray = JArray.Parse(json);
		}
		catch
		{
			reject = "json";
			return false;
		}
		if (jArray.Count == 0 || jArray.Count > 8)
		{
			reject = "size";
			return false;
		}
		List<WeaponShotWireEntry> list = new List<WeaponShotWireEntry>(jArray.Count);
		for (int i = 0; i < jArray.Count; i++)
		{
			if (jArray[i] is JArray { Count: >=2 } jArray2 && int.TryParse(jArray2[0]?.ToString(), out var result) && result > 0 && int.TryParse(jArray2[1]?.ToString(), out var result2) && result2 >= 1)
			{
				bool hasItemId = jArray2.Count >= 3 && jArray2[2] != null && jArray2[2].Type == JTokenType.Boolean && jArray2[2].Value<bool>();
				list.Add(new WeaponShotWireEntry(result, result2, hasItemId));
			}
		}
		entries = list;
		return true;
	}

	private static void ApplyValidatedWeaponShotBatch(ExtPlayer player, List<WeaponShotWireEntry> entries)
	{
		if (player == null || entries == null || entries.Count == 0 || player.GetSessionData() == null || player.GetCharacterData() == null)
		{
			return;
		}
		Dictionary<(int, bool), int> dictionary = new Dictionary<(int, bool), int>();
		foreach (WeaponShotWireEntry entry in entries)
		{
			(int, bool) key = (entry.Id, entry.HasItemId);
			if (dictionary.TryGetValue(key, out var value))
			{
				dictionary[key] = value + entry.Count;
			}
			else
			{
				dictionary[key] = entry.Count;
			}
		}
		InventoryItemData inventoryItemData = null;
		int num = -1;
		int num2 = 0;
		foreach (KeyValuePair<(int, bool), int> item2 in dictionary)
		{
			if (!TryFindFastSlotWeapon(player, item2.Key.Item1, item2.Key.Item2, out InventoryItemData item, out int slotIndex) || item == null || slotIndex < 0)
			{
				continue;
			}
			int num3 = item2.Value;
			int num4 = Math.Max(1, CraftAttachmentService.GetMaxClip(item));
			if (num3 > num4)
			{
				num3 = num4;
			}
			if (num3 < 1)
			{
				continue;
			}
			if (num < 0)
			{
				inventoryItemData = item;
				num = slotIndex;
				num2 = num3;
			}
			else if (num == slotIndex)
			{
				num2 += num3;
				if (num2 > num4)
				{
					num2 = num4;
				}
				inventoryItemData = item;
			}
		}
		if (inventoryItemData != null && num >= 0 && num2 >= 1)
		{
			NeptuneEvo.Events.AirDrop.Repository.OnAttack(player);
			ApplyWeaponShotToItem(player, inventoryItemData, num, num2);
		}
	}

	[CustomEvent("server.weaponShotBatch")]
	public void ServerWeaponShotBatch(ExtPlayer player, string json)
	{
		if (!InboundArgs.server_weaponShotBatchArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			return;
		}
		json = dto.A0;
		try
		{
			if (player == null || string.IsNullOrWhiteSpace(json) || json.Length > 800 || player.GetSessionData() == null || player.GetCharacterData() == null || !TryConsumeWeaponShotRateLimit(player.Value))
			{
				return;
			}
			ExtPlayer shotPlayer = player;
			string shotJson = json;
			Trigger.SetTask(() =>
			{
				try
				{
					if (!TryParseWeaponShotBatch(shotJson, out List<WeaponShotWireEntry> entries, out string reject))
					{
						if (reject != null)
						{
							Trigger.SetMainTask(() =>
							{
								if (!(shotPlayer == null))
								{
									if (reject == "json")
									{
										if (AnticheatTac.TryAllowDetect(shotPlayer.Value, "ammoFlush"))
										{
											AnticheatTac.LogDetect(shotPlayer, "ammoFlush", "{\"reject\":\"json\"}");
										}
									}
									else if (reject == "size" && AnticheatTac.TryAllowDetect(shotPlayer.Value, "ammoFlush"))
									{
										AnticheatTac.LogDetect(shotPlayer, "ammoFlush", "{\"reject\":\"size\"}");
									}
								}
							}, "ServerWeaponShotBatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\CustomDamage.cs", 1098);
						}
					}
					else if (entries.Count != 0)
					{
						Trigger.SetMainTask(() =>
						{
							ApplyValidatedWeaponShotBatch(shotPlayer, entries);
						}, "ServerWeaponShotBatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\CustomDamage.cs", 1119);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"ServerWeaponShotBatch off-main Exception: {arg2}");
				}
			}, "ServerWeaponShotBatch", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\CustomDamage.cs", 1090);
		}
		catch (Exception arg)
		{
			Log.Write($"ServerWeaponShotBatch Exception: {arg}");
		}
	}

	[CustomEvent("server.weaponShot")]
	public void ServerWeaponShot(ExtPlayer player, int count, int weaponHash = 0)
	{
		if (!InboundArgs.server_weaponShotArgs.TryParse(new object[2] { count, weaponHash }, out var dto, out var _))
		{
			return;
		}
		count = dto.A0;
		weaponHash = dto.A1;
		try
		{
			if (player == null || count < 1)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index < 0)
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
			if (itemData != null && itemData.ItemId != ItemId.Debug)
			{
				JArray jArray = new JArray();
				if (itemData.SqlId > 0)
				{
					jArray.Add(itemData.SqlId);
					jArray.Add(count);
				}
				else
				{
					jArray.Add((int)itemData.ItemId);
					jArray.Add(count);
					jArray.Add(true);
				}
				ServerWeaponShotBatch(player, new JArray(jArray).ToString(Formatting.None));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ServerWeaponShot Exception: {arg}");
		}
	}

	[CustomEvent("Server_ChangeHealthState")]
	public void Server_ChangeHealthState(ExtPlayer player, int health)
	{
		if (!InboundArgs.Server_ChangeHealthStateArgs.TryParse(new object[1] { health }, out var dto, out var _))
		{
			return;
		}
		health = dto.A0;
		try
		{
			player.IsCharacterData();
		}
		catch (Exception ex)
		{
			Log.Write("ParachuteState Exception: " + ex.ToString());
		}
	}
}
