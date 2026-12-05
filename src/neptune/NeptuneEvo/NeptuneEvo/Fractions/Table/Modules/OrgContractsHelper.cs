using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Tasks.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class OrgContractsHelper
{
	private static readonly nLog Log = new nLog("OrgContractsHelper");

	private static readonly OrgContractEntry[] Templates = new OrgContractEntry[3]
	{
		new OrgContractEntry
		{
			Id = "supply_run",
			Title = "Поставка материалов",
			Description = "Доставьте 100 единиц материалов на склад семьи",
			Reward = 25000L,
			Deadline = "48ч",
			Status = "available",
			Progress = 0,
			Target = 100,
			Type = "supply_run"
		},
		new OrgContractEntry
		{
			Id = "territory_hold",
			Title = "Удержание территории",
			Description = "Удерживайте 3 зоны под контролем семьи",
			Reward = 50000L,
			Deadline = "72ч",
			Status = "available",
			Progress = 0,
			Target = 3,
			Type = "territory_hold"
		},
		new OrgContractEntry
		{
			Id = "weapon_scheme",
			Title = "Сбор чертежей",
			Description = "Соберите 5 чертежей для семьи",
			Reward = 75000L,
			Deadline = "24ч",
			Status = "available",
			Progress = 0,
			Target = 5,
			Type = "weapon_scheme"
		}
	};

	public static OrgContractsState LoadState(OrganizationData organizationData)
	{
		if (string.IsNullOrWhiteSpace(organizationData.IpadContracts))
		{
			return CreateDefaultState(organizationData);
		}
		try
		{
			OrgContractsState orgContractsState = JsonConvert.DeserializeObject<OrgContractsState>(organizationData.IpadContracts);
			if (orgContractsState?.Contracts == null || orgContractsState.Contracts.Count == 0)
			{
				return CreateDefaultState(organizationData);
			}
			orgContractsState.Reputation = Math.Max(orgContractsState.Reputation, CalcReputation(organizationData));
			orgContractsState.Exp = Math.Max(orgContractsState.Exp, CalcExp(organizationData));
			return orgContractsState;
		}
		catch
		{
			return CreateDefaultState(organizationData);
		}
	}

	public static void SaveState(OrganizationData organizationData, OrgContractsState state)
	{
		organizationData.IpadContracts = JsonConvert.SerializeObject(state);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == organizationData.Id).Set((global::Database.Organizations o) => o.IpadContracts, organizationData.IpadContracts).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveState", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\OrgContractsHelper.cs", 105) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrgContractsHelper admit rejected");
		}
	}

	public static object BuildEnvelope(OrganizationData organizationData)
	{
		OrgContractsState orgContractsState = LoadState(organizationData);
		List<object> list = new List<object>();
		foreach (OrgContractEntry contract in orgContractsState.Contracts)
		{
			list.Add(new
			{
				id = contract.Id,
				title = contract.Title,
				description = contract.Description,
				reward = contract.Reward,
				deadline = contract.Deadline,
				status = contract.Status,
				progress = contract.Progress,
				target = contract.Target,
				type = contract.Type
			});
		}
		if (organizationData.CrimeOptions)
		{
			foreach (KeyValuePair<string, bool> scheme in organizationData.Schemes)
			{
				int num = (NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.TryGetValue(scheme.Key, out var value) ? value : 0);
				list.Add(new
				{
					title = "Чертёж " + scheme.Key,
					reward = ((num > 0) ? num : 0),
					deadline = "—",
					status = (scheme.Value ? "Активен" : "Не куплен"),
					type = scheme.Key
				});
			}
		}
		return new
		{
			reputation = orgContractsState.Reputation,
			exp = orgContractsState.Exp,
			money = organizationData.Money,
			contracts = list,
			bots = orgContractsState.Bots
		};
	}

	public static void HandleAction(ExtPlayer player, OrganizationData organizationData, string action, string payload)
	{
		if (!organizationData.CrimeOptions)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Контракты доступны для криминальных семей", 3000);
			return;
		}
		OrgContractsState orgContractsState = LoadState(organizationData);
		OrgContractEntry orgContractEntry = orgContractsState.Contracts.FirstOrDefault((OrgContractEntry c) => c.Id == payload || c.Type == payload);
		if (orgContractEntry == null)
		{
			return;
		}
		switch (action)
		{
		default:
			return;
		case "accept":
			if (orgContractEntry.Status != "available")
			{
				return;
			}
			orgContractEntry.Status = "active";
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Контракт принят", 3000);
			break;
		case "claim":
			if (orgContractEntry.Status != "ready" && orgContractEntry.Progress < orgContractEntry.Target)
			{
				return;
			}
			lock (NeptuneEvo.Organizations.Manager.GetStockLock(organizationData.Id))
			{
				if (orgContractEntry.Status == "completed")
				{
					return;
				}
				if (organizationData.Money < 0)
				{
					organizationData.Money = 0L;
				}
				orgContractEntry.Status = "completed";
				orgContractEntry.Progress = orgContractEntry.Target;
				organizationData.Money += orgContractEntry.Reward;
				orgContractsState.Reputation += 5;
				orgContractsState.Exp += 10;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Награда ${orgContractEntry.Reward:N0} зачислена", 3000);
			break;
		case "cancel":
			if (orgContractEntry.Status != "active")
			{
				return;
			}
			orgContractEntry.Status = "available";
			orgContractEntry.Progress = 0;
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Контракт отменён", 3000);
			break;
		}
		SaveState(organizationData, orgContractsState);
	}

	public static void BumpProgress(OrganizationData organizationData, string contractId, int amount = 1)
	{
		OrgContractsState orgContractsState = LoadState(organizationData);
		OrgContractEntry orgContractEntry = orgContractsState.Contracts.FirstOrDefault((OrgContractEntry c) => c.Id == contractId || c.Type == contractId);
		if (orgContractEntry != null && !(orgContractEntry.Status != "active"))
		{
			orgContractEntry.Progress = Math.Min(orgContractEntry.Target, orgContractEntry.Progress + amount);
			if (orgContractEntry.Progress >= orgContractEntry.Target)
			{
				orgContractEntry.Status = "ready";
			}
			SaveState(organizationData, orgContractsState);
		}
	}

	public static void TryBumpFromGameplay(OrganizationData organizationData, string contractType, int amount = 1)
	{
		if (organizationData != null && organizationData.CrimeOptions && amount > 0)
		{
			BumpProgress(organizationData, contractType, amount);
		}
	}

	private static OrgContractsState CreateDefaultState(OrganizationData organizationData)
	{
		OrgContractsState orgContractsState = new OrgContractsState
		{
			Reputation = CalcReputation(organizationData),
			Exp = CalcExp(organizationData),
			Bots = new List<object>
			{
				new
				{
					name = "Курьер",
					note = "Доступен"
				},
				new
				{
					name = "Охранник",
					note = "Доступен"
				}
			}
		};
		OrgContractEntry[] templates = Templates;
		foreach (OrgContractEntry orgContractEntry in templates)
		{
			orgContractsState.Contracts.Add(new OrgContractEntry
			{
				Id = orgContractEntry.Id,
				Title = orgContractEntry.Title,
				Reward = orgContractEntry.Reward,
				Deadline = orgContractEntry.Deadline,
				Status = orgContractEntry.Status,
				Progress = orgContractEntry.Progress,
				Target = orgContractEntry.Target,
				Type = orgContractEntry.Type
			});
		}
		SaveState(organizationData, orgContractsState);
		return orgContractsState;
	}

	private static int CalcReputation(OrganizationData organizationData)
	{
		return Enumerable.Count(NeptuneEvo.Organizations.FamilyZones.Repository.FamilyZones.Values, (FamilyZoneData z) => z.OrganizationId == organizationData.Id) * 10;
	}

	private static int CalcExp(OrganizationData organizationData)
	{
		NeptuneEvo.Organizations.Manager.EnsureOrgMembers(organizationData.Id);
		if (!NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value))
		{
			return 0;
		}
		int num = 0;
		foreach (OrganizationMemberData item in value)
		{
			if (item.TasksData != null)
			{
				num += item.TasksData.Count((TableTaskPlayerData t) => t?.Success ?? false);
			}
		}
		return num;
	}
}
