using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Organizations.CrewSystem.Extensions;
using Redage.SDK;

namespace NeptuneEvo.Organizations.CrewSystem;

public class Controller : Script
{
	[CustomEvent("e-dev.crew-system.create")]
	public void CreateCrew(ExtPlayer player)
	{
		if (player.GetPlayerCrew(out Crew _))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уже состоите в группе!", 3000);
			return;
		}
		string text = Manager.GenerateCrewInviteCode();
		if (text == string.Empty)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка создания группы!", 3000);
			return;
		}
		int num = Manager.GenerateId();
		Crew crew2 = new Crew(num, text);
		Manager.Pool.TryAdd(num, crew2);
		crew2.Subscribe(player, isLeader: true);
	}

	[CustomEvent("e-dev.crew-system.enter-code")]
	public void EnterCode(ExtPlayer player, string inviteCode)
	{
		if (!InboundArgs.e_dev_crew_system_enter_codeArgs.TryParse(new object[1] { inviteCode }, out var dto, out var _))
		{
			return;
		}
		inviteCode = dto.A0;
		if (player.GetPlayerCrew(out Crew _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже состоите в группе!", 3000);
			return;
		}
		Manager.Pool.Values.ToList().Find((Crew x) => x.InviteCode == inviteCode)?.Subscribe(player);
	}

	[CustomEvent("e-dev.crew-system.leave")]
	public void Leave(ExtPlayer player)
	{
		if (player.GetPlayerCrew(out Crew crew))
		{
			crew.UnSubscribe(player.GetUUID());
		}
	}

	[CustomEvent("e-dev.crew-system.disbandment")]
	public void Disbandment(ExtPlayer player)
	{
		if (player.GetPlayerCrew(out Crew crew))
		{
			crew.TryDisbandment(player);
		}
	}

	[CustomEvent("e-dev.crew-system.set-commander")]
	public void SetCommander(ExtPlayer player, int uuid)
	{
		if (InboundArgs.e_dev_crew_system_set_commanderArgs.TryParse(new object[1] { uuid }, out var dto, out var _))
		{
			uuid = dto.A0;
			if (player.GetPlayerCrew(out Crew crew))
			{
				crew.TrySetMemberCommander(player, uuid);
			}
		}
	}

	[CustomEvent("e-dev.crew-system.set-leader")]
	public void SetLeader(ExtPlayer player, int uuid)
	{
		if (InboundArgs.e_dev_crew_system_set_leaderArgs.TryParse(new object[1] { uuid }, out var dto, out var _))
		{
			uuid = dto.A0;
			if (player.GetPlayerCrew(out Crew crew))
			{
				crew.TrySetMemberLeader(player, uuid);
			}
		}
	}

	[CustomEvent("e-dev.crew-system.kick")]
	public void Kick(ExtPlayer player, int uuid)
	{
		if (InboundArgs.e_dev_crew_system_kickArgs.TryParse(new object[1] { uuid }, out var dto, out var _))
		{
			uuid = dto.A0;
			if (player.GetPlayerCrew(out Crew crew))
			{
				crew.TryKickMember(player, uuid);
			}
		}
	}

	[CustomEvent("e-dev.crew-system.invite")]
	public void Invite(ExtPlayer player, string strId)
	{
		if (!InboundArgs.e_dev_crew_system_inviteArgs.TryParse(new object[1] { strId }, out var dto, out var _))
		{
			return;
		}
		strId = dto.A0;
		if (!player.GetPlayerCrew(out Crew crew))
		{
			return;
		}
		if (!int.TryParse(strId, out var result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Введите корректный статический Id игрока", 3000);
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(result);
		if (playerByUUID != null)
		{
			crew.TryInvitePlayer(player, playerByUUID);
		}
	}

	[CustomEvent("e-dev.crew-system.change-invited-code")]
	public void ChangeInviteCode(ExtPlayer player)
	{
		if (player.GetPlayerCrew(out Crew crew))
		{
			crew.TryChangeInviteCode(player);
		}
	}
}
