using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class MarkReportProcessed : Script
{
	[CustomEvent("server.marketPlace.markReportProcessed")]
	public static void On(ExtPlayer player, int reportId)
	{
		if (!InboundArgs.server_marketPlace_markReportProcessedArgs.TryParse(new object[1] { reportId }, out var dto, out var _))
		{
			return;
		}
		reportId = dto.A0;
		try
		{
			if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !CommandsAccess.RankAtLeast(characterData.AdminLVL, "marketplace_panel"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (reportId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный ID жалобы", 3000);
				return;
			}
			SessionData expectedSession = player.GetSessionData();
			CharacterData expectedCharacter = characterData;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				ReportProcessResult? result = null;
				try
				{
					result = await MarketPlaceReport.MarkAsProcessed(reportId, expectedCharacter.UUID, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex2)
				{
					Console.WriteLine("Market MarkReportProcessed failure type=" + ex2.GetType().Name);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.SafeEntityExists(live) && live.GetSessionData() == expectedSession && live.GetCharacterData() == expectedCharacter)
					{
						string msg = ((result == ReportProcessResult.Changed) ? "Жалоба отмечена как обработанная" : ((result == ReportProcessResult.AlreadyProcessed) ? "Жалоба уже обработана" : ((result == ReportProcessResult.NotFound) ? "Жалоба не найдена" : "Не удалось подтвердить обработку жалобы. Обновите список")));
						Notify.Send(live, (result == ReportProcessResult.Changed) ? NotifyType.Success : NotifyType.Warning, NotifyPosition.BottomCenter, msg, 3000);
					}
				}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarkReportProcessed.cs", 51).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\MarkReportProcessed.cs", 46) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте позже", 3000);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Market MarkReportProcessed Error: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при обработке жалобы", 3000);
		}
	}
}
