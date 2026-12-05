using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.EternalFactions.CriminalRecord;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.EternalFactions.Arrest;

public class Controller : Script
{
	private sealed class PledgePurchase
	{
		internal readonly StorefrontPurchases.Buyer Buyer;

		internal readonly ArrestPledgeRequest Request;

		internal readonly IDisposable Reservation;

		internal readonly long Generation;

		internal readonly int PlayerId;

		internal int SqlStarted;

		internal int SqlFinished;

		internal int Ready;

		internal int Committed;

		internal int ProjectionRegistered;

		internal int Terminal;

		internal string? Failure;

		internal PledgePurchase(StorefrontPurchases.Buyer buyer, ArrestPledgeRequest request, IDisposable reservation)
		{
			Buyer = buyer;
			Request = request;
			Reservation = reservation;
			Generation = PlayerSaveCoordinator.Begin(request.Uuid);
			PlayerId = buyer.Player.Value;
		}

		internal bool IsCurrent()
		{
			if (Trigger.TryResolvePlayer(PlayerId, Buyer.Generation, requireGeneration: true, out ExtPlayer player) && (object)player == Buyer.Player && Buyer.IsCurrent())
			{
				return Buyer.Character.UUID == Request.Uuid;
			}
			return false;
		}
	}

	private static readonly nLog Log = new nLog("Arrest.Controller");

	private static readonly Regex SafeStringRegex = new Regex("[^а-яА-Яa-zA-Z0-9\\s\\.\\,\\-\\!\\?\\(\\)]", RegexOptions.Compiled);

	private const int MaxReasonLength = 100;

	private const int MaxNameLength = 40;

	private static readonly ArrestPledgeStore PledgeStore = new ArrestPledgeStore(MySQL.GetMainConnectionString);

	private static readonly ConcurrentDictionary<string, PledgePurchase> PledgePurchases = new ConcurrentDictionary<string, PledgePurchase>();

	private static readonly KeyedRetryBuffer<PledgePurchase> PledgeRetries = new KeyedRetryBuffer<PledgePurchase>(1024, 2);

	private static readonly SemaphoreSlim PledgeSlots = new SemaphoreSlim(1024, 1024);

	private static int pledgeStarted;

	public static int PendingPledgeOperationCount => PledgePurchases.Count;

	public static void Open(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.Arrest) || target == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!sessionData.WorkData.OnDuty && Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			CharacterData characterData = target.GetCharacterData();
			if (sessionData2 == null || characterData == null)
			{
				return;
			}
			if (sessionData.InArrestArea == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть возле камеры", 3000);
				return;
			}
			if (characterData.ArrestTime != 0)
			{
				if (player.IsFractionAccess(RankToAccess.Rfp) && sessionData.WorkData.OnDuty)
				{
					FractionCommands.releasePlayerFromPrison(player, target);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже в тюрьме", 3000);
				}
				return;
			}
			if (characterData.WantedLVL == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в розыске", 3000);
				return;
			}
			if (!sessionData2.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
				return;
			}
			string safeTargetName = SanitizeString(target.GetName()?.Replace("_", " ") ?? string.Empty, 40);
			string safeUUID = target.GetUUID().ToString();
			int num = GameConfig_Arrest.TimeSettings[1] * characterData.WantedLVL.Level;
			int maxTime = ((num > 60) ? 60 : num);
			int targetUuid = characterData.UUID;
			string socialClubName = sessionData2.SocialClubName ?? string.Empty;
			string phone = ((characterData.Sim != -1) ? $"{characterData.Sim}" : "Нет");
			bool gender = characterData.Gender;
			int timeMin = GameConfig_Arrest.TimeSettings[0];
			int[] pledgeSettings = GameConfig_Arrest.PledgeSettings;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				int criminalRecordCount = 0;
				try
				{
					criminalRecordCount = await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.GetActiveCountAsync(targetUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.IsCharacterData())
					{
						ClientEvents.e_dev_arrestMenu_open(player, EventJson.Of(new EDevArrestMenuOpenA0Payload
						{
							TimeSettings = new int[2] { timeMin, maxTime },
							PledgeSettings = pledgeSettings,
							UserData = new EDevArrestMenuOpenUserDataPayload
							{
								Avatar = "https://a.rsg.sc/n/" + Uri.EscapeDataString(socialClubName),
								Name = safeTargetName,
								UUID = safeUUID,
								Phone = phone,
								Gender = gender,
								CriminalRecord = criminalRecordCount
							}
						}));
					}
				}, "Open", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.cs", 125).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Open", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.cs", 112) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("e-dev.arrestMenu.cancel")]
	public static void Cancel(ExtPlayer player, bool skipRelease = false)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.SelectData != null)
			{
				ExtPlayer selectedPlayer = sessionData.SelectData.SelectedPlayer;
				if (selectedPlayer != null)
				{
					CharacterData characterData = selectedPlayer.GetCharacterData();
					if (characterData != null && characterData.ArrestTime >= 1 && !skipRelease && player.IsFractionAccess(RankToAccess.Rfp) && sessionData.InArrestArea != -1 && sessionData.WorkData.OnDuty)
					{
						FractionCommands.releasePlayerFromPrison(player, selectedPlayer);
					}
				}
				sessionData.SelectData.SelectedPlayer = null;
			}
			ClientEvents.e_dev_arrestMenu_close(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("e-dev.arrestMenu.submit")]
	public static void Submit(ExtPlayer player, int time, bool canPledge, int pledge, string reason, bool leaveCriminalRecord = false)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			ExtPlayer target = sessionData.SelectData?.SelectedPlayer;
			if (target == null)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			CharacterData characterData = target.GetCharacterData();
			if (sessionData2 == null || characterData == null || !player.IsFractionAccess(RankToAccess.Arrest))
			{
				return;
			}
			if (player == target)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Невозможно применить на себе", 3000);
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2.5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Цель слишком далеко", 3000);
				return;
			}
			if (!sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Требуется начать рабочий день", 3000);
				return;
			}
			if (sessionData.InArrestArea == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны быть возле камеры", 3000);
				return;
			}
			int num = GameConfig_Arrest.TimeSettings[0];
			WantedLevel wantedLVL = characterData.WantedLVL;
			if (wantedLVL == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в розыске", 3000);
				return;
			}
			int num2 = GameConfig_Arrest.TimeSettings[1] * wantedLVL.Level;
			int num3 = ((num2 > 60) ? 60 : num2);
			if (time < num || time > num3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Некорректное время ({num}-{num3} мин)", 3000);
				return;
			}
			if (time > 60)
			{
				time = 60;
			}
			if (canPledge && (pledge < GameConfig_Arrest.PledgeSettings[0] || pledge > GameConfig_Arrest.PledgeSettings[1]))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный залог", 3000);
				return;
			}
			string text = SanitizeString(reason, 100);
			if (string.IsNullOrWhiteSpace(text))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная причина", 3000);
				return;
			}
			WantedLevel wantedLVL2 = characterData.WantedLVL;
			if (wantedLVL2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не в розыске", 3000);
			}
			else
			{
				if (Admin.RejectPendingPunishment(player, characterData.UUID))
				{
					return;
				}
				if (sessionData2.Following != null)
				{
					FractionCommands.unFollow(sessionData2.Following, target);
				}
				FractionCommands.unCuffPlayer(target);
				sessionData2.CuffedData.CuffedByCop = false;
				sessionData2.CuffedData.CuffedByMafia = false;
				AdminVanish.ForceExitIfVanish(target);
				wantedLVL2.Reason = text;
				characterData.ArrestTime = NeptuneEvo.Premium.Repository.ApplyPunishmentReduction(target, time * 60);
				if (characterData.ArrestTime > 3600)
				{
					characterData.ArrestTime = 3600;
				}
				characterData.ArrestType = (sbyte)sessionData.InArrestArea;
				string text2 = SanitizeString(player.Name ?? "", 40);
				string text3 = SanitizeString(target.Name ?? "", 40);
				string text4 = ((characterData.ArrestType == 1) ? "(Sheriff Department | Сэнди-Шорс)" : "(Police Department)");
				Commands.RPChat("sme", player, " поместил {name} в КПЗ - " + text4, target);
				string message = $"!{{#1e90ff}}[F] {text2} #{player.GetUUID()} " + "Посадил в КПЗ " + text3 + " (" + text + ") - " + text4;
				int[] array = new int[4] { 7, 9, 18, 6 };
				for (int i = 0; i < array.Length; i++)
				{
					Manager.sendFractionMessage(array[i], message, inChat: true);
				}
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Arrest, $"Посадил в КПЗ {text3} ({characterData.UUID}) - {text4}");
				target.Eval("mp.game.audio.playSoundFrontend(-1, \"Mission_Pass_Notify\", \"DLC_HEISTS_GENERAL_FRONTEND_SOUNDS\", true);");
				int num4 = Math.Max(1, characterData.ArrestTime / 60);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы посадили игрока #{characterData.UUID} на {num4} минут", 3000);
				Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Игрок #{player.GetUUID()} посадил Вас на {num4} минут", 3000);
				characterData.ArrestInfo = new ArrestInfo
				{
					By = text2,
					Reason = text
				};
				ClientEvents.start_PrisonBar_client(target, text2, text, characterData.ArrestTime);
				NeptuneEvo.Core.GameLog.Arrest(player.GetUUID(), characterData.UUID, text, wantedLVL2.Level, text2, text3);
				NeptuneEvo.Core.GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), characterData.UUID, text2, text3, "arrest(" + text + ")");
				FractionCommands.arrestPlayer(target);
				if (target.HasSharedData("AttachToEnvironment"))
				{
					try
					{
						if (Main.GetSharedData(target, "AttachToEnvironment", defaultValue: false))
						{
							target.ResetSharedData("AttachToEnvironment");
							ClientEvents.freeze(target, false);
						}
					}
					catch
					{
						target.ResetSharedData("AttachToEnvironment");
						ClientEvents.freeze(target, false);
					}
				}
				if (canPledge && Trigger.OpenConfirmDialog(target, "ETERNAL::ARRESTMENU:PLEDGE", $"Вам доступен выход под залог. Сумма залога ${pledge}. Желаете оплатить выход под залог?"))
				{
					sessionData2.Pledge = pledge;
				}
				if (leaveCriminalRecord)
				{
					int targetUuid = characterData.UUID;
					int officerUuid = player.GetUUID();
					string reasonCopy = text;
					string officerNameCopy = text2;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						try
						{
							await NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.UpsertActiveAsync(targetUuid, officerUuid, officerNameCopy, reasonCopy).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (target.IsCharacterData())
							{
								Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, "Вам выписана судимость на 72 часа. Вступление в гос. структуры запрещено.", 5000);
								if (!NeptuneEvo.Fractions.EternalFactions.CriminalRecord.Repository.TryKickFromGovFraction(target, player, reasonCopy))
								{
									Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Судимость выписана, но игрок не состоит в гос. структуре", 4000);
								}
							}
							Cancel(player, skipRelease: true);
						}, "Submit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.cs", 413).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Submit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.cs", 398) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("Controller admit rejected");
					}
				}
				else
				{
					Cancel(player, skipRelease: true);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task PledgeConfirm(ExtPlayer player)
	{
		if (Trigger.IsOnMainThread)
		{
			BeginPledge(player);
			return;
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			BeginPledge(player);
		}, "PledgeConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.cs", 447).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static string SanitizeString(string? input, int maxLength)
	{
		if (string.IsNullOrEmpty(input))
		{
			return string.Empty;
		}
		string text = SafeStringRegex.Replace(input.Replace('_', ' '), string.Empty);
		if (text.Length <= maxLength)
		{
			return text;
		}
		return text.Substring(0, maxLength);
	}

	public static async Task<bool> DrainPledgeOperationsAsync(TimeSpan timeout, CancellationToken ct = default(CancellationToken), Task? pendingWork = null)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, (int)Math.Max(1.0, Math.Min(2147483647.0, timeout.TotalMilliseconds)));
		using (SqlExecutionScope.Enter(budget.Token))
		{
			_ = 1;
			try
			{
				while (!budget.IsCancellationRequested)
				{
					await PledgeRetries.DrainAsync(RetryPledgeAsync, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (PendingPledgeOperationCount == 0 && (pendingWork?.IsCompleted ?? true))
					{
						return true;
					}
					await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (OperationCanceledException) when (budget.IsCancellationRequested)
			{
			}
			return false;
		}
	}

	public static void RegisterPledgeEffects()
	{
		if (Interlocked.Exchange(ref pledgeStarted, 1) != 0)
		{
			return;
		}
		EconomyEffects.Register("arrest:pledge:projection:", ProjectPledgeEffectAsync);
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			WorkerLifecycle.Start("ArrestPledgeRecovery", async (CancellationToken ct) =>
			{
				while (!ct.IsCancellationRequested)
				{
					await PledgeRetries.DrainAsync(RetryPledgeAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			});
		}
	}

	private static void BeginPledge(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Pledge purchase requires Main");
		}
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (!buyer.IsCurrent() || buyer.Character.ArrestTime <= 0 || buyer.Character.DemorganTime > 0 || buyer.Session.Pledge <= 0)
		{
			return;
		}
		int pledge = buyer.Session.Pledge;
		if (pledge < GameConfig_Arrest.PledgeSettings[0] || pledge > GameConfig_Arrest.PledgeSettings[1])
		{
			buyer.Session.Pledge = 0;
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная сумма залога", 3000);
			return;
		}
		if (!PledgeSlots.Wait(0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			return;
		}
		IDisposable disposable = PlayerSaveCoordinator.TryReservePunishmentWrite(buyer.Character.UUID);
		if (disposable == null)
		{
			PledgeSlots.Release();
			Admin.RejectPendingPunishment(player, buyer.Character.UUID);
			return;
		}
		ArrestPledgeRequest arrestPledgeRequest = new ArrestPledgeRequest
		{
			Uuid = buyer.Character.UUID,
			Amount = pledge,
			ArrestInfo = CharacterJsonCodec.SerializeArrest(buyer.Character.ArrestInfo)
		};
		PledgePurchase context = new PledgePurchase(buyer, arrestPledgeRequest, disposable);
		if (!PledgeRetries.TryAdd(arrestPledgeRequest.Id, context))
		{
			disposable.Dispose();
			PledgeSlots.Release();
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			return;
		}
		PledgePurchases[arrestPledgeRequest.Id] = context;
		if (Trigger.SetDurabilityTask((CancellationToken ct) => CompletePledgeAsync(context, ct), null, -1, default, 60000, TaskQueueWorkPolicy.MustRun, "BeginPledge", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 121) != TaskQueueAdmitResult.Accepted)
		{
			RejectPledge(context, "Сервис перегружен, попробуйте ещё раз");
		}
	}

	private static async Task CompletePledgeAsync(PledgePurchase context, CancellationToken ct)
	{
		(bool Committed, bool OutcomeKnown) outcome = (Committed: false, OutcomeKnown: true);
		try
		{
			CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			try
			{
				using (SqlExecutionScope.Enter(budget.Token))
				{
					await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(context.Request.Uuid) }, async () =>
					{
						await PlayerSaveCoordinator.RunPartialAsync(context.Request.Uuid, 6, context.Generation, async (CancellationToken token) =>
						{
							if (!(await Trigger.RunOnMainThreadAsync(() => context.IsCurrent() && context.Buyer.Session.Pledge == context.Request.Amount && context.Buyer.Character.ArrestTime > 0 && context.Buyer.Character.DemorganTime == 0 && CharacterJsonCodec.SerializeArrest(context.Buyer.Character.ArrestInfo) == context.Request.ArrestInfo, token, "CompletePledgeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 137).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new InvalidOperationException("Pledge source changed");
							}
							if (!(await EconomyLedger.DrainCharacterAsync(context.Request.Uuid).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new InvalidOperationException("Pledge cash drain failed");
							}
							MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(context.Request.Uuid).ConfigureAwait(continueOnCapturedContext: false);
							if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
							{
								throw new InvalidOperationException("Pledge cash flush failed");
							}
							token.ThrowIfCancellationRequested();
							Volatile.Write(ref context.SqlStarted, 1);
							outcome = await PledgeStore.PayAsync(context.Request, token).ConfigureAwait(continueOnCapturedContext: false);
							Volatile.Write(ref context.SqlFinished, 1);
							if (!outcome.Committed)
							{
								throw new InvalidOperationException("Pledge payment not committed");
							}
							Volatile.Write(ref context.Committed, 1);
							await PublishPledgeAsync(context, token).ConfigureAwait(continueOnCapturedContext: false);
						}, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						return true;
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			finally
			{
				if (budget != null)
				{
					((IDisposable)budget).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write($"Pledge purchase uuid={context.Request.Uuid}: {ex.GetType().Name}");
		}
		if (Volatile.Read(in context.SqlStarted) != 0 && Volatile.Read(in context.SqlFinished) == 0 && !outcome.Committed)
		{
			outcome.OutcomeKnown = false;
		}
		Volatile.Write(ref context.Ready, 1);
		if (outcome.OutcomeKnown && !outcome.Committed)
		{
			RejectPledge(context, "Залог не оплачен. Проверьте средства и попробуйте ещё раз.");
		}
		if (outcome.Committed)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(context.Request.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static Task PublishPledgeAsync(PledgePurchase context, CancellationToken ct)
	{
		Task result = PlayerSaveCoordinator.PublishPartialProjectionAsync((CancellationToken token) => ProjectPledgeAsync(context.Request, context, token), ct, async (CancellationToken token) =>
		{
			try
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (context.IsCurrent() && context.Buyer.Character.ArrestTime == 0 && context.Buyer.Character.DemorganTime == 0)
					{
						Notify.Send(context.Buyer.Player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы вышли из тюрьмы. Больше не нарушайте закон!", 3000);
					}
				}, token, "PublishPledgeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 173).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				FinishPledge(context);
			}
		});
		Volatile.Write(ref context.ProjectionRegistered, 1);
		return result;
	}

	private static void RejectPledge(PledgePurchase context, string message)
	{
		Interlocked.CompareExchange(ref context.Failure, message, null);
		Volatile.Write(ref context.Ready, 1);
		if (Trigger.IsOnMainThread)
		{
			ApplyPledgeRejection(context, message);
		}
	}

	private static void ApplyPledgeRejection(PledgePurchase context, string message)
	{
		if (Volatile.Read(in context.Terminal) == 0 && Volatile.Read(in context.Committed) == 0)
		{
			if (context.IsCurrent())
			{
				Notify.Send(context.Buyer.Player, NotifyType.Error, NotifyPosition.BottomCenter, message, 4000);
			}
			FinishPledge(context);
		}
	}

	private static void FinishPledge(PledgePurchase context)
	{
		if (Interlocked.Exchange(ref context.Terminal, 1) == 0)
		{
			context.Reservation.Dispose();
			PledgePurchases.TryRemove(context.Request.Id, out PledgePurchase _);
			PledgeRetries.Remove(context.Request.Id);
			PledgeSlots.Release();
		}
	}

	private static async Task<bool> RetryPledgeAsync(PledgePurchase context, CancellationToken ct)
	{
		if (Volatile.Read(in context.Terminal) != 0)
		{
			return true;
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				string failure = Volatile.Read(in context.Failure);
				if (failure != null && Volatile.Read(in context.Committed) == 0)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ApplyPledgeRejection(context, failure);
					}, budget.Token, "RetryPledgeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 216).ConfigureAwait(continueOnCapturedContext: false);
					return Volatile.Read(in context.Terminal) != 0;
				}
				if (Volatile.Read(in context.Ready) == 0)
				{
					return false;
				}
				if (Volatile.Read(in context.ProjectionRegistered) != 0)
				{
					await PlayerSaveCoordinator.RetryPartialProjectionsAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					return Volatile.Read(in context.Terminal) != 0;
				}
				await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(context.Request.Uuid) }, async () =>
				{
					if (Volatile.Read(in context.Terminal) != 0)
					{
						return true;
					}
					if (Volatile.Read(in context.Committed) == 0)
					{
						(bool, bool) tuple = await PledgeStore.ResolveAsync(context.Request, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						if (!tuple.Item2)
						{
							return false;
						}
						if (!tuple.Item1)
						{
							RejectPledge(context, "Залог не оплачен. Попробуйте ещё раз.");
							return false;
						}
						Volatile.Write(ref context.Committed, 1);
					}
					await PlayerSaveCoordinator.RunPartialAsync(context.Request.Uuid, 6, context.Generation, (CancellationToken token) => PublishPledgeAsync(context, token), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				return Volatile.Read(in context.Terminal) != 0;
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task ProjectPledgeEffectAsync(string? json)
	{
		ArrestPledgeRequest request = JsonConvert.DeserializeObject<ArrestPledgeRequest>(json ?? "") ?? throw new ArgumentException("Invalid pledge effect");
		if (!Guid.TryParseExact(request.Id, "N", out var _) || request.Uuid <= 0 || request.Amount <= 0)
		{
			throw new ArgumentException("Invalid pledge effect");
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				(bool, bool) tuple = await PledgeStore.ResolveAsync(request, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (!tuple.Item2 || !tuple.Item1)
				{
					throw new EconomyEffectDeferredException("Pledge receipt unresolved");
				}
				PledgePurchases.TryGetValue(request.Id, out PledgePurchase context);
				if (context != null && Volatile.Read(in context.ProjectionRegistered) != 0 && Volatile.Read(in context.Terminal) == 0)
				{
					await PlayerSaveCoordinator.RetryPartialProjectionsAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(request.Uuid) }, async () =>
				{
					if (context == null || Volatile.Read(in context.Terminal) != 0)
					{
						await ProjectPledgeAsync(request, null, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						if (context.Request.Payload != request.Payload)
						{
							throw new InvalidOperationException("Pledge effect identity mismatch");
						}
						Volatile.Write(ref context.Committed, 1);
						if (Volatile.Read(in context.ProjectionRegistered) == 0)
						{
							await PlayerSaveCoordinator.RunPartialAsync(request.Uuid, 6, context.Generation, (CancellationToken token) => PublishPledgeAsync(context, token), budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (Volatile.Read(in context.Terminal) == 0)
						{
							throw new EconomyEffectDeferredException("Pledge custody projection unconfirmed");
						}
					}
					return true;
				}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static Task ProjectPledgeAsync(ArrestPledgeRequest request, PledgePurchase? context, CancellationToken ct)
	{
		return EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(request.Uuid) }, async () =>
		{
			StorefrontPurchases.Buyer buyer = await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.Uuid);
				if (playerByUUID == null)
				{
					return (StorefrontPurchases.Buyer)null;
				}
				StorefrontPurchases.Buyer buyer2 = new StorefrontPurchases.Buyer(playerByUUID);
				return (!buyer2.IsCurrent() || buyer2.Character.UUID != request.Uuid) ? null : buyer2;
			}, ct, "ProjectPledgeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 277).ConfigureAwait(continueOnCapturedContext: false);
			using MySqlCommand read = new MySqlCommand("SELECT money,arrest,arrestinfo,demorgan,demorganinfo FROM characters WHERE uuid=@u");
			read.Parameters.AddWithValue("@u", request.Uuid);
			using DataTable rows = await MySQL.ReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (rows.Rows.Count != 1)
			{
				throw new InvalidOperationException("Pledge recipient missing");
			}
			DataRow row = rows.Rows[0];
			HashSet<string> heldKeys = EconomyWriteCoordinator.CaptureHeld();
			await Trigger.RunOnMainThreadAsync(() =>
			{
				HashSet<string> previous = EconomyWriteCoordinator.InstallHeldOverlay(heldKeys);
				try
				{
					EconomyRamProjection.SyncMoneyFromSqlHeld(request.Uuid, Convert.ToInt64(row["money"]));
					if (context != null && Volatile.Read(in context.Terminal) == 0)
					{
						StorefrontPurchases.Buyer buyer2 = buyer;
						if (buyer2 != null && buyer2.IsCurrent())
						{
							if (PlayerSaveCoordinator.IsCustodyOverride(request.Uuid))
							{
								if (buyer.Character != context.Buyer.Character)
								{
									buyer.Character.DemorganTime = context.Buyer.Character.DemorganTime;
									buyer.Character.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(CharacterJsonCodec.SerializeDemorgan(context.Buyer.Character.DemorganInfo));
									buyer.Character.ArrestTime = context.Buyer.Character.ArrestTime;
									buyer.Character.ArrestInfo = CharacterJsonCodec.DeserializeArrest(CharacterJsonCodec.SerializeArrest(context.Buyer.Character.ArrestInfo));
									buyer.Character.ArrestType = context.Buyer.Character.ArrestType;
									Spawn.ApplyCustodyToOnline(request.Uuid);
								}
							}
							else
							{
								buyer.Character.ArrestTime = ((!row.IsNull("arrest")) ? Convert.ToInt32(row["arrest"]) : 0);
								buyer.Character.ArrestInfo = CharacterJsonCodec.DeserializeArrest(row.IsNull("arrestinfo") ? null : Convert.ToString(row["arrestinfo"]));
								buyer.Character.DemorganTime = ((!row.IsNull("demorgan")) ? Convert.ToInt32(row["demorgan"]) : 0);
								buyer.Character.DemorganInfo = CharacterJsonCodec.DeserializeDemorgan(row.IsNull("demorganinfo") ? null : Convert.ToString(row["demorganinfo"]));
								if (buyer.Character.ArrestTime == 0 && buyer.Character.DemorganTime == 0)
								{
									FractionCommands.freePlayer(buyer.Player, demorgan: false, persist: false);
								}
								else
								{
									Spawn.ApplyCustodyToOnline(request.Uuid);
								}
							}
							if (context.IsCurrent())
							{
								context.Buyer.Session.Pledge = 0;
							}
						}
					}
				}
				finally
				{
					EconomyWriteCoordinator.RestoreHeld(previous);
				}
			}, ct, "ProjectPledgeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\EternalFactions\\Arrest\\Controller.Pledge.cs", 290).ConfigureAwait(continueOnCapturedContext: false);
			return true;
		}, 5000, ct);
	}
}
