using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Classes;
using NeptuneEvo.Organizations.CrewSystem.Configs;
using NeptuneEvo.Organizations.CrewSystem.Extensions;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Organizations.CrewSystem;

public class Manager
{
	public static CrewConfig Config = new CrewConfig();

	public static ConcurrentDictionary<int, Crew> Pool = new ConcurrentDictionary<int, Crew>();

	public static void LoadPlayer(ExtPlayer player)
	{
		GetPlayerCrew(player)?.Subscribe(player);
	}

	public static void PlayerAcceptInvite(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (player.GetPlayerCrew(out Crew _))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уже состоите в группе!", 3000);
			return;
		}
		ExtPlayer extPlayer = sessionData.RequestData.From;
		sessionData.RequestData = new RequestData();
		if ((object)extPlayer != null && extPlayer.GetSessionData() != null)
		{
			if (!extPlayer.GetPlayerCrew(out Crew crew2) || crew2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка подключения к группе!", 3000);
			}
			else if (crew2.Subscribe(player) != null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно вступили в группу", 3000);
			}
		}
	}

	public static void PlayerDenyInvite(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			ExtPlayer extPlayer = sessionData.RequestData.From;
			sessionData.RequestData = new RequestData();
			if ((object)extPlayer != null)
			{
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок отказался от предложения вступить в группу", 3000);
			}
		}
	}

	public static bool GetCrew(int id, [NotNullWhen(true)] out Crew? crew)
	{
		return Pool.TryGetValue(id, out crew);
	}

	public static Crew? GetPlayerCrew(ExtPlayer player)
	{
		if (!player.IsCharacterData())
		{
			return null;
		}
		return Pool.Values.ToList().Find((Crew x) => x.Members.ContainsKey(player.GetUUID()));
	}

	public static string GenerateCrewInviteCode()
	{
		IEnumerable<string> source = Pool.Values.Select((Crew x) => x.InviteCode);
		int num = 0;
		string text = Generate();
		while (source.Contains(text) && num <= 35)
		{
			text = Generate();
			num++;
			if (num <= 35)
			{
				text = string.Empty;
			}
		}
		return text.ToString();
		static string Generate()
		{
			StringBuilder stringBuilder = new StringBuilder(Config.InvitedCodeLength);
			for (int i = 0; i < Config.InvitedCodeLength; i++)
			{
				int index = ThreadSafeRandom.Next(Config.InvitedCodePattern.Length);
				stringBuilder.Append(Config.InvitedCodePattern[index]);
			}
			return stringBuilder.ToString();
		}
	}

	public static void DeleteCrew(int id)
	{
		if (Pool.TryRemove(id, out Crew value))
		{
			value.Members.Clear();
		}
	}

	public static int GenerateId()
	{
		if (Pool.Count != 0)
		{
			return Pool.Keys.Max() + 1;
		}
		return 1;
	}
}
