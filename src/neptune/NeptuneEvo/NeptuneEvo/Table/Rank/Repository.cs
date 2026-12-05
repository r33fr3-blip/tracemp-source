using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Fractions.Table.Vehicle;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.Organizations.Table.Settings;
using NeptuneEvo.Organizations.Table.Vehicle;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Player;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Rank;

public static class Repository
{
	public static void RankAccessLoad(ExtPlayer player, TableSideKind side, int id)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_RankAccessLoad(player, id);
		}
		else
		{
			Organization_RankAccessLoad(player, id);
		}
	}

	public static void UpdateRankAccess(ExtPlayer player, TableSideKind side, int id, string json)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_UpdateRankAccess(player, id, json);
		}
		else
		{
			Organization_UpdateRankAccess(player, id, json);
		}
	}

	public static void CreateRank(ExtPlayer player, TableSideKind side, string name)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_CreateRank(player, name);
		}
		else
		{
			Organization_CreateRank(player, name);
		}
	}

	public static void RemoveRank(ExtPlayer player, TableSideKind side, int id)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_RemoveRank(player, id);
		}
		else
		{
			Organization_RemoveRank(player, id);
		}
	}

	public static void SwapRanks(ExtPlayer player, TableSideKind side, int fromId, int toId)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_SwapRanks(player, fromId, toId);
		}
		else
		{
			Organization_SwapRanks(player, fromId, toId);
		}
	}

	public static void UpdateRankName(ExtPlayer player, TableSideKind side, int id, string name)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_UpdateRankName(player, id, name);
		}
		else
		{
			Organization_UpdateRankName(player, id, name);
		}
	}

	public static void DeletePlayer(ExtPlayer player, TableSideKind side, int uuid, string reason, bool addBlacklist)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_DeletePlayer(player, uuid, reason, addBlacklist);
		}
		else
		{
			Organization_DeletePlayer(player, uuid, reason, addBlacklist);
		}
	}

	public static void UpdatePlayerRank(ExtPlayer player, TableSideKind side, int uuid, int rank, string actionType, string reason)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_UpdatePlayerRank(player, uuid, rank, actionType, reason);
		}
		else
		{
			Organization_UpdatePlayerRank(player, uuid, rank, actionType, reason);
		}
	}

	public static void UpdateMemberRankAccess(ExtPlayer player, TableSideKind side, int uuid, string json)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_UpdateMemberRankAccess(player, uuid, json);
		}
		else
		{
			Organization_UpdateMemberRankAccess(player, uuid, json);
		}
	}

	public static void DefaultRanks(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_DefaultRanks(player);
		}
		else
		{
			Organization_DefaultRanks(player);
		}
	}

	public static void SetLeader(ExtPlayer player, int uuid)
	{
		Organization_SetLeader(player, uuid);
	}

	public static bool OrgRanksNeedCompact(Dictionary<int, RankData>? ranks)
	{
		if (ranks == null || ranks.Count == 0)
		{
			return false;
		}
		int num = 1;
		foreach (int item in ranks.Keys.OrderBy((int k) => k))
		{
			if (item != num)
			{
				return true;
			}
			num++;
		}
		return false;
	}

	public static void CompactOrganizationRanks(OrganizationData organizationData)
	{
		CompactOrgRankKeys(organizationData);
	}

	private static void Fraction_RankAccessLoad(ExtPlayer player, int id)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
				if (fractionData != null && fractionData.IsLeader(fractionMemberData.Rank) && fractionData.Ranks.ContainsKey(id))
				{
					List<int> access = NeptuneEvo.Table.Repository.GetAccess(fractionData.Ranks[id].Access);
					ClientEvents.client_frac_main_rankAccessInit(player, JsonConvert.SerializeObject(access));
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !fractionData.IsLeader(fractionMemberData.Rank) || !fractionData.Ranks.ContainsKey(id))
			{
				return;
			}
			List<RankToAccess> access = fractionData.Ranks[id].Access;
			Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
			bool flag = false;
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<int, int> item in dictionary)
			{
				RankToAccess key = (RankToAccess)item.Key;
				AccessType value = (AccessType)item.Value;
				if (value == AccessType.Add && !access.Contains(key))
				{
					access.Add(key);
					flag = true;
				}
				else if (value == AccessType.Remove && access.Contains(key))
				{
					access.Remove(key);
					flag = true;
				}
			}
			if (flag)
			{
				fractionData.SaveRank(id);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_CreateRank(ExtPlayer player, string name)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return;
			}
			if (fractionData.Ranks.Count >= NeptuneEvo.Table.Repository.MaxRankCount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRanksAmount), 4500);
				return;
			}
			name = Main.BlockSymbols(Main.RainbowExploit((name ?? string.Empty).Trim()));
			if (name.Length > 25)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRankNameLenght), 4500);
				return;
			}
			string testmsg = name.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, name), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				return;
			}
			if (fractionData.Ranks.Values.Any((RankData p) => p.Name.ToLower() == name.ToLower()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ExistNameRank), 4500);
				return;
			}
			int leaderId = fractionData.LeaderRank();
			if (!fractionData.Ranks.TryGetValue(leaderId, out RankData leaderData))
			{
				return;
			}
			int newLeaderId = leaderId + 1;
			fractionData.Ranks[newLeaderId] = leaderData;
			fractionData.Ranks[leaderId] = new RankData
			{
				Name = name,
				Salary = 0,
				Access = new List<RankToAccess>()
			};
			NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(fractionData.Id, out List<FractionMemberData> value);
			if (value != null)
			{
				foreach (FractionMemberData item in value.Where((FractionMemberData m) => m.Rank == leaderId).ToList())
				{
					NeptuneEvo.Fractions.Player.Repository.SetRank(fractionData.Id, item.UUID, newLeaderId, isSave: false);
				}
			}
			int fracId = fractionData.Id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.InsertAsync(new Fractionranks
					{
						Fraction = fracId,
						Rank = newLeaderId,
						Payday = leaderData.Salary,
						Name = leaderData.Name,
						Clothesm = "[]",
						Clothesf = "[]",
						Access = JsonConvert.SerializeObject(leaderData.Access)
					});
					await db.Fractionranks.Where((Fractionranks v) => v.Fraction == fracId && v.Rank == leaderId).Set((Fractionranks v) => v.Name, name).Set((Fractionranks v) => v.Payday, 0)
						.Set((Fractionranks v) => v.Access, "[]")
						.UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_CreateRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 293) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Repository admit rejected");
			}
			Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, null, fractionData.Id);
			ClientEvents.client_frac_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_RemoveRank(ExtPlayer player, int id)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
			}
			else
			{
				if (!fractionData.Ranks.ContainsKey(id))
				{
					return;
				}
				int leaderId = fractionData.LeaderRank();
				if (id == leaderId)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг лидера нельзя удалить", 3000);
					return;
				}
				if (fractionData.Ranks.Count <= 2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя удалить последний ранг", 3000);
					return;
				}
				fractionData.Ranks.Remove(id);
				int num = fractionData.Ranks.Keys.Where((int k) => k != leaderId).DefaultIfEmpty(leaderId).Min();
				NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(fractionData.Id, out List<FractionMemberData> value);
				if (value != null)
				{
					foreach (FractionMemberData item in value.Where((FractionMemberData m) => m.Rank == id).ToList())
					{
						NeptuneEvo.Fractions.Player.Repository.SetRank(fractionData.Id, item.UUID, num, isSave: false);
					}
				}
				foreach (FractionVehicleData value2 in fractionData.Vehicles.Values)
				{
					if (value2.rank == id)
					{
						value2.rank = num;
					}
				}
				int fracId = fractionData.Id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Fractionranks.Where((Fractionranks v) => v.Fraction == fracId && v.Rank == id).DeleteAsync();
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_RemoveRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 386) != TaskQueueAdmitResult.Accepted)
				{
					Main.Log.Write("Repository admit rejected");
				}
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, null, fractionData.Id);
				ClientEvents.client_frac_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
			}
			else if (fromId != toId && fractionData.Ranks.ContainsKey(fromId) && fractionData.Ranks.ContainsKey(toId))
			{
				int num = fractionData.LeaderRank();
				if (fromId == num || toId == num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг лидера нельзя перемещать", 3000);
					return;
				}
				RankData value = fractionData.Ranks[fromId];
				fractionData.Ranks[fromId] = fractionData.Ranks[toId];
				fractionData.Ranks[toId] = value;
				fractionData.SaveRank(fromId);
				fractionData.SaveRank(toId);
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, null, fractionData.Id);
				ClientEvents.client_frac_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_UpdateRankName(ExtPlayer player, int id, string name)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
				return;
			}
			if (!fractionData.Ranks.ContainsKey(id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return;
			}
			name = Main.BlockSymbols(Main.RainbowExploit((name ?? string.Empty).Trim()));
			if (string.IsNullOrWhiteSpace(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите название ранга.", 3000);
				return;
			}
			if (name.Length > 25)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRankNameLenght), 4500);
				return;
			}
			string testmsg = name.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, name), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
			}
			else if (fractionData.Ranks.Any((KeyValuePair<int, RankData> p) => p.Key != id && p.Value.Name.ToLower() == name.ToLower()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ExistNameRank), 4500);
			}
			else
			{
				fractionData.Ranks[id].Name = name;
				fractionData.SaveRank();
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, null, fractionData.Id);
				ClientEvents.client_frac_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.UnInvite))
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			int id = fractionMemberData.Id;
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			FractionMemberData fractionMemberData2 = ((playerByUUID != null) ? playerByUUID.GetFractionMemberData() : NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, id));
			if (fractionMemberData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока не найдено в Вашей семье", 3000);
				return;
			}
			if (fractionMemberData2.Rank >= fractionMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUvolit), 3000);
				return;
			}
			NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(id, uuid);
			if (playerByUUID != null)
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(id);
				if (fractionData != null)
				{
					Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из фракций " + fractionData.Name, 3000);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выгнали из фракций " + playerByUUID.Name, 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TiUvolil, fractionMemberData2.Name), 3000);
			}
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.UnInvite, $"Выгнал {fractionMemberData2.Name} ({fractionMemberData2.UUID}): {reason}");
			if (addBlacklist && player.IsFractionAccess(RankToAccess.BlacklistManage, notify: false))
			{
				NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.Add(id, fractionMemberData2.Name, fractionMemberData2.UUID.ToString(), reason, player.Name, player.GetUUID().ToString());
			}
			NeptuneEvo.Table.Player.Repository.GetMembers(player, TableSideKind.Fraction);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (!string.IsNullOrEmpty(actionType) && (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				int id = fractionMemberData.Id;
				string arg = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, id)?.Name ?? uuid.ToString();
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				if (playerByUUID != null)
				{
					FractionCommands.SetFracRank(player, playerByUUID, rank);
				}
				else
				{
					FractionCommands.SetFracRankOffline(player, uuid, rank);
				}
				if (!string.IsNullOrWhiteSpace(reason))
				{
					NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.SetRank, $"Комментарий при смене ранга {arg} ({uuid}): {reason}");
				}
				NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Fraction, id, uuid);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !fractionData.IsLeader(fractionMemberData.Rank))
			{
				return;
			}
			int id = fractionData.Id;
			FractionMemberData fractionMemberData2 = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, fractionData.Id);
			if (fractionMemberData2 == null)
			{
				return;
			}
			List<RankToAccess> access = fractionMemberData2.Access;
			List<RankToAccess> list = fractionMemberData2.Lock;
			Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
			bool flag = false;
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<int, int> item in dictionary)
			{
				RankToAccess key = (RankToAccess)item.Key;
				switch ((AccessType)item.Value)
				{
				case AccessType.Skip:
					if (access.Contains(key))
					{
						access.Remove(key);
						flag = true;
					}
					if (list.Contains(key))
					{
						list.Remove(key);
						flag = true;
					}
					break;
				case AccessType.Add:
					if (!access.Contains(key))
					{
						access.Add(key);
						flag = true;
					}
					if (list.Contains(key))
					{
						list.Remove(key);
						flag = true;
					}
					break;
				case AccessType.Remove:
					if (access.Contains(key))
					{
						access.Remove(key);
						flag = true;
					}
					if (!list.Contains(key))
					{
						list.Add(key);
						flag = true;
					}
					break;
				}
			}
			if (flag)
			{
				NeptuneEvo.Fractions.Player.Repository.UpdateAccess(id, uuid, access, list);
				NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Fraction, id, uuid);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_DefaultRanks(ExtPlayer player)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !fractionData.IsLeader(fractionMemberData.Rank))
			{
				return;
			}
			bool flag = false;
			foreach (KeyValuePair<int, RankData> rank in fractionData.Ranks)
			{
				if (rank.Value != null && fractionData.RanksDefaultAccess.TryGetValue(rank.Key, out List<RankToAccess> value) && value != null)
				{
					rank.Value.Access = value.ToList();
					flag = true;
				}
			}
			if (flag)
			{
				fractionData.SaveRank();
			}
			NeptuneEvo.Fractions.Table.Vehicle.Repository.DefaultRanks(player, notify: false);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucResetDefaultRanks), 3000);
			Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, null, fractionData.Id);
			ClientEvents.client_frac_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_RankAccessLoad(ExtPlayer player, int id)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.Ranks.ContainsKey(id))
			{
				List<int> access = NeptuneEvo.Table.Repository.GetAccess((organizationData.Ranks[id].Access ?? new List<RankToAccess>()).Where((RankToAccess a) => a != RankToAccess.CreateDepartment && a != RankToAccess.UpdateDepartment && a != RankToAccess.DeleteDepartment && a != RankToAccess.InviteDepartment && a != RankToAccess.ClothesEdit).ToList());
				ClientEvents.client_org_main_rankAccessInit(player, JsonConvert.SerializeObject(access));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_UpdateRankAccess(ExtPlayer player, int id, string json)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.Ranks.ContainsKey(id))
			{
				return;
			}
			List<RankToAccess> access = organizationData.Ranks[id].Access;
			Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
			bool flag = false;
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<int, int> item in dictionary)
			{
				RankToAccess key = (RankToAccess)item.Key;
				if (key != RankToAccess.CreateDepartment && key != RankToAccess.UpdateDepartment && key != RankToAccess.DeleteDepartment && key != RankToAccess.InviteDepartment && key != RankToAccess.ClothesEdit)
				{
					AccessType value = (AccessType)item.Value;
					if (value == AccessType.Add && !access.Contains(key))
					{
						access.Add(key);
						flag = true;
					}
					else if (value == AccessType.Remove && access.Contains(key))
					{
						access.Remove(key);
						flag = true;
					}
				}
			}
			if (flag)
			{
				organizationData.SaveRank();
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static int MapOrgRankId(int rank, Dictionary<int, int> oldToNew, int fallback)
	{
		if (rank <= 0)
		{
			return rank;
		}
		if (!oldToNew.TryGetValue(rank, out var value))
		{
			return fallback;
		}
		return value;
	}

	private static void RemapCraftMatrixRanks(CraftAccessMatrixData? matrix, Dictionary<int, int> oldToNew, int fallback)
	{
		if (matrix?.Items == null)
		{
			return;
		}
		foreach (CraftItemAccessRule value in matrix.Items.Values)
		{
			if (value != null)
			{
				value.MinRank = MapOrgRankId(value.MinRank, oldToNew, fallback);
			}
		}
	}

	private static void ResetCraftItemMinRanks(CraftAccessMatrixData? matrix)
	{
		if (matrix?.Items == null)
		{
			return;
		}
		foreach (CraftItemAccessRule value in matrix.Items.Values)
		{
			if (value != null)
			{
				value.MinRank = 1;
			}
		}
	}

	private static void ShiftLeaderThresholds(OrganizationData organizationData, int oldMax, int newMax)
	{
		if (oldMax <= 0 || oldMax == newMax)
		{
			return;
		}
		if (organizationData.Vehicles != null)
		{
			foreach (string item in organizationData.Vehicles.Keys.ToList())
			{
				if (!organizationData.Vehicles.ContainsKey(item) || organizationData.Vehicles[item].rank != oldMax)
				{
					continue;
				}
				if (NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Organization, item))
				{
					VehicleLocalData vehicleLocalData = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, item)?.GetVehicleLocalData();
					if (vehicleLocalData != null)
					{
						vehicleLocalData.MinRank = newMax;
					}
				}
				organizationData.Vehicles[item].rank = newMax;
			}
		}
		if (organizationData.WarehouseMinRank == oldMax)
		{
			organizationData.WarehouseMinRank = newMax;
		}
		if (organizationData.GarageMinRank == oldMax)
		{
			organizationData.GarageMinRank = newMax;
		}
		if (organizationData.CraftAccessMatrix?.Items != null)
		{
			foreach (CraftItemAccessRule value in organizationData.CraftAccessMatrix.Items.Values)
			{
				if (value != null && value.MinRank == oldMax)
				{
					value.MinRank = newMax;
				}
			}
		}
		if (organizationData.GunStockAccessMatrix?.Items == null)
		{
			return;
		}
		foreach (CraftItemAccessRule value2 in organizationData.GunStockAccessMatrix.Items.Values)
		{
			if (value2 != null && value2.MinRank == oldMax)
			{
				value2.MinRank = newMax;
			}
		}
	}

	private static void CompactOrgRankKeys(OrganizationData organizationData)
	{
		if (organizationData?.Ranks == null || organizationData.Ranks.Count == 0)
		{
			return;
		}
		List<KeyValuePair<int, RankData>> list = organizationData.Ranks.OrderBy((KeyValuePair<int, RankData> p) => p.Key).ToList();
		Dictionary<int, int> dictionary = new Dictionary<int, int>(list.Count);
		Dictionary<int, RankData> dictionary2 = new Dictionary<int, RankData>(list.Count);
		for (int num = 0; num < list.Count; num++)
		{
			int num2 = num + 1;
			dictionary[list[num].Key] = num2;
			dictionary2[num2] = list[num].Value;
		}
		organizationData.Ranks = dictionary2;
		int num3 = dictionary2.Keys.Min();
		int newRank = dictionary2.Keys.Max();
		int orgId = organizationData.Id;
		if (organizationData.Vehicles != null)
		{
			foreach (string item in organizationData.Vehicles.Keys.ToList())
			{
				if (!organizationData.Vehicles.ContainsKey(item))
				{
					continue;
				}
				int num4 = MapOrgRankId(organizationData.Vehicles[item].rank, dictionary, num3);
				if (organizationData.Vehicles[item].rank == num4)
				{
					continue;
				}
				if (NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Organization, item))
				{
					VehicleLocalData vehicleLocalData = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Organization, item)?.GetVehicleLocalData();
					if (vehicleLocalData != null)
					{
						vehicleLocalData.MinRank = num4;
					}
				}
				organizationData.Vehicles[item].rank = num4;
			}
		}
		organizationData.WarehouseMinRank = MapOrgRankId(organizationData.WarehouseMinRank, dictionary, num3);
		organizationData.GarageMinRank = MapOrgRankId(organizationData.GarageMinRank, dictionary, num3);
		RemapCraftMatrixRanks(organizationData.CraftAccessMatrix, dictionary, num3);
		RemapCraftMatrixRanks(organizationData.GunStockAccessMatrix, dictionary, num3);
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
		if (NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(orgId))
		{
			foreach (OrganizationMemberData item2 in NeptuneEvo.Organizations.Manager.AllMembers[orgId].ToList())
			{
				if (item2.UUID != organizationData.OwnerUUID)
				{
					int num5 = (dictionary.TryGetValue(item2.Rank, out var value) ? value : num3);
					if (num5 != item2.Rank)
					{
						NeptuneEvo.Organizations.Player.Repository.SetRank(orgId, item2.UUID, num5);
					}
				}
			}
		}
		NeptuneEvo.Organizations.Player.Repository.SetRank(orgId, organizationData.OwnerUUID, newRank);
		organizationData.SaveCraftAccessMatrix();
		organizationData.SaveGunStockAccessMatrix();
		Dictionary<string, OrganizationVehicleData> vehicles = organizationData.Vehicles;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == orgId).Set((global::Database.Organizations v) => v.Ranks, JsonConvert.SerializeObject(organizationData.Ranks)).Set((global::Database.Organizations v) => v.WarehouseMinRank, organizationData.WarehouseMinRank)
					.Set((global::Database.Organizations v) => v.GarageMinRank, organizationData.GarageMinRank)
					.UpdateAsync();
				if (vehicles != null)
				{
					foreach (KeyValuePair<string, OrganizationVehicleData> kv in vehicles)
					{
						await db.Orgvehicles.Where((Orgvehicles v) => v.Organization == orgId && v.Number == kv.Key).Set((Orgvehicles v) => v.Rank, kv.Value.rank).UpdateAsync();
					}
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CompactOrgRankKeys", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 995) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	private static void Organization_CreateRank(ExtPlayer player, string name)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (organizationData.Ranks.Count >= NeptuneEvo.Table.Repository.MaxRankCount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRanksAmount), 4500);
				return;
			}
			name = Main.BlockSymbols(Main.RainbowExploit(name));
			if (string.IsNullOrWhiteSpace(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите название ранга.", 3000);
				return;
			}
			if (name.Length > 25)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRankNameLenght), 4500);
				return;
			}
			string testmsg = name.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, name), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				return;
			}
			if (organizationData.Ranks.Values.Any((RankData p) => p.Name.ToLower() == name.ToLower()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ExistNameRank), 4500);
				return;
			}
			int id = organizationData.Id;
			RankData value = new RankData
			{
				Name = name,
				Salary = 0,
				Access = new List<RankToAccess>()
			};
			if (organizationData.Ranks.Count == 0)
			{
				organizationData.Ranks[1] = value;
			}
			else
			{
				int num = organizationData.Ranks.Keys.Max();
				int num2 = num + 1;
				organizationData.Ranks[num2] = organizationData.Ranks[num];
				organizationData.Ranks[num] = value;
				NeptuneEvo.Organizations.Manager.EnsureOrgMembers(id);
				if (NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(id))
				{
					foreach (OrganizationMemberData item in NeptuneEvo.Organizations.Manager.AllMembers[id].ToList())
					{
						if (item.UUID == organizationData.OwnerUUID && item.Rank == num)
						{
							NeptuneEvo.Organizations.Player.Repository.SetRank(id, item.UUID, num2, isSave: false);
						}
					}
				}
				ShiftLeaderThresholds(organizationData, num, num2);
			}
			CompactOrgRankKeys(organizationData);
			Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks);
			ClientEvents.client_org_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_RemoveRank(ExtPlayer player, int id)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null && organizationData.IsLeader(player.GetUUID()) && organizationData.Ranks.ContainsKey(id))
			{
				if (id == organizationData.Ranks.Keys.Max())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг лидера нельзя удалить", 4500);
					return;
				}
				organizationData.Ranks.Remove(id);
				CompactOrgRankKeys(organizationData);
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks);
				ClientEvents.client_org_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_SwapRanks(ExtPlayer player, int fromId, int toId)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
			}
			else if (fromId != toId && organizationData.Ranks.ContainsKey(fromId) && organizationData.Ranks.ContainsKey(toId))
			{
				int num = organizationData.Ranks.Keys.DefaultIfEmpty(0).Max();
				if (fromId == num || toId == num)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг лидера нельзя перемещать", 3000);
					return;
				}
				RankData value = organizationData.Ranks[fromId];
				organizationData.Ranks[fromId] = organizationData.Ranks[toId];
				organizationData.Ranks[toId] = value;
				organizationData.SaveRank();
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks);
				ClientEvents.client_org_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_UpdateRankName(ExtPlayer player, int id, string name)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StoreLeaderOnly), 4500);
				return;
			}
			if (!organizationData.Ranks.ContainsKey(id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ранг не найден", 3000);
				return;
			}
			name = Main.RainbowExploit((name ?? string.Empty).Trim());
			if (string.IsNullOrWhiteSpace(name))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите название ранга.", 3000);
				return;
			}
			if (name.Length > 25)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxRankNameLenght), 4500);
				return;
			}
			string testmsg = name.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, name), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
			}
			else if (organizationData.Ranks.Any((KeyValuePair<int, RankData> p) => p.Key != id && p.Value.Name.ToLower() == name.ToLower()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ExistNameRank), 4500);
			}
			else
			{
				organizationData.Ranks[id].Name = name;
				organizationData.SaveRank();
				Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks);
				ClientEvents.client_org_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_DeletePlayer(ExtPlayer player, int uuid, string reason, bool addBlacklist)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.UnInvite))
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			int id = organizationMemberData.Id;
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			OrganizationMemberData organizationMemberData2 = ((playerByUUID != null) ? playerByUUID.GetOrganizationMemberData() : NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, id));
			if (organizationMemberData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрока не найдено в Вашей семье", 3000);
			}
			else
			{
				if (uuid == player.GetUUID())
				{
					return;
				}
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(id);
				if (organizationData == null)
				{
					return;
				}
				if (!organizationData.IsLeader(player.GetUUID()) && organizationMemberData2.Rank >= organizationMemberData.Rank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantUvolit), 3000);
					return;
				}
				if (!NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(id, uuid))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					return;
				}
				if (playerByUUID != null)
				{
					if (organizationData != null)
					{
						Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из семьи " + organizationData.Name, 3000);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы выгнали из семьи " + playerByUUID.Name, 3000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TiUvolil, organizationMemberData2.Name), 3000);
				}
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.UnInvite, $"Выгнал {organizationMemberData2.Name} ({organizationMemberData2.UUID}): {reason}");
				if (addBlacklist && player.IsOrganizationAccess(RankToAccess.BlacklistManage, notify: false))
				{
					NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.Add(id, organizationMemberData2.Name, organizationMemberData2.UUID.ToString(), reason, player.Name, player.GetUUID().ToString());
				}
				NeptuneEvo.Table.Player.Repository.GetMembers(player, TableSideKind.Organization);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_UpdatePlayerRank(ExtPlayer player, int uuid, int rank, string actionType, string reason)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.SetRank))
			{
				return;
			}
			if (!string.IsNullOrEmpty(actionType) && (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				int id = organizationMemberData.Id;
				string arg = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, id)?.Name ?? uuid.ToString();
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				if (playerByUUID != null)
				{
					NeptuneEvo.Organizations.Manager.SetFracRank(player, playerByUUID, rank);
				}
				else
				{
					NeptuneEvo.Organizations.Manager.SetFracRankOffline(player, uuid, rank);
				}
				if (!string.IsNullOrWhiteSpace(reason))
				{
					NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.SetRank, $"Комментарий при смене ранга {arg} ({uuid}): {reason}");
				}
				NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Organization, id, uuid);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_UpdateMemberRankAccess(ExtPlayer player, int uuid, string json)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.IsLeader(player.GetUUID()))
			{
				return;
			}
			int id = organizationData.Id;
			OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, organizationData.Id);
			if (organizationMemberData == null)
			{
				return;
			}
			List<RankToAccess> access = organizationMemberData.Access;
			List<RankToAccess> list = organizationMemberData.Lock;
			Dictionary<int, int> dictionary = JsonConvert.DeserializeObject<Dictionary<int, int>>(json);
			bool flag = false;
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<int, int> item in dictionary)
			{
				RankToAccess key = (RankToAccess)item.Key;
				if (key == RankToAccess.CreateDepartment || key == RankToAccess.UpdateDepartment || key == RankToAccess.DeleteDepartment || key == RankToAccess.InviteDepartment || key == RankToAccess.ClothesEdit)
				{
					continue;
				}
				switch ((AccessType)item.Value)
				{
				case AccessType.Skip:
					if (access.Contains(key))
					{
						access.Remove(key);
						flag = true;
					}
					if (list.Contains(key))
					{
						list.Remove(key);
						flag = true;
					}
					break;
				case AccessType.Add:
					if (!access.Contains(key))
					{
						access.Add(key);
						flag = true;
					}
					if (list.Contains(key))
					{
						list.Remove(key);
						flag = true;
					}
					break;
				case AccessType.Remove:
					if (access.Contains(key))
					{
						access.Remove(key);
						flag = true;
					}
					if (!list.Contains(key))
					{
						list.Add(key);
						flag = true;
					}
					break;
				}
			}
			if (flag)
			{
				NeptuneEvo.Organizations.Player.Repository.UpdateAccess(id, uuid, access, list);
				NeptuneEvo.Table.Player.Repository.UpdateMember(player, TableSideKind.Organization, id, uuid);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_DefaultRanks(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			int orgId = organizationData.Id;
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				return;
			}
			Dictionary<int, RankData> dictionary = NeptuneEvo.Utils.Repository.Clone(NeptuneEvo.Organizations.Manager.OrganizationDefaultRanks);
			if (dictionary == null || dictionary.Count == 0)
			{
				return;
			}
			if (organizationData.Stock)
			{
				foreach (RankData value in dictionary.Values)
				{
					if (value?.Access != null)
					{
						if (!value.Access.Contains(RankToAccess.OpenStock))
						{
							value.Access.Add(RankToAccess.OpenStock);
						}
						if (!value.Access.Contains(RankToAccess.OpenCraft))
						{
							value.Access.Add(RankToAccess.OpenCraft);
						}
					}
				}
			}
			if (organizationData.CrimeOptions)
			{
				RankToAccess[] array = new RankToAccess[6]
				{
					RankToAccess.OrgCrime,
					RankToAccess.InCar,
					RankToAccess.Pull,
					RankToAccess.Cuff,
					RankToAccess.FamilyZone,
					RankToAccess.IsWar
				};
				foreach (RankData value2 in dictionary.Values)
				{
					if (value2?.Access == null)
					{
						continue;
					}
					RankToAccess[] array2 = array;
					foreach (RankToAccess item in array2)
					{
						if (!value2.Access.Contains(item))
						{
							value2.Access.Add(item);
						}
					}
				}
			}
			organizationData.Ranks = dictionary;
			organizationData.WarehouseMinRank = 0;
			organizationData.GarageMinRank = 0;
			ResetCraftItemMinRanks(organizationData.CraftAccessMatrix);
			ResetCraftItemMinRanks(organizationData.GunStockAccessMatrix);
			NeptuneEvo.Organizations.Table.Vehicle.Repository.DefaultRanks(player, notify: false);
			int newRank = organizationData.Ranks.Keys.Min();
			int newRank2 = organizationData.Ranks.Keys.Max();
			NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
			if (NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(orgId))
			{
				foreach (OrganizationMemberData item2 in NeptuneEvo.Organizations.Manager.AllMembers[orgId].ToList())
				{
					if (item2.UUID == organizationData.OwnerUUID)
					{
						NeptuneEvo.Organizations.Player.Repository.SetRank(orgId, item2.UUID, newRank2);
					}
					else
					{
						NeptuneEvo.Organizations.Player.Repository.SetRank(orgId, item2.UUID, newRank);
					}
				}
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucResetDefaultRanks), 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Organizations.Where((global::Database.Organizations v) => v.Organization == orgId).Set((global::Database.Organizations v) => v.Ranks, JsonConvert.SerializeObject(organizationData.Ranks)).Set((global::Database.Organizations v) => v.WarehouseMinRank, organizationData.WarehouseMinRank)
						.Set((global::Database.Organizations v) => v.GarageMinRank, organizationData.GarageMinRank)
						.Set((global::Database.Organizations v) => v.CraftAccess, CraftAccessPersistence.SerializeMatrix(organizationData.CraftAccessMatrix))
						.Set((global::Database.Organizations v) => v.GunStockAccess, CraftAccessPersistence.SerializeMatrix(organizationData.GunStockAccessMatrix))
						.UpdateAsync();
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_DefaultRanks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 1552) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Repository admit rejected");
			}
			Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks);
			ClientEvents.client_org_main_setRanks(player, JsonConvert.SerializeObject(ranksData));
			AccessPartialRepository.LoadGarageId(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_SetLeader(ExtPlayer player, int uuid)
	{
		try
		{
			if (player.GetAccountData() == null)
			{
				return;
			}
			OrganizationMemberData memberOrganizationData = player.GetOrganizationMemberData();
			if (memberOrganizationData == null)
			{
				return;
			}
			OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(memberOrganizationData.Id);
			if (organizationData == null)
			{
				return;
			}
			int id = organizationData.Id;
			if (organizationData.IsLeader(player.GetUUID()) && NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, id) != null)
			{
				int price = Main.PricesSettings.UpdateOrganizationLeader;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -price, "Смена лидера").ConfigureAwait(continueOnCapturedContext: false)).Item1)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает Trace Coins для смены лидера.", 3000);
						}
						else if (!(await Trigger.RunOnMainThreadAsync(() => ApplyOrganizationLeader(player, organizationData, memberOrganizationData, uuid, price), "Organization_SetLeader", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 1621).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await UpdateData.TraceCoinsTryApplyAsync(player, price, "refund_leader").ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_SetLeader", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Rank\\Repository.cs", 1612) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static bool ApplyOrganizationLeader(ExtPlayer player, OrganizationData organizationData, OrganizationMemberData memberOrganizationData, int uuid, int price)
	{
		try
		{
			if (!organizationData.IsLeader(memberOrganizationData.UUID))
			{
				return false;
			}
			OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, organizationData.Id);
			if (organizationMemberData == null)
			{
				return false;
			}
			GameLog.Money($"player({memberOrganizationData.UUID})", "server", price, $"NewLeader({organizationData.Id})");
			byte rank = memberOrganizationData.Rank;
			byte rank2 = organizationMemberData.Rank;
			NeptuneEvo.Organizations.Player.Repository.SetRank(organizationData.Id, memberOrganizationData.UUID, rank2);
			NeptuneEvo.Organizations.Player.Repository.SetRank(organizationData.Id, organizationMemberData.UUID, rank);
			organizationData.OwnerUUID = uuid;
			organizationData.SaveLeader();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы передали лидерство организации игроку " + organizationMemberData.Name, 5000);
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}
}
