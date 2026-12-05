using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class EditLot : Script
{
	private const int MaxCommentLength = 200;

	private const int MaxTitleLength = 100;

	private const long MinPrice = 1L;

	private const long MaxPrice = 999999999999L;

	private static readonly Regex SafeStringRegex = new Regex("^[a-zA-Zа-яА-Я0-9\\s.,!?@#\\$%&\\*\\(\\)\\-_+=:;'\"<>\\/\\\\\\[\\]\\{\\}\\|~`]+$", RegexOptions.Compiled);

	[CustomEvent("server.marketPlace.edit_lot")]
	public static void On(ExtPlayer player, int lotId, string comment, string title, long price, string photosJson = "[]")
	{
		try
		{
			if (!InboundArgs.server_marketPlace_edit_lotArgs.TryParse(new object[5] { lotId, comment, title, price, photosJson }, out var dto, out var _))
			{
				return;
			}
			lotId = dto.A0;
			comment = dto.A1;
			title = dto.A2;
			price = dto.A3;
			photosJson = dto.A4 ?? "[]";
			if (player == null || !Main.SafeEntityExists(player) || Admin.IsServerStoping)
			{
				return;
			}
			if (!player.GetMarketPlaceSession(out AppSession _))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Сессия маркетплейса не найдена", 3000);
				return;
			}
			if (lotId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Неверный ID лота", 3000);
				return;
			}
			string text = SanitizeString(comment, 200);
			if (text == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Комментарий содержит недопустимые символы", 3000);
				return;
			}
			comment = text;
			string text2 = SanitizeString(title, 100);
			if (text2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Заголовок содержит недопустимые символы", 3000);
				return;
			}
			title = text2;
			if (price < 1 || price > 999999999999L)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Ошибка: Цена должна быть от {1L:N0} до {999999999999L:N0}", 3000);
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(lotId);
			if (marketItem == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Лот не найден", 3000);
			}
			else
			{
				if ((marketItem.Type == LotType.Item || marketItem.Type == LotType.Clothes) && ListingPriceCaps.TryParseItemIdFromLotData(marketItem.Data, out var itemId) && ListingPriceCaps.RejectIfOverCap(player, itemId, price))
				{
					return;
				}
				if (marketItem.ActivePurchaseId.HasValue)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
					return;
				}
				int playerUuid = player.GetUUID();
				if (marketItem.Owner != playerUuid)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка: Вы не являетесь владельцем этого лота", 3000);
					return;
				}
				long oldPrice = marketItem.Cost;
				List<string> list = ((marketItem.Photos != null) ? new List<string>(marketItem.Photos) : new List<string>());
				List<string> list2 = new List<string>();
				try
				{
					if (!string.IsNullOrEmpty(photosJson) && photosJson != "[]" && JsonText.LooksLikeJson(photosJson))
					{
						list2 = JsonConvert.DeserializeObject<List<string>>(photosJson) ?? new List<string>();
					}
				}
				catch
				{
					list2 = new List<string>();
				}
				if (list != null && list.Count > 0)
				{
					foreach (string item in list.Except(list2 ?? new List<string>()).ToList())
					{
						if (!string.IsNullOrEmpty(item) && item.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
						{
							ImageDeleteHelper.DeleteImage(item);
						}
					}
				}
				long extraCommission = 0L;
				if (price > oldPrice)
				{
					int hours = (int)Math.Max(1.0, (marketItem.EndDate - DateTime.Now).TotalHours);
					int count = 1;
					if (marketItem.Type == LotType.Item || marketItem.Type == LotType.Clothes)
					{
						string[] array = marketItem.Data?.Split("@@") ?? Array.Empty<string>();
						if (array.Length >= 2 && int.TryParse(array[1], out var result))
						{
							count = result;
						}
					}
					extraCommission = Math.Max(0L, Commission.Get(marketItem.Type, price - oldPrice, hours, count));
				}
				int bankId = player.GetCharacterData()?.Bank ?? 0;
				if (extraCommission > 0 && bankId <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств для комиссии", 3000);
					return;
				}
				LotType lotType = marketItem.Type;
				int rowVersion = marketItem.RowVersion;
				string changes = $"Comment: {comment}, Price: {oldPrice} -> {price}";
				if (lotType == LotType.Service)
				{
					changes = changes + ", Title: " + title;
				}
				changes += $", Photos: {list2?.Count ?? 0}";
				MarketplaceListingStore.LotMutation mutation = new MarketplaceListingStore.LotMutation
				{
					Cost = price,
					Comment = comment,
					Photos = list2,
					Data = ((lotType == LotType.Service) ? title : null)
				};
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						MarketplaceListingStore.LotMutationResult result2 = await MarketplaceListingStore.TryCommitLotMutationAsync("edit", lotId, playerUuid, rowVersion, bankId, extraCommission, mutation).ConfigureAwait(continueOnCapturedContext: false);
						if (!result2.Ok && result2.Fail == MarketplaceListingStore.LotLifecycleFail.VersionConflict && result2.CurrentRowVersion >= 0 && result2.CurrentRowVersion != rowVersion)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null)
								{
									value.RowVersion = result2.CurrentRowVersion;
								}
							}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\EditLot.cs", 202).ConfigureAwait(continueOnCapturedContext: false);
							result2 = await MarketplaceListingStore.TryCommitLotMutationAsync("edit", lotId, playerUuid, result2.CurrentRowVersion, bankId, extraCommission, mutation).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!result2.Ok)
							{
								if (result2.CurrentRowVersion >= 0 && Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null)
								{
									value.RowVersion = result2.CurrentRowVersion;
								}
								if (Main.SafeEntityExists(player))
								{
									NotifyMutationFail(player, result2.Fail, extraCommission);
								}
							}
							else
							{
								MarketplaceListingStore.ProjectLotMutation(lotId, result2.LotPayloadJson, result2.RowVersion);
								if (Main.SafeEntityExists(player))
								{
									MarketPlaceLogging.LogEdit(player, lotId, lotType.ToString(), oldPrice, price, changes);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Объявление успешно обновлено!", 3000);
								}
							}
						}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\EditLot.cs", 214).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\EditLot.cs", 188) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("MarketPlace EditLot error: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла ошибка при обновлении объявления", 3000);
		}
	}

	private static string? SanitizeString(string input, int maxLength)
	{
		if (string.IsNullOrEmpty(input))
		{
			return string.Empty;
		}
		input = ((input.Length > maxLength) ? input.Substring(0, maxLength) : input);
		if (!SafeStringRegex.IsMatch(input))
		{
			return null;
		}
		return input;
	}

	private static void NotifyMutationFail(ExtPlayer player, MarketplaceListingStore.LotLifecycleFail fail, long fee)
	{
		switch (fail)
		{
		case MarketplaceListingStore.LotLifecycleFail.Busy:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.InsufficientFunds:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (fee > 0) ? "Недостаточно средств для комиссии" : "Недостаточно средств", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.VersionConflict:
		case MarketplaceListingStore.LotLifecycleFail.DeleteConflict:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление изменилось, попробуйте ещё раз", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.NotFound:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление не найдено", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.WrongOwner:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не являетесь владельцем этого лота", 3000);
			break;
		default:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось обновить объявление, попробуйте ещё раз", 3000);
			break;
		}
	}
}
