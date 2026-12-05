using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Enums;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.CrewSystem.Classes;

public class Crew
{
	public int Id { get; set; }

	public ConcurrentDictionary<int, CrewMember> Members { get; set; } = new ConcurrentDictionary<int, CrewMember>();

	public string? InviteCode { get; set; }

	public Crew(int id, string inviteCode)
	{
		Id = id;
		InviteCode = inviteCode;
	}

	public CrewMember? Subscribe(ExtPlayer player, bool isLeader = false)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return null;
		}
		if (!Members.TryGetValue(player.GetUUID(), out CrewMember value))
		{
			value = new CrewMember(player.GetUUID(), isLeader ? CrewAccess.Leader : CrewAccess.Member);
			ActionToPlayers((ExtPlayer p) =>
			{
				Notify.Send(p, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок " + player.GetName() + " вступил в группу", 3000);
			});
			if (Members.TryAdd(player.GetUUID(), value) && !isLeader)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "join_party", 1, $"crew:{Id}:{player.GetUUID()}");
			}
		}
		sessionData.CrewSession.CrewId = Id;
		value.UpdateVariables(player);
		Update();
		return value;
	}

	public bool UnSubscribe(int uuid, bool isKicked = false)
	{
		if (!Members.TryGetValue(uuid, out CrewMember value))
		{
			return false;
		}
		ExtPlayer player = value.Player;
		if (player != null)
		{
			ClientEvents.e_dev_crew_system_update_group(player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, isKicked ? "Лидер группы выгнал вас" : "Вы вышли из группы", 3000);
			if (player.SessionData != null)
			{
				player.SessionData.CrewSession.CrewId = -1;
			}
			value.UpdateVariables(player, isRemove: true);
		}
		Members.TryRemove(uuid, out CrewMember _);
		Update();
		if (Main.PlayerNames.TryGetValue(uuid, out string playerNames))
		{
			ActionToPlayers((ExtPlayer p) =>
			{
				Notify.Send(p, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок " + playerNames + " покинул группу", 3000);
			});
		}
		return true;
	}

	public bool GetCrewMember(int uuid, [NotNullWhen(true)] out CrewMember? crewMember)
	{
		return Members.TryGetValue(uuid, out crewMember);
	}

	public bool TrySetMemberCommander(ExtPlayer player, int targetUuid)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember) || !GetCrewMember(targetUuid, out CrewMember crewMember2))
		{
			return false;
		}
		if (crewMember2.Access >= crewMember.Access)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа", 3000);
			return false;
		}
		crewMember2.Access = CrewAccess.Commander;
		Update();
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы назначили нового помощника!", 3000);
		ExtPlayer player2 = crewMember2.Player;
		if (player2 != null)
		{
			Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Вас назначили помощником лидера группы!", 3000);
			crewMember2.UpdateVariables(player2);
		}
		return true;
	}

	public bool TrySetMemberLeader(ExtPlayer player, int targetUuid)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember) || !GetCrewMember(targetUuid, out CrewMember crewMember2))
		{
			return false;
		}
		if (crewMember.Access != CrewAccess.Leader)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не лидер группы", 3000);
			return false;
		}
		crewMember2.Access = CrewAccess.Leader;
		crewMember.Access = CrewAccess.Commander;
		ExtPlayer player2 = crewMember2.Player;
		if (player2 != null)
		{
			Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Вам передали лидерство группы", 3000);
			crewMember2.UpdateVariables(player2);
		}
		crewMember.UpdateVariables(player);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно назначили нового лидера группы", 3000);
		Update();
		return true;
	}

	public bool TryChangeInviteCode(ExtPlayer player)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember))
		{
			return false;
		}
		if (crewMember.Access < CrewAccess.Commander)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет доступа для изменения кода", 3000);
			return false;
		}
		string text = Manager.GenerateCrewInviteCode();
		if (text == string.Empty)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка изменения кода!", 3000);
			return false;
		}
		InviteCode = text;
		Update();
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы изменили код!", 3000);
		return true;
	}

	public bool TryKickMember(ExtPlayer player, int uuid)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember) || crewMember.Access < CrewAccess.Commander)
		{
			return false;
		}
		if (!Members.TryGetValue(uuid, out CrewMember value))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Такого участника не существует!", 3000);
			return false;
		}
		if (value.Access >= crewMember.Access)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выгнать из группы этого игрока!", 3000);
			return false;
		}
		UnSubscribe(value.UUID, isKicked: true);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно выгнали игрока из группы", 3000);
		return true;
	}

	public bool TryInvitePlayer(ExtPlayer player, ExtPlayer target)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember) || crewMember.Access < CrewAccess.Commander)
		{
			return false;
		}
		SessionData sessionData = target.GetSessionData();
		if ((object)target == null || sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данного игрока не существует!", 3000);
			return false;
		}
		if (player.GetUUID() == target.GetUUID())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя указывать себя", 3000);
			return false;
		}
		if (target.Position.DistanceTo(player.Position) > 5f)
		{
			Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок слишком далеко", 3000);
			return false;
		}
		SessionData? sessionData2 = target.SessionData;
		if (sessionData2 == null || sessionData2.CrewSession.CrewId != -1)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок уже состоит в группе", 3000);
			return false;
		}
		if (Members.Count >= Manager.Config.MaxPlayersInCrew)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Слишком много участников в группе (максимум {Manager.Config.MaxPlayersInCrew} участников)", 3000);
			return false;
		}
		if (!PlayerOfferGate.TryBeginRequest(target, "CREW:INVITE", player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока уже есть приглашение", 3000);
			return false;
		}
		EventSys.SendCoolMsg(target, "Предложение", "Вступить в группу!", "предлагает вступить вам в группу!", "", 10000, player.GetOfferIdentityString());
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно отправили приглашение в группу", 3000);
		return true;
	}

	public bool TryDisbandment(ExtPlayer player)
	{
		if (!GetCrewMember(player.GetUUID(), out CrewMember crewMember))
		{
			return false;
		}
		if (crewMember.Access != CrewAccess.Leader)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не лидер группы", 3000);
			return false;
		}
		ActionToPlayers((ExtPlayer target) =>
		{
			if (target.GetSessionData() != null && GetCrewMember(target.GetUUID(), out CrewMember crewMember2))
			{
				if (target.SessionData != null)
				{
					target.SessionData.CrewSession.CrewId = -1;
				}
				if (target != player)
				{
					Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Лидер расформировал группу", 3000);
				}
				ClientEvents.e_dev_crew_system_update_group(target);
				crewMember2.UpdateVariables(target, isRemove: true);
			}
		});
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно расформировали группу", 3000);
		Manager.DeleteCrew(Id);
		return true;
	}

	public void Update()
	{
		ExtPlayer[] players = GetPlayers();
		if (players.Length != 0)
		{
			ClientEvents.e_dev_crew_system_update_groupToPlayers(players, EventJson.Of(EventJson.From<EDevCrewSystemUpdateGroupA0Payload>(this)));
		}
	}

	public ExtPlayer[] GetPlayers()
	{
		return (from x in Members.Values
			select x.Player into x
			where x != null
			select x).Cast<ExtPlayer>().ToArray();
	}

	public void ActionToPlayers(Action<ExtPlayer> action, ExtPlayer? ignoreEntity = null)
	{
		ExtPlayer[] players = GetPlayers();
		if (players.Length == 0)
		{
			return;
		}
		ExtPlayer[] array = players;
		foreach (ExtPlayer extPlayer in array)
		{
			if (!(extPlayer == ignoreEntity))
			{
				action(extPlayer);
			}
		}
	}
}
