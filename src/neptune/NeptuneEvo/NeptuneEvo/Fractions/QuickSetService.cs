using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Crafting.Data;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Weapons;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Fractions;

public static class QuickSetService
{
	private sealed class Bag
	{
		public string DataId = "";

		public string Location = "";
	}

	private sealed class Context
	{
		public ExtPlayer Player;

		public object Character;

		public object Session;

		public int Uuid;

		public int PlayerId;

		public long Generation;

		public int DeathEpoch;

		public TableData Stock;

		public List<Bag> Bags = new List<Bag>();

		public HashSet<int> LockedItems = new HashSet<int>();
	}

	private sealed class EditRequest
	{
		public string Name = "";

		public string Mode = "issuance";

		public List<int> Ranks = new List<int>();

		public List<int> Departments = new List<int>();

		public List<WeaponKitItem> Items = new List<WeaponKitItem>();

		public int Id { get; set; }

		public bool Enabled { get; set; }

		public int CooldownSeconds { get; set; }

		public int PerPlayerLimit { get; set; }

		public int TotalLimit { get; set; }
	}

	public const decimal MaxWeight = 40m;

	private const int MaxKits = 32;

	private const int MaxItems = 10;

	private static readonly nLog Log = new nLog("Fractions.QuickSets");

	private static readonly ConcurrentDictionary<int, byte> Pending = new ConcurrentDictionary<int, byte>();

	public static Func<ExtPlayer, bool> CanUsePoint { get; set; } = (ExtPlayer _) => false;

	public static bool Applies(int fractionId)
	{
		return MajesticCrafts.Applies(fractionId);
	}

	public static void Register()
	{
		foreach (FractionData item in Manager.Fractions.Values.Where((FractionData stock) => Applies(stock.Id)))
		{
			if (!item.DefaultAccess.Contains(RankToAccess.ManageQuickSets))
			{
				item.DefaultAccess.Add(RankToAccess.ManageQuickSets);
			}
			if (!item.DefaultAccess.Contains(RankToAccess.ToggleQuickSets))
			{
				item.DefaultAccess.Add(RankToAccess.ToggleQuickSets);
			}
		}
	}

	public static bool CanManage(ExtPlayer player)
	{
		return HasAccess(player, RankToAccess.ManageQuickSets);
	}

	public static bool CanToggle(ExtPlayer player)
	{
		return HasAccess(player, RankToAccess.ToggleQuickSets);
	}

	private static bool HasAccess(ExtPlayer player, RankToAccess permission)
	{
		TableData tableData = SelectedStock(player);
		if (tableData is OrganizationData organizationData)
		{
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				return player.IsOrganizationAccess(permission, notify: false);
			}
			return true;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null && tableData is FractionData fractionData && Applies(fractionData.Id))
		{
			if (!fractionData.IsLeader(fractionMemberData.Rank))
			{
				return player.IsFractionAccess(permission, notify: false);
			}
			return true;
		}
		return false;
	}

	public static void Manage(ExtPlayer player)
	{
		Queue(player, requirePoint: false, async (Context ctx) =>
		{
			if (!(await Trigger.RunOnMainThreadAsync(() => CanManage(player) || CanToggle(player), "Manage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 102).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("soft:access_denied");
			}
			await PublishAsync(ctx, "client.frac.quickSets.manage").ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static void Open(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.IsOrgTableActive = QuickSetPoints.IsAtFamilyStock(player);
			Queue(player, requirePoint: true, (Context ctx) => PublishAsync(ctx, "client.frac.quickSets.open"));
		}
	}

	public static void Save(ExtPlayer player, string json)
	{
		Queue(player, requirePoint: false, async (Context ctx) =>
		{
			if (string.IsNullOrWhiteSpace(json) || json.Length > 32768)
			{
				throw new InvalidOperationException("soft:invalid_set");
			}
			EditRequest request;
			try
			{
				request = JsonConvert.DeserializeObject<EditRequest>(json);
			}
			catch (JsonException)
			{
				throw new InvalidOperationException("soft:invalid_set");
			}
			if (request == null)
			{
				throw new InvalidOperationException("soft:invalid_set");
			}
			await MutateAsync(ctx, async (MySqlConnection connection, MySqlTransaction tx, List<WeaponKitData> kits) =>
			{
				if (!(await Trigger.RunOnMainThreadAsync(() => CanManage(player) && Same(ctx), "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 125).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException("soft:access_denied");
				}
				WeaponKitData existing = ((request.Id > 0) ? kits.FirstOrDefault((WeaponKitData weaponKitData) => weaponKitData.Id == request.Id && weaponKitData.QuickSet) : null);
				if (request.Id < 0 || (request.Id > 0 && existing == null))
				{
					throw new InvalidOperationException("soft:set_not_found");
				}
				if (existing == null && Enumerable.Count(kits, (WeaponKitData weaponKitData) => weaponKitData.QuickSet) >= 32)
				{
					throw new InvalidOperationException("soft:set_limit");
				}
				HashSet<int> hashSet = (from row in await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, StockId(ctx), StockLocation(ctx), includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false)
					where row.AutoId > 0 && row.Count > 0 && IsAllowedItem(CraftProductCrates.Item(row))
					select (int)CraftProductCrates.Item(row)).ToHashSet();
				if (existing != null)
				{
					hashSet.UnionWith(existing.Items.Select((WeaponKitItem item) => item.Id));
				}
				Validate(request, ctx.Stock, hashSet);
				WeaponKitData kit = existing ?? new WeaponKitData
				{
					Id = kits.Select((WeaponKitData item) => item.Id).DefaultIfEmpty(0).Max() + 1,
					QuickSet = true
				};
				if (existing == null)
				{
					kits.Add(kit);
				}
				bool reset = kit.Mode != request.Mode || kit.CooldownSeconds != request.CooldownSeconds || kit.PerPlayerLimit != request.PerPlayerLimit || kit.TotalLimit != request.TotalLimit || !kit.Ranks.SequenceEqual(request.Ranks) || !kit.Departments.SequenceEqual(request.Departments) || JsonConvert.SerializeObject(kit.Items) != JsonConvert.SerializeObject(request.Items);
				bool flag = await Trigger.RunOnMainThreadAsync(() => CanToggle(player), "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 144).ConfigureAwait(continueOnCapturedContext: false);
				if (request.Enabled != kit.Enabled && !flag)
				{
					throw new InvalidOperationException("soft:toggle_denied");
				}
				if (request.Enabled && !kit.Enabled)
				{
					reset = true;
				}
				if (reset)
				{
					ResetUsage(kit);
				}
				kit.Name = request.Name.Trim();
				kit.Mode = request.Mode;
				kit.Enabled = request.Enabled;
				kit.Ranks = request.Ranks;
				kit.Departments = request.Departments;
				kit.Items = request.Items;
				kit.CooldownSeconds = request.CooldownSeconds;
				kit.PerPlayerLimit = request.PerPlayerLimit;
				kit.TotalLimit = request.TotalLimit;
				if (IsExhausted(kit))
				{
					kit.Enabled = false;
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			await ResultAsync(ctx, success: true, "Набор сохранён").ConfigureAwait(continueOnCapturedContext: false);
			await PublishAsync(ctx, "client.frac.quickSets.update").ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static void Toggle(ExtPlayer player, int kitId, bool enabled)
	{
		Queue(player, requirePoint: false, async (Context ctx) =>
		{
			await MutateAsync(ctx, async (MySqlConnection _, MySqlTransaction __, List<WeaponKitData> kits) =>
			{
				if (!(await Trigger.RunOnMainThreadAsync(() => CanToggle(player) && Same(ctx), "Toggle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 167).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException("soft:toggle_denied");
				}
				WeaponKitData weaponKitData = kits.FirstOrDefault((WeaponKitData item) => item.Id == kitId && item.QuickSet);
				if (weaponKitData == null)
				{
					throw new InvalidOperationException("soft:set_not_found");
				}
				if (enabled && !weaponKitData.Enabled)
				{
					ResetUsage(weaponKitData);
				}
				weaponKitData.Enabled = enabled;
			}).ConfigureAwait(continueOnCapturedContext: false);
			await ResultAsync(ctx, success: true, enabled ? "Набор открыт" : "Набор закрыт").ConfigureAwait(continueOnCapturedContext: false);
			await PublishAsync(ctx, "client.frac.quickSets.update").ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static void Delete(ExtPlayer player, int kitId)
	{
		Queue(player, requirePoint: false, async (Context ctx) =>
		{
			await MutateAsync(ctx, async (MySqlConnection _, MySqlTransaction __, List<WeaponKitData> kits) =>
			{
				if (!(await Trigger.RunOnMainThreadAsync(() => CanManage(player) && Same(ctx), "Delete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 182).ConfigureAwait(continueOnCapturedContext: false)))
				{
					throw new InvalidOperationException("soft:access_denied");
				}
				if (kits.RemoveAll((WeaponKitData kit) => kit.Id == kitId && kit.QuickSet) == 0)
				{
					throw new InvalidOperationException("soft:set_not_found");
				}
			}).ConfigureAwait(continueOnCapturedContext: false);
			await ResultAsync(ctx, success: true, "Набор удалён").ConfigureAwait(continueOnCapturedContext: false);
			await PublishAsync(ctx, "client.frac.quickSets.update").ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static void Take(ExtPlayer player, int kitId)
	{
		Queue(player, requirePoint: true, async (Context ctx) =>
		{
			await PrepareBagsAsync(ctx).ConfigureAwait(continueOnCapturedContext: false);
			IReadOnlyList<string> bagKeys = InventoryWriteChannel.OrderedBagKeys(ctx.Bags.Select((Bag bag) => bag.DataId).Append(StockId(ctx)).ToArray());
			InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(InventoryDomainService.NewOperationKey("fraction_quick_set", bagKeys), "fraction_quick_set", ctx.Uuid, bagKeys, async (MySqlConnection connection, MySqlTransaction tx) =>
			{
				string previousJson = await WeaponKitPersistence.ReadFractionAsync(connection, tx, ctx.Stock.Id, Side(ctx)).ConfigureAwait(continueOnCapturedContext: false);
				WeaponKitPersistence.TryParse(previousJson, out List<WeaponKitData> kits);
				WeaponKitData kit = kits.FirstOrDefault((WeaponKitData item) => item.Id == kitId && item.QuickSet);
				if (kit == null)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:set_not_found");
				}
				long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				string text = await Trigger.RunOnMainThreadAsync(() => TakeDenial(ctx, kit, now, checkPoint: true), "Take", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 204).ConfigureAwait(continueOnCapturedContext: false);
				if (text != "")
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + text);
				}
				if (!ValidStoredKit(kit))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:invalid_set");
				}
				List<ItemLedger.SlotSnap> owned = await LoadOwnedAsync(connection, tx, ctx).ConfigureAwait(continueOnCapturedContext: false);
				List<WeaponKitItem> wanted = Wanted(kit, owned);
				if (wanted.Count == 0)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:already_equipped");
				}
				List<ItemLedger.SlotSnap> sources = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, StockId(ctx), StockLocation(ctx), includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
				HashSet<int> usableSources = await MaterialCargoStore.UsableSqlIdsAsync(sources, ctx.PlayerId, ctx.Generation, ctx.Uuid).ConfigureAwait(continueOnCapturedContext: false);
				sources = sources.Where((ItemLedger.SlotSnap row) => usableSources.Contains(row.AutoId)).ToList();
				foreach (WeaponKitItem line in wanted)
				{
					if (sources.Where((ItemLedger.SlotSnap row) => CraftProductCrates.Item(row) == (ItemId)line.Id && row.Count > 0 && !ctx.LockedItems.Contains(row.AutoId)).Sum((Func<ItemLedger.SlotSnap, long>)((ItemLedger.SlotSnap row) => CraftProductCrates.Amount(row))) < line.Amount)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stock_shortage");
					}
				}
				List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
				foreach (WeaponKitItem line2 in wanted)
				{
					int remaining = line2.Amount;
					foreach (ItemLedger.SlotSnap source in from row in sources
						where CraftProductCrates.Item(row) == (ItemId)line2.Id && row.Count > 0 && !ctx.LockedItems.Contains(row.AutoId)
						orderby row.SlotId
						select row)
					{
						int amount = Math.Min(remaining, CraftProductCrates.Amount(source));
						if (source.ItemId == 684)
						{
							ItemLedger.CommitPlanResult commitPlanResult = await CraftProductCrates.ExtractAsync(connection, tx, source, amount, $"char_{ctx.Uuid}", "inventory", 35, ctx.PlayerId, ctx.Generation, ctx.Uuid, snaps).ConfigureAwait(continueOnCapturedContext: false);
							if (!commitPlanResult.Ok)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
							}
							snaps.AddRange(commitPlanResult.Snaps);
							remaining -= amount;
							if (remaining == 0)
							{
								break;
							}
						}
						else
						{
							List<ItemLedger.SlotSnap> targets = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{ctx.Uuid}", "inventory").ConfigureAwait(continueOnCapturedContext: false);
							List<InventorySlotSnapshot> snapshot = targets.Select(ToPlannerSlot).ToList();
							HashSet<int> usableTargets = await MaterialCargoStore.UsableSqlIdsAsync(targets, ctx.PlayerId, ctx.Generation, ctx.Uuid).ConfigureAwait(continueOnCapturedContext: false);
							usableTargets.UnionWith(from snap in snaps
								where snap.DataId == $"char_{ctx.Uuid}" && snap.Location == "inventory" && !snap.Deleted
								select snap.AutoId);
							bool stack = !targets.Any((ItemLedger.SlotSnap target) => !usableTargets.Contains(target.AutoId) && InventorySlotPlanner.CanStackOnto((ItemId)target.ItemId, target.Data, target.Price, (ItemId)source.ItemId, source.Data, source.Price));
							if (!InventorySlotPlanner.TryPlan(snapshot, (ItemId)source.ItemId, amount, source.Data, 35, stack, source.Price, out List<InventorySlotPlanStep> steps, out string failReason))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + failReason);
							}
							foreach (InventorySlotPlanStep item in steps)
							{
								ItemLedger.LedgerResult ledgerResult = await ItemLedger.MoveAtomicAsync(connection, tx, StockId(ctx), StockLocation(ctx), source.SlotId, item.CountDelta, $"char_{ctx.Uuid}", "inventory", (short)item.SlotId, 35, stack).ConfigureAwait(continueOnCapturedContext: false);
								if (!ledgerResult.Ok)
								{
									return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:inventory_changed");
								}
								snaps.AddRange(ledgerResult.Snaps);
							}
							remaining -= amount;
							if (remaining == 0)
							{
								break;
							}
						}
					}
				}
				if (!(await Trigger.RunOnMainThreadAsync(() => Same(ctx) && CanUsePoint(player) && Ready(player), "Take", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 263).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:player_changed");
				}
				if (kit.TotalTaken == int.MaxValue)
				{
					return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:set_limit");
				}
				kit.TotalTaken++;
				if (kit.PerPlayerLimit > 0 || kit.CooldownSeconds > 0)
				{
					if (kit.PerPlayerLimit == 0)
					{
						int[] array = (from entry in kit.Usage
							where entry.Value.LastTakenAt + (long)kit.CooldownSeconds * 1000L <= now
							select entry.Key).ToArray();
						foreach (int key in array)
						{
							kit.Usage.Remove(key);
						}
					}
					if (!kit.Usage.TryGetValue(ctx.Uuid, out WeaponKitUsage value))
					{
						if (kit.Usage.Count >= 2048)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:set_limit");
						}
						value = (kit.Usage[ctx.Uuid] = new WeaponKitUsage());
					}
					value.Taken = Math.Min(2147483646, value.Taken) + 1;
					value.LastTakenAt = now;
				}
				if (IsExhausted(kit))
				{
					kit.Enabled = false;
				}
				await WeaponKitPersistence.WriteFractionAsync(connection, tx, ctx.Stock.Id, previousJson, kits, Side(ctx)).ConfigureAwait(continueOnCapturedContext: false);
				return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
			}, JsonConvert.SerializeObject(new
			{
				stock = CraftingManager.StockKey(ctx.Stock),
				kitId = kitId
			}), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
			if (!executeResult.Ok)
			{
				throw new InvalidOperationException("soft:" + executeResult.Error);
			}
			await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Same(ctx))
				{
					NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(ctx.Player);
				}
			}, "Take", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 287).ConfigureAwait(continueOnCapturedContext: false);
			await ResultAsync(ctx, success: true, "Набор получен").ConfigureAwait(continueOnCapturedContext: false);
			await PublishAsync(ctx, "client.frac.quickSets.update").ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static InventorySlotSnapshot ToPlannerSlot(ItemLedger.SlotSnap row)
	{
		return new InventorySlotSnapshot
		{
			SqlId = ((!row.RamOnly) ? row.AutoId : 0),
			SlotId = row.SlotId,
			ItemId = (ItemId)row.ItemId,
			Count = row.Count,
			Data = row.Data,
			Price = row.Price
		};
	}

	private static TableSideKind Side(Context ctx)
	{
		if (!(ctx.Stock is OrganizationData))
		{
			return TableSideKind.Fraction;
		}
		return TableSideKind.Organization;
	}

	private static string StockLocation(Context ctx)
	{
		if (!(ctx.Stock is OrganizationData))
		{
			return "Fraction";
		}
		return "Organization";
	}

	private static string StockId(Context ctx)
	{
		return $"{StockLocation(ctx)}_{ctx.Stock.Id}";
	}

	private static TableData? SelectedStock(ExtPlayer player)
	{
		SessionData? sessionData = player.GetSessionData();
		if (sessionData == null || !sessionData.IsOrgTableActive)
		{
			return player.GetFractionData();
		}
		return player.GetOrganizationData();
	}

	private static Context? Capture(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		TableData tableData = SelectedStock(player);
		if (characterData == null || sessionData == null || tableData == null || (tableData is FractionData && !Applies(tableData.Id)))
		{
			return null;
		}
		Context ctx = new Context
		{
			Player = player,
			Character = characterData,
			Session = sessionData,
			Uuid = characterData.UUID,
			Stock = tableData,
			PlayerId = player.Value,
			Generation = sessionData.SessionGeneration,
			DeathEpoch = sessionData.DeathData.DeathEpoch
		};
		ctx.Bags.Add(new Bag
		{
			DataId = $"char_{ctx.Uuid}",
			Location = "inventory"
		});
		ctx.Bags.Add(new Bag
		{
			DataId = $"char_{ctx.Uuid}",
			Location = "fastSlots"
		});
		ctx.Bags.Add(new Bag
		{
			DataId = $"char_{ctx.Uuid}",
			Location = "accessories"
		});
		InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
		if (itemData != null && itemData.ItemId == ItemId.Bag && itemData.SqlId > 0 && !itemData.Locked)
		{
			ctx.Bags.Add(new Bag
			{
				DataId = $"backpack_{itemData.SqlId}",
				Location = "backpack"
			});
		}
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw($"char_{ctx.Uuid}", out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null)
		{
			foreach (ConcurrentDictionary<int, InventoryItemData> value5 in value.Values)
			{
				foreach (InventoryItemData value6 in value5.Values)
				{
					if (value6.SqlId <= 0)
					{
						continue;
					}
					if (!value6.Locked)
					{
						ItemsTrade? itemsTrade = sessionData.ItemsTrade;
						if (itemsTrade == null || !itemsTrade.IsSqlReserved(value6.SqlId))
						{
							continue;
						}
					}
					ctx.LockedItems.Add(value6.SqlId);
				}
			}
		}
		if (value != null && value.TryGetValue("inventory", out var value2))
		{
			foreach (InventoryItemData item in value2.Values.Where((InventoryItemData item) => item.ItemId == ItemId.MedicalBag && item.SqlId > 0 && item.Count == 1 && !ctx.LockedItems.Contains(item.SqlId)))
			{
				ctx.Bags.Add(new Bag
				{
					DataId = $"container_{item.SqlId}",
					Location = "container"
				});
			}
		}
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetRaw(StockId(ctx), out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value3) && value3 != null && value3.TryGetValue(StockLocation(ctx), out var value4))
		{
			foreach (InventoryItemData item2 in value4.Values.Where((InventoryItemData item) => item.Locked))
			{
				ctx.LockedItems.Add(item2.SqlId);
			}
		}
		return ctx;
	}

	private static bool Same(Context ctx)
	{
		if (Trigger.TryResolvePlayer(ctx.PlayerId, ctx.Generation, requireGeneration: true, out ExtPlayer player) && (object)player == ctx.Player && ctx.Character == player.GetCharacterData() && ctx.Session == player.GetSessionData() && player.GetSessionData().DeathData.DeathEpoch == ctx.DeathEpoch)
		{
			return ctx.Stock == SelectedStock(player);
		}
		return false;
	}

	private static bool Ready(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData != null && characterData != null && !sessionData.LookingStats && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia && characterData.DemorganTime <= 0)
		{
			return characterData.ArrestTime <= 0;
		}
		return false;
	}

	private static void Queue(ExtPlayer player, bool requirePoint, Func<Context, Task> work)
	{
		if (!Trigger.IsOnMainThread)
		{
			int id = player.Value;
			int generation = player.GetSessionData()?.SessionGeneration ?? 0;
			int uuid = player.GetUUID();
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(id, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					Queue(player2, requirePoint, work);
				}
			}, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 362);
			return;
		}
		Context ctx = Capture(player);
		if (ctx == null)
		{
			ClientEvents.client_frac_quickSets_result(player, false, "Вы не состоите в подходящей фракции или семье");
		}
		else if (requirePoint && (!CanUsePoint(player) || !Ready(player)))
		{
			ClientEvents.client_frac_quickSets_result(player, false, "Получение набора доступно у точки выдачи");
		}
		else if (Pending.Count >= 2048 || !Pending.TryAdd(ctx.Uuid, 0))
		{
			ClientEvents.client_frac_quickSets_result(player, false, "Дождитесь завершения предыдущего действия");
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				using (SqlExecutionScope.Enter(ct))
				{
					ct.ThrowIfCancellationRequested();
					if (!(await Trigger.RunOnMainThreadAsync(() => Same(ctx), "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 391).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return;
					}
					await work(ctx).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception ex)
			{
				string text = (ex.Message.StartsWith("soft:", StringComparison.Ordinal) ? ex.Message.Substring(5) : "server_error");
				if (text == "server_error")
				{
					Log.Write($"Operation failed uuid={ctx.Uuid}: {ex}");
				}
				await ResultAsync(ctx, success: false, Message(text)).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				Pending.TryRemove(ctx.Uuid, out var _);
			}
		}, player.Value, default, 30000, TaskQueueWorkPolicy.ExecuteAll, "Queue", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 385) != TaskQueueAdmitResult.Accepted)
		{
			Pending.TryRemove(ctx.Uuid, out var _);
			ClientEvents.client_frac_quickSets_result(player, false, "Очередь занята. Повторите позже");
		}
	}

	private static async Task<MySqlConnection> ConnectAsync()
	{
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
		try
		{
			await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			return connection;
		}
		catch
		{
			await connection.DisposeAsync().ConfigureAwait(continueOnCapturedContext: false);
			throw;
		}
	}

	private static async Task MutateAsync(Context ctx, Func<MySqlConnection, MySqlTransaction, List<WeaponKitData>, Task> mutate)
	{
		await using MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		string previous = await WeaponKitPersistence.ReadFractionAsync(connection, tx, ctx.Stock.Id, Side(ctx)).ConfigureAwait(continueOnCapturedContext: false);
		WeaponKitPersistence.TryParse(previous, out List<WeaponKitData> kits);
		await mutate(connection, tx, kits).ConfigureAwait(continueOnCapturedContext: false);
		await WeaponKitPersistence.WriteFractionAsync(connection, tx, ctx.Stock.Id, previous, kits, Side(ctx)).ConfigureAwait(continueOnCapturedContext: false);
		await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task PrepareBagsAsync(Context ctx)
	{
		foreach (string dataId in ctx.Bags.Select((Bag bag) => bag.DataId).Append(StockId(ctx)).Distinct())
		{
			if (!(await LocationHydrationFlight.EnsureAsync(dataId, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(dataId)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new InvalidOperationException("soft:inventory_unavailable");
			}
		}
	}

	private static async Task<List<ItemLedger.SlotSnap>> LoadOwnedAsync(MySqlConnection connection, MySqlTransaction tx, Context ctx)
	{
		List<ItemLedger.SlotSnap> rows = new List<ItemLedger.SlotSnap>();
		foreach (Bag item in ctx.Bags.OrderBy((Bag bag2) => bag2.DataId, StringComparer.Ordinal).ThenBy((Bag bag2) => bag2.Location, StringComparer.Ordinal))
		{
			List<ItemLedger.SlotSnap> list = rows;
			list.AddRange(await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, item.DataId, item.Location).ConfigureAwait(continueOnCapturedContext: false));
		}
		List<ItemLedger.SlotSnap> source = rows.Where((ItemLedger.SlotSnap row) => row.DataId == $"char_{ctx.Uuid}").ToList();
		foreach (Bag bag in ctx.Bags.Where((Bag bag2) => bag2.DataId != $"char_{ctx.Uuid}"))
		{
			int id = int.Parse(bag.DataId.Substring(bag.DataId.IndexOf('_') + 1));
			if (!source.Any((ItemLedger.SlotSnap row) =>
			{
				if (row.AutoId == id && row.Count == 1 && !ctx.LockedItems.Contains(id))
				{
					if (!(bag.Location == "backpack"))
					{
						if (row.ItemId == 630)
						{
							return row.Location == "inventory";
						}
						return false;
					}
					if (row.ItemId == -5 && row.Location == "accessories")
					{
						return row.SlotId == 8;
					}
					return false;
				}
				return false;
			}))
			{
				throw new InvalidOperationException("soft:inventory_changed");
			}
		}
		return rows;
	}

	private static List<WeaponKitItem> Wanted(WeaponKitData kit, List<ItemLedger.SlotSnap> owned)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		Dictionary<int, long> counts = new Dictionary<int, long>();
		if (kit.Mode == "equipment")
		{
			foreach (ItemLedger.SlotSnap item2 in owned.Where((ItemLedger.SlotSnap row) => row.ItemId != 0 && row.Count > 0))
			{
				string item = ((item2.AutoId > 0) ? ("sql:" + item2.AutoId) : (item2.DataId + ":" + item2.Location + ":" + item2.SlotId));
				if (hashSet.Add(item))
				{
					counts.TryGetValue(item2.ItemId, out var value);
					counts[item2.ItemId] = value + item2.Count;
				}
			}
		}
		return (from weaponKitItem in kit.Items
			select new WeaponKitItem
			{
				Id = weaponKitItem.Id,
				Amount = (int)Math.Max(0L, weaponKitItem.Amount - (counts.TryGetValue(weaponKitItem.Id, out var value2) ? value2 : 0))
			} into weaponKitItem
			where weaponKitItem.Amount > 0
			select weaponKitItem).ToList();
	}

	private static bool IsAllowedItem(ItemId itemId)
	{
		if (NeptuneEvo.Chars.Repository.CanAddItemId(itemId) && itemId != ItemId.CraftProductCrate && itemId != ItemId.Bag && itemId != ItemId.MedicalBag && itemId != ItemId.Material && itemId != ItemId.MedicalMaterial && itemId != ItemId.TechnicalMaterial && itemId != ItemId.WeaponMaterialCrate && itemId != ItemId.MedicalMaterialCrate)
		{
			return itemId != ItemId.TechnicalMaterialCrate;
		}
		return false;
	}

	private static void Validate(EditRequest request, TableData stock, HashSet<int> allowed)
	{
		if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 3 || request.Name.Trim().Length > 30 || request.Name.Any(char.IsControl) || (request.Mode != "issuance" && request.Mode != "equipment") || request.CooldownSeconds < 0 || request.CooldownSeconds > 604800 || request.PerPlayerLimit < 0 || request.PerPlayerLimit > 100000 || request.TotalLimit < 0 || request.TotalLimit > 1000000 || (request.TotalLimit > 0 && request.TotalLimit < 5) || request.Items == null || request.Items.Count == 0 || request.Items.Count > 10 || request.Items.Any((WeaponKitItem item) => item == null || item.Amount <= 0 || item.Amount > 100000 || !allowed.Contains(item.Id) || !IsAllowedItem((ItemId)item.Id)) || request.Items.Select((WeaponKitItem item) => item.Id).Distinct().Count() != request.Items.Count || request.Ranks == null || request.Ranks.Count > 30 || request.Ranks.Any((int rank) => !stock.Ranks.ContainsKey(rank)) || request.Departments == null || request.Departments.Count > 100 || request.Departments.Any((int department) => !stock.Departments.ContainsKey(department)))
		{
			throw new InvalidOperationException("soft:invalid_set");
		}
		request.Ranks = (from id in request.Ranks.Distinct()
			orderby id
			select id).ToList();
		request.Departments = (from id in request.Departments.Distinct()
			orderby id
			select id).ToList();
		request.Items = request.Items.OrderBy((WeaponKitItem item) => item.Id).ToList();
		if (Weight(request.Items) > 40m)
		{
			throw new InvalidOperationException("soft:weight_limit");
		}
	}

	private static bool ValidStoredKit(WeaponKitData kit)
	{
		if (kit.Items.Count > 0 && kit.Items.Count <= 10 && kit.Items.All((WeaponKitItem item) => item != null && item.Amount > 0 && item.Amount <= 100000 && IsAllowedItem((ItemId)item.Id)) && kit.Items.Select((WeaponKitItem item) => item.Id).Distinct().Count() == kit.Items.Count && Weight(kit.Items) <= 40m && (kit.Mode == "issuance" || kit.Mode == "equipment") && kit.CooldownSeconds >= 0 && kit.CooldownSeconds <= 604800 && kit.PerPlayerLimit >= 0)
		{
			return kit.TotalLimit >= 0;
		}
		return false;
	}

	private static decimal Weight(IEnumerable<WeaponKitItem> items)
	{
		return items.Sum((WeaponKitItem item) => FactionItemWeight.Get((ItemId)item.Id) * (decimal)item.Amount);
	}

	private static bool IsExhausted(WeaponKitData kit)
	{
		if (kit.TotalLimit > 0)
		{
			return kit.TotalTaken >= kit.TotalLimit;
		}
		return false;
	}

	private static void ResetUsage(WeaponKitData kit)
	{
		kit.TotalTaken = 0;
		kit.Usage.Clear();
	}

	private static string TakeDenial(Context ctx, WeaponKitData kit, long now, bool checkPoint)
	{
		if (!Same(ctx) || !Ready(ctx.Player))
		{
			return "player_changed";
		}
		if (checkPoint && !CanUsePoint(ctx.Player))
		{
			return "point_required";
		}
		if (!GunStockAccessService.IsGunStockOpen(ctx.Stock))
		{
			return "stock_closed";
		}
		if (ctx.Stock is OrganizationData organizationData && (!organizationData.Status || !organizationData.Stock || ctx.Player.GetOrganizationMemberData()?.Rank < organizationData.WarehouseMinRank))
		{
			return "access_denied";
		}
		if (!kit.Enabled || IsExhausted(kit))
		{
			return "set_closed";
		}
		MemberData memberData = ((ctx.Stock is OrganizationData) ? ((MemberData)ctx.Player.GetOrganizationMemberData()) : ((MemberData)ctx.Player.GetFractionMemberData()));
		if (memberData == null || (kit.Ranks.Count > 0 && !kit.Ranks.Contains(memberData.Rank)) || (kit.Departments.Count > 0 && !kit.Departments.Contains(memberData.DepartmentId)))
		{
			return "access_denied";
		}
		if (ctx.Stock is FractionData && !CraftingManager.CanAccessCraftStock(ctx.Player, ctx.Stock))
		{
			return "access_denied";
		}
		if (kit.Usage.TryGetValue(ctx.Uuid, out WeaponKitUsage value))
		{
			if (kit.PerPlayerLimit > 0 && value.Taken >= kit.PerPlayerLimit)
			{
				return "personal_limit";
			}
			if (value.LastTakenAt + (long)kit.CooldownSeconds * 1000L > now)
			{
				return "cooldown";
			}
		}
		return "";
	}

	private static async Task PublishAsync(Context ctx, string wire)
	{
		await PrepareBagsAsync(ctx).ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlConnection connection = await ConnectAsync().ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlTransaction tx = await connection.BeginTransactionAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		WeaponKitPersistence.TryParse(await WeaponKitPersistence.ReadFractionAsync(connection, tx, ctx.Stock.Id, Side(ctx)).ConfigureAwait(continueOnCapturedContext: false), out List<WeaponKitData> kits);
		List<ItemLedger.SlotSnap> source = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, StockId(ctx), StockLocation(ctx), includeInvalidSlots: false, includeRamOccupancy: false).ConfigureAwait(continueOnCapturedContext: false);
		HashSet<int> usableSource = await MaterialCargoStore.UsableSqlIdsAsync(source, ctx.PlayerId, ctx.Generation, ctx.Uuid).ConfigureAwait(continueOnCapturedContext: false);
		List<ItemLedger.SlotSnap> owned = await LoadOwnedAsync(connection, tx, ctx).ConfigureAwait(continueOnCapturedContext: false);
		await tx.RollbackAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		Dictionary<int, long> ready = (from row in source
			where row.Count > 0 && usableSource.Contains(row.AutoId) && !ctx.LockedItems.Contains(row.AutoId) && IsAllowedItem(CraftProductCrates.Item(row))
			group row by (int)CraftProductCrates.Item(row)).ToDictionary((IGrouping<int, ItemLedger.SlotSnap> group) => group.Key, (IGrouping<int, ItemLedger.SlotSnap> group) => ((IEnumerable<ItemLedger.SlotSnap>)group).Sum((Func<ItemLedger.SlotSnap, long>)((ItemLedger.SlotSnap row) => CraftProductCrates.Amount(row))));
		IEnumerable<int> catalogIds = ready.Keys.Concat(kits.Where((WeaponKitData kit) => kit.QuickSet).SelectMany((WeaponKitData kit) => kit.Items.Select((WeaponKitItem item) => item.Id))).Distinct();
		long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Same(ctx))
			{
				var value = new
				{
					ownerId = CraftingManager.StockKey(ctx.Stock),
					ownerName = ctx.Stock.Name,
					serverTime = now,
					maxWeight = 40m,
					hasManageAccess = CanManage(ctx.Player),
					hasToggleAccess = CanToggle(ctx.Player),
					catalog = (from id in catalogIds
						where IsAllowedItem((ItemId)id)
						select new
						{
							id = id,
							name = NeptuneEvo.Chars.Repository.ItemsInfo[(ItemId)id].Name,
							weight = FactionItemWeight.Get((ItemId)id),
							available = (ready.TryGetValue(id, out var value2) ? value2 : 0)
						}).ToList(),
					ranks = (from rank in ctx.Stock.Ranks
						orderby rank.Key
						select new
						{
							id = rank.Key,
							name = rank.Value.Name
						}).ToList(),
					departments = (from department in ctx.Stock.Departments
						orderby department.Key
						select new
						{
							id = department.Key,
							name = department.Value.Name
						}).ToList(),
					kits = kits.Where((WeaponKitData kit) => kit.QuickSet).Select((WeaponKitData kit) =>
					{
						List<WeaponKitItem> list = Wanted(kit, owned);
						long num = ((list.Count == 0) ? 0 : list.Select((WeaponKitItem item) => (!ready.TryGetValue(item.Id, out var value3)) ? 0 : (value3 / item.Amount)).Min());
						if (kit.TotalLimit > 0)
						{
							num = Math.Min(num, Math.Max(0, kit.TotalLimit - kit.TotalTaken));
						}
						kit.Usage.TryGetValue(ctx.Uuid, out WeaponKitUsage value2);
						string text = TakeDenial(ctx, kit, now, checkPoint: false);
						if (text == "" && !ValidStoredKit(kit))
						{
							text = "invalid_set";
						}
						if (text == "" && list.Count == 0)
						{
							text = "already_equipped";
						}
						if (text == "" && num == 0L)
						{
							text = "stock_shortage";
						}
						return new
						{
							id = kit.Id,
							name = kit.Name,
							mode = kit.Mode,
							enabled = kit.Enabled,
							ranks = kit.Ranks,
							departments = kit.Departments,
							items = kit.Items.Select((WeaponKitItem item) => new
							{
								id = item.Id,
								amount = item.Amount
							}).ToList(),
							cooldownSeconds = kit.CooldownSeconds,
							perPlayerLimit = kit.PerPlayerLimit,
							totalLimit = kit.TotalLimit,
							totalTaken = kit.TotalTaken,
							personalTaken = (value2?.Taken ?? 0),
							available = num,
							canTakeAt = (value2?.LastTakenAt ?? 0) + (long)kit.CooldownSeconds * 1000L,
							weight = Weight(kit.Items),
							canTake = (text == ""),
							reason = ((text == "") ? "" : Message(text))
						};
					}).ToList()
				};
				Trigger.ClientEvent(ctx.Player, wire, JsonConvert.SerializeObject(value));
			}
		}, "PublishAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 549).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static Task ResultAsync(Context ctx, bool success, string message)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			if (Same(ctx))
			{
				ClientEvents.client_frac_quickSets_result(ctx.Player, success, message);
			}
		}, "ResultAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\QuickSetService.cs", 590);
	}

	private static string Message(string reason)
	{
		return reason switch
		{
			"access_denied" => "Нет доступа к набору", 
			"toggle_denied" => "Нет права открывать и закрывать наборы", 
			"set_not_found" => "Набор не найден", 
			"invalid_set" => "Проверьте название, предметы и настройки набора", 
			"weight_limit" => "Вес набора не должен превышать 40 кг", 
			"set_limit" => "Достигнут лимит наборов или получений", 
			"set_closed" => "Набор закрыт", 
			"stock_closed" => "Склад закрыт", 
			"personal_limit" => "Достигнут личный лимит получений", 
			"cooldown" => "Дождитесь окончания перерыва между получениями", 
			"stock_shortage" => "На складе не хватает предметов для набора", 
			"already_equipped" => "Все предметы набора уже есть у вас", 
			"no_free_slot" => "Освободите место в инвентаре", 
			"inventory_changed" => "Инвентарь изменился. Повторите действие", 
			"point_required" => "Подойдите к точке выдачи наборов", 
			"player_changed" => "Получение набора сейчас недоступно", 
			"inventory_unavailable" => "Склад или инвентарь временно недоступен", 
			_ => "Не удалось выполнить действие. Повторите позже", 
		};
	}
}
