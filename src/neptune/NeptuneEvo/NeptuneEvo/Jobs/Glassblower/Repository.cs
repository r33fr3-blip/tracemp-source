using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Quests;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Glassblower;

internal class Repository : Script
{
	private static readonly nLog Log = new nLog("Jobs.Glassblower");

	private static readonly object StockLock = new object();

	private static readonly ConcurrentDictionary<int, byte> InFactoryPlayers = new ConcurrentDictionary<int, byte>();

	private const string DataOnWork = "GLASS_ON_WORK";

	private const string DataHasPart = "GLASS_HAS_PART";

	private const string DataMinigame = "GLASS_MINIGAME";

	private const string DataPendingPay = "GLASS_PENDING_PAY";

	private const string DataMinigameCd = "GLASS_MINIGAME_CD";

	private const string DataZoneEjectCd = "GLASS_ZONE_EJECT_CD";

	private const string DataTeleportCd = "GLASS_TP_CD";

	private const string DataInFactory = "GLASS_IN_FACTORY";

	private const string DataSandReserved = "GLASS_SAND_RESERVED";

	private const string DataMinigameAt = "GLASS_MINIGAME_AT";

	private const string DataFillTimeSec = "GLASS_FILL_TIME_SEC";

	private static int SandStock;

	private static ExtTextLabel? SandStockLabel;

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Glassblower.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			LoadSandStock();
			CustomColShape.CreateCylinderColShape(Config.EnterStreet, 1.2f, 2f, 0u, ColShapeEnums.GlassStreetEnter);
			NAPI.Marker.CreateMarker(1, Config.EnterStreet - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 0u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Вход\n~w~Стекольный завод"), Config.EnterStreet + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			Main.CreateBlip(new Main.BlipData(618, "Стекольный завод", Config.EnterStreet, 3, shortRange1: true, 0.8f));
			CustomColShape.CreateSphereColShape(Config.SandStockPos, 4f, 0u, ColShapeEnums.GlassSandStock);
			NAPI.Marker.CreateMarker(1, Config.SandStockPos - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1.6f, new Color(245, 200, 66, 160), bobUpAndDown: false, 0u);
			SandStockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(FormatSandStockLabel()), Config.SandStockPos + new Vector3(0f, 0f, 0.5f), 12f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			CustomColShape.CreateCylinderColShape(Config.EnterInterior, 1.2f, 2f, 91001u, ColShapeEnums.GlassInteriorExit);
			NAPI.Marker.CreateMarker(1, Config.EnterInterior - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 91001u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Выход"), Config.EnterInterior + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 91001u);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_m_migrant_01", Config.NpcPos, -132.78827f, 91001u, "npc_glass", ColShapeEnums.GlassNpc, "~y~NPC~w~ Бригадир\nСтеклодув", isBlipVisible: false);
			CustomColShape.CreateCylinderColShape(Config.WorkPoint, 1.2f, 2f, 91001u, ColShapeEnums.GlassWorkPoint);
			CustomColShape.CreateCylinderColShape(Config.Sklad, 1.4f, 2f, 91001u, ColShapeEnums.GlassSklad);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~g~Склад"), Config.Sklad + new Vector3(0f, 0f, 0.35f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 91001u);
			PeriodicZoneWatchHub.Register(WatchGreenZone);
			Log.Write($"Glassblower started, sand={SandStock}");
		}
		catch (Exception arg)
		{
			Log.Write($"OnResourceStart Exception: {arg}");
		}
	}

	private static bool IsInsideGreenZone(Vector3 pos)
	{
		Vector3[] greenZoneCorners = Config.GreenZoneCorners;
		if (greenZoneCorners == null || greenZoneCorners.Length < 3)
		{
			return true;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		List<GreenZoneVertex> list = new List<GreenZoneVertex>(greenZoneCorners.Length);
		Vector3[] array = greenZoneCorners;
		foreach (Vector3 vector in array)
		{
			if (vector.Z < num)
			{
				num = vector.Z;
			}
			if (vector.Z > num2)
			{
				num2 = vector.Z;
			}
			list.Add(new GreenZoneVertex
			{
				x = vector.X,
				y = vector.Y,
				z = vector.Z
			});
		}
		num -= 2f;
		num2 = Math.Max(num2, num) + 25f;
		if (pos.Z < num || pos.Z > num2 + 2f)
		{
			return false;
		}
		return GreenZoneGeometry.PointInPolygon2D(pos.X, pos.Y, list);
	}

	private static void WatchGreenZone()
	{
		try
		{
			foreach (int key in InFactoryPlayers.Keys)
			{
				ExtPlayer playerByID = PlayerLookup.GetPlayerByID(key);
				byte value;
				if (playerByID == null || !playerByID.Exists)
				{
					InFactoryPlayers.TryRemove(key, out value);
				}
				else if (!IsInFactory(playerByID))
				{
					InFactoryPlayers.TryRemove(key, out value);
				}
				else if (!IsTeleportLocked(playerByID) && playerByID.Dimension == 91001 && !IsInsideGreenZone(playerByID.Position))
				{
					HandleZoneExitLikeMarker(playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"WatchGreenZone Exception: {arg}");
		}
	}

	public static void OnLeaveGreenZone(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists && IsInFactory(player) && !IsTeleportLocked(player) && player.Dimension == 91001)
			{
				HandleZoneExitLikeMarker(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnLeaveGreenZone Exception: {arg}");
		}
	}

	private static void SetInFactory(ExtPlayer player, bool value)
	{
		player.SetData("GLASS_IN_FACTORY", value);
		if (value)
		{
			InFactoryPlayers[player.Value] = 1;
		}
		else
		{
			InFactoryPlayers.TryRemove(player.Value, out var _);
		}
	}

	private static bool IsInFactory(ExtPlayer player)
	{
		if (player.HasData("GLASS_IN_FACTORY"))
		{
			return player.GetData<bool>("GLASS_IN_FACTORY");
		}
		return false;
	}

	public static bool IsPlayerInFactory(ExtPlayer player)
	{
		if (player != null && player.Exists)
		{
			return IsInFactory(player);
		}
		return false;
	}

	private static bool IsTeleportLocked(ExtPlayer player)
	{
		if (player.HasData("GLASS_TP_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("GLASS_TP_CD");
		}
		return false;
	}

	private static void LockTeleport(ExtPlayer player)
	{
		player.SetData("GLASS_TP_CD", DateTime.Now.AddMilliseconds(3500.0));
		player.SetData("GLASS_ZONE_EJECT_CD", DateTime.Now.AddSeconds(4.0));
	}

	private static void HandleZoneExitLikeMarker(ExtPlayer player)
	{
		if (!(player == null) && player.Exists && !IsTeleportLocked(player) && (!player.HasData("GLASS_ZONE_EJECT_CD") || !(DateTime.Now < player.GetData<DateTime>("GLASS_ZONE_EJECT_CD"))))
		{
			player.SetData("GLASS_ZONE_EJECT_CD", DateTime.Now.AddSeconds(3.0));
			if (InMinigame(player))
			{
				player.SetData("GLASS_MINIGAME", value: false);
				RefundReservedSand(player);
				ClientEvents.client_glassblower_close(player);
			}
			if (IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала увольтесь у бригадира.", 3000);
				TeleportTo(player, Config.EnterInterior, 125.00834f, 91001u);
			}
			else
			{
				ExitToStreet(player);
			}
		}
	}

	private static void ExitToStreet(ExtPlayer player)
	{
		SetInFactory(player, value: false);
		TeleportTo(player, Config.EnterStreet, 165.41333f, 0u);
	}

	private static string FormatSandStockLabel()
	{
		return $"~y~Склад песка\n~w~Песок: {SandStock}";
	}

	private static void RefreshSandStockLabel()
	{
		if (!(SandStockLabel == null))
		{
			SandStockLabel.Text = Main.StringToU16(FormatSandStockLabel());
		}
	}

	private static void LoadSandStock()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		ResourceWarehouses resourceWarehouses = serverBD.ResourceWarehouses.Find(4);
		if (resourceWarehouses == null)
		{
			serverBD.Insert(new ResourceWarehouses
			{
				Id = 4,
				Iron = 0,
				Sand = 2500,
				Wood = 0
			});
			SandStock = 2500;
		}
		else
		{
			SandStock = Math.Clamp(resourceWarehouses.Sand, 0, 100000);
		}
	}

	private static void SaveSandStock()
	{
		int sand = SandStock;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				ServerBD db = ServerDb.OpenMain();
				try
				{
					if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.ResourceWarehouses, (ResourceWarehouses v) => v.Id == 4)))
					{
						await MySqlDuplicateKey.InsertOrUpdate(() => db.InsertAsync(new ResourceWarehouses
						{
							Id = 4,
							Iron = 0,
							Sand = sand,
							Wood = 0
						}), () => db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 4).Set((ResourceWarehouses v) => v.Sand, sand).Set((ResourceWarehouses v) => v.Iron, 0)
							.Set((ResourceWarehouses v) => v.Wood, 0)
							.UpdateAsync());
					}
					else
					{
						await db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 4).Set((ResourceWarehouses v) => v.Sand, sand).Set((ResourceWarehouses v) => v.Iron, 0)
							.Set((ResourceWarehouses v) => v.Wood, 0)
							.UpdateAsync();
					}
				}
				finally
				{
					if (db != null)
					{
						await db.DisposeAsync();
					}
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveSandStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Glassblower\\Repository.cs", 244) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static int GetSandStock()
	{
		lock (StockLock)
		{
			return SandStock;
		}
	}

	public static bool SetSandStock(int amount, bool persist = true)
	{
		amount = Math.Clamp(amount, 0, 100000);
		lock (StockLock)
		{
			SandStock = amount;
		}
		if (persist)
		{
			SaveSandStock();
			RefreshSandStockLabel();
		}
		return true;
	}

	public static int AddSandStock(int amount, bool persist = true)
	{
		if (amount <= 0)
		{
			return 0;
		}
		int num2;
		lock (StockLock)
		{
			int num = Math.Min(100000, SandStock + amount);
			num2 = num - SandStock;
			SandStock = num;
		}
		if ((num2 > 0) & persist)
		{
			SaveSandStock();
			RefreshSandStockLabel();
		}
		return num2;
	}

	private static bool TryConsumeSand(int amount)
	{
		lock (StockLock)
		{
			if (amount <= 0 || SandStock < amount)
			{
				return false;
			}
			SandStock -= amount;
		}
		SaveSandStock();
		RefreshSandStockLabel();
		return true;
	}

	private static void RefundReservedSand(ExtPlayer player)
	{
		int num = (player.HasData("GLASS_SAND_RESERVED") ? player.GetData<int>("GLASS_SAND_RESERVED") : 0);
		player.SetData("GLASS_SAND_RESERVED", 0);
		if (num > 0)
		{
			lock (StockLock)
			{
				SandStock = Math.Min(100000, SandStock + num);
			}
			SaveSandStock();
			RefreshSandStockLabel();
		}
	}

	private static int PayForSession()
	{
		return 2500000;
	}

	private static bool IsOnWork(ExtPlayer player)
	{
		if (player.HasData("GLASS_ON_WORK"))
		{
			return player.GetData<bool>("GLASS_ON_WORK");
		}
		return false;
	}

	private static bool HasPart(ExtPlayer player)
	{
		if (player.HasData("GLASS_HAS_PART"))
		{
			return player.GetData<bool>("GLASS_HAS_PART");
		}
		return false;
	}

	private static bool InMinigame(ExtPlayer player)
	{
		if (player.HasData("GLASS_MINIGAME"))
		{
			return player.GetData<bool>("GLASS_MINIGAME");
		}
		return false;
	}

	private static int GetPendingPay(ExtPlayer player)
	{
		if (!player.HasData("GLASS_PENDING_PAY"))
		{
			return 0;
		}
		return player.GetData<int>("GLASS_PENDING_PAY");
	}

	private static bool OnMinigameCooldown(ExtPlayer player)
	{
		if (player.HasData("GLASS_MINIGAME_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("GLASS_MINIGAME_CD");
		}
		return false;
	}

	private static void SetMinigameCooldown(ExtPlayer player)
	{
		player.SetData("GLASS_MINIGAME_CD", DateTime.Now.AddMilliseconds(2000.0));
	}

	private static void TeleportTo(ExtPlayer player, Vector3 pos, float heading, uint dimension)
	{
		if (player == null || !player.Exists || IsTeleportLocked(player))
		{
			return;
		}
		LockTeleport(player);
		ClientEvents.freeze(player, true);
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(50, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						if (player2.IsInVehicle)
						{
							player2.WarpOutOfVehicle();
						}
						TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player2, pos, dimension, instancedFullVoiceAndRadioReset: true, heading);
						Timers.StartOnce(700, () =>
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player3))
								{
									ClientEvents.freeze(player3, false);
								}
							}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Glassblower\\Repository.cs", 383);
						}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Glassblower\\Repository.cs", 383);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"TeleportTo Exception: {arg}");
				}
			}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Glassblower\\Repository.cs", 376);
		}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Glassblower\\Repository.cs", 376);
	}

	[Interaction(ColShapeEnums.GlassStreetEnter, false, false)]
	public static void OnStreetEnter(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !IsTeleportLocked(player))
			{
				SetInFactory(player, value: true);
				TeleportTo(player, Config.EnterInterior, 125.00834f, 91001u);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnStreetEnter Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.GlassInteriorExit, false, false)]
	public static void OnInteriorExit(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !IsTeleportLocked(player))
			{
				if (IsOnWork(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала увольтесь у бригадира.", 3000);
				}
				else
				{
					ExitToStreet(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnInteriorExit Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.GlassNpc, false, false)]
	public static void OnNpc(ExtPlayer player, int index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int num = (IsOnWork(player) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel("npc_glass", num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_glass", num, 0, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnNpc Exception: {arg}");
		}
	}

	public static void Take(ExtPlayer player, int index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				switch (index)
				{
				case 1:
					Hire(player);
					break;
				case 2:
					Fire(player);
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Take Exception: {arg}");
		}
	}

	public static void Hire(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.Dimension != 91001 || !IsInFactory(player))
			{
				return;
			}
			if (player.Position.DistanceTo(Config.NpcPos) > 3f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите к бригадиру.", 3000);
			}
			else if (IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже на смене.", 3000);
			}
			else
			{
				if (WorkManager.BlockCivilianWorkIfOnDuty(player))
				{
					return;
				}
				if (characterData.LVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужен {3} уровень.", 3000);
					return;
				}
				if (characterData.Gender)
				{
					ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
					ClothesComponents.SetSpecialClothes(player, 11, 132, 0);
					ClothesComponents.SetSpecialClothes(player, 4, 33, 0);
					ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 129, 0);
				}
				else
				{
					ClothesComponents.SetSpecialClothes(player, 0, 63, 9);
					ClothesComponents.SetSpecialClothes(player, 11, 129, 0);
					ClothesComponents.SetSpecialClothes(player, 4, 32, 0);
					ClothesComponents.SetSpecialClothes(player, 6, 24, 0);
					ClothesComponents.SetSpecialClothes(player, 8, 159, 0);
				}
				NeptuneEvo.Chars.Repository.LoadAccessories(player);
				player.SetData("GLASS_ON_WORK", value: true);
				player.SetData("GLASS_HAS_PART", value: false);
				player.SetData("GLASS_MINIGAME", value: false);
				player.SetData("GLASS_PENDING_PAY", 0);
				ShowWorkPoint(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы устроились стеклодувом. Идите к станку.", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Hire Exception: {arg}");
		}
	}

	public static void Fire(ExtPlayer player)
	{
		try
		{
			if (!IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не работаете здесь.", 3000);
			}
			else
			{
				EndShift(player, notify: true);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Fire Exception: {arg}");
		}
	}

	private static void EndShift(ExtPlayer player, bool notify, bool fromDeath = false)
	{
		if (InMinigame(player))
		{
			ClientEvents.client_glassblower_close(player);
		}
		RefundReservedSand(player);
		SessionData sessionData = player.GetSessionData();
		bool flag = fromDeath || (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath));
		ClearCarry(player, !flag);
		ClearJobHud(player);
		Customization.ApplyCharacter(player);
		player.SetData("GLASS_ON_WORK", value: false);
		player.SetData("GLASS_HAS_PART", value: false);
		player.SetData("GLASS_MINIGAME", value: false);
		player.SetData("GLASS_PENDING_PAY", 0);
		if (notify)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уволились.", 3000);
		}
	}

	private static void ShowWorkPoint(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 20.ToString());
		ClientEvents.createCheckpoint(player, 20.ToString(), 1, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).X, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).Y, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).Z, 1f, 91001, 255, 138, 61);
		ClientEvents.createWorkBlip(player, Config.WorkPoint.X, Config.WorkPoint.Y, Config.WorkPoint.Z);
	}

	private static void ShowSkladPoint(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 20.ToString());
		ClientEvents.createCheckpoint(player, 20.ToString(), 1, (Config.Sklad - new Vector3(0f, 0f, 1.2f)).X, (Config.Sklad - new Vector3(0f, 0f, 1.2f)).Y, (Config.Sklad - new Vector3(0f, 0f, 1.2f)).Z, 1f, 91001, 74, 222, 128);
		ClientEvents.createWorkBlip(player, Config.Sklad.X, Config.Sklad.Y, Config.Sklad.Z);
	}

	private static void ClearJobHud(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 20.ToString());
		ClientEvents.deleteWorkBlip(player);
	}

	private static void ClearCarry(ExtPlayer player, bool stopAnim = true)
	{
		try
		{
			BasicSync.DetachObject(player);
			if (stopAnim)
			{
				Trigger.StopAnimation(player);
			}
		}
		catch
		{
		}
	}

	[Interaction(ColShapeEnums.GlassSandStock, false, false)]
	public static void OnSandStock(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ExtVehicle extVehicle = player.Vehicle as ExtVehicle;
			if (extVehicle == null || !extVehicle.Exists)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Песок на складе: {SandStock}", 3000);
				return;
			}
			if (!NeptuneEvo.Jobs.ResourceGather.Config.IsResourceVehicle(extVehicle.Model))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужен спецтранспорт с ресурсами.", 3000);
				return;
			}
			VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			if (characterData.WorkID != 6 || !sessionData.WorkData.OnWork || vehicleLocalData.WorkId != JobsId.Trucker)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сдавать песок может только дальнобойщик на смене.", 3000);
				return;
			}
			if (vehicleLocalData.ResourceSand <= 0)
			{
				if (!Truckers.RejectWrongUnload(player, ResourceKind.Sand))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В багаже нет песка.", 3000);
				}
				return;
			}
			int num2;
			lock (StockLock)
			{
				int num = Math.Max(0, 100000 - SandStock);
				if (num <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад песка заполнен.", 3000);
					return;
				}
				num2 = Math.Min(vehicleLocalData.ResourceSand, num);
				vehicleLocalData.ResourceSand -= num2;
				SandStock += num2;
			}
			VehicleManager.PersistResourceCargo(extVehicle);
			SaveSandStock();
			RefreshSandStockLabel();
			Truckers.OnResourceDelivered(player, ResourceKind.Sand, num2);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сдано песка: {num2}. На складе: {SandStock}", 4000);
		}
		catch (Exception arg)
		{
			Log.Write($"OnSandStock Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.GlassWorkPoint, false, false)]
	public static void OnWorkPoint(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			if (!IsOnWork(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь у бригадира.", 3000);
			}
			else if (HasPart(player))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отнесите деталь на склад.", 3000);
			}
			else if (!InMinigame(player) && !OnMinigameCooldown(player))
			{
				if (!TryConsumeSand(1))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На складе нет песка.", 3000);
					return;
				}
				player.SetData("GLASS_SAND_RESERVED", 1);
				float num = 9f + (float)(ThreadSafeRandom.NextDouble() * 7.0);
				player.SetData("GLASS_FILL_TIME_SEC", num);
				player.SetData("GLASS_MINIGAME", value: true);
				player.SetData("GLASS_MINIGAME_AT", DateTime.Now);
				ClientEvents.client_glassblower_start(player, (int)num);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWorkPoint Exception: {arg}");
		}
	}

	[CustomEvent("glassblower.finish")]
	public static void FinishMinigame(ExtPlayer player, int score)
	{
		if (!InboundArgs.glassblower_finishArgs.TryParse(new object[1] { score }, out var dto, out var _))
		{
			return;
		}
		score = dto.A0;
		try
		{
			if (player.IsCharacterData() && InMinigame(player))
			{
				int num = (player.HasData("GLASS_FILL_TIME_SEC") ? ((int)(player.GetData<float>("GLASS_FILL_TIME_SEC") * 1000f)) : 0);
				if (!IsOnWork(player) || HasPart(player) || player.Dimension != 91001 || !IsInFactory(player) || !player.HasData("GLASS_MINIGAME_AT") || !player.HasData("GLASS_FILL_TIME_SEC") || (DateTime.Now - player.GetData<DateTime>("GLASS_MINIGAME_AT")).TotalMilliseconds < (double)num || player.Position.DistanceTo(Config.WorkPoint) > 3.5f)
				{
					ForceCloseMinigame(player);
					return;
				}
				player.SetData("GLASS_MINIGAME", value: false);
				player.SetData("GLASS_SAND_RESERVED", 0);
				SetMinigameCooldown(player);
				ClientEvents.client_glassblower_close(player);
				int value = Convert.ToInt32((float)PayForSession() * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
				player.SetData("GLASS_PENDING_PAY", value);
				player.SetData("GLASS_HAS_PART", value: true);
				Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
				BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("bkr_prop_biker_gcase_s"), 18905, new Vector3(0.1, 0.1, 0.3), new Vector3(-10f, -75f, -40f));
				ShowSkladPoint(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Отлично. Отнесите деталь на склад.", 3500);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FinishMinigame Exception: {arg}");
		}
	}

	[CustomEvent("glassblower.cancel")]
	public static void CancelMinigame(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && InMinigame(player))
			{
				ForceCloseMinigame(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CancelMinigame Exception: {arg}");
		}
	}

	public static void ForceCloseMinigame(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && InMinigame(player))
			{
				player.SetData("GLASS_MINIGAME", value: false);
				RefundReservedSand(player);
				SetMinigameCooldown(player);
				ClientEvents.client_glassblower_close(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceCloseMinigame Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.GlassSklad, false, false)]
	public static void OnSklad(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && IsOnWork(player) && HasPart(player))
			{
				int pendingPay = GetPendingPay(player);
				player.SetData("GLASS_HAS_PART", value: false);
				player.SetData("GLASS_PENDING_PAY", 0);
				if (pendingPay <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нечего сдавать.", 3000);
					return;
				}
				ClearCarry(player);
				EconomyRewardTicks.CreditJobCash(player, "glassblower", pendingPay, "glassblower_pay");
				Zdobich.AddWorkQuestEarnings(player, pendingPay);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"+${pendingPay}", 3000);
				ShowWorkPoint(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnSklad Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (!(player == null) && IsOnWork(player))
			{
				EndShift(player, notify: false, fromDeath: true);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Смена стеклодува прервана.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void OnDisconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (!(player == null))
			{
				if (InMinigame(player))
				{
					ClientEvents.client_glassblower_close(player);
				}
				RefundReservedSand(player);
				SetInFactory(player, value: false);
				if (IsOnWork(player))
				{
					ClearCarry(player);
					player.SetData("GLASS_ON_WORK", value: false);
					player.SetData("GLASS_HAS_PART", value: false);
					player.SetData("GLASS_MINIGAME", value: false);
					player.SetData("GLASS_PENDING_PAY", 0);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnDisconnect Exception: {arg}");
		}
	}
}
