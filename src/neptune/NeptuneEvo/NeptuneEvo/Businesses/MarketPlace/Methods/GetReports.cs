using System;
using System.Collections.Generic;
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
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class GetReports : Script
{
	[CustomEvent("server.marketPlace.getReports")]
	public static void On(ExtPlayer player)
	{
		if (!(player == null) && Main.SafeEntityExists(player) && player.IsCharacterData())
		{
			CharacterData expectedCharacter = player.GetCharacterData();
			SessionData expectedSession = player.GetSessionData();
			if (expectedCharacter == null || !CommandsAccess.RankAtLeast(expectedCharacter.AdminLVL, "marketplace_panel"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			}
			else if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				string json = null;
				int reportCount = 0;
				try
				{
					List<MarketPlaceReport> list = await MarketPlaceReport.ReadPendingAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					reportCount = list.Count;
					json = JsonConvert.SerializeObject(list, JsonDefaults.Apply(new JsonSerializerSettings
					{
						NullValueHandling = NullValueHandling.Ignore,
						Formatting = Formatting.None,
						DateFormatHandling = DateFormatHandling.IsoDateFormat,
						DateTimeZoneHandling = DateTimeZoneHandling.RoundtripKind
					}));
				}
				catch (Exception ex)
				{
					Console.WriteLine("Market GetReports failure type=" + ex.GetType().Name);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.SafeEntityExists(live) && live.GetSessionData() == expectedSession && live.GetCharacterData() == expectedCharacter && CommandsAccess.RankAtLeast(expectedCharacter.AdminLVL, "marketplace_panel"))
					{
						if (json == null)
						{
							Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить жалобы. Попробуйте позже", 3000);
						}
						else
						{
							ClientEvents.client_marketPlace_resolveReports(live, json);
							if (reportCount == 100)
							{
								Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, "Показаны 100 старейших жалоб. Обработайте их и обновите список", 5000);
							}
						}
					}
				}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\GetReports.cs", 48).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\GetReports.cs", 29) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте позже", 3000);
			}
		}
	}
}
