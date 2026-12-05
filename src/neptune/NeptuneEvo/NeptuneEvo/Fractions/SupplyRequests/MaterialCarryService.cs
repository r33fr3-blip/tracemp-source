using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleModel;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class MaterialCarryService
{
	private sealed class Carry
	{
		public ItemId Item;

		public int SqlId;

		public int RequestId;

		public short Slot;

		public string Data = "";

		public ulong Version;

		public uint Attachment;

		public string LoadKey = "";

		public string VehicleBag = "";

		public bool Loading;

		public int AnimationGeneration;
	}

	private static readonly ConcurrentDictionary<int, Carry> Carries = new ConcurrentDictionary<int, Carry>();

	private static readonly ConcurrentDictionary<int, byte> Acquiring = new ConcurrentDictionary<int, byte>();

	public static bool HasAnyCarry => !Carries.IsEmpty;

	public static bool HasCarry(ExtPlayer player)
	{
		return Carries.ContainsKey(player.GetUUID());
	}

	public static void Recover(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		if (uUID <= 0 || HasCarry(player) || Acquiring.ContainsKey(uUID) || !NeptuneEvo.Chars.Repository.ItemsData.TryGetValue($"char_{uUID}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) || value == null || !value.TryGetValue("carry", out var value2))
		{
			return;
		}
		InventoryItemData[] array = (from inventoryItemData in value2.Values
			where inventoryItemData.SqlId > 0 && inventoryItemData.Count > 0 && MaterialSupplyRules.IsCrate(inventoryItemData.ItemId)
			orderby inventoryItemData.Index
			select inventoryItemData).ToArray();
		foreach (InventoryItemData item in array)
		{
			if (!Begin(player, item, deliverOnPickup: false))
			{
				ReleaseUnheldCrate(player, item);
			}
		}
	}

	public static int GetRequestId(ExtPlayer player)
	{
		if (!Carries.TryGetValue(player.GetUUID(), out Carry value))
		{
			return 0;
		}
		return value.RequestId;
	}

	public static bool IsFromActiveRequest(ExtPlayer player)
	{
		return GetRequestId(player) > 0;
	}

	public static bool HasForRequest(int requestId)
	{
		if (requestId > 0)
		{
			return Carries.Values.Any((Carry carry) => carry.RequestId == requestId);
		}
		return false;
	}

	public static bool CanOpenCargo(ExtPlayer player, ExtVehicle vehicle)
	{
		if (vehicle.Exists)
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null && !vehicleLocalData.IsDeath && !MaterialCargoStore.IsCargoUnavailable(vehicle))
			{
				if (!MaterialSupplyRules.IsAircraft(vehicle.Model))
				{
					return MaterialCargoTransfer.CanOpen(player, vehicle);
				}
				if (vehicleLocalData.Access == VehicleAccess.Fraction && vehicleLocalData.Fraction == 14 && player.GetFractionId() == vehicleLocalData.Fraction && (player.GetFractionMemberData()?.Rank ?? 0) >= vehicleLocalData.MinRank && player.IsFractionAccess(RankToAccess.TakeStock, notify: false))
				{
					if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle))
					{
						SessionData? sessionData = player.GetSessionData();
						if (sessionData != null && !sessionData.IsSupplyPassive && !NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(player))
						{
							return MaterialSupplyRules.CanParticipate(player);
						}
						return false;
					}
					return true;
				}
				return false;
			}
		}
		return false;
	}

	public static bool WithdrawInventory(ExtPlayer player, string source, InventoryItemData item)
	{
		if (MaterialSupplyRules.IsCargo(item.ItemId))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !(sessionData.InventoryOtherLocationName != source))
			{
				if (!Trigger.IsOnMainThread)
				{
					int handle = player.Value;
					int generation = sessionData.SessionGeneration;
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2))
						{
							WithdrawInventory(player2, source, item);
						}
					}, "WithdrawInventory", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 85);
					return true;
				}
				if (HasCarry(player) || WorkToolHandLogic.IsHandsBusy(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Освободите руки и завершите перенос предыдущего ящика.", 4000);
					return true;
				}
				if (!item.Locked)
				{
					ItemsTrade? itemsTrade = sessionData.ItemsTrade;
					if ((itemsTrade == null || !itemsTrade.IsSqlReserved(item.SqlId)) && GunStockAccessService.TryValidateTake(player, source, item.ItemId, item.Data))
					{
						if (source == $"Fraction_{player.GetFractionId()}")
						{
							WithdrawStock(player, player.GetFractionId(), MaterialSupplyRules.Type(item.ItemId), fromInventory: true, item.SqlId);
						}
						else if (source == $"Organization_{player.GetOrganizationData()?.Id}")
						{
							InteractFamilyStock(player, item.SqlId);
						}
						else
						{
							ExtVehicle selectedVeh = sessionData.SelectData.SelectedVeh;
							if ((object)selectedVeh != null && selectedVeh.Exists && source == VehicleManager.GetVehicleToInventory(selectedVeh.NumberPlate))
							{
								Withdraw(player, selectedVeh, item.SqlId);
							}
						}
						return true;
					}
				}
				return true;
			}
		}
		return false;
	}

	public static void Withdraw(ExtPlayer player, ExtVehicle vehicle, int selectedSqlId = 0)
	{
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		VehicleLocalData local = vehicle.GetVehicleLocalData();
		bool aircraft = MaterialSupplyRules.IsAircraft(vehicle.Model);
		if (uuid <= 0 || session == null || character == null || local == null || (!aircraft && !MaterialCargoTransfer.IsTransport(vehicle)) || Carries.ContainsKey(uuid) || WorkToolHandLogic.IsHandsBusy(player))
		{
			return;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		string plate = local.NumberPlate ?? vehicle.NumberPlate;
		int sqlId = VehicleManager.GetVehicleToNumber(plate)?.SqlId ?? 0;
		string vehicleBag = VehicleManager.GetVehicleToInventory(plate);
		string characterBag = $"char_{uuid}";
		Vector3 sourcePosition = player.Position;
		int sourceDimension = (int)player.Dimension;
		if (!Allowed(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите пешком к грузовому транспорту своей фракции или семьи. Требуется доступ к складу.", 4000);
		}
		else
		{
			if (Acquiring.Count >= 2048 || !Acquiring.TryAdd(uuid, 0))
			{
				return;
			}
			string key = $"supply:air_withdraw:{uuid}:{Guid.NewGuid():N}";
			bool finalized = false;
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					if (!(await LocationHydrationFlight.EnsureAsync(vehicleBag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(vehicleBag)).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return false;
					}
					InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "supply_air_withdraw", uuid, InventoryWriteChannel.OrderedBagKeys(vehicleBag, characterBag), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && Allowed(player2), "Withdraw", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 153).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, vehicleBag, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						ItemLedger.SlotSnap row = (from x in rows
							where !x.RamOnly && usable.Contains(x.AutoId) && MaterialSupplyRules.IsCargo((ItemId)x.ItemId) && x.Count > 0 && (selectedSqlId == 0 || x.AutoId == selectedSqlId) && (!aircraft || MaterialSupplyRules.Type((ItemId)x.ItemId) == "weapon")
							orderby x.SlotId
							select x).FirstOrDefault();
						if (row == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:insufficient_materials");
						}
						ItemId crate = MaterialSupplyRules.Crate(MaterialSupplyRules.Type((ItemId)row.ItemId));
						int count = (MaterialSupplyRules.IsCrate((ItemId)row.ItemId) ? 1 : Math.Min(row.Count, 500));
						ItemLedger.LedgerResult consumed = await ItemLedger.ConsumeFromSlotAsync(connection, tx, vehicleBag, "vehicle", row.SlotId, count).ConfigureAwait(continueOnCapturedContext: false);
						if (!consumed.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						MySqlConnection c = connection;
						MySqlTransaction tx2 = tx;
						string dataId = characterBag;
						ItemId itemId = crate;
						string? itemData = (aircraft ? MaterialSupplyRules.AirCargoData(count * MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data), row.Data) : (MaterialSupplyRules.IsCrate((ItemId)row.ItemId) ? row.Data : MaterialSupplyRules.PartialCrateData(count, row.Data)));
						ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(c, tx2, dataId, "carry", itemId, 1, itemData, 1, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
						if (!commitPlanResult.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
						}
						List<ItemLedger.MutationSnap> snaps = consumed.Snaps;
						snaps.AddRange(commitPlanResult.Snaps);
						return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
					}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
					{
						return false;
					}
					if (result.Ok)
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!finalized)
						{
							finalized = true;
							Acquiring.TryRemove(uuid, out var _);
							if (vehicle.Exists)
							{
								NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
								Stocks.RefreshPostavkaStatus(vehicle);
							}
							ExtPlayer extPlayer = ((Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character) ? player2 : null);
							if (result.Ok)
							{
								ItemLedger.MutationSnap mutationSnap = result.Snaps.FirstOrDefault((ItemLedger.MutationSnap x) => x.DataId == characterBag && x.Location == "carry" && !x.Deleted && MaterialSupplyRules.IsCrate((ItemId)x.ItemId));
								if (mutationSnap != null && (extPlayer == null || !Allowed(extPlayer) || !Begin(extPlayer, new InventoryItemData(mutationSnap.AutoId, (ItemId)mutationSnap.ItemId, mutationSnap.Count, mutationSnap.Data, mutationSnap.SlotId)
								{
									LedgerRowVersion = mutationSnap.RowVersion
								}, selectedSqlId == 0)))
								{
									ReleaseRow(uuid, new Carry
									{
										SqlId = mutationSnap.AutoId,
										Item = (ItemId)mutationSnap.ItemId,
										Slot = mutationSnap.SlotId,
										Data = (mutationSnap.Data ?? ""),
										Version = mutationSnap.RowVersion
									}, sourcePosition, sourceDimension);
								}
							}
							if (!(extPlayer == null))
							{
								if (!result.Ok)
								{
									Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, (result.Error == "no_free_slot") ? "Завершите перенос предыдущего ящика." : "Не удалось взять ящик из транспорта.", 4000);
								}
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(extPlayer);
							}
						}
					}, "Withdraw", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 176).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = uuid,
				MaxAttempts = int.MaxValue
			});
		}
		bool Allowed(ExtPlayer live)
		{
			if (live.GetUUID() == uuid && live.GetSessionData() == session && live.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.CuffedData.Cuffed && !session.CuffedData.CuffedByCop && !session.CuffedData.CuffedByMafia && !live.IsInVehicle && !WorkToolHandLogic.IsHandsBusy(live) && !Carries.ContainsKey(uuid) && vehicle.Exists && !local.IsDeath && !MaterialCargoStore.IsCargoUnavailable(vehicle) && vehicle.GetVehicleLocalData() == local && CanOpenCargo(live, vehicle) && local.NumberPlate == plate && vehicle.NumberPlate == plate && (VehicleManager.GetVehicleToNumber(plate)?.SqlId ?? 0) == sqlId && live.Dimension == vehicle.Dimension && live.Position.DistanceTo(vehicle.Position) <= MaterialSupplyRules.LoadingDistance(vehicle) && (selectedSqlId == 0 || session.InventoryOtherLocationName == vehicleBag))
			{
				CharacterData characterData = live.GetCharacterData();
				if (characterData != null && characterData.DemorganTime == 0)
				{
					return characterData.ArrestTime == 0;
				}
				return false;
			}
			return false;
		}
	}

	private static string? StockWithdrawalDenial(ExtPlayer live, int fractionId, string? type = null, bool fromInventory = false, int selectedSqlId = 0)
	{
		SessionData sessionData = live.GetSessionData();
		if (sessionData == null || !MaterialSupplyRules.IsMajesticFraction(fractionId))
		{
			return "Фракционный склад недоступен.";
		}
		if (sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.CuffedData.Cuffed || sessionData.CuffedData.CuffedByCop || sessionData.CuffedData.CuffedByMafia)
		{
			return "В текущем состоянии нельзя переносить ящики.";
		}
		if (live.IsInVehicle)
		{
			return "Выйдите из транспорта, чтобы взять ящик.";
		}
		if (HasCarry(live))
		{
			return "Сначала загрузите предыдущий ящик в транспорт через E.";
		}
		if (WorkToolHandLogic.IsHandsBusy(live))
		{
			return "Освободите руки, чтобы взять ящик.";
		}
		if (live.GetFractionId() != fractionId)
		{
			return "Брать ящики можно только со склада своей фракции.";
		}
		if (!live.IsFractionAccess(RankToAccess.TakeStock, notify: false))
		{
			return "У вас нет доступа к фракционному складу.";
		}
		if (type != null && !MaterialSupplyRules.CanTakeMaterial(live, type))
		{
			return "У вас нет доступа к материалам: " + MaterialSupplyRules.Label(type) + ".";
		}
		if (!MaterialSupplyRules.CanParticipate(live))
		{
			return "У вас нет доступа к участию в поставках.";
		}
		if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(live))
		{
			return "Лимит возвращений в поставку исчерпан.";
		}
		if (sessionData.IsSupplyPassive)
		{
			return "В пассивном режиме нельзя брать ящики поставки.";
		}
		if (fromInventory)
		{
			if (sessionData.InventoryOtherLocationName != $"Fraction_{fractionId}" || !CraftingManager.IsAtWarehouseStock(live, fractionId) || !live.IsFractionAccess(RankToAccess.OpenWeaponStock, notify: false))
			{
				return "Откройте склад своей фракции.";
			}
			if (type != null && selectedSqlId < 0)
			{
				FractionData fractionData = live.GetFractionData();
				if (fractionData == null || !GunStockAccessService.CanTakeItemId(live, fractionData, live.GetFractionMemberData()?.Rank ?? 0, MaterialSupplyRules.Resource(type)))
				{
					return "Нет доступа к выбранному материалу.";
				}
			}
		}
		else
		{
			if (live.Dimension != 0 || !Stocks.matsCoords.TryGetValue(fractionId, out Vector3 value))
			{
				return "Подойдите к точке погрузки материалов.";
			}
			if (live.Position.DistanceTo(value) > 4f || Math.Abs(live.Position.Z - value.Z) > 3f)
			{
				return "Подойдите ближе к точке погрузки материалов.";
			}
		}
		FractionData fractionData2 = Manager.GetFractionData(fractionId);
		if (fractionData2 == null)
		{
			return "Фракционный склад недоступен.";
		}
		if (!fractionData2.IsOpenStock && fractionId != 14)
		{
			return "Фракционный склад закрыт.";
		}
		return null;
	}

	public static void InteractStock(ExtPlayer player, int fractionId)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || !player.Exists)
		{
			return;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		int uuid = player.GetUUID();
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					InteractStock(player2, fractionId);
				}
			}, "InteractStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 242);
		}
		else
		{
			if (player.Dimension != 0 || !Stocks.matsCoords.TryGetValue(fractionId, out Vector3 value) || player.Position.DistanceTo(value) > 4f || Math.Abs(player.Position.Z - value.Z) > 3f || TryDeliver(player, fractionId))
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionId);
			string text = StockWithdrawalDenial(player, fractionId);
			if (text != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 4000);
				return;
			}
			string stockBag = $"Fraction_{fractionId}";
			if (!NeptuneEvo.Chars.Repository.IsLocationReady(stockBag))
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool loaded = await LocationHydrationFlight.EnsureAsync(stockBag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(stockBag)).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
						{
							if (loaded)
							{
								InteractStock(player2, fractionId);
							}
							else
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Склад временно недоступен. Попробуйте ещё раз.", 4000);
							}
						}
					}, ct, "InteractStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 265).ConfigureAwait(continueOnCapturedContext: false);
				}, playerId, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "InteractStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 262) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Очередь занята. Попробуйте ещё раз.", 4000);
				}
				return;
			}
			FrameListData frameListData = new FrameListData
			{
				Header = "Взять ящик материалов",
				Callback = (ExtPlayer live, string type) =>
				{
					WithdrawStock(live, fractionId, type);
				}
			};
			string[] array = new string[3] { "weapon", "medical", "technical" };
			foreach (string text2 in array)
			{
				if (MaterialSupplyRules.CanTakeMaterial(player, text2))
				{
					long num2 = ((text2 == "weapon") ? fractionData.Materials : ((text2 == "medical") ? fractionData.MedKits : fractionData.TechnicalMaterials)) + MaterialSupplyRules.StoredUnits(fractionId, text2);
					frameListData.List.Add(new ListData($"{MaterialSupplyRules.Label(text2)} — {num2:N0} шт.", text2));
				}
			}
			if (frameListData.List.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет доступа к материалам склада.", 4000);
			}
			else if (!NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Закройте другое меню и попробуйте ещё раз.", 4000);
			}
		}
	}

	public static void WithdrawStock(ExtPlayer player, int fractionId, string type, bool fromInventory = false, int selectedSqlId = 0)
	{
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (uuid <= 0 || session == null || character == null || !MaterialSupplyRules.IsMajesticFraction(fractionId) || !MaterialSupplyRules.IsType(type))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Получение ящика недоступно. Проверьте персонажа и склад.", 4000);
			return;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		string stockBag = $"Fraction_{fractionId}";
		string characterBag = $"char_{uuid}";
		Vector3 position = player.Position;
		int dimension = (int)player.Dimension;
		string text = Denial(player);
		if (text != null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, text, 4000);
			return;
		}
		if (Acquiring.Count >= 2048 || !Acquiring.TryAdd(uuid, 0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дождитесь завершения получения ящика и попробуйте ещё раз.", 4000);
			return;
		}
		string key = $"supply:stock_withdraw:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await LocationHydrationFlight.EnsureAsync(stockBag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(stockBag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				InventoryDomainService.ExecuteResult result = await FractionCraftService.ExecuteAsync(key, uuid, fractionId, InventoryWriteChannel.OrderedBagKeys(stockBag, characterBag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && Allowed(player2), ct, "WithdrawStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 329).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, stockBag, "Fraction").ConfigureAwait(continueOnCapturedContext: false);
					HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					ItemLedger.SlotSnap row = (from slotSnap in rows
						where !slotSnap.RamOnly && usable.Contains(slotSnap.AutoId) && MaterialSupplyRules.IsCargo((ItemId)slotSnap.ItemId) && slotSnap.Count > 0 && (selectedSqlId == 0 || slotSnap.AutoId == selectedSqlId) && MaterialSupplyRules.Type((ItemId)slotSnap.ItemId) == type
						orderby slotSnap.AutoId
						select slotSnap).FirstOrDefault();
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					ItemId crate = ItemId.Debug;
					string data = "";
					if (row != null)
					{
						int num = MaterialSupplyRules.RequestId(row.Data);
						if (num > 0)
						{
							using MySqlCommand check = new MySqlCommand("SELECT COUNT(*) FROM fraction_supply_requests WHERE id=@id AND status='scheduled' AND material_type=@type", connection, tx);
							check.Parameters.AddWithValue("@id", num);
							check.Parameters.AddWithValue("@type", MaterialSupplyRules.Type((ItemId)row.ItemId));
							if (Convert.ToInt32(await check.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) != 1)
							{
								return (Snaps: snaps, ResultJson: "fail:invalid_request");
							}
						}
						if (!(await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && MaterialSupplyRules.CanTakeMaterial(player2, MaterialSupplyRules.Type((ItemId)row.ItemId)))
							{
								if (fromInventory)
								{
									FractionData fractionData = player2.GetFractionData();
									if (fractionData != null)
									{
										return GunStockAccessService.CanTakeItemId(player2, fractionData, player2.GetFractionMemberData()?.Rank ?? 0, (ItemId)row.ItemId);
									}
									return false;
								}
								return true;
							}
							return false;
						}, ct, "WithdrawStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 347).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: snaps, ResultJson: "fail:access_denied");
						}
						crate = MaterialSupplyRules.Crate(type);
						int num2 = (MaterialSupplyRules.IsCrate((ItemId)row.ItemId) ? 1 : Math.Min(row.Count, 500));
						data = MaterialSupplyRules.PartialCrateData(num2 * MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data), row.Data);
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, stockBag, "Fraction", row.SlotId, num2).ConfigureAwait(continueOnCapturedContext: false);
						if (!ledgerResult.Ok)
						{
							return (Snaps: snaps, ResultJson: "fail:stale_slot");
						}
						snaps.AddRange(ledgerResult.Snaps);
					}
					else if (selectedSqlId <= 0)
					{
						string column = FractionCraftService.GetColumn(MaterialSupplyRules.Resource(type));
						using MySqlCommand check = new MySqlCommand("SELECT `" + column + "` FROM fractions WHERE id=@id FOR UPDATE", connection, tx);
						check.Parameters.AddWithValue("@id", fractionId);
						int units = Math.Min(500, Math.Max(0, Convert.ToInt32(await check.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false))));
						if (units > 0)
						{
							using MySqlCommand debit = new MySqlCommand("UPDATE fractions SET `" + column + "`=`" + column + "`-@units WHERE id=@id AND `" + column + "`>=@units", connection, tx);
							debit.Parameters.AddWithValue("@id", fractionId);
							debit.Parameters.AddWithValue("@units", units);
							if (await debit.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) == 1)
							{
								crate = MaterialSupplyRules.Crate(type);
								data = MaterialSupplyRules.PartialCrateData(units, "");
							}
						}
					}
					if (!MaterialSupplyRules.IsCrate(crate))
					{
						return (Snaps: snaps, ResultJson: "fail:insufficient_materials");
					}
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, characterBag, "carry", crate, 1, data, 1, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
					if (!commitPlanResult.Ok)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
					}
					snaps.AddRange(commitPlanResult.Snaps);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						Acquiring.TryRemove(uuid, out var _);
						ExtPlayer extPlayer = ((Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid) ? player2 : null);
						ItemLedger.MutationSnap mutationSnap = result.Snaps.FirstOrDefault((ItemLedger.MutationSnap row) => row.DataId == characterBag && row.Location == "carry" && !row.Deleted);
						if (result.Ok && mutationSnap != null && (extPlayer == null || !Allowed(extPlayer) || !Begin(extPlayer, new InventoryItemData(mutationSnap.AutoId, (ItemId)mutationSnap.ItemId, mutationSnap.Count, mutationSnap.Data, mutationSnap.SlotId)
						{
							LedgerRowVersion = mutationSnap.RowVersion
						}, deliverOnPickup: false)))
						{
							ReleaseRow(uuid, new Carry
							{
								SqlId = mutationSnap.AutoId,
								Item = (ItemId)mutationSnap.ItemId,
								Slot = mutationSnap.SlotId,
								Data = (mutationSnap.Data ?? ""),
								Version = mutationSnap.RowVersion
							}, position, dimension);
							if (extPlayer != null)
							{
								Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, Denial(extPlayer) ?? "Перенос ящика отменён. Ящик оставлен на земле у точки погрузки.", 4000);
							}
						}
						if (!(extPlayer == null))
						{
							if (!result.Ok)
							{
								ExtPlayer player3 = extPlayer;
								string? msg = ((result.Error == "access_denied") ? (Denial(extPlayer) ?? "Получение ящика отменено: персонаж или состояние изменились.") : ((result.Error == "no_free_slot") ? "Сначала освободите руки и завершите перенос предыдущего ящика." : ((result.Error == "insufficient_materials") ? "На складе нет доступных ящиков. Морской груз сначала разгрузите с вертолёта." : "Не удалось взять ящик со склада. Попробуйте ещё раз.")));
								Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, msg, 4000);
							}
							Manager.GetFractionData(fractionId)?.UpdateLabel();
							Stocks.SendStockCounters(extPlayer);
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(extPlayer);
						}
					}
				}, ct, "WithdrawStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 379).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		bool Allowed(ExtPlayer live)
		{
			if (live.GetUUID() == uuid && live.GetSessionData() == session && live.GetCharacterData() == character && session.DeathData.DeathEpoch == deathEpoch)
			{
				return Denial(live) == null;
			}
			return false;
		}
		string? Denial(ExtPlayer live)
		{
			return StockWithdrawalDenial(live, fractionId, type, fromInventory, selectedSqlId);
		}
	}

	public static bool InteractFamilyStock(ExtPlayer player, int selectedSqlId = 0)
	{
		OrganizationData family = player.GetOrganizationData();
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(family?.WarehouseSlot ?? 0);
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (family == null || building == null || session == null || character == null || player.IsInVehicle)
		{
			return false;
		}
		if (!AtStock(player))
		{
			return false;
		}
		int uuid = player.GetUUID();
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int epoch = session.DeathData.DeathEpoch;
		int warehouseSlot = family.WarehouseSlot;
		Carries.TryGetValue(uuid, out Carry carry);
		if (carry != null && !MaterialSupplyRules.CanDeliver(carry.Data, -family.Id))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Авиагруз с авианосца можно разгрузить только на склад армии.", 5000);
			return true;
		}
		if (Allowed(player))
		{
			Carry carry2 = carry;
			if ((carry2 == null || !carry2.Loading) && Acquiring.Count < 2048 && Acquiring.TryAdd(uuid, 0))
			{
				if (carry != null)
				{
					carry.Loading = true;
				}
				string bag = $"char_{uuid}";
				string warehouse = $"Organization_{family.Id}";
				Vector3 position = player.Position;
				int dimension = (int)player.Dimension;
				bool finalized = false;
				string key = $"supply:family_carry:{uuid}:{Guid.NewGuid():N}";
				EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						if (!(await LocationHydrationFlight.EnsureAsync(warehouse, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(warehouse)).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return false;
						}
						InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "family_material_carry", uuid, InventoryWriteChannel.OrderedBagKeys(bag, warehouse), async (MySqlConnection connection, MySqlTransaction tx) =>
						{
							if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && Allowed(player2), ct, "InteractFamilyStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 437).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
							if (!(await FamilyWarehouses.OwnsSlotAsync(connection, tx, family.Id, warehouseSlot).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
							List<ItemLedger.SlotSnap> stock = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, warehouse, "Organization").ConfigureAwait(continueOnCapturedContext: false);
							HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(stock, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
							if (carry != null)
							{
								if (!MaterialSupplyRules.CanDeliver(carry.Data, -family.Id))
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
								}
								List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "carry").ConfigureAwait(continueOnCapturedContext: false);
								HashSet<int> usableCarry = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
								ItemLedger.SlotSnap row = rows.FirstOrDefault((ItemLedger.SlotSnap slotSnap) => slotSnap.AutoId == carry.SqlId && !slotSnap.RamOnly && usableCarry.Contains(slotSnap.AutoId) && slotSnap.SlotId == carry.Slot && slotSnap.RowVersion == carry.Version && slotSnap.ItemId == (short)carry.Item && slotSnap.Count == 1 && (slotSnap.Data ?? "") == carry.Data);
								if (row == null)
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
								}
								if (await FamilyWarehouses.WeightAsync(connection, tx, stock).ConfigureAwait(continueOnCapturedContext: false) + await FamilyWarehouses.WeightAsync(connection, tx, new ItemLedger.SlotSnap[1] { row }).ConfigureAwait(continueOnCapturedContext: false) > (decimal)building.Capacity)
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stock_full");
								}
								List<ItemLedger.MutationSnap> moved = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, carry.SqlId, warehouse, "Organization", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"], stack: false, (carry.RequestId > 0) ? "" : carry.Data, setData: true).ConfigureAwait(continueOnCapturedContext: false);
								if (moved == null)
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
								}
								await SupplyDeliveryLedger.CreditAsync(connection, tx, carry.Data, MaterialSupplyRules.Units(carry.Item, carry.Data), -family.Id).ConfigureAwait(continueOnCapturedContext: false);
								return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: moved, ResultJson: null);
							}
							ItemLedger.SlotSnap source = (from slotSnap in stock
								where !slotSnap.RamOnly && usable.Contains(slotSnap.AutoId) && slotSnap.Count > 0 && MaterialSupplyRules.IsCargo((ItemId)slotSnap.ItemId) && (selectedSqlId == 0 || slotSnap.AutoId == selectedSqlId)
								orderby slotSnap.AutoId
								select slotSnap).FirstOrDefault();
							if (source == null)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:insufficient_materials");
							}
							if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && GunStockAccessService.CanTakeItemId(player2, family, player2.GetOrganizationMemberData()?.Rank ?? 0, (ItemId)source.ItemId), ct, "InteractFamilyStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 462).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
							ItemId crate = MaterialSupplyRules.Crate(MaterialSupplyRules.Type((ItemId)source.ItemId));
							int num = (MaterialSupplyRules.IsCrate((ItemId)source.ItemId) ? 1 : Math.Min(source.Count, 500));
							int units = num * MaterialSupplyRules.Units((ItemId)source.ItemId, source.Data);
							ItemLedger.LedgerResult removed = await ItemLedger.ConsumeFromSlotAsync(connection, tx, warehouse, "Organization", source.SlotId, num).ConfigureAwait(continueOnCapturedContext: false);
							if (!removed.Ok)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
							}
							ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, "carry", crate, 1, MaterialSupplyRules.PartialCrateData(units, source.Data), 1, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
							if (!commitPlanResult.Ok)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
							}
							removed.Snaps.AddRange(commitPlanResult.Snaps);
							return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: removed.Snaps, ResultJson: null);
						}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
						if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
						{
							return false;
						}
						if (result.Ok)
						{
							await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!finalized)
							{
								finalized = true;
								Acquiring.TryRemove(uuid, out var _);
								if (carry != null)
								{
									carry.Loading = false;
								}
								ExtPlayer extPlayer = ((Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid) ? player2 : null);
								if (carry != null && (result.Ok || result.Error == "stale_slot") && RemoveCarry(uuid, carry) && extPlayer != null)
								{
									ClearVisual(extPlayer, carry);
								}
								ItemLedger.MutationSnap mutationSnap = result.Snaps.FirstOrDefault((ItemLedger.MutationSnap row) => row.DataId == bag && row.Location == "carry" && !row.Deleted);
								if (carry == null && result.Ok && mutationSnap != null && (extPlayer == null || !Allowed(extPlayer) || !Begin(extPlayer, new InventoryItemData(mutationSnap.AutoId, (ItemId)mutationSnap.ItemId, 1, mutationSnap.Data, mutationSnap.SlotId)
								{
									LedgerRowVersion = mutationSnap.RowVersion
								}, deliverOnPickup: false)))
								{
									ReleaseRow(uuid, new Carry
									{
										SqlId = mutationSnap.AutoId,
										Item = (ItemId)mutationSnap.ItemId,
										Slot = mutationSnap.SlotId,
										Data = (mutationSnap.Data ?? ""),
										Version = mutationSnap.RowVersion
									}, position, dimension);
								}
								if (extPlayer != null)
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(extPlayer);
								}
								if (extPlayer != null)
								{
									ExtPlayer player3 = extPlayer;
									int type = ((!result.Ok) ? 1 : 2);
									string msg = ((!result.Ok) ? "Ящик не перенесён: проверьте запас, доступ и вместимость склада" : ((carry == null) ? "Ящик получен. Загрузите транспорт через E" : "Ящик доставлен на склад семьи"));
									Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 4000);
								}
							}
						}, ct, "InteractFamilyStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 477).ConfigureAwait(continueOnCapturedContext: false);
						return true;
					}
				}, new DurableWorkOptions
				{
					OwnerUuid = uuid,
					MaxAttempts = int.MaxValue
				});
				return true;
			}
		}
		return true;
		bool Allowed(ExtPlayer live)
		{
			if (live.GetOrganizationData() == family && live.GetSessionData() == session && live.GetCharacterData() == character && family.WarehouseSlot == warehouseSlot && !live.IsInVehicle && AtStock(live) && session.DeathData.DeathEpoch == epoch && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.CuffedData.Cuffed && !session.CuffedData.CuffedByCop && !session.CuffedData.CuffedByMafia && FamilyWarehouses.CanAccess(live) && MaterialSupplyRules.CanParticipate(live) && !NeptuneEvo.Fractions.SupplyCombat.Repository.IsRkExhausted(live) && !session.IsSupplyPassive)
			{
				if (carry != null)
				{
					if (Carries.TryGetValue(uuid, out Carry value))
					{
						return value == carry;
					}
					return false;
				}
				if (!HasCarry(live))
				{
					return !WorkToolHandLogic.IsHandsBusy(live);
				}
				return false;
			}
			return false;
		}
		bool AtStock(ExtPlayer live)
		{
			if (selectedSqlId <= 0)
			{
				if (live.Dimension == 0)
				{
					return live.Position.DistanceTo(building.Unload) <= 4f;
				}
				return false;
			}
			if (session.InventoryOtherLocationName == $"Organization_{family.Id}")
			{
				return FamilyWarehouses.IsInside(live);
			}
			return false;
		}
	}

	public static bool TryDeliver(ExtPlayer player, int fractionId)
	{
		int uuid = player.GetUUID();
		if (!Carries.TryGetValue(uuid, out Carry carry))
		{
			return false;
		}
		if (carry.Loading)
		{
			return true;
		}
		if (!MaterialSupplyRules.CanDeliver(carry.Data, fractionId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Авиагруз с авианосца сначала разгрузите на склад армии. Затем перевозите его в Barracks.", 5000);
			return true;
		}
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (session == null || character == null || !MaterialSupplyRules.IsMajesticFraction(fractionId))
		{
			return true;
		}
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		int deathEpoch = session.DeathData.DeathEpoch;
		int actorFraction = player.GetFractionId();
		if (!Allowed(player))
		{
			return true;
		}
		if (carry.VehicleBag.Length > 0)
		{
			return true;
		}
		carry.Loading = true;
		string characterBag = $"char_{uuid}";
		string warehouseBag = $"Fraction_{fractionId}";
		string key = $"supply:carry_deliver:{uuid}:{Guid.NewGuid():N}";
		int capacity = Stocks.GetMaxStock(fractionId);
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await LocationHydrationFlight.EnsureAsync(warehouseBag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(warehouseBag)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				InventoryDomainService.ExecuteResult result = await FractionCraftService.ExecuteAsync(key, uuid, fractionId, InventoryWriteChannel.OrderedBagKeys(characterBag, warehouseBag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && Allowed(player2), "TryDeliver", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 534).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, characterBag, "carry").ConfigureAwait(continueOnCapturedContext: false);
					HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
					if (!rows.Any((ItemLedger.SlotSnap row) => !row.RamOnly && usable.Contains(row.AutoId) && row.AutoId == carry.SqlId && row.SlotId == carry.Slot && row.ItemId == (short)carry.Item && row.Count == 1 && row.RowVersion == carry.Version && (row.Data ?? "") == carry.Data))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
					}
					int destination = fractionId;
					(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
					if (carry.RequestId > 0 && Repository.IsGovFraction(actorFraction))
					{
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "fraction_supply_requests").ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlCommand request = new MySqlCommand("SELECT requester_fraction_id FROM fraction_supply_requests WHERE id=@id AND status='scheduled' AND material_type=@type FOR UPDATE", connection, tx);
						request.Parameters.AddWithValue("@id", carry.RequestId);
						request.Parameters.AddWithValue("@type", MaterialSupplyRules.Type(carry.Item));
						object obj = await request.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						if (obj == null || obj == DBNull.Value)
						{
							result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
							goto IL_055d;
						}
						destination = Convert.ToInt32(obj);
						if (!MaterialSupplyRules.IsAirCargo(carry.Data) && fractionId != destination)
						{
							result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							goto IL_055d;
						}
					}
					if (destination != fractionId)
					{
						List<ItemLedger.MutationSnap> list = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, carry.SqlId, warehouseBag, "Fraction", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"], stack: false, (MaterialSupplyRules.Units(carry.Item, carry.Data) < 500) ? MaterialSupplyRules.PartialCrateData(MaterialSupplyRules.Units(carry.Item, carry.Data), $"FARMY:R{carry.RequestId}") : $"FARMY:R{carry.RequestId}", setData: true).ConfigureAwait(continueOnCapturedContext: false);
						return (list == null) ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot") : (Snaps: list, ResultJson: null);
					}
					string type = MaterialSupplyRules.Type(carry.Item);
					int units = MaterialSupplyRules.Units(carry.Item, carry.Data);
					long num = (await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, warehouseBag, "Fraction").ConfigureAwait(continueOnCapturedContext: false)).Where((ItemLedger.SlotSnap row) => MaterialSupplyRules.IsCargo((ItemId)row.ItemId) && MaterialSupplyRules.Type((ItemId)row.ItemId) == type).Sum((ItemLedger.SlotSnap row) => (long)row.Count * (long)MaterialSupplyRules.Units((ItemId)row.ItemId, row.Data));
					string column = FractionCraftService.GetColumn(MaterialSupplyRules.Resource(type));
					using (MySqlCommand balance = new MySqlCommand("SELECT `" + column + "` FROM fractions WHERE id=@id FOR UPDATE", connection, tx))
					{
						balance.Parameters.AddWithValue("@id", fractionId);
						long num2 = num;
						if (num2 + Convert.ToInt64(await balance.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) + units > capacity)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stock_full");
						}
						List<ItemLedger.MutationSnap> movedCrate = await ItemLedger.PlaceExistingIntoBagAsync(connection, tx, carry.SqlId, warehouseBag, "Fraction", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Fraction"], stack: false, MaterialSupplyRules.PartialCrateData(units, ""), setData: true).ConfigureAwait(continueOnCapturedContext: false);
						if (movedCrate == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
						}
						await SupplyDeliveryLedger.CreditAsync(connection, tx, carry.Data, units, fractionId).ConfigureAwait(continueOnCapturedContext: false);
						return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: movedCrate, ResultJson: null);
					}
					IL_055d:
					return result2;
				}, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				bool completedOrder = false;
				if (result.Ok && carry.RequestId > 0 && actorFraction == 14)
				{
					using MySqlCommand completed = new MySqlCommand("SELECT 1 FROM fraction_supply_requests WHERE id=@id AND delivered_amount>=material_amount LIMIT 1");
					completed.Parameters.AddWithValue("@id", carry.RequestId);
					using DataTable dataTable = await MySQL.QueryReadAsync(completed, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (dataTable == null)
					{
						return false;
					}
					completedOrder = dataTable.Rows.Count > 0;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						carry.Loading = false;
						bool flag = (result.Ok || result.Error == "stale_slot") && RemoveCarry(uuid, carry);
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character)
						{
							if (flag)
							{
								ClearVisual(player2, carry);
							}
							if ((result.Ok & completedOrder) && player2.GetFractionId() == actorFraction)
							{
								NeptuneEvo.Fractions.Progress.Repository.Record(player2, "load_boxes", 1, $"delivery:{carry.RequestId}");
							}
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							Manager.GetFractionData(fractionId)?.UpdateLabel();
							Stocks.SendStockCounters(player2);
							ExtPlayer player3 = player2;
							int type = ((!result.Ok) ? 1 : 2);
							string msg = (result.Ok ? "Ящик доставлен на склад" : ((result.Error == "stock_full") ? "Склад заполнен. Ящик остался у вас." : "Ящик не принят. Проверьте доступ и место разгрузки."));
							Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 4000);
						}
					}
				}, "TryDeliver", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 588).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		return true;
		bool Allowed(ExtPlayer live)
		{
			if (TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live2) && (object)live == live2 && MaterialSupplyRules.CanDeliver(carry.Data, fractionId) && live.GetFractionId() == actorFraction && live.Dimension == 0 && Stocks.matsCoords.TryGetValue(fractionId, out Vector3 value) && live.Position.DistanceTo(value) <= 4f && Math.Abs(live.Position.Z - value.Z) <= 3f && (actorFraction == fractionId || (actorFraction == 14 && Repository.IsGovFraction(fractionId))) && live.IsFractionAccess(RankToAccess.TakeStock, notify: false))
			{
				FractionData fractionData = Manager.GetFractionData(fractionId);
				if (fractionData != null)
				{
					if (!fractionData.IsOpenStock)
					{
						return fractionId == 14;
					}
					return true;
				}
			}
			return false;
		}
	}

	public static bool Acquire(ExtPlayer player, ItemId crate, bool tagged, Action<bool> completed, int requestId = 0, string? crateData = null, Func<MySqlConnection, MySqlTransaction, Task<bool>>? reserve = null, Func<ExtPlayer, bool>? guard = null)
	{
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		if (uuid <= 0 || session == null || !MaterialSupplyRules.IsCrate(crate))
		{
			return false;
		}
		if (Carries.ContainsKey(uuid) || Acquiring.Count >= 2048 || !Acquiring.TryAdd(uuid, 0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дождитесь получения ящика и загрузите его в транспорт через E", 4000);
			return false;
		}
		int generation = session.SessionGeneration;
		int playerId = player.Value;
		CharacterData character = player.GetCharacterData();
		int deathEpoch = session.DeathData.DeathEpoch;
		int fractionId = player.GetFractionId();
		Vector3 sourcePosition = player.Position;
		int sourceDimension = (int)player.Dimension;
		string bag = $"char_{uuid}";
		string key = $"supply:carry:{uuid}:{Guid.NewGuid():N}";
		bool finalized = false;
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "supply_crate", uuid, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid || player2.GetCharacterData() != character || player2.GetSessionData() != session || session.DeathData.DeathEpoch != deathEpoch || session.DeathData.InDeath || session.DeathData.IsDying || session.CuffedData.Cuffed || player2.IsInVehicle || player2.GetFractionId() != fractionId || player2.Position.DistanceTo(sourcePosition) > 5f || WorkToolHandLogic.IsHandsBusy(player2))
						{
							return false;
						}
						return (guard == null || guard(player2)) && (requestId <= 0 || (requestId == Repository.ActiveRequestId && Repository.CanPickUpAtPier(player2, notify: false)));
					}, "Acquire", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 637).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					if (requestId > 0)
					{
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, "fraction_supply_requests").ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlCommand claim = new MySqlCommand("UPDATE fraction_supply_requests SET issued_boxes=issued_boxes+1 WHERE id=@id AND status='scheduled' AND material_type=@type AND issued_boxes<material_amount/500", connection, tx);
						claim.Parameters.AddWithValue("@id", requestId);
						claim.Parameters.AddWithValue("@type", MaterialSupplyRules.Type(crate));
						if (await claim.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_request");
						}
					}
					bool flag = reserve != null;
					if (flag)
					{
						flag = !(await reserve(connection, tx).ConfigureAwait(continueOnCapturedContext: false));
					}
					if (flag)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, "carry", crate, 1, crateData ?? ((!tagged) ? "" : ((requestId > 0) ? string.Format("FARMY:{0}{1}", (MaterialSupplyRules.Type(crate) == "weapon") ? "A" : "R", requestId) : "FARMY6789")), 1, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
					return (Snaps: commitPlanResult.Snaps, ResultJson: commitPlanResult.Ok ? null : ("fail:" + commitPlanResult.Reason));
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && result.Error != "no_free_slot" && result.Error != "invalid_item" && result.Error != "unknown_item" && result.Error != "invalid_request" && result.Error != "access_denied")
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						Acquiring.TryRemove(uuid, out var _);
						ExtPlayer extPlayer = ((Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid) ? player2 : null);
						if (result.Ok)
						{
							ItemLedger.MutationSnap mutationSnap = result.Snaps.FirstOrDefault((ItemLedger.MutationSnap x) => x.DataId == bag && x.Location == "carry" && x.ItemId == (short)crate && !x.Deleted);
							if (mutationSnap != null && (extPlayer == null || extPlayer.GetCharacterData() != character || extPlayer.GetSessionData() != session || session.DeathData.DeathEpoch != deathEpoch || session.DeathData.InDeath || session.DeathData.IsDying || !Begin(extPlayer, new InventoryItemData(mutationSnap.AutoId, crate, mutationSnap.Count, mutationSnap.Data, mutationSnap.SlotId)
							{
								LedgerRowVersion = mutationSnap.RowVersion
							})))
							{
								ReleaseRow(uuid, new Carry
								{
									SqlId = mutationSnap.AutoId,
									Item = crate,
									Slot = mutationSnap.SlotId,
									Data = (mutationSnap.Data ?? ""),
									Version = mutationSnap.RowVersion
								}, sourcePosition, sourceDimension);
							}
						}
						completed(result.Ok);
						if (!(extPlayer == null))
						{
							if (!result.Ok)
							{
								Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, (result.Error == "access_denied") ? "Получение ящика отменено" : "Освободите руки для переноса ящика", 3000);
							}
							else
							{
								NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(extPlayer);
							}
						}
					}
				}, "Acquire", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 663).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		return true;
	}

	public static bool Begin(ExtPlayer player, InventoryItemData item, bool deliverOnPickup = true)
	{
		int uuid = player.GetUUID();
		SessionData session = player.GetSessionData();
		if (uuid > 0 && session != null && !player.IsInVehicle && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.CuffedData.Cuffed && !WorkToolHandLogic.IsHandsBusy(player) && item.SqlId > 0 && item.Count == 1 && !item.Locked && (MaterialSupplyRules.RequestId(item.Data) <= 0 || NeptuneEvo.Fractions.SupplyCombat.Repository.CanUseCargo(player, MaterialSupplyRules.RequestId(item.Data))))
		{
			ItemsTrade? itemsTrade = session.ItemsTrade;
			if ((itemsTrade == null || !itemsTrade.IsSqlReserved(item.SqlId)) && MaterialSupplyRules.IsCrate(item.ItemId))
			{
				Carry carry = new Carry
				{
					Item = item.ItemId,
					SqlId = item.SqlId,
					Slot = (short)item.Index,
					Data = (item.Data ?? ""),
					Version = item.LedgerRowVersion,
					Attachment = ((item.ItemId == ItemId.MedicalMaterialCrate) ? Attachments.AttachmentsName.MedicalMaterialBox : ((item.ItemId == ItemId.TechnicalMaterialCrate) ? Attachments.AttachmentsName.TechnicalMaterialBox : Attachments.AttachmentsName.WeaponMaterialBox))
				};
				carry.RequestId = MaterialSupplyRules.RequestId(carry.Data);
				if (Carries.Count >= 2048 || !Carries.TryAdd(uuid, carry))
				{
					return false;
				}
				NeptuneEvo.Chars.Repository.ItemsClose(player, Event: true);
				int playerId = player.Value;
				int generation = session.SessionGeneration;
				CharacterData character = player.GetCharacterData();
				int deathEpoch = session.DeathData.DeathEpoch;
				carry.Loading = true;
				Trigger.PlayTimedUseAnimation(player, "anim@heists@load_box", "lift_box", 0, 2637, () =>
				{
					if (!TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live))
					{
						Release(player, carry);
					}
					else
					{
						carry.Loading = false;
						Attachments.AddAttachment(live, carry.Attachment);
						Trigger.PlayAnimation(live, "anim@heists@box_carry@", "idle", 49);
						ClientEvents.ShowTextPostavka(live);
						ExtColShapeData extColShapeData = live.GetColShapesData()?.LastOrDefault((ExtColShapeData shape) => shape.ColShapeId == ColShapeEnums.FractionStock && shape.ListId == 1);
						if (deliverOnPickup && extColShapeData != null)
						{
							TryDeliver(live, extColShapeData.Index);
						}
					}
				}, null, skipPlayIfInVehicle: false, () =>
				{
					Release(player, carry);
				}, waitForClientStart: true);
				carry.AnimationGeneration = session.TimedUseAnimGeneration;
				return true;
			}
		}
		return false;
	}

	public static bool TryLoad(ExtPlayer player, ExtVehicle vehicle)
	{
		int uuid = player.GetUUID();
		if (!Carries.TryGetValue(uuid, out Carry carry))
		{
			return false;
		}
		SessionData session = player.GetSessionData();
		VehicleLocalData local = vehicle.GetVehicleLocalData();
		string bag;
		int playerId;
		int generation;
		CharacterData character;
		int deathEpoch;
		int actorFraction;
		string sourcePlate;
		int sourceSqlId;
		int maxSlots;
		int cap;
		decimal cargoCapacity;
		if (session != null && local != null && vehicle.Exists && !player.IsInVehicle && !session.DeathData.InDeath && !session.DeathData.IsDying && !session.CuffedData.Cuffed && player.Dimension == vehicle.Dimension && !(player.Position.DistanceTo(vehicle.Position) > MaterialSupplyRules.LoadingDistance(vehicle)))
		{
			bool num;
			if (!MaterialSupplyRules.IsAircraft(vehicle.Model))
			{
				num = !MaterialCargoTransfer.OwnsTransport(player, vehicle);
			}
			else
			{
				if (local.Access != VehicleAccess.Fraction)
				{
					goto IL_017c;
				}
				num = local.Fraction != player.GetFractionId();
			}
			if (!num && !carry.Loading)
			{
				if (!MaterialSupplyRules.CanLoad(vehicle, carry.Item, carry.Data, player.GetFractionId()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Оружейные материалы с авианосца доставляются в SANG на Titan, Cargobob или Avenger. Со склада армии используется наземный транспорт.", 5000);
					return true;
				}
				if ((carry.RequestId > 0 || NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle)) && !NeptuneEvo.Fractions.SupplyCombat.Repository.CanUseCargo(player, carry.RequestId))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к загрузке ящиков поставки", 4000);
					return true;
				}
				bag = VehicleManager.GetVehicleToInventory(local.NumberPlate ?? vehicle.NumberPlate);
				if (carry.VehicleBag.Length > 0 && carry.VehicleBag != bag)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подтвердите предыдущую загрузку у того же транспорта", 3000);
					return true;
				}
				carry.Loading = true;
				carry.VehicleBag = bag;
				if (carry.LoadKey.Length == 0)
				{
					carry.LoadKey = $"supply:crate_load:{uuid}:{Guid.NewGuid():N}";
				}
				playerId = player.Value;
				generation = session.SessionGeneration;
				character = player.GetCharacterData();
				deathEpoch = session.DeathData.DeathEpoch;
				actorFraction = player.GetFractionId();
				sourcePlate = local.NumberPlate ?? vehicle.NumberPlate;
				sourceSqlId = VehicleManager.GetVehicleToNumber(sourcePlate)?.SqlId ?? 0;
				maxSlots = vMain.GetMaxSlots(vehicle);
				cap = MaterialSupplyRules.VehicleCapacity(vehicle);
				cargoCapacity = (decimal)cap * 0.1m;
				Trigger.PlayTimedUseAnimation(player, "anim@heists@load_box", "load_box_2", 0, 4534, () =>
				{
					if (!TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live) || !vehicle.Exists || live.Dimension != vehicle.Dimension || live.Position.DistanceTo(vehicle.Position) > MaterialSupplyRules.LoadingDistance(vehicle))
					{
						Release(player, carry);
					}
					else
					{
						HideCarryProp(live, carry);
						ScheduleLoad();
					}
				}, null, skipPlayIfInVehicle: false, () =>
				{
					Release(player, carry);
				}, waitForClientStart: true);
				carry.AnimationGeneration = session.TimedUseAnimGeneration;
				return true;
			}
		}
		goto IL_017c;
		IL_017c:
		if (!carry.Loading)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите пешком к транспорту своей организации с ящиком в руках", 4000);
		}
		return true;
		void ScheduleLoad()
		{
			EconomyGrants.ScheduleCharacterCredit(carry.LoadKey, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					string characterBag = $"char_{uuid}";
					InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(carry.LoadKey, "supply_crate_load", uuid, InventoryWriteChannel.OrderedBagKeys(characterBag, bag), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						if (!(await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live))
							{
								return false;
							}
							SessionData sessionData = live.GetSessionData();
							if (sessionData != null && sessionData.DeathData.DeathEpoch == deathEpoch && !sessionData.DeathData.InDeath && !sessionData.CuffedData.Cuffed && live.GetFractionId() == actorFraction && vehicle.Exists && vehicle.GetVehicleLocalData() == local)
							{
								bool num4;
								if (!MaterialSupplyRules.IsAircraft(vehicle.Model))
								{
									num4 = !MaterialCargoTransfer.OwnsTransport(live, vehicle);
								}
								else
								{
									if (local.Access != VehicleAccess.Fraction)
									{
										goto IL_01cb;
									}
									num4 = local.Fraction != actorFraction;
								}
								if (!num4 && !(local.NumberPlate != sourcePlate) && !(vehicle.NumberPlate != sourcePlate) && (VehicleManager.GetVehicleToNumber(sourcePlate)?.SqlId ?? 0) == sourceSqlId && !(VehicleManager.GetVehicleToInventory(sourcePlate) != bag) && live.Dimension == vehicle.Dimension && !(live.Position.DistanceTo(vehicle.Position) > MaterialSupplyRules.LoadingDistance(vehicle)) && MaterialSupplyRules.CanLoad(vehicle, carry.Item, carry.Data, actorFraction))
								{
									if (carry.RequestId > 0 || NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(vehicle))
									{
										return NeptuneEvo.Fractions.SupplyCombat.Repository.CanUseCargo(live, carry.RequestId);
									}
									return true;
								}
							}
							goto IL_01cb;
							IL_01cb:
							return false;
						}, "TryLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 790).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, characterBag, "carry").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(source, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!source.Any((ItemLedger.SlotSnap x) => !x.RamOnly && usable.Contains(x.AutoId) && x.AutoId == carry.SqlId && x.SlotId == carry.Slot && x.ItemId == (short)carry.Item && x.Count == 1 && (x.Data ?? "") == carry.Data && x.RowVersion == carry.Version))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						List<ItemLedger.SlotSnap> source2 = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "vehicle").ConfigureAwait(continueOnCapturedContext: false);
						long num2 = source2.Where((ItemLedger.SlotSnap x) => !x.RamOnly && MaterialSupplyRules.IsCargo((ItemId)x.ItemId)).Sum((ItemLedger.SlotSnap x) => (long)x.Count * (long)MaterialSupplyRules.Units((ItemId)x.ItemId, x.Data));
						decimal num3 = source2.Sum((ItemLedger.SlotSnap row) => CraftProductCrates.Weight((ItemId)row.ItemId, row.Data, row.Count));
						if (num2 + MaterialSupplyRules.Units(carry.Item, carry.Data) > cap || num3 + 1m > cargoCapacity)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:material_limit");
						}
						ItemLedger.LedgerResult consumed = await ItemLedger.ConsumeFromSlotAsync(connection, tx, characterBag, "carry", carry.Slot, 1).ConfigureAwait(continueOnCapturedContext: false);
						if (!consumed.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, "vehicle", carry.Item, 1, carry.Data, maxSlots, stack: false, 0).ConfigureAwait(continueOnCapturedContext: false);
						if (!commitPlanResult.Ok)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
						}
						List<ItemLedger.MutationSnap> snaps = consumed.Snaps;
						snaps.AddRange(commitPlanResult.Snaps);
						return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
					}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!result.Ok && result.Error != "no_free_slot" && result.Error != "material_limit" && result.Error != "stale_slot" && result.Error != "invalid_item" && result.Error != "access_denied")
					{
						return false;
					}
					if (result.Ok)
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						carry.Loading = false;
						bool flag = (result.Ok || result.Error == "stale_slot") && RemoveCarry(uuid, carry);
						if (!result.Ok && result.Error != "stale_slot")
						{
							carry.LoadKey = "";
							carry.VehicleBag = "";
						}
						if (vehicle.Exists)
						{
							if (result.Ok && carry.RequestId > 0)
							{
								NeptuneEvo.Fractions.SupplyCombat.Repository.TryRegisterVehicle(vehicle, carry.RequestId);
							}
							NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(vehicle);
						}
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character)
						{
							if (flag)
							{
								ClearVisual(player2, carry);
							}
							else if (!result.Ok)
							{
								if (TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live))
								{
									RestoreCarryVisual(live, carry);
								}
								else
								{
									Release(player2, carry);
								}
							}
							if (result.Ok && carry.RequestId > 0 && vehicle.Exists && !MaterialSupplyRules.IsAircraft(vehicle.Model) && player2.GetFractionId() == actorFraction)
							{
								NeptuneEvo.Fractions.Progress.Repository.Record(player2, "load_boxes_mat", 1, carry.LoadKey);
							}
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
							Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? "Ящик загружен в транспорт" : "Не удалось загрузить ящик в транспорт.", 4000);
						}
					}, "TryLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 827).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = uuid,
				MaxAttempts = int.MaxValue
			});
		}
	}

	public static bool TryDrop(ExtPlayer player, float groundZ)
	{
		int uuid = player.GetUUID();
		if (!Carries.TryGetValue(uuid, out Carry carry))
		{
			return false;
		}
		if (carry.Loading)
		{
			return true;
		}
		SessionData session = player.GetSessionData();
		if (session == null)
		{
			return true;
		}
		Vector3 position = player.Position;
		Vector3 rotation = player.Rotation;
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		CharacterData character = player.GetCharacterData();
		int deathEpoch = session.DeathData.DeathEpoch;
		carry.Loading = true;
		InventoryItemData expected = new InventoryItemData(carry.SqlId, carry.Item, 1, carry.Data, carry.Slot)
		{
			LedgerRowVersion = carry.Version
		};
		Trigger.PlayTimedUseAnimation(player, "anim@heists@load_box", "lift_box", 0, 3767, () =>
		{
			if (!TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live))
			{
				Release(player, carry);
			}
			else
			{
				HideCarryProp(live, carry);
				ScheduleDrop();
			}
		}, null, skipPlayIfInVehicle: false, () =>
		{
			Release(player, carry);
		}, waitForClientStart: true);
		carry.AnimationGeneration = session.TimedUseAnimGeneration;
		return true;
		void ScheduleDrop()
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = false;
				try
				{
					if (await Trigger.RunOnMainThreadAsync(() => TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer _), ct, "TryDrop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 896).ConfigureAwait(continueOnCapturedContext: false))
					{
						ok = await NeptuneEvo.Inventory.Drop.Repository.TryDropFullFromSlotAsync(player, $"char_{uuid}", "carry", carry.Slot, expected, position.X, position.Y, (groundZ != 0f && float.IsFinite(groundZ) && Math.Abs(groundZ - position.Z) <= 5f) ? groundZ : (position.Z - 1f), 0f, 0f, rotation.Z).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				finally
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						carry.Loading = false;
						bool flag = ok && RemoveCarry(uuid, carry);
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character)
						{
							if (flag)
							{
								ClearVisual(player2, carry);
							}
							else if (!ok)
							{
								if (TryGetLiveCarry(playerId, generation, uuid, carry, character, session, deathEpoch, out ExtPlayer live))
								{
									RestoreCarryVisual(live, carry);
								}
								else
								{
									Release(player2, carry);
								}
							}
							NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
						}
					}, "TryDrop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 905).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryDrop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\MaterialCarryService.cs", 891) != TaskQueueAdmitResult.Accepted)
			{
				carry.Loading = false;
				RestoreCarryVisual(player, carry);
			}
		}
	}

	public static void Clear(ExtPlayer player)
	{
		if (Carries.TryRemove(player.GetUUID(), out Carry value))
		{
			ClearVisual(player, value);
			ReleaseRow(player, value);
			Repository.OnCarrierReleased(value.RequestId);
		}
	}

	private static void Release(ExtPlayer player, Carry carry)
	{
		if (RemoveCarry(player.GetUUID(), carry))
		{
			ClearVisual(player, carry);
			ReleaseRow(player, carry);
		}
	}

	public static void ReleaseUnheldCrate(ExtPlayer player, InventoryItemData item)
	{
		ReleaseUnheldCrate(player.GetUUID(), item, player.Position, (int)player.Dimension);
	}

	public static void ReleaseUnheldCrate(int uuid, InventoryItemData item, Vector3 position, int dimension)
	{
		ReleaseRow(uuid, new Carry
		{
			SqlId = item.SqlId,
			Item = item.ItemId,
			Slot = (short)item.Index,
			Data = (item.Data ?? ""),
			Version = item.LedgerRowVersion
		}, position, dimension);
	}

	private static void ReleaseRow(ExtPlayer player, Carry carry)
	{
		ReleaseRow(player.GetUUID(), carry, player.Position, (int)player.Dimension);
	}

	private static void ReleaseRow(int uuid, Carry carry, Vector3 position, int dimension)
	{
		InventoryItemData expected = new InventoryItemData(carry.SqlId, carry.Item, 1, carry.Data, carry.Slot)
		{
			LedgerRowVersion = carry.Version
		};
		EconomyGrants.ScheduleCharacterCredit($"supply:carry_release:{uuid}:{Guid.NewGuid():N}", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				await NeptuneEvo.Inventory.Drop.Repository.ReleaseCarriedCrateAsync(uuid, expected, position, dimension).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	private static bool RemoveCarry(int uuid, Carry carry)
	{
		bool flag = ((ICollection<KeyValuePair<int, Carry>>)Carries).Remove(new KeyValuePair<int, Carry>(uuid, carry));
		if (flag)
		{
			Repository.OnCarrierReleased(carry.RequestId);
		}
		return flag;
	}

	private static bool TryGetLiveCarry(int playerId, long generation, int uuid, Carry carry, CharacterData? character, SessionData session, int deathEpoch, out ExtPlayer live)
	{
		live = null;
		if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player) || player.GetUUID() != uuid || player.GetCharacterData() != character || player.GetSessionData() != session || !Carries.TryGetValue(uuid, out Carry value) || value != carry || session.TimedUseAnimGeneration != carry.AnimationGeneration || session.DeathData.DeathEpoch != deathEpoch || session.DeathData.InDeath || session.DeathData.IsDying || session.CuffedData.Cuffed || player.IsInVehicle)
		{
			return false;
		}
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "carry", carry.Slot);
		if (itemData.SqlId == carry.SqlId && itemData.ItemId == carry.Item && itemData.Count == 1 && itemData.LedgerRowVersion == carry.Version && !((itemData.Data ?? "") != carry.Data) && !itemData.Locked)
		{
			ItemsTrade? itemsTrade = session.ItemsTrade;
			if (itemsTrade == null || !itemsTrade.IsSqlReserved(itemData.SqlId))
			{
				live = player;
				return true;
			}
		}
		return false;
	}

	private static void HideCarryProp(ExtPlayer player, Carry carry)
	{
		if (Attachments.HasAttachment(player, carry.Attachment))
		{
			Attachments.RemoveAttachment(player, carry.Attachment);
		}
	}

	private static void RestoreCarryVisual(ExtPlayer player, Carry carry)
	{
		if (!Attachments.HasAttachment(player, carry.Attachment))
		{
			Attachments.AddAttachment(player, carry.Attachment);
		}
		Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
	}

	private static void ClearVisual(ExtPlayer player, Carry carry)
	{
		HideCarryProp(player, carry);
		Trigger.StopAnimation(player);
		Main.OffAntiAnim(player);
		ClientEvents.OffShowTextPostavka(player);
	}
}
