using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class Prolong : Script
{
	[CustomEvent("server.marketPlace.prolong")]
	public static void On(ExtPlayer player, int id, int hours, string paymentType)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_prolongArgs.TryParse(new object[3] { id, hours, paymentType }, out var dto, out var _))
			{
				return;
			}
			id = dto.A0;
			hours = dto.A1;
			paymentType = dto.A2;
			if (player == null || !Main.SafeEntityExists(player) || Admin.IsServerStoping)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (id <= 0 || hours <= 0 || hours > 720)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные параметры запроса", 3000);
				return;
			}
			if (paymentType != "Card")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Оплата наличными недоступна! Используйте карту.", 3000);
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(id);
			if (marketItem == null || marketItem.Owner != player.GetUUID())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот не найден или вы не владелец", 3000);
				return;
			}
			if (marketItem.ActivePurchaseId.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
				return;
			}
			long commission = Commission.Get(marketItem.Type, marketItem.Cost, hours, 1);
			if (commission <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчета комиссии", 3000);
				return;
			}
			LotType lotType = marketItem.Type;
			int rowVersion = marketItem.RowVersion;
			int bankId = characterData.Bank;
			int addHours = hours;
			int playerUuid = characterData.UUID;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				if (!Admin.IsServerStoping)
				{
					MarketplaceListingStore.LotMutationResult result = await MarketplaceListingStore.TryCommitLotMutationAsync("prolong", id, playerUuid, rowVersion, bankId, commission, new MarketplaceListingStore.LotMutation
					{
						AddHours = addHours
					}).ConfigureAwait(continueOnCapturedContext: false);
					if (!result.Ok && result.Fail == MarketplaceListingStore.LotLifecycleFail.VersionConflict && result.CurrentRowVersion >= 0 && result.CurrentRowVersion != rowVersion)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Manager.MarketItems.TryGetValue(id, out MarketItem value) && value != null)
							{
								value.RowVersion = result.CurrentRowVersion;
							}
						}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Prolong.cs", 95).ConfigureAwait(continueOnCapturedContext: false);
						result = await MarketplaceListingStore.TryCommitLotMutationAsync("prolong", id, playerUuid, result.CurrentRowVersion, bankId, commission, new MarketplaceListingStore.LotMutation
						{
							AddHours = addHours
						}).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!result.Ok)
						{
							if (result.CurrentRowVersion >= 0 && Manager.MarketItems.TryGetValue(id, out MarketItem value) && value != null)
							{
								value.RowVersion = result.CurrentRowVersion;
							}
							if (Main.SafeEntityExists(live))
							{
								NotifyProlongFail(live, result.Fail, commission);
							}
						}
						else
						{
							MarketplaceListingStore.ProjectLotMutation(id, result.LotPayloadJson, result.RowVersion);
							if (Main.SafeEntityExists(live))
							{
								MarketPlaceLogging.LogProlong(live, id, lotType.ToString(), commission, addHours);
							}
						}
					}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Prolong.cs", 108).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\Prolong.cs", 80) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка системы", 3000);
		}
	}

	private static void NotifyProlongFail(ExtPlayer player, MarketplaceListingStore.LotLifecycleFail fail, long fee)
	{
		switch (fail)
		{
		case MarketplaceListingStore.LotLifecycleFail.Busy:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.InsufficientFunds:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.VersionConflict:
		case MarketplaceListingStore.LotLifecycleFail.DeleteConflict:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление изменилось, попробуйте ещё раз", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.NotFound:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление не найдено", 3000);
			break;
		default:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось продлить объявление, попробуйте ещё раз", 3000);
			break;
		}
	}
}
