using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.Players;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Organizations;

public class MaterialPerks : Script
{
	private static readonly ConcurrentDictionary<(int, string), DateTime> Ready = new ConcurrentDictionary<(int, string), DateTime>();

	public static readonly (string Key, string Title, string Dependency, int Price, int Hours, int Level, int Members)[] Definitions = new (string, string, string, int, int, int, int)[10]
	{
		("controlWar", "Контроль территорий", "", 1350000, 1, 3, 10),
		("vehicleMaterials-bobcatxl", "Матовозка Bobcat XL · 1 т", "controlWar", 7500000, 0, 3, 10),
		("vehicleMaterials-speedo", "Матовозка Speedo · 2 т", "vehicleMaterials-bobcatxl", 15000000, 0, 5, 20),
		("vehicleMaterials-guardian", "Матовозка Guardian · 4 т", "vehicleMaterials-speedo", 30000000, 0, 7, 25),
		("airDropCapture", "Война за AirDrop", "vehicleMaterials-bobcatxl", 3030000, 24, 5, 20),
		("interceptionOfTransport", "Перехват транспорта", "airDropCapture", 4550000, 24, 7, 40),
		("robPlayers", "Ограбления игроков", "", 350000, 6, 1, 2),
		("robBiz", "Ограбления бизнеса", "robPlayers", 1400000, 24, 3, 10),
		("robBank", "Ограбления банков", "robBiz", 2800000, 48, 6, 30),
		("attackOnTheArmy", "Нападение на армию", "robBank", 6800000, 48, 8, 50)
	};

	public static bool IsTransportPerk(string perk)
	{
		return perk.StartsWith("vehicleMaterials-", StringComparison.Ordinal);
	}

	public static DateTime? ReadyAt(int organization, string perk)
	{
		if (!Ready.TryGetValue((organization, perk), out var value))
		{
			return null;
		}
		return value;
	}

	public static bool Has(int organization, string perk)
	{
		DateTime? dateTime = ReadyAt(organization, perk);
		if (dateTime.HasValue)
		{
			DateTime valueOrDefault = dateTime.GetValueOrDefault();
			return valueOrDefault <= ServerTime.NowMsk;
		}
		return false;
	}

	public static bool HasMansion(OrganizationData organization)
	{
		House houseById = HouseManager.GetHouseById(organization.HouseId);
		if (houseById != null && houseById.Type == 11)
		{
			return houseById.OwnerUuid == organization.OwnerUUID;
		}
		return false;
	}

	public static bool CanAttack(OrganizationData organization)
	{
		if (!organization.IsFrozen())
		{
			if (!HasMansion(organization))
			{
				if (organization.OrgLevel >= 8)
				{
					return Has(organization.Id, "attackOnTheArmy");
				}
				return false;
			}
			return true;
		}
		return false;
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Organizations.MaterialPerks.Start", Start))
		{
			return;
		}
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				using MySqlCommand command = new MySqlCommand("SELECT organization_id,perk,ready_at FROM family_material_perks");
				using DataTable dataTable = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable == null)
				{
					throw new InvalidOperationException("Family material perks load failed");
				}
				foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
				{
					Ready[(Convert.ToInt32(item[0]), Convert.ToString(item[1]))] = Convert.ToDateTime(item[2]);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialPerks.cs", 50);
	}

	public static Task<bool> Buy(ExtPlayer player, string perk)
	{
		(string Key, string Title, string Dependency, int Price, int Hours, int Level, int Members) definition = Array.Find(Definitions, ((string Key, string Title, string Dependency, int Price, int Hours, int Level, int Members) entry) => entry.Key == perk);
		if (definition.Key == null)
		{
			return Task.FromResult(result: false);
		}
		OrganizationData organization = player.GetOrganizationData();
		if (organization == null || ReadyAt(organization.Id, perk).HasValue)
		{
			return Task.FromResult(result: false);
		}
		int id = organization.Id;
		int uuid = player.GetUUID();
		int playerId = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		int price = definition.Price;
		int hours = definition.Hours;
		SemaphoreSlim gate = TreasuryBalance.OrganizationGate(id);
		string key = $"family:material_perk:{id}:{perk}:{Guid.NewGuid():N}";
		FamilyMaterialVehicles.Purchase vehiclePurchase = null;
		bool held = false;
		bool captured = false;
		long before = 0L;
		bool finalized = false;
		DateTime at = ServerTime.NowMsk.AddHours(hours);
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!held)
				{
					await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					held = true;
				}
				if (!captured)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						before = organization.Money;
						if (IsTransportPerk(perk))
						{
							vehiclePurchase = FamilyMaterialVehicles.Capture(organization, perk);
						}
					}, ct, "Buy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialPerks.cs", 83).ConfigureAwait(continueOnCapturedContext: false);
					captured = true;
				}
				string operationKey = key;
				int actorUuid = uuid;
				string[] array = new string[3]
				{
					$"organization_treasury_{id}",
					(vehiclePurchase == null) ? $"organization_vehicles_{id}" : VehicleManager.GetVehicleToInventory(vehiclePurchase.Number),
					null
				};
				FamilyMaterialVehicles.Purchase purchase = vehiclePurchase;
				array[2] = ((purchase != null && purchase.PreviousNumber.Length > 0) ? VehicleManager.GetVehicleToInventory(vehiclePurchase.PreviousNumber) : $"organization_vehicles_{id}");
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, "family_material_perk", actorUuid, InventoryWriteChannel.OrderedBagKeys(array), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetOrganizationData() == organization && player2.IsOrganizationAccess(RankToAccess.OrgUpgrate, notify: false) && !organization.IsFrozen() && organization.OrgLevel >= definition.Level, "Buy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialPerks.cs", 95).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, tx, SqlExecutionScope.CurrentToken, "organizations", "family_material_perks").ConfigureAwait(continueOnCapturedContext: false);
					using MySqlCommand existing = new MySqlCommand("SELECT COUNT(*) FROM family_material_perks WHERE organization_id=@id AND perk=@perk", connection, tx);
					existing.Parameters.AddWithValue("@id", id);
					existing.Parameters.AddWithValue("@perk", perk);
					if (Convert.ToInt32(await existing.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) > 0)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:already_owned");
					}
					if (definition.Dependency.Length > 0)
					{
						using MySqlCommand prerequisite = new MySqlCommand("SELECT COUNT(*) FROM family_material_perks WHERE organization_id=@id AND perk=@dependency AND ready_at<=@now", connection, tx);
						prerequisite.Parameters.AddWithValue("@dependency", definition.Dependency);
						prerequisite.Parameters.AddWithValue("@id", id);
						prerequisite.Parameters.AddWithValue("@now", ServerTime.NowMsk);
						if (Convert.ToInt32(await prerequisite.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) != 1)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:prerequisite");
						}
					}
					using (MySqlCommand prerequisite = new MySqlCommand("SELECT COUNT(*) FROM orgranks WHERE id=@id", connection, tx))
					{
						prerequisite.Parameters.AddWithValue("@id", id);
						if (Convert.ToInt32(await prerequisite.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) < definition.Members)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:members");
						}
					}
					if (IsTransportPerk(perk))
					{
						List<ItemLedger.MutationSnap> list = ((vehiclePurchase != null) ? (await FamilyMaterialVehicles.CommitAsync(connection, tx, organization, vehiclePurchase).ConfigureAwait(continueOnCapturedContext: false)) : null);
						List<ItemLedger.MutationSnap> list2 = list;
						if (list2 == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:vehicle_unavailable");
						}
						snaps.AddRange(list2);
					}
					if (before < price)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:insufficient_funds");
					}
					using MySqlCommand debit = new MySqlCommand("UPDATE organizations SET Money=@money WHERE Organization=@id", connection, tx);
					debit.Parameters.AddWithValue("@money", before - price);
					debit.Parameters.AddWithValue("@id", id);
					if (await debit.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:organization_missing");
					}
					using MySqlCommand insert = new MySqlCommand("INSERT INTO family_material_perks(organization_id,perk,ready_at) VALUES(@id,@perk,@at)", connection, tx);
					insert.Parameters.AddWithValue("@id", id);
					insert.Parameters.AddWithValue("@perk", perk);
					insert.Parameters.AddWithValue("@at", at);
					await insert.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				bool flag = !result.Ok && !FractionCraftService.IsTerminalFailure(result.Error);
				if (flag)
				{
					bool flag2;
					switch (result.Error)
					{
					case "already_owned":
					case "prerequisite":
					case "members":
					case "insufficient_funds":
					case "organization_missing":
					case "vehicle_unavailable":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = !flag2;
				}
				if (flag)
				{
					return false;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!finalized)
					{
						finalized = true;
						if (result.Ok)
						{
							Ready[(id, perk)] = at;
							organization.Money = TreasuryBalance.Merge(organization.Money, before, before - price);
						}
						if (held)
						{
							held = false;
							gate.Release();
						}
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2))
						{
							ExtPlayer player3 = player2;
							int type = ((!result.Ok) ? 1 : 2);
							string msg = ((!result.Ok) ? ((result.Error == "vehicle_unavailable") ? "Освободите место в гараже; для улучшения верните матовозку в гараж" : $"Проверьте казну, предыдущий перк, уровень {definition.Level} и наличие {definition.Members} участников") : ((hours == 0) ? "Матовозка оплачена и доставляется в гараж семьи" : $"Улучшение оплачено. Готовность через {hours} ч."));
							Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
							NeptuneEvo.Organizations.Table.Modules.Repository.Load(player2, "perkTree");
						}
					}
				}, "Buy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\MaterialPerks.cs", 132).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		return Task.FromResult(result: true);
	}
}
