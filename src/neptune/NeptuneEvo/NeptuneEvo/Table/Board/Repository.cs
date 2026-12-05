using System;
using System.Collections.Generic;
using System.Linq;
using Localization;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Board;

public static class Repository
{
	public static void SendBoard(ExtPlayer player, TableSideKind side, IList<BoardData> boardsList, int index)
	{
		ClientTableBoardPayload board = NeptuneEvo.Table.Repository.GetBoard((boardsList as List<BoardData>) ?? new List<BoardData>(boardsList), index);
		Trigger.ClientEvent(player, TableSideEvents.SetBoard(side), JsonConvert.SerializeObject(board));
	}

	public static void Get(ExtPlayer player, TableSideKind side, int index)
	{
		List<BoardData> boardsList = GetBoardsList(player, side);
		if (boardsList != null)
		{
			SendBoard(player, side, boardsList, index);
		}
	}

	public static bool Add(ExtPlayer player, TableSideKind side, string title, string text)
	{
		try
		{
			if (!HasAccess(player, side, RankToAccess.TableWall))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return false;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return false;
			}
			title = Main.BlockSymbols(Main.RainbowExploit(title));
			text = Main.BlockSymbols(Main.RainbowExploit(text));
			if (text.Length > 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxTableNewsText), 4500);
				return false;
			}
			string testmsg = title.ToLower() + " " + text.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, text), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				return false;
			}
			if (!TryResolveMember(player, side, out int ownerId, out int uuid, out string name, out int rank))
			{
				return false;
			}
			List<BoardData> boardsListByOwner = GetBoardsListByOwner(side, ownerId);
			if (boardsListByOwner == null)
			{
				return false;
			}
			boardsListByOwner.Add(new BoardData
			{
				UUId = uuid,
				Name = (name ?? ""),
				Rank = rank,
				Time = DateTime.Now,
				Title = title,
				Text = text
			});
			if (side == TableSideKind.Fraction)
			{
				NeptuneEvo.Fractions.Manager.sendFractionMessage(ownerId, "[F] " + LangFunc.GetText(LangType.Ru, DataName.TableNewNews), inChat: true);
			}
			else
			{
				NeptuneEvo.Fractions.Manager.sendOrganizationMessage(ownerId, "[F] " + LangFunc.GetText(LangType.Ru, DataName.TableNewNews), inChat: true);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAddedTableNews), 3000);
			Get(player, side, 1);
			SaveBoards(side, ownerId);
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public static void Update(ExtPlayer player, TableSideKind side, int index, string title, string text)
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
			title = Main.BlockSymbols(Main.RainbowExploit(title));
			text = Main.BlockSymbols(Main.RainbowExploit(text));
			string testmsg = title.ToLower() + " " + text.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, text), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				return;
			}
			index--;
			List<BoardData> boardsList = GetBoardsList(player, side);
			if (boardsList == null)
			{
				return;
			}
			List<BoardData> list = boardsList.ToList();
			list.Reverse();
			if (index >= 0 && index < list.Count)
			{
				BoardData boardData = list[index];
				if (boardData.UUId == player.GetUUID() || HasAccess(player, side, RankToAccess.EditAllTabletWall))
				{
					boardData.Title = title;
					boardData.Text = text;
					list.Reverse();
					SetBoardsList(player, side, list);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouEditedTableNews), 3000);
					Get(player, side, index + 1);
					SaveBoardsFromPlayer(player, side);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void Delete(ExtPlayer player, TableSideKind side, int index)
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
			index--;
			List<BoardData> boardsList = GetBoardsList(player, side);
			if (boardsList == null)
			{
				return;
			}
			List<BoardData> list = boardsList.ToList();
			list.Reverse();
			if (index >= 0 && index < list.Count)
			{
				BoardData boardData = list[index];
				if (boardData.UUId == player.GetUUID() || HasAccess(player, side, RankToAccess.EditAllTabletWall))
				{
					boardsList.Remove(boardData);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouDeletedTableNews), 3000);
					Get(player, side, 1);
					SaveBoardsFromPlayer(player, side);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static bool HasAccess(ExtPlayer player, TableSideKind side, RankToAccess access)
	{
		if (side != TableSideKind.Fraction)
		{
			return player.IsOrganizationAccess(access);
		}
		return player.IsFractionAccess(access);
	}

	private static bool TryResolveMember(ExtPlayer player, TableSideKind side, out int ownerId, out int uuid, out string? name, out int rank)
	{
		ownerId = 0;
		uuid = 0;
		name = null;
		rank = 0;
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			if (NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id) == null)
			{
				return false;
			}
			ownerId = fractionMemberData.Id;
			uuid = fractionMemberData.UUID;
			name = fractionMemberData.Name;
			rank = fractionMemberData.Rank;
			return true;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return false;
		}
		if (NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id) == null)
		{
			return false;
		}
		ownerId = organizationMemberData.Id;
		uuid = organizationMemberData.UUID;
		name = organizationMemberData.Name;
		rank = organizationMemberData.Rank;
		return true;
	}

	private static List<BoardData>? GetBoardsList(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			return player.GetFractionData()?.BoardsList;
		}
		return player.GetOrganizationData()?.BoardsList;
	}

	private static List<BoardData>? GetBoardsListByOwner(TableSideKind side, int ownerId)
	{
		if (side == TableSideKind.Fraction)
		{
			return NeptuneEvo.Fractions.Manager.GetFractionData(ownerId)?.BoardsList;
		}
		return NeptuneEvo.Organizations.Manager.GetOrganizationData(ownerId)?.BoardsList;
	}

	private static void SetBoardsList(ExtPlayer player, TableSideKind side, List<BoardData> boards)
	{
		if (side == TableSideKind.Fraction)
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null)
			{
				fractionData.BoardsList = boards;
			}
		}
		else
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				organizationData.BoardsList = boards;
			}
		}
	}

	private static void SaveBoardsFromPlayer(ExtPlayer player, TableSideKind side)
	{
		if (side == TableSideKind.Fraction)
		{
			player.GetFractionData()?.SaveBoardsList();
		}
		else
		{
			player.GetOrganizationData()?.SaveBoardsList();
		}
	}

	private static void SaveBoards(TableSideKind side, int ownerId)
	{
		if (side == TableSideKind.Fraction)
		{
			NeptuneEvo.Fractions.Manager.GetFractionData(ownerId)?.SaveBoardsList();
		}
		else
		{
			NeptuneEvo.Organizations.Manager.GetOrganizationData(ownerId)?.SaveBoardsList();
		}
	}
}
