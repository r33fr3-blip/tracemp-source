using System;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class Safe
{
	[JsonIgnore]
	private GTANetworkAPI.Object? DoorObject;

	[JsonIgnore]
	public ExtTextLabel? Label;

	[JsonIgnore]
	private ExtColShape? colShape;

	[JsonIgnore]
	public int SafeLoot;

	[JsonIgnore]
	private int RemainingSeconds;

	[JsonIgnore]
	private string? Timer;

	public int ID { get; private set; }

	public Vector3 Position { get; private set; } = new Vector3();

	public float Rotation { get; private set; }

	public int MinAmount { get; private set; }

	public int MaxAmount { get; private set; }

	public string Address { get; private set; } = "";

	[JsonIgnore]
	public bool IsOpen { get; private set; }

	[JsonIgnore]
	public ExtPlayer? Occupier { get; set; }

	[JsonIgnore]
	public GTANetworkAPI.Object? Object { get; private set; }

	[JsonIgnore]
	public ExtBlip? Blip { get; set; }

	[JsonIgnore]
	public DateTime BlipSet { get; set; } = DateTime.Now;

	public Safe(int id, Vector3 position, float rotation, int minamount, int maxamount, string address)
	{
		ID = id;
		Position = position;
		Rotation = rotation;
		MinAmount = minamount;
		MaxAmount = maxamount;
		Address = address;
	}

	public void Create()
	{
		try
		{
			Object = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("v_ilev_gangsafe"), Position, new Vector3(0.0, 0.0, Rotation), byte.MaxValue, 0u);
			DoorObject = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("v_ilev_gangsafedoor"), Position, new Vector3(0.0, 0.0, Rotation), byte.MaxValue, 0u);
			colShape = CustomColShape.CreateCylinderColShape(Position, 1.25f, 1f, 0u, ColShapeEnums.HouseSafe, ID);
			Label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Сейф"), Position + new Vector3(0.0, 0.0, 1.05), 5f, 0.65f, 0, new Color(255, 255, 255));
		}
		catch (Exception arg)
		{
			SafeMain.Log.Write($"Create Exception: {arg}");
		}
	}

	public void Loot(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8);
			if (itemData.ItemId == ItemId.BagWithDrill)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveSumka), 3000);
				return;
			}
			if (SafeLoot == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SafeNoMoney), 3000);
				return;
			}
			int num = ((SafeLoot >= SafeMain.MaxMoneyInBag) ? SafeMain.MaxMoneyInBag : SafeLoot);
			if (itemData.ItemId == ItemId.BagWithMoney)
			{
				if (!int.TryParse(itemData.Data?.ToString(), out var result))
				{
					result = 0;
				}
				if (result == SafeMain.MaxMoneyInBag)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SumkaFullMoney), 3000);
					return;
				}
				if (num + result > SafeMain.MaxMoneyInBag)
				{
					num = SafeMain.MaxMoneyInBag - result;
				}
				result += num;
				int bagMoney = num;
				int newLefts = result;
				InventoryItemData bagItem = itemData;
				bagItem.Data = $"{newLefts}";
				Trigger.SetTask(() =>
				{
					try
					{
						NeptuneEvo.Chars.Repository.SetItemData(player, "accessories", 8, bagItem, send: true);
						Trigger.SetMainTask(() =>
						{
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.InSumkeLefts, newLefts), 3000);
							SafeLoot -= bagMoney;
							if (SafeLoot == 0 && SafeMain.SafeGreenZoneMap.ContainsKey(ID))
							{
								int num2 = SafeMain.SafeGreenZoneMap[ID];
								if (num2 != -1)
								{
									SafeZones.SetGreenZoneDisabled(num2, disabled: false);
								}
							}
						}, "Loot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1592);
					}
					catch (Exception arg2)
					{
						SafeMain.Log.Write($"Safe.Loot bagmoney Task Exception: {arg2}");
					}
				}, "Loot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1587);
			}
			else if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.BagWithMoney) != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.EstSumkaIliDrill), 3000);
			}
			else
			{
				int lootMoney = num;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						if (!(await NeptuneEvo.Chars.Repository.ChangeAccessoriesItemAsync(player, 8, $"{lootMoney}", UpdateSlot: true, ItemId.BagWithMoney).ConfigureAwait(continueOnCapturedContext: false)))
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSpaceInventory), 3000);
							}, "Loot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1628).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								NeptuneEvo.Chars.Repository.AccessoriesUse(player, 8);
								ClothesComponents.UpdateClothes(player);
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGetSumka, lootMoney), 3000);
								NeptuneEvo.Fractions.FortMaterials.Repository.GrantRobberyLoot(player, ID, NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 8).SqlId);
								SafeLoot -= lootMoney;
								if (SafeLoot == 0 && SafeMain.SafeGreenZoneMap.ContainsKey(ID))
								{
									int num2 = SafeMain.SafeGreenZoneMap[ID];
									if (num2 != -1)
									{
										SafeZones.SetGreenZoneDisabled(num2, disabled: false);
									}
								}
							}, "Loot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1634).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg2)
					{
						SafeMain.Log.Write($"Safe.Loot Task Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Loot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1622) != TaskQueueAdmitResult.Accepted)
				{
					SafeMain.Log.Write("Robbery admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			SafeMain.Log.Write($"Loot Exception: {arg}");
		}
	}

	public void Countdown()
	{
		try
		{
			RemainingSeconds--;
			if (RemainingSeconds < 1)
			{
				if (!(Label == null))
				{
					Label.Text = "~w~Сейф";
					SetDoorOpen(is_open: false);
				}
			}
			else if (!(Label == null))
			{
				TimeSpan timeSpan = TimeSpan.FromSeconds((double)RemainingSeconds);
				Label.Text = $"~r~Сейф ~n~~w~{timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2}";
				Label.Text += $"\n~r~{SafeLoot}$";
			}
		}
		catch (Exception arg)
		{
			SafeMain.Log.Write($"Countdown Exception: {arg}");
		}
	}

	public void SetDoorOpen(bool is_open)
	{
		try
		{
			IsOpen = is_open;
			if (DoorObject != null)
			{
				DoorObject.Rotation = new Vector3(0.0, 0.0, is_open ? ((double)Rotation + 105.0) : ((double)Rotation));
			}
			if (is_open)
			{
				RemainingSeconds = SafeMain.SafeRespawnTime;
				Timer = Timers.Start(1000, () =>
				{
					Countdown();
				}, isnapitask: true, "SetDoorOpen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1707);
				return;
			}
			SafeLoot = 0;
			if (Timer != null)
			{
				Timers.Stop(Timer);
				Timer = null;
			}
			if (SafeMain.SafeGreenZoneMap.ContainsKey(ID))
			{
				int num = SafeMain.SafeGreenZoneMap[ID];
				if (num != -1)
				{
					SafeZones.SetGreenZoneDisabled(num, disabled: false);
				}
			}
		}
		catch (Exception arg)
		{
			SafeMain.Log.Write($"SetDoorOpen Exception: {arg}");
		}
	}

	public void Destroy(bool check_players = false)
	{
		try
		{
			if (check_players)
			{
				foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
				{
					SessionData sessionData = player.GetSessionData();
					if (sessionData != null && !(colShape == null) && !(player.Position.DistanceTo(colShape.Position) > 1.5f))
					{
						ClientEvents.SetSafeNearby(player, false);
						sessionData.TempSafeID = -1;
					}
				}
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Object != null && Object.Exists)
					{
						Object.Delete();
					}
					Object = null;
					if (DoorObject != null && DoorObject.Exists)
					{
						DoorObject.Delete();
					}
					DoorObject = null;
					if (Label != null && Label.Exists)
					{
						Label.Delete();
					}
					Label = null;
					CustomColShape.DeleteColShape(colShape);
					colShape = null;
				}
				catch (Exception arg2)
				{
					SafeMain.Log.Write($"Destroy Task Exception: {arg2}");
				}
			}, "Destroy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Robbery.cs", 1752);
			if (Timer != null)
			{
				Timers.Stop(Timer);
			}
		}
		catch (Exception arg)
		{
			SafeMain.Log.Write($"Destroy Exception: {arg}");
		}
	}
}
