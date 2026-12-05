using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Database;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Core;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public class Repository : Script
{
	private static readonly nLog Log = new nLog("Fractions.Cctv");

	private static readonly object CacheLock = new object();

	private static List<CctvSectorData> ActiveSectors = new List<CctvSectorData>();

	private static Dictionary<uint, CctvSectorData> ActiveSectorsById = new Dictionary<uint, CctvSectorData>();

	private static List<CctvSectorData> AllSectors = new List<CctvSectorData>();

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.Cctv.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	public static void BootBlocking()
	{
		try
		{
			ReloadCache();
			AutoFineMonitor.Start();
			Timers.Start("cctvSetupTick", 15000, CctvInstallService.TickSetupTimers, isnapitask: true);
			CctvWorldSync.OnResourceStart();
		}
		catch (Exception arg)
		{
			Log.Write($"BootBlocking Exception: {arg}");
		}
	}

	public static void ReloadCache()
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			List<CctvSectors> list = serverBD.CctvSectors.Where((CctvSectors s) => s.Enabled).ToList();
			List<CctvSectorData> list2 = new List<CctvSectorData>();
			List<CctvSectorData> list3 = new List<CctvSectorData>();
			Dictionary<uint, CctvSectorData> dictionary = new Dictionary<uint, CctvSectorData>();
			foreach (CctvSectors item in list)
			{
				CctvSectorData cctvSectorData = MapSectorRow(item);
				list2.Add(cctvSectorData);
				if (cctvSectorData.IsOperational)
				{
					list3.Add(cctvSectorData);
					dictionary[cctvSectorData.Id] = cctvSectorData;
				}
			}
			lock (CacheLock)
			{
				AllSectors = list2;
				ActiveSectors = list3;
				ActiveSectorsById = dictionary;
			}
			Log.Write($"CCTV cache: {list3.Count} active / {list2.Count} total");
		}
		catch (MySqlException ex) when (ex.Message != null && ex.Message.Contains("doesn't exist"))
		{
			Log.Write("CCTV tables missing — apply migration/cctv_system.sql", nLog.Type.Warn);
			lock (CacheLock)
			{
				AllSectors = new List<CctvSectorData>();
				ActiveSectors = new List<CctvSectorData>();
				ActiveSectorsById = new Dictionary<uint, CctvSectorData>();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReloadCache Exception: {arg}");
		}
	}

	private static CctvSectorData MapSectorRow(CctvSectors s)
	{
		CctvSlotPoints points = CctvPointsJsonHelper.FromRow(s);
		return new CctvSectorData
		{
			Id = s.Id,
			Name = (s.Name ?? $"DMV #{s.Id}"),
			FractionId = s.FractionId,
			State = CctvStateHelper.FromDb(s.State),
			Points = points,
			Enabled = s.Enabled,
			SetupEndsAt = s.SetupEndsAt,
			InstallStartedAt = s.InstallStartedAt,
			InstalledByUuid = s.InstalledByUuid,
			BrokenAt = s.BrokenAt
		};
	}

	public static IReadOnlyList<CctvSectorData> GetActiveSectors()
	{
		lock (CacheLock)
		{
			return ActiveSectors.ToList();
		}
	}

	public static IReadOnlyList<CctvSectorData> GetAllSectors()
	{
		lock (CacheLock)
		{
			return AllSectors.ToList();
		}
	}

	public static IReadOnlyList<CctvSectorData> GetSectors()
	{
		return GetActiveSectors();
	}

	public static bool TryGetSector(uint sectorId, [NotNullWhen(true)] out CctvSectorData? sector)
	{
		lock (CacheLock)
		{
			return ActiveSectorsById.TryGetValue(sectorId, out sector);
		}
	}

	public static bool TryGetAnySector(uint sectorId, out CctvSectorData sector)
	{
		lock (CacheLock)
		{
			sector = AllSectors.FirstOrDefault((CctvSectorData s) => s.Id == sectorId);
			return sector != null;
		}
	}

	public static int CountActiveTowardLimit()
	{
		lock (CacheLock)
		{
			return Enumerable.Count(AllSectors, (CctvSectorData s) => CctvStateHelper.CountsTowardActiveLimit(s.State));
		}
	}

	public static object BuildCamerasMeta(int fractionId)
	{
		bool isGovInstall = AccessHelper.IsGovFraction(fractionId);
		return new
		{
			activeCount = CountActiveTowardLimit(),
			maxActive = 20,
			maxSlots = 43,
			isGovInstall = isGovInstall
		};
	}

	public static List<object> BuildTabletRows(int fractionId, bool includeStats = false)
	{
		bool isGov = AccessHelper.IsGovFraction(fractionId);
		IReadOnlyList<CctvSectorData> allSectors = GetAllSectors();
		Dictionary<uint, long> dictionary = FinesLogHelper.SumAmountsBySector(fractionId);
		List<object> list = new List<object>();
		foreach (CctvSectorData item4 in allSectors.OrderBy((CctvSectorData s) => s.Name))
		{
			bool flag = SessionManager.TryGetOccupant(item4.Id, out string officerName);
			(string status, string subtitle, string action) tuple = BuildRowStatus(item4, flag, officerName, isGov);
			string item = tuple.status;
			string item2 = tuple.subtitle;
			string item3 = tuple.action;
			string mapStatus = ToMapStatus(item, item4.State);
			dictionary.TryGetValue(item4.Id, out var value);
			list.Add(new
			{
				id = item4.Id.ToString(),
				title = item4.Name,
				subtitle = item2,
				status = item,
				mapStatus = mapStatus,
				action = item3,
				sectorId = item4.Id,
				sectorState = CctvStateHelper.ToDb(item4.State),
				setupEndsAt = (item4.SetupEndsAt.HasValue ? new long?(new DateTimeOffset(item4.SetupEndsAt.Value).ToUnixTimeMilliseconds()) : ((long?)null)),
				occupiedBy = (flag ? officerName : null),
				x = (item4.Dome?.X ?? 0f),
				y = (item4.Dome?.Y ?? 0f),
				street = (string.IsNullOrWhiteSpace(item4.CamTitle) ? "" : item4.CamTitle),
				amount = value
			});
		}
		if (list.Count == 0)
		{
			list.Add(new
			{
				title = "Нет слотов для камер",
				subtitle = "Слоты настраиваются в БД",
				id = "",
				status = "empty"
			});
		}
		return list;
	}

	private static string ToMapStatus(string rowStatus, CctvSectorState state)
	{
		if (rowStatus == "busy")
		{
			return "busy";
		}
		if (state == CctvSectorState.Broken || rowStatus == "broken")
		{
			return "attacked";
		}
		if (state == CctvSectorState.Active || state == CctvSectorState.PowerCut || rowStatus == "active")
		{
			return "available";
		}
		return "free";
	}

	private static (string status, string subtitle, string action) BuildRowStatus(CctvSectorData sector, bool busy, string? occupantName, bool isGov)
	{
		if (sector.State == CctvSectorState.Active)
		{
			if (busy)
			{
				return (status: "busy", subtitle: "Занят: " + occupantName, action: "view");
			}
			return (status: "active", subtitle: "Работает", action: "view");
		}
		switch (sector.State)
		{
		case CctvSectorState.Slot:
			return (status: "slot", subtitle: "Свободное место для установки", action: isGov ? "install" : "");
		case CctvSectorState.Installing:
			return (status: "installing", subtitle: "Установка на маркере", action: isGov ? "cancelInstall" : "");
		case CctvSectorState.Setup:
		{
			int num = (sector.SetupEndsAt.HasValue ? Math.Max(0, (int)(sector.SetupEndsAt.Value - ServerTime.NowMsk).TotalSeconds) : 0);
			int num2 = num / 60;
			int num3 = num % 60;
			return (status: "setup", subtitle: $"Настройка: {num2:D2}:{num3:D2}", action: "");
		}
		case CctvSectorState.Broken:
			return (status: "broken", subtitle: "Сломано", action: isGov ? "reinstall" : "");
		case CctvSectorState.PowerCut:
			return (status: "active", subtitle: "Работает", action: isGov ? "view" : "");
		default:
			return (status: "slot", subtitle: "—", action: isGov ? "install" : "");
		}
	}
}
