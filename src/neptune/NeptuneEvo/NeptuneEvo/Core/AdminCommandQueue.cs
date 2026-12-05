using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Character;
using NeptuneEvo.Character.CamAccess;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.Core.Identity;
using NeptuneEvo.Core.Softcheck;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class AdminCommandQueue
{
	private struct QueueRow
	{
		public long Id;

		public int Admin;

		public string Command;

		public int? Target;

		public int? Duration;

		public string? Comment;
	}

	private struct AdminInfo
	{
		public int Uuid;

		public string Name;

		public int AdminLvl;

		public ExtPlayer? Player;
	}

	private static readonly nLog Log = new nLog("Core.AdminCommandQueue");

	private static Timer? _timer;

	private static int _tickRunning;

	private static string? _webConnection;

	private const int PollSeconds = 5;

	private const int BatchLimit = 20;

	private const int CommentMax = 512;

	public static void Start()
	{
		_webConnection = MySQL.GetConnectionString("trace_website");
		_timer = new Timer(Tick, null, 5000, 5000);
		Timers.Start("AdminCommandQueueCleanup", 86400000, CleanupOldRows, isnapitask: true);
		CleanupOldRows();
	}

	public static void Stop()
	{
		_timer?.Change(-1, 0);
		_timer?.Dispose();
		_timer = null;
	}

	private static int WebQuery(MySqlCommand command)
	{
		using MySqlConnection mySqlConnection = new MySqlConnection(_webConnection);
		mySqlConnection.Open();
		command.Connection = mySqlConnection;
		return command.ExecuteNonQuery();
	}

	private static DataTable WebQueryRead(MySqlCommand command)
	{
		using MySqlConnection mySqlConnection = new MySqlConnection(_webConnection);
		mySqlConnection.Open();
		command.Connection = mySqlConnection;
		using MySqlDataAdapter mySqlDataAdapter = new MySqlDataAdapter(command);
		DataTable dataTable = new DataTable();
		mySqlDataAdapter.Fill(dataTable);
		return dataTable;
	}

	public static void CleanupOldRows()
	{
		try
		{
			if (string.IsNullOrEmpty(_webConnection))
			{
				_webConnection = MySQL.GetConnectionString("trace_website");
			}
			using MySqlCommand mySqlCommand = new MySqlCommand("DELETE FROM `admin_commands` WHERE `executed_at` IS NOT NULL AND `executed_at` < @cutoff");
			mySqlCommand.Parameters.AddWithValue("@cutoff", ServerTime.NowMsk.AddMonths(-1));
			WebQuery(mySqlCommand);
		}
		catch (Exception arg)
		{
			Log.Write($"CleanupOldRows Exception: {arg}");
		}
	}

	private static void Tick(object? state)
	{
		if (Interlocked.CompareExchange(ref _tickRunning, 1, 0) != 0)
		{
			return;
		}
		try
		{
			List<QueueRow> list = LoadPending();
			if (list.Count == 0)
			{
				return;
			}
			foreach (QueueRow item in list)
			{
				if (!TryClaim(item.Id))
				{
					continue;
				}
				QueueRow captured = item;
				if (item.Target.HasValue && item.Target.Value > 0)
				{
					IdentityLookup.TryGetPlayerName(item.Target.Value, out string _);
				}
				Trigger.SetMainTask(() =>
				{
					string error;
					try
					{
						error = Execute(captured);
					}
					catch (Exception ex)
					{
						Log.Write($"Execute Exception id={captured.Id}: {ex}");
						error = Truncate("exception:" + ex.GetType().Name);
					}
					if (!string.IsNullOrEmpty(error) && Trigger.SetDefaultTask((CancellationToken ct) =>
					{
						SetError(captured.Id, error);
						return Task.CompletedTask;
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 145) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write($"AdminCommandQueue SetError admit rejected id={captured.Id} error={error}");
					}
				}, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 131);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Tick Exception: {arg}");
		}
		finally
		{
			Interlocked.Exchange(ref _tickRunning, 0);
		}
	}

	private static List<QueueRow> LoadPending()
	{
		List<QueueRow> list = new List<QueueRow>();
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `id`,`admin`,`command`,`target`,`duration`,`comment` FROM `admin_commands` WHERE `executed_at` IS NULL AND `error` IS NULL ORDER BY `id` ASC LIMIT @lim");
		mySqlCommand.Parameters.AddWithValue("@lim", 20);
		using DataTable dataTable = WebQueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return list;
		}
		foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
		{
			list.Add(new QueueRow
			{
				Id = Convert.ToInt64(item["id"] ?? ((object)0)),
				Admin = Convert.ToInt32(item["admin"]),
				Command = (item["command"]?.ToString() ?? "").Trim().ToLowerInvariant(),
				Target = ((item["target"] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(item["target"]))),
				Duration = ((item["duration"] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(item["duration"]))),
				Comment = ((item["comment"] == DBNull.Value) ? null : item["comment"]?.ToString())
			});
		}
		return list;
	}

	private static bool TryClaim(long id)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `admin_commands` SET `executed_at`=NOW() WHERE `id`=@id AND `executed_at` IS NULL AND `error` IS NULL");
		mySqlCommand.Parameters.AddWithValue("@id", id);
		return WebQuery(mySqlCommand) > 0;
	}

	private static void SetError(long id, string error)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `admin_commands` SET `error`=@err WHERE `id`=@id");
		mySqlCommand.Parameters.AddWithValue("@id", id);
		mySqlCommand.Parameters.AddWithValue("@err", Truncate(error ?? "error"));
		WebQuery(mySqlCommand);
	}

	private static string Truncate(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (value.Length > 512)
		{
			return value.Substring(0, 512);
		}
		return value;
	}

	private static string? Execute(QueueRow row)
	{
		if (string.IsNullOrEmpty(row.Command))
		{
			return "unknown_command";
		}
		string text = NormalizeCommand(row.Command);
		if (text == null)
		{
			return "unknown_command";
		}
		if (!TryResolveAdmin(row.Admin, out var info))
		{
			return "admin_not_found";
		}
		if (!CheckAccess(info, text))
		{
			return "access_denied";
		}
		string text2 = Truncate((row.Comment ?? "").Trim());
		return text switch
		{
			"kick" => DoKick(info, row.Target, text2), 
			"ban" => DoBan(info, row.Target, row.Duration, text2, isHard: false, row.Id), 
			"hardban" => DoBan(info, row.Target, row.Duration, text2, isHard: true, row.Id), 
			"mute" => DoMute(info, row.Target, row.Duration, text2), 
			"gunban" => DoGunban(info, row.Target, row.Duration, text2), 
			"warn" => DoWarn(info, row.Target, text2), 
			"jail" => DoJail(info, row.Target, row.Duration, text2), 
			"aclear" => DoAclear(info, row.Target, text2), 
			"unban" => DoUnban(info, row.Target, hard: false, row.Id), 
			"unhardban" => DoUnban(info, row.Target, hard: true, row.Id), 
			"unmute" => DoUnmute(info, row.Target), 
			"ungunban" => DoUngunban(info, row.Target), 
			"unjail" => DoUnjail(info, row.Target), 
			"unwarn" => DoUnwarn(info, row.Target), 
			"report" => DoReport(info, row.Target, text2), 
			"takereport" => DoTakeReport(info, row.Target), 
			"releasereport" => DoReleaseReport(info, row.Target), 
			"closereport" => DoCloseReport(info, row.Target), 
			"global" => DoGlobal(info, text2), 
			"asms" => DoAsms(info, row.Target, text2), 
			"givemoney" => DoGiveMoney(info, row.Target, row.Duration, row.Id), 
			"givetcoins" => DoGiveTcoins(info, row.Target, row.Duration, row.Id), 
			"giveruble" => DoGiveRuble(info, row.Target, row.Duration, row.Id), 
			"setadmin" => DoSetAdmin(info, row.Target), 
			"deladmin" => DoDelAdmin(info, row.Target), 
			"arank" => DoArank(info, row.Target, row.Duration), 
			"saveserver" => AdminUuidActions.SaveServerByUuid(info.Uuid), 
			"restart" => AdminUuidActions.RestartByUuid(info.Uuid, info.Name, text2), 
			"slap" => DoSlap(info, row.Target), 
			"fz" => DoFz(info, row.Target), 
			"unfz" => DoUnfz(info, row.Target), 
			"kill" => DoKill(info, row.Target), 
			"revive" => DoRevive(info, row.Target), 
			"sendcreator" => DoSendCreator(info, row.Target), 
			"clear" => DoClearWanted(info, row.Target), 
			"crclear" => DoCrClear(info, row.Target, row.Id), 
			"crimeban" => DoCrimeBan(info, row.Target, text2), 
			"uncrimeban" => DoUncrimeBan(info, row.Target), 
			"promosync" => AdminUuidActions.PromoSyncByUuid(info.Uuid), 
			"bonussync" => AdminUuidActions.BonusSyncByUuid(info.Uuid), 
			"softcheck" => DoSoftcheck(info, row.Target), 
			"a" => DoAdminChat(info, text2), 
			"tp" => DoTp(info, row.Target, text2), 
			"setdim" => DoSetDim(info, row.Target, row.Duration), 
			"giveitem" => DoGiveItem(info, row.Target, row.Duration, text2, row.Id), 
			"removeitem" => DoRemoveItem(info, row.Target, row.Id), 
			"givecam" => DoCamAccess(info, row.Target, grant: true, row.Id), 
			"takecam" => DoCamAccess(info, row.Target, grant: false, row.Id), 
			_ => "unknown_command", 
		};
	}

	private static string? NormalizeCommand(string command)
	{
		switch (command)
		{
		case "kick":
			return "kick";
		case "ban":
			return "ban";
		case "hardban":
			return "hardban";
		case "mute":
			return "mute";
		case "gunban":
			return "gunban";
		case "warn":
			return "warn";
		case "jail":
		case "demorgan":
			return "jail";
		case "aclear":
			return "aclear";
		case "unban":
			return "unban";
		case "unhardban":
			return "unhardban";
		case "unmute":
			return "unmute";
		case "ungunban":
			return "ungunban";
		case "unjail":
			return "unjail";
		case "unwarn":
			return "unwarn";
		case "report":
			return "report";
		case "take":
		case "takereport":
			return "takereport";
		case "release":
		case "releasereport":
			return "releasereport";
		case "close":
		case "closereport":
			return "closereport";
		case "global":
			return "global";
		case "asms":
			return "asms";
		case "givemoney":
			return "givemoney";
		case "givetcoins":
			return "givetcoins";
		case "giveruble":
			return "giveruble";
		case "setadmin":
			return "setadmin";
		case "deladmin":
			return "deladmin";
		case "arank":
			return "arank";
		case "saveserver":
			return "saveserver";
		case "restart":
			return "restart";
		case "slap":
			return "slap";
		case "fz":
			return "fz";
		case "unfz":
			return "unfz";
		case "kill":
			return "kill";
		case "revive":
			return "revive";
		case "sendcreator":
			return "sendcreator";
		case "clear":
			return "clear";
		case "crclear":
			return "crclear";
		case "crimeban":
			return "crimeban";
		case "uncrimeban":
			return "uncrimeban";
		case "promosync":
			return "promosync";
		case "bonussync":
			return "bonussync";
		case "softcheck":
			return "softcheck";
		case "a":
			return "a";
		case "tp":
			return "tp";
		case "setdim":
			return "setdim";
		case "giveitem":
			return "giveitem";
		case "removeitem":
			return "removeitem";
		case "givecam":
		case "/givecam":
			return "givecam";
		case "takecam":
		case "/takecam":
			return "takecam";
		default:
			return null;
		}
	}

	private static bool CheckAccess(AdminInfo admin, string cmdKey)
	{
		switch (cmdKey)
		{
		case "report":
		case "takereport":
		case "releasereport":
		case "closereport":
			return admin.AdminLvl >= Main.ServerSettings.MinAdminLvlReport;
		default:
		{
			string cmd;
			switch (cmdKey.Length)
			{
			case 4:
				switch (cmdKey[2])
				{
				case 'c':
					break;
				case 't':
					goto IL_0277;
				case 'r':
					goto IL_028c;
				case 'i':
					goto IL_02a1;
				case 'm':
					goto IL_02b6;
				case 'a':
					goto IL_02cb;
				case 'f':
					goto IL_02e0;
				case 'l':
					goto IL_02f5;
				default:
					goto end_IL_005a;
				}
				if (!(cmdKey == "kick"))
				{
					break;
				}
				cmd = "kick";
				goto IL_07af;
			case 7:
			{
				char c = cmdKey[0];
				if ((uint)c <= 103u)
				{
					if (c != 'c')
					{
						if (c != 'g' || !(cmdKey == "givecam"))
						{
							break;
						}
						cmd = "givecam";
					}
					else
					{
						if (!(cmdKey == "crclear"))
						{
							break;
						}
						cmd = "crclear";
					}
				}
				else if (c != 'h')
				{
					if (c != 'r')
					{
						if (c != 't' || !(cmdKey == "takecam"))
						{
							break;
						}
						cmd = "takecam";
					}
					else
					{
						if (!(cmdKey == "restart"))
						{
							break;
						}
						cmd = "restart";
					}
				}
				else
				{
					if (!(cmdKey == "hardban"))
					{
						break;
					}
					cmd = "hardban";
				}
				goto IL_07af;
			}
			case 6:
				switch (cmdKey[2])
				{
				case 'n':
					break;
				case 'l':
					goto IL_039d;
				case 'm':
					goto IL_03b2;
				case 'j':
					goto IL_03c7;
				case 'w':
					goto IL_03dc;
				case 'o':
					goto IL_03f1;
				case 'v':
					goto IL_0406;
				case 't':
					goto IL_041b;
				default:
					goto end_IL_005a;
				}
				if (!(cmdKey == "gunban"))
				{
					break;
				}
				cmd = "gunban";
				goto IL_07af;
			case 5:
			{
				char c = cmdKey[0];
				if (c != 'a')
				{
					if (c != 'c')
					{
						if (c != 'u' || !(cmdKey == "unban"))
						{
							break;
						}
						cmd = "unban";
					}
					else
					{
						if (!(cmdKey == "clear"))
						{
							break;
						}
						cmd = "clear";
					}
				}
				else
				{
					if (!(cmdKey == "arank"))
					{
						break;
					}
					cmd = "arank";
				}
				goto IL_07af;
			}
			case 9:
			{
				char c = cmdKey[0];
				if ((uint)c <= 103u)
				{
					if (c != 'b')
					{
						if (c != 'g')
						{
							break;
						}
						if (!(cmdKey == "givemoney"))
						{
							if (!(cmdKey == "giveruble"))
							{
								break;
							}
							cmd = "giveruble";
						}
						else
						{
							cmd = "givemoney";
						}
					}
					else
					{
						if (!(cmdKey == "bonussync"))
						{
							break;
						}
						cmd = "bonussync";
					}
				}
				else if (c != 'p')
				{
					if (c != 's')
					{
						if (c != 'u' || !(cmdKey == "unhardban"))
						{
							break;
						}
						cmd = "unhardban";
					}
					else
					{
						if (!(cmdKey == "softcheck"))
						{
							break;
						}
						cmd = "softcheck";
					}
				}
				else
				{
					if (!(cmdKey == "promosync"))
					{
						break;
					}
					cmd = "promosync";
				}
				goto IL_07af;
			}
			case 8:
				switch (cmdKey[0])
				{
				case 'u':
					break;
				case 's':
					goto IL_04fd;
				case 'd':
					goto IL_0512;
				case 'c':
					goto IL_0527;
				case 'g':
					goto IL_053c;
				default:
					goto end_IL_005a;
				}
				if (!(cmdKey == "ungunban"))
				{
					break;
				}
				cmd = "ungunban";
				goto IL_07af;
			case 10:
				switch (cmdKey[0])
				{
				case 'g':
					break;
				case 's':
					goto IL_0566;
				case 'u':
					goto IL_057b;
				case 'r':
					goto IL_0590;
				default:
					goto end_IL_005a;
				}
				if (!(cmdKey == "givetcoins"))
				{
					break;
				}
				cmd = "givetcoins";
				goto IL_07af;
			case 2:
			{
				char c = cmdKey[0];
				if (c != 'f')
				{
					if (c != 't' || !(cmdKey == "tp"))
					{
						break;
					}
					cmd = "tp";
				}
				else
				{
					if (!(cmdKey == "fz"))
					{
						break;
					}
					cmd = "fz";
				}
				goto IL_07af;
			}
			case 3:
				if (!(cmdKey == "ban"))
				{
					break;
				}
				cmd = "ban";
				goto IL_07af;
			case 11:
				if (!(cmdKey == "sendcreator"))
				{
					break;
				}
				cmd = "sendcreator_direct";
				goto IL_07af;
			case 1:
				{
					if (!(cmdKey == "a"))
					{
						break;
					}
					cmd = "a";
					goto IL_07af;
				}
				IL_02f5:
				if (!(cmdKey == "kill"))
				{
					break;
				}
				cmd = "kill";
				goto IL_07af;
				IL_02cb:
				if (!(cmdKey == "slap"))
				{
					break;
				}
				cmd = "slap";
				goto IL_07af;
				IL_02a1:
				if (!(cmdKey == "jail"))
				{
					break;
				}
				cmd = "jail";
				goto IL_07af;
				IL_03b2:
				if (!(cmdKey == "unmute"))
				{
					break;
				}
				cmd = "unmute";
				goto IL_07af;
				IL_039d:
				if (!(cmdKey == "aclear"))
				{
					break;
				}
				cmd = "aclear";
				goto IL_07af;
				IL_041b:
				if (!(cmdKey == "setdim"))
				{
					break;
				}
				cmd = "setdim";
				goto IL_07af;
				IL_0590:
				if (!(cmdKey == "removeitem"))
				{
					break;
				}
				cmd = "removeitem";
				goto IL_07af;
				IL_07af:
				return CommandsAccess.CanUseCmdByLvl(admin.AdminLvl, cmd);
				IL_057b:
				if (!(cmdKey == "uncrimeban"))
				{
					break;
				}
				cmd = "uncrimeban";
				goto IL_07af;
				IL_02b6:
				if (!(cmdKey == "asms"))
				{
					break;
				}
				cmd = "asms";
				goto IL_07af;
				IL_0566:
				if (!(cmdKey == "saveserver"))
				{
					break;
				}
				cmd = "saveserver";
				goto IL_07af;
				IL_03dc:
				if (!(cmdKey == "unwarn"))
				{
					break;
				}
				cmd = "unwarn";
				goto IL_07af;
				IL_02e0:
				if (!(cmdKey == "unfz"))
				{
					break;
				}
				cmd = "unfz";
				goto IL_07af;
				IL_028c:
				if (!(cmdKey == "warn"))
				{
					break;
				}
				cmd = "warn";
				goto IL_07af;
				IL_053c:
				if (!(cmdKey == "giveitem"))
				{
					break;
				}
				cmd = "additem";
				goto IL_07af;
				IL_0406:
				if (!(cmdKey == "revive"))
				{
					break;
				}
				cmd = "revive";
				goto IL_07af;
				IL_0527:
				if (!(cmdKey == "crimeban"))
				{
					break;
				}
				cmd = "crimeban";
				goto IL_07af;
				IL_03c7:
				if (!(cmdKey == "unjail"))
				{
					break;
				}
				cmd = "unjail";
				goto IL_07af;
				IL_0512:
				if (!(cmdKey == "deladmin"))
				{
					break;
				}
				cmd = "deladmin";
				goto IL_07af;
				IL_04fd:
				if (!(cmdKey == "setadmin"))
				{
					break;
				}
				cmd = "setadmin";
				goto IL_07af;
				IL_0277:
				if (!(cmdKey == "mute"))
				{
					break;
				}
				cmd = "mute";
				goto IL_07af;
				IL_03f1:
				if (!(cmdKey == "global"))
				{
					break;
				}
				cmd = "global";
				goto IL_07af;
				end_IL_005a:
				break;
			}
			break;
		}
		case null:
			break;
		}
		return false;
	}

	private static bool IsValidOnlineTarget(ExtPlayer? player, int uuid)
	{
		if (player == null || !player.Exists)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return characterData.UUID == uuid;
		}
		return false;
	}

	private static ExtPlayer? FindOnlineByCharacterUuid(int uuid)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (IsValidOnlineTarget(playerByUUID, uuid))
		{
			return playerByUUID;
		}
		string value = null;
		if (Main.PlayerNames.TryGetValue(uuid, out value) && !string.IsNullOrEmpty(value))
		{
			ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(value));
			if (IsValidOnlineTarget(extPlayer, uuid))
			{
				return extPlayer;
			}
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (IsValidOnlineTarget(player, uuid))
			{
				Log.Write($"AdminCommandQueue: online recovered via scan uuid={uuid} name={player.Name}");
				return player;
			}
		}
		return null;
	}

	private static void EnsureNameCache(int uuid, string targetName)
	{
		if (!string.IsNullOrWhiteSpace(targetName) && uuid > 0)
		{
			Main.PlayerUUIDs.TryAdd(targetName, uuid);
			Main.PlayerNames.TryAdd(uuid, targetName);
		}
	}

	private static bool TryResolveAdmin(int uuid, out AdminInfo info)
	{
		info = default;
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null)
		{
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData != null)
			{
				info = new AdminInfo
				{
					Uuid = uuid,
					Name = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(extPlayer),
					AdminLvl = ((characterData.AdminLVL > 0) ? characterData.AdminLVL : characterData.AdminLVLStored),
					Player = extPlayer
				};
				return true;
			}
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `firstname`,`lastname`,`adminlvl`,`admin_nick` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return false;
		}
		DataRow dataRow = dataTable.Rows[0];
		string text = dataRow["firstname"]?.ToString() ?? "";
		string text2 = dataRow["lastname"]?.ToString() ?? "";
		string text3 = dataRow["admin_nick"]?.ToString();
		int result = 0;
		if (dataRow["adminlvl"] != DBNull.Value)
		{
			int.TryParse(dataRow["adminlvl"]?.ToString(), out result);
		}
		string name = ((!string.IsNullOrWhiteSpace(text3)) ? text3.Trim() : (text + "_" + text2));
		info = new AdminInfo
		{
			Uuid = uuid,
			Name = name,
			AdminLvl = result,
			Player = null
		};
		return !string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(text3);
	}

	private static bool TryResolveTargetName(int uuid, out string name)
	{
		if (Main.PlayerNames.TryGetValue(uuid, out string value) && !string.IsNullOrEmpty(value))
		{
			name = value;
			return true;
		}
		if (Trigger.IsOnMainThread)
		{
			name = "";
			return false;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `firstname`,`lastname` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			name = "";
			return false;
		}
		string text = dataTable.Rows[0]["firstname"]?.ToString() ?? "";
		string text2 = dataTable.Rows[0]["lastname"]?.ToString() ?? "";
		name = text + "_" + text2;
		return !string.IsNullOrWhiteSpace(text);
	}

	private static int GetTargetAdminLvl(int uuid, ExtPlayer? online)
	{
		CharacterData characterData = online?.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVLStored;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT `adminlvl` FROM `characters` WHERE `uuid`=@uuid LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null)
		{
			throw new InvalidOperationException("Admin rank lookup unavailable");
		}
		if (dataTable.Rows.Count == 0)
		{
			return 0;
		}
		int.TryParse(dataTable.Rows[0]["adminlvl"]?.ToString(), out var result);
		return result;
	}

	private static string? RequireTarget(int? target, out int uuid)
	{
		uuid = 0;
		if (!target.HasValue || target.Value <= 0)
		{
			return "target_required";
		}
		uuid = target.Value;
		return null;
	}

	private static string? RequireComment(string comment)
	{
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "comment_required";
		}
		if (Main.stringGlobalBlock.Any((string c) => comment.Contains(c)))
		{
			return "blocked_reason";
		}
		return null;
	}

	private static string? DoKick(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (!extPlayer.IsCharacterData())
		{
			return "target_offline";
		}
		CharacterData characterData = extPlayer.CharacterData;
		if (characterData == null)
		{
			return "target_offline";
		}
		if (uuid == admin.Uuid)
		{
			return "target_is_self";
		}
		if (characterData.AdminLVL >= admin.AdminLvl)
		{
			return "target_admin_rank";
		}
		Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} кикнул игрока {extPlayer.Name}({extPlayer.Value}). Причина: {comment}", extPlayer);
		GameLog.Admin(admin.Uuid, "kickPlayer(" + comment + ")", characterData.UUID);
		NAPI.Player.KickPlayer(extPlayer, comment);
		return null;
	}

	private static string? DoBan(AdminInfo admin, int? target, int? duration, string comment, bool isHard, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue || duration.Value <= 0)
		{
			return "duration_required";
		}
		if (uuid == admin.Uuid)
		{
			return "target_is_self";
		}
		if (!TryResolveTargetName(uuid, out string targetName))
		{
			return "target_not_found";
		}
		EnsureNameCache(uuid, targetName);
		ExtPlayer online = FindOnlineByCharacterUuid(uuid);
		int targetAdminLvl = GetTargetAdminLvl(uuid, online);
		switch (targetAdminLvl)
		{
		case 9:
			return "target_protected";
		default:
			if (targetAdminLvl >= admin.AdminLvl)
			{
				return "target_admin_rank";
			}
			break;
		case 0:
			break;
		}
		int time = duration.Value;
		DateTime unbanTime = ((time >= 3650) ? DateTime.MaxValue : ServerTime.NowMsk.AddDays(time));
		string adminName = admin.Name;
		int adminUuid = admin.Uuid;
		if (online != null)
		{
			string login = online.GetLogin();
			if (isHard && NeptuneEvo.Character.Repository.LoginsBlck.Contains(login))
			{
				return "target_protected";
			}
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 9;
			try
			{
				if (online != null)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (isHard)
						{
							if (time >= 3650)
							{
								Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} выдал пожизненный банхаммер игроку {online.Name}({online.Value}). Причина: {comment}", online);
							}
							else
							{
								Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} выдал банхаммер игроку {online.Name}({online.Value}) на {time} дней. Причина: {comment}", online);
							}
						}
						else if (time >= 3650)
						{
							Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} заблокировал персонажа {online.Name}({online.Value}) навсегда. Причина: {comment}", online);
						}
						else
						{
							Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} заблокировал персонажа {online.Name}({online.Value}) на {time} дней. Причина: {comment}.", online);
						}
					}, "DoBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 599).ConfigureAwait(continueOnCapturedContext: false);
					Banneds ban = await Ban.OnlineAsync(online, unbanTime, isHard, comment, adminName).ConfigureAwait(continueOnCapturedContext: false);
					if (ban == null)
					{
						SetError(rowId, "ban_failed");
					}
					else
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (online.IsCharacterData())
							{
								CharacterData characterData = online.GetCharacterData();
								if (characterData != null)
								{
									AccountData accountData = online.GetAccountData();
									long? accountId = ((accountData != null && accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null));
									GameLog.Ban(adminUuid, characterData.UUID, accountId, unbanTime, comment, isHard);
									SessionData sessionData = online.GetSessionData();
									if (sessionData != null)
									{
										sessionData.AccBanned = true;
									}
									if (isHard)
									{
										online.setHardBan(ban);
									}
									else
									{
										string text2 = ((unbanTime.Year >= 3000) ? ServerTime.FormatBanUntilBody(unbanTime) : ("до " + ServerTime.FormatBanUntilBody(unbanTime)));
										online.setBan("Вы заблокированы " + text2 + ". Причина: " + comment);
									}
								}
							}
						}, "DoBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 624).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				else
				{
					Banneds banneds = await Ban.GetBanByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (banneds != null)
					{
						if (isHard && banneds.Ishard <= 0)
						{
							if (!(await Ban.UpgradeOfflineSoftBanToHardAsync(targetName, unbanTime, comment, adminName).ConfigureAwait(continueOnCapturedContext: false)))
							{
								SetError(rowId, "offline_ban_failed");
							}
							else
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (time >= 3650)
									{
										Trigger.SendPunishment(CommandsAccess.AdminPrefix + adminName + " выдал пожизненный банхаммер игроку " + targetName + " в оффлайне. Причина: " + comment);
									}
									else
									{
										Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} выдал банхаммер игроку {targetName} в оффлайне на {time} дней. Причина: {comment}");
									}
									ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
									if (extPlayer != null)
									{
										Ban.DisconnectBannedOnline(extPlayer, isHard: true, comment, adminName, uuid, "-", unbanTime);
									}
								}, "DoBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 657).ConfigureAwait(continueOnCapturedContext: false);
								long num = await AccountIds.ResolveByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
								GameLog.Ban(adminUuid, uuid, (num > 0) ? new long?(num) : ((long?)null), unbanTime, comment, isHard: true);
							}
						}
						else
						{
							SetError(rowId, "already_banned");
						}
					}
					else if (!(await Ban.OfflineBanToNickNameAsync(targetName, unbanTime, isHard, comment, adminName, uuid).ConfigureAwait(continueOnCapturedContext: false)))
					{
						SetError(rowId, "offline_ban_failed");
					}
					else
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
							if (extPlayer != null)
							{
								Ban.DisconnectBannedOnline(extPlayer, isHard, comment, adminName, uuid, "-", unbanTime);
							}
							if (isHard)
							{
								if (time >= 3650)
								{
									Trigger.SendPunishment(CommandsAccess.AdminPrefix + adminName + " выдал пожизненный банхаммер игроку " + targetName + " в оффлайне. Причина: " + comment);
								}
								else
								{
									Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} выдал банхаммер игроку {targetName} в оффлайне на {time} дней. Причина: {comment}");
								}
							}
							else if (time >= 3650)
							{
								Trigger.SendPunishment(CommandsAccess.AdminPrefix + adminName + " заблокировал персонажа " + targetName + " в оффлайне навсегда. Причина: " + comment);
							}
							else
							{
								Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{adminName} заблокировал персонажа {targetName} в оффлайне на {time} дней. Причина: {comment}");
							}
						}, "DoBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 681).ConfigureAwait(continueOnCapturedContext: false);
						long num2 = await AccountIds.ResolveByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						GameLog.Ban(adminUuid, uuid, (num2 > 0) ? new long?(num2) : ((long?)null), unbanTime, comment, isHard);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoBan Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoBan", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 593) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AdminCommandQueue admit rejected");
		}
		return null;
	}

	private static string? DoMute(AdminInfo admin, int? target, int? duration, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "duration_required";
		}
		int value = duration.Value;
		if (value < 5 || value > 10080)
		{
			return "duration_invalid";
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		int seconds = value * 60;
		string text2 = DurationFormat.FromMinutes(value);
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (extPlayer.GetSessionData() == null)
			{
				return "target_offline";
			}
			characterData.Unmute = seconds;
			characterData.VoiceMuted = true;
			Admin.StartMuteTimer(extPlayer);
			extPlayer.SetSharedData("vmuted", true);
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} выдал мут игроку {extPlayer.Name}({extPlayer.Value}) на {text2}. Причина: {comment}", extPlayer);
			GameLog.Admin(admin.Uuid, "mutePlayer(" + text2 + ", " + comment + ")", characterData.UUID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, admin.Name + " выдал Вам мут на " + text2 + ". Причина: " + comment, ServerTime.NowMsk);
			return null;
		}
		if (NeptuneEvo.Character.Save.Repository.SaveUnMute(uuid, seconds, () =>
		{
			Admin.ApplyMuteToOnline(uuid, seconds);
		}) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " выдал мут игроку " + name + " в оффлайне на " + text2 + ". Причина: " + comment);
		GameLog.Admin(admin.Uuid, "mutePlayer(" + text2 + ", " + comment + ")", uuid);
		return null;
	}

	private static string? DoUnmute(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (characterData.Unmute < 0)
			{
				return "no_mute";
			}
			characterData.Unmute = 1;
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} снял мут с игрока {extPlayer.Name}({extPlayer.Value})");
			GameLog.Admin(admin.Uuid, "unmutePlayer", characterData.UUID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, admin.Name + " снял с Вас мут.", ServerTime.NowMsk);
			return null;
		}
		if (NeptuneEvo.Character.Save.Repository.SaveUnMute(uuid, 0, () =>
		{
			Admin.ApplyMuteToOnline(uuid, 0);
		}) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " снял мут с игрока " + name + " в оффлайне.");
		GameLog.Admin(admin.Uuid, "unmutePlayer", uuid);
		return null;
	}

	private static string? DoGunban(AdminInfo admin, int? target, int? duration, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "duration_required";
		}
		int value = duration.Value;
		if (value < 5 || value > 10080)
		{
			return "duration_invalid";
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		int seconds = value * 60;
		string text2 = DurationFormat.FromMinutes(value);
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (extPlayer.GetSessionData() == null)
			{
				return "target_offline";
			}
			characterData.Ungunban = seconds;
			Admin.StartGunbanTimer(extPlayer);
			ClientEvents.client_addEffect_hud(extPlayer, "gunban", seconds);
			WeaponRepository.RemoveHands(extPlayer);
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} выдал Gunban игроку {extPlayer.Name}({extPlayer.Value}) на {text2}. Причина: {comment}", extPlayer);
			GameLog.Admin(admin.Uuid, "GunbanPlayer(" + text2 + ", " + comment + ")", characterData.UUID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, admin.Name + " выдал Вам Gunban на " + text2 + ". Причина: " + comment, ServerTime.NowMsk);
			return null;
		}
		if (NeptuneEvo.Character.Save.Repository.SaveUnGunban(uuid, seconds, () =>
		{
			Admin.ApplyGunbanToOnline(uuid, seconds);
		}) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " выдал Gunban игроку " + name + " в оффлайне на " + text2 + ". Причина: " + comment);
		GameLog.Admin(admin.Uuid, "GunbanPlayer(" + text2 + ", " + comment + ")", uuid);
		return null;
	}

	private static string? DoUngunban(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (characterData.Ungunban < 0)
			{
				return "no_gunban";
			}
			characterData.Ungunban = 1;
			ClientEvents.client_removeEffect_Hud(extPlayer, "gunban");
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} снял Gunban с игрока {extPlayer.Name}({extPlayer.Value})");
			GameLog.Admin(admin.Uuid, "unGunbanPlayer", characterData.UUID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, admin.Name + " снял с Вас Gunban.", ServerTime.NowMsk);
			return null;
		}
		if (NeptuneEvo.Character.Save.Repository.SaveUnGunban(uuid, 0, () =>
		{
			Admin.ApplyGunbanToOnline(uuid, 0);
		}) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " снял Gunban с игрока " + name + " в оффлайне.");
		GameLog.Admin(admin.Uuid, "unGunbanPlayer", uuid);
		return null;
	}

	private static string? DoWarn(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (uuid == admin.Uuid)
		{
			return "target_is_self";
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (characterData.AdminLVL >= admin.AdminLvl)
			{
				return "target_admin_rank";
			}
			characterData.WarnInfo.Admin[characterData.Warns] = admin.Name;
			characterData.WarnInfo.Reason[characterData.Warns] = comment;
			characterData.Warns++;
			characterData.Unwarn = DateTime.Now.AddDays(14.0);
			if (extPlayer.GetFractionId() > 0)
			{
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(extPlayer, FractionLogsType.UnInvite, "Получил предупреждение");
			}
			extPlayer.RemoveFractionMemberData();
			extPlayer.ClearAccessories();
			Customization.ApplyCharacter(extPlayer);
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} выдал предупреждение игроку {extPlayer.Name}({extPlayer.Value}). | {characterData.Warns}/3. Причина: {comment}", extPlayer);
			if (characterData.Warns >= 3)
			{
				DateTime until = ServerTime.NowMsk.AddMinutes(43200.0);
				characterData.Warns = 0;
				characterData.WarnInfo = new WarnInfo();
				Ban.EnforceOnlineBan(extPlayer, until, "Warns 3/3", "Server", -2);
			}
			else
			{
				extPlayer.Kick("Предупреждение");
			}
			GameLog.Admin(admin.Uuid, "warnPlayer(" + comment + ")", characterData.UUID);
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 101, $"{admin.Name} выдал Вам WARN | {characterData.Warns}/3. Причина: {comment}", ServerTime.NowMsk);
			return null;
		}
		if (GetTargetAdminLvl(uuid, null) >= admin.AdminLvl)
		{
			return "target_admin_rank";
		}
		if (AdminUuidActions.WarnOffline(admin.Uuid, admin.Name, admin.AdminLvl, uuid, name, comment) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		return null;
	}

	private static string? DoUnwarn(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.UnwarnByUuid(admin.Uuid, admin.Name, uuid);
	}

	private static string? DoJail(AdminInfo admin, int? target, int? duration, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "duration_required";
		}
		int value = duration.Value;
		if (value < 5 || value > 10080)
		{
			return "duration_invalid";
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		int seconds = value * 60;
		string text2 = DurationFormat.FromMinutes(value);
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} посадил в деморган {extPlayer.Name}({extPlayer.Value}) на {text2}. Причина: {comment}", extPlayer);
			NeptuneEvo.Core.Demorgan.Repository.EnterDemorgan(extPlayer, admin.Name, comment, seconds);
			extPlayer.Eval("mp.game.audio.playSoundFrontend(-1, \"Deliver_Pick_Up\", \"HUD_FRONTEND_MP_COLLECTABLE_SOUNDS\", true);");
			GameLog.Admin(admin.Uuid, "demorgan(" + text2 + "," + comment + ")", characterData.UUID);
			EventSys.SendCoolMsg(extPlayer, "Администрация", admin.Name ?? "", "Отправил Вас в деморган на " + text2 + ". Причина: " + comment, "", 15000);
			return null;
		}
		if (AdminUuidActions.SaveDemorganOffline(uuid, seconds, admin.Name, comment) != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " посадил в деморган " + name + " в оффлайне на " + text2 + ". Причина: " + comment);
		GameLog.Admin(admin.Uuid, "demorgan(" + text2 + "," + comment + ")", uuid);
		return null;
	}

	private static string? DoUnjail(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		if (PlayerSaveCoordinator.IsCharacterOperationPending(uuid))
		{
			return "character_operation_pending";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			CharacterData characterData = extPlayer.CharacterData;
			if (characterData == null)
			{
				return "target_offline";
			}
			if (characterData.DemorganTime <= 1)
			{
				return "no_demorgan";
			}
			NeptuneEvo.Core.Demorgan.Repository.ReleaseFromDemorgan(extPlayer);
			Trigger.SendPunishment($"{CommandsAccess.AdminPrefix}{admin.Name} выпустил из деморгана {extPlayer.Name} ({extPlayer.Value})");
			GameLog.Admin(admin.Uuid, "undemorgan", characterData.UUID);
			EventSys.SendCoolMsg(extPlayer, "Администрация", admin.Name ?? "", "Выпустил Вас из деморгана. Приятной игры и больше не нарушайте! :)", "", 15000);
			return null;
		}
		if (AdminUuidActions.SaveDemorganOffline(uuid, 0, admin.Name, "") != TaskQueueAdmitResult.Accepted)
		{
			return "character_operation_pending";
		}
		Trigger.SendPunishment(CommandsAccess.AdminPrefix + admin.Name + " выпустил из деморгана " + name.Replace('_', ' ') + " в оффлайне.");
		GameLog.Admin(admin.Uuid, "undemorgan", uuid);
		return null;
	}

	private static string? DoUnban(AdminInfo admin, int? target, bool hard, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string targetName))
		{
			return "target_not_found";
		}
		EnsureNameCache(uuid, targetName);
		string adminName = admin.Name;
		int adminUuid = admin.Uuid;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				bool flag2;
				try
				{
					bool flag = ((!hard) ? (await Ban.Pardon(targetName).ConfigureAwait(continueOnCapturedContext: false)) : (await Ban.PardonHard(targetName).ConfigureAwait(continueOnCapturedContext: false)));
					flag2 = flag;
				}
				catch (Exception arg)
				{
					Log.Write($"DoUnban Exception: {arg}");
					SetError(rowId, "unban_failed");
					return;
				}
				if (!flag2)
				{
					SetError(rowId, "not_banned");
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (hard)
						{
							Trigger.SendToAdmins(1, "~r~[A] " + adminName + " снял хардбан " + targetName, 0);
						}
						else
						{
							Trigger.SendToAdmins(1, "~r~[A] " + adminName + " снял бан " + targetName, 0);
							GameLog.Admin(adminUuid, "unban", uuid);
						}
					}, "DoUnban", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 995).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoUnban Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoUnban", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 971) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AdminCommandQueue admit rejected");
		}
		return null;
	}

	private static string? DoAclear(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string name))
		{
			return "target_not_found";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer != null && extPlayer.IsCharacterData())
		{
			return "target_online";
		}
		Main.PlayerUUIDs.TryAdd(name, uuid);
		Main.PlayerNames.TryAdd(uuid, name);
		return Commands.AclearFromDb(admin.Name, admin.Uuid, admin.AdminLvl, name, comment);
	}

	private static string? DoReport(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "comment_required";
		}
		return ReportSys.ReportSendByAdmin(admin.Uuid, admin.Name, uuid, comment);
	}

	private static string? DoTakeReport(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return ReportSys.ReportClaimByAdmin(admin.Uuid, admin.Name, uuid);
	}

	private static string? DoReleaseReport(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return ReportSys.ReportReleaseByAdmin(admin.Uuid, admin.Name, uuid);
	}

	private static string? DoCloseReport(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return ReportSys.ReportCloseByAdmin(admin.Uuid, admin.Name, uuid);
	}

	private static string? DoGiveMoney(AdminInfo admin, int? target, int? duration, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "amount_required";
		}
		int amount = duration.Value;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string text2 = await AdminUuidActions.GiveMoneyByUuid(admin.Uuid, admin.Name, uuid, amount, $"admin:givemoney:cmd:{rowId}").ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text2))
				{
					SetError(rowId, text2);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoGiveMoney Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoGiveMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1067) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AdminCommandQueue admit rejected");
		}
		return null;
	}

	private static string? DoGiveTcoins(AdminInfo admin, int? target, int? duration, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "amount_required";
		}
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string text2 = await AdminUuidActions.GiveTraceCoinsByUuid(admin.Uuid, admin.Name, uuid, duration.Value, $"admin:givetcoins:cmd:{rowId}").ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text2))
				{
					SetError(rowId, text2);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoGiveTcoins Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoGiveTcoins", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1093);
		return null;
	}

	private static string? DoGiveRuble(AdminInfo admin, int? target, int? duration, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "amount_required";
		}
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string text2 = await AdminUuidActions.GiveRubleCoinsByUuid(admin.Uuid, admin.Name, uuid, duration.Value, $"admin:giveruble:cmd:{rowId}").ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text2))
				{
					SetError(rowId, text2);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoGiveRuble Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoGiveRuble", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1116);
		return null;
	}

	private static string? DoSetAdmin(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.SetAdminByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoDelAdmin(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.DelAdminByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoArank(AdminInfo admin, int? target, int? duration)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "rank_invalid";
		}
		return AdminUuidActions.SetAdminRankByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid, duration.Value);
	}

	private static string? DoSlap(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.SlapByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoFz(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.FreezeByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoUnfz(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.UnfreezeByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoKill(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.KillByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoRevive(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.ReviveByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoSendCreator(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.SendCreatorByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoClearWanted(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.ClearWantedByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid);
	}

	private static string? DoCrClear(AdminInfo admin, int? target, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!TryResolveTargetName(uuid, out string targetName))
		{
			return "target_not_found";
		}
		int adminUuid = admin.Uuid;
		string adminName = admin.Name;
		int adminLvl = admin.AdminLvl;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.ClearByUuidAsync(uuid).ConfigureAwait(continueOnCapturedContext: false) <= 0)
				{
					SetError(rowId, "no_criminal_record");
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Администратор " + adminName + " снял с вас судимость", 5000);
						}
						GameLog.Admin(adminUuid, "crclear", uuid);
						Admin.AdminsLog(adminLvl, $"{adminName} снял судимость с {targetName} (#{uuid})", 2, "#FFB833", highRankActionHide: true, 8);
					}, "DoCrClear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1225).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"DoCrClear Exception: {arg}");
				SetError(rowId, "exception");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoCrClear", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1215) != TaskQueueAdmitResult.Accepted)
		{
			return "queue_full";
		}
		return null;
	}

	private static string? DoCrimeBan(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		text = RequireComment(comment);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.CrimeBanByUuid(admin.Uuid, admin.Name, uuid, comment);
	}

	private static string? DoUncrimeBan(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		return AdminUuidActions.UncrimeBanByUuid(admin.Uuid, admin.Name, uuid);
	}

	private static string? DoGlobal(AdminInfo admin, string comment)
	{
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "comment_required";
		}
		if (!CommandsAccess.RankAtLeast(admin.AdminLvl, "admin_global_wordfilter_bypass_min") && Main.stringGlobalBlock.Any((string c) => comment.Contains(c)))
		{
			return "blocked_reason";
		}
		NAPI.Chat.SendChatMessageToAll(CommandsAccess.AdminPrefixChat + admin.Name.Replace('_', ' ') + ": " + comment);
		GameLog.Admin(admin.Uuid, "global(" + comment + ")");
		EventSys.SendPlayersToEvent("Администрация", admin.Name ?? "", comment ?? "", "", 10000);
		return null;
	}

	private static string? DoAsms(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "comment_required";
		}
		if (uuid == admin.Uuid)
		{
			return "target_is_self";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer == null || !extPlayer.IsCharacterData())
		{
			return "target_offline";
		}
		Trigger.SendChatMessage(extPlayer, ChatColors.Report + "Администратор " + admin.Name + ": " + comment);
		Trigger.SendToAdmins(admin.AdminLvl, $"{ChatColors.Report}[A][ASMS] {admin.Name} для {extPlayer.Name} ({extPlayer.Value}): {comment}", 0);
		EventSys.SendCoolMsg(extPlayer, "Администрация", admin.Name ?? "", comment ?? "", "", 8000);
		GameLog.Admin(admin.Uuid, "aSMS(" + comment + ")", extPlayer.GetCharacterData()?.UUID);
		ClientEvents.StartDangerButtonSound_client(extPlayer, "polic/icq");
		return null;
	}

	private static string? DoSoftcheck(AdminInfo admin, int? target)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (uuid == admin.Uuid)
		{
			return "target_is_self";
		}
		ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
		if (extPlayer == null || !extPlayer.IsCharacterData())
		{
			return "target_offline";
		}
		return Controller.OpenByMeta(admin.Uuid, admin.Name, admin.AdminLvl, admin.Player, extPlayer);
	}

	private static string? DoAdminChat(AdminInfo admin, string comment)
	{
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "comment_required";
		}
		if (!CommandsAccess.RankAtLeast(admin.AdminLvl, "admin_global_wordfilter_bypass_min") && Main.stringGlobalBlock.Any((string c) => comment.Contains(c)))
		{
			return "blocked_reason";
		}
		GameLog.AddInfo($"(AChat) player({admin.Uuid}) {comment}");
		string message = (CommandsAccess.RankAtLeast(admin.AdminLvl, "admin_chat_senior_min") ? $"{ChatColors.AdminChat}[A] {ChatColors.HAdmin}{admin.Name}{ChatColors.AdminChat} ({admin.Uuid}): {comment}" : $"{ChatColors.AdminChat}[A] {ChatColors.LAdmin}{admin.Name}{ChatColors.AdminChat} ({admin.Uuid}): {comment}");
		foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
		{
			CharacterData characterData = item.GetCharacterData();
			if (characterData != null && CommandsAccess.RankAtLeast(characterData.AdminLVL, "listed_admin_min"))
			{
				Trigger.SendChatMessage(item, message);
			}
		}
		return null;
	}

	private static string? DoTp(AdminInfo admin, int? target, string comment)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (string.IsNullOrWhiteSpace(comment))
		{
			return "coords_invalid";
		}
		string[] array = comment.Split(',');
		if (array.Length != 3)
		{
			return "coords_invalid";
		}
		if (!float.TryParse(array[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
		{
			return "coords_invalid";
		}
		return AdminUuidActions.TpToCoordsByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid, result, result2, result3);
	}

	private static string? DoCamAccess(AdminInfo admin, int? target, bool grant, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		string command = (grant ? "givecam" : "takecam");
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (!(await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, () => NeptuneEvo.Character.CamAccess.Repository.GrantAsync(uuid, grant), 5000, ct).ConfigureAwait(continueOnCapturedContext: false)))
				{
					SetError(rowId, "target_not_found");
				}
				else
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ExtPlayer extPlayer = FindOnlineByCharacterUuid(uuid);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, grant ? NotifyType.Success : NotifyType.Warning, NotifyPosition.BottomCenter, grant ? "Администратор выдал вам доступ к команде /cam" : "Администратор снял ваш доступ к команде /cam", 5000);
						}
						GameLog.Admin(admin.Uuid, command, uuid);
						Admin.AdminsLog(admin.AdminLvl, string.Format("{0} (#{1}) через сайт {2} /cam у персонажа #{3}", admin.Name, admin.Uuid, grant ? "выдал" : "снял", uuid), 2, "#FFB833", highRankActionHide: true, 8);
					}, ct, "DoCamAccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1360).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoCamAccess Exception id={rowId}: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoCamAccess", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1348) != TaskQueueAdmitResult.Accepted)
		{
			return "queue_busy";
		}
		return null;
	}

	private static string? DoSetDim(AdminInfo admin, int? target, int? duration)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "duration_required";
		}
		return AdminUuidActions.SetDimByUuid(admin.Uuid, admin.Name, admin.AdminLvl, uuid, duration.Value);
	}

	private static string? DoGiveItem(AdminInfo admin, int? target, int? duration, string comment, long rowId)
	{
		string text = RequireTarget(target, out var uuid);
		if (text != null)
		{
			return text;
		}
		if (!duration.HasValue)
		{
			return "item_required";
		}
		int itemId = duration.Value;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string text2 = await AdminUuidActions.GiveItemByUuid(admin.Uuid, admin.Name, uuid, itemId, comment).ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text2))
				{
					SetError(rowId, text2);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoGiveItem Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoGiveItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1394) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AdminCommandQueue admit rejected");
		}
		return null;
	}

	private static string? DoRemoveItem(AdminInfo admin, int? target, long rowId)
	{
		string text = RequireTarget(target, out var sqlId);
		if (text != null)
		{
			return text;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				string text2 = await AdminUuidActions.RemoveItemBySqlId(admin.Uuid, sqlId).ConfigureAwait(continueOnCapturedContext: false);
				if (!string.IsNullOrEmpty(text2))
				{
					SetError(rowId, text2);
				}
			}
			catch (Exception ex)
			{
				Log.Write($"DoRemoveItem Exception: {ex}");
				SetError(rowId, Truncate("exception:" + ex.GetType().Name));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DoRemoveItem", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminCommandQueue.cs", 1418) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("AdminCommandQueue admit rejected");
		}
		return null;
	}
}
