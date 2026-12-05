using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Call;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.News;
using NeptuneEvo.Players.Phone.News.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.LSNews;

internal class LsNewsSystem : Script
{
	private sealed class AdvertRecipient
	{
		public GTANetworkAPI.Player Player;

		public ExtPlayer? CharacterPlayer;

		public SessionData? Session;

		public CharacterData? Character;

		public long Generation;

		public int Stage;
	}

	private sealed class AdvertPublicationDelivery
	{
		public AdvertisementPublication Source;

		public AdvertData Advert;

		public bool Notifications;

		public List<AdvertRecipient> Recipients;

		public string Payload = "";

		public string Credit = "";

		public int Cursor;
	}

	private static readonly nLog Log = new nLog("Fractions.LSNews");

	private static readonly AdvertisementPublicationStore PublicationStore = new AdvertisementPublicationStore(MySQL.GetMainConnectionString);

	private static readonly BoundedTtlCache<int, bool> PublishedInProcess = new BoundedTtlCache<int, bool>(16384);

	private static volatile bool _publicationReady;

	private static int _initializing;

	private static int _publishing;

	private static int _notificationQueueCount;

	private static int _chatQueueCount;

	private static AcknowledgedMainAction? _advertMainWork;

	private static readonly RetryingMainDrain AdvertMainDrain = new RetryingMainDrain("advert-main-drain", () => Volatile.Read(in _advertMainWork) != null, DrainAdvertMainWork);

	private static AdvertPublicationDelivery? _pendingPublication;

	private static readonly HashSet<int> EditorNotifications = new HashSet<int>();

	private static readonly HashSet<int> SavingAdverts = new HashSet<int>();

	public static Dictionary<int, AdvertData> AdvertList = new Dictionary<int, AdvertData>();

	public static Vector3[] LSNewsCoords = new Vector3[2]
	{
		new Vector3(-577.5707, -922.6645, 32.5247),
		new Vector3(-586.7227, -921.56085, 23.869083)
	};

	public static Vector3[] FirstNewsLiftTP = new Vector3[3]
	{
		new Vector3(-586.22815, -938.64666, 23.864021),
		new Vector3(-586.0864, -938.83435, 28.18065),
		new Vector3(-586.119, -938.60675, 32.524727)
	};

	public static Vector3[] SecondNewsLiftTP = new Vector3[3]
	{
		new Vector3(-590.3382, -938.5576, 23.868172),
		new Vector3(-590.4067, -938.49384, 28.180655),
		new Vector3(-590.4124, -938.66785, 32.524727)
	};

	public static int NotificationQueueCount => Volatile.Read(in _notificationQueueCount);

	public static int ChatQueueCount => Volatile.Read(in _chatQueueCount);

	public static void StopDeferredDrains()
	{
		AdvertMainDrain.Dispose();
		Interlocked.Exchange(ref _advertMainWork, null)?.Completion.TrySetCanceled();
	}

	private static void DrainAdvertMainWork()
	{
		AcknowledgedMainAction acknowledgedMainAction = Volatile.Read(in _advertMainWork);
		if (acknowledgedMainAction == null)
		{
			return;
		}
		try
		{
			acknowledgedMainAction.Run();
		}
		finally
		{
			Interlocked.CompareExchange(ref _advertMainWork, null, acknowledgedMainAction);
		}
	}

	private static async Task RunAdvertMainAsync(Action action, CancellationToken cancellationToken)
	{
		using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, Admin.LifetimeToken);
		budget.CancelAfter(TimeSpan.FromSeconds(60.0));
		AcknowledgedMainAction work = new AcknowledgedMainAction(action, budget.Token);
		while (true)
		{
			budget.Token.ThrowIfCancellationRequested();
			if (Interlocked.CompareExchange(ref _advertMainWork, work, null) == null)
			{
				break;
			}
			await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
		}
		AdvertMainDrain.Schedule();
		using (budget.Token.Register(() =>
		{
			work.Completion.TrySetCanceled();
		}))
		{
			await work.Completion.Task.ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static void RunAdvertSlice<T>(IReadOnlyList<T> items, ref int cursor, Action<T> apply)
	{
		int next = cursor;
		try
		{
			MainBatchSlice.Run(items, ref next, 32, 2, apply, (T _, Exception error) =>
			{
				next--;
				ExceptionDispatchInfo.Capture(error).Throw();
			});
		}
		finally
		{
			cursor = next;
		}
	}

	private static void DeliverAdvertRecipient(ref int stage, Action advert, Action credit)
	{
		if (stage == 0)
		{
			advert();
			stage = 1;
		}
		if (stage == 1)
		{
			credit();
			stage = 2;
		}
	}

	private static ClientadvertInitA0Item ToAdvertItem(AdvertData a)
	{
		return new ClientadvertInitA0Item
		{
			ID = a.ID,
			Author = a.Author,
			AuthorSIM = a.AuthorSIM,
			AD = a.AD,
			Link = a.Link,
			Editor = a.Editor,
			EditedAD = a.EditedAD,
			Opened = a.Opened,
			Closed = a.Closed,
			Status = a.Status,
			Type = a.Type,
			IsPremium = a.IsPremium
		};
	}

	private static ClientadvertInitA0Item ToAdvertItem(Advertiseds a)
	{
		return new ClientadvertInitA0Item
		{
			ID = a.ID,
			Author = a.Author,
			AuthorSIM = a.AuthorSIM,
			AD = a.AD,
			Link = a.Link,
			Editor = a.Editor,
			EditedAD = a.EditedAD,
			Opened = a.Opened,
			Closed = a.Closed,
			Status = a.Status,
			Type = a.Type,
			IsPremium = a.IsPremium
		};
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStartHandler()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.LSNews.LsNewsSystem.OnResourceStartHandler", () =>
		{
			OnResourceStartHandler();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(LSNewsCoords[0], 1f, 2f, 0u, ColShapeEnums.FractionLSNews, 1);
			NAPI.Marker.CreateMarker(30, LSNewsCoords[0], new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			for (int num = 0; num < FirstNewsLiftTP.Length; num++)
			{
				CustomColShape.CreateCylinderColShape(FirstNewsLiftTP[num], 1f, 2f, 0u, ColShapeEnums.FractionLSNews, 2);
				NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(FirstNewsLiftTP[num].X, FirstNewsLiftTP[num].Y, FirstNewsLiftTP[num].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
				NAPI.Marker.CreateMarker(1, FirstNewsLiftTP[num] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			}
			for (int num2 = 0; num2 < SecondNewsLiftTP.Length; num2++)
			{
				CustomColShape.CreateCylinderColShape(SecondNewsLiftTP[num2], 1f, 2f, 0u, ColShapeEnums.FractionLSNews, 3);
				NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Лифт"), new Vector3(SecondNewsLiftTP[num2].X, SecondNewsLiftTP[num2].Y, SecondNewsLiftTP[num2].Z), 5f, 0.3f, 0, new Color(255, 255, 255));
				NAPI.Marker.CreateMarker(1, SecondNewsLiftTP[num2] - new Vector3(0.0, 0.0, 1.25), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			}
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_molly", new Vector3(-586.7227, -921.56085, 23.869083), 137.71083f, 0u, null, ColShapeEnums.FracLSNews, "~y~NPC~w~ Дженнифер");
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_englishdave_02", new Vector3(-588.256, -936.6138, 23.867977), -4.159257f, 0u, null, ColShapeEnums.CallNewsMember, "~y~NPC~w~ Журналист Шаманчик\nВызвать сотрудника");
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStartHandler Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FracLSNews, false, false)]
	public static void Open(ExtPlayer player, int index)
	{
		if (player.IsCharacterData())
		{
			player.SelectQuest(new PlayerQuestModel("npc_fracnews", 0, 0, Complete: false, DateTime.Now));
			ClientEvents.client_quest_open(player, index, "npc_fracnews", 0, 0, 0);
		}
	}

	[Interaction(ColShapeEnums.FractionLSNews, false, false)]
	public static void OnFractionLSNews(ExtPlayer player, int interact)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			switch (interact)
			{
			case 1:
				if (player.GetFractionId() == 15)
				{
					FractionClothingSets.OpenFractionClothingSetsMenu(player);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoNEWS), 3000);
				}
				break;
			case 2:
			case 3:
				if (sessionData.Following != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsFollowing), 3000);
				}
				else
				{
					ClientEvents.openNewsLiftMenu(player, interact);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnFractionLSNews Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.useNewsLift")]
	public static void UseNewsLift(ExtPlayer player, byte lift, int index)
	{
		if (!InboundArgs.server_useNewsLiftArgs.TryParse(new object[2] { lift, index }, out var dto, out var _))
		{
			return;
		}
		lift = (byte)dto.A0;
		index = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1 || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || sessionData.AntiAnimDown || !characterData.IsAlive)
			{
				return;
			}
			switch (lift)
			{
			case 1:
				if (player.Position.DistanceTo(FirstNewsLiftTP[index]) <= 2f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAtFloor), 3000);
					return;
				}
				TeleportDetectMonitor.SetEntityPositionWithReset(player, FirstNewsLiftTP[index]);
				break;
			case 2:
				if (player.Position.DistanceTo(SecondNewsLiftTP[index]) <= 2f)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAtFloor), 3000);
					return;
				}
				TeleportDetectMonitor.SetEntityPositionWithReset(player, SecondNewsLiftTP[index]);
				break;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GoingToFloor, index + 1), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("UseNewsLift Exception: " + ex.ToString());
		}
	}

	public static async Task Init()
	{
		if (await InitializeAsync(Admin.LifetimeToken).ConfigureAwait(continueOnCapturedContext: false))
		{
			return;
		}
		WorkerLifecycle.Start("AdvertisementPublicationRecovery", async (CancellationToken ct) =>
		{
			while (!_publicationReady && !Admin.IsServerStoping && !ct.IsCancellationRequested)
			{
				await Task.Delay(10000, ct).ConfigureAwait(continueOnCapturedContext: false);
				await InitializeAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		});
	}

	private static async Task<bool> InitializeAsync(CancellationToken cancellationToken)
	{
		if (_publicationReady)
		{
			return true;
		}
		if (Admin.IsServerStoping || cancellationToken.IsCancellationRequested || Interlocked.CompareExchange(ref _initializing, 1, 0) != 0)
		{
			return false;
		}
		try
		{
			bool publicationReady;
			await using (ServerBD db = ServerDb.OpenMain())
			{
				string[] array = new string[2] { "AD", "EditedAD" };
				foreach (string column in array)
				{
					if (await db.ExecuteAsync<int>("SELECT CHARACTER_MAXIMUM_LENGTH FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'advertised' AND COLUMN_NAME = '" + column + "'", cancellationToken).ConfigureAwait(continueOnCapturedContext: false) < 300)
					{
						await db.ExecuteAsync("ALTER TABLE `advertised` MODIFY COLUMN `" + column + "` VARCHAR(300) NOT NULL", cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				List<Advertiseds> list = await LinqToDBAsyncCompatibility.ToListAsync(from a in db.Advertised
					where a.Status == false
					orderby a.ID descending
					select a, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				await PublicationStore.VerifySchemaAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				await RefreshPublicationCountsAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				List<AdvertisementPublication> list2 = await PublicationStore.LoadRecentAsync(DateTime.UtcNow.AddHours(-1.0), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				List<(AdvertData Advert, DateTime? PublishedAt)> restoredPublications = new List<(AdvertData, DateTime?)>();
				foreach (AdvertisementPublication item in list2)
				{
					cancellationToken.ThrowIfCancellationRequested();
					try
					{
						AdvertData advertData = JsonConvert.DeserializeObject<AdvertData>(item.PayloadJson);
						if (advertData != null && advertData.ID == item.AdvertId)
						{
							restoredPublications.Add((advertData, item.PublishedAtUtc?.ToLocalTime()));
						}
					}
					catch (Exception ex)
					{
						Log.Write($"restore publication id={item.AdvertId} failed type={ex.GetType().Name}");
					}
				}
				int cursor = 0;
				while (cursor < list.Count)
				{
					await RunAdvertMainAsync(() =>
					{
						RunAdvertSlice(list, ref cursor, (Advertiseds advert) =>
						{
							cancellationToken.ThrowIfCancellationRequested();
							if (Admin.IsServerStoping)
							{
								throw new OperationCanceledException(cancellationToken);
							}
							if (!AdvertList.ContainsKey(advert.ID))
							{
								AdvertData advertData2 = new AdvertData
								{
									ID = advert.ID,
									Author = advert.Author,
									AuthorSIM = advert.AuthorSIM,
									AD = advert.AD,
									Editor = "",
									Link = advert.Link,
									Type = advert.Type,
									IsPremium = advert.IsPremium,
									EditedAD = advert.EditedAD,
									Opened = advert.Opened,
									Closed = advert.Closed,
									Status = advert.Status
								};
								AdvertList.Add(advertData2.ID, advertData2);
							}
						});
					}, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				cursor = 0;
				while (cursor < restoredPublications.Count)
				{
					await RunAdvertMainAsync(() =>
					{
						RunAdvertSlice(restoredPublications, ref cursor, ((AdvertData Advert, DateTime? PublishedAt) publication) =>
						{
							cancellationToken.ThrowIfCancellationRequested();
							if (Admin.IsServerStoping)
							{
								throw new OperationCanceledException(cancellationToken);
							}
							NeptuneEvo.Players.Phone.News.Repository.AddList(publication.Advert, publication.Advert.EditedAD ?? "", publication.PublishedAt);
							PublishedInProcess.Put(publication.Advert.ID, value: true, TimeSpan.FromDays(7.0));
						});
					}, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				await RunAdvertMainAsync(() =>
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (Admin.IsServerStoping)
					{
						throw new OperationCanceledException(cancellationToken);
					}
					if (Timers.Start("advertsCompleted", 10000, () =>
					{
						CheckCompletedAds();
					}, isnapitask: true) == null)
					{
						throw new InvalidOperationException("Unable to start advertisement publication timer");
					}
					_publicationReady = true;
				}, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				publicationReady = _publicationReady;
			}
			return publicationReady;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			return false;
		}
		catch (Exception ex3)
		{
			Log.Write("StartWork Exception: " + ex3.ToString());
			return false;
		}
		finally
		{
			Interlocked.Exchange(ref _initializing, 0);
		}
	}

	public static bool IsAdvertToName(string Name)
	{
		try
		{
			return AdvertList.Values.Any((AdvertData x) => x.Author == Name);
		}
		catch (Exception ex)
		{
			Log.Write("IsAdvertToName Exception: " + ex.ToString());
			return false;
		}
	}

	public static void onLSNPlayerLoad(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.client_advert_init(player, EventJson.Of(AdvertList.Values.Select(ToAdvertItem).ToList()));
			}
		}
		catch (Exception ex)
		{
			Log.Write("onLSNPlayerLoad Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.CallNewsMember, false, false)]
	public static void OpenCallNewsMemberDialog(ExtPlayer player, int _)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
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
					Trigger.OpenConfirmDialog(player, "CallNewsMemberDialog", LangFunc.GetText(LangType.Ru, DataName.AreYouWantToCallGov));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenCallNewsMemberDialog Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.advert.take")]
	public static void AdvertTake(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_advert_takeArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (!player.IsCharacterData() || !player.IsFractionAccess(RankToAccess.Ads))
			{
				return;
			}
			if (!AdvertList.ContainsKey(index))
			{
				Remove(index, player);
				return;
			}
			AdvertData advertData = AdvertList[index];
			if (SavingAdverts.Contains(index) || (advertData.Editor != null && advertData.Editor.Length > 1 && !advertData.Editor.Equals(player.Name)))
			{
				return;
			}
			if (advertData.Status)
			{
				Remove(index, player);
				return;
			}
			if (AdvertList.Values.Any((AdvertData a) => a.Editor == player.Name && a.ID != index))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdAlreadyTaken), 3000);
				return;
			}
			if (advertData.Editor != null && advertData.Editor.Length > 1 && advertData.Editor.Equals(player.Name))
			{
				advertData.Editor = "";
			}
			else
			{
				advertData.Editor = player.Name;
			}
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					FractionMemberData fractionMemberData = player2.GetFractionMemberData();
					if (fractionMemberData != null && fractionMemberData.Id == 15)
					{
						ClientEvents.client_advert_update(player2, index, advertData.Editor);
					}
				}
				catch (Exception ex)
				{
					Log.Write("AdvertTake Foreach Exception: " + ex.ToString());
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("AdvertTake Exception: " + ex2.ToString());
		}
	}

	[CustomEvent("server.advert.send")]
	public static void AdvertSend(ExtPlayer player, int ID, string answer)
	{
		if (!InboundArgs.server_advert_sendArgs.TryParse(new object[2] { ID, answer }, out var dto, out var _))
		{
			return;
		}
		ID = dto.A0;
		answer = dto.A1;
		try
		{
			if (player.IsCharacterData() && player.IsFractionAccess(RankToAccess.Ads) && AdvertList.ContainsKey(ID))
			{
				if (!AdvertList[ID].Status)
				{
					UpdateAnswer(player, ID, answer);
					return;
				}
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.AdUnavaibleForEdit));
				Remove(ID, player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("AdvertSend Exception: " + ex.ToString());
		}
	}

	public static bool AdvertEdit(ExtPlayer player, int ID, string answer, Action<bool>? completed = null)
	{
		try
		{
			if (!player.IsCharacterData() || !player.IsFractionAccess(RankToAccess.Ads))
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (characterData == null)
			{
				return false;
			}
			if (characterData.AdminLVL == 0 && (fractionMemberData == null || fractionMemberData.Id != 15 || fractionMemberData.Rank <= 1))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccess), 3000);
				return false;
			}
			if (!AdvertList.TryGetValue(ID, out AdvertData value) || value.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление больше недоступно", 3000);
				return false;
			}
			if (!string.IsNullOrWhiteSpace(value.Editor) && !value.Editor.Equals(player.Name, StringComparison.Ordinal))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление уже редактирует другой сотрудник", 3000);
				return false;
			}
			answer = Main.BlockSymbols(answer ?? string.Empty);
			if (!AdvertisementModerationRows.IsValidText(answer))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Текст должен содержать от 2 до 300 символов", 3000);
				return false;
			}
			if (string.IsNullOrWhiteSpace(value.Editor))
			{
				AdvertTake(player, ID);
				if (!AdvertList.TryGetValue(ID, out value) || !string.Equals(value.Editor, player.Name, StringComparison.Ordinal))
				{
					return false;
				}
			}
			return UpdateAnswer(player, ID, answer, deleted: false, completed);
		}
		catch (Exception arg)
		{
			Log.Write($"AdvertEdit Exception: {arg}");
			return false;
		}
	}

	[CustomEvent("server.advert.delete")]
	public static void AdvertDelete(ExtPlayer player, int ID, string reason)
	{
		if (InboundArgs.server_advert_deleteArgs.TryParse(new object[2] { ID, reason }, out var dto, out var _))
		{
			ID = dto.A0;
			reason = dto.A1;
			TryRejectAdvert(player, ID, reason);
		}
	}

	public static bool TryRejectAdvert(ExtPlayer player, int id, string reason, Action<bool>? completed = null)
	{
		try
		{
			if (player.GetFractionId() == 15)
			{
				if (!player.IsFractionAccess(RankToAccess.Delad))
				{
					return false;
				}
			}
			else if (!CommandsAccess.CanUseCmd(player, "delad"))
			{
				return false;
			}
			reason = Main.BlockSymbols(reason ?? string.Empty).Trim();
			if (!AdvertisementModerationRows.IsValidReason(reason))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна содержать от 3 до 20 символов", 3000);
				return false;
			}
			return UpdateAnswer(player, id, reason, deleted: true, completed);
		}
		catch (Exception arg)
		{
			Log.Write($"AdvertDelete Exception: {arg}");
			return false;
		}
	}

	public static async Task<AdvertisementSubmissionStatus> AddAdvert(AdvertisementSubmission submission, CancellationToken cancellationToken)
	{
		if (!AdvertisementSubmissionStore.TryReserveRecovery())
		{
			return AdvertisementSubmissionStatus.Failed;
		}
		bool retryQueued = false;
		try
		{
			AdvertisementSubmissionStatus result = await AdvertisementSubmissionStore.SubmitAsync(submission, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			if (result == AdvertisementSubmissionStatus.Unknown)
			{
				retryQueued = AdvertisementSubmissionStore.RetryReconciliation(submission, (AdvertisementSubmissionStatus recovered) => CompleteSubmissionAsync(submission, recovered));
			}
			if (result != AdvertisementSubmissionStatus.Committed)
			{
				return result;
			}
			try
			{
				await CompleteSubmissionAsync(submission, result).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Log.Write("AddAdvert Exception: " + ex.ToString());
				retryQueued = AdvertisementSubmissionStore.RetryReconciliation(submission, (AdvertisementSubmissionStatus recovered) => CompleteSubmissionAsync(submission, recovered));
			}
			return result;
		}
		finally
		{
			if (!retryQueued)
			{
				AdvertisementSubmissionStore.ReleaseRecovery();
			}
		}
	}

	private static Task CompleteSubmissionAsync(AdvertisementSubmission submission, AdvertisementSubmissionStatus result)
	{
		return Trigger.RunOnMainThreadAsync(() =>
		{
			AdvertData advert = submission.Advert;
			int num;
			if (result == AdvertisementSubmissionStatus.Committed && !submission.ProjectionDone && !advert.Status)
			{
				num = ((!AdvertList.ContainsKey(advert.ID)) ? 1 : 0);
				if (num != 0)
				{
					AdvertList.Add(advert.ID, advert);
					submission.ProjectionDone = true;
					goto IL_0085;
				}
			}
			else
			{
				num = 0;
			}
			if (AdvertList.ContainsKey(advert.ID))
			{
				submission.ProjectionDone = true;
			}
			goto IL_0085;
			IL_0085:
			ExtPlayer extPlayer = null;
			if (Trigger.TryGetPlayerGeneration(submission.PlayerId, submission.SessionGeneration, out ExtPlayer player))
			{
				SessionData sessionData = player.GetSessionData();
				CharacterData characterData = player.GetCharacterData();
				if (sessionData != null && sessionData.IsConnect && characterData != null && characterData.UUID == submission.CharacterUuid && characterData.Sim == advert.AuthorSIM && characterData.Bank == submission.BankId && sessionData.TimingsData.NextAD == submission.ReservedCooldown)
				{
					if (result == AdvertisementSubmissionStatus.Committed)
					{
						ClientEvents.client_phone_successNews(player);
						sessionData.TimingsData.NextAD = DateTime.Now.AddMinutes(15.0);
						extPlayer = player;
					}
					else
					{
						sessionData.TimingsData.NextAD = submission.PreviousCooldown;
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подать объявление. Оплата не списана", 3000);
					}
				}
			}
			if (num == 0)
			{
				return;
			}
			GameLog.Money($"bank({submission.BankId})", "server", submission.Price, "ad");
			AddPlayer(JsonConvert.SerializeObject(advert));
			RefreshTabletEditors();
			if (extPlayer != null)
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 99999996, LangFunc.GetText(LangType.Ru, DataName.AdDone), ServerTime.NowMsk);
				NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 11);
				NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 176);
			}
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (player2.GetFractionId() == 15 && IsEditorNotificationEnabled(player2))
				{
					Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Поступило новое объявление на редактирование", 3000);
				}
			}
		}, "CompleteSubmissionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 673);
	}

	public static bool UpdateAnswer(ExtPlayer player, int repID, string response, bool deleted = false, Action<bool>? completed = null)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (characterData.AdminLVL == 0)
			{
				if (fractionMemberData == null)
				{
					return false;
				}
				if (fractionMemberData.Id != 15)
				{
					return false;
				}
				if (fractionMemberData.Rank <= 1)
				{
					AdvertTake(player, repID);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccess), 3000);
					return false;
				}
			}
			if (!AdvertList.ContainsKey(repID))
			{
				if (deleted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantFindAdNumber), 3000);
				}
				return false;
			}
			response = Main.BlockSymbols(response);
			if (deleted ? (!AdvertisementModerationRows.IsValidReason(response)) : (!AdvertisementModerationRows.IsValidText(response)))
			{
				AdvertTake(player, repID);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdMustBe150), 3000);
				return false;
			}
			AdvertData advert = AdvertList[repID];
			if (advert.Status || (!string.IsNullOrWhiteSpace(advert.Editor) && !string.Equals(advert.Editor, player.Name, StringComparison.Ordinal) && characterData.AdminLVL == 0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление уже редактирует другой сотрудник", 3000);
				return false;
			}
			if (!_publicationReady)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Хранилище публикаций недоступно. Объявление остаётся в очереди", 3000);
				return false;
			}
			DateTime closed = advert.Closed;
			DateTime closedAt = ((closed.Year > 1000) ? closed : DateTime.Now);
			string savedResponse = (deleted ? (response + LangFunc.GetText(LangType.Ru, DataName.deletedad)) : response);
			string editorName = sessionData.Name ?? "";
			string publicationJson = (deleted ? null : JsonConvert.SerializeObject(new AdvertData
			{
				ID = advert.ID,
				Author = advert.Author,
				AuthorSIM = advert.AuthorSIM,
				AD = advert.AD,
				Link = advert.Link,
				Type = advert.Type,
				IsPremium = advert.IsPremium,
				Editor = editorName,
				EditedAD = response,
				Opened = advert.Opened,
				Closed = closedAt,
				Status = true
			}));
			int editorBank = characterData.Bank;
			int editorUuid = characterData.UUID;
			int editorReward = ((!deleted) ? Convert.ToInt32((float)((advert.AD ?? "").Length / 7 * EconomyConfig.AdSymbCost) * EconomyConfig.AdEditorCost) : 0);
			if (!SavingAdverts.Add(repID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление уже сохраняется", 3000);
				return false;
			}
			advert.Closed = closedAt;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool retainAttempt = false;
				try
				{
					bool flag = ((editorReward <= 0) ? (await ApproveWithRewardAsync().ConfigureAwait(continueOnCapturedContext: false)) : (await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Bank(editorBank) }, ApproveWithRewardAsync, 5000, ct).ConfigureAwait(continueOnCapturedContext: false)));
					bool updated = flag;
					retainAttempt = true;
					bool recoveredDecision = false;
					if (!updated)
					{
						AdvertisementDecision advertisementDecision = await PublicationStore.ReadDecisionAsync(repID, ct).ConfigureAwait(continueOnCapturedContext: false);
						if (advertisementDecision != null)
						{
							editorName = advertisementDecision.Editor;
							savedResponse = advertisementDecision.Response;
							closedAt = advertisementDecision.ClosedAt;
							deleted = !advertisementDecision.HasPublication;
							updated = true;
							recoveredDecision = true;
						}
						else
						{
							retainAttempt = false;
						}
					}
					try
					{
						await RefreshPublicationCountsAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex2)
					{
						Log.Write("publication counts refresh failed type=" + ex2.GetType().Name);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						SavingAdverts.Remove(repID);
						if (!updated)
						{
							advert.Closed = new DateTime(1000, 1, 1);
							if (player.GetSessionData() != sessionData)
							{
								advert.Editor = "";
							}
							else
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить объявление. Обновите список и повторите", 3000);
							}
							RefreshTabletEditors();
							completed?.Invoke(obj: false);
						}
						else
						{
							advert.Editor = editorName;
							advert.EditedAD = savedResponse;
							advert.Closed = closedAt;
							advert.Status = true;
							Remove(repID, null, deleted);
							RefreshTabletEditors();
							if (recoveredDecision)
							{
								if (player.GetSessionData() == sessionData)
								{
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Объявление уже обработано. Загружено сохранённое решение", 3000);
								}
								completed?.Invoke(obj: false);
							}
							else
							{
								try
								{
									bool flag2 = player.GetCharacterData() == characterData && player.GetSessionData() == sessionData;
									ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(advert.Author ?? ""));
									if (!deleted)
									{
										if (flag2)
										{
											player.AddTableScore(TableTaskId.Item34);
										}
										if (extPlayer.IsCharacterData())
										{
											NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 99999996, LangFunc.GetText(LangType.Ru, DataName.AdToList, advert.Author, ChatQueueCount + NotificationQueueCount), ServerTime.NowMsk);
										}
									}
									else
									{
										if (characterData.AdminLVL != 0)
										{
											int? playerUuid = ((!(extPlayer != null) || !extPlayer.IsCharacterData()) ? ((advert.Author != null && Main.PlayerUUIDs.TryGetValue(advert.Author, out var value)) ? new int?(value) : ((int?)null)) : extPlayer.GetCharacterData()?.UUID);
											GameLog.Admin(characterData.UUID, "delAd", playerUuid);
										}
										if (extPlayer.IsCharacterData())
										{
											NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(extPlayer, 99999996, LangFunc.GetText(LangType.Ru, DataName.DelAdReason, sessionData.Name, savedResponse), ServerTime.NowMsk);
										}
									}
								}
								catch (Exception arg)
								{
									Log.Write($"Advertisement {repID} saved, notification/reward error: {arg}");
								}
								completed?.Invoke(obj: true);
							}
						}
					}, "UpdateAnswer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 827).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex3)
				{
					Exception e = ex3;
					NeptuneEvo.Debugs.Repository.Exception(e);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						SavingAdverts.Remove(repID);
						if (!retainAttempt && !(e is AdvertisementApprovalUnknownException))
						{
							advert.Closed = new DateTime(1000, 1, 1);
						}
						if (player.GetSessionData() != sessionData)
						{
							advert.Editor = "";
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить объявление. Попробуйте ещё раз", 3000);
						}
						RefreshTabletEditors();
						completed?.Invoke(obj: false);
					}, "UpdateAnswer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 886).ConfigureAwait(continueOnCapturedContext: false);
				}
				async Task<bool> ApproveWithRewardAsync()
				{
					return await PublicationStore.ApproveAsync(repID, editorName, savedResponse, closedAt, publicationJson, AdvertisementModerationRows.IsNotification(advert.Type), advert.IsPremium, ct, (editorReward <= 0) ? null : ((Func<MySqlConnection, MySqlTransaction, CancellationToken, Task>)(async (MySqlConnection connection, MySqlTransaction transaction, CancellationToken token) =>
					{
						string creditKey = $"advert:editor:{repID}:{editorUuid}";
						if (!(await EconomyLedger.EnqueueInTransaction(connection, transaction, creditKey, "bank", editorBank, editorReward, "advert_editor_reward", requireFunds: false, null, null, "cash", token).ConfigureAwait(continueOnCapturedContext: false)))
						{
							throw new InvalidOperationException("Advertisement editor reward was not accepted");
						}
					}))).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateAnswer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 787) != TaskQueueAdmitResult.Accepted)
			{
				SavingAdverts.Remove(repID);
				advert.Closed = closed;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("AddAnswer Exception: " + ex.ToString());
			return false;
		}
	}

	public static void OnDisconnect(ExtPlayer player)
	{
		ReleaseTabletAdvert(player);
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			EditorNotifications.Remove(characterData.UUID);
		}
		RefreshTabletEditors();
	}

	public static bool IsEditorNotificationEnabled(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return EditorNotifications.Contains(characterData.UUID);
		}
		return false;
	}

	public static bool SetEditorNotifications(ExtPlayer player, bool enabled)
	{
		if (player.GetFractionId() != 15 || !player.IsFractionAccess(RankToAccess.Ads))
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (enabled)
		{
			EditorNotifications.Add(characterData.UUID);
		}
		else
		{
			EditorNotifications.Remove(characterData.UUID);
		}
		return true;
	}

	public static bool TakeTabletAdvert(ExtPlayer player, int id)
	{
		if (player.GetFractionId() != 15 || !player.IsFractionAccess(RankToAccess.Ads))
		{
			return false;
		}
		if (!AdvertList.TryGetValue(id, out AdvertData value) || value.Status || SavingAdverts.Contains(id))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление больше недоступно", 3000);
			return false;
		}
		if (!string.IsNullOrWhiteSpace(value.Editor) && value.Editor != player.Name)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Объявление уже редактирует другой сотрудник", 3000);
			return false;
		}
		ReleaseTabletAdvert(player);
		value.Editor = player.Name;
		return true;
	}

	public static void ReleaseTabletAdvert(ExtPlayer player)
	{
		foreach (AdvertData value in AdvertList.Values)
		{
			if (value.Editor == player.Name && !SavingAdverts.Contains(value.ID))
			{
				value.Editor = "";
			}
		}
	}

	public static void RefreshTabletEditors()
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player.GetFractionId() == 15)
			{
				GovModuleHelpers.LoadAdvertisementAsync(player, isOrg: false);
			}
		}
	}

	private static async Task RefreshPublicationCountsAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		(int, int) tuple = await PublicationStore.CountPendingAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		Volatile.Write(ref _chatQueueCount, tuple.Item1);
		Volatile.Write(ref _notificationQueueCount, tuple.Item2);
	}

	public static void CheckCompletedAds()
	{
		NeptuneEvo.Players.Phone.News.Repository.Dell();
		if (!_publicationReady || Admin.IsServerStoping)
		{
			return;
		}
		Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			if (Interlocked.CompareExchange(ref _publishing, 1, 0) == 0)
			{
				bool changed = false;
				try
				{
					_ = 7;
					try
					{
						(int ID, DateTime Closed)[] array = await Trigger.RunOnMainThreadAsync(() => (from advert in AdvertList.Values.Where((AdvertData advert) => !advert.Status && advert.Closed.Year > 1000 && !SavingAdverts.Contains(advert.ID)).Take(4)
							select (ID: advert.ID, Closed: advert.Closed)).ToArray(), ct, "CheckCompletedAds", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 981).ConfigureAwait(continueOnCapturedContext: false);
						for (int num = 0; num < array.Length; num++)
						{
							(int ID, DateTime Closed) approval = array[num];
							using CancellationTokenSource recoveryBudget = SqlExecutionScope.CreateBudget(ct, 5000);
							AdvertisementDecision decision;
							try
							{
								decision = await PublicationStore.ReadDecisionAsync(approval.ID, recoveryBudget.Token).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (OperationCanceledException) when (ct.IsCancellationRequested)
							{
								throw;
							}
							catch (Exception ex2)
							{
								Log.Write($"Advertisement recovery pending id={approval.ID} type={ex2.GetType().Name}", nLog.Type.Warn);
								goto end_IL_019f;
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (AdvertList.TryGetValue(approval.ID, out AdvertData value) && !value.Status && !(value.Closed != approval.Closed) && !SavingAdverts.Contains(approval.ID))
								{
									if (decision == null)
									{
										value.Closed = new DateTime(1000, 1, 1);
									}
									else
									{
										value.Editor = decision.Editor;
										value.EditedAD = decision.Response;
										value.Closed = decision.ClosedAt;
										value.Status = true;
										Remove(approval.ID, null, !decision.HasPublication);
									}
									changed = true;
								}
							}, ct, "CheckCompletedAds", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 995).ConfigureAwait(continueOnCapturedContext: false);
							end_IL_019f:;
						}
						bool[] array2 = new bool[2] { false, true };
						foreach (bool flag in array2)
						{
							AdvertPublicationDelivery pending = Volatile.Read(in _pendingPublication);
							bool notifications = pending?.Notifications ?? flag;
							AdvertisementPublication advertisementPublication = pending?.Source;
							if (advertisementPublication == null)
							{
								advertisementPublication = await PublicationStore.GetNextAsync(notifications, ct).ConfigureAwait(continueOnCapturedContext: false);
							}
							AdvertisementPublication publication = advertisementPublication;
							if (publication != null)
							{
								AdvertData ad;
								try
								{
									ad = pending?.Advert ?? JsonConvert.DeserializeObject<AdvertData>(publication.PayloadJson);
									if (ad == null || ad.ID != publication.AdvertId || !AdvertisementModerationRows.IsValidText(ad.EditedAD ?? ""))
									{
										throw new InvalidOperationException("Invalid publication snapshot");
									}
								}
								catch (Exception ex3)
								{
									await PublicationStore.QuarantineAsync(publication.AdvertId, ex3.GetType().Name, ct).ConfigureAwait(continueOnCapturedContext: false);
									Log.Write($"publication id={publication.AdvertId} quarantined type={ex3.GetType().Name}", nLog.Type.Error);
									changed = true;
									continue;
								}
								await PublishAdvertAsync(publication, ad, notifications, ct).ConfigureAwait(continueOnCapturedContext: false);
								await PublicationStore.MarkPublishedAsync(publication.AdvertId, ct).ConfigureAwait(continueOnCapturedContext: false);
								await RunAdvertMainAsync(() =>
								{
									if (_pendingPublication?.Source.AdvertId == publication.AdvertId)
									{
										_pendingPublication = null;
									}
								}, ct).ConfigureAwait(continueOnCapturedContext: false);
								changed = true;
							}
						}
					}
					catch (OperationCanceledException)
					{
					}
					catch (Exception ex5)
					{
						Log.Write("publication retry pending type=" + ex5.GetType().Name, nLog.Type.Error);
					}
				}
				finally
				{
					try
					{
						await RefreshPublicationCountsAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex6)
					{
						Log.Write("publication count refresh failed type=" + ex6.GetType().Name);
					}
					Interlocked.Exchange(ref _publishing, 0);
				}
				if (changed)
				{
					await Trigger.RunOnMainThreadAsync(RefreshTabletEditors, "CheckCompletedAds", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 1051).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, "advert-publications", default, 60000, TaskQueueWorkPolicy.SingleFlightJoin, "CheckCompletedAds", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 975);
	}

	private static async Task PublishAdvertAsync(AdvertisementPublication source, AdvertData ad, bool notifications, CancellationToken ct)
	{
		AdvertPublicationDelivery delivery = null;
		await RunAdvertMainAsync(() =>
		{
			ct.ThrowIfCancellationRequested();
			bool value;
			if (_pendingPublication != null)
			{
				if (_pendingPublication.Source.AdvertId != source.AdvertId || _pendingPublication.Notifications != notifications)
				{
					throw new InvalidOperationException("Advertisement delivery source changed");
				}
				delivery = _pendingPublication;
			}
			else if (!PublishedInProcess.TryGet(ad.ID, out value))
			{
				NeptuneEvo.Players.Phone.News.Repository.AddList(ad, ad.EditedAD ?? "");
				HashSet<ExtPlayer> hashSet = new HashSet<ExtPlayer>(NeptuneEvo.Character.Repository.GetPlayers());
				delivery = new AdvertPublicationDelivery
				{
					Source = source,
					Advert = ad,
					Notifications = notifications,
					Recipients = new List<AdvertRecipient>()
				};
				if (notifications)
				{
					delivery.Payload = "Weazel News: " + ad.EditedAD + ((ad.AuthorSIM > 0) ? $" · Телефон: {ad.AuthorSIM}" : "");
					foreach (ExtPlayer item in hashSet)
					{
						delivery.Recipients.Add(CaptureAdvertRecipient(item, item, item.GetCharacterData()));
					}
				}
				else
				{
					string text = (ad.IsPremium ? "!{#f5a952}" : "!{#00CC00}");
					string text2 = (ad.IsPremium ? "!{#bf7c39}" : "!{#009900}");
					string text3 = text + ((ad.AuthorSIM >= 1) ? LangFunc.GetText(LangType.Ru, DataName.AdWithPhone, ad.EditedAD, ad.AuthorSIM) : LangFunc.GetText(LangType.Ru, DataName.Ad, ad.EditedAD));
					PushChatMessageA0Payload pushChatMessageA0Payload = new PushChatMessageA0Payload
					{
						text = text3,
						type = "adv"
					};
					if (ad.AuthorSIM >= 1)
					{
						pushChatMessageA0Payload.number = ad.AuthorSIM;
					}
					delivery.Payload = EventJson.Of(pushChatMessageA0Payload);
					delivery.Credit = text2 + LangFunc.GetText(LangType.Ru, DataName.AdRewriter, (ad.Editor ?? "").Replace('_', ' '));
					foreach (GTANetworkAPI.Player allPlayer in NAPI.Pools.GetAllPlayers())
					{
						ExtPlayer value2 = allPlayer as ExtPlayer;
						if (value2 == null)
						{
							Main.PlayerIdToEntity.TryGetValue(allPlayer.Value, out value2);
						}
						delivery.Recipients.Add(CaptureAdvertRecipient(allPlayer, value2, (value2 != null && hashSet.Contains(value2)) ? value2.GetCharacterData() : null));
					}
				}
				_pendingPublication = delivery;
			}
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
		AdvertPublicationDelivery current = delivery;
		if (current == null)
		{
			return;
		}
		while (current.Cursor < current.Recipients.Count)
		{
			await RunAdvertMainAsync(() =>
			{
				RunAdvertSlice(current.Recipients, ref current.Cursor, (AdvertRecipient recipient) =>
				{
					ct.ThrowIfCancellationRequested();
					SendAdvertRecipient(current, recipient);
				});
			}, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		await RunAdvertMainAsync(() =>
		{
			ct.ThrowIfCancellationRequested();
			if (_pendingPublication != current || current.Cursor != current.Recipients.Count)
			{
				throw new InvalidOperationException("Advertisement delivery is incomplete");
			}
			PublishedInProcess.Put(ad.ID, value: true, TimeSpan.FromDays(7.0));
		}, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static AdvertRecipient CaptureAdvertRecipient(GTANetworkAPI.Player player, ExtPlayer? characterPlayer, CharacterData? character)
	{
		SessionData sessionData = characterPlayer?.SessionData;
		return new AdvertRecipient
		{
			Player = player,
			CharacterPlayer = characterPlayer,
			Session = sessionData,
			Character = character,
			Generation = (sessionData?.SessionGeneration ?? 0)
		};
	}

	private static void SendAdvertRecipient(AdvertPublicationDelivery delivery, AdvertRecipient recipient)
	{
		Admin.LifetimeToken.ThrowIfCancellationRequested();
		if (!recipient.Player.Exists)
		{
			return;
		}
		ExtPlayer player = recipient.CharacterPlayer;
		SessionData sessionData = player?.SessionData;
		if ((player == null && Main.PlayerIdToEntity.ContainsKey(recipient.Player.Value)) || (player != null && (!Main.PlayerIdToEntity.TryGetValue(player.Value, out ExtPlayer value) || (object)value != player || sessionData != recipient.Session || (sessionData?.SessionGeneration ?? 0) != recipient.Generation || sessionData == null || !sessionData.IsConnect || sessionData.EventsRejected || sessionData.LifecycleToken.IsCancellationRequested)))
		{
			return;
		}
		DeliverAdvertRecipient(ref recipient.Stage, () =>
		{
			if (!(player == null) && recipient.Character != null && player.GetCharacterData() == recipient.Character)
			{
				SessionData? sessionData2 = player.SessionData;
				if (sessionData2 != null && sessionData2.IsConnect)
				{
					SendAdvertBody(player, delivery.Notifications, delivery.Payload);
				}
			}
		}, () =>
		{
			Admin.LifetimeToken.ThrowIfCancellationRequested();
			if (!delivery.Notifications)
			{
				recipient.Player.SendChatMessage(delivery.Credit);
			}
		});
	}

	private static void SendAdvertBody(ExtPlayer player, bool notifications, string payload, Func<ExtPlayer, string, object[], bool>? send = null)
	{
		string text = (notifications ? "notify" : "pushChatMessage");
		object[] array = ((!notifications) ? new object[1] { payload } : new object[4] { 3, 9, payload, 10000 });
		if (!(send?.Invoke(player, text, array) ?? ClientEvent.TryEventSync(player, text, array)))
		{
			throw new InvalidOperationException("Advertisement transport did not accept the body");
		}
	}

	private static void AddPlayer(string advert)
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				try
				{
					FractionMemberData fractionMemberData = player.GetFractionMemberData();
					if (fractionMemberData != null && fractionMemberData.Id == 15)
					{
						ClientEvents.client_advert_add(player, advert);
					}
				}
				catch (Exception ex)
				{
					Log.Write("AddPlayer Foreach Exception: " + ex.ToString());
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("AddPlayer Exception: " + ex2.ToString());
		}
	}

	private static void Remove(int id, ExtPlayer? player = null, bool deleteImage = true)
	{
		try
		{
			if (AdvertList.ContainsKey(id))
			{
				AdvertData advertData = AdvertList[id];
				if (deleteImage && !string.IsNullOrEmpty(advertData.Link) && advertData.Link.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
				{
					ImageDeleteHelper.DeleteImage(advertData.Link);
				}
				AdvertList.Remove(id);
			}
			if (player == null)
			{
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					try
					{
						FractionMemberData fractionMemberData = player2.GetFractionMemberData();
						if (fractionMemberData != null && fractionMemberData.Id == 15)
						{
							ClientEvents.client_advert_remove(player2, id);
						}
					}
					catch (Exception ex)
					{
						Log.Write("Remove Foreach Exception: " + ex.ToString());
					}
				}
				return;
			}
			FractionMemberData fractionMemberData2 = player.GetFractionMemberData();
			if (fractionMemberData2 != null && fractionMemberData2.Id == 15)
			{
				ClientEvents.client_advert_remove(player, id);
			}
		}
		catch (Exception ex2)
		{
			Log.Write("Remove Exception: " + ex2.ToString());
		}
	}

	[CustomEvent("server.advert.open")]
	public void openadvert(ExtPlayer player)
	{
		ClientEvents.client_advert_open(player);
	}

	[CustomEvent("server.advert.getlogs")]
	public static void getLogs(ExtPlayer player, int pageId)
	{
		if (InboundArgs.server_advert_getlogsArgs.TryParse(new object[1] { pageId }, out var dto, out var _))
		{
			pageId = dto.A0;
			if (player.IsCharacterData() && player.IsFractionAccess(RankToAccess.Ads) && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					int num = 20;
					await using ServerBD db = ServerDb.OpenMain();
					List<Advertiseds> list = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Advertised
						where v.Status == true
						orderby v.ID descending
						select v).Skip(pageId * num).Take(num));
					if (list != null && list.Count > 0)
					{
						ClientEvents.client_advert_logs(player, EventJson.Of(list.Select(ToAdvertItem).ToList()));
					}
				}
				catch (Exception ex)
				{
					Log.Write("getLogs Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "getLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\LSNews\\LsNewsSystem.cs", 1255) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("server.advert.phone")]
	public static void OnPhone(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_advert_phoneArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		try
		{
			if (player.IsCharacterData() && player.IsFractionAccess(RankToAccess.Ads))
			{
				if (!AdvertList.ContainsKey(index))
				{
					Remove(index, player);
					return;
				}
				int authorSIM = AdvertList[index].AuthorSIM;
				ClientEvents.escape(player);
				NeptuneEvo.Players.Phone.Call.Repository.OnCall(player, authorSIM);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPhone Exception: " + ex.ToString());
		}
	}

	[Command("tabs")]
	public void openAbs(ExtPlayer player)
	{
		ClientEvents.client_advert_open(player);
	}
}
