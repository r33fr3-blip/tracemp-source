using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Logs;

public static class Repository
{
	public static void AddLogs(ExtPlayer player, TableSideKind side, sbyte type, string? text, string? balKind = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await AddLogsAsync(player, side, type, text, balKind);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AddLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Logs\\Repository.cs", 27) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	public static async Task AddLogsAsync(ExtPlayer player, TableSideKind side, sbyte type, string? text, string? balKind = null)
	{
		string? text2 = text;
		text = ((text2 != null && text2.Length > 2000) ? text.Substring(0, 2000) : (text ?? ""));
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				await using (ServerBD db = ServerDb.OpenMain())
				{
					await db.InsertAsync(new Fractionlogs
					{
						Fraction = (sbyte)fractionMemberData.Id,
						Name = fractionMemberData.Name,
						Uuid = fractionMemberData.UUID,
						Rank = (sbyte)fractionMemberData.Rank,
						Text = text,
						Type = type,
						BalKind = balKind,
						Time = DateTime.Now
					});
					return;
				}
			}
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		await using ServerBD dbOrg = ServerDb.OpenMain();
		await dbOrg.InsertAsync(new Orglogs
		{
			Organization = (short)organizationMemberData.Id,
			Name = organizationMemberData.Name,
			Uuid = organizationMemberData.UUID,
			Rank = (sbyte)organizationMemberData.Rank,
			Text = text,
			Type = type,
			BalKind = balKind,
			Time = DateTime.Now
		});
	}

	public static void AddMemberLog(TableSideKind side, int ownerId, string? name, int uuid, int rank, sbyte type, string? text, string? balKind = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await AddMemberLogAsync(side, ownerId, name, uuid, rank, type, text, balKind);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AddMemberLog", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Logs\\Repository.cs", 88) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	public static async Task AddMemberLogAsync(TableSideKind side, int ownerId, string? name, int uuid, int rank, sbyte type, string? text, string? balKind = null)
	{
		string? text2 = name;
		name = ((text2 != null && text2.Length > 50) ? name.Substring(0, 50) : (name ?? ""));
		string? text3 = text;
		text = ((text3 != null && text3.Length > 2000) ? text.Substring(0, 2000) : (text ?? ""));
		await using ServerBD db = ServerDb.OpenMain();
		if (side == TableSideKind.Fraction)
		{
			await db.InsertAsync(new Fractionlogs
			{
				Fraction = (sbyte)ownerId,
				Name = name,
				Uuid = uuid,
				Rank = (sbyte)Math.Clamp(rank, 0, 127),
				Text = text,
				Type = type,
				BalKind = balKind,
				Time = DateTime.Now
			});
		}
		else
		{
			await db.InsertAsync(new Orglogs
			{
				Organization = (short)ownerId,
				Name = name,
				Uuid = uuid,
				Rank = (sbyte)Math.Clamp(rank, 0, 127),
				Text = text,
				Type = type,
				BalKind = balKind,
				Time = DateTime.Now
			});
		}
	}

	public static void GetLogs(ExtPlayer player, TableSideKind side, int uuid = -1, bool isStock = false, string? text = "", int pageId = 0, bool recordProfile = false)
	{
		try
		{
			int ownerId;
			int memberUuid;
			bool flag;
			if (side == TableSideKind.Fraction)
			{
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData == null)
				{
					return;
				}
				ownerId = fractionMemberData.Id;
				memberUuid = fractionMemberData.UUID;
				flag = memberUuid == uuid || player.IsFractionAccess(RankToAccess.Logs);
			}
			else
			{
				OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
				if (organizationMemberData == null)
				{
					return;
				}
				ownerId = organizationMemberData.Id;
				memberUuid = organizationMemberData.UUID;
				flag = memberUuid == uuid || player.IsOrganizationAccess(RankToAccess.Logs);
			}
			if (memberUuid == uuid || flag)
			{
				int progressPlayerId = player.Value;
				int progressGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 3;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						List<(int, string, sbyte, int, string, DateTime, sbyte, string)> list;
						if (side == TableSideKind.Fraction)
						{
							var source = from v in db.Fractionlogs
								select new { v.Fraction, v.Uuid, v.Name, v.Rank, v.AutoId, v.Text, v.Time, v.Type, v.BalKind } into v
								where v.Fraction == (sbyte)ownerId
								select v;
							if (uuid > 0)
							{
								source = source.Where(v => v.Uuid == uuid);
							}
							if (isStock)
							{
								sbyte[] stocks = new sbyte[3] { 21, 2, 3 };
								sbyte takeMoneyType = 19;
								source = source.Where(v => stocks.Contains(v.Type) || (v.Type == takeMoneyType && (v.BalKind == "STOCK_IN" || v.BalKind == "STOCK_OUT")));
							}
							if (!string.IsNullOrEmpty(text))
							{
								string tl = text.ToLower();
								source = source.Where(v => (v.Text != null && v.Text.ToLower().Contains(tl)) || (v.Name != null && v.Name.ToLower().Contains(tl)) || v.Uuid.ToString().Contains(text));
							}
							list = (await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending(v => v.AutoId).Skip(pageId * NeptuneEvo.Table.Repository.MaxLogSkip).Take(NeptuneEvo.Table.Repository.MaxLogSkip))).Select(l => (Uuid: l.Uuid, l.Name ?? string.Empty, Rank: l.Rank, AutoId: l.AutoId, l.Text ?? string.Empty, Time: l.Time, Type: l.Type, l.BalKind ?? string.Empty)).ToList();
						}
						else
						{
							var source2 = from v in db.Orglogs
								select new { v.Organization, v.Uuid, v.Name, v.Rank, v.AutoId, v.Text, v.Time, v.Type, v.BalKind } into v
								where v.Organization == ownerId
								select v;
							if (uuid > 0)
							{
								source2 = source2.Where(v => v.Uuid == uuid);
							}
							if (isStock)
							{
								sbyte[] stocks2 = new sbyte[3] { 12, 2, 3 };
								sbyte takeMoneyType2 = 10;
								source2 = source2.Where(v => stocks2.Contains(v.Type) || (v.Type == takeMoneyType2 && (v.BalKind == "STOCK_IN" || v.BalKind == "STOCK_OUT")));
							}
							if (!string.IsNullOrEmpty(text))
							{
								string tl2 = text.ToLower();
								source2 = source2.Where(v => (v.Text != null && v.Text.ToLower().Contains(tl2)) || (v.Name != null && v.Name.ToLower().Contains(tl2)) || v.Uuid.ToString().Contains(text));
							}
							list = (await LinqToDBAsyncCompatibility.ToListAsync(source2.OrderByDescending(v => v.AutoId).Skip(pageId * NeptuneEvo.Table.Repository.MaxLogSkip).Take(NeptuneEvo.Table.Repository.MaxLogSkip))).Select(l => (Uuid: l.Uuid, l.Name ?? string.Empty, Rank: l.Rank, AutoId: l.AutoId, l.Text ?? string.Empty, Time: l.Time, Type: l.Type, l.BalKind ?? string.Empty)).ToList();
						}
						List<ClientTableLogPayload> list2 = new List<ClientTableLogPayload>();
						foreach (var item in list)
						{
							list2.Add(new ClientTableLogPayload
							{
								text = item.Item5,
								time = item.Item6,
								uuid = item.Item1,
								name = item.Item2,
								rank = item.Item3
							});
						}
						string text2 = JsonConvert.SerializeObject(new ClientTableLogsEnvelopePayload
						{
							text = (text ?? ""),
							pageId = pageId,
							rows = list2
						});
						Trigger.ClientEvent(player, TableSideEvents.Logs(side), text2);
						if (recordProfile && side == TableSideKind.Fraction && uuid == memberUuid && !isStock && pageId == 0 && string.IsNullOrEmpty(text))
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Trigger.TryResolvePlayer(progressPlayerId, progressGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == memberUuid && player2.GetFractionId() == ownerId)
								{
									NeptuneEvo.Fractions.Progress.Repository.Record(player2, "open_profile", 1, "profile");
								}
							}, ct, "GetLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Logs\\Repository.cs", 305).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Logs\\Repository.cs", 172) != TaskQueueAdmitResult.Accepted)
				{
					Main.Log.Write("Repository admit rejected");
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
