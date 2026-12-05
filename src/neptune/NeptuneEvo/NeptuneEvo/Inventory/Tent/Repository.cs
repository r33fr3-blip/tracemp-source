using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Tent.Models;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Inventory.Tent;

internal class Repository
{
	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("Inventory.Tent.Repository");

	public static readonly int TentPrice = 500;

	public static Dictionary<int, TentData> TentsData = new Dictionary<int, TentData>();

	public static void OnResourceStart()
	{
		if (Main.ServerSettings.IsDeleteProp)
		{
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02j"), new Vector3(-1712.405, -724.9124, 10.33788), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1721.525, -736.0424, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1729.268, -745.6074, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1719.96, -753.6482, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1710.612, -761.6642, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1701.294, -769.6531, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1691.945, -777.6699, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1682.632, -785.7361, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1673.324, -793.7986, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1663.975, -801.8085, 9.298393), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1654.568, -809.7322, 9.286438), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02i"), new Vector3(-1651.426, -812.3784, 9.286438), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02i"), new Vector3(-1648.245, -814.9832, 9.276375), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02j"), new Vector3(-1630.439, -790.2651, 10.51931), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1641.382, -781.1859, 9.193226), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1650.919, -773.3159, 8.784565), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1660.669, -765.5093, 9.006096), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1670.161, -757.679, 9.274288), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1679.637, -749.8625, 9.201832), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1689.141, -742.0229, 9.232605), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1698.427, -733.9775, 9.17775), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02l"), new Vector3(-1707.743, -725.9158, 9.141079), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02j"), new Vector3(-1710.937, -723.3264, 9.121449), 10f);
			NAPI.World.DeleteWorldProp(NAPI.Util.GetHashKey("prop_fnclink_02i"), new Vector3(-1710.937, -723.3264, 9.121449), 10f);
		}
		Main.CreateBlip(new Main.BlipData(608, "Рынок", new Vector3(-732.2442, 5819.5557, 18.104551), 36, shortRange1: true));
		Main.CreateBlip(new Main.BlipData(608, "Рынок", new Vector3(1792.1918, 4601.623, 37.702164), 36, shortRange1: true));
		Main.CreateBlip(new Main.BlipData(608, "Рынок", new Vector3(-1253.1678, -1475.8285, 4.367657), 36, shortRange1: true));
		Main.CreateBlip(new Main.BlipData(440, "Черный рынок", new Vector3(2433.5588, 4974.1875, 46.571384), 50, shortRange1: true));
		Log.Write("Load Tent");
	}

	[Interaction(ColShapeEnums.Tent, false, false)]
	public static void OpenTent(ExtPlayer player, int index)
	{
		if (!FunctionsAccess.IsWorking("tent"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
		}
		else
		{
			if (!TentsData.ContainsKey(index))
			{
				return;
			}
			ExtPlayer player2 = TentsData[index].player;
			if (player2 == null)
			{
				OpenRentTent(player, index);
				return;
			}
			if (player2 == player)
			{
				OpenMenuTent(player);
				return;
			}
			CharacterData characterData = player2.GetCharacterData();
			if (characterData != null)
			{
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "tent", characterData.UUID.ToString(), 11, NeptuneEvo.Chars.Repository.InventoryMaxSlots["tent"]);
			}
		}
	}

	public static void OpenMenuTent(ExtPlayer player, bool isPhone = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.TentIndex != -1 && TentsData.ContainsKey(sessionData.TentIndex))
			{
				TentData tentData = TentsData[sessionData.TentIndex];
				FrameListData frameListData = new FrameListData();
				frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.Palatka);
				frameListData.Callback = callback_menutent;
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.RentTentDo, tentData.RentTime), "info"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.RentTentExp, Wallet.Format(TentPrice)), "rentTime"));
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.CancelRentTent), "remove"));
				if (!isPhone)
				{
					frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.Naming), "name"));
					frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.Inventory), "inventory"));
				}
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenRentcarMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_menutent(ExtPlayer player, string listItem)
	{
		try
		{
			if (string.IsNullOrEmpty(listItem))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || sessionData.TentIndex == -1 || !TentsData.ContainsKey(sessionData.TentIndex))
			{
				return;
			}
			TentData tentData = TentsData[sessionData.TentIndex];
			if (tentData.player != player)
			{
				return;
			}
			switch (listItem)
			{
			case "remove":
				RemoveTent(sessionData.TentIndex, "remove");
				break;
			case "inventory":
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "tent", characterData.UUID.ToString(), 11, NeptuneEvo.Chars.Repository.InventoryMaxSlots["tent"], "", IsArmyCar: false, isMyTent: true);
				break;
			case "rentTime":
				if (UpdateData.CanIChange(player, TentPrice, errortext: true) == byte.MaxValue)
				{
					string tentExtendOp = EconomyOperationKeys.ForAttempt("tent", "rent_extend", characterData.UUID, sessionData.TentIndex.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					int extendUuid = characterData.UUID;
					int extendTentIndex = sessionData.TentIndex;
					TentData extendTentData = tentData;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						if (await EconomyMoneyDebit.TryDebitCharacterAsync(live, tentExtendOp, "tent", "rent_extend", TentPrice, "rentTimeTent").ConfigureAwait(continueOnCapturedContext: false))
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								GameLog.Money($"player({extendUuid})", $"tent({extendTentIndex})", TentPrice, "rentTimeTent");
								EventSys.SendCoolMsg(live, "Рынок", "Аренда палатки", LangFunc.GetText(LangType.Ru, DataName.RentTentExpand) ?? "", "", 7000);
								NeptuneEvo.BattlePass.Repository.UpdateReward(live, 49);
								extendTentData.RentTime = extendTentData.RentTime.AddHours(1.0);
							}, "callback_menutent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 233).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "callback_menutent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 229) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
				break;
			case "name":
				Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.TentName), LangFunc.GetText(LangType.Ru, DataName.NameTentInput), 35, "rentname");
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_menutent Exception: " + ex.ToString());
		}
	}

	public static void UpdateTentLabel(int index, string text = "")
	{
		if (TentsData.ContainsKey(index))
		{
			TentData tentData = TentsData[index];
			ExtPlayer player = tentData.player;
			if (text.Length > 0)
			{
				text += "\n";
			}
			if (player != null && player.IsCharacterData() && tentData.label != null)
			{
				tentData.label.Text = LangFunc.GetText(LangType.Ru, DataName.SellerTent, text, player.Name);
			}
			else if (tentData.label != null)
			{
				tentData.label.Text = $"#{index + 1}";
			}
		}
	}

	public static void OpenRentTent(ExtPlayer player, int index)
	{
		try
		{
			if (player.GetSessionData() != null)
			{
				FrameListData frameListData = new FrameListData();
				frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.Tent);
				frameListData.Callback = callback_renttent;
				frameListData.List.Add(new ListData(LangFunc.GetText(LangType.Ru, DataName.ArendaTelephone, Wallet.Format(TentPrice)), index));
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenRentcarMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_renttent(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !int.TryParse(listItem, out var result))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TentsData.ContainsKey(result))
			{
				return;
			}
			TentData tentData = TentsData[result];
			if (sessionData.TentIndex != -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTentYou), 3000);
			}
			else if (tentData.player != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyTent), 3000);
			}
			else if (UpdateData.CanIChange(player, TentPrice, errortext: true) == byte.MaxValue)
			{
				string tentRentOp = EconomyOperationKeys.ForAttempt("tent", "rent", characterData.UUID, result.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				int rentUuid = characterData.UUID;
				int rentIndex = result;
				TentData rentTentData = tentData;
				SessionData rentSession = sessionData;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					if (await EconomyMoneyDebit.TryDebitCharacterAsync(live, tentRentOp, "tent", "rent", TentPrice, "rentTent").ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							GameLog.Money($"player({rentUuid})", $"tent({rentIndex})", TentPrice, "rentTent");
							NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(live, 99999994, LangFunc.GetText(LangType.Ru, DataName.YouRentedTent), ServerTime.NowMsk);
							NeptuneEvo.BattlePass.Repository.UpdateReward(live, 47);
							rentTentData.player = live;
							rentTentData.UUID = rentUuid;
							rentTentData.RentTime = DateTime.Now.AddHours(1.0);
							rentSession.TentIndex = rentIndex;
							UpdateTentLabel(rentIndex);
						}, "callback_renttent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 338).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "callback_renttent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 334) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_renttent Exception: " + ex.ToString());
		}
	}

	public static void MinuteTimer()
	{
		foreach (int item in (from d in TentsData
			where d.Value.player != null
			select d.Key).ToList())
		{
			if (TentsData.ContainsKey(item) && !(TentsData[item].RentTime > DateTime.Now))
			{
				RemoveTent(item, "time");
			}
		}
	}

	public static void Disconnect(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && sessionData.TentIndex != -1)
		{
			RemoveTent(sessionData.TentIndex, "disconnect");
		}
	}

	public static void RemoveTent(int index, string type)
	{
		try
		{
			if (!TentsData.ContainsKey(index))
			{
				return;
			}
			TentData tentData = TentsData[index];
			ExtPlayer player = tentData.player;
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!(type == "time"))
			{
				if (type == "remove")
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999994, LangFunc.GetText(LangType.Ru, DataName.TentRentCancel) ?? string.Empty, ServerTime.NowMsk);
				}
			}
			else
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999994, LangFunc.GetText(LangType.Ru, DataName.TentRentGo) ?? string.Empty, ServerTime.NowMsk);
			}
			string text = "tent";
			string text2 = $"{text}_{characterData.UUID}";
			ExtPlayer tentPlayer = player;
			SessionData tentSession = sessionData;
			int tentIndex = index;
			TentData tentDataCapture = tentData;
			string tentLocation = text;
			string tentLocationName = text2;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(tentLocationName) && NeptuneEvo.Chars.Repository.ItemsData[tentLocationName].ContainsKey(tentLocation))
					{
						foreach (InventoryItemData Item in NeptuneEvo.Chars.Repository.ItemsData[tentLocationName][tentLocation].Values.ToList())
						{
							if (Item.ItemId != ItemId.Debug && await NeptuneEvo.Chars.Repository.AddItemWarehouseAsync(tentPlayer, Item, 10000).ConfigureAwait(continueOnCapturedContext: false))
							{
								NeptuneEvo.Chars.Repository.ItemsData[tentLocationName][tentLocation].TryRemove(Item.Index, out InventoryItemData _);
							}
						}
					}
					bool flag = false;
					if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(tentLocationName) && NeptuneEvo.Chars.Repository.ItemsData[tentLocationName].ContainsKey(tentLocation))
					{
						foreach (InventoryItemData value4 in NeptuneEvo.Chars.Repository.ItemsData[tentLocationName][tentLocation].Values)
						{
							if (value4 != null && value4.ItemId != ItemId.Debug)
							{
								flag = true;
								break;
							}
						}
					}
					if (!flag && NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(tentLocationName))
					{
						NeptuneEvo.Chars.Repository.ItemsData.TryRemove(tentLocationName, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> _);
					}
					NeptuneEvo.Chars.Repository.ItemsAllClose(tentLocationName);
					NeptuneEvo.Chars.Repository.InventoryOtherPlayers.TryRemove(tentLocationName, out List<ExtPlayer> _);
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (tentDataCapture.shape != null && tentDataCapture.shape.Exists)
							{
								CustomColShape.DeleteColShape(tentDataCapture.shape);
							}
							tentDataCapture.shape = null;
							tentDataCapture.player = null;
							tentDataCapture.RentTime = DateTime.MinValue;
							tentDataCapture.slotToPrice = new Dictionary<int, int>();
							tentDataCapture.UUID = -1;
							tentSession.TentIndex = -1;
							UpdateTentLabel(tentIndex);
						}
						catch (Exception ex3)
						{
							Log.Write("RemoveTent Main cleanup Exception: " + ex3.ToString());
						}
					}, "RemoveTent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 463);
				}
				catch (Exception ex2)
				{
					Log.Write("RemoveTent warehouse Exception: " + ex2.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoveTent", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Inventory\\Tent\\Repository.cs", 431) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveTent Exception: " + ex.ToString());
		}
	}

	public static int GetUUIDToIndex(int uuid)
	{
		return (from d in TentsData
			where d.Value.UUID == uuid
			select d.Key).FirstOrDefault();
	}
}
