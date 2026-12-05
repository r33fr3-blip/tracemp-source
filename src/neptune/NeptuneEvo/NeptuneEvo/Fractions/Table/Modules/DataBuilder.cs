using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class DataBuilder
{
	private static readonly ConcurrentDictionary<int, List<object>> CallHistoryByFrac = new ConcurrentDictionary<int, List<object>>();

	public static void RecordCallHistory(int fractionId, object row)
	{
		List<object> orAdd = CallHistoryByFrac.GetOrAdd(fractionId, (int _) => new List<object>());
		lock (orAdd)
		{
			orAdd.Insert(0, row);
			if (orAdd.Count > 150)
			{
				orAdd.RemoveRange(150, orAdd.Count - 150);
			}
		}
	}

	private static IEnumerable<object> GetCallHistory(int fractionId)
	{
		if (CallHistoryByFrac.TryGetValue(fractionId, out List<object> value))
		{
			lock (value)
			{
				return value.ToList();
			}
		}
		return Array.Empty<object>();
	}

	public static List<object> BuildRows(ExtPlayer player, string module, FractionData fractionData)
	{
		switch (module)
		{
		case "balance":
		case "bonuses":
			return new List<object>();
		case "store":
			return BuildStore(fractionData);
		case "blacklist":
			return NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.GetRows(fractionData.Id);
		case "database":
			return DatabaseSearchCache.GetRows(player);
		case "calls":
			return BuildCalls(player, fractionData);
		case "callsHistory":
			return BuildCallsHistoryRows(fractionData);
		case "fines":
			return FinesHelper.GetCachedRows(player);
		case "cameras":
			return CamerasHelper.BuildRows(fractionData);
		case "deliveries":
			return new List<object>();
		case "news":
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			return NewsHelper.GetFractionRows(fractionData, fractionMemberData?.UUID ?? 0, player.IsFractionAccess(RankToAccess.EditAllTabletWall));
		}
		case "laws":
			return LawsHelper.GetRows();
		case "taxation":
			return TaxationHelper.GetRows();
		case "financing":
			return FinancingHelper.GetRows(fractionData);
		case "dispatcher":
			return BuildCalls(player, fractionData);
		case "perkTree":
			return PerkTreeHelper.BuildFractionRows(player, fractionData);
		case "contracts":
			return ContractsHelper.BuildFractionRows(fractionData);
		case "captureMap":
		{
			int value = Enumerable.Count(GangsCapture.GangPoints.Values, (GangsCapture.GangPoint r) => r.GangOwner == fractionData.Id);
			List<object> list = new List<object>
			{
				new
				{
					title = "Территорий под контролем",
					value = value
				},
				new
				{
					title = "Всего точек",
					value = GangsCapture.GangPoints.Count
				}
			};
			if (Manager.FractionTypes.TryGetValue(fractionData.Id, out var value2) && value2 == FractionsType.Gangs)
			{
				list.Add(new
				{
					title = "Заказов киллера сегодня",
					value = GangHitman.GetDailyKillsForFraction(fractionData.Id)
				});
			}
			return list;
		}
		case "familyInfo":
			return BuildFamilyInfoStub();
		default:
			return new List<object>
			{
				new { module }
			};
		}
	}

	private static List<object> BuildStore(FractionData fractionData)
	{
		return new List<object>
		{
			new
			{
				key = "money",
				title = "Деньги",
				value = $"${fractionData.Money:N0}"
			},
			new
			{
				key = "materials",
				title = "Материалы",
				value = $"{fractionData.Materials} / {fractionData.MaxMats}"
			},
			new
			{
				key = "medkits",
				title = "Аптечки",
				value = $"{fractionData.MedKits} шт."
			},
			new
			{
				key = "drugs",
				title = "Наркотики",
				value = $"{fractionData.Drugs} шт."
			},
			new
			{
				key = "stock",
				title = "Склад",
				value = (fractionData.IsOpenStock ? "Открыт" : "Закрыт")
			}
		};
	}

	public static List<object> BuildCalls(ExtPlayer player, FractionData? fractionData)
	{
		List<object> list = new List<object>();
		if (fractionData == null)
		{
			return list;
		}
		int id = fractionData.Id;
		if (id == 8)
		{
			foreach (KeyValuePair<int, Ems.EmsCallMark> item in Ems.GetCallsSnapshot())
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Key);
				if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
				{
					list.Add(new
					{
						type = "EMS",
						call = "EMS",
						address = "—",
						caller = (playerByUUID.Name ?? "").Replace('_', ' '),
						status = "Активен",
						time = DateTime.Now.ToString("HH:mm"),
						callId = playerByUUID.Value
					});
				}
			}
		}
		else if (Configs.IsFractionPolic(id) || id == 9)
		{
			List<KeyValuePair<int, Police.PoliceCallMark>> list2;
			lock (SharedSyncLocks.PoliceStateLock)
			{
				list2 = Police.PoliceCalls.ToList();
			}
			foreach (KeyValuePair<int, Police.PoliceCallMark> item2 in list2)
			{
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(item2.Key);
				if (!(playerByUUID2 == null) && playerByUUID2.IsCharacterData())
				{
					list.Add(new
					{
						type = "911",
						call = "911",
						address = "—",
						caller = (playerByUUID2.Name ?? "").Replace('_', ' '),
						status = "Активен",
						time = DateTime.Now.ToString("HH:mm"),
						callId = playerByUUID2.Value
					});
				}
			}
		}
		list.AddRange(NeptuneEvo.Fractions.FortMaterials.Repository.DispatcherCalls(id, player.GetUUID()));
		foreach (object item3 in GetCallHistory(id))
		{
			list.Add(item3);
		}
		return list;
	}

	private static List<object> BuildCallsHistoryRows(FractionData fractionData)
	{
		List<object> list = new List<object>();
		foreach (object item in GetCallHistory(fractionData.Id))
		{
			list.Add(item);
		}
		if (list.Count == 0)
		{
			list.Add(new
			{
				title = "История вызовов",
				note = "Нет записей"
			});
		}
		return list;
	}

	private static List<object> BuildFamilyInfoStub()
	{
		return new List<object>
		{
			new
			{
				title = "Информация",
				note = "Раздел для семьи"
			}
		};
	}
}
