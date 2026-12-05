using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Businesses.Containers.Data;
using NeptuneEvo.Businesses.Containers.Methods;
using NeptuneEvo.Businesses.Containers.Settlement;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.Containers.Classes;

public class Container
{
	private static readonly nLog Log = new nLog("Container");

	[JsonIgnore]
	private readonly object _betLock = new object();

	public int Id { get; set; }

	public ContainerType ContainerType { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public Vector3 Rotation { get; set; } = new Vector3();

	public long Price { get; set; }

	public long Step { get; set; }

	public long MaxBet { get; set; }

	public int NonRefDep { get; set; }

	public DateTime StartAuctionTime { get; set; }

	public DateTime FinishAuctionTime { get; set; }

	public List<BetData> Bets { get; set; } = new List<BetData>();

	public List<ExtPlayer> Subscribers { get; set; } = new List<ExtPlayer>();

	public bool IsDoorOpened { get; set; }

	public bool IsAuctionStarted { get; set; }

	public ContainerSettingsData? Settings { get; set; }

	public PrizeData? WinPrize { get; set; }

	[JsonIgnore]
	public ulong? DurableRoundId { get; set; }

	[JsonIgnore]
	private GTANetworkAPI.Object? _container { get; set; }

	[JsonIgnore]
	private GTANetworkAPI.Object? _leftDoor { get; set; }

	[JsonIgnore]
	private GTANetworkAPI.Object? _rightDoor { get; set; }

	[JsonIgnore]
	private TextLabel? _textLabel { get; set; }

	private List<object> _cachedPrizes { get; set; } = new List<object>();

	public Container(int id, ContainerType containerType)
	{
		Id = id;
		ContainerType = containerType;
		if (Config.CONTAINER_SETTINGS.TryGetValue(containerType, out ContainerSettingsData value))
		{
			Settings = value;
		}
		Settings?.Prizes.ForEach((PrizeData x) =>
		{
			_cachedPrizes.Add(new { x.Price, x.Model, x.Name, x.IsDonate, x.Rarity });
		});
	}

	public void GTAElements()
	{
		if (Settings != null)
		{
			_container = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(Settings.ContainerModel ?? ""), Position, Rotation, byte.MaxValue, 0u);
			_leftDoor = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(Settings.LeftDoorModel ?? ""), Vector3Extensions.GetPositionOffset(Position, Rotation.Z - 90f, 6.08) + new Vector3(-1.3, 0.0, 1.4), Rotation, byte.MaxValue, 0u);
			_rightDoor = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(Settings.RightDoorModel ?? ""), Vector3Extensions.GetPositionOffset(Position, Rotation.Z - 90f, 6.08) + new Vector3(1.3, 0.0, 1.4), Rotation, byte.MaxValue, 0u);
			CustomColShape.CreateCylinderColShape(Vector3Extensions.GetPositionOffset(Position, Rotation.Z - 90f, 6.5), 3f, 2f, 0u, ColShapeEnums.Container, Id);
			_textLabel = NAPI.TextLabel.CreateTextLabel(GetLabelText(), Vector3Extensions.GetPositionOffset(Position, Rotation.Z - 90f, 6.5) + new Vector3(0.0, 0.0, 1.7), 10f, 2f, 4, new Color(255, 255, 255, 150), entitySeethrough: false, 0u);
		}
	}

	public void StartAuction()
	{
		try
		{
			if (!IsAuctionStarted)
			{
				DateTime start = ServerTime.NowMsk;
				DateTime finish = start.AddMinutes(Config.CONTAINER_AUCTION_DURATION);
				int containerId = Id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					ulong? roundId = null;
					try
					{
						roundId = await ContainerAuctionStore.CreateRoundAsync(containerId, finish).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg2)
					{
						Console.WriteLine(string.Format("{0} durable: {1}", "StartAuction", arg2));
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (ContainersAlive(containerId, out Container live) && !live.IsAuctionStarted && roundId.HasValue && roundId != 0)
						{
							live.IsAuctionStarted = true;
							live.StartAuctionTime = start;
							live.FinishAuctionTime = finish;
							live.Bets = new List<BetData>();
							live.DurableRoundId = roundId;
							live.WinPrize = null;
							ClientEvents.client_containers_stateInRange(live.Position, 250f, live.Id, true, live.GetCurrentPrice());
							live.UpdateContainerVariables();
						}
					}, "StartAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 129).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 116) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Container admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "StartAuction", arg, "Container"));
		}
	}

	private static bool ContainersAlive(int id, out Container live)
	{
		if (Manager.Containers.TryGetValue(id, out live))
		{
			return live != null;
		}
		return false;
	}

	public void FinishAuction()
	{
		try
		{
			if (IsAuctionStarted)
			{
				IsAuctionStarted = false;
				PrizeData prize = ((Bets.Count > 0) ? GeneratePrize() : null);
				Container containerRef = this;
				ulong roundId = DurableRoundId.GetValueOrDefault();
				BetData activeBet = GetActiveBet();
				int winnerUuid = activeBet?.Uuid ?? 0;
				ExtPlayer winnerPlayer = activeBet?.GetPlayer();
				string model = prize?.Model ?? "";
				string prizeName = prize?.Name ?? model;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = false;
					try
					{
						ok = await ContainerAuctionStore.FinishRoundAsync(containerRef, prize).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg2)
					{
						Console.WriteLine(string.Format("{0} durable: {1}", "FinishAuction", arg2));
					}
					ContainerAuctionStore.VehicleGrantResult grant = null;
					if (ok && winnerUuid > 0 && roundId != 0L && !string.IsNullOrEmpty(model))
					{
						try
						{
							grant = await ContainerAuctionStore.GrantVehiclePrizeAsync(roundId, winnerUuid, model).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg3)
						{
							Console.WriteLine(string.Format("{0} grant: {1}", "FinishAuction", arg3));
						}
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok)
						{
							containerRef.IsAuctionStarted = true;
						}
						else
						{
							containerRef.Subscribers.ToList().ForEach((ExtPlayer p) =>
							{
								containerRef.UnSubscribe(p);
							});
							ClientEvents.client_containers_stateInRange(containerRef.Position, 250f, containerRef.Id, false, containerRef.GetCurrentPrice());
							Manager.OnFinish();
							if (grant == null || !grant.Ok)
							{
								if (winnerPlayer != null)
								{
									string text = ((!(grant?.Error == "inventory_full")) ? "Выигрыш сохранён. Выдача задерживается и повторится автоматически." : "Нет места для ключа. Освободите слот: выигрыш сохранён, выдача повторится автоматически.");
									string msg = text;
									Notify.Send(winnerPlayer, NotifyType.Error, NotifyPosition.BottomCenter, msg, 8000);
								}
							}
							else
							{
								ContainerAuctionStore.HydrateVehiclePrizeOnMainThread(winnerPlayer, grant, prizeName);
								if (winnerPlayer != null && !grant.AlreadyApplied)
								{
									NeptuneEvo.BattlePass.Repository.UpdateReward(winnerPlayer, 162);
								}
								containerRef.PlayGrantDoors();
							}
						}
					}, "FinishAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 203).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishAuction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 176) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Container admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "FinishAuction", arg, "Container"));
		}
	}

	public void Subscribe(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.CurrentContainer != null)
			{
				return;
			}
			if (!Subscribers.Contains(player))
			{
				Subscribers.Add(player);
			}
			CharacterData characterData = player.GetCharacterData();
			long num = 0L;
			if (Settings != null)
			{
				if (characterData != null && !Settings.IsDonate)
				{
					num = Bank.GetBalance(characterData.Bank);
				}
				sessionData.CurrentContainer = this;
				ClientEvents.client_containers_menu_open(player, EventJson.Of(new ClientcontainersMenuOpenA0Payload
				{
					Id = Id,
					Type = ContainerType.ToString(),
					Name = Settings.Name,
					Cost = Price.ToString(),
					NonRefDep = NonRefDep.ToString(),
					Step = Step.ToString(),
					MaxBet = MaxBet.ToString(),
					IsDonate = Settings.IsDonate,
					BankBalance = num.ToString(),
					Prizes = _cachedPrizes
				}), GetCurrentPrice().ToString(), (FinishAuctionTime - ServerTime.NowMsk).TotalSeconds, EventJson.Of(Bets.Select((BetData b) => new ClientcontainersMenuOpenA3Item
				{
					Login = b.Login,
					Uuid = b.Uuid,
					Name = b.Name,
					Price = b.Price.ToString(),
					UpTime = b.UpTime
				}).ToList()));
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "Subscribe", arg, "Container"));
		}
	}

	public void UnSubscribe(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.CurrentContainer != null)
			{
				if (Subscribers.Contains(player))
				{
					Subscribers.Remove(player);
				}
				sessionData.CurrentContainer = null;
				ClientEvents.client_containers_menu_close(player);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "UnSubscribe", arg, "Container"));
		}
	}

	public void PlaceBet(ExtPlayer player, long bet, string paymentType)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				UnlockBet();
				return;
			}
			if (!IsAuctionStarted || !DurableRoundId.HasValue || DurableRoundId == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аукцион на контейнер завершён!", 3000);
				UnlockBet();
				return;
			}
			if (paymentType != "Wallet" && paymentType != "Card")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недопустимый тип платежа", 3000);
				UnlockBet();
				return;
			}
			long minBet = GetMinBet();
			if (bet < minBet)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Ставка не может быть меньше {minBet}{GetVault()}", 3000);
				UnlockBet();
				return;
			}
			if (bet > MaxBet)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Ставка не может быть больше {MaxBet}{GetVault()}", 3000);
				UnlockBet();
				return;
			}
			if (Settings == null)
			{
				UnlockBet();
				return;
			}
			long num = (long)((double)bet * 0.1);
			long num2 = bet + NonRefDep + num;
			if (Settings.IsDonate)
			{
				AccountData accountData = player.GetAccountData();
				if (accountData == null || accountData.TraceCoins < num2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно TraceCoins", 3000);
					UnlockBet();
					return;
				}
			}
			else if ((paymentType == "Wallet" && characterData.Money < num2) || (paymentType == "Card" && Bank.GetBalance(characterData.Bank) < num2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
				UnlockBet();
				return;
			}
			ExtPlayer playerRef = player;
			Container containerRef = this;
			long betRef = bet;
			string paymentRef = paymentType;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				ContainerAuctionStore.PlaceBetResult result = ContainerAuctionStore.PlaceBetResult.Error;
				ExtPlayer outbidTarget = null;
				try
				{
					BetData previous = null;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (containerRef.Bets.Count > 0)
						{
							previous = containerRef.Bets[containerRef.Bets.Count - 1];
						}
					}, "PlaceBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 401).ConfigureAwait(continueOnCapturedContext: false);
					ContainerAuctionStore.PlaceBetResult placeBetResult = await ContainerAuctionStore.PlaceBetAsync(containerRef, playerRef, betRef, paymentRef).ConfigureAwait(continueOnCapturedContext: false);
					result = placeBetResult;
					if (result == ContainerAuctionStore.PlaceBetResult.Ok && previous != null && previous.Uuid != playerRef.GetUUID())
					{
						outbidTarget = previous.GetPlayer();
					}
				}
				catch (Exception arg2)
				{
					Console.WriteLine(string.Format("{0} durable: {1}", "PlaceBet", arg2));
					result = ContainerAuctionStore.PlaceBetResult.Error;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (result == ContainerAuctionStore.PlaceBetResult.Ok)
					{
						if (outbidTarget != null)
						{
							Notify.Send(outbidTarget, NotifyType.Warning, NotifyPosition.BottomCenter, $"Ваша ставка на контейнер #{containerRef.Id} перебита. Возвращены ставка и комиссия; невозвратный залог удержан.", 5000);
						}
						NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 161);
					}
					else if (result == ContainerAuctionStore.PlaceBetResult.InsufficientFunds)
					{
						ExtPlayer player2 = playerRef;
						ContainerSettingsData? settings = containerRef.Settings;
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, (settings != null && settings.IsDonate) ? "Недостаточно TraceCoins" : "Недостаточно средств", 3000);
					}
					else if (result == ContainerAuctionStore.PlaceBetResult.Inactive)
					{
						Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, "Аукцион на контейнер завершён!", 3000);
					}
					else
					{
						Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сделать ставку", 3000);
					}
					UnlockBet();
				}, "PlaceBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 423).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PlaceBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 394) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "PlaceBet", arg, "Container"));
			UnlockBet();
		}
		void UnlockBet()
		{
			try
			{
				if (!(player == null) && Main.SafeEntityExists(player))
				{
					ClientEvents.client_containers_menu_betUnlock(player);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	public void OnInteraction(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				BetData activeBet = GetActiveBet();
				if ((!IsAuctionStarted && activeBet == null) || (!IsAuctionStarted && activeBet != null && characterData.UUID != activeBet.Uuid))
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Аукцион на контейнер завершён!", 3000);
				}
				else
				{
					Subscribe(player);
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnInteraction", arg, "Container"));
		}
	}

	public void OnEverySecond()
	{
		try
		{
			if (!(FinishAuctionTime > ServerTime.NowMsk) && IsAuctionStarted)
			{
				FinishAuction();
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnEverySecond", arg, "Container"));
		}
	}

	private void PlayGrantDoors()
	{
		if (IsDoorOpened)
		{
			return;
		}
		IsDoorOpened = true;
		GTANetworkAPI.Object left = _leftDoor;
		GTANetworkAPI.Object right = _rightDoor;
		List<BetData> bets = Bets;
		ulong? roundId = DurableRoundId;
		Vector3 leftRotation = null;
		Vector3 rightRotation = null;
		string timerId = null;
		bool completed = false;
		try
		{
			if (left == null || !left.Exists || right == null || !right.Exists)
			{
				Complete();
				return;
			}
			leftRotation = new Vector3(left.Rotation.X, left.Rotation.Y, left.Rotation.Z);
			rightRotation = new Vector3(right.Rotation.X, right.Rotation.Y, right.Rotation.Z);
			Stopwatch clock = Stopwatch.StartNew();
			timerId = Timers.Start(25, () =>
			{
				if (completed)
				{
					return;
				}
				try
				{
					double totalMilliseconds = clock.Elapsed.TotalMilliseconds;
					if (totalMilliseconds >= 6000.0 || !ContainersAlive(Id, out Container live) || live != this || (object)_leftDoor != left || (object)_rightDoor != right || !left.Exists || !right.Exists)
					{
						Complete();
					}
					else
					{
						float z = (float)(120.0 * ((totalMilliseconds <= 3000.0) ? (totalMilliseconds / 3000.0) : ((6000.0 - totalMilliseconds) / 3000.0)));
						left.Rotation = leftRotation - new Vector3(0f, 0f, z);
						right.Rotation = rightRotation + new Vector3(0f, 0f, z);
					}
				}
				catch (Exception arg2)
				{
					Complete();
					Log.Write(string.Format("{0} animation container={1}: {2}", "PlayGrantDoors", Id, arg2));
				}
			}, isnapitask: true, "PlayGrantDoors", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 558);
			if (timerId == null)
			{
				Complete();
				Log.Write(string.Format("{0} timer rejected container={1}", "PlayGrantDoors", Id));
			}
		}
		catch (Exception arg)
		{
			Complete();
			Log.Write(string.Format("{0} container={1}: {2}", "PlayGrantDoors", Id, arg));
		}
		void Complete()
		{
			if (!completed)
			{
				completed = true;
				if (timerId != null)
				{
					Timers.Stop(timerId);
				}
				RestoreDoor(left, leftRotation);
				RestoreDoor(right, rightRotation);
				IsDoorOpened = false;
				if (Bets == bets && DurableRoundId == roundId && !IsAuctionStarted)
				{
					Bets.Clear();
					WinPrize = null;
					if (ContainersAlive(Id, out Container live) && live == this)
					{
						UpdateContainerVariables();
					}
				}
			}
		}
		void RestoreDoor(GTANetworkAPI.Object? door, Vector3? rotation)
		{
			try
			{
				if (door != null && door.Exists && rotation != null)
				{
					door.Rotation = rotation;
				}
			}
			catch (Exception arg2)
			{
				Log.Write(string.Format("{0} restore container={1}: {2}", "PlayGrantDoors", Id, arg2));
			}
		}
	}

	private void UpdateContainerVariables()
	{
		Trigger.SetMainTask(() =>
		{
			NAPI.TextLabel.SetTextLabelText(_textLabel, GetLabelText());
		}, "UpdateContainerVariables", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Classes\\Container.cs", 602);
	}

	public void UpdateMenuByType(string type, string data)
	{
		ClientEvents.client_containers_menu_updateToPlayers(Subscribers.ToArray(), type, data);
	}

	private string GetLabelText()
	{
		if (!IsAuctionStarted)
		{
			return "Аукцион не проводится";
		}
		return $"Контейнер #{Id} \n Активная ставка: {$"{GetCurrentPrice():N}"}{GetVault()}";
	}

	private PrizeData? GeneratePrize()
	{
		if (Settings?.Prizes == null || Settings.Prizes.Count == 0)
		{
			return null;
		}
		int num = 0;
		foreach (PrizeData prize in Settings.Prizes)
		{
			num += prize.Chance;
		}
		int num2 = ThreadSafeRandom.Next(0, num) + 1;
		int num3 = 0;
		foreach (PrizeData prize2 in Settings.Prizes)
		{
			num3 += prize2.Chance;
			if (num2 <= num3)
			{
				return prize2;
			}
		}
		return null;
	}

	private BetData? GetActiveBet()
	{
		if (Bets.Count <= 0)
		{
			return null;
		}
		return Bets.Last();
	}

	public long GetCurrentPrice()
	{
		if (Bets.Count != 0)
		{
			return Bets.Last().Price;
		}
		return Price;
	}

	private long GetMinBet()
	{
		return GetCurrentPrice() + Step;
	}

	private string GetVault()
	{
		ContainerSettingsData? settings = Settings;
		if (settings == null || !settings.IsDonate)
		{
			return "$";
		}
		return "TC";
	}
}
