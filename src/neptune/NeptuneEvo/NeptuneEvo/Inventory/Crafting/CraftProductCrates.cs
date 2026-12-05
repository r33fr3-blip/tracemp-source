using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Crafting;

public static class CraftProductCrates
{
	public sealed class Contents
	{
		public ItemId Item;

		public int Amount;

		public int Offset;

		public string Data = "";

		public string[]? Units;

		public int Stock;
	}

	public const int MaxBatch = 99999;

	public const int MaxDataLength = 2048;

	public static string Pack(ItemId item, int amount, string? data, int stock, int serialOffset = 0, string[]? units = null)
	{
		Contents contents = new Contents
		{
			Item = item,
			Amount = amount,
			Data = (data ?? string.Empty),
			Stock = stock,
			Units = units
		};
		if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(item, out ItemsInfo value) && value.functionType == newItemType.Weapons)
		{
			contents.Data = UnitData(contents, serialOffset);
		}
		return JsonConvert.SerializeObject(contents);
	}

	public static Contents? Read(ItemId item, string? data)
	{
		if (item != ItemId.CraftProductCrate || string.IsNullOrEmpty(data) || data.Length > 2048)
		{
			return null;
		}
		try
		{
			Contents contents = JsonConvert.DeserializeObject<Contents>(data);
			return (contents != null && contents.Amount > 0 && contents.Amount <= 500 && contents.Offset >= 0 && contents.Offset <= 500 - contents.Amount && contents.Stock != 0 && contents.Data != null && (contents.Units == null || (contents.Units.Length == contents.Offset + contents.Amount && contents.Units.All((string unit) => !string.IsNullOrEmpty(unit)))) && contents.Item != ItemId.CraftProductCrate && NeptuneEvo.Chars.Repository.CanAddItemId(contents.Item)) ? contents : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static uint GroundModel(ItemId item, string? data, uint fallback)
	{
		string text = Read(item, data)?.Item switch
		{
			ItemId.PistolAmmo => "mj_ammo9x19_box", 
			ItemId.ShotgunsAmmo => "mj_ammo12gaB_box", 
			ItemId.SMGAmmo => "mj_ammo45acp_box", 
			ItemId.SniperAmmo => "mj_ammo50bmg_box", 
			ItemId.RiflesAmmo => "mj_ammo556_box", 
			ItemId.PumpShotgunMk2 => "mj_12garifl_box", 
			ItemId.AdvancedRifle => "mj_advrifle_box", 
			ItemId.AssaultRifleMk2 => "mj_ak47_box", 
			ItemId.AssaultSMG => "mj_assaultsmg_box", 
			ItemId.BullpupRifleMk2 => "mj_bullpupmk2_box", 
			ItemId.CarbineRifle => "mj_carriffle556_box", 
			ItemId.CarbineRifleMk2 => "mj_carriflemk2_box", 
			ItemId.HeavyShotgun => "mj_heavy_box", 
			ItemId.MarksmanRifleMk2 => "mj_marksmanmk2_box", 
			ItemId.MilitaryRifle => "mj_military_rifle_box", 
			ItemId.CombatPDW => "mj_pdw_box", 
			ItemId.Pistol50 => "mj_pistol50_box", 
			ItemId.SMGMk2 => "mj_smgmk2_box", 
			ItemId.SpecialCarbineMk2 => "mj_speccarmk2_box", 
			ItemId.Gusenberg => "mj_thomp_box", 
			ItemId.CodeineTablets => "mj_codein_box", 
			ItemId.Epinephrine => "mj_epinif_box", 
			ItemId.defibrillator => "mj_box_defir", 
			ItemId.BodyArmorLightCriminal => "mj_light_body_armor", 
			ItemId.BodyArmorHeavyCriminal => "mj_heavy_body_armor", 
			ItemId.BodyArmorLightService => "mj_light_unloading", 
			ItemId.BodyArmorHeavyService => "mj_heavy_unloading", 
			ItemId.SniperRifle => "mj_sniper_rifle_box", 
			ItemId.CombatShotgun => "mj_pump_box_shotgunmk2", 
			ItemId.PoliceDrone => "mj_police_drons", 
			ItemId.ArmyRation => "mj_mre_pack_box", 
			ItemId.HeavySniper => "mj_heavy_sniper_box", 
			ItemId.HeavySniperMk2 => "mj_heavy_sniper_mk2_box", 
			ItemId.AssaultRifle => "mj_assault_box_rifle", 
			ItemId.Revolver => "mj_revolver_box_pistol", 
			ItemId.MiniSMG => "mj_mini_box_smg", 
			ItemId.Drill1500w => "mj_drills_box", 
			ItemId.CombatMG => "mj_combat_mg_box", 
			ItemId.CombatMGMk2 => "mj_combat_mg_mk2_box", 
			ItemId.Handcuffs => "mj_cuffs_box", 
			ItemId.Nightstick => "mj_batons_box", 
			ItemId.StunGun => "mj_tasers_box", 
			ItemId.ExpiredEpinephrine => "mj_qnx_old_enject_box", 
			ItemId.ExpiredDefibrillator => "mj_qnx_old_defib_box", 
			ItemId.ImprovedEpinephrine => "mj_epinif_box", 
			ItemId.DefibrillatorMk2 => "mj_box_defir", 
			ItemId.cClip => "mj_box_magazines", 
			ItemId.cGrip => "mj_box_handles", 
			ItemId.HolographicSight => "mj_box_holo_sight", 
			ItemId.cScope => "mj_box_optical_sight", 
			ItemId.cSuppressor => "mj_box_silencers", 
			ItemId.cFlashlight => "mj_box_flashlights", 
			ItemId.TacticalSMG => "mj_tactical_smg_box", 
			ItemId.HeavyRifle => "mj_heavy_rifle_box", 
			ItemId.TacticalRifle => "mj_tactical_rifle_box", 
			ItemId.PrecisionRifle => "mj_gr_prop_gr_rsply_crate03a", 
			ItemId.HeavyPistol => "mj_heavy_pistol_box", 
			ItemId.MicroSMG => "mj_micro_smg_box", 
			ItemId.SawnOffShotgun => "mj_mini_shotgun_box", 
			ItemId.CctvSpeedCamera => "gr_prop_gr_rsply_crate03a", 
			ItemId.SpeedRadar => "gr_prop_gr_rsply_crate03a", 
			ItemId.StunRod => "mj_batons_box_electro", 
			ItemId.BattleRifle => "mj_battle_rifle_box", 
			ItemId.MarksmanRifle => "mj_marksman_rifle_box", 
			ItemId.DoubleAction => "mj_double_action_box", 
			ItemId.AssaultShotgun => "mj_assault_shotgun_box", 
			ItemId.PistolMk2 => "mj_pistol_mk2_box", 
			ItemId.Grenade => "mj_granate_box", 
			ItemId.TearGas => "mj_incent_box", 
			ItemId.Molotov => "mj_molotov_box", 
			ItemId.SmokeGrenade => "mj_smoke_box", 
			ItemId.Flashbang => "mj_flash_box", 
			ItemId.Bint => "mj_prop_tool_box_05", 
			_ => null, 
		};
		if (text != null)
		{
			return NAPI.Util.GetHashKey(text);
		}
		return fallback;
	}

	public static ItemId Item(ItemLedger.SlotSnap row)
	{
		return (ItemId)(((int?)Read((ItemId)row.ItemId, row.Data)?.Item) ?? ((int)row.ItemId));
	}

	public static bool CanStore(Contents contents, int stock)
	{
		if (contents.Stock != stock && stock >= 0)
		{
			return MaterialSupplyRules.IsGang(stock);
		}
		return true;
	}

	public static int Amount(ItemLedger.SlotSnap row)
	{
		return Read((ItemId)row.ItemId, row.Data)?.Amount ?? row.Count;
	}

	public static decimal Weight(ItemId item, string? data, int count)
	{
		Contents contents = Read(item, data);
		if (contents == null)
		{
			if (!MaterialSupplyRules.IsCrate(item))
			{
				return FactionItemWeight.Get(item) * (decimal)count;
			}
			return count;
		}
		return FactionItemWeight.Get(contents.Item) * (decimal)contents.Amount * (decimal)count;
	}

	private static string UnitData(Contents contents, int index)
	{
		if (contents.Units != null)
		{
			return contents.Units[contents.Offset + index];
		}
		if (BodyArmorCatalog.IsBodyArmor(contents.Item))
		{
			int maxArmor = BodyArmorCatalog.GetMaxArmor(contents.Item);
			if (contents.Stock <= 0 || !NeptuneEvo.Fractions.Manager.GovTags.ContainsKey(contents.Stock))
			{
				return BodyArmorSerial.BlackMarket(maxArmor, maxArmor);
			}
			return BodyArmorSerial.ForFractionWarehouse(contents.Stock, maxArmor, maxArmor);
		}
		if (contents.Stock <= 0 || !NeptuneEvo.Fractions.Manager.GovTags.TryGetValue(contents.Stock, out string value) || !NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(contents.Item, out ItemsInfo value2) || value2.functionType != newItemType.Weapons)
		{
			return contents.Data;
		}
		if (!contents.Data.StartsWith(value, StringComparison.Ordinal) || !int.TryParse(contents.Data.Substring(value.Length), out var result))
		{
			return contents.Data;
		}
		return value + (result + contents.Offset + index).ToString("D3");
	}

	public static async Task<ItemLedger.CommitPlanResult> ExtractAsync(MySqlConnection connection, MySqlTransaction tx, ItemLedger.SlotSnap source, int amount, string targetId, string targetLocation, int targetSlots, int playerId, long generation, int uuid, List<ItemLedger.MutationSnap> previous)
	{
		Contents contents = Read((ItemId)source.ItemId, source.Data);
		if (contents == null || source.Count != 1 || amount <= 0 || amount > contents.Amount)
		{
			return new ItemLedger.CommitPlanResult
			{
				Reason = "invalid_item"
			};
		}
		await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, "items_data", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
		List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
		bool single = NeptuneEvo.Chars.Repository.ItemsInfo[contents.Item].Stack <= 1;
		for (int index = 0; index < ((!single) ? 1 : amount); index++)
		{
			string data = UnitData(contents, index);
			List<ItemLedger.SlotSnap> targets = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, targetId, targetLocation).ConfigureAwait(continueOnCapturedContext: false);
			HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(targets, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
			usable.UnionWith(from snap in previous.Concat(snaps)
				where snap.DataId == targetId && snap.Location == targetLocation && !snap.Deleted
				select snap.AutoId);
			bool stack = !targets.Any((ItemLedger.SlotSnap row) => !usable.Contains(row.AutoId) && InventorySlotPlanner.CanStackOnto((ItemId)row.ItemId, row.Data, row.Price, contents.Item, data, 0));
			ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, tx, targetId, targetLocation, contents.Item, single ? 1 : amount, data, targetSlots, stack, 0).ConfigureAwait(continueOnCapturedContext: false);
			if (!commitPlanResult.Ok)
			{
				return commitPlanResult;
			}
			snaps.AddRange(commitPlanResult.Snaps);
		}
		if (amount == contents.Amount)
		{
			ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, source.DataId, source.Location, source.SlotId, 1).ConfigureAwait(continueOnCapturedContext: false);
			if (!ledgerResult.Ok)
			{
				return new ItemLedger.CommitPlanResult
				{
					Reason = "stale_slot"
				};
			}
			snaps.AddRange(ledgerResult.Snaps);
		}
		else
		{
			contents.Amount -= amount;
			contents.Offset += amount;
			List<ItemLedger.MutationSnap> list = snaps;
			list.AddRange(await ItemLedger.UpdateDataInSlotAsync(connection, tx, source.DataId, source.Location, source.SlotId, JsonConvert.SerializeObject(contents)).ConfigureAwait(continueOnCapturedContext: false));
		}
		return new ItemLedger.CommitPlanResult
		{
			Ok = true,
			Snaps = snaps
		};
	}

	public static async Task<bool> TryUseAsync(ExtPlayer player, string location, int slot, InventoryItemData item, int amount = 1)
	{
		if (item.ItemId != ItemId.CraftProductCrate || amount <= 0 || amount > 500)
		{
			return false;
		}
		int uuid = player.GetUUID();
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int playerId = player.Value;
		CharacterData character = player.GetCharacterData();
		SessionData originalSession = player.GetSessionData();
		int deathEpoch = originalSession?.DeathData.DeathEpoch ?? 0;
		(string Id, string Location, int Stock) context = await Trigger.RunOnMainThreadAsync(() =>
		{
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != uuid || player2.GetSessionData() != originalSession || player2.GetCharacterData() != character)
			{
				return (Id: "", Location: "", Stock: 0);
			}
			SessionData sessionData = player.GetSessionData();
			Contents contents = Read(item.ItemId, item.Data);
			if (contents == null || sessionData == null || sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.CuffedData.Cuffed || sessionData.CuffedData.CuffedByCop || sessionData.CuffedData.CuffedByMafia || player.IsInVehicle)
			{
				return (Id: "", Location: "", Stock: 0);
			}
			TableData tableData = (MaterialSupplyRules.IsMajesticFraction(player.GetFractionId()) ? ((TableData)player.GetFractionData()) : ((TableData)player.GetOrganizationData()));
			if (tableData == null || !CanStore(contents, CraftingManager.StockKey(tableData)) || !tableData.IsOpenStock || !GunStockAccessService.CanTakeItemId(player, tableData, (!(tableData is OrganizationData)) ? (player.GetFractionMemberData()?.Rank ?? 0) : (player.GetOrganizationMemberData()?.Rank ?? 0), contents.Item))
			{
				return (Id: "", Location: "", Stock: 0);
			}
			int num = CraftingManager.StockKey(tableData);
			bool num2;
			if (num <= 0)
			{
				num2 = FamilyWarehouses.CanUseStock(player);
			}
			else
			{
				if (!CraftingManager.IsAtWarehouseStock(player, num))
				{
					goto IL_01bc;
				}
				num2 = player.IsFractionAccess(RankToAccess.TakeStock, notify: false);
			}
			if (num2)
			{
				string locationName = NeptuneEvo.Chars.Repository.GetLocationName(player, location);
				string text = ((location == "other") ? locationName.Split('_')[0] : location);
				if ((!(locationName == $"char_{uuid}") || !(text == "inventory")) && !(locationName == string.Format("{0}_{1}", (num < 0) ? "Organization" : "Fraction", tableData.Id)))
				{
					return (Id: "", Location: "", Stock: 0);
				}
				return (Id: locationName, Location: text, Stock: num);
			}
			goto IL_01bc;
			IL_01bc:
			return (Id: "", Location: "", Stock: 0);
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftProductCrates.cs", 218).ConfigureAwait(continueOnCapturedContext: false);
		if (string.IsNullOrEmpty(context.Id))
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Получение предметов из ящика доступно на складе своей фракции или семьи.", 4000);
				}
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftProductCrates.cs", 242).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"craft:crate:{uuid}:{Guid.NewGuid():N}", "craft_crate", uuid, InventoryWriteChannel.OrderedBagKeys(context.Id, $"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			bool flag = context.Stock < 0;
			if (flag)
			{
				flag = !(await FamilyWarehouses.ValidateBagAsync(connection, tx, player, $"Organization_{-context.Stock}").ConfigureAwait(continueOnCapturedContext: false));
			}
			if (flag)
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
			}
			List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, context.Id, context.Location).ConfigureAwait(continueOnCapturedContext: false);
			HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
			ItemLedger.SlotSnap source = rows.FirstOrDefault((ItemLedger.SlotSnap row) => row.AutoId == item.SqlId && row.SlotId == slot && usable.Contains(row.AutoId));
			bool flag2 = await Trigger.RunOnMainThreadAsync(() =>
			{
				bool num;
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetCharacterData() == character && player2.GetSessionData() == originalSession)
				{
					SessionData sessionData = originalSession;
					if (sessionData != null && sessionData.DeathData.DeathEpoch == deathEpoch && !player2.IsInVehicle)
					{
						if (context.Stock <= 0)
						{
							if (player2.GetOrganizationData()?.Id == -context.Stock)
							{
								OrganizationData? organizationData = player2.GetOrganizationData();
								if (organizationData != null && organizationData.IsOpenStock)
								{
									num = FamilyWarehouses.CanUseStock(player2);
									goto IL_0167;
								}
							}
						}
						else if (player2.GetFractionId() == context.Stock && CraftingManager.IsAtWarehouseStock(player2, context.Stock) && player2.IsFractionAccess(RankToAccess.TakeStock, notify: false))
						{
							FractionData? fractionData = player2.GetFractionData();
							if (fractionData != null)
							{
								num = fractionData.IsOpenStock;
								goto IL_0167;
							}
						}
					}
				}
				goto IL_029a;
				IL_029a:
				return false;
				IL_0167:
				if (num)
				{
					SessionData? sessionData2 = player2.GetSessionData();
					if (sessionData2 != null && !sessionData2.DeathData.InDeath)
					{
						SessionData? sessionData3 = player2.GetSessionData();
						if (sessionData3 != null && !sessionData3.DeathData.IsDying)
						{
							SessionData? sessionData4 = player2.GetSessionData();
							if (sessionData4 != null && !sessionData4.CuffedData.Cuffed)
							{
								SessionData? sessionData5 = player2.GetSessionData();
								if (sessionData5 != null && !sessionData5.CuffedData.CuffedByCop)
								{
									SessionData? sessionData6 = player2.GetSessionData();
									if (sessionData6 != null && !sessionData6.CuffedData.CuffedByMafia && source != null)
									{
										return GunStockAccessService.CanTakeItemId(player2, (context.Stock < 0) ? ((TableData)player2.GetOrganizationData()) : ((TableData)player2.GetFractionData()), (context.Stock >= 0) ? (player2.GetFractionMemberData()?.Rank ?? 0) : (player2.GetOrganizationMemberData()?.Rank ?? 0), Read((ItemId)source.ItemId, source.Data)?.Item ?? ItemId.Debug);
									}
								}
							}
						}
					}
				}
				goto IL_029a;
			}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftProductCrates.cs", 258).ConfigureAwait(continueOnCapturedContext: false);
			Contents contents = ((source == null) ? null : Read((ItemId)source.ItemId, source.Data));
			if (source == null || !flag2 || contents == null || !CanStore(contents, context.Stock))
			{
				return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
			}
			ItemLedger.CommitPlanResult commitPlanResult = await ExtractAsync(connection, tx, source, amount, $"char_{uuid}", "inventory", 35, playerId, generation, uuid, new List<ItemLedger.MutationSnap>()).ConfigureAwait(continueOnCapturedContext: false);
			return (Snaps: commitPlanResult.Snaps, ResultJson: commitPlanResult.Ok ? null : ("fail:" + commitPlanResult.Reason));
		}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
		if (result.Ok)
		{
			await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
			{
				NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(player2);
				Notify.Send(player2, (!result.Ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, result.Ok ? $"Получено из ящика: {amount} шт." : "Не удалось получить предмет. Проверьте место в инвентаре и доступ к складу.", 4000);
			}
		}, "TryUseAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Crafting\\CraftProductCrates.cs", 278).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}
}
