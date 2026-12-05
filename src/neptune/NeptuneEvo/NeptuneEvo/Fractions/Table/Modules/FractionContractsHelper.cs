using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class FractionContractsHelper
{
	private static readonly ConcurrentDictionary<int, OrgContractsState> Cache = new ConcurrentDictionary<int, OrgContractsState>();

	private static readonly OrgContractEntry[] Templates = new OrgContractEntry[3]
	{
		new OrgContractEntry
		{
			Id = "territory",
			Title = "Контроль территорий",
			Description = "Захватите и удерживайте зоны под контролем банды",
			Reward = 50000L,
			Deadline = "72ч",
			Status = "available",
			Progress = 0,
			Target = 3,
			Type = "territory"
		},
		new OrgContractEntry
		{
			Id = "supply",
			Title = "Поставка материалов",
			Description = "Накопите материалы на складе банды",
			Reward = 35000L,
			Deadline = "48ч",
			Status = "available",
			Progress = 0,
			Target = 100,
			Type = "supply"
		},
		new OrgContractEntry
		{
			Id = "bizwar",
			Title = "Захват бизнеса",
			Description = "Захватите бизнес через войну за бизнес",
			Reward = 75000L,
			Deadline = "24ч",
			Status = "available",
			Progress = 0,
			Target = 1,
			Type = "bizwar"
		}
	};

	public static OrgContractsState LoadState(FractionData fractionData)
	{
		if (fractionData == null)
		{
			return new OrgContractsState();
		}
		if (Cache.TryGetValue(fractionData.Id, out OrgContractsState value))
		{
			return value;
		}
		if (Trigger.IsOnMainThread)
		{
			int fracId = fractionData.Id;
			Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				LoadState(Manager.GetFractionData(fracId) ?? fractionData);
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadState", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\FractionContractsHelper.cs", 71);
			return CreateDefaultState(fractionData);
		}
		try
		{
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT payload FROM fraction_contracts WHERE fraction_id=@fracId LIMIT 1");
			mySqlCommand.Parameters.AddWithValue("@fracId", fractionData.Id);
			using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				string value2 = dataTable.Rows[0]["payload"]?.ToString();
				if (!string.IsNullOrWhiteSpace(value2))
				{
					OrgContractsState orgContractsState = JsonConvert.DeserializeObject<OrgContractsState>(value2);
					if (orgContractsState?.Contracts != null && orgContractsState.Contracts.Count > 0)
					{
						Cache[fractionData.Id] = orgContractsState;
						return orgContractsState;
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return Cache.GetOrAdd(fractionData.Id, (int _) => CreateDefaultState(fractionData));
	}

	public static void SaveState(FractionData fractionData, OrgContractsState state)
	{
		if (fractionData == null || state == null)
		{
			return;
		}
		Cache[fractionData.Id] = state;
		Trigger.SetTask(() =>
		{
			try
			{
				string value = JsonConvert.SerializeObject(state);
				using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO fraction_contracts (fraction_id, payload) VALUES (@fracId, @payload) ON DUPLICATE KEY UPDATE payload=@payload, updated_at=CURRENT_TIMESTAMP");
				mySqlCommand.Parameters.AddWithValue("@fracId", fractionData.Id);
				mySqlCommand.Parameters.AddWithValue("@payload", value);
				MySQL.Query(mySqlCommand);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "SaveState", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\FractionContractsHelper.cs", 113);
	}

	private static OrgContractsState CreateDefaultState(FractionData fractionData)
	{
		int owned = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
		OrgContractsState orgContractsState = new OrgContractsState
		{
			Reputation = owned,
			Exp = 0,
			Contracts = Templates.Select((OrgContractEntry t) => new OrgContractEntry
			{
				Id = t.Id,
				Title = t.Title,
				Description = t.Description,
				Reward = t.Reward,
				Deadline = t.Deadline,
				Status = t.Status,
				Progress = ((t.Type == "territory") ? owned : 0),
				Target = ((t.Type == "supply") ? Math.Max(fractionData.MaxMats, 100) : t.Target),
				Type = t.Type
			}).ToList()
		};
		SaveState(fractionData, orgContractsState);
		return orgContractsState;
	}

	public static List<object> BuildRows(FractionData? fractionData)
	{
		if (fractionData == null || !PerkTreeHelper.IsGangFraction(fractionData.Id))
		{
			return new List<object>
			{
				new
				{
					title = "Контракты",
					reward = "—",
					deadline = "—",
					status = "Доступны для банд",
					type = ""
				}
			};
		}
		return ((IEnumerable<OrgContractEntry>)LoadState(fractionData).Contracts).Select((Func<OrgContractEntry, object>)((OrgContractEntry c) => new
		{
			id = c.Id,
			title = c.Title,
			description = c.Description,
			reward = c.Reward,
			deadline = c.Deadline,
			status = c.Status,
			progress = c.Progress,
			target = c.Target,
			type = c.Type
		})).ToList();
	}

	public static object BuildEnvelope(FractionData fractionData)
	{
		bool flag = PerkTreeHelper.IsGangFraction(fractionData.Id);
		OrgContractsState orgContractsState = LoadState(fractionData);
		List<object> list = new List<object>();
		if (flag)
		{
			foreach (KeyValuePair<string, int> item in new Dictionary<string, int>
			{
				{ "Pistol", 15000 },
				{ "MicroSMG", 25000 },
				{ "PumpShotgun", 35000 }
			})
			{
				list.Add(new
				{
					title = "Схема " + item.Key,
					reward = item.Value,
					deadline = "—",
					status = "Доступно",
					type = item.Key
				});
			}
		}
		return new
		{
			isFamily = false,
			reputation = (flag ? Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id) : 0),
			exp = orgContractsState.Exp,
			money = fractionData.Money,
			contracts = BuildRows(fractionData),
			schemes = list,
			bots = orgContractsState.Bots
		};
	}

	public static void HandleAction(ExtPlayer player, FractionData fractionData, string action, string payload)
	{
		if (fractionData == null || !PerkTreeHelper.IsGangFraction(fractionData.Id))
		{
			return;
		}
		OrgContractsState orgContractsState = LoadState(fractionData);
		OrgContractEntry orgContractEntry = orgContractsState.Contracts.FirstOrDefault((OrgContractEntry c) => c.Id == payload || c.Type == payload);
		if (orgContractEntry == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Контракт не найден", 3000);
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
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Контракт ещё не выполнен", 3000);
				return;
			}
			lock (Manager.GetStockLock(fractionData.Id))
			{
				if (orgContractEntry.Status == "completed")
				{
					return;
				}
				orgContractEntry.Status = "completed";
				orgContractEntry.Progress = orgContractEntry.Target;
				fractionData.Money += orgContractEntry.Reward;
			}
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, "Контракт «" + orgContractEntry.Title + "»: +$" + Wallet.Format(orgContractEntry.Reward));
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
		SaveState(fractionData, orgContractsState);
	}

	public static void TryBumpFromGameplay(FractionData fractionData, string contractType, int amount = 1)
	{
		if (fractionData == null || !PerkTreeHelper.IsGangFraction(fractionData.Id))
		{
			return;
		}
		OrgContractsState orgContractsState = LoadState(fractionData);
		OrgContractEntry orgContractEntry = orgContractsState.Contracts.FirstOrDefault((OrgContractEntry c) => c.Type == contractType || c.Id == contractType);
		if (orgContractEntry == null || orgContractEntry.Status != "active")
		{
			return;
		}
		if (contractType == "territory")
		{
			orgContractEntry.Progress = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
		}
		else
		{
			orgContractEntry.Progress = Math.Min(orgContractEntry.Target, orgContractEntry.Progress + amount);
		}
		if (orgContractEntry.Progress >= orgContractEntry.Target)
		{
			orgContractEntry.Status = "ready";
		}
		SaveState(fractionData, orgContractsState);
	}
}
