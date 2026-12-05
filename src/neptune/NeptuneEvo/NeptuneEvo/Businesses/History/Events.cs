using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Atms.History;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.History;

public class Events : Script
{
	private static readonly nLog Log = new nLog("Businesses.History.Events");

	[CustomEvent("server.phone.business.loadStats")]
	public void LoadStats(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int bizId = sessionData.SelectData.SelectedBiz;
		if (player.GetCharacterData() != null)
		{
			if (!BusinessManager.IsBizOwner(player, bizId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Repository.GetHistory(player, bizId);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LoadStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\History\\Events.cs", 36) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("business GetHistory SetDefaultTask admit rejected");
			}
		}
	}

	[CustomEvent("server.phone.business.loadHistoryPage")]
	public void LoadHistoryPage(ExtPlayer player, string period, int offset, int limit)
	{
		if (!InboundArgs.server_phone_business_loadHistoryPageArgs.TryParse(new object[3] { period, offset, limit }, out var dto, out var _))
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Repository.SendEmptyHistoryPage(player, period, offset);
			return;
		}
		period = (string.IsNullOrWhiteSpace(dto.A0) ? "today" : dto.A0);
		offset = dto.A1;
		limit = dto.A2;
		if (sessionData.SelectData.SelectedBiz > 0)
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await Repository.GetHistoryPage(player, period, offset, limit);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LoadHistoryPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\History\\Events.cs", 63) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("business GetHistoryPage SetDefaultTask admit rejected");
			}
		}
		else if (sessionData.SelectData.SelectedAtm > 0)
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Atms.History.Repository.GetHistoryPage(player, period, offset, limit);
			}, -1, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "LoadHistoryPage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\History\\Events.cs", 71) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("atm GetHistoryPage SetDefaultTask admit rejected");
			}
		}
		else
		{
			Repository.SendEmptyHistoryPage(player, period, offset);
		}
	}
}
