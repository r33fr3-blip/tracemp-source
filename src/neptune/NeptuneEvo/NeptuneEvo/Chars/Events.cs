using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.MarketPlace.Configs;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Identity;
using NeptuneEvo.Inventory;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Forbes;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Chars.Events");

	private static readonly ConcurrentDictionary<int, DateTime> _lastInventoryUseTime = new ConcurrentDictionary<int, DateTime>();

	private static readonly Dictionary<int, DateTime> _lastBetTime1 = new Dictionary<int, DateTime>();

	[CustomEvent("server.character.trade")]
	public void TryTrade(ExtPlayer player, ExtPlayer? target, string type)
	{
		if (!InboundArgs.server_character_tradeArgs.TryParse(new object[2] { target, type }, out var dto, out var _) || !(dto.A0 is Entity entity))
		{
			return;
		}
		target = ExtPlayer.FromEntity(entity);
		if ((object)target == null || target == null)
		{
			return;
		}
		type = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || target == null || !target.Exists)
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 10f || player.Dimension != target.Dimension)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			if (DateTime.Now <= sessionData.RequestData.Time && sessionData.RequestData.IsRequested)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveActiveOrders), 3000);
				return;
			}
			if ((sessionData.SellItemData.Seller != null || sessionData.SellItemData.Buyer != null) && Repository.TradeGet(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantTrade), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || target.GetCharacterData() == null)
			{
				return;
			}
			if (PlayerOfferGate.IsBusy(sessionData2))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			if ((sessionData2.SellItemData.Seller != null || sessionData2.SellItemData.Buyer != null) && Repository.TradeGet(target))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
				return;
			}
			switch (type)
			{
			case "vehicle":
				if (VehicleManager.GetVehiclesCarCountToPlayer(player.GetCharacterData()?.UUID ?? 0) == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoCar), 3000);
					break;
				}
				if (VehicleManager.GetVehiclesCarCountToPlayer(target.GetCharacterData()?.UUID ?? 0) == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHaveNoCar), 3000);
					break;
				}
				if (!PlayerOfferGate.TryBeginRequest(target, "trade_vehicle", player))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWantTradeVeh), 5000);
				EventSys.SendCoolMsg(target, "Предложение", "Обмен", LangFunc.GetText(LangType.Ru, DataName.PersonWantTradeVeh) ?? "", "", 10000, player.GetOfferIdentityString());
				break;
			case "house":
				PropertyPickerHelper.BeginHousePick(player, "Выберите дом для обмена", (ExtPlayer _, int houseId) =>
				{
					House house = HouseManager.ResolveOwnedHouse(player, houseId);
					if (house == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoHome), 3000);
					}
					else if (HouseManager.GetHouse(target, checkOwner: true) == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonNoHome), 3000);
					}
					else
					{
						SessionData sessionData3 = player.GetSessionData();
						if (sessionData3 != null)
						{
							sessionData3.SelectData.SelectedHouse = house.ID;
							if (!PlayerOfferGate.TryBeginRequest(target, "trade_house", player))
							{
								PlayerOfferGate.NotifyOfferBusy(player);
							}
							else
							{
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWantTradeHouse), 5000);
								EventSys.SendCoolMsg(target, "Предложение", "Обмен", LangFunc.GetText(LangType.Ru, DataName.PersonWantTradeHouse) ?? "", "", 10000, player.GetOfferIdentityString());
							}
						}
					}
				});
				break;
			case "business":
				if (BusinessManager.GetOwnedBusinessCount(player) == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000);
					break;
				}
				if (BusinessManager.GetOwnedBusinessCount(target) == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHaveNoBusiness), 3000);
					break;
				}
				if (!PlayerOfferGate.TryBeginRequest(target, "trade_business", player))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					break;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWantTradeBiz), 5000);
				EventSys.SendCoolMsg(target, "Предложение", "Обмен", LangFunc.GetText(LangType.Ru, DataName.PersonWantTradeBiz) ?? "", "", 10000, player.GetOfferIdentityString());
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryTrade Exception: {arg}");
		}
	}

	[CustomEvent("server.roulette.buy")]
	public void RouletteBuy(ExtPlayer player, int caseid, int count, bool buyWithRuble = false)
	{
		if (!InboundArgs.server_roulette_buyArgs.TryParse(new object[3] { caseid, count, buyWithRuble }, out var dto, out var _))
		{
			return;
		}
		caseid = dto.A0;
		count = dto.A1;
		buyWithRuble = dto.A2;
		try
		{
			if (caseid < 0 || count <= 0 || count > 255)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Стоп! мне не приятно :(", 3000);
				return;
			}
			StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
			int buyCaseId = caseid;
			int buyCount = count;
			bool buyRuble = buyWithRuble;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.RouletteBuyCase(player, buyCaseId, buyCount, buyRuble, buyer);
				}
				catch (Exception arg2)
				{
					Log.Write($"RouletteBuyCase Task Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RouletteBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 188) == TaskQueueAdmitResult.Rejected)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RouletteOpen Exception: {arg}");
		}
	}

	[CustomEvent("server.roulette.open")]
	public void RouletteOpen(ExtPlayer player, int caseid, int count)
	{
		if (!InboundArgs.server_roulette_openArgs.TryParse(new object[2] { caseid, count }, out var dto, out var _))
		{
			return;
		}
		caseid = dto.A0;
		count = dto.A1;
		try
		{
			int openCaseId = caseid;
			int openCount = count;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.RouletteOpenCase(player, openCaseId, openCount);
				}
				catch (Exception arg2)
				{
					Log.Write($"RouletteOpenCase Task Exception: {arg2}");
					ClientEvents.client_roulette_openDenied(player);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RouletteOpen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 223) == TaskQueueAdmitResult.Rejected)
			{
				ClientEvents.client_roulette_openDenied(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RouletteOpen Exception: {arg}");
		}
	}

	[CustomEvent("server.roulette.confirm")]
	public static void RouletteConfirm(ExtPlayer player, bool type, int IndexList)
	{
		if (!InboundArgs.server_roulette_confirmArgs.TryParse(new object[2] { type, IndexList }, out var dto, out var _))
		{
			return;
		}
		type = dto.A0;
		IndexList = dto.A1;
		try
		{
			bool confirmType = type;
			int confirmIndex = IndexList;
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (confirmIndex == -1)
					{
						SessionData sessionData = player.GetSessionData();
						if (sessionData != null)
						{
							List<int> list = new List<int>();
							foreach (RouletteData rouletteDatum in sessionData.RouletteData)
							{
								if (!rouletteDatum.Done)
								{
									list.Add(rouletteDatum.IndexList);
								}
							}
							{
								foreach (int item in list)
								{
									Repository.RouletteConfirmCase(player, confirmType, item);
								}
								return;
							}
						}
					}
					else
					{
						Repository.RouletteConfirmCase(player, confirmType, confirmIndex);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"RouletteConfirm Task Exception: {arg2}");
				}
			}, "RouletteConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 259);
		}
		catch (Exception arg)
		{
			Log.Write($"RouletteConfirm Exception: {arg}");
		}
	}

	private static bool ValidateInventoryRequest(ExtPlayer player, string arrayName, int index, int count = 0)
	{
		if (!EconomyInputValidation.IsAllowedInventoryLocation(arrayName))
		{
			return false;
		}
		int maxSlots = ((arrayName == "other") ? 10000 : 100);
		if (!EconomyInputValidation.TryValidateInventorySlot(player, arrayName, index, maxSlots))
		{
			return false;
		}
		if (count != 0 && !EconomyInputValidation.IsPositiveAmount(count, 10000))
		{
			return false;
		}
		return true;
	}

	private static void ResyncInventoryOnDeny(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData())
			{
				ExtPlayer extPlayer = player.GetSessionData()?.ItemsTrade?.Target;
				Repository.ResyncOpenInventoryUi(player);
				if (extPlayer != null && extPlayer.IsCharacterData())
				{
					Repository.ResyncOpenInventoryUi(extPlayer);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ResyncInventoryOnDeny Exception: {arg}");
		}
	}

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId < 0)
		{
			return;
		}
		InventoryBusy.Clear(playerId);
		_lastInventoryUseTime.TryRemove(playerId, out var _);
		lock (_lastBetTime1)
		{
			_lastBetTime1.Remove(playerId);
		}
	}

	[CustomEvent("server.gamemenu.inventory.move")]
	public void InventoryMove(ExtPlayer player, string selectArrayName, int selectIndex, string hoverArrayName, int hoverIndex, int expectedSqlId = 0)
	{
		if (!InboundArgs.server_gamemenu_inventory_moveArgs.TryParse(new object[5] { selectArrayName, selectIndex, hoverArrayName, hoverIndex, expectedSqlId }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		selectArrayName = dto.A0;
		selectIndex = dto.A1;
		hoverArrayName = dto.A2;
		hoverIndex = dto.A3;
		expectedSqlId = dto.A4;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, selectArrayName, selectIndex) || !ValidateInventoryRequest(player, hoverArrayName, hoverIndex))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			int playerId = player.Value;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string sel = selectArrayName;
			int sIdx = selectIndex;
			string hov = hoverArrayName;
			int hIdx = hoverIndex;
			int sqlId = expectedSqlId;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (Trigger.IsPlayerTaskAlive(playerId) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
					{
						await Repository.ItemsMoveAsync(value, sel, sIdx, hov, hIdx, sqlId).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryMove Exception: {arg2}");
					if (Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value2) && value2 != null)
					{
						Repository.ResyncOpenInventoryUi(value2);
					}
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryMove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 370) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryMove Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.move.stack")]
	public void InventoryMoveStack(ExtPlayer player, string selectArrayName, int selectIndex, string hoverArrayName, int hoverIndex, int count, int expectedSqlId = 0)
	{
		if (!InboundArgs.server_gamemenu_inventory_move_stackArgs.TryParse(new object[6] { selectArrayName, selectIndex, hoverArrayName, hoverIndex, count, expectedSqlId }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		selectArrayName = dto.A0;
		selectIndex = dto.A1;
		hoverArrayName = dto.A2;
		hoverIndex = dto.A3;
		count = dto.A4;
		expectedSqlId = dto.A5;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, selectArrayName, selectIndex, count) || !ValidateInventoryRequest(player, hoverArrayName, hoverIndex))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			int playerId = player.Value;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string sel = selectArrayName;
			int sIdx = selectIndex;
			string hov = hoverArrayName;
			int hIdx = hoverIndex;
			int moveCount = count;
			int sqlId = expectedSqlId;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (Trigger.IsPlayerTaskAlive(playerId) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
					{
						await Repository.ItemsMoveStackAsync(value, sel, sIdx, hov, hIdx, moveCount, sqlId).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryMoveStack Exception: {arg2}");
					if (Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value2) && value2 != null)
					{
						Repository.ResyncOpenInventoryUi(value2);
					}
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryMoveStack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 444) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryMoveStack Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.use")]
	public void InventoryUse(ExtPlayer player, string ArrayName, int Index)
	{
		if (!InboundArgs.server_gamemenu_inventory_useArgs.TryParse(new object[2] { ArrayName, Index }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		ArrayName = dto.A0;
		Index = dto.A1;
		try
		{
			if ((object)player == null || !player.Exists || !player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			int playerId = player.Id;
			DateTime now = DateTime.Now;
			TimeSpan timeSpan = TimeSpan.FromMilliseconds(500.0);
			if (_lastInventoryUseTime.TryGetValue(playerId, out var value) && now - value < timeSpan)
			{
				double totalSeconds = (timeSpan - (now - value)).TotalSeconds;
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Слишком быстро! Подождите {totalSeconds:F1} сек.", 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			_lastInventoryUseTime[playerId] = now;
			if (!ValidateInventoryRequest(player, ArrayName, Index))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string arr = ArrayName;
			int idx = Index;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					ct.ThrowIfCancellationRequested();
					await Repository.ItemsUseAsync(player, arr, idx).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryUse Exception: {arg2}");
					Repository.ResyncOpenInventoryUi(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "InventoryUse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 530) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryUse Exception: {arg}");
		}
	}

	[CustomEvent("server.note.create")]
	public void NoteCreate(ExtPlayer player, int type, int ItemId, string nameValue, string textValue)
	{
		if (!InboundArgs.server_note_createArgs.TryParse(new object[4] { type, ItemId, nameValue, textValue }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		type = dto.A0;
		ItemId = dto.A1;
		nameValue = dto.A2;
		textValue = dto.A3;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
			}
			else
			{
				Repository.NoteCreate(player, type, ItemId, nameValue, textValue);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"NoteCreate Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.drop")]
	public void InventoryDrop(ExtPlayer player, string ArrayName, int Index, float posZ)
	{
		if (!InboundArgs.server_gamemenu_inventory_dropArgs.TryParse(new object[3] { ArrayName, Index, posZ }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		ArrayName = dto.A0;
		Index = dto.A1;
		posZ = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, ArrayName, Index))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (ArrayName == "fastSlots")
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextDropItem)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CooldownItemDrop), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDropFromCar), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (sessionData.AntiAnimDown)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantDrop), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			InventoryItemData itemData = Repository.GetItemData(player, ArrayName, Index);
			if (itemData == null || itemData.ItemId == ItemId.Debug)
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			if (itemData.SqlId > 0)
			{
				Repository.ItemDropTimestamp itemDropTimestamp = Repository.GetItemDropTimestamp(itemData.SqlId);
				if (itemDropTimestamp != null)
				{
					long num = DateTimeOffset.Now.ToUnixTimeSeconds() - itemDropTimestamp.Timestamp;
					if (num < 30)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Вы не можете выбросить этот предмет еще {(int)(30 - num)} секунд", 3000);
						Repository.ResyncOpenInventoryUi(player);
						return;
					}
				}
			}
			ItemId droppedItemId = itemData.ItemId;
			float safeZ = Math.Clamp(posZ, player.Position.Z - 2f, player.Position.Z + 2f);
			ushort playerId = player.Id;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string arr = ArrayName;
			int idx = Index;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (!(await Repository.ItemsDropToIndexAsync(player, arr, idx, me: false, check: false, safeZ).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Repository.ResyncOpenInventoryUi(player);
					}
					else
					{
						Trigger.SetMainTask(() =>
						{
							CharacterData characterData = player.GetCharacterData();
							if (characterData != null && Repository.ItemsInfo.TryGetValue(droppedItemId, out ItemsInfo value))
							{
								Commands.RPChat("sme", player, "выбросил" + (characterData.Gender ? "" : "а") + " " + value.Name);
								NeptuneEvo.BattlePass.Repository.UpdateReward(player, 16);
							}
						}, "InventoryDrop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 685);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryDrop Exception: {arg2}");
					Repository.ResyncOpenInventoryUi(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryDrop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 675) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryDrop Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.trade")]
	public void InventoryTrade(ExtPlayer player, int status)
	{
		if (!InboundArgs.server_gamemenu_inventory_tradeArgs.TryParse(new object[1] { status }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		status = dto.A0;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			SessionData sessionData = player.GetSessionData();
			ExtPlayer extPlayer = ((sessionData?.SellItemData?.Buyer == player) ? sessionData.SellItemData.Seller : sessionData?.SellItemData?.Buyer);
			if (extPlayer != null && extPlayer.Exists && (player.Position.DistanceTo(extPlayer.Position) > 10f || player.Dimension != extPlayer.Dimension))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			ExtPlayer extPlayer2 = sessionData?.ItemsTrade?.Target;
			ushort playerId = player.Id;
			int partnerId = ((extPlayer2 != null && extPlayer2.Exists) ? extPlayer2.Id : (-1));
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			bool partnerEntered = false;
			if (partnerId >= 0)
			{
				if (!InventoryBusy.TryEnter(partnerId))
				{
					InventoryBusy.Exit(playerId);
					Repository.ResyncOpenInventoryUi(player);
					return;
				}
				partnerEntered = true;
			}
			int st = status;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.ItemsTradeAsync(player, st).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryTrade Exception: {arg2}");
					Repository.ResyncTradeParticipants(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
					if (partnerEntered)
					{
						InventoryBusy.Exit(partnerId);
					}
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryTrade", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 767) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				if (partnerEntered)
				{
					InventoryBusy.Exit(partnerId);
				}
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncTradeParticipants(player);
			}
			Log.Write($"InventoryTrade Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.tradeMoney")]
	public void InventoryTradeMoney(ExtPlayer player, int money)
	{
		if (!InboundArgs.server_gamemenu_inventory_tradeMoneyArgs.TryParse(new object[1] { money }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		money = dto.A0;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!EconomyInputValidation.IsPositiveAmount(money, 100000000))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			ExtPlayer extPlayer = player.GetSessionData()?.ItemsTrade?.Target;
			ushort playerId = player.Id;
			int partnerId = ((extPlayer != null && extPlayer.Exists) ? extPlayer.Id : (-1));
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			bool partnerEntered = false;
			if (partnerId >= 0)
			{
				if (!InventoryBusy.TryEnter(partnerId))
				{
					InventoryBusy.Exit(playerId);
					Repository.ResyncOpenInventoryUi(player);
					return;
				}
				partnerEntered = true;
			}
			int val = money;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.ItemsTradeMoneyAsync(player, val).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryTradeMoney Exception: {arg2}");
					Repository.ResyncTradeParticipants(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
					if (partnerEntered)
					{
						InventoryBusy.Exit(partnerId);
					}
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryTradeMoney", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 841) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				if (partnerEntered)
				{
					InventoryBusy.Exit(partnerId);
				}
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncTradeParticipants(player);
			}
			Log.Write($"InventoryTradeMoney Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.close")]
	public void InventoryClose(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Repository.ItemsClose(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"InventoryClose Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.refresh")]
	public void InventoryRefresh(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				SessionData? sessionData = player.GetSessionData();
				if (sessionData == null || !sessionData.LookingStats)
				{
					StoragePlaceConfig.CloseMarketStorageInventory(player, onlyWhenOutsideZone: true);
					Repository.InitInventory(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"InventoryRefresh Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.otherclose")]
	public void InventoryOtherClose(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Repository.OtherClose(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"InventoryOtherClose Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.stack")]
	public void InventoryStack(ExtPlayer player, string ArrayName, int Index, int Id, int Value, int expectedSqlId = 0, float posZ = -1f)
	{
		if (!InboundArgs.server_gamemenu_inventory_stackArgs.TryParse(new object[6] { ArrayName, Index, Id, Value, expectedSqlId, posZ }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		ArrayName = dto.A0;
		Index = dto.A1;
		Id = dto.A2;
		Value = dto.A3;
		expectedSqlId = dto.A4;
		posZ = dto.A5;
		try
		{
			if ((object)player == null || !player.Exists)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, ArrayName, Index, Value))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			int value = player.Handle.Value;
			if (_lastBetTime1.TryGetValue(value, out var value2))
			{
				double totalSeconds = (DateTime.Now - value2).TotalSeconds;
				if (totalSeconds < 0.5)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Слишком быстро! Подождите {0.5 - totalSeconds:F1} сек.", 3000);
					if (player != null)
					{
						Repository.ResyncOpenInventoryUi(player);
					}
					return;
				}
			}
			_lastBetTime1[value] = DateTime.Now;
			if (ArrayName == "fastSlots")
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			ushort playerId = player.Id;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string arr = ArrayName;
			int idx = Index;
			int stackId = Id;
			int stackVal = Value;
			int sqlId = expectedSqlId;
			float z = posZ;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.ItemStackAsync(player, arr, idx, stackId, stackVal, isBuy: false, sqlId, z).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryStack Exception: {arg2}");
					Repository.ResyncOpenInventoryUi(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryStack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 978) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryStack Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.inventory.buy")]
	public void InventoryBuy(ExtPlayer player, string ArrayName, int Index, int Value)
	{
		if (!InboundArgs.server_gamemenu_inventory_buyArgs.TryParse(new object[3] { ArrayName, Index, Value }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		ArrayName = dto.A0;
		Index = dto.A1;
		Value = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (ArrayName == "fastSlots")
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, ArrayName, Index, Value))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			InventoryItemData itemData = Repository.GetItemData(player, ArrayName, Index);
			if (itemData.ItemId == ItemId.Debug)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (itemData.Price == 0)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (Repository.isFreeSlots(player, itemData.ItemId, Value) != 0)
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			sessionData.InventoryTentData = new InventoryTentData
			{
				ArrayName = ArrayName,
				Index = Index,
				Value = Value
			};
			Trigger.OpenConfirmDialog(player, "buy_tent", LangFunc.GetText(LangType.Ru, DataName.DialogBuyFromTent, Repository.ItemsInfo[itemData.ItemId].Name, Wallet.Format(itemData.Price)));
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryStack Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.updatestats")]
	public void UpdateStats(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			Repository.PlayerStats(player);
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				string a = (sessionData.oldForbesPanel = NeptuneEvo.Players.Phone.Forbes.Repository.ForbesPanelJson ?? "{}");
				ClientEvents.client_gta5devmenu_forbes_init(player, a);
				if (!sessionData.settingsInitSent)
				{
					sessionData.settingsInitSent = true;
					ClientEvents.client_gta5devmenu_settings_init(player, "{}");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"UpdateStats Exception: {arg}");
		}
	}

	[CustomEvent("server.gamemenu.security.loginHistory")]
	public void GamemenuSecurityLoginHistory(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				ClientEvents.client_gta5devmenu_security_loginHistory(player, "[]");
				return;
			}
			AccountData acc = player.GetAccountData();
			if (acc == null)
			{
				ClientEvents.client_gta5devmenu_security_loginHistory(player, "[]");
				return;
			}
			long accountId = acc.AccountId;
			SessionData sessionData = player.GetSessionData();
			Dictionary<string, string> sessionRow = new Dictionary<string, string>
			{
				["source"] = "Текущая сессия",
				["at"] = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
				["region"] = "—",
				["social"] = acc.SocialClub ?? "",
				["ip"] = acc.IP ?? "",
				["hwid"] = AccountLoginHistory.ToDisplayHwid(acc.HWID ?? ""),
				["device"] = AccountLoginHistory.ToDisplayHwid(sessionData?.DeviceUid ?? ""),
				["fp"] = AccountLoginHistory.ToDisplayHwid(sessionData?.FpHash ?? "")
			};
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts v) => v.Id == accountId));
					List<Dictionary<string, string>> rows = new List<Dictionary<string, string>> { sessionRow };
					if (accounts != null)
					{
						rows.Add(new Dictionary<string, string>
						{
							["source"] = "Профиль (последнее сохранение)",
							["at"] = accounts.ExitDate.ToString("dd.MM.yyyy HH:mm"),
							["region"] = "—",
							["social"] = acc.SocialClub ?? "",
							["ip"] = accounts.Ip ?? "",
							["hwid"] = AccountLoginHistory.ToDisplayHwid(accounts.Hwid),
							["device"] = "",
							["fp"] = ""
						});
					}
					List<Dictionary<string, string>> list = rows;
					list.AddRange(await AccountLoginHistory.ListForAccountAsync(accountId, 18));
					Dictionary<string, string> regionByIp = new Dictionary<string, string>(StringComparer.Ordinal);
					foreach (Dictionary<string, string> row in rows)
					{
						if (!row.TryGetValue("ip", out var value) || string.IsNullOrEmpty(value))
						{
							row["region"] = "—";
						}
						else
						{
							string nip = VpnCheck.NormalizeIpForLookup(value);
							if (string.IsNullOrEmpty(nip))
							{
								row["region"] = "—";
							}
							else
							{
								if (!regionByIp.TryGetValue(nip, out string value2))
								{
									value2 = (regionByIp[nip] = await VpnCheck.GetCountryCityLabelAsync(nip));
								}
								row["region"] = value2;
							}
						}
					}
					ClientEvents.client_gta5devmenu_security_loginHistory(player, EventJson.Of(rows.Select((Dictionary<string, string> r) => new Clientgta5devmenuSecurityLoginHistoryA0Item
					{
						source = (r.TryGetValue("source", out var value3) ? value3 : null),
						at = (r.TryGetValue("at", out var value4) ? value4 : null),
						region = (r.TryGetValue("region", out var value5) ? value5 : null),
						social = (r.TryGetValue("social", out var value6) ? value6 : null),
						ip = (r.TryGetValue("ip", out var value7) ? value7 : null),
						hwid = (r.TryGetValue("hwid", out var value8) ? value8 : null),
						device = (r.TryGetValue("device", out var value9) ? value9 : null),
						fp = (r.TryGetValue("fp", out var value10) ? value10 : null),
						fpenv = (r.TryGetValue("fpenv", out var value11) ? value11 : null)
					}).ToList()));
				}
				catch (Exception arg2)
				{
					Log.Write($"GamemenuSecurityLoginHistory async Exception: {arg2}");
					try
					{
						ClientEvents.client_gta5devmenu_security_loginHistory(player, "[]");
					}
					catch
					{
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GamemenuSecurityLoginHistory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1127) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GamemenuSecurityLoginHistory Exception: {arg}");
			try
			{
				ClientEvents.client_gta5devmenu_security_loginHistory(player, "[]");
			}
			catch
			{
			}
		}
	}

	[CustomEvent("server.gamemenu.security.totpBegin")]
	public void GamemenuSecurityTotpBegin(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				if (!player.IsCharacterData())
				{
					ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
					{
						ok = false,
						err = "unavailable"
					}));
				}
				else
				{
					AccountData accountData = player.GetAccountData();
					int waitSeconds;
					if (accountData == null)
					{
						ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (accountData.TotpEnabled)
					{
						ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
						{
							ok = false,
							err = "already"
						}));
					}
					else if (accountData.IdentityId <= 0 || !IdentityClient.IsAvailable)
					{
						ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (!TotpAttemptGate.Allow("totp_begin:" + (accountData.Login ?? "").ToLowerInvariant(), 6, 120, out waitSeconds))
					{
						ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
						{
							ok = false,
							err = "ratelimit",
							wait = waitSeconds
						}));
					}
					else
					{
						var (flag, text, text2) = await IdentityClient.TotpBeginAsync(accountData.IdentityId);
						if (!flag || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2))
						{
							ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
							{
								ok = false,
								err = "unavailable"
							}));
						}
						else
						{
							ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
							{
								ok = true,
								uri = text2,
								secret = text
							}));
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"GamemenuSecurityTotpBegin Exception: {arg}");
				ClientEvents.client_gta5devmenu_security_totpBeginResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpBeginResultA0Payload
				{
					ok = false,
					err = "unavailable"
				}));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GamemenuSecurityTotpBegin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1215) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[CustomEvent("server.gamemenu.security.totpConfirm")]
	public void GamemenuSecurityTotpConfirm(ExtPlayer player, string code)
	{
		if (!InboundArgs.server_gamemenu_security_totpConfirmArgs.TryParse(new object[1] { code }, out var dto, out var _))
		{
			ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
			{
				ok = false,
				err = "code"
			}));
			return;
		}
		code = dto.A0;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				if (!player.IsCharacterData())
				{
					ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
					{
						ok = false,
						err = "unavailable"
					}));
				}
				else
				{
					AccountData accData = player.GetAccountData();
					int waitSeconds;
					if (accData == null)
					{
						ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (accData.TotpEnabled)
					{
						ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
						{
							ok = false,
							err = "already"
						}));
					}
					else if (accData.IdentityId <= 0 || !IdentityClient.IsAvailable)
					{
						ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (!TotpAttemptGate.Allow("totp_enroll:" + (accData.Login ?? "").ToLowerInvariant(), 12, 90, out waitSeconds))
					{
						ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
						{
							ok = false,
							err = "ratelimit",
							wait = waitSeconds
						}));
					}
					else
					{
						string code2 = code?.Trim().Replace(" ", "") ?? "";
						if (!(await IdentityClient.TotpConfirmAsync(accData.IdentityId, code2)))
						{
							ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
							{
								ok = false,
								err = "code"
							}));
						}
						else
						{
							accData.TotpEnabled = true;
							TotpAttemptGate.Reset("totp_enroll:" + (accData.Login ?? "").ToLowerInvariant());
							await using (ServerBD db = ServerDb.OpenMain())
							{
								await NeptuneEvo.Players.Session.Repository.DeleteByAccountAsync(db, accData.AccountId);
							}
							ClientEvents.client_accountStore_TwoFactorEnabled(player, true);
							ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
							{
								ok = true
							}));
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"GamemenuSecurityTotpConfirm Exception: {arg}");
				ClientEvents.client_gta5devmenu_security_totpConfirmResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpConfirmResultA0Payload
				{
					ok = false,
					err = "unavailable"
				}));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GamemenuSecurityTotpConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1277) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	[CustomEvent("server.gamemenu.security.totpDisable")]
	public void GamemenuSecurityTotpDisable(ExtPlayer player, string passwordPlain, string code)
	{
		if (!InboundArgs.server_gamemenu_security_totpDisableArgs.TryParse(new object[2] { passwordPlain, code }, out var dto, out var _))
		{
			ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
			{
				ok = false,
				err = "code"
			}));
			return;
		}
		passwordPlain = dto.A0;
		code = dto.A1;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				passwordPlain = (passwordPlain ?? string.Empty).Trim();
				string codeNorm = (code ?? string.Empty).Trim().Replace(" ", "");
				if (!player.IsCharacterData())
				{
					ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
					{
						ok = false,
						err = "unavailable"
					}));
				}
				else
				{
					AccountData accData = player.GetAccountData();
					if (accData == null)
					{
						ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (!accData.TotpEnabled)
					{
						ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
						{
							ok = false,
							err = "off"
						}));
					}
					else if (accData.IdentityId <= 0 || !IdentityClient.IsAvailable)
					{
						ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
						{
							ok = false,
							err = "unavailable"
						}));
					}
					else if (codeNorm.Length < 6)
					{
						ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
						{
							ok = false,
							err = "code"
						}));
					}
					else
					{
						IdentityAuthResult identityAuthResult = await IdentityClient.AuthenticateAsync(accData.Login ?? "", passwordPlain);
						int waitSeconds;
						if (!identityAuthResult.Ok && !identityAuthResult.NeedsTotp)
						{
							ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
							{
								ok = false,
								err = MapTotpDisableIdentityErr(identityAuthResult.Error, passwordPhase: true)
							}));
						}
						else if (!TotpAttemptGate.Allow("totp_disable:" + (accData.Login ?? "").ToLowerInvariant(), 10, 120, out waitSeconds))
						{
							ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
							{
								ok = false,
								err = "ratelimit",
								wait = waitSeconds
							}));
						}
						else
						{
							var (flag, identityErr) = await IdentityClient.TotpDisableAsync(accData.IdentityId, passwordPlain, codeNorm);
							if (!flag)
							{
								ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
								{
									ok = false,
									err = MapTotpDisableIdentityErr(identityErr, passwordPhase: false)
								}));
							}
							else
							{
								accData.TotpEnabled = false;
								TotpAttemptGate.Reset("totp_disable:" + (accData.Login ?? "").ToLowerInvariant());
								await using (ServerBD db = ServerDb.OpenMain())
								{
									await NeptuneEvo.Players.Session.Repository.DeleteByAccountAsync(db, accData.AccountId);
								}
								ClientEvents.client_accountStore_TwoFactorEnabled(player, false);
								ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
								{
									ok = true
								}));
							}
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"GamemenuSecurityTotpDisable Exception: {arg}");
				ClientEvents.client_gta5devmenu_security_totpDisableResult(player, EventJson.Of(new Clientgta5devmenuSecurityTotpDisableResultA0Payload
				{
					ok = false,
					err = "unavailable"
				}));
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GamemenuSecurityTotpDisable", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1346) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static string MapTotpDisableIdentityErr(string? identityErr, bool passwordPhase)
	{
		string text = (identityErr ?? "").Trim().ToLowerInvariant();
		bool flag;
		switch (text)
		{
		case "bad_password":
		case "auth_failed":
		case "password":
		case "invalid_password":
		case "wrong_password":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return "password";
		}
		if (text.Contains("password", StringComparison.Ordinal))
		{
			return "password";
		}
		if ((text == "totp_not_enabled" || text == "off") ? true : false)
		{
			return "off";
		}
		switch (text)
		{
		case "unavailable":
		case "serviceunavailable":
		case "internalservererror":
		case "unauthorized":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return "unavailable";
		}
		if (passwordPhase)
		{
			return "password";
		}
		switch (text)
		{
		case "totp_failed":
		case "totp_code_required":
		case "invalid_code":
		case "bad_code":
		case "code":
		case "totp_invalid":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return "code";
		}
		if (!text.Contains("totp", StringComparison.Ordinal))
		{
			text.Contains("code", StringComparison.Ordinal);
		}
		return "code";
	}

	[CustomEvent("server.gamemenu.inventory.toput")]
	public void InventoryToput(ExtPlayer player, string ArrayName, int Index)
	{
		if (!InboundArgs.server_gamemenu_inventory_toputArgs.TryParse(new object[2] { ArrayName, Index }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		ArrayName = dto.A0;
		Index = dto.A1;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, ArrayName, Index))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			ushort playerId = player.Id;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string arr = ArrayName;
			int idx = Index;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await Repository.ItemsToputAsync(player, arr, idx).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"InventoryToput Exception: {arg2}");
					Repository.ResyncOpenInventoryUi(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InventoryToput", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1477) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"InventoryToput Exception: {arg}");
		}
	}

	[CustomEvent("animationEvent")]
	public void AnimationEvent(ExtPlayer player, bool toggle, string dirt, string name, int flag)
	{
		if (!InboundArgs.animationEventArgs.TryParse(new object[4] { toggle, dirt, name, flag }, out var dto, out var _))
		{
			return;
		}
		toggle = dto.A0;
		dirt = dto.A1;
		name = dto.A2;
		flag = dto.A3;
		try
		{
			if (player.IsCharacterData())
			{
				if (!toggle)
				{
					Trigger.StopAnimation(player);
				}
				else
				{
					Trigger.PlayAnimation(player, dirt, name, flag);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"animationEvent Exception: {arg}");
		}
	}

	[CustomEvent("server.dropeditor.finish")]
	public void DropEditorFinish(ExtPlayer player, string arrayName, int index, float posX, float posY, float posZ, float rotX, float rotY, float rotZ)
	{
		if (!InboundArgs.server_dropeditor_finishArgs.TryParse(new object[8] { arrayName, index, posX, posY, posZ, rotX, rotY, rotZ }, out var dto, out var _))
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			return;
		}
		arrayName = dto.A0;
		index = dto.A1;
		posX = dto.A2;
		posY = dto.A3;
		posZ = dto.A4;
		rotX = dto.A5;
		rotY = dto.A6;
		rotZ = dto.A7;
		try
		{
			if (!player.IsCharacterData())
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (player.IsInVehicle)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDropFromCar), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			if (!ValidateInventoryRequest(player, arrayName, index))
			{
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			Vector3 right = new Vector3(posX, posY, posZ);
			if (player.Position.DistanceTo(right) > 5f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				if (player != null)
				{
					Repository.ResyncOpenInventoryUi(player);
				}
				return;
			}
			ushort playerId = player.Id;
			if (!InventoryBusy.TryEnter(playerId))
			{
				Repository.ResyncOpenInventoryUi(player);
				return;
			}
			string arr = arrayName;
			int idx = index;
			float px = posX;
			float py = posY;
			float pz = posZ;
			float rx = rotX;
			float ry = rotY;
			float rz = rotZ;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (!(await Repository.ItemsDropToEditorAsync(player, arr, idx, px, py, pz, rx, ry, rz).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Repository.ResyncOpenInventoryUi(player);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"dropEditorFinish Exception: {arg2}");
					Repository.ResyncOpenInventoryUi(player);
				}
				finally
				{
					InventoryBusy.Exit(playerId);
				}
			}, playerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DropEditorFinish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Events.cs", 1587) == TaskQueueAdmitResult.Rejected)
			{
				InventoryBusy.Exit(playerId);
				Repository.ResyncOpenInventoryUi(player);
			}
		}
		catch (Exception arg)
		{
			if (player != null)
			{
				Repository.ResyncOpenInventoryUi(player);
			}
			Log.Write($"dropEditorFinish Exception: {arg}");
		}
	}
}
