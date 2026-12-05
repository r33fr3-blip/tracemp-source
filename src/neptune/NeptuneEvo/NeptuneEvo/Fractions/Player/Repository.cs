using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.War;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Player;

public static class Repository
{
	private static readonly nLog Log = new nLog("Fractions.Player");

	public static void Init(ExtPlayer player)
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
			FractionMemberData fractionMemberData = Manager.GetFractionMemberData(player.GetUUID());
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return;
			}
			fractionMemberData.SetPlayerId(player.Id);
			_ = fractionData.Ranks;
			if (fractionMemberData.Rank > fractionData.LeaderRank())
			{
				Log.Write($"Fraction rank desync clamp: uuid={fractionMemberData.UUID} frac={fractionData.Id} rank={fractionMemberData.Rank} -> 1 (leader={fractionData.LeaderRank()})");
				fractionMemberData.Rank = 1;
			}
			player.SetFractionData(fractionMemberData);
			Trigger.SetSharedData(player, "fraction", fractionMemberData.Id);
			NeptuneEvo.Fractions.Progress.Repository.Record(player, "join_fraction", 1, "membership");
			if (fractionMemberData.Rank > 1)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "rank_up", 1, "existing_rank");
			}
			if (FractionIdentityService.HasCertificate(player))
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "get_id_card", 1, $"fraction_certificate:{characterData.UUID}:{fractionMemberData.Id}");
			}
			if (fractionMemberData.Id == 14 && player.HasMilitaryTicket())
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "army_certificate", 1, $"military_ticket:{characterData.UUID}");
			}
			if (fractionMemberData.Rank == fractionData.LeaderRank())
			{
				Trigger.SetSharedData(player, "leader", true);
			}
			else
			{
				Trigger.SetSharedData(player, "leader", false);
			}
			if (fractionMemberData.Id != 14 && fractionMemberData.Id == 15)
			{
				LsNewsSystem.onLSNPlayerLoad(player);
			}
			if (characterData.OnDutyName != string.Empty)
			{
				sessionData.WorkData.OnDutyName = characterData.OnDutyName;
			}
			if (Configs.IsFractionPolic(fractionMemberData.Id))
			{
				lock (SharedSyncLocks.PoliceStateLock)
				{
					if (Police.WantedVehicles.Count >= 1)
					{
						foreach (string item in Police.WantedVehicles.Keys.ToList())
						{
							ClientEvents.setVehiclesWanted(player, item);
						}
					}
				}
			}
			player.InitTableFraction(JsonConvert.SerializeObject(player.FractionTasksData?.ToArray() ?? Array.Empty<TableTaskPlayerData>()));
			Airsoft.RefreshCombatLevelProtection(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void DisconnectFraction(this ExtPlayer player)
	{
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(player.GetUUID());
		if (fractionMemberData != null)
		{
			fractionMemberData.SetPlayerId();
			fractionMemberData.IsSave = true;
		}
	}

	public static bool AddFractionMemberData(this ExtPlayer player, int fracId, int rank = 0, string invitedBy = "")
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return false;
			}
			DateTime now = DateTime.Now;
			FractionMemberData member = new FractionMemberData
			{
				UUID = characterData.UUID,
				Name = player.GetName(),
				Id = fracId,
				Rank = (byte)rank,
				Date = now,
				LastLoginDate = now,
				InvitedBy = (invitedBy ?? ""),
				TasksData = sessionData.TasksData
			};
			if (!Members.TryAdd(member, organization: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return false;
			}
			player.RemoveFractionMemberData(isBdDell: false);
			Manager.RegisterFractionMember(member);
			characterData.OnDutyName = string.Empty;
			UpdateData.Work(player, 0);
			Init(player);
			Airsoft.RefreshCombatLevelProtection(player);
			WarAudienceIndex.OnPlayerSideChanged(player);
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static bool RemoveFractionMemberData(this ExtPlayer player, bool isBdDell = true)
	{
		if (player == null)
		{
			return false;
		}
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(player.GetUUID()) ?? player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			ClearFractionPlayerState(player);
			return !player.IsFractionMemberData();
		}
		return RemoveFractionMemberData(fractionMemberData.Id, fractionMemberData.UUID, isBdDell, player);
	}

	private static void ClearFractionPlayerState(ExtPlayer player, FractionMemberData? memberFractionData = null)
	{
		if (player == null)
		{
			return;
		}
		Trigger.SetSharedData(player, "fraction", 0);
		Trigger.SetSharedData(player, "leader", false);
		player.SetFractionData();
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			characterData.OnDutyName = string.Empty;
		}
		UpdateData.Work(player, 0);
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.WorkData.OnDuty = false;
			sessionData.WorkData.OnDutyName = string.Empty;
			if (memberFractionData != null)
			{
				sessionData.TasksData = memberFractionData.TasksData;
			}
			ClientEvents.LeaveRadio(player);
			NeptuneEvo.Chars.Repository.isRadio(player);
			Airsoft.RefreshCombatLevelProtection(player);
		}
		WarAudienceIndex.OnPlayerSideChanged(player);
	}

	private static bool IsFractionStateCleared(ExtPlayer player)
	{
		if (player == null)
		{
			return true;
		}
		if (player.IsFractionMemberData())
		{
			return false;
		}
		if (Thread.CurrentThread.Name != "Main")
		{
			return true;
		}
		return Main.GetSharedData(player, "fraction", 0) == 0;
	}

	public static bool RemoveFractionMemberData(int fracId, int uuid, bool isBdDell = true, ExtPlayer? knownPlayer = null, FractionMemberData? expectedMember = null)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				FractionMemberData selected = expectedMember ?? Manager.GetFractionMemberData(uuid);
				if (selected == null)
				{
					return false;
				}
				bool removed = false;
				using CancellationTokenSource cancellationTokenSource = SqlExecutionScope.CreateBudget(default, 10000);
				Trigger.RunOnMainThreadAsync(() =>
				{
					if (Manager.FindFractionMemberData(uuid) == selected)
					{
						removed = RemoveFractionMemberData(fracId, uuid, isBdDell, knownPlayer, selected);
					}
				}, cancellationTokenSource.Token, "RemoveFractionMemberData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Player\\Repository.cs", 224).GetAwaiter().GetResult();
				return removed;
			}
			if (expectedMember != null && Manager.FindFractionMemberData(uuid) != expectedMember)
			{
				return false;
			}
			FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid, fracId) ?? Manager.GetFractionMemberData(uuid);
			if (fractionMemberData == null && knownPlayer?.GetFractionMemberData() != null)
			{
				fractionMemberData = knownPlayer.GetFractionMemberData();
			}
			if (fractionMemberData != null)
			{
				fracId = fractionMemberData.Id;
			}
			ExtPlayer extPlayer = knownPlayer ?? Main.GetPlayerByUUID(uuid);
			if (isBdDell && !Members.TryRemove(new FractionMemberData[1] { fractionMemberData ?? new FractionMemberData
			{
				UUID = uuid,
				Id = fracId
			} }, organization: false))
			{
				if (extPlayer != null)
				{
					Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return false;
			}
			Manager.RemoveFractionMemberDataFromAll(uuid);
			if (extPlayer != null)
			{
				ClearFractionPlayerState(extPlayer, fractionMemberData);
			}
			if (fractionMemberData == null && extPlayer == null)
			{
				return false;
			}
			if (extPlayer != null && !IsFractionStateCleared(extPlayer))
			{
				return false;
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static FractionMemberData? GetFractionMemberData(this ExtPlayer player)
	{
		if (player != null)
		{
			return player.FractionData;
		}
		return null;
	}

	public static int GetFractionId(this ExtPlayer player)
	{
		return player.GetFractionMemberData()?.Id ?? 0;
	}

	public static FractionData? GetFractionData(this ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			return Manager.GetFractionData(fractionMemberData.Id);
		}
		return null;
	}

	public static string GetFractionName(this ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null && Manager.FractionNames.TryGetValue(fractionMemberData.Id, out string value))
		{
			return value;
		}
		return string.Empty;
	}

	public static string GetFractionRankName(this ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null && fractionData.Ranks.TryGetValue(fractionMemberData.Rank, out RankData value))
			{
				return value.Name;
			}
		}
		return LangFunc.GetText(LangType.Ru, DataName.No);
	}

	public static bool HasMilitaryTicket(this ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.Licenses == null || characterData.Licenses.Count <= 9)
		{
			return false;
		}
		return characterData.Licenses[9];
	}

	public static bool IsFractionMemberData([NotNullWhen(true)] this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.GetFractionMemberData() != null;
		}
		return false;
	}

	public static bool IsFractionLeader(this ExtPlayer player, int fracId = 0)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				if (fracId != 0 && fracId != fractionMemberData.Id)
				{
					return false;
				}
				return fractionData.IsLeader(fractionMemberData.Rank);
			}
		}
		return false;
	}

	public static void SetName(string oldName, string newName, bool isSave = true)
	{
		try
		{
			FractionMemberData fractionMemberData = Manager.GetFractionMemberData(oldName);
			if (fractionMemberData == null)
			{
				return;
			}
			fractionMemberData.Name = newName;
			if (isSave)
			{
				fractionMemberData.IsSave = true;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(fractionMemberData.UUID);
			if (playerByUUID != null)
			{
				fractionMemberData = playerByUUID.GetFractionMemberData();
				if (fractionMemberData != null)
				{
					fractionMemberData.Name = newName;
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static bool SetRank(int fracId, int uuid, int newRank, bool isSave = true)
	{
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid, fracId);
		if (fractionMemberData == null)
		{
			return false;
		}
		if (fractionMemberData.Rank == newRank)
		{
			return false;
		}
		byte rank = fractionMemberData.Rank;
		fractionMemberData.Rank = (byte)newRank;
		if (isSave)
		{
			fractionMemberData.IsSave = true;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			fractionMemberData = playerByUUID.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				fractionMemberData.Rank = (byte)newRank;
			}
			if (fractionMemberData != null && fractionMemberData.Id == fracId && newRank > rank)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(playerByUUID, "rank_up", 1, "promotion");
			}
		}
		return true;
	}

	public static void UpdateAccess(int fracId, int uuid, List<RankToAccess> access, List<RankToAccess> locks, bool isSave = true)
	{
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid, fracId);
		if (fractionMemberData == null)
		{
			return;
		}
		fractionMemberData.Access = access;
		fractionMemberData.Lock = locks;
		if (isSave)
		{
			fractionMemberData.IsSave = true;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			fractionMemberData = playerByUUID.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				fractionMemberData.Access = access;
				fractionMemberData.Lock = locks;
			}
		}
	}

	public static bool SetDepartment(int fracId, int uuid, int departmentId, int rank, bool isSave = true)
	{
		return NeptuneEvo.Table.Department.Repository.SetDepartment(fracId, uuid, departmentId, isSave);
	}

	public static bool IsFractionAccess(this ExtPlayer player, RankToAccess command, bool notify = true)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в фракций", 3000);
				}
				return false;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в фракций", 3000);
				}
				return false;
			}
			if (fractionData.IsLeader(fractionMemberData.Rank) && fractionData.DefaultAccess.Contains(command))
			{
				return true;
			}
			if (fractionMemberData.Access.Contains(command))
			{
				return true;
			}
			if (fractionMemberData.Lock.Contains(command))
			{
				if (notify)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в фракций", 3000);
				}
				return false;
			}
			byte rank = fractionMemberData.Rank;
			if (fractionData.Ranks.ContainsKey(rank) && fractionData.Ranks[rank].Access.Contains(command))
			{
				return true;
			}
			if (notify)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	public static bool IsFractionDepartmentAccess(this ExtPlayer player, int departmentId, int rank)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null || fractionMemberData.DepartmentId != departmentId)
			{
				return false;
			}
			return fractionMemberData.DepartmentRank >= rank;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	public static void SetAvatar(int fracId, int uuid, string png)
	{
		FractionMemberData fractionMemberData = Manager.GetFractionMemberData(uuid, fracId);
		if (fractionMemberData == null)
		{
			return;
		}
		fractionMemberData.Avatar = png;
		fractionMemberData.IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null)
		{
			fractionMemberData = playerByUUID.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				fractionMemberData.Avatar = png;
			}
		}
	}

	public static void UpdateFractionTime(this ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			DateTime now = DateTime.Now;
			int day = now.Day;
			int month = now.Month;
			int year = now.Year;
			if (fractionMemberData.Time.Year != year)
			{
				fractionMemberData.Time.Year = year;
				fractionMemberData.Time.YearTime = 0uL;
			}
			if (fractionMemberData.Time.Month != month)
			{
				fractionMemberData.Time.Month = month;
				fractionMemberData.Time.MonthTime = 0;
			}
			if (fractionMemberData.Time.Day != day)
			{
				fractionMemberData.Time.Day = day;
				fractionMemberData.Time.TodayTime = 0;
			}
			if (fractionMemberData.Time.Week != Main.WeekInfo)
			{
				fractionMemberData.Time.Week = Main.WeekInfo;
				fractionMemberData.Time.WeekTime = 0;
			}
			fractionMemberData.Time.TotalTime++;
			fractionMemberData.Time.TodayTime++;
			fractionMemberData.Time.WeekTime++;
			fractionMemberData.Time.MonthTime++;
			fractionMemberData.Time.YearTime++;
			TimeInfo time = fractionMemberData.Time;
			fractionMemberData = Manager.GetFractionMemberData(fractionMemberData.UUID, fractionMemberData.Id);
			if (fractionMemberData != null)
			{
				fractionMemberData.Time = time;
			}
		}
	}
}
