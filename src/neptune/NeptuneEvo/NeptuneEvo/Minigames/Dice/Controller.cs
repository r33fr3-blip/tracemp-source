using System;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Minigames.Dice.Enums;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Minigames.Dice;

public class Controller
{
	public static void CancelHeldForWipe(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID == null)
		{
			return;
		}
		SessionData sessionData = playerByUUID.GetSessionData();
		if (sessionData?.DiceData == null)
		{
			return;
		}
		Guid holdId = sessionData.DiceData.HoldId;
		ExtPlayer target = sessionData.DiceData.Target;
		sessionData.DiceData = new DiceData();
		if (target != null)
		{
			ExtPlayer targetRef = target;
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(target))
				{
					SessionData sessionData2 = target.GetSessionData();
					if (sessionData2 != null)
					{
						Guid holdId2 = sessionData2.DiceData.HoldId;
						sessionData2.DiceData = new DiceData();
						if (holdId2 != Guid.Empty)
						{
							Guid th = holdId2;
							if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
							{
								try
								{
									await BetEscrow.ReleaseAsync(th, targetRef).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
							}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelHeldForWipe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 60) != TaskQueueAdmitResult.Accepted)
							{
								Main.Log.Write("Controller admit rejected");
							}
						}
					}
				}
			}, "CancelHeldForWipe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 47);
		}
		if (holdId != Guid.Empty)
		{
			ExtPlayer playerRef = playerByUUID;
			Guid h = holdId;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await BetEscrow.ReleaseAsync(h, playerRef).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelHeldForWipe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 76) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Controller admit rejected");
			}
		}
	}

	public static void SendRequest(ExtPlayer player, ExtPlayer target, long bet)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.ArrestTime > 0 || characterData.DemorganTime > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя играть в кости, находясь в КПЗ/деморгане.", 3000);
			}
			else
			{
				if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
				{
					return;
				}
				if (bet < GameConfig_Dice.MinBet || bet > GameConfig_Dice.MaxBet)
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Значение не может быть меньше {GameConfig_Dice.MinBet}$ и больше {GameConfig_Dice.MaxBet}", 3000);
					return;
				}
				if ((object)target == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден!", 3000);
					return;
				}
				SessionData sessionData = target.GetSessionData();
				if (sessionData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден!", 3000);
					return;
				}
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден!", 3000);
					return;
				}
				if (characterData2.ArrestTime > 0 || characterData2.DemorganTime > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не может играть в кости, так как находится в КПЗ/деморгане.", 3000);
					return;
				}
				if (NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
					return;
				}
				if (sessionData.DiceData.Target != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игроку уже предложили игру в кости!", 3000);
					return;
				}
				if (PlayerOfferGate.IsBusy(sessionData))
				{
					PlayerOfferGate.NotifyOfferBusy(player);
					return;
				}
				sessionData.DiceData = new DiceData
				{
					Target = player,
					Money = bet
				};
				if (!Trigger.OpenConfirmDialog(target, "ETERNAL_DICE", $"{GetName(target, player)} предложил сыграть в кости на ${bet}"))
				{
					sessionData.DiceData = new DiceData();
					PlayerOfferGate.NotifyOfferBusy(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы предложили {GetName(player, target)} сыграть в кости на {bet}$", 3000);
				}
			}
		}
		catch (Exception value)
		{
			Console.WriteLine(value);
		}
	}

	public static void Accept(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			ExtPlayer p = player;
			Trigger.SetMainTask(() =>
			{
				Accept(p);
			}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 178);
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			DiceData diceData = sessionData.DiceData;
			if (diceData == null)
			{
				return;
			}
			ExtPlayer target = diceData.Target;
			if (target == null)
			{
				return;
			}
			bool flag = CheckToStart(diceData, player, target);
			bool flag2 = CheckToStart(diceData, target, player);
			if (!flag || !flag2)
			{
				Cancel(player, cancel: false);
				return;
			}
			long bet = diceData.Money;
			ExtPlayer playerRef = player;
			ExtPlayer targetRef = target;
			SessionData playerSessionRef = sessionData;
			SessionData targetSessionRef = target.GetSessionData();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				Guid playerHold = Guid.Empty;
				Guid targetHold = Guid.Empty;
				bool consumed = false;
				try
				{
					_ = 7;
					try
					{
						var (flag3, guid) = await BetEscrow.TryHoldAsync(playerRef, bet).ConfigureAwait(continueOnCapturedContext: false);
						playerHold = guid;
						if (!flag3)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, "Игра отменена", 3000);
								Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, "Игра отменена", 3000);
								playerSessionRef.DiceData = new DiceData();
								if (targetSessionRef != null)
								{
									targetSessionRef.DiceData = new DiceData();
								}
							}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 218).ConfigureAwait(continueOnCapturedContext: false);
							return;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							playerSessionRef.DiceData.HoldId = playerHold;
							playerSessionRef.DiceData.Target = targetRef;
							playerSessionRef.DiceData.Money = bet;
							if (targetSessionRef != null)
							{
								targetSessionRef.DiceData.HoldId = Guid.Empty;
								targetSessionRef.DiceData.Target = playerRef;
								targetSessionRef.DiceData.Money = bet;
							}
						}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 229).ConfigureAwait(continueOnCapturedContext: false);
						var (flag4, guid2) = await BetEscrow.TryHoldAsync(targetRef, bet).ConfigureAwait(continueOnCapturedContext: false);
						targetHold = guid2;
						if (!flag4)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, "Игра отменена", 3000);
								Notify.Send(targetRef, NotifyType.Error, NotifyPosition.BottomCenter, "Игра отменена", 3000);
							}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 247).ConfigureAwait(continueOnCapturedContext: false);
							return;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (targetSessionRef != null)
							{
								targetSessionRef.DiceData.HoldId = targetHold;
							}
						}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 255).ConfigureAwait(continueOnCapturedContext: false);
						int playerDice = 0;
						int targetDice = 0;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							playerDice = GenerateNumber();
							targetDice = GenerateNumber();
							PlayAnimation(playerRef, playerDice);
							PlayAnimation(targetRef, targetDice);
							NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 196);
							NeptuneEvo.BattlePass.Repository.UpdateReward(targetRef, 196);
						}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 263).ConfigureAwait(continueOnCapturedContext: false);
						await SettleDiceAsync(playerRef, targetRef, playerDice, targetDice, bet, playerHold, targetHold).ConfigureAwait(continueOnCapturedContext: false);
						consumed = true;
						playerHold = Guid.Empty;
						targetHold = Guid.Empty;
					}
					catch (Exception value2)
					{
						Console.WriteLine(value2);
					}
				}
				finally
				{
					if (!consumed)
					{
						if (playerHold != Guid.Empty)
						{
							try
							{
								await BetEscrow.ReleaseAsync(playerHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
						}
						if (targetHold != Guid.Empty)
						{
							try
							{
								await BetEscrow.ReleaseAsync(targetHold, targetRef).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch
							{
							}
						}
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						playerSessionRef.DiceData = new DiceData();
						if (targetSessionRef != null)
						{
							targetSessionRef.DiceData = new DiceData();
						}
					}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 299).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 206) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Controller admit rejected");
			}
		}
		catch (Exception value)
		{
			Console.WriteLine(value);
		}
	}

	public static void Cancel(ExtPlayer player, bool cancel = true)
	{
		if (!Trigger.IsOnMainThread)
		{
			ExtPlayer p = player;
			bool c = cancel;
			Trigger.SetMainTask(() =>
			{
				Cancel(p, c);
			}, "Cancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 323);
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			ExtPlayer target = sessionData.DiceData.Target;
			Guid playerHold = sessionData.DiceData.HoldId;
			Guid targetHold = Guid.Empty;
			ExtPlayer targetRef = target;
			if (target != null)
			{
				SessionData sessionData2 = target.GetSessionData();
				if (sessionData2 != null)
				{
					targetHold = sessionData2.DiceData.HoldId;
				}
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, cancel ? (GetName(target, player) + " отказался от игры!") : "Игра отменена", 3000);
				if (sessionData2 != null)
				{
					sessionData2.DiceData = new DiceData();
				}
			}
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, cancel ? "Вы отказались от игры" : "Игра отменена", 3000);
			sessionData.DiceData = new DiceData();
			if ((playerHold != Guid.Empty || targetHold != Guid.Empty) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					if (playerHold != Guid.Empty)
					{
						await BetEscrow.ReleaseAsync(playerHold, player).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (targetHold != Guid.Empty)
					{
						await BetEscrow.ReleaseAsync(targetHold, targetRef).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Cancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 350) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("Controller admit rejected");
			}
		}
		catch (Exception value)
		{
			Console.WriteLine(value);
		}
	}

	private static async Task SettleDiceAsync(ExtPlayer player, ExtPlayer target, int playerDice, int targetDice, long bet, Guid playerHold, Guid targetHold)
	{
		if ((object)player == null || (object)target == null || bet <= 0)
		{
			if (playerHold != Guid.Empty)
			{
				await BetEscrow.ReleaseAsync(playerHold, player).ConfigureAwait(continueOnCapturedContext: false);
			}
			if (targetHold != Guid.Empty)
			{
				await BetEscrow.ReleaseAsync(targetHold, target).ConfigureAwait(continueOnCapturedContext: false);
			}
			return;
		}
		if (playerDice == targetDice)
		{
			bool releaseA = await BetEscrow.ReleaseAsync(playerHold, player).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = await BetEscrow.ReleaseAsync(targetHold, target).ConfigureAwait(continueOnCapturedContext: false);
			if (!releaseA || !flag)
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчёта ставки. Попробуйте позже.", 3000);
					Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчёта ставки. Попробуйте позже.", 3000);
				}, "SettleDiceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 402).ConfigureAwait(continueOnCapturedContext: false);
			}
			else
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					NotifyResult(player, playerDice, targetDice, GameResultType.Draw);
					NotifyResult(target, targetDice, playerDice, GameResultType.Draw);
				}, "SettleDiceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 409).ConfigureAwait(continueOnCapturedContext: false);
			}
			return;
		}
		bool playerWins = playerDice > targetDice;
		ExtPlayer winner = (playerWins ? player : target);
		if (!playerWins)
		{
			_ = player;
		}
		else
		{
			_ = target;
		}
		Guid holdId = (playerWins ? playerHold : targetHold);
		Guid loserHold = (playerWins ? targetHold : playerHold);
		bool releaseOk = await BetEscrow.ReleaseAsync(holdId, winner).ConfigureAwait(continueOnCapturedContext: false);
		bool flag2 = await BetEscrow.SettleToWinnerAsync(loserHold, winner, bet, 10L).ConfigureAwait(continueOnCapturedContext: false);
		if (!releaseOk || !flag2)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчёта ставки. Попробуйте позже.", 3000);
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка расчёта ставки. Попробуйте позже.", 3000);
			}, "SettleDiceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 427).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		long commission = (long)((double)bet * 0.1);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			NotifyResult(player, playerDice, targetDice, (!playerWins) ? GameResultType.Lose : GameResultType.Win);
			NotifyResult(target, targetDice, playerDice, playerWins ? GameResultType.Lose : GameResultType.Win);
			Notify.Send(winner, NotifyType.Info, NotifyPosition.BottomCenter, $"Комиссия составила {commission}$", 3000);
			if (bet >= 100000000)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(winner, 197);
			}
		}, "SettleDiceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 436).ConfigureAwait(continueOnCapturedContext: false);
		void NotifyResult(ExtPlayer who, int own, int other, GameResultType result)
		{
			string text = result switch
			{
				GameResultType.Lose => "Вы проиграли", 
				GameResultType.Draw => "Ничья", 
				_ => "Вы победили", 
			};
			Notify.Send(who, result switch
			{
				GameResultType.Lose => NotifyType.Error, 
				GameResultType.Draw => NotifyType.Info, 
				_ => NotifyType.Success, 
			}, NotifyPosition.BottomCenter, $"{GetName(who, who)} выпало {own}, {GetName(who, (who == player) ? target : player)} выпало {other}. {text}!", 3000);
		}
	}

	private static string GetName(ExtPlayer player, ExtPlayer target)
	{
		if ((object)target == null)
		{
			return "Игроку";
		}
		string name = target.GetName();
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || !characterData.Friends.TryGetValue(name, out var value) || !value)
		{
			return $"#{target.GetUUID()}";
		}
		return name.Replace("_", " ");
	}

	private static bool CheckToStart(DiceData diceData, ExtPlayer player, ExtPlayer target)
	{
		if ((object)player == null)
		{
			return false;
		}
		if ((object)diceData.Target == null || (object)target == null)
		{
			return false;
		}
		if (!Trigger.IsOnMainThread)
		{
			return false;
		}
		if (!Main.SafeEntityExists(player) || !Main.SafeEntityExists(target))
		{
			return false;
		}
		if (target.Position.DistanceTo(player.Position) > 10f)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (characterData.ArrestTime > 0 || characterData.DemorganTime > 0)
		{
			return false;
		}
		if (characterData.Money < diceData.Money)
		{
			return false;
		}
		return true;
	}

	private static void PlayAnimation(ExtPlayer player, int cubeNumber)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.TimersData.DiceAnimation != null)
		{
			nTimer nTimer2 = Timers.Get(sessionData.TimersData.DiceAnimation);
			if (nTimer2 != null && nTimer2.action != null)
			{
				nTimer2.action();
			}
			Timers.Stop(sessionData.TimersData.DiceAnimation);
		}
		Trigger.PlayAnimation(player, "majestic_animations_custom", "dice_big", 49);
		Attachments.AddAttachment(player, NAPI.Util.GetHashKey($"dice_cube_{cubeNumber}"));
		sessionData.TimersData.DiceAnimation = Timers.StartOnce(5000, () =>
		{
			if ((object)player != null)
			{
				Trigger.StopAnimation(player);
				Attachments.RemoveAttachment(player, NAPI.Util.GetHashKey($"dice_cube_{cubeNumber}"));
			}
		}, isnapitask: true, "PlayAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Minigames\\Dice\\Controller.cs", 505);
	}

	private static int GenerateNumber()
	{
		return ThreadSafeRandom.Next(1, 7);
	}
}
