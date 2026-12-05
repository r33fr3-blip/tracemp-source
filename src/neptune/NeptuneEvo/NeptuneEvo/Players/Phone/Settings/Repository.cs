using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Call;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Messages.Models;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Settings.Models;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Settings;

public class Repository
{
	private sealed class SimChange
	{
		public ExtPlayer Player;

		public CharacterData Character;

		public SessionData Session;

		public PhoneData Phone;

		public int Uuid;

		public int PlayerId;

		public int ExpectedSim;

		public int NewSim;

		public int ItemSqlId;

		public long Generation;

		public string Location = "inventory";

		public short Slot;
	}

	private sealed class SimRefresh
	{
		public int Uuid;

		public int ExpectedSim;

		public int NewSim;
	}

	private static List<string> SoundsCall = new List<string>
	{
		"cloud/sound/iphone/calls/jingle.ogg", "cloud/sound/iphone/calls/kaby.ogg", "cloud/sound/iphone/calls/lastc.ogg", "cloud/sound/iphone/calls/mczali.ogg", "cloud/sound/iphone/calls/ngbaby.ogg", "cloud/sound/iphone/calls/call1.ogg", "cloud/sound/iphone/calls/call2.ogg", "cloud/sound/iphone/calls/beacon.ogg", "cloud/sound/iphone/calls/chimes.ogg", "cloud/sound/iphone/calls/circuit.ogg",
		"cloud/sound/iphone/calls/constellation.ogg", "cloud/sound/iphone/calls/cosmic.ogg", "cloud/sound/iphone/calls/crystals.ogg", "cloud/sound/iphone/calls/night-owl.ogg", "cloud/sound/iphone/calls/playtime.ogg", "cloud/sound/iphone/calls/presto.ogg", "cloud/sound/iphone/calls/radar.ogg", "cloud/sound/iphone/calls/radiate.ogg", "cloud/sound/iphone/calls/ripples.ogg", "cloud/sound/iphone/calls/sencha.ogg",
		"cloud/sound/iphone/calls/signal.ogg", "cloud/sound/iphone/calls/silk.ogg", "cloud/sound/iphone/calls/slow-rise.ogg", "cloud/sound/iphone/calls/stargaze.ogg", "cloud/sound/iphone/calls/summit.ogg", "cloud/sound/iphone/calls/twinkle.ogg", "cloud/sound/iphone/calls/uplift.ogg", "cloud/sound/iphone/calls/waves.ogg", "cloud/sound/iphone/calls/lida.ogg", "cloud/sound/iphone/calls/snova.ogg",
		"cloud/sound/iphone/calls/bella.ogg", "cloud/sound/iphone/calls/million.ogg", "cloud/sound/iphone/calls/astral.ogg", "cloud/sound/iphone/calls/auf.ogg", "cloud/sound/iphone/calls/pes.ogg", "cloud/sound/iphone/calls/bratva.ogg", "cloud/sound/iphone/calls/chelovek.ogg", "cloud/sound/iphone/calls/astronaut.ogg", "cloud/sound/iphone/calls/gorish.ogg", "cloud/sound/iphone/calls/dragons.ogg",
		"cloud/sound/iphone/calls/suicid.ogg", "cloud/sound/iphone/calls/toxic.ogg", "cloud/sound/iphone/calls/money.ogg", "cloud/sound/iphone/calls/everyday.ogg", "cloud/sound/iphone/calls/federico.ogg", "cloud/sound/iphone/calls/solnce.ogg", "cloud/sound/iphone/calls/allineed.ogg", "cloud/sound/iphone/calls/mama.ogg", "cloud/sound/iphone/calls/rampampam.ogg", "cloud/sound/iphone/calls/squidgame.ogg",
		"cloud/sound/iphone/calls/chick.ogg", "cloud/sound/iphone/calls/loshad.ogg", "cloud/sound/iphone/calls/bashmak.ogg", "cloud/sound/iphone/calls/mamaz.ogg", "cloud/sound/iphone/calls/dobrota.ogg", "cloud/sound/iphone/calls/sponge.ogg", "cloud/sound/iphone/calls/xanax.ogg", "cloud/sound/iphone/calls/ukraine.ogg", "cloud/sound/iphone/calls/antihype.ogg", "cloud/sound/iphone/calls/dedinsid.ogg",
		"cloud/sound/iphone/calls/kurtec.ogg", "cloud/sound/iphone/calls/minecraft.ogg", "cloud/sound/iphone/calls/fortnite.ogg", "cloud/sound/iphone/calls/bones.ogg", "cloud/sound/iphone/calls/lipsislow.ogg", "cloud/sound/iphone/calls/sponge2.ogg", "cloud/sound/iphone/calls/internal.ogg", "cloud/sound/iphone/calls/pacani.ogg", "cloud/sound/iphone/calls/dora.ogg", "cloud/sound/iphone/calls/barbiesize.ogg",
		"cloud/sound/iphone/calls/acdc.ogg", "cloud/sound/iphone/calls/stiker.ogg", "cloud/sound/iphone/calls/bmth.ogg", "cloud/sound/iphone/calls/lada.ogg", "cloud/sound/iphone/calls/zakat.ogg", "cloud/sound/iphone/calls/drug.ogg", "cloud/sound/iphone/calls/yaneznayu.ogg", "cloud/sound/iphone/calls/batarejka.ogg", "cloud/sound/iphone/calls/nalune.ogg", "cloud/sound/iphone/calls/run.ogg",
		"cloud/sound/iphone/calls/queen.ogg", "cloud/sound/iphone/calls/yunglean.ogg", "cloud/sound/iphone/calls/aomine.ogg", "cloud/sound/iphone/calls/kish.ogg", "cloud/sound/iphone/calls/shipu4ka.ogg", "cloud/sound/iphone/calls/myatoy.ogg", "cloud/sound/iphone/calls/romashki.ogg", "cloud/sound/iphone/calls/leto.ogg", "cloud/sound/iphone/calls/spal.ogg", "cloud/sound/iphone/calls/malchik.ogg",
		"cloud/sound/iphone/calls/3x3.ogg", "cloud/sound/iphone/calls/milliontape.ogg", "cloud/sound/iphone/calls/gorodpod.ogg", "cloud/sound/iphone/calls/zvezda.ogg", "cloud/sound/iphone/calls/show.ogg", "cloud/sound/iphone/calls/daleko.ogg", "cloud/sound/iphone/calls/horosho.ogg", "cloud/sound/iphone/calls/chuvst.ogg", "cloud/sound/iphone/calls/industr.ogg", "cloud/sound/iphone/calls/abcdefu.ogg",
		"cloud/sound/iphone/calls/reshu.ogg", "cloud/sound/iphone/calls/arizona.ogg", "cloud/sound/iphone/calls/nihao.ogg", "cloud/sound/iphone/calls/err.ogg", "cloud/sound/iphone/calls/99mar.ogg", "cloud/sound/iphone/calls/99pr.ogg", "cloud/sound/iphone/calls/babyw.ogg"
	};

	public const string RingtoneLocalId = "phone_ringtone";

	private static List<string> SoundsNotify = new List<string>
	{
		"cloud/sound/iphone/notify/aurora.ogg", "cloud/sound/iphone/notify/chord.ogg", "cloud/sound/iphone/notify/bamboo.ogg", "cloud/sound/iphone/notify/circles.ogg", "cloud/sound/iphone/notify/complete.ogg", "cloud/sound/iphone/notify/hello.ogg", "cloud/sound/iphone/notify/input.ogg", "cloud/sound/iphone/notify/keys.ogg", "cloud/sound/iphone/notify/note.ogg", "cloud/sound/iphone/notify/popcorn.ogg",
		"cloud/sound/iphone/notify/synth.ogg", "cloud/sound/iphone/notify/t1.ogg", "cloud/sound/iphone/notify/t2.ogg"
	};

	private const string SimEffectPrefix = "phone:sim:refresh:";

	public static void OnRemoveSim(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData == null || sessionData == null)
		{
			return;
		}
		if (characterData.Sim == -1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сим карта не вставлена", 3000);
			return;
		}
		SimChange request = CaptureSimChange(player, characterData, sessionData, -1, 0, "inventory", -1);
		if (request != null && Trigger.SetDefaultTask((CancellationToken ct) => RunSimChangeAsync(request, ct), request.PlayerId, sessionData.LifecycleToken, 0, TaskQueueWorkPolicy.ExecuteAll, "OnRemoveSim", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.cs", 32) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static bool IsAir(SettingsData settings)
	{
		return settings?.IsAir ?? true;
	}

	public static void OnUpdateAvatar(ExtPlayer player, string avatar)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			phoneData.Settings.Avatar = avatar;
		}
	}

	public static void OnUpdateWallpaper(ExtPlayer player, string wallpaper)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			phoneData.Settings.Wallpaper = wallpaper;
		}
	}

	public static void OnUpdateAir(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData == null || phoneData.Settings == null)
		{
			return;
		}
		if (phoneData.Settings.IsAirAntiFlood > DateTime.Now)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Авиа режим можно менять раз в 5 минут", 3000);
			ClientEvents.client_phone_settings_init(player, JsonConvert.SerializeObject(phoneData.Settings));
			return;
		}
		phoneData.Settings.IsAirAntiFlood = DateTime.Now.AddMinutes(5.0);
		phoneData.Settings.IsAir = !phoneData.Settings.IsAir;
		ClientEvents.client_phone_settings_init(player, JsonConvert.SerializeObject(phoneData.Settings));
		if (phoneData.Settings.IsAir)
		{
			List<PhoneMessageListData> phoneMessages = new List<PhoneMessageListData>();
			ClientEvents.client_phone_initMessages(player, NeptuneEvo.Players.Phone.Repository.MessagesJson(phoneMessages));
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uuid = characterData.UUID;
			int sim = characterData.Sim;
			int playerId = player.Value;
			int generation = player.SessionData?.SessionGeneration ?? 0;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					string messagesJson = NeptuneEvo.Players.Phone.Repository.MessagesJson(await NeptuneEvo.Players.Phone.Messages.Repository.Load(db, uuid, sim, ct).ConfigureAwait(continueOnCapturedContext: false));
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetCharacterData() == characterData && characterData.UUID == uuid && characterData.Sim == sim && player2.getPhoneData() == phoneData && !IsAir(phoneData.Settings))
						{
							ClientEvents.client_phone_initMessages(player2, messagesJson);
						}
					}, ct, "OnUpdateAir", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.cs", 102).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnUpdateAir", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.cs", 94) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void OnUpdateForbesVisible(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			PhoneData phoneData = player.getPhoneData();
			if (phoneData != null && phoneData.Settings != null)
			{
				phoneData.Settings.ForbesVisible = !phoneData.Settings.ForbesVisible;
				characterData.IsForbesShow = phoneData.Settings.ForbesVisible;
				ClientEvents.phone_notify(player, 101, "Статус приватности Forbes изменится со следующим обновлением ТОПа.", 5);
			}
		}
	}

	public static void OnUpdateBellId(ExtPlayer player, int bellId)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			phoneData.Settings.BellId = bellId;
		}
	}

	public static void OnUpdateSmsId(ExtPlayer player, int smsId)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			phoneData.Settings.SmsId = smsId;
		}
	}

	public static string RingtoneNearId(ExtPlayer player)
	{
		return $"phone_ringtone_near_{player.Value}";
	}

	public static void PlayCall(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			int num = phoneData.Settings.BellId;
			if (num < 0 || num >= SoundsCall.Count)
			{
				num = 0;
			}
			string sound = SoundsCall[num];
			Sounds.PlayLocal(player, sound, new SoundData
			{
				id = "phone_ringtone",
				volume = 0.15,
				loop = true,
				looped = true
			});
			Sounds.PlayPlayer3d(player, sound, new SoundData
			{
				id = RingtoneNearId(player),
				volume = 0.15,
				loop = true,
				looped = true
			});
		}
	}

	public static void StopCall(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			Sounds.StopById(player, "phone_ringtone");
			Sounds.StopById(player, RingtoneNearId(player), 15f, notifyNearby: true);
		}
	}

	public static void PlayNotify(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.Settings != null)
		{
			Sounds.PlaySelfAndNearby(player, SoundsNotify[phoneData.Settings.SmsId], new SoundData
			{
				volume = 0.25
			});
		}
	}

	public static void RegisterSimEffects()
	{
		EconomyEffects.Register("phone:sim:refresh:", async (string? payload) =>
		{
			SimRefresh simRefresh = JsonConvert.DeserializeObject<SimRefresh>(payload ?? "null");
			if (simRefresh == null || simRefresh.Uuid <= 0 || (simRefresh.ExpectedSim != -1 && simRefresh.ExpectedSim <= 0) || (simRefresh.NewSim != -1 && simRefresh.NewSim <= 0))
			{
				throw new ArgumentException("Invalid SIM effect recipient");
			}
			await RefreshSimAsync(simRefresh.Uuid, simRefresh.ExpectedSim, simRefresh.NewSim, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static SimChange? CaptureSimChange(ExtPlayer player, CharacterData character, SessionData session, int newSim, int itemSqlId, string location, int slot)
	{
		if (Admin.IsServerStoping || player.GetCharacterData() != character || player.GetSessionData() != session || character.UUID <= 0 || !session.LoggedIn || session.EventsRejected || newSim == character.Sim || newSim == character.UUID)
		{
			return null;
		}
		PhoneData phoneData = player.getPhoneData();
		if (phoneData?.Settings == null)
		{
			return null;
		}
		if (Volatile.Read(in phoneData.SimChanging) != 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дождитесь завершения смены сим-карты", 3000);
			return null;
		}
		if (newSim != -1)
		{
			if (newSim <= 0 || itemSqlId <= 0 || location != "inventory" || slot < 0 || slot >= 35)
			{
				return null;
			}
			if (phoneData.Settings.SimUpdateAntiFlood > DateTime.Now)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сим карту можно менять раз в 5 минут", 3000);
				return null;
			}
		}
		return new SimChange
		{
			Player = player,
			Character = character,
			Session = session,
			Phone = phoneData,
			Uuid = character.UUID,
			PlayerId = player.Value,
			Generation = session.SessionGeneration,
			ExpectedSim = character.Sim,
			NewSim = newSim,
			ItemSqlId = itemSqlId,
			Location = location,
			Slot = (short)slot
		};
	}

	private static bool IsSimSourceCurrent(SimChange request)
	{
		if (Trigger.TryGetPlayerGeneration(request.PlayerId, request.Generation, out ExtPlayer player) && (object)player == request.Player && player.GetCharacterData() == request.Character && player.GetSessionData() == request.Session && player.getPhoneData() == request.Phone && request.Character.UUID == request.Uuid && request.Character.Sim == request.ExpectedSim && request.Session.LoggedIn)
		{
			return !request.Session.EventsRejected;
		}
		return false;
	}

	public static async Task<bool> OnAddSimAsync(ExtPlayer player, CharacterData character, SessionData session, int newSim, int itemSqlId, string location, int slot)
	{
		SimChange simChange = await Trigger.RunOnMainThreadAsync(() => CaptureSimChange(player, character, session, newSim, itemSqlId, location, slot), "OnAddSimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 96).ConfigureAwait(continueOnCapturedContext: false);
		bool flag = simChange != null;
		if (flag)
		{
			flag = await RunSimChangeAsync(simChange, session.LifecycleToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		return flag;
	}

	private static async Task<bool> RunSimChangeAsync(SimChange request, CancellationToken ct)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			if (!(await Trigger.RunOnMainThreadAsync(() => IsSimSourceCurrent(request) && Interlocked.CompareExchange(ref request.Phone.SimChanging, 1, 0) == 0, ct, "RunSimChangeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 106).ConfigureAwait(continueOnCapturedContext: false)))
			{
				return false;
			}
			try
			{
				string key = "phone:sim:" + Guid.NewGuid().ToString("N");
				List<string> list = new List<string>
				{
					InventoryWriteChannel.BagKey("char_" + request.Uuid),
					EconomyWriteCoordinator.Character(request.Uuid)
				};
				if (request.NewSim > 0)
				{
					list.Add("sim:" + request.NewSim);
				}
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "sim_change", request.Uuid, list, async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					CancellationToken token = SqlExecutionScope.CurrentToken;
					if (!(await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!IsSimSourceCurrent(request))
						{
							return false;
						}
						if (request.NewSim == -1)
						{
							return true;
						}
						InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(request.Player, request.Location, request.Slot);
						if (itemData != null && itemData.SqlId == request.ItemSqlId && itemData.ItemId == ItemId.SimCard && !itemData.Locked)
						{
							ItemsTrade? itemsTrade = request.Session.ItemsTrade;
							if (itemsTrade == null)
							{
								return true;
							}
							return !itemsTrade.IsSqlReserved(itemData.SqlId);
						}
						return false;
					}, token, "RunSimChangeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 119).ConfigureAwait(continueOnCapturedContext: false)))
					{
						throw new InventoryPlanFailedException("source_changed", "SIM change source changed");
					}
					await SqlTransactionTables.RequireInnoDbAsync(connection, tx, token, "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
					List<ItemLedger.MutationSnap> snaps = await SimChangeStore.ChangeInTransactionAsync(connection, tx, request.Uuid, request.ExpectedSim, request.NewSim, request.ItemSqlId, request.Location, request.Slot).ConfigureAwait(continueOnCapturedContext: false);
					await EconomyEffects.EnqueueInTransaction(connection, tx, "phone", key, "phone:sim:refresh:" + key, JsonConvert.SerializeObject(new SimRefresh
					{
						Uuid = request.Uuid,
						ExpectedSim = request.ExpectedSim,
						NewSim = request.NewSim
					})).ConfigureAwait(continueOnCapturedContext: false);
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, JsonConvert.SerializeObject(new { request.Uuid, request.ExpectedSim, request.NewSim, request.ItemSqlId, request.Location, request.Slot }), recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await RefreshSimAsync(request.Uuid, request.ExpectedSim, request.NewSim, ct).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(request.PlayerId, request.Generation, out ExtPlayer player) && player.GetCharacterData() == request.Character && player.getPhoneData() == request.Phone)
					{
						if (!result.Ok)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (result.Error == "no_free_slot") ? "Нет места в инвентаре" : "Не удалось сменить сим-карту, попробуйте ещё раз", 3000);
						}
						else
						{
							if (request.NewSim != -1)
							{
								request.Phone.Settings.SimUpdateAntiFlood = DateTime.Now.AddMinutes(5.0);
							}
							ExtPlayer player2 = player;
							string msg = ((request.NewSim == -1) ? "Сим-карта извлечена." : ((request.ExpectedSim == -1) ? "Сим-карта установлена." : "Сим-карта была заменена."));
							Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, msg, 3000);
							NeptuneEvo.Chars.Repository.ItemsClose(player, Event: true);
						}
					}
				}, ct, "RunSimChangeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 146).ConfigureAwait(continueOnCapturedContext: false);
				return result.Ok;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				return false;
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				return false;
			}
			finally
			{
				Interlocked.Exchange(ref request.Phone.SimChanging, 0);
			}
		}
	}

	private static async Task RefreshSimAsync(int uuid, int expectedSim, int newSim, CancellationToken ct)
	{
		await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			(ExtPlayer Player, int PlayerId, CharacterData Character, SessionData Session, PhoneData Phone, int Generation) source = await Trigger.RunOnMainThreadAsync(() =>
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				return (Player: playerByUUID, PlayerId: playerByUUID?.Value ?? (-1), Character: ((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null, Session: ((object)playerByUUID != null) ? playerByUUID.GetSessionData() : null, Phone: ((object)playerByUUID != null) ? playerByUUID.getPhoneData() : null, Generation: (playerByUUID?.SessionData?.SessionGeneration).GetValueOrDefault());
			}, ct, "RefreshSimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 179).ConfigureAwait(continueOnCapturedContext: false);
			await using ServerBD db = ServerDb.OpenMain();
			int sim = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from row in db.Characters
				where row.Uuid == uuid
				select new { row.Sim }, ct).ConfigureAwait(continueOnCapturedContext: false))?.Sim ?? (-1);
			List<PhoneMessageListData> list = ((sim != -1 && source.Phone != null) ? (await NeptuneEvo.Players.Phone.Messages.Repository.Load(db, uuid, sim, ct).ConfigureAwait(continueOnCapturedContext: false)) : new List<PhoneMessageListData>());
			List<PhoneMessageListData> phoneMessages = list;
			string messagesJson = NeptuneEvo.Players.Phone.Repository.MessagesJson(phoneMessages);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (expectedSim != sim)
				{
					((ICollection<KeyValuePair<int, int>>)Main.SimCards).Remove(new KeyValuePair<int, int>(expectedSim, uuid));
				}
				if (newSim != sim)
				{
					((ICollection<KeyValuePair<int, int>>)Main.SimCards).Remove(new KeyValuePair<int, int>(newSim, uuid));
				}
				if (sim > 0)
				{
					Main.SimCards[sim] = uuid;
					NeptuneEvo.Players.Phone.Sim.Repository.Add(sim);
				}
				CharacterData item = source.Character;
				if (item != null && item.UUID == uuid && source.Session != null && source.Phone != null && Trigger.TryGetPlayerGeneration(source.PlayerId, source.Generation, out ExtPlayer player) && player.GetCharacterData() == source.Character && player.GetSessionData() == source.Session && player.getPhoneData() == source.Phone)
				{
					int sim2 = source.Character.Sim;
					if (sim2 != sim)
					{
						if (source.Phone.Call != null)
						{
							NeptuneEvo.Players.Phone.Call.Repository.OnPut(player);
						}
						((ICollection<KeyValuePair<int, int>>)Main.SimCards).Remove(new KeyValuePair<int, int>(sim2, uuid));
						source.Character.Sim = sim;
						source.Phone.SelectedNumber = -1;
						source.Phone.DeliveredMessageIds.Clear();
						source.Phone.MessagesList.Clear();
						if (sim > 0)
						{
							Zdobich.TryComplete(player, zdobich_quests.SimCard);
						}
					}
					ClientEvents.client_charStore_Sim(player, sim);
					ClientEvents.client_phone_initMessages(player, IsAir(source.Phone.Settings) ? NeptuneEvo.Players.Phone.Repository.MessagesJson(new List<PhoneMessageListData>()) : messagesJson);
				}
			}, ct, "RefreshSimAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Settings\\Repository.Sim.cs", 192).ConfigureAwait(continueOnCapturedContext: false);
		}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
	}
}
