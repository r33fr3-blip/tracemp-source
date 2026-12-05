using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Businesses.MarketPlace.Auction;
using NeptuneEvo.Businesses.MarketPlace.Auction.Classes;
using NeptuneEvo.Businesses.MarketPlace.Classes;
using NeptuneEvo.Businesses.MarketPlace.Enums;
using NeptuneEvo.Businesses.MarketPlace.Extensions;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using Redage.SDK;

namespace NeptuneEvo.Businesses.MarketPlace;

public class Commands : Script
{
	[Command("removelotfromauction", Alias = "Используйте: /removelotfromauction [house | biz | atm] [id]")]
	public static void RemoveLotFromAuction(ExtPlayer player, string propertyType, int id)
	{
		if (CommandsAccess.CanUseCmd(player, "removelotfromauction"))
		{
			LotType lotType = propertyType switch
			{
				"atm" => LotType.Atm, 
				"biz" => LotType.Business, 
				"house" => LotType.House, 
				_ => LotType.None, 
			};
			AuctionItem auction;
			if (lotType == LotType.None)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такого типа имущества не существует на аукционе!", 3000);
			}
			else if (!AuctionManager.TryGetAuctionByTypeData(lotType, id.ToString(), out auction) || auction == null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Имущества типа {propertyType} #{id} не выставлен на аукционе", 3000);
			}
			else if (!AuctionManager.DeleteAuctionItem(auction))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось снять имущество с аукциона", 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно удалили имущество с аукциона! Ставка возвращена.", 3000);
			}
		}
	}

	[Command("setauctiontime", Alias = "Используйте: /setauctiontime [house | biz | atm] [id] [minutes]")]
	public static void SetAuctionTime(ExtPlayer player, string propertyType, int id, int minutes)
	{
		if (!CommandsAccess.CanUseCmd(player, "setauctiontime"))
		{
			return;
		}
		if (minutes < 1)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Минимум 1 минута", 3000);
			return;
		}
		LotType lotType = propertyType switch
		{
			"atm" => LotType.Atm, 
			"biz" => LotType.Business, 
			"house" => LotType.House, 
			_ => LotType.None, 
		};
		if (lotType == LotType.None)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Такого типа имущества не существует на аукционе!", 3000);
			return;
		}
		if (!AuctionManager.TryGetAuctionByTypeData(lotType, id.ToString(), out AuctionItem auctionItem) || auctionItem == null)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Имущества типа {propertyType} #{id} не выставлен на аукционе", 3000);
			return;
		}
		int auctionId = auctionItem.Id;
		int auctionType = (int)auctionItem.Type;
		string auctionData = auctionItem.Data ?? "";
		DateTime requestedEnd = DateTime.Now.AddMinutes(minutes);
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		DateTime previousEnd;
		lock (Manager.GetAuctionLotLock(auctionId))
		{
			previousEnd = auctionItem.EndDate;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				bool changed = await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Auction(auctionId) }, async () =>
				{
					using MySqlCommand command = new MySqlCommand("UPDATE `e-dev_marketplace-auction` SET `endDate`=@end WHERE `id`=@id AND `type`=@type AND `data`=@data AND `settlement_status`=@status AND `endDate`=@oldEnd");
					command.Parameters.AddWithValue("@end", requestedEnd.ToString("s"));
					command.Parameters.AddWithValue("@id", auctionId);
					command.Parameters.AddWithValue("@type", auctionType);
					command.Parameters.AddWithValue("@data", auctionData);
					command.Parameters.AddWithValue("@status", "active");
					command.Parameters.AddWithValue("@oldEnd", previousEnd.ToString("s"));
					if (await MySQL.ExecuteAsync(command, ct, 30000, false).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						return false;
					}
					lock (Manager.GetAuctionLotLock(auctionId))
					{
						if (AuctionManager.AuctionItems.TryGetValue(auctionId, out AuctionItem value) && value == auctionItem && value.EndDate == previousEnd)
						{
							value.EndDate = requestedEnd;
							AuctionManager.NoteAuctionSchedule(value);
						}
					}
					return true;
				}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (changed)
					{
						Manager.UpdatePage("auction");
					}
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						Notify.Send(player2, (!changed) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, changed ? $"Вы успешно установили время на {minutes} мин." : "Аукцион изменился, повторите команду", 3000);
					}
				}, ct, "SetAuctionTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 124).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception arg)
			{
				Main.Log.Write($"SetAuctionTime auctionId={auctionId} Exception: {arg}", nLog.Type.Error);
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить время аукциона, повторите команду", 3000);
					}
				}, "SetAuctionTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 140);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetAuctionTime", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 93) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[Command("addpropretytoauction", Alias = "Используйте: /addpropretytoauction [house | biz | atm] [id]")]
	public static void AddPropertyToAuction(ExtPlayer player, string propertyType, int id)
	{
		if (!CommandsAccess.CanUseCmd(player, "addpropretytoauction"))
		{
			return;
		}
		Func<Task<bool>> create;
		switch (propertyType)
		{
		default:
			return;
		case "house":
		{
			House house = HouseManager.Houses.Find((House x) => x.ID == id);
			if (house == null || !house.CanBuyProperty(player) || house.ID == 7)
			{
				return;
			}
			if (house.IsOwned)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Кто-то владеет домом!", 3000);
				return;
			}
			create = () => AuctionManager.SetPropertyToAuctionAsync(house);
			break;
		}
		case "biz":
		{
			if (!BusinessManager.BizList.TryGetValue(id, out Business business) || !business.CanBuyProperty(player))
			{
				return;
			}
			if (business.IsOwner())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Кто-то владеет этим бизнесом!", 3000);
				return;
			}
			create = () => AuctionManager.SetPropertyToAuctionAsync(business);
			break;
		}
		case "atm":
		{
			AtmData atm = Repository.GetById((uint)id);
			if (atm == null || !atm.CanBuyProperty(player))
			{
				return;
			}
			if (atm.IsOwner())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Кто-то владеет этим банкоматом!", 3000);
				return;
			}
			create = () => AuctionManager.SetPropertyToAuctionAsync(atm);
			break;
		}
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool created = await create().ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (created)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы успешно добавили имущество типа {propertyType} #{id} на аукцион!", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Имущество уже на аукционе или расчёте", 3000);
				}
			}, "AddPropertyToAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 206).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AddPropertyToAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 203) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[Command("addallfreepropertytoauction", Alias = "Используйте: /addallfreepropertytoauction [house | biz | atm]")]
	public static void AddAllFreePropertyToAuction(ExtPlayer player, string propertyType)
	{
		if (!CommandsAccess.CanUseCmd(player, "addallfreepropertytoauction"))
		{
			return;
		}
		List<Func<Task<bool>>> createActions = new List<Func<Task<bool>>>();
		switch (propertyType)
		{
		default:
			return;
		case "house":
		{
			List<House> list3 = HouseManager.Houses.Where((House x) => x.Type != 7 && !x.IsOwned && !x.IsOnMarketplace()).ToList();
			if (!list3.Any())
			{
				return;
			}
			foreach (House house in list3)
			{
				createActions.Add(() => AuctionManager.SetPropertyToAuctionAsync(house));
			}
			break;
		}
		case "biz":
		{
			List<Business> list2 = BusinessManager.BizList.Values.Where((Business x) => !x.IsOwner() && !x.IsOnMarketplace()).ToList();
			if (!list2.Any())
			{
				return;
			}
			foreach (Business business in list2)
			{
				createActions.Add(() => AuctionManager.SetPropertyToAuctionAsync(business));
			}
			break;
		}
		case "atm":
		{
			List<AtmData> list = (from x in Repository.GetAll()
				where !x.IsOwner() && !x.IsOnMarketplace()
				select x).ToList();
			if (!list.Any())
			{
				return;
			}
			foreach (AtmData atm in list)
			{
				createActions.Add(() => AuctionManager.SetPropertyToAuctionAsync(atm));
			}
			break;
		}
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			int created = 0;
			foreach (Func<Task<bool>> item in createActions)
			{
				if (await item().ConfigureAwait(continueOnCapturedContext: false))
				{
					created++;
				}
			}
			int refused = createActions.Count - created;
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (created > 0 && refused == 0)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно добавили все свободное имущество типа " + propertyType + " на аукцион!", 3000);
				}
				else if (created > 0)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Добавлено {created}, пропущено (уже на аукционе/расчёте): {refused}", 5000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось добавить имущество на аукцион (уже на аукционе или расчёте)", 3000);
				}
			}, "AddAllFreePropertyToAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 270).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AddAllFreePropertyToAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\MarketPlace\\Commands.cs", 261) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[Command("mpsreconcile", Alias = "/mpsreconcile")]
	public static void MpsReconcile(ExtPlayer player)
	{
		if (CommandsAccess.CanUseCmd(player, "mpsreconcile"))
		{
			var (num, num2) = Manager.ReconcileAllProfilesPropertyStorage();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Reconcile: профилей {num}, удалено слотов {num2}", 5000);
		}
	}

	public static int DeleteAllPlayerLotsCore(int playerUUID)
	{
		int num = 0;
		try
		{
			foreach (MarketItem item in (from item in Manager.MarketItems.Values.ToList()
				where item.Owner == playerUUID
				select item).ToList())
			{
				try
				{
					if (Manager.DeleteMarketLot(item, LotDeleteMode.RemoveOnly))
					{
						num++;
					}
				}
				catch (Exception ex)
				{
					Console.WriteLine($"Ошибка при удалении лота ID {item.Id} для игрока {playerUUID}: {ex.Message}");
				}
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine("Критическая ошибка в DeleteAllPlayerLotsCore: " + ex2.Message);
		}
		return num;
	}

	public static void ClearPlayerFavourites(int playerUUID)
	{
		try
		{
			foreach (MarketItem item in Manager.MarketItems.Values.ToList())
			{
				if (item.Favourites != null && item.Favourites.Remove(playerUUID))
				{
					item.Save();
				}
			}
			foreach (AuctionItem item2 in AuctionManager.AuctionItems.Values.ToList())
			{
				lock (Manager.GetAuctionLotLock(item2.Id))
				{
					if (!AuctionManager.AuctionItems.ContainsKey(item2.Id) || item2.Favourites == null || !item2.Favourites.Remove(playerUUID))
					{
						continue;
					}
					goto IL_00c6;
				}
				IL_00c6:
				item2.Save();
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("ClearPlayerFavourites Exception: " + ex.Message);
		}
	}

	public static void ClearPlayerFavouritesAndBets(int playerUUID)
	{
		ClearPlayerFavourites(playerUUID);
	}
}
