using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

internal class Spin : Script
{
	private List<float> SpinsConvert = new List<float> { 25.3f, 47.3f, 70.3f, 93.3f, 116.3f, 160.3f, 2.3f };

	private static readonly nLog Log = new nLog("NewCasino.Spin");

	private static int _spinSeq;

	private static readonly RandomNumberGenerator _secureRandom = RandomNumberGenerator.Create();

	public static bool SpinsWorking = true;

	private static long MinBet = 100000L;

	private static long MaxBet = 25000000L;

	private static long MaxWin = 50000000L;

	public static List<bool> SpinsState = new List<bool>
	{
		false, false, false, false, false, false, false, false, false, false,
		false, false, false, false, false, false, false, false, false, false,
		false, false, false, false, false, false, false, false, false, false,
		false, false, false, false, false, false, false, false, false, false,
		false, false, false, false, false, false, false, false, false, false,
		false, false, false
	};

	public static Dictionary<int, SpinPlayerData> PlayerData = new Dictionary<int, SpinPlayerData>();

	private static Dictionary<int, DateTime> LastBetTime = new Dictionary<int, DateTime>();

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	private static DurableWorkOptions CasinoOwnerOpts(int uuid)
	{
		return new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxLoginAttempts = ((uuid > 0) ? 10 : 0)
		};
	}

	private static void ReleaseSpinHold(Guid holdId, int ownerUuid = 0)
	{
		if (!(holdId == Guid.Empty))
		{
			DurableWorkRegistry.Enqueue($"spin:release:{holdId:N}", (CancellationToken ct) => BetEscrow.ReleaseAsync(holdId), CasinoOwnerOpts(ownerUuid));
		}
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(PlayerData, uuid, out var _);
			DictionaryExtensions.TryRemove(LastBetTime, uuid, out var _);
		}
	}

	private static int GetSecureRandomInt(int minValue, int maxValue)
	{
		if (minValue >= maxValue)
		{
			throw new ArgumentOutOfRangeException("maxValue", "maxValue must be greater than minValue.");
		}
		long num = (long)maxValue - (long)minValue;
		byte[] array = new byte[4];
		uint num2;
		long num3;
		long num4;
		do
		{
			_secureRandom.GetBytes(array);
			num2 = BitConverter.ToUInt32(array, 0);
			num3 = 4294967296L;
			num4 = num3 % num;
		}
		while (num2 >= num3 - num4);
		return (int)(minValue + num2 % num);
	}

	public static int GetRound(List<int> listRandom)
	{
		int num = 0;
		foreach (int item in listRandom)
		{
			num += item;
		}
		int secureRandomInt = GetSecureRandomInt(0, num);
		num = 0;
		int num2 = 0;
		foreach (int item2 in listRandom)
		{
			num += item2;
			if (num >= secureRandomInt)
			{
				break;
			}
			num2++;
		}
		return num2;
	}

	private static bool ShouldRigResult(long betAmount)
	{
		double num = 0.12;
		if (betAmount > 25000000)
		{
			num = 0.35;
		}
		else if (betAmount > 5000000)
		{
			num = 0.28;
		}
		byte[] array = new byte[8];
		_secureRandom.GetBytes(array);
		return (double)BitConverter.ToUInt64(array, 0) / 1.8446744073709552E+19 < num;
	}

	private static List<int> GetLosingSpinCombination()
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int> { 0, 1, 2, 3, 4, 5 };
		for (int i = 0; i < 3; i++)
		{
			int secureRandomInt = GetSecureRandomInt(0, list2.Count);
			int item = list2[secureRandomInt];
			list.Add(item);
			list2.RemoveAt(secureRandomInt);
		}
		return list;
	}

	[CustomEvent("server.spin.bet")]
	private void spin(ExtPlayer player, long money)
	{
		if (!InboundArgs.server_spin_betArgs.TryParse(new object[1] { money }, out var dto, out var _))
		{
			CasinoUi.UnlockSpin(player);
			return;
		}
		money = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (!PlayerData.TryGetValue(characterData.UUID, out SpinPlayerData value))
			{
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (value.Spins.Count > 0)
			{
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (LastBetTime.TryGetValue(characterData.UUID, out var value2) && DateTime.Now - value2 < TimeSpan.FromSeconds(1.0))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите секунду перед следующей ставкой", 2000);
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (money < MinBet || money > MaxBet)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Минимальная ставка: " + Wallet.Format(MinBet) + ", максимальная: " + Wallet.Format(MaxBet), 3000);
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (UpdateData.CanIChange(player, money, errortext: true) != byte.MaxValue)
			{
				CasinoUi.UnlockSpin(player);
				return;
			}
			if (!SpinsWorking)
			{
				CasinoUi.UnlockSpin(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			LastBetTime[characterData.UUID] = DateTime.Now;
			long actualBet = (long)((double)money * 0.93);
			int uuidRef = characterData.UUID;
			long moneyRef = money;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer playerRef, CancellationToken ct) =>
			{
				Guid holdId = Guid.Empty;
				try
				{
					(bool, Guid) tuple = await BetEscrow.TryHoldAsync(playerRef, actualBet).ConfigureAwait(continueOnCapturedContext: false);
					bool item = tuple.Item1;
					Guid item2 = tuple.Item2;
					holdId = item2;
					if (!item)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							CasinoUi.UnlockSpin(playerRef);
							Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 256).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						try
						{
							if (!PlayerData.TryGetValue(uuidRef, out SpinPlayerData sData) || sData.Spins.Count > 0)
							{
								Guid guid = holdId;
								holdId = Guid.Empty;
								if (guid != Guid.Empty)
								{
									ReleaseSpinHold(guid, uuidRef);
								}
								CasinoUi.UnlockSpin(playerRef);
							}
							else
							{
								GameLog.CasinoSpinsLog(-actualBet);
								GameLog.Money($"player({uuidRef})", "system", actualBet, "SpinBet");
								NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 55);
								sData.Cash = actualBet;
								sData.HoldId = holdId;
								sData.SpinSeq = Interlocked.Increment(ref _spinSeq);
								sData.Time = DateTime.Now.AddSeconds(2.0);
								holdId = Guid.Empty;
								if (ShouldRigResult(moneyRef))
								{
									sData.Spins = GetLosingSpinCombination();
								}
								else
								{
									List<int> list = new List<int> { 1650, 1650, 1650, 1650, 1650, 1650, 200 };
									for (int i = 0; i < 3; i++)
									{
										int round = GetRound(list);
										list[round] = Convert.ToInt32((double)list[round] / 2.35);
										sData.Spins.Add(round);
									}
								}
								sData.Spins.Sort();
								int winner = 0;
								bool flag = false;
								for (int j = 0; j < 2; j++)
								{
									if (sData.Spins[j] == sData.Spins[j + 1])
									{
										winner++;
										if (sData.Spins[j] == 6)
										{
											flag = true;
										}
									}
								}
								Trigger.PlayAnimation(playerRef, (playerRef.Model == NAPI.Util.GetHashKey("MP_M_Freemode_01")) ? "anim_casino_a@amb@casino@games@slots@male" : "anim_casino_a@amb@casino@games@slots@female", "press_betone_a", 49);
								int spins0 = sData.Spins[0];
								int spins1 = sData.Spins[1];
								int spins2 = sData.Spins[2];
								int spinAnimPlayerId = playerRef.Value;
								int spinAnimGeneration = playerRef.GetSessionData()?.SessionGeneration ?? 0;
								Timers.StartOnce(600, () =>
								{
									if (Trigger.TryGetPlayerGeneration(spinAnimPlayerId, spinAnimGeneration, out ExtPlayer player2) && player2.IsCharacterData() && PlayerData.ContainsKey(GetPlayerUuid(player2)))
									{
										Trigger.StopAnimation(player2);
										Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_a", 3);
										ClientEvents.client_spin_SPIN(player2, SpinsConvert[spins0], SpinsConvert[spins1], SpinsConvert[spins2]);
									}
								}, isnapitask: true, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 335);
								if (winner == 1 && !flag)
								{
									winner = 2;
								}
								else if (winner == 2 && !flag)
								{
									winner = 6;
								}
								else if ((winner == 1) & flag)
								{
									winner = 4;
								}
								else if ((winner == 2) & flag)
								{
									winner = 10;
								}
								long val = sData.Cash * winner;
								long winMoney = Math.Min(val, MaxWin);
								_ = sData.SpinSeq;
								_ = sData.HoldId;
								string message = "Вы " + ((winner > 0) ? $"выиграли. Ваш выигрыш: ${winMoney}" : "проиграли.");
								int spinSettlePlayerId = playerRef.Value;
								int spinSettleGeneration = playerRef.GetSessionData()?.SessionGeneration ?? 0;
								Timers.StartOnce(10000, () =>
								{
									if (Trigger.TryGetPlayerGeneration(spinSettlePlayerId, spinSettleGeneration, out ExtPlayer player2) && player2.IsCharacterData() && PlayerData.ContainsKey(GetPlayerUuid(player2)))
									{
										long claimedStake;
										Guid settleHold;
										long settleSeq;
										lock (sData)
										{
											claimedStake = sData.Cash;
											settleHold = sData.HoldId;
											settleSeq = sData.SpinSeq;
											sData.Cash = 0L;
											sData.HoldId = Guid.Empty;
											sData.Spins = new List<int>();
										}
										ClientEvents.client_spin_CLEAR_SPIN(player2);
										NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 4);
										DurableWorkRegistry.Enqueue($"spin:settle:{uuidRef}:s{settleSeq}:b{claimedStake}:w{winMoney}", async (CancellationToken cancellationToken) =>
										{
											if (settleHold == Guid.Empty)
											{
												Log.Write($"Spin settle missing hold uuid={uuidRef} stake={claimedStake}", nLog.Type.Error);
												return winner <= 0 || claimedStake <= 0;
											}
											if (!(await BetEscrow.BurnAsync(settleHold).ConfigureAwait(continueOnCapturedContext: false)))
											{
												return false;
											}
											if (winner > 0 && claimedStake > 0)
											{
												if (!(await EconomyGrants.CreditCharacterAsync($"spin:win:{uuidRef}:s{settleSeq}:b{claimedStake}:w{winMoney}", "spin", "win", uuidRef, winMoney, "spin_win").ConfigureAwait(continueOnCapturedContext: false)))
												{
													return false;
												}
												GameLog.CasinoSpinsLog(winMoney);
												GameLog.Money("system", $"player({uuidRef})", winMoney, "SpinWin");
											}
											await Trigger.RunOnMainThreadAsync(() =>
											{
												ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuidRef);
												if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
												{
													Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, message, 3000);
													if (winner > 0 && claimedStake > 0 && PlayerData.ContainsKey(uuidRef))
													{
														bool flag2 = playerByUUID.GetCharacterData()?.Gender ?? true;
														Trigger.PlayAnimation(playerByUUID, flag2 ? "anim_casino_a@amb@casino@games@slots@male" : "anim_casino_a@amb@casino@games@slots@female", "win_spinning_wheel", 49);
														int winAnimPlayerId = playerByUUID.Value;
														int winAnimGeneration = playerByUUID.GetSessionData()?.SessionGeneration ?? 0;
														Timers.StartOnce(4000, () =>
														{
															if (Trigger.TryGetPlayerGeneration(winAnimPlayerId, winAnimGeneration, out ExtPlayer player3))
															{
																Trigger.StopAnimation(player3);
																Trigger.PlayAnimation(player3, "anim_casino_b@amb@casino@games@shared@player@", "idle_a", 3);
															}
														}, isnapitask: true, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 410);
													}
												}
											}, cancellationToken, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 398).ConfigureAwait(continueOnCapturedContext: false);
											return true;
										}, CasinoOwnerOpts(uuidRef));
									}
								}, isnapitask: true, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 358);
							}
						}
						finally
						{
							CasinoUi.UnlockSpin(playerRef);
						}
					}, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 264).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"spin hold: {arg}");
					if (holdId != Guid.Empty)
					{
						try
						{
							await BetEscrow.ReleaseAsync(holdId, playerRef).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch
						{
						}
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						CasinoUi.UnlockSpin(playerRef);
					}, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 437).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "spin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 247) != TaskQueueAdmitResult.Accepted)
			{
				DictionaryExtensions.TryRemove(LastBetTime, uuidRef, out var _);
				CasinoUi.UnlockSpin(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			CasinoUi.UnlockSpin(player);
			Log.Write("spin Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.spin.OCCUPY_SLOT")]
	private void occupy_slot(ExtPlayer player, int id, float PosX, float PosY, float PosZ, float Rotation)
	{
		if (!InboundArgs.server_spin_OCCUPY_SLOTArgs.TryParse(new object[5] { id, PosX, PosY, PosZ, Rotation }, out var dto, out var _))
		{
			return;
		}
		id = dto.A0;
		PosX = dto.A1;
		PosY = dto.A2;
		PosZ = dto.A3;
		Rotation = dto.A4;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int playerUuid = GetPlayerUuid(player);
			if (!player.IsCharacterData() || playerUuid <= 0 || PlayerData.ContainsKey(playerUuid))
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("spin"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (SpinsState[id])
			{
				ClientEvents.client_spin_OCCUPY_SLOT(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlaceOwned), 3000);
				return;
			}
			PlayerData.TryAdd(playerUuid, new SpinPlayerData(id));
			sessionData.IsCasinoGame = "Spin";
			Trigger.StopAnimation(player);
			SpinsState[id] = true;
			TeleportDetectMonitor.SetEntityPositionWithReset(player, new Vector3(PosX, PosY, PosZ));
			player.Rotation = new Vector3(0f, 0f, Rotation);
			ClientEvents.setClientRotationInRange(new Vector3(PosX, PosY, PosZ), 250f, player.Value, Rotation);
			Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", "sit_enter_left_side", 3);
			ClientEvents.client_spin_OCCUPY_SLOT(player, id);
			int occupyTimerPlayerId = player.Value;
			int occupyTimerGeneration = sessionData.SessionGeneration;
			Timers.StartOnce(4000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(occupyTimerPlayerId, occupyTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && PlayerData.ContainsKey(GetPlayerUuid(player2)))
				{
					Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_a", 3);
					ClientEvents.freeze(player2, true);
				}
			}, isnapitask: true, "occupy_slot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 513);
		}
		catch (Exception ex)
		{
			Log.Write("occupy_slot Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.spin.LEAVE_SLOT")]
	private void leave_slot(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !PlayerData.TryGetValue(GetPlayerUuid(player), out SpinPlayerData sData))
			{
				return;
			}
			Disconnect(player, DisconnectionType.Timeout);
			Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", "sit_exit_left", 39);
			ClientEvents.freeze(player, false);
			int leaveTimerPlayerId = player.Value;
			int leaveTimerGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			Timers.StartOnce(2500, () =>
			{
				if (Trigger.TryGetPlayerGeneration(leaveTimerPlayerId, leaveTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData())
				{
					ClientEvents.client_spin_LEAVE_SLOT(player2, sData.SelectSpin);
					Trigger.StopAnimation(player2);
				}
			}, isnapitask: true, "leave_slot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Spin\\Spin.cs", 548);
		}
		catch (Exception ex)
		{
			Log.Write("leave_slot Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (player.IsCharacterData() && PlayerData.ContainsKey(GetPlayerUuid(player)))
			{
				Disconnect(player, DisconnectionType.Timeout);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void Disconnect(ExtPlayer player, DisconnectionType type)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !PlayerData.TryGetValue(characterData.UUID, out SpinPlayerData value))
			{
				return;
			}
			long refundStake;
			Guid refundHold;
			DateTime time;
			lock (value)
			{
				refundStake = value.Cash;
				refundHold = value.HoldId;
				time = value.Time;
				value.Cash = 0L;
				value.HoldId = Guid.Empty;
			}
			if (refundStake > 0 && time >= DateTime.Now && refundHold != Guid.Empty)
			{
				int uuid = characterData.UUID;
				DurableWorkRegistry.Enqueue($"spin:refund:{refundHold:N}", async (CancellationToken ct) =>
				{
					bool flag = await BetEscrow.ReleaseAsync(refundHold).ConfigureAwait(continueOnCapturedContext: false);
					if (flag)
					{
						GameLog.CasinoSpinsLog(refundStake);
						GameLog.Money("system", $"player({uuid})", refundStake, "SpinBetReturn");
					}
					return flag;
				}, CasinoOwnerOpts(uuid));
			}
			SpinsState[value.SelectSpin] = false;
			ClearForUuid(characterData.UUID);
			sessionData.IsCasinoGame = null;
		}
		catch (Exception ex)
		{
			Log.Write("Disconnect Exception: " + ex.ToString());
		}
	}
}
