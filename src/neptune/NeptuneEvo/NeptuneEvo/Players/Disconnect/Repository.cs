using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.AuthChallenge;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Email;
using NeptuneEvo.Accounts.Email.Registration;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Accounts.Save;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Businesses.Containers;
using NeptuneEvo.Businesses.GunShop.Methods;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.VehicleMarket;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Macro;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.Core.Softcheck;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Events.AirDrop;
using NeptuneEvo.Events.Fensy;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.GUI;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Inventory.Tent;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.Minigames;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Taxi;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.Players.Queue;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.VehicleModel.ChipTuning.Methods;
using NeptuneEvo.Voice;
using NeptuneEvo.World;
using NeptuneEvo.World.ActivityWar;
using NeptuneEvo.World.War;
using Redage.SDK;

namespace NeptuneEvo.Players.Disconnect;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Disconnect.Repository");

	private static void ClearUuidCaches(int uuid, string login, long accountId = 0L)
	{
		if (uuid > 0)
		{
			PlayerSyncLocks.ClearCharacter(uuid);
			PlayerSyncLocks.ClearDailyLimit(uuid);
			BankSystem.ClearDailyForUuid(uuid);
			NeptuneEvo.Businesses.MarketPlace.Manager.ClearUuidCaches(uuid);
			NeptuneEvo.Character.Cases.Repository.ClearSaveLock(uuid);
			NeptuneEvo.Character.Macro.Repository.ClearCooldownsForUuid(uuid);
			Drone.ClearScannerCooldown(uuid);
			Emergency.ClearMarkForUuid(uuid);
			Police.ClearPoliceCallForUuid(uuid);
			Ems.ClearEmsCallForUuid(uuid);
			VehicleManager.CleanupRentCarCooldownsForUuid(uuid);
			NeptuneEvo.Chars.Repository.ClearTrunkTakeRequestsForUuid(uuid);
			BuyController.ClearForUuid(uuid);
			Buy.ClearLastBuyForUuid(uuid);
			NeptuneEvo.Houses.Rieltagency.Repository.ClearCatalogForUuid(uuid);
		}
		if (!string.IsNullOrEmpty(login))
		{
			PlayerSyncLocks.ClearAccount(login);
			UpdateData.ClearTraceCoinsGate(login);
		}
		if (accountId > 0)
		{
			Money.ClearTraceCoinsAccountLock(accountId);
		}
	}

	private static void LogLikelyClientCrash(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (type != DisconnectionType.Timeout)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			AccountData? accountData = player.GetAccountData();
			Vector3 position = player.Position;
			DeathData deathData = sessionData?.DeathData;
			int num = characterData?.UUID ?? 0;
			string text = accountData?.Login ?? "";
			Vector3 vector = sessionData?.LastVerifiedWorldPosition;
			Vector3 vector2 = sessionData?.SpawnTargetXy;
			Log.Write($"[LikelyCrash] Timeout uuid={num} login={text} id={player.Value} name={player.Name} " + $"dim={player.Dimension} pos={position.X:F1},{position.Y:F1},{position.Z:F1} " + "verified=" + ((vector == null) ? "none" : $"{vector.X:F1},{vector.Y:F1},{vector.Z:F1}") + " SpawnOutcome=" + (sessionData?.SpawnOutcome.ToString() ?? "?") + " target=" + ((vector2 == null) ? "none" : $"{vector2.X:F1},{vector2.Y:F1} zHint={sessionData?.SpawnZHint:F1} dim={sessionData?.SpawnTargetDimension}") + " " + $"InDeath={deathData?.InDeath ?? false} IsDying={deathData?.IsDying ?? false} " + "reason=" + reason);
			try
			{
				DateTime nowUtc = DateTime.UtcNow;
				NeptuneEvo.Core.GameLog.ClientTryCatch("server/disconnect", "clientTimeout", string.Format("outcome={0} uuid={1} login={2} ", sessionData?.SpawnOutcome.ToString() ?? "idle", num, text) + "sid=" + sessionData?.ClientSessionId + " clientReadyAgeMs=" + ageMs(sessionData?.SpawnClientReadyAt ?? DateTime.MinValue) + " heartbeatAgeMs=" + ageMs(sessionData?.LastClientHeartbeatAt ?? DateTime.MinValue) + " stallAgeMs=" + ageMs(sessionData?.LastClientStallAt ?? DateTime.MinValue) + " target=" + ((vector2 == null) ? "" : $"{vector2.X:F1},{vector2.Y:F1},{sessionData?.SpawnZHint:F1}") + " verified=" + ((vector == null) ? "" : $"{vector.X:F1},{vector.Y:F1},{vector.Z:F1}") + " disconnectReason=" + (reason ?? "Timeout"));
				string ageMs(DateTime at)
				{
					if (!(at == DateTime.MinValue))
					{
						return Math.Max(0.0, (nowUtc - at).TotalMilliseconds).ToString("F0");
					}
					return "";
				}
			}
			catch
			{
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LogLikelyClientCrash Exception: {arg}");
		}
	}

	public static bool OnPlayerDisconnect(ExtPlayer player, DisconnectionType type, string reason, bool isSave = true, bool isRestart = false)
	{
		DisconnectPersistenceSnapshot disconnectPersistenceSnapshot = null;
		SessionData sessionData = null;
		long num = 0L;
		long saveGeneration = 0L;
		bool result = false;
		try
		{
			int value = player.Value;
			AdminSP.EndSpectateForObserversOf(player);
			AdminVanish.EndVanishForObserversOf(player);
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData2 = player.GetSessionData();
			sessionData = sessionData2;
			num = sessionData2?.DisconnectSaveSessionId ?? 0;
			bool flag = false;
			if (!isRestart && sessionData2 != null && !sessionData2.IsConnect && sessionData2.EventsRejected)
			{
				return false;
			}
			if (!isRestart)
			{
				LogLikelyClientCrash(player, type, reason);
			}
			if (sessionData2 != null && sessionData2.AdminData.VanishMode)
			{
				player.OutgoingSyncDisabled = sessionData2.AdminData.VanishRestoreOutgoingSync;
			}
			else if (sessionData2 != null && sessionData2.AdminData.SpMode)
			{
				player.OutgoingSyncDisabled = sessionData2.AdminData.SpRestoreOutgoingSync;
			}
			string text = accountData?.Login?.ToLower() ?? string.Empty;
			long accountId = accountData?.AccountId ?? 0;
			CustomEventManager.RevokeEventToken(player);
			int num2 = characterData?.UUID ?? 0;
			PlayerDisconnectCleanup.RunEconomyGates(player, sessionData2, num2);
			long num3 = ((characterData != null && sessionData2 != null && sessionData2.EconomySessionId > 0) ? sessionData2.EconomySessionId : 0);
			if (isSave)
			{
				player.SavePlayerPosition();
				if (characterData != null)
				{
					characterData.OnDutyName = ((sessionData2 != null && sessionData2.WorkData?.OnDuty == true) ? sessionData2.WorkData.OnDutyName : string.Empty);
					if (BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 7).ItemId))
					{
						int currentArmor = NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player, player.Armor);
						NeptuneEvo.Chars.Repository.SyncEquippedBodyArmorItemData(player, currentArmor);
					}
					if (type != DisconnectionType.Kicked && !isRestart && sessionData2 != null)
					{
						CuffedData cuffedData = sessionData2.CuffedData;
						if (cuffedData.CuffedByMafia)
						{
							FractionCommands.ApplyPunishment(player, cuffedData);
						}
						flag = cuffedData.Cuffed && (cuffedData.CuffedByCop || characterData.WantedLVL != null) && characterData.DemorganTime <= 0;
						if (flag)
						{
							FractionCommands.ApplyPunishment(player, cuffedData);
						}
					}
				}
				saveGeneration = ((num2 > 0) ? PlayerSaveCoordinator.Begin(num2) : 0);
				disconnectPersistenceSnapshot = new DisconnectPersistenceSnapshot
				{
					Uuid = num2,
					Login = text,
					EconomySessionId = num3,
					Account = NeptuneEvo.Accounts.Save.Repository.Capture(player),
					Character = NeptuneEvo.Character.Save.Repository.Capture(player)
				};
			}
			if (sessionData2 != null)
			{
				sessionData2.CancelLifecycle();
				sessionData2.IsConnect = false;
				sessionData2.LoggedIn = false;
				sessionData2.EventsRejected = true;
				sessionData2.EventToken = null;
				sessionData2.PayloadSealRequired = false;
				sessionData2.EventWireOutboundBlocked = false;
				sessionData2.TotpEnrollSecret = null;
				sessionData2.TotpEnrollUntilUtc = DateTime.MinValue;
				if (num3 > 0)
				{
					sessionData2.EconomySessionId = 0L;
				}
				NeptuneEvo.Accounts.Autorization.Repository.ClearTotpPending(sessionData2.AuntificationData);
				if (!isRestart)
				{
					Ems.InterruptReviveIfMedic(player);
				}
			}
			CustomColShape.ClearPlayerInteractionState(player);
			TotpAttemptGate.Reset($"signin_totp:{value}");
			if (!string.IsNullOrEmpty(text))
			{
				TotpAttemptGate.Reset("totp_begin:" + text);
				TotpAttemptGate.Reset("totp_enroll:" + text);
				TotpAttemptGate.Reset("totp_disable:" + text);
			}
			NeptuneEvo.Chars.WeaponAttachments.Controller.ClearAll(player);
			NeptuneEvo.Players.Queue.Repository.RemoveOnDisconnect(player);
			lock (Main.CharactersLock)
			{
				if (Main.Characters.Contains(player))
				{
					Main.Characters.Remove(player);
				}
			}
			if (!isRestart)
			{
				Main.BroadcastCharacterOnlineCount();
			}
			string text2 = player.Name ?? "Unknown";
			int num4 = ((sessionData2 != null && sessionData2.AdminDuty && characterData != null) ? characterData.AdminLVL : 0);
			NeptuneEvo.AdminDuty.Repository.OnDisconnect(player);
			lock (Main.AllAdminsOnlineLock)
			{
				if (Main.AllAdminsOnline.Contains(player))
				{
					Main.AllAdminsOnline.Remove(player);
				}
			}
			VehicleManager.CleanupVehicleOccupant(player);
			VehicleManager.CleanupRentCarCooldowns(player);
			NeptuneEvo.Chars.Repository.ClearTrunkTakeRequests(player);
			NeptuneEvo.Chars.Repository.ClearPlayerCaches(value);
			PlayerWorldSnapshotCache.Remove(value);
			Emergency.ClearMarkCodes(player);
			NeptuneEvo.Accounts.Email.Registration.Repository.ClearCooldown(player);
			NeptuneEvo.Accounts.AuthChallenge.Repository.ClearPlayerCooldown(player);
			AuthEmailSendCooldown.ClearForPlayer(player);
			Buy.ClearLastBuy(player);
			TraceCoinsExchange.ClearCooldown(player);
			CustomDamage.ClearPlayerRateLimits(value);
			PvPDamageValidator.ClearPlayerHits(value);
			GameUI.ClearPlayerCaches(value);
			Donate.ClearPlayerCaches(value);
			StarterPack.ClearPlayerCaches(value);
			NeptuneEvo.Chars.Events.ClearPlayerCaches(value);
			Shaxta.ClearPlayerCaches(value);
			NeptuneEvo.Jobs.ResourceGather.Repository.ClearPlayerCaches(value);
			PlayerSyncLocks.ClearPlayerRemote(value);
			AnimationsManager.ClearPlayerCaches(value);
			AnticheatClientReports.ClearPlayerCaches(value);
			NeptuneEvo.Events.AirDrop.Repository.ClearPlayerCaches(value);
			BuyController.ClearForPlayer(player);
			if (characterData != null)
			{
				ArmorSkinRemote.ClearForChar(characterData.UUID);
			}
			WeaponRepository.OnClearTimerWeaponUpdate(player);
			NeptuneEvo.Businesses.MarketPlace.Manager.UnSubscribe(player);
			CosmeticItemService.OnDisconnect(player);
			StationaryShieldService.OnDisconnect(player);
			MaterialCarryService.Clear(player);
			CraftToolService.TryFinishCargoLock(player, success: false);
			if (!isRestart)
			{
				if (TankRoyale.PlayersInLobbyMenu.Contains(player))
				{
					TankRoyale.PlayersInLobbyMenu.Remove(player);
				}
				Airsoft.OnPlayerDisconnected(player);
				if (Main.IsDebugEvents)
				{
					Main.ClearPlayerEventHistory(text2);
				}
				NeptuneEvo.Chars.Repository.OtherClose(player);
				NeptuneEvo.Chars.Repository.DropTaynikiItemsOnDisconnect(player);
				StreetRace.ClearData(player, 2);
				EventSys.OnPlayerDisconnected(player);
				Miner.OnPlayerDisconnected(player);
				Builder.ClearMinigame(player);
				NeptuneEvo.Voice.Voice.OnPlayerDisconnected(player);
				FractionCommands.ClearFollowOnDisconnect(player);
				NeptuneEvo.Inventory.Drop.Repository.OnPlayerDisconnected(player);
				NeptuneEvo.Inventory.Tent.Repository.Disconnect(player);
				NeptuneEvo.Core.Admin.RemoveQueue(player);
				NeptuneEvo.Houses.Rieltagency.Repository.OnClose(player);
				WeaponRepository.RemoveHands(player);
				NeptuneEvo.Events.HeliCrash.Repository.ClearBox(player);
				NeptuneEvo.World.War.Repository.OnPlayerDisconnect(player);
				NeptuneEvo.World.ActivityWar.Controller.OnPlayerDisconnected(player);
				NeptuneEvo.Businesses.VehicleMarket.Controller.OnPlayerDisconnected(player);
				NeptuneEvo.Core.Softcheck.Controller.OnPlayerDisconnected(player);
				NeptuneEvo.Businesses.Containers.Controller.OnDisconnected(player);
				SeatingArrangements.OnPlayerDisconnected(player);
				Hijacking.Event_OnPlayerDisconnected(player);
				GangHitman.OnPlayerDisconnect(player);
				WantedTrackingService.OnPlayerDisconnect(player);
				NeptuneEvo.Fractions.SupplyCombat.Repository.OnPlayerDisconnect(player);
				NeptuneEvo.ShopSupply.Repository.UnregisterViewer(player);
				OfflineMarkerManager.OnPlayerDisconnected(player);
				TrainSync.ClearForPlayer(player);
				NeptuneEvo.Minigames.Repository.OnPlayerDisconnected(player);
			}
			PropertyPickerHelper.ClearForPlayer(player.GetCharacterData()?.UUID ?? 0);
			AnimationsManager.StopAnimation(player);
			try
			{
				if (NeptuneEvo.Core.Commands.ActionLabels.TryGetValue(value, out (ExtTextLabel, ExtColShape) value2))
				{
					if (value2.Item1 != null && value2.Item1.Exists)
					{
						value2.Item1.Delete();
					}
					CustomColShape.DeleteColShape(value2.Item2);
					NeptuneEvo.Core.Commands.ActionLabels.Remove(value);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Event_OnPlayerDisconnected - ActionLabels.Delete() Exception: {arg}");
			}
			if (characterData != null)
			{
				player.DisconnectFraction();
				player.DisconnectOrganization();
				NeptuneEvo.PedSystem.Pet.Repository.UnLoad(player);
				if (sessionData2?.SelectData?.SelectedVeh != null)
				{
					VehicleLocalData vehicleLocalData = sessionData2.SelectData.SelectedVeh.GetVehicleLocalData();
					if (vehicleLocalData != null)
					{
						vehicleLocalData.BagInUse = false;
					}
					sessionData2.SelectData.SelectedVeh = null;
				}
				if (!isRestart)
				{
					if (sessionData2?.DicePlayingWith != null)
					{
						ExtPlayer dicePlayingWith = sessionData2.DicePlayingWith;
						SessionData sessionData3 = dicePlayingWith.GetSessionData();
						if (sessionData3 != null)
						{
							sessionData3.DicePlayingWith = null;
							sessionData3.DiceMoney = 0;
							Notify.Send(dicePlayingWith, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ChelVishelNoGame), 3000);
						}
						sessionData2.DicePlayingWith = null;
						sessionData2.DiceMoney = 0;
					}
					if (sessionData2?.DiceData?.Target != null)
					{
						ExtPlayer target = sessionData2.DiceData.Target;
						SessionData sessionData4 = target.GetSessionData();
						if (sessionData4 != null)
						{
							sessionData4.DiceData = new DiceData();
							if (sessionData4.PendingConfirmCallback == "ETERNAL_DICE" || sessionData4.PendingConfirmCallback == "DICE_PLAY")
							{
								PlayerOfferGate.CloseConfirmDialog(target);
							}
							Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ChelVishelNoGame), 3000);
						}
						sessionData2.DiceData = new DiceData();
						if (sessionData2.PendingConfirmCallback == "ETERNAL_DICE" || sessionData2.PendingConfirmCallback == "DICE_PLAY")
						{
							sessionData2.PendingConfirmCallback = null;
						}
					}
					foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
					{
						if (player2 == null || player2 == player)
						{
							continue;
						}
						SessionData sessionData5 = player2.GetSessionData();
						if (!(sessionData5?.DiceData?.Target != player))
						{
							sessionData5.DiceData = new DiceData();
							if (sessionData5.PendingConfirmCallback == "ETERNAL_DICE" || sessionData5.PendingConfirmCallback == "DICE_PLAY")
							{
								PlayerOfferGate.CloseConfirmDialog(player2);
							}
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ChelVishelNoGame), 3000);
						}
					}
					if (sessionData2 != null && (sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null))
					{
						ExtPlayer seller = sessionData2.SellItemData.Seller;
						ExtPlayer buyer = sessionData2.SellItemData.Buyer;
						if (seller == player && buyer != null)
						{
							SessionData sessionData6 = buyer.GetSessionData();
							if (sessionData6 != null)
							{
								sessionData6.SellItemData = new SellItemData();
								if (sessionData6.PendingConfirmCallback != null)
								{
									PlayerOfferGate.CloseConfirmDialog(buyer);
								}
								Notify.Send(buyer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DisconnectedSellClose), 3000);
							}
						}
						else if (buyer == player && seller != null)
						{
							SessionData sessionData7 = seller.GetSessionData();
							if (sessionData7 != null)
							{
								sessionData7.SellItemData = new SellItemData();
								if (sessionData7.PendingConfirmCallback != null)
								{
									PlayerOfferGate.CloseConfirmDialog(seller);
								}
								Notify.Send(seller, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DisconnectedSellClose), 3000);
							}
						}
						sessionData2.SellItemData = new SellItemData();
						sessionData2.PendingConfirmCallback = null;
					}
					foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
					{
						if (player3 == null || player3 == player)
						{
							continue;
						}
						SessionData sessionData8 = player3.GetSessionData();
						if (!(sessionData8?.SellItemData?.Seller != player))
						{
							sessionData8.SellItemData = new SellItemData();
							if (sessionData8.PendingConfirmCallback != null)
							{
								PlayerOfferGate.CloseConfirmDialog(player3);
							}
							Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DisconnectedSellClose), 3000);
						}
					}
					if (sessionData2 != null)
					{
						foreach (ExtPlayer item in Main.GetCharactersSnapshot())
						{
							if (!(item == null) && !(item == player))
							{
								SessionData sessionData9 = item.GetSessionData();
								if (!(sessionData9?.RequestData?.From != player))
								{
									sessionData9.RequestData.IsRequested = false;
									sessionData9.RequestData.From = null;
									sessionData9.RequestData.Request = null;
									sessionData9.RequestData.Time = DateTime.MinValue;
								}
							}
						}
					}
				}
				if (sessionData2?.AttachToVehicle != null)
				{
					VehicleLocalData vehicleLocalData2 = sessionData2.AttachToVehicle?.GetVehicleLocalData();
					if (vehicleLocalData2 != null)
					{
						vehicleLocalData2.AttachToPlayer = null;
					}
				}
				VehicleManager.WarpPlayerOutOfVehicle(player, withtimer: false);
				if (type != DisconnectionType.Kicked && !isRestart && sessionData2 != null)
				{
					CuffedData cuffedData2 = sessionData2.CuffedData;
					int uUID = player.GetUUID();
					if (flag)
					{
						DisconnectStatusManager.RemoveDisconnectStatus(uUID);
						int? cuffedByPlayerId = cuffedData2.CuffedByPlayerId;
						if (cuffedByPlayerId.HasValue)
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(cuffedByPlayerId.Value);
							if (playerByUUID != null)
							{
								string text3 = $"Игрок {text2} с UUID {uUID} покинул игру в наручниках и получил деморган.";
								NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 112, text3, ServerTime.NowMsk);
								Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок покинул игру в наручниках.", 3000);
							}
						}
					}
				}
				HouseManager.GetHouse(player)?.GaragePlayerExit(player);
				if (!isRestart)
				{
					foreach (string item2 in VehicleManager.GetVehiclesAirNumberToPlayer(player.GetCharacterData()?.UUID ?? 0))
					{
						ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, item2);
						if (vehicleToNumber != null)
						{
							VehicleStreaming.DeleteVehicle(vehicleToNumber);
						}
					}
				}
				if (!isRestart)
				{
					SafeMain.SafeCracker_Disconnect(player, type, reason);
					if (sessionData2 == null || sessionData2.SappeData != -1)
					{
						NeptuneEvo.Chars.Repository.Sappe_PlayerDisconnected(player);
					}
					if (sessionData2?.ItemsTrade != null)
					{
						if (sessionData2.ItemsTrade.Status == 3)
						{
							NeptuneEvo.Chars.Repository.DetachTradeUi(player);
						}
						else
						{
							NeptuneEvo.Chars.Repository.ItemsClose(player);
						}
					}
					if (sessionData2?.RentData != null)
					{
						VehicleLocalData vehicleLocalData3 = sessionData2.RentData.Vehicle?.GetVehicleLocalData();
						if (vehicleLocalData3 != null)
						{
							vehicleLocalData3.IsOwnerExit = true;
							vehicleLocalData3.RentCarDeleteTime = DateTime.Now.AddMinutes(10.0);
						}
					}
					NeptuneEvo.Players.Phone.Taxi.Orders.Repository.OnPlayerDisconnect(player);
					NeptuneEvo.Players.Phone.Taxi.Repository.OnPlayerDisconnect(player);
					NeptuneEvo.Players.Phone.Mechanic.Repository.OnPlayerDisconnect(player);
					Truckers.CancelOrder(player);
					CarRoom.timer_exitVehicle(player, quit: true);
					TankRoyale.PlayerExitFromTR(player, dc: true, restoremoney: true, checkwinner: true);
					NeptuneEvo.Chars.Repository.RouletteClose(player);
					NeptuneEvo.Chars.Repository.ChangeAutoNumberClear(player);
					LsNewsSystem.OnDisconnect(player);
					Army.onPlayerDisconnected(player, type, reason);
					Ems.onPlayerDisconnectedhandler(player, type, reason);
					DrivingSchool.onPlayerDisconnected(player, type, reason);
					NeptuneEvo.Events.AirDrop.Repository.onPlayerDisconnectedhandler(player);
					Selecting.onPlayerDisconnectedhandler(player);
					Police.onPlayerDisconnectedhandler(player, type, reason);
					CarDelivery.Event_PlayerDisconnected(player);
					HouseManager.Event_OnPlayerDisconnected(player, type, reason);
					MafiaGame.OnPlayerDisconnected(player);
					ReportSys.OnAdminDisconnected(player);
					Blackjack.Disconnect(player, type);
					Roulette.Disconnect(player, type);
					Horses.Disconnect(player, type);
					Spin.Disconnect(player, type);
					NeptuneEvo.Voice.Voice.PlayerQuit(player, reason);
					ElfQuestSystem.OnPlayerDisconnect(player);
					NeptuneEvo.Jobs.Postavka.Repository.OnPlayerDisconnected(player);
					if (num4 >= 1 && num4 <= 5)
					{
						Trigger.SendToAdmins(1, $"!{{#FFB833}}[A] {text2} отключился ({num4} lvl)", 0);
					}
					NeptuneEvo.Core.Commands.RPChat("sb", player, LangFunc.GetText(LangType.Ru, DataName.PlayerDisconnect), null, text2 + $" ({player.Value})");
				}
				NeptuneEvo.Core.GameLog.Disconnected(characterData.UUID, player.Value, type.ToString());
				if (Main.PlayerUUIDToPlayerId.ContainsKey(characterData.UUID))
				{
					Main.PlayerUUIDToPlayerId.TryRemove(characterData.UUID, out var _);
				}
				if (num3 > 0)
				{
					EconomyRamProjection.EndSession(characterData.UUID, num3, !isSave);
				}
			}
			if (sessionData2 != null && sessionData2.TimedUseAnimCancel != null)
			{
				Trigger.CancelTimedUseAnimation(player);
			}
			sessionData2?.TimersData?.StopAll();
			((ICollection<KeyValuePair<int, ExtPlayer>>)Main.PlayerIdToEntity).Remove(new KeyValuePair<int, ExtPlayer>(value, player));
			string[] allEntityData = NAPI.Data.GetAllEntityData(player);
			if (allEntityData != null)
			{
				string[] array = allEntityData;
				foreach (string text4 in array)
				{
					if (text4 != null)
					{
						player.ResetData(text4);
					}
				}
			}
			if (!isRestart && characterData != null && characterData.IsSpawned && !characterData.IsAlive)
			{
				NeptuneEvo.Chars.Repository.RemoveAllWeapons(player, ammo: true, styawki: true);
			}
			if (characterData != null && !isSave)
			{
				NeptuneEvo.Chars.Repository.UnloadCharacterInventory(characterData.UUID);
			}
			Log.Write($"{text2} disconnected from server. type={type} ({reason})");
			int uuid = characterData?.UUID ?? 0;
			if (isSave)
			{
				NeptuneEvo.Accounts.Email.Repository.VerificationDelete(player);
			}
			else
			{
				EconomyRamProjection.EndSession(uuid, num3);
				ClearUuidCaches(uuid, text, accountId);
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"Event_OnPlayerDisconnected Exception: {arg2}");
		}
		finally
		{
			if (disconnectPersistenceSnapshot == null)
			{
				goto IL_104a;
			}
			if (disconnectPersistenceSnapshot.Uuid <= 0)
			{
				AccountSaveSnapshot? account = disconnectPersistenceSnapshot.Account;
				if (account == null || account.AccountId <= 0)
				{
					goto IL_104a;
				}
			}
			try
			{
				EconomyRamProjection.EndSession(disconnectPersistenceSnapshot.Uuid, disconnectPersistenceSnapshot.EconomySessionId, releasePersistenceReservation: false);
				EnqueueSaveSnapshot(disconnectPersistenceSnapshot, num, saveGeneration);
				result = true;
				if (sessionData != null && sessionData.DisconnectSaveSessionId == num)
				{
					sessionData.DisconnectSaveSessionId = 0L;
					sessionData.DisconnectSaveAccountId = 0L;
				}
			}
			catch (Exception arg3)
			{
				Log.Write($"Disconnect snapshot admission failed uuid={disconnectPersistenceSnapshot.Uuid}: {arg3}", nLog.Type.Error);
			}
			goto end_IL_0fc1;
			IL_104a:
			if (!isSave && sessionData != null && sessionData.DisconnectSaveSessionId == num)
			{
				DurableDisconnectSave.ReleaseAccountSession(num);
				sessionData.DisconnectSaveSessionId = 0L;
				sessionData.DisconnectSaveAccountId = 0L;
			}
			end_IL_0fc1:;
		}
		return result;
	}

	private static void EnqueueSaveSnapshot(DisconnectPersistenceSnapshot durableData, long reservationSessionId, long saveGeneration)
	{
		int uuid = durableData.Uuid;
		if (uuid > 0)
		{
			string snapshotOperationId = Guid.NewGuid().ToString("N");
			DurableDisconnectSave.Enqueue(new DisconnectSaveSnapshot
			{
				OperationId = snapshotOperationId,
				Uuid = uuid,
				AccountId = (durableData.Account?.AccountId ?? 0),
				Login = durableData.Login,
				EconomySessionId = durableData.EconomySessionId,
				SaveGeneration = saveGeneration,
				ReservationSessionId = reservationSessionId,
				CaptureAsync = (CancellationToken ct) => DisconnectSaveJournal.CaptureAsync(snapshotOperationId, durableData, ct),
				SaveAsync = async (CancellationToken ct) =>
				{
					PlayerSaveResult saveResult = PlayerSaveResult.Failed;
					await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
					{
						ct.ThrowIfCancellationRequested();
						await BetEscrow.ReleaseByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						await Money.FlushMoneyHeldAsync(uuid);
						saveResult = await PlayerSaveCoordinator.RunAsync(uuid, saveGeneration, async (CancellationToken saveCt) =>
						{
							saveCt.ThrowIfCancellationRequested();
							await using ServerBD db = ServerDb.OpenMain();
							await DisconnectSaveJournal.PersistAsync(db, snapshotOperationId, durableData, saveCt).ConfigureAwait(continueOnCapturedContext: false);
						}, ct, 30000, null, null, 0).ConfigureAwait(continueOnCapturedContext: false);
						if (saveResult == PlayerSaveResult.Superseded)
						{
							saveResult = await DisconnectSaveJournal.ResolveSupersededAsync(MySQL.GetMainConnectionString(), snapshotOperationId, durableData, ct).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, 5000, ct);
					if (saveResult != PlayerSaveResult.Saved)
					{
						return saveResult;
					}
					PlayerSaveCoordinator.TryRetire(uuid, saveGeneration);
					EconomyRamProjection.EndSession(uuid, durableData.EconomySessionId);
					if (NeptuneEvo.Core.Admin.IsServerStoping)
					{
						return PlayerSaveResult.Saved;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (EconomyRamProjection.CaptureSession(uuid) <= 0 && !(Main.GetPlayerByUUID(uuid) != null))
						{
							NeptuneEvo.Chars.Repository.UnloadCharacterInventory(uuid);
							ClearUuidCaches(uuid, durableData.Login, durableData.Account?.AccountId ?? 0);
						}
					}, "EnqueueSaveSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Disconnect\\Repository.cs", 716).ConfigureAwait(continueOnCapturedContext: false);
					return saveResult;
				}
			});
			return;
		}
		string operationId = Guid.NewGuid().ToString("N");
		DurableDisconnectSave.Enqueue(new DisconnectSaveSnapshot
		{
			OperationId = operationId,
			Uuid = 0,
			AccountId = (durableData.Account?.AccountId ?? 0),
			Login = durableData.Login,
			EconomySessionId = durableData.EconomySessionId,
			ReservationSessionId = reservationSessionId,
			CaptureAsync = (CancellationToken ct) => DisconnectSaveJournal.CaptureAsync(operationId, durableData, ct),
			SaveAsync = async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					PlayerSaveResult result;
					await using (ServerBD db = ServerDb.OpenMain())
					{
						await DisconnectSaveJournal.PersistAsync(db, operationId, durableData, ct).ConfigureAwait(continueOnCapturedContext: false);
						EconomyRamProjection.EndSession(uuid, durableData.EconomySessionId);
						ClearUuidCaches(uuid, durableData.Login, durableData.Account?.AccountId ?? 0);
						result = PlayerSaveResult.Saved;
					}
					return result;
				}
				catch (SaveReplayConflict)
				{
					return PlayerSaveResult.Conflict;
				}
				catch (ArgumentException)
				{
					return PlayerSaveResult.Invalid;
				}
				catch (InvalidDataException)
				{
					return PlayerSaveResult.Invalid;
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					return PlayerSaveResult.Failed;
				}
			}
		});
	}
}
