using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.FamilyZones.Models;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public class Repository
{
	public static int FamilyZoneMoney = 7500000;

	public static Dictionary<byte, FamilyZoneData> FamilyZones = new Dictionary<byte, FamilyZoneData>
	{
		{
			0,
			new FamilyZoneData(0, "Аэропорт 1", 0, new Vector3(-1295.4832, -2691.4841, 13.94492))
		},
		{
			1,
			new FamilyZoneData(1, "Аэропорт 2", 0, new Vector3(1700.8517, 3271.1328, 41.15212))
		},
		{
			2,
			new FamilyZoneData(2, "Автосервис", 0, new Vector3(492.03802, -1318.2998, 29.240974))
		},
		{
			3,
			new FamilyZoneData(3, "Автобусный парк", 0, new Vector3(436.60358, -624.1321, 28.70802))
		},
		{
			4,
			new FamilyZoneData(4, "Театр", 0, new Vector3(683.49567, 573.19855, 130.445))
		},
		{
			5,
			new FamilyZoneData(5, "Аренда велосипедов", 0, new Vector3(-1109.7948, -1690.6531, 4.358889))
		},
		{
			6,
			new FamilyZoneData(6, "Аренда лодок", 0, new Vector3(-1610.045, -1132.2228, 2.1390169))
		},
		{
			7,
			new FamilyZoneData(7, "Аренда офф-роад машин", 0, new Vector3(-2039.9548, -130.7523, 27.585308))
		},
		{
			8,
			new FamilyZoneData(8, "Газонокосилки", 0, new Vector3(-1347.9476, 83.14306, 55.259502))
		},
		{
			9,
			new FamilyZoneData(9, "Рынок", 0, new Vector3(-1716.4965, -742.76135, 10.189973))
		},
		{
			10,
			new FamilyZoneData(10, "Авторынок", 0, new Vector3(-1641.5175, -896.31067, 8.818815))
		},
		{
			11,
			new FamilyZoneData(11, "Гос.шахта", 0, new Vector3(-592.01514, 2073.4902, 131.26495))
		},
		{
			12,
			new FamilyZoneData(12, "Шахта 1", 0, new Vector3(1278.8195, 3010.0022, 43.17986))
		},
		{
			13,
			new FamilyZoneData(13, "Шахта 2", 0, new Vector3(1877.9728, 3294.0, 45.00408))
		},
		{
			14,
			new FamilyZoneData(14, "Шахта 3", 0, new Vector3(1906.1459, 3456.5725, 47.018585))
		},
		{
			15,
			new FamilyZoneData(15, "Шахта 4", 0, new Vector3(2218.608, 3190.0356, 51.654343))
		},
		{
			16,
			new FamilyZoneData(16, "Стоянка дальнобойщиков", 0, new Vector3(327.87695, 3423.2917, 36.498356))
		},
		{
			17,
			new FamilyZoneData(17, "Склад 1", 0, new Vector3(88.54718, 6367.858, 31.227015))
		},
		{
			18,
			new FamilyZoneData(18, "Склад 2", 0, new Vector3(2699.1382, 3446.9575, 55.79804))
		},
		{
			19,
			new FamilyZoneData(19, "Завод 1", 0, new Vector3(2766.718, 1572.8798, 30.652487))
		},
		{
			20,
			new FamilyZoneData(20, "Химическая лаборатория", 0, new Vector3(3552.1526, 3687.4858, 33.879154))
		},
		{
			21,
			new FamilyZoneData(21, "Стоянка инкассаторов", 0, new Vector3(-1468.5979, -492.9966, 32.79623))
		},
		{
			22,
			new FamilyZoneData(22, "Казино", 0, new Vector3(932.60504, 3.8400362, 78.89889))
		},
		{
			23,
			new FamilyZoneData(23, "Лесные ресурсы 1", 0, new Vector3(1449.0823, -2647.9814, 44.34842))
		},
		{
			24,
			new FamilyZoneData(24, "Лесные ресурсы 2", 0, new Vector3(3371.8804, 4958.7773, 32.50877))
		},
		{
			25,
			new FamilyZoneData(25, "Лесные ресурсы 3", 0, new Vector3(-1319.7252, 4444.952, 23.111712))
		},
		{
			26,
			new FamilyZoneData(26, "Лесные ресурсы 4", 0, new Vector3(-2123.9744, 2667.676, 2.8356767))
		},
		{
			27,
			new FamilyZoneData(27, "Лесные ресурсы 5", 0, new Vector3(156.29825, 6913.223, 19.399305))
		},
		{
			28,
			new FamilyZoneData(28, "Арена", 0, new Vector3(-246.26744, -2019.1298, 29.92975))
		},
		{
			29,
			new FamilyZoneData(29, "Охотничий магазин", 0, new Vector3(-676.4967, 5799.8843, 17.330954))
		},
		{
			30,
			new FamilyZoneData(30, "Электростанция", 0, new Vector3(714.4781, 147.64595, 80.75447))
		},
		{
			31,
			new FamilyZoneData(31, "Риэлторское агентство", 0, new Vector3(-1085.0887, -247.78531, 37.76319))
		},
		{
			32,
			new FamilyZoneData(32, "Центр Kortz", 0, new Vector3(-2251.307, 261.29944, 174.60323))
		},
		{
			33,
			new FamilyZoneData(33, "Таксопарк", 0, new Vector3(908.1477, -174.37341, 74.13617))
		},
		{
			34,
			new FamilyZoneData(34, "Продажа марихуаны 1", 0, new Vector3(60.558594, 3716.2566, 39.74053))
		},
		{
			35,
			new FamilyZoneData(35, "Продажа марихуаны 2", 0, new Vector3(3797.6487, 4462.025, 5.174584))
		},
		{
			36,
			new FamilyZoneData(36, "Черный рынок", 0, new Vector3(740.91815, -924.249, 24.600727))
		},
		{
			37,
			new FamilyZoneData(37, "Порт", 0, new Vector3(923.51135, -3084.5525, 5.8937206))
		},
		{
			38,
			new FamilyZoneData(38, "Завод 2", 0, new Vector3(496.56717, -2206.0745, 5.895211))
		},
		{
			39,
			new FamilyZoneData(39, "Склад 3", 0, new Vector3(208.43271, -3108.6245, 5.7901964))
		},
		{
			40,
			new FamilyZoneData(40, "Склад 4", 0, new Vector3(4.406737, -2689.8086, 5.980951))
		},
		{
			41,
			new FamilyZoneData(41, "Склад 5", 0, new Vector3(701.87915, -2317.9375, 26.2322))
		},
		{
			42,
			new FamilyZoneData(42, "Склад 6", 0, new Vector3(888.9269, -2286.9626, 28.709274))
		},
		{
			43,
			new FamilyZoneData(43, "Нефтедобывающее предприятие 1", 0, new Vector3(1229.2949, -2427.5532, 44.548492))
		},
		{
			44,
			new FamilyZoneData(44, "Нефтедобывающее предприятие 2", 0, new Vector3(1522.9775, -2187.4417, 77.42543))
		},
		{
			45,
			new FamilyZoneData(45, "Нефтедобывающее предприятие 3", 0, new Vector3(1551.4207, -1847.17, 92.53648))
		},
		{
			46,
			new FamilyZoneData(46, "Нефтедобывающее предприятие 4", 0, new Vector3(1695.3457, -1667.2291, 112.47394))
		},
		{
			47,
			new FamilyZoneData(47, "Бар на острове", 0, new Vector3(-1516.8055, -1499.4799, 6.7985234))
		},
		{
			48,
			new FamilyZoneData(48, "Театр 2", 0, new Vector3(200.76822, 1165.519, 226.97711))
		},
		{
			49,
			new FamilyZoneData(49, "Ветряная электростанция 1", 0, new Vector3(2263.0452, 1466.3461, 72.5129))
		},
		{
			50,
			new FamilyZoneData(50, "Ветряная электростанция 2", 0, new Vector3(2138.1736, 1863.2523, 95.66101))
		},
		{
			51,
			new FamilyZoneData(51, "Ветряная электростанция 3", 0, new Vector3(2101.839, 2309.9094, 94.259964))
		},
		{
			52,
			new FamilyZoneData(52, "Склад 7", 0, new Vector3(2878.1267, 4384.7876, 50.410137))
		},
		{
			53,
			new FamilyZoneData(53, "Ферма 1", 0, new Vector3(2874.5, 4575.6504, 47.26746))
		},
		{
			54,
			new FamilyZoneData(54, "Ферма 2", 0, new Vector3(2625.1882, 4489.501, 37.718826))
		},
		{
			55,
			new FamilyZoneData(55, "Ферма 3", 0, new Vector3(2467.3267, 4709.1455, 34.303524))
		},
		{
			56,
			new FamilyZoneData(56, "Ферма 4", 0, new Vector3(1948.225, 4814.4604, 43.911274))
		},
		{
			57,
			new FamilyZoneData(57, "Ферма 5", 0, new Vector3(2408.647, 5042.2437, 45.974403))
		},
		{
			58,
			new FamilyZoneData(58, "Ферма 6", 0, new Vector3(400.07214, 6438.4546, 31.265696))
		},
		{
			59,
			new FamilyZoneData(59, "Ферма 7", 0, new Vector3(341.55212, 6638.297, 28.699541))
		},
		{
			60,
			new FamilyZoneData(60, "Ферма 8", 0, new Vector3(-93.28161, 1916.7731, 196.75548))
		},
		{
			61,
			new FamilyZoneData(61, "Железнодорожная станция", 0, new Vector3(30.403343, 6232.942, 31.787899))
		},
		{
			62,
			new FamilyZoneData(62, "Аренда гоночных машин", 0, new Vector3(-83.88101, -2113.844, 16.704899))
		}
	};

	private static float Range => 150f;

	public static void OnResource()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		foreach (Familyzones item in serverBD.Familyzones.ToList())
		{
			byte key = (byte)item.Id;
			if (FamilyZones.ContainsKey(key))
			{
				FamilyZones[key].OrganizationId = item.Orgid;
			}
		}
		foreach (FamilyZoneData item2 in FamilyZones.Values.ToList())
		{
			CustomColShape.CreateSphereColShape(item2.Position, Range, NAPI.GlobalDimension, ColShapeEnums.FamilyZone, item2.Id);
		}
	}

	[Interaction(ColShapeEnums.FamilyZone, true, false)]
	public void InFamilyZone(ExtPlayer player, int index)
	{
		NeptuneEvo.World.War.Repository.InWarZone(player, WarType.OrgWarZone, index);
	}

	[Interaction(ColShapeEnums.FamilyZone, false, true)]
	public void OutFamilyZone(ExtPlayer player, int index)
	{
		NeptuneEvo.World.War.Repository.OutWarZone(player, WarType.OrgWarZone, index);
	}

	[Obsolete("Use CaptureMapHelper.LoadFamilyAsync")]
	public static void Open(ExtPlayer player)
	{
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.FamilyZone))
			{
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
				if (organizationData != null)
				{
					CaptureMapHelper.LoadFamilyAsync(player, organizationData);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void Update(byte id, int organizationId)
	{
		try
		{
			if (!FamilyZones.ContainsKey(id))
			{
				return;
			}
			FamilyZoneData familyZoneData = FamilyZones[id];
			if (familyZoneData.OrganizationId == organizationId)
			{
				return;
			}
			familyZoneData.OrganizationId = organizationId;
			familyZoneData.Save();
			if (organizationId > 0)
			{
				OrganizationData organizationData = Manager.GetOrganizationData(organizationId);
				if (organizationData != null)
				{
					OrgContractsHelper.TryBumpFromGameplay(organizationData, "territory_hold");
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static bool TryCanAttack(ExtPlayer player, DateTime time, int addDay, ushort attackingId, ushort protectingId)
	{
		try
		{
			if (player == null)
			{
				return false;
			}
			if ((from w in NeptuneEvo.World.War.Repository.Wars.Values
				where w.Type == WarType.OrgWarZone
				where w.AttackingId == attackingId || w.ProtectingId == attackingId || w.AttackingId == protectingId || w.ProtectingId == protectingId
				select w).Count((WarData w) => NeptuneEvo.World.War.Repository.GetTime(w.Time, time) <= 15) > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На данное время вы не можете забить стрелку.", 8000);
				return false;
			}
			int key = FamilyCaptureConfig.DailyKey(addDay);
			if (attackingId > 0)
			{
				OrganizationData organizationData = Manager.GetOrganizationData(attackingId);
				if (organizationData == null)
				{
					return false;
				}
				if (organizationData.IsFrozen())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData.Name + " заморожена и не может участвовать в войнах за зоны.", 8000);
					return false;
				}
				if (organizationData.AttackingCount.TryGetValue(key, out var value) && value >= 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData.Name + " больше не может нападать сегодня.", 8000);
					return false;
				}
			}
			if (protectingId > 0)
			{
				OrganizationData organizationData2 = Manager.GetOrganizationData(protectingId);
				if (organizationData2 == null)
				{
					return false;
				}
				if (organizationData2.IsFrozen())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData2.Name + " заморожена и не может участвовать в войнах за зоны.", 8000);
					return false;
				}
				if (organizationData2.ProtectingCount.TryGetValue(key, out var value2) && value2 >= 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья " + organizationData2.Name + " больше не может защищаться сегодня.", 8000);
					return false;
				}
			}
			return true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return false;
	}

	public static void CommitAttackSlots(int addDay, ushort attackingId, ushort protectingId)
	{
		int key = FamilyCaptureConfig.DailyKey(addDay);
		if (attackingId > 0)
		{
			OrganizationData organizationData = Manager.GetOrganizationData(attackingId);
			if (organizationData != null)
			{
				if (!organizationData.AttackingCount.ContainsKey(key))
				{
					organizationData.AttackingCount[key] = 0;
				}
				organizationData.AttackingCount[key]++;
				OrganizationProgress.AddReputation(organizationData, 1);
				organizationData.SaveAttackSlots();
			}
		}
		if (protectingId <= 0)
		{
			return;
		}
		OrganizationData organizationData2 = Manager.GetOrganizationData(protectingId);
		if (organizationData2 != null)
		{
			if (!organizationData2.ProtectingCount.ContainsKey(key))
			{
				organizationData2.ProtectingCount[key] = 0;
			}
			organizationData2.ProtectingCount[key]++;
			OrganizationProgress.AddReputation(organizationData2, 1);
			organizationData2.SaveAttackSlots();
		}
	}
}
