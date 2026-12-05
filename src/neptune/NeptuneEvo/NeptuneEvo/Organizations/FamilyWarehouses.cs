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
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations;

public sealed class FamilyWarehouses : Script
{
	private sealed class Projection
	{
		public int Organization;

		public int Uuid;
	}

	private const string ProjectionPrefix = "family_warehouse:project:";

	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	private static bool initialized;

	public static bool SchemaReady { get; set; }

	public static bool IsPropertyOperationPending(int organization)
	{
		if (!Pending.ContainsKey(organization))
		{
			return FamilyWarehouseTax.IsTransferPending(organization);
		}
		return true;
	}

	public static void Register()
	{
		EconomyEffects.Register("family_warehouse:project:", ProjectAsync);
	}

	public static void Initialize()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		FamilyWarehouseTax.Initialize();
		FamilyWarehouseShelves.Initialize();
		foreach (FamilyWarehouseConfig.Building building in FamilyWarehouseConfig.Buildings)
		{
			Marker(building.Entrance, 1f, 0u);
			NAPI.Marker.CreateMarker(39, building.Unload - new Vector3(0f, 0f, 0.25f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, 0u);
			CustomColShape.CreateCylinderColShape(building.Entrance, 2f, 3f, 0u, ColShapeEnums.FamilyWarehouseEntrance, building.Id);
			CustomColShape.CreateCylinderColShape(building.Unload, 2f, 5f, 0u, ColShapeEnums.FamilyWarehouseCargo, building.Id);
			NAPI.TextLabel.CreateTextLabel($"Склад №{building.Id} | {building.Size}", building.Entrance + new Vector3(0.0, 0.0, 0.5), 10f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			NAPI.TextLabel.CreateTextLabel("Погрузка / разгрузка", building.Unload + new Vector3(0.0, 0.0, 0.5), 15f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			Main.CreateBlip(new Main.BlipData(50, $"Склад №{building.Id}", building.Entrance, 39, shortRange1: true));
		}
		foreach (FamilyWarehouseConfig.Building item in from building in FamilyWarehouseConfig.Buildings
			group building by building.Capacity into @group
			select @group.First())
		{
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_dockwork_01", item.Stock, item.StockHeading, NAPI.GlobalDimension);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_armymech_01", item.QuickSets, item.QuickSetsHeading, NAPI.GlobalDimension);
			Marker(item.Exit, 1f, NAPI.GlobalDimension);
			CustomColShape.CreateCylinderColShape(item.QuickSets, 1.5f, 2f, NAPI.GlobalDimension, ColShapeEnums.FractionQuickSets, 0);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("Быстрые наборы"), item.QuickSets + new Vector3(0f, 0f, 1.2f), 8f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: false, NAPI.GlobalDimension);
			CustomColShape.CreateCylinderColShape(item.Exit, 1.5f, 3f, NAPI.GlobalDimension, ColShapeEnums.FamilyWarehouseExit, item.Id);
			CustomColShape.CreateCylinderColShape(item.Stock, 3f, 3f, NAPI.GlobalDimension, ColShapeEnums.FamilyWarehouseStock, item.Id);
			NAPI.TextLabel.CreateTextLabel("Выход", item.Exit + new Vector3(0.0, 0.0, 0.5), 8f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("Склад семьи"), item.Stock + new Vector3(0f, 0f, 1.2f), 10f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: false, NAPI.GlobalDimension);
		}
	}

	private static void Marker(Vector3 position, float size, uint dimension)
	{
		NAPI.Marker.CreateMarker(1, position - new Vector3(0f, 0f, 1f), new Vector3(), new Vector3(), size, new Color(77, 123, 255, 160), bobUpAndDown: false, dimension);
	}

	public static bool CanAccess(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		SessionData sessionData = player.GetSessionData();
		if (organizationData != null && organizationData.Status && !FamilyWarehouseTax.IsAuctioned(organizationData.Id) && (organizationData.WarehouseTaxPaidUntil == DateTime.MinValue || organizationData.WarehouseTaxPaidUntil.AddDays(7.0) > DateTime.UtcNow) && !IsPropertyOperationPending(organizationData.Id) && organizationData.Stock && organizationData.IsOpenStock && organizationMemberData?.Id == organizationData.Id && (organizationData.OwnerUUID == player.GetUUID() || organizationMemberData.Rank >= organizationData.WarehouseMinRank) && player.IsOrganizationAccess(RankToAccess.OpenStock, notify: false) && sessionData != null && !organizationData.IsFrozen() && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop)
		{
			return !sessionData.CuffedData.CuffedByMafia;
		}
		return false;
	}

	public static bool IsInside(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread || !Main.SafeEntityExists(player))
		{
			return false;
		}
		OrganizationData organizationData = player.GetOrganizationData();
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(organizationData?.WarehouseSlot ?? 0);
		if (building != null && player.Dimension == FamilyWarehouseConfig.Dimension(organizationData.WarehouseSlot) && player.Position.DistanceTo(building.Stock) <= 4f && !player.IsInVehicle)
		{
			return CanAccess(player);
		}
		return false;
	}

	public static bool AtCargo(ExtPlayer player, int buildingId = 0, bool notify = false)
	{
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(player.GetOrganizationData()?.WarehouseSlot ?? 0);
		string msg;
		ExtVehicle vehicle;
		string dataId;
		int maxSlots;
		if (building == null || (buildingId != 0 && building.Id != buildingId))
		{
			msg = "Этот склад не принадлежит вашей семье.";
		}
		else if (!CanAccess(player))
		{
			msg = "Нет доступа к складу. Проверьте права, оплату и открытие склада.";
		}
		else if (!player.IsInVehicle || player.VehicleSeat != 0)
		{
			msg = "Подъедьте к метке за рулём семейной матовозки.";
		}
		else if (!FractionCraftLogistics.TryVehicle(player, out vehicle, out dataId, out maxSlots) || vehicle == null || !FamilyMaterialVehicles.IsDedicated(player.GetOrganizationData().Id, vehicle.NumberPlate))
		{
			msg = "Для погрузки и разгрузки нужна доступная матовозка вашей семьи.";
		}
		else
		{
			if (player.Dimension == 0 && !(player.Position.DistanceTo(building.Unload) > 2f) && !(vehicle.Position.DistanceTo(building.Unload) > 2f))
			{
				return true;
			}
			msg = "Подъедьте к метке погрузки ближе: не дальше 2 метров.";
		}
		if (notify)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 5000);
		}
		return false;
	}

	public static bool AtEntrance(ExtPlayer player, FamilyWarehouseConfig.Building building)
	{
		if (player.GetCharacterData() != null && !player.IsInVehicle && player.Dimension == 0 && player.Position.DistanceTo(building.Entrance) <= 3f)
		{
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.DeathData.InDeath)
			{
				SessionData? sessionData2 = player.GetSessionData();
				if (sessionData2 != null && !sessionData2.DeathData.IsDying)
				{
					SessionData? sessionData3 = player.GetSessionData();
					if (sessionData3 != null && !sessionData3.CuffedData.Cuffed)
					{
						SessionData? sessionData4 = player.GetSessionData();
						if (sessionData4 != null && !sessionData4.CuffedData.CuffedByCop)
						{
							SessionData? sessionData5 = player.GetSessionData();
							if (sessionData5 == null)
							{
								return false;
							}
							return !sessionData5.CuffedData.CuffedByMafia;
						}
					}
				}
			}
		}
		return false;
	}

	[Interaction(ColShapeEnums.FamilyWarehouseEntrance, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.Get(index);
		OrganizationData family = player.GetOrganizationData();
		if (building == null || !AtEntrance(player, building))
		{
			return;
		}
		if (!SchemaReady || !FamilyWarehouseTax.SchemaReady)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склады недоступны: требуется обновление схемы БД.", 4000);
			return;
		}
		OrganizationData organizationData = family;
		if (organizationData == null || !organizationData.Status || family.IsFrozen())
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад можно приобрести только для действующей семьи.", 4000);
			return;
		}
		FamilyWarehouseConfig.Building? building2 = FamilyWarehouseConfig.FromSlot(family.WarehouseSlot);
		bool flag = building2 != null && building2.Id == index;
		Dictionary<int, OrganizationData> occupied = (from org in Manager.EnumerateOrganizations().Where((OrganizationData org) =>
			{
				FamilyWarehouseConfig.Building? building3 = FamilyWarehouseConfig.FromSlot(org.WarehouseSlot);
				return building3 != null && building3.Id == index;
			})
			group org by org.WarehouseSlot).ToDictionary((IGrouping<int, OrganizationData> group) => group.Key, (IGrouping<int, OrganizationData> group) => group.First());
		var array = Enumerable.Range((index - 1) * 20 + 1, 20).Select((int slot) =>
		{
			int id = slot;
			string state = ((!occupied.TryGetValue(slot, out var value)) ? "free" : ((value.WarehouseAuctionId > 0) ? "auction" : ((value.Id == family.Id) ? "my" : "owned")));
			return new
			{
				Id = id,
				State = state
			};
		}).ToArray();
		ClientEvents.client_familyWarehouse_propertyOpen(player, JsonConvert.SerializeObject(new
		{
			Building = index,
			Title = $"{building.Size} склад №{index}",
			Price = building.Price,
			Capacity = building.Capacity,
			Rooms = array,
			Slots = (from room in array
				where room.State == "free"
				select room.Id).ToArray(),
			Position = new
			{
				x = building.Entrance.X,
				y = building.Entrance.Y,
				z = building.Entrance.Z
			},
			Owned = flag,
			Family = family.Name,
			CanBuy = (family.WarehouseSlot == 0 && family.OwnerUUID == player.GetUUID()),
			CanEnter = (flag && CanAccess(player)),
			DailyTax = FamilyWarehouseTax.Daily(building),
			PaidUntil = (flag ? family.WarehouseTaxPaidUntil.ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "")
		}));
	}

	[CustomEvent("server.familyWarehouse.propertyAction")]
	public static void PropertyAction(ExtPlayer player, int index, int slot, string action)
	{
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.Get(index);
		OrganizationData organizationData = player.GetOrganizationData();
		if (building != null && organizationData != null && organizationData.Status && !organizationData.IsFrozen() && AtEntrance(player, building))
		{
			FamilyWarehouseConfig.Building? building2 = FamilyWarehouseConfig.FromSlot(slot);
			if (building2 != null && building2.Id == index && SchemaReady && FamilyWarehouseTax.SchemaReady && !IsPropertyOperationPending(organizationData.Id))
			{
				if (action == "buy" && organizationData.WarehouseSlot == 0)
				{
					Purchase(player, building, slot, sell: false);
				}
				else if (action == "enter" && organizationData.WarehouseSlot == slot && CanAccess(player))
				{
					ClientEvents.client_familyWarehouse_propertyResult(player, true, "");
					Enter(player, building);
				}
				else
				{
					ClientEvents.client_familyWarehouse_propertyResult(player, false, "Нет доступа к этой операции.");
				}
				return;
			}
		}
		ClientEvents.client_familyWarehouse_propertyResult(player, false, "Операция недоступна. Подойдите ко входу склада и попробуйте снова.");
	}

	public static bool CanSellFromTablet(ExtPlayer player, int slot)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		SessionData sessionData = player.GetSessionData();
		if (SchemaReady && FamilyWarehouseTax.SchemaReady && organizationData != null && organizationData.Status && !organizationData.IsFrozen() && organizationData.OwnerUUID == player.GetUUID() && organizationData.WarehouseSlot == slot && FamilyWarehouseConfig.FromSlot(slot) != null && organizationData.WarehouseAuctionId == 0 && organizationData.WarehouseTaxPaidUntil.AddDays(7.0) > DateTime.UtcNow && !IsPropertyOperationPending(organizationData.Id) && sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop)
		{
			return !sessionData.CuffedData.CuffedByMafia;
		}
		return false;
	}

	public static void SellFromTablet(ExtPlayer player, int slot)
	{
		if (!CanSellFromTablet(player, slot))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Продажа склада недоступна. Обновите сведения об имуществе семьи.", 4000);
			NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
		}
		else
		{
			Purchase(player, FamilyWarehouseConfig.FromSlot(slot), slot, sell: true, fromTablet: true);
		}
	}

	private static void Enter(ExtPlayer player, FamilyWarehouseConfig.Building building)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null || !CanAccess(player) || FamilyWarehouseConfig.FromSlot(organizationData.WarehouseSlot)?.Id != building.Id)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к складу семьи.", 4000);
			return;
		}
		NeptuneEvo.Chars.Repository.OtherClose(player);
		CustomColShape.ClearPlayerInteractionState(player);
		player.GetCharacterData().InsideOrganizationID = organizationData.Id;
		ClientEvents.world_scene(player, building.Scene);
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, building.Arrival, FamilyWarehouseConfig.Dimension(organizationData.WarehouseSlot), instancedFullVoiceAndRadioReset: false);
		player.Rotation = building.ArrivalRotation;
	}

	[Interaction(ColShapeEnums.FamilyWarehouseExit, false, false)]
	public static void Exit(ExtPlayer player, int index)
	{
		FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot((int)(player.Dimension - 700000));
		if (building != null && !player.IsInVehicle && !(player.Position.DistanceTo(building.Exit) > 3f))
		{
			NeptuneEvo.Chars.Repository.OtherClose(player);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.InsideOrganizationID = -1;
			}
			ClientEvents.world_scene(player, "");
			CustomColShape.ClearPlayerInteractionState(player);
			TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, building.Entrance, 0u, instancedFullVoiceAndRadioReset: false);
			player.Rotation = building.EntranceRotation;
		}
	}

	[Interaction(ColShapeEnums.FamilyWarehouseStock, false, false)]
	public static void OpenStock(ExtPlayer player, int index)
	{
		if (IsInside(player))
		{
			Manager.OpenWeaponStock(player);
		}
	}

	[Interaction(ColShapeEnums.FamilyWarehouseCargo, false, false)]
	public static void OpenCargo(ExtPlayer player, int index)
	{
		if (!MaterialCarryService.InteractFamilyStock(player) && AtCargo(player, index, notify: true))
		{
			FamilyWarehouseCargo.Open(player, unload: true);
		}
	}

	private static void Purchase(ExtPlayer player, FamilyWarehouseConfig.Building building, int slot, bool sell, bool fromTablet = false)
	{
		OrganizationData family = player.GetOrganizationData();
		SessionData session = player.GetSessionData();
		CharacterData character = player.GetCharacterData();
		if (family == null || session == null || character == null || family.OwnerUUID != character.UUID || family.IsFrozen() || !SchemaReady || !FamilyWarehouseTax.SchemaReady || FamilyWarehouseTax.IsTransferPending(family.Id) || family.WarehouseAuctionId > 0 || (sell ? (family.WarehouseSlot != slot) : (family.WarehouseSlot != 0)) || Pending.Count >= 2048 || !Pending.TryAdd(family.Id, 0))
		{
			if (fromTablet)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Операция недоступна. Попробуйте снова.", 4000);
				NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
			}
			else
			{
				ClientEvents.client_familyWarehouse_propertyResult(player, false, "Операция недоступна. Попробуйте снова.");
			}
			return;
		}
		int uuid = character.UUID;
		int playerId = player.Value;
		int generation = session.SessionGeneration;
		string key = string.Format("family_warehouse:{0}:{1}:{2:N}", sell ? "sell" : "buy", uuid, Guid.NewGuid());
		string bag = $"Organization_{family.Id}";
		string[] keys = InventoryWriteChannel.OrderedBagKeys(bag).Concat(new string[2]
		{
			EconomyWriteCoordinator.Character(uuid),
			$"family_warehouse:slot:{slot}"
		}).ToArray();
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				SemaphoreSlim gate = TreasuryBalance.OrganizationGate(family.Id);
				await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				InventoryDomainService.ExecuteResult result;
				try
				{
					(int Materials, int Medical, int Drugs) legacy;
					lock (Manager.GetStockLock(family.Id))
					{
						legacy = (Materials: family.Materials, Medical: family.MedKits, Drugs: family.Drugs);
					}
					InventoryDomainService.ExecuteResult executeResult = await EconomyWriteCoordinator.RunAsync(keys, async () =>
					{
						MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
						{
							throw new InvalidOperationException("Warehouse cash flush failed");
						}
						long? committedBalance = null;
						InventoryDomainService.ExecuteResult outcome = await InventoryDomainService.ExecuteAsync(key, "family_warehouse", uuid, keys, async (MySqlConnection connection, MySqlTransaction tx) =>
						{
							bool flag = await Trigger.RunOnMainThreadAsync(() =>
							{
								if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session && player2.GetCharacterData() == character && player2.GetOrganizationData() == family && family.Status && !family.IsFrozen())
								{
									bool num2;
									if (!fromTablet)
									{
										num2 = AtEntrance(player2, building);
									}
									else
									{
										if (!sell || session.DeathData.InDeath || session.DeathData.IsDying || session.CuffedData.Cuffed || session.CuffedData.CuffedByCop)
										{
											goto IL_013a;
										}
										num2 = !session.CuffedData.CuffedByMafia;
									}
									if (num2 && family.OwnerUUID == uuid)
									{
										if (!sell)
										{
											return family.WarehouseSlot == 0;
										}
										return family.WarehouseSlot == slot;
									}
								}
								goto IL_013a;
								IL_013a:
								return false;
							}, ct, "Purchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 295).ConfigureAwait(continueOnCapturedContext: false);
							List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
							if (!flag)
							{
								return (Snaps: snaps, ResultJson: "fail:access_denied");
							}
							await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "organizations", "characters", "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
							(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) result2;
							await using (MySqlCommand read = new MySqlCommand("SELECT warehouse_slot,OwnerUUID,Status,warehouse_auction_id,warehouse_tax_paid_until FROM organizations WHERE Organization=@id FOR UPDATE", connection, tx))
							{
								read.Parameters.AddWithValue("@id", family.Id);
								(List<ItemLedger.MutationSnap> Snaps, string? ResultJson) tuple;
								await using (MySqlDataReader reader = await read.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
								{
									if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) || !Convert.ToBoolean(reader.GetValue(2)) || !reader.IsDBNull(3) || reader.GetInt32(1) != uuid || (sell && (reader.IsDBNull(4) || reader.GetDateTime(4).AddDays(7.0) <= DateTime.UtcNow)) || ((!sell) ? (!reader.IsDBNull(0)) : (reader.IsDBNull(0) || reader.GetInt32(0) != slot)))
									{
										tuple = (Snaps: snaps, ResultJson: "fail:access_denied");
										goto IL_059a;
									}
								}
								tuple = default;
								if (!sell)
								{
									await using (MySqlCommand occupied = new MySqlCommand("SELECT Organization FROM organizations WHERE warehouse_slot=@slot FOR UPDATE", connection, tx))
									{
										occupied.Parameters.AddWithValue("@slot", slot);
										if (await occupied.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null)
										{
											tuple = (Snaps: snaps, ResultJson: "fail:occupied");
											goto IL_078e;
										}
									}
									tuple = default;
								}
								List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false);
								if (sell)
								{
									List<ItemLedger.MutationSnap> list = snaps;
									list.AddRange(await EmptyContainersAsync(connection, tx, rows, new HashSet<string>(StringComparer.Ordinal)).ConfigureAwait(continueOnCapturedContext: false));
									list = snaps;
									list.AddRange(await ItemLedger.PurgeBagAsync(connection, tx, bag).ConfigureAwait(continueOnCapturedContext: false));
								}
								else
								{
									(ItemId, int)[] array = new (ItemId, int)[3]
									{
										(ItemId.Material, legacy.Materials),
										(ItemId.MedicalMaterial, legacy.Medical),
										(ItemId.Drugs, legacy.Drugs)
									};
									int num = 0;
									while (true)
									{
										if (num < array.Length)
										{
											(ItemId, int) tuple2 = array[num];
											if (tuple2.Item2 <= 0)
											{
												goto IL_0b34;
											}
											ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, bag, "Organization", tuple2.Item1, tuple2.Item2, "", NeptuneEvo.Chars.Repository.InventoryMaxSlots["Organization"], stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
											if (commitPlanResult.Ok)
											{
												snaps.AddRange(commitPlanResult.Snaps);
												goto IL_0b34;
											}
											result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:no_free_slot");
										}
										else
										{
											if (!(await WeightAsync(connection, tx, await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false) > (decimal)building.Capacity))
											{
												break;
											}
											result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:capacity");
										}
										goto end_IL_027b;
										IL_0b34:
										num++;
									}
								}
								EconomyMoneyDebitOutcome economyMoneyDebitOutcome = ((!sell) ? (await EconomyMoneyDebit.TryDebitInTx(connection, tx, "character", uuid, building.Price).ConfigureAwait(continueOnCapturedContext: false)) : (await EconomyMoneyDebit.TryCreditInTx(connection, tx, "character", uuid, building.Price * 75 / 100).ConfigureAwait(continueOnCapturedContext: false)));
								EconomyMoneyDebitOutcome economyMoneyDebitOutcome2 = economyMoneyDebitOutcome;
								if (!economyMoneyDebitOutcome2.Ok)
								{
									result2 = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:insufficient_money");
								}
								else
								{
									committedBalance = economyMoneyDebitOutcome2.BalanceAfter;
									await using (MySqlCommand update = new MySqlCommand(sell ? "UPDATE organizations SET warehouse_slot=NULL,warehouse_tax_paid_until=NULL,warehouse_auction_id=NULL,Mats=0,MedKits=0,Drugs=0 WHERE Organization=@id AND warehouse_slot=@slot" : "UPDATE organizations SET warehouse_slot=@slot,warehouse_tax_paid_until=UTC_TIMESTAMP()+INTERVAL 7 DAY,warehouse_auction_id=NULL,Stock=1,IsOpen=1,Mats=0,MedKits=0,Drugs=0 WHERE Organization=@id AND warehouse_slot IS NULL", connection, tx))
									{
										update.Parameters.AddWithValue("@id", family.Id);
										update.Parameters.AddWithValue("@slot", slot);
										if (await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
										{
											tuple = (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
										}
										else
										{
											await EconomyEffects.EnqueueInTransaction(connection, tx, "family_warehouse", key + ":projection", "family_warehouse:project:" + key, JsonConvert.SerializeObject(new Projection
											{
												Organization = family.Id,
												Uuid = uuid
											})).ConfigureAwait(continueOnCapturedContext: false);
											tuple = (Snaps: snaps, ResultJson: null);
										}
									}
									result2 = tuple;
								}
								goto end_IL_027b;
								IL_078e:
								result2 = tuple;
								goto end_IL_027b;
								IL_059a:
								result2 = tuple;
								end_IL_027b:;
							}
							return result2;
						}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
						using CancellationTokenSource recovery = new CancellationTokenSource(10000);
						using (SqlExecutionScope.Enter(recovery.Token))
						{
							if (outcome.Ok && committedBalance.HasValue)
							{
								await Trigger.RunOnMainThreadAsync(() => EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, committedBalance.Value), recovery.Token, "Purchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 354).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								using MySqlCommand cash = new MySqlCommand("SELECT money FROM characters WHERE uuid=@uuid");
								cash.Parameters.AddWithValue("@uuid", uuid);
								DataTable balance = await MySQL.QueryReadAsync(cash, recovery.Token).ConfigureAwait(continueOnCapturedContext: false);
								try
								{
									DataTable dataTable = balance;
									if (dataTable == null || dataTable.Rows.Count != 1)
									{
										throw new InvalidOperationException("Warehouse cash projection read failed");
									}
									await Trigger.RunOnMainThreadAsync(() => EconomyRamProjection.SyncMoneyFromSqlHeld(uuid, Convert.ToInt64(balance.Rows[0]["money"])), recovery.Token, "Purchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 361).ConfigureAwait(continueOnCapturedContext: false);
								}
								finally
								{
									if (balance != null)
									{
										((IDisposable)balance).Dispose();
									}
								}
							}
							await ProjectAsync(JsonConvert.SerializeObject(new Projection
							{
								Organization = family.Id,
								Uuid = uuid
							})).ConfigureAwait(continueOnCapturedContext: false);
							return outcome;
						}
					}).ConfigureAwait(continueOnCapturedContext: false);
					result = executeResult;
				}
				finally
				{
					gate.Release();
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error) && result.Error != "capacity" && result.Error != "insufficient_money" && result.Error != "occupied")
				{
					return false;
				}
				Pending.TryRemove(family.Id, out var _);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
					{
						string text = ((!result.Ok) ? ((result.Error == "occupied") ? "Этот склад уже приобрела другая семья." : ((result.Error == "insufficient_money") ? "Недостаточно наличных." : ((result.Error == "capacity") ? "Содержимое семейного склада превышает вместимость выбранного помещения." : "Операция отменена. Проверьте свободное место, доступ и схему БД."))) : (sell ? "Склад продан государству. Содержимое удалено." : "Склад приобретён для семьи."));
						Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, text, 5000);
						if (fromTablet)
						{
							NeptuneEvo.Organizations.Table.Modules.Repository.Load(player2, "familyInfo");
						}
						else
						{
							ClientEvents.client_familyWarehouse_propertyResult(player2, result.Ok, text);
						}
					}
				}, ct, "Purchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 372).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	internal static Task RefreshAsync(int organization)
	{
		return ProjectAsync(JsonConvert.SerializeObject(new Projection
		{
			Organization = organization
		}));
	}

	internal static Task EnqueueProjectionAsync(MySqlConnection connection, MySqlTransaction tx, string key, int organization, int uuid)
	{
		return EconomyEffects.EnqueueInTransaction(connection, tx, "family_warehouse", key + ":projection", "family_warehouse:project:" + key, JsonConvert.SerializeObject(new Projection
		{
			Organization = organization,
			Uuid = uuid
		}));
	}

	private static async Task ProjectAsync(string? json)
	{
		Projection projection = JsonConvert.DeserializeObject<Projection>(json ?? "");
		if (projection == null)
		{
			throw new InvalidOperationException("Invalid warehouse projection");
		}
		await EconomyWriteCoordinator.RunAsync(new string[1] { InventoryWriteChannel.BagKey($"Organization_{projection.Organization}") }, async () =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
			using MySqlCommand read = new MySqlCommand("SELECT warehouse_slot,Stock,IsOpen,Mats,MedKits,Drugs" + (FamilyWarehouseTax.SchemaReady ? ",warehouse_tax_paid_until,warehouse_auction_id" : "") + " FROM organizations WHERE Organization=@id");
			read.Parameters.AddWithValue("@id", projection.Organization);
			DataTable rows = await MySQL.QueryReadAsync(read, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				if (rows == null)
				{
					throw new InvalidOperationException("Warehouse projection read failed");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					OrganizationData organizationData = Manager.GetOrganizationData(projection.Organization);
					if (organizationData != null && rows.Rows.Count == 1)
					{
						int previousSlot = organizationData.WarehouseSlot;
						organizationData.WarehouseSlot = ((rows.Rows[0]["warehouse_slot"] != DBNull.Value) ? Convert.ToInt32(rows.Rows[0]["warehouse_slot"]) : 0);
						organizationData.Stock = Convert.ToBoolean(rows.Rows[0]["Stock"]);
						if (FamilyWarehouseTax.SchemaReady)
						{
							organizationData.WarehouseTaxPaidUntil = ((rows.Rows[0]["warehouse_tax_paid_until"] == DBNull.Value) ? DateTime.MinValue : DateTime.SpecifyKind(Convert.ToDateTime(rows.Rows[0]["warehouse_tax_paid_until"]), DateTimeKind.Utc));
							organizationData.WarehouseAuctionId = ((rows.Rows[0]["warehouse_auction_id"] != DBNull.Value) ? Convert.ToInt32(rows.Rows[0]["warehouse_auction_id"]) : 0);
						}
						if (organizationData.WarehouseSlot > 0)
						{
							organizationData.Materials = Convert.ToInt32(rows.Rows[0]["Mats"]);
							organizationData.MedKits = Convert.ToInt32(rows.Rows[0]["MedKits"]);
							organizationData.Drugs = Convert.ToInt32(rows.Rows[0]["Drugs"]);
							if (previousSlot == 0)
							{
								organizationData.IsOpenStock = Convert.ToBoolean(rows.Rows[0]["IsOpen"]);
							}
						}
						if (organizationData.Stock)
						{
							StockManageAccess.AddOpenStockCatalog(organizationData.DefaultAccess);
						}
						if (previousSlot > 0 && (previousSlot != organizationData.WarehouseSlot || organizationData.WarehouseAuctionId > 0))
						{
							FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(previousSlot);
							if (building != null)
							{
								foreach (ExtPlayer item in from player in NeptuneEvo.Character.Repository.GetPlayers()
									where player.Dimension == FamilyWarehouseConfig.Dimension(previousSlot)
									select player)
								{
									NeptuneEvo.Chars.Repository.OtherClose(item);
									CustomColShape.ClearPlayerInteractionState(item);
									CharacterData characterData = item.GetCharacterData();
									if (characterData != null)
									{
										characterData.InsideOrganizationID = -1;
									}
									ClientEvents.world_scene(item, "");
									TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(item, building.Entrance, 0u, instancedFullVoiceAndRadioReset: false);
									item.Rotation = building.EntranceRotation;
								}
							}
						}
					}
				}, budget.Token, "ProjectAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 404).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				if (rows != null)
				{
					((IDisposable)rows).Dispose();
				}
			}
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static bool CanUseStock(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData == null || IsPropertyOperationPending(organizationData.Id))
		{
			return false;
		}
		if (organizationData.WarehouseSlot > 0)
		{
			return IsInside(player);
		}
		return false;
	}

	public static bool CanUseBag(ExtPlayer player, string? dataId)
	{
		if (dataId == null || !dataId.StartsWith("Organization_", StringComparison.Ordinal) || !int.TryParse(dataId.Substring(13), out var result))
		{
			return true;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(result);
		if (organizationData != null && !IsPropertyOperationPending(result) && player.GetOrganizationData() == organizationData && organizationData.WarehouseSlot > 0)
		{
			return IsInside(player);
		}
		return false;
	}

	public static async Task<bool> OwnsSlotAsync(MySqlConnection connection, MySqlTransaction tx, int organization, int slot)
	{
		bool result;
		await using (MySqlCommand read = new MySqlCommand("SELECT warehouse_slot FROM organizations WHERE Organization=@id AND Status=1" + (FamilyWarehouseTax.SchemaReady ? " AND warehouse_auction_id IS NULL AND warehouse_tax_paid_until > UTC_TIMESTAMP()-INTERVAL 7 DAY" : "") + " FOR UPDATE", connection, tx))
		{
			read.Parameters.AddWithValue("@id", organization);
			object obj = await read.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			result = obj != null && obj != DBNull.Value && Convert.ToInt32(obj) == slot && FamilyWarehouseConfig.FromSlot(slot) != null;
		}
		return result;
	}

	internal static async Task<List<ItemLedger.MutationSnap>> EmptyContainersAsync(MySqlConnection connection, MySqlTransaction tx, IEnumerable<ItemLedger.SlotSnap> rows, HashSet<string> visited)
	{
		List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
		foreach (ItemLedger.SlotSnap item in rows.Where((ItemLedger.SlotSnap row) => row.ItemId == -5 || row.ItemId == 630))
		{
			bool flag = item.ItemId == 630;
			string dataId = string.Format("{0}_{1}", flag ? "container" : "backpack", item.AutoId);
			if (!visited.Add(dataId))
			{
				throw new InvalidOperationException("Warehouse container cycle");
			}
			List<ItemLedger.SlotSnap> contents = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, flag ? "container" : "backpack", includeInvalidSlots: true, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
			List<ItemLedger.MutationSnap> list = snaps;
			list.AddRange(await EmptyContainersAsync(connection, tx, contents, visited).ConfigureAwait(continueOnCapturedContext: false));
			await using MySqlCommand delete = new MySqlCommand("DELETE FROM items_data WHERE data_id=@bag", connection, tx);
			delete.Parameters.AddWithValue("@bag", dataId);
			await delete.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			snaps.AddRange(contents.Select((ItemLedger.SlotSnap item) => new ItemLedger.MutationSnap
			{
				AutoId = item.AutoId,
				DataId = dataId,
				Location = item.Location,
				SlotId = item.SlotId,
				ItemId = item.ItemId,
				Count = 0,
				Data = item.Data,
				RowVersion = item.RowVersion + 1,
				Deleted = true
			}));
		}
		return snaps;
	}

	public static Task<decimal> WeightAsync(MySqlConnection connection, MySqlTransaction tx, IEnumerable<ItemLedger.SlotSnap> rows, bool forUpdate = true)
	{
		return WeightAsync(connection, tx, rows, new HashSet<string>(StringComparer.Ordinal), forUpdate);
	}

	private static async Task<decimal> WeightAsync(MySqlConnection connection, MySqlTransaction tx, IEnumerable<ItemLedger.SlotSnap> rows, HashSet<string> visited, bool forUpdate)
	{
		decimal weight = 0m;
		foreach (ItemLedger.SlotSnap item in rows.Where((ItemLedger.SlotSnap row) => row.ItemId != 0 && row.Count > 0))
		{
			weight += CraftProductCrates.Weight((ItemId)item.ItemId, item.Data, item.Count);
			if (item.AutoId > 0 && !item.RamOnly && (item.ItemId == -5 || item.ItemId == 630))
			{
				bool flag = item.ItemId == 630;
				string text = string.Format("{0}_{1}", flag ? "container" : "backpack", item.AutoId);
				if (!visited.Add(text))
				{
					throw new InvalidOperationException("Warehouse container cycle");
				}
				List<ItemLedger.SlotSnap> rows2 = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, text, flag ? "container" : "backpack", includeInvalidSlots: true, includeRamOccupancy: false, forUpdate).ConfigureAwait(continueOnCapturedContext: false);
				decimal num = weight;
				weight = num + await WeightAsync(connection, tx, rows2, visited, forUpdate).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		return weight;
	}

	public static async Task<bool> ValidateBagAsync(MySqlConnection connection, MySqlTransaction tx, ExtPlayer player, string dataId)
	{
		if (!dataId.StartsWith("Organization_", StringComparison.Ordinal) || !int.TryParse(dataId.Substring(13), out var id))
		{
			return true;
		}
		(bool Valid, int Slot) context = await Trigger.RunOnMainThreadAsync(() =>
		{
			OrganizationData organizationData = Manager.GetOrganizationData(id);
			return (Valid: CanUseBag(player, dataId), Slot: organizationData?.WarehouseSlot ?? 0);
		}, "ValidateBagAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyWarehouses.cs", 514).ConfigureAwait(continueOnCapturedContext: false);
		if (!context.Valid)
		{
			return false;
		}
		if (!(await OwnsSlotAsync(connection, tx, id, context.Slot).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return false;
		}
		return await WeightAsync(connection, tx, await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, dataId, "Organization", includeInvalidSlots: true).ConfigureAwait(continueOnCapturedContext: false)).ConfigureAwait(continueOnCapturedContext: false) <= (decimal)FamilyWarehouseConfig.FromSlot(context.Slot).Capacity;
	}
}
