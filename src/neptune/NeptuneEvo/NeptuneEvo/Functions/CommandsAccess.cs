using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Functions;

internal class CommandsAccess : Script
{
	private static readonly nLog Log = new nLog("Functions.CommandsAccess");

	public static string AdminPrefix = "!{#DF5353}Администратор ";

	public static string AdminPrefixChat = "!{#DF5353}Администратор ";

	private static string DefaultAdminAccess = JsonConvert.SerializeObject(new Dictionary<string, sbyte>
	{
		{ "id", 1 },
		{ "admins", 1 },
		{ "admintime", 5 },
		{ "a", 1 },
		{ "sp", 1 },
		{ "inv", 1 },
		{ "vanish", 1 },
		{ "unvanish", 1 },
		{ "agm", 1 },
		{ "agps", 1 },
		{ "tpc", 1 },
		{ "kl", 1 },
		{ "checkdim", 1 },
		{ "setdim", 1 },
		{ "fz", 1 },
		{ "unfz", 1 },
		{ "mute", 1 },
		{ "offmute", 1 },
		{ "offunmute", 1 },
		{ "unmute", 1 },
		{ "flip", 1 },
		{ "stats", 1 },
		{ "mainhealth", 6 },
		{ "offstats", 1 },
		{ "checkinv", 1 },
		{ "offcheckinv", 1 },
		{ "mypos", 1 },
		{ "nhistory", 1 },
		{ "checkwanted", 1 },
		{ "hp", 1 },
		{ "asms", 1 },
		{ "redname", 1 },
		{ "setaname", 10 },
		{ "offsetaname", 10 },
		{ "slap", 1 },
		{ "ptime", 1 },
		{ "takemask", 1 },
		{ "tpcarnumber", 1 },
		{ "gunban", 1 },
		{ "offgunban", 1 },
		{ "offungunban", 1 },
		{ "ungunban", 1 },
		{ "spawn", 2 },
		{ "checkkill", 2 },
		{ "kick", 2 },
		{ "jail", 2 },
		{ "unjail", 2 },
		{ "offjail", 2 },
		{ "offunjail", 2 },
		{ "carnumber", 2 },
		{ "check", 2 },
		{ "softcheck", 2 },
		{ "fixcar", 2 },
		{ "fixcarid", 2 },
		{ "spveh", 2 },
		{ "spvehid", 2 },
		{ "tp", 2 },
		{ "ban", 3 },
		{ "warn", 3 },
		{ "checkmoney", 3 },
		{ "sethp", 3 },
		{ "delad", 3 },
		{ "metp", 3 },
		{ "metpcar", 3 },
		{ "setdimcar", 1 },
		{ "tpcar", 3 },
		{ "gm", 3 },
		{ "kill", 3 },
		{ "createmp", 3 },
		{ "startmp", 3 },
		{ "stopmp", 3 },
		{ "mpreward", 3 },
		{ "mpveh", 3 },
		{ "mpkick", 3 },
		{ "banmp", 3 },
		{ "unbanmp", 3 },
		{ "mphp", 3 },
		{ "mpplayers", 3 },
		{ "mpo", 3 },
		{ "tphouse", 3 },
		{ "tpbiz", 3 },
		{ "clear", 3 },
		{ "mpskin", 3 },
		{ "mpskins", 3 },
		{ "mppos", 3 },
		{ "offwarn", 4 },
		{ "hardban", 4 },
		{ "offhardban", 4 },
		{ "offban", 4 },
		{ "global", 4 },
		{ "msg", 7 },
		{ "delmilitaryticket", 7 },
		{ "offdelmilitaryticket", 7 },
		{ "crclear", 7 },
		{ "offcrclear", 7 },
		{ "givecam", 7 },
		{ "takecam", 7 },
		{ "offtakecam", 7 },
		{ "startpostavka", 7 },
		{ "veh", 4 },
		{ "delveh", 4 },
		{ "delvehid", 4 },
		{ "delvehall", 4 },
		{ "delmyveh", 4 },
		{ "sendcreator", 4 },
		{ "revive", 4 },
		{ "delobj", 4 },
		{ "unwarn", 5 },
		{ "offunwarn", 5 },
		{ "setleader", 5 },
		{ "delleader", 5 },
		{ "deljob", 5 },
		{ "delfrac", 5 },
		{ "offdelfrac", 5 },
		{ "offdelleader", 5 },
		{ "sban", 5 },
		{ "setar", 5 },
		{ "givegun", 5 },
		{ "delgun", 5 },
		{ "giveammo", 5 },
		{ "setname", 5 },
		{ "setnameoff", 5 },
		{ "afuel", 5 },
		{ "unban", 5 },
		{ "accept", 5 },
		{ "getlogin", 5 },
		{ "agl", 6 },
		{ "unbanip", 5 },
		{ "addwhitelistip", 5 },
		{ "removewhitelistip", 5 },
		{ "skipquest", 5 },
		{ "hideme", 6 },
		{ "unhardban", 6 },
		{ "unlockdevice", 6 },
		{ "devices", 5 },
		{ "links", 5 },
		{ "skick", 6 },
		{ "setbizmafia", 6 },
		{ "setcolour", 6 },
		{ "setskin", 6 },
		{ "elections", 6 },
		{ "sc", 6 },
		{ "sac", 6 },
		{ "pa", 6 },
		{ "sa", 6 },
		{ "szstate", 6 },
		{ "szstateglobal", 6 },
		{ "tcl_ban_death", 6 },
		{ "tcl_start", 6 },
		{ "tcl_stop", 6 },
		{ "tcl_help", 6 },
		{ "tcl_npc_create", 6 },
		{ "tcl_npc_del", 6 },
		{ "tcl_npc_list", 6 },
		{ "tcl_inv_clear", 6 },
		{ "ishard", 6 },
		{ "promosync", 6 },
		{ "bonussync", 6 },
		{ "forbessync", 13 },
		{ "alog", 6 },
		{ "medialist", 6 },
		{ "supplymaxplayers", 6 },
		{ "supplyrk", 6 },
		{ "supplyrklimit", 6 },
		{ "supplysettings", 6 },
		{ "supplystatus", 6 },
		{ "supplyforceend", 6 },
		{ "supplydump", 6 },
		{ "acreload", 12 },
		{ "acrules", 12 },
		{ "acruleset", 12 },
		{ "skin", 6 },
		{ "setvehcord", 6 },
		{ "delobjects", 6 },
		{ "tsc", 6 },
		{ "goadditem", 6 },
		{ "nalog", 6 },
		{ "resethaircd", 6 },
		{ "restart", 7 },
		{ "saveserver", 7 },
		{ "luckywheel", 7 },
		{ "casinocar", 12 },
		{ "save", 1 },
		{ "savecam", 1 },
		{ "cctvdomes", 12 },
		{ "banlogin", 7 },
		{ "unbanlogin", 7 },
		{ "setadmin", 7 },
		{ "deladmin", 7 },
		{ "offdeladmin", 7 },
		{ "arank", 7 },
		{ "offarank", 7 },
		{ "givevip", 7 },
		{ "giveexp", 7 },
		{ "givelvl", 7 },
		{ "getTC", 6 },
		{ "getvip", 1 },
		{ "payday", 7 },
		{ "offgivevip", 7 },
		{ "stt", 7 },
		{ "svm", 7 },
		{ "svn", 7 },
		{ "svh", 7 },
		{ "setfractun", 7 },
		{ "setfracveh", 7 },
		{ "vehs", 7 },
		{ "fclear", 7 },
		{ "aclear", 7 },
		{ "awiperetry", 7 },
		{ "awipeabort", 7 },
		{ "enablefunc", 7 },
		{ "refreshmonthlylogin", 7 },
		{ "mlr_status", 7 },
		{ "mlr_reset", 7 },
		{ "mlr_setlast", 7 },
		{ "mlr_grant", 7 },
		{ "refreshshopsupply", 7 },
		{ "lombardlist", 5 },
		{ "lombardforceexpire", 5 },
		{ "lombardwarn", 5 },
		{ "lombardsetexpire", 5 },
		{ "setfamily", 7 },
		{ "crimeban", 6 },
		{ "offcrimeban", 6 },
		{ "uncrimeban", 6 },
		{ "offuncrimeban", 6 },
		{ "freezeorg", 6 },
		{ "familycaptureadmin", 6 },
		{ "givecarnumber", 8 },
		{ "additem", 8 },
		{ "removeitem", 8 },
		{ "carcoupon", 8 },
		{ "givetcoins", 8 },
		{ "givetcoinsall", 9 },
		{ "giveruble", 10 },
		{ "giverubleall", 10 },
		{ "offgivemoney", 8 },
		{ "givemoney", 8 },
		{ "giveclothes", 8 },
		{ "takeoffbiz", 8 },
		{ "takeoffatm", 8 },
		{ "fsetcmd", 8 },
		{ "vlist", 8 },
		{ "setprod", 8 },
		{ "resstock", 4 },
		{ "setresstock", 8 },
		{ "changeresstock", 8 },
		{ "changeworkstock", 8 },
		{ "changestock", 8 },
		{ "vehchange", 8 },
		{ "offgivetcoins", 8 },
		{ "offgiveruble", 12 },
		{ "creategarage", 8 },
		{ "setmicrophone", 8 },
		{ "clearreports", 8 },
		{ "spvehs", 7 },
		{ "respawnallvehicles", 7 },
		{ "att", 9 },
		{ "give_armor_skin", 13 },
		{ "give_death_skin", 13 },
		{ "give_frac_armor", 13 },
		{ "hidenick", 9 },
		{ "newsimcard", 9 },
		{ "createbusiness", 9 },
		{ "createunloadpoint", 9 },
		{ "changebiztax", 9 },
		{ "deletebusiness", 9 },
		{ "setproductbyindex", 9 },
		{ "deleteproducts", 9 },
		{ "changebizprice", 9 },
		{ "changehouseprice", 9 },
		{ "housetypeprice", 9 },
		{ "delhouseowner", 9 },
		{ "vehcustom", 9 },
		{ "vehcustompcolor", 9 },
		{ "vehcustomscolor", 9 },
		{ "sl", 9 },
		{ "sw", 9 },
		{ "st", 9 },
		{ "loadipl", 9 },
		{ "unloadipl", 9 },
		{ "loadprop", 9 },
		{ "unloadprop", 9 },
		{ "starteffect", 9 },
		{ "stopeffect", 9 },
		{ "createsafe", 9 },
		{ "removesafe", 9 },
		{ "delfamily", 9 },
		{ "setfamilyname", 9 },
		{ "setvehdirt", 9 },
		{ "givehc", 6 },
		{ "givehcrad", 6 },
		{ "tr_ev_start", 9 },
		{ "removegarage", 9 },
		{ "createhouse", 9 },
		{ "setparkplace", 9 },
		{ "setgarage", 9 },
		{ "removehouse", 9 },
		{ "housechange", 9 },
		{ "housechangetype", 9 },
		{ "set_tester_mode", 9 },
		{ "set_tester_mode_radius", 9 },
		{ "resetquestcooldown", 9 },
		{ "hitmanstats", 3 },
		{ "hitmanreset", 5 },
		{ "hitmanprotect", 5 },
		{ "hitmancancel", 5 },
		{ "hitmandaily", 7 },
		{ "testhitmarker", 9 },
		{ "drugaddiction", 3 },
		{ "drugwithdraw", 3 },
		{ "drugcure", 3 },
		{ "drugattack", 5 },
		{ "sethunger", 3 },
		{ "setthirst", 3 },
		{ "setneeds", 3 },
		{ "needs", 3 },
		{ "createloot", 9 },
		{ "changestock_money", 8 },
		{ "sendcreator_direct", 6 },
		{ "setname_apply", 5 },
		{ "setname_offline_apply", 6 },
		{ "afuel_bypass_limit", 10 },
		{ "veh_custommodel_min", 6 },
		{ "winlog_receive_min", 5 },
		{ "listed_admin_min", 1 },
		{ "timerlist", 9 },
		{ "adelactionall", 3 },
		{ "adelaction", 1 },
		{ "shardban", 5 },
		{ "removelotfromauction", 10 },
		{ "setauctiontime", 10 },
		{ "addpropretytoauction", 10 },
		{ "addallfreepropertytoauction", 10 },
		{ "startcont", 7 },
		{ "createbusinessinfo", 10 },
		{ "cont", 8 },
		{ "dimakrut", 9 },
		{ "xmasspawn", 9 },
		{ "starttainiki", 9 },
		{ "cleartainiki", 9 },
		{ "test_happy_call", 9 },
		{ "play_sound_all", 9 },
		{ "attach_sound", 9 },
		{ "elog", 6 },
		{ "winlog", 6 },
		{ "marketplace_panel", 1 },
		{ "mpsreconcile", 1 },
		{ "setleader_self_rank", 5 },
		{ "setleader_senior_min", 5 },
		{ "setleader_offline_min", 5 },
		{ "admin_director_level", 9 },
		{ "admin_punish_tier1_max_level", 5 },
		{ "admin_punish_cap_tier1", 5 },
		{ "admin_punish_cap_tier2", 10 },
		{ "admin_aclear_cap", 5 },
		{ "givegun_heavy_min", 6 },
		{ "givegun_full_min", 8 },
		{ "skin_custom_hash_min", 8 },
		{ "casino_cnum_min", 9 },
		{ "casino_chnum_min", 9 },
		{ "casino_cinum_min", 9 },
		{ "admin_chat_senior_min", 6 },
		{ "admin_global_direct_min", 6 },
		{ "admin_global_wordfilter_bypass_min", 7 },
		{ "admin_msg_wordfilter_bypass_min", 7 }
	});

	private static Dictionary<string, sbyte> AdminAccess = new Dictionary<string, sbyte>();

	private static string DefaultVipAccess = JsonConvert.SerializeObject(new Dictionary<string, sbyte>());

	private static Dictionary<string, sbyte> VipAccess = new Dictionary<string, sbyte>();

	private static string[] LoginAccess = new string[35]
	{
		"banlogin", "getlogin", "unbanlogin", "connecttype", "MoneyMultiplier", "expmultiplier", "ecosync", "bansync", "updateadminaccess", "defaultadminaccess",
		"redname", "drone", "dronejammer", "refreshmonthlylogin", "refreshshopsupply", "lombardlist", "lombardforceexpire", "lombardwarn", "lombardsetexpire", "refreshsystemstate",
		"updatecdn", "reloadresources", "saveserver", "refresh", "givelvl", "givetcoins", "giveruble", "offgiveruble", "givemoney", "additem",
		"removeitem", "givegun", "giveclothes", "restart", "stt"
	};

	public static string[] LoginsDirector = new string[1] { "fensy1337" };

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Functions.CommandsAccess.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			LoadCommands().GetAwaiter().GetResult();
		}
	}

	public async Task LoadCommands()
	{
		await using ServerBD serverBD = ServerDb.OpenMain();
		List<Adminaccesses> list = serverBD.Adminaccess.ToList();
		AdminAccess = JsonConvert.DeserializeObject<Dictionary<string, sbyte>>(DefaultAdminAccess) ?? new Dictionary<string, sbyte>();
		VipAccess = JsonConvert.DeserializeObject<Dictionary<string, sbyte>>(DefaultVipAccess) ?? new Dictionary<string, sbyte>();
		if (list.Count == 0)
		{
			foreach (KeyValuePair<string, sbyte> item in AdminAccess)
			{
				serverBD.Insert(new Adminaccesses
				{
					Command = item.Key,
					Isadmin = true,
					Minrank = item.Value
				});
			}
			foreach (KeyValuePair<string, sbyte> item2 in VipAccess)
			{
				serverBD.Insert(new Adminaccesses
				{
					Command = item2.Key,
					Isadmin = false,
					Minrank = item2.Value
				});
			}
		}
		else
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (Adminaccesses item3 in list)
			{
				if (!string.IsNullOrEmpty(item3.Command))
				{
					hashSet.Add(item3.Command);
					if (NeptuneEvo.Utils.Repository.SafeConvertToBoolean(item3.Isadmin) && AdminAccess.ContainsKey(item3.Command))
					{
						AdminAccess[item3.Command] = Convert.ToSByte(item3.Minrank);
					}
					else if (!NeptuneEvo.Utils.Repository.SafeConvertToBoolean(item3.Isadmin) && VipAccess.ContainsKey(item3.Command))
					{
						VipAccess[item3.Command] = Convert.ToSByte(item3.Minrank);
					}
				}
			}
			foreach (KeyValuePair<string, sbyte> item4 in AdminAccess)
			{
				if (!hashSet.Contains(item4.Key))
				{
					serverBD.Insert(new Adminaccesses
					{
						Command = item4.Key,
						Isadmin = true,
						Minrank = item4.Value
					});
				}
			}
			foreach (KeyValuePair<string, sbyte> item5 in VipAccess)
			{
				if (!hashSet.Contains(item5.Key))
				{
					serverBD.Insert(new Adminaccesses
					{
						Command = item5.Key,
						Isadmin = false,
						Minrank = item5.Value
					});
				}
			}
		}
		CMD_ReloadResources(null);
	}

	[Command("updateadminaccess")]
	public void CMD_updateadminaccess(ExtPlayer player)
	{
		if (player.IsCharacterData() && CanUseCmd(player, "updateadminaccess") && Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await LoadCommands().ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.SafeEntityExists(player))
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно обновили доступы к командам!", 10000);
					}
				}, "CMD_updateadminaccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1015).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"CMD_updateadminaccess Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_updateadminaccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1010) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[Command("defaultadminaccess")]
	public void CMD_defaultadminaccess(ExtPlayer player)
	{
		if (player.IsCharacterData() && CanUseCmd(player, "defaultadminaccess"))
		{
			AdminAccess = JsonConvert.DeserializeObject<Dictionary<string, sbyte>>(DefaultAdminAccess) ?? new Dictionary<string, sbyte>();
			VipAccess = JsonConvert.DeserializeObject<Dictionary<string, sbyte>>(DefaultVipAccess) ?? new Dictionary<string, sbyte>();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно сделали стандартные доступы к командам!", 10000);
		}
	}

	[Command("reloadresources")]
	public void CMD_ReloadResources(ExtPlayer? player)
	{
	}

	public static bool CanUseCmdByLvl(int adminLvl, string cmd)
	{
		if (AdminAccess.ContainsKey(cmd))
		{
			return adminLvl >= AdminAccess[cmd];
		}
		return false;
	}

	public static bool CanUseCmd(ExtPlayer player, string cmd, string args = "")
	{
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Аккаунт не загружен. Дождитесь входа в игру.", 5000);
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Персонаж не загружен. Зайдите в игру за персонажа.", 5000);
			return false;
		}
		if (CanUseCmdByLvl(characterData.AdminLVL, cmd))
		{
			return true;
		}
		if (VipAccess.ContainsKey(cmd) && (int)NeptuneEvo.Premium.Repository.GetTier(player) >= (int)VipAccess[cmd])
		{
			return true;
		}
		if (LoginAccess.Contains(cmd) && (LoginsDirector.Contains(accountData.Login) || Main.ServerNumber == 0))
		{
			return true;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
		return false;
	}

	public static bool TryGetMinAdminRank(string permissionKey, out sbyte minRank)
	{
		if (AdminAccess.TryGetValue(permissionKey, out minRank))
		{
			return true;
		}
		Log.Write("AdminAccess missing permission key: " + permissionKey, nLog.Type.Warn);
		minRank = sbyte.MaxValue;
		return false;
	}

	public static sbyte GetMinRankOrDefault(string permissionKey, sbyte defaultValue)
	{
		if (AdminAccess.TryGetValue(permissionKey, out var value))
		{
			return value;
		}
		Log.Write("AdminAccess missing permission key: " + permissionKey, nLog.Type.Warn);
		return defaultValue;
	}

	public static bool AdminRankSatisfies(ExtPlayer player, string permissionKey, AdminRankCheckMode mode = AdminRankCheckMode.Minimum)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (!TryGetMinAdminRank(permissionKey, out var minRank))
		{
			return false;
		}
		if (mode != AdminRankCheckMode.Exact)
		{
			return characterData.AdminLVL >= minRank;
		}
		return characterData.AdminLVL == minRank;
	}

	public static bool HasMinAdminRank(ExtPlayer player, string permissionKey)
	{
		return AdminRankSatisfies(player, permissionKey);
	}

	public static bool RankAtLeast(int adminLevel, string permissionKey)
	{
		if (!TryGetMinAdminRank(permissionKey, out var minRank))
		{
			return false;
		}
		return adminLevel >= minRank;
	}

	public static bool RequireAdminRank(ExtPlayer player, string permissionKey, AdminRankCheckMode mode = AdminRankCheckMode.Minimum)
	{
		if (player.GetAccountData() == null)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Аккаунт не загружен. Дождитесь входа в игру.", 5000);
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Персонаж не загружен. Зайдите в игру за персонажа.", 5000);
			return false;
		}
		if (!TryGetMinAdminRank(permissionKey, out var minRank))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return false;
		}
		bool flag = ((mode == AdminRankCheckMode.Exact) ? (characterData.AdminLVL == minRank) : (characterData.AdminLVL >= minRank));
		if (!flag)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
		}
		return flag;
	}

	[Command("tvv")]
	public void tests(ExtPlayer player, int id)
	{
		if (player.IsCharacterData())
		{
			ClientEvents.startTestV(player, id);
		}
	}

	[Command("cams")]
	public void cam(ExtPlayer player)
	{
		if (Main.ServerNumber == 0)
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ClientEvents.screen(player, "char", characterData.Gender);
			}
		}
	}

	[Command("tests")]
	public void testss(ExtPlayer player)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.StartDangerButtonSound_client(player, "https://cdn.trace-rp.com/sounds/panic.ogg");
		}
	}

	[Command("camtype")]
	public void camtype(ExtPlayer player, string name)
	{
		if (Main.ServerNumber == 0 && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				bool gender = characterData.Gender;
				if (Enum.TryParse<ClothesComponent>(name, ignoreCase: true, out var result))
				{
					ConcurrentDictionary<int, ClothesData> concurrentDictionary = result switch
					{
						ClothesComponent.Bugs => ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs], 
						ClothesComponent.Undershort => ClothesComponents.ClothesComponentData[gender][ClothesComponent.Tops], 
						_ => ClothesComponents.ClothesComponentData[gender][result], 
					};
					Dictionary<ClothesComponent, int> dictionary = new Dictionary<ClothesComponent, int>
					{
						{
							ClothesComponent.Hat,
							0
						},
						{
							ClothesComponent.Watches,
							6
						},
						{
							ClothesComponent.Glasses,
							1
						},
						{
							ClothesComponent.Ears,
							2
						},
						{
							ClothesComponent.Bracelets,
							7
						}
					};
					Dictionary<ClothesComponent, int> dictionary2 = new Dictionary<ClothesComponent, int>
					{
						{
							ClothesComponent.Masks,
							1
						},
						{
							ClothesComponent.Tops,
							11
						},
						{
							ClothesComponent.Undershort,
							11
						},
						{
							ClothesComponent.Legs,
							4
						},
						{
							ClothesComponent.Shoes,
							6
						},
						{
							ClothesComponent.Accessories,
							7
						},
						{
							ClothesComponent.Bugs,
							5
						},
						{
							ClothesComponent.Torsos,
							3
						}
					};
					if (dictionary2.ContainsKey(result))
					{
						int camSlot = dictionary2[result];
						int startVar = concurrentDictionary[1].Variation;
						Trigger.SetMainTask(() =>
						{
							ClientEvents.startVariationCam(player, camSlot);
							ClientEvents.startVariation(player, -1, camSlot, startVar, 0);
						}, "camtype", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1229);
					}
					if (dictionary.ContainsKey(result))
					{
						int propSlot = dictionary[result];
						int startVar2 = concurrentDictionary[1].Variation;
						Trigger.SetMainTask(() =>
						{
							ClientEvents.startPropCam(player, propSlot);
							ClientEvents.startProp(player, -1, propSlot, startVar2, 0);
						}, "camtype", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1239);
					}
					Thread.Sleep(10000);
					foreach (KeyValuePair<int, ClothesData> item in concurrentDictionary)
					{
						if ((result != ClothesComponent.Tops || item.Value.Type != -1) && (result != ClothesComponent.Undershort || item.Value.Type == -1) && (item.Value.Gender == -1 || item.Value.Gender == Convert.ToInt32(gender)) && item.Value.Textures != null && item.Value.Textures.Count != 0)
						{
							Thread.Sleep(250);
							foreach (int texture in item.Value.Textures)
							{
								if (dictionary2.ContainsKey(result))
								{
									int key = item.Key;
									int camSlot2 = dictionary2[result];
									int clothVar = item.Value.Variation;
									int tex = texture;
									Trigger.SetMainTask(() =>
									{
										ClientEvents.startVariation(player, key, camSlot2, clothVar, tex);
									}, "camtype", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1263);
									Thread.Sleep(250);
								}
								if (dictionary.ContainsKey(result))
								{
									int key2 = item.Key;
									int propSlot2 = dictionary[result];
									int clothVar2 = item.Value.Variation;
									int tex2 = texture;
									Trigger.SetMainTask(() =>
									{
										ClientEvents.startProp(player, key2, propSlot2, clothVar2, tex2);
									}, "camtype", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1273);
									Thread.Sleep(250);
								}
							}
						}
					}
				}
			}
		}, null, default, 600000, TaskQueueWorkPolicy.SingleFlightJoin, "camtype", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1181) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("camtype SetBulkTask admit rejected");
		}
	}

	[Command("camtypev")]
	public void camtypev(ExtPlayer player, int Variation, int Texture)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.startVariationCam(player, 3);
			ClientEvents.startVariation(player, Variation, 3, Variation, Texture);
		}
	}

	[Command("camtypes")]
	public void camtypes(ExtPlayer player, int slot, int Variation, int Texture)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.startVariationCam(player, slot);
			ClientEvents.startVariation(player, Variation, slot, Variation, Texture);
		}
	}

	[Command("camtypeid")]
	public void camtypeid(ExtPlayer player, string name, int startid, int count)
	{
		if (Main.ServerNumber == 0 && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				bool gender = characterData.Gender;
				if (Enum.TryParse<ClothesComponent>(name, ignoreCase: true, out var result))
				{
					ConcurrentDictionary<int, ClothesData> concurrentDictionary;
					if (result == ClothesComponent.Bugs)
					{
						concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Bugs];
					}
					else
					{
						if (result == ClothesComponent.Undershort)
						{
							result = ClothesComponent.Tops;
						}
						if (!ClothesComponents.ClothesComponentData[gender].ContainsKey(result))
						{
							return;
						}
						concurrentDictionary = ClothesComponents.ClothesComponentData[gender][result];
					}
					Dictionary<ClothesComponent, int> dictionary = new Dictionary<ClothesComponent, int>
					{
						{
							ClothesComponent.Hat,
							0
						},
						{
							ClothesComponent.Watches,
							6
						},
						{
							ClothesComponent.Glasses,
							1
						},
						{
							ClothesComponent.Ears,
							2
						},
						{
							ClothesComponent.Bracelets,
							7
						}
					};
					Dictionary<ClothesComponent, int> dictionary2 = new Dictionary<ClothesComponent, int>
					{
						{
							ClothesComponent.Masks,
							1
						},
						{
							ClothesComponent.Tops,
							11
						},
						{
							ClothesComponent.Undershort,
							11
						},
						{
							ClothesComponent.Legs,
							4
						},
						{
							ClothesComponent.Shoes,
							6
						},
						{
							ClothesComponent.Accessories,
							7
						},
						{
							ClothesComponent.Bugs,
							5
						},
						{
							ClothesComponent.Torsos,
							3
						}
					};
					if (dictionary2.ContainsKey(result))
					{
						int camSlot = dictionary2[result];
						int startVar = concurrentDictionary[startid].Variation;
						Trigger.SetMainTask(() =>
						{
							ClientEvents.startVariationCam(player, camSlot);
							ClientEvents.startVariation(player, -1, camSlot, startVar, 0);
						}, "camtypeid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1358);
					}
					if (dictionary.ContainsKey(result))
					{
						int propSlot = dictionary[result];
						int startVar2 = concurrentDictionary[startid].Variation;
						Trigger.SetMainTask(() =>
						{
							ClientEvents.startPropCam(player, propSlot);
							ClientEvents.startProp(player, -1, propSlot, startVar2, 0);
						}, "camtypeid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1368);
					}
					Thread.Sleep(10000);
					for (int num = startid; num < startid + count; num++)
					{
						if (concurrentDictionary.ContainsKey(num))
						{
							ClothesData clothesData = concurrentDictionary[num];
							if ((result != ClothesComponent.Tops || clothesData.Type != -1) && (result != ClothesComponent.Undershort || clothesData.Type == -1) && (clothesData.Gender == -1 || clothesData.Gender == Convert.ToInt32(gender)) && clothesData.Textures != null && clothesData.Textures.Count != 0)
							{
								foreach (int texture in clothesData.Textures)
								{
									if (dictionary2.ContainsKey(result))
									{
										int idx = num;
										int camSlot2 = dictionary2[result];
										int clothVar = clothesData.Variation;
										int tex = texture;
										Trigger.SetMainTask(() =>
										{
											ClientEvents.startVariation(player, idx, camSlot2, clothVar, tex);
										}, "camtypeid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1395);
										Thread.Sleep(250);
									}
									if (dictionary.ContainsKey(result))
									{
										int idx2 = num;
										int propSlot2 = dictionary[result];
										int clothVar2 = clothesData.Variation;
										int tex2 = texture;
										Trigger.SetMainTask(() =>
										{
											ClientEvents.startProp(player, idx2, propSlot2, clothVar2, tex2);
										}, "camtypeid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1405);
										Thread.Sleep(250);
									}
								}
								Thread.Sleep(250);
							}
						}
					}
				}
			}
		}, null, default, 600000, TaskQueueWorkPolicy.SingleFlightJoin, "camtypeid", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1306) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("camtypeid SetBulkTask admit rejected");
		}
	}

	[Command("camv")]
	public void camv(ExtPlayer player)
	{
		if (Main.ServerNumber == 0 && player.GetCharacterData() != null)
		{
			ClientEvents.screen(player, "veh");
		}
	}

	[Command("camveh")]
	public void camveh(ExtPlayer player)
	{
		if (Main.ServerNumber == 0 && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			foreach (string item in new List<string> { "fordraptor", "206gti", "snowbike", "brz13", "audirs7" })
			{
				ClientEvents.startVeh(player, item);
				Thread.Sleep(750);
			}
		}, null, default, 600000, TaskQueueWorkPolicy.SingleFlightJoin, "camveh", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1432) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("camveh SetBulkTask admit rejected");
		}
	}

	[Command("pcam")]
	public void pcam(ExtPlayer player)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.client_smartphone_camera(player, false, true);
		}
	}

	[Command("testsp")]
	public void testsp(ExtPlayer player, int prop, int max)
	{
		if (Main.ServerNumber == 0 && player.IsCharacterData())
		{
			ClientEvents.startProp(player, prop, max);
		}
	}

	[Command("camo")]
	public void camo(ExtPlayer player)
	{
		if (Main.ServerNumber == 0 && player.GetCharacterData() != null)
		{
			ClientEvents.screen(player, "obj");
		}
	}

	[Command("camobj")]
	public void camobj(ExtPlayer player)
	{
		if (Main.ServerNumber == 0 && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			List<uint> list = new List<uint>
			{
				289u, 290u, 291u, 292u, 293u, 294u, 295u, 296u, 297u, 298u,
				299u, 300u, 301u, 302u, 303u, 304u, 305u, 306u, 307u, 308u,
				309u, 310u, 311u, 312u, 313u, 314u, 315u, 316u, 317u, 318u,
				319u, 320u, 321u, 322u, 323u, 324u, 325u, 326u, 327u, 328u,
				329u, 330u, 331u, 332u, 333u, 334u
			};
			int num = 0;
			foreach (uint item in list)
			{
				ClientEvents.startObj(player, num, (int)item);
				num++;
				Thread.Sleep(250);
			}
		}, null, default, 600000, TaskQueueWorkPolicy.SingleFlightJoin, "camobj", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Functions\\CommandsAccess.cs", 1482) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("camobj SetBulkTask admit rejected");
		}
	}

	[Command("objecteditor")]
	public void objecteditor(ExtPlayer player, string model)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.objecteditor(player, model);
		}
	}

	[Command("freezeorg", GreedyArg = true)]
	public void CMD_freezeorg(ExtPlayer player, int orgId, string action, string? dateTime = null, string? reason = null)
	{
		try
		{
			if (!player.IsCharacterData() || !CanUseCmd(player, "freezeorg"))
			{
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(orgId);
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Семья с ID {orgId} не найдена", 3000);
			}
			else if (action.ToLower() == "true" || action.ToLower() == "1")
			{
				if (string.IsNullOrEmpty(dateTime))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите дату окончания заморозки (формат: 25.12.2025-18:18)", 5000);
					return;
				}
				if (string.IsNullOrEmpty(reason))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите причину заморозки", 5000);
					return;
				}
				DateTime dateTime2;
				try
				{
					dateTime2 = DateTime.ParseExact(dateTime, "dd.MM.yyyy-HH:mm", CultureInfo.InvariantCulture);
				}
				catch
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат даты. Используйте: 25.12.2025-18:18", 5000);
					return;
				}
				if (dateTime2 <= DateTime.Now)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дата окончания заморозки должна быть в будущем", 5000);
					return;
				}
				NeptuneEvo.Organizations.Freeze.Repository.SetFreeze(orgId, dateTime2, reason);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Семья {organizationData.Name} (ID: {orgId}) заморожена до {dateTime2:dd.MM.yyyy-HH:mm}. Причина: {reason}", 8000);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"freezeorg {orgId} true {dateTime2:dd.MM.yyyy-HH:mm} {reason}");
			}
			else
			{
				NeptuneEvo.Organizations.Freeze.Repository.RemoveFreeze(orgId);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Семья {organizationData.Name} (ID: {orgId}) разморожена", 5000);
				GameLog.Admin(player.GetCharacterData()?.UUID, $"freezeorg {orgId} false");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_freezeorg Exception: " + ex.ToString());
		}
	}
}
