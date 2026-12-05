using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Players;

public static class DrugAddictionService
{
	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("Players.DrugAddiction");

	public const int AddictionThreshold = 10;

	public const int WithdrawalDurationSec = 20;

	private const int MinAttackDelaySec = 1800;

	private const int MaxAttackDelaySec = 7200;

	public const long CurePrice = 100000000L;

	private static readonly (string dict, string name, int flag)[] WithdrawalAnims = new (string, string, int)[4]
	{
		("amb@lo_res_idles@", "world_human_bum_slumped_left_lo_res_base", 1),
		("amb@code_human_cower@male@react_cowering", "base_front", 1),
		("anim@heists@ornate_bank@hostages@cashier_b@", "flinch_loop_underfire", 1),
		("creatures@rottweiler@melee@", "victim_takedown_from_front", 1)
	};

	public static void OnCharacterSpawn(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.DrugAddictionActive)
			{
				ScheduleNextAttack(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnCharacterSpawn Exception: {arg}");
		}
	}

	public static void RegisterUse(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.DrugAddictionUses++;
				SaveAddiction(player);
				if (!characterData.DrugAddictionActive && characterData.DrugAddictionUses >= 10)
				{
					characterData.DrugAddictionActive = true;
					SaveAddiction(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "У вас развилась наркотическая зависимость. Обратитесь в EMS к Эммануэлю.", 7000);
					ScheduleNextAttack(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RegisterUse Exception: {arg}");
		}
	}

	public static void ScheduleNextAttack(ExtPlayer player, int? delaySecOverride = null)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			SessionData sessionData = player.GetSessionData();
			if (characterData == null || sessionData == null || !characterData.DrugAddictionActive)
			{
				return;
			}
			if (sessionData.TimersData.DrugAddictionAttackTimer != null)
			{
				Timers.Stop(sessionData.TimersData.DrugAddictionAttackTimer);
				sessionData.TimersData.DrugAddictionAttackTimer = null;
			}
			int num = delaySecOverride ?? ThreadSafeRandom.Next(1800, 7201);
			sessionData.TimersData.DrugAddictionAttackTimer = Timers.Start(num * 1000, () =>
			{
				try
				{
					if (player.IsCharacterData())
					{
						CharacterData characterData2 = player.GetCharacterData();
						SessionData sessionData2 = player.GetSessionData();
						if (characterData2 != null && sessionData2 != null && characterData2.DrugAddictionActive)
						{
							if (sessionData2.DrugWithdrawalData.Active || sessionData2.DeathData.InDeath || sessionData2.CuffedData.Cuffed || characterData2.DemorganTime >= 1 || Main.IHaveDemorgan(player))
							{
								ScheduleNextAttack(player);
							}
							else
							{
								StartWithdrawal(player);
							}
						}
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"DrugAddictionAttackTimer Exception: {arg2}");
				}
			}, isnapitask: true, "ScheduleNextAttack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 100);
		}
		catch (Exception arg)
		{
			Log.Write($"ScheduleNextAttack Exception: {arg}");
		}
	}

	public static void StartWithdrawal(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
			{
				StartWithdrawalCore(player2);
			}
		}, "StartWithdrawal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 140);
	}

	private static void StartWithdrawalCore(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && !sessionData.DrugWithdrawalData.Active)
			{
				(string, string, int) tuple = WithdrawalAnims[ThreadSafeRandom.Next(WithdrawalAnims.Length)];
				sessionData.DrugWithdrawalData.Active = true;
				sessionData.DrugWithdrawalData.EndTime = DateTime.Now.AddSeconds(20.0);
				sessionData.AntiAnimDown = true;
				if (!player.IsInVehicle)
				{
					Trigger.PlayAnimation(player, tuple.Item1, tuple.Item2, tuple.Item3);
				}
				ClientEvents.client_drugWithdrawal_set(player, true);
				ClientEvents.client_addEffect_hud(player, "withdrawal", 20);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Наркотическая ломка! Вы не можете контролировать себя.", 5000);
				if (sessionData.TimersData.DrugWithdrawalTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DrugWithdrawalTimer);
				}
				sessionData.TimersData.DrugWithdrawalTimer = Timers.Start(20000, () =>
				{
					EndWithdrawal(player);
				}, isnapitask: true, "StartWithdrawalCore", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 171);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"StartWithdrawal Exception: {arg}");
		}
	}

	public static void EndWithdrawal(ExtPlayer player, bool scheduleNextAttack = true)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
			{
				EndWithdrawalCore(player2, scheduleNextAttack);
			}
		}, "EndWithdrawal", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 189);
	}

	private static void EndWithdrawalCore(ExtPlayer player, bool scheduleNextAttack = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || (!sessionData.DrugWithdrawalData.Active && sessionData.TimersData.DrugWithdrawalTimer == null && !sessionData.AntiAnimDown))
			{
				return;
			}
			if (sessionData.TimersData.DrugWithdrawalTimer != null)
			{
				Timers.Stop(sessionData.TimersData.DrugWithdrawalTimer);
				sessionData.TimersData.DrugWithdrawalTimer = null;
			}
			sessionData.DrugWithdrawalData.Active = false;
			sessionData.DrugWithdrawalData.EndTime = DateTime.MinValue;
			sessionData.AntiAnimDown = false;
			if (player.IsCharacterData() && !player.IsInVehicle)
			{
				Trigger.StopAnimation(player);
			}
			ClientEvents.client_drugWithdrawal_set(player, false);
			ClientEvents.client_removeEffect_Hud(player, "withdrawal");
			if (scheduleNextAttack)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.DrugAddictionActive)
				{
					ScheduleNextAttack(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"EndWithdrawal Exception: {arg}");
		}
	}

	public static void OnPlayerDeath(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				OnPlayerDeath(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnPlayerDeath", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 242) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.DrugWithdrawalData.Active)
				{
					EndWithdrawal(player, scheduleNextAttack: false);
				}
				ClearSubstanceEffectsOnDeath(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnPlayerDeath Exception: {arg}");
		}
	}

	public static void ClearSubstanceEffectsOnDeath(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				ClearSubstanceEffectsOnDeath(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClearSubstanceEffectsOnDeath", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 273) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.DamageResistBuff.Percent > 0 || sessionData.DamageResistBuff.TimeLeft > 0)
			{
				sessionData.DamageResistBuff.Percent = 0;
				sessionData.DamageResistBuff.TimeLeft = 0;
				if (sessionData.TimersData.DamageResistTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DamageResistTimer);
					sessionData.TimersData.DamageResistTimer = null;
				}
				DamageResistHelper.ClearClient(player);
			}
			if (sessionData.CocaineEffectData.Count > 0)
			{
				sessionData.CocaineEffectData.Count = 0;
				if (sessionData.TimersData.CocaineTimer != null)
				{
					Timers.Stop(sessionData.TimersData.CocaineTimer);
					sessionData.TimersData.CocaineTimer = null;
				}
				ClientEvents.client_removeEffect_Hud(player, "cocaine");
			}
			ClientEvents.client_removeEffect_Hud(player, "withdrawal");
		}
		catch (Exception arg)
		{
			Log.Write($"ClearSubstanceEffectsOnDeath Exception: {arg}");
		}
	}

	private static async Task<bool> TryChargeCashThenBank(ExtPlayer player, long amount, Action onSuccess)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		long balance = Bank.GetBalance(characterData.Bank);
		if (characterData.Money + balance < amount)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Недостаточно средств. Нужно {amount:N0}$, у вас {characterData.Money + balance:N0}$.", 5000);
			return false;
		}
		long fromCash = Math.Min(characterData.Money, amount);
		long fromBank = amount - fromCash;
		string cashOp = null;
		if (fromCash > 0)
		{
			cashOp = EconomyOperationKeys.ForAttempt("drug", "cure", characterData.UUID, $"amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, cashOp, "drug", "cure", fromCash, "drugCure").ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
		}
		if (fromBank > 0)
		{
			int bank = characterData.Bank;
			int uuid = characterData.UUID;
			if (!(await BankTransferStore.TryDebitAsync(bank, fromBank, player).ConfigureAwait(continueOnCapturedContext: false)))
			{
				if (fromCash > 0 && cashOp != null)
				{
					EconomyMoneyDebit.EnqueueRefund(cashOp, "drug", uuid, fromCash, "drugCureRefund");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось списать средства с банковского счёта.", 3000);
				}, "TryChargeCashThenBank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 356).ConfigureAwait(continueOnCapturedContext: false);
				return false;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				onSuccess();
			}, "TryChargeCashThenBank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 363).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			onSuccess();
		}, "TryChargeCashThenBank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 367).ConfigureAwait(continueOnCapturedContext: false);
		return true;
	}

	public static async Task Cure(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Cure(live).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Cure", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 375) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!characterData.DrugAddictionActive)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет наркотической зависимости.", 3000);
				return;
			}
			await TryChargeCashThenBank(player, 100000000L, () =>
			{
				StopAll(player);
				characterData.DrugAddictionUses = 0;
				characterData.DrugAddictionActive = false;
				SaveAddiction(player);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Наркотическая зависимость успешно снята.", 5000);
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"Cure Exception: {arg}");
		}
	}

	public static void StopAll(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.TimersData.DrugAddictionAttackTimer != null)
				{
					Timers.Stop(sessionData.TimersData.DrugAddictionAttackTimer);
					sessionData.TimersData.DrugAddictionAttackTimer = null;
				}
				if (sessionData.DrugWithdrawalData.Active)
				{
					EndWithdrawal(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"StopAll Exception: {arg}");
		}
	}

	public static void ScheduleAttackInSeconds(ExtPlayer player, int seconds)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!characterData.DrugAddictionActive)
		{
			characterData.DrugAddictionActive = true;
			if (characterData.DrugAddictionUses < 10)
			{
				characterData.DrugAddictionUses = 10;
			}
			SaveAddiction(player);
		}
		ScheduleNextAttack(player, seconds);
	}

	public static void AdminSetUses(ExtPlayer admin, ExtPlayer target, int uses)
	{
		CharacterData characterData = target.GetCharacterData();
		if (characterData != null)
		{
			characterData.DrugAddictionUses = uses;
			bool drugAddictionActive = characterData.DrugAddictionActive;
			characterData.DrugAddictionActive = uses >= 10;
			if (characterData.DrugAddictionActive && !drugAddictionActive)
			{
				ScheduleNextAttack(target);
			}
			else if (!characterData.DrugAddictionActive)
			{
				StopAll(target);
			}
			SaveAddiction(target);
			GameLog.Admin(admin.GetCharacterData()?.UUID, "drugaddiction", characterData.UUID);
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, $"{target.Name}: uses={uses}, active={characterData.DrugAddictionActive}", 3000);
		}
	}

	public static void AdminCure(ExtPlayer admin, ExtPlayer target)
	{
		CharacterData characterData = target.GetCharacterData();
		if (characterData != null)
		{
			if (!characterData.DrugAddictionActive && characterData.DrugAddictionUses <= 0)
			{
				Notify.Send(admin, NotifyType.Error, NotifyPosition.BottomCenter, "У игрока нет наркотической зависимости.", 3000);
				return;
			}
			StopAll(target);
			characterData.DrugAddictionUses = 0;
			characterData.DrugAddictionActive = false;
			SaveAddiction(target);
			GameLog.Admin(admin.GetCharacterData()?.UUID, "drugcure", characterData.UUID);
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, "Зависимость снята у " + target.Name + ".", 3000);
			Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Наркотическая зависимость снята администратором.", 5000);
		}
	}

	public static void SaveAddiction(ExtPlayer player)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Characters.Where((Characters v) => v.Uuid == characterData.UUID).Set((Characters v) => v.DrugAddictionUses, characterData.DrugAddictionUses).Set((Characters v) => v.DrugAddictionActive, characterData.DrugAddictionActive ? ((sbyte)1) : ((sbyte)0))
						.UpdateAsync();
				}
			}
			catch (Exception arg)
			{
				Log.Write($"SaveAddiction Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAddiction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\DrugAddictionService.cs", 503) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("DrugAddictionService admit rejected");
		}
	}
}
