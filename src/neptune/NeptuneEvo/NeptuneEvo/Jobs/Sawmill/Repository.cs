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
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Sawmill;

internal class Repository : Script
{
	private static readonly nLog Log = new nLog("Jobs.Sawmill");

	private static readonly object StockLock = new object();

	private static readonly ConcurrentDictionary<int, byte> InFactoryPlayers = new ConcurrentDictionary<int, byte>();

	private const string DataOnWork = "SAW_ON_WORK";

	private const string DataHasBlank = "SAW_HAS_BLANK";

	private const string DataMinigame = "SAW_MINIGAME";

	private const string DataMinigameCd = "SAW_MINIGAME_CD";

	private const string DataZoneEjectCd = "SAW_ZONE_EJECT_CD";

	private const string DataTeleportCd = "SAW_TP_CD";

	private const string DataInFactory = "SAW_IN_FACTORY";

	private const string DataWoodReserved = "SAW_RESERVED";

	private const string DataMinigameAt = "SAW_MINIGAME_AT";

	private static int WoodStock;

	private static ExtTextLabel? WoodStockLabel;

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Sawmill.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			LoadWoodStock();
			CustomColShape.CreateCylinderColShape(Config.EnterStreet, 1.2f, 2f, 0u, ColShapeEnums.SawStreetEnter);
			NAPI.Marker.CreateMarker(1, Config.EnterStreet - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 0u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Вход\n~w~Лесопилка"), Config.EnterStreet + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			Main.CreateBlip(new Main.BlipData(618, "Лесопилка", Config.EnterStreet, 3, shortRange1: true, 0.8f));
			CustomColShape.CreateSphereColShape(Config.WoodStockPos, 4f, 0u, ColShapeEnums.SawWoodStock);
			NAPI.Marker.CreateMarker(1, Config.WoodStockPos - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1.6f, new Color(245, 200, 66, 160), bobUpAndDown: false, 0u);
			WoodStockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(FormatWoodStockLabel()), Config.WoodStockPos + new Vector3(0f, 0f, 0.5f), 12f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
			CustomColShape.CreateCylinderColShape(Config.EnterInterior, 1.2f, 2f, 91005u, ColShapeEnums.SawInteriorExit);
			NAPI.Marker.CreateMarker(1, Config.EnterInterior - new Vector3(0f, 0f, 1.4f), new Vector3(), new Vector3(), 1f, new Color(77, 123, 255, 180), bobUpAndDown: false, 91005u);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~b~Выход"), Config.EnterInterior + new Vector3(0f, 0f, 0.4f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 91005u);
			NeptuneEvo.PedSystem.Repository.CreateQuest("s_m_y_construct_01", Config.NpcPos, 160.4515f, 91005u, "npc_sawmill", ColShapeEnums.SawNpc, "~y~NPC~w~ Бригадир\nЛесопилка", isBlipVisible: false);
			CustomColShape.CreateCylinderColShape(Config.WorkPoint, 1.2f, 2f, 91005u, ColShapeEnums.SawWorkPoint);
			CustomColShape.CreateCylinderColShape(Config.GrabWood, 1.4f, 2f, 91005u, ColShapeEnums.SawSklad);
			NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~g~Заготовки"), Config.GrabWood + new Vector3(0f, 0f, 0.35f), 8f, 0.35f, 0, new Color(255, 255, 255), entitySeethrough: true, 91005u);
			PeriodicZoneWatchHub.Register(WatchGreenZone);
			Log.Write($"Sawmill started, wood={WoodStock}");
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
				else if (!IsTeleportLocked(playerByID) && playerByID.Dimension == 91005 && !IsInsideGreenZone(playerByID.Position))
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
			if (!(player == null) && player.Exists && IsInFactory(player) && !IsTeleportLocked(player) && player.Dimension == 91005)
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
		player.SetData("SAW_IN_FACTORY", value);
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
		if (player.HasData("SAW_IN_FACTORY"))
		{
			return player.GetData<bool>("SAW_IN_FACTORY");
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
		if (player.HasData("SAW_TP_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("SAW_TP_CD");
		}
		return false;
	}

	private static void LockTeleport(ExtPlayer player)
	{
		player.SetData("SAW_TP_CD", DateTime.Now.AddMilliseconds(3500.0));
		player.SetData("SAW_ZONE_EJECT_CD", DateTime.Now.AddSeconds(4.0));
	}

	private static void HandleZoneExitLikeMarker(ExtPlayer player)
	{
		if (player == null || !player.Exists || IsTeleportLocked(player) || (player.HasData("SAW_ZONE_EJECT_CD") && DateTime.Now < player.GetData<DateTime>("SAW_ZONE_EJECT_CD")))
		{
			return;
		}
		player.SetData("SAW_ZONE_EJECT_CD", DateTime.Now.AddSeconds(3.0));
		if (InMinigame(player))
		{
			player.SetData("SAW_MINIGAME", value: false);
			RefundReservedWood(player);
			ClientEvents.client_sawmill_close(player);
			if (IsOnWork(player))
			{
				ShowGrabPoint(player);
			}
		}
		if (IsOnWork(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала увольтесь у бригадира.", 3000);
			TeleportTo(player, Config.EnterInterior, -121.80467f, 91005u);
		}
		else
		{
			ExitToStreet(player);
		}
	}

	private static void ExitToStreet(ExtPlayer player)
	{
		SetInFactory(player, value: false);
		TeleportTo(player, Config.EnterStreet, -114.03537f, 0u);
	}

	private static string FormatWoodStockLabel()
	{
		return $"~y~Склад дерева\n~w~Дерево: {WoodStock}";
	}

	private static void RefreshWoodStockLabel()
	{
		if (!(WoodStockLabel == null))
		{
			WoodStockLabel.Text = Main.StringToU16(FormatWoodStockLabel());
		}
	}

	private static void LoadWoodStock()
	{
		using ServerBD serverBD = ServerDb.OpenMain();
		ResourceWarehouses resourceWarehouses = serverBD.ResourceWarehouses.Find(6);
		if (resourceWarehouses == null)
		{
			serverBD.Insert(new ResourceWarehouses
			{
				Id = 6,
				Iron = 0,
				Sand = 0,
				Wood = 2500
			});
			WoodStock = 2500;
		}
		else
		{
			WoodStock = Math.Clamp(resourceWarehouses.Wood, 0, 100000);
		}
	}

	private static void SaveWoodStock()
	{
		int wood = WoodStock;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				ServerBD db = ServerDb.OpenMain();
				try
				{
					if (!(await LinqToDBAsyncCompatibility.AnyAsync(db.ResourceWarehouses, (ResourceWarehouses v) => v.Id == 6)))
					{
						await MySqlDuplicateKey.InsertOrUpdate(() => db.InsertAsync(new ResourceWarehouses
						{
							Id = 6,
							Iron = 0,
							Sand = 0,
							Wood = wood
						}), () => db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 6).Set((ResourceWarehouses v) => v.Wood, wood).Set((ResourceWarehouses v) => v.Sand, 0)
							.Set((ResourceWarehouses v) => v.Iron, 0)
							.UpdateAsync());
					}
					else
					{
						await db.ResourceWarehouses.Where((ResourceWarehouses v) => v.Id == 6).Set((ResourceWarehouses v) => v.Wood, wood).Set((ResourceWarehouses v) => v.Sand, 0)
							.Set((ResourceWarehouses v) => v.Iron, 0)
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
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveWoodStock", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Sawmill\\Repository.cs", 244) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static int GetWoodStock()
	{
		lock (StockLock)
		{
			return WoodStock;
		}
	}

	public static bool SetWoodStock(int amount, bool persist = true)
	{
		amount = Math.Clamp(amount, 0, 100000);
		lock (StockLock)
		{
			WoodStock = amount;
		}
		if (persist)
		{
			SaveWoodStock();
			RefreshWoodStockLabel();
		}
		return true;
	}

	public static int AddWoodStock(int amount, bool persist = true)
	{
		if (amount <= 0)
		{
			return 0;
		}
		int num2;
		lock (StockLock)
		{
			int num = Math.Min(100000, WoodStock + amount);
			num2 = num - WoodStock;
			WoodStock = num;
		}
		if ((num2 > 0) & persist)
		{
			SaveWoodStock();
			RefreshWoodStockLabel();
		}
		return num2;
	}

	private static bool TryConsumeWood(int amount)
	{
		lock (StockLock)
		{
			if (amount <= 0 || WoodStock < amount)
			{
				return false;
			}
			WoodStock -= amount;
		}
		SaveWoodStock();
		RefreshWoodStockLabel();
		return true;
	}

	private static void RefundReservedWood(ExtPlayer player)
	{
		int num = (player.HasData("SAW_RESERVED") ? player.GetData<int>("SAW_RESERVED") : 0);
		player.SetData("SAW_RESERVED", 0);
		if (num > 0)
		{
			lock (StockLock)
			{
				WoodStock = Math.Min(100000, WoodStock + num);
			}
			SaveWoodStock();
			RefreshWoodStockLabel();
		}
	}

	private static int PayForSession()
	{
		return 1200000;
	}

	private static bool IsOnWork(ExtPlayer player)
	{
		if (player.HasData("SAW_ON_WORK"))
		{
			return player.GetData<bool>("SAW_ON_WORK");
		}
		return false;
	}

	private static bool HasBlank(ExtPlayer player)
	{
		if (player.HasData("SAW_HAS_BLANK"))
		{
			return player.GetData<bool>("SAW_HAS_BLANK");
		}
		return false;
	}

	private static bool InMinigame(ExtPlayer player)
	{
		if (player.HasData("SAW_MINIGAME"))
		{
			return player.GetData<bool>("SAW_MINIGAME");
		}
		return false;
	}

	private static bool OnMinigameCooldown(ExtPlayer player)
	{
		if (player.HasData("SAW_MINIGAME_CD"))
		{
			return DateTime.Now < player.GetData<DateTime>("SAW_MINIGAME_CD");
		}
		return false;
	}

	private static void SetMinigameCooldown(ExtPlayer player)
	{
		player.SetData("SAW_MINIGAME_CD", DateTime.Now.AddMilliseconds(2000.0));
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
							}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Sawmill\\Repository.cs", 380);
						}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Sawmill\\Repository.cs", 380);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"TeleportTo Exception: {arg}");
				}
			}, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Sawmill\\Repository.cs", 373);
		}, isnapitask: true, "TeleportTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Sawmill\\Repository.cs", 373);
	}

	[Interaction(ColShapeEnums.SawStreetEnter, false, false)]
	public static void OnStreetEnter(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && !IsTeleportLocked(player))
			{
				SetInFactory(player, value: true);
				TeleportTo(player, Config.EnterInterior, -121.80467f, 91005u);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnStreetEnter Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.SawInteriorExit, false, false)]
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

	[Interaction(ColShapeEnums.SawNpc, false, false)]
	public static void OnNpc(ExtPlayer player, int index)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int num = (IsOnWork(player) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel("npc_sawmill", num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_sawmill", num, 0, 0);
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
			if (characterData == null || player.Dimension != 91005 || !IsInFactory(player))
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
				if (characterData.LVL < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нужен {1} уровень.", 3000);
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
				player.SetData("SAW_ON_WORK", value: true);
				player.SetData("SAW_HAS_BLANK", value: false);
				player.SetData("SAW_MINIGAME", value: false);
				ShowGrabPoint(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы устроились на лесопилку. Подберите заготовку и отнесите к станку.", 4000);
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
			ClientEvents.client_sawmill_close(player);
		}
		RefundReservedWood(player);
		SessionData sessionData = player.GetSessionData();
		bool flag = fromDeath || (sessionData != null && (sessionData.DeathData.IsDying || sessionData.DeathData.InDeath));
		ClearCarry(player, !flag);
		ClearJobHud(player);
		Customization.ApplyCharacter(player);
		player.SetData("SAW_ON_WORK", value: false);
		player.SetData("SAW_HAS_BLANK", value: false);
		player.SetData("SAW_MINIGAME", value: false);
		if (notify)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Вы уволились.", 3000);
		}
	}

	private static void ShowGrabPoint(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 25.ToString());
		ClientEvents.createCheckpoint(player, 25.ToString(), 1, (Config.GrabWood - new Vector3(0f, 0f, 1.2f)).X, (Config.GrabWood - new Vector3(0f, 0f, 1.2f)).Y, (Config.GrabWood - new Vector3(0f, 0f, 1.2f)).Z, 1f, 91005, 74, 222, 128);
		ClientEvents.createWorkBlip(player, Config.GrabWood.X, Config.GrabWood.Y, Config.GrabWood.Z);
	}

	private static void ShowWorkPoint(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 25.ToString());
		ClientEvents.createCheckpoint(player, 25.ToString(), 1, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).X, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).Y, (Config.WorkPoint - new Vector3(0f, 0f, 1.2f)).Z, 1f, 91005, 255, 138, 61);
		ClientEvents.createWorkBlip(player, Config.WorkPoint.X, Config.WorkPoint.Y, Config.WorkPoint.Z);
	}

	private static void ClearJobHud(ExtPlayer player)
	{
		ClientEvents.deleteCheckpoint(player, 25.ToString());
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

	private static void AttachBlank(ExtPlayer player)
	{
		Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
		BasicSync.AttachObjectToPlayer(player, NAPI.Util.GetHashKey("prop_box_ammo03a"), 18905, new Vector3(0.1, 0.1, 0.3), new Vector3(-10f, -75f, -40f));
	}

	[Interaction(ColShapeEnums.SawWoodStock, false, false)]
	public static void OnWoodStock(ExtPlayer player)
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
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Дерево на складе: {WoodStock}", 3000);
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
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сдавать дерево может только дальнобойщик на смене.", 3000);
				return;
			}
			if (vehicleLocalData.ResourceWood <= 0)
			{
				if (!Truckers.RejectWrongUnload(player, ResourceKind.Wood))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В багаже нет дерева.", 3000);
				}
				return;
			}
			int num2;
			lock (StockLock)
			{
				int num = Math.Max(0, 100000 - WoodStock);
				if (num <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Склад дерева заполнен.", 3000);
					return;
				}
				num2 = Math.Min(vehicleLocalData.ResourceWood, num);
				vehicleLocalData.ResourceWood -= num2;
				WoodStock += num2;
			}
			VehicleManager.PersistResourceCargo(extVehicle);
			SaveWoodStock();
			RefreshWoodStockLabel();
			Truckers.OnResourceDelivered(player, ResourceKind.Wood, num2);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сдано дерева: {num2}. На складе: {WoodStock}", 4000);
		}
		catch (Exception arg)
		{
			Log.Write($"OnWoodStock Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.SawSklad, false, false)]
	public static void OnGrabWood(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (!IsOnWork(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь у бригадира.", 3000);
					return;
				}
				if (HasBlank(player) || InMinigame(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала отнесите заготовку к станку.", 3000);
					return;
				}
				if (!TryConsumeWood(1))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На складе нет дерева.", 3000);
					return;
				}
				player.SetData("SAW_RESERVED", 1);
				player.SetData("SAW_HAS_BLANK", value: true);
				AttachBlank(player);
				ShowWorkPoint(player);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Отнесите заготовку к станку.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnGrabWood Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.SawWorkPoint, false, false)]
	public static void OnWorkPoint(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				if (!IsOnWork(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала устройтесь у бригадира.", 3000);
				}
				else if (!HasBlank(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала подберите заготовку.", 3000);
				}
				else if (!InMinigame(player) && !OnMinigameCooldown(player))
				{
					ClearCarry(player);
					player.SetData("SAW_HAS_BLANK", value: false);
					player.SetData("SAW_MINIGAME", value: true);
					player.SetData("SAW_MINIGAME_AT", DateTime.Now);
					ClearJobHud(player);
					ClientEvents.client_sawmill_start(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnWorkPoint Exception: {arg}");
		}
	}

	[CustomEvent("sawmill.finish")]
	public static void FinishMinigame(ExtPlayer player, int score)
	{
		if (!InboundArgs.sawmill_finishArgs.TryParse(new object[1] { score }, out var dto, out var _))
		{
			return;
		}
		score = dto.A0;
		try
		{
			if (player.IsCharacterData() && InMinigame(player))
			{
				if (!IsOnWork(player) || player.Dimension != 91005 || !IsInFactory(player) || !player.HasData("SAW_MINIGAME_AT") || (DateTime.Now - player.GetData<DateTime>("SAW_MINIGAME_AT")).TotalMilliseconds < 8000.0 || player.Position.DistanceTo(Config.WorkPoint) > 3.5f)
				{
					ForceCloseMinigame(player);
					return;
				}
				player.SetData("SAW_MINIGAME", value: false);
				player.SetData("SAW_RESERVED", 0);
				player.SetData("SAW_HAS_BLANK", value: false);
				SetMinigameCooldown(player);
				ClientEvents.client_sawmill_close(player);
				int num = Convert.ToInt32((float)PayForSession() * NeptuneEvo.Premium.Repository.GetJobPayMultiplier(player));
				EconomyRewardTicks.CreditJobCash(player, "sawmill", num, "sawmill_pay");
				Zdobich.AddWorkQuestEarnings(player, num);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"+${num}", 3500);
				ShowGrabPoint(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"FinishMinigame Exception: {arg}");
		}
	}

	[CustomEvent("sawmill.cancel")]
	public static void CancelMinigame(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && InMinigame(player))
			{
				ForceCloseMinigame(player);
				if (IsOnWork(player))
				{
					ShowGrabPoint(player);
				}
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
				player.SetData("SAW_MINIGAME", value: false);
				player.SetData("SAW_HAS_BLANK", value: false);
				RefundReservedWood(player);
				SetMinigameCooldown(player);
				ClientEvents.client_sawmill_close(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceCloseMinigame Exception: {arg}");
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
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Смена лесопилки прервана.", 3000);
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
					ClientEvents.client_sawmill_close(player);
				}
				SetInFactory(player, value: false);
				RefundReservedWood(player);
				if (IsOnWork(player))
				{
					ClearCarry(player);
					player.SetData("SAW_ON_WORK", value: false);
					player.SetData("SAW_HAS_BLANK", value: false);
					player.SetData("SAW_MINIGAME", value: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnDisconnect Exception: {arg}");
		}
	}
}
