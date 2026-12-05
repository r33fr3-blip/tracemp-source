using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Audio;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.Fensy;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Premium;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Spawn : Script
{
	private static readonly nLog Log = new nLog("ClientEventHandlers.Spawn");

	private const float SpawnPersistHorizTolerance = 2f;

	private const float SpawnPersistVertTolerance = 1.5f;

	private static bool IsNearPlacement(Vector3 a, Vector3 b, float horiz, float vert)
	{
		float num = a.X - b.X;
		float num2 = a.Y - b.Y;
		if (num * num + num2 * num2 <= horiz * horiz)
		{
			return Math.Abs(a.Z - b.Z) <= vert;
		}
		return false;
	}

	private static void TryPersistSpawnPos(ExtPlayer player, SessionData sessionData, CharacterData characterData, Vector3 finalPos)
	{
		if (sessionData.SpawnPersistAllowed && sessionData.SpawnOutcome == SpawnOutcome.Success && !(sessionData.SpawnTargetXy == null))
		{
			Vector3 b = new Vector3(sessionData.SpawnTargetXy.X, sessionData.SpawnTargetXy.Y, sessionData.SpawnZHint);
			if (IsNearPlacement(finalPos, b, 52f, 26.5f))
			{
				NeptuneEvo.Character.Save.Repository.SavePos(player);
			}
		}
	}

	private static void MarkSpawnSuccess(SessionData sessionData, SpawnPlacement placement, Vector3 finalPos)
	{
		sessionData.SpawnOutcome = SpawnOutcome.Success;
		sessionData.SpawnPersistAllowed = true;
		sessionData.SpawnSourceKind = placement.SourceKind;
		sessionData.SpawnTargetXy = new Vector3(finalPos.X, finalPos.Y, 0f);
		sessionData.SpawnZHint = finalPos.Z;
	}

	public static void ClientEvent_Spawn(ExtPlayer player, string id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || accountData == null || characterData == null)
			{
				FailClientSpawn(player);
				return;
			}
			if (id == null)
			{
				id = "last";
			}
			sessionData.UserSelectedSpawnId = id;
			sessionData.SpawnOutcome = SpawnOutcome.Pending;
			sessionData.SpawnPersistAllowed = false;
			Sounds.PlayPlayer(player, "cloud/sound/trace_sounds/Welcome_Spawn.ogg", new SoundData
			{
				volume = 1.0
			});
			characterData.IsAlive = true;
			bool flag = !characterData.IsSpawned;
			bool garageAlreadyChecked = sessionData.HouseData.GarageReconcileCheckedOnLogin;
			bool needsGarageReconcile = flag && !garageAlreadyChecked && VehicleManager.NeedsGarageReconcile(player);
			if (flag && !garageAlreadyChecked)
			{
				sessionData.HouseData.GarageReconcileCheckedOnLogin = true;
			}
			if (flag)
			{
				ClientEvents.doorsControl(player, EventJson.Of(Doors.Snapshot()));
				FractionNavigation.Send(player);
				if (Army.is_warg)
				{
					ClientEvents.alarm(player, "PORT_OF_LS_HEIST_FORT_ZANCUDO_ALARMS", true);
				}
				if (characterData.Unmute > 0 && sessionData.TimersData.MuteTimer == null)
				{
					Admin.StartMuteTimer(player);
					characterData.VoiceMuted = true;
					player.SetSharedData("vmuted", true);
				}
				if (characterData.Ungunban > 0)
				{
					if (sessionData.TimersData.GunBanTimer == null)
					{
						Admin.StartGunbanTimer(player);
					}
					ClientEvents.client_addEffect_hud(player, "gunban", characterData.Ungunban);
				}
				if (!sessionData.HouseData.HouseLossArrestedNotified && VehicleManager.GetArrestedVehiclesForPlayer(player).Count > 0)
				{
					NeptuneEvo.Players.Phone.Cars.Repository.NotifyAndSyncHouseLossArrested(player);
				}
				PersonalMechanicBilling.TryFlushPendingRemovalNotify(player);
			}
			Main.PushCharacterOnlineCount(player);
			Main.BroadcastCharacterOnlineCount();
			int syncSoundsPlayerId = player.Value;
			int syncSoundsGeneration = sessionData.SessionGeneration;
			Timers.StartOnce("syncSounds_" + player.Value, 3000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(syncSoundsPlayerId, syncSoundsGeneration, requireGeneration: true, out ExtPlayer player2) && player2.IsCharacterData())
						{
							NeptuneEvo.Audio.Controller.SyncSoundsForPlayer(player2);
						}
					}
					catch (Exception)
					{
					}
				}, "ClientEvent_Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 152);
			}, isnapitask: true);
			NeptuneEvo.Events.HummerWars.Repository.SyncHummerWarsState(player);
			Vector3 vector = ((characterData.CurPosition != null) ? characterData.CurPosition : characterData.SpawnPos);
			if (characterData.AbonimentTime > 0)
			{
				HandleAbonimentSpawn(player, sessionData);
			}
			if (characterData.ArrestTime > 0)
			{
				HandleArrestSpawn(player, sessionData, characterData);
			}
			else if (characterData.DemorganTime > 0)
			{
				HandleDemorganSpawn(player, sessionData, characterData);
			}
			SpawnPlacement spawnPlacement = SpawnPlacementResolver.ResolveSpawnPlacement(player, characterData, id);
			vector = spawnPlacement.Position;
			sessionData.SpawnSourceKind = spawnPlacement.SourceKind;
			sessionData.DeathData.InDeath = false;
			sessionData.DeathData.IsDying = false;
			Trigger.SetSharedData(player, "InDeath", false);
			Trigger.SetSharedData(player, "IsDying", false);
			Trigger.SetSharedData(player, "AirsoftWaitingRespawn", false);
			player.SetSharedData("UUID", characterData.UUID);
			characterData.IsSpawned = true;
			Customization.ApplyCharacter(player);
			NeptuneEvo.AdminDuty.Repository.OnAfterCharacterApplied(player);
			Police.CheckAndApplyCuffStatusOnLoginAsync(player);
			CommitSpawnMaj(player, sessionData, characterData, spawnPlacement);
			if (flag)
			{
				int firstSpawnPlayerId = player.Value;
				int firstSpawnGen = sessionData.SessionGeneration;
				Timers.StartOnce(15000, () =>
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(firstSpawnPlayerId, firstSpawnGen, requireGeneration: true, out ExtPlayer player2) && player2.IsCharacterData())
							{
								if (!garageAlreadyChecked & needsGarageReconcile)
								{
									VehicleManager.ReconcilePlayerHousesOnLogin(player2);
								}
								else
								{
									foreach (House ownedHouse in HouseManager.GetOwnedHouses(player2))
									{
										ownedHouse.GetGarageData()?.SpawnCars(ownedHouse.GetVehiclesCarNumber(), ownedHouse);
									}
									VehicleManager.TryUnimpoundForPlayer(player2);
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"Deferred login garage spawn Exception: {arg}");
						}
					}, "ClientEvent_Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 204);
				}, isnapitask: true, "ClientEvent_Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 204);
			}
			ScheduleWinterIslandRetries(player, sessionData, vector);
			UpdateFamilyData(player);
			ClothesComponents.UpdateClothes(player);
			NeptuneEvo.Chars.WeaponAttachments.Controller.OnSpawn(player);
			if (!string.IsNullOrEmpty(sessionData.WorkData?.OnDutyName))
			{
				Manager.SetSkin(player);
				int dutySkinPlayerId = player.Value;
				int dutySkinGen = sessionData.SessionGeneration;
				Timers.StartOnce(750, () =>
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(dutySkinPlayerId, dutySkinGen, requireGeneration: true, out ExtPlayer player2))
							{
								SessionData sessionData3 = player2.GetSessionData();
								if (sessionData3 != null && !string.IsNullOrEmpty(sessionData3.WorkData?.OnDutyName))
								{
									Manager.SetSkin(player2);
									NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player2);
								}
							}
						}
						catch (Exception ex2)
						{
							Log.Write("ClientEvent_Spawn delayed SetSkin Exception: " + ex2.ToString());
						}
					}, "ClientEvent_Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 246);
				}, isnapitask: true, "ClientEvent_Spawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 246);
			}
			MaterialCarryService.Recover(player);
			Rewards.SyncFiveHourTcHud(player);
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_Spawn Exception: " + ex.ToString());
			SessionData sessionData2 = player?.GetSessionData();
			if (sessionData2 == null || sessionData2.SpawnOutcome != SpawnOutcome.Success)
			{
				FailClientSpawn(player);
			}
		}
	}

	private static void FailClientSpawn(ExtPlayer? player)
	{
		if (!(player == null) && player.Exists)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось появиться. Попробуйте ещё раз.", 5000);
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData != null && characterData != null && sessionData.SpawnOutcome != SpawnOutcome.Success)
			{
				AbortSpawnToCharSelector(player, sessionData, characterData, "spawn");
			}
			else
			{
				ClientEvents.client_spawn_abort(player, "spawn");
			}
		}
	}

	private static void CommitSpawnMaj(ExtPlayer player, SessionData sessionData, CharacterData characterData, SpawnPlacement placement)
	{
		sessionData.SpawnTargetXy = new Vector3(placement.Position.X, placement.Position.Y, 0f);
		sessionData.SpawnZHint = placement.ZHint;
		sessionData.SpawnTargetDimension = placement.Dimension;
		characterData.CurPosition = placement.Position;
		MarkSpawnSuccess(sessionData, placement, placement.Position);
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, placement.Position, placement.Dimension, instancedFullVoiceAndRadioReset: false);
		if (placement.SourceKind == SpawnSourceKind.Fraction)
		{
			switch (player.GetFractionId())
			{
			case 7:
				player.Rotation = new Vector3(0f, 0f, -4.3025f);
				break;
			case 6:
				player.Rotation = new Vector3(0f, 0f, 62.710655f);
				break;
			case 18:
				player.Rotation = SheriffLocations.Spawn.Rotation;
				break;
			}
		}
		TeleportDetectMonitor.OnCharacterSpawn(player);
		TeleportDetectMonitor.SetLastVerifiedWorldPosition(player, placement.Position);
		ClientEvents.freeze(player, true);
		ClientEvents.moveSkyCamera(player, "down", 1);
		if (placement.Dimension == 66)
		{
			ScheduleLoadIpls(player, 100);
		}
		FinishSpawnReady(player, sessionData);
		TryPersistSpawnPos(player, sessionData, characterData, placement.Position);
	}

	public static void AbortSpawnToCharSelector(ExtPlayer player, SessionData sessionData, CharacterData characterData, string reason)
	{
		if (!(player == null) && player.Exists && sessionData != null && characterData != null)
		{
			sessionData.SpawnOutcome = SpawnOutcome.Failed;
			sessionData.SpawnPersistAllowed = false;
			characterData.IsSpawned = false;
			if (SpawnPlacementResolver.IsFiniteWorldPos(characterData.SpawnPos))
			{
				characterData.CurPosition = characterData.SpawnPos;
			}
			ClearSpawnPending(sessionData, keepVerified: false);
			ClientEvents.freeze(player, true);
			ClientEvents.client_spawn_abort(player, reason ?? "spawnFailed");
		}
	}

	[Obsolete("Use AbortSpawnToCharSelector for login spawn failures")]
	public static void AbortSpawnToSafe(ExtPlayer player, SessionData sessionData, CharacterData characterData, string reason)
	{
		AbortSpawnToCharSelector(player, sessionData, characterData, reason);
	}

	public static bool IsSpawnHandshakeActive(SessionData sessionData)
	{
		if (sessionData != null)
		{
			return sessionData.SpawnOutcome == SpawnOutcome.Pending;
		}
		return false;
	}

	public static void CompleteSpawnDuringHandshake(ExtPlayer player, SessionData sessionData, CharacterData characterData, string reason)
	{
		if (player == null || !player.Exists || sessionData == null || characterData == null || !IsSpawnHandshakeActive(sessionData))
		{
			return;
		}
		if (player.Position.Z < -40f)
		{
			AbortSpawnToCharSelector(player, sessionData, characterData, reason);
			return;
		}
		sessionData.SpawnOutcome = SpawnOutcome.Success;
		sessionData.SpawnPersistAllowed = true;
		ClearSpawnPending(sessionData, keepVerified: true);
		if (SpawnPlacementResolver.IsFiniteWorldPos(characterData.CurPosition))
		{
			TeleportDetectMonitor.SetLastVerifiedWorldPosition(player, characterData.CurPosition);
		}
		Trigger.ClientEvent(player, "moveSkyCamera", player, "down", 1);
		FinishSpawnReady(player, sessionData);
	}

	private static void FinishSpawnReady(ExtPlayer player, SessionData sessionData)
	{
		ClientEvents.freeze(player, true);
		ClientEvents.ready(player);
	}

	private static void ClearSpawnPending(SessionData sessionData, bool keepVerified)
	{
		if (sessionData != null)
		{
			sessionData.SpawnTargetXy = null;
			sessionData.SpawnZHint = 0f;
			sessionData.SpawnTargetDimension = 0u;
			if (sessionData.SpawnOutcome != SpawnOutcome.Success)
			{
				sessionData.SpawnOutcome = SpawnOutcome.Idle;
			}
			sessionData.SpawnPersistAllowed = false;
			if (!keepVerified)
			{
				sessionData.LastVerifiedWorldPosition = null;
				sessionData.LastVerifiedWorldPositionAt = DateTime.MinValue;
			}
		}
	}

	private static void ScheduleLoadIpls(ExtPlayer player, int delayMs)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(delayMs, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2) && player2.Dimension == 66)
					{
						ClientEvents.client_xmas_loadIpls(player2);
					}
				}
				catch (Exception ex)
				{
					Log.Write("Load IPL after dimension set Exception: " + ex.ToString());
				}
			}, "ScheduleLoadIpls", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 421);
		}, isnapitask: true, "ScheduleLoadIpls", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 421);
	}

	private static void ScheduleWinterIslandRetries(ExtPlayer player, SessionData sessionData, Vector3 playerPosition)
	{
		int playerId = player.Value;
		int gen = sessionData.SessionGeneration;
		int insideSafeZone = sessionData.InsideSafeZone;
		Timers.StartOnce(2000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer player2))
					{
						ElfQuestSystem.RestoreQuestAfterRelog(player2);
						if (!ElfQuestSystem.ActiveQuests.ContainsKey(player2.Id))
						{
							bool flag = ElfQuestSystem.IsWinterIslandPosition(player2.Position);
							if (!flag && (insideSafeZone == 131 || ElfQuestSystem.IsWinterIslandPosition(playerPosition)))
							{
								flag = true;
							}
							if (flag && player2.Dimension != 66)
							{
								TeleportDetectMonitor.ChangeDimensionArmed(player2, 66u);
								ScheduleLoadIpls(player2, 200);
							}
							else if (flag && player2.Dimension == 66)
							{
								ClientEvents.client_xmas_loadIpls(player2);
							}
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ScheduleWinterIslandRetries Exception: {arg}");
				}
			}, "ScheduleWinterIslandRetries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 441);
		}, isnapitask: true, "ScheduleWinterIslandRetries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 441);
	}

	public static void ApplyCustodyToOnline(int uuid)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Custody projection requires Main");
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		SessionData sessionData = (((object)playerByUUID != null) ? playerByUUID.GetSessionData() : null);
		CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
		if (!(playerByUUID == null) && sessionData != null && sessionData.IsConnect && characterData != null && characterData.UUID == uuid)
		{
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
			}
			sessionData.TimersData.ArrestTimer = null;
			if (characterData.DemorganTime > 0)
			{
				NeptuneEvo.Core.Demorgan.Repository.EnterOnReconnect(playerByUUID);
			}
			else if (characterData.ArrestTime > 0)
			{
				HandleArrestSpawn(playerByUUID, sessionData, characterData);
			}
			else
			{
				NeptuneEvo.Core.Demorgan.Repository.ReleaseFromDemorgan(playerByUUID, notify: false, persist: false);
			}
		}
	}

	private static void HandleArrestSpawn(ExtPlayer player, SessionData sessionData, CharacterData characterData)
	{
		if (sessionData.TimersData.ArrestTimer == null)
		{
			FractionCommands.StartArrestTimer(player);
			TeleportDetectMonitor.SetEntityPositionWithReset(player, characterData.ArrestType switch
			{
				1 => Sheriff.GetPrisonPosition(characterData.UUID), 
				2 => Sheriff.GetPrisonPosition(characterData.UUID), 
				_ => Police.GetPrisonPosition(characterData.UUID), 
			});
			if (characterData.ArrestType == 1 || characterData.ArrestType == 2)
			{
				player.Rotation = Sheriff.GetPrisonRotation(characterData.UUID);
			}
			string a = characterData.ArrestInfo?.Reason ?? characterData.WantedLVL?.Reason ?? "";
			string a2 = characterData.ArrestInfo?.By ?? "";
			ClientEvents.start_PrisonBar_client(player, a2, a, characterData.ArrestTime);
		}
	}

	private static void HandleAbonimentSpawn(ExtPlayer player, SessionData sessionData)
	{
		if (sessionData.TimersData.AbonimentTimer != null)
		{
			Timers.Stop(sessionData.TimersData.AbonimentTimer);
			sessionData.TimersData.AbonimentTimer = null;
		}
		sessionData.TimersData.AbonimentTimer = Timers.Start(1000, () =>
		{
			Kachalka.AbonimentTimer(player);
		}, isnapitask: true, "HandleAbonimentSpawn", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Spawn.cs", 516);
	}

	private static void HandleDemorganSpawn(ExtPlayer player, SessionData sessionData, CharacterData characterData)
	{
		NeptuneEvo.Core.Demorgan.Repository.EnterOnReconnect(player);
	}

	private static void UpdateFamilyData(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null)
		{
			player.SetSharedData("family", RgbaToHex(organizationData.Color.Red, organizationData.Color.Green, organizationData.Color.Blue, organizationData.Name ?? ""));
		}
		else
		{
			player.ResetSharedData("family");
		}
	}

	public static string RgbaToHex(int red, int green, int blue, string? Name)
	{
		red = Math.Clamp(red, 0, 255);
		green = Math.Clamp(green, 0, 255);
		blue = Math.Clamp(blue, 0, 255);
		return $"~w~<font color=\"#{red:X2}{green:X2}{blue:X2}\">{Name}</font>";
	}

	public static bool IHaveDemorgan(ExtPlayer player, bool withsmg = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return true;
			}
			if (characterData.DemorganTime >= 1)
			{
				if (withsmg)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IHaveDemorgan), 4000);
				}
				return true;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("IHaveDemorgan Exception: " + ex.ToString());
			return true;
		}
	}

	public static string RainbowExploit(string message)
	{
		if (message.Contains("{"))
		{
			return message.Replace('{', ' ');
		}
		return message;
	}
}
