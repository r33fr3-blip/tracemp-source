using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Change;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Quests;

internal class Wedding : Script
{
	private sealed class WeddingOperation
	{
		internal readonly WeddingData Offer;

		internal WeddingRequest Request;

		internal int SqlStarted;

		internal int SqlFinished;

		internal int Ready;

		internal int Committed;

		internal int Terminal;

		internal string? Failure;

		internal WeddingOperation(WeddingData offer)
		{
			Offer = offer;
			Request = new WeddingRequest
			{
				Action = ((offer.type == 0) ? "marry" : "divorce"),
				ActorUuid = offer.ActorUuid,
				PeerUuid = offer.PeerUuid,
				ActorName = offer.ActorName,
				PeerName = offer.PeerName,
				ActorWeddingUuid = offer.ActorWeddingUuid,
				PeerWeddingUuid = offer.PeerWeddingUuid,
				Price = ((offer.type == 0) ? WeddingPrice : ((offer.type == 1) ? DivorcioPrice : DivorcioOnePrice)),
				TypeSurname = offer.typeSurname
			};
		}

		internal bool IsCurrent()
		{
			if (Offer.IsCurrent(Offer.type != 2))
			{
				if (Offer.type != 2)
				{
					if (Offer.Peer != null)
					{
						return Offer.Actor.Player.Position.DistanceTo(Offer.Peer.Player.Position) <= 5f;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	private static readonly nLog Log = new nLog("Quests.Wedding");

	public static readonly int WeddingPrice = 400000;

	public static readonly int DivorcioPrice = 200000;

	public static readonly int DivorcioOnePrice = 300000;

	private static readonly WeddingStore Store = new WeddingStore(MySQL.GetMainConnectionString);

	private static readonly ConcurrentDictionary<string, WeddingOperation> Operations = new ConcurrentDictionary<string, WeddingOperation>();

	private static readonly KeyedRetryBuffer<WeddingOperation> Retries = new KeyedRetryBuffer<WeddingOperation>(1024, 2);

	private static readonly SemaphoreSlim Slots = new SemaphoreSlim(1024, 1024);

	private static int recoveryStarted;

	public static int PendingOperationCount => Operations.Count;

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Quests.Wedding.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			Main.CreateBlip(new Main.BlipData(489, "Церковь", new Vector3(-1668.4746, -290.01553, 52.62331), 59, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("cs_priest", new Vector3(-1668.4746, -290.01553, 52.62331), 47.802277f, 0u, null, ColShapeEnums.QuestWedding, "~y~NPC~w~ Avalon\nСвященник");
			Main.CreateBlip(new Main.BlipData(489, "Церковь", new Vector3(-309.00568, 6145.6826, 33.047195), 59, shortRange1: true));
			NeptuneEvo.PedSystem.Repository.CreateQuest("cs_priest", new Vector3(-309.00568, 6145.6826, 33.047195), 45.103657f, 0u, null, ColShapeEnums.QuestWedding, "~y~NPC~w~ Avalon\nСвященник");
		}
	}

	[Interaction(ColShapeEnums.QuestWedding, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		if (!FunctionsAccess.IsWorking("wedding"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_wedding", 0, 0, Complete: false, DateTime.Now));
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 148);
				ClientEvents.client_quest_open(player, index, "npc_wedding", 0, 0, 0);
			}
		}
	}

	public static void Perform(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int num = 0;
			int num2 = 0;
			if (characterData.WeddingUUID == 0)
			{
				num2 = 0;
				num = WeddingPrice;
			}
			else
			{
				num2 = 1;
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(characterData.WeddingUUID);
				num = ((!(playerByUUID != null) || !playerByUUID.IsCharacterData() || !(player.Position.DistanceTo(playerByUUID.Position) <= 5f)) ? DivorcioOnePrice : DivorcioPrice);
			}
			ClientEvents.client_wedding_open(player, num2, num);
		}
	}

	[CustomEvent("server.wedding.married")]
	public void OpenDialog(ExtPlayer player, string name, int typeSurname)
	{
		if (!InboundArgs.server_wedding_marriedArgs.TryParse(new object[2] { name, typeSurname }, out var dto, out var _))
		{
			return;
		}
		name = dto.A0;
		typeSurname = dto.A1;
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || typeSurname < 0 || typeSurname > 2 || PlayerSaveCoordinator.IsCharacterOperationPending(characterData.UUID))
		{
			return;
		}
		ExtPlayer extPlayer = null;
		extPlayer = ((!int.TryParse(name, out var result)) ? ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(name)) : Main.GetPlayerByID(result));
		int num = 0;
		int num2 = 0;
		if (characterData.WeddingUUID == 0)
		{
			CharacterData characterData2 = extPlayer.GetCharacterData();
			if (extPlayer != null && player == extPlayer)
			{
				return;
			}
			if (characterData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindPlayerWithId), 3000);
				return;
			}
			if (typeSurname == 1 && !string.Equals(characterData.LastName, characterData2.LastName, StringComparison.OrdinalIgnoreCase) && Main.IsKnownPlayerName(characterData.FirstName + "_" + characterData2.LastName))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NameExists), 3000);
				return;
			}
			num = 0;
			num2 = WeddingPrice;
		}
		else
		{
			extPlayer = Main.GetPlayerByUUID(characterData.WeddingUUID);
			if (extPlayer != null && player == extPlayer)
			{
				return;
			}
			CharacterData characterData3 = extPlayer?.GetCharacterData();
			if (extPlayer != null && characterData3 != null && player.Position.DistanceTo(extPlayer.Position) <= 5f)
			{
				num = 1;
				num2 = DivorcioPrice;
			}
			else
			{
				num = 2;
				num2 = DivorcioOnePrice;
			}
		}
		if (UpdateData.CanIChange(player, num2, errortext: true) != byte.MaxValue)
		{
			return;
		}
		if (PlayerOfferGate.IsModalBusy(sessionData))
		{
			PlayerOfferGate.NotifySelfBusy(player);
			return;
		}
		WeddingData weddingData = new WeddingData(player, extPlayer, num, typeSurname);
		if (!weddingData.IsCurrent(num != 2))
		{
			return;
		}
		sessionData.WeddingData = weddingData;
		string text = null;
		switch (num)
		{
		case 0:
			if (extPlayer == null)
			{
				sessionData.WeddingData = null;
				return;
			}
			text = ((typeSurname == 0 || typeSurname == 2) ? LangFunc.GetText(LangType.Ru, DataName.YouWantWedding, extPlayer.Name, Wallet.Format(num2)) : LangFunc.GetText(LangType.Ru, DataName.YouWantWeddingFamily, extPlayer.Name, Wallet.Format(num2), extPlayer.Name.Split("_")[1]));
			break;
		case 1:
			if (extPlayer == null)
			{
				sessionData.WeddingData = null;
				return;
			}
			text = LangFunc.GetText(LangType.Ru, DataName.YouDivorce, extPlayer.Name, Wallet.Format(num2));
			break;
		case 2:
			text = LangFunc.GetText(LangType.Ru, DataName.YouDivorceSolo, Wallet.Format(num2));
			break;
		}
		if (text == null || !Trigger.OpenConfirmDialog(player, "Wedding", text))
		{
			sessionData.WeddingData = null;
		}
	}

	public static void ConfirmOffer(ExtPlayer player, WeddingData offer)
	{
		if (!Trigger.IsOnMainThread || (object)offer.Actor.Player != player || !offer.IsCurrent(offer.type != 2))
		{
			return;
		}
		if (offer.type == 0)
		{
			if (offer.ActorWeddingUuid != 0 || offer.PeerWeddingUuid != 0 || offer.Peer == null)
			{
				return;
			}
			ExtPlayer player2 = offer.Peer.Player;
			SessionData session = offer.Peer.Session;
			if (PlayerOfferGate.IsBusy(session))
			{
				PlayerOfferGate.NotifyOfferBusy(player);
				return;
			}
			offer.player = player;
			session.WeddingData = offer;
			string message = ((offer.typeSurname == 0) ? LangFunc.GetText(LangType.Ru, DataName.YouWantWedding, offer.ActorName, offer.Actor.Character.LastName) : LangFunc.GetText(LangType.Ru, DataName.YouWantWeddingTo, offer.ActorName));
			if (!Trigger.OpenConfirmDialog(player2, "Boda", message))
			{
				session.WeddingData = null;
				PlayerOfferGate.NotifyOfferBusy(player);
			}
		}
		else if (offer.ActorWeddingUuid > 0 && (offer.type != 1 || (offer.Peer != null && !(player.Position.DistanceTo(offer.Peer.Player.Position) > 5f))))
		{
			BeginWeddingOperation(offer);
		}
	}

	public static void ConfirmMarriage(ExtPlayer player, WeddingData offer)
	{
		if (Trigger.IsOnMainThread && offer.type == 0 && offer.Peer != null && (object)offer.Peer.Player == player && offer.IsCurrent(requirePeer: true) && offer.ActorWeddingUuid == 0 && offer.PeerWeddingUuid == 0)
		{
			if (offer.Actor.Player.Position.DistanceTo(player.Position) > 5f)
			{
				Notify.Send(offer.Actor.Player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouTooFar), 3000);
			}
			else
			{
				BeginWeddingOperation(offer);
			}
		}
	}

	public static void RegisterEffects()
	{
		if (Interlocked.Exchange(ref recoveryStarted, 1) != 0)
		{
			return;
		}
		EconomyEffects.Register("wedding:projection:", ProjectWeddingEffectAsync);
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			WorkerLifecycle.Start("WeddingRecovery", async (CancellationToken ct) =>
			{
				while (!ct.IsCancellationRequested)
				{
					await Retries.DrainAsync(RetryWeddingAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			});
		}
	}

	public static async Task<bool> DrainOperationsAsync(TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken), Task? pendingWork = null)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken, (int)Math.Max(1.0, Math.Min(2147483647.0, timeout.TotalMilliseconds)));
		using (SqlExecutionScope.Enter(budget.Token))
		{
			_ = 1;
			try
			{
				while (!budget.IsCancellationRequested)
				{
					await Retries.DrainAsync(RetryWeddingAsync, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (PendingOperationCount == 0 && (pendingWork?.IsCompleted ?? true))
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

	private static void BeginWeddingOperation(WeddingData offer)
	{
		if (!Trigger.IsOnMainThread || !offer.IsCurrent(offer.type != 2) || offer.PeerUuid <= 0 || offer.PeerUuid == offer.ActorUuid)
		{
			return;
		}
		WeddingOperation context = new WeddingOperation(offer);
		if (UpdateData.CanIChange(offer.Actor.Player, context.Request.Price, errortext: true) != byte.MaxValue)
		{
			return;
		}
		if (!Slots.Wait(0))
		{
			Notify.Send(offer.Actor.Player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			return;
		}
		int uuid = Math.Min(context.Request.ActorUuid, context.Request.PeerUuid);
		int uuid2 = Math.Max(context.Request.ActorUuid, context.Request.PeerUuid);
		bool flag = PlayerSaveCoordinator.TryBeginWedding(uuid, context.Request.Id);
		if (!flag || !PlayerSaveCoordinator.TryBeginWedding(uuid2, context.Request.Id))
		{
			if (flag)
			{
				PlayerSaveCoordinator.EndWedding(uuid, context.Request.Id);
			}
			Slots.Release();
			Notify.Send(offer.Actor.Player, NotifyType.Error, NotifyPosition.BottomCenter, "Другая операция с персонажем ещё не завершена. Попробуйте позже.", 4000);
		}
		else if (!Retries.TryAdd(context.Request.Id, context))
		{
			PlayerSaveCoordinator.EndWedding(uuid, context.Request.Id);
			PlayerSaveCoordinator.EndWedding(uuid2, context.Request.Id);
			Slots.Release();
			Notify.Send(offer.Actor.Player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		else
		{
			Operations[context.Request.Id] = context;
			if (Trigger.SetDurabilityTask((CancellationToken ct) => CompleteWeddingAsync(context, ct), null, -1, default, 60000, TaskQueueWorkPolicy.MustRun, "BeginWeddingOperation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 125) != TaskQueueAdmitResult.Accepted)
			{
				RejectWedding(context, "Сервис перегружен, попробуйте ещё раз");
			}
		}
	}

	private static string[] WeddingKeys(WeddingRequest request)
	{
		return new string[2]
		{
			EconomyWriteCoordinator.Character(request.ActorUuid),
			EconomyWriteCoordinator.Character(request.PeerUuid)
		};
	}

	private static async Task CompleteWeddingAsync(WeddingOperation context, CancellationToken ct)
	{
		(bool Committed, bool OutcomeKnown) outcome = (Committed: false, OutcomeKnown: true);
		try
		{
			CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			try
			{
				using (SqlExecutionScope.Enter(budget.Token))
				{
					await EconomyWriteCoordinator.RunAsync(WeddingKeys(context.Request), async () =>
					{
						if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)context.IsCurrent, budget.Token, "CompleteWeddingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 144).ConfigureAwait(continueOnCapturedContext: false)))
						{
							throw new InvalidOperationException("Wedding source changed");
						}
						IReadOnlyList<WeddingCharacterState> source = await Store.ReadCanonicalAsync(context.Request.ActorUuid, context.Request.PeerUuid, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						WeddingCharacterState weddingCharacterState = source.SingleOrDefault((WeddingCharacterState row) => row.Uuid == context.Request.ActorUuid);
						WeddingCharacterState weddingCharacterState2 = source.SingleOrDefault((WeddingCharacterState row) => row.Uuid == context.Request.PeerUuid);
						if (weddingCharacterState == null || (weddingCharacterState2 == null && context.Offer.type != 2) || weddingCharacterState.Name != context.Request.ActorName || weddingCharacterState.WeddingUuid != context.Request.ActorWeddingUuid)
						{
							throw new InvalidOperationException("Wedding canonical source changed");
						}
						if (context.Offer.type == 2)
						{
							WeddingRequest request = context.Request;
							context.Request = new WeddingRequest
							{
								Id = request.Id,
								Action = request.Action,
								ActorUuid = request.ActorUuid,
								PeerUuid = request.PeerUuid,
								ActorName = request.ActorName,
								PeerName = (weddingCharacterState2?.Name ?? ""),
								ActorWeddingUuid = request.ActorWeddingUuid,
								PeerWeddingUuid = (weddingCharacterState2?.WeddingUuid ?? 0),
								Price = request.Price,
								TypeSurname = request.TypeSurname
							};
						}
						if (!(await EconomyLedger.DrainCharacterAsync(context.Request.ActorUuid).ConfigureAwait(continueOnCapturedContext: false)))
						{
							throw new InvalidOperationException("Wedding cash drain failed");
						}
						MoneyFlushResult moneyFlushResult = await Money.FlushMoneyHeldAsync(context.Request.ActorUuid).ConfigureAwait(continueOnCapturedContext: false);
						if (moneyFlushResult == MoneyFlushResult.TransientFail || moneyFlushResult == MoneyFlushResult.MissingTarget)
						{
							throw new InvalidOperationException("Wedding cash flush failed");
						}
						budget.Token.ThrowIfCancellationRequested();
						Volatile.Write(ref context.SqlStarted, 1);
						(bool, bool) tuple = await Store.BeginAsync(context.Request, budget.Token, (CancellationToken token) => Trigger.RunOnMainThreadAsync((Func<bool>)context.IsCurrent, token, "CompleteWeddingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 169)).ConfigureAwait(continueOnCapturedContext: false);
						outcome = tuple;
						Volatile.Write(ref context.SqlFinished, 1);
						if (outcome.Committed)
						{
							Volatile.Write(ref context.Committed, 1);
							await ProjectWeddingHeldAsync(context.Request, context, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						}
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
			Log.Write($"Wedding operation uuid={context.Request.ActorUuid}: {ex.GetType().Name}");
		}
		if (Volatile.Read(in context.SqlStarted) != 0 && Volatile.Read(in context.SqlFinished) == 0 && !outcome.Committed)
		{
			outcome.OutcomeKnown = false;
		}
		Volatile.Write(ref context.Ready, 1);
		if (outcome.OutcomeKnown && !outcome.Committed)
		{
			RejectWedding(context, "Операция не выполнена. Проверьте средства и данные участников.");
		}
		if (outcome.Committed)
		{
			await EconomyEffects.DispatchCommittedSafeAsync(context.Request.ProjectionKey).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void RejectWedding(WeddingOperation context, string message)
	{
		Interlocked.CompareExchange(ref context.Failure, message, null);
		Volatile.Write(ref context.Ready, 1);
		if (Trigger.IsOnMainThread)
		{
			ApplyWeddingRejection(context, message);
		}
	}

	private static void ApplyWeddingRejection(WeddingOperation context, string message)
	{
		if (Volatile.Read(in context.Terminal) != 0 || Volatile.Read(in context.Committed) != 0)
		{
			return;
		}
		try
		{
			if (context.Offer.Actor.IsCurrent())
			{
				Notify.Send(context.Offer.Actor.Player, NotifyType.Error, NotifyPosition.BottomCenter, message, 4000);
			}
		}
		finally
		{
			FinishWedding(context);
		}
	}

	private static void FinishWedding(WeddingOperation context)
	{
		if (Interlocked.Exchange(ref context.Terminal, 1) == 0)
		{
			PlayerSaveCoordinator.EndWedding(context.Request.ActorUuid, context.Request.Id);
			PlayerSaveCoordinator.EndWedding(context.Request.PeerUuid, context.Request.Id);
			Operations.TryRemove(context.Request.Id, out WeddingOperation _);
			Retries.Remove(context.Request.Id);
			Slots.Release();
		}
	}

	private static async Task<bool> RetryWeddingAsync(WeddingOperation context, CancellationToken ct)
	{
		if (Volatile.Read(in context.Terminal) != 0)
		{
			return true;
		}
		if (Volatile.Read(in context.Ready) == 0)
		{
			return false;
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
						ApplyWeddingRejection(context, failure);
					}, budget.Token, "RetryWeddingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 221).ConfigureAwait(continueOnCapturedContext: false);
					return Volatile.Read(in context.Terminal) != 0;
				}
				await EconomyWriteCoordinator.RunAsync(WeddingKeys(context.Request), async () =>
				{
					if (Volatile.Read(in context.Terminal) == 0)
					{
						if (Volatile.Read(in context.Committed) == 0)
						{
							(bool, bool) tuple = await Store.ResolveAsync(context.Request, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							if (!tuple.Item2)
							{
								return;
							}
							if (!tuple.Item1)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ApplyWeddingRejection(context, "Операция не выполнена. Попробуйте ещё раз.");
								}, budget.Token, "RetryWeddingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 233).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							Volatile.Write(ref context.Committed, 1);
						}
						await ProjectWeddingHeldAsync(context.Request, context, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					}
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

	private static async Task ProjectWeddingEffectAsync(string? json)
	{
		WeddingRequest request = JsonConvert.DeserializeObject<WeddingRequest>(json ?? "") ?? throw new ArgumentException("Invalid wedding effect");
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await EconomyWriteCoordinator.RunAsync(WeddingKeys(request), async () =>
				{
					(bool, bool) tuple = await Store.ResolveAsync(request, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!tuple.Item2 || !tuple.Item1)
					{
						throw new EconomyEffectDeferredException("Wedding receipt unresolved");
					}
					Operations.TryGetValue(request.Id, out WeddingOperation value);
					if (value != null && Volatile.Read(in value.Terminal) == 0)
					{
						if (value.Request.Payload != request.Payload)
						{
							throw new InvalidOperationException("Wedding effect identity mismatch");
						}
						Volatile.Write(ref value.Committed, 1);
					}
					await ProjectWeddingHeldAsync(request, value, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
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

	private static async Task ProjectWeddingHeldAsync(WeddingRequest request, WeddingOperation? context, CancellationToken ct)
	{
		IReadOnlyList<WeddingCharacterState> states = await Store.ReadCanonicalAsync(request.ActorUuid, request.PeerUuid, ct).ConfigureAwait(continueOnCapturedContext: false);
		HashSet<string> heldKeys = EconomyWriteCoordinator.CaptureHeld();
		await Trigger.RunOnMainThreadAsync(() =>
		{
			HashSet<string> previous = EconomyWriteCoordinator.InstallHeldOverlay(heldKeys);
			try
			{
				foreach (WeddingCharacterState item in states)
				{
					if (item.Uuid == request.ActorUuid && !EconomyRamProjection.SyncMoneyFromSqlHeld(item.Uuid, item.Money))
					{
						throw new InvalidOperationException("Wedding money projection unconfirmed");
					}
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Uuid);
					StorefrontPurchases.Buyer buyer = ((playerByUUID == null) ? null : new StorefrontPurchases.Buyer(playerByUUID));
					string text = ((item.Uuid == request.ActorUuid) ? request.ActorName : request.PeerName);
					if (text != item.Name || Main.PlayerNames.GetValueOrDefault(item.Uuid) != item.Name || (buyer != null && buyer.IsCurrent() && buyer.Character.FirstName + "_" + buyer.Character.LastName != item.Name))
					{
						NeptuneEvo.Character.Change.Repository.ApplyCommittedName(item.Uuid, item.Name, text, item.WeddingUuid);
					}
					if (buyer != null && buyer.IsCurrent() && buyer.Character.UUID == item.Uuid)
					{
						buyer.Character.WeddingUUID = item.WeddingUuid;
						buyer.Character.WeddingName = item.WeddingName;
					}
				}
				if (context == null || Volatile.Read(in context.Terminal) != 0)
				{
					return;
				}
				try
				{
					PublishWedding(context, states);
				}
				catch (Exception ex)
				{
					Log.Write($"Wedding notification uuid={request.ActorUuid}: {ex.GetType().Name}");
				}
				finally
				{
					FinishWedding(context);
				}
			}
			finally
			{
				EconomyWriteCoordinator.RestoreHeld(previous);
			}
		}, ct, "ProjectWeddingHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Quests\\Wedding.Delivery.cs", 267).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void PublishWedding(WeddingOperation context, IReadOnlyList<WeddingCharacterState> states)
	{
		WeddingRequest request = context.Request;
		WeddingCharacterState weddingCharacterState = states.SingleOrDefault((WeddingCharacterState row) => row.Uuid == request.ActorUuid);
		WeddingCharacterState weddingCharacterState2 = states.SingleOrDefault((WeddingCharacterState row) => row.Uuid == request.PeerUuid);
		NeptuneEvo.Core.GameLog.Money($"player({request.ActorUuid})", "system", request.Price, (request.Action == "marry") ? "Wedding" : "Divorcio");
		if (weddingCharacterState == null)
		{
			return;
		}
		if (request.Action == "marry")
		{
			if (weddingCharacterState2 != null && weddingCharacterState.WeddingUuid == request.PeerUuid && weddingCharacterState2.WeddingUuid == request.ActorUuid)
			{
				if (context.Offer.Actor.IsCurrent())
				{
					Notify.Send(context.Offer.Actor.Player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeddingSuc, weddingCharacterState2.Name), 10000);
				}
				StorefrontPurchases.Buyer? peer = context.Offer.Peer;
				if (peer != null && peer.IsCurrent())
				{
					Notify.Send(context.Offer.Peer.Player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WeddingSuc, weddingCharacterState.Name), 10000);
				}
				NAPI.Chat.SendChatMessageToAll(LangFunc.GetText(LangType.Ru, DataName.SucWedding, ChatColors.AMP, weddingCharacterState2.Name, weddingCharacterState.Name));
			}
		}
		else
		{
			if (weddingCharacterState.WeddingUuid != 0)
			{
				return;
			}
			if (context.Offer.Actor.IsCurrent())
			{
				Notify.Send(context.Offer.Actor.Player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouDivorced, weddingCharacterState2?.Name ?? "бывший партнер"), 10000);
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.PeerUuid);
			if (weddingCharacterState2 != null && weddingCharacterState2.WeddingUuid == 0 && (((object)playerByUUID == null) ? ((int?)null) : playerByUUID.GetCharacterData()?.UUID) == request.PeerUuid)
			{
				SessionData? sessionData = playerByUUID.GetSessionData();
				if (sessionData != null && sessionData.IsConnect)
				{
					Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YourDivorced, weddingCharacterState.Name), 10000);
				}
			}
		}
	}
}
