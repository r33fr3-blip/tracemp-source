using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Call;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.Voice;
using NeptuneEvo.World.ActivityWar;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class FractionCommands : Script
{
	private static readonly nLog Log = new nLog("Fractions.FractionCommands");

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void onPlayerEnterVehicleHandler(ExtPlayer player, Vehicle vehicle, sbyte seatid)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData())
			{
				if (sessionData.CuffedData.Cuffed && player.VehicleSeat == 0)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
				}
				else if (sessionData.DeathData.InDeath)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantSitVehCritical), 3000);
				}
				else if (sessionData.Follower != null)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ReleaseBeforeSitveh), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerEnterVehicleHandler Exception: " + ex.ToString());
		}
	}

	public static void respawnFractionCars(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || fractionData.Id == 0 || fractionMemberData.Rank < fractionData.LeaderRank() - 1)
			{
				return;
			}
			lock (SharedSyncLocks.NextCarRespawnLock)
			{
				if (DateTime.Now < Main.NextCarRespawn[fractionData.Id] && characterData.AdminLVL < 6)
				{
					long num = Main.NextCarRespawn[fractionData.Id].Ticks - DateTime.Now.Ticks;
					if (num > 0)
					{
						DateTime dateTime = new DateTime(num);
						if (dateTime.Hour >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CanDoByTime1h, dateTime.Hour, dateTime.Minute, dateTime.Second), 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CanDoByTime, dateTime.Minute, dateTime.Second), 3000);
						}
					}
					return;
				}
			}
			List<ExtVehicle> list = (from v in NAPI.Pools.GetAllVehicles()
				select ExtVehicle.FromVehicle(v) into v
				where v != null && v.VehicleLocalData != null
				select (v) into v
				where v.VehicleLocalData.Access == VehicleAccess.Fraction && v.VehicleLocalData.Fraction == fractionData.Id
				where !Main.GetSharedData(v, "IS_POSTAVKA_VEHICLE", defaultValue: false)
				select v).ToList();
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			DateTime dateTime2 = DateTime.MaxValue;
			foreach (ExtVehicle item in list)
			{
				VehicleLocalData vehicleLocalData = item.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					continue;
				}
				if (VehicleManager.HasLiveOccupants(item))
				{
					num3++;
				}
				else if (DateTime.Now < vehicleLocalData.ExitTime)
				{
					num4++;
					if (vehicleLocalData.ExitTime < dateTime2)
					{
						dateTime2 = vehicleLocalData.ExitTime;
					}
				}
				else if (Admin.RespawnFractionCar(item))
				{
					num2++;
				}
			}
			num2 += Configs.SpawnMissingFractionCars(fractionData.Id);
			if (num2 <= 0)
			{
				if (num3 > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarUsed), 3000);
				}
				else if (num4 > 0 && dateTime2 != DateTime.MaxValue)
				{
					long num5 = dateTime2.Ticks - DateTime.Now.Ticks;
					if (num5 > 0)
					{
						DateTime dateTime3 = new DateTime(num5);
						if (dateTime3.Hour >= 1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CanDoByTime1h, dateTime3.Hour, dateTime3.Minute, dateTime3.Second), 3000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CanDoByTime, dateTime3.Minute, dateTime3.Second), 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantOtognat), 3000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarCantOtognat), 3000);
				}
			}
			else
			{
				GameLog.FracLog(fractionData.Id, characterData.UUID, -1, player.Name, "-1", "respawnCars");
				lock (SharedSyncLocks.NextCarRespawnLock)
				{
					Main.NextCarRespawn[fractionData.Id] = DateTime.Now.AddMinutes(30.0);
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RespawnFractionVehs), 3000);
				if (fractionData.IsLeader(fractionMemberData.Rank))
				{
					Manager.sendFractionMessage(fractionData.Id, "!{#FF8C00}[F] " + LangFunc.GetText(LangType.Ru, DataName.WhoRespawnFractionVehs, player.Name, player.Value), inChat: true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("respawnFractionCars Exception: " + ex.ToString());
		}
	}

	public static void playerPressCuffBut(ExtPlayer player)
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
			if (NeptuneEvo.Events.HummerWars.Repository.IsInVzhZone(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В зоне ВЗХ запрещены: наручники, стяжки, мешки.", 3000);
				return;
			}
			int fractionId = player.GetFractionId();
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				return;
			}
			ExtPlayer target = Main.GetNearestPlayer(player, 2);
			if (target == null)
			{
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
			if (NeptuneEvo.Fractions.SupplyCombat.Repository.BlocksCuff(player, target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя использовать наручники/стяжки на участниках поставки в пассивном режиме", 3000);
				return;
			}
			if (NeptuneEvo.World.ActivityWar.Manager.IsCapturing(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя надеть наручники/стяжки на игрока, который захватывает точку", 3000);
				return;
			}
			if (Main.IHaveDemorgan(player, withsmg: true) || Main.IHaveDemorgan(target, withsmg: true) || player.IsInVehicle || target.IsInVehicle || sessionData.InAirsoftLobby >= 0)
			{
				return;
			}
			if (NAPI.Player.IsPlayerInAnyVehicle(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouInCar), 3000);
				return;
			}
			if (NAPI.Player.IsPlayerInAnyVehicle(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerInCar), 3000);
				return;
			}
			if (sessionData2.IsCasinoGame != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantCuffWhenCasino, sessionData2.IsCasinoGame), 3000);
				return;
			}
			if (sessionData.DeathData.InDeath)
			{
				return;
			}
			if (sessionData.Follower != null || sessionData.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUseOnThisPlayer), 3000);
				return;
			}
			if (sessionData2.Following != null || sessionData2.Follower != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantUseOnThisPlayerWhenCuffed), 3000);
				return;
			}
			if (characterData2.ArrestTime >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже в тюрьме", 3000);
				return;
			}
			if (sessionData.KilledData.Time != DateTime.MinValue && sessionData.KilledData.Time.AddSeconds(3.0) > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя надевать наручники сразу после получения урона.", 3000);
				return;
			}
			if (sessionData2.CuffedData.Cuffed && sessionData.InArrestArea != -1 && characterData2.WantedLVL != null && player.IsFractionAccess(RankToAccess.Arrest) && sessionData.WorkData.OnDuty)
			{
				arrestTarget(player, target);
				return;
			}
			string msg = "";
			string msg2 = "";
			string text = "";
			string text2 = "";
			string message = "";
			string text3 = "";
			string sound = "";
			CuffedData cuffedData = sessionData2.CuffedData;
			if (characterData.AdminLVL != 0 || Manager.FractionTypes[fractionId] == FractionsType.Gov || Manager.FractionTypes[fractionId] == FractionsType.Nongov)
			{
				if (!cuffedData.Cuffed && characterData.AdminLVL == 0 && FractionCraftService.IsMajesticFraction(fractionId))
				{
					ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Handcuffs);
					if (itemStruct?.Item != null && itemStruct.Item.Count >= 1 && !itemStruct.Item.Locked)
					{
						ItemsTrade? itemsTrade = sessionData.ItemsTrade;
						if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemStruct.Item.SqlId))
						{
							goto IL_04be;
						}
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет металлических наручников", 3000);
					return;
				}
				goto IL_04be;
			}
			if (cuffedData.CuffedByCop)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromCuffs), 3000);
				return;
			}
			if (!sessionData2.HandsUp && !cuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerMustHandsUp), 3000);
				return;
			}
			ItemStruct cuffs = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Cuffs);
			int valueOrDefault = (cuffs?.Item?.Count).GetValueOrDefault();
			if (!cuffedData.Cuffed && valueOrDefault == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCuffs), 3000);
				return;
			}
			if (!cuffedData.Cuffed && cuffs != null && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, cuffs.Location, cuffs.Index).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerPressCuffBut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 317) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			sound = "polic/zips";
			msg = LangFunc.GetText(LangType.Ru, DataName.YouCuffed, target.Value);
			msg2 = LangFunc.GetText(LangType.Ru, DataName.PlayerCuffsYou, player.Value);
			message = "связал" + (characterData.Gender ? "" : "а") + " игрока {name}";
			text = LangFunc.GetText(LangType.Ru, DataName.YouUncuffPlayer, target.Value);
			text2 = LangFunc.GetText(LangType.Ru, DataName.SomeoneUncuffsYou, player.Value);
			text3 = "развязал" + (characterData.Gender ? "" : "а") + " игрока {name}";
			goto IL_08ae;
			IL_08ae:
			if (!cuffedData.Cuffed)
			{
				bool num = sessionData2.IsSafeZone || sessionData2.InsideSafeZone > 0;
				bool flag = target.CurrentWeapon != WeaponHash.Unarmed;
				bool flag2 = sessionData2.TaserStunUntilMsk > ServerTime.NowMsk;
				if ((!num & flag) && !flag2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantCuffTargetHasWeaponNeedTaser), 3000);
					return;
				}
				ItemId itemId = NeptuneEvo.Chars.Repository.GetItemData(target, "accessories", 8).ItemId;
				if ((itemId == ItemId.BagWithMoney || itemId == ItemId.BagWithDrill) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.ItemsDropToIndexAsync(target, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerPressCuffBut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 343) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				cuffedData.Cuffed = true;
				cuffedData.CuffedByPlayerId = characterData.UUID;
				NeptuneEvo.Players.Phone.Call.Repository.OnPut(target);
				sessionData2.IsHicjacking = false;
				ClientEvents.dial(target, "close");
				ClientEvents.fullblockMove(target, false);
				ClientEvents.freeze(target, false);
				Animations.AnimationStop(target);
				ApplyCuffPresentation(target);
				Sounds.PlaySelfAndNearby(player, sound, new SoundData());
				if (fractionId == 6 || Configs.IsFractionPolic(fractionId) || fractionId == 14 || fractionId == 17)
				{
					cuffedData.CuffedByCop = true;
				}
				else
				{
					cuffedData.CuffedByMafia = true;
				}
				WorkManager.ForceStopActiveMinigames(target);
				NeptuneEvo.Chars.Repository.ItemsClose(target, Event: true);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, msg, 3000);
				Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, msg2, 3000);
				Commands.RPChat("sme", player, message, target);
				VoiceSession.HardResyncProximity(target);
				if (player != target && sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Progress.Repository.Branch(fractionId) == "police")
				{
					NeptuneEvo.Fractions.Progress.Repository.Record(player, "cuff_criminal", 1, $"cuff:{characterData2.UUID}");
				}
			}
			else
			{
				unCuffPlayer(target);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 3000);
				Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, text2, 3000);
				cuffedData.CuffedByCop = false;
				cuffedData.CuffedByMafia = false;
				cuffedData.CuffedByPlayerId = null;
				Commands.RPChat("sme", player, text3, target);
			}
			return;
			IL_04be:
			if (cuffedData.CuffedByMafia)
			{
				text = LangFunc.GetText(LangType.Ru, DataName.YouUncuffPlayer, target.Value);
				text2 = LangFunc.GetText(LangType.Ru, DataName.SomeoneUncuffsYou, player.Value);
				text3 = "развязал" + (characterData.Gender ? "" : "а") + " игрока {name}";
			}
			else
			{
				msg = LangFunc.GetText(LangType.Ru, DataName.NaruchnikiTiOdel, target.Value);
				msg2 = LangFunc.GetText(LangType.Ru, DataName.NaruchnikiNaVasOdel, player.Value);
				message = "надел" + (characterData.Gender ? "" : "а") + " наручники на игрока {name}";
				text = LangFunc.GetText(LangType.Ru, DataName.ViSnyaliNaruchniki, target.Value);
				text2 = LangFunc.GetText(LangType.Ru, DataName.OnSnyalNaruchniki, player.Value);
				text3 = "снял" + (characterData.Gender ? "" : "а") + " наручники с игрока {name}";
				sound = "polic/cuffs";
			}
			goto IL_08ae;
		}
		catch (Exception ex)
		{
			Log.Write("playerPressCuffBut Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDeathHandler(ExtPlayer player, ExtPlayer? entityKiller, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (sessionData.CuffedData.Cuffed)
			{
				unCuffPlayer(player);
				sessionData.CuffedData.CuffedByCop = false;
				sessionData.CuffedData.CuffedByMafia = false;
				sessionData.CuffedData.CuffedByPlayerId = null;
			}
			if (sessionData.Follower != null)
			{
				ExtPlayer follower = sessionData.Follower;
				if (!follower.IsCharacterData())
				{
					return;
				}
				unFollow(player, follower);
			}
			if (sessionData.Following != null)
			{
				ExtPlayer following = sessionData.Following;
				if (!following.IsCharacterData())
				{
					return;
				}
				unFollow(following, player);
			}
			if (sessionData.HeadPocket)
			{
				ClothesComponents.ClearAccessory(player, 1);
				ClothesComponents.SetSpecialClothes(player, 1, 0, 0);
				ClothesComponents.UpdateClothes(player);
				ClientEvents.setPocketEnabled(player, false);
				sessionData.HeadPocket = false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex.ToString());
		}
	}

	[Command("openstock")]
	public static void CMD_OpenFractionStock(ExtPlayer player)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.OpenStock))
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && fractionData.Id >= 1 && player.IsFractionAccess(RankToAccess.OpenStock))
			{
				if (fractionData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже открыт", 3000);
					return;
				}
				GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "openStock");
				fractionData.IsOpenStock = true;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы открыли склад фракции", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.OpenStock, "Открыл склад");
				Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) открыл склад.", inChat: true);
				ClientEvents.client_frac_main_isStock(player, true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_OpenFractionStock Exception: " + ex.ToString());
		}
	}

	[Command("fopenstock")]
	public static void CMD_fopenstock(ExtPlayer player)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OpenStock))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				if (organizationData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже открыт", 3000);
					return;
				}
				organizationData.IsOpenStock = true;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы открыли склад семьи", 3000);
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.OpenStock, "Открыл склад");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fopenstock Exception: " + ex.ToString());
		}
	}

	[Command("closestock")]
	public static void CMD_CloseFractionStock(ExtPlayer player)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.OpenStock))
			{
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null)
			{
				if (!fractionData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже закрыт", 3000);
					return;
				}
				GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "closeStock");
				fractionData.IsOpenStock = false;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы закрыли склад фракции", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.CloseStock, "Закрыл склад");
				Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) закрыл склад.", inChat: true);
				ClientEvents.client_frac_main_isStock(player, false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CloseFractionStock Exception: " + ex.ToString());
		}
	}

	[Command("fclosestock")]
	public static void CMD_fclosestock(ExtPlayer player)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OpenStock))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				if (!organizationData.IsOpenStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад уже закрыт", 3000);
					return;
				}
				organizationData.IsOpenStock = false;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы закрыли склад семьи", 3000);
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.CloseStock, "Закрыл склад");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fclosestock Exception: " + ex.ToString());
		}
	}

	[Command("opengs")]
	public static void CMD_opengs(ExtPlayer player)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && (fractionData.Id == 6 || fractionData.Id == 7 || fractionData.Id == 9 || fractionData.Id == 14 || fractionData.Id == 18) && player.IsFractionAccess(RankToAccess.OpenGunStock))
			{
				if (fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Cклад №2 уже открыт", 3000);
					return;
				}
				GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "openGunStock");
				fractionData.IsOpenGunStock = true;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы открыли склад №2", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.OpenStock, "Открыл склад №2");
				Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) открыл склад №2.", inChat: true);
				ClientEvents.client_frac_main_isGunStock(player, true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_opengs Exception: " + ex.ToString());
		}
	}

	[Command("closegs")]
	public static void CMD_closegs(ExtPlayer player)
	{
		try
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null && (fractionData.Id == 6 || fractionData.Id == 7 || fractionData.Id == 9 || fractionData.Id == 14 || fractionData.Id == 18) && player.IsFractionAccess(RankToAccess.OpenGunStock))
			{
				if (!fractionData.IsOpenGunStock)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад №2 уже закрыт", 3000);
					return;
				}
				GameLog.FracLog(fractionData.Id, player.GetUUID(), -1, player.Name, "-1", "closeStock");
				fractionData.IsOpenGunStock = false;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы закрыли склад №2", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.CloseStock, "Закрыл склад №2");
				Manager.sendFractionMessage(fractionData.Id, "!{#ADFF2F}[F] " + $"{player.Name} ({player.Value}) закрыл склад №2.", inChat: true);
				ClientEvents.client_frac_main_isGunStock(player, false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_closegs Exception: " + ex.ToString());
		}
	}

	public static void SetFracRankOffline(ExtPlayer player, int uuid, int rank)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (rank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя установить отрицательный или нулевой ранг", 3000);
				return;
			}
			FractionMemberData memberFractionData = player.GetFractionMemberData();
			if (memberFractionData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
			if (fractionData == null)
			{
				return;
			}
			FractionMemberData targetMemberFractionData = Manager.GetFractionMemberData(uuid, memberFractionData.Id);
			if (targetMemberFractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока не найдено в Вашей семье", 3000);
				return;
			}
			if (targetMemberFractionData.Rank >= memberFractionData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете изменить ранг игроку, у которого ранг выше, чем ваш собственный..", 8000);
				return;
			}
			if (rank >= memberFractionData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете установить такой ранг", 3000);
				return;
			}
			if (!fractionData.Ranks.ContainsKey(rank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
				return;
			}
			if (rank > 6 && Manager.RequiresMilitaryTicketForPromotion(memberFractionData.Id))
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						string text = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
							where c.Uuid == uuid
							select c.Licenses);
						if (text == null)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для получения ранга выше 6 необходим военный билет", 3000);
							}, "SetFracRankOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 680);
							return;
						}
						List<bool> list = CharacterJsonCodec.DeserializeLicenses(text);
						if (list.Count <= 9 || !list[9])
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для получения ранга выше 6 необходим военный билет", 3000);
							}, "SetFracRankOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 673);
							return;
						}
						if (targetMemberFractionData.Rank > rank)
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Понизил оффлайн {targetMemberFractionData.Name} ({memberFractionData.UUID}) в должности ({targetMemberFractionData.Rank} -> {rank})");
						}
						else
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Повысил оффлайн {targetMemberFractionData.Name} ({memberFractionData.UUID}) в должности ({targetMemberFractionData.Rank} -> {rank})");
						}
						NeptuneEvo.Fractions.Player.Repository.SetRank(fractionData.Id, uuid, rank);
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили ранг игрока игрока " + targetMemberFractionData.Name + " на " + fractionData.Ranks[rank].Name, 6000);
						}, "SetFracRankOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 690);
					}
					catch (Exception ex2)
					{
						Log.Write("SetFracRankOffline DB Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetFracRankOffline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 655) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			if (targetMemberFractionData.Rank > rank)
			{
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Понизил оффлайн {targetMemberFractionData.Name} ({memberFractionData.UUID}) в должности ({targetMemberFractionData.Rank} -> {rank})");
			}
			else
			{
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Повысил оффлайн {targetMemberFractionData.Name} ({memberFractionData.UUID}) в должности ({targetMemberFractionData.Rank} -> {rank})");
			}
			NeptuneEvo.Fractions.Player.Repository.SetRank(fractionData.Id, uuid, rank);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили ранг игрока игрока " + targetMemberFractionData.Name + " на " + fractionData.Ranks[rank].Name, 6000);
		}
		catch (Exception ex)
		{
			Log.Write("SetFracRankOffline Exception: " + ex.ToString());
		}
	}

	public static void SetFracRank(ExtPlayer player, ExtPlayer target, int newRank)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (newRank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя установить отрицательный или нулевой ранг", 3000);
			}
			else
			{
				if (player == target)
				{
					return;
				}
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					return;
				}
				FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData == null)
				{
					return;
				}
				FractionMemberData fractionMemberData2 = target.GetFractionMemberData();
				if (fractionMemberData2 == null || fractionMemberData.Id != fractionMemberData2.Id)
				{
					return;
				}
				if (newRank >= fractionMemberData.Rank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUpToRank), 3000);
					return;
				}
				if (fractionMemberData2.Rank >= fractionMemberData.Rank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете повысить этого игрока", 3000);
					return;
				}
				if (!fractionData.Ranks.ContainsKey(newRank))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
					return;
				}
				if (newRank > 6 && !target.HasMilitaryTicket() && Manager.RequiresMilitaryTicketForPromotion(fractionMemberData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для получения ранга выше 6 необходим военный билет", 3000);
					return;
				}
				if (fractionMemberData2.Rank > newRank)
				{
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Понизил {target.Name} ({fractionMemberData2.UUID}) в должности ({fractionMemberData2.Rank} -> {newRank})");
				}
				else
				{
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Повысил {target.Name} ({fractionMemberData2.UUID}) в должности ({fractionMemberData2.Rank} -> {newRank})");
				}
				NeptuneEvo.Fractions.Player.Repository.SetRank(fractionData.Id, target.GetUUID(), newRank);
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Теперь вы " + Manager.GetFractionRankName(fractionMemberData.Id, newRank) + " во фракции", 6000);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили ранг игрока " + target.Name + " на " + Manager.GetFractionRankName(fractionMemberData.Id, newRank), 6000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetFracRank Exception: " + ex.ToString());
		}
	}

	[Command("givemilitaryticket", Alias = "givemil")]
	public static void CMD_GiveMilitaryTicket(ExtPlayer player, int id)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите во фракции", 3000);
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите во фракции", 3000);
				return;
			}
			bool flag = player.IsFractionAccess(RankToAccess.GiveMilitaryTicket, notify: false);
			bool flag2 = fractionMemberData.Id == 14 && fractionData.IsLeader(fractionMemberData.Rank);
			if (!flag && !flag2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет доступа к выдаче военного билета", 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка загрузки данных игрока", 3000);
				return;
			}
			if (characterData.Licenses == null)
			{
				characterData.Licenses = new List<bool>();
			}
			while (characterData.Licenses.Count < 10)
			{
				characterData.Licenses.Add(item: false);
			}
			if (characterData.Licenses[9])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока уже есть военный билет", 3000);
				return;
			}
			characterData.Licenses[9] = true;
			FractionMemberData fractionMemberData2 = playerByID.GetFractionMemberData();
			if (fractionMemberData2 != null)
			{
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Выдал военный билет {playerByID.Name} ({fractionMemberData2.UUID})");
			}
			else
			{
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Выдал военный билет {playerByID.Name} ({characterData.UUID})");
			}
			NeptuneEvo.Character.Save.Repository.SaveLicenses(playerByID);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выдали военный билет игроку " + playerByID.Name, 6000);
			Notify.Send(playerByID, NotifyType.Success, NotifyPosition.BottomCenter, "Вам выдан военный билет", 6000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GiveMilitaryTicket Exception: " + ex.ToString());
		}
	}

	public static void InviteToFraction(ExtPlayer sender, ExtPlayer target)
	{
		try
		{
			if (!sender.IsFractionAccess(RankToAccess.Invite))
			{
				return;
			}
			FractionMemberData fractionMemberData = sender.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите во фракции", 3000);
				return;
			}
			if (Manager.GetFractionData(fractionMemberData.Id) == null)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите во фракции", 3000);
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionsType value;
			if (sender.Position.DistanceTo(target.Position) > 3f)
			{
				Notify.Send(sender, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко от Вас", 3000);
			}
			else if (target.IsFractionMemberData())
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже состоит в организации", 3000);
			}
			else if (characterData.LVL < 3 && (!Manager.FractionTypes.TryGetValue(fractionMemberData.Id, out value) || value != FractionsType.Gangs))
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Необходим как минимум 3 уровень для приглашения игрока во фракцию", 3000);
			}
			else if (characterData.Warns > 0)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно принять этого игрока", 3000);
			}
			else if (Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov && !characterData.Licenses[7])
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет мед.карты", 3000);
			}
			else if (NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.IsGovFraction(fractionMemberData.Id))
			{
				int targetUuid = characterData.UUID;
				int senderId = sender.Value;
				int senderGen = sender.SessionData?.SessionGeneration ?? 0;
				int targetId = target.Value;
				int targetGen = sessionData.SessionGeneration;
				int fracId = fractionMemberData.Id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.HasActiveAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(senderId, senderGen, requireGeneration: true, out ExtPlayer player))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока активная судимость, вступление в гос. структуры запрещено", 5000);
							}
						}, "InviteToFraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 925).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(senderId, senderGen, requireGeneration: true, out ExtPlayer player) && Trigger.TryResolvePlayer(targetId, targetGen, requireGeneration: true, out ExtPlayer player2))
							{
								SessionData sessionData2 = player2.GetSessionData();
								if (sessionData2 != null)
								{
									InviteToFractionAfterCriminalCheck(player, player2, sessionData2, fracId);
								}
							}
						}, "InviteToFraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 934).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, senderId, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "InviteToFraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 921) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				InviteToFractionAfterCriminalCheck(sender, target, sessionData, fractionMemberData.Id);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InviteToFraction Exception: " + ex.ToString());
		}
	}

	private static void InviteToFractionAfterCriminalCheck(ExtPlayer sender, ExtPlayer target, SessionData targetSessionData, int fractionId)
	{
		if (NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.IsBlacklisted(fractionId, target.GetCharacterData()?.UUID ?? 0))
		{
			Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок в чёрном списке фракции", 3000);
			return;
		}
		if (PlayerOfferGate.IsBusy(targetSessionData))
		{
			PlayerOfferGate.NotifyOfferBusy(sender);
			return;
		}
		targetSessionData.InviteData.Fraction = fractionId;
		targetSessionData.InviteData.Sender = sender;
		if (!Trigger.OpenConfirmDialog(target, "INVITED_FRAC", sender.Name + " пригласил Вас в " + (Manager.GetName(fractionId) ?? $"Frac#{fractionId}")))
		{
			targetSessionData.InviteData = new InviteData();
			PlayerOfferGate.NotifyOfferBusy(sender);
		}
		else
		{
			Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, "Вы пригласили во фракцию " + target.Name, 3000);
		}
	}

	public static void UnInviteFromFraction(ExtPlayer sender, ExtPlayer target, bool mayor = false)
	{
		try
		{
			if (!sender.IsFractionAccess(RankToAccess.UnInvite))
			{
				return;
			}
			FractionMemberData fractionMemberData = sender.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData2 = target.GetFractionMemberData();
			if (fractionMemberData2 != null && fractionMemberData.Id == fractionMemberData2.Id)
			{
				if (fractionMemberData.Rank <= fractionMemberData2.Rank)
				{
					Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выгнать этого игрока", 3000);
					return;
				}
				NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fractionMemberData.Id, target.GetUUID(), isBdDell: true, target);
				Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из фракций " + fractionData.Name, 3000);
				Notify.Send(sender, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выгнали из фракций " + target.Name, 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(sender, FractionLogsType.UnInvite, $"Выгнал {target.Name} ({target.GetUUID()})");
			}
		}
		catch (Exception ex)
		{
			Log.Write("UnInviteFromFraction Exception: " + ex.ToString());
		}
	}

	public static void ticketToTarget(ExtPlayer player, ExtPlayer target, int sum, string reason)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Ticket))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			if (target == null || !target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (UpdateData.GetPlayerDimension(player) != UpdateData.GetPlayerDimension(target))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (fractionMemberData.Id == 6 && !SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.Court))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться в здании суда", 3000);
				return;
			}
			if (sum <= 0 || sum > EconomyConfig.TicketLimit)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Ограничение по штрафу {EconomyConfig.TicketLimit}", 3000);
				return;
			}
			if (reason.Length > 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слишком большая причина", 3000);
				return;
			}
			if (characterData.Money < sum && Bank.GetBalance(characterData.Bank) < sum)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
				return;
			}
			if (PlayerOfferGate.IsBusy(sessionData2))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			TicketsData ticketsData = sessionData2.TicketsData;
			ticketsData.Price = sum;
			ticketsData.Target = player;
			ticketsData.Reason = reason;
			ticketsData.IssuedAtTicks = ServerTime.NowMsk.Ticks;
			if (!Trigger.OpenConfirmDialog(target, "TICKET", $"{player.Name} выписал Вам штраф в размере {sum}$ за {reason}. Оплатить?"))
			{
				sessionData2.TicketsData = new TicketsData();
				PlayerOfferGate.NotifyOfferBusy(player);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выписали штраф для {target.Name} в размере {sum}$ за {reason}", 3000);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Ticket, $"Выписал штраф {target.Name} ({characterData.UUID})");
			}
		}
		catch (Exception ex)
		{
			Log.Write("ticketToTarget Exception: " + ex.ToString());
		}
	}

	public static async Task ticketConfirm(ExtPlayer target, bool confirm)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(target, async (ExtPlayer live, CancellationToken ct) =>
			{
				await ticketConfirm(live, confirm);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ticketConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1108) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData targetCharacterData = target.GetCharacterData();
			if (targetCharacterData == null)
			{
				return;
			}
			TicketsData ticketsData = sessionData.TicketsData;
			ExtPlayer player = ticketsData.Target;
			int sum = ticketsData.Price;
			string reason = ticketsData.Reason ?? "";
			long issuedAtTicks = ticketsData.IssuedAtTicks;
			sessionData.TicketsData = new TicketsData();
			if (player == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (confirm)
			{
				if (UpdateData.CanIChange(target, sum, errortext: true) != byte.MaxValue)
				{
					return;
				}
				string operationKey = $"fraction:ticket:{targetCharacterData.UUID}:{issuedAtTicks}:{sum}";
				if (await EconomyMoneyDebit.TryDebitCharacterAsync(target, operationKey, "fraction", "ticket_fine_pay", sum, "ticketFinePay"))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						CharacterData characterData = target.GetCharacterData();
						CharacterData characterData2 = player.GetCharacterData();
						if (characterData != null && characterData2 != null)
						{
							CompleteTicketPayment(target, player, characterData, characterData2, sum, reason, issuedAtTicks);
						}
					}, "ticketConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1141);
				}
				else
				{
					int bankId = targetCharacterData.Bank;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						bool ok = await BankTransferStore.TryDebitAsync(bankId, sum, target).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ok)
							{
								Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
							}
							else
							{
								CharacterData characterData = target.GetCharacterData();
								CharacterData characterData2 = player.GetCharacterData();
								if (characterData != null && characterData2 != null)
								{
									CompleteTicketPayment(target, player, characterData, characterData2, sum, reason, issuedAtTicks);
								}
							}
						}, "ticketConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1155).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ticketConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1152) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
			else
			{
				EventSys.SendCoolMsg(target, "Штраф", "Отказ!", $"Вы отказались платить штраф в размере {sum}$ за {reason}", "", 7000);
				EventSys.SendCoolMsg(player, "Штраф", "Отказ!", $"{target.GetName()} отказался платить штраф в размере {sum}$ за {reason}", "", 7000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ticketConfirm Exception: " + ex.ToString());
		}
	}

	private static void CompleteTicketPayment(ExtPlayer target, ExtPlayer player, CharacterData targetCharacterData, CharacterData characterData, int sum, string reason, long issuedAtTicks)
	{
		FractionData fractionData = Manager.GetFractionData(6);
		long num = Convert.ToInt64((double)sum * 0.6);
		long num2 = Convert.ToInt64((double)sum * 0.4);
		if (fractionData != null)
		{
			lock (Manager.GetStockLock(fractionData.Id))
			{
				fractionData.Money += num;
			}
		}
		if (num2 > 0)
		{
			EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("fraction", "ticket_fine", characterData.UUID, targetCharacterData.UUID, $"p{sum}:a{num2}:i{issuedAtTicks}"), "fraction", "ticket_fine", characterData.UUID, num2, "ticketFine");
		}
		GameLog.Money($"player({targetCharacterData.UUID})", "frac(6)", num, "ticketFine");
		GameLog.Money($"player({targetCharacterData.UUID})", $"player({characterData.UUID})", num2, "ticketFine");
		string officerName = player.GetName();
		int officerUuid = characterData.UUID;
		string targetName = target.GetName();
		int targetUuid = targetCharacterData.UUID;
		string ticketReason = reason;
		string formattedSum = Wallet.Format(sum);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(6, officerName, officerUuid, 0, FractionLogsType.TakeMoney, $"Штраф ${formattedSum}: {targetName} ({targetUuid}). {ticketReason}");
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CompleteTicketPayment", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1215) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		EventSys.SendCoolMsg(target, "Штраф", "Успешная оплата", $"Вы оплатили штраф в размере {sum}$ за {reason}", "", 7000);
		EventSys.SendCoolMsg(player, "Штраф", "Успешная оплата", $"{targetName} оплатил штраф в размере {sum}$ за {reason}", "", 7000);
		Commands.RPChat("sme", player, " выписал штраф для {name}", target);
		Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + $"{officerName} оштрафовал {targetName} на {sum}$. Причина: {reason}", inChat: true);
		Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + $"{officerName} оштрафовал {targetName} на {sum}$ Причина: {reason}", inChat: true);
		GameLog.Ticket(characterData.UUID, targetCharacterData.UUID, sum, reason, officerName, targetName);
		if (player.GetUUID() == characterData.UUID)
		{
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "give_fine", 1, $"ticket:{targetCharacterData.UUID}:{issuedAtTicks}");
		}
	}

	public static void arrestTarget(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.ArrestTime != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже в тюрьме", 3000);
			}
			else
			{
				if (!player.IsFractionAccess(RankToAccess.Arrest))
				{
					return;
				}
				if (player == target)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно применить на себе", 3000);
				}
				else if (player.Position.DistanceTo(target.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Человек слишком далеко", 3000);
				}
				else if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны начать рабочий день", 3000);
				}
				else if (sessionData.InArrestArea == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть возле камеры", 3000);
				}
				else if (characterData.WantedLVL == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в розыске", 3000);
				}
				else if (!sessionData2.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
				}
				else if (!Admin.RejectPendingPunishment(player, characterData.UUID))
				{
					if (sessionData2.Following != null)
					{
						unFollow(sessionData2.Following, target);
					}
					unCuffPlayer(target);
					sessionData2.CuffedData.CuffedByCop = false;
					sessionData2.CuffedData.CuffedByMafia = false;
					sessionData2.CuffedData.CuffedByPlayerId = null;
					characterData.ArrestType = (sbyte)sessionData.InArrestArea;
					if (characterData.ArrestType == 1)
					{
						Commands.RPChat("sme", player, " поместил {name} в КПЗ - (Sheriff Department | Сэнди-Шорс)", target);
						Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Sheriff Department | Сэнди-Шорс)", inChat: true);
						Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Sheriff Department | Сэнди-Шорс)", inChat: true);
						Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Sheriff Department | Сэнди-Шорс)", inChat: true);
						Manager.sendFractionMessage(6, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Sheriff Department | Сэнди-Шорс)", inChat: true);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Arrest, $"Посадил в КПЗ {target.Name} ({characterData.UUID}) - (Sheriff Department | Сэнди-Шорс)");
					}
					if (characterData.ArrestType == 0)
					{
						Commands.RPChat("sme", player, " поместил {name} в КПЗ - (Police Department)", target);
						Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Police Department)", inChat: true);
						Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Police Department)", inChat: true);
						Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Police Department)", inChat: true);
						Manager.sendFractionMessage(6, "!{#FF8C00}[F] " + player.Name + " посадил в КПЗ " + target.Name + " (" + characterData.WantedLVL.Reason + ") - (Police Department)", inChat: true);
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Arrest, $"Посадил в КПЗ {target.Name} ({characterData.UUID}) - (Police Department)");
					}
					target.Eval("mp.game.audio.playSoundFrontend(-1, \"Mission_Pass_Notify\", \"DLC_HEISTS_GENERAL_FRONTEND_SOUNDS\", true);");
					AdminVanish.ForceExitIfVanish(target);
					characterData.ArrestTime = NeptuneEvo.Premium.Repository.ApplyPunishmentReduction(target, ((characterData.WantedLVL.Level >= 5) ? 3600 : (characterData.WantedLVL.Level * 10 * 60)) / 4);
					if (characterData.ArrestTime > 3600)
					{
						characterData.ArrestTime = 3600;
					}
					int num = Convert.ToInt32(characterData.ArrestTime / 60);
					EventSys.SendCoolMsg(target, "WASTED", "Арест", $"Игрок ({player.Value}) посадил Вас на {num} минут", "", 15000);
					EventSys.SendCoolMsg(player, "WADTED", "Арест", $"Вы посадили игрока ({target.Value}) на {num} минут", "", 10000);
					WantedLevel wantedLVL = characterData.WantedLVL;
					if (wantedLVL != null)
					{
						string text = wantedLVL.Reason ?? "";
						characterData.ArrestInfo = new ArrestInfo
						{
							By = player.Name,
							Reason = text
						};
						ClientEvents.start_PrisonBar_client(target, player.Name, text, characterData.ArrestTime);
						GameLog.Arrest(player.GetUUID(), characterData.UUID, text, wantedLVL.Level, player.Name, target.Name);
						GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData.UUID, player.Name, target.Name, "arrest(" + text + ")");
						arrestPlayer(target);
						NeptuneEvo.Fractions.Progress.Repository.Record(player, "arrest_player");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("arrestTarget Exception: " + ex.ToString());
		}
	}

	public static void releasePlayerFromPrison(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Rfp))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
			}
			else if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно применить на себе", 3000);
			}
			else if (player.Position.DistanceTo(target.Position) > 3f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else if (sessionData.InArrestArea == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть возле камеры", 3000);
			}
			else if (characterData.ArrestTime == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в тюрьме", 3000);
			}
			else if (!Admin.RejectPendingPunishment(player, characterData.UUID))
			{
				freePlayer(target, demorgan: false);
				sbyte b = (sbyte)sessionData.InArrestArea;
				if (b == 1)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выпустили игрока {target.Name} ({target.Value}) из КПЗ", 3000);
					Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок {player.Name} ({player.Value}) выпустил Вас из КПЗ", 3000);
					Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Sheriff Department | Сэнди-Шорс)", inChat: true);
					Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Sheriff Department | Сэнди-Шорс)", inChat: true);
					Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Sheriff Department | Сэнди-Шорс)", inChat: true);
					Manager.sendFractionMessage(6, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Sheriff Department | Сэнди-Шорс)", inChat: true);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Rfp, $"Выпустил из КПЗ {target.Name} ({characterData.UUID}) - (Sheriff Department | Сэнди-Шорс)");
					Commands.RPChat("sme", player, " выпустил {name} из КПЗ - (Sheriff Department | Сэнди-Шорс)", target);
				}
				if (b == 0)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выпустили игрока {target.Name} ({target.Value}) из КПЗ", 3000);
					Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок {player.Name} ({player.Value}) выпустил Вас из КПЗ", 3000);
					Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Police Department)", inChat: true);
					Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Police Department)", inChat: true);
					Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Police Department)", inChat: true);
					Manager.sendFractionMessage(6, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " выпустил из КПЗ " + (target.Name ?? "").Replace('_', ' ') + " - (Police Department)", inChat: true);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Rfp, $"Выпустил из КПЗ {target.Name} ({characterData.UUID}) - (Police Department)");
					Commands.RPChat("sme", player, " освободил {name} из КПЗ - (Police Department)", target);
				}
				GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData.UUID, player.Name ?? "", target.Name ?? "", "rfp");
			}
		}
		catch (Exception ex)
		{
			Log.Write("releasePlayerFromPrison Exception: " + ex.ToString());
		}
	}

	public static void StartArrestTimer(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null)
		{
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
			}
			int playerId = player.Value;
			int uuid = characterData.UUID;
			int generation = sessionData.SessionGeneration;
			string timerId = Guid.NewGuid().ToString();
			sessionData.TimersData.ArrestTimer = timerId;
			if (Timers.Start(timerId, 1000, () =>
			{
				arrestTimer(playerId, uuid, generation, sessionData, characterData, timerId);
			}, isnapitask: true) == null && string.Equals(sessionData.TimersData.ArrestTimer, timerId, StringComparison.Ordinal))
			{
				sessionData.TimersData.ArrestTimer = null;
			}
		}
	}

	private static void arrestTimer(int playerId, int uuid, int generation, SessionData sessionData, CharacterData characterData, string timerId)
	{
		try
		{
			if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player) || player.GetSessionData() != sessionData || player.GetCharacterData() != characterData || characterData.UUID != uuid || !string.Equals(sessionData.TimersData.ArrestTimer, timerId, StringComparison.Ordinal) || PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
			{
				return;
			}
			if (characterData.ArrestTime-- <= 0)
			{
				freePlayer(player, demorgan: false);
				return;
			}
			if (characterData.ArrestTime % 60 == 0)
			{
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
			if (characterData.ArrestTime % 5 == 0 || characterData.ArrestTime <= 5)
			{
				ClientEvents.update_PrisonTime_client(player, characterData.ArrestTime);
			}
		}
		catch (Exception ex)
		{
			Log.Write("arrestTimer Exception: " + ex.ToString());
		}
	}

	public static void freePlayer(ExtPlayer player, bool demorgan, bool persist = true)
	{
		try
		{
			if (!persist && !Trigger.IsOnMainThread)
			{
				throw new InvalidOperationException("Custody projection requires Main thread");
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (demorgan)
			{
				NeptuneEvo.Core.Demorgan.Repository.ReleaseFromDemorgan(player, persist, persist);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (sessionData.TimersData.ArrestTimer != null)
			{
				Timers.Stop(sessionData.TimersData.ArrestTimer);
				sessionData.TimersData.ArrestTimer = null;
			}
			sbyte exitType = characterData.ArrestType;
			characterData.ArrestTime = 0;
			if (persist)
			{
				characterData.ArrestType = 0;
			}
			characterData.DemorganTime = 0;
			characterData.ArrestInfo = new ArrestInfo();
			Police.setPlayerWantedLevel(player, null);
			if (persist)
			{
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
			int playerId = player.Value;
			int generation = sessionData.SessionGeneration;
			int uuid = characterData.UUID;
			Action action = () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == sessionData && player2.GetCharacterData() == characterData && characterData.UUID == uuid && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && sessionData.TimersData.ArrestTimer == null)
					{
						SeatingArrangements.LandingEnd(player2);
						Vector3 position = exitType switch
						{
							1 => Sheriff.FirstExitPrisonPosition, 
							2 => Sheriff.FirstExitPrisonPosition, 
							_ => Police.ExitPrisonPosition, 
						};
						ExtPlayer player3 = player2;
						bool propagateFailure = !persist;
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player3, position, 0u, instancedFullVoiceAndRadioReset: false, null, propagateFailure);
						if (exitType == 1 || exitType == 2)
						{
							player2.Rotation = SheriffLocations.PrisonExit.Rotation;
						}
						if (persist)
						{
							Timers.StartOnce(1000, () =>
							{
								Trigger.SetMainTask(() =>
								{
									if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player4) && player4.GetSessionData() == sessionData && player4.GetCharacterData() == characterData && characterData.UUID == uuid && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && sessionData.TimersData.ArrestTimer == null)
									{
										ClientEvents.stop_JailBar_client(player4);
									}
								}, "freePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1528);
							}, isnapitask: true, "freePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1526);
							Timers.StartOnce(1000, () =>
							{
								Trigger.SetMainTask(() =>
								{
									if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player4) && player4.GetSessionData() == sessionData && player4.GetCharacterData() == characterData && characterData.UUID == uuid && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0 && sessionData.TimersData.ArrestTimer == null)
									{
										ClientEvents.stop_PrisonBar_client(player4);
									}
								}, "freePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1540);
							}, isnapitask: true, "freePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1538);
						}
						else
						{
							ClientEvents.stop_JailBar_client(player2);
							ClientEvents.stop_PrisonBar_client(player2);
						}
						characterData.ArrestType = 0;
						if (persist)
						{
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы вышли из тюрьмы. Больше не нарушайте закон!", 3000);
						}
					}
				}
				catch (Exception ex2)
				{
					if (!persist)
					{
						throw;
					}
					Log.Write("freePlayer Task Exception: " + ex2.ToString());
				}
			};
			if (persist)
			{
				Trigger.SetMainTask(action, "freePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 1565);
			}
			else
			{
				action();
			}
		}
		catch (Exception ex)
		{
			if (!persist)
			{
				throw;
			}
			Log.Write("freePlayer Exception: " + ex.ToString());
		}
	}

	public static void arrestPlayer(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.ArrestType == 1)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, Sheriff.GetPrisonPosition(characterData.UUID));
				}
				else if (characterData.ArrestType == 2)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, Sheriff.GetPrisonPosition(characterData.UUID));
				}
				else
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(player, Police.GetPrisonPosition(characterData.UUID));
				}
				if (characterData.ArrestType == 1 || characterData.ArrestType == 2)
				{
					player.Rotation = Sheriff.GetPrisonRotation(characterData.UUID);
				}
				Police.setPlayerWantedLevel(player, null);
				StartArrestTimer(player);
				NeptuneEvo.Chars.Repository.RemoveAllIllegalStuff(player);
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("arrestPlayer Exception: " + ex.ToString());
		}
	}

	public static void EnsureCuffClientLocks(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.CuffedData != null && sessionData.CuffedData.Cuffed)
			{
				ItemStruct activeWeap = sessionData.ActiveWeap;
				if (activeWeap.Item != null && activeWeap.Index != -1)
				{
					WeaponRepository.RemoveHands(player, syncAttachments: true, notifyRp: false);
				}
				ClientEvents.CUFFED(player, true);
				ClientEvents.blockMove(player, true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("EnsureCuffClientLocks Exception: " + ex.ToString());
		}
	}

	public static void ApplyCuffPresentation(ExtPlayer player, bool sendClientState = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.CuffedData != null && sessionData.CuffedData.Cuffed)
			{
				ItemStruct activeWeap = sessionData.ActiveWeap;
				if (activeWeap.Item != null && activeWeap.Index != -1)
				{
					WeaponRepository.RemoveHands(player, syncAttachments: true, notifyRp: false);
				}
				Main.OnAntiAnim(player);
				Trigger.PlayAnimation(player, "mp_arresting", "idle", 49, share: true, null, forceReplay: true);
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Cuffs);
				if (sendClientState)
				{
					ClientEvents.CUFFED(player, true);
					ClientEvents.blockMove(player, true);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyCuffPresentation Exception: " + ex.ToString());
		}
	}

	public static void unCuffPlayer(ExtPlayer player, bool withanim = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			sessionData.CuffedData.Cuffed = false;
			sessionData.CuffedData.CuffedByPlayerId = null;
			sessionData.HandsUp = false;
			if (withanim)
			{
				Trigger.StopAnimation(player);
				Main.OffAntiAnim(player);
			}
			if (player.HasSharedData("AttachToEnvironment"))
			{
				try
				{
					if (Main.GetSharedData(player, "AttachToEnvironment", defaultValue: false))
					{
						player.ResetSharedData("AttachToEnvironment");
						ClientEvents.freeze(player, false);
					}
				}
				catch
				{
					player.ResetSharedData("AttachToEnvironment");
					ClientEvents.freeze(player, false);
				}
			}
			ClientEvents.CUFFED(player, false);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Cuffs);
			ClientEvents.blockMove(player, false);
			VoiceSession.HardResyncProximity(player);
		}
		catch (Exception ex)
		{
			Log.Write("unCuffPlayer Exception: " + ex.ToString());
		}
	}

	[CustomEvent("playerPressFollowBut")]
	public void ClientEvent_playerPressFollow(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (characterData.AdminLVL == 0 && !player.IsFractionAccess(RankToAccess.Follow, notify: false)) || Main.IHaveDemorgan(player, withsmg: true))
			{
				return;
			}
			CuffedData cuffedData = sessionData.CuffedData;
			if (cuffedData != null && cuffedData.Cuffed)
			{
				return;
			}
			DeathData deathData = sessionData.DeathData;
			if (deathData != null && deathData.InDeath)
			{
				return;
			}
			if (sessionData.Follower != null)
			{
				ExtPlayer follower = sessionData.Follower;
				if (follower == null || !follower.Exists || !follower.IsCharacterData())
				{
					sessionData.Follower = null;
				}
				else if (!Main.IHaveDemorgan(follower))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы отпустили игрока ({follower.Value})", 3000);
					Notify.Send(follower, NotifyType.Success, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) отпустил Вас", 3000);
					unFollow(player, follower);
				}
			}
			else
			{
				ExtPlayer nearestPlayer = Main.GetNearestPlayer(player, 2);
				if (nearestPlayer == null || !nearestPlayer.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayer), 3000);
				}
				else if (!Main.IHaveDemorgan(nearestPlayer))
				{
					targetFollowPlayer(player, nearestPlayer);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClientEvent_playerPressFollow Exception: " + ex.ToString());
		}
	}

	public static void unFollow(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (target == null || !target.Exists)
			{
				sessionData.Follower = null;
				try
				{
					player.SetSharedData("follow.suspect", -1);
					return;
				}
				catch
				{
					return;
				}
			}
			CharacterData characterData = player.GetCharacterData();
			if (player.GetFractionMemberData() == null && (characterData == null || characterData.AdminLVL == 0))
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 != null)
			{
				target.SetSharedData("im.followed", -1);
				player.SetSharedData("follow.suspect", -1);
				if (sessionData2.Following != null)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(target, sessionData2.Following.Position);
				}
				sessionData.Follower = null;
				sessionData2.Following = null;
			}
		}
		catch (Exception ex)
		{
			Log.Write("unFollow Exception: " + ex.ToString());
		}
	}

	public static void ClearFollowOnDisconnect(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.Follower != null)
			{
				ExtPlayer follower = sessionData.Follower;
				try
				{
					if (follower != null && follower.Exists)
					{
						follower.SetSharedData("im.followed", -1);
						SessionData sessionData2 = follower.GetSessionData();
						if (sessionData2 != null)
						{
							sessionData2.Following = null;
						}
					}
				}
				catch
				{
				}
				sessionData.Follower = null;
			}
			if (sessionData.Following != null)
			{
				ExtPlayer following = sessionData.Following;
				try
				{
					if (following != null && following.Exists)
					{
						following.SetSharedData("follow.suspect", -1);
						SessionData sessionData3 = following.GetSessionData();
						if (sessionData3 != null)
						{
							sessionData3.Follower = null;
						}
					}
				}
				catch
				{
				}
				sessionData.Following = null;
			}
			try
			{
				player.SetSharedData("follow.suspect", -1);
			}
			catch
			{
			}
			try
			{
				player.SetSharedData("im.followed", -1);
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearFollowOnDisconnect Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void OnDeath(ExtPlayer player, ExtPlayer killer, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.Follower != null)
			{
				sessionData.Follower.SetSharedData("im.followed", -1);
				player.SetSharedData("follow.suspect", -1);
				SessionData sessionData2 = sessionData.Follower.GetSessionData();
				if (sessionData2 != null)
				{
					sessionData2.Following = null;
					sessionData.Follower = null;
				}
			}
			else if (sessionData.Following != null)
			{
				player.SetSharedData("im.followed", -1);
				sessionData.Following.SetSharedData("follow.suspect", -1);
				SessionData sessionData3 = sessionData.Following.GetSessionData();
				if (sessionData3 != null)
				{
					sessionData3.Follower = null;
					sessionData.Following = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDeath: " + ex.ToString());
		}
	}

	public static void targetFollowPlayer(ExtPlayer player, ExtPlayer target, bool force = false)
	{
		try
		{
			if (force && GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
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
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			bool flag = characterData.AdminLVL != 0;
			if (fractionMemberData == null && !flag)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData() || (!force && !flag && !player.IsFractionAccess(RankToAccess.Follow)) || player.IsInVehicle || target.IsInVehicle || player.Dimension != target.Dimension || sessionData.CarryPlayer != null || sessionData2.CarryPlayer != null || sessionData.Following != null || sessionData2.Follower != null)
			{
				return;
			}
			if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно применить на себе", 3000);
				return;
			}
			if (sessionData.Follower != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже тащите за собой игрока", 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			CuffedData cuffedData = sessionData2.CuffedData;
			if (cuffedData == null || !cuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
				return;
			}
			bool flag2 = false;
			try
			{
				if (target.HasSharedData("AttachToEnvironment"))
				{
					flag2 = Main.GetSharedData(target, "AttachToEnvironment", defaultValue: false);
				}
			}
			catch
			{
			}
			if (flag2 && !flag && fractionMemberData != null && !Configs.IsFractionPolic(fractionMemberData.Id) && fractionMemberData.Id != 14)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только сотрудники LSPD, FIB, Sheriff и Army могут взять пристёгнутого к окружению заключённого", 3000);
				return;
			}
			if (sessionData2.Following != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока уже тащат", 3000);
				return;
			}
			DeathData deathData = sessionData2.DeathData;
			if (deathData != null && deathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок мёртв", 3000);
				return;
			}
			if (flag2)
			{
				try
				{
					target.ResetSharedData("AttachToEnvironment");
					ClientEvents.freeze(target, false);
				}
				catch
				{
					try
					{
						target.ResetSharedData("AttachToEnvironment");
					}
					catch
					{
					}
					try
					{
						ClientEvents.freeze(target, false);
					}
					catch
					{
					}
				}
			}
			HoldingHands.Stop(player);
			HoldingHands.Stop(target);
			sessionData.Follower = target;
			sessionData2.Following = player;
			player.SetSharedData("follow.suspect", target.Value);
			target.SetSharedData("im.followed", player.Value);
			Commands.RPChat("sme", player, "повел" + (characterData.Gender ? "" : "а") + " {name} за собой", target);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы потащили за собой игрока ({target.Value})", 3000);
			Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) потащил Вас за собой", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("targetFollowPlayer Exception: " + ex.ToString());
		}
	}

	public static void targetUnFollowPlayer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (characterData.AdminLVL == 0 && !player.IsFractionAccess(RankToAccess.Follow)))
			{
				return;
			}
			if (sessionData.Follower == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы никого не тащите за собой", 3000);
				return;
			}
			ExtPlayer follower = sessionData.Follower;
			if (follower.IsCharacterData())
			{
				unFollow(player, follower);
				Commands.RPChat("sme", player, "отпустил" + (characterData.Gender ? "" : "а") + " {name}", follower);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы отпустили игрока ({follower.Value})", 3000);
				Notify.Send(follower, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) отпустил Вас", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("targetUnFollowPlayer Exception: " + ex.ToString());
		}
	}

	public static void carSuPlayer(ExtPlayer player, string number, string reason)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Su))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			if (VehicleManager.NeedsVehicleLoadByNumber(number) && Trigger.IsOnMainThread)
			{
				string hopNumber = number;
				string hopReason = reason;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						carSuPlayer(live, hopNumber, hopReason);
					}, "carSuPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2028);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "carSuPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2025) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Личной машины с таким номером не существует", 3000);
				return;
			}
			lock (SharedSyncLocks.PoliceStateLock)
			{
				if (Police.WantedVehicles.ContainsKey(number))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Машина с этим номером уже в розыске, причина: " + Police.WantedVehicles[number].Item1, 3000);
					return;
				}
				Police.WantedVehicles.Add(number, (reason, vehicleToNumber.Model ?? ""));
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы объявили транспортное средство [" + number + "] в розыск", 3000);
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
				if (fractionMemberData2 != null && Configs.IsFractionPolic(fractionMemberData2.Id))
				{
					ClientEvents.setVehiclesWanted(player2, number);
				}
			}
			Manager.sendFractionMessage(7, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " объявил транспортное средство [" + number + "] в розыск. Причина: " + reason, inChat: true);
			Manager.sendFractionMessage(18, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " объявил транспортное средство [" + number + "] в розыск. Причина: " + reason, inChat: true);
			Manager.sendFractionMessage(9, "!{#FF8C00}[F] " + (player.Name ?? "").Replace('_', ' ') + " объявил транспортное средство [" + number + "] в розыск. Причина: " + reason, inChat: true);
			GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), -1, player.Name ?? "", reason ?? "", "carSu");
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Su, "Объявил в розыск т/с " + vehicleToNumber.Model + " (" + number + ")");
		}
		catch (Exception ex)
		{
			Log.Write("carSuPlayer Exception: " + ex.ToString());
		}
	}

	public static void suPlayer(ExtPlayer player, int pasport, int stars, string reason)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Su))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			if (!Main.PlayerNames.ContainsKey(pasport))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Паспорта с таким номером не существует", 3000);
				return;
			}
			ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(Main.PlayerNames[pasport]));
			if (extPlayer == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец паспорта должен быть в сети", 3000);
				return;
			}
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец паспорта должен быть в сети", 3000);
			}
			else if (player != extPlayer)
			{
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					return;
				}
				if (fractionMemberData.Id == 6 && !SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.Court))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться в здании суда", 3000);
					return;
				}
				if (characterData.ArrestTime != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок в тюрьме", 3000);
					return;
				}
				if (stars < 1 || stars > 5)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выдать такое количество звёзд", 3000);
					return;
				}
				if (characterData.WantedLVL == null || characterData.WantedLVL.Level + stars <= 5)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы объявили игрока " + (extPlayer.Name ?? "").Replace('_', ' ') + " в розыск", 3000);
					Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, (player.Name ?? "").Replace('_', ' ') + " объявил Вас в розыск. Причина: " + reason, 3000);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Su, string.Format("Объявил в розыск {0} ({1})", extPlayer.Name ?? "", characterData.UUID));
					WantedLevel wantedLevel = new WantedLevel(((characterData.WantedLVL != null) ? characterData.WantedLVL.Level : 0) + stars, player.Name ?? "", DateTime.Now, reason ?? "");
					Police.setPlayerWantedLevel(extPlayer, wantedLevel);
					extPlayer.Eval("mp.game.audio.playSoundFrontend(-1, \"LOOSE_MATCH\", \"HUD_MINI_GAME_SOUNDSET\", true);");
					GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData.UUID, player.Name ?? "", extPlayer.Name ?? "", $"su({wantedLevel.Level})");
					{
						foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
						{
							FractionMemberData fractionMemberData2 = player2.GetFractionMemberData();
							if (fractionMemberData2 != null && (fractionMemberData2.Id == 7 || fractionMemberData2.Id == 9))
							{
								Trigger.SendChatMessage(player2, "!{#FF8C00}[F] " + player.Name + " объявил в розыск " + extPlayer.Name + ". Причина: " + reason);
							}
						}
						return;
					}
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выдать такое кол-во звёзд", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете объявить в розыск самого себя", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("suPlayer Exception: " + ex.ToString());
		}
	}

	public static void giveMilitaryTicketToPlayer(ExtPlayer player, int pasport)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.GiveMilitaryTicket))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (fractionMemberData.Id != 14)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выдача военного билета доступна только армии", 3000);
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			if (!Main.PlayerNames.ContainsKey(pasport))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Паспорта с таким номером не существует", 3000);
				return;
			}
			ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(Main.PlayerNames[pasport]));
			if (extPlayer == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец паспорта должен быть в сети", 3000);
				return;
			}
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Владелец паспорта должен быть в сети", 3000);
			}
			else if (player != extPlayer)
			{
				if (!sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
					return;
				}
				if (characterData.Licenses == null)
				{
					characterData.Licenses = new List<bool>();
				}
				while (characterData.Licenses.Count < 10)
				{
					characterData.Licenses.Add(item: false);
				}
				if (characterData.Licenses[9])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока уже есть военный билет", 3000);
					return;
				}
				characterData.Licenses[9] = true;
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, string.Format("Выдал военный билет {0} ({1})", extPlayer.Name ?? "", characterData.UUID));
				NeptuneEvo.Character.Save.Repository.SaveLicenses(extPlayer);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выдали военный билет игроку " + extPlayer.Name, 6000);
				Notify.Send(extPlayer, NotifyType.Success, NotifyPosition.BottomCenter, "Вам выдан военный билет", 6000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выдать военный билет самому себе", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveMilitaryTicketToPlayer Exception: " + ex.ToString());
		}
	}

	public static void playerInCar(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.InCar, notify: false) && !player.IsOrganizationAccess(RankToAccess.InCar))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData() || Main.IHaveDemorgan(player) || player.IsInVehicle)
			{
				return;
			}
			if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно использовать на себе", 3000);
				return;
			}
			ExtVehicle nearestVehicle = VehicleManager.getNearestVehicle(player, 3);
			if (nearestVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Рядом нет машин", 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (!sessionData2.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть в наручниках", 3000);
				return;
			}
			if (sessionData2.Following != null && sessionData2.Following != player)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человека ведут за собой", 3000);
				return;
			}
			unFollow(player, target);
			List<int> list = new List<int> { 2, 1, 0 };
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (player2.IsCharacterData() && player2.IsInVehicle && !(player2.Vehicle != nearestVehicle) && list.Contains(player2.VehicleSeat))
				{
					list.Remove(player2.VehicleSeat);
				}
			}
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInCar), 3000);
				return;
			}
			VehicleManager.SafeSetIntoVehicle(target, nearestVehicle, list[0]);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы запихали игрока ({target.Value}) в машину", 3000);
			Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) запихал Вас в машину", 3000);
			Commands.RPChat("sme", player, " открыл дверь и усадил {name} в машину", target);
		}
		catch (Exception ex)
		{
			Log.Write("playerInCar Exception: " + ex.ToString());
		}
	}

	public static void playerOutCar(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData() || sessionData.StreetRaceTime > DateTime.Now || sessionData2.StreetRaceTime > DateTime.Now || Main.IHaveDemorgan(player))
			{
				return;
			}
			if (player != target)
			{
				if ((!player.IsFractionAccess(RankToAccess.Pull, notify: false) && !player.IsOrganizationAccess(RankToAccess.Pull)) || sessionData.CuffedData.Cuffed || sessionData.AttachToVehicle != null)
				{
					return;
				}
				if (player.Position.DistanceTo(target.Position) <= 2f)
				{
					if (target.IsInVehicle)
					{
						if (player.IsInVehicle)
						{
							if (player.Vehicle == target.Vehicle && target.VehicleSeat == 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя выкинуть водителя", 3000);
								return;
							}
							if (player.Vehicle != target.Vehicle)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя выкинуть человека, сидя в другой машине.", 3000);
								return;
							}
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выкинули игрока ({target.Value}) из машины", 3000);
						Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) Выкинул Вас из машины", 3000);
						VehicleManager.WarpPlayerOutOfVehicle(target);
						Commands.RPChat("sme", player, " открыл дверь и вытащил {name} из машины", target);
					}
					else
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок не в машине", 3000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко от Вас", 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете Выкинуть сами себя из машины", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerOutCar Exception: " + ex.ToString());
		}
	}

	public static void setWargPoliceMode(ExtPlayer player)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Warg))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (fractionId == 14)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Общая тревога включается через кнопку, которая находится в вышке Fort Zancudo", 5000);
				return;
			}
			string text = "";
			switch (fractionId)
			{
			case 7:
				Police.is_warg = !Police.is_warg;
				if (Police.is_warg)
				{
					text = player.Name + " объявил режим ЧП!!!";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "enableWarg");
				}
				else
				{
					text = player.Name + " отключил режим ЧП.";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "disableWarg");
				}
				Manager.sendFractionMessage(7, text);
				break;
			case 18:
				Sheriff.is_warg = !Sheriff.is_warg;
				if (Sheriff.is_warg)
				{
					text = player.Name + " объявил режим ЧП!!!";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "enableWarg");
				}
				else
				{
					text = player.Name + " отключил режим ЧП.";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "disableWarg");
				}
				Manager.sendFractionMessage(18, text);
				break;
			case 9:
				Fbi.warg_mode = !Fbi.warg_mode;
				if (Fbi.warg_mode)
				{
					text = player.Name + " объявил режим ЧП!!!";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "enableWarg");
				}
				else
				{
					text = player.Name + " отключил режим ЧП.";
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", "disableWarg");
				}
				Manager.sendFractionMessage(9, text);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("setWargPoliceMode Exception: " + ex.ToString());
		}
	}

	public static void takeGunLic(ExtPlayer player, ExtPlayer target)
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
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null || !player.IsFractionAccess(RankToAccess.TakeGunLic))
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			int fractionId = player.GetFractionId();
			if (fractionId == 6)
			{
				if (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.Court))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться в здании суда", 3000);
					return;
				}
			}
			else if ((!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.lspd) || !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.lspd)) && (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.Sheriffs) || !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.Sheriffs)) && (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.govfib) || !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.govfib)) && (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.lesnik3) || !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.lesnik3)) && (!SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.Sheriffs2) || !SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.Sheriffs2)))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Изымать лицензию на оружие можно только в участке.", 3000);
				return;
			}
			if (!characterData2.Licenses[6])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет лицензии на оружие", 3000);
				return;
			}
			GameLog.FracLog(fractionId, characterData.UUID, characterData2.UUID, player.Name, target.Name, "takeGunLic");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы отобрали лицензию на оружие у игрока ({target.Value})", 3000);
			Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) отобрал у Вас лицензию на оружие", 3000);
			characterData2.Licenses[6] = false;
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeGunLic, $"Изъял лицензию на оружие у {target.Value} ({characterData2.UUID})");
			NeptuneEvo.Character.Save.Repository.SaveLicenses(target);
		}
		catch (Exception ex)
		{
			Log.Write("takeGunLic Exception: " + ex.ToString());
		}
	}

	public static void takeHelLic(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.TakeHelLic))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				if (player.Position.DistanceTo(target.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
				if (!characterData2.Licenses[4])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет лицензии на вертолёт", 3000);
					return;
				}
				GameLog.FracLog(player.GetFractionId(), characterData.UUID, characterData2.UUID, player.Name, target.Name, "takeHelLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы отобрали лицензию на вертолёт у игрока ({target.Value})", 3000);
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) отобрал у Вас лицензию на вертолёт", 3000);
				characterData2.Licenses[4] = false;
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeHelLic, $"Изъял лицензию на вертолёт у {target.Value} ({characterData2.UUID})");
				NeptuneEvo.Character.Save.Repository.SaveLicenses(target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("takeHelLic Exception: " + ex.ToString());
		}
	}

	public static void takePlaneLic(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.TakePlaneLic))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				if (player.Position.DistanceTo(target.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко", 3000);
					return;
				}
				if (!characterData2.Licenses[5])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет лицензии на самолёт", 3000);
					return;
				}
				GameLog.FracLog(player.GetFractionId(), characterData.UUID, characterData2.UUID, player.Name, target.Name, "takePlaneLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы отобрали лицензию на самолёт у игрока ({target.Value})", 3000);
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) отобрал у Вас лицензию на самолёт", 3000);
				characterData2.Licenses[5] = false;
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakePlaneLic, $"Изъял лицензию на самолёт у {target.Value} ({characterData2.UUID})");
				NeptuneEvo.Character.Save.Repository.SaveLicenses(target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("takePlaneLic Exception: " + ex.ToString());
		}
	}

	public static void giveGunLic(ExtPlayer player, ExtPlayer target, int price)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.GiveGunLic))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null || player == target)
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (price < EconomyConfig.MinGunLic || price > EconomyConfig.MaxGunLic)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GunLicLimit, EconomyConfig.MinGunLic, EconomyConfig.MaxGunLic), 5000);
				return;
			}
			if (characterData.Licenses[6])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока уже есть лицензия на оружие", 3000);
				return;
			}
			if (characterData.Money < price)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
				return;
			}
			if (sessionData2.SellItemData.Seller != null || PlayerOfferGate.IsBusy(sessionData2))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			sessionData2.SellItemData.Seller = player;
			sessionData2.SellItemData.Price = price;
			if (!Trigger.OpenConfirmDialog(target, "GUN_LIC", $"Игрок ({player.Value}) предложил Вам купить лицензию на оружие за ${Wallet.Format(price)}"))
			{
				sessionData2.SellItemData = new SellItemData();
				PlayerOfferGate.NotifyOfferBusy(player);
			}
			else
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили купить лицензию на оружие игроку ({target.Value}) за ${Wallet.Format(price)}", 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveGunLic Exception: " + ex.ToString());
		}
	}

	public static async Task acceptGunLic(ExtPlayer player)
	{
		try
		{
			if (!(Thread.CurrentThread.Name == "Main"))
			{
				return;
			}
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
			ExtPlayer seller = sessionData.SellItemData.Seller;
			if (seller == null)
			{
				return;
			}
			SessionData sessionData2 = seller.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = seller.GetCharacterData();
			if (characterData2 == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long price = sessionData.SellItemData.Price;
			if (player.Position.DistanceTo(seller.Position) > 2f)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Продавец слишком далеко", 3000);
				return;
			}
			if (characterData.Licenses[6])
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			sessionData2.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			int buyerUuid = characterData.UUID;
			int sellerUuid = characterData2.UUID;
			int sellerValue = seller.Value;
			int buyerValue = player.Value;
			long hopPrice = price;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await acceptGunLicPayAndGrant(live, seller, hopPrice, buyerUuid, sellerUuid, buyerValue, sellerValue);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "acceptGunLic", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2666) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("acceptGunLic Exception: " + ex.ToString());
		}
	}

	private static async Task acceptGunLicPayAndGrant(ExtPlayer player, ExtPlayer? seller, long price, int buyerUuid, int sellerUuid, int buyerValue, int sellerValue)
	{
		try
		{
			if (seller == null || (price <= 0 && buyerUuid <= 0) || player.GetCharacterData() == null || seller.GetCharacterData() == null)
			{
				return;
			}
			long medicShare = price / 20;
			long cityShare = price - medicShare;
			string gunLicBiz = $"{sellerUuid}:{price}";
			string cityOp = null;
			if (cityShare > 0)
			{
				cityOp = EconomyOperationKeys.ForActorAction("fraction", "buy_gunlic_city", buyerUuid, gunLicBiz);
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, cityOp, "fraction", "buy_gunlic_city", cityShare, $"buyGunlicCity({sellerUuid})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			if (medicShare > 0)
			{
				string receiptKey = EconomyOperationKeys.ForActorAction("fraction", "buy_gunlic", buyerUuid, gunLicBiz);
				if (!(await PeerTransferStore.TryPeerCashTransferAsync(player, seller, medicShare, "fraction", "buy_gunlic", receiptKey)))
				{
					if (cityOp != null)
					{
						EconomyMoneyDebit.EnqueueRefund(cityOp, "fraction", buyerUuid, cityShare, "buyGunlicCityRefund");
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			else if (cityShare <= 0 && price > 0)
			{
				string operationKey = EconomyOperationKeys.ForActorAction("fraction", "buy_gunlic", buyerUuid, gunLicBiz);
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "fraction", "buy_gunlic", price, $"buyGunlic({sellerUuid})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				CharacterData characterData = player.GetCharacterData();
				CharacterData characterData2 = seller.GetCharacterData();
				if (characterData != null && characterData2 != null)
				{
					FractionData fractionData = Manager.GetFractionData(6);
					if (fractionData != null && cityShare > 0)
					{
						lock (Manager.GetStockLock(fractionData.Id))
						{
							fractionData.Money += cityShare;
						}
					}
					GameLog.Money($"player({buyerUuid})", "frac(6)", price, $"buyGunlic({sellerUuid})");
					GameLog.Money("frac(6)", $"player({sellerUuid})", medicShare, $"sellGunlic({buyerUuid})");
					characterData.Licenses[6] = true;
					Zdobich.TryComplete(player, zdobich_quests.GunLicense);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(seller, FractionLogsType.GivePmLic, $"Выдал лицензию на оружие {buyerValue} ({buyerUuid})");
					NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
					GameLog.FracLog(seller.GetFractionId(), sellerUuid, buyerUuid, seller.GetName(), player.GetName(), "giveGunLic");
					NeptuneEvo.BattlePass.Repository.UpdateReward(seller, 209);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили лицензию на оружие у игрока ({sellerValue}) за {Wallet.Format(price)}$", 3000);
					Notify.Send(seller, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({buyerValue}) купил у Вас лицензию на оружие", 3000);
					player.AddTableScore(TableTaskId.Item14);
				}
			}, "acceptGunLicPayAndGrant", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2737);
		}
		catch (Exception ex)
		{
			Log.Write("acceptGunLicPayAndGrant Exception: " + ex.ToString());
		}
	}

	public static void playerTakeGuns(ExtPlayer player, ExtPlayer target, bool force = false)
	{
		try
		{
			if (GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || player.IsInVehicle)
			{
				return;
			}
			SessionData targetSessionData = target.GetSessionData();
			if (targetSessionData == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null || target.IsInVehicle || (!force && !player.IsFractionAccess(RankToAccess.StealGuns)))
			{
				return;
			}
			if (!targetSessionData.CuffedData.Cuffed && !targetSessionData.HandsUp)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть связан или с поднятыми руками", 3000);
				return;
			}
			if (!player.HasSharedData("IS_MASK") || !Main.GetSharedData(player, "IS_MASK", defaultValue: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ограбление возможно только в маске", 3000);
				return;
			}
			player.AddTableScore(TableTaskId.Item26);
			if (DateTime.Now < sessionData.TimingsData.NextGunRob || DateTime.Now < targetSessionData.TimingsData.NextGunRob)
			{
				Commands.RPChat("sme", player, "хорошенько обшарив {name}, ничего не нашёл", target);
				return;
			}
			List<ItemStruct> list = new List<ItemStruct>();
			string key = $"char_{characterData.UUID}";
			InventoryItemData inventoryItemData = null;
			if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(key))
			{
				foreach (string key2 in NeptuneEvo.Chars.Repository.ItemsData[key].Keys)
				{
					foreach (KeyValuePair<int, InventoryItemData> item in NeptuneEvo.Chars.Repository.ItemsData[key][key2])
					{
						InventoryItemData value = item.Value;
						ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[value.ItemId];
						if (value.ItemId == ItemId.Bag)
						{
							inventoryItemData = value;
						}
						if ((itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons || value.ItemId == ItemId.StunGun) && !NeptuneEvo.Chars.Repository.HeavyWeapons.Contains(value.ItemId) && !NeptuneEvo.Chars.Repository.StrongWeapons.Contains(value.ItemId) && value.ItemId != ItemId.Flashlight && value.ItemId != ItemId.Crowbar && value.ItemId != ItemId.Wrench && value.ItemId != ItemId.Hammer)
						{
							list.Add(new ItemStruct(key2, item.Key, value));
						}
					}
				}
			}
			if (inventoryItemData != null && NeptuneEvo.Chars.Repository.ItemsData.ContainsKey($"backpack_{inventoryItemData.SqlId}") && NeptuneEvo.Chars.Repository.ItemsData[$"backpack_{inventoryItemData.SqlId}"].ContainsKey("backpack"))
			{
				foreach (KeyValuePair<int, InventoryItemData> item2 in NeptuneEvo.Chars.Repository.ItemsData[$"backpack_{inventoryItemData.SqlId}"]["backpack"])
				{
					InventoryItemData value2 = item2.Value;
					ItemsInfo itemsInfo2 = NeptuneEvo.Chars.Repository.ItemsInfo[value2.ItemId];
					if ((itemsInfo2.functionType == newItemType.Weapons || itemsInfo2.functionType == newItemType.MeleeWeapons || value2.ItemId == ItemId.StunGun) && !NeptuneEvo.Chars.Repository.HeavyWeapons.Contains(value2.ItemId) && !NeptuneEvo.Chars.Repository.StrongWeapons.Contains(value2.ItemId) && value2.ItemId != ItemId.Flashlight && value2.ItemId != ItemId.Crowbar && value2.ItemId != ItemId.Wrench && value2.ItemId != ItemId.Hammer)
					{
						list.Add(new ItemStruct("backpack", item2.Key, value2));
					}
				}
			}
			if (list.Count <= 0)
			{
				Commands.RPChat("sme", player, "хорошенько обшарив {name}, ничего не нашёл", target);
				return;
			}
			ItemStruct itemStruct = list[ThreadSafeRandom.Next(0, list.Count)];
			ItemStruct dropItem = itemStruct;
			InventoryItemData dropBags = inventoryItemData;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					if (dropItem.Location != "backpack")
					{
						if (!(await NeptuneEvo.Chars.Repository.ItemsDropToIndexAsync(target, dropItem.Location, dropItem.Index).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return;
						}
					}
					else
					{
						if (dropItem.Item == null || dropBags == null || !NeptuneEvo.Chars.Repository.TryDropSlotFrom(target, $"backpack_{dropBags.SqlId}", "backpack", dropItem.Index, dropItem.Item))
						{
							return;
						}
						NeptuneEvo.Chars.Repository.isBackpackItemsData(target, init: true);
					}
					if (dropItem.Item != null && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(dropItem.Item.ItemId, out ItemsInfo value3) && value3.Name != null)
					{
						string itemName = value3.Name;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							sessionData.TimingsData.NextGunRob = DateTime.Now.AddMinutes(60.0);
							targetSessionData.TimingsData.NextGunRob = DateTime.Now.AddMinutes(60.0);
							ClientEvents.removeAllWeapons(target);
							target.RemoveAllWeapons();
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы украли {itemName} у игрока ({target.Value})", 3000);
							Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) украл у Вас {itemName}", 3000);
							Commands.RPChat("sme", player, " выкрал оружие у {name}", target);
						}, "playerTakeGuns", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2871).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"playerTakeGuns Task Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerTakeGuns", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2851) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerTakeGuns Exception: " + ex.ToString());
		}
	}

	private static ItemStruct? TryGetFacewearAccessory(ExtPlayer target, ItemId expectedId, int slotIndex)
	{
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(target, "accessories", slotIndex);
		if (itemData == null || itemData.ItemId != expectedId)
		{
			return null;
		}
		return new ItemStruct("accessories", slotIndex, itemData);
	}

	private static string FacewearAccusative(ItemId itemId)
	{
		switch (itemId)
		{
		case ItemId.Mask:
			return "маску";
		case ItemId.Hat:
			return "головной убор";
		case ItemId.Glasses:
			return "очки";
		default:
		{
			if (!NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
			{
				return "предмет";
			}
			return value.Name?.ToLower() ?? "предмет";
		}
		}
	}

	public static void playerTakeoffMask(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.IsInVehicle)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			CharacterData targetCharacterData = target.GetCharacterData();
			if (targetCharacterData == null)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || target.IsInVehicle)
			{
				return;
			}
			if (!targetCharacterData.IsAlive)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerDying), 3000);
				return;
			}
			if (sessionData2.HeadPocket)
			{
				ClothesComponents.ClearAccessory(target, 1);
				ClothesComponents.SetSpecialClothes(target, 1, 0, 0);
				ClothesComponents.UpdateClothes(target);
				ClientEvents.setPocketEnabled(target, false);
				sessionData2.HeadPocket = false;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы сняли мешок с игрока ({target.Value})", 3000);
				Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) снял с Вас мешок", 3000);
				Commands.RPChat("sme", player, "снял" + (characterData.Gender ? "" : "а") + " мешок с {name}", target);
				return;
			}
			List<ItemStruct> list = new List<ItemStruct>();
			ItemStruct itemStruct = TryGetFacewearAccessory(target, ItemId.Mask, 1);
			if (itemStruct != null)
			{
				list.Add(itemStruct);
			}
			ItemStruct itemStruct2 = TryGetFacewearAccessory(target, ItemId.Hat, 0);
			if (itemStruct2 != null)
			{
				list.Add(itemStruct2);
			}
			ItemStruct itemStruct3 = TryGetFacewearAccessory(target, ItemId.Glasses, 3);
			if (itemStruct3 != null)
			{
				list.Add(itemStruct3);
			}
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет маски, головного убора или очков", 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(target, ItemId.Mask, list.Count, send: false) != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У игрока ({target.Value}) нет места в инвентаре", 3000);
				return;
			}
			List<(short Slot, int SqlId, int Count, ItemId ItemId)> moves = new List<(short, int, int, ItemId)>(list.Count);
			foreach (ItemStruct item in list)
			{
				if (item.Item != null && item.Item.SqlId > 0 && item.Item.Count > 0)
				{
					moves.Add(((short)item.Index, item.Item.SqlId, item.Item.Count, item.Item.ItemId));
				}
			}
			if (moves.Count != 0)
			{
				ExtPlayer actor = player;
				ExtPlayer victim = target;
				bool wasCuffed = sessionData2.CuffedData.Cuffed;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						List<(short, int, int)> list2 = new List<(short, int, int)>(moves.Count);
						foreach (var item2 in moves)
						{
							list2.Add((item2.Slot, item2.SqlId, item2.Count));
						}
						bool ok = await NeptuneEvo.Chars.Repository.TryMoveAccessoriesToInventoryAtomicAsync(victim, list2).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!ok)
							{
								Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, $"У игрока ({victim.Value}) нет места в инвентаре", 3000);
								Trigger.SetTask(() =>
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(victim);
								}, "playerTakeoffMask", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2998);
							}
							else
							{
								ClothesComponents.UpdateClothes(victim);
								bool flag = false;
								List<string> list3 = new List<string>(moves.Count);
								foreach (var item3 in moves)
								{
									list3.Add(FacewearAccusative(item3.ItemId));
									if (item3.ItemId == ItemId.Mask)
									{
										flag = true;
									}
								}
								if (flag)
								{
									victim.SetSharedData("IS_MASK", false);
									if (((actor != victim) & wasCuffed) && actor.GetCharacterData() == characterData && actor.GetSessionData() == sessionData && sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Progress.Repository.Branch(actor.GetFractionId()) == "police")
									{
										NeptuneEvo.Fractions.Progress.Repository.Record(actor, "take_mask_off", 1, $"unmask:{targetCharacterData.UUID}");
									}
								}
								string text = string.Join(", ", list3);
								Notify.Send(actor, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы сорвали {text} с игрока ({victim.Value})", 3000);
								Notify.Send(victim, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок ({actor.Value}) сорвал с Вас {text}", 3000);
								Commands.RPChat("sme", actor, " сорвал " + text + " с {name}", victim);
							}
						}, "playerTakeoffMask", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2992).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"playerTakeoffMask Task Exception: {arg}");
						Trigger.SetTask(() =>
						{
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(victim);
						}, "playerTakeoffMask", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3030);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerTakeoffMask", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 2981) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerTakeoffMask Exception: " + ex.ToString());
		}
	}

	public static void playerHandsupOffer(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.HandsUp)
			{
				if (!sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData2.HandsUp)
				{
					if (!PlayerOfferGate.TryBeginRequest(target, "HANDSUP", player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
						return;
					}
					EventSys.SendCoolMsg(target, "Предложение", "Поднять руки", "Заставляет вас поднять руки. Вы желаете подчиниться требованиям и поднять руки?", "", 10000, player.GetOfferIdentityString());
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы заставляете игрока ({target.Value}) поднять руки.", 5000);
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HansOn, target.Name));
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerHandsupOffer Exception: " + ex.ToString());
		}
	}

	public static void playerHandsupOfferAgree(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			sessionData.RequestData = new RequestData();
			if (extPlayer == null)
			{
				return;
			}
			SessionData sessionData2 = extPlayer.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			if (!sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData2.HandsUp && !extPlayer.IsInVehicle)
			{
				if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData.HandsUp && !player.IsInVehicle)
				{
					if (sessionData2.RequestData.IsRequested)
					{
						Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
						return;
					}
					Animations.AnimationPlay(player, "2_1");
					Commands.RPChat("sme", player, " поднял руки");
				}
				else
				{
					Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
				}
			}
			else
			{
				Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете заставить игрока поднять руки в данный момент", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerHandsupOfferAgree Exception: " + ex.ToString());
		}
	}

	public static async Task robberyTarget(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData targetSessionData = target.GetSessionData();
			if (targetSessionData == null)
			{
				return;
			}
			CharacterData targetCharacterData = target.GetCharacterData();
			if (targetCharacterData == null)
			{
				return;
			}
			(bool, bool, bool, bool) tuple = await Trigger.RunOnMainThreadAsync(() => (!Main.SafeEntityExists(player) || !Main.SafeEntityExists(target)) ? (ok: false, playerInVeh: true, targetInVeh: true, hasMask: false) : (ok: true, playerInVeh: player.IsInVehicle, targetInVeh: target.IsInVehicle, hasMask: player.HasSharedData("IS_MASK")), "robberyTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3130).ConfigureAwait(continueOnCapturedContext: false);
			if (!tuple.Item1 || tuple.Item2 || tuple.Item3)
			{
				return;
			}
			if (!targetSessionData.CuffedData.Cuffed && !targetSessionData.HandsUp)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть связан или с поднятыми руками", 3000);
				return;
			}
			if (!tuple.Item4)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ограбление возможно только в маске", 3000);
				return;
			}
			player.AddTableScore(TableTaskId.Item26);
			if (targetCharacterData.AdminLVL != 0 || targetCharacterData.LVL < 2 || targetCharacterData.Money <= 100 || DateTime.Now < targetSessionData.TimingsData.NextRob)
			{
				Commands.RPChat("sdo", target, "Ничего нет при себе");
				Commands.RPChat("sme", player, "хорошенько обшарив {name}, ничего не нашёл", target);
				return;
			}
			int num = ((targetCharacterData.Money >= Main.PricesSettings.MaxOgrableine) ? Main.PricesSettings.MaxOgrableine : (Convert.ToInt32(targetCharacterData.Money) - 20));
			int num2 = ((num - 20 < 0) ? num : (num - 20));
			long found = Main.LongRandom(num2, num + 1);
			if (targetCharacterData.Money >= 10000)
			{
				Commands.RPChat("sdo", target, "При себе большое количество денег");
			}
			else
			{
				Commands.RPChat("sdo", target, "При себе $" + Wallet.Format(targetCharacterData.Money));
			}
			if (!(await PeerTransferStore.TryPeerCashTransferAsync(target, player, found, "robbery", "pocket")))
			{
				Commands.RPChat("sdo", target, "Ничего нет при себе");
				Commands.RPChat("sme", player, "хорошененько обшарив {name}, ничего не нашёл", target);
			}
			else
			{
				GameLog.Money($"player({targetCharacterData.UUID})", $"player({characterData.UUID})", found, "robbery");
				targetSessionData.TimingsData.NextRob = DateTime.Now.AddMinutes(60.0);
				Commands.RPChat("sme", player, "хорошененько обшарив {name}" + $", нашёл ${found}", target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("robberyTarget Exception: " + ex.ToString());
		}
	}

	public static void playerChangePocket(ExtPlayer player, ExtPlayer target, bool force = false)
	{
		try
		{
			if (GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.IsInVehicle)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null || !target.IsCharacterData() || target.IsInVehicle)
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if ((!force && !player.IsFractionAccess(RankToAccess.Pocket)) || sessionData.IsCasinoGame != null)
				{
					return;
				}
				if (sessionData.HeadPocket)
				{
					ClothesComponents.ClearAccessory(target, 1);
					ClothesComponents.SetSpecialClothes(target, 1, 0, 0);
					ClothesComponents.UpdateClothes(player);
					ClientEvents.setPocketEnabled(target, false);
					sessionData.HeadPocket = false;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы сняли мешок с игрока ({target.Value})", 3000);
					Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) снял с Вас мешок", 3000);
					Commands.RPChat("sme", player, "снял" + (characterData.Gender ? "" : "а") + " мешок с {name}", target);
					return;
				}
				ItemStruct aItem = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Pocket);
				if (aItem == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет мешков", 3000);
					return;
				}
				ClothesComponents.SetSpecialAccessories(target, 1, 24, 2);
				ClothesComponents.SetSpecialClothes(target, 1, 56, 1);
				ClothesComponents.UpdateClothes(target);
				ClientEvents.setPocketEnabled(target, true);
				sessionData.HeadPocket = true;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, aItem.Location, aItem.Index).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerChangePocket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3220) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы надели мешок на игрока ({target.Value})", 3000);
				Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок ({player.Value}) надел на Вас мешок", 3000);
				Commands.RPChat("sme", player, "надел" + (characterData.Gender ? "" : "а") + " мешок на {name}", target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerChangePocket Exception: " + ex.ToString());
		}
	}

	public static void giveParamedicLic(ExtPlayer player, ExtPlayer target, int price)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.GivePmLic))
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (target.Position.DistanceTo(player.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (characterData.LVL < 10)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MinorYearsToDoThis), 3000);
				return;
			}
			if (price < EconomyConfig.MinPMLic || price > EconomyConfig.MaxPMLic)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PriceCanBeFromTo, EconomyConfig.MinPMLic, EconomyConfig.MaxPMLic), 3000);
				return;
			}
			if (characterData.Licenses[8])
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerHavePMLic), 3000);
				return;
			}
			if (characterData.Money < price)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
				return;
			}
			if (sessionData.SellItemData.Seller != null || PlayerOfferGate.IsBusy(sessionData))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			sessionData.SellItemData.Seller = player;
			sessionData.SellItemData.Price = price;
			if (!Trigger.OpenConfirmDialog(target, "PM_LIC", LangFunc.GetText(LangType.Ru, DataName.PlayerOfferedPMLic, player.Value, Wallet.Format(price))))
			{
				sessionData.SellItemData = new SellItemData();
				PlayerOfferGate.NotifyOfferBusy(player);
			}
			else
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouOfferedPMLicTo, target.Value, Wallet.Format(price)), 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveParamedicLic Exception: " + ex.ToString());
		}
	}

	public static async Task acceptPmLic(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await acceptPmLic(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "acceptPmLic", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3294) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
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
			ExtPlayer seller = sessionData.SellItemData.Seller;
			if (seller == null)
			{
				return;
			}
			SessionData sessionData2 = seller.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData sellerCharacterData = seller.GetCharacterData();
			if (sellerCharacterData == null)
			{
				sessionData.SellItemData = new SellItemData();
				return;
			}
			long price = sessionData.SellItemData.Price;
			if (player.Position.DistanceTo(seller.Position) > 2f)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SellerTooFar), 3000);
				return;
			}
			if (characterData.Licenses[8])
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue)
			{
				sessionData2.SellItemData = new SellItemData();
				sessionData.SellItemData = new SellItemData();
				return;
			}
			sessionData2.SellItemData = new SellItemData();
			sessionData.SellItemData = new SellItemData();
			long sellerShare = price / 20;
			long cityShare = price - sellerShare;
			string pmLicBiz = $"{sellerCharacterData.UUID}:{price}";
			string cityOp = null;
			if (cityShare > 0)
			{
				cityOp = EconomyOperationKeys.ForActorAction("fraction", "buy_pmlic_city", characterData.UUID, pmLicBiz);
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, cityOp, "fraction", "buy_pmlic_city", cityShare, $"buyPmlicCity({sellerCharacterData.UUID})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			if (sellerShare > 0)
			{
				string receiptKey = EconomyOperationKeys.ForActorAction("fraction", "buy_pmlic", characterData.UUID, pmLicBiz);
				if (!(await PeerTransferStore.TryPeerCashTransferAsync(player, seller, sellerShare, "fraction", "buy_pmlic", receiptKey)))
				{
					if (cityOp != null)
					{
						EconomyMoneyDebit.EnqueueRefund(cityOp, "fraction", characterData.UUID, cityShare, "buyPmlicCityRefund");
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			else if (cityShare <= 0 && price > 0)
			{
				string operationKey = EconomyOperationKeys.ForActorAction("fraction", "buy_pmlic", characterData.UUID, pmLicBiz);
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "fraction", "buy_pmlic", price, $"buyPmlic({sellerCharacterData.UUID})")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					return;
				}
			}
			FractionData fractionData = Manager.GetFractionData(6);
			if (fractionData != null && cityShare > 0)
			{
				lock (Manager.GetStockLock(fractionData.Id))
				{
					fractionData.Money += cityShare;
				}
			}
			GameLog.Money($"player({characterData.UUID})", "frac(6)", price, $"buyPmlic({sellerCharacterData.UUID})");
			GameLog.Money("frac(6)", $"player({sellerCharacterData.UUID})", sellerShare, $"sellPmlic({characterData.UUID})");
			characterData.Licenses[8] = true;
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(seller, FractionLogsType.GiveGunLic, LangFunc.GetText(LangType.Ru, DataName.GivenPmLicTo, player.Value, characterData.UUID));
			NeptuneEvo.Character.Save.Repository.SaveLicenses(player);
			GameLog.FracLog(seller.GetFractionId(), sellerCharacterData.UUID, characterData.UUID, seller.Name, player.Name, "givePmLic");
			NeptuneEvo.BattlePass.Repository.UpdateReward(seller, 210);
			Notify.Send(seller, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGivePmLic, player.Name), 3000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouBoughtPmLic, seller.Name), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("acceptPmLic Exception: " + ex.ToString());
		}
	}

	public static void giveMedicalLic(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.GiveMedLic))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 != null)
			{
				if (target.Position.DistanceTo(player.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
				if (characterData2.Licenses[7])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока уже есть мед. карта", 3000);
					return;
				}
				characterData2.Licenses[7] = true;
				Zdobich.TryComplete(target, zdobich_quests.MedCard);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.GiveMedLic, $"Выдал медицинскую карту {target.Value} ({characterData2.UUID})");
				GameLog.FracLog(player.GetFractionId(), characterData.UUID, characterData2.UUID, player.Name, target.Name, "giveMedLic");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выдали игроку " + target.Name + " медицинскую карту", 3000);
				Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, player.Name + " выдал Вам медицинскую карту", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("giveMedicalLic Exception: " + ex.ToString());
		}
	}

	public static void giveQr(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int fractionId = player.GetFractionId();
			if (fractionId != 8)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (target.Position.DistanceTo(player.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.isItem(target, "inventory", ItemId.Qr) != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyHaveQR), 3000);
				return;
			}
			if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantQrSebe), 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.AddNewItem(target, $"char_{characterData2.UUID}", "inventory", ItemId.Qr) == -1)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
				return;
			}
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.GiveMedLic, $"Выдал QR код {target.Name}({characterData2.UUID})");
			player.AddTableScore(TableTaskId.Item23);
			GameLog.FracLog(fractionId, characterData.UUID, characterData2.UUID, player.Name, target.Name, "giveQr");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выдали игроку " + target.Name + " QR-код", 3000);
			Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, player.Name + " выдал Вам QR-код", 3000);
			Trigger.PlayAnimation(player, "missfbi3_syringe", "syringe_use_player", 50);
			int timerPlayerId = player.Value;
			int timerGeneration = player.SessionData?.SessionGeneration ?? 0;
			Timers.StartOnce(3000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2))
				{
					Trigger.StopAnimation(player2);
				}
			}, isnapitask: true, "giveQr", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3484);
		}
		catch (Exception ex)
		{
			Log.Write("giveQr Exception: " + ex.ToString());
		}
	}

	public static void sellMedKitToTarget(ExtPlayer player, ExtPlayer target, int price)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData == null || !player.IsFractionAccess(RankToAccess.Medkit))
			{
				return;
			}
			if ((sessionData.SellItemData.Buyer != null || sessionData.SellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
			}
			else if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWorkDay), 3000);
			}
			else if (NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.HealthKit) == null || NeptuneEvo.Chars.Repository.TradeGet(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас нет аптечек с собой", 3000);
			}
			else if (price < 500 || price > 1500)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны установить цену от 500$ до 1500$", 3000);
			}
			else if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else if (characterData.Money < price)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет столько денег", 3000);
			}
			else if ((sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerAlreadyTraded), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData2))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sessionData2.SellItemData.Seller = player;
				sessionData2.SellItemData.Buyer = target;
				sessionData2.SellItemData.Price = price;
				if (!Trigger.OpenConfirmDialog(target, "PAY_MEDKIT", $"Медик ({player.Value}) предложил купить Вам аптечку за ${Wallet.Format(price)}."))
				{
					sessionData2.SellItemData = new SellItemData();
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sessionData.SellItemData.Seller = player;
				sessionData.SellItemData.Buyer = target;
				sessionData.SellItemData.Price = price;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили купить игроку ({target.Value}) аптечку за {Wallet.Format(price)}$", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("sellMedKitToTarget Exception: " + ex.ToString());
		}
	}

	public static void healTarget(ExtPlayer player, ExtPlayer target, int price)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData() || !player.IsFractionAccess(RankToAccess.Heal))
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
			}
			else if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко.", 3000);
			}
			else if (price < EconomyConfig.MinHealLimit || price > EconomyConfig.MaxHealLimit)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы должны установить цену от {EconomyConfig.MinHealLimit}$ до {EconomyConfig.MaxHealLimit}$", 3000);
			}
			else if ((sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null) && NeptuneEvo.Chars.Repository.TradeGet(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У данного человека уже есть предложение.", 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if ((sessionData.SellItemData.Buyer != null || sessionData.SellItemData.Seller != null) && NeptuneEvo.Chars.Repository.TradeGet(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В данный момент вы не предложить лечение.", 3000);
				}
				else if (NAPI.Player.IsPlayerInAnyVehicle(player) && NAPI.Player.IsPlayerInAnyVehicle(target))
				{
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
					if (extVehicle == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок сидит в другой машине.", 3000);
						return;
					}
					if (extVehicle != target.Vehicle)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок сидит в другой машине.", 3000);
						return;
					}
					VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
					if (vehicleLocalData == null)
					{
						return;
					}
					if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 8 && (extVehicle.Model == NAPI.Util.GetHashKey("emsnspeedo") || extVehicle.Model == NAPI.Util.GetHashKey("emsroamer") || extVehicle.Model == NAPI.Util.GetHashKey("vapidse") || extVehicle.Model == 1171614426 || extVehicle.Model == 744705981 || extVehicle.Model == 710198397 || extVehicle.Model == 2634305738u || extVehicle.Model == 469291905))
					{
						if (PlayerOfferGate.IsBusy(sessionData2))
						{
							PlayerOfferGate.NotifyOfferBusy(player);
							return;
						}
						sessionData2.SellItemData.Seller = player;
						sessionData2.SellItemData.Price = price;
						sessionData2.SellItemData.Buyer = target;
						sessionData.SellItemData.Seller = player;
						sessionData.SellItemData.Price = price;
						sessionData.SellItemData.Buyer = target;
						if (!Trigger.OpenConfirmDialog(target, "PAY_HEAL", $"Медик ({player.Value}) предложил лечение за ${Wallet.Format(price)}"))
						{
							sessionData2.SellItemData = new SellItemData();
							sessionData.SellItemData = new SellItemData();
							PlayerOfferGate.NotifyOfferBusy(player);
						}
						else
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили лечение игроку ({target.Value}) за {Wallet.Format(price)}$", 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы сидите не в карете/вертолёте EMS.", 3000);
					}
				}
				else if (SafeZones.IsSafeZone(sessionData.InsideSafeZone, SafeZones.ZoneName.EMS) && SafeZones.IsSafeZone(sessionData2.InsideSafeZone, SafeZones.ZoneName.EMS))
				{
					if (PlayerOfferGate.IsBusy(sessionData2))
					{
						PlayerOfferGate.NotifyOfferBusy(player);
						return;
					}
					sessionData2.SellItemData.Seller = player;
					sessionData2.SellItemData.Price = price;
					sessionData2.SellItemData.Buyer = target;
					sessionData.SellItemData.Seller = player;
					sessionData.SellItemData.Price = price;
					sessionData.SellItemData.Buyer = target;
					if (!Trigger.OpenConfirmDialog(target, "PAY_HEAL", $"Медик ({player.Value}) предложил лечение за ${Wallet.Format(price)}"))
					{
						sessionData2.SellItemData = new SellItemData();
						sessionData.SellItemData = new SellItemData();
						PlayerOfferGate.NotifyOfferBusy(player);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы предложили лечение игроку ({target.Value}) за {Wallet.Format(price)}", 3000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть в больнице или карете скорой помощи.", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("healTarget Exception: " + ex.ToString());
		}
	}

	public static void ApplyPunishment(ExtPlayer player, CuffedData cufdata)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (cufdata.CuffedByCop)
				{
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.DemorganCuffs, player.Name));
					GameLog.Admin(null, "demorgan(120мин,выход из игры в наручниках)", player.GetCharacterData()?.UUID);
				}
				else if (cufdata.CuffedByMafia)
				{
					NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.DemorganStyzahka, player.Name));
					GameLog.Admin(null, "demorgan(120мин,выход из игры в стяжках)", player.GetCharacterData()?.UUID);
				}
				characterData.DemorganInfo.Admin = "Server";
				characterData.DemorganInfo.Reason = "выход из игры в наручниках или стяжках.";
				characterData.DemorganTime = 7200;
				PlayerSaveCoordinator.MarkCustodyOverride(characterData.UUID);
				NeptuneEvo.Core.Demorgan.Repository.ApplyWeaponStrip(player, styawki: true, persistAndLog: true);
				NeptuneEvo.Character.Save.Repository.SaveCustody(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyPunishment Exception: {arg}");
		}
	}

	public static void SelfCuffCommand2(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || target.GetCharacterData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(player, withsmg: true) || Main.IHaveDemorgan(target, withsmg: true))
			{
				return;
			}
			CuffedData cuffedData = sessionData2.CuffedData;
			if (!cuffedData.Cuffed && (!(sessionData.KilledData.Time != DateTime.MinValue) || !(sessionData.KilledData.Time.AddSeconds(3.0) > DateTime.Now)))
			{
				ItemId itemId = NeptuneEvo.Chars.Repository.GetItemData(target, "accessories", 8).ItemId;
				if ((itemId == ItemId.BagWithMoney || itemId == ItemId.BagWithDrill) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.ItemsDropToIndexAsync(target, "accessories", 8).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SelfCuffCommand2", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3749) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				cuffedData.Cuffed = true;
				cuffedData.CuffedByPlayerId = characterData.UUID;
				NeptuneEvo.Players.Phone.Call.Repository.OnPut(target);
				sessionData2.IsHicjacking = false;
				ClientEvents.dial(target, "close");
				ClientEvents.fullblockMove(target, false);
				ClientEvents.freeze(target, false);
				Animations.AnimationStop(target);
				ApplyCuffPresentation(target);
				int fractionId = player.GetFractionId();
				if (fractionId == 6 || Configs.IsFractionPolic(fractionId) || fractionId == 14 || fractionId == 17)
				{
					cuffedData.CuffedByCop = true;
				}
				else
				{
					cuffedData.CuffedByMafia = true;
				}
				NeptuneEvo.Chars.Repository.ItemsClose(target, Event: true);
				VoiceSession.HardResyncProximity(target);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SelfCuffCommand2 Exception: {arg}");
		}
	}

	public static void playerInCarByServer(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				if (!player.IsInVehicle || player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null)
				{
					return;
				}
				SessionData sessionData = target.GetSessionData();
				if (sessionData == null || !sessionData.CuffedData.Cuffed)
				{
					return;
				}
				List<int> list = new List<int> { 2, 1, 0 };
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					if (player2.IsCharacterData() && player2.IsInVehicle && !(player2.Vehicle != extVehicle) && list.Contains(player2.VehicleSeat))
					{
						list.Remove(player2.VehicleSeat);
					}
				}
				if (list.Count != 0)
				{
					VehicleManager.SafeSetIntoVehicle(target, extVehicle, list[0]);
				}
				return;
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (player.IsInVehicle && !(player.Vehicle == null))
					{
						ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(player.Vehicle);
						if (!(extVehicle2 == null))
						{
							SessionData sessionData2 = target.GetSessionData();
							if (sessionData2 != null && sessionData2.CuffedData.Cuffed)
							{
								List<int> list2 = new List<int> { 2, 1, 0 };
								foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
								{
									if (player3.IsCharacterData() && player3.IsInVehicle && !(player3.Vehicle != extVehicle2) && list2.Contains(player3.VehicleSeat))
									{
										list2.Remove(player3.VehicleSeat);
									}
								}
								if (list2.Count != 0)
								{
									VehicleManager.SafeSetIntoVehicle(target, extVehicle2, list2[0]);
								}
							}
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"playerInCarByServer Task Exception: {arg2}");
				}
			}, "playerInCarByServer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3820);
		}
		catch (Exception arg)
		{
			Log.Write($"playerInCarByServer Exception: {arg}");
		}
	}

	public static void targetFollowPlayerServer(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					SessionData sessionData2 = target.GetSessionData();
					if (sessionData2 != null && sessionData2.CuffedData.Cuffed && !(sessionData2.Following != null) && !player.IsInVehicle && !target.IsInVehicle)
					{
						sessionData.Follower = target;
						sessionData2.Following = player;
						player.SetSharedData("follow.suspect", target.Value);
						target.SetSharedData("im.followed", player.Value);
						ClientEvents.setFollow(target, true, player);
					}
				}
				return;
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					SessionData sessionData3 = player.GetSessionData();
					if (sessionData3 != null)
					{
						SessionData sessionData4 = target.GetSessionData();
						if (sessionData4 != null && sessionData4.CuffedData.Cuffed && !(sessionData4.Following != null) && !player.IsInVehicle && !target.IsInVehicle)
						{
							sessionData3.Follower = target;
							sessionData4.Following = player;
							player.SetSharedData("follow.suspect", target.Value);
							target.SetSharedData("im.followed", player.Value);
							ClientEvents.setFollow(target, true, player);
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"targetFollowPlayerServer Task Exception: {arg2}");
				}
			}, "targetFollowPlayerServer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3887);
		}
		catch (Exception arg)
		{
			Log.Write($"targetFollowPlayerServer Exception: {arg}");
		}
	}

	public static void CMD_teleport(ExtPlayer player, int uuid)
	{
		try
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				if (!(playerByUUID == null) && playerByUUID.IsCharacterData() && player.GetCharacterData() != null)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, playerByUUID.Position + new Vector3(2.5f, 2.5f, 0f), NAPI.Entity.GetEntityDimension(playerByUUID), instancedFullVoiceAndRadioReset: false);
				}
				return;
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(uuid);
					if (!(playerByUUID2 == null) && playerByUUID2.IsCharacterData() && player.GetCharacterData() != null)
					{
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, playerByUUID2.Position + new Vector3(2.5f, 2.5f, 0f), NAPI.Entity.GetEntityDimension(playerByUUID2), instancedFullVoiceAndRadioReset: false);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"CMD_teleport Task Exception: {arg2}");
				}
			}, "CMD_teleport", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionCommands.cs", 3936);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_teleport Exception: {arg}");
		}
	}
}
