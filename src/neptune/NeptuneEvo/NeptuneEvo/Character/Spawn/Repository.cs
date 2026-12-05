using System;
using System.Linq;
using System.Threading;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.EmailFix;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Atms;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.CrewSystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Needs;
using NeptuneEvo.Premium;
using NeptuneEvo.World.ActivityWar;
using NeptuneEvo.World.War;
using Redage.SDK;

namespace NeptuneEvo.Character.Spawn;

public class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Spawn");

	public static bool Spawn(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.LoggedIn)
			{
				return true;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!TclFamilyAccess.TryEnterWorld(player, characterData))
			{
				int num = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(characterData.UUID)?.Id ?? (-1);
				Log.Write($"Spawn deny by TCL: {player.Name} UUID={characterData.UUID} AdminLVL={characterData.AdminLVL} OrgId={num}");
				return false;
			}
			sessionData.LoggedIn = true;
			NeptuneEvo.Businesses.MarketPlace.Manager.WarmUserProfile(characterData.UUID);
			if (player.GetAccountData() != null)
			{
				NeptuneEvo.Premium.Repository.CheckExpiry(player);
			}
			NeptuneEvo.Premium.Repository.SyncClient(player);
			AnimationsManager.StopAnimation(player);
			Trigger.SetSharedData(player, "IS_MASK", false);
			player.SetDefaultSkin();
			AnticheatTac.SetPlayerHealth(player, (characterData.Health > 5) ? characterData.Health : 5);
			int num2 = characterData.Armor;
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7);
			if (BodyArmorCatalog.IsBodyArmor(itemData.ItemId))
			{
				int maxArmor = BodyArmorCatalog.GetMaxArmor(itemData.ItemId);
				int num3 = BodyArmorSerial.ParseArmorHpFromItemData(itemData.Data ?? "", maxArmor);
				if (num3 >= 0)
				{
					num2 = num3;
				}
				else if (num2 > maxArmor)
				{
					num2 = maxArmor;
				}
				num2 = (characterData.Armor = Math.Clamp(num2, 0, maxArmor));
			}
			AnticheatTac.SetPlayerArmor(player, num2);
			sessionData.ArmorItemSqlId = itemData.SqlId;
			if (BodyArmorCatalog.IsBodyArmor(itemData.ItemId) && num2 == 0)
			{
				sessionData.ArmorHealth = 0;
			}
			else
			{
				sessionData.ArmorHealth = ((num2 == 0) ? (-1) : num2);
			}
			if (Main.Media.Contains(characterData.UUID))
			{
				Trigger.SetSharedData(player, "IS_MEDIA", true);
			}
			Festive.InitPlayerData(player);
			if (characterData.LVL <= 5)
			{
				Trigger.SetSharedData(player, "NewUser", true);
			}
			if (characterData.LVL >= 100 && characterData.LVL <= 149)
			{
				Trigger.SetSharedData(player, "Old1", true);
			}
			if (characterData.LVL >= 150 && characterData.LVL <= 199)
			{
				Trigger.SetSharedData(player, "Old3", true);
			}
			if (characterData.LVL >= 200)
			{
				Trigger.SetSharedData(player, "Old2", true);
			}
			MainThreadFlightTracker.TouchMainHeartbeat();
			MainThreadDispatcher.PumpFromMain(16, 64);
			BattlePassData battlePassData = player.BattlePassData;
			if (battlePassData?.TasksDay != null && battlePassData.TasksDay.Count < NeptuneEvo.BattlePass.Repository.MaxCountTasksDay)
			{
				NeptuneEvo.BattlePass.Repository.UpdateDay(player);
			}
			else
			{
				NeptuneEvo.BattlePass.Repository.SyncTasksToClient(player);
			}
			int uUID = player.GetUUID();
			if (uUID > 0)
			{
				NeptuneEvo.Premium.Repository.WarmMaxSlotsCache(uUID, NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(player).AsTuple());
			}
			NeptuneEvo.Fractions.Player.Repository.Init(player);
			Airsoft.RefreshCombatLevelProtection(player);
			NeptuneEvo.Organizations.Player.Repository.Init(player);
			DrugAddictionService.OnCharacterSpawn(player);
			NeptuneEvo.Players.Needs.Repository.OnCharacterSpawn(player);
			GangHitman.OnCharacterSpawn(player);
			TeleportDetectMonitor.OnCharacterSpawn(player);
			Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await WheelSpinService.RestoreAsync(live).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Spawn\\Repository.cs", 139);
			AnticheatTac.SyncOnCharacterReady(player);
			SafeZones.RecomputeGreenZoneForPosition(player);
			MainThreadFlightTracker.TouchMainHeartbeat();
			MainThreadDispatcher.PumpFromMain(16, 64);
			ExtPlayer spawnPlayer = player;
			string spawnLoc = $"char_{characterData.UUID}";
			int spawnCharUuid = characterData.UUID;
			int spawnGeneration = sessionData.SessionGeneration;
			if (Trigger.SetBulkTask(async (CancellationToken ct) =>
			{
				if (NeptuneEvo.Chars.Repository.EnsureSpawnInventorySnapshotsReady(spawnCharUuid))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						SessionData sessionData2 = spawnPlayer?.GetSessionData();
						if (!(spawnPlayer == null) && spawnPlayer.Exists && spawnPlayer.IsCharacterData() && sessionData2 != null && sessionData2.IsConnect && sessionData2.SessionGeneration == spawnGeneration)
						{
							try
							{
								NeptuneEvo.Chars.Repository.Remove(spawnPlayer, spawnLoc, "inventory", ItemId.BagWithMoney);
							}
							catch (Exception arg)
							{
								Log.Write($"[Spawn] Error removing BagWithMoney: {arg}");
							}
							NeptuneEvo.Chars.Repository.LoadCharItemsData(spawnPlayer);
						}
					}, "Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Spawn\\Repository.cs", 156).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, "spawn-hydrate:" + spawnLoc, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Spawn\\Repository.cs", 152) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
			AnimationsManager.LoadPlayer(player);
			NeptuneEvo.Organizations.CrewSystem.Manager.LoadPlayer(player);
			if (characterData.WantedLVL != null)
			{
				ClientEvents.client_charStore_Wanted(player, characterData.WantedLVL.Level);
			}
			Trigger.SetSharedData(player, "WANTED_LEVEL", characterData.WantedLVL?.Level ?? 0);
			CosmeticItemService.RestoreEffects(player);
			ScheduleSpawnSideEffects(player, spawnGeneration);
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("Spawn Exception: " + ex.ToString());
			return false;
		}
	}

	private static void ScheduleSpawnSideEffects(ExtPlayer player, int spawnGeneration)
	{
		int playerId = player.Value;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, spawnGeneration, requireGeneration: true, out ExtPlayer player2))
			{
				try
				{
					GangsCapture.LoadBlips(player2);
					PropertyOwnerHelper.RefreshOwnedPropertyBlips(player2);
					PropertyOverflowService.CheckPlayerOnLogin(player2);
					int uUID = player2.GetUUID();
					if (uUID > 0)
					{
						MaxSlotsSnapshot maxSlotsSnapshot = NeptuneEvo.Premium.Repository.GetMaxSlotsSnapshot(player2);
						MarketStorageSlots.TrimMarketStorageOverflow(uUID, maxSlotsSnapshot);
					}
					ChecksRepossessService.ProcessPlayerLogin(player2);
				}
				catch (Exception arg)
				{
					Log.Write($"Spawn sideEffects property Exception: {arg}");
				}
				MainThreadFlightTracker.TouchMainHeartbeat();
				Trigger.SetMainTask(() =>
				{
					if (!Trigger.TryResolvePlayer(playerId, spawnGeneration, requireGeneration: true, out ExtPlayer player3))
					{
						return;
					}
					try
					{
						OrganizationData playerOrgData = player3.GetOrganizationData();
						if (playerOrgData != null && playerOrgData.HouseId > 0 && !playerOrgData.IsLeader(player3.GetUUID()))
						{
							House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == playerOrgData.HouseId);
							if (house != null && house.IsOwned && house.GarageID > 0 && GarageManager.Garages.ContainsKey(house.GarageID))
							{
								GarageWorldMarkers.SyncFamily(player3, GarageManager.Garages[house.GarageID].Position);
							}
						}
						NeptuneEvo.World.War.Repository.OnPlayerSpawn(player3);
						MonthlyLoginReward.ProcessLogin(player3);
						MonthlyOnlineReward.Request(player3);
						NeptuneEvo.Events.Caches.Repository.OnPlayerSpawn(player3);
						NeptuneEvo.Events.AirDrop.Repository.OnPlayerSpawn(player3);
						NeptuneEvo.Events.HeliCrash.Repository.OnPlayerSpawn(player3);
						NeptuneEvo.World.ActivityWar.Manager.UpdateTime(player3);
						Rentcar.OnPlayerSpawn(player3);
						WorkManager.RestoreWorkUniform(player3);
						NeptuneEvo.Accounts.EmailFix.Repository.TryNotifyEmailHealthPending(player3);
						ApplyWarnDecay(player3);
						ContainerSpawn.GlobalVariables.TryEnterPostavkaColshapeForPlayer(player3);
						NeptuneEvo.Jobs.Postavka.Repository.LoadAllActiveBoxesForPlayer(player3);
						ClientEvents.client_supplyCombat_sync(player3, NeptuneEvo.Fractions.SupplyCombat.Repository.HasActiveVehicles());
					}
					catch (Exception arg2)
					{
						Log.Write($"Spawn sideEffects events Exception: {arg2}");
					}
				}, "ScheduleSpawnSideEffects", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Spawn\\Repository.cs", 221);
			}
		}, "ScheduleSpawnSideEffects", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Spawn\\Repository.cs", 198);
	}

	private static void ApplyWarnDecay(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && !PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID) && characterData.Warns > 0 && !(DateTime.Now <= characterData.Unwarn))
		{
			CharacterData characterData2 = characterData;
			if (characterData2.WarnInfo == null)
			{
				WarnInfo warnInfo = (characterData2.WarnInfo = new WarnInfo());
			}
			string[] array = characterData.WarnInfo.Admin ?? new string[3] { "-1", "-1", "-1" };
			string[] array2 = characterData.WarnInfo.Reason ?? new string[3] { "-1", "-1", "-1" };
			if (array.Length < 3)
			{
				Array.Resize(ref array, 3);
			}
			if (array2.Length < 3)
			{
				Array.Resize(ref array2, 3);
			}
			characterData.WarnInfo.Admin = array;
			characterData.WarnInfo.Reason = array2;
			if (characterData.Warns > 3)
			{
				characterData.Warns = 3;
			}
			characterData.Warns--;
			if (characterData.Warns > 0)
			{
				characterData.Unwarn = DateTime.Now.AddDays(14.0);
			}
			if (characterData.Warns >= 0 && characterData.Warns < characterData.WarnInfo.Admin.Length)
			{
				characterData.WarnInfo.Admin[characterData.Warns] = "-1";
				characterData.WarnInfo.Reason[characterData.Warns] = "-1";
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OneWarnSnyat, characterData.Warns), 3000);
		}
	}
}
