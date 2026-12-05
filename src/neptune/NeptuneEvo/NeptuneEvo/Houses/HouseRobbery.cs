using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Houses;

internal class HouseRobbery : Script
{
	private static readonly nLog Log = new nLog("Houses.HouseRobbery");

	private static Dictionary<int, ExtColShape> RobberyColShapes = new Dictionary<int, ExtColShape>();

	private static Dictionary<int, ExtMarker> RobberyMarkers = new Dictionary<int, ExtMarker>();

	public static void StartHouseRobberyMission(ExtPlayer player)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (!Trigger.IsOnMainThread)
			{
				int playerId = player.Value;
				int generation = player.SessionData?.SessionGeneration ?? 0;
				if (generation <= 0)
				{
					return;
				}
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						StartHouseRobberyMission(player2);
					}
				}, "StartHouseRobberyMission", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseRobbery.cs", 51);
			}
			else
			{
				if (player.GetSessionData() == null || player.GetCharacterData() == null)
				{
					return;
				}
				if (player.HasData("HouseRobberyID"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже взяли задание на ограбление дома.", 3000);
					return;
				}
				if (GangHitman.IsBusyWithGangMission(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HitmanMissionBusy), 3000);
					return;
				}
				List<House> list = HouseManager.Houses.Where((House h) => h.Price != 0L && h.IsOwned && h.HijackTime <= DateTime.Now).ToList();
				if (list.Count == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступных домов для ограбления. Попробуйте позже.", 3000);
					return;
				}
				House house = list[ThreadSafeRandom.Next(0, list.Count)];
				if (house.ItemsGot == 0)
				{
					house.ItemsGot = 5;
				}
				house.SetLock(locked: true);
				player.SetData("HouseRobberyID", house.ID);
				player.SetData("HouseRobberyReceipt", Guid.NewGuid().ToString("N"));
				if (!RobberyColShapes.ContainsKey(house.ID))
				{
					ExtMarker value = (ExtMarker)NAPI.Marker.CreateMarker(1, house.Position, new Vector3(), new Vector3(), 1.5f, new Color(255, 0, 0, 200), bobUpAndDown: false, 0u);
					ExtColShape value2 = CustomColShape.CreateCylinderColShape(house.Position, 1.5f, 2f, 0u, ColShapeEnums.HouseRobbery, house.ID);
					RobberyMarkers[house.ID] = value;
					RobberyColShapes[house.ID] = value2;
				}
				string text = "Задание на ограбление дома\n\n" + $"ID дома: {house.ID}\n" + $"Координаты: X={house.Position.X:F1} Y={house.Position.Y:F1}\n" + "Для взлома нужен лом\nПодойдите к метке у дома с ломом в руках\nМетка установлена на карте";
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999999, text, ServerTime.NowMsk);
				ClientEvents.createWaypoint(player, house.Position.X, house.Position.Y);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Задание на ограбление дома получено. Проверьте телефон.", 3000);
				Log.Write($"Player {player.Name} ({player.Value}) started house robbery mission for house ID {house.ID}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartHouseRobberyMission Exception: " + ex.ToString());
		}
	}

	public static void FailHouseRobberyMission(ExtPlayer player)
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
				sessionData.IsHicjacking = false;
				Trigger.StopAnimation(player);
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
			}
			if (player.HasData("HouseRobbery.Hacking"))
			{
				player.SetData("HouseRobbery.Hacking", value: false);
			}
			if (!player.HasData("HouseRobberyID"))
			{
				return;
			}
			try
			{
				int houseId = player.GetData<int>("HouseRobberyID");
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
				if (house != null)
				{
					house.HijackTime = DateTime.Now.AddHours(3.0);
				}
				RemoveRobberyMarker(houseId);
				player.ResetData("HouseRobberyID");
				player.ResetData("HouseRobberyReceipt");
				ClientEvents.deleteWaypoint(player);
			}
			catch (Exception ex)
			{
				Log.Write("FailHouseRobberyMission Exception: " + ex.ToString());
			}
		}
		catch (Exception ex2)
		{
			Log.Write("FailHouseRobberyMission Exception: " + ex2.ToString());
		}
	}

	public static void CompleteHouseRobberyMission(ExtPlayer player)
	{
		try
		{
			if (!player.HasData("HouseRobberyID"))
			{
				return;
			}
			int houseId = player.GetData<int>("HouseRobberyID");
			if (player.HasData("HouseRobberyReceipt"))
			{
				string mission = player.GetData<string>("HouseRobberyReceipt");
				int uuid = player.GetUUID();
				SessionData session = player.GetSessionData();
				string key = "house:stolen_loot:" + mission;
				string data = $"house-loot:{houseId}:{mission}";
				EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.ExecuteAsync(key, "house_stolen_loot", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction transaction) =>
						{
							ItemLedger.CommitPlanResult commitPlanResult = await ItemLedger.TryCommitPlanAsync(connection, transaction, $"char_{uuid}", "inventory", ItemId.Emerald, 1, data, 35, stack: true, 0).ConfigureAwait(continueOnCapturedContext: false);
							return commitPlanResult.Ok ? (Snaps: commitPlanResult.Snaps, ResultJson: null) : (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:" + commitPlanResult.Reason);
						}, JsonConvert.SerializeObject(new { uuid, houseId, mission }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
						if (!executeResult.Ok)
						{
							return false;
						}
						await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
							if (!(playerByUUID == null) && playerByUUID.GetSessionData() == session)
							{
								Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, "Вы украли драгоценный камень. Переложите его в багажник, чтобы увезти с места ограбления", 7000);
							}
						}, "CompleteHouseRobberyMission", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseRobbery.cs", 209).ConfigureAwait(continueOnCapturedContext: false);
						return true;
					}
				}, new DurableWorkOptions
				{
					OwnerUuid = uuid,
					MaxAttempts = int.MaxValue
				});
				player.ResetData("HouseRobberyReceipt");
			}
			player.ResetData("HouseRobberyID");
			RemoveRobberyMarker(houseId);
			ClientEvents.deleteWaypoint(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Задание на ограбление дома завершено.", 3000);
			Log.Write($"Player {player.Name} ({player.Value}) completed house robbery mission for house ID {houseId}");
		}
		catch (Exception ex)
		{
			Log.Write("CompleteHouseRobberyMission Exception: " + ex.ToString());
		}
	}

	public static void RemoveRobberyMarker(int houseId)
	{
		try
		{
			if (RobberyColShapes.ContainsKey(houseId))
			{
				try
				{
					CustomColShape.DeleteColShape(RobberyColShapes[houseId]);
				}
				catch
				{
				}
				RobberyColShapes.Remove(houseId);
			}
			if (!RobberyMarkers.ContainsKey(houseId))
			{
				return;
			}
			try
			{
				if (Main.SafeEntityExists(RobberyMarkers[houseId]))
				{
					RobberyMarkers[houseId].Delete();
				}
			}
			catch
			{
			}
			RobberyMarkers.Remove(houseId);
		}
		catch (Exception ex)
		{
			Log.Write("RemoveRobberyMarker Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.HouseRobbery, true, false)]
	public static void InHouseRobbery(ExtPlayer player, int houseId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || !player.HasData("HouseRobberyID") || player.GetData<int>("HouseRobberyID") != houseId || player.IsInVehicle)
			{
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
			if (house == null)
			{
				return;
			}
			if (sessionData.ActiveWeap.Item == null || sessionData.ActiveWeap.Index == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для взлома нужен лом. Возьмите лом в руки.", 3000);
				return;
			}
			if (NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index).ItemId != ItemId.Crowbar)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для взлома нужен лом. Возьмите лом в руки.", 3000);
				return;
			}
			if (house.HijackTime > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NedavnoGrabili), 3000);
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				FractionsType fractionsType = Manager.FractionTypes[fractionMemberData.Id];
				if ((uint)fractionsType <= 1u || fractionsType == FractionsType.Bikers)
				{
					if (fractionMemberData.Rank < 3)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для ограбления дома нужен 3 ранг.", 3000);
						return;
					}
				}
				else if (!player.IsOrganizationAccess(RankToAccess.OrgCrime))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет доступа для ограбления дома.", 3000);
					return;
				}
			}
			if (!sessionData.IsHicjacking)
			{
				sessionData.IsHicjacking = true;
				if (house.Alarm)
				{
					Selecting.CallPoliceHijack(player, 0, house.Owner, house.ID);
				}
				Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
				ClientEvents.fullblockMove(player, true);
				ClientEvents.freeze(player, true);
				player.SetData("HouseRobbery.Hacking", value: true);
				ClientEvents.client_portmenu_start(player, EventJson.Of(new ClientportmenuStartA0Payload
				{
					callback = "HouseRobbery.EndMinigame",
					requirementScore = 400
				}));
				Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HackingHome));
				Log.Write($"Player {player.Name} ({player.Value}) started automatic house hacking for house ID {houseId}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnEnterHouseRobberyColShape Exception: " + ex.ToString());
		}
	}

	[CustomEvent("HouseRobbery.EndMinigame")]
	public static void HouseRobberyEndMinigame(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() != null && player.HasData("HouseRobbery.Hacking") && player.GetData<bool>("HouseRobbery.Hacking"))
			{
				Trigger.StopAnimation(player);
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("HouseRobberyEndMinigame Exception: " + ex.ToString());
		}
	}

	[CustomEvent("HouseRobbery.EndMinigameY")]
	public static void HouseRobberyEndMinigameY(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.HasData("HouseRobbery.Hacking") || !player.GetData<bool>("HouseRobbery.Hacking") || !sessionData.IsHicjacking || sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.CuffedData.Cuffed || player.IsInVehicle || player.Dimension != 0 || !player.HasData("HouseRobberyID"))
			{
				return;
			}
			int houseId = player.GetData<int>("HouseRobberyID");
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
			if (house == null || player.Position.DistanceTo(house.Position) > 3f || sessionData.ActiveWeap.Index < 0 || NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index).ItemId != ItemId.Crowbar)
			{
				return;
			}
			player.SetData("HouseRobbery.Hacking", value: false);
			sessionData.IsHicjacking = false;
			Trigger.StopAnimation(player);
			ClientEvents.fullblockMove(player, false);
			ClientEvents.freeze(player, false);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucVzlomDver), 2000);
			player.Eval("mp.game.audio.playSoundFrontend(-1, \"Drill_Pin_Break\", \"DLC_HEIST_FLEECA_SOUNDSET\", true);");
			house.SetLock(locked: false);
			house.HijackTime = DateTime.Now.AddHours(3.0);
			int num = 30000000;
			if (player.GetCharacterData() != null)
			{
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
				if (itemData.ItemId == ItemId.BagWithDrill)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть сумка с дрелью. Освободите слот для сумки с деньгами.", 3000);
				}
				else if (itemData.ItemId == ItemId.BagWithMoney)
				{
					if (!int.TryParse(itemData.Data?.ToString(), out var result))
					{
						result = 0;
					}
					if (result == SafeMain.MaxMoneyInBag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваша сумка с деньгами полна.", 3000);
					}
					else
					{
						if (num + result > SafeMain.MaxMoneyInBag)
						{
							num = SafeMain.MaxMoneyInBag - result;
						}
						result += num;
						itemData.Data = $"{result}";
						NeptuneEvo.Chars.Repository.SetItemData(player, "accessories", 8, itemData, send: true);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"В сумке теперь {result}$ (добавлено {num}$)", 3000);
					}
				}
				else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.BagWithMoney) != 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет места для сумки с деньгами. Освободите инвентарь.", 3000);
				}
				else if (!NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(player, 8, $"{num}", UpdateSlot: true, ItemId.BagWithMoney))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет места для сумки с деньгами. Освободите инвентарь.", 3000);
				}
				else
				{
					NeptuneEvo.Chars.Repository.AccessoriesUse(player, 8);
					ClothesComponents.UpdateClothes(player);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы получили сумку с деньгами ({num}$)", 3000);
				}
			}
			NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999999, "Сумку с деньгами нужно сдать на чёрный рынок", ServerTime.NowMsk);
			ClientEvents.phone_notify(player, 99999999, "Сумку с деньгами нужно сдать на чёрный рынок", 5);
			CompleteHouseRobberyMission(player);
		}
		catch (Exception ex)
		{
			Log.Write("HouseRobberyEndMinigameY Exception: " + ex.ToString());
		}
	}

	[CustomEvent("HouseRobbery.FailMinigame")]
	public static void HouseRobberyFailMinigame(ExtPlayer player)
	{
		try
		{
			FailHouseRobberyMission(player);
		}
		catch (Exception ex)
		{
			Log.Write("HouseRobberyFailMinigame Exception: " + ex.ToString());
		}
	}

	[CustomEvent("HouseRobbery.NoEnd")]
	public static void HouseRobberyNoEnd(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.HasData("HouseRobbery.Hacking"))
			{
				return;
			}
			ItemStruct itemStruct = sessionData.ActiveWeap;
			if (itemStruct.Item != null && itemStruct.Index != -1 && NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", itemStruct.Index).ItemId == ItemId.Crowbar)
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "fastSlots", itemStruct.Index).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HouseRobberyNoEnd", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseRobbery.cs", 502) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LomBroken), 2000);
			}
			FailHouseRobberyMission(player);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Взлом не удался. Попробуйте еще раз.", 3000);
		}
		catch (Exception ex)
		{
			Log.Write("HouseRobberyNoEnd Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public static void Event_OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			if (!(player == null) && player.Exists && (player.HasData("HouseRobberyID") || (player.HasData("HouseRobbery.Hacking") && player.GetData<bool>("HouseRobbery.Hacking"))))
			{
				FailHouseRobberyMission(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void Event_OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			if (player.HasData("HouseRobberyID"))
			{
				try
				{
					RemoveRobberyMarker(player.GetData<int>("HouseRobberyID"));
					player.ResetData("HouseRobberyID");
				}
				catch (Exception ex)
				{
					Log.Write("Event_OnPlayerDisconnected HouseRobberyID Exception: " + ex.ToString());
				}
			}
			if (!player.HasData("HouseRobbery.Hacking"))
			{
				return;
			}
			try
			{
				player.ResetData("HouseRobbery.Hacking");
			}
			catch (Exception ex2)
			{
				Log.Write("Event_OnPlayerDisconnected HouseRobbery.Hacking Exception: " + ex2.ToString());
			}
		}
		catch (Exception ex3)
		{
			Log.Write("Event_OnPlayerDisconnected Exception: " + ex3.ToString());
		}
	}
}
