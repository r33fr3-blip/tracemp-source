using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.History;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Businesses.MarketPlace;
using NeptuneEvo.Businesses.MarketPlace.Methods;
using NeptuneEvo.Character;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.CamAccess;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Friend;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.Softcheck;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Houses.Rieltagency;
using NeptuneEvo.Identity;
using NeptuneEvo.Inventory.Tent;
using NeptuneEvo.Inventory.Tent.Models;
using NeptuneEvo.Jobs;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.CrewSystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.PedSystem.Pet.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Needs;
using NeptuneEvo.Players.Phone.Forbes;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Messages.PromoCode;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleLombard;
using NeptuneEvo.VehicleModel.ChipTuning;
using NeptuneEvo.World;
using NeptuneEvo.World.Weather;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

internal class Commands : Script
{
	private static readonly nLog Log = new nLog("Core.Commands");

	public static Dictionary<int, (ExtTextLabel, ExtColShape)> ActionLabels = new Dictionary<int, (ExtTextLabel, ExtColShape)>();

	private static string[] ModelsAllowedToMedia = new string[30]
	{
		"imporage", "boar", "cat", "chickenhawk", "chimp", "chop", "cormorant", "cow", "coyote", "crow",
		"deer", "hen", "husky", "mountainlion", "pig", "pigeon", "poodle", "pug", "rabbit", "rat",
		"retriever", "rhesus", "rottweiler", "seagull", "shepherd", "westy", "jesus01", "movalien01", "orleans", "orleanscutscene"
	};

	public static DateTime nextReport = DateTime.MinValue;

	private static bool TryCommandInt(ExtPlayer player, string raw, string usage, out int value)
	{
		if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
		{
			return true;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ожидается целое число. Использование: " + usage, 5000);
		return false;
	}

	private static bool TryCommandTarget(ExtPlayer player, string raw, string usage, out int id)
	{
		if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
		{
			return true;
		}
		ExtPlayer extPlayer = Main.GetCharactersSnapshot().FirstOrDefault((ExtPlayer p) => p != null && p.Exists && string.Equals(p.Name, raw, StringComparison.OrdinalIgnoreCase));
		if (extPlayer != null)
		{
			id = extPlayer.Value;
			return true;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите ID или имя игрока в сети. Использование: " + usage, 5000);
		id = -1;
		return false;
	}

	public static string RainbowExploit(string message)
	{
		if (message.Contains("{"))
		{
			return message.Replace("{", string.Empty);
		}
		if (message.Contains("~"))
		{
			return message.Replace("~", string.Empty);
		}
		return message;
	}

	private static bool TryGetPlayerByRawId(ExtPlayer player, string rawId, out ExtPlayer? target)
	{
		target = null;
		if (!int.TryParse(rawId?.Trim(), out var result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный ID игрока.", 3000);
			return false;
		}
		target = Main.GetPlayerByID(result);
		if (target == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			return false;
		}
		return true;
	}

	[Command("mypoint")]
	public static void CMD_findPoint(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !player.IsCharacterData() || sessionData.DeliveryData.Vehicle == null || sessionData.DeliveryData.Point == -1)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = sessionData.DeliveryData.Vehicle.GetVehicleLocalData();
		if (vehicleLocalData == null)
		{
			return;
		}
		VehicleAccess access = vehicleLocalData.Access;
		int point = sessionData.DeliveryData.Point;
		if (!vehicleLocalData.DeliveryData.JStage)
		{
			switch (access)
			{
			case VehicleAccess.DeliveryGang:
				ClientEvents.createWaypoint(player, CarDelivery.GangSpawnAutos[point].X, CarDelivery.GangSpawnAutos[point].Y);
				break;
			case VehicleAccess.DeliveryMafia:
			case VehicleAccess.DeliveryBike:
				ClientEvents.createWaypoint(player, CarDelivery.MafiaEndDelivery[point].X, CarDelivery.MafiaEndDelivery[point].Y);
				break;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucMarkerInstallSbyt), 5000);
		}
		else
		{
			switch (access)
			{
			case VehicleAccess.DeliveryGang:
				ClientEvents.createWaypoint(player, CarDelivery.GangEndDelivery[point].X, CarDelivery.GangEndDelivery[point].Y);
				break;
			case VehicleAccess.DeliveryMafia:
			case VehicleAccess.DeliveryBike:
				ClientEvents.createWaypoint(player, CarDelivery.MafiaEndDelivery[point].X, CarDelivery.MafiaEndDelivery[point].Y);
				break;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucMarkerInstallSdacha), 5000);
		}
	}

	[Command("giveammo")]
	public static void CMD_ammo(ExtPlayer player, int ID, int type, int amount = 1)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "giveammo"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(ID);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			ItemId[] array = new ItemId[5]
			{
				ItemId.PistolAmmo,
				ItemId.RiflesAmmo,
				ItemId.ShotgunsAmmo,
				ItemId.SMGAmmo,
				ItemId.SniperAmmo
			};
			if (type < 0 || type >= array.Length)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный тип патронов", 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(playerByID, array[type], amount) != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно места в инвентаре", 3000);
				return;
			}
			int adminUuid = characterData.UUID;
			int adminLevel = characterData.AdminLVL;
			string adminName = player.Name;
			int adminValue = player.Value;
			int targetUuid = characterData2.UUID;
			string targetName = playerByID.Name;
			int targetValue = playerByID.Value;
			ItemId itemId = array[type];
			string locationName = $"char_{targetUuid}";
			if (Trigger.SetPlayerDefaultTask(playerByID, async (ExtPlayer live, CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					(int, int) tuple = await NeptuneEvo.Chars.Repository.AddNewItemAsync(live, locationName, "inventory", itemId, amount).ConfigureAwait(continueOnCapturedContext: false);
					if (tuple.Item1 == -1 || tuple.Item2 > 0)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать патроны: недостаточно места в инвентаре", 3000);
						}, "CMD_ammo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 205).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							GameLog.Admin(adminUuid, $"giveAmmo({type},{amount})", targetUuid);
							Admin.AdminLog(adminLevel, $"{adminName} ({adminValue}) выдал патроны ({type}|{amount}) {targetName} ({targetValue})");
						}, "CMD_ammo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 212).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"CMD_ammo async Exception: {arg}");
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_ammo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 197) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ammo Exception: " + ex.ToString());
		}
	}

	[Command("givecarnumber")]
	public static void CMD_newVehicleNumber(ExtPlayer player, string oldNum, string newNum)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givecarnumber"))
			{
				return;
			}
			if (VehicleManager.NeedsVehicleLoadByNumber(oldNum) && Trigger.IsOnMainThread)
			{
				string hopOld = oldNum;
				string hopNew = newNum;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopOld).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						CMD_newVehicleNumber(live, hopOld, hopNew);
					}, "CMD_newVehicleNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 247);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_newVehicleNumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 244) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToNumber(oldNum);
			if (vehicleData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehDoesntExist), 3000);
				return;
			}
			if (VehicleManager.IsVehicleToNumber(newNum))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NumberExists), 3000);
				return;
			}
			if (!new Regex("^[a-z0-9]+$", RegexOptions.IgnoreCase).IsMatch(newNum))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IncorrectInputNewNumber), 3000);
				return;
			}
			vehicleData.Number = newNum;
			VehicleManager.RenameVehicle(oldNum, vehicleData);
			House house;
			if (vehicleData.HomeId > 0)
			{
				house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
			}
			else
			{
				house = ((vehicleData.OwnerUuid > 0) ? HouseManager.GetOwnedHouses(vehicleData.OwnerUuid).FirstOrDefault() : null);
			}
			if (house != null)
			{
				Garage garageData = house.GetGarageData();
				if (garageData != null)
				{
					garageData.DeleteCar(oldNum);
					if (garageData.Type != -1 && garageData.Type != 6)
					{
						garageData.SpawnCar(newNum);
					}
					else
					{
						garageData.GetVehicleFromGarage(newNum);
					}
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NewvNum, oldNum, newNum), 3000);
			VehicleManager.SaveNumber(newNum);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_newVehicleNumber Exception: " + ex.ToString());
		}
	}

	[Command("kl")]
	public static void CMD_killlist(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "kl"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				if (adminOption.KillList == 0)
				{
					Trigger.SendChatMessage(player, "~o~KillList ON");
					adminOption.KillList = 1;
				}
				else if (adminOption.KillList == 1)
				{
					Trigger.SendChatMessage(player, "~o~KillList ON (Distance Check)");
					adminOption.KillList = 2;
				}
				else
				{
					Trigger.SendChatMessage(player, "~o~KillList OFF");
					adminOption.KillList = 0;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_killlist Exception: " + ex.ToString());
		}
	}

	[Command("startpostavka")]
	public static void CMD_startpostavka(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "startpostavka"))
			{
				if (!NeptuneEvo.Jobs.Postavka.Repository.LegacySourcesEnabled)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Старая добыча материалов временно отключена. Используйте поставки в планшете армии.", 5000);
				}
				else
				{
					NeptuneEvo.Jobs.Postavka.Repository.StartCreateScheduler();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_startpostavka Exception: " + ex.ToString());
		}
	}

	[Command("redname")]
	public static void CMD_redname(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "redname"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			AdminOption adminOption = characterData.ConfigData.AdminOption;
			if (NeptuneEvo.AdminDuty.Repository.IsRedNameMandatory(characterData.AdminLVL))
			{
				if (!adminOption.RedName)
				{
					Trigger.SendChatMessage(player, "~r~Redname ON");
					player.SetSharedData("REDNAME", true);
					adminOption.RedName = true;
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Redname обязателен", 3000);
				}
			}
			else if (!adminOption.RedName)
			{
				Trigger.SendChatMessage(player, "~r~Redname ON");
				player.SetSharedData("REDNAME", true);
				adminOption.RedName = true;
			}
			else
			{
				Trigger.SendChatMessage(player, "~r~Redname OFF");
				player.ResetSharedData("REDNAME");
				adminOption.RedName = false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_redname Exception: " + ex.ToString());
		}
	}

	[Command("setaname")]
	public static void CMD_setaname(ExtPlayer player, int id, string newNick)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setaname"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (playerByID.GetCharacterData() == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					NeptuneEvo.AdminDuty.Repository.ChangeAdminNick(player, playerByID, newNick);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setaname Exception: " + ex.ToString());
		}
	}

	[Command("offsetaname")]
	public static void CMD_offsetaname(ExtPlayer player, string currentAdminNick, string newNick)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "offsetaname"))
			{
				NeptuneEvo.AdminDuty.Repository.ChangeAdminNickOffline(player, currentAdminNick, newNick);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offsetaname Exception: " + ex.ToString());
		}
	}

	[Command("hidenick")]
	public static void CMD_hidenick(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hidenick"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				if (!adminOption.HideNick)
				{
					Trigger.SendChatMessage(player, "~g~HideNick ON");
					player.SetSharedData("HideNick", true);
					adminOption.HideNick = true;
				}
				else
				{
					Trigger.SendChatMessage(player, "~g~HideNick OFF");
					player.ResetSharedData("HideNick");
					adminOption.HideNick = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_hidenick Exception: " + ex.ToString());
		}
	}

	[Command("hideme")]
	public static void CMD_hideme(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hideme"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				if (!adminOption.HideMe)
				{
					Trigger.SendChatMessage(player, "~g~Hide ON");
					adminOption.HideMe = true;
				}
				else
				{
					Trigger.SendChatMessage(player, "~g~Hide OFF");
					adminOption.HideMe = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_hideme Exception: " + ex.ToString());
		}
	}

	[Command("givetcoins")]
	public static void CMD_givetcoins(ExtPlayer player, int id, int amount)
	{
		try
		{
			Admin.sendTraceCoins(player, Main.GetPlayerByID(id), amount);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givetcoins Exception: " + ex.ToString());
		}
	}

	[Command("givetcoinsall")]
	public static void CMD_givetcoinsall(ExtPlayer player, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givetcoinsall"))
			{
				return;
			}
			if (amount < 1 || amount > 100000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выдать можно минимум 1 TC и максимум 100 000 TC.", 3000);
				return;
			}
			string adminName = player.Name.Replace('_', ' ');
			List<ExtPlayer> recipients = (from p in NeptuneEvo.Character.Repository.GetPlayers()
				where p.IsCharacterData() && p.GetAccountData() != null
				select p).ToList();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				foreach (ExtPlayer foreachPlayer in recipients)
				{
					if ((await UpdateData.TraceCoinsTryApplyAsync(foreachPlayer, amount, "Отправка TC", immediateSave: true).ConfigureAwait(continueOnCapturedContext: false)).Item1)
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(foreachPlayer, 101, LangFunc.GetText(LangType.Ru, DataName.TCIncome, amount, adminName), ServerTime.NowMsk);
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_givetcoinsall", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 519) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			NAPI.Chat.SendChatMessageToAll($"{CommandsAccess.AdminPrefixChat}{player.Name.Replace('_', ' ')} выдал всем игрокам {amount} Trace Coins.");
			GameLog.Admin(player.GetCharacterData()?.UUID, $"givetcoinsall({amount})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givetcoinsall Exception: " + ex.ToString());
		}
	}

	[Command("giveruble")]
	public static void CMD_giveruble(ExtPlayer player, int id, int amount)
	{
		try
		{
			Admin.sendRubleCoins(player, Main.GetPlayerByID(id), amount);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_giveruble Exception: " + ex.ToString());
		}
	}

	[Command("giverubleall")]
	public static void CMD_giverubleall(ExtPlayer player, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "giverubleall"))
			{
				return;
			}
			if (amount < 1 || amount > 25000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выдать можно минимум 1 RUB и максимум 25 000 RUB.", 3000);
				return;
			}
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!player2.IsCharacterData())
				{
					return;
				}
				AccountData accountData = player2.GetAccountData();
				if (accountData == null)
				{
					return;
				}
				int num = amount;
				if (accountData.RubleCoins + num < 0)
				{
					num = 0;
				}
				UpdateData.RubleCoins(player2, num, "Отправка RUB");
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player2, 101, $"Вы получили {amount} Trace Coins от {player.Name.Replace('_', ' ')}", ServerTime.NowMsk);
			}
			NAPI.Chat.SendChatMessageToAll($"{CommandsAccess.AdminPrefixChat}{player.Name.Replace('_', ' ')} выдал всем игрокам {amount} RUB.");
			GameLog.Admin(player.GetCharacterData()?.UUID, $"giverubleall({amount})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givetcoinsall Exception: " + ex.ToString());
		}
	}

	[Command("give_armor_skin")]
	public static void CMD_giveskin(ExtPlayer player, int id, int skinId)
	{
		try
		{
			Admin.sendArmorSkin(player, Main.GetPlayerByID(id), skinId);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_giveskin Exception: " + ex.ToString());
		}
	}

	[Command("give_frac_armor")]
	public static void CMD_give_frac_armor(ExtPlayer player, int id, int fractionId, int type)
	{
		try
		{
			Admin.giveFractionServiceArmor(player, Main.GetPlayerByID(id), fractionId, type != 0);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_give_frac_armor Exception: {arg}");
		}
	}

	[Command("check")]
	public static void CMD_checkProperety(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "check"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (playerByID.GetCharacterData() == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			List<string> list = new List<string>();
			House house = HouseManager.GetHouse(playerByID);
			if (house != null)
			{
				if (house.IsOwner(playerByID))
				{
					list.AddRange(VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0));
				}
				else
				{
					list.AddRange(VehicleManager.GetVehiclesCarNumberToPlayer(house.OwnerUuid));
					list.AddRange(VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0));
				}
			}
			else
			{
				list.AddRange(VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0));
			}
			if (Trigger.IsOnMainThread && list.Any((string n) => VehicleManager.NeedsVehicleLoadByNumber(n)))
			{
				int hopId = id;
				List<string> hopNumbers = list.Distinct().ToList();
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					foreach (string item in hopNumbers)
					{
						await VehicleManager.EnsureVehicleLoadedAsync(item).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						CMD_checkProperety(live, hopId);
					}, "CMD_checkProperety", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 658);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_checkProperety", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 654) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			foreach (Business ownedBusiness in BusinessManager.GetOwnedBusinesses(playerByID))
			{
				Trigger.SendChatMessage(player, $"Игрок владеет бизнесом {BusinessManager.BusinessTypeNames[ownedBusiness.Type]} (ID:{ownedBusiness.ID})");
			}
			House house2 = HouseManager.GetHouse(playerByID);
			if (house2 != null)
			{
				if (house2.IsOwner(playerByID))
				{
					Trigger.SendChatMessage(player, $"Игрок имеет недвижимость (ID{house2.ID}) стоимостью ${house2.Price} класса '{HouseManager.HouseTypeList[house2.Type].Name}'");
					{
						foreach (string item2 in VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0))
						{
							NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(item2);
							if (vehicleToNumber != null)
							{
								Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerHaveCar, vehicleToNumber.Model, item2));
							}
						}
						return;
					}
				}
				Trigger.SendChatMessage(player, $"Игрок заселен в дом (ID{house2.ID}) к {house2.Owner} стоимостью ${house2.Price} класса '{HouseManager.HouseTypeList[house2.Type].Name}'");
				foreach (string item3 in VehicleManager.GetVehiclesCarNumberToPlayer(house2.OwnerUuid))
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(item3);
					if (vehicleToNumber2 != null)
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerHaveCar, vehicleToNumber2.Model, item3));
					}
				}
				{
					foreach (string item4 in VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0))
					{
						NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber3 = VehicleManager.GetVehicleToNumber(item4);
						if (vehicleToNumber3 != null)
						{
							Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerHaveCar, vehicleToNumber3.Model, item4));
						}
					}
					return;
				}
			}
			Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PersonNoHome));
			foreach (string item5 in VehicleManager.GetVehiclesCarNumberToPlayer(playerByID.GetCharacterData()?.UUID ?? 0))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber4 = VehicleManager.GetVehicleToNumber(item5);
				if (vehicleToNumber4 != null)
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.PlayerHaveCar, vehicleToNumber4.Model, item5));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkProperety Exception: " + ex.ToString());
		}
	}

	[Command("mainhealth")]
	public static void CMD_mainHealth(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "mainhealth"))
			{
				string freezeReportPath = MainThreadFreezeWatchdog.FreezeReportPath;
				string arg = (File.Exists(freezeReportPath) ? freezeReportPath : "-");
				Trigger.SendChatMessage(player, Main.BuildIdentity);
				Trigger.SendChatMessage(player, $"mainhealth state={MainThreadFreezeWatchdog.State} mainHbAge={MainThreadFlightTracker.MainHeartbeatAgeMs()}ms " + $"flight={MainThreadFlightTracker.CurrentFlight()} taskQ={TaskQueue.Depth} busy={TaskQueue.BusyWorkers}/{TaskQueue.AliveWorkers} " + $"invQ={InventoryWriteChannel.Depth} freezeReport={arg}");
				Trigger.SendChatMessage(player, MainThreadDispatcher.FormatSummary());
				Trigger.SendChatMessage(player, MainThreadLagTracker.FormatSummary());
				Trigger.SendChatMessage(player, MainThreadLagTracker.FormatTopQueueSources());
				Trigger.SendChatMessage(player, MainThreadLagTracker.FormatTopDurationSources());
				Trigger.SendChatMessage(player, InventoryWriteChannel.FormatMetrics());
				Trigger.SendChatMessage(player, LatestSqlWrites.Metrics + " " + DonateCurrency.Metrics + $" saveReview={DisconnectSaveJournal.ReviewCount}");
				Trigger.SendChatMessage(player, $"sms pending={SmsPersistence.PendingCount} " + AdvertisementSubmissionStore.Metrics + " " + DurableDisconnectSave.FormatMetrics() + " " + NeptuneEvo.Businesses.History.Repository.PersistenceMetrics + " " + NeptuneEvo.Atms.History.Repository.PersistenceMetrics);
				Trigger.SendChatMessage(player, $"logs consoleDropped={nLog.DroppedConsoleEntries} sqlPending={GameLog.PendingSqlLogs} sqlRejected={GameLog.RejectedSqlLogs} minigameRejected={MinigamesLogger.RejectedCount} minigameUnconfirmed={MinigamesLogger.LostOnSqlFailure}");
				Trigger.SendChatMessage(player, $"snap players staleMax={PlayerWorldSnapshotCache.MaxObservedStaleMs}ms {PlayerWorldSnapshotCache.FormatStaleDistribution()} " + $"veh gen={VehicleWorldSnapshotCache.Generation} count={VehicleWorldSnapshotCache.Count} age={Math.Max(0L, Environment.TickCount64 - VehicleWorldSnapshotCache.CapturedAtTick)}ms staleMax={VehicleWorldSnapshotCache.MaxObservedStaleMs}ms " + VehicleWorldSnapshotCache.FormatStaleDistribution() + " " + $"online encode={PlayersOnlineSync.LastEncodeMs}ms http={PlayersOnlineSync.LastHttpMs}ms publishAge={PlayersOnlineSync.LastPublishAgeMs}ms");
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"CMD_mainHealth Exception: {arg2}");
		}
	}

	[Command("softcheck")]
	public static void CMD_softcheck(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "softcheck"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					NeptuneEvo.Core.Softcheck.Controller.Open(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_softcheck Exception: " + ex.ToString());
		}
	}

	[Command("resethaircd")]
	public static void CMD_resethaircd(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "resethaircd"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			SessionData sessionData = playerByID.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка получения данных игрока", 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			DateTime lastHairChangeTime = (sessionData.LastHairChangeTime = DateTime.MinValue);
			if (characterData2 != null)
			{
				characterData2.LastHairChangeTime = lastHairChangeTime;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"КД на смену прически для игрока {playerByID.Name} ({playerByID.Value}) сброшено", 3000);
			Notify.Send(playerByID, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор сбросил КД на смену прически", 3000);
			GameLog.Admin(characterData.UUID, "resethaircd", characterData2?.UUID);
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) сбросил КД на смену прически для {playerByID.Name} ({playerByID.Value})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_resethaircd Exception: " + ex.ToString());
		}
	}

	[Command("id")]
	public static void CMD_checkId(ExtPlayer player, string target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "id"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (int.TryParse(target, out var result))
			{
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					CharacterData characterData2 = player2.GetCharacterData();
					if (characterData2 != null && player2.Value == result)
					{
						if (!CommandsAccess.RankAtLeast(characterData2.AdminLVL, "admin_chat_senior_min") || !characterData2.ConfigData.AdminOption.HideMe || characterData2.AdminLVL <= characterData.AdminLVL)
						{
							Trigger.SendChatMessage(player, $"ID: {player2.Value} | {player2.Name}");
							return;
						}
						break;
					}
				}
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId));
				return;
			}
			int num = 0;
			if (target.Length < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Name3Symb), 3000);
				return;
			}
			foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				CharacterData characterData3 = player3.GetCharacterData();
				if (characterData3 != null && player3.Name.ToUpper().Contains(target.ToUpper()) && (!CommandsAccess.RankAtLeast(characterData3.AdminLVL, "admin_chat_senior_min") || !characterData3.ConfigData.AdminOption.HideMe || characterData3.AdminLVL <= characterData.AdminLVL))
				{
					Trigger.SendChatMessage(player, $"ID: {player3.Value} | {player3.Name}");
					num++;
				}
			}
			if (num == 0)
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.CantFindMan));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkId Exception: " + ex.ToString());
		}
	}

	[Command("setdim")]
	public static void CMD_setDim(ExtPlayer player, int id, int dim)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setdim"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			SessionData sessionData = playerByID.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData2 = playerByID.GetCharacterData();
				if (characterData2 == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (sessionData.TestDriveVehicle != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerOnTestDrive), 3000);
				}
				else if (characterData2.InsideHouseID == -1 || characterData2.AdminLVL != 0)
				{
					TeleportDetectMonitor.ChangeDimensionArmed(playerByID, (uint)dim);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выставил Dimension({dim}) {playerByID.Name} ({playerByID.Value})");
					GameLog.Admin(characterData.UUID, $"setDim({dim})", characterData2.UUID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setDim Exception: " + ex.ToString());
		}
	}

	[Command("checkdim")]
	public static void CMD_checkDim(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "checkdim"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
					return;
				}
				if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
					return;
				}
				GameLog.Admin(player.GetCharacterData()?.UUID, "checkDim", playerByID.GetCharacterData()?.UUID);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerDimIs, UpdateData.GetPlayerDimension(playerByID).ToString()), 4000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkDim Exception: " + ex.ToString());
		}
	}

	[Command("setbizmafia")]
	public static void CMD_setBizMafia(ExtPlayer player, int mafia)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setbizmafia"))
			{
				int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessAction);
				Business value;
				if (dataToEnum == -99)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotOnBiz), 3000);
				}
				else if (mafia >= 10 && mafia <= 13 && BusinessManager.BizList.TryGetValue(dataToEnum, out value) && value != null)
				{
					value.Mafia = mafia;
					value.UpdateLabel();
					GameLog.Admin(player.GetCharacterData()?.UUID, $"setBizMafia({value.ID},{mafia})");
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MafiaOwnsBiz, mafia, value.ID), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setBizMafia Exception: " + ex.ToString());
		}
	}

	[Command("newsimcard", GreedyArg = true)]
	public static void CMD_newsimcard(ExtPlayer player, string args)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "newsimcard"))
			{
				return;
			}
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || !CommandArgs.TryTakeInt(array, ref index, out var value2) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /newsimcard [ID игрока] [номер]");
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (NeptuneEvo.Players.Phone.Sim.Repository.Contains(value2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NumberExists), 3000);
				return;
			}
			NeptuneEvo.Chars.Repository.AddNewItem(playerByID, $"char_{characterData.UUID}", "inventory", ItemId.SimCard, 1, value2.ToString());
			GameLog.Admin(player.GetCharacterData()?.UUID, $"newsim({value2})", characterData.UUID);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NewvNum, playerByID.Name, value2), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_newsimcard Exception: " + ex.ToString());
		}
	}

	[Command("takeoffbiz")]
	public static void CMD_takeOffBusiness(ExtPlayer admin, int bizid, bool byaclear = false)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(admin, "takeoffbiz") || !BusinessManager.BizList.TryGetValue(bizid, out Business value) || value == null)
			{
				return;
			}
			string owner = value.Owner;
			ExtPlayer extPlayer = ((value.OwnerUuid > 0) ? Main.GetPlayerByUUID(value.OwnerUuid) : ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(owner)));
			if ((extPlayer == null || extPlayer.GetCharacterData() == null) && value.OwnerUuid <= 0 && (owner == null || !Main.IsKnownPlayerName(owner)))
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			int targetUuid = ((value.OwnerUuid > 0) ? value.OwnerUuid : ((owner != null && Main.TryGetUuidByName(owner, out var uuid)) ? uuid : 0));
			if (targetUuid <= 0)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			long compensation = Convert.ToInt64((double)value.SellPrice * 0.8);
			int bizId = value.ID;
			string ownerName = owner;
			bool doAdminLog = !byaclear;
			int? adminUuid = admin.GetCharacterData()?.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = false;
				try
				{
					ok = await PropertyOwnershipStore.TryCommitAsync($"biz:admin-take:{bizId}:{targetUuid}", OwnershipAssetKind.business, bizId, targetUuid, 0, "admin_takeoff", null, (compensation > 0) ? new PropertyEconomyCreditSpec?(new PropertyEconomyCreditSpec($"biz:admin-take:{bizId}:{targetUuid}", "character", targetUuid, compensation, "biz_admin_take")) : ((PropertyEconomyCreditSpec?)null)).ConfigureAwait(continueOnCapturedContext: false);
					if (ok && compensation > 0)
					{
						await EconomyLedger.DrainCharacterAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				if (!ok)
				{
					EconomyIntegrityDiagnostics.AlertOperational("biz_takeoff_failed", $"biz={bizId} uuid={targetUuid} amount={compensation}");
					Trigger.SetMainTask(() =>
					{
						Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отобрать бизнес", 5000);
					}, "CMD_takeOffBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1071);
				}
				else
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (BusinessManager.BizList.TryGetValue(bizId, out Business value2) && value2 != null)
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(targetUuid);
								if (playerByUUID != null && playerByUUID.IsCharacterData())
								{
									Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminRejectBiz), 3000);
								}
								if (NeptuneEvo.MoneySystem.Bank.Get(value2.BankID) != null)
								{
									NeptuneEvo.MoneySystem.Bank.SetBalance(value2.BankID, 0L);
								}
								MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, bizId, targetUuid);
								NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<House>(), new List<Business> { value2 });
								GameLog.Money("server", $"player({targetUuid})", compensation, $"takeoffBiz({bizId})");
								Notify.Send(admin, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouRejectBiz, ownerName), 3000);
								if (doAdminLog)
								{
									GameLog.Admin(adminUuid, $"takeoffBiz({bizId})");
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"CMD_takeOffBusiness clear Exception: {arg}");
						}
					}, "CMD_takeOffBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1079);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_takeOffBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1036) != TaskQueueAdmitResult.Accepted && extPlayer != null)
			{
				Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_takeOffBusiness Exception: " + ex.ToString());
		}
	}

	[Command("MoneyMultiplier")]
	public static void CMD_MoneyMultiplier(ExtPlayer player, int multi)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "MoneyMultiplier"))
			{
				if (multi < 1 || multi > 5)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Возможно установить только от 1 до 5", 3000);
					return;
				}
				Main.ServerSettings.MoneyMultiplier = multi;
				GameLog.Admin(player.GetCharacterData()?.UUID, $"MoneyMultiplier({multi})");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"MoneyMultiplier изменен на {multi}", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_MoneyMultiplier Exception: " + ex.ToString());
		}
	}

	[Command("expmultiplier")]
	public static void CMD_expmultiplier(ExtPlayer player, int multi)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "expmultiplier"))
			{
				if (multi < 1 || multi > 5)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Возможно установить только от 1 до 5", 3000);
					return;
				}
				Main.ServerSettings.ExpMultiplier = multi;
				GameLog.Admin(player.GetCharacterData()?.UUID, $"expMultiplier({multi})");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"ExpMultiplier изменен на {multi}", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_expmultiplier Exception: " + ex.ToString());
		}
	}

	[Command("offdelfrac")]
	public static void CMD_offlineDelFraction(ExtPlayer player, string name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offdelfrac", (string resolved) =>
			{
				CMD_offlineDelFraction(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offdelfrac"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.PlayerUUIDs.TryGetValue(name, out var uuid))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			int actorId = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int actorUuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 15000);
				FractionMemberData member = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(actorId, generation, out ExtPlayer player2) && player2.GetUUID() == actorUuid && CommandsAccess.CanUseCmd(player2, "offdelfrac"))
					{
						if (member == null)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет фракции", 3000);
						}
						else if (!NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(member.Id, uuid, isBdDell: true, null, member))
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять фракцию, попробуйте ещё раз", 3000);
						}
						else
						{
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы уволили игрока " + name + " из фракции", 3000);
							GameLog.Admin(actorUuid, "delfrac", uuid);
							Admin.AdminsLog(player2.GetCharacterData().AdminLVL, $"{player2.Name} ({player2.Value}) уволил из фракции {name}", 2, "#FFB833", highRankActionHide: true, 8);
						}
					}
				}, budget.Token, "CMD_offlineDelFraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1193).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_offlineDelFraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1189) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_offlineDelFraction Exception: {arg}");
		}
	}

	[Command("delobj")]
	public static void CMD_removeObject(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "delobj"))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.AdminData.IsRemoveObject = true;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Следующий подобранный предмет будет в бане", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_removeObject Exception: " + ex.ToString());
		}
	}

	[Command("unwarn")]
	public static void CMD_unwarnTarget(ExtPlayer player, string target)
	{
		if (CommandsAccess.CanUseCmd(player, "unwarn"))
		{
			if (int.TryParse(target, out var result) && Main.GetPlayerByID(result).IsCharacterData())
			{
				CMD_unwarn(player, result);
			}
			else
			{
				CMD_offunwarn(player, target);
			}
		}
	}

	public static void CMD_unwarn(ExtPlayer player, int id)
	{
		if (CommandsAccess.CanUseCmd(player, "unwarn"))
		{
			CharacterData characterData = Main.GetPlayerByID(id)?.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок с этим ID не найден", 3000);
				return;
			}
			string text = characterData.FirstName + "_" + characterData.LastName;
			Main.PlayerNames.TryAdd(characterData.UUID, text);
			Main.PlayerUUIDs[text] = characterData.UUID;
			UnwarnResolved(player, characterData.UUID);
		}
	}

	[Command("offunwarn")]
	public static void CMD_offunwarn(ExtPlayer player, string targetName)
	{
		if (!AdminTargetLookup.Prepare(player, targetName, "offunwarn", (string resolved) =>
		{
			CMD_offunwarn(player, resolved);
		}) && Main.TryGetUuidByName(targetName, out var uuid))
		{
			UnwarnResolved(player, uuid);
		}
	}

	private static void UnwarnResolved(ExtPlayer player, int uuid)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			string text = AdminUuidActions.UnwarnByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), uuid);
			string msg = text switch
			{
				"target_changed" => "Предупреждения цели изменились. Повторите команду", 
				"no_warn" => "У игрока нет варнов", 
				null => "Предупреждение снято", 
				_ => "Не удалось снять предупреждение. Проверьте цель и повторите команду", 
			};
			Notify.Send(player, (text != null) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, msg, 5000);
		}
	}

	[Command("respawncars")]
	public static void CMD_RespawnAllVehicles(ExtPlayer player)
	{
		if (!CommandsAccess.CanUseCmd(player, "respawnallvehicles"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно прав для выполнения этой команды.", 3000);
		}
		else
		{
			Admin.RespawnAllUnoccupiedVehiclesWithDelay(3);
		}
	}

	[Command("spvehs")]
	public static void CMD_respawnCars(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "spvehs"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<(ExtVehicle Veh, VehicleLocalData? Data)> list = (from v in NAPI.Pools.GetAllVehicles()
				select ExtVehicle.FromVehicle(v) into v
				select (Veh: v, Data: (v != null) ? v.GetVehicleLocalData() : null) into x
				where x.Veh != null && x.Data != null && (x.Data.Access == VehicleAccess.Fraction || x.Data.Access == VehicleAccess.Organization || x.Data.Access == VehicleAccess.DeliveryGang || x.Data.Access == VehicleAccess.DeliveryMafia || x.Data.Access == VehicleAccess.DeliveryBike || x.Data.Access == VehicleAccess.Admin) && x.Data.Occupants.Count == 0
				select x).ToList();
			int num = 0;
			foreach (var (extVehicle, vehicleLocalData) in list)
			{
				if (extVehicle == null || vehicleLocalData == null)
				{
					continue;
				}
				switch (vehicleLocalData.Access)
				{
				case VehicleAccess.Fraction:
					Admin.RespawnFractionCar(extVehicle);
					num++;
					break;
				case VehicleAccess.Admin:
				case VehicleAccess.DeliveryGang:
				case VehicleAccess.DeliveryMafia:
				case VehicleAccess.DeliveryBike:
					VehicleStreaming.DeleteVehicle(extVehicle);
					num++;
					break;
				case VehicleAccess.Organization:
				{
					if (Ticket.IsVehicleTickets(vehicleLocalData.NumberPlate, VehicleTicketType.Organization))
					{
						break;
					}
					int fraction = vehicleLocalData.Fraction;
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(fraction);
					if (organizationData == null)
					{
						break;
					}
					int petrol = vehicleLocalData.Petrol;
					float dirt = 0f;
					VehicleLocalStateData vehicleLocalStateData = extVehicle.GetVehicleLocalStateData();
					if (vehicleLocalStateData != null)
					{
						dirt = vehicleLocalStateData.Dirt;
					}
					VehicleStreaming.DeleteVehicle(extVehicle);
					OrganizationVehicleData organizationVehicleData = organizationData.Vehicles[vehicleLocalData.NumberPlate];
					if (organizationVehicleData.garageId < 0 || organizationVehicleData.garageId >= 15)
					{
						Log.Write($"Commands Spvehs Exception: Invalid garageId {organizationVehicleData.garageId} for vehicle {vehicleLocalData.NumberPlate}");
						break;
					}
					uint hashKey = NAPI.Util.GetHashKey(organizationVehicleData.model);
					Vector3 pos = NeptuneEvo.Organizations.Manager.GaragePositions[organizationVehicleData.garageId];
					float rot = NeptuneEvo.Organizations.Manager.GarageRotations[organizationVehicleData.garageId];
					string numberPlate = vehicleLocalData.NumberPlate;
					int dimension = NeptuneEvo.Organizations.Manager.DefaultDimension + fraction;
					int fr = fraction;
					int rank = organizationVehicleData.rank;
					ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(hashKey, pos, rot, 0, 0, numberPlate, byte.MaxValue, locked: true, engine: false, (uint)dimension, petrol, -1, cm: false, cd: false, cmk: false, "NONE", VehicleAccess.OrganizationGarage, fr, -1, JobsId.None, dirt, rank);
					if (extVehicle2 != null && organizationVehicleData.customization != null)
					{
						VehicleManager.OrgApplyCustomization(extVehicle2, organizationVehicleData.customization);
					}
					num++;
					break;
				}
				}
			}
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) отправил все машины на спавн ({num} шт.)");
			GameLog.Admin(player.GetCharacterData()?.UUID, "spvehs");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_respawnCar Exception: " + ex.ToString());
		}
	}

	[Command("spveh")]
	public static void CMD_respawnCar(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "spveh"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				switch (vehicleLocalData.Access)
				{
				case VehicleAccess.Fraction:
					Admin.RespawnFractionCar(extVehicle);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) отправил машину на спавн ({extVehicle.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, "spveh");
					break;
				case VehicleAccess.DeliveryGang:
				case VehicleAccess.DeliveryMafia:
				case VehicleAccess.DeliveryBike:
					VehicleStreaming.DeleteVehicle(extVehicle);
					break;
				default:
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт нельзя отправить на спавн.", 3000);
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_respawnCar Exception: " + ex.ToString());
		}
	}

	[Command("spvehid")]
	public static void CMD_respawnCarID(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "spvehid"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.Id != id)
				{
					continue;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
				if (extVehicle == null)
				{
					continue;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null)
				{
					if (vehicleLocalData.Access == VehicleAccess.Fraction)
					{
						Admin.RespawnFractionCar(extVehicle);
						Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) отправил машину на спавн ({extVehicle.Value})");
						GameLog.Admin(player.GetCharacterData()?.UUID, "spvehid");
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт нельзя отправить на спавн.", 3000);
					}
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_respawnCarID Exception: " + ex.ToString());
		}
	}

	[Command("promo_status")]
	public static void CMD_GetMyPromo(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			KeyValuePair<string, Main.PromoCodesData> keyValuePair = Main.PromoCodes.FirstOrDefault((KeyValuePair<string, Main.PromoCodesData> p) => p.Value != null && p.Value.CreatorUUID == characterData.UUID);
			if (keyValuePair.Value == null || string.IsNullOrEmpty(keyValuePair.Key))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Промокода, который привязан к Вашему персонажу, не найдено", 3000);
				return;
			}
			string promoKey = keyValuePair.Key;
			Main.PromoCodesData pcdata = keyValuePair.Value;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					ulong used = await PromoCodesService.ReadUsedAsync(promoKey).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (used != 0)
						{
							lock (Main.PromoCodes)
							{
								if (Main.PromoCodes.TryGetValue(promoKey, out Main.PromoCodesData value) && value != null)
								{
									value.UsedTimes = used;
								}
							}
						}
						else
						{
							used = pcdata.UsedTimes;
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Ваш промокод использовали {used} раз.", 10000);
						switch (pcdata.RewardVipLvl)
						{
						case 1:
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Бонусы: Bronze на {pcdata.RewardVipDays} дней, {pcdata.RewardMoney}$.", 10000);
							break;
						case 2:
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Бонусы: Silver на {pcdata.RewardVipDays} дней, {pcdata.RewardMoney}$.", 10000);
							break;
						case 3:
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Бонусы: Gold на {pcdata.RewardVipDays} дней, {pcdata.RewardMoney}$.", 10000);
							break;
						case 4:
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Бонусы: Platinum на {pcdata.RewardVipDays} дней, {pcdata.RewardMoney}$.", 10000);
							break;
						default:
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Бонусы: {pcdata.RewardMoney}$.", 10000);
							break;
						}
						if (pcdata.DonatePercent != 0.0)
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Помимо прочего Вы получаете {pcdata.DonatePercent * 100.0}% от доната в виде Trace Coins на аккаунт {pcdata.DonateAccountId}, когда игрок с Вашим промо-кодом пополнит свой счёт (Пример: при 1% за пополнение игроком 100TC Вы получите 1TC).", 15000);
							if (pcdata.DonateReceivedByStreamer != 0L)
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"За всё время Вы получили {pcdata.DonateReceivedByStreamer} Trace Coins за других игроков.", 15000);
							}
						}
					}, "CMD_GetMyPromo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1484).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"CMD_GetMyPromo Task Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_GetMyPromo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1479) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GetMyPromo Exception: " + ex.ToString());
		}
	}

	[Command("promo")]
	public static void CMD_PromoActivate(ExtPlayer player, string code)
	{
		try
		{
			string text = code?.Trim() ?? "";
			if (text.Length == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код.", 3000);
				return;
			}
			string text2 = NeptuneEvo.Players.Phone.Messages.PromoCode.Repository.Enter(player, text);
			if (!string.IsNullOrEmpty(text2))
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text2, 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_PromoActivate Exception: " + ex.ToString());
		}
	}

	[Command("bonuscode")]
	public static void CMD_BonusCode(ExtPlayer player, string code)
	{
		try
		{
			string text = code?.Trim() ?? "";
			if (text.Length == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите код.", 3000);
			}
			else
			{
				PromoCodesService.CheckMyBonusCode(player, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_BonusCode Exception: " + ex.ToString());
		}
	}

	[Command("promosync")]
	public static void CMD_PromocmdSync(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "promosync"))
			{
				int playerId = player.Value;
				int gen = player.SessionData?.SessionGeneration ?? 0;
				bool requireGen = player.SessionData != null;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await SyncThread.PromoSync();
					Trigger.SetMainTask(() =>
					{
						try
						{
							foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
							{
								try
								{
									CharacterData characterData = player3.GetCharacterData();
									if (characterData != null)
									{
										if (Main.Media.Contains(characterData.UUID))
										{
											player3.SetSharedData("IS_MEDIA", true);
										}
										else
										{
											player3.SetSharedData("IS_MEDIA", false);
										}
									}
								}
								catch (Exception ex2)
								{
									Log.Write("PromoSync Task Foreach Exception: " + ex2.ToString());
								}
							}
						}
						catch (Exception ex3)
						{
							Log.Write("PromoSync Task Exception: " + ex3.ToString());
						}
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Промокоды перезагружены успешно!", 3000);
						}
					}, "CMD_PromocmdSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1591);
				}, -1, default, 300000, TaskQueueWorkPolicy.ExecuteAll, "CMD_PromocmdSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1588) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("CMD_PromocmdSync SetDefaultTask admit rejected");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_PromocmdSync Exception: " + ex.ToString());
		}
	}

	[Command("bonussync")]
	public static void CMD_BonuscmdSync(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "bonussync") && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await SyncThread.BonusSync();
				Trigger.SetMainTask(() =>
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Бонус коды перезагружены успешно!", 3000);
				}, "CMD_BonuscmdSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1636);
			}, -1, default, 300000, TaskQueueWorkPolicy.ExecuteAll, "CMD_BonuscmdSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1633) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("CMD_BonuscmdSync SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_BonuscmdSync Exception: " + ex.ToString());
		}
	}

	[Command("forbessync")]
	public static void CMD_ForbesSync(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "forbessync"))
			{
				if (NeptuneEvo.Players.Phone.Forbes.Repository.UpdateData(force: true))
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Обновление Forbes запущено.", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Forbes недоступен: функция выключена или пересчёт уже выполняется.", 5000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ForbesSync Exception: " + ex.ToString());
		}
	}

	[Command("ecosync")]
	public static void CMD_EconomySync(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "ecosync"))
			{
				Economy.Init();
				Economy.ApplyJobPayoutNorms();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно перезагрузили экономику сервера из базы данных.", 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_EconomySync Exception: " + ex.ToString());
		}
	}

	[Command("fsetcmd")]
	public static void CMD_FracCmdSync(ExtPlayer player, string cmd, byte fractionId, byte access)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "fsetcmd"))
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
			if (fractionData == null || access <= 0 || access > fractionData.Ranks.Count)
			{
				return;
			}
			if (Configs.FractionWeapons.TryGetValue(fractionId, out Dictionary<string, int> fractionWeapons) && fractionWeapons.ContainsKey(cmd))
			{
				fractionWeapons[cmd] = access;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Fractionaccess.Where((Fractionaccesses v) => v.Fraction == fractionId).Set((Fractionaccesses v) => v.Weapons, JsonConvert.SerializeObject(fractionWeapons)).UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_FracCmdSync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1709) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Commands SetDefaultTask admit rejected");
				}
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы установили новый уровень доступа ({access}) на оружие/патроны {cmd}", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такого доступа не найдено в этой фракции", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_FracCmdSync Exception: " + ex.ToString());
		}
	}

	[Command("setcolour")]
	public static void CMD_setTerritoryColor(ExtPlayer player, int gangid)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setcolour"))
			{
				return;
			}
			ExtColShapeData data = CustomColShape.GetData(player, ColShapeEnums.GangZone);
			if (data == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не находитесь ни на одном из регионов", 3000);
				return;
			}
			int index = data.Index;
			if (!GangsCapture.gangPointsColor.ContainsKey(gangid))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Банды с таким ID нет", 3000);
				return;
			}
			GangsCapture.GangPoint gangPoint = GangsCapture.GangPoints[index];
			gangPoint.GangOwner = gangid;
			gangPoint.Save();
			ClientEvents.setZoneColorForAll(gangPoint.ID, GangsCapture.gangPointsColor[gangid]);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Теперь территорией №{index} владеет {NeptuneEvo.Fractions.Manager.GetName(gangid) ?? $"Frac#{gangid}"}", 3000);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"setColour({index},{gangid})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setTerritoryColor Exception: " + ex.ToString());
		}
	}

	[Command("sc")]
	public static void CMD_setClothes(ExtPlayer player, int id, int draw, int texture)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "sc"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			bool gender = characterData.Gender;
			ConcurrentDictionary<int, ClothesData> concurrentDictionary = null;
			switch (id)
			{
			case 1:
				concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Masks];
				if (concurrentDictionary.ContainsKey(draw))
				{
					draw = concurrentDictionary[draw].Variation;
				}
				break;
			case 4:
				concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Legs];
				if (concurrentDictionary.ContainsKey(draw))
				{
					draw = concurrentDictionary[draw].Variation;
				}
				break;
			case 6:
				concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Shoes];
				if (concurrentDictionary.ContainsKey(draw))
				{
					draw = concurrentDictionary[draw].Variation;
				}
				break;
			case 7:
				concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Accessories];
				if (concurrentDictionary.ContainsKey(draw))
				{
					draw = concurrentDictionary[draw].Variation;
				}
				break;
			case 11:
				concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Tops];
				if (concurrentDictionary.ContainsKey(draw))
				{
					draw = concurrentDictionary[draw].Variation;
				}
				break;
			}
			ClothesComponents.SetSpecialClothes(player, id, draw, texture);
			ClothesComponents.UpdateClothes(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setClothes Exception: " + ex.ToString());
		}
	}

	[Command("sac")]
	public static void CMD_setAccessories(ExtPlayer player, int id, int draw, int texture)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "sac"))
			{
				if (draw > -1)
				{
					ClothesComponents.SetSpecialAccessories(player, id, draw, texture);
				}
				else
				{
					ClothesComponents.ClearAccessory(player, id);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setAccessories Exception: " + ex.ToString());
		}
	}

	[Command("checkwanted")]
	public static void CMD_checkwanted(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "checkwanted"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			int num = ((characterData.WantedLVL != null) ? characterData.WantedLVL.Level : 0);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Кол-во звёзд - {num}", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkwanted Exception: " + ex.ToString());
		}
	}

	[Command("fixcar")]
	public static void CMD_fixcar(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "fixcar"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && player.IsInVehicle && !(player.Vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null) && extVehicle.Exists)
				{
					VehicleManager.RepairCar(extVehicle);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) починил машину ({extVehicle.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, "fixcar");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fixcar Exception: " + ex.ToString());
		}
	}

	[Command("fixcarid")]
	public static void CMD_fixcarID(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "fixcarid"))
			{
				return;
			}
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /fixcarid [ID транспорта]");
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
				if (!(extVehicle == null) && extVehicle.Value == value)
				{
					VehicleManager.RepairCar(extVehicle);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) починил машину по ID ({extVehicle.Value})");
					GameLog.Admin(player.GetCharacterData()?.UUID, $"fixcarid({value})");
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fixcarID Exception: " + ex.ToString());
		}
	}

	private static bool TryResolveAdminOnlineTarget(ExtPlayer player, int id, string inspectLabel, out ExtPlayer? target)
	{
		target = Main.GetPlayerByID(id);
		if (target == null || !target.IsCharacterData())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			return false;
		}
		if (target == player)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		CharacterData characterData2 = target.GetCharacterData();
		if (characterData == null || characterData2 == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			return false;
		}
		if (CommandsAccess.RankAtLeast(characterData2.AdminLVL, "admin_chat_senior_min") && characterData2.ConfigData.AdminOption.HideMe && characterData.AdminLVL < characterData2.AdminLVL)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			Notify.Send(target, NotifyType.Alert, NotifyPosition.BottomCenter, $"{player.Name} ({player.Value}) попытался посмотреть {inspectLabel}", 3000);
			return false;
		}
		return true;
	}

	private static void OpenOnlineInventoryInspect(ExtPlayer player, ExtPlayer target, string adminLogMessage)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null)
		{
			return;
		}
		sessionData.LookingStats = true;
		try
		{
			NeptuneEvo.Chars.Repository.InitInventory(player, target);
			ClientEvents.client_inventory_Open(player);
			Admin.AdminLog(characterData.AdminLVL, adminLogMessage);
		}
		catch (Exception ex)
		{
			sessionData.LookingStats = false;
			Log.Write("OpenOnlineInventoryInspect Exception: " + ex.ToString());
		}
	}

	[Command("offcheckinv")]
	public static void CMD_showPlayerOffCheckInv(ExtPlayer player, string Name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, Name, "offcheckinv", (string resolved) =>
			{
				CMD_showPlayerOffCheckInv(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offcheckinv"))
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
			if (!Main.IsKnownPlayerName(Name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(Name);
			if (extPlayer != null)
			{
				CMD_showPlayerCheckInv(player, extPlayer.Value);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок с такими именем был онлайн, поэтому offcheckinv заменён на checkinv", 3000);
				return;
			}
			Trigger.SetTask(() =>
			{
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "SELECT * FROM characters WHERE uuid=@val0"
				};
				mySqlCommand.Parameters.AddWithValue("@val0", Main.PlayerUUIDs[Name]);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрока с именем " + Name + " нет в системе", 3000);
					return;
				}
				int uuid = NeptuneEvo.Utils.Repository.SafeConvert(dataTable.Rows[0]["uuid"], 0);
				sessionData.LookingStats = true;
				try
				{
					NeptuneEvo.Chars.Repository.SendOfflineInventoryInspect(player, uuid, Name);
					Admin.AdminLog(characterData.AdminLVL, $"{sessionData.Name} ({sessionData.Value}) смотрит offline инвентарь {Name}");
				}
				catch (Exception ex2)
				{
					sessionData.LookingStats = false;
					Log.Write("CMD_showPlayerOffCheckInv Exception: " + ex2.ToString());
				}
			}, "CMD_showPlayerOffCheckInv", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 1985);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_showPlayerOffCheckInv Exception: " + ex.ToString());
		}
	}

	[Command("checkinv")]
	public static void CMD_showPlayerCheckInv(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "checkinv") && player.GetSessionData() != null && TryResolveAdminOnlineTarget(player, id, "ваш инвентарь (/checkinv)", out ExtPlayer target) && !(target == null))
			{
				OpenOnlineInventoryInspect(player, target, $"{player.Name} ({player.Value}) смотрит инвентарь {target.Name} ({target.Value})");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_showPlayerCheckInv Exception: " + ex.ToString());
		}
	}

	[Command("stats")]
	public static void CMD_showPlayerStats(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "stats") && player.GetSessionData() != null)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && TryResolveAdminOnlineTarget(player, id, "Вашу статистику (/stats)", out ExtPlayer target) && !(target == null))
				{
					NeptuneEvo.Chars.Repository.SendAdminIpadStats(player, target);
					Admin.AdminLog(characterData.AdminLVL, $"{player.GetName()} ({player.Value}) смотрит статистику {target.GetName()} ({target.Value})");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_showPlayerStats Exception: " + ex.ToString());
		}
	}

	[Command("offstats")]
	public static void CMD_showPlayerOffStats(ExtPlayer player, string Name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, Name, "offstats", (string resolved) =>
			{
				CMD_showPlayerOffStats(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offstats"))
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
			if (!Main.IsKnownPlayerName(Name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(Name);
			if (extPlayer != null)
			{
				CMD_showPlayerStats(player, extPlayer.Value);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок с такими именем был онлайн, поэтому offstats заменён на stats", 3000);
				return;
			}
			Trigger.SetTask(() =>
			{
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "SELECT * FROM characters WHERE uuid=@val0"
				};
				mySqlCommand.Parameters.AddWithValue("@val0", Main.PlayerUUIDs[Name]);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable == null || dataTable.Rows.Count == 0)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрока с именем " + Name + " нет в системе", 3000);
				}
				else
				{
					DataRow dataRow = dataTable.Rows[0];
					int uuid = NeptuneEvo.Utils.Repository.SafeConvert(dataRow["uuid"], 0);
					NeptuneEvo.Chars.Repository.SendAdminIpadStatsOffline(player, dataRow, uuid);
					Admin.AdminLog(characterData.AdminLVL, $"{sessionData.Name} ({sessionData.Value}) смотрит offline статистику {Name}");
				}
			}, "CMD_showPlayerOffStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2093);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_showPlayerOffStats Exception: " + ex.ToString());
		}
	}

	[Command("admins")]
	public static void CMD_AllAdmins(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "admins"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Trigger.SendChatMessage(player, "=== ADMINS ONLINE ===");
			DateTime now = DateTime.Now;
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				SessionData sessionData = item.GetSessionData();
				if (sessionData == null)
				{
					continue;
				}
				CharacterData characterData2 = item.GetCharacterData();
				if (characterData2 != null && CommandsAccess.RankAtLeast(characterData2.AdminLVL, "listed_admin_min") && (!CommandsAccess.RankAtLeast(characterData2.AdminLVL, "admin_chat_senior_min") || !characterData2.ConfigData.AdminOption.HideMe || characterData2.AdminLVL <= characterData.AdminLVL))
				{
					string text = "";
					AfkData afkData = sessionData.AfkData;
					if (afkData.IsAfk)
					{
						text = $"[AFK {(now - afkData.Time).Minutes + 1} мин]";
					}
					string text2 = "";
					if (sessionData.AdminDuty)
					{
						text2 = $"[duty {sessionData.AdminDutyActiveMinutes}m]";
					}
					Trigger.SendChatMessage(player, $"[{item.Value}] {item.Name} - {characterData2.AdminLVL} {text}{text2}");
				}
			}
			Trigger.SendChatMessage(player, "=== ADMINS ONLINE ===");
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверяет список администрации в сети");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_AllAdmins Exception: " + ex.ToString());
		}
	}

	[Command("admintime", GreedyArg = true)]
	public static void CMD_AdminTime(ExtPlayer player, string args = "")
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "admintime"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int targetUuid = characterData.UUID;
			string displayName = player.Name;
			ExtPlayer extPlayer = player;
			if (!string.IsNullOrWhiteSpace(args))
			{
				string text = args.Trim();
				extPlayer = null;
				if (int.TryParse(text, out var result))
				{
					ExtPlayer playerByID = Main.GetPlayerByID(result);
					string value;
					if (playerByID != null && playerByID.IsCharacterData())
					{
						extPlayer = playerByID;
						CharacterData characterData2 = playerByID.GetCharacterData();
						if (characterData2 == null)
						{
							return;
						}
						targetUuid = characterData2.UUID;
						displayName = playerByID.Name;
					}
					else if (Main.PlayerNames.TryGetValue(result, out value))
					{
						targetUuid = result;
						displayName = value;
					}
					else
					{
						targetUuid = result;
						displayName = $"UUID {result}";
					}
				}
				else
				{
					if (!Main.PlayerUUIDs.TryGetValue(text, out var value2))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Админ не найден", 3000);
						return;
					}
					targetUuid = value2;
					displayName = text;
					extPlayer = Main.GetPlayerByUUID(value2);
				}
			}
			int sessionMins = 0;
			if (extPlayer != null)
			{
				SessionData sessionData = extPlayer.GetSessionData();
				if (sessionData != null && sessionData.AdminDuty)
				{
					sessionMins = sessionData.AdminDutyActiveMinutes;
				}
			}
			int generation = player.SessionData?.SessionGeneration ?? 0;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				(int today, int week, int month, int total) totals;
				try
				{
					totals = await NeptuneEvo.AdminDuty.Repository.GetDutyAggregatesAsync(targetUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation))
						{
							Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
						}
					}, "CMD_AdminTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2242).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				var (today, week, month, total) = totals;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, generation))
					{
						Trigger.SendChatMessage(live, $"=== ADMIN TIME: {displayName} ({targetUuid}) ===");
						Trigger.SendChatMessage(live, $"Сегодня: {today + sessionMins} мин | Неделя: {week + sessionMins} мин");
						Trigger.SendChatMessage(live, $"Месяц: {month + sessionMins} мин | Всего: {total + sessionMins} мин");
						if (sessionMins > 0)
						{
							Trigger.SendChatMessage(live, $"Текущая сессия (active): {sessionMins} мин");
						}
						Trigger.SendChatMessage(live, "=== ADMIN TIME ===");
					}
				}, "CMD_AdminTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2250).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 20000, TaskQueueWorkPolicy.LatestWins, "CMD_AdminTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2236) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Статистика временно недоступна. Попробуйте ещё раз.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AdminTime Exception: {arg}");
		}
	}

	[Command("medialist")]
	public static void CMD_AllMedias(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "medialist"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Trigger.SendChatMessage(player, "=== MEDIA ONLINE ===");
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				CharacterData characterData2 = player2.GetCharacterData();
				if (characterData2 != null && Main.Media.Contains(characterData2.UUID))
				{
					Trigger.SendChatMessage(player, $"[{player2.Value}] {player2.Name}");
				}
			}
			Trigger.SendChatMessage(player, "=== MEDIA ONLINE ===");
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверяет список медиа в сети");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_AllMedias Exception: " + ex.ToString());
		}
	}

	[Command("cam")]
	public static void CMD_Flycam_Cinema(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (!NeptuneEvo.Character.CamAccess.Repository.CanUse(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к /cam. Обратитесь к администрации.", 4000);
				}
				else
				{
					ClientEvents.client_flycam(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Flycam_Cinema Exception: " + ex.ToString());
		}
	}

	[Command("camtime")]
	public static void CMD_Flycam_CinemaTime(ExtPlayer player, float Value)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (!NeptuneEvo.Character.CamAccess.Repository.CanUse(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к /cam. Обратитесь к администрации.", 4000);
				}
				else
				{
					ClientEvents.client_flycam_time(player, Value);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Flycam_Cinema Exception: " + ex.ToString());
		}
	}

	[Command("skin")]
	public static void CMD_SetMySkin(ExtPlayer player, string pedModel)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "skin"))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null)
			{
				return;
			}
			if (pedModel.Equals("-1"))
			{
				if (sessionData.AdminSkin)
				{
					sessionData.AdminSkin = false;
					player.SetDefaultSkin();
					AnticheatTac.SyncExpectedSkin(player);
				}
			}
			else if (ModelsAllowedToMedia.Contains(pedModel.ToLower()))
			{
				PedHash pedHash = NAPI.Util.PedNameToModel(pedModel);
				sessionData.AdminSkin = true;
				if (pedHash != 0)
				{
					player.SetSkin(pedHash);
				}
				else
				{
					player.SetSkin(NAPI.Util.GetHashKey(pedModel));
				}
				AnticheatTac.SyncExpectedSkin(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetMySkin Exception: " + ex.ToString());
		}
	}

	[Command("clear")]
	public static void CMD_Clear(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "clear"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
					return;
				}
				if (playerByID.GetCharacterData() == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
					return;
				}
				Police.setPlayerWantedLevel(playerByID, null);
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) снял розыск {playerByID.Name} ({playerByID.Value})");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы сняли розыск {playerByID.Name} ({playerByID.Value})", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Clear Exception: " + ex.ToString());
		}
	}

	[Command("agl")]
	public static void CMD_Agl(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "agl"))
			{
				return;
			}
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /agl [ID игрока]");
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			characterData2.Licenses = new List<bool> { true, true, true, true, true, true, true, true, true };
			Zdobich.TryComplete(playerByID, zdobich_quests.GunLicense);
			Zdobich.TryComplete(playerByID, zdobich_quests.MedCard);
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал комплект лицензий {playerByID.Name} ({playerByID.Value})");
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Вы выдали комплект лицензий {playerByID.Name} ({playerByID.Value})", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Clear Exception: " + ex.ToString());
		}
	}

	[Command("vlist")]
	public static void CMD_AllVList(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "vlist"))
			{
				ClientEvents.CheckMyVList(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_AllVList Exception: " + ex.ToString());
		}
	}

	[Command("additem")]
	public static void CMD_additem(ExtPlayer player, string Name, int Value, string Data)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "additem"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!Enum.TryParse(typeof(ItemId), Name, ignoreCase: true, out object result) || !(result is ItemId itemId))
				{
					Trigger.SendChatMessage(player, "~r~Неверное имя предмета: " + Name);
					return;
				}
				NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", itemId, Value, Data);
				Trigger.SendChatMessage(player, "~r~Вы выдали себе " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name + "!");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_additem Exception: " + ex.ToString());
		}
	}

	[Command("goadditem")]
	public static void CMD_goadditem(ExtPlayer player, string Name, int Value, string Data)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "goadditem"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!Enum.TryParse(typeof(ItemId), Name, ignoreCase: true, out object result) || !(result is ItemId itemId))
				{
					Trigger.SendChatMessage(player, "~r~Неверное имя предмета: " + Name);
					return;
				}
				NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", itemId, Value, Data);
				Trigger.SendChatMessage(player, "~r~Вы выдали себе " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name + "!");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_goadditem Exception: " + ex.ToString());
		}
	}

	[Command("createloot")]
	public static void CMD_createCacheLoot(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createloot"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Vector3 position = player.Position;
			uint dimension = player.Dimension;
			NeptuneEvo.Events.Caches.Repository.Cache cache = null;
			float num = 10f;
			foreach (NeptuneEvo.Events.Caches.Repository.Cache cache2 in NeptuneEvo.Events.Caches.Repository.CacheList)
			{
				if (!(cache2.Obj == null) && cache2.Obj.Exists && cache2.Dimension == dimension)
				{
					float num2 = position.DistanceTo(cache2.Obj.Position);
					if (num2 <= num && (cache == null || cache.Obj == null || num2 < position.DistanceTo(cache.Obj.Position)))
					{
						cache = cache2;
					}
				}
			}
			if (cache == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Рядом нет тайника (в радиусе 10 метров)", 3000);
			}
			else if (NeptuneEvo.Events.Caches.Repository.CreateCacheLoot(cache))
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Лут создан в тайнике типа {cache.BoxType} (индекс: {cache.Index})", 3000);
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) создал лут в тайнике {cache.BoxType} (индекс: {cache.Index})");
				GameLog.Admin(player.GetCharacterData()?.UUID, "createloot");
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при создании лута", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createCacheLoot Exception: " + ex.ToString());
		}
	}

	[Command("nalog")]
	public static void CMD_nalog(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "nalog") && player.GetCharacterData() != null)
			{
				bool flag = !Main.ServerSettings.IsHouseTax;
				Main.ServerSettings.IsBusinessTax = flag;
				Main.ServerSettings.IsHouseTax = flag;
				if (flag)
				{
					Trigger.SendChatMessage(player, "Списывание налогов включено!");
				}
				else
				{
					Trigger.SendChatMessage(player, "Списывание налогов выключено!");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_goadditem Exception: " + ex.ToString());
		}
	}

	[Command("setprod")]
	public static void CMD_setprod(ExtPlayer player, int id)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "setprod") || player.GetAccountData() == null || !BusinessManager.BizList.TryGetValue(id, out Business value) || value == null)
			{
				return;
			}
			foreach (Product product in value.Products)
			{
				int lefts = 1000;
				if (BusinessManager.BusProductsData.TryGetValue(product.Name, out BusinessManager.BusProductData value2))
				{
					lefts = value2.MaxCount;
				}
				product.Lefts = lefts;
			}
			value.IsSave = true;
			Trigger.SendChatMessage(player, "~r~Вы полностью пополнили склад бизнеса!");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setprod Exception: " + ex.ToString());
		}
	}

	[Command("setproductbyindex")]
	public static void CMD_setproductbyindex(ExtPlayer player, int id, int index, int product)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setproductbyindex") && BusinessManager.BizList.TryGetValue(id, out Business value) && value != null && value.Products.Count > index)
			{
				value.Products[index].Lefts = product;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setproductbyindex Exception: " + ex.ToString());
		}
	}

	[Command("deleteproducts")]
	public static void CMD_deleteproducts(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "deleteproducts") || !BusinessManager.BizList.TryGetValue(id, out Business value) || value == null)
			{
				return;
			}
			foreach (Product product in value.Products)
			{
				product.Lefts = 0;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deleteproducts Exception: " + ex.ToString());
		}
	}

	[Command("changebizprice")]
	public static void CMD_changeBusinessPrice(ExtPlayer player, long newPrice)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "changebizprice"))
			{
				int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessAction);
				Business value;
				if (dataToEnum == -99)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotOnBiz), 3000);
				}
				else if (BusinessManager.BizList.TryGetValue(dataToEnum, out value) && value != null)
				{
					value.SellPrice = newPrice;
					value.UpdateLabel();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_changeBusinessPrice Exception: " + ex.ToString());
		}
	}

	[Command("changehouseprice")]
	public static void CMD_changeHousePrice(ExtPlayer player, long newPrice)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "changehouseprice") || player.GetSessionData() == null)
			{
				return;
			}
			int standingHouseId = CustomColShape.GetStandingHouseId(player);
			if (standingHouseId == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны стоять на маркере дома", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == standingHouseId);
			if (house != null)
			{
				house.Price = newPrice;
				house.UpdateLabel();
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_changeHousePrice Exception: " + ex.ToString());
		}
	}

	[Command("pa")]
	public static void CMD_playAnimation(ExtPlayer player, string dict, string anim, int flag)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "pa"))
			{
				Trigger.PlayAnimation(player, dict, anim, flag);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_playAnimation Exception: " + ex.ToString());
		}
	}

	[Command("sa")]
	public static void CMD_stopAnimation(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sa"))
			{
				Trigger.StopAnimation(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stopAnimation Exception: " + ex.ToString());
		}
	}

	[Command("changestock")]
	public static void CMD_changeStock(ExtPlayer player, int fractionId, string item, int amount, bool add = false)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "changestock") || player.GetCharacterData() == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionId);
			if (fractionData == null)
			{
				Trigger.SendChatMessage(player, "~r~Склада такой фракции нет");
				return;
			}
			item = item.Trim().ToLowerInvariant();
			if (amount < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Количество не может быть отрицательным.", 3000);
				return;
			}
			string text = MaterialSupplyRules.StockType(item);
			if (text != null && MaterialSupplyRules.IsMajesticFraction(fractionId))
			{
				AdminMaterialStock.Change(player, fractionId, text, amount, add);
				return;
			}
			switch (item)
			{
			case "mats":
				if (!add)
				{
					fractionData.Materials = amount;
				}
				else
				{
					fractionData.Materials += amount;
				}
				break;
			case "technical":
				checked
				{
					if (!add)
					{
						fractionData.TechnicalMaterials = amount;
					}
					else
					{
						fractionData.TechnicalMaterials += amount;
					}
					break;
				}
			case "drugs":
				if (!add)
				{
					fractionData.Drugs = amount;
				}
				else
				{
					fractionData.Drugs += amount;
				}
				break;
			case "medkits":
				if (!add)
				{
					fractionData.MedKits = amount;
				}
				else
				{
					fractionData.MedKits += amount;
				}
				break;
			case "money":
				if (!CommandsAccess.RequireAdminRank(player, "changestock_money"))
				{
					return;
				}
				lock (NeptuneEvo.Fractions.Manager.GetStockLock(fractionData.Id))
				{
					if (!add)
					{
						fractionData.Money = Math.Max(0, amount);
						break;
					}
					fractionData.Money += amount;
					fractionData.Money = Math.Max(0L, fractionData.Money);
				}
				break;
			default:
				Trigger.SendChatMessage(player, "~r~mats - материалы");
				Trigger.SendChatMessage(player, "~r~drugs - наркотики");
				Trigger.SendChatMessage(player, "~r~medkits - медицинские материалы / аптечки");
				Trigger.SendChatMessage(player, "~r~technical - технические материалы");
				Trigger.SendChatMessage(player, "~r~money - деньги");
				return;
			}
			fractionData.UpdateLabel();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно изменили склад.", 1500);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"changeStock(fraction={fractionId},type={item},amount={amount},add={add})");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_changeStock Exception: " + ex.ToString());
		}
	}

	[Command("tpc", GreedyArg = true)]
	public static void CMD_tpCoord(ExtPlayer player, string cords)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tpc") || AdminVanish.BlockIfVanish(player, "телепорт по координатам"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			cords = (cords ?? "").Replace(",", " ");
			string[] array = cords.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length < 3)
			{
				player.SendChatMessage("Ошибка! Введите корректные координаты");
				return;
			}
			float[] array2 = new float[3];
			for (int i = 0; i < 3; i++)
			{
				if (!float.TryParse(array[i], NumberStyles.Float, CultureInfo.InvariantCulture, out array2[i]))
				{
					player.SendChatMessage("Ошибка! Введите корректные координаты");
					return;
				}
			}
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался по координатам {array2[0]} {array2[1]} {array2[2]}");
			AdminWorldIsolation.RelocateKeepingWorldFly(player, new Vector3(array2[0], array2[1], array2[2]), UpdateData.GetPlayerDimension(player));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpCoord Exception: " + ex.ToString());
		}
	}

	[Command("delfrac")]
	public static void CMD_delFrac(ExtPlayer player, int id)
	{
		try
		{
			Admin.delFrac(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delFrac Exception: " + ex.ToString());
		}
	}

	[Command("sendcreator")]
	public static void CMD_SendToCreator(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "sendcreator"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer target = Main.GetPlayerByID(id);
			if (target == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (!target.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			(string, int)? tuple = null;
			if (Admin.TryGetSendCreatorEntry(target, out (string, int) entry))
			{
				tuple = entry;
			}
			if (CommandsAccess.HasMinAdminRank(player, "sendcreator_direct") || tuple.HasValue)
			{
				if (CommandsAccess.HasMinAdminRank(player, "sendcreator_direct"))
				{
					Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) отправил в creator {target.Name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
					GameLog.Admin(characterData.UUID, "sendCreator", target.GetCharacterData()?.UUID);
				}
				else
				{
					if (!tuple.HasValue)
					{
						return;
					}
					string item = tuple.Value.Item1;
					int item2 = tuple.Value.Item2;
					if (item == player.Name)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтвердить может только другой администратор!", 3000);
						return;
					}
					Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) подтвердил запрос смены внешности от администратора {item}", 2, "#FFB833", highRankActionHide: true, 8);
					Admin.AdminsLog(item2, $"{item} отправил в creator {target.Name} ({target.Value})", 2, "#FFB833", highRankActionHide: true, 8);
					GameLog.Admin(characterData.UUID, "sendCreatorAccept", Main.PlayerUUIDs.TryGetValue(item, out var value) ? new int?(value) : ((int?)null));
					GameLog.Admin(Main.PlayerUUIDs.TryGetValue(item, out var value2) ? new int?(value2) : ((int?)null), "sendCreator", target.GetCharacterData()?.UUID);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы подтвердили запрос на смену внешности!", 3000);
				}
				Admin.RunWithAdminQueuesLock(() =>
				{
					if (Admin.TryGetPlayerUuid(target, out var uuid))
					{
						Admin.SendCreatorQueue.Remove(uuid);
					}
				});
				NeptuneEvo.Character.Friend.Repository.ClearFriends(target, target.Name);
				Customization.SendToCreator(target);
				return;
			}
			bool queueExists = false;
			Admin.RunWithAdminQueuesLock(() =>
			{
				if (Admin.TryGetPlayerUuid(target, out var uuid))
				{
					if (Admin.SendCreatorQueue.ContainsKey(uuid))
					{
						queueExists = true;
					}
					else
					{
						Admin.SendCreatorQueue[uuid] = (player.Name, characterData.AdminLVL);
					}
				}
			});
			if (!queueExists)
			{
				Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] Запрос от {player.Name} ({player.Value}) на смену внешности {target.Name}. Чтобы подтвердить действие - введите: /sendcreator {id}", 0);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SendToCreator Exception: " + ex.ToString());
		}
	}

	[Command("vehchange")]
	public static void CMD_vehchage(ExtPlayer player, string newmodel)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vehchange") || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Personal)
			{
				return;
			}
			string numberPlate = player.Vehicle.NumberPlate;
			if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
			{
				string hopModel = newmodel;
				string hopPlate = numberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopPlate).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						CMD_vehchage(live, hopModel);
					}, "CMD_vehchage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2945);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_vehchage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2942) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.Model = newmodel;
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Машина будет доступна после респавна", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_vehchage Exception: " + ex.ToString());
		}
	}

	[Command("afuel")]
	public static void CMD_setVehiclePetrol(ExtPlayer player, int fuel)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "afuel"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			int value = vehicleLocalData.MaxPetrol;
			if (value <= 0 && (!VehicleManager.VehicleTank.TryGetValue(extVehicle.Class, out value) || value <= 0))
			{
				value = 110;
			}
			if (!CommandsAccess.HasMinAdminRank(player, "afuel_bypass_limit") && (fuel > value || fuel < 0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Заправить машину можно только до {value} литров!", 3000);
				return;
			}
			if ((vehicleLocalData.Access == VehicleAccess.Personal || vehicleLocalData.Access == VehicleAccess.Garage) && VehicleManager.NeedsVehicleLoadByNumber(extVehicle.NumberPlate) && Trigger.IsOnMainThread)
			{
				int hopFuel = fuel;
				string hopNumber = extVehicle.NumberPlate;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						CMD_setVehiclePetrol(live, hopFuel);
					}, "CMD_setVehiclePetrol", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2998);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_setVehiclePetrol", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 2995) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			int num = VehicleStreaming.SetVehiclePetrol(extVehicle, fuel);
			if (vehicleLocalData.Access == VehicleAccess.Personal || vehicleLocalData.Access == VehicleAccess.Garage)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(extVehicle.NumberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.Fuel = num;
				}
			}
			GameLog.Admin(player.GetCharacterData()?.UUID, $"afuel({num})");
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) заправил машину ({player.Vehicle.Value},{num}л)");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setVehiclePetrol Exception: " + ex.ToString());
		}
	}

	[Command("setname", GreedyArg = true)]
	public static void CMD_changeNamebyId(ExtPlayer player, int id, string newName)
	{
		if (!CommandsAccess.CanUseCmd(player, "setname"))
		{
			return;
		}
		ExtPlayer playerByID = Main.GetPlayerByID(id);
		CharacterData characterData = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
		if (playerByID == null || characterData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			return;
		}
		string name = playerByID.GetName();
		if (string.IsNullOrEmpty(name))
		{
			name = playerByID.Name;
		}
		RequestNameChange(player, characterData.UUID, name, newName, characterData.AdminLVL, offline: false, playerByID);
	}

	[Command("setnameoff", GreedyArg = true)]
	public static void CMD_changeName(ExtPlayer player, string curient, string newName)
	{
		if (!CommandsAccess.CanUseCmd(player, "setnameoff"))
		{
			return;
		}
		CharacterData sourceCharacter = player.GetCharacterData();
		SessionData sourceSession = player.GetSessionData();
		if (sourceCharacter != null && sourceSession != null)
		{
			int sourceGeneration = sourceSession.SessionGeneration;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				using MySqlCommand read = new MySqlCommand("SELECT uuid,CONCAT(firstname,'_',lastname),adminlvl FROM characters WHERE LOWER(CONCAT(firstname,'_',lastname))=@name LIMIT 1");
				read.Parameters.AddWithValue("@name", curient.ToLowerInvariant());
				DataTable rows = await MySQL.ReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (live.GetCharacterData() == sourceCharacter && live.GetSessionData() == sourceSession && sourceSession.SessionGeneration == sourceGeneration && sourceSession.IsConnect)
						{
							if (rows.Rows.Count != 1)
							{
								Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок с таким именем не найден!", 3000);
							}
							else
							{
								int num = Convert.ToInt32(rows.Rows[0][0]);
								RequestNameChange(live, num, Convert.ToString(rows.Rows[0][1]) ?? "", newName, (rows.Rows[0][2] != DBNull.Value) ? Convert.ToInt32(rows.Rows[0][2]) : 0, offline: true, Main.GetPlayerByUUID(num));
							}
						}
					}, ct, "CMD_changeName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3090).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					if (rows != null)
					{
						((IDisposable)rows).Dispose();
					}
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_changeName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3085) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void RequestNameChange(ExtPlayer player, int uuid, string oldName, string newName, int targetAdminLevel, bool offline, ExtPlayer? target)
	{
		CharacterData character = player.GetCharacterData();
		SessionData session = player.GetSessionData();
		if (character == null || session == null || uuid <= 0)
		{
			return;
		}
		if (!NeptuneEvo.Character.Change.Repository.TryValidateChangeName(newName, oldName, out string normalizedName, out string errorMessage) || normalizedName == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, errorMessage ?? "", 3000);
			return;
		}
		newName = normalizedName;
		bool canApply = CommandsAccess.HasMinAdminRank(player, offline ? "setname_offline_apply" : "setname_apply");
		bool flag = Admin.TryGetChangeNameEntry(oldName, out var queued) && queued.targetUuid == uuid && queued.newName == newName;
		if (!canApply && !flag)
		{
			bool replaced = false;
			Admin.RunWithAdminQueuesLock(() =>
			{
				(string, string, int, int, int) tuple = (newName, player.GetName(), character.AdminLVL, uuid, character.UUID);
				int num;
				if (Admin.ChangeNameQueue.TryGetValue(oldName, out (string, string, int, int, int) value))
				{
					(string, string, int, int, int) tuple2 = value;
					(string, string, int, int, int) tuple3 = tuple;
					num = ((tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2 || tuple2.Item3 != tuple3.Item3 || tuple2.Item4 != tuple3.Item4 || tuple2.Item5 != tuple3.Item5) ? 1 : 0);
				}
				else
				{
					num = 0;
				}
				replaced = (byte)num != 0;
				Admin.ChangeNameQueue[oldName] = tuple;
			});
			if (replaced)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Старый запрос на изменение ника для этого персонажа удалён", 3000);
			}
			string text = (offline ? ("/setnameoff " + oldName) : $"/setname {target.Value}");
			Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] Запрос от {player.GetName()} ({player.Value}) на смену имени {oldName} -> {newName}. Чтобы подтвердить действие - введите: {text} {newName}", 0);
			return;
		}
		if (targetAdminLevel >= character.AdminLVL && uuid != character.UUID)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя изменить ник администратора, который выше уровнем!", 3000);
			return;
		}
		string actorName = player.GetName();
		if (!canApply && queued.adminUuid == character.UUID)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтвердить может только другой администратор!", 3000);
			return;
		}
		int actorUuid = character.UUID;
		int actorLevel = character.AdminLVL;
		int actorId = player.Value;
		int generation = session.SessionGeneration;
		CharacterData targetCharacter = target?.GetCharacterData();
		SessionData targetSession = target?.GetSessionData();
		int targetGeneration = targetSession?.SessionGeneration ?? 0;
		if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			(bool Committed, bool OutcomeKnown) outcome = (Committed: false, OutcomeKnown: true);
			try
			{
				outcome = await NeptuneEvo.Character.Change.Repository.ChangeNameAsync(uuid, oldName, newName, ct, SourceCurrent).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Log.Write($"Character name change failed uuid={uuid}: {ex.GetType().Name}");
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (ActorCurrent())
				{
					if (!outcome.Committed)
					{
						Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, outcome.OutcomeKnown ? "Имя не изменено: имя занято или данные персонажа изменились." : "Результат смены имени пока не подтверждён. Проверьте имя перед повторной попыткой.", 5000);
					}
					else
					{
						if (canApply)
						{
							Admin.AdminsLog(actorLevel, $"{actorName} ({actorId}) изменил имя {oldName} на {newName}", 2, "#FFB833", highRankActionHide: true, 8);
							GameLog.Admin(actorUuid, "changeName(" + newName + ")", uuid);
							Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, "Ник изменен!", 3000);
						}
						else
						{
							Admin.AdminsLog(actorLevel, $"{actorName} ({actorId}) подтвердил запрос изменения администратора {queued.admName}", 2, "#FFB833", highRankActionHide: true, 8);
							Admin.AdminsLog(queued.admLvl, queued.admName + " изменил имя " + oldName + " на " + newName, 2, "#FFB833", highRankActionHide: true, 8);
							GameLog.Admin(actorUuid, "changeNameAccept", queued.adminUuid);
							GameLog.Admin(queued.adminUuid, "changeName(" + newName + ")", uuid);
							Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, "Вы подтвердили запрос на изменение имени!", 3000);
						}
						Admin.RemoveChangeNameEntry(oldName, uuid);
					}
				}
			}, ct, "RequestNameChange", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3173).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RequestNameChange", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3162) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		bool ActorCurrent()
		{
			if (player.GetCharacterData() == character && player.GetSessionData() == session && session.IsConnect)
			{
				return session.SessionGeneration == generation;
			}
			return false;
		}
		bool ApprovalCurrent()
		{
			if (!canApply)
			{
				if (Admin.TryGetChangeNameEntry(oldName, out (string, string, int, int, int) entry))
				{
					(string, string, int, int, int) tuple = entry;
					(string, string, int, int, int) tuple2 = queued;
					if (tuple.Item1 == tuple2.Item1 && tuple.Item2 == tuple2.Item2 && tuple.Item3 == tuple2.Item3 && tuple.Item4 == tuple2.Item4)
					{
						return tuple.Item5 == tuple2.Item5;
					}
					return false;
				}
				return false;
			}
			return true;
		}
		bool SourceCurrent()
		{
			if (ActorCurrent() && ApprovalCurrent())
			{
				if (!(target == null))
				{
					if (targetCharacter != null && targetSession != null && target.GetCharacterData() == targetCharacter && target.GetSessionData() == targetSession && targetSession.IsConnect && targetSession.SessionGeneration == targetGeneration)
					{
						return targetSession.Name == oldName;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	[Command("supplymaxplayers")]
	public static void CMD_Supplymaxplayers(ExtPlayer player, int limit)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplymaxplayers"))
			{
				if (limit < 0)
				{
					limit = 0;
				}
				Main.ServerSettings.SupplyParticipantLimit = limit;
				Main.SaveServerSettings();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, (limit == 0) ? $"Лимиты сторон: гос {Main.ServerSettings.SupplyGovParticipantLimit}, крайм {Main.ServerSettings.SupplyCrimeParticipantLimit}" : $"Лимит участников поставки на сторону: {limit}", 3000);
				PushSupplySettings(player);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"supplymaxplayers({limit})");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplymaxplayers Exception: {arg}");
		}
	}

	[Command("supplyrk")]
	public static void CMD_Supplyrk(ExtPlayer player, int enabled)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplyrk"))
			{
				Main.ServerSettings.SupplyRkEnabled = enabled != 0;
				Main.SaveServerSettings();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, Main.ServerSettings.SupplyRkEnabled ? "Защита от РК включена" : "Защита от РК выключена", 3000);
				PushSupplySettings(player);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"supplyrk({enabled})");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplyrk Exception: {arg}");
		}
	}

	[Command("supplyrklimit")]
	public static void CMD_Supplyrklimit(ExtPlayer player, int limit)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplyrklimit"))
			{
				if (limit < 0)
				{
					limit = 0;
				}
				Main.ServerSettings.SupplyRkLimit = limit;
				Main.SaveServerSettings();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, (limit == 0) ? "Защита от РК: после больницы возврат недоступен (пассив)" : $"Защита от РК: можно вернуться после больницы до {limit} раз(а)", 3000);
				PushSupplySettings(player);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"supplyrklimit({limit})");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplyrklimit Exception: {arg}");
		}
	}

	[Command("supplysettings")]
	public static void CMD_Supplysettings(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplysettings"))
			{
				ServerSettings serverSettings = Main.ServerSettings;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, string.Format("Поставки: участники={0}, защита РК={1}, возвратов={2}", serverSettings.SupplyParticipantLimit, serverSettings.SupplyRkEnabled ? "вкл" : "выкл", serverSettings.SupplyRkLimit), 5000);
				PushSupplySettings(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplysettings Exception: {arg}");
		}
	}

	private static void PushSupplySettings(ExtPlayer player)
	{
		ServerSettings serverSettings = Main.ServerSettings;
		ClientEvents.client_admin_supplySettings(player, serverSettings.SupplyParticipantLimit, serverSettings.SupplyRkEnabled ? 1 : 0, serverSettings.SupplyRkLimit);
	}

	[Command("supplystatus")]
	public static void CMD_Supplystatus(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplystatus"))
			{
				Trigger.SendChatMessage(player, NeptuneEvo.Fractions.SupplyCombat.Repository.BuildStatus());
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplystatus Exception: {arg}");
		}
	}

	[Command("supplyforceend")]
	public static void CMD_Supplyforceend(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplyforceend"))
			{
				NeptuneEvo.Fractions.SupplyCombat.Repository.ForceEnd();
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "SupplyCombat session force-ended", 3000);
				GameLog.Admin(player.GetCharacterData()?.UUID, "supplyforceend");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplyforceend Exception: {arg}");
		}
	}

	[Command("supplydump")]
	public static void CMD_Supplydump(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "supplydump"))
			{
				Trigger.SendChatMessage(player, NeptuneEvo.Fractions.SupplyCombat.Repository.BuildDumpNear(player));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_Supplydump Exception: {arg}");
		}
	}

	[Command("startcam")]
	public static void CMD_StartCam(ExtPlayer player)
	{
		try
		{
			ClientEvents.enablehelicam(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_StartCam Exception: " + ex.ToString());
		}
	}

	[Command("giveexp")]
	public static void CMD_giveExp(ExtPlayer player, int id, int exp)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "giveexp"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			characterData.EXP += exp;
			if (exp >= 1)
			{
				if (characterData.EXP >= 3 + characterData.LVL * 3)
				{
					characterData.EXP -= 3 + characterData.LVL * 3;
					UpdateData.Level(playerByID, 1);
				}
			}
			else if (exp < 0 && characterData.EXP <= 0)
			{
				characterData.EXP = 0;
				if (characterData.LVL >= 1)
				{
					UpdateData.Level(playerByID, -1);
				}
			}
			ClientEvents.client_charStore_EXP(playerByID, characterData.EXP);
			ClientEvents.client_charStore_LVL(playerByID, characterData.LVL);
			GameLog.Admin(player.GetCharacterData()?.UUID, $"giveExp({exp})", characterData.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_giveExp Exception: " + ex.ToString());
		}
	}

	[Command("givelvl")]
	public static void CMD_giveLvl(ExtPlayer player, int id, int lvl)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givelvl"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			characterData2.LVL += lvl;
			if (lvl >= 1)
			{
				if (characterData2.LVL >= 3 + characterData2.LVL * 3)
				{
					characterData2.LVL -= 3 + characterData2.LVL * 3;
					UpdateData.Level(playerByID, 1);
				}
			}
			else if (lvl < 0 && characterData2.LVL <= 0)
			{
				characterData2.LVL = 0;
				if (characterData2.LVL >= 1)
				{
					UpdateData.Level(playerByID, -1);
				}
			}
			ClientEvents.client_charStore_EXP(playerByID, characterData2.EXP);
			ClientEvents.client_charStore_LVL(playerByID, characterData2.LVL);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы выдали игроку {playerByID.Name} ({playerByID.Value}) {lvl} уровней", 3000);
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал {playerByID.Name} ({playerByID.Value}) {lvl} уровней");
			GameLog.Admin(characterData.UUID, $"giveLvl({lvl})", characterData2.UUID);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_giveLvl Exception: " + ex.ToString());
		}
	}

	[Command("housetypeprice")]
	public static void CMD_replaceHousePrices(ExtPlayer player, int type, long newPrice)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "housetypeprice") || type < 0 || type >= 7)
			{
				return;
			}
			foreach (House house in HouseManager.Houses)
			{
				if (house.Type == type)
				{
					house.Price = newPrice;
					house.UpdateLabel();
					house.IsSave = true;
				}
			}
			Trigger.SendChatMessage(player, $"~r~Вы успешно установили цену для домов - {newPrice}");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_replaceHousePrices Exception: " + ex.ToString());
		}
	}

	[Command("delhouseowner")]
	public static void CMD_deleteHouseOwner(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delhouseowner") || player.GetSessionData() == null)
			{
				return;
			}
			int delOwnerHouseId = CustomColShape.GetStandingHouseId(player);
			if (delOwnerHouseId == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны находиться на маркере недвижимости", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == delOwnerHouseId);
			if (house == null)
			{
				return;
			}
			if (!house.IsOwned)
			{
				Trigger.SendChatMessage(player, $"~r~У недвижимости {house.ID} нет владельца");
				return;
			}
			int houseId = house.ID;
			int ownerUuid = house.OwnerUuid;
			int? adminUuid = player.GetCharacterData()?.UUID;
			bool isPark = house.Type == 7;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await PropertyOwnershipStore.TryCommitAsync($"house:admin-delowner:{houseId}:{ownerUuid}", OwnershipAssetKind.house, houseId, ownerUuid, 0, "admin_delowner").ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ok)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять владельца", 3000);
					}
					else
					{
						MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, houseId, ownerUuid);
						NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<House> { HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId) }.Where((House h) => h != null).Cast<House>().ToList(), new List<Business>());
						if (!isPark)
						{
							GameLog.Admin(adminUuid, $"delHouseOwner({houseId})");
						}
						else
						{
							GameLog.Admin(adminUuid, $"delParkOwner({houseId})");
						}
						Trigger.SendChatMessage(player, $"~r~Вы успешно очистили владельца у недвижимости {houseId}");
					}
				}, "CMD_deleteHouseOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3488).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_deleteHouseOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3479) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deleteHouseOwner Exception: " + ex.ToString());
		}
	}

	[Command("stt")]
	public static void CMD_SetTurboTorque(ExtPlayer player, float power = 0f, float torque = 1f)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "stt"))
			{
				ClientEvents.svem(player, power, torque);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetTurboTorque Exception: " + ex.ToString());
		}
	}

	[Command("svm")]
	public static void CMD_SetVehicleMod(ExtPlayer player, int type, string index)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "svm") || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			if (!int.TryParse(index, out var result))
			{
				switch (type)
				{
				case 133722822:
					NAPI.Entity.SetEntityModel(player.Vehicle, NAPI.Util.GetHashKey(index));
					break;
				case 133722823:
					player.Vehicle.NumberPlate = index;
					break;
				}
				return;
			}
			switch (type)
			{
			case 25:
				player.Vehicle.NumberPlateStyle = result;
				break;
			case 46:
				player.Vehicle.WindowTint = result;
				break;
			case 66:
				player.Vehicle.PrimaryColor = result;
				break;
			case 67:
				player.Vehicle.SecondaryColor = result;
				break;
			default:
				player.Vehicle.SetMod(type, result);
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetVehicleMod Exception: " + ex.ToString());
		}
	}

	[Command("svn")]
	public static void CMD_SetVehicleNeon(ExtPlayer player, byte r, byte g, byte b, byte alpha)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "svn") || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				if (alpha != 0)
				{
					NAPI.Vehicle.SetVehicleNeonState(extVehicle, turnedOn: true);
					NAPI.Vehicle.SetVehicleNeonColor(extVehicle, r, g, b);
				}
				else
				{
					NAPI.Vehicle.SetVehicleNeonColor(extVehicle, 255, 255, 255);
					NAPI.Vehicle.SetVehicleNeonState(extVehicle, turnedOn: false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetVehicleNeon Exception: " + ex.ToString());
		}
	}

	[Command("svh")]
	public static void CMD_SetVehicleHealth(ExtPlayer player, int health = 100)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "svh") && player.IsInVehicle && !(player.Vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null) && extVehicle.Exists)
				{
					extVehicle.Repair();
					extVehicle.SetSharedData("tyreBurstMask", 0);
					extVehicle.Health = health;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SetVehicleHealth Exception: " + ex.ToString());
		}
	}

	[Command("delveh")]
	public static void CMD_deleteThisAdminCar(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delveh"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (!(extVehicle == null) && extVehicle.Exists)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Admin)
				{
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) удалил админ-машину ({extVehicle.Value})");
					VehicleStreaming.DeleteVehicle(extVehicle);
					GameLog.Admin(player.GetCharacterData()?.UUID, "delveh");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deleteThisAdminCar Exception: " + ex.ToString());
		}
	}

	[Command("delvehid")]
	public static void CMD_deleteVehByID(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delveh"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtVehicle extVehicle = null;
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				ExtVehicle extVehicle2 = ExtVehicle.FromVehicle(allVehicle);
				if (!(extVehicle2 == null) && allVehicle.Id == id)
				{
					extVehicle2.GetVehicleLocalData();
					extVehicle = extVehicle2;
					break;
				}
			}
			if (extVehicle != null)
			{
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Admin)
				{
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) удалил админ-машину ({extVehicle.Value})");
					VehicleStreaming.DeleteVehicle(extVehicle);
					GameLog.Admin(player.GetCharacterData()?.UUID, "delvehid");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deleteVehByID Exception: " + ex.ToString());
		}
	}

	[Command("delvehall")]
	public static void CMD_delMyCars(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delvehall"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<(ExtVehicle Veh, VehicleLocalData? Data)> list = (from v in NAPI.Pools.GetAllVehicles()
				select ExtVehicle.FromVehicle(v) into v
				select (Veh: v, Data: (v != null) ? v.GetVehicleLocalData() : null) into x
				where x.Veh != null && x.Data != null && !string.IsNullOrEmpty(x.Data.By) && x.Data.Access == VehicleAccess.Admin
				select x).ToList();
			int num = 0;
			Dictionary<VehicleAccess, int> dictionary = new Dictionary<VehicleAccess, int>();
			foreach (var (extVehicle, vehicleLocalData) in list)
			{
				if (extVehicle != null && vehicleLocalData != null)
				{
					VehicleAccess access = vehicleLocalData.Access;
					if (!dictionary.ContainsKey(access))
					{
						dictionary[access] = 0;
					}
					dictionary[access]++;
					VehicleStreaming.DeleteVehicle(extVehicle);
					num++;
				}
			}
			string text = string.Join(", ", dictionary.Select((KeyValuePair<VehicleAccess, int> kv) => $"{kv.Key}: {kv.Value}"));
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) удалил все админ-заспавненные машины ({num} штук): {text}");
			GameLog.Admin(player.GetCharacterData()?.UUID, "delvehall");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Удалено {num} админ-заспавненных транспортных средств!", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delMyCars Exception: " + ex.ToString());
		}
	}

	[Command("delmyveh")]
	public static void CMD_Delmyveh(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "delmyveh"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<(ExtVehicle, VehicleLocalData)> list = (from v in NAPI.Pools.GetAllVehicles()
				select ExtVehicle.FromVehicle(v) into v
				select (Veh: v, Data: (v != null) ? v.GetVehicleLocalData() : null) into x
				where x.Veh != null && x.Data != null && x.Data.By == player.Name
				select x).ToList();
			if (list.Count == 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У вас нет заспавненных транспортных средств.", 3000);
				return;
			}
			int num = 0;
			Dictionary<VehicleAccess, int> dictionary = new Dictionary<VehicleAccess, int>();
			foreach (var (extVehicle, vehicleLocalData) in list)
			{
				if (extVehicle != null && vehicleLocalData != null && vehicleLocalData.By == player.Name)
				{
					VehicleAccess access = vehicleLocalData.Access;
					if (!dictionary.ContainsKey(access))
					{
						dictionary[access] = 0;
					}
					dictionary[access]++;
					VehicleStreaming.DeleteVehicle(extVehicle);
					num++;
				}
			}
			string text = string.Join(", ", dictionary.Select((KeyValuePair<VehicleAccess, int> kv) => $"{kv.Key}: {kv.Value}"));
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) удалил все свои машины ({num} штук): {text}");
			GameLog.Admin(player.GetCharacterData()?.UUID, "delmyveh");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Удалено {num} ваших транспортных средств!", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Delmyveh Exception: " + ex.ToString());
		}
	}

	[Command("save")]
	public static void CMD_saveCoord(ExtPlayer player, string name)
	{
		try
		{
			Admin.saveCoords(player, name);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_saveCoord Exception: " + ex.ToString());
		}
	}

	[Command("savecam")]
	public static void CMD_saveCamCoord(ExtPlayer player, string name)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "savecam"))
			{
				ClientEvents.client_savecam(player, name);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_saveCamCoord Exception: " + ex.ToString());
		}
	}

	[Command("mypos")]
	public static void CMD_GetMyPosition(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "mypos"))
			{
				return;
			}
			Vector3 position = player.Position;
			Vector3 rotation = player.Rotation;
			if (player.IsInVehicle)
			{
				if (player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				position = extVehicle.Position;
				rotation = extVehicle.Rotation;
			}
			Trigger.SendChatMessage(player, "~b~Position: " + position.X + ", " + position.Y + ", " + position.Z);
			Trigger.SendChatMessage(player, "~b~Rotation: " + rotation.X + ", " + rotation.Y + ", " + rotation.Z);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GetMyPosition Exception: " + ex.ToString());
		}
	}

	[Command("setfractun")]
	public static void ACMD_setfractun(ExtPlayer player, int cat = -1, int id = -1)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setfractun"))
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Trigger.SendChatMessage(player, "Вы должны сидеть в машине фракции, которую хотите изменить");
			}
			else
			{
				if (player.Vehicle == null)
				{
					return;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (extVehicle == null || !extVehicle.Exists)
				{
					return;
				}
				VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					return;
				}
				if (vehicleLocalData.Access == VehicleAccess.Fraction)
				{
					FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
					if (fractionData == null || !fractionData.Vehicles.ContainsKey(extVehicle.NumberPlate))
					{
						return;
					}
					if (cat < 0)
					{
						VehicleManager.FracApplyCustomization(extVehicle, fractionData.Id);
						return;
					}
					string number = extVehicle.NumberPlate;
					if (!fractionData.Vehicles.TryGetValue(number, out FractionVehicleData value) || value == null)
					{
						return;
					}
					string model = value.model;
					Vector3 position = value.position;
					Vector3 rotation = value.rotation;
					int rank = value.rank;
					int color = value.color1;
					int color2 = value.color2;
					VehicleCustomization oldvehdata = value.customization;
					if (oldvehdata != null)
					{
						switch (cat)
						{
						case 0:
							oldvehdata.Spoiler = id;
							break;
						case 1:
							oldvehdata.FrontBumper = id;
							break;
						case 2:
							oldvehdata.RearBumper = id;
							break;
						case 3:
							oldvehdata.SideSkirt = id;
							break;
						case 4:
							oldvehdata.Muffler = id;
							break;
						case 5:
							oldvehdata.Wings = id;
							break;
						case 6:
							oldvehdata.Roof = id;
							break;
						case 7:
							oldvehdata.Hood = id;
							break;
						case 8:
							oldvehdata.Vinyls = id;
							break;
						case 9:
							oldvehdata.Lattice = id;
							break;
						case 10:
							oldvehdata.Engine = id;
							break;
						case 11:
						{
							oldvehdata.Turbo = id;
							bool value2 = oldvehdata.Turbo == 0;
							player.Vehicle.SetSharedData("TURBO", value2);
							break;
						}
						case 12:
							oldvehdata.Horn = id;
							break;
						case 13:
							oldvehdata.Transmission = id;
							break;
						case 14:
							oldvehdata.WindowTint = id;
							break;
						case 15:
							oldvehdata.Suspension = id;
							break;
						case 16:
							oldvehdata.Brakes = id;
							break;
						case 17:
							oldvehdata.Headlights = id;
							break;
						case 18:
							oldvehdata.NumberPlate = id;
							break;
						case 19:
							oldvehdata.NeonColor.Red = id;
							break;
						case 20:
							oldvehdata.NeonColor.Green = id;
							break;
						case 21:
							oldvehdata.NeonColor.Blue = id;
							break;
						case 22:
							oldvehdata.NeonColor.Alpha = id;
							break;
						case 23:
							oldvehdata.WheelsType = id;
							break;
						case 24:
							oldvehdata.Wheels = id;
							break;
						case 25:
							oldvehdata.WheelsColor = id;
							break;
						}
						fractionData.Vehicles[number] = new FractionVehicleData(model, position, rotation, rank, value.defaultRank, color, color2, oldvehdata);
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							_ = 1;
							try
							{
								await using ServerBD db = ServerDb.OpenMain();
								await db.Fractionvehicles.Where((Fractionvehicles v) => v.Number == number).Set((Fractionvehicles v) => v.Components, JsonConvert.SerializeObject(oldvehdata)).UpdateAsync();
							}
							catch (Exception e)
							{
								NeptuneEvo.Debugs.Repository.Exception(e);
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ACMD_setfractun", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 3967) != TaskQueueAdmitResult.Accepted)
						{
							Log.Write("Commands SetDefaultTask admit rejected");
						}
						VehicleManager.GetVehicleCustomization(null, extVehicle);
						VehicleManager.FracApplyCustomization(extVehicle, fractionData.Id);
						Trigger.SendChatMessage(player, "Вы изменили тюнинг этой машины для фракции.");
					}
				}
				else
				{
					Trigger.SendChatMessage(player, "Вы должны сидеть в машине фракции, которую хотите изменить");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ACMD_setfractun Exception: " + ex.ToString());
		}
	}

	[Command("setfracveh")]
	public static void ACMD_setfracveh(ExtPlayer player, string vehname, int rank, int c1, int c2)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setfracveh"))
			{
				return;
			}
			if (!player.IsInVehicle)
			{
				Trigger.SendChatMessage(player, "Вы должны сидеть в машине фракции, которую хотите изменить");
			}
			else if (!(player.Vehicle == null) && rank > 0 && c1 >= 0 && c1 < 160 && c2 >= 0 && c2 < 160)
			{
				vehname = vehname.ToLower();
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null) && extVehicle.Exists)
				{
					SetFracVeh(player, extVehicle, vehname, rank, c1, c2);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ACMD_setfracveh Exception: " + ex.ToString());
		}
	}

	public static void SetFracVehRank(ExtPlayer player, ExtVehicle vehicle, int rank)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Fraction)
			{
				return;
			}
			string number = vehicle.NumberPlate;
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
			if (fractionData != null && fractionData.Vehicles.ContainsKey(number))
			{
				vehicleLocalData.MinRank = rank;
				fractionData.Vehicles[number].rank = rank;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Fractionvehicles.Where((Fractionvehicles v) => v.Number == number).Set((Fractionvehicles v) => v.Rank, rank).UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetFracVehRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4045) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stopServer Exception: " + ex.ToString());
		}
	}

	public static void SetFracVeh(ExtPlayer player, ExtVehicle vehicle, string vehname, int rank, int c1, int c2, bool isMessage = true)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			if (vehicleLocalData.Access == VehicleAccess.Fraction)
			{
				string number = vehicle.NumberPlate;
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
				if (fractionData != null && fractionData.Vehicles.ContainsKey(number))
				{
					bool canMats = vehname.Equals("barracks") || vehname.Equals("cargobob") || vehname.Equals("brickade") || vehname.Equals("youga") || vehname.Equals("gburrito2") || vehname.Equals("burrito3") || vehname.Equals("gburrito") || vehname.Equals("terbyte") || vehname.Equals("nspeedo") || vehname.Equals("hellon") || vehname.Equals("hellon2") || vehname.Equals("benson") || vehname.Equals("bobcarxl") || vehname.Equals("pounder") || vehname.Equals("mule") || vehname.Equals("flatbed") || vehname.Equals("msprinter") || vehname.Equals("ram") || vehname.Equals("g63amg6x6") || vehname.Equals("f150") || vehname.Equals("speedo") || vehname.Equals("contender");
					bool canDrugs = vehname.Equals("youga") || vehname.Equals("burrito3") || vehname.Equals("gburrito") || vehname.Equals("nspeedo") || vehname.Equals("hellon") || vehname.Equals("hellon2") || vehname.Equals("benson") || vehname.Equals("bobcarxl") || vehname.Equals("pounder") || vehname.Equals("mule") || vehname.Equals("flatbed") || vehname.Equals("msprinter") || vehname.Equals("ram") || vehname.Equals("g63amg6x6") || vehname.Equals("f150") || vehname.Equals("speedo") || vehname.Equals("contender");
					bool canMedKits = vehname.Equals("ambulance") || vehname.Equals("vapidse") || vehname.Equals("rumpo2") || vehname.Equals("emsnspeedo") || vehname.Equals("emsroamer") || vehname.Equals("speedo") || vehname.Equals("contender");
					string model = fractionData.Vehicles[number].model;
					vehicleLocalData.CanMats = canMats;
					vehicleLocalData.CanDrugs = canDrugs;
					vehicleLocalData.CanMedKits = canMedKits;
					vehicleLocalData.MinRank = rank;
					Vector3 pos = NAPI.Entity.GetEntityPosition(vehicle) + new Vector3(0.0, 0.0, 0.5);
					Vector3 rot = NAPI.Entity.GetEntityRotation(vehicle);
					VehicleCustomization data = fractionData.Vehicles[number].customization;
					if (!vehname.Equals(model))
					{
						data = new VehicleCustomization();
						data.PrimModColor = c1;
						data.SecModColor = c2;
						NAPI.Entity.SetEntityModel(vehicle, NAPI.Util.GetHashKey(vehname));
						VehicleManager.FracApplyCustomization(vehicle, fractionData.Id);
					}
					int defaultRank = fractionData.Vehicles[number].defaultRank;
					fractionData.Vehicles[number] = new FractionVehicleData(model, pos, rot, rank, defaultRank, c1, c2, data ?? new VehicleCustomization());
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await db.Fractionvehicles.Where((Fractionvehicles v) => v.Number == number).Set((Fractionvehicles v) => v.Model, vehname).Set((Fractionvehicles v) => v.Position, JsonConvert.SerializeObject(pos))
								.Set((Fractionvehicles v) => v.Rotation, JsonConvert.SerializeObject(rot))
								.Set((Fractionvehicles v) => v.Rank, rank)
								.Set((Fractionvehicles v) => v.Colorprim, c1)
								.Set((Fractionvehicles v) => v.Colorsec, c2)
								.Set((Fractionvehicles v) => v.Components, JsonConvert.SerializeObject(data))
								.UpdateAsync();
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetFracVeh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4118) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Commands SetDefaultTask admit rejected");
					}
					vehicle.PrimaryColor = c1;
					vehicle.SecondaryColor = c2;
					if (isMessage)
					{
						Trigger.SendChatMessage(player, "Вы изменили данные этой машины для фракции.");
					}
				}
			}
			else if (isMessage)
			{
				Trigger.SendChatMessage(player, "Вы должны сидеть в машине фракции, которую хотите изменить");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stopServer Exception: " + ex.ToString());
		}
	}

	[Command("restart")]
	public static void CMD_stopServer(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "restart"))
			{
				Trigger.OpenConfirmDialog(player, "STOP_SERVER", "Вы уверены, что хотите остановить сервер?");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_stopServer Exception: " + ex.ToString());
		}
	}

	[Command("saveserver")]
	public static void CMD_SaveServer(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "saveserver"))
			{
				Admin.SaveServer();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Сервер сохранен", 1000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SaveServer Exception: " + ex.ToString());
		}
	}

	[Command("luckywheel")]
	public static void CMD_LuckyWheel(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "luckywheel"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					LuckyWheel.AdminReset();
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Колесо сброшено, подиум: " + LuckyWheel.DailyPrizeVehicleModel, 3000);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) сбросил Lucky Wheel / подиумную тачку");
					GameLog.Admin(player.GetCharacterData()?.UUID, "luckywheel");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_LuckyWheel Exception: " + ex.ToString());
		}
	}

	[Command("casinocar")]
	public static void CMD_CasinoCar(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "casinocar"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					LuckyWheel.AdminReset();
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Подиум казино: " + LuckyWheel.DailyPrizeVehicleModel, 3000);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) обновил подиумную тачку казино");
					GameLog.Admin(player.GetCharacterData()?.UUID, "casinocar");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CasinoCar Exception: " + ex.ToString());
		}
	}

	[Command("payday")]
	public static void payDay(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "payday"))
			{
				GameLog.Admin(player.GetCharacterData()?.UUID, "payDay");
				Main.payDayTrigger(withlottery: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("payDay Exception: " + ex.ToString());
		}
	}

	[Command("setleader")]
	public static void CMD_setLeader(ExtPlayer player, string targetArg, string factionArg)
	{
		try
		{
			if (!TryCommandInt(player, targetArg, "/setleader [ID/UUID] [фракция]", out var value) || !TryCommandInt(player, factionArg, "/setleader [ID/UUID] [фракция]", out var value2))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID != null)
			{
				Admin.setFracLeader(player, playerByID, value2);
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value);
			if (playerByUUID != null)
			{
				Admin.setFracLeader(player, playerByUUID, value2);
			}
			else
			{
				Admin.setFracLeaderOffline(player, value, value2);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setLeader Exception: " + ex.ToString());
		}
	}

	[Command("inv")]
	public static void CMD_inv(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "inv"))
			{
				AdminVanish.EnterFree(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_inv Exception: " + ex.ToString());
		}
	}

	[Command("vanish")]
	public static void CMD_vanish(ExtPlayer player, int id = -1)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "vanish"))
			{
				if (id == -1)
				{
					AdminVanish.EnterFree(player);
				}
				else
				{
					AdminVanish.EnterFollow(player, id);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_vanish Exception: " + ex.ToString());
		}
	}

	[Command("unvanish")]
	public static void CMD_unvanish(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unvanish"))
			{
				AdminVanish.Exit(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unvanish Exception: " + ex.ToString());
		}
	}

	[Command("sp")]
	public static void CMD_spectateMode(ExtPlayer player, string targetArg)
	{
		try
		{
			if (TryCommandTarget(player, targetArg, "/sp [ID/имя]", out var id))
			{
				AdminSP.Spectate(player, id);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_spectateMode Exception: " + ex.ToString());
		}
	}

	[Command("usp")]
	public static void CMD_unspectateMode(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sp"))
			{
				AdminSP.UnSpectate(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unspectateMode Exception: " + ex.ToString());
		}
	}

	[Command("spawn")]
	public static void CMD_Spawn(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "spawn"))
			{
				return;
			}
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /spawn [ID игрока]");
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			SessionData sessionData = playerByID.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 != null)
			{
				if (characterData2.InsideHouseID == -1 && playerByID.Dimension == 0 && characterData2.DemorganTime <= 0 && characterData2.ArrestTime <= 0 && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && sessionData.SitPos == -1)
				{
					TeleportDetectMonitor.SetEntityPositionWithReset(playerByID, Customization.GetSpawnPos());
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы отправили игрока на спавн!", 3000);
					EventSys.SendCoolMsg(playerByID, "Администрация", player.Name ?? "", "Телепортировал Вас на спавн", "", 10000);
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) отправил на спавн {playerByID.Name} ({playerByID.Value})");
					GameLog.Admin(characterData.UUID, "spawn", characterData2.UUID);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недоступно в данный момент.", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Spawn Exception: " + ex.ToString());
		}
	}

	[Command("metp")]
	public static void CMD_teleportToMe(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /metp [ID игрока]");
			}
			else
			{
				Admin.teleportTargetToPlayer(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_teleportToMe Exception: " + ex.ToString());
		}
	}

	[Command("kill")]
	public static void CMD_kill(ExtPlayer player, int id)
	{
		try
		{
			Admin.killTarget(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_kill Exception: " + ex.ToString());
		}
	}

	[Command("revive")]
	public static void CMD_revive(ExtPlayer player, int id)
	{
		try
		{
			Admin.reviveTarget(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_revive Exception: " + ex.ToString());
		}
	}

	[Command("hp")]
	public static void CMD_adminHeal(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hp"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) повысил себе здоровье");
				Admin.ReviveMe(player);
				AnticheatTac.SetPlayerHealth(player, 100);
				NeptuneEvo.Players.Needs.Repository.Set(player, 100, 100);
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.TimingsData.LastNeedsDamage = DateTime.MinValue;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminHeal Exception: " + ex.ToString());
		}
	}

	[Command("sethp")]
	public static void CMD_adminHeal(ExtPlayer player, int id, int hp)
	{
		try
		{
			Admin.healTarget(player, Main.GetPlayerByID(id), hp);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminHeal Exception: " + ex.ToString());
		}
	}

	[Command("delad")]
	public static void CMD_Delad(ExtPlayer player, int id, string reason)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "delad"))
			{
				LsNewsSystem.UpdateAnswer(player, id, reason, deleted: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminHeal Exception: " + ex.ToString());
		}
	}

	[Command("setar")]
	public static void CMD_adminArmor(ExtPlayer player, int id, int ar)
	{
		try
		{
			Admin.armorTarget(player, Main.GetPlayerByID(id), ar);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminArmor Exception: " + ex.ToString());
		}
	}

	[Command("fz")]
	public static void CMD_adminFreeze(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /fz [ID игрока]");
			}
			else
			{
				Admin.freezeTarget(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminFreeze Exception: " + ex.ToString());
		}
	}

	[Command("unfz")]
	public static void CMD_adminUnFreeze(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /unfz [ID игрока]");
			}
			else
			{
				Admin.unFreezeTarget(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminUnFreeze Exception: " + ex.ToString());
		}
	}

	[Command("setadmin", GreedyArg = true)]
	public static void CMD_setAdmin(ExtPlayer player, string args)
	{
		try
		{
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /setadmin [ID]");
			}
			else
			{
				Admin.setPlayerAdminGroup(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setAdmin Exception: " + ex.ToString());
		}
	}

	[Command("offdeladmin", GreedyArg = true)]
	public static void CMD_OffDelAdmin(ExtPlayer player, string target)
	{
		try
		{
			Admin.OffdelPlayerAdminGroup(player, target);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_OffDelAdmin Exception: " + ex.ToString());
		}
	}

	[Command("deladmin")]
	public static void CMD_delAdmin(ExtPlayer player, string target)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "deladmin"))
			{
				if (int.TryParse(target, out var result) && Main.GetPlayerByID(result).IsCharacterData())
				{
					Admin.delPlayerAdminGroup(player, Main.GetPlayerByID(result));
				}
				else
				{
					Admin.OffdelPlayerAdminGroup(player, target);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delAdmin Exception: " + ex.ToString());
		}
	}

	[Command("arank")]
	public static void CMD_setAdminRank(ExtPlayer player, int id, int rank)
	{
		try
		{
			Admin.setPlayerAdminRank(player, Main.GetPlayerByID(id), rank);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setAdminRank Exception: " + ex.ToString());
		}
	}

	[Command("offarank")]
	public static void CMD_offSetAdminRank(ExtPlayer player, string target, int rank)
	{
		try
		{
			Admin.offSetPlayerAdminRank(player, target, rank);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offSetAdminRank Exception: " + ex.ToString());
		}
	}

	[Command("givegun")]
	public static void CMD_adminGuns(ExtPlayer player, int id, string wname, string serial)
	{
		try
		{
			Admin.giveTargetGun(player, Main.GetPlayerByID(id), wname, serial);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGuns Exception: " + ex.ToString());
		}
	}

	[Command("carcoupon")]
	public static void CMD_adminCars(ExtPlayer player, int id, string vehicle)
	{
		try
		{
			Admin.giveTargetCar(player, Main.GetPlayerByID(id), vehicle);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGuns Exception: " + ex.ToString());
		}
	}

	[Command("giveclothes")]
	public static void CMD_adminClothes(ExtPlayer player, int id, string wname, string serial)
	{
		try
		{
			Admin.giveTargetClothes(player, Main.GetPlayerByID(id), wname, serial);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminClothes Exception: " + ex.ToString());
		}
	}

	[Command("setskin")]
	public static void CMD_adminSetSkin(ExtPlayer player, int id, string pedModel)
	{
		try
		{
			Admin.giveTargetSkin(player, Main.GetPlayerByID(id), pedModel);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminSetSkin Exception: " + ex.ToString());
		}
	}

	[Command("delgun")]
	public static void CMD_adminOGuns(ExtPlayer player, int id)
	{
		try
		{
			Admin.takeTargetGun(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminOGuns Exception: " + ex.ToString());
		}
	}

	[Command("delmilitaryticket")]
	public static void CMD_adminDelMilitaryTicket(ExtPlayer player, int id)
	{
		try
		{
			Admin.takeTargetMilitaryTicket(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminDelMilitaryTicket Exception: " + ex.ToString());
		}
	}

	[Command("offdelmilitaryticket")]
	public static void CMD_adminOffDelMilitaryTicket(ExtPlayer player, string name)
	{
		try
		{
			Admin.takeOfflineTargetMilitaryTicket(player, name);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminOffDelMilitaryTicket Exception: " + ex.ToString());
		}
	}

	[Command("crclear")]
	public static void CMD_crclear(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "crclear"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer target = Main.GetPlayerByID(id);
			if (target == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			int targetUuid = characterData2.UUID;
			string targetName = target.Name;
			string adminName = player.Name;
			int adminId = player.Value;
			int adminUuid = characterData.UUID;
			int adminLvl = characterData.AdminLVL;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					int removed = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuidAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
					if (removed > 0)
					{
						GameLog.Admin(adminUuid, "crclear", targetUuid);
						Admin.AdminsLog(adminLvl, $"{adminName} ({adminId}) снял судимость с {targetName} (#{targetUuid})", 2, "#FFB833", highRankActionHide: true, 8);
					}
					Trigger.SetMainTask(() =>
					{
						if (Main.SafeEntityExists(player))
						{
							if (removed <= 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет активной судимости", 3000);
							}
							else
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Судимость снята с {targetName.Replace('_', ' ')} (#{targetUuid}), записей: {removed}", 5000);
							}
						}
						if (removed > 0 && Main.SafeEntityExists(target))
						{
							Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + adminName.Replace('_', ' ') + " снял с вас судимость", 5000);
						}
					}, "CMD_crclear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4777);
				}
				catch (Exception arg)
				{
					Log.Write($"CMD_crclear Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_crclear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4767) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_crclear Exception: " + ex.ToString());
		}
	}

	[Command("offcrclear")]
	public static void CMD_offcrclear(ExtPlayer player, string name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offcrclear", (string resolved) =>
			{
				CMD_offcrclear(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offcrclear"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.IsKnownPlayerName(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(name);
			if (extPlayer.IsCharacterData())
			{
				CMD_crclear(player, extPlayer.Value);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, offcrclear заменён на crclear", 3000);
				return;
			}
			int targetUuid = Main.PlayerUUIDs[name];
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			int adminUuid = characterData.UUID;
			int adminLvl = characterData.AdminLVL;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					int removed = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuidAsync(targetUuid);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
							{
								if (removed <= 0)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет активной судимости", 3000);
								}
								else
								{
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Судимость снята с {name.Replace('_', ' ')} (#{targetUuid}), записей: {removed}", 5000);
									GameLog.Admin(adminUuid, "offcrclear", targetUuid);
									Admin.AdminsLog(adminLvl, $"{player2.Name} ({player2.Value}) снял судимость (offline) с {name} (#{targetUuid})", 2, "#FFB833", highRankActionHide: true, 8);
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"CMD_offcrclear NAPI.Task Exception: {arg}");
						}
					}, "CMD_offcrclear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4845);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_offcrclear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 4839) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offcrclear Exception: " + ex.ToString());
		}
	}

	[Command("givecam")]
	public static void CMD_givecam(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "givecam"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (characterData2.CamAccess)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У " + playerByID.Name.Replace('_', ' ') + " уже есть доступ к /cam", 4000);
				return;
			}
			NeptuneEvo.Character.CamAccess.Repository.GrantOnline(playerByID);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали доступ к /cam игроку {playerByID.Name.Replace('_', ' ')} (#{characterData2.UUID})", 5000);
			Notify.Send(playerByID, NotifyType.Success, NotifyPosition.BottomCenter, "Администратор выдал вам доступ к команде /cam", 5000);
			GameLog.Admin(characterData.UUID, "givecam", characterData2.UUID);
			Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал /cam {playerByID.Name} (#{characterData2.UUID})", 2, "#FFB833", highRankActionHide: true, 8);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givecam Exception: " + ex.ToString());
		}
	}

	[Command("takecam")]
	public static void CMD_takecam(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "takecam"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (!characterData2.CamAccess)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "У " + playerByID.Name.Replace('_', ' ') + " нет доступа к /cam", 4000);
				return;
			}
			NeptuneEvo.Character.CamAccess.Repository.RevokeOnline(playerByID);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы сняли доступ к /cam у {playerByID.Name.Replace('_', ' ')} (#{characterData2.UUID})", 5000);
			Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.BottomCenter, "Администратор снял ваш доступ к команде /cam", 5000);
			GameLog.Admin(characterData.UUID, "takecam", characterData2.UUID);
			Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) снял /cam у {playerByID.Name} (#{characterData2.UUID})", 2, "#FFB833", highRankActionHide: true, 8);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_takecam Exception: " + ex.ToString());
		}
	}

	[Command("offtakecam")]
	public static void CMD_offtakecam(ExtPlayer player, string name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offtakecam", (string resolved) =>
			{
				CMD_offtakecam(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offtakecam"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.IsKnownPlayerName(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(name);
			if (extPlayer.IsCharacterData())
			{
				CMD_takecam(player, extPlayer.Value);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, offtakecam заменён на takecam", 3000);
				return;
			}
			int targetUuid = Main.PlayerUUIDs[name];
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			int adminUuid = characterData.UUID;
			int adminLvl = characterData.AdminLVL;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					bool revoked = await NeptuneEvo.Character.CamAccess.Repository.RevokeAsync(targetUuid);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
							{
								if (!revoked)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять доступ (персонаж не найден или доступ уже отсутствует)", 3000);
								}
								else
								{
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, $"Доступ к /cam снят с {name.Replace('_', ' ')} (#{targetUuid})", 5000);
									GameLog.Admin(adminUuid, "offtakecam", targetUuid);
									Admin.AdminsLog(adminLvl, $"{player2.Name} ({player2.Value}) снял /cam (offline) с {name} (#{targetUuid})", 2, "#FFB833", highRankActionHide: true, 8);
								}
							}
						}
						catch (Exception arg)
						{
							Log.Write($"CMD_offtakecam NAPI.Task Exception: {arg}");
						}
					}, "CMD_offtakecam", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5022);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_offtakecam", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5016) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offtakecam Exception: " + ex.ToString());
		}
	}

	[Command("givemoney")]
	public static void CMD_adminGiveMoney(ExtPlayer player, int id, long money)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else if (!playerByID.IsCharacterData())
			{
				Admin.giveBankMoney(player, id, money);
			}
			else
			{
				Admin.giveMoney(player, playerByID, money);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGiveMoney Exception: " + ex.ToString());
		}
	}

	[Command("offgivemoney")]
	public static void CMD_adminOffGiveMoney(ExtPlayer player, string name, long money)
	{
		try
		{
			Admin.OffGiveMoney(player, name, money);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminOffGiveMoney Exception: " + ex.ToString());
		}
	}

	[Command("delleader", GreedyArg = true)]
	public static void CMD_delleader(ExtPlayer player, string args)
	{
		try
		{
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /delleader [ID или UUID]");
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID != null)
			{
				Admin.delFracLeader(player, playerByID);
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value);
			if (playerByUUID != null)
			{
				Admin.delFracLeader(player, playerByUUID);
			}
			else
			{
				Admin.delFracLeaderOffline(player, value);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delleader Exception: " + ex.ToString());
		}
	}

	[Command("offdelleader")]
	public static void CMD_offdelleader(ExtPlayer player, string name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offdelleader", (string resolved) =>
			{
				CMD_offdelleader(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offdelleader") || player.GetCharacterData() == null)
			{
				return;
			}
			ExtPlayer extPlayer = AdminTargetLookup.FindOnline(name);
			if (extPlayer != null && extPlayer.IsCharacterData())
			{
				Admin.delFracLeader(player, extPlayer);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, использована команда delleader", 3000);
				return;
			}
			FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(name);
			if (fractionMemberData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден или не состоит во фракции", 3000);
			}
			else
			{
				Admin.delFracLeaderOffline(player, fractionMemberData.UUID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offdelleader Exception: " + ex.ToString());
		}
	}

	[Command("deljob")]
	public static void CMD_deljob(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				Admin.delJob(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deljob Exception: " + ex.ToString());
		}
	}

	[Command("veh")]
	public static void CMD_createVehicle(ExtPlayer player, string name, int a, int b)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "veh"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			uint num = (uint)NAPI.Util.VehicleNameToModel(name);
			ExtVehicle extVehicle;
			if (num != 0)
			{
				extVehicle = VehicleStreaming.CreateVehicle(num, player.Position, player.Rotation.Z, 0, 0, "", byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
			}
			else
			{
				if (!CommandsAccess.HasMinAdminRank(player, "veh_custommodel_min"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорта с таким названием не было найдено", 3000);
					return;
				}
				extVehicle = VehicleStreaming.CreateVehicle(NAPI.Util.GetHashKey(name), player.Position, player.Rotation.Z, 0, 0, "", byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
			}
			if (!(extVehicle == null))
			{
				Trigger.Dimension(extVehicle, UpdateData.GetPlayerDimension(player));
				extVehicle.NumberPlate = "ADMIN";
				extVehicle.PrimaryColor = a;
				extVehicle.SecondaryColor = b;
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) создал машину({name},{extVehicle.Value})");
				GameLog.Admin(player.GetCharacterData()?.UUID, "vehCreate(" + name + ")");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createVehicle Exception: " + ex.ToString());
		}
	}

	[Command("vehs")]
	public static void CMD_createVehicles(ExtPlayer player, string name, int a, int b, byte count)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vehs"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (count >= 1 && count <= 20)
			{
				uint num = (uint)NAPI.Util.VehicleNameToModel(name);
				if (num != 0)
				{
					for (byte b2 = 0; b2 != count; b2++)
					{
						ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(num, new Vector3(player.Position.X + (float)(4 * b2), player.Position.Y, player.Position.Z), player.Rotation.Z, a, b, "ADMIN", byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
						if (!(extVehicle == null))
						{
							Trigger.Dimension(extVehicle, UpdateData.GetPlayerDimension(player));
							extVehicle.NumberPlate = "ADMIN";
							extVehicle.PrimaryColor = a;
							extVehicle.SecondaryColor = b;
						}
					}
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) создал {count} машин({name})");
					GameLog.Admin(player.GetCharacterData()?.UUID, $"vehsCreate({count} {name})");
					return;
				}
				if (!CommandsAccess.HasMinAdminRank(player, "veh_custommodel_min"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорта с таким названием не было найдено", 3000);
					return;
				}
				uint hashKey = NAPI.Util.GetHashKey(name);
				for (byte b3 = 0; b3 != count; b3++)
				{
					ExtVehicle extVehicle2 = VehicleStreaming.CreateVehicle(hashKey, new Vector3(player.Position.X + (float)(4 * b3), player.Position.Y, player.Position.Z), player.Rotation.Z, a, b, "ADMIN", byte.MaxValue, locked: false, engine: true, 0u, 9999, -1, cm: false, cd: false, cmk: false, player.Name, VehicleAccess.Admin);
					if (!(extVehicle2 == null))
					{
						Trigger.Dimension(extVehicle2, UpdateData.GetPlayerDimension(player));
						extVehicle2.NumberPlate = "ADMIN";
						extVehicle2.PrimaryColor = a;
						extVehicle2.SecondaryColor = b;
					}
				}
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) создал {count} машин({name})");
				GameLog.Admin(player.GetCharacterData()?.UUID, $"vehsCreate({count} {name})");
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Одновременно создать можно до 20 машин", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createVehicles Exception: " + ex.ToString());
		}
	}

	[Command("aclear", GreedyArg = true)]
	public static void ACMD_aclear(ExtPlayer player, string target, string reason)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "aclear"))
			{
				aclear(player, target, reason);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ACMD_aclear Exception: " + ex.ToString());
		}
	}

	[Command("awiperetry", Alias = "Используйте: /awiperetry [uuid|name]")]
	public static void ACMD_awiperetry(ExtPlayer player, string target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "awiperetry"))
			{
				return;
			}
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					int result = 0;
					if ((!int.TryParse(target, out result) || result <= 0) && (!Main.TryGetUuidByName(target.Trim().Replace(' ', '_'), out result) || result <= 0))
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Цель не найдена", 3000);
						}, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5292);
					}
					else
					{
						CharacterWipeJobs.WipeJob job = await CharacterWipeJobs.FindActiveByTargetAsync(result).ConfigureAwait(continueOnCapturedContext: false);
						if (job == null)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Активный wipe job не найден", 3000);
							}, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5301);
						}
						else if (job.Status != "dead")
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Job #{job.Id} status={job.Status} phase={job.Phase}", 4000);
							}, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5308);
						}
						else if (!(await CharacterWipeJobs.RetryDeadAsync(job.Id).ConfigureAwait(continueOnCapturedContext: false)))
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось перезапустить wipe job", 3000);
							}, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5316);
						}
						else
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Wipe job #{job.Id} поставлен на повтор", 3000);
							}, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5321);
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"ACMD_awiperetry: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ACMD_awiperetry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5283);
		}
		catch (Exception arg)
		{
			Log.Write($"ACMD_awiperetry Exception: {arg}");
		}
	}

	[Command("awipeabort", Alias = "Используйте: /awipeabort [uuid|name]")]
	public static void ACMD_awipeabort(ExtPlayer player, string target)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "awipeabort"))
			{
				return;
			}
			CharacterData adminData = player.GetCharacterData();
			if (adminData == null)
			{
				return;
			}
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					int result = 0;
					if ((!int.TryParse(target, out result) || result <= 0) && (!Main.TryGetUuidByName(target.Trim().Replace(' ', '_'), out result) || result <= 0))
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Цель не найдена", 3000);
						}, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5354);
					}
					else
					{
						CharacterWipeJobs.WipeJob job = await CharacterWipeJobs.FindActiveByTargetAsync(result).ConfigureAwait(continueOnCapturedContext: false);
						if (job == null)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Активный wipe job не найден", 3000);
							}, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5363);
						}
						else if (job.Status != "dead")
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Job #{job.Id} status={job.Status} phase={job.Phase}", 4000);
							}, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5370);
						}
						else
						{
							var (flag, error) = await CharacterWipeJobs.AbortDeadAsync(job.Id, adminData.UUID).ConfigureAwait(continueOnCapturedContext: false);
							if (!flag)
							{
								Trigger.SetMainTask(() =>
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Abort отказан: " + error, 4000);
								}, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5380);
							}
							else
							{
								Trigger.SetMainTask(() =>
								{
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Wipe job #{job.Id} aborted, login разблокирован", 3000);
								}, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5386);
							}
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"ACMD_awipeabort: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ACMD_awipeabort", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5345);
		}
		catch (Exception arg)
		{
			Log.Write($"ACMD_awipeabort Exception: {arg}");
		}
	}

	private static string[] AclearInventoryLocations(int uuid)
	{
		return new string[4]
		{
			$"warehouse_{uuid}",
			$"tent_{uuid}",
			$"char_{uuid}",
			$"marketStorage_{uuid}"
		};
	}

	private static string AclearFurnitureLocation(int houseId, int furnitureKey)
	{
		return $"furniture_{houseId}_{furnitureKey}";
	}

	private static List<int> AclearCollectSqlIds(string locationName)
	{
		List<int> list = new List<int>();
		if (string.IsNullOrEmpty(locationName))
		{
			return list;
		}
		if (!NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null)
		{
			return list;
		}
		foreach (ConcurrentDictionary<int, InventoryItemData> value2 in value.Values)
		{
			if (value2 == null)
			{
				continue;
			}
			foreach (InventoryItemData value3 in value2.Values)
			{
				if (value3 != null && value3.ItemId != ItemId.Debug && value3.SqlId > 0)
				{
					list.Add(value3.SqlId);
				}
			}
		}
		return list;
	}

	private static async Task AclearDeleteNotesAsync(IEnumerable<int> sqlIds)
	{
		List<int> list = ((sqlIds != null) ? sqlIds.Where((int id) => id > 0).Distinct().ToList() : null);
		if (list == null || list.Count == 0)
		{
			return;
		}
		using MySqlCommand cmd = new MySqlCommand
		{
			CommandText = "DELETE FROM `notes` WHERE `Item_Id` IN (" + string.Join(",", list) + ")"
		};
		await MySQL.ExecuteAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task AclearWipeLocationAsync(string locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return;
		}
		NeptuneEvo.Chars.Repository.EnsureLoaded(locationName);
		List<int> list = new List<int>(AclearCollectSqlIds(locationName));
		List<string> extraLocations = new List<string>();
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(locationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null)
		{
			foreach (ConcurrentDictionary<int, InventoryItemData> value3 in value.Values)
			{
				if (value3 == null)
				{
					continue;
				}
				foreach (InventoryItemData value4 in value3.Values)
				{
					if (value4 != null && value4.ItemId != ItemId.Debug && value4.SqlId > 0)
					{
						if (value4.ItemId == ItemId.Bag)
						{
							extraLocations.Add($"backpack_{value4.SqlId}");
						}
						if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(value4.ItemId, out ItemsInfo value2) && (value2.functionType == newItemType.Weapons || value2.functionType == newItemType.MeleeWeapons))
						{
							string text = $"weapon_{value4.SqlId}";
							extraLocations.Add(text);
							NeptuneEvo.Chars.Repository.EnsureLoaded(text);
							list.AddRange(AclearCollectSqlIds(text));
						}
					}
				}
			}
		}
		extraLocations = extraLocations.Distinct().ToList();
		await AclearDeleteNotesAsync(list).ConfigureAwait(continueOnCapturedContext: false);
		foreach (string item in extraLocations)
		{
			await NeptuneEvo.Chars.Repository.RemoveAllAsync(item).ConfigureAwait(continueOnCapturedContext: false);
		}
		await NeptuneEvo.Chars.Repository.RemoveAllAsync(locationName).ConfigureAwait(continueOnCapturedContext: false);
		foreach (string item2 in extraLocations)
		{
			await AclearAssertPurgedAsync(item2).ConfigureAwait(continueOnCapturedContext: false);
		}
		await AclearAssertPurgedAsync(locationName).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task AclearAssertPurgedAsync(string locationName)
	{
		if (string.IsNullOrEmpty(locationName))
		{
			return;
		}
		using MySqlCommand cmd = new MySqlCommand
		{
			CommandText = "SELECT 1 FROM `items_data` WHERE `data_id`=@d LIMIT 1"
		};
		cmd.Parameters.AddWithValue("@d", locationName);
		using DataTable dataTable = await MySQL.ReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable.Rows.Count > 0)
		{
			throw new InvalidOperationException("wipe inventory leftover " + locationName);
		}
	}

	private static List<string> AclearClearHouseFurniture(House house)
	{
		List<string> list = new List<string>();
		if (house == null)
		{
			return list;
		}
		int iD = house.ID;
		FurnitureManager.EnsureHouseFurniture(iD);
		if (!FurnitureManager.HouseFurnitures.ContainsKey(iD))
		{
			return list;
		}
		house.DestroyFurnitures();
		foreach (KeyValuePair<int, HouseFurniture> item in FurnitureManager.HouseFurnitures[iD])
		{
			list.Add(AclearFurnitureLocation(iD, item.Key));
		}
		FurnitureManager.HouseFurnitures[iD] = new Dictionary<int, HouseFurniture>();
		house.IsFurnitureSave = true;
		return list;
	}

	private static void AclearReleaseTent(int uuid)
	{
		foreach (KeyValuePair<int, TentData> tentsDatum in NeptuneEvo.Inventory.Tent.Repository.TentsData)
		{
			if (tentsDatum.Value != null && tentsDatum.Value.UUID == uuid)
			{
				if (tentsDatum.Value.shape != null && tentsDatum.Value.shape.Exists)
				{
					CustomColShape.DeleteColShape(tentsDatum.Value.shape);
				}
				tentsDatum.Value.shape = null;
				tentsDatum.Value.player = null;
				tentsDatum.Value.RentTime = DateTime.MinValue;
				tentsDatum.Value.slotToPrice = new Dictionary<int, int>();
				tentsDatum.Value.UUID = -1;
			}
		}
	}

	private static void AclearDeletePetsLive(int uuid)
	{
		foreach (KeyValuePair<ExtPed, PetData> item in NeptuneEvo.PedSystem.Pet.Repository.PetsData.Where((KeyValuePair<ExtPed, PetData> p) => p.Value != null && p.Value.OwnerUUID == uuid).ToList())
		{
			try
			{
				item.Key?.Delete();
			}
			catch
			{
			}
			if (item.Key != null)
			{
				NeptuneEvo.PedSystem.Pet.Repository.PetsData.TryRemove(item.Key, out PetData _);
			}
		}
	}

	private static void AclearDeletePetsSql(int uuid)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand
		{
			CommandText = "DELETE FROM `pet` WHERE `OwnerUUID`=@val0"
		};
		mySqlCommand.Parameters.AddWithValue("@val0", uuid);
		MySQL.Query(mySqlCommand);
	}

	public static void aclear(ExtPlayer player, string targetName, string reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!Main.IsKnownPlayerName(targetName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек с таким именем не найден", 3000);
				}
				else if (ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(targetName)).IsCharacterData())
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Невозможно очистить персонажа, который находится в игре", 3000);
				}
				else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
				{
					Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {sessionData.Name} ({sessionData.Value}) был снят системой за причину в наказании: {reason}", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				}
				else if (Admin.CheckMe(player, 5))
				{
					AclearCore(sessionData.Name, characterData.UUID, characterData.AdminLVL, targetName, reason, player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ACMD_aclear Exception: " + ex.ToString());
		}
	}

	public static string? AclearFromDb(string adminName, int adminUuid, int adminLvl, string targetName, string reason)
	{
		try
		{
			if (!Main.IsKnownPlayerName(targetName))
			{
				return "target_not_found";
			}
			if (ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(targetName)).IsCharacterData())
			{
				return "target_online";
			}
			if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
			{
				return "blocked_reason";
			}
			AclearCore(adminName, adminUuid, adminLvl, targetName, reason, null);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"AclearFromDb Exception: {arg}");
			return "exception";
		}
	}

	private static void AclearCore(string adminName, int adminUuid, int adminLvl, string targetName, string reason, ExtPlayer? notifyPlayer)
	{
		int tuuid = Main.PlayerUUIDs[targetName];
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				var (flag, flag2, wipeJob, text) = await CharacterWipeJobs.EnqueueOrGetAsync(adminName, adminUuid, adminLvl, targetName, tuuid, reason).ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text))
				{
					if (notifyPlayer != null)
					{
						string err = text;
						Trigger.SetMainTask(() =>
						{
							Notify.Send(notifyPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось поставить wipe job: " + err, 3000);
						}, "AclearCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5624);
					}
				}
				else if (!(notifyPlayer == null) && wipeJob != null)
				{
					ExtPlayer notify = notifyPlayer;
					ulong jobId = wipeJob.Id;
					string jobStatus = wipeJob.Status;
					string jobPhase = wipeJob.Phase;
					string lastError = wipeJob.LastError;
					if (flag2)
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(notify, NotifyType.Success, NotifyPosition.BottomCenter, $"Wipe job #{jobId} перезапущен для {targetName}", 4000);
						}, "AclearCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5641);
					}
					else if (flag)
					{
						Trigger.SetMainTask(() =>
						{
							Notify.Send(notify, NotifyType.Success, NotifyPosition.BottomCenter, $"Wipe job #{jobId} создан для {targetName}", 4000);
						}, "AclearCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5649);
					}
					else
					{
						string detail = (string.IsNullOrEmpty(lastError) ? "" : (": " + ((lastError.Length <= 80) ? lastError : lastError.Substring(0, 80))));
						Trigger.SetMainTask(() =>
						{
							Notify.Send(notify, NotifyType.Warning, NotifyPosition.BottomCenter, $"Wipe job #{jobId} уже идёт ({jobStatus}/{jobPhase}){detail}", 5000);
						}, "AclearCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5658);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"aclear enqueue Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AclearCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5613) != TaskQueueAdmitResult.Accepted && notifyPlayer != null)
		{
			Notify.Send(notifyPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static Task WipeMarketStorageForCharacterAsync(int tuuid)
	{
		return AclearWipeLocationAsync($"marketStorage_{tuuid}");
	}

	public static async Task WipePropertiesVehiclesPetsFractionAsync(ulong wipeJobId, int tuuid, CharacterWipeJobs.WipePayload payload)
	{
		await Trigger.RunOnMainThreadAsync(() =>
		{
			FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(tuuid);
			if (fractionMemberData != null)
			{
				NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fractionMemberData.Id, tuuid);
			}
		}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5683).ConfigureAwait(continueOnCapturedContext: false);
		if (payload.BusinessIds.Count > 0)
		{
			foreach (int businessId in payload.BusinessIds)
			{
				int ownerUuid = 0;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (BusinessManager.BizList.TryGetValue(businessId, out Business value) && value != null)
					{
						ownerUuid = value.OwnerUuid;
					}
				}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5695).ConfigureAwait(continueOnCapturedContext: false);
				if (ownerUuid <= 0)
				{
					continue;
				}
				if (!(await PropertyOwnershipStore.TryCommitAsync($"wipe:{wipeJobId}:biz:{businessId}", OwnershipAssetKind.business, businessId, ownerUuid, 0, "wipe_clear").ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"wipe job={wipeJobId} biz clear failed id={businessId}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.business, businessId, ownerUuid);
					if (BusinessManager.BizList.TryGetValue(businessId, out Business value) && value != null)
					{
						NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<House>(), new List<Business> { value });
					}
				}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5712).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		foreach (int atmId in payload.AtmIds)
		{
			int ownerUuid2 = 0;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				AtmData byId = NeptuneEvo.Atms.Repository.GetById((uint)atmId);
				if (byId != null)
				{
					ownerUuid2 = byId.OwnerUuid;
				}
			}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5724).ConfigureAwait(continueOnCapturedContext: false);
			if (ownerUuid2 > 0)
			{
				if (!(await PropertyOwnershipStore.TryCommitAsync($"wipe:{wipeJobId}:atm:{atmId}", OwnershipAssetKind.atm, atmId, ownerUuid2, 0, "wipe_clear").ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"wipe job={wipeJobId} atm clear failed id={atmId}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.atm, atmId, ownerUuid2);
				}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5742).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		if (payload.HouseIds.Count > 0)
		{
			foreach (int houseId in payload.HouseIds)
			{
				int ownerUuid3 = 0;
				List<string> furnitureLocs = new List<string>();
				FurnitureManager.EnsureHouseFurniture(houseId);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					House house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == houseId);
					if (house != null)
					{
						ownerUuid3 = house.OwnerUuid;
						furnitureLocs = AclearClearHouseFurniture(house);
					}
				}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5753).ConfigureAwait(continueOnCapturedContext: false);
				foreach (string item in furnitureLocs)
				{
					await AclearWipeLocationAsync(item).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (ownerUuid3 <= 0)
				{
					continue;
				}
				if (!(await PropertyOwnershipStore.TryCommitAsync($"wipe:{wipeJobId}:house:{houseId}", OwnershipAssetKind.house, houseId, ownerUuid3, 0, "wipe_clear").ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException($"wipe job={wipeJobId} house clear failed id={houseId}");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					MarketplaceOwnership.ProjectClear(OwnershipAssetKind.house, houseId, ownerUuid3);
					House house = HouseManager.Houses.FirstOrDefault((House x) => x.ID == houseId);
					if (house != null)
					{
						NeptuneEvo.Houses.Rieltagency.Repository.OnPayDay(new List<House> { house }, new List<Business>());
					}
				}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5776).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (House house2 in HouseManager.Houses)
			{
				if (house2.Roommates.Remove(tuuid))
				{
					house2.IsSave = true;
				}
			}
			foreach (VehicleLombardEntry item2 in VehicleLombardRepository.GetActiveBySeller(tuuid))
			{
				VehicleLombardRepository.ForceExpire(item2.Id);
			}
			AclearDeletePetsLive(tuuid);
		}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5786).ConfigureAwait(continueOnCapturedContext: false);
		AclearDeletePetsSql(tuuid);
		if (payload.VehicleIds.Count <= 0)
		{
			return;
		}
		foreach (int vehicleId in payload.VehicleIds)
		{
			await VehicleManager.EnsureVehicleLoadedBySqlIdAsync(vehicleId).ConfigureAwait(continueOnCapturedContext: false);
		}
		List<(int SqlId, string Number)> toRemove = new List<(int, string)>();
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (int vehicleId2 in payload.VehicleIds)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(vehicleId2);
				if (vehicleToAutoId != null && !string.IsNullOrEmpty(vehicleToAutoId.Number))
				{
					toRemove.Add((vehicleToAutoId.SqlId, vehicleToAutoId.Number));
				}
			}
		}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5808).ConfigureAwait(continueOnCapturedContext: false);
		foreach (var veh in toRemove)
		{
			await AclearWipeLocationAsync(VehicleManager.GetVehicleToInventory(veh.SqlId)).ConfigureAwait(continueOnCapturedContext: false);
			await AclearWipeLocationAsync("vehicle_" + veh.Number).ConfigureAwait(continueOnCapturedContext: false);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (var item3 in toRemove)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleData = VehicleManager.GetVehicleToAutoId(item3.SqlId) ?? VehicleManager.GetVehicleToNumber(item3.Number);
				if (vehicleData != null && !string.IsNullOrEmpty(vehicleData.Number))
				{
					NeptuneEvo.Businesses.MarketPlace.Manager.OnVehicleOwnerChanged(vehicleData);
					NeptuneEvo.VehicleModel.ChipTuning.Controller.RemoveByVehicleId(vehicleData.SqlId);
					VehicleManager.Remove(vehicleData.Number);
				}
			}
		}, "WipePropertiesVehiclesPetsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5825).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task WipeInventoriesAccountsAndCharacterRowAsync(CharacterWipeJobs.WipeJob job)
	{
		long wipeVersion = checked((long)job.Id);
		int tuuid = job.TargetUuid;
		string targetName = job.TargetName;
		CharacterWipeJobs.WipePayload payload = (string.IsNullOrEmpty(job.PayloadJson) ? new CharacterWipeJobs.WipePayload() : (JsonConvert.DeserializeObject<CharacterWipeJobs.WipePayload>(job.PayloadJson) ?? new CharacterWipeJobs.WipePayload()));
		using (MySqlCommand readSim = new MySqlCommand("SELECT `sim` FROM `characters` WHERE `uuid`=@uuid"))
		{
			readSim.Parameters.AddWithValue("@uuid", tuuid);
			using DataTable rows = await MySQL.ReadAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (rows.Rows.Count != 1)
			{
				throw new InvalidOperationException("Wipe character row is missing");
			}
			int num = ((rows.Rows[0][0] == DBNull.Value) ? (-1) : Convert.ToInt32(rows.Rows[0][0]));
			if (num > 0 && payload.Sim != num)
			{
				payload.Sim = num;
				string payloadJson = JsonConvert.SerializeObject(payload);
				if (!(await CharacterWipeJobs.UpdatePayloadAsync(job.Id, payloadJson).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException("Wipe job lost lease before SIM reset");
				}
				job.PayloadJson = payloadJson;
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			AclearReleaseTent(tuuid);
		}, SqlExecutionScope.CurrentToken, "WipeInventoriesAccountsAndCharacterRowAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5867).ConfigureAwait(continueOnCapturedContext: false);
		string[] array = AclearInventoryLocations(tuuid);
		foreach (string text in array)
		{
			if (!text.StartsWith("marketStorage_"))
			{
				await AclearWipeLocationAsync(text).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `questschar` WHERE `char_id`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `phoneinfo` WHERE `uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `phonemessage` WHERE `fromUuid`=@val0 OR `toUuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `phonetinder` WHERE `uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "UPDATE `accounts` SET `TraceCoins`=0,`RubleCoins`=0,`CollectionGifts`=NULL WHERE `character1`=@val0 OR `character2`=@val0 OR `character3`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `cases` WHERE `uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `lottery_players` WHERE `player`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `cctv_fine_cooldowns` WHERE `holder_uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `marketplace_reports` WHERE `reporter_uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (payload.WeddingPartnerUuid > 0)
		{
			await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(payload.WeddingPartnerUuid) }, async () =>
			{
				using MySqlCommand cmdPartner = new MySqlCommand
				{
					CommandText = "UPDATE `characters` SET `WeddingUUID`=0,`WeddingName`=NULL WHERE `uuid`=@partner AND `WeddingUUID`=@target"
				};
				cmdPartner.Parameters.AddWithValue("@partner", payload.WeddingPartnerUuid);
				cmdPartner.Parameters.AddWithValue("@target", tuuid);
				await MySQL.ExecuteAsync(cmdPartner, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				using MySqlCommand readPartner = new MySqlCommand("SELECT `WeddingUUID`,`WeddingName` FROM `characters` WHERE `uuid`=@partner");
				readPartner.Parameters.AddWithValue("@partner", payload.WeddingPartnerUuid);
				using DataTable rows2 = await MySQL.ReadAsync(readPartner, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				if (rows2.Rows.Count == 1)
				{
					int weddingUuid = Convert.ToInt32(rows2.Rows[0][0]);
					string weddingName = CharacterJsonCodec.CoalesceEmpty(CharacterJsonCodec.NullIfEmptyWedding(Convert.ToString(rows2.Rows[0][1])));
					await Trigger.RunOnMainThreadAsync(() =>
					{
						CharacterData characterData = Main.GetPlayerByUUID(payload.WeddingPartnerUuid)?.GetCharacterData();
						if (characterData?.UUID == payload.WeddingPartnerUuid)
						{
							characterData.WeddingUUID = weddingUuid;
							characterData.WeddingName = weddingName;
						}
					}, SqlExecutionScope.CurrentToken, "WipeInventoriesAccountsAndCharacterRowAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 5967).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `friends` WHERE `first`=@name OR `second`=@name"
		})
		{
			readSim.Parameters.AddWithValue("@name", targetName);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `battlepass` WHERE `userId`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `armor_skin_unlocks` WHERE `character_uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		using (MySqlCommand readSim = new MySqlCommand
		{
			CommandText = "DELETE FROM `armor_skin_equipped` WHERE `character_uuid`=@val0"
		})
		{
			readSim.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(readSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(tuuid) }, async () =>
		{
			await SmsBattlePassProgressStore.CancelCharacterAsync(tuuid, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand cmdChar = new MySqlCommand
			{
				CommandText = "UPDATE `characters` SET\r\n                                `sim`=-1,\r\n                                `time`=JSON_SET(IF(JSON_VALID(`time`) AND JSON_TYPE(`time`)='OBJECT',`time`,'{}'),\r\n                                    '$.SmsBattlePassWipeVersion',@wipeVersion),\r\n                                `cardtype`=0,\r\n                                `AbonimentTime`=0,\r\n                                `licenses`=NULL,\r\n                                `warns`=0,\r\n                                `warninfo`=NULL,\r\n                                `unwarn`=@unwarn,\r\n                                `unmute`=0,\r\n                                `ungunban`=0,\r\n                                `wanted`=NULL,\r\n                                `arrest`=0,\r\n                                `arrestinfo`=NULL,\r\n                                `demorgan`=0,\r\n                                `demorganinfo`=NULL,\r\n                                `work`=0,\r\n                                `onduty`=NULL,\r\n                                `jobskills`=NULL,\r\n                                `cam_access`=0,\r\n                                `free_lucky_wheel_spins`=0,\r\n                                `lucky_wheel_last_spin`=NULL,\r\n                                `login_streak_day`=0,\r\n                                `login_streak_last_date`=NULL,\r\n                                `achiev`=NULL,\r\n                                `FractionTasksData`=NULL,\r\n                                `SelectedQuest`=@selectedQuest,\r\n                                `MissionTask`=NULL,\r\n                                `starter_packs`=NULL,\r\n                                `WeddingUUID`=0,\r\n                                `WeddingName`=NULL,\r\n                                `IsBannedMP`=0,\r\n                                `BanMPReason`=NULL,\r\n                                `IsBannedCrime`=0,\r\n                                `BanCrimeReason`=NULL,\r\n                                `premium_tier`=0,\r\n                                `premium_until`=NULL,\r\n                                `premium_property_grace_until`=NULL,\r\n                                `premium_last_tc_hour`=NULL,\r\n                                `premium_daily_case_day`=0,\r\n                                `drug_addiction_uses`=0,\r\n                                `drug_addiction_active`=0,\r\n                                `hitman_order_cd_until`=0,\r\n                                `hitman_victim_protected_until`=0\r\n                            WHERE `uuid`=@val0"
			};
			cmdChar.Parameters.AddWithValue("@unwarn", DateTime.MinValue);
			cmdChar.Parameters.AddWithValue("@selectedQuest", Zdobich.QuestName);
			cmdChar.Parameters.AddWithValue("@wipeVersion", wipeVersion);
			cmdChar.Parameters.AddWithValue("@val0", tuuid);
			await MySQL.ExecuteAsync(cmdChar, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (payload.Sim > 0)
				{
					NeptuneEvo.Players.Phone.Sim.Repository.RemoveAssignment(payload.Sim, tuuid);
				}
				CharacterData characterData = Main.GetPlayerByUUID(tuuid)?.GetCharacterData();
				if (characterData != null && characterData.UUID == tuuid)
				{
					characterData.Time.SmsBattlePassWipeVersion = wipeVersion;
				}
			}, SqlExecutionScope.CurrentToken, "WipeInventoriesAccountsAndCharacterRowAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6068).ConfigureAwait(continueOnCapturedContext: false);
		}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	[Command("fclear")]
	public static void CMD_ClearFraction(ExtPlayer player, byte fraction)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "fclear") && fraction > 0 && fraction <= Configs.FractionCount)
			{
				GameLog.FracLog(fraction, -1, -1, player.Name, "-1", "fClear");
				Notify.Send(player, NotifyType.Success, NotifyPosition.Center, "Вы начали очищение фракции " + (NeptuneEvo.Fractions.Manager.GetName(fraction) ?? $"Frac#{fraction}") + "!", 3000);
				SyncThread.FClearBackground(player, fraction);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ClearFraction Exception: " + ex.ToString());
		}
	}

	[Command("carnumber")]
	public static void CMD_Carnumber(ExtPlayer player, string number)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "carnumber"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (number.Length > 8)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Количество символов в номерном знаке не может превышать 8.", 3000);
				return;
			}
			if (VehicleManager.NeedsVehicleLoadByNumber(number) && Trigger.IsOnMainThread)
			{
				string hopNumber = number;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						CMD_Carnumber(live, hopNumber);
					}, "CMD_Carnumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6113);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_Carnumber", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6110) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
			if (vehicleToNumber != null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Номер машины: " + number + " | Модель: " + vehicleToNumber.Model + " | Владелец: " + vehicleToNumber.Holder, 6000);
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проверяет владельца машины {number} ({vehicleToNumber.Holder})");
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не найдено машины с таким номерным знаком.", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Carnumber Exception: " + ex.ToString());
		}
	}

	[Command("vehcustom")]
	public static void CMD_ApplyCustom(ExtPlayer player, int cat = -1, int id = -1)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vehcustom") || !player.IsInVehicle || player.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			string numberPlate = extVehicle.NumberPlate;
			if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
			{
				string hopNumber = numberPlate;
				int hopCat = cat;
				int hopId = id;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(hopNumber);
					if (vehicleToNumber2 != null)
					{
						await VehicleManager.EnsureComponentsLoadedAsync(vehicleToNumber2).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						CMD_ApplyCustom(live, hopCat, hopId);
					}, "CMD_ApplyCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6155);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_ApplyCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6149) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber == null)
			{
				return;
			}
			VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
			if (vehicleToNumber.Components == null && vehicleToNumber.SqlId > 0 && Trigger.IsOnMainThread)
			{
				string hopNumber2 = numberPlate;
				int hopCat2 = cat;
				int hopId2 = id;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(hopNumber2);
					if (vehicleToNumber2 != null)
					{
						await VehicleManager.EnsureComponentsLoadedAsync(vehicleToNumber2).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						CMD_ApplyCustom(live, hopCat2, hopId2);
					}, "CMD_ApplyCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6174);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_ApplyCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6169) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				if (vehicleToNumber.Components == null)
				{
					return;
				}
				if (cat < 0)
				{
					VehicleManager.ApplyCustomization(extVehicle);
					VehicleManager.GetVehicleCustomization(player, extVehicle);
					return;
				}
				switch (cat)
				{
				default:
					return;
				case 0:
					vehicleToNumber.Components.Muffler = id;
					break;
				case 1:
					vehicleToNumber.Components.SideSkirt = id;
					break;
				case 2:
					vehicleToNumber.Components.Hood = id;
					break;
				case 3:
					vehicleToNumber.Components.Spoiler = id;
					break;
				case 4:
					vehicleToNumber.Components.Lattice = id;
					break;
				case 5:
					vehicleToNumber.Components.Wings = id;
					break;
				case 6:
					vehicleToNumber.Components.Roof = id;
					break;
				case 7:
					vehicleToNumber.Components.Vinyls = id;
					break;
				case 8:
					vehicleToNumber.Components.FrontBumper = id;
					break;
				case 9:
					vehicleToNumber.Components.RearBumper = id;
					break;
				case 10:
					vehicleToNumber.Components.Engine = id;
					break;
				case 11:
				{
					vehicleToNumber.Components.Turbo = id;
					bool value = vehicleToNumber.Components.Turbo == 0;
					player.Vehicle.SetSharedData("TURBO", value);
					break;
				}
				case 12:
					vehicleToNumber.Components.Horn = id;
					break;
				case 13:
					vehicleToNumber.Components.Transmission = id;
					break;
				case 14:
					vehicleToNumber.Components.WindowTint = id;
					break;
				case 15:
					vehicleToNumber.Components.Suspension = id;
					break;
				case 16:
					vehicleToNumber.Components.Brakes = id;
					break;
				case 17:
					vehicleToNumber.Components.Headlights = id;
					break;
				case 18:
					vehicleToNumber.Components.NumberPlate = id;
					break;
				case 19:
					vehicleToNumber.Components.NeonColor.Red = id;
					break;
				case 20:
					vehicleToNumber.Components.NeonColor.Green = id;
					break;
				case 21:
					vehicleToNumber.Components.NeonColor.Blue = id;
					break;
				case 22:
					vehicleToNumber.Components.NeonColor.Alpha = id;
					break;
				case 23:
					vehicleToNumber.Components.WheelsType = id;
					break;
				case 24:
					vehicleToNumber.Components.Wheels = id;
					break;
				case 25:
					vehicleToNumber.Components.WheelsColor = id;
					break;
				}
				VehicleManager.ApplyCustomization(extVehicle);
				VehicleManager.GetVehicleCustomization(player, extVehicle);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ApplyCustom Exception: " + ex.ToString());
		}
	}

	[Command("vehcustompcolor")]
	public static void CMD_ApplyCustomPColor(ExtPlayer player, int r, int g, int b, int mod = -1)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vehcustompcolor"))
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			string numberPlate = extVehicle.NumberPlate;
			if (!VehicleManager.NeedsVehicleLoadByNumber(numberPlate))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(numberPlate);
				if (vehicleToNumberCached == null || vehicleToNumberCached.Components != null || !string.IsNullOrEmpty(vehicleToNumberCached.ComponentsJson))
				{
					goto IL_00e4;
				}
			}
			if (Trigger.IsOnMainThread)
			{
				string hopNumber = numberPlate;
				int hopR = r;
				int hopG = g;
				int hopB = b;
				int hopMod = mod;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(hopNumber);
					if (vehicleToNumber2 != null)
					{
						await VehicleManager.EnsureComponentsLoadedAsync(vehicleToNumber2).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						CMD_ApplyCustomPColor(live, hopR, hopG, hopB, hopMod);
					}, "CMD_ApplyCustomPColor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6302);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_ApplyCustomPColor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6296) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			goto IL_00e4;
			IL_00e4:
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber == null)
			{
				return;
			}
			VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
			if (vehicleToNumber.Components != null)
			{
				if (mod != -1)
				{
					vehicleToNumber.Components.PrimModColor = mod;
				}
				else
				{
					vehicleToNumber.Components.PrimModColor = -1;
					Color primColor = new Color(r, g, b);
					vehicleToNumber.Components.PrimColor = primColor;
				}
				VehicleManager.ApplyCustomization(extVehicle);
				VehicleManager.GetVehicleCustomization(player, extVehicle);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ApplyCustomPColor Exception: " + ex.ToString());
		}
	}

	[Command("vehcustomscolor")]
	public static void CMD_ApplyCustomSColor(ExtPlayer player, int r, int g, int b, int mod = -1)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "vehcustomscolor"))
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null)
			{
				return;
			}
			string numberPlate = extVehicle.NumberPlate;
			if (!VehicleManager.NeedsVehicleLoadByNumber(numberPlate))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumberCached = VehicleManager.GetVehicleToNumberCached(numberPlate);
				if (vehicleToNumberCached == null || vehicleToNumberCached.Components != null || !string.IsNullOrEmpty(vehicleToNumberCached.ComponentsJson))
				{
					goto IL_00e4;
				}
			}
			if (Trigger.IsOnMainThread)
			{
				string hopNumber = numberPlate;
				int hopR = r;
				int hopG = g;
				int hopB = b;
				int hopMod = mod;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(hopNumber);
					if (vehicleToNumber2 != null)
					{
						await VehicleManager.EnsureComponentsLoadedAsync(vehicleToNumber2).ConfigureAwait(continueOnCapturedContext: false);
					}
					Trigger.SetMainTask(() =>
					{
						CMD_ApplyCustomSColor(live, hopR, hopG, hopB, hopMod);
					}, "CMD_ApplyCustomSColor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6348);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_ApplyCustomSColor", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6342) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			goto IL_00e4;
			IL_00e4:
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber == null)
			{
				return;
			}
			VehicleManager.EnsureComponentsLoaded(vehicleToNumber);
			if (vehicleToNumber.Components != null)
			{
				if (mod != -1)
				{
					vehicleToNumber.Components.SecModColor = mod;
				}
				else
				{
					vehicleToNumber.Components.SecModColor = -1;
					Color secColor = new Color(r, g, b);
					vehicleToNumber.Components.SecColor = secColor;
				}
				VehicleManager.ApplyCustomization(extVehicle);
				VehicleManager.GetVehicleCustomization(player, extVehicle);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ApplyCustomSColor Exception: " + ex.ToString());
		}
	}

	[Command("sl")]
	public static void CMD_setWeather(ExtPlayer player, bool toggle)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sl"))
			{
				ClientEvents.setWorldLightsForAll(toggle);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setWeather Exception: " + ex.ToString());
		}
	}

	[Command("sw")]
	public static void CMD_setWeather(ExtPlayer player, int weather)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "sw"))
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && NeptuneEvo.World.Weather.Repository.Update(weather))
				{
					Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) изменил погоду({weather})");
					NeptuneEvo.World.Weather.Repository.Update(weather);
					GameLog.Admin(player.GetCharacterData()?.UUID, $"setWeather({weather})");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setWeather Exception: " + ex.ToString());
		}
	}

	[Command("st")]
	public static void CMD_setTime(ExtPlayer player, short hours, short minutes, short seconds)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "st"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (hours >= 24 || minutes >= 60 || seconds >= 60 || hours <= -2 || minutes <= -2 || seconds <= -2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные, часы 0-23, минуты 0-59, секунды 0-59", 3000);
				return;
			}
			Admin.TimeChanged = false;
			Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) установил игровое время({hours} {minutes} {seconds})");
			ClientEvents.setTimeCmdForAll(hours, minutes, seconds);
			if (hours != -1 && minutes != -1 && seconds != -1)
			{
				Admin.TimeChanged = true;
				Admin.SetTime[0] = hours;
				Admin.SetTime[1] = minutes;
				Admin.SetTime[2] = seconds;
				NAPI.World.SetTime(hours, minutes, seconds);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы заморозили игровое время на {hours}ч. {minutes}м. {seconds}с. Чтобы вернуться, установите -1 -1 -1", 3000);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"setTime({hours} {minutes} {seconds})");
			}
			else
			{
				DateTime nowMsk = ServerTime.NowMsk;
				NAPI.World.SetTime(nowMsk.Hour, nowMsk.Minute, nowMsk.Second);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setTime Exception: " + ex.ToString());
		}
	}

	[Command("delobjects")]
	public static void CMD_DelObjects(ExtPlayer player, string locationName)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "delobjects") && NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(locationName))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.DelObjects = locationName;
					Trigger.OpenConfirmDialog(player, "DelObjects", "Вы хотите удалить " + locationName + "?");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_teleport Exception: " + ex.ToString());
		}
	}

	[Command("tp", GreedyArg = true)]
	public static void CMD_teleport(ExtPlayer player, string args)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tp") || AdminVanish.BlockIfVanish(player, "телепорт к игроку"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /tp [ID]");
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (CommandsAccess.RankAtLeast(characterData2.AdminLVL, "admin_chat_senior_min") && characterData2.ConfigData.AdminOption.HideMe && characterData.AdminLVL < characterData2.AdminLVL)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				Notify.Send(playerByID, NotifyType.Alert, NotifyPosition.BottomCenter, $"{player.Name} ({player.Value}) попытался телепортироваться к Вам (/tp)", 3000);
				return;
			}
			Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался к {playerByID.Name} ({playerByID.Value})", 1, "#636363", highRankActionHide: true, 8);
			GameLog.Admin(characterData.UUID, $"tp({playerByID.Position.X}, {playerByID.Position.Y}, {playerByID.Position.Z})", characterData2.UUID);
			AdminWorldIsolation.RelocateKeepingWorldFly(player, playerByID.Position + new Vector3(2.5f, 2.5f, 0f), NAPI.Entity.GetEntityDimension(playerByID));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_teleport Exception: " + ex.ToString());
		}
	}

	[Command("metpcar")]
	public static void CMD_MetpcarById(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "metpcar"))
			{
				return;
			}
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /metpcar [ID транспорта]");
			}
			else
			{
				if (AdminVanish.BlockIfVanish(player, "телепорт транспорта"))
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				{
					foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
					{
						if (allVehicle.Value != value)
						{
							continue;
						}
						ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
						Vector3 vector = new Vector3(0f, 0f, allVehicle.Rotation.Z);
						if (extVehicle != null && extVehicle.Exists)
						{
							Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировал машину к себе {extVehicle.DisplayName} ({value})", 1, "#636363", highRankActionHide: true, 9);
							VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, player.Position, vector);
						}
						else
						{
							Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировал машину к себе ({value})", 1, "#636363", highRankActionHide: true, 9);
							try
							{
								List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(allVehicle);
								if (vehicleOccupants != null)
								{
									foreach (Entity item in vehicleOccupants)
									{
										ExtPlayer extPlayer = ExtPlayer.FromEntity(item);
										if (!(extPlayer == null) && extPlayer.Exists)
										{
											TeleportDetectMonitor.ArmServerTeleport(extPlayer);
										}
									}
								}
							}
							catch
							{
							}
							NAPI.Entity.SetEntityPosition(allVehicle, player.Position);
							NAPI.Entity.SetEntityRotation(allVehicle, vector);
						}
						GameLog.Admin(player.GetCharacterData()?.UUID, $"tpcar({value})");
						break;
					}
					return;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpcar Exception: " + ex.ToString());
		}
	}

	[Command("metpcarnumber")]
	public static void CMD_Metpcar(ExtPlayer player, string number)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "metpcar") || AdminVanish.BlockIfVanish(player, "телепорт транспорта"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (VehicleManager.NeedsVehicleLoadByNumber(number) && Trigger.IsOnMainThread)
			{
				string hopNumber = number;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						CMD_Metpcar(live, hopNumber);
					}, "CMD_Metpcar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6599);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_Metpcar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6596) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			if (VehicleManager.GetVehicleToNumber(number) == null)
			{
				player.SendNotification("Vehicle with this number plate not found.");
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.NumberPlate != number)
				{
					continue;
				}
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
				Vector3 vector = new Vector3(0f, 0f, allVehicle.Rotation.Z);
				if (extVehicle != null && extVehicle.Exists)
				{
					Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировал машину к себе {extVehicle.DisplayName} ({number})", 1, "#636363", highRankActionHide: true, 9);
					VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, player.Position, vector);
				}
				else
				{
					Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировал машину к себе ({number})", 1, "#636363", highRankActionHide: true, 9);
					try
					{
						List<Entity> vehicleOccupants = NAPI.Vehicle.GetVehicleOccupants(allVehicle);
						if (vehicleOccupants != null)
						{
							foreach (Entity item in vehicleOccupants)
							{
								ExtPlayer extPlayer = ExtPlayer.FromEntity(item);
								if (!(extPlayer == null) && extPlayer.Exists)
								{
									TeleportDetectMonitor.ArmServerTeleport(extPlayer);
								}
							}
						}
					}
					catch
					{
					}
					NAPI.Entity.SetEntityPosition(allVehicle, player.Position);
					NAPI.Entity.SetEntityRotation(allVehicle, vector);
				}
				GameLog.Admin(player.GetCharacterData()?.UUID, "tpcar(" + number + ")");
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Metpcar Exception: " + ex.ToString());
		}
	}

	[Command("tpcar")]
	public static void CMD_tpTocar(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tpcar") || AdminVanish.BlockIfVanish(player, "телепорт к транспорту"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.Value == id)
				{
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
					if (!(extVehicle == null))
					{
						Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался к машине {extVehicle.DisplayName} ({id})", 1, "#636363", highRankActionHide: true, 9);
						AdminWorldIsolation.RelocateKeepingWorldFly(player, allVehicle.Position, UpdateData.GetVehicleDimension(extVehicle));
						GameLog.Admin(player.GetCharacterData()?.UUID, $"tptocar({id})");
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpTocar Exception: " + ex.ToString());
		}
	}

	[Command("tpcarnumber")]
	public static void CMD_tpcarnumber(ExtPlayer player, string veh_number)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "tpcarnumber") || AdminVanish.BlockIfVanish(player, "телепорт к транспорту"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.NumberPlate != null && !(allVehicle.NumberPlate != veh_number))
				{
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
					if (!(extVehicle == null))
					{
						Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) телепортировался к машине {extVehicle.DisplayName} (ID: {allVehicle.Value}; Number: {allVehicle.NumberPlate})", 1, "#636363", highRankActionHide: true, 9);
						AdminWorldIsolation.RelocateKeepingWorldFly(player, allVehicle.Position, UpdateData.GetVehicleDimension(extVehicle));
						GameLog.Admin(player.GetCharacterData()?.UUID, "tpcarnumber(" + veh_number + ")");
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpcarnumber Exception: " + ex.ToString());
		}
	}

	[Command("setdimcar")]
	public static void CMD_Setdimcar(ExtPlayer player, int id, int newDimensionNumber)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "setdimcar"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.Value == id)
				{
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
					if (!(extVehicle == null))
					{
						Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) изменил dimension машины {extVehicle.DisplayName} ({id}) на {newDimensionNumber}.", 1, "#636363", highRankActionHide: true, 9);
						allVehicle.Dimension = (uint)newDimensionNumber;
						GameLog.Admin(player.GetCharacterData()?.UUID, $"setdimcar({id},{newDimensionNumber})");
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Setdimcar Exception: " + ex.ToString());
		}
	}

	[Command("crimeban", "Используйте: /crimeban [ID игрока] [Причина]", GreedyArg = true)]
	public static void BanCrime(ExtPlayer player, int pid, string reason)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "crimeban"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(pid);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = (((object)playerByID != null) ? playerByID.GetCharacterData() : null);
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока с таким ID не было найдено.", 5000);
			}
			else if (AdminUuidActions.CrimeBanByUuid(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), characterData2.UUID, reason) == "already_crimebanned")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже заблокирован в системах capture и bizwar.", 5000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BanCrime Exception: " + ex.ToString());
		}
	}

	[Command("uncrimeban", "Используйте: /uncrimeban [ID игрока]")]
	public static void Uncrimeban(ExtPlayer player, int pid)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "uncrimeban"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(pid);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока с таким ID не было найдено.", 5000);
				return;
			}
			string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
			string text = AdminUuidActions.UncrimeBanByUuid(characterData.UUID, adminDisplayName, characterData2.UUID);
			if (text == "not_crimebanned")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не заблокирован в системах capture и bizwar.", 5000);
			}
			else if (text == null)
			{
				Trigger.SendChatMessage(playerByID, "Администратор " + adminDisplayName + " разблокировал вас в системах capture и bizwar.");
			}
		}
		catch (Exception ex)
		{
			Log.Write("Uncrimeban Exception: " + ex.ToString());
		}
	}

	[Command("offcrimeban", "Используйте: /offcrimeban [Имя_Фамилия] [Причина]", GreedyArg = true)]
	public static void OffBanCrime(ExtPlayer player, string name, string reason)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offcrimeban", (string resolved) =>
			{
				OffBanCrime(player, resolved, reason);
			}) || !CommandsAccess.CanUseCmd(player, "offcrimeban") || player.Name == name)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				ExtPlayer extPlayer = AdminTargetLookup.FindOnline(name);
				int targetUuid;
				if (extPlayer.IsCharacterData())
				{
					BanCrime(player, extPlayer.Value, reason);
				}
				else if (!Main.TryGetUuidByName(name, out targetUuid) || targetUuid <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						var character = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
							select new { c.Uuid, c.IsBannedCrime } into v
							where v.Uuid == targetUuid
							select v);
						if (character == null)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
							}, "OffBanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6849);
							return;
						}
						if (character.IsBannedCrime)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Персонаж уже заблокирован в системах capture и bizwar.", 3000);
							}, "OffBanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6855);
							return;
						}
						Trigger.SendPunishment("~r~" + CommandsAccess.AdminPrefix + sessionData.Name + " ограничил доступ к системам capture и bizwar персонажу " + name + " в оффлайне навсегда. Причина: " + reason + ".");
						GameLog.Admin(player.GetCharacterData()?.UUID, "crimeban(" + reason + ")", targetUuid);
						await db.Characters.Where((Characters c) => c.Uuid == character.Uuid).Set((Characters c) => c.IsBannedCrime, value: true).Set((Characters c) => c.BanCrimeReason, reason)
							.UpdateAsync();
					}
					catch (Exception ex2)
					{
						Log.Write("Offcrimeban SetTask Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OffBanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6832) != TaskQueueAdmitResult.Accepted && extPlayer != null)
				{
					Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffBanCrime Exception: " + ex.ToString());
		}
	}

	[Command("offuncrimeban", "Используйте: /offuncrimeban [Имя_Фамилия]")]
	public static void OffUnbanCrime(ExtPlayer player, string name)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, name, "offuncrimeban", (string resolved) =>
			{
				OffUnbanCrime(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offuncrimeban") || player.Name == name)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				ExtPlayer extPlayer = AdminTargetLookup.FindOnline(name);
				int targetUuid;
				if (extPlayer.IsCharacterData())
				{
					Uncrimeban(player, extPlayer.Value);
				}
				else if (!Main.TryGetUuidByName(name, out targetUuid) || targetUuid <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						var character = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
							select new { c.Uuid, c.IsBannedCrime } into v
							where v.Uuid == targetUuid
							select v);
						if (character == null)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
							}, "OffUnbanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6930);
							return;
						}
						if (!character.IsBannedCrime)
						{
							Trigger.SetMainTask(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Персонаж не заблокирован в системах capture и bizwar.", 3000);
							}, "OffUnbanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6936);
							return;
						}
						Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.UnblockBizAdmin, CommandsAccess.AdminPrefix, sessionData.Name, name), 0);
						GameLog.Admin(player.GetCharacterData()?.UUID, "offuncrimeban()", targetUuid);
						await db.Characters.Where((Characters c) => c.Uuid == character.Uuid).Set((Characters c) => c.IsBannedCrime, value: false).Set((Characters c) => c.BanCrimeReason, CharacterJsonCodec.BanReasonForDb(banned: false, null))
							.UpdateAsync();
					}
					catch (Exception ex2)
					{
						Log.Write("Offuncrimeban SetTask Exception: " + ex2.ToString());
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OffUnbanCrime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 6913) != TaskQueueAdmitResult.Accepted && extPlayer != null)
				{
					Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OffUnbanCrime Exception: " + ex.ToString());
		}
	}

	[Command("flip")]
	public static void CMD_flipveh(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "flip"))
			{
				return;
			}
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /flip [ID транспорта]");
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (Vehicle allVehicle in NAPI.Pools.GetAllVehicles())
			{
				if (allVehicle.Value == value)
				{
					ExtVehicle extVehicle = ExtVehicle.FromVehicle(allVehicle);
					if (!(extVehicle == null))
					{
						Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) перевернул машину {extVehicle.DisplayName} ({value})");
						VehicleSlapperDetectMonitor.MoveVehicleArmed(extVehicle, allVehicle.Position + new Vector3(0f, 0f, 2.5f), new Vector3(0f, 0f, allVehicle.Rotation.Z));
						GameLog.Admin(player.GetCharacterData()?.UUID, $"flipVeh({value})");
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_flipveh Exception: " + ex.ToString());
		}
	}

	[Command("createbusiness")]
	public static void CMD_createBiz(ExtPlayer player, long govPrice, int type, double taxes = 0.05)
	{
		try
		{
			BusinessManager.createBusinessCommand(player, govPrice, type, taxes);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createBiz Exception: " + ex.ToString());
		}
	}

	[Command("createunloadpoint")]
	public static void CMD_createUnloadPoint(ExtPlayer player, int bizid)
	{
		try
		{
			BusinessManager.createBusinessUnloadpoint(player, bizid);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createUnloadPoint Exception: " + ex.ToString());
		}
	}

	[Command("deletebusiness")]
	public static void CMD_deleteBiz(ExtPlayer player, int bizid)
	{
		try
		{
			BusinessManager.deleteBusinessCommand(player, bizid);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_deleteBiz Exception: " + ex.ToString());
		}
	}

	[Command("changebiztax")]
	public static void CMD_changeBizTax(ExtPlayer player, int bizid, double taxes = 0.05)
	{
		try
		{
			BusinessManager.changeBizTax(player, bizid, taxes);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_changeBizTax Exception: " + ex.ToString());
		}
	}

	[Command("createsafe", GreedyArg = true)]
	public static void CMD_createSafe(ExtPlayer player, int id, float distance, int min, int max, string address)
	{
		try
		{
			SafeMain.CMD_CreateSafe(player, id, distance, min, max, address);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_createSafe Exception: " + ex.ToString());
		}
	}

	[Command("removesafe")]
	public static void CMD_removeSafe(ExtPlayer player)
	{
		try
		{
			SafeMain.CMD_RemoveSafe(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_removeSafe Exception: " + ex.ToString());
		}
	}

	[Command("jail", GreedyArg = true)]
	public static void CMD_sendTargetToDemorgan(ExtPlayer player, string targetArg, string timeArg, string reason)
	{
		try
		{
			if (TryCommandTarget(player, targetArg, "/jail [ID/имя] [минуты] [причина]", out var id) && TryCommandInt(player, timeArg, "/jail [ID/имя] [минуты] [причина]", out var value))
			{
				Admin.sendPlayerToDemorgan(player, Main.GetPlayerByID(id), value, reason);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sendTargetToDemorgan Exception: " + ex.ToString());
		}
	}

	[Command("loadipl")]
	public static void CMD_LoadIPL(ExtPlayer player, string ipl)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "loadipl"))
			{
				NAPI.World.RequestIpl(ipl);
				Trigger.SendChatMessage(player, "Вы подгрузили IPL: " + ipl);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_LoadIPL Exception: " + ex.ToString());
		}
	}

	[Command("unloadipl")]
	public static void CMD_UnLoadIPL(ExtPlayer player, string ipl)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unloadipl"))
			{
				NAPI.World.RemoveIpl(ipl);
				Trigger.SendChatMessage(player, "Вы выгрузили IPL: " + ipl);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_UnLoadIPL Exception: " + ex.ToString());
		}
	}

	[Command("loadprop")]
	public static void CMD_LoadProp(ExtPlayer player, string str, string? inttype = null)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "loadprop"))
			{
				Vector3 position = player.Position;
				ClientEvents.loadprophereForAll(position.X, position.Y, position.Z, str, inttype);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_LoadProp Exception: " + ex.ToString());
		}
	}

	[Command("unloadprop")]
	public static void CMD_UnLoadProp(ExtPlayer player, string str, string? inttype = null)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unloadprop"))
			{
				Vector3 position = player.Position;
				ClientEvents.clearprophereForAll(position.X, position.Y, position.Z, str, inttype);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_UnLoadProp Exception: " + ex.ToString());
		}
	}

	[Command("starteffect")]
	public static void CMD_StartEffect(ExtPlayer player, string effect, int dur = 0, bool loop = false)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "starteffect"))
			{
				ClientEvents.startScreenEffect(player, effect, dur, loop);
				Trigger.SendChatMessage(player, "Вы включили Effect: " + effect);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_StartEffect Exception: " + ex.ToString());
		}
	}

	[Command("stopeffect")]
	public static void CMD_StopEffect(ExtPlayer player, string effect)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "stopeffect"))
			{
				ClientEvents.stopScreenEffect(player, effect);
				Trigger.SendChatMessage(player, "Вы выключили Effect: " + effect);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_StopEffect Exception: " + ex.ToString());
		}
	}

	[Command("unjail", GreedyArg = true)]
	public static void CMD_releaseTargetFromDemorgan(ExtPlayer player, string args)
	{
		try
		{
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /unjail [ID]");
			}
			else
			{
				Admin.releasePlayerFromDemorgan(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_releaseTargetFromDemorgan Exception: " + ex.ToString());
		}
	}

	[Command("offjail", GreedyArg = true)]
	public static void CMD_offlineJailTarget(ExtPlayer player, string targetName, int time, string reason)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offjail", (string resolved) =>
			{
				CMD_offlineJailTarget(player, resolved, time, reason);
			}) || !CommandsAccess.CanUseCmd(player, "offjail"))
			{
				return;
			}
			if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else
			{
				if (player.Name.Equals(targetName))
				{
					return;
				}
				ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
				if (extPlayer.IsCharacterData())
				{
					Admin.sendPlayerToDemorgan(player, extPlayer, time, reason);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offjail заменён на jail", 3000);
				}
				else if (time < 5 || time > 10080)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете дать Jail больше, чем на 10080 минут", 3000);
				}
				else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
				{
					Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				}
				else if (Admin.CheckMe(player, 2))
				{
					int num = Main.PlayerUUIDs[targetName];
					int seconds = time * 60;
					string text = DurationFormat.FromMinutes(time);
					DemorganInfo demorganInfo = new DemorganInfo
					{
						Admin = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player),
						Reason = reason
					};
					if (AdminUuidActions.SaveDemorganOffline(num, seconds, demorganInfo.Admin, reason) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
						return;
					}
					Trigger.SendPunishment(CommandsAccess.AdminPrefix + NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player) + " посадил в деморган " + targetName + " в оффлайне на " + text + ". Причина: " + reason);
					GameLog.Admin(player.GetCharacterData()?.UUID, "demorgan(" + text + "," + reason + ")", num);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineJailTarget Exception: " + ex.ToString());
		}
	}

	[Command("offunjail", GreedyArg = true)]
	public static void CMD_Offunjail(ExtPlayer player, string targetName)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offunjail", (string resolved) =>
			{
				CMD_Offunjail(player, resolved);
			}) || !CommandsAccess.CanUseCmd(player, "offunjail"))
			{
				return;
			}
			if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else
			{
				if (player.Name.Equals(targetName))
				{
					return;
				}
				ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
				if (extPlayer.IsCharacterData())
				{
					Admin.releasePlayerFromDemorgan(player, extPlayer);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offunjail заменён на unjail", 3000);
					return;
				}
				int num = Main.PlayerUUIDs[targetName];
				if (AdminUuidActions.SaveDemorganOffline(num, 0, player.Name, "") != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					return;
				}
				Trigger.SendPunishment(CommandsAccess.AdminPrefix + player.Name + " выпустил из деморгана " + targetName.Replace('_', ' ') + " в оффлайне.");
				GameLog.Admin(player.GetCharacterData()?.UUID, "undemorgan", num);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineJailTarget Exception: " + ex.ToString());
		}
	}

	[Command("offwarn", GreedyArg = true)]
	public static void CMD_offlineWarnTarget(ExtPlayer player, string targetName, string reason)
	{
		try
		{
			if (AdminTargetLookup.Prepare(player, targetName, "offwarn", (string resolved) =>
			{
				CMD_offlineWarnTarget(player, resolved, reason);
			}) || !CommandsAccess.CanUseCmd(player, "offwarn") || player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!Main.IsKnownPlayerName(targetName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else
			{
				if (player.Name.Equals(targetName))
				{
					return;
				}
				ExtPlayer extPlayer = AdminTargetLookup.FindOnline(targetName);
				int uuid = Main.PlayerUUIDs[targetName];
				if (extPlayer.IsCharacterData())
				{
					Admin.warnPlayer(player, extPlayer, reason);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offwarn был заменён на warn", 3000);
				}
				else if (Main.stringGlobalBlock.Any((string c) => reason.Contains(c)))
				{
					Trigger.SendToAdmins(1, $"{ChatColors.Red}[A] {player.Name} ({player.Value}) был снят системой за причину в наказании: {reason}", 0);
					NeptuneEvo.Character.BindConfig.Repository.DeleteAdmin(player);
				}
				else if (Admin.CheckMe(player, 3))
				{
					string adminDisplayName = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player);
					if (AdminUuidActions.WarnOffline(characterData.UUID, adminDisplayName, characterData.AdminLVL, uuid, targetName, reason) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение персонажа ещё обрабатывается, попробуйте позже", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineWarnTarget Exception: " + ex.ToString());
		}
	}

	[Command("ban", GreedyArg = true)]
	public static void CMD_banTarget(ExtPlayer player, int id, int time, string reason)
	{
		try
		{
			Admin.banPlayer(player, Main.GetPlayerByID(id), time, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_banTarget Exception: " + ex.ToString());
		}
	}

	[Command("sban", GreedyArg = true)]
	public static void CMD_sbanTarget(ExtPlayer player, int id, int time, string reason)
	{
		try
		{
			Admin.banPlayer(player, Main.GetPlayerByID(id), time, reason, isSBan: true);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("hardban", GreedyArg = true)]
	public static void CMD_hardbanTarget(ExtPlayer player, string args)
	{
		try
		{
			string[] parts = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(parts, ref index, out var value) || !CommandArgs.TryTakeInt(parts, ref index, out var value2))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /hardban [ID игрока] [дни] [причина]");
				return;
			}
			string text = CommandArgs.JoinFrom(parts, index);
			if (string.IsNullOrWhiteSpace(text))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /hardban [ID игрока] [дни] [причина]");
			}
			else
			{
				Admin.hardbanPlayer(player, Main.GetPlayerByID(value), value2, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_hardbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("banlogin", GreedyArg = true)]
	public static void CMD_banLoginTarget(ExtPlayer player, string login, int time, string reason)
	{
		try
		{
			Admin.banLoginPlayer(player, login, time, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_banLoginTarget Exception: " + ex.ToString());
		}
	}

	[Command("ishard")]
	public static void CMD_IsHard(ExtPlayer player, int id)
	{
		try
		{
			Admin.isHardPlayer(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_IsHard Exception: " + ex.ToString());
		}
	}

	[Command("unbanlogin", GreedyArg = true)]
	public static void CMD_unbanLoginTarget(ExtPlayer player, string login)
	{
		try
		{
			Admin.unbanLoginPlayer(player, login);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unbanLoginTarget Exception: " + ex.ToString());
		}
	}

	[Command("getlogin")]
	public static void CMD_GetLogin(ExtPlayer player, int id)
	{
		try
		{
			Admin.getLogin(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GetLogin Exception: " + ex.ToString());
		}
	}

	[Command("getTC")]
	public static void CMD_getTC(ExtPlayer player, int id)
	{
		try
		{
			Admin.getTC(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_getTC Exception: " + ex.ToString());
		}
	}

	[Command("getvip")]
	public static void CMD_GetVip(ExtPlayer player, int id)
	{
		try
		{
			Admin.getVip(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GetVip Exception: " + ex.ToString());
		}
	}

	[Command("nmban", "Используйте: /nmban [Имя_Фамилия или UUID] [дни] [причина]", GreedyArg = true)]
	public static void CMD_nameBanTarget(ExtPlayer player, string target, int days, string reason)
	{
		Admin.offBanPlayer(player, target, days, reason);
	}

	[Command("offban", GreedyArg = true)]
	public static void CMD_offlineBanTarget(ExtPlayer player, string name, int time, string reason)
	{
		try
		{
			Admin.offBanPlayer(player, name, time, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineBanTarget Exception: " + ex.ToString());
		}
	}

	[Command("offhardban", GreedyArg = true)]
	public static void CMD_offlineHardbanTarget(ExtPlayer player, string name, int time, string reason)
	{
		try
		{
			Admin.offBanPlayer(player, name, time, reason, isHard: true);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineHardbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("unban", GreedyArg = true)]
	public static void CMD_unbanTarget(ExtPlayer player, string name)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unban"))
			{
				Admin.unbanPlayer(player, name);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("unhardban", GreedyArg = true)]
	public static void CMD_unhardbanTarget(ExtPlayer player, string name)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unhardban"))
			{
				Admin.unhardbanPlayer(player, name);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unhardbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("unbanip", GreedyArg = true)]
	public static void CMD_unbanIp(ExtPlayer player, string ip)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unbanip") && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Admin.unbanIp(player, ip).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_unbanIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7521) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unbanIp Exception: " + ex.ToString());
		}
	}

	[Command("addwhitelistip", GreedyArg = true)]
	public static void CMD_addWhitelistIp(ExtPlayer player, string ip)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "addwhitelistip") && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Admin.addWhitelistIp(player, ip).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_addWhitelistIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7539) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_addWhitelistIp Exception: " + ex.ToString());
		}
	}

	[Command("removewhitelistip", GreedyArg = true)]
	public static void CMD_removeWhitelistIp(ExtPlayer player, string ip)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "removewhitelistip") && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Admin.removeWhitelistIp(player, ip).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_removeWhitelistIp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7557) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_removeWhitelistIp Exception: " + ex.ToString());
		}
	}

	[Command("offgivetcoins")]
	public static void CMD_offredbaks(ExtPlayer player, string name, int amount)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "offgivetcoins"))
			{
				return;
			}
			if (amount < 1 || amount > 100000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выдать можно минимум 1 TC и максимум 100 000 TC.", 3000);
				return;
			}
			name = name.ToLower();
			ExtPlayer playerToLogin = NeptuneEvo.Accounts.Repository.GetPlayerToLogin(name);
			if (playerToLogin != null)
			{
				Admin.sendTraceCoins(player, Main.GetPlayerByID(playerToLogin.Value), amount);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок был онлайн, поэтому offgivetcoins был заменён на givetcoins", 3000);
				return;
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					TraceCoinsAdjustResult item = (await Money.TryAdjustTraceCoinsByLoginAsync(name, amount, "admin_offgivetcoins")).Item1;
					if (item != TraceCoinsAdjustResult.Ok)
					{
						Log.Write($"offgivetcoins fail login={name} amount={amount} result={item}");
					}
					else
					{
						GameLog.Admin(player.GetCharacterData()?.UUID, $"offgivetcoins({amount},{name})");
					}
				}
				catch (Exception ex2)
				{
					Log.Write("offgivetcoins SetTask Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_offredbaks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7589) != TaskQueueAdmitResult.Accepted && playerToLogin != null)
			{
				Notify.Send(playerToLogin, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно выдали {amount} Trace Coins игроку с логином {name}", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offredbaks Exception: " + ex.ToString());
		}
	}

	[Command("offgiveruble")]
	public static void CMD_offgiveruble(ExtPlayer player, string name, int amount)
	{
		try
		{
			Admin.OffGiveRuble(player, name, amount);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offgiveruble Exception: " + ex.ToString());
		}
	}

	[Command("takemask")]
	public static void CMD_takeMask(ExtPlayer player, int id)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					FractionCommands.playerTakeoffMask(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_takeMask Exception: " + ex.ToString());
		}
	}

	[Command("mute", GreedyArg = true)]
	public static void CMD_muteTarget(ExtPlayer player, string args)
	{
		try
		{
			string[] parts = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(parts, ref index, out var value) || !CommandArgs.TryTakeInt(parts, ref index, out var value2))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /mute [ID игрока] [минуты] [причина]");
				return;
			}
			string text = CommandArgs.JoinFrom(parts, index);
			if (string.IsNullOrWhiteSpace(text))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /mute [ID игрока] [минуты] [причина]");
			}
			else
			{
				Admin.mutePlayer(player, Main.GetPlayerByID(value), value2, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_muteTarget Exception: " + ex.ToString());
		}
	}

	[Command("unmute")]
	public static void CMD_muteTarget(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "unmute"))
			{
				Admin.unmutePlayer(player, Main.GetPlayerByID(id));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_muteTarget Exception: " + ex.ToString());
		}
	}

	[Command("offmute", GreedyArg = true)]
	public static void CMD_offlineMuteTarget(ExtPlayer player, string target, int time, string reason)
	{
		try
		{
			Admin.OffMutePlayer(player, target, time, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineMuteTarget Exception: " + ex.ToString());
		}
	}

	[Command("offunmute", GreedyArg = true)]
	public static void CMD_Offunmute(ExtPlayer player, string target)
	{
		try
		{
			Admin.OffUnMutePlayer(player, target);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Offunmute Exception: " + ex.ToString());
		}
	}

	[Command("gunban", GreedyArg = true)]
	public static void CMD_GunbanTarget(ExtPlayer player, string args)
	{
		try
		{
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || !CommandArgs.TryTakeInt(array, ref index, out var value2))
			{
				if (array.Length != 0 && !CommandArgs.TryParseInt(array[0], out var _))
				{
					CommandArgs.NotifyUsage(player, "Используйте: /gunban [ID] [минуты] [причина]. Для оффлайн — /offgunban [Имя_Фамилия] [минуты] [причина]");
				}
				else
				{
					CommandArgs.NotifyUsage(player, "Используйте: /gunban [ID] [минуты] [причина]");
				}
				return;
			}
			string text = CommandArgs.JoinFrom(array, index);
			if (string.IsNullOrWhiteSpace(text))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /gunban [ID] [минуты] [причина]");
			}
			else
			{
				Admin.GunbanPlayer(player, Main.GetPlayerByID(value), value2, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GunbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("ungunban")]
	public static void CMD_GunbanTarget(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "ungunban"))
			{
				Admin.ungunbanPlayer(player, Main.GetPlayerByID(id));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_GunbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("offgunban", GreedyArg = true)]
	public static void CMD_offlineGunbanTarget(ExtPlayer player, string target, int time, string reason)
	{
		try
		{
			Admin.OffGunbanPlayer(player, target, time, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_offlineGunbanTarget Exception: " + ex.ToString());
		}
	}

	[Command("offungunban", GreedyArg = true)]
	public static void CMD_Offungunban(ExtPlayer player, string target)
	{
		try
		{
			Admin.OffUnGunbanPlayer(player, target);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Offungunban Exception: " + ex.ToString());
		}
	}

	[Command("alog")]
	public static void CMD_ALog(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "alog"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				adminOption.ALog = !adminOption.ALog;
				if (adminOption.ALog)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Admin Log включен", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Admin Log выключен", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ALog Exception: " + ex.ToString());
		}
	}

	[Command("elog")]
	public static void CMD_ELog(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && CommandsAccess.CanUseCmd(player, "elog"))
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				adminOption.ELog = !adminOption.ELog;
				if (adminOption.ELog)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Error Log включен", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Error Log выключен", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ELog Exception: " + ex.ToString());
		}
	}

	[Command("winlog")]
	public static void CMD_WinLog(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && CommandsAccess.CanUseCmd(player, "winlog"))
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				adminOption.WinLog = !adminOption.WinLog;
				if (adminOption.WinLog)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Roulette Win Log включен", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Roulette Win Log выключен", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_WinLog Exception: " + ex.ToString());
		}
	}

	[Command("nhistory")]
	public static void CMD_NickHistory(ExtPlayer player, int id, bool uuid = false)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "nhistory"))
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
			if (DateTime.Now < sessionData.TimingsData.NextNHistory)
			{
				sessionData.TimingsData.NextNHistory = DateTime.Now.AddSeconds(5.0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя использовать команду чаще, чем раз в 5 секунд.", 3000);
			}
			else if (!uuid)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
					return;
				}
				SessionData targetSessionData = playerByID.GetSessionData();
				CharacterData targetCharacterData = playerByID.GetCharacterData();
				if (targetSessionData != null && targetCharacterData != null)
				{
					Trigger.SetTask(() =>
					{
						try
						{
							using MySqlCommand mySqlCommand = new MySqlCommand
							{
								CommandText = "SELECT * FROM " + MySQL.LogDB + ".namelog WHERE uuid=@val0"
							};
							mySqlCommand.Parameters.AddWithValue("@val0", targetCharacterData.UUID);
							using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
							if (dataTable == null || dataTable.Rows.Count == 0)
							{
								Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок никогда не менял никнейм", 3000);
							}
							else
							{
								Admin.AdminLog(characterData.AdminLVL, $"{sessionData.Name} ({sessionData.Value}) проверяет историю изменения имён {targetSessionData.Name} ({targetSessionData.Value})");
								sessionData.TimingsData.NextNHistory = DateTime.Now.AddSeconds(5.0);
								Trigger.SendChatMessage(player, "=== NICKNAME HISTORY BY ID ===");
								foreach (DataRow row in dataTable.Rows)
								{
									if (row != null)
									{
										Trigger.SendChatMessage(player, "[" + Convert.ToString(row[0]) + "] " + Convert.ToString(row[2]) + " -> " + Convert.ToString(row[3]));
									}
								}
								Trigger.SendChatMessage(player, "=== NICKNAME HISTORY BY ID ===");
							}
						}
						catch (Exception ex2)
						{
							Log.Write("Nhistory 1 SetTask Exception: " + ex2.ToString());
						}
					}, "CMD_NickHistory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7903);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
			}
			else
			{
				if (!uuid)
				{
					return;
				}
				if (Main.PlayerNames.ContainsKey(id))
				{
					Trigger.SetTask(() =>
					{
						try
						{
							using MySqlCommand mySqlCommand = new MySqlCommand
							{
								CommandText = "SELECT * FROM " + MySQL.LogDB + ".namelog WHERE uuid=@val0"
							};
							mySqlCommand.Parameters.AddWithValue("@val0", id);
							using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
							if (dataTable == null || dataTable.Rows.Count == 0)
							{
								Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок либо никогда не менял никнейм, либо такого номера паспорта не существует", 3000);
							}
							else
							{
								Admin.AdminLog(characterData.AdminLVL, $"{sessionData.Name} ({sessionData.Value}) проверяет историю изменения имён по UUID {id}");
								sessionData.TimingsData.NextNHistory = DateTime.Now.AddSeconds(5.0);
								Trigger.SendChatMessage(player, "=== NICKNAME HISTORY BY UUID ===");
								foreach (DataRow row2 in dataTable.Rows)
								{
									if (row2 != null)
									{
										Trigger.SendChatMessage(player, "[" + Convert.ToString(row2[0]) + "] " + Convert.ToString(row2[2]) + " -> " + Convert.ToString(row2[3]));
									}
								}
								Trigger.SendChatMessage(player, "=== NICKNAME HISTORY BY UUID ===");
							}
						}
						catch (Exception ex2)
						{
							Log.Write("Nhistory 2 SetTask Exception: " + ex2.ToString());
						}
					}, "CMD_NickHistory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 7948);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPlayerWithPass), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_NickHistory Exception: " + ex.ToString());
		}
	}

	[Command("kick", GreedyArg = true)]
	public static void CMD_kick(ExtPlayer player, string args)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "kick"))
			{
				return;
			}
			string[] parts = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(parts, ref index, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /kick [ID игрока] [причина]");
				return;
			}
			string text = CommandArgs.JoinFrom(parts, index);
			if (string.IsNullOrWhiteSpace(text))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /kick [ID игрока] [причина]");
			}
			else
			{
				Admin.kickPlayer(player, Main.GetPlayerByIDv2(value), text, isSilence: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_kick Exception: " + ex.ToString());
		}
	}

	[Command("skick")]
	public static void CMD_silenceKick(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "skick"))
			{
				Admin.kickPlayer(player, Main.GetPlayerByIDv2(id), "kick", isSilence: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_silenceKick Exception: " + ex.ToString());
		}
	}

	[Command("gm")]
	public static void CMD_checkGamemode(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			}
			else
			{
				Admin.checkGodmode(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkGamemode Exception: " + ex.ToString());
		}
	}

	[Command("slap")]
	public static void CMD_slapPlayer(ExtPlayer player, string rawId)
	{
		try
		{
			if (!CommandArgs.TryParseInt(rawId, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /slap [ID игрока]");
			}
			else
			{
				Admin.slapPlayer(player, Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_slapPlayer Exception: " + ex.ToString());
		}
	}

	[Command("agps")]
	public static void CMD_agps(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "agps"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
				}
				else if (player == playerByID)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя передать метку себе", 3000);
				}
				else
				{
					ClientEvents.client_agps_request(player, id);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_agps Exception: " + ex.ToString());
		}
	}

	[Command("agm")]
	public static void CMD_enableGodmode(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "agm"))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				AdminOption adminOption = characterData.ConfigData.AdminOption;
				if (!adminOption.AGM)
				{
					player.SetSharedData("AGM", true);
					adminOption.AGM = true;
				}
				else
				{
					player.ResetSharedData("AGM");
					adminOption.AGM = false;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_enableGodmode Exception: " + ex.ToString());
		}
	}

	[Command("alogin", GreedyArg = true)]
	public static void CMD_alogin(ExtPlayer player, string args = "")
	{
		NeptuneEvo.AdminDuty.Repository.CMD_Alogin(player, args);
	}

	[Command("alogout")]
	public static void CMD_alogout(ExtPlayer player)
	{
		NeptuneEvo.AdminDuty.Repository.CMD_Alogout(player);
	}

	[Command("warn", GreedyArg = true)]
	public static void CMD_warnTarget(ExtPlayer player, int id, string reason)
	{
		try
		{
			Admin.warnPlayer(player, Main.GetPlayerByID(id), reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_warnTarget Exception: " + ex.ToString());
		}
	}

	[Command("casino_cnum_min")]
	public static void CMD_CHNum(ExtPlayer player, int a, string b)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "casino_cnum_min"))
			{
				Admin.CMD_Cnum(player, Main.GetPlayerByID(a), b);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CHNum Exception: " + ex.ToString());
		}
	}

	[Command("casino_chnum_min")]
	public static void CMD_CHNum(ExtPlayer player, int a)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "casino_chnum_min"))
			{
				Admin.CMD_Chnum(player, a);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CHNum Exception: " + ex.ToString());
		}
	}

	[Command("casino_cinum_min")]
	public static void CMD_CInum(ExtPlayer player, int a, byte b = byte.MaxValue, byte c = byte.MaxValue)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "casino_cinum_min"))
			{
				Admin.CMD_Cinum(player, a, b, c);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CInum Exception: " + ex.ToString());
		}
	}

	[Command("asms", GreedyArg = true)]
	public static void CMD_adminSMS(ExtPlayer player, string targetArg, string msg)
	{
		try
		{
			if (TryCommandTarget(player, targetArg, "/asms [ID/имя] [сообщение]", out var id))
			{
				Admin.adminSMS(player, Main.GetPlayerByID(id), msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminSMS Exception: " + ex.ToString());
		}
	}

	[Command("global", GreedyArg = true)]
	public static void CMD_adminGlobalChat(ExtPlayer player, string message)
	{
		try
		{
			Admin.adminGlobal(player, message);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGlobalChat Exception: " + ex.ToString());
		}
	}

	[Command("msg", GreedyArg = true)]
	public static void CMD_adminMsgChat(ExtPlayer player, string message)
	{
		try
		{
			Admin.adminMsg(player, message);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGlobalChat Exception: " + ex.ToString());
		}
	}

	[Command("accept")]
	public static void CMD_adminGlobalChatAccept(ExtPlayer player, int id)
	{
		try
		{
			Admin.adminGlobalAccept(player, id);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminGlobalChatAccept Exception: " + ex.ToString());
		}
	}

	[Command("a", GreedyArg = true)]
	public static void CMD_adminChat(ExtPlayer player, string message)
	{
		try
		{
			Admin.adminChat(player, message);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adminChat Exception: " + ex.ToString());
		}
	}

	[Command("checkkill")]
	public static void CMD_checkKill(ExtPlayer player, int id)
	{
		try
		{
			Admin.checkKill(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkKill Exception: " + ex.ToString());
		}
	}

	[Command("timerlist")]
	public static void CMD_tl(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null || !CommandsAccess.RequireAdminRank(player, "timerlist", AdminRankCheckMode.Exact))
			{
				return;
			}
			lock (Timers.TimersData)
			{
				int num = Enumerable.Count(Timers.TimersData);
				Trigger.SendChatMessage(player, $"~g~Timers count: {num}");
				if (num > 30)
				{
					return;
				}
				foreach (nTimer value in Timers.TimersData.Values)
				{
					if (value != null)
					{
						Trigger.SendChatMessage(player, "~g~Timer ID: " + value.ID);
					}
					else
					{
						Trigger.SendChatMessage(player, "~r~[ATTENTION!!!] Timer is null for some reason.");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tl Exception: " + ex.ToString());
		}
	}

	[Command("testhitmarker")]
	public static void CMD_testHitmarkerSound(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "testhitmarker"))
			{
				ClientEvents.client_playerBulletHit(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Звук попадания проигран", 1000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_testHitmarkerSound Exception: " + ex.ToString());
		}
	}

	[Command("givevip")]
	public static void CMD_setVip(ExtPlayer player, int id, int rank, ushort days)
	{
		try
		{
			Admin.setPlayerPremium(player, Main.GetPlayerByID(id), rank, days);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setVip Exception: " + ex.ToString());
		}
	}

	[Command("offgivevip")]
	public static void CMD_setOfflineVip(ExtPlayer player, int rank, ushort days, string login)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "offgivevip") || player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterDataOffVip = player.GetCharacterData();
			if (rank > 5 || rank < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGiveThatVipLvl), 3000);
				return;
			}
			login = login.ToLower();
			ExtPlayer playerToLogin = NeptuneEvo.Accounts.Repository.GetPlayerToLogin(login);
			if (playerToLogin != null)
			{
				Admin.setPlayerPremium(player, playerToLogin, rank, days);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucGiveVipOff), 3000);
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					long accountId = await AccountIds.ResolveByLoginAsync(login);
					if (accountId <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не найден", 3000);
						return;
					}
					var account = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Accounts
						select new { c.Id, c.LastSelectCharUUID } into v
						where v.Id == accountId
						select v);
					if (account == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Человек не найден", 3000);
						return;
					}
					if (account.LastSelectCharUUID <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У аккаунта нет выбранного персонажа", 3000);
						return;
					}
					byte b = rank switch
					{
						1 => (byte)1, 
						2 => (byte)2, 
						3 => (byte)3, 
						4 => (byte)4, 
						5 => (byte)4, 
						_ => (byte)0, 
					};
					DateTime? value = ((rank == 0) ? ((DateTime?)null) : new DateTime?(ServerTime.NowMsk.AddDays((int)days)));
					await db.Characters.Where((Characters c) => c.Uuid == account.LastSelectCharUUID).Set((Characters c) => c.PremiumTier, (sbyte)b).Set((Characters c) => c.PremiumUntil, value)
						.UpdateAsync();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucGiveVip, rank, days, login), 3000);
					GameLog.Admin(characterDataOffVip?.UUID, $"setOffPremium({rank},{days})", account.LastSelectCharUUID);
				}
				catch (Exception ex2)
				{
					Log.Write("Offgivevip SetTask Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_setOfflineVip", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 8343) != TaskQueueAdmitResult.Accepted && playerToLogin != null)
			{
				Notify.Send(playerToLogin, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setOfflineVip Exception: " + ex.ToString());
		}
	}

	[Command("checkmoney")]
	public static void CMD_checkMoney(ExtPlayer player, int id)
	{
		try
		{
			Admin.checkMoney(player, Main.GetPlayerByID(id));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkMoney Exception: " + ex.ToString());
		}
	}

	[Command("leave")]
	public static void CMD_leaveFraction(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() != null && player.GetAccountData() != null && player.GetCharacterData() != null)
			{
				if (NeptuneEvo.Premium.Repository.GetTier(player) == PremiumTier.None)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VipForUvalFamily), 5000);
				}
				else
				{
					ClientEvents.openSpecialChooseMenu(player, 1);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_leaveFraction Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.LeaveFractionOrg")]
	public static void LeaveFractionOrg(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_LeaveFractionOrgArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (player.GetSessionData() == null || player.GetAccountData() == null)
			{
				return;
			}
			if (NeptuneEvo.Premium.Repository.GetTier(player) == PremiumTier.None)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VipForUvalFamily), 5000);
				return;
			}
			switch (index)
			{
			case 0:
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					break;
				}
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null)
				{
					if (fractionData.IsLeader(fractionMemberData.Rank))
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeaderCantUval), 5000);
						break;
					}
					NeptuneEvo.Fractions.Manager.sendFractionMessage(fractionMemberData.Id, "!{#FF8C00}[F] " + $"{player.Name} ({player.Value}) уволился по собственному желанию.", inChat: true);
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.UnInvite, LangFunc.GetText(LangType.Ru, DataName.SelfUval));
					player.RemoveFractionMemberData();
					player.ClearAccessories();
					Customization.ApplyCharacter(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeaveFraction), 3000);
				}
				break;
			}
			case 1:
			{
				OrganizationData organizationData = player.GetOrganizationData();
				if (organizationData != null)
				{
					if (organizationData.OwnerUUID == player.GetUUID())
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OwnerCantLeave), 5000);
					}
					else if (NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(organizationData.Id, player.GetUUID()))
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftFamily), 6000);
					}
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_leaveFraction Exception: " + ex.ToString());
		}
	}

	[Command("ticket", GreedyArg = true)]
	public static void CMD_govTicket(ExtPlayer player, int id, int sum, string reason)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else if (!playerByID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else if (sum >= 1)
			{
				if (playerByID.Position.DistanceTo(player.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else
				{
					FractionCommands.ticketToTarget(player, playerByID, sum, reason);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_govTicket Exception: " + ex.ToString());
		}
	}

	[Command("respawn")]
	public static void CMD_respawnFracCars(ExtPlayer player)
	{
		try
		{
			FractionCommands.respawnFractionCars(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_respawnFracCars Exception: " + ex.ToString());
		}
	}

	[Command("givemedlic")]
	public static void CMD_givemedlic(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.giveMedicalLic(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givemedlic Exception: " + ex.ToString());
		}
	}

	[Command("giveqr")]
	public static void CMD_giveqr(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.giveQr(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givemedlic Exception: " + ex.ToString());
		}
	}

	[Command("givepmlic")]
	public static void CMD_givepmlic(ExtPlayer player, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.giveParamedicLic(player, playerByID, price);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givepmlic Exception: " + ex.ToString());
		}
	}

	[Command("sellbiz")]
	public static void CMD_sellBiz(ExtPlayer player, int bizId, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				BusinessManager.sellBusinessCommand(player, playerByID, price, bizId);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_sellBiz Exception: " + ex.ToString());
		}
	}

	[Command("time")]
	public static void CMD_checkPrisonTime(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.ArrestTime >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вам осталось сидеть " + DurationFormat.FromSeconds(characterData.ArrestTime), 3000);
			}
			else if (characterData.DemorganTime >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Спец.наказание истечёт через " + DurationFormat.FromSeconds(characterData.DemorganTime), 5000);
				if (!characterData.DemorganInfo.Admin.Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вас посадил " + characterData.DemorganInfo.Admin + " по причине: " + characterData.DemorganInfo.Reason, 10000);
				}
			}
			else if (characterData.Warns >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"На аккаунте в данный момент {characterData.Warns} предупреждений", 5000);
				if (!characterData.WarnInfo.Admin[0].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (1/3) выдано " + characterData.WarnInfo.Admin[0] + " по причине: " + characterData.WarnInfo.Reason[0], 10000);
				}
				if (characterData.Warns >= 2 && !characterData.WarnInfo.Admin[1].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (2/3) выдано " + characterData.WarnInfo.Admin[1] + " по причине: " + characterData.WarnInfo.Reason[1], 10000);
				}
				if (characterData.Warns >= 3 && !characterData.WarnInfo.Admin[2].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (3/3) выдано " + characterData.WarnInfo.Admin[2] + " по причине: " + characterData.WarnInfo.Reason[2], 10000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkPrisonTime Exception: " + ex.ToString());
		}
	}

	[Command("ptime")]
	public static void CMD_pcheckPrisonTime(ExtPlayer player, int id)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "ptime"))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			CharacterData characterData = playerByID.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок " + playerByID.Name + " замучен еще на " + DurationFormat.FromSeconds(characterData.Unmute), 3000);
			}
			if (characterData.ArrestTime >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Игроку " + playerByID.Name + " осталось сидеть " + DurationFormat.FromSeconds(characterData.ArrestTime), 3000);
			}
			if (characterData.DemorganTime >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Спец.наказание " + playerByID.Name + " истечёт через " + DurationFormat.FromSeconds(characterData.DemorganTime), 5000);
				if (!characterData.DemorganInfo.Admin.Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Его посадил " + characterData.DemorganInfo.Admin + " по причине: " + characterData.DemorganInfo.Reason, 10000);
				}
			}
			if (characterData.Warns >= 1)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"На аккаунте {playerByID.Name} в данный момент {characterData.Warns} предупреждений", 5000);
				if (!characterData.WarnInfo.Admin[0].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (1/3) выдано " + characterData.WarnInfo.Admin[0] + " по причине: " + characterData.WarnInfo.Reason[0], 10000);
				}
				if (characterData.Warns >= 2 && !characterData.WarnInfo.Admin[1].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (2/3) выдано " + characterData.WarnInfo.Admin[1] + " по причине: " + characterData.WarnInfo.Reason[1], 10000);
				}
				if (characterData.Warns >= 3 && !characterData.WarnInfo.Admin[2].Equals("-1"))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Предупреждение (3/3) выдано " + characterData.WarnInfo.Admin[2] + " по причине: " + characterData.WarnInfo.Reason[2], 10000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_pcheckPrisonTime Exception: " + ex.ToString());
		}
	}

	[Command("pmute")]
	public static void CMD_pMutePlayer(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (player.Position.DistanceTo(playerByID.Position) > 50f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else if (sessionData.Muted.Contains(playerByID.Name))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGaggedId), 3000);
				}
				else
				{
					Selecting.TriggerVoiceChange(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_pMutePlayer Exception: " + ex.ToString());
		}
	}

	[Command("punmute")]
	public static void CMD_pUnmutePlayer(ExtPlayer player, int id)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (player.Position.DistanceTo(playerByID.Position) > 50f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else if (!sessionData.Muted.Contains(playerByID.Name))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGaggedId), 3000);
				}
				else
				{
					Selecting.TriggerVoiceChange(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_pUnmutePlayer Exception: " + ex.ToString());
		}
	}

	[Command("dep", GreedyArg = true)]
	public static void CMD_govFracChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				NeptuneEvo.Fractions.Manager.govFractionChat(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_govFracChat Exception: " + ex.ToString());
		}
	}

	[Command("gov", GreedyArg = true)]
	public static void CMD_gov(ExtPlayer player, string? msg)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Gov))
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
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Main.ServerSettings.IsCheckCmdGov && NeptuneEvo.Fractions.Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
			}
			else if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else
			{
				if (!Main.TryAcceptPlayerChat(player, ref msg))
				{
					return;
				}
				if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GlobalBlocked), 4500);
					return;
				}
				string testmsg = msg.ToLower();
				if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
				{
					sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
					Trigger.SendToAdmins(3, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) попытался написать в гос.связь: {msg}", 0);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				}
				else
				{
					NAPI.Chat.SendChatMessageToAll("~y~[Гос. новости] " + player.Name + ": " + msg);
					GameLog.FracLog(fractionMemberData.Id, characterData.UUID, -1, player.Name, "-1", "gov(" + msg + ")");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_gov Exception: " + ex.ToString());
		}
	}

	[Command("forget")]
	public static void CMD_forget(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Friends.Count < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HaveNoFriends), 3000);
				}
				else
				{
					Trigger.OpenConfirmDialog(player, "FORGET_FRIENDS", LangFunc.GetText(LangType.Ru, DataName.Forget));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_forget Exception: " + ex.ToString());
		}
	}

	[Command("q")]
	public static void CMD_disconnect(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.quitcmd(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_disconnect Exception: " + ex.ToString());
		}
	}

	[CustomEvent("sendReportFromClient")]
	[Command("report", GreedyArg = true)]
	public static void CMD_report(ExtPlayer player, string message)
	{
		if (!InboundArgs.sendReportFromClientArgs.TryParse(new object[1] { message }, out var dto, out var _))
		{
			return;
		}
		message = dto.A0?.ToString() ?? string.Empty;
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVL > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportForAdmins), 3000);
				return;
			}
			message = (message ?? "").Trim();
			if (message.Length < 1 || message.Length > 2000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MsgLonger5Shorter2000), 3000);
			}
			else if (characterData.Unmute >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportMute), 3000);
			}
			else
			{
				ReportSys.AppendPlayerMessage(player, message);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_report Exception: " + ex.ToString());
		}
	}

	[CustomEvent("sendReportFromClientImage")]
	public static void CMD_report_image(ExtPlayer player, string imageUrl)
	{
		if (!InboundArgs.sendReportFromClientImageArgs.TryParse(new object[1] { imageUrl }, out var dto, out var _))
		{
			return;
		}
		imageUrl = dto.A0;
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.AdminLVL > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportForAdmins), 3000);
				}
				else if (characterData.Unmute >= 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportMute), 3000);
				}
				else
				{
					ReportSys.AppendPlayerImage(player, imageUrl);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_report_image Exception: " + ex.ToString());
		}
	}

	[Command("clearreports")]
	public static void CMD_clearreports(ExtPlayer player)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "clearreports"))
			{
				ReportSys.CloseAllOpenReports(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_clearreports Exception: {arg}");
		}
	}

	[Command("takegunlic")]
	public static void CMD_takegunlic(ExtPlayer player, int id)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.takeGunLic(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_takegunlic Exception: " + ex.ToString());
		}
	}

	[Command("takehellic")]
	public static void CMD_takehellic(ExtPlayer player, int id)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.takeHelLic(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_takehellic Exception: " + ex.ToString());
		}
	}

	[Command("takeplanelic")]
	public static void takeplanelic(ExtPlayer player, int id)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.takePlaneLic(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("takeplanelic Exception: " + ex.ToString());
		}
	}

	[Command("givegunlic")]
	public static void CMD_givegunlic(ExtPlayer player, string targetArg, string priceArg)
	{
		try
		{
			if (TryCommandTarget(player, targetArg, "/givegunlic [ID/имя] [цена]", out var id) && TryCommandInt(player, priceArg, "/givegunlic [ID/имя] [цена]", out var value) && player.IsCharacterData())
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.giveGunLic(player, playerByID, value);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_givegunlic Exception: " + ex.ToString());
		}
	}

	[Command("pd")]
	public static void CMD_policeAccept(ExtPlayer player, int id)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null && Configs.IsFractionPolic(fractionMemberData.Id))
			{
				Police.acceptCall(player, id);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_policeAccept Exception: " + ex.ToString());
		}
	}

	[Command("eject")]
	public static void CMD_ejectTarget(ExtPlayer player, int id)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else if (!playerByID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else if (!(playerByID == player))
			{
				if (!player.IsInVehicle || player.VehicleSeat != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotInCarOnVehPlace), 3000);
				}
				else if (playerByID.IsInVehicle && !(player.Vehicle != playerByID.Vehicle))
				{
					VehicleManager.WarpPlayerOutOfVehicle(playerByID);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouVikinylPlayer, playerByID.Value), 3000);
					Notify.Send(playerByID, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerVikinylYou, player.Value), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_ejectTarget Exception: " + ex.ToString());
		}
	}

	public static void AcceptDice(ExtPlayer player, ExtPlayer target, long price)
	{
		try
		{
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
			CharacterData characterData = player.GetCharacterData();
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData == null)
			{
				if (sessionData2 != null && characterData2 != null)
				{
					sessionData2.DiceData = new DiceData();
					Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelledLeft), 3000);
				}
				return;
			}
			if (characterData2 == null)
			{
				sessionData.DiceData = new DiceData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelledLeft), 3000);
				return;
			}
			if (player != sessionData2.DiceData.Target || target != sessionData.DiceData.Target)
			{
				sessionData2.DiceData = new DiceData();
				sessionData.DiceData = new DiceData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelledSboy), 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelledSboy), 3000);
				return;
			}
			if (price != sessionData.DiceData.Money || price != sessionData2.DiceData.Money)
			{
				sessionData2.DiceData = new DiceData();
				sessionData.DiceData = new DiceData();
				return;
			}
			if (UpdateData.CanIChange(player, price, errortext: true) != byte.MaxValue || UpdateData.CanIChange(target, price, errortext: true) != byte.MaxValue)
			{
				sessionData2.DiceData = new DiceData();
				sessionData.DiceData = new DiceData();
				return;
			}
			if (!characterData.InCasino || !characterData2.InCasino)
			{
				sessionData2.DiceData = new DiceData();
				sessionData.DiceData = new DiceData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelCuzNoCasino), 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelCuzNoCasino), 3000);
				return;
			}
			if (sessionData.IsCasinoGame != null || sessionData2.IsCasinoGame != null)
			{
				sessionData2.DiceData = new DiceData();
				sessionData.DiceData = new DiceData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
				return;
			}
			sessionData.DiceData = new DiceData
			{
				Target = target,
				Money = price
			};
			sessionData2.DiceData = new DiceData
			{
				Target = player,
				Money = price
			};
			ExtPlayer playerRef = player;
			ExtPlayer targetRef = target;
			long priceRef = price;
			SessionData playerSessionRef = sessionData;
			SessionData targetSessionRef = sessionData2;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				Guid playerHold = Guid.Empty;
				Guid targetHold = Guid.Empty;
				bool consumed = false;
				try
				{
					_ = 14;
					try
					{
						var (flag, guid) = await BetEscrow.TryHoldAsync(playerRef, priceRef).ConfigureAwait(continueOnCapturedContext: false);
						playerHold = guid;
						if (!flag)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
								playerSessionRef.DiceData = new DiceData();
								targetSessionRef.DiceData = new DiceData();
							}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9207).ConfigureAwait(continueOnCapturedContext: false);
							goto end_IL_00f1;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							playerSessionRef.DiceData.HoldId = playerHold;
						}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9217).ConfigureAwait(continueOnCapturedContext: false);
						var (flag2, guid2) = await BetEscrow.TryHoldAsync(targetRef, priceRef).ConfigureAwait(continueOnCapturedContext: false);
						targetHold = guid2;
						if (!flag2)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
								Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameCancelled), 3000);
							}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9227).ConfigureAwait(continueOnCapturedContext: false);
							goto end_IL_00f1;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							targetSessionRef.DiceData.HoldId = targetHold;
						}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9235).ConfigureAwait(continueOnCapturedContext: false);
						int number1 = 0;
						int number2 = 0;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							do
							{
								number1 = ThreadSafeRandom.Next(2, 13);
								number2 = ThreadSafeRandom.Next(2, 13);
								RPChat("sme", targetRef, LangFunc.GetText(LangType.Ru, DataName.SmeDice, number1));
								RPChat("sme", playerRef, LangFunc.GetText(LangType.Ru, DataName.SmeDice, number2));
								if (number1 == number2)
								{
									Notify.Send(playerRef, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SameNumbers), 4000);
									Notify.Send(targetRef, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SameNumbers), 4000);
								}
							}
							while (number1 == number2);
						}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9242).ConfigureAwait(continueOnCapturedContext: false);
						long winAmount = priceRef - priceRef * 10 / 100;
						if (number1 > number2)
						{
							bool releaseOk = await BetEscrow.ReleaseAsync(targetHold, targetRef).ConfigureAwait(continueOnCapturedContext: false);
							bool flag3 = await BetEscrow.SettleToWinnerAsync(playerHold, targetRef, priceRef, 10L).ConfigureAwait(continueOnCapturedContext: false);
							if (!releaseOk || !flag3)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
									Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
								}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9266).ConfigureAwait(continueOnCapturedContext: false);
								goto end_IL_00f1;
							}
							consumed = true;
							playerHold = Guid.Empty;
							targetHold = Guid.Empty;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(targetRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceWin, Wallet.Format(winAmount)), 5000);
								Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceLose, Wallet.Format(priceRef)), 5000);
								NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 102);
								NeptuneEvo.BattlePass.Repository.UpdateReward(targetRef, 102);
							}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9276).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							bool releaseOk = await BetEscrow.ReleaseAsync(playerHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
							bool flag4 = await BetEscrow.SettleToWinnerAsync(targetHold, playerRef, priceRef, 10L).ConfigureAwait(continueOnCapturedContext: false);
							if (!releaseOk || !flag4)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
									Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
								}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9291).ConfigureAwait(continueOnCapturedContext: false);
								goto end_IL_00f1;
							}
							consumed = true;
							playerHold = Guid.Empty;
							targetHold = Guid.Empty;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(playerRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceWin, Wallet.Format(winAmount)), 5000);
								Notify.Send(targetRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceLose, Wallet.Format(priceRef)), 5000);
								NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 102);
								NeptuneEvo.BattlePass.Repository.UpdateReward(targetRef, 102);
							}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9301).ConfigureAwait(continueOnCapturedContext: false);
						}
						goto end_IL_00a9;
						end_IL_00f1:;
					}
					catch (Exception arg)
					{
						Log.Write($"CMD_dice settle: {arg}");
						goto end_IL_00a9;
					}
					end_IL_00a9:;
				}
				finally
				{
					if (!consumed)
					{
						if (playerHold != Guid.Empty)
						{
							try
							{
								await BetEscrow.ReleaseAsync(playerHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
						}
						if (targetHold != Guid.Empty)
						{
							try
							{
								await BetEscrow.ReleaseAsync(targetHold, targetRef).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
						}
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						playerSessionRef.DiceData = new DiceData();
						targetSessionRef.DiceData = new DiceData();
					}, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9330).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AcceptDice", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 9195) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Commands SetDefaultTask admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("AcceptDice Exception: " + ex.ToString());
			SessionData sessionData3 = player.GetSessionData();
			if (sessionData3 == null)
			{
				return;
			}
			if (player.IsCharacterData())
			{
				sessionData3.DiceData = new DiceData();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
			}
			if (target.IsCharacterData())
			{
				SessionData sessionData4 = target.GetSessionData();
				if (sessionData4 != null)
				{
					sessionData4.DiceData = new DiceData();
					Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
				}
			}
		}
	}

	public static void callDice(ExtPlayer player, ExtPlayer target, int price)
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
			if (characterData2 == null)
			{
				return;
			}
			if (characterData.ArrestTime > 0 || characterData.DemorganTime > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя играть в кости, находясь в КПЗ/деморгане.", 3000);
			}
			else if (characterData2.ArrestTime > 0 || characterData2.DemorganTime > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не может играть в кости, так как находится в КПЗ/деморгане.", 3000);
			}
			else if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath)
			{
				if (target.Position.DistanceTo(player.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else
				{
					if (sessionData.InAirsoftLobby >= 0 || sessionData2.InAirsoftLobby >= 0 || Main.IHaveDemorgan(player, withsmg: true) || Main.IHaveDemorgan(target))
					{
						return;
					}
					if (price < Main.MinDice || price > Main.MaxDice)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceMinMax, Main.MinDice, Main.MaxDice), 3000);
						return;
					}
					if (characterData.LVL < 5)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Function5lvl), 3000);
						return;
					}
					if (characterData2.LVL < 5)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerCantUseThis), 3000);
						return;
					}
					if (!characterData.InCasino || !characterData2.InCasino)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceCasinoOnly), 3000);
						return;
					}
					if (sessionData.IsCasinoGame != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceErrorCasino, sessionData.IsCasinoGame), 3000);
						return;
					}
					if (sessionData2.IsCasinoGame != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerDiceErrorCasino, sessionData2.IsCasinoGame), 3000);
						return;
					}
					if (characterData.Money < price)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						return;
					}
					if (characterData2.Money < price)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
						return;
					}
					if (sessionData2.DiceData.Target != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceAlreadyPlayer), 3000);
						return;
					}
					if (sessionData.DiceData.Target != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceAlreadyYou), 3000);
						return;
					}
					if (PlayerOfferGate.IsBusy(sessionData2))
					{
						PlayerOfferGate.NotifyOfferBusy(player);
						return;
					}
					sessionData.DiceData.Target = target;
					sessionData2.DiceData.Target = player;
					sessionData.DiceData.Money = price;
					sessionData2.DiceData.Money = price;
					if (!Trigger.OpenConfirmDialog(target, "DICE_PLAY", LangFunc.GetText(LangType.Ru, DataName.DiceOffers, player.Value, Wallet.Format(price))))
					{
						sessionData.DiceData = new DiceData();
						sessionData2.DiceData = new DiceData();
						PlayerOfferGate.NotifyOfferBusy(player);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DiceOffer, target.Value, Wallet.Format(price)), 3000);
					}
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDice), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("callDice Exception: " + ex.ToString());
		}
	}

	[Command("dice")]
	public static void CMD_dice(ExtPlayer player, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				callDice(player, playerByID, price);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_dice Exception: " + ex.ToString());
		}
	}

	[Command("ems")]
	public static void CMD_emsAccept(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				Ems.acceptCall(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_emsAccept Exception: " + ex.ToString());
		}
	}

	[Command("pocket")]
	public static void CMD_pocketTarget(ExtPlayer player, int id)
	{
		try
		{
			if (!GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.playerChangePocket(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_pocketTarget Exception: " + ex.ToString());
		}
	}

	[Command("buybiz")]
	public static void CMD_buyBiz(ExtPlayer player)
	{
		try
		{
			BusinessManager.buyBusinessCommand(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_buyBiz Exception: " + ex.ToString());
		}
	}

	[Command("go")]
	public static void CMD_go(ExtPlayer player, int sender_id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null || ((fractionMemberData.Id < 6 || fractionMemberData.Id > 9) && fractionMemberData.Id != 14 && fractionMemberData.Id != 15 && fractionMemberData.Id != 18))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(sender_id);
			if (!(playerByID == null))
			{
				SessionData sessionData = playerByID.GetSessionData();
				if (sessionData != null && sessionData.IsCalledGovMember != 0)
				{
					string text = ((characterData.Sim == -1) ? "" : $" Телефон для связи: {characterData.Sim}");
					NeptuneEvo.Fractions.Manager.sendFractionMessage(fractionMemberData.Id, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.GovReactToCall, player.Name, player.Value), inChat: true);
					Trigger.SendChatMessage(playerByID, LangFunc.GetText(LangType.Ru, DataName.GovSucReactToCall, player.Name, player.Value) + text);
					sessionData.IsCalledGovMember = 0;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_go Exception: " + ex.ToString());
		}
	}

	[Command("setrank")]
	public static void CMD_setRank(ExtPlayer player, int id, int newrank)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.SetFracRank(player, playerByID, newrank);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setRank Exception: " + ex.ToString());
		}
	}

	[Command("fsetrank")]
	public static void CMD_familySetRank(ExtPlayer player, int id, int newrank)
	{
		try
		{
			if (player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					NeptuneEvo.Organizations.Manager.SetFracRank(player, playerByID, newrank);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setRank Exception: " + ex.ToString());
		}
	}

	[Command("invite")]
	public static void CMD_inviteFrac(ExtPlayer player, string rawId)
	{
		try
		{
			if (TryGetPlayerByRawId(player, rawId, out ExtPlayer target) && !(target == null))
			{
				FractionCommands.InviteToFraction(player, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_inviteFrac Exception: " + ex.ToString());
		}
	}

	[Command("uninvite")]
	public static void CMD_uninviteFrac(ExtPlayer player, string rawId)
	{
		try
		{
			if (TryGetPlayerByRawId(player, rawId, out ExtPlayer target) && !(target == null))
			{
				FractionCommands.UnInviteFromFraction(player, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_uninviteFrac Exception: " + ex.ToString());
		}
	}

	[Command("finvite")]
	public static void CMD_finvite(ExtPlayer player, string rawId)
	{
		try
		{
			if (TryGetPlayerByRawId(player, rawId, out ExtPlayer target) && !(target == null))
			{
				NeptuneEvo.Organizations.Manager.InviteToOrganization(player, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_finvite Exception: " + ex.ToString());
		}
	}

	[Command("funinvite")]
	public static void CMD_funinvite(ExtPlayer player, string rawId)
	{
		try
		{
			if (TryGetPlayerByRawId(player, rawId, out ExtPlayer target) && !(target == null))
			{
				NeptuneEvo.Organizations.Manager.UnInviteFromOrganization(player, target);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_funinvite Exception: " + ex.ToString());
		}
	}

	[Command("f", GreedyArg = true)]
	public static void CMD_fracChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				NeptuneEvo.Fractions.Manager.fractionChat(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fracChat Exception: " + ex.ToString());
		}
	}

	[Command("fb", GreedyArg = true)]
	public static void CMD_fracOOCChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				NeptuneEvo.Fractions.Manager.fractionChatOOC(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_fracOOCChat Exception: " + ex.ToString());
		}
	}

	[Command("fc", GreedyArg = true)]
	public static void CMD_orgChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				NeptuneEvo.Organizations.Manager.organizationChat(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_orgChat Exception: " + ex.ToString());
		}
	}

	[Command("fcb", GreedyArg = true)]
	public static void CMD_orgOOCChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				NeptuneEvo.Organizations.Manager.organizationChatOOC(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_orgOOCChat Exception: " + ex.ToString());
		}
	}

	[Command("g", GreedyArg = true)]
	public static void CMD_crewChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (msg != null)
			{
				NeptuneEvo.Organizations.CrewSystem.Chat.crewChat(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_crewChat Exception: " + ex.ToString());
		}
	}

	[Command("gb", GreedyArg = true)]
	public static void CMD_crewOOCChat(ExtPlayer player, string? msg)
	{
		try
		{
			if (msg != null)
			{
				NeptuneEvo.Organizations.CrewSystem.Chat.crewChatOOC(player, msg);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_crewOOCChat Exception: " + ex.ToString());
		}
	}

	[Command("arrest")]
	public static void CMD_arrest(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.arrestTarget(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_arrest Exception: " + ex.ToString());
		}
	}

	[Command("rfp")]
	public static void CMD_rfp(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.releasePlayerFromPrison(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_rfp Exception: " + ex.ToString());
		}
	}

	[Command("follow")]
	public static void CMD_follow(ExtPlayer player, int id)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.targetFollowPlayer(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_follow Exception: " + ex.ToString());
		}
	}

	[Command("unfollow")]
	public static void CMD_unfollow(ExtPlayer player)
	{
		try
		{
			FractionCommands.targetUnFollowPlayer(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_unfollow Exception: " + ex.ToString());
		}
	}

	[Command("su", GreedyArg = true)]
	public static void CMD_suByPassport(ExtPlayer player, string passportArg, string starsArg, string reason)
	{
		try
		{
			if (TryCommandInt(player, passportArg, "/su [паспорт] [звёзды] [причина]", out var value) && TryCommandInt(player, starsArg, "/su [паспорт] [звёзды] [причина]", out var value2))
			{
				FractionCommands.suPlayer(player, value, value2, reason);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_suByPassport Exception: " + ex.ToString());
		}
	}

	[Command("carsu", GreedyArg = true)]
	public static void CMD_carsuByPassport(ExtPlayer player, string number, string reason)
	{
		try
		{
			FractionCommands.carSuPlayer(player, number, reason);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_carsuByPassport Exception: " + ex.ToString());
		}
	}

	[Command("givemilrank")]
	public static void CMD_giveMilitaryTicketByPassport(ExtPlayer player, int pass)
	{
		try
		{
			FractionCommands.giveMilitaryTicketToPlayer(player, pass);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_giveMilitaryTicketByPassport Exception: " + ex.ToString());
		}
	}

	[Command("incar")]
	public static void CMD_inCar(ExtPlayer player, string targetArg)
	{
		try
		{
			if (TryCommandTarget(player, targetArg, "/incar [ID/имя]", out var id))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (!(playerByID == null))
				{
					FractionCommands.playerInCar(player, playerByID);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_inCar Exception: " + ex.ToString());
		}
	}

	[Command("ic")]
	public static void CMD_inCar2(ExtPlayer player, int id)
	{
		try
		{
			ExtVehicle nearestVehicle = VehicleManager.getNearestVehicle(player, 3);
			if (nearestVehicle == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCarsNear), 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (playerByID == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
			}
			else
			{
				if (playerByID.GetSessionData() == null)
				{
					return;
				}
				if (player.Position.DistanceTo(playerByID.Position) > 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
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
				}
				else
				{
					VehicleManager.SafeSetIntoVehicle(playerByID, nearestVehicle, list[0]);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_inCar Exception: " + ex.ToString());
		}
	}

	[Command("pull", GreedyArg = true)]
	public static void CMD_pullOut(ExtPlayer player, string args)
	{
		try
		{
			string[] array = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(array, ref index, out var value) || index != array.Length)
			{
				CommandArgs.NotifyUsage(player, "Используйте: /pull [ID]");
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(value);
			if (!(playerByID == null))
			{
				FractionCommands.playerOutCar(player, playerByID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_pullOut Exception: " + ex.ToString());
		}
	}

	[Command("warg")]
	public static void CMD_warg(ExtPlayer player)
	{
		try
		{
			FractionCommands.setWargPoliceMode(player);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_warg Exception: " + ex.ToString());
		}
	}

	[Command("medkit")]
	public static void CMD_medkit(ExtPlayer player, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.sellMedKitToTarget(player, playerByID, price);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_medkit Exception: " + ex.ToString());
		}
	}

	[Command("heal")]
	public static void CMD_heal(ExtPlayer player, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				FractionCommands.healTarget(player, playerByID, price);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_heal Exception: " + ex.ToString());
		}
	}

	[Command("capture")]
	public static void CMD_capture(ExtPlayer player)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("CMD_capture"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				GangsCapture.CMD_startCapture(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_capture Exception: " + ex.ToString());
		}
	}

	[Command("repair")]
	public static void CMD_mechanicRepair(ExtPlayer player, int id, int price)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				AutoMechanic.mechanicRepair(player, playerByID, price);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_mechanicRepair Exception: " + ex.ToString());
		}
	}

	[Command("sellfuel")]
	public static void CMD_mechanicSellFuel(ExtPlayer player, int id, int fuel, int pricePerLitr)
	{
		try
		{
			ExtPlayer playerByID = Main.GetPlayerByID(id);
			if (!(playerByID == null))
			{
				AutoMechanic.mechanicFuel(player, playerByID, fuel, pricePerLitr);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_mechanicSellFuel Exception: " + ex.ToString());
		}
	}

	[Command("buyfuel")]
	public static void CMD_mechanicBuyFuel(ExtPlayer player, int fuel)
	{
		try
		{
			AutoMechanic.buyFuel(player, fuel);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_mechanicBuyFuel Exception: " + ex.ToString());
		}
	}

	[Command("leaders")]
	public static void CMD_leaders(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			Trigger.SendChatMessage(player, "=== LEADERS ONLINE ===");
			DateTime now = DateTime.Now;
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				SessionData sessionData = player2.GetSessionData();
				if (sessionData == null)
				{
					continue;
				}
				CharacterData characterData = player2.GetCharacterData();
				if (characterData == null)
				{
					continue;
				}
				FractionMemberData fractionMemberData = player2.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					continue;
				}
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null && fractionMemberData.Id > 0 && fractionData.IsLeader(fractionMemberData.Rank) && characterData.AdminLVL == 0)
				{
					string text = ((characterData.Sim == -1) ? "" : $"({characterData.Sim})");
					string text2 = "";
					AfkData afkData = sessionData.AfkData;
					if (afkData.IsAfk)
					{
						text2 = $"[AFK {(now - afkData.Time).Minutes + 1} мин]";
					}
					Trigger.SendChatMessage(player, player2.Name + " - " + NeptuneEvo.Fractions.Manager.GetName(fractionMemberData.Id) + " " + text + " " + text2);
				}
			}
			Trigger.SendChatMessage(player, "=== LEADERS ONLINE ===");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_leaders Exception: " + ex.ToString());
		}
	}

	[Command("code")]
	public static void CMD_code(ExtPlayer player, string code)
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
			if (!FunctionsAccess.IsWorking("CMD_code"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (characterData.LVL < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Need3Lvl), 3000);
				return;
			}
			if (code.Length > 32)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CodeTooLong), 3000);
				return;
			}
			code = code.ToLower();
			if (Main.RefCodes.ContainsKey(code) || Main.PromoCodes.ContainsKey(code))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CodeExists), 3000);
				return;
			}
			sessionData.TempNewRefCode = code;
			Trigger.OpenConfirmDialog(player, "CREATE_REF_CODE", LangFunc.GetText(LangType.Ru, DataName.CodeCreateYes));
		}
		catch (Exception ex)
		{
			Log.Write("CMD_code Exception: " + ex.ToString());
		}
	}

	public static void CreateRefCode(ExtPlayer player)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("CreateRefCode"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.TempNewRefCode == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string code = sessionData.TempNewRefCode;
				if (Main.RefCodes.ContainsKey(code) || Main.PromoCodes.ContainsKey(code))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CodeExists), 3000);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -228, "Создание реф.кода " + code).ConfigureAwait(continueOnCapturedContext: false)).Item1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
						}
						else if (Main.PromoCodes.ContainsKey(code) || !Main.RefCodes.TryAdd(code, characterData.UUID))
						{
							await UpdateData.TraceCoinsTryApplyAsync(player, 228, "Возврат за реф.код " + code).ConfigureAwait(continueOnCapturedContext: false);
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CodeExists), 3000);
						}
						else
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								FinishCreateRefCode(player, characterData, code);
							}, "CreateRefCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 10200).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg)
					{
						Log.Write($"CreateRefCode Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateRefCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 10185) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateRefCode Exception: " + ex.ToString());
		}
	}

	private static void FinishCreateRefCode(ExtPlayer player, CharacterData characterData, string code)
	{
		try
		{
			string refCode = characterData.RefCode;
			if (refCode != null && refCode != code && Main.RefCodes.ContainsKey(refCode))
			{
				Main.RefCodes.TryRemove(refCode, out var _);
			}
			characterData.RefCode = code;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRefCreated), 5000);
			GameLog.AddInfo($"(ref_code) player({characterData.UUID}) {code}");
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 101, LangFunc.GetText(LangType.Ru, DataName.RefCreate, code), ServerTime.NowMsk);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.Refcode, code).UpdateAsync();
				}
				catch (Exception ex2)
				{
					Log.Write("CreateRefCode SetTask Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishCreateRefCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 10234) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Commands SetDefaultTask admit rejected");
			}
			string message = "!{#636363}[A] " + $"Игрок {player.Name} ({player.Value}) создал реф. код: " + code;
			Trigger.SendToAdmins(1, message, 0);
		}
		catch (Exception ex)
		{
			Log.Write("CreateRefCode Exception: " + ex.ToString());
		}
	}

	[Command("action", GreedyArg = true)]
	public static void CMD_action(ExtPlayer player, string? msg)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("CMD_action"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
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
			if (characterData.LVL < 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Need3Lvl), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (sessionData.IsInLabelActionShape)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ActionIsNear), 3000);
				}
				else
				{
					if (msg == null)
					{
						return;
					}
					if (msg.Length > 60)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MsgTooLong), 3000);
						return;
					}
					if (ActionLabels.ContainsKey(player.Value))
					{
						if (ActionLabels[player.Value].Item1 != null)
						{
							ActionLabels[player.Value].Item1.Delete();
						}
						CustomColShape.DeleteColShape(ActionLabels[player.Value].Item2);
						ActionLabels.Remove(player.Value);
					}
					ActionLabels.Add(player.Value, ((ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(msg + "\n~g~(( " + player.Name.Replace('_', ' ') + " ))"), player.Position, 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, UpdateData.GetPlayerDimension(player)), CustomColShape.CreateSphereColShape(player.Position, 5f, UpdateData.GetPlayerDimension(player), ColShapeEnums.ActionLabelShape)));
					foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 5f, UpdateData.GetPlayerDimension(player)))
					{
						if (item.IsCharacterData())
						{
							sessionData.IsInLabelActionShape = true;
						}
					}
					GameLog.AddInfo($"(Action) player({characterData.UUID}) {msg}");
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 93);
					string message = "!{#636363}[A] " + $"Игрок {player.Name} ({player.Value}) написал в action: " + msg;
					Trigger.SendToAdmins(1, message, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_action Exception: " + ex.ToString());
		}
	}

	[Command("delaction")]
	public static void CMD_delaction(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (ActionLabels.ContainsKey(player.Value))
			{
				if (ActionLabels[player.Value].Item1 != null)
				{
					ActionLabels[player.Value].Item1.Delete();
				}
				CustomColShape.DeleteColShape(ActionLabels[player.Value].Item2);
				ActionLabels.Remove(player.Value);
				sessionData.IsInLabelActionShape = false;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ActionDeleted), 3000);
				{
					foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 5f, UpdateData.GetPlayerDimension(player)))
					{
						if (item.IsCharacterData())
						{
							sessionData.IsInLabelActionShape = false;
						}
					}
					return;
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ActionNotCreated), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_delaction Exception: " + ex.ToString());
		}
	}

	[Command("adelactionall")]
	public static void CMD_adelactionall(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !CommandsAccess.RequireAdminRank(player, "adelactionall") || ActionLabels.Count < 1)
			{
				return;
			}
			foreach (var value in ActionLabels.Values)
			{
				try
				{
					if (value.Item1 != null)
					{
						value.Item1.Delete();
					}
					CustomColShape.DeleteColShape(value.Item2);
				}
				catch (Exception ex)
				{
					Log.Write("CMD_adelactionall foreach #1 Exception: " + ex.ToString());
				}
			}
			ActionLabels.Clear();
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouDeletedActions), 3000);
			Admin.AdminLog(characterData.AdminLVL, LangFunc.GetText(LangType.Ru, DataName.AdminYouDeletedActions, player.Name, player.Value));
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					SessionData sessionData = player2.GetSessionData();
					if (sessionData != null)
					{
						sessionData.IsInLabelActionShape = false;
					}
				}
				catch (Exception ex2)
				{
					Log.Write("CMD_adelactionall foreach #2 Exception: " + ex2.ToString());
				}
			}
		}
		catch (Exception ex3)
		{
			Log.Write("CMD_adelactionall Exception: " + ex3.ToString());
		}
	}

	[Command("adelaction")]
	public static void CMD_adelaction(ExtPlayer player, int index)
	{
		try
		{
			if (player.GetCharacterData() == null || !CommandsAccess.RequireAdminRank(player, "adelaction") || !ActionLabels.ContainsKey(index))
			{
				return;
			}
			if (ActionLabels[index].Item1 != null)
			{
				foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(ActionLabels[index].Item1.Position, 5f, ActionLabels[index].Item1.Dimension))
				{
					SessionData sessionData = item.GetSessionData();
					if (sessionData != null)
					{
						sessionData.IsInLabelActionShape = false;
					}
				}
				ActionLabels[index].Item1.Delete();
			}
			CustomColShape.DeleteColShape(ActionLabels[index].Item2);
			ActionLabels.Remove(index);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDeleteAction), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("CMD_adelaction Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ActionLabelShape, true, false)]
	public static void EnterActionLabelShape(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.IsInLabelActionShape = true;
			}
		}
		catch (Exception ex)
		{
			Log.Write("EnterActionLabelShape Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.ActionLabelShape, false, true)]
	public static void OutActionLabelShape(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.IsInLabelActionShape = false;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutActionLabelShape Exception: " + ex.ToString());
		}
	}

	[Command("me", GreedyArg = true)]
	public static void CMD_chatMe(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("me", player, RainbowExploit(msg));
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 31);
					GameLog.AddInfo($"(MEChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatMe Exception: " + ex.ToString());
		}
	}

	[Command("do", GreedyArg = true)]
	public static void CMD_chatDo(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("do", player, RainbowExploit(msg));
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 79);
					GameLog.AddInfo($"(DOChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatDo Exception: " + ex.ToString());
		}
	}

	[Command("todo", GreedyArg = true)]
	public static void CMD_chatToDo(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("todo", player, RainbowExploit(msg));
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 100);
					GameLog.AddInfo($"(TODOChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatToDo Exception: " + ex.ToString());
		}
	}

	[Command("w", GreedyArg = true)]
	public static void CMD_chatWhisper(ExtPlayer player, string args)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				return;
			}
			string[] parts = CommandArgs.Split(args);
			int index = 0;
			if (!CommandArgs.TryTakeInt(parts, ref index, out var value))
			{
				CommandArgs.NotifyUsage(player, "Используйте: /w [ID] [сообщение]");
				return;
			}
			string message = CommandArgs.JoinFrom(parts, index);
			if (Main.TryAcceptPlayerChat(player, ref message))
			{
				RPChat("w", player, RainbowExploit(message), Main.GetPlayerByID(value));
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatWhisper Exception: " + ex.ToString());
		}
	}

	[Command("s", GreedyArg = true)]
	public static void CMD_chatS(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
			}
			else if (Main.TryAcceptPlayerChat(player, ref msg))
			{
				string testmsg = msg.ToLower();
				if (!Main.stringDefaultBlock.Any((string c) => testmsg.Contains(c)))
				{
					RPChat("s", player, RainbowExploit(msg));
					GameLog.AddInfo($"(SChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatS Exception: " + ex.ToString());
		}
	}

	[Command("b", GreedyArg = true)]
	public static void CMD_chatB(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("b", player, RainbowExploit(msg));
					GameLog.AddInfo($"(BChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatB Exception: " + ex.ToString());
		}
	}

	[Command("setproductforallbiz")]
	public static void CMD_setProductForAllBiz(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "givetcoins"))
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			_ = accountData.Login;
			foreach (Business value in BusinessManager.BizList.Values)
			{
				if (value?.Products == null)
				{
					continue;
				}
				foreach (Product product in value.Products)
				{
					product.Lefts = 10000;
				}
			}
			Trigger.SendChatMessage(player, "~r~Вы полностью пополнили склад бизнесов!");
		}
		catch (Exception ex)
		{
			Log.Write("CMD_setProductForAllBiz Exception: " + ex.ToString());
		}
	}

	[Command("m", GreedyArg = true)]
	public static void CMD_chatM(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("m", player, RainbowExploit(msg));
					GameLog.AddInfo($"(MChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatM Exception: " + ex.ToString());
		}
	}

	[Command("t", GreedyArg = true)]
	public static void CMD_chatT(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (Main.TryAcceptPlayerChat(player, ref msg))
				{
					RPChat("t", player, RainbowExploit(msg));
					GameLog.AddInfo($"(TChat) player({characterData.UUID}) {msg}");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatT Exception: " + ex.ToString());
		}
	}

	[Command("try", GreedyArg = true)]
	public static void CMD_chatTry(ExtPlayer player, string? msg)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && Main.TryAcceptPlayerChat(player, ref msg))
			{
				Try(player, RainbowExploit(msg));
				GameLog.AddInfo($"(TRYChat) player({characterData.UUID}) {msg}");
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 82);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatTry Exception: " + ex.ToString());
		}
	}

	[Command("roll")]
	public static void CMD_chatRoll(ExtPlayer player, int first, int second)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.Unmute > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				}
				else if (first < 0 || second < 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Минимальное значение обоих чисел - 0.", 3000);
				}
				else if (first >= 65536 || second >= 65536)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Максимальное значение чисел - 65535.", 3000);
				}
				else if (second < first)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Второе число должно быть больше, чем первое.", 3000);
				}
				else
				{
					Roll(player, first, second);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_chatRoll Exception: " + ex.ToString());
		}
	}

	private static void Try(ExtPlayer sender, string? message)
	{
		try
		{
			CharacterData characterData = sender.GetCharacterData();
			if (characterData == null || message == null)
			{
				return;
			}
			if (characterData.Unmute > 0)
			{
				Notify.Send(sender, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute)), 3000);
				return;
			}
			int num = ThreadSafeRandom.Next(4);
			if (num == 0 || num == 2)
			{
				foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
				{
					ClientEvents.sendRPMessage(item, "try", "!{#E066FF}{name} " + message + " | !{#277C6B} удачно", EventJson.Of(new int[1] { sender.Value }));
					ChatHeadOverlay.SendOverlayMessage(item, sender.Value, ChatHeadOverlay.MessageType.Try, message, result: true);
				}
				NeptuneEvo.BattlePass.Repository.UpdateReward(sender, 120);
				return;
			}
			foreach (ExtPlayer item2 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
			{
				ClientEvents.sendRPMessage(item2, "try", "!{#E066FF}{name} " + message + " | !{#FF0707} неудачно", EventJson.Of(new int[1] { sender.Value }));
				ChatHeadOverlay.SendOverlayMessage(item2, sender.Value, ChatHeadOverlay.MessageType.Try, message);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Try Exception: " + ex.ToString());
		}
	}

	private static void Roll(ExtPlayer sender, int first, int second)
	{
		try
		{
			int num = ThreadSafeRandom.Next(first, second + 1);
			foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
			{
				ClientEvents.sendRPMessage(item, "roll", "!{#FF8C00}{name} выбросил число " + num + " | !{#e69500}" + first + " - " + second, EventJson.Of(new int[1] { sender.Value }));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Roll Exception: " + ex.ToString());
		}
	}

	public static void RPChat(string cmd, ExtPlayer sender, string? message, ExtPlayer? target = null, string optName = "")
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					RPChat(cmd, sender, message, target, optName);
				}, "RPChat", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 10824);
				return;
			}
			CharacterData characterData = sender.GetCharacterData();
			if (characterData == null || message == null)
			{
				return;
			}
			int[] value = new int[1] { sender.Value };
			if (target != null)
			{
				value = new int[2] { sender.Value, target.Value };
			}
			string text = cmd;
			if (text == null)
			{
				return;
			}
			switch (text.Length)
			{
			case 2:
				switch (text[0])
				{
				case 'm':
					if (!(text == "me"))
					{
						break;
					}
					{
						foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
						{
							ClientEvents.sendRPMessage(item, "me", "!{#E066FF}{name} " + message, EventJson.Of(value));
							ChatHeadOverlay.SendOverlayMessage(item, sender.Value, ChatHeadOverlay.MessageType.Me, message);
						}
						break;
					}
				case 'd':
					if (!(text == "do"))
					{
						break;
					}
					{
						foreach (ExtPlayer item2 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
						{
							ClientEvents.sendRPMessage(item2, "do", "!{#E066FF}" + message + " ({name})", EventJson.Of(value));
							ChatHeadOverlay.SendOverlayMessage(item2, sender.Value, ChatHeadOverlay.MessageType.Do, message);
						}
						break;
					}
				case 's':
					if (!(text == "sb"))
					{
						break;
					}
					{
						foreach (ExtPlayer item3 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
						{
							if (string.IsNullOrEmpty(optName))
							{
								ClientEvents.sendRPMessage(item3, "b", "!{#d4d4d4}(( {name} " + message + " ))", EventJson.Of(value));
								continue;
							}
							ClientEvents.sendRPMessage(item3, "b", "!{#d4d4d4}(( " + optName + " " + message + " ))", EventJson.Of(value));
						}
						break;
					}
				}
				break;
			case 3:
				switch (text[1])
				{
				case 'm':
					if (!(text == "sme"))
					{
						break;
					}
					{
						foreach (ExtPlayer item4 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
						{
							ClientEvents.sendRPMessage(item4, "me", "!{#9466ff}{name} " + message, EventJson.Of(value));
							ChatHeadOverlay.SendOverlayMessage(item4, sender.Value, ChatHeadOverlay.MessageType.Me, message);
						}
						break;
					}
				case 'd':
					if (!(text == "sdo"))
					{
						break;
					}
					{
						foreach (ExtPlayer item5 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
						{
							ClientEvents.sendRPMessage(item5, "do", "!{#9466ff}" + message + " ({name})", EventJson.Of(value));
							ChatHeadOverlay.SendOverlayMessage(item5, sender.Value, ChatHeadOverlay.MessageType.Do, message);
						}
						break;
					}
				}
				break;
			case 1:
				switch (text[0])
				{
				case 's':
					foreach (ExtPlayer item6 in Main.GetPlayersInRadiusOfPosition(sender.Position, 30f, UpdateData.GetPlayerDimension(sender)))
					{
						ClientEvents.sendRPMessage(item6, "s", "{name} кричит: " + message, EventJson.Of(value));
						ChatHeadOverlay.SendOverlayMessage(item6, sender.Value, ChatHeadOverlay.MessageType.Message, message);
					}
					NeptuneEvo.BattlePass.Repository.UpdateReward(sender, 81);
					break;
				case 'b':
				{
					foreach (ExtPlayer item7 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
					{
						ClientEvents.sendRPMessage(item7, "b", "(( {name}: " + message + " ))", EventJson.Of(value));
					}
					break;
				}
				case 'm':
				{
					int fractionId = sender.GetFractionId();
					if ((!Configs.IsFractionPolic(fractionId) && fractionId != 14 && fractionId != 17) || !NAPI.Player.IsPlayerInAnyVehicle(sender))
					{
						break;
					}
					VehicleLocalData vehicleLocalData = ExtVehicle.FromVehicle(sender.Vehicle).GetVehicleLocalData();
					if (vehicleLocalData == null || vehicleLocalData.Access != VehicleAccess.Fraction || (!Configs.IsFractionPolic(vehicleLocalData.Fraction) && vehicleLocalData.Fraction != 14 && vehicleLocalData.Fraction != 17))
					{
						break;
					}
					{
						foreach (ExtPlayer item8 in Main.GetPlayersInRadiusOfPosition(sender.Position, 120f, UpdateData.GetPlayerDimension(sender)))
						{
							ClientEvents.sendRPMessage(item8, "m", "!{#FFA500}[Мегафон] {name}: " + message, EventJson.Of(value));
						}
						break;
					}
				}
				case 't':
					if (characterData.WorkID != 6)
					{
						break;
					}
					{
						foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
						{
							SessionData sessionData = player.GetSessionData();
							if (sessionData != null)
							{
								CharacterData characterData4 = player.GetCharacterData();
								if (characterData4 != null && characterData4.WorkID == 6 && sessionData.WorkData.OnWork && player.IsInVehicle)
								{
									Trigger.SendChatMessage(player, "~y~[Рация дальнобойщиков] [" + sender.Name + "]: " + message);
								}
							}
						}
						break;
					}
				case 'w':
				{
					if (target == null)
					{
						break;
					}
					CharacterData characterData2 = target.GetCharacterData();
					if (characterData2 == null || sender == target || sender.Position.DistanceTo(target.Position) >= 2f)
					{
						Notify.Send(sender, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко.", 3000);
						break;
					}
					foreach (ExtPlayer item9 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
					{
						CharacterData characterData3 = item9.GetCharacterData();
						if (characterData3 != null)
						{
							if (item9.IsCharacterData() && CommandsAccess.RankAtLeast(characterData3.AdminLVL, "listed_admin_min"))
							{
								Trigger.SendChatMessage(item9, "!{#C5C7C7}" + $"[Шепот] {sender.Name} ({sender.Value}): {message}");
							}
							else if (item9 != sender && item9 != target)
							{
								ClientEvents.sendRPMessage(item9, "w", "!{#C5C7C7}{name} прошептал что-то {name}", EventJson.Of(value));
							}
						}
					}
					Trigger.SendChatMessage(sender, "!{#C5C7C7}" + $"[Шепот] {sender.Name.Replace('_', ' ')} ({sender.Value}): {message}");
					Dictionary<string, bool> friends = characterData2.Friends;
					if (friends.ContainsKey(sender.Name))
					{
						if (!friends[sender.Name])
						{
							string[] array2 = sender.Name?.Split('_') ?? new string[1] { sender.Name ?? "" };
							Trigger.SendChatMessage(target, "!{#C5C7C7}" + $"[Шепот] {array2[0]} ({sender.Value}): {message}");
						}
						else
						{
							Trigger.SendChatMessage(target, "!{#C5C7C7}" + $"[Шепот] {sender.Name.Replace('_', ' ')} ({sender.Value}): {message}");
						}
					}
					else
					{
						Trigger.SendChatMessage(target, "!{#C5C7C7}[Шепот] " + (characterData.Gender ? "Незнакомец" : "Незнакомка") + $" ({sender.Value}): {message}");
					}
					GameLog.AddInfo($"(WChat) player({characterData.UUID})->player({characterData2.UUID}) {message}");
					NeptuneEvo.BattlePass.Repository.UpdateReward(sender, 80);
					break;
				}
				}
				break;
			case 4:
			{
				if (!(text == "todo") || message.IndexOf('*') < 0)
				{
					break;
				}
				string[] array = message.Split('*');
				string text2 = array[0];
				string text3 = array[1];
				if (text2.Length < 1 || text3.Length < 1)
				{
					break;
				}
				string text4 = (characterData.Gender ? "" : "а");
				{
					foreach (ExtPlayer item10 in Main.GetPlayersInRadiusOfPosition(sender.Position, 10f, UpdateData.GetPlayerDimension(sender)))
					{
						ClientEvents.sendRPMessage(item10, "todo", text2 + ",!{#E066FF} - сказал" + text4 + " {name}, " + text3, EventJson.Of(value));
					}
					break;
				}
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RPChat Exception: " + ex.ToString());
		}
	}

	[Command("personalmechanic")]
	public static void CMD_PersonalMechanicAdmin(ExtPlayer player, string action = "charge")
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 9)
			{
				if (action.Equals("charge", StringComparison.OrdinalIgnoreCase))
				{
					PersonalMechanicBilling.ProcessDailyCharges();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "PersonalMechanic: daily charges processed.", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Usage: /personalmechanic charge", 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_PersonalMechanicAdmin Exception: {arg}");
		}
	}

	[Command("idstats")]
	public static void CMD_IdentityStats(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 9)
			{
				return;
			}
			string[] array = IdentityMetrics.FormatReport().Split('\n');
			foreach (string text in array)
			{
				if (!string.IsNullOrWhiteSpace(text))
				{
					Trigger.SendChatMessage(player, text.TrimEnd());
				}
			}
			Trigger.SendChatMessage(player, $"TaskQueue depth={TaskQueue.Depth} sync={TaskQueue.SyncDepth} asyncQ={TaskQueue.AsyncDepth} alive={TaskQueue.AliveWorkers} busy={TaskQueue.BusyWorkers} asyncInFlight={TaskQueue.AsyncInFlight}/{TaskQueue.MaxInFlight}");
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_IdentityStats Exception: {arg}");
		}
	}

	[Command("queuefault")]
	public static void CMD_QueueFault(ExtPlayer player, string action = "status", string laneName = "Default", int count = 1)
	{
		CharacterData characterData = player.GetCharacterData();
		if (Main.ServerNumber == 0 && characterData != null && characterData.AdminLVL >= 9)
		{
			if (!Enum.TryParse<TaskQueueLane>(laneName, ignoreCase: true, out var result))
			{
				Trigger.SendChatMessage(player, "queuefault: invalid lane");
				return;
			}
			Trigger.SendChatMessage(player, (action.ToLowerInvariant() switch
			{
				"hold" => TaskQueue.HoldFaultLane(result), 
				"release" => TaskQueue.ReleaseFaultLane(result), 
				"reject" => TaskQueue.RejectNext(result, Math.Clamp(count, 1, 10000)), 
				"status" => true, 
				_ => false, 
			}) ? $"queuefault {action} lane={result} count={count} {TaskQueue.FormatLaneSummary()}" : "queuefault: use hold|release|reject|status <lane> [count]");
		}
	}

	[Command("queuescenarios")]
	public static void CMD_QueueScenarios(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (Main.ServerNumber == 0 && characterData != null && characterData.AdminLVL >= 9 && sessionData != null && Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			string report = await RuntimeQueueDiagnostics.RunAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Trigger.SendChatMessage(live, report);
			}, ct, "CMD_QueueScenarios", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 11062).ConfigureAwait(continueOnCapturedContext: false);
		}, sessionData.LifecycleToken, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_QueueScenarios", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Commands.cs", 11059) != TaskQueueAdmitResult.Accepted)
		{
			Trigger.SendChatMessage(player, "FAIL queue scenario admission rejected");
		}
	}

	[Command("emailhealthreport")]
	public static async Task CMD_EmailHealthReport(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 6)
			{
				await AuthHealthReports.RunEmailHealthReportAsync(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_EmailHealthReport Exception: {arg}");
		}
	}

	[Command("devicehealthreport")]
	public static async Task CMD_DeviceHealthReport(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 6)
			{
				await AuthHealthReports.RunDeviceHealthReportAsync(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_DeviceHealthReport Exception: {arg}");
		}
	}

	[Command("authtrace")]
	public static async Task CMD_AuthTrace(ExtPlayer player, string login)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 6)
			{
				await AuthHealthReports.RunAuthTraceAsync(player, login);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_AuthTrace Exception: {arg}");
		}
	}

	[Command("sclegacyreport")]
	public static async Task CMD_ScLegacyReport(ExtPlayer player)
	{
		_ = 3;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 6)
			{
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, string.Format("SC report: unbound/legacy={0}, numericBound={1}, total={2}.", await LinqToDBAsyncCompatibility.CountAsync(db.Accounts.Where((global::Database.Accounts a) => a.Socialclub == null || a.Socialclub == "" || !SocialClubBind.IsNumericId(a.Socialclub))), await LinqToDBAsyncCompatibility.CountAsync(db.Accounts.Where((global::Database.Accounts a) => a.Socialclub != null && a.Socialclub != "" && SocialClubBind.IsNumericId(a.Socialclub))), await LinqToDBAsyncCompatibility.CountAsync(db.Accounts)), 8000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_ScLegacyReport Exception: {arg}");
		}
	}

	[Command("scfind")]
	public static async Task CMD_ScFind(ExtPlayer player, string query)
	{
		_ = 5;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 9)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(query))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /scfind <rid|login|sc_name>", 4000);
				return;
			}
			string q = query.Trim();
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts account = null;
			if (SocialClubBind.IsLiveIdValid(q))
			{
				account = await SocialClubOwnership.FindHolderByLiveScAsync(db, q, 0L);
			}
			if (account == null)
			{
				long num = await IdentityClient.ResolveAccountIdAsync(q, forceFresh: true);
				if (num > 0)
				{
					account = await LocalAccountLink.FindByTraceIdAsync(db, num);
				}
			}
			if (account == null)
			{
				account = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.SocialclubName == q));
			}
			if (account == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден.", 4000);
				return;
			}
			string text = (await SocialClubOwnership.TryResolveHolderLoginAsync(account.TraceId)) ?? "—";
			string text2;
			if (SocialClubOwnership.IsReclaimable(account))
			{
				text2 = "Reclaimable";
			}
			else
			{
				text2 = (SocialClubBind.IsLiveIdValid(account.Socialclub) ? "Alive" : "Free");
			}
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, string.Format("SC find: id={0} trace={1} login={2} sc={3} name={4} chars={5}/{6}/{7} tc={8} rc={9} last={10} exit={11:yyyy-MM-dd HH:mm} disp={12}", account.Id, account.TraceId, text, account.Socialclub ?? "∅", account.SocialclubName ?? "∅", account.Character1, account.Character2, account.Character3, account.TraceCoins, account.RubleCoins, account.LastSelectCharUUID, account.ExitDate, text2), 15000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_ScFind Exception: {arg}");
		}
	}

	[Command("scunbindadmin")]
	public static async Task CMD_ScUnbindAdmin(ExtPlayer player, string login)
	{
		_ = 3;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 9)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(login))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /scunbindadmin login", 4000);
				return;
			}
			long num = await IdentityClient.ResolveAccountIdAsync(login.Trim(), forceFresh: true);
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден.", 4000);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts account = await LocalAccountLink.FindByTraceIdAsync(db, num);
			if (account == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Локальный аккаунт не найден.", 4000);
				return;
			}
			if (!(await SocialClubOwnership.TryUnbindAsync(db, account.Id)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отвязать Social Club.", 5000);
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"SC отвязан у {login} (id={account.Id}).", 5000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_ScUnbindAdmin Exception: {arg}");
		}
	}

	[Command("scbindadmin")]
	public static async Task CMD_ScBindAdmin(ExtPlayer player, string login, string scId)
	{
		_ = 4;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL < 9)
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(scId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /scbindadmin login sc_numeric_id", 4000);
				return;
			}
			if (!SocialClubBind.IsLiveIdValid(scId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный Social Club ID.", 4000);
				return;
			}
			long num = await IdentityClient.ResolveAccountIdAsync(login.Trim(), forceFresh: true);
			if (num <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден.", 4000);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			global::Database.Accounts account = await LocalAccountLink.FindByTraceIdAsync(db, num);
			if (account == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Локальный аккаунт не найден.", 4000);
				return;
			}
			var (flag, kind) = await SocialClubGate.BindAfterEmailConfirmAsync(db, account.Id, scId, null);
			if (!flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, await SocialClubGate.FailMessageAsync(db, kind, scId, account.Id), 5000);
				return;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "SC " + scId + " привязан к " + login + ".", 5000);
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_ScBindAdmin Exception: {arg}");
		}
	}

	[Command("reloadweapondamage")]
	public static void CMD_ReloadWeaponDamage(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 9)
			{
				bool flag = PvPWeaponDamageData.Reload();
				Notify.Send(player, (!flag) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, flag ? "Weapon damage table reloaded from pvp_weapon_damage.json" : "Weapon damage reload failed — see logs/PvPWeaponDamageData.txt", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_ReloadWeaponDamage Exception: {arg}");
		}
	}

	private static (string login, int premiumTier, DateTime premiumUntil) GetOfflineCharPremiumFields(DataRow charRow, int uuid)
	{
		int item = NeptuneEvo.Utils.Repository.SafeConvertToInt32(charRow, "premium_tier");
		DateTime item2 = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(charRow, "premium_until", DateTime.Now);
		return (login: Main.GetLoginFromUUID(uuid) ?? "", premiumTier: item, premiumUntil: item2);
	}
}
