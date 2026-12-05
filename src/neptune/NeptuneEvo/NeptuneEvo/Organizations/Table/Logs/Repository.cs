using System.Threading.Tasks;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Logs;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Organizations.Table.Logs;

public class Repository
{
	public static void AddLogs(ExtPlayer player, OrganizationLogsType type, string text)
	{
		AddLogs(player, type, text, null);
	}

	public static void AddLogs(ExtPlayer player, OrganizationLogsType type, string text, BalanceLogKind balKind)
	{
		AddLogs(player, type, text, BalanceLogText.ToCode(balKind));
	}

	public static void AddLogs(ExtPlayer player, OrganizationLogsType type, string text, string? balKind)
	{
		NeptuneEvo.Table.Logs.Repository.AddLogs(player, TableSideKind.Organization, (sbyte)type, text, balKind);
	}

	public static Task AddLogsAsync(ExtPlayer player, OrganizationLogsType type, string text)
	{
		return AddLogsAsync(player, type, text, null);
	}

	public static Task AddLogsAsync(ExtPlayer player, OrganizationLogsType type, string text, BalanceLogKind balKind)
	{
		return AddLogsAsync(player, type, text, BalanceLogText.ToCode(balKind));
	}

	public static Task AddLogsAsync(ExtPlayer player, OrganizationLogsType type, string text, string? balKind)
	{
		return NeptuneEvo.Table.Logs.Repository.AddLogsAsync(player, TableSideKind.Organization, (sbyte)type, text, balKind);
	}

	public static void AddMemberLog(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text)
	{
		AddMemberLog(organizationId, name, uuid, rank, type, text, null);
	}

	public static void AddMemberLog(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text, BalanceLogKind balKind)
	{
		AddMemberLog(organizationId, name, uuid, rank, type, text, BalanceLogText.ToCode(balKind));
	}

	public static void AddMemberLog(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text, string? balKind)
	{
		NeptuneEvo.Table.Logs.Repository.AddMemberLog(TableSideKind.Organization, organizationId, name, uuid, rank, (sbyte)type, text, balKind);
	}

	public static Task AddMemberLogAsync(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text)
	{
		return AddMemberLogAsync(organizationId, name, uuid, rank, type, text, null);
	}

	public static Task AddMemberLogAsync(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text, BalanceLogKind balKind)
	{
		return AddMemberLogAsync(organizationId, name, uuid, rank, type, text, BalanceLogText.ToCode(balKind));
	}

	public static Task AddMemberLogAsync(int organizationId, string name, int uuid, int rank, OrganizationLogsType type, string text, string? balKind)
	{
		return NeptuneEvo.Table.Logs.Repository.AddMemberLogAsync(TableSideKind.Organization, organizationId, name, uuid, rank, (sbyte)type, text, balKind);
	}

	public static void GetLogs(ExtPlayer player, int uuid = -1, bool isStock = false, string text = "", int pageId = 0)
	{
		NeptuneEvo.Table.Logs.Repository.GetLogs(player, TableSideKind.Organization, uuid, isStock, text, pageId);
	}
}
