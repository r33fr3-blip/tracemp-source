using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class GangsCapture : Script
{
	public class GangPoint
	{
		public int ID { get; set; }

		public int GangOwner { get; set; }

		public void Save()
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Gangspoints.Where((Gangspoints g) => g.Id == ID).Set((Gangspoints g) => g.Gangid, (sbyte)GangOwner).UpdateAsync();
				}
				catch (Exception ex)
				{
					Log.Write("Gangspoints Save Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\GangCapture.cs", 434) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("GangCapture admit rejected");
			}
		}
	}

	private static readonly nLog Log = new nLog("Fractions.GangCapture");

	public static Dictionary<int, GangPoint> GangPoints = new Dictionary<int, GangPoint>();

	public static Dictionary<int, int> gangPointsColor = new Dictionary<int, int>
	{
		{ 1, 52 },
		{ 2, 58 },
		{ 3, 70 },
		{ 4, 77 },
		{ 5, 59 }
	};

	private static Dictionary<int, DateTime> nextCaptDate = new Dictionary<int, DateTime>
	{
		{
			1,
			DateTime.Now
		},
		{
			2,
			DateTime.Now
		},
		{
			3,
			DateTime.Now
		},
		{
			4,
			DateTime.Now
		},
		{
			5,
			DateTime.Now
		}
	};

	private static Dictionary<int, DateTime> protectDate = new Dictionary<int, DateTime>
	{
		{
			1,
			DateTime.Now
		},
		{
			2,
			DateTime.Now
		},
		{
			3,
			DateTime.Now
		},
		{
			4,
			DateTime.Now
		},
		{
			5,
			DateTime.Now
		}
	};

	public static Vector3[] gangZones = new Vector3[112]
	{
		new Vector3(-200.8397, -1431.556, 30.18104),
		new Vector3(-100.8397, -1431.556, 30.18104),
		new Vector3(-0.8397, -1431.556, 30.18104),
		new Vector3(99.1603, -1431.556, 30.18104),
		new Vector3(-200.8397, -1531.556, 30.18104),
		new Vector3(-100.8397, -1531.556, 30.18104),
		new Vector3(-0.8397, -1531.556, 30.18104),
		new Vector3(99.1603, -1531.556, 30.18104),
		new Vector3(199.1603, -1531.556, 30.18104),
		new Vector3(299.1603, -1531.556, 30.18104),
		new Vector3(399.1603, -1531.556, 30.18104),
		new Vector3(499.1603, -1531.556, 30.18104),
		new Vector3(-200.8397, -1631.556, 30.18104),
		new Vector3(-100.8397, -1631.556, 30.18104),
		new Vector3(-0.8397, -1631.556, 30.18104),
		new Vector3(99.1603, -1631.556, 30.18104),
		new Vector3(199.1603, -1631.556, 30.18104),
		new Vector3(299.1603, -1631.556, 30.18104),
		new Vector3(399.1603, -1631.556, 30.18104),
		new Vector3(499.1603, -1631.556, 30.18104),
		new Vector3(599.1603, -1631.556, 30.18104),
		new Vector3(-100.8397, -1731.556, 30.18104),
		new Vector3(-0.8397, -1731.556, 30.18104),
		new Vector3(99.1603, -1731.556, 30.18104),
		new Vector3(199.1603, -1731.556, 30.18104),
		new Vector3(299.1603, -1731.556, 30.18104),
		new Vector3(399.1603, -1731.556, 30.18104),
		new Vector3(499.1603, -1731.556, 30.18104),
		new Vector3(599.1603, -1731.556, 30.18104),
		new Vector3(-0.8397, -1831.556, 30.18104),
		new Vector3(99.1603, -1831.556, 30.18104),
		new Vector3(199.1603, -1831.556, 30.18104),
		new Vector3(299.1603, -1831.556, 30.18104),
		new Vector3(399.1603, -1831.556, 30.18104),
		new Vector3(499.1603, -1831.556, 30.18104),
		new Vector3(599.1603, -1831.556, 30.18104),
		new Vector3(99.1603, -1931.556, 30.18104),
		new Vector3(199.1603, -1931.556, 30.18104),
		new Vector3(299.1603, -1931.556, 30.18104),
		new Vector3(399.1603, -1931.556, 30.18104),
		new Vector3(499.1603, -1931.556, 30.18104),
		new Vector3(599.1603, -1931.556, 30.18104),
		new Vector3(199.1603, -2031.556, 30.18104),
		new Vector3(299.1603, -2031.556, 30.18104),
		new Vector3(399.1603, -2031.556, 30.18104),
		new Vector3(499.1603, -2031.556, 30.18104),
		new Vector3(299.1603, -2131.556, 30.18104),
		new Vector3(399.1603, -2131.556, 30.18104),
		new Vector3(768.8984, -2401.556, 28.17772),
		new Vector3(868.8984, -2401.556, 28.17772),
		new Vector3(968.8984, -2401.556, 28.17772),
		new Vector3(1068.8984, -2401.556, 28.17772),
		new Vector3(768.8984, -2301.556, 28.17772),
		new Vector3(868.8984, -2301.556, 28.17772),
		new Vector3(968.8984, -2301.556, 28.17772),
		new Vector3(1068.8984, -2301.556, 28.17772),
		new Vector3(768.8984, -2201.556, 28.17772),
		new Vector3(868.8984, -2201.556, 28.17772),
		new Vector3(968.8984, -2201.556, 28.17772),
		new Vector3(1068.8984, -2201.556, 28.17772),
		new Vector3(768.8984, -2101.556, 28.17772),
		new Vector3(868.8984, -2101.556, 28.17772),
		new Vector3(968.8984, -2101.556, 28.17772),
		new Vector3(1068.8984, -2101.556, 28.17772),
		new Vector3(768.8984, -2001.556, 28.17772),
		new Vector3(868.8984, -2001.556, 28.17772),
		new Vector3(968.8984, -2001.556, 28.17772),
		new Vector3(1068.8984, -2001.556, 28.17772),
		new Vector3(768.8984, -1901.556, 28.17772),
		new Vector3(868.8984, -1901.556, 28.17772),
		new Vector3(968.8984, -1901.556, 28.17772),
		new Vector3(1068.8984, -1901.556, 28.17772),
		new Vector3(768.8984, -1801.556, 28.17772),
		new Vector3(868.8984, -1801.556, 28.17772),
		new Vector3(968.8984, -1801.556, 28.17772),
		new Vector3(1168.8984, -1801.556, 28.17772),
		new Vector3(1268.8984, -1801.556, 28.17772),
		new Vector3(768.8984, -1701.556, 28.17772),
		new Vector3(868.8984, -1701.556, 28.17772),
		new Vector3(968.8984, -1701.556, 28.17772),
		new Vector3(1168.8984, -1701.556, 28.17772),
		new Vector3(1268.8984, -1701.556, 28.17772),
		new Vector3(1368.8984, -1701.556, 28.17772),
		new Vector3(768.8984, -1601.556, 28.17772),
		new Vector3(868.8984, -1601.556, 28.17772),
		new Vector3(1168.8984, -1601.556, 28.17772),
		new Vector3(1268.8984, -1601.556, 28.17772),
		new Vector3(1368.8984, -1601.556, 28.17772),
		new Vector3(1268.8984, -1501.556, 28.17772),
		new Vector3(1368.8984, -1501.556, 28.17772),
		new Vector3(1067.133, -1788.7931, 36.039936),
		new Vector3(605.3637, -1539.8813, 22.192518),
		new Vector3(192.19797, -1426.0432, 29.323627),
		new Vector3(289.09268, -1464.3279, 29.269379),
		new Vector3(360.72916, -1466.3287, 29.2813),
		new Vector3(493.28278, -1444.0831, 29.302982),
		new Vector3(573.5765, -1524.5941, 27.197311),
		new Vector3(585.3257, -1436.213, 29.838432),
		new Vector3(771.53467, -1508.3729, 20.48596),
		new Vector3(857.8403, -1509.155, 15.813632),
		new Vector3(961.5644, -1585.3568, 30.422993),
		new Vector3(960.6448, -1520.3229, 37.432785),
		new Vector3(1066.1837, -1606.9867, 29.252031),
		new Vector3(1076.592, -1693.4127, 29.408321),
		new Vector3(1067.625, -1789.0272, 36.04202),
		new Vector3(1149.4646, -1500.189, 34.66528),
		new Vector3(1164.0089, -1894.8477, 33.38748),
		new Vector3(1152.2052, -1981.9762, 42.472008),
		new Vector3(1152.5369, -2087.4473, 41.86527),
		new Vector3(1166.1448, -2176.8381, 38.636993),
		new Vector3(1150.0588, -2280.249, 30.662855),
		new Vector3(1146.9467, -2386.5378, 33.67636)
	};

	public static float WarZoneRange = 75f;

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.GangsCapture.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM `gangspoints`"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return;
			}
			for (int num = 0; num < dataTable.Rows.Count; num++)
			{
				DataRow dataRow = dataTable.Rows[num];
				if (dataRow != null)
				{
					GangPoint gangPoint = new GangPoint();
					gangPoint.ID = Convert.ToInt32(dataRow["id"]);
					gangPoint.GangOwner = Convert.ToInt32(dataRow["gangid"]);
					if (gangPoint.ID >= 90)
					{
						break;
					}
					GangPoints.Add(gangPoint.ID, gangPoint);
				}
			}
			foreach (GangPoint value in GangPoints.Values)
			{
				CustomColShape.Create2DColShape(gangZones[value.ID].X, gangZones[value.ID].Y, 100f, 100f, 0u, ColShapeEnums.GangZone, value.ID);
				CustomColShape.CreateSphereColShape(gangZones[value.ID], WarZoneRange, NAPI.GlobalDimension, ColShapeEnums.WarGangZone, value.ID);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	public static void CMD_startCapture(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Атаки только через планшет → карта захватов → расписание", 5000);
	}

	public static bool TryValidateScheduledAttack(ExtPlayer player, int regionId, int attackHour)
	{
		if (!player.IsFractionAccess(RankToAccess.Capture))
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.IsBannedCrime)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вам ограничили доступ к системам capture и bizwar. Причина: " + characterData.BanCrimeReason + ".", 5000);
			return false;
		}
		if (!GangPoints.ContainsKey(regionId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зона не найдена", 3000);
			return false;
		}
		int fractionId = player.GetFractionId();
		GangPoint gangPoint = GangPoints[regionId];
		if (gangPoint.GangOwner == fractionId)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantClaimYourRegion), 3000);
			return false;
		}
		if (Main.ServerNumber != 0 && (attackHour < 13 || attackHour >= 23))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TimeYouCanClaimRegion), 3000);
			return false;
		}
		if (!TryValidateCaptureCooldowns(player, fractionId, gangPoint.GangOwner))
		{
			return false;
		}
		if (Main.ServerNumber != 0 && Manager.FractionMembersCount(gangPoint.GangOwner) <= 2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DontHaveOnlineEnemyGang), 3000);
			return false;
		}
		if (NeptuneEvo.World.War.Repository.Wars.Values.Any((WarData w) => w.Type == WarType.Gangs && w.ObjectId == regionId))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CaptIsGoingSomeGang), 3000);
			return false;
		}
		if (NeptuneEvo.World.War.Repository.Wars.Values.Any((WarData w) => w.Type == WarType.Gangs && w.Status != WarStatus.Create))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CaptIsGoingSomeGang), 3000);
			return false;
		}
		return true;
	}

	private static bool TryValidateCaptureCooldowns(ExtPlayer player, int fracId, int ownerId)
	{
		if (Main.ServerNumber != 0 && DateTime.Now < nextCaptDate[fracId])
		{
			long num = nextCaptDate[fracId].Ticks - DateTime.Now.Ticks;
			if (num <= 0)
			{
				return true;
			}
			DateTime dateTime = new DateTime(num);
			if (dateTime.Minute >= 5)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanClaim1h, dateTime.Hour, dateTime.Minute, dateTime.Second), 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanClaim, dateTime.Minute, dateTime.Second), 3000);
			}
			return false;
		}
		if (Main.ServerNumber != 0 && DateTime.Now < protectDate[ownerId])
		{
			long num2 = protectDate[ownerId].Ticks - DateTime.Now.Ticks;
			if (num2 <= 0)
			{
				return true;
			}
			DateTime dateTime2 = new DateTime(num2);
			if (dateTime2.Minute >= 5)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanClaimGangRegion1h, dateTime2.Hour, dateTime2.Minute, dateTime2.Second), 3000);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCanClaimGangRegion, dateTime2.Minute, dateTime2.Second), 3000);
			}
			return false;
		}
		return true;
	}

	public static void Update(byte id, int fractionId, ushort attackingId, ushort protectingId)
	{
		try
		{
			protectDate[protectingId] = DateTime.Now.AddMinutes(20.0);
			protectDate[attackingId] = DateTime.Now.AddMinutes(20.0);
			DateTime value = DateTime.Now.AddMinutes(Main.ServerSettings.CaptureNextTimeMinutes);
			nextCaptDate[attackingId] = value;
			ClientEvents.setZoneFlashForAll(id, false, 0);
			if (!GangPoints.ContainsKey(id))
			{
				return;
			}
			GangPoint gangPoint = GangPoints[id];
			if (gangPoint.GangOwner != fractionId)
			{
				gangPoint.GangOwner = fractionId;
				gangPoint.Save();
				FractionData fractionData = Manager.GetFractionData(fractionId);
				if (fractionData != null)
				{
					FractionContractsHelper.TryBumpFromGameplay(fractionData, "territory");
				}
				ClientEvents.setZoneColorForAll(gangPoint.ID, gangPointsColor[gangPoint.GangOwner]);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[Interaction(ColShapeEnums.WarGangZone, true, false)]
	public void InWarGangZone(ExtPlayer player, int index)
	{
		try
		{
			int fracId = player.GetFractionId();
			if (fracId >= 1 && fracId <= 5 && NeptuneEvo.World.War.Repository.Wars.Values.Any((WarData w) => w.Type == WarType.Gangs && w.MapId == index && w.Status != WarStatus.Create && (w.AttackingId == fracId || w.ProtectingId == fracId)))
			{
				NeptuneEvo.World.War.Repository.InWarZone(player, WarType.Gangs, index);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InWarGangZone Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.WarGangZone, false, true)]
	public void OutWarGangZone(ExtPlayer player, int index)
	{
		NeptuneEvo.World.War.Repository.OutWarZone(player, WarType.Gangs, index);
	}

	public static void LoadBlips(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			List<int> list = new List<int>();
			foreach (GangPoint value2 in GangPoints.Values)
			{
				list.Add(gangPointsColor[value2.GangOwner]);
			}
			ClientEvents.loadCaptureBlips(player, EventJson.Of(list));
			foreach (WarData item in NeptuneEvo.World.War.Repository.Wars.Values.Where((WarData w) => w.Type == WarType.Gangs && w.AttackingId != 0))
			{
				if (CaptureMapGangActions.ShouldFlashGangWarMinimap(item))
				{
					int num = (gangPointsColor.TryGetValue(item.ProtectingId, out var value) ? value : 0);
					ClientEvents.setZoneFlash(player, item.ObjectId, true, num);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadBlips Exception: " + ex.ToString());
		}
	}

	[Command("cancelgangwar")]
	public static void CMD_cancelgangwar(ExtPlayer player, int zoneId)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= 4)
			{
				if (zoneId <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /cancelgangwar [zoneId]", 4000);
				}
				else if (!CaptureMapGangActions.ForceCancelGangWar(zoneId, player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Капт на зоне #{zoneId} не найден", 4000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_cancelgangwar Exception: {arg}");
		}
	}
}
