using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Fractions;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class GameLog
{
	private static readonly nLog Log = new nLog("Core.GameLog");

	private static readonly ReliableWriteBuffer<MySqlCommand> ParameterizedCmdQueue = new ReliableWriteBuffer<MySqlCommand>(8192, EstimateCommandBytes, 33554432L);

	public static Dictionary<int, DateTime> OnlineQueue = new Dictionary<int, DateTime>();

	private static readonly object QueueLock = new object();

	private static long LastOverflowWarning;

	private const int MaxItemLogDataLength = 400;

	private static readonly HashSet<string> CasinoLogColumns = new HashSet<string>(StringComparer.Ordinal) { "roulette", "horses", "spins", "bj" };

	public static long RejectedSqlLogs => ParameterizedCmdQueue.RejectedCount;

	public static int PendingSqlLogs => ParameterizedCmdQueue.Count;

	private static long EstimateCommandBytes(MySqlCommand command)
	{
		long num = 512 + (long)command.CommandText.Length * 2L;
		foreach (MySqlParameter parameter in command.Parameters)
		{
			if (parameter != null)
			{
				num += 128 + (long)(parameter.ParameterName?.Length ?? 0) * 2L + ((parameter.Value is string text) ? ((long)text.Length * 2L) : ((parameter.Value is byte[] array) ? array.LongLength : 32));
			}
		}
		return num;
	}

	private static MySqlCommand CopyCommand(MySqlCommand source)
	{
		MySqlCommand mySqlCommand = new MySqlCommand(source.CommandText);
		foreach (MySqlParameter parameter in source.Parameters)
		{
			if (parameter != null)
			{
				string parameterName = parameter.ParameterName;
				if (parameterName != null)
				{
					mySqlCommand.Parameters.AddWithValue(parameterName, parameter.Value ?? DBNull.Value);
				}
			}
		}
		return mySqlCommand;
	}

	private static void Enqueue(MySqlCommand source)
	{
		lock (QueueLock)
		{
			MySqlCommand mySqlCommand = CopyCommand(source);
			if (!ParameterizedCmdQueue.TryAdd(mySqlCommand))
			{
				mySqlCommand.Dispose();
				long tickCount = Environment.TickCount64;
				if (tickCount - LastOverflowWarning >= 10000)
				{
					LastOverflowWarning = tickCount;
					Log.Write($"SQL log buffer full; rejected={RejectedSqlLogs}. Financial ledger is separate.", nLog.Type.Warn);
				}
			}
		}
	}

	private static string Truncate(string value, int maxLength)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		if (value.Length <= maxLength)
		{
			return value;
		}
		return value.Substring(0, maxLength);
	}

	private static string StripControlChars(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			if (c == '\n' || c == '\r' || c == '\t' || !char.IsControl(c))
			{
				stringBuilder.Append(c);
			}
		}
		if (stringBuilder.Length != value.Length)
		{
			return stringBuilder.ToString();
		}
		return value;
	}

	public static void Stock(int Frac, int Uuid, string Name, string Type, int Amount, string In)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `stocklog`(`time`,`frac`,`uuid`,`name`,`type`,`amount`,`in`) VALUES (@time,@frac,@uuid,@name,@type,@amount,@in)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@frac", Frac);
		mySqlCommand.Parameters.AddWithValue("@uuid", Uuid);
		mySqlCommand.Parameters.AddWithValue("@name", Truncate(Name ?? "", 50));
		mySqlCommand.Parameters.AddWithValue("@type", Truncate(Type ?? "", 35));
		mySqlCommand.Parameters.AddWithValue("@amount", Amount);
		mySqlCommand.Parameters.AddWithValue("@in", Truncate(In ?? "", 2));
		Enqueue(mySqlCommand);
	}

	public static void Admin(int? adminUuid, string Action, int? playerUuid = null)
	{
		Action = Main.BlockSymbols(Action);
		string text = "system";
		if (adminUuid.HasValue)
		{
			text = NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(adminUuid.Value);
			if (string.IsNullOrEmpty(text))
			{
				text = adminUuid.Value.ToString();
			}
		}
		string player = "null";
		if (playerUuid.HasValue && Main.PlayerNames.TryGetValue(playerUuid.Value, out string value) && !string.IsNullOrEmpty(value))
		{
			player = value;
		}
		else if (playerUuid.HasValue)
		{
			player = playerUuid.Value.ToString();
		}
		AdminConsole.AdminCLog(text, Action, player);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `adminlog`(`time`,`action`,`admin_uuid`,`player_uuid`) VALUES (@time,@action,@adminUuid,@playerUuid)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@action", Action ?? "");
		mySqlCommand.Parameters.AddWithValue("@adminUuid", adminUuid.HasValue ? ((object)adminUuid.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@playerUuid", playerUuid.HasValue ? ((object)playerUuid.Value) : DBNull.Value);
		Enqueue(mySqlCommand);
	}

	public static void AdminDutyOpen(int adminUuid, string adminNick, DateTime start)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `adminduty_log`(`admin_uuid`,`admin_nick`,`start`,`end`,`active_minutes`) VALUES (@uuid,@nick,@start,NULL,0)");
		mySqlCommand.Parameters.AddWithValue("@uuid", adminUuid);
		mySqlCommand.Parameters.AddWithValue("@nick", Truncate(adminNick ?? "", 52));
		mySqlCommand.Parameters.AddWithValue("@start", start.ToString("s"));
		Enqueue(mySqlCommand);
	}

	public static void AdminDutyClose(int adminUuid, DateTime end, int activeMinutes)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `adminduty_log` SET `end`=@end, `active_minutes`=@mins WHERE `admin_uuid`=@uuid AND `end` IS NULL ORDER BY `id` DESC LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@end", end.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@mins", Math.Max(0, activeMinutes));
		mySqlCommand.Parameters.AddWithValue("@uuid", adminUuid);
		Enqueue(mySqlCommand);
	}

	public static void AdminDutyCloseOrphans()
	{
		using MySqlCommand source = new MySqlCommand("UPDATE `adminduty_log` SET `end`=NOW() WHERE `end` IS NULL");
		Enqueue(source);
	}

	public static void Uniques(int count, int maxplayers)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `unique`(`time`,`count`,`maxplayers`) VALUES (@time,@count,@maxplayers)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@count", count);
		mySqlCommand.Parameters.AddWithValue("@maxplayers", maxplayers);
		Enqueue(mySqlCommand);
	}

	public static void Money(string From, string To, long Amount, string Comment)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `moneylog`(`time`,`from`,`to`,`amount`,`comment`) VALUES (@time,@from,@to,@amount,@comment)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@from", Truncate(From ?? "", 50));
		mySqlCommand.Parameters.AddWithValue("@to", Truncate(To ?? "", 50));
		mySqlCommand.Parameters.AddWithValue("@amount", Amount);
		mySqlCommand.Parameters.AddWithValue("@comment", Truncate(Comment ?? "", 100));
		Enqueue(mySqlCommand);
	}

	public static void Kills(string Killer, string Weapon, string Victim, string Pos)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `killlog`(`time`,`killer`,`weapon`,`victim`,`pos`) VALUES (@time,@killer,@weapon,@victim,@pos)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@killer", Killer ?? "");
		mySqlCommand.Parameters.AddWithValue("@weapon", Weapon ?? "");
		mySqlCommand.Parameters.AddWithValue("@victim", Victim ?? "");
		mySqlCommand.Parameters.AddWithValue("@pos", Pos ?? "");
		Enqueue(mySqlCommand);
	}

	public static void ClientTryCatch(string path, string callback, string message)
	{
		path = path ?? "";
		callback = callback ?? "";
		message = StripControlChars(message ?? "");
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `client_tc`(`time`,`path`,`callback`,`message`) VALUES (@time,@path,@callback,@message)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@path", Truncate(path, 128));
		mySqlCommand.Parameters.AddWithValue("@callback", Truncate(callback, 128));
		mySqlCommand.Parameters.AddWithValue("@message", Truncate(message, 1000));
		Enqueue(mySqlCommand);
	}

	public static void FracLog(int Frac, int Me, int He, string Me1, string He1, string Action)
	{
		Action = Main.BlockSymbols(Action);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `fraclog`(`time`,`frac`,`player`,`target`,`pname`,`tname`,`action`) VALUES (@time,@frac,@player,@target,@pname,@tname,@action)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@frac", Manager.GetName(Frac) ?? $"Frac#{Frac}");
		mySqlCommand.Parameters.AddWithValue("@player", Me);
		mySqlCommand.Parameters.AddWithValue("@target", He);
		mySqlCommand.Parameters.AddWithValue("@pname", Me1 ?? "");
		mySqlCommand.Parameters.AddWithValue("@tname", He1 ?? "");
		mySqlCommand.Parameters.AddWithValue("@action", Action ?? "");
		Enqueue(mySqlCommand);
	}

	public static void Items(string From, string To, int Type, int Amount, string Data)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `itemslog`(`time`,`from`,`to`,`type`,`amount`,`data`) VALUES (@time,@from,@to,@type,@amount,@data)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@from", From ?? "");
		mySqlCommand.Parameters.AddWithValue("@to", To ?? "");
		mySqlCommand.Parameters.AddWithValue("@type", Type);
		mySqlCommand.Parameters.AddWithValue("@amount", Amount);
		mySqlCommand.Parameters.AddWithValue("@data", Truncate(Data ?? "", 400));
		Enqueue(mySqlCommand);
	}

	public static void Name(int Uuid, string Old, string New)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `namelog`(`time`,`uuid`,`old`,`new`) VALUES (@time,@uuid,@old,@new)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@uuid", Uuid);
		mySqlCommand.Parameters.AddWithValue("@old", Old ?? "");
		mySqlCommand.Parameters.AddWithValue("@new", New ?? "");
		Enqueue(mySqlCommand);
	}

	public static void Ban(int Admin, int Player, long? accountId, DateTime Until, string Reason, bool isHard)
	{
		Reason = Main.BlockSymbols(Reason);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `banlog`(`time`,`admin`,`player`,`account_id`,`until`,`reason`,`ishard`) VALUES (@time,@admin,@player,@accountId,@until,@reason,@ishard)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@admin", Admin);
		mySqlCommand.Parameters.AddWithValue("@player", Player);
		mySqlCommand.Parameters.AddWithValue("@accountId", accountId.HasValue ? ((object)accountId.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@until", Until.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@reason", Reason ?? "");
		mySqlCommand.Parameters.AddWithValue("@ishard", isHard);
		Enqueue(mySqlCommand);
	}

	public static void Anticheat(string type, string playerName, int uuid, long? accountId, string ip, string reason, bool banned)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `anticheatlog`(`time`,`type`,`player_name`,`uuid`,`account_id`,`ip`,`reason`,`banned`) VALUES (@time,@type,@playerName,@uuid,@accountId,@ip,@reason,@banned)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@type", Truncate(Main.BlockSymbols(type ?? ""), 64));
		mySqlCommand.Parameters.AddWithValue("@playerName", Truncate(playerName ?? "", 52));
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		mySqlCommand.Parameters.AddWithValue("@accountId", accountId.HasValue ? ((object)accountId.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@ip", Truncate(ip ?? "", 45));
		mySqlCommand.Parameters.AddWithValue("@reason", Truncate(Main.BlockSymbols(reason ?? ""), 300));
		mySqlCommand.Parameters.AddWithValue("@banned", banned ? 1 : 0);
		Enqueue(mySqlCommand);
	}

	public static void Ticket(int player, int target, int sum, string reason, string pnick, string tnick)
	{
		reason = Main.BlockSymbols(reason);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `ticketlog`(`time`,`player`,`target`,`sum`,`reason`,`pnick`,`tnick`) VALUES (@time,@player,@target,@sum,@reason,@pnick,@tnick)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@player", player);
		mySqlCommand.Parameters.AddWithValue("@target", target);
		mySqlCommand.Parameters.AddWithValue("@sum", sum);
		mySqlCommand.Parameters.AddWithValue("@reason", reason ?? "");
		mySqlCommand.Parameters.AddWithValue("@pnick", pnick ?? "");
		mySqlCommand.Parameters.AddWithValue("@tnick", tnick ?? "");
		Enqueue(mySqlCommand);
	}

	public static void Arrest(int player, int target, string reason, int stars, string pnick, string tnick)
	{
		reason = Main.BlockSymbols(reason);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `arrestlog`(`time`,`player`,`target`,`reason`,`stars`,`pnick`,`tnick`) VALUES (@time,@player,@target,@reason,@stars,@pnick,@tnick)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@player", player);
		mySqlCommand.Parameters.AddWithValue("@target", target);
		mySqlCommand.Parameters.AddWithValue("@reason", reason ?? "");
		mySqlCommand.Parameters.AddWithValue("@stars", stars);
		mySqlCommand.Parameters.AddWithValue("@pnick", pnick ?? "");
		mySqlCommand.Parameters.AddWithValue("@tnick", tnick ?? "");
		Enqueue(mySqlCommand);
	}

	public static void DemorganItems(string admin, int? adminUuid, string player, int playerUuid, string itemsJson)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `demorganitemslog`(`time`,`admin`,`admin_uuid`,`player`,`player_uuid`,`items`) VALUES (@time,@admin,@adminUuid,@player,@playerUuid,@items)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@admin", Truncate(admin ?? "", 52));
		mySqlCommand.Parameters.AddWithValue("@adminUuid", adminUuid.HasValue ? ((object)adminUuid.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@player", Truncate(player ?? "", 52));
		mySqlCommand.Parameters.AddWithValue("@playerUuid", playerUuid);
		mySqlCommand.Parameters.AddWithValue("@items", itemsJson ?? "[]");
		Enqueue(mySqlCommand);
	}

	public static void Connected(string Name, int Uuid, string SClub, string Hwid, int Id, string ip, long? accountId)
	{
		DateTime now;
		lock (QueueLock)
		{
			if (OnlineQueue.ContainsKey(Uuid))
			{
				return;
			}
			now = DateTime.Now;
			OnlineQueue[Uuid] = now;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `idlog`(`in`,`out`,`uuid`,`id`,`name`,`sclub`,`hwid`,`ip`,`account_id`) VALUES (@inTime,NULL,@uuid,@id,@name,@sclub,@hwid,@ip,@accountId)");
		mySqlCommand.Parameters.AddWithValue("@inTime", now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@uuid", Uuid);
		mySqlCommand.Parameters.AddWithValue("@id", Id);
		mySqlCommand.Parameters.AddWithValue("@name", Truncate(Name ?? "", 50));
		mySqlCommand.Parameters.AddWithValue("@sclub", Truncate(SClub ?? "", 50));
		mySqlCommand.Parameters.AddWithValue("@hwid", Truncate(Hwid ?? "", 256));
		mySqlCommand.Parameters.AddWithValue("@ip", Truncate(ip ?? "", 30));
		mySqlCommand.Parameters.AddWithValue("@accountId", accountId.HasValue ? ((object)accountId.Value) : DBNull.Value);
		Enqueue(mySqlCommand);
	}

	public static void Disconnected(int Uuid, int Id, string Reason)
	{
		DateTime dateTime;
		lock (QueueLock)
		{
			if (!OnlineQueue.ContainsKey(Uuid))
			{
				return;
			}
			dateTime = OnlineQueue[Uuid];
			OnlineQueue.Remove(Uuid);
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `idlog` SET `out`=@outTime, `reason`=@reason WHERE `in`=@inTime AND `uuid`=@uuid AND `id`=@id");
		mySqlCommand.Parameters.AddWithValue("@outTime", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@reason", Reason ?? "");
		mySqlCommand.Parameters.AddWithValue("@inTime", dateTime.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@uuid", Uuid);
		mySqlCommand.Parameters.AddWithValue("@id", Id);
		Enqueue(mySqlCommand);
	}

	public static void UpdateName(string Name, int Uuid, int Id)
	{
		DateTime dateTime;
		lock (QueueLock)
		{
			if (!OnlineQueue.ContainsKey(Uuid))
			{
				return;
			}
			dateTime = OnlineQueue[Uuid];
		}
		using MySqlCommand mySqlCommand = new MySqlCommand((Id >= 0) ? "UPDATE `idlog` SET `name`=@name WHERE `in`=@inTime AND `uuid`=@uuid AND `id`=@id" : "UPDATE `idlog` SET `name`=@name WHERE `in`=@inTime AND `uuid`=@uuid");
		mySqlCommand.Parameters.AddWithValue("@name", Name ?? "");
		mySqlCommand.Parameters.AddWithValue("@inTime", dateTime.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@uuid", Uuid);
		if (Id >= 0)
		{
			mySqlCommand.Parameters.AddWithValue("@id", Id);
		}
		Enqueue(mySqlCommand);
	}

	public static void DisconnectAll()
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `idlog` SET `out`=@outTime, `reason`=@reason WHERE `out` IS NULL");
		mySqlCommand.Parameters.AddWithValue("@outTime", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@reason", "Restart");
		Enqueue(mySqlCommand);
	}

	public static void AddInfo(string action)
	{
		action = Main.BlockSymbols(action);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `addinfo`(`time`,`action`) VALUES (@time,@action)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@action", action ?? "");
		Enqueue(mySqlCommand);
	}

	public static void CharacterDelete(string name, int uuid, long? accountId, int bank)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `deletelog`(`time`,`uuid`,`name`,`account_id`,`bank`) VALUES (@time,@uuid,@name,@accountId,@bank)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@uuid", uuid);
		mySqlCommand.Parameters.AddWithValue("@name", name ?? "");
		mySqlCommand.Parameters.AddWithValue("@accountId", accountId.HasValue ? ((object)accountId.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@bank", bank);
		Enqueue(mySqlCommand);
	}

	public static void AccountLog(long? accountId, string hwid, string ip, string sclub, string action)
	{
		action = Main.BlockSymbols(action);
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `acclog`(`time`,`account_id`,`hwid`,`ip`,`sclub`,`action`) VALUES (@time,@accountId,@hwid,@ip,@sclub,@action)");
		mySqlCommand.Parameters.AddWithValue("@time", DateTime.Now.ToString("s"));
		mySqlCommand.Parameters.AddWithValue("@accountId", accountId.HasValue ? ((object)accountId.Value) : DBNull.Value);
		mySqlCommand.Parameters.AddWithValue("@hwid", hwid ?? "");
		mySqlCommand.Parameters.AddWithValue("@ip", ip ?? "");
		mySqlCommand.Parameters.AddWithValue("@sclub", sclub ?? "");
		mySqlCommand.Parameters.AddWithValue("@action", action ?? "");
		Enqueue(mySqlCommand);
	}

	public static void EventLogAdd(string AdmName, string EventName, ushort MembersLimit, string Started)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `eventslog`(`AdminStarted`,`EventName`,`MembersLimit`,`Started`) VALUES (@adminStarted,@eventName,@membersLimit,@started)");
		mySqlCommand.Parameters.AddWithValue("@adminStarted", AdmName ?? "");
		mySqlCommand.Parameters.AddWithValue("@eventName", EventName ?? "");
		mySqlCommand.Parameters.AddWithValue("@membersLimit", MembersLimit);
		mySqlCommand.Parameters.AddWithValue("@started", Started ?? "");
		Enqueue(mySqlCommand);
	}

	public static void EventLogUpdate(string AdmName, int MembCount, string WinName, long Reward, string Time, long RewardLimit, ushort MemLimit, string EvName)
	{
		EvName = Main.BlockSymbols(EvName);
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `eventslog` SET `AdminClosed`=@adminClosed, `Members`=@members, `Winner`=@winner, `Reward`=@reward, `Ended`=@ended, `RewardLimit`=@rewardLimit WHERE `Winner`='Undefined' AND `MembersLimit`=@membersLimit AND `EventName`=@eventName");
		mySqlCommand.Parameters.AddWithValue("@adminClosed", AdmName ?? "");
		mySqlCommand.Parameters.AddWithValue("@members", MembCount);
		mySqlCommand.Parameters.AddWithValue("@winner", WinName ?? "");
		mySqlCommand.Parameters.AddWithValue("@reward", Reward);
		mySqlCommand.Parameters.AddWithValue("@ended", Time ?? "");
		mySqlCommand.Parameters.AddWithValue("@rewardLimit", RewardLimit);
		mySqlCommand.Parameters.AddWithValue("@membersLimit", MemLimit);
		mySqlCommand.Parameters.AddWithValue("@eventName", EvName ?? "");
		Enqueue(mySqlCommand);
	}

	private static void CasinoLog(string column, long total)
	{
		if (string.IsNullOrEmpty(column) || !CasinoLogColumns.Contains(column))
		{
			Log.Write("CasinoLog rejected column=" + column, nLog.Type.Warn);
			return;
		}
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `casinolog` SET `" + column + "`=`" + column + "`+@total");
		mySqlCommand.Parameters.AddWithValue("@total", total);
		Enqueue(mySqlCommand);
	}

	public static void CasinoRouletteLog(long total)
	{
		CasinoLog("roulette", total);
	}

	public static void CasinoHorsesLog(long total)
	{
		CasinoLog("horses", total);
	}

	public static void CasinoSpinsLog(long total)
	{
		CasinoLog("spins", total);
	}

	public static void CasinoBJLog(long total)
	{
		CasinoLog("bj", total);
	}

	public static async Task Save(CancellationToken cancellationToken = default(CancellationToken), int batchSize = 256)
	{
		try
		{
			await ParameterizedCmdQueue.FlushAsync(async (MySqlCommand cmd) =>
			{
				await MySQL.ExecuteLogsAsync(cmd, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				cmd.Dispose();
			}, batchSize, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception arg)
		{
			Log.Write($"LogsWorker Exception: {arg}");
		}
	}
}
