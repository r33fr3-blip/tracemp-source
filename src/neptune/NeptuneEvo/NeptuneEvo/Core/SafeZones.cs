using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events.Caches;
using NeptuneEvo.Events.Halloween;
using NeptuneEvo.Events.HeliCrash;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.ChipRepair;
using NeptuneEvo.Jobs.Glassblower;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.Sawmill;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class SafeZones : Script
{
	public enum ZoneName
	{
		lspd = 1,
		MafiaGame2 = 2,
		MafiaGame1 = 3,
		Ticket = 4,
		EMS = 5,
		EMSpark = 6,
		Bloods = 7,
		Families = 8,
		MG13 = 9,
		Ballas = 10,
		LCN = 11,
		PDPARK = 12,
		YAK = 13,
		Cityhall = 14,
		ArmenianPark = 15,
		AM = 16,
		RM = 17,
		Agency = 18,
		Tequila = 19,
		ByVitalya = 20,
		Sheriffs2 = 21,
		Sheriffs = 22,
		govfib = 23,
		Court = 24,
		Iglesia = 25,
		SaleTrees = 26,
		SaleOres = 27,
		Tent2 = 30,
		TentBeach = 31,
		BySource3 = 32,
		BySource2 = 33,
		BySource1 = 34,
		kazikulica = 35,
		lesnik3 = 37,
		lesnik = 38,
		bagama = 39,
		vanilla = 40,
		lesnik2 = 41,
		lesnik4 = 42,
		lesink5 = 43,
		lesnik6 = 44,
		mine4 = 45,
		mine3 = 46,
		mine2 = 47,
		mine1 = 48,
		lsnews = 50,
		questems2 = 51,
		questems = 52,
		eventsarena = 53,
		DonateShopNew = 54,
		BUS1 = 55,
		MatWarZone = 56,
		Spawn = 57,
		Organization = 58,
		authschool = 59,
		TAXI = 60,
		Hotel3 = 61,
		Hotel2 = 62,
		Hotel1 = 63,
		electric = 64,
		automech = 65,
		collector = 66,
		trucker = 67,
		gopostal = 68,
		kazikinside = 69,
		vagos = 70,
		new1 = 71,
		newarena = 90,
		containers = 91,
		clothesdon = 92,
		donateautor = 93,
		newsspawns = 94,
		demorgan = 170
	}

	private static readonly nLog Log = new nLog("Core.SafeZones");

	private static List<int> GreenZoneDisabled = new List<int>();

	private const int SniperProtectedBatchSize = 40;

	private const int SniperProtectedBudgetMs = 20;

	private static int _sniperBusy;

	private static int _sniperPending;

	private static List<ExtPlayer>? _sniperPlayers;

	private static int _sniperCursor;

	public const float SniperProtectedCacheRadius = 10f;

	private static void SetBoolSharedIfChanged(ExtPlayer player, string key, bool value)
	{
		if (!player.HasSharedData(key) || player.GetSharedData<bool>(key) != value)
		{
			player.SetSharedData(key, value);
		}
	}

	private static void ApplySniperProtectedShared(ExtPlayer player, bool protected_, bool inDome, bool nearCache)
	{
		SetBoolSharedIfChanged(player, "SniperProtected", protected_);
		SetBoolSharedIfChanged(player, "SniperProtectedInDome", inDome);
		SetBoolSharedIfChanged(player, "SniperProtectedNearCache", nearCache);
	}

	private static void PushSafeZoneClient(ExtPlayer player, bool protect)
	{
		ClientEvents.safeZone(player, protect);
		if (!protect)
		{
			AnticheatTac.NotifyVitalSync(player);
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.SafeZones.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	public static bool IsSafeZone(int index, ZoneName name)
	{
		return index == (int)name;
	}

	[CustomEvent("IsSafeZone")]
	public void IsSafeZone(ExtPlayer player, bool toggled)
	{
		if (InboundArgs.IsSafeZoneArgs.TryParse(new object[1] { toggled }, out var dto, out var _))
		{
			toggled = dto.A0;
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.InsideSafeZone >= 0)
			{
				RevalidatePlayerSafeZone(player);
			}
		}
	}

	[CustomEvent("inGreenZone")]
	public void InSafeZone(ExtPlayer player, int index)
	{
		if (!InboundArgs.inGreenZoneArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || index < 0 || index > 200)
		{
			return;
		}
		if (HalloweenEvent.IsCombatMission(player))
		{
			RecomputeGreenZoneForPosition(player);
			return;
		}
		GreenZoneGeometry.EnsureLoaded();
		if ((index == 162 || index == 163 || index == 164 || index == 165 || GreenZoneGeometry.IsPointInZone(player.Position, index)) && (index != 162 || NeptuneEvo.Jobs.Glassblower.Repository.IsPlayerInFactory(player)) && (index != 163 || NeptuneEvo.Jobs.Metalworking.Repository.IsPlayerInFactory(player)) && (index != 164 || NeptuneEvo.Jobs.ChipRepair.Repository.IsPlayerInFactory(player)) && (index != 165 || NeptuneEvo.Jobs.Sawmill.Repository.IsPlayerInFactory(player)))
		{
			bool flag = IsSafeZoneProtectionActive(index) && !sessionData.WarData.IsWarZone;
			sessionData.InsideSafeZone = index;
			PushSafeZoneClient(player, flag);
			player.SetSharedData("SZ", flag);
			ApplySessionDamageState(sessionData, flag);
		}
	}

	[CustomEvent("outGreenZone")]
	public void OutSafeZone(ExtPlayer player, int index)
	{
		if (!InboundArgs.outGreenZoneArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		switch (index)
		{
		case 162:
			PushSafeZoneClient(player, protect: false);
			if (sessionData.InsideSafeZone == index)
			{
				sessionData.InsideSafeZone = -1;
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
			}
			NeptuneEvo.Jobs.Glassblower.Repository.OnLeaveGreenZone(player);
			break;
		case 163:
			PushSafeZoneClient(player, protect: false);
			if (sessionData.InsideSafeZone == index)
			{
				sessionData.InsideSafeZone = -1;
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
			}
			NeptuneEvo.Jobs.Metalworking.Repository.OnLeaveGreenZone(player);
			break;
		case 164:
			PushSafeZoneClient(player, protect: false);
			if (sessionData.InsideSafeZone == index)
			{
				sessionData.InsideSafeZone = -1;
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
			}
			NeptuneEvo.Jobs.ChipRepair.Repository.OnLeaveGreenZone(player);
			break;
		case 165:
			PushSafeZoneClient(player, protect: false);
			if (sessionData.InsideSafeZone == index)
			{
				sessionData.InsideSafeZone = -1;
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
			}
			NeptuneEvo.Jobs.Sawmill.Repository.OnLeaveGreenZone(player);
			break;
		default:
			if (sessionData.InsideSafeZone == index)
			{
				sessionData.InsideSafeZone = -1;
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
				PushSafeZoneClient(player, protect: false);
				SessionManager.CheckPlayerGreenZone(player);
			}
			break;
		}
	}

	private static IEnumerable<int> EnumerateClientGreenZonePolygonIds()
	{
		for (int id = 1; id <= 165; id++)
		{
			if (id != 131)
			{
				yield return id;
			}
		}
	}

	private static IEnumerable<int> EnumerateAllKnownGreenZoneIds()
	{
		ZoneName[] array = (ZoneName[])Enum.GetValues(typeof(ZoneName));
		for (int i = 0; i < array.Length; i++)
		{
			yield return (int)array[i];
		}
		foreach (int value in SafeMain.SafeGreenZoneMap.Values)
		{
			if (value >= 0)
			{
				yield return value;
			}
		}
		foreach (int item in EnumerateClientGreenZonePolygonIds())
		{
			yield return item;
		}
	}

	public static void ApplyGlobalGreenZoneProtection(bool protectionEnabled)
	{
		if (protectionEnabled)
		{
			List<int> list = GreenZoneDisabled.ToList();
			GreenZoneDisabled.Clear();
			{
				foreach (int item in list)
				{
					ChangeDamageState(item, state: true);
				}
				return;
			}
		}
		foreach (int item2 in EnumerateAllKnownGreenZoneIds().Distinct())
		{
			SetGreenZoneDisabled(item2, disabled: true);
		}
	}

	[Command("szstate")]
	public static void CMD_SZState(ExtPlayer player, int sz)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "szstate"))
			{
				bool flag = GreenZoneDisabled.Contains(sz);
				ChangeDamageState(sz, flag);
				if (!flag)
				{
					GreenZoneDisabled.Add(sz);
					Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) отключил защиту зелёной зоны №{sz} (урон и драки разрешены).", 0);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Защита зоны №{sz} отключена: урон не блокируется.", 5000);
				}
				else
				{
					GreenZoneDisabled.Remove(sz);
					Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) включил защиту зелёной зоны №{sz} (урон блокируется).", 0);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Защита зоны №{sz} включена: урон снова блокируется.", 5000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SZState Exception: " + ex.ToString());
		}
	}

	[Command("szstateglobal")]
	public static void CMD_SZStateGlobal(ExtPlayer player, int mode)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "szstateglobal"))
			{
				return;
			}
			switch (mode)
			{
			case 2:
			{
				List<int> list = GreenZoneDisabled.OrderBy((int x) => x).ToList();
				string msg;
				if (list.Count != 0)
				{
					msg = ((list.Count > 45) ? string.Format("Отключена защита у {0} зон. Первые 45 id: {1}…", list.Count, string.Join(", ", list.Take(45))) : string.Format("Отключена защита у {0} зон: {1}.", list.Count, string.Join(", ", list)));
				}
				else
				{
					msg = "Все известные зелёные зоны с включённой защитой (список отключённых пуст).";
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, msg, 12000);
				break;
			}
			default:
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Использование: /szstateglobal 0 — включить защиту везде, 1 — отключить везде, 2 — статус (список зон без защиты).", 9000);
				break;
			case 0:
			case 1:
			{
				bool flag = mode == 0;
				ApplyGlobalGreenZoneProtection(flag);
				if (flag)
				{
					Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) включил защиту всех зелёных зон.", 0);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Защита всех известных зелёных зон включена.", 5000);
				}
				else
				{
					Trigger.SendToAdmins(2, $"{ChatColors.StrongOrange}[A] {player.Name} ({player.Value}) отключил защиту всех зелёных зон.", 0);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Защита всех известных зелёных зон отключена.", 5000);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_SZStateGlobal Exception: " + ex.ToString());
		}
	}

	public static bool IsSafeZoneProtectionActive(int index)
	{
		if (index >= 0)
		{
			return !GreenZoneDisabled.Contains(index);
		}
		return false;
	}

	private static bool IsJobGreenZoneId(int index)
	{
		if (index != 162 && index != 163 && index != 164)
		{
			return index == 165;
		}
		return true;
	}

	public static void RecomputeGreenZoneForPosition(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				GreenZoneGeometry.EnsureLoaded();
				if (!HalloweenEvent.IsCombatMission(player) && GreenZoneGeometry.TryGetZoneAt(player.Position, out var zoneId))
				{
					bool flag = IsSafeZoneProtectionActive(zoneId) && !sessionData.WarData.IsWarZone;
					sessionData.InsideSafeZone = zoneId;
					ApplySessionDamageState(sessionData, flag);
					player.SetSharedData("SZ", flag);
					PushSafeZoneClient(player, flag);
				}
				else if (sessionData.InsideSafeZone >= 0 && !IsJobGreenZoneId(sessionData.InsideSafeZone))
				{
					sessionData.InsideSafeZone = -1;
					sessionData.IsSafeZone = false;
					player.SetSharedData("SZ", false);
					PushSafeZoneClient(player, protect: false);
					SessionManager.CheckPlayerGreenZone(player);
				}
				ClientEvents.forceZoneRecheck(player);
				UpdateSniperProtected(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RecomputeGreenZoneForPosition Exception: {arg}");
		}
	}

	public static void ApplySessionDamageState(SessionData sessionData, bool protectionOn)
	{
		if (sessionData != null)
		{
			sessionData.IsSafeZone = protectionOn;
		}
	}

	public static void ChangeDamageState(int sz, bool state)
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					SessionData sessionData = player.GetSessionData();
					if (sessionData != null && sessionData.InsideSafeZone == sz)
					{
						ApplySessionDamageState(sessionData, state);
						bool num = player.HasSharedData("SZ") && player.GetSharedData<bool>("SZ");
						player.SetSharedData("SZ", state);
						if (num != state)
						{
							PushSafeZoneClient(player, state);
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("ChangeDamageState Foreach Exception: " + ex.ToString());
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("ChangeDamageState Exception: " + ex2.ToString());
		}
	}

	public static void SetGreenZoneDisabled(int sz, bool disabled)
	{
		try
		{
			if (disabled)
			{
				if (!GreenZoneDisabled.Contains(sz))
				{
					GreenZoneDisabled.Add(sz);
				}
			}
			else if (GreenZoneDisabled.Contains(sz))
			{
				GreenZoneDisabled.Remove(sz);
			}
			ChangeDamageState(sz, !disabled);
		}
		catch (Exception ex)
		{
			Log.Write("SetGreenZoneDisabled Exception: " + ex.ToString());
		}
	}

	public static bool RevalidatePlayerSafeZone(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (!sessionData.IsSafeZone && sessionData.InsideSafeZone < 0)
		{
			return false;
		}
		int insideSafeZone = sessionData.InsideSafeZone;
		if (!IsSafeZoneProtectionActive(insideSafeZone) || HalloweenEvent.IsCombatMission(player))
		{
			if (sessionData.IsSafeZone)
			{
				sessionData.IsSafeZone = false;
				player.SetSharedData("SZ", false);
				PushSafeZoneClient(player, protect: false);
			}
			return false;
		}
		GreenZoneGeometry.EnsureLoaded();
		if (insideSafeZone >= 0 && GreenZoneGeometry.IsPointInZone(player.Position, insideSafeZone))
		{
			return true;
		}
		PushSafeZoneClient(player, protect: false);
		sessionData.InsideSafeZone = -1;
		sessionData.IsSafeZone = false;
		player.SetSharedData("SZ", false);
		SessionManager.CheckPlayerGreenZone(player);
		return false;
	}

	private static void RefreshSniperProtectedPlayer(ExtPlayer player, bool revalidateSafeZone)
	{
		if (player == null || !player.Exists)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (revalidateSafeZone && (sessionData.IsSafeZone || sessionData.InsideSafeZone >= 0))
		{
			RevalidatePlayerSafeZone(player);
		}
		bool flag = false;
		if (NeptuneEvo.Events.HeliCrash.Repository.IsHeliCrashActive())
		{
			Vector3 heliCrashDomeCenter = NeptuneEvo.Events.HeliCrash.Repository.GetHeliCrashDomeCenter();
			if (heliCrashDomeCenter != null && player.Position.DistanceTo(heliCrashDomeCenter) <= 125f)
			{
				flag = true;
			}
		}
		bool flag2 = NeptuneEvo.Events.Caches.Repository.IsPlayerNearAnyCache(player, 10f);
		bool protected_ = (sessionData.InsideSniperSafeZone >= 0) | flag2 | flag;
		ApplySniperProtectedShared(player, protected_, flag, flag2);
	}

	public static void UpdateSniperProtectedForAll()
	{
		if (Interlocked.CompareExchange(ref _sniperBusy, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _sniperPending, 1);
		}
		else
		{
			DrainSniperProtected();
		}
	}

	private static void DrainSniperProtected()
	{
		bool flag = false;
		try
		{
			if (_sniperPlayers == null)
			{
				_sniperPlayers = Main.CapturePeriodicCharacters().Players;
				_sniperCursor = 0;
			}
			List<ExtPlayer> sniperPlayers = _sniperPlayers;
			if (sniperPlayers.Count == 0)
			{
				_sniperPlayers = null;
				return;
			}
			long num = Environment.TickCount64 + 20;
			int num2 = 40;
			while (_sniperCursor < sniperPlayers.Count && num2-- > 0)
			{
				try
				{
					RefreshSniperProtectedPlayer(sniperPlayers[_sniperCursor], revalidateSafeZone: true);
				}
				catch (Exception ex)
				{
					Log.Write("UpdateSniperProtected Exception: " + ex.ToString());
				}
				_sniperCursor++;
				if (Environment.TickCount64 >= num && _sniperCursor < sniperPlayers.Count)
				{
					flag = true;
					break;
				}
			}
			if (_sniperCursor < sniperPlayers.Count)
			{
				flag = true;
				return;
			}
			_sniperPlayers = null;
			_sniperCursor = 0;
		}
		catch (Exception ex2)
		{
			Log.Write("UpdateSniperProtectedForAll Exception: " + ex2.ToString());
			_sniperPlayers = null;
			_sniperCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				Trigger.SetMainTask(DrainSniperProtected, "DrainSniperProtected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\SafeZones.cs", 626);
			}
			else
			{
				Interlocked.Exchange(ref _sniperBusy, 0);
				if (Interlocked.Exchange(ref _sniperPending, 0) == 1)
				{
					UpdateSniperProtectedForAll();
				}
			}
		}
	}

	public static void UpdateSniperProtected(ExtPlayer player)
	{
		try
		{
			RefreshSniperProtectedPlayer(player, revalidateSafeZone: false);
		}
		catch (Exception ex)
		{
			Log.Write("UpdateSniperProtected Exception: " + ex.ToString());
		}
	}
}
