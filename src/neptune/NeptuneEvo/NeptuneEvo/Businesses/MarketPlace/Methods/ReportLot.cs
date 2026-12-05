using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class ReportLot : Script
{
	[CustomEvent("server.marketPlace.report")]
	public static void On(ExtPlayer player, int lotId, string description)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_reportArgs.TryParse(new object[2] { lotId, description }, out var dto, out var _))
			{
				return;
			}
			lotId = dto.A0;
			description = dto.A1;
			if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (lotId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный ID объявления", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(description))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Опишите проблему", 3000);
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(lotId);
			if (marketItem == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление не найдено", 3000);
				return;
			}
			if (marketItem.Owner == characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя пожаловаться на своё объявление", 3000);
				return;
			}
			if (Manager.ReportCooldowns.TryGetValue(characterData.UUID, out var value))
			{
				int num = 3600;
				double totalSeconds = (DateTime.Now - value).TotalSeconds;
				if (totalSeconds < (double)num)
				{
					int num2 = (int)((double)num - totalSeconds);
					int num3 = num2 / 60;
					int num4 = num2 % 60;
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Подождите {num3}м {num4}с перед следующей жалобой", 3000);
					return;
				}
			}
			DateTime requestedAt = DateTime.Now;
			Manager.ReportCooldowns.AddOrUpdate(characterData.UUID, requestedAt, (int key, DateTime oldValue) => requestedAt);
			string reporterName = player.Name;
			int reporterUuid = characterData.UUID;
			string lotType = marketItem.Type.ToString();
			string reportDescription = description.Trim();
			SessionData expectedSession = player.GetSessionData();
			CharacterData expectedCharacter = characterData;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				bool saved = false;
				try
				{
					await MarketPlaceReport.LogAsync(reporterUuid, reporterName, lotId, lotType, reportDescription, ct).ConfigureAwait(continueOnCapturedContext: false);
					saved = true;
				}
				catch (Exception ex2)
				{
					Console.WriteLine("Market ReportLot failure type=" + ex2.GetType().Name);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.SafeEntityExists(live) && live.GetSessionData() == expectedSession && live.GetCharacterData() == expectedCharacter)
					{
						Notify.Send(live, (!saved) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, saved ? "Жалоба отправлена" : "Не удалось подтвердить отправку жалобы", 3000);
					}
				}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\ReportLot.cs", 95).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\ReportLot.cs", 86) != TaskQueueAdmitResult.Accepted)
			{
				((ICollection<KeyValuePair<int, DateTime>>)Manager.ReportCooldowns).Remove(new KeyValuePair<int, DateTime>(reporterUuid, requestedAt));
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте позже", 3000);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Market ReportLot Error: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при отправке жалобы", 3000);
		}
	}
}
