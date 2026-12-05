using System;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace.Methods;

public class DeleteLot : Script
{
	[CustomEvent("server.marketPlace.delete_lot")]
	public static void On(ExtPlayer player, int id)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_delete_lotArgs.TryParse(new object[1] { id }, out var dto, out var _))
			{
				return;
			}
			id = dto.A0;
			if (player == null || !Main.SafeEntityExists(player) || Admin.IsServerStoping || id <= 0)
			{
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(id);
			if (marketItem == null || marketItem.Owner != player.GetUUID())
			{
				return;
			}
			int lotId = id;
			Manager.WithUserProfile(player, () =>
			{
				if (Main.SafeEntityExists(player))
				{
					MarketItem marketItem2 = Manager.GetMarketItem(lotId);
					if (marketItem2 != null && marketItem2.Owner == player.GetUUID())
					{
						if (marketItem2.ActivePurchaseId.HasValue)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
						}
						else
						{
							long num = 0L;
							if (marketItem2.Type == LotType.Item)
							{
								num = (Manager.Config?.App?.RemoveLotPrice).GetValueOrDefault();
								if (num <= 0)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка системы", 3000);
									return;
								}
							}
							int uuid = player.GetUUID();
							int rowVersion = marketItem2.RowVersion;
							long fee = num;
							string lotTypeName = marketItem2.Type.ToString();
							if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
							{
								if (!Admin.IsServerStoping)
								{
									MarketplaceListingStore.LotLifecycleResult result = await MarketplaceListingStore.TryCommitDeleteLotAsync(lotId, uuid, rowVersion, fee, restoreToStorage: true).ConfigureAwait(continueOnCapturedContext: false);
									if (!result.Ok && result.Fail == MarketplaceListingStore.LotLifecycleFail.VersionConflict && result.CurrentRowVersion >= 0 && result.CurrentRowVersion != rowVersion)
									{
										await Trigger.RunOnMainThreadAsync(() =>
										{
											if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null)
											{
												value.RowVersion = result.CurrentRowVersion;
											}
										}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 87).ConfigureAwait(continueOnCapturedContext: false);
										result = await MarketplaceListingStore.TryCommitDeleteLotAsync(lotId, uuid, result.CurrentRowVersion, fee, restoreToStorage: true).ConfigureAwait(continueOnCapturedContext: false);
									}
									await Trigger.RunOnMainThreadAsync(() =>
									{
										if (!result.Ok)
										{
											ApplyDeleteFailToMemory(lotId, result);
											if (Main.SafeEntityExists(player))
											{
												NotifyDeleteFail(player, result, fee);
											}
										}
										else if (Main.SafeEntityExists(player))
										{
											MarketPlaceLogging.LogDelete(player, lotId, lotTypeName, fee);
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Объявление успешно удалено", 3000);
										}
									}, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 98).ConfigureAwait(continueOnCapturedContext: false);
								}
							}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "On", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 74) != TaskQueueAdmitResult.Accepted && Main.SafeEntityExists(player))
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
							}
						}
					}
				}
			}, () =>
			{
				if (Main.SafeEntityExists(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить профиль склада, попробуйте ещё раз", 3000);
				}
			});
		}
		catch (Exception ex)
		{
			Console.WriteLine("Market DeleteLot Error: " + ex.Message);
		}
	}

	[CustomEvent("server.marketPlace.admin_delete_lot")]
	public static void AdminDeleteLot(ExtPlayer player, int id, string reason)
	{
		try
		{
			if (!InboundArgs.server_marketPlace_admin_delete_lotArgs.TryParse(new object[2] { id, reason }, out var dto, out var _))
			{
				return;
			}
			id = dto.A0;
			reason = dto.A1;
			if (player == null || !Main.SafeEntityExists(player) || !player.IsCharacterData() || Admin.IsServerStoping)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !CommandsAccess.RankAtLeast(characterData.AdminLVL, "marketplace_panel"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (id <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный ID объявления", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(reason))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите причину удаления", 3000);
				return;
			}
			MarketItem marketItem = Manager.GetMarketItem(id);
			if (marketItem == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление не найдено", 3000);
				return;
			}
			if (marketItem.ActivePurchaseId.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
				return;
			}
			int ownerUuid = marketItem.Owner;
			int lotId = id;
			string deleteReason = reason;
			int rowVersion = marketItem.RowVersion;
			string lotTypeName = marketItem.Type.ToString();
			if (ownerUuid <= 0)
			{
				RunCommit();
				return;
			}
			Manager.WithProfile(ownerUuid, RunCommit, () =>
			{
				if (Main.SafeEntityExists(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить профиль владельца, попробуйте ещё раз", 3000);
				}
			});
			void RunCommit()
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					if (!Admin.IsServerStoping)
					{
						int actor = ((ownerUuid > 0) ? ownerUuid : player.GetUUID());
						MarketplaceListingStore.LotLifecycleResult result = await MarketplaceListingStore.TryCommitDeleteLotAsync(lotId, actor, rowVersion, 0L, restoreToStorage: true).ConfigureAwait(continueOnCapturedContext: false);
						if (!result.Ok && result.Fail == MarketplaceListingStore.LotLifecycleFail.VersionConflict && result.CurrentRowVersion >= 0 && result.CurrentRowVersion != rowVersion)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null)
								{
									value.RowVersion = result.CurrentRowVersion;
								}
							}, "AdminDeleteLot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 204).ConfigureAwait(continueOnCapturedContext: false);
							result = await MarketplaceListingStore.TryCommitDeleteLotAsync(lotId, actor, result.CurrentRowVersion, 0L, restoreToStorage: true).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Main.SafeEntityExists(player))
							{
								if (!result.Ok)
								{
									ApplyDeleteFailToMemory(lotId, result);
									NotifyDeleteFail(player, result, 0L);
								}
								else
								{
									MarketPlaceLogging.LogDelete(player, lotId, lotTypeName, 0L);
									if (ownerUuid > 0)
									{
										ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
										if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
										{
											ClientEvents.client_marketPlace_adminDeleted(playerByUUID, lotId, deleteReason);
											Notify.Send(playerByUUID, NotifyType.Alert, NotifyPosition.BottomCenter, "Ваше объявление удалено администратором. Причина: " + deleteReason, 5000);
										}
									}
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Объявление удалено администратором", 3000);
								}
							}
						}, "AdminDeleteLot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 216).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AdminDeleteLot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Methods\\DeleteLot.cs", 189) != TaskQueueAdmitResult.Accepted && Main.SafeEntityExists(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Market AdminDeleteLot Error: " + ex.Message);
			if (player != null && Main.SafeEntityExists(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при удалении объявления", 3000);
			}
		}
	}

	private static void ApplyDeleteFailToMemory(int lotId, MarketplaceListingStore.LotLifecycleResult result)
	{
		if (Manager.MarketItems.TryGetValue(lotId, out MarketItem value) && value != null && result.CurrentRowVersion >= 0)
		{
			value.RowVersion = result.CurrentRowVersion;
		}
	}

	private static void NotifyDeleteFail(ExtPlayer player, MarketplaceListingStore.LotLifecycleResult result, long fee)
	{
		switch (result.Fail)
		{
		case MarketplaceListingStore.LotLifecycleFail.Busy:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Лот находится в процессе покупки", 3000);
			break;
		case MarketplaceListingStore.LotLifecycleFail.InsufficientFunds:
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (fee > 0) ? $"Недостаточно средств ({fee}$)" : "Недостаточно средств", 3000);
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
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять объявление, попробуйте ещё раз", 3000);
			break;
		}
	}
}
