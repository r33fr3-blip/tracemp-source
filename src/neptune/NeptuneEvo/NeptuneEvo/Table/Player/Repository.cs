using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Upgrate;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Hub;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Player;

public static class Repository
{
	public static void MainLoad(ExtPlayer player, TableSideKind side)
	{
		MainLoad(player, side, isLoadLogs: true);
	}

	public static void MainLoad(ExtPlayer player, TableSideKind side, bool isLoadLogs)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_MainLoad(player);
		}
		else
		{
			Organization_MainLoad(player, isLoadLogs);
		}
	}

	public static void GetMembers(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_GetMembers(player);
		}
		else
		{
			Organization_GetMembers(player);
		}
	}

	public static void GetMembersData(ExtPlayer player, TableSideKind side, int page, string sort, string filterType, string filterValue)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_GetMembersData(player, page, sort, filterType, filterValue);
		}
		else
		{
			Organization_GetMembersData(player, page, sort, filterType, filterValue);
		}
	}

	public static void UpdateMember(ExtPlayer player, TableSideKind side, int ownerId, int uuid)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_UpdateMember(player, ownerId, uuid);
		}
		else
		{
			Organization_UpdateMember(player, ownerId, uuid);
		}
	}

	public static void InvitePlayer(ExtPlayer player, TableSideKind side, string name)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_InvitePlayer(player, name);
		}
		else
		{
			Organization_InvitePlayer(player, name);
		}
	}

	public static void Reprimand(ExtPlayer player, TableSideKind side, int uuid, string name, string text)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_Reprimand(player, uuid, name, text);
		}
		else
		{
			Organization_Reprimand(player, uuid, name, text);
		}
	}

	public static void RemoveReprimand(ExtPlayer player, TableSideKind side, int uuid, string name, string text)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_RemoveReprimand(player, uuid, name, text);
		}
		else
		{
			Organization_RemoveReprimand(player, uuid, name, text);
		}
	}

	public static void Avatar(ExtPlayer player, TableSideKind side, string url)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_Avatar(player, url);
		}
		else
		{
			Organization_Avatar(player, url);
		}
	}

	public static void Leave(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			Fraction_Leave(player);
		}
		else
		{
			Organization_Leave(player);
		}
	}

	public static void Disolver(ExtPlayer player)
	{
		Organization_Disolver(player);
	}

	private static void Fraction_MainLoad(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.IsOrgTableActive = false;
		}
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
		int fracId = fractionData.Id;
		int num = fractionData.LeaderRank();
		if (!NeptuneEvo.Fractions.Manager.AreFracMembersLoaded(fracId) && Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
				Trigger.SetMainTask(() =>
				{
					Fraction_MainLoad(player);
				}, "Fraction_MainLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 132);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_MainLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 129) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(null);
		DateTime? dateTime = null;
		foreach (FractionMemberData item in NeptuneEvo.Fractions.Manager.AllMembers[fracId].ToList())
		{
			if (!dictionary.ContainsKey(item.Rank))
			{
				dictionary[item.Rank] = 0;
			}
			dictionary[item.Rank]++;
			num4++;
			if (item.PlayerId != -1)
			{
				num2++;
			}
			else
			{
				num3++;
			}
			if (item.Rank == num)
			{
				value = NeptuneEvo.Table.Repository.BuildMemberPayload(item);
				dateTime = item.Date;
			}
		}
		ClientTableMembersOnlineStatsPayload value2 = new ClientTableMembersOnlineStatsPayload
		{
			online = num2,
			offline = num3,
			all = num4
		};
		int num5 = -1;
		if (NeptuneEvo.Fractions.Manager.FractionTypes[fractionData.Id] == FractionsType.Gangs)
		{
			num5 = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint g) => g.GangOwner == fractionData.Id);
		}
		int num6 = -1;
		if (NeptuneEvo.Fractions.Manager.FractionTypes[fractionData.Id] == FractionsType.Mafia)
		{
			num6 = Enumerable.Count(BusinessManager.BizList.Values, (Business g) => g.Mafia == fractionData.Id);
		}
		ClientTableStatsPayload value3 = new ClientTableStatsPayload
		{
			drugs = fractionData.Drugs,
			mats = fractionData.Materials,
			maxMats = fractionData.MaxMats,
			medKits = fractionData.MedKits,
			money = fractionData.Money,
			warZonesCount = -1L,
			gangZonesCount = num5,
			bizCount = num6
		};
		bool flag = player.IsFractionAccess(RankToAccess.Logs, notify: false);
		bool flag2 = num == fractionMemberData.Rank;
		ClientTableSettingsPayload value4 = new ClientTableSettingsPayload
		{
			isLeader = flag2,
			id = fractionData.Id,
			name = fractionData.Name,
			discord = fractionData.Discord,
			date = ((dateTime.HasValue && dateTime.Value > DateTime.MinValue) ? dateTime.Value.ToString("dd.MM.yyyy") : ""),
			slogan = "",
			salary = (int)((NeptuneEvo.Fractions.Manager.FractionTypes.TryGetValue(fractionData.Id, out var value5) && value5 == FractionsType.Gov) ? GovPaydayHelper.CalculateGovPayday(Main.ServerSettings.MoneyMultiplier, 1f) : 0),
			color = null,
			logoUrl = "",
			isStock = fractionData.IsOpenStock,
			isAccessStock = player.IsFractionAccess(RankToAccess.OpenStock, notify: false),
			orgUpgrate = false,
			isLog = flag,
			setRank = (flag2 || player.IsFractionAccess(RankToAccess.SetRank, notify: false)),
			setVehicleRank = player.IsFractionAccess(RankToAccess.SetVehicleRank, notify: false),
			invite = (flag2 || player.IsFractionAccess(RankToAccess.Invite, notify: false)),
			unInvite = (flag2 || player.IsFractionAccess(RankToAccess.UnInvite, notify: false)),
			tableWall = player.IsFractionAccess(RankToAccess.TableWall, notify: false),
			editAllTabletWall = player.IsFractionAccess(RankToAccess.EditAllTabletWall, notify: false),
			createDepartment = (flag2 || player.IsFractionAccess(RankToAccess.CreateDepartment, notify: false)),
			deleteDepartment = (flag2 || player.IsFractionAccess(RankToAccess.DeleteDepartment, notify: false)),
			reprimand = (flag2 || player.IsFractionAccess(RankToAccess.Reprimand, notify: false)),
			clothesEdit = player.IsFractionAccess(RankToAccess.ClothesEdit, notify: false),
			isGunStock = fractionData.IsOpenGunStock,
			isGunAccessStock = player.IsFractionAccess(RankToAccess.OpenGunStock, notify: false),
			familyZone = false,
			crimeOptions = false,
			playerRank = fractionMemberData.Rank,
			isCraftEnabled = fractionData.IsCraftEnabled,
			hasGunStockToggle = (NeptuneEvo.Fractions.Manager.FractionTypes[fractionData.Id] == FractionsType.Gov),
			inviteDepartment = (flag2 || player.IsFractionAccess(RankToAccess.InviteDepartment, notify: false)),
			leaderRank = num,
			takeMoney = (flag2 || player.IsFractionAccess(RankToAccess.TakeMoney, notify: false)),
			suAccess = player.IsFractionAccess(RankToAccess.Su, notify: false),
			databaseAccess = player.IsFractionAccess(RankToAccess.Database, notify: false),
			ticketAccess = player.IsFractionAccess(RankToAccess.Ticket, notify: false),
			blacklistAccess = player.IsFractionAccess(RankToAccess.BlacklistManage, notify: false),
			isAccessCraft = player.IsFractionAccess(RankToAccess.OpenCraft, notify: false),
			isAccessCraftMatrix = player.IsFractionAccess(RankToAccess.CraftMatrix, notify: false),
			isAccessStockMatrix = player.IsFractionAccess(RankToAccess.StockMatrix, notify: false),
			quickSetsManage = QuickSetService.CanManage(player),
			quickSetsToggle = QuickSetService.CanToggle(player)
		};
		ClientTableBoardPayload board = NeptuneEvo.Table.Repository.GetBoard(fractionData.BoardsList, 1);
		Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(fractionData.Ranks, dictionary, fractionData.Id);
		if (flag)
		{
			NeptuneEvo.Fractions.Table.Logs.Repository.GetLogs(player, fractionMemberData.UUID);
		}
		List<int> access = NeptuneEvo.Table.Repository.GetAccess(fractionData.DefaultAccess);
		Dictionary<int, string> departmentsTag = NeptuneEvo.Table.Repository.GetDepartmentsTag(fractionData.Departments);
		ClientEvents.client_frac_main_mainInit(player, JsonConvert.SerializeObject(value), JsonConvert.SerializeObject(value2), JsonConvert.SerializeObject(value3), JsonConvert.SerializeObject(value4), JsonConvert.SerializeObject(board), JsonConvert.SerializeObject(ranksData), JsonConvert.SerializeObject(access), JsonConvert.SerializeObject(departmentsTag));
		ClientEvents.client_frac_main_hubMeta(player, NeptuneEvo.Table.Hub.Repository.BuildHubMetaJson(isOrganization: false, fractionData.Id));
	}

	private static void Fraction_GetMembers(ExtPlayer player)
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
		int fracId = fractionData.Id;
		if (!NeptuneEvo.Fractions.Manager.AreFracMembersLoaded(fracId) && Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
				Trigger.SetMainTask(() =>
				{
					Fraction_GetMembers(player);
				}, "Fraction_GetMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 281);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_GetMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 278) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else
		{
			NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
			SendAllMembers(player, NeptuneEvo.Fractions.Manager.AllMembers[fracId].Cast<MemberData>().ToList(), fractionMemberData.UUID, (ExtPlayer p, ClientTableMemberPayload self, List<ClientTableMemberPayload> list, ClientTableMembersOnlineStatsPayload stats) =>
			{
				ClientEvents.client_frac_main_members(p, EventJson.Of(self), EventJson.Of(list), EventJson.Of(stats));
			});
		}
	}

	private static void SendAllMembers(ExtPlayer player, List<MemberData> allMembers, int selfUuid, Action<ExtPlayer, ClientTableMemberPayload, List<ClientTableMemberPayload>, ClientTableMembersOnlineStatsPayload> send)
	{
		int playerId = player.Value;
		ClientTableMembersOnlineStatsPayload membersOnlineStats = NeptuneEvo.Table.Repository.BuildMembersOnlineStats(allMembers);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				HashSet<int> bannedUuids = await Ban.GetActiveBannedUuidsAsync((from m in allMembers
					where m.UUID > 0
					select m.UUID).ToList()).ConfigureAwait(continueOnCapturedContext: false);
				ClientTableMemberPayload playerData = NeptuneEvo.Table.Repository.BuildMemberPayload(null);
				List<ClientTableMemberPayload> playersList = new List<ClientTableMemberPayload>(allMembers.Count);
				foreach (MemberData allMember in allMembers)
				{
					ClientTableMemberPayload clientTableMemberPayload = NeptuneEvo.Table.Repository.BuildMemberPayload(allMember, null, bannedUuids);
					if (allMember.UUID == selfUuid)
					{
						playerData = clientTableMemberPayload;
					}
					playersList.Add(clientTableMemberPayload);
				}
				Trigger.SetMainTask(() =>
				{
					if (Trigger.IsPlayerTaskAlive(player, playerId))
					{
						send(player, playerData, playersList, membersOnlineStats);
					}
				}, "SendAllMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 317);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SendAllMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 302) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
	}

	private static void Fraction_GetMembersData(ExtPlayer player, int page, string sort, string filterType, string filterValue)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			SendEmptyMembersPage();
			return;
		}
		FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
		if (fractionData == null)
		{
			SendEmptyMembersPage();
			return;
		}
		int fracId = fractionData.Id;
		if (!NeptuneEvo.Fractions.Manager.AreFracMembersLoaded(fracId) && Trigger.IsOnMainThread)
		{
			int hopPage = page;
			string hopSort = sort;
			string hopFilterType = filterType;
			string hopFilterValue = filterValue;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
				Trigger.SetMainTask(() =>
				{
					Fraction_GetMembersData(player, hopPage, hopSort, hopFilterType, hopFilterValue);
				}, "Fraction_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 378);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 375) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		NeptuneEvo.Fractions.Manager.EnsureFracMembers(fracId);
		if (!NeptuneEvo.Fractions.Manager.AllMembers.ContainsKey(fracId))
		{
			SendEmptyMembersPage();
			return;
		}
		List<FractionMemberData> allMembers = NeptuneEvo.Fractions.Manager.AllMembers[fracId].ToList();
		ClientTableMembersOnlineStatsPayload membersOnlineStats = NeptuneEvo.Table.Repository.BuildMembersOnlineStats(allMembers);
		Func<int, string> deptName = (int id) => fractionData.Departments.TryGetValue(id, out DepartmentData value) ? value.Name : "";
		Func<int, string> rankName = (int rank) => NeptuneEvo.Fractions.Manager.GetFractionRankName(fractionData.Id, rank);
		DateTime? leaderJoinDate = null;
		int num = fractionData.LeaderRank();
		foreach (FractionMemberData item in allMembers)
		{
			if (item.Rank == num)
			{
				leaderJoinDate = item.Date;
				break;
			}
		}
		int playerId = player.Value;
		FractionMemberData selfMember = fractionMemberData;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				(int Page, List<MemberData> Slice, bool EndList) selected = NeptuneEvo.Table.Repository.SelectMembersPage(allMembers, page, sort, filterType, filterValue, deptName, rankName);
				List<int> list = new List<int>(selected.Slice.Count + 1);
				foreach (MemberData item2 in selected.Slice)
				{
					if (item2.UUID > 0)
					{
						list.Add(item2.UUID);
					}
				}
				if (selfMember.UUID > 0)
				{
					list.Add(selfMember.UUID);
				}
				HashSet<int> bannedUuids = await Ban.GetActiveBannedUuidsAsync(list).ConfigureAwait(continueOnCapturedContext: false);
				MembersPageData pageResult = new MembersPageData
				{
					Page = selected.Page,
					List = selected.Slice.Select((MemberData m) => NeptuneEvo.Table.Repository.BuildMemberPayload(m, deptName, bannedUuids)).ToList(),
					EndList = selected.EndList
				};
				ClientTableMemberPayload playerData = NeptuneEvo.Table.Repository.BuildMemberPayload(selfMember, null, bannedUuids);
				ClientTableMembersPagePayload payload = NeptuneEvo.Table.Repository.BuildMembersPagePayload(pageResult, membersOnlineStats, sort, filterType, filterValue, leaderJoinDate);
				Trigger.SetMainTask(() =>
				{
					if (Trigger.IsPlayerTaskAlive(player, playerId))
					{
						ClientEvents.client_frac_main_membersData(player, EventJson.Of(playerData), EventJson.Of(payload));
					}
				}, "Fraction_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 446);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Fraction_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 415) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
		void SendEmptyMembersPage()
		{
			ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(null);
			ClientTableMembersPagePayload value2 = NeptuneEvo.Table.Repository.BuildMembersPagePayload(new MembersPageData
			{
				Page = ((page < 1) ? 1 : page),
				List = new List<ClientTableMemberPayload>(),
				EndList = true
			}, new ClientTableMembersOnlineStatsPayload(), sort, filterType, filterValue);
			ClientEvents.client_frac_main_membersData(player, EventJson.Of(value), EventJson.Of(value2));
		}
	}

	private static void Fraction_UpdateMember(ExtPlayer player, int fracId, int uuid)
	{
		FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, fracId);
		if (fractionMemberData == null)
		{
			return;
		}
		FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fracId);
		Func<int, string> getDepartmentName = (int id) =>
		{
			if (fractionData == null || id <= 0)
			{
				return "";
			}
			DepartmentData value2;
			return (!fractionData.Departments.TryGetValue(id, out value2)) ? "" : value2.Name;
		};
		ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(fractionMemberData, getDepartmentName);
		ClientEvents.client_frac_main_updateMember(player, EventJson.Of(value));
	}

	private static void Fraction_InvitePlayer(ExtPlayer player, string name)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (int.TryParse(name, out var result))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(result);
				if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					FractionCommands.InviteToFraction(player, playerByID);
				}
			}
			else
			{
				ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(name));
				if (!extPlayer.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
				}
				else
				{
					FractionCommands.InviteToFraction(player, extPlayer);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_Reprimand(ExtPlayer player, int uuid, string name, string text)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Reprimand))
			{
				return;
			}
			if (text.Length > 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxVigovorLength), 4500);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData2 = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, fractionMemberData.Id);
			if (fractionMemberData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerFraction, name), 3000);
				return;
			}
			if (fractionMemberData2.Rank >= fractionMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
				return;
			}
			if (fractionMemberData2.Warns >= 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
				return;
			}
			fractionMemberData2.Warns++;
			fractionMemberData2.IsSave = true;
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Reprimand, LangFunc.GetText(LangType.Ru, DataName.GivenVigovor, name, uuid, text));
			if (fractionMemberData2.Warns >= 3)
			{
				Fraction_AutoKickAfterWarns(player, fractionMemberData.Id, uuid, name, fractionMemberData2);
				return;
			}
			Fraction_UpdateMember(player, fractionMemberData.Id, uuid);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выговор выдан ({fractionMemberData2.Warns}/3)", 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_RemoveReprimand(ExtPlayer player, int uuid, string name, string text)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Reprimand))
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(text) || text.Length < 2 || text.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				FractionMemberData fractionMemberData2 = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid, fractionMemberData.Id);
				if (fractionMemberData2 == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerFraction, name), 3000);
					return;
				}
				if (fractionMemberData2.Rank >= fractionMemberData.Rank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
					return;
				}
				if (fractionMemberData2.Warns <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У участника нет выговоров", 3000);
					return;
				}
				fractionMemberData2.Warns--;
				fractionMemberData2.IsSave = true;
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Reprimand, $"Снял выговор у {name} ({uuid}): {text}");
				Fraction_UpdateMember(player, fractionMemberData.Id, uuid);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выговор снят ({fractionMemberData2.Warns}/3)", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_AutoKickAfterWarns(ExtPlayer player, int fracId, int uuid, string name, FractionMemberData targetMemberFractionData)
	{
		string text = targetMemberFractionData.Name ?? name;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		NeptuneEvo.Fractions.Player.Repository.RemoveFractionMemberData(fracId, uuid);
		FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fracId);
		if (playerByUUID != null && fractionData != null)
		{
			Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из фракции " + fractionData.Name + ": 3 выговора", 3000);
		}
		NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.UnInvite, $"Автоувольнение {text} ({uuid}): 3 выговора");
		Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text.Replace('_', ' ') + " уволён: 3 выговора", 3000);
		Fraction_GetMembers(player);
	}

	private static void Fraction_Avatar(ExtPlayer player, string url)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				NeptuneEvo.Fractions.Player.Repository.SetAvatar(fractionMemberData.Id, fractionMemberData.UUID, url);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Fraction_Leave(ExtPlayer player)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				if (fractionData.IsLeader(fractionMemberData.Rank))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeaderCantUval), 5000);
					return;
				}
				NeptuneEvo.Fractions.Manager.sendFractionMessage(fractionMemberData.Id, "!{#FF8C00}[F] " + $"{player.Name} ({player.Value}) уволился по собственному желанию.", inChat: true);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.UnInvite, LangFunc.GetText(LangType.Ru, DataName.SelfUval));
				player.RemoveFractionMemberData();
				player.ClearAccessories();
				Customization.ApplyCharacter(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeaveFraction), 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_MainLoad(ExtPlayer player, bool isLoadLogs = true)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.IsOrgTableActive = true;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			return;
		}
		int orgId = organizationData.Id;
		if (!NeptuneEvo.Organizations.Manager.AreOrgMembersLoaded(orgId) && Trigger.IsOnMainThread)
		{
			bool loadLogs = isLoadLogs;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
				Trigger.SetMainTask(() =>
				{
					Organization_MainLoad(player, loadLogs);
				}, "Organization_MainLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 700);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_MainLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 697) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(null);
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
		if (!NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(orgId))
		{
			return;
		}
		foreach (OrganizationMemberData item in NeptuneEvo.Organizations.Manager.AllMembers[orgId].ToList())
		{
			if (!dictionary.ContainsKey(item.Rank))
			{
				dictionary[item.Rank] = 0;
			}
			dictionary[item.Rank]++;
			num3++;
			if (item.PlayerId != -1)
			{
				num++;
			}
			else
			{
				num2++;
			}
			if (item.UUID == organizationData.OwnerUUID)
			{
				value = NeptuneEvo.Table.Repository.BuildMemberPayload(item);
			}
		}
		ClientTableMembersOnlineStatsPayload value2 = new ClientTableMembersOnlineStatsPayload
		{
			online = num,
			offline = num2,
			all = num3
		};
		int num4 = Enumerable.Count(NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values, (FamilyZoneData f) => f.OrganizationId == organizationData.Id);
		ClientTableStatsPayload value3 = new ClientTableStatsPayload
		{
			drugs = organizationData.Drugs,
			mats = organizationData.Materials,
			maxMats = NeptuneEvo.Organizations.Manager.MaxMats,
			medKits = organizationData.MedKits,
			money = organizationData.Money,
			warZonesCount = num4,
			gangZonesCount = -1L,
			bizCount = -1L
		};
		bool orgUpgrate = NeptuneEvo.Organizations.Table.Upgrate.Repository.Get(player, organizationData).Count > 0;
		bool flag = player.IsOrganizationAccess(RankToAccess.Logs, notify: false);
		bool flag2 = organizationData.OwnerUUID == player.GetUUID();
		ClientTableSettingsPayload value4 = new ClientTableSettingsPayload
		{
			isLeader = flag2,
			id = organizationData.Id,
			name = organizationData.Name,
			discord = organizationData.Discord,
			date = ((organizationData.Date > DateTime.MinValue) ? organizationData.Date.ToString("dd.MM.yyyy") : ""),
			slogan = (organizationData.Slogan ?? ""),
			salary = organizationData.Salary,
			color = new List<int>
			{
				organizationData.Color.Red,
				organizationData.Color.Green,
				organizationData.Color.Blue
			},
			logoUrl = (organizationData.LogoUrl ?? ""),
			isStock = organizationData.IsOpenStock,
			isAccessStock = player.IsOrganizationAccess(RankToAccess.OpenStock, notify: false),
			orgUpgrate = orgUpgrate,
			isLog = flag,
			setRank = (flag2 || player.IsOrganizationAccess(RankToAccess.SetRank, notify: false)),
			setVehicleRank = player.IsOrganizationAccess(RankToAccess.SetVehicleRank, notify: false),
			invite = (flag2 || player.IsOrganizationAccess(RankToAccess.Invite, notify: false)),
			unInvite = (flag2 || player.IsOrganizationAccess(RankToAccess.UnInvite, notify: false)),
			tableWall = player.IsOrganizationAccess(RankToAccess.TableWall, notify: false),
			editAllTabletWall = player.IsOrganizationAccess(RankToAccess.EditAllTabletWall, notify: false),
			createDepartment = (flag2 || player.IsOrganizationAccess(RankToAccess.CreateDepartment, notify: false)),
			deleteDepartment = (flag2 || player.IsOrganizationAccess(RankToAccess.DeleteDepartment, notify: false)),
			reprimand = (flag2 || player.IsOrganizationAccess(RankToAccess.Reprimand, notify: false)),
			clothesEdit = false,
			isGunStock = false,
			isGunAccessStock = false,
			familyZone = player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false),
			crimeOptions = organizationData.CrimeOptions,
			playerRank = organizationMemberData.Rank,
			isCraftEnabled = organizationData.IsCraftEnabled,
			hasGunStockToggle = false,
			inviteDepartment = (flag2 || player.IsOrganizationAccess(RankToAccess.InviteDepartment, notify: false)),
			leaderRank = organizationData.LeaderRank(),
			takeMoney = (flag2 || player.IsOrganizationAccess(RankToAccess.TakeMoney, notify: false)),
			suAccess = player.IsOrganizationAccess(RankToAccess.Su, notify: false),
			databaseAccess = player.IsOrganizationAccess(RankToAccess.Database, notify: false),
			ticketAccess = player.IsOrganizationAccess(RankToAccess.Ticket, notify: false),
			blacklistAccess = player.IsOrganizationAccess(RankToAccess.BlacklistManage, notify: false),
			isAccessCraft = player.IsOrganizationAccess(RankToAccess.OpenCraft, notify: false),
			isAccessCraftMatrix = player.IsOrganizationAccess(RankToAccess.CraftMatrix, notify: false),
			isAccessStockMatrix = player.IsOrganizationAccess(RankToAccess.StockMatrix, notify: false),
			quickSetsManage = QuickSetService.CanManage(player),
			quickSetsToggle = QuickSetService.CanToggle(player)
		};
		ClientTableBoardPayload board = NeptuneEvo.Table.Repository.GetBoard(organizationData.BoardsList, 1);
		Dictionary<int, ClientTableRankPayload> ranksData = NeptuneEvo.Table.Repository.GetRanksData(organizationData.Ranks, dictionary);
		if (flag & isLoadLogs)
		{
			NeptuneEvo.Organizations.Table.Logs.Repository.GetLogs(player, organizationMemberData.UUID);
		}
		List<int> access = NeptuneEvo.Table.Repository.GetAccess((organizationData.DefaultAccess ?? new List<RankToAccess>()).Where((RankToAccess a) => a != RankToAccess.CreateDepartment && a != RankToAccess.UpdateDepartment && a != RankToAccess.DeleteDepartment && a != RankToAccess.InviteDepartment && a != RankToAccess.ClothesEdit).ToList());
		Dictionary<int, string> departmentsTag = NeptuneEvo.Table.Repository.GetDepartmentsTag(organizationData.Departments);
		ClientEvents.client_org_main_hubMeta(player, NeptuneEvo.Table.Hub.Repository.BuildHubMetaJson(organizationData));
		ClientEvents.client_org_main_mainInit(player, JsonConvert.SerializeObject(value), JsonConvert.SerializeObject(value2), JsonConvert.SerializeObject(value3), JsonConvert.SerializeObject(value4), JsonConvert.SerializeObject(board), JsonConvert.SerializeObject(ranksData), JsonConvert.SerializeObject(access), JsonConvert.SerializeObject(departmentsTag));
	}

	private static void Organization_GetMembers(ExtPlayer player)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			return;
		}
		int orgId = organizationData.Id;
		if (!NeptuneEvo.Organizations.Manager.AreOrgMembersLoaded(orgId) && Trigger.IsOnMainThread)
		{
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
				Trigger.SetMainTask(() =>
				{
					Organization_GetMembers(player);
				}, "Organization_GetMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 849);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_GetMembers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 846) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
		if (NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(orgId))
		{
			SendAllMembers(player, NeptuneEvo.Organizations.Manager.AllMembers[orgId].Cast<MemberData>().ToList(), organizationMemberData.UUID, (ExtPlayer p, ClientTableMemberPayload self, List<ClientTableMemberPayload> list, ClientTableMembersOnlineStatsPayload stats) =>
			{
				ClientEvents.client_org_main_members(p, EventJson.Of(self), EventJson.Of(list), EventJson.Of(stats));
			});
		}
	}

	private static void Organization_GetMembersData(ExtPlayer player, int page, string sort, string filterType, string filterValue)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			SendEmptyMembersPage();
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			SendEmptyMembersPage();
			return;
		}
		int orgId = organizationData.Id;
		if (!NeptuneEvo.Organizations.Manager.AreOrgMembersLoaded(orgId) && Trigger.IsOnMainThread)
		{
			int hopPage = page;
			string hopSort = sort;
			string hopFilterType = filterType;
			string hopFilterValue = filterValue;
			if (Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
				Trigger.SetMainTask(() =>
				{
					Organization_GetMembersData(player, hopPage, hopSort, hopFilterType, hopFilterValue);
				}, "Organization_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 910);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 907) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
		if (!NeptuneEvo.Organizations.Manager.AllMembers.ContainsKey(orgId))
		{
			SendEmptyMembersPage();
			return;
		}
		List<OrganizationMemberData> allMembers = NeptuneEvo.Organizations.Manager.AllMembers[orgId].ToList();
		ClientTableMembersOnlineStatsPayload membersOnlineStats = NeptuneEvo.Table.Repository.BuildMembersOnlineStats(allMembers);
		Func<int, string> deptName = (int id) =>
		{
			if (organizationData == null || id <= 0)
			{
				return "";
			}
			DepartmentData value;
			return (!organizationData.Departments.TryGetValue(id, out value)) ? "" : value.Name;
		};
		Func<int, string> rankName = (int rank) => NeptuneEvo.Organizations.Manager.GetOrganizationRankName(organizationData.Id, rank);
		int playerId = player.Value;
		OrganizationMemberData selfMember = organizationMemberData;
		DateTime leaderSince = organizationData.Date;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				(int Page, List<MemberData> Slice, bool EndList) selected = NeptuneEvo.Table.Repository.SelectMembersPage(allMembers, page, sort, filterType, filterValue, deptName, rankName);
				List<int> list = new List<int>(selected.Slice.Count + 1);
				foreach (MemberData item in selected.Slice)
				{
					if (item.UUID > 0)
					{
						list.Add(item.UUID);
					}
				}
				if (selfMember.UUID > 0)
				{
					list.Add(selfMember.UUID);
				}
				HashSet<int> bannedUuids = await Ban.GetActiveBannedUuidsAsync(list).ConfigureAwait(continueOnCapturedContext: false);
				MembersPageData pageResult = new MembersPageData
				{
					Page = selected.Page,
					List = selected.Slice.Select((MemberData m) => NeptuneEvo.Table.Repository.BuildMemberPayload(m, deptName, bannedUuids)).ToList(),
					EndList = selected.EndList
				};
				ClientTableMemberPayload playerData = NeptuneEvo.Table.Repository.BuildMemberPayload(selfMember, deptName, bannedUuids);
				ClientTableMembersPagePayload payload = NeptuneEvo.Table.Repository.BuildMembersPagePayload(pageResult, membersOnlineStats, sort, filterType, filterValue, leaderSince);
				Trigger.SetMainTask(() =>
				{
					if (Trigger.IsPlayerTaskAlive(player, playerId))
					{
						ClientEvents.client_org_main_membersData(player, EventJson.Of(playerData), EventJson.Of(payload));
					}
				}, "Organization_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 969);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Organization_GetMembersData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Player\\Repository.cs", 938) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("Repository admit rejected");
		}
		void SendEmptyMembersPage()
		{
			ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(null);
			ClientTableMembersPagePayload value2 = NeptuneEvo.Table.Repository.BuildMembersPagePayload(new MembersPageData
			{
				Page = ((page < 1) ? 1 : page),
				List = new List<ClientTableMemberPayload>(),
				EndList = true
			}, new ClientTableMembersOnlineStatsPayload(), sort, filterType, filterValue);
			ClientEvents.client_org_main_membersData(player, EventJson.Of(value), EventJson.Of(value2));
		}
	}

	private static void Organization_UpdateMember(ExtPlayer player, int orgId, int uuid)
	{
		OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, orgId);
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
		Func<int, string> getDepartmentName = (int id) =>
		{
			if (organizationData == null || id <= 0)
			{
				return "";
			}
			DepartmentData value2;
			return (!organizationData.Departments.TryGetValue(id, out value2)) ? "" : value2.Name;
		};
		ClientTableMemberPayload value = NeptuneEvo.Table.Repository.BuildMemberPayload(organizationMemberData, getDepartmentName);
		ClientEvents.client_org_main_updateMember(player, EventJson.Of(value));
	}

	private static void Organization_InvitePlayer(ExtPlayer player, string name)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (int.TryParse(name, out var result))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(result);
				if (!playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				}
				else
				{
					NeptuneEvo.Organizations.Manager.InviteToOrganization(player, playerByID);
				}
			}
			else
			{
				ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(name));
				if (!extPlayer.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindMan), 3000);
				}
				else
				{
					NeptuneEvo.Organizations.Manager.InviteToOrganization(player, extPlayer);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_Reprimand(ExtPlayer player, int uuid, string name, string text)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.Reprimand))
			{
				return;
			}
			if (text.Length > 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxVigovorLength), 4500);
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null)
			{
				return;
			}
			OrganizationMemberData organizationMemberData2 = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, organizationMemberData.Id);
			if (organizationMemberData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerFraction, name), 3000);
				return;
			}
			if (organizationMemberData2.Rank >= organizationMemberData.Rank)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
				return;
			}
			if (organizationMemberData2.Warns >= 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
				return;
			}
			organizationMemberData2.Warns++;
			organizationMemberData2.IsSave = true;
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.Reprimand, LangFunc.GetText(LangType.Ru, DataName.GivenVigovor, name, uuid, text));
			if (organizationMemberData2.Warns >= 3)
			{
				Organization_AutoKickAfterWarns(player, organizationMemberData.Id, uuid, name, organizationMemberData2);
				return;
			}
			Organization_UpdateMember(player, organizationMemberData.Id, uuid);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выговор выдан ({organizationMemberData2.Warns}/3)", 3000);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_RemoveReprimand(ExtPlayer player, int uuid, string name, string text)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.Reprimand))
			{
				return;
			}
			if (string.IsNullOrWhiteSpace(text) || text.Length < 2 || text.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				OrganizationMemberData organizationMemberData2 = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid, organizationMemberData.Id);
				if (organizationMemberData2 == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerFraction, name), 3000);
					return;
				}
				if (organizationMemberData2.Rank >= organizationMemberData.Rank)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantVigovor, name), 3000);
					return;
				}
				if (organizationMemberData2.Warns <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У участника нет выговоров", 3000);
					return;
				}
				organizationMemberData2.Warns--;
				organizationMemberData2.IsSave = true;
				NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.Reprimand, $"Снял выговор у {name} ({uuid}): {text}");
				Organization_UpdateMember(player, organizationMemberData.Id, uuid);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Выговор снят ({organizationMemberData2.Warns}/3)", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_AutoKickAfterWarns(ExtPlayer player, int orgId, int uuid, string name, OrganizationMemberData targetMemberOrganizationData)
	{
		string text = targetMemberOrganizationData.Name ?? name;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (!NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(orgId, uuid))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			return;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(orgId);
		if (playerByUUID != null && organizationData != null)
		{
			Notify.Send(playerByUUID, NotifyType.Warning, NotifyPosition.BottomCenter, "Вас выгнали из семьи " + organizationData.Name + ": 3 выговора", 3000);
		}
		NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.UnInvite, $"Автоувольнение {text} ({uuid}): 3 выговора");
		Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, text.Replace('_', ' ') + " уволён: 3 выговора", 3000);
		Organization_GetMembers(player);
	}

	private static void Organization_Avatar(ExtPlayer player, string url)
	{
		try
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				NeptuneEvo.Organizations.Player.Repository.SetAvatar(organizationMemberData.Id, organizationMemberData.UUID, url);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_Leave(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				if (organizationData.IsLeader(player.GetUUID()))
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OwnerCantLeave), 5000);
				}
				else if (player.RemoveOrganizationMemberData())
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftFamily), 6000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void Organization_Disolver(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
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
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не являетесь владельцем семьи.", 3000);
			}
			else if (organizationData.Vehicles.Count >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Чтобы распустить семью Вы должны продать все транспортные средства семьи", 3000);
			}
			else
			{
				if (!organizationData.Status)
				{
					return;
				}
				int orgId = organizationData.Id;
				long price = 0L;
				try
				{
					price = Main.PricesSettings.CreateOrgPrice / 10;
					checked
					{
						if (organizationData.OfficeUpgrade == 1 || organizationData.OfficeUpgrade == 2)
						{
							price += unchecked(Main.PricesSettings.FirstOrgPrice / 10);
						}
						if (organizationData.Stock)
						{
							price += unchecked(Main.PricesSettings.StockPrice / 10);
						}
					}
				}
				catch (OverflowException)
				{
					NeptuneEvo.Debugs.Repository.Exception(new Exception($"Overflow in price calculation for org {orgId}"));
					price = long.MaxValue;
				}
				if (!NeptuneEvo.Organizations.Manager.AreOrgMembersLoaded(orgId))
				{
					NeptuneEvo.Organizations.Manager.EnsureOrgMembers(orgId);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Участники семьи загружаются, повторите действие", 3000);
					return;
				}
				if (organizationData.WarehouseSlot > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала освободите семейный склад: продайте его или дождитесь завершения аукциона.", 5000);
					return;
				}
				int dissolveUuid = player.GetUUID();
				string dissolveKey = EconomyOperationKeys.ForActorAction("organization", "dissolve_refund", dissolveUuid, $"org:{orgId}:{organizationData.Date.Ticks}");
				if (!NeptuneEvo.Organizations.Manager.DestroyOrganization(orgId, out string orgName, async (CancellationToken ct) =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						bool flag = price <= 0;
						if (!flag)
						{
							flag = await EconomyGrants.CreditCharacterAsync(dissolveKey, "organization", "dissolve_refund", dissolveUuid, price, $"orgDissolve({orgId})").ConfigureAwait(continueOnCapturedContext: false);
						}
						return flag;
					}
				}))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					return;
				}
				foreach (ExtPlayer item in NeptuneEvo.Character.Repository.GetPlayers().ToList())
				{
					if (item == null || !item.Exists)
					{
						continue;
					}
					OrganizationMemberData organizationMemberData = item.GetOrganizationMemberData();
					if (organizationMemberData != null && orgId == organizationMemberData.Id)
					{
						NeptuneEvo.Organizations.Player.Repository.RemoveOrganizationMemberData(orgId, item.GetUUID(), isBdDell: false);
						if (item != player)
						{
							Notify.Send(item, NotifyType.Warning, NotifyPosition.BottomCenter, "Семья " + orgName + " была распущена", 3000);
						}
					}
				}
				NeptuneEvo.Organizations.Manager.FinishOrganizationDestroy(orgId);
				EventSys.SendCoolMsg(player, "Семья", "Семья распущена!", "Вы распустили семью, деньги были выданы на руки.", "", 10000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
