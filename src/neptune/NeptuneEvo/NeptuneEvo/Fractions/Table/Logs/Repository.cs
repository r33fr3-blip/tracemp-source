using System.Threading.Tasks;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Logs;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Fractions.Table.Logs;

public class Repository
{
	public static void AddLogs(ExtPlayer player, FractionLogsType type, string text)
	{
		AddLogs(player, type, text, null);
	}

	public static void AddLogs(ExtPlayer player, FractionLogsType type, string text, BalanceLogKind balKind)
	{
		AddLogs(player, type, text, BalanceLogText.ToCode(balKind));
	}

	public static void AddLogs(ExtPlayer player, FractionLogsType type, string text, string? balKind)
	{
		NeptuneEvo.Table.Logs.Repository.AddLogs(player, TableSideKind.Fraction, (sbyte)type, text, balKind);
	}

	public static Task AddLogsAsync(ExtPlayer player, FractionLogsType type, string text)
	{
		return AddLogsAsync(player, type, text, null);
	}

	public static Task AddLogsAsync(ExtPlayer player, FractionLogsType type, string text, BalanceLogKind balKind)
	{
		return AddLogsAsync(player, type, text, BalanceLogText.ToCode(balKind));
	}

	public static Task AddLogsAsync(ExtPlayer player, FractionLogsType type, string text, string? balKind)
	{
		return NeptuneEvo.Table.Logs.Repository.AddLogsAsync(player, TableSideKind.Fraction, (sbyte)type, text, balKind);
	}

	public static void AddOffLogs(int fractionId, string name, int uuid, FractionLogsType type, string text)
	{
		AddMemberLog(fractionId, name, uuid, 0, type, text);
	}

	public static void AddMemberLog(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text)
	{
		AddMemberLog(fractionId, name, uuid, rank, type, text, null);
	}

	public static void AddMemberLog(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text, BalanceLogKind balKind)
	{
		AddMemberLog(fractionId, name, uuid, rank, type, text, BalanceLogText.ToCode(balKind));
	}

	public static void AddMemberLog(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text, string? balKind)
	{
		NeptuneEvo.Table.Logs.Repository.AddMemberLog(TableSideKind.Fraction, fractionId, name, uuid, rank, (sbyte)type, text, balKind);
	}

	public static Task AddMemberLogAsync(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text)
	{
		return AddMemberLogAsync(fractionId, name, uuid, rank, type, text, null);
	}

	public static Task AddMemberLogAsync(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text, BalanceLogKind balKind)
	{
		return AddMemberLogAsync(fractionId, name, uuid, rank, type, text, BalanceLogText.ToCode(balKind));
	}

	public static Task AddMemberLogAsync(int fractionId, string name, int uuid, int rank, FractionLogsType type, string text, string? balKind)
	{
		return NeptuneEvo.Table.Logs.Repository.AddMemberLogAsync(TableSideKind.Fraction, fractionId, name, uuid, rank, (sbyte)type, text, balKind);
	}

	public static void GetLogs(ExtPlayer player, int uuid = -1, bool isStock = false, string text = "", int pageId = 0, bool recordProfile = false)
	{
		NeptuneEvo.Table.Logs.Repository.GetLogs(player, TableSideKind.Fraction, uuid, isStock, text, pageId, recordProfile);
	}
}
