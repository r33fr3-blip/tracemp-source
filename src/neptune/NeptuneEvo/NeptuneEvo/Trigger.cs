using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem.Pet;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Voice;
using NeptuneEvo.World;
using Redage.SDK;

namespace NeptuneEvo;

public class Trigger : Script
{
	private struct ClientEventInRangePending
	{
		public Vector3 Pos;

		public float Range;

		public string EventName;

		public object[] Args;
	}

	private static readonly BoundedPendingQueue<ClientEventInRangePending> ClientEventInRangePendingQueue = new BoundedPendingQueue<ClientEventInRangePending>(8192, (ClientEventInRangePending item) => 128 + (long)(item.EventName?.Length ?? 0) * 2L + ((item.Args == null) ? 0 : item.Args.Sum((object arg) => (!(arg is string text)) ? ((!(arg is byte[] array)) ? 64 : array.LongLength) : ((long)text.Length * 2L))), 33554432L);

	private static readonly RetryingMainDrain RangeEventDrain = new RetryingMainDrain("client-event-in-range-flush", () => !ClientEventInRangePendingQueue.IsEmpty, FlushClientEventInRangeBatch);

	[ThreadStatic]
	private static int _mainExecDepth;

	public static string RangeQueueMetrics => $"rangePending={ClientEventInRangePendingQueue.Count} rangeBytes={ClientEventInRangePendingQueue.EstimatedBytes} rangeRejected={ClientEventInRangePendingQueue.RejectedCount} rangeScheduleRejected={RangeEventDrain.RejectedCount}";

	public static bool IsRageMainThread => MainThreadGuard.IsRageMainThread;

	public static bool IsDispatcherContext
	{
		get
		{
			if (_mainExecDepth <= 0)
			{
				return MainThreadGuard.IsDispatcherContext;
			}
			return true;
		}
	}

	public static bool IsOnMainThread
	{
		get
		{
			if (!IsRageMainThread)
			{
				return IsDispatcherContext;
			}
			return true;
		}
	}

	private static void RunForPlayerOnMain(ExtPlayer player, string id, Action<ExtPlayer> action, bool allowDuringDrain = false)
	{
		if (player == null || action == null)
		{
			return;
		}
		SessionData sessionData = player.SessionData;
		if (sessionData != null && !sessionData.IsConnect)
		{
			return;
		}
		if (IsOnMainThread && (allowDuringDrain || !MainThreadDispatcher.IsDraining))
		{
			action(player);
			return;
		}
		int playerId = player.Value;
		if (sessionData != null)
		{
			int generation = sessionData.SessionGeneration;
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				if (TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
				{
					action(player2);
				}
			}, id);
			return;
		}
		MainThreadDispatcher.EnqueueCritical(() =>
		{
			if (TryGetPlayerHandle(playerId, out ExtPlayer player2))
			{
				SessionData sessionData2 = player2.SessionData;
				if (sessionData2 == null || sessionData2.IsConnect)
				{
					action(player2);
				}
			}
		}, id);
	}

	public static void SendChatMessage(ExtPlayer player, string message)
	{
		try
		{
			RunForPlayerOnMain(player, "SendChatMessage", (ExtPlayer live) =>
			{
				live.SendChatMessage(message);
			});
		}
		catch (Exception ex)
		{
			Main.Log.Write("SendChatMessage Exception: " + ex.ToString());
		}
	}

	public static void SendChatMessage(ExtPlayer player, PushChatMessageA0Payload message)
	{
		try
		{
			if (!(player == null) && message != null && !string.IsNullOrEmpty(message.text))
			{
				string payload = EventJson.Of(message);
				RunForPlayerOnMain(player, "SendChatMessage:meta", (ExtPlayer live) =>
				{
					ClientEvents.pushChatMessage(live, payload);
				});
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write("SendChatMessage meta Exception: " + ex.ToString());
		}
	}

	public static void SendChatMessageToPlayers(IEnumerable<ExtPlayer> players, PushChatMessageA0Payload message)
	{
		try
		{
			if (players == null || message == null || string.IsNullOrEmpty(message.text))
			{
				return;
			}
			string payload = EventJson.Of(message);
			foreach (ExtPlayer player in players)
			{
				RunForPlayerOnMain(player, "SendChatMessageToPlayers", (ExtPlayer live) =>
				{
					ClientEvents.pushChatMessage(live, payload);
				});
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write("SendChatMessageToPlayers Exception: " + ex.ToString());
		}
	}

	public static void Kick(ExtPlayer player)
	{
		try
		{
			RunForPlayerOnMain(player, "Kick", (ExtPlayer live) =>
			{
				live.Kick();
			});
		}
		catch (Exception ex)
		{
			Main.Log.Write("Kick Exception: " + ex.ToString());
		}
	}

	public static void SetSharedData(Entity entity, string key, object value)
	{
		try
		{
			if (IsOnMainThread)
			{
				if (!(entity == null) && entity.Exists)
				{
					entity.SetSharedData(key, value);
				}
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					if (!(entity == null) && entity.Exists)
					{
						entity.SetSharedData(key, value);
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("SetSharedData Task Exception: " + ex2.ToString());
				}
			}, "SetSharedData");
		}
		catch (Exception ex)
		{
			Main.Log.Write("SetSharedData Exception: " + ex.ToString());
		}
	}

	public static void PlayAnimation(ExtPlayer player, string animDict, string animName, int flag, bool share = true, string? attachmentName = null, bool forceReplay = false)
	{
		try
		{
			string animUse = (forceReplay ? $"{animDict}|{animName}|{flag}|{attachmentName}|{Environment.TickCount}" : $"{animDict}|{animName}|{flag}|{attachmentName}");
			RunForPlayerOnMain(player, "PlayAnimation", (ExtPlayer live) =>
			{
				if (!string.IsNullOrEmpty(live.GetSessionData()?.TimersData.TimedUseAnimTimer))
				{
					CancelTimedUseAnimation(live);
				}
				live.SetSharedData("ANIM_USE", animUse);
			}, allowDuringDrain: true);
		}
		catch (Exception ex)
		{
			Main.Log.Write("PlayAnimation Exception: " + ex.ToString());
		}
	}

	public static void TaskPlayAnim(ExtPlayer player, string animDict, string animName, int flag = 3, bool clearTasks = false, string? attachmentName = null)
	{
		try
		{
			RunForPlayerOnMain(player, "TaskPlayAnim", (ExtPlayer live) =>
			{
				SessionData sessionData = live.GetSessionData();
				if (sessionData == null || sessionData.IsConnect)
				{
					if (!string.IsNullOrEmpty(sessionData?.TimersData.TimedUseAnimTimer))
					{
						CancelTimedUseAnimation(live);
					}
					Main.OnAntiAnim(live);
					ClientEventInRange(live.Position, 80f, "taskPlayAnim", live, animDict, animName, flag, clearTasks, attachmentName ?? "");
				}
			});
		}
		catch (Exception ex)
		{
			Main.Log.Write("PlayAllAnimation Exception: " + ex.ToString());
		}
	}

	public static bool IsUpperBodyFlag(int flag)
	{
		if (flag != 48 && flag != 49 && flag != 50)
		{
			return flag == 51;
		}
		return true;
	}

	public static void StopAnimation(ExtPlayer player, bool force = true)
	{
		try
		{
			RunForPlayerOnMain(player, "StopAnimation", (ExtPlayer live) =>
			{
				SessionData sessionData = live.GetSessionData();
				if (!string.IsNullOrEmpty(sessionData?.TimersData.TimedUseAnimTimer))
				{
					CancelTimedUseAnimation(live);
				}
				else
				{
					live.SetSharedData("ANIM_USE", "null");
					live.SetSharedData("AnimToKey", "");
					if (sessionData == null || (!sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying))
					{
						Sounds.Stop3d(live);
					}
					BasicSync.DetachObject(live);
				}
			}, allowDuringDrain: true);
		}
		catch (Exception ex)
		{
			Main.Log.Write("StopAnimation Exception: " + ex.ToString());
		}
	}

	public static void PlayTimedUseAnimation(ExtPlayer player, string animDict, string animName, int flag, int durationMs, Action? onCleanup = null, string? attachmentName = null, bool skipPlayIfInVehicle = false, Action? onCancel = null, bool waitForClientStart = false)
	{
		try
		{
			RunForPlayerOnMain(player, "PlayTimedUseAnimation", (ExtPlayer live) =>
			{
				SessionData sessionData = live.GetSessionData();
				int gen;
				int playerId;
				int generation;
				CharacterData character;
				if (sessionData != null && sessionData.IsConnect)
				{
					if (!string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
					{
						CancelTimedUseAnimation(live);
					}
					sessionData.TimedUseAnimGeneration++;
					gen = sessionData.TimedUseAnimGeneration;
					Main.OnAntiAnim(live);
					playerId = live.Value;
					generation = sessionData.SessionGeneration;
					character = live.GetCharacterData();
					sessionData.TimedUseAnimCancel = onCancel;
					string token = (waitForClientStart ? Guid.NewGuid().ToString("N") : null);
					string value = string.Format("{0}|{1}|{2}|{3}{4}", animDict, animName, flag, attachmentName, (token == null) ? "" : ("|" + token));
					if (!waitForClientStart && (!skipPlayIfInVehicle || !live.IsInVehicle))
					{
						live.SetSharedData("ANIM_USE", value);
					}
					sessionData.TimedUseAnimReady = null;
					if (waitForClientStart)
					{
						sessionData.TimedUseAnimReady = (string readyToken, bool started) =>
						{
							if (string.Equals(token, readyToken, StringComparison.Ordinal) && TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == sessionData && sessionData.TimedUseAnimGeneration == gen)
							{
								if (!started || character != player2.GetCharacterData() || player2.IsInVehicle || sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.CuffedData.Cuffed)
								{
									CancelTimedUseAnimation(player2);
								}
								else
								{
									sessionData.TimedUseAnimReady = null;
									string timedUseAnimTimer = sessionData.TimersData.TimedUseAnimTimer;
									if (!string.IsNullOrEmpty(timedUseAnimTimer))
									{
										Timers.Stop(timedUseAnimTimer);
									}
									sessionData.TimersData.TimedUseAnimTimer = Timers.StartOnce(Math.Max(0, durationMs), Finish, isnapitask: true, "PlayTimedUseAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 337);
									if (string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
									{
										CancelTimedUseAnimation(player2);
									}
								}
							}
						};
						sessionData.TimersData.TimedUseAnimTimer = Timers.StartOnce(10000, () =>
						{
							if (TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() == sessionData && sessionData.TimedUseAnimGeneration == gen && sessionData.TimedUseAnimReady != null)
							{
								CancelTimedUseAnimation(player2);
							}
						}, isnapitask: true, "PlayTimedUseAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 340);
					}
					else
					{
						sessionData.TimersData.TimedUseAnimTimer = Timers.StartOnce(Math.Max(0, durationMs), Finish, isnapitask: true, "PlayTimedUseAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 348);
					}
					if (string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
					{
						CancelTimedUseAnimation(live);
					}
					else if (waitForClientStart && (!skipPlayIfInVehicle || !live.IsInVehicle))
					{
						live.SetSharedData("ANIM_USE", value);
					}
				}
				void Finish()
				{
					try
					{
						if (TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							SessionData sessionData2 = player2.GetSessionData();
							if (sessionData2 != null && sessionData2 == sessionData && sessionData2.TimedUseAnimGeneration == gen)
							{
								sessionData2.TimersData.TimedUseAnimTimer = null;
								sessionData2.TimedUseAnimCancel = null;
								sessionData2.TimedUseAnimReady = null;
								if (character != player2.GetCharacterData())
								{
									onCancel?.Invoke();
								}
								else
								{
									CompleteTimedUseAnimation(player2, onCleanup);
								}
							}
						}
					}
					catch (Exception arg2)
					{
						Main.Log.Write($"PlayTimedUseAnimation Task Exception: {arg2}");
					}
				}
			}, allowDuringDrain: true);
		}
		catch (Exception arg)
		{
			if (onCancel != null)
			{
				if (player != null && (object)player.GetSessionData()?.TimedUseAnimCancel == onCancel)
				{
					CancelTimedUseAnimation(player);
				}
				else
				{
					onCancel();
				}
			}
			Main.Log.Write($"PlayTimedUseAnimation Exception: {arg}");
		}
	}

	public static void TimedUseAnimationReady(ExtPlayer player, string token, bool started)
	{
		if (token != null && token.Length == 32)
		{
			RunForPlayerOnMain(player, "TimedUseReady", (ExtPlayer live) =>
			{
				live.GetSessionData()?.TimedUseAnimReady?.Invoke(token, started);
			});
		}
	}

	public static void CancelTimedUseAnimation(ExtPlayer player, Action? onCleanup = null)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			Action onCancel = sessionData.TimedUseAnimCancel;
			sessionData.TimedUseAnimCancel = null;
			sessionData.TimedUseAnimReady = null;
			sessionData.TimedUseAnimGeneration++;
			if (!string.IsNullOrEmpty(sessionData.TimersData.TimedUseAnimTimer))
			{
				Timers.Stop(sessionData.TimersData.TimedUseAnimTimer);
				sessionData.TimersData.TimedUseAnimTimer = null;
			}
			CompleteTimedUseAnimation(player, () =>
			{
				try
				{
					onCancel?.Invoke();
				}
				finally
				{
					onCleanup?.Invoke();
				}
			});
		}
		catch (Exception arg)
		{
			Main.Log.Write($"CancelTimedUseAnimation Exception: {arg}");
		}
	}

	private static void CompleteTimedUseAnimation(ExtPlayer player, Action? onCleanup)
	{
		try
		{
			try
			{
				if (!(player != null))
				{
					return;
				}
				StopAnimation(player);
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					if (player.IsCharacterData())
					{
						Main.OffAntiAnim(player);
					}
					else
					{
						sessionData.AntiAnimDown = false;
					}
				}
			}
			finally
			{
				onCleanup?.Invoke();
			}
		}
		catch (Exception arg)
		{
			Main.Log.Write($"CompleteTimedUseAnimation Exception: {arg}");
		}
	}

	public static void StopUpperBodyAnimation(ExtPlayer player, string animDict, string animName, int flag = 49)
	{
		try
		{
			RunForPlayerOnMain(player, "StopUpperBodyAnimation", (ExtPlayer live) =>
			{
				string sharedData = Main.GetSharedData<string>(live, "ANIM_USE");
				if (sharedData != null && sharedData.StartsWith($"{animDict}|{animName}|{flag}|", StringComparison.Ordinal))
				{
					StopAnimation(live);
				}
			}, allowDuringDrain: true);
		}
		catch (Exception ex)
		{
			Main.Log.Write("StopUpperBodyAnimation Exception: " + ex.ToString());
		}
	}

	public static void Position(ExtPlayer player, Vector3 pos)
	{
		try
		{
			RunForPlayerOnMain(player, "PlayerPosition", (ExtPlayer live) =>
			{
				TeleportDetectMonitor.SetEntityPositionWithReset(live, pos);
			});
		}
		catch (Exception ex)
		{
			Main.Log.Write("Player Position Exception: " + ex.ToString());
		}
	}

	public static void Position(ExtVehicle vehicle, Vector3 pos)
	{
		try
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				if (!(vehicle == null))
				{
					VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(vehicle);
					vehicle.Position = pos;
					VehicleSlapperDetectMonitor.AfterServerMovedVehicle(vehicle);
				}
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					if (!(vehicle == null))
					{
						VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(vehicle);
						vehicle.Position = pos;
						VehicleSlapperDetectMonitor.AfterServerMovedVehicle(vehicle);
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("Vehicle Position Task Exception: " + ex2.ToString());
				}
			}, "VehiclePosition");
		}
		catch (Exception ex)
		{
			Main.Log.Write("Vehicle Position Exception: " + ex.ToString());
		}
	}

	public static void SendToAdmins(int minLVL, string message, byte soundnotify = 0)
	{
		try
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
				{
					CharacterData characterData = item.GetCharacterData();
					if (characterData != null && characterData.AdminLVL >= minLVL)
					{
						item.SendChatMessage(message);
					}
				}
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					foreach (ExtPlayer item2 in Main.GetAllAdminsOnlineSnapshot())
					{
						CharacterData characterData2 = item2.GetCharacterData();
						if (characterData2 != null && characterData2.AdminLVL >= minLVL)
						{
							item2.SendChatMessage(message);
						}
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("SendToAdmins Task Exception: " + ex2.ToString());
				}
			}, "SendPunishment");
		}
		catch (Exception ex)
		{
			Main.Log.Write("SendToAdmins Exception: " + ex.ToString());
		}
	}

	public static void SendPunishment(string message, ExtPlayer? target = null)
	{
		int targetId;
		long targetGen;
		bool targetRequireGeneration;
		try
		{
			targetId = -1;
			targetGen = 0L;
			targetRequireGeneration = false;
			if (target != null)
			{
				targetId = target.Value;
				SessionData sessionData = target.SessionData;
				if (sessionData != null)
				{
					targetGen = sessionData.SessionGeneration;
					targetRequireGeneration = true;
				}
			}
			if (Thread.CurrentThread.Name == "Main")
			{
				Broadcast();
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					Broadcast();
				}
				catch (Exception ex2)
				{
					Main.Log.Write("SendPunishment Task Exception: " + ex2.ToString());
				}
			}, "SendPunishment");
		}
		catch (Exception ex)
		{
			Main.Log.Write("SendPunishment Exception: " + ex.ToString());
		}
		void Broadcast()
		{
			ExtPlayer extPlayer = null;
			if (targetId >= 0 && TryResolvePlayer(targetId, targetGen, targetRequireGeneration, out ExtPlayer player))
			{
				extPlayer = player;
			}
			if (extPlayer != null)
			{
				extPlayer.SendChatMessage(message);
			}
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				SessionData sessionData2 = player2.GetSessionData();
				if (sessionData2 != null)
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null && (!(extPlayer != null) || !(extPlayer == player2)) && (characterData.AdminLVL >= 1 || sessionData2.Punishments))
					{
						player2.SendChatMessage(message);
					}
				}
			}
		}
	}

	public static async Task ClientEventAsync(ExtPlayer player, string eventName, params object[] args)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		SessionData sessionData = player.SessionData;
		int generation = sessionData?.SessionGeneration ?? 0;
		bool requireGeneration = sessionData != null;
		await RunOnMainThreadAsync(() =>
		{
			if (TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2) && (player2.SessionData == null || player2.SessionData.IsConnect))
			{
				Main.GetMemory(player2, eventName);
				NAPI.ClientEvent.TriggerClientEvent(player2, eventName, args);
			}
		}, "ClientEventAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 605).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void ClientEvent(ExtPlayer player, string eventName, params object[] args)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			if (Thread.CurrentThread.Name == "Main")
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData == null || sessionData.IsConnect)
				{
					Main.GetMemory(player, eventName);
					NeptuneEvo.ClientEvent.Event(player, eventName, args);
				}
				return;
			}
			int playerId = player.Value;
			SessionData sessionData2 = player.SessionData;
			int generation = sessionData2?.SessionGeneration ?? 0;
			bool requireGeneration = sessionData2 != null;
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					if (TryResolvePlayer(playerId, generation, requireGeneration, out ExtPlayer player2))
					{
						SessionData sessionData3 = player2.GetSessionData();
						if (sessionData3 == null || sessionData3.IsConnect)
						{
							Main.GetMemory(player2, eventName);
							NeptuneEvo.ClientEvent.Event(player2, eventName, args);
						}
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("ClientEvent Task Exception: " + ex2.ToString());
				}
			}, "ClientEvent:" + eventName);
		}
		catch (Exception ex)
		{
			Main.Log.Write("ClientEvent(" + eventName + ") Exception: " + ex.ToString());
		}
	}

	public static bool OpenConfirmDialog(ExtPlayer player, string callback, string message)
	{
		if (PlayerOfferGate.TryOpenConfirmDialog(player, callback, message))
		{
			return true;
		}
		PlayerOfferGate.NotifySelfBusy(player);
		return false;
	}

	public static bool OpenInput(ExtPlayer player, string title, string placeholder, int length, string callback)
	{
		if (PlayerOfferGate.TryOpenInput(player, title, placeholder, length, callback))
		{
			return true;
		}
		PlayerOfferGate.NotifySelfBusy(player);
		return false;
	}

	[CustomEvent("dismissInput")]
	public void RemoteEvent_dismissInput(ExtPlayer player)
	{
		PlayerOfferGate.ClearInput(player);
	}

	public static void UniqueDimension(Entity entity)
	{
		try
		{
			if (!IsOnMainThread)
			{
				SetMainTask(() =>
				{
					UniqueDimension(entity);
				}, "UniqueDimension", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 689);
			}
			else if (!(entity == null))
			{
				Dimension(entity, (uint)(1500 + entity.Id));
			}
		}
		catch (Exception arg)
		{
			Main.Log.Write($"Player Dimension Exception: {arg}");
		}
	}

	public static void Dimension(Entity entity, uint Dimension = 0u, bool propagateFailure = false)
	{
		try
		{
			if (propagateFailure && !IsOnMainThread)
			{
				throw new InvalidOperationException("Dimension projection requires Main thread");
			}
			if (IsOnMainThread)
			{
				if (entity == null)
				{
					return;
				}
				uint entityDimension = NAPI.Entity.GetEntityDimension(entity);
				NAPI.Entity.SetEntityDimension(entity, Dimension);
				if (entity.Type == EntityType.Player)
				{
					ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
					if (!(extPlayer == null))
					{
						NeptuneEvo.PedSystem.Pet.Repository.OnUpdateDim(extPlayer, Dimension);
						SessionData sessionData = extPlayer.GetSessionData();
						if (sessionData != null)
						{
							sessionData.Dimension = Dimension;
						}
						if (entityDimension != Dimension)
						{
							VoiceSession.ResetAfterDimension(extPlayer);
							PlaceIpls.ResetContext(extPlayer);
						}
					}
				}
				else if (entity.Type == EntityType.Vehicle)
				{
					ExtVehicle extVehicle = entity as ExtVehicle;
					if (extVehicle == null && entity is Vehicle vehicle)
					{
						extVehicle = ExtVehicle.FromVehicle(vehicle);
					}
					if (extVehicle != null)
					{
						VehicleWorldSnapshotCache.UpdateDimension(extVehicle, Dimension);
					}
				}
				return;
			}
			MainThreadDispatcher.EnqueueCritical(() =>
			{
				try
				{
					if (!(entity == null))
					{
						uint entityDimension2 = NAPI.Entity.GetEntityDimension(entity);
						NAPI.Entity.SetEntityDimension(entity, Dimension);
						if (entity.Type == EntityType.Player)
						{
							ExtPlayer extPlayer2 = ExtPlayer.FromEntity(entity);
							if (!(extPlayer2 == null))
							{
								NeptuneEvo.PedSystem.Pet.Repository.OnUpdateDim(extPlayer2, Dimension);
								SessionData sessionData2 = extPlayer2.GetSessionData();
								if (sessionData2 != null)
								{
									sessionData2.Dimension = Dimension;
								}
								if (entityDimension2 != Dimension)
								{
									VoiceSession.ResetAfterDimension(extPlayer2);
									PlaceIpls.ResetContext(extPlayer2);
								}
							}
						}
						else if (entity.Type == EntityType.Vehicle)
						{
							ExtVehicle extVehicle2 = entity as ExtVehicle;
							if (extVehicle2 == null && entity is Vehicle vehicle2)
							{
								extVehicle2 = ExtVehicle.FromVehicle(vehicle2);
							}
							if (extVehicle2 != null)
							{
								VehicleWorldSnapshotCache.UpdateDimension(extVehicle2, Dimension);
							}
						}
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("Player Dimension Task Exception: " + ex2.ToString());
				}
			}, "Dimension");
		}
		catch (Exception ex)
		{
			if (propagateFailure)
			{
				throw;
			}
			Main.Log.Write("Player Dimension Exception: " + ex.ToString());
		}
	}

	public static void DamageDisable(ExtPlayer player, bool trigger)
	{
		try
		{
			RunForPlayerOnMain(player, "DamageDisable", (ExtPlayer live) =>
			{
				SessionData sessionData = live.GetSessionData();
				if (sessionData != null)
				{
					live.SetSharedData("DMGDisable", trigger);
					ClientEventInRange(live.Position, 350f, "disabledmg", live, trigger);
					sessionData.KillData.Count = 0;
					sessionData.KillData.DamageDisabled = trigger;
				}
			});
		}
		catch (Exception ex)
		{
			Main.Log.Write("DamageDisable Exception: " + ex.ToString());
		}
	}

	private static void TrackClientEventMemory(string eventName)
	{
		try
		{
			if (Main.IsDebugEvents)
			{
				Main.StatsServerToClient.AddOrUpdate(eventName, 1, (string _, int count) => count + 1);
			}
		}
		catch (Exception arg)
		{
			Main.Log.Write($"TrackClientEventMemory Exception: {arg}");
		}
	}

	public static void StopRangeEventDrain()
	{
		RangeEventDrain.Dispose();
	}

	private static void ScheduleClientEventInRangeFlush()
	{
		RangeEventDrain.Schedule();
	}

	private static void FlushClientEventInRangeBatch()
	{
		int num = 0;
		ClientEventInRangePending item;
		while (num < 16 && ClientEventInRangePendingQueue.TryDequeue(out item))
		{
			num++;
			try
			{
				NeptuneEvo.ClientEvent.EventInRange(item.Pos, item.Range, item.EventName, item.Args);
			}
			catch (Exception arg)
			{
				Main.Log.Write($"ClientEventInRange Flush Exception: {arg}");
			}
		}
	}

	public static void ClientEventInRange(Vector3 pos, float range, string eventName, params object[] args)
	{
		try
		{
			TrackClientEventMemory(eventName);
			ClientEventInRangePendingQueue.Enqueue(new ClientEventInRangePending
			{
				Pos = pos,
				Range = range,
				EventName = eventName,
				Args = args
			});
			ScheduleClientEventInRangeFlush();
		}
		catch (InvalidOperationException)
		{
			long rejectedCount = ClientEventInRangePendingQueue.RejectedCount;
			if (rejectedCount == 1 || rejectedCount % 100 == 0L)
			{
				Main.Log.Write("ClientEventInRange admission rejected; " + RangeQueueMetrics, nLog.Type.Warn);
			}
		}
		catch (Exception ex2)
		{
			Main.Log.Write("ClientEventInRange Exception: " + ex2.ToString());
		}
	}

	public static void ClientEventForAll(string eventName, params object[] args)
	{
		try
		{
			TrackClientEventMemory(eventName);
			NeptuneEvo.ClientEvent.EventForAll(eventName, args);
		}
		catch (Exception ex)
		{
			Main.Log.Write("ClientEventForAll Exception: " + ex.ToString());
		}
	}

	public static void ClientEventInDimension(uint dim, string eventName, params object[] args)
	{
		try
		{
			TrackClientEventMemory(eventName);
			NeptuneEvo.ClientEvent.EventInDimension(dim, eventName, args);
		}
		catch (Exception ex)
		{
			Main.Log.Write("ClientEventInDimension Exception: " + ex.ToString());
		}
	}

	public static void ClientEventToPlayers(ExtPlayer[] players, string eventName, params object[] args)
	{
		try
		{
			TrackClientEventMemory(eventName);
			if (players == null || players.Length == 0)
			{
				return;
			}
			if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
			{
				NeptuneEvo.ClientEvent.EventToPlayers(players, eventName, args);
				return;
			}
			(int playerId, long generation, bool requireGeneration)[] refs = new (int, long, bool)[players.Length];
			for (int i = 0; i < players.Length; i++)
			{
				ExtPlayer extPlayer = players[i];
				if (extPlayer == null)
				{
					refs[i] = (playerId: -1, generation: 0L, requireGeneration: false);
					continue;
				}
				SessionData sessionData = extPlayer.SessionData;
				refs[i] = (playerId: extPlayer.Value, generation: sessionData?.SessionGeneration ?? 0, requireGeneration: sessionData != null);
			}
			SetMainTask(() =>
			{
				try
				{
					List<ExtPlayer> list = new List<ExtPlayer>(refs.Length);
					(int, long, bool)[] array = refs;
					for (int j = 0; j < array.Length; j++)
					{
						var (num, generation, requireGeneration) = array[j];
						if (num >= 0 && TryResolvePlayer(num, generation, requireGeneration, out ExtPlayer player))
						{
							list.Add(player);
						}
					}
					if (list.Count != 0)
					{
						Player[] players2 = list.ToArray();
						NeptuneEvo.ClientEvent.EventToPlayers(players2, eventName, args);
					}
				}
				catch (Exception ex2)
				{
					Main.Log.Write("ClientEventToPlayers Task Exception: " + ex2.ToString());
				}
			}, "ClientEventToPlayers", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Trigger.cs", 926);
		}
		catch (Exception ex)
		{
			Main.Log.Write("ClientEventToPlayers Exception: " + ex.ToString());
		}
	}

	private static void InvokeTracked(MainThreadFlightTracker.Kind kind, string id, long enqueueTick, Action action)
	{
		_mainExecDepth++;
		MainThreadGuard.EnterDispatchExecution();
		long seq = MainThreadFlightTracker.Begin(kind, id, enqueueTick);
		try
		{
			action();
		}
		finally
		{
			MainThreadFlightTracker.End(seq, kind, id, enqueueTick);
			MainThreadGuard.LeaveDispatchExecution();
			_mainExecDepth--;
		}
	}

	public static void SetMainTask(Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return;
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				InvokeTracked(MainThreadFlightTracker.Kind.SetMainTask, id, 0L, action);
				return;
			}
			catch (Exception ex)
			{
				Timers.Log.Write("SetMainTask Exception: " + ex.ToString());
				return;
			}
		}
		MainThreadDispatcher.EnqueueCritical(action, id);
	}

	public static void QueueMainTask(Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action != null)
		{
			string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
			MainThreadDispatcher.EnqueueCritical(action, id);
		}
	}

	public static void SetMainTaskCoalesced(string key, Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null || string.IsNullOrEmpty(key))
		{
			return;
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				InvokeTracked(MainThreadFlightTracker.Kind.SetMainTask, id, 0L, action);
				return;
			}
			catch (Exception arg)
			{
				Timers.Log.Write($"SetMainTaskCoalesced Exception: {arg}");
				return;
			}
		}
		MainThreadDispatcher.EnqueueBackground(key, action, id, MainThreadFlightTracker.Kind.SetMainTask);
	}

	public static Task RunOnMainThreadAsync(Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return Task.CompletedTask;
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				InvokeTracked(MainThreadFlightTracker.Kind.RunOnMain, id, 0L, action);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return Task.FromException(exception);
			}
		}
		return MainThreadDispatcher.RunCriticalAsync(action, id);
	}

	public static Task RunOnMainThreadAsync(Action action, CancellationToken cancellationToken, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return Task.CompletedTask;
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return Task.FromCanceled(cancellationToken);
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				InvokeTracked(MainThreadFlightTracker.Kind.RunOnMain, id, 0L, action);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return Task.FromException(exception);
			}
		}
		return MainThreadDispatcher.RunCriticalAsync(action, id, MainThreadFlightTracker.Kind.RunOnMain, cancellationToken);
	}

	public static Task<T> RunOnMainThreadAsync<T>(Func<T> func, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (func == null)
		{
			return Task.FromException<T>(new ArgumentNullException("func"));
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				T result = default;
				InvokeTracked(MainThreadFlightTracker.Kind.RunOnMain, id, 0L, () =>
				{
					result = func();
				});
				return Task.FromResult(result);
			}
			catch (Exception exception)
			{
				return Task.FromException<T>(exception);
			}
		}
		return MainThreadDispatcher.RunCriticalAsync(func, id);
	}

	public static Task<T> RunOnMainThreadAsync<T>(Func<T> func, CancellationToken cancellationToken, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (func == null)
		{
			return Task.FromException<T>(new ArgumentNullException("func"));
		}
		if (cancellationToken.IsCancellationRequested)
		{
			return Task.FromCanceled<T>(cancellationToken);
		}
		string id = MainThreadFlightTracker.FormatCaller(callerMember, callerFile, callerLine);
		if (IsOnMainThread && !MainThreadDispatcher.IsDraining)
		{
			try
			{
				T result = default;
				InvokeTracked(MainThreadFlightTracker.Kind.RunOnMain, id, 0L, () =>
				{
					result = func();
				});
				return Task.FromResult(result);
			}
			catch (Exception exception)
			{
				return Task.FromException<T>(exception);
			}
		}
		return MainThreadDispatcher.RunCriticalAsync(func, id, MainThreadFlightTracker.Kind.RunOnMain, cancellationToken);
	}

	public static TaskQueueAdmitResult SetTask(Action action, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return TaskQueue.EnqueueDefault((CancellationToken _) =>
		{
			action();
			return Task.CompletedTask;
		}, null, -1, 0L, default, 0, TaskQueueWorkPolicy.ExecuteAll, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult AdmitLifecycleTask(Func<CancellationToken, Task> action, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return SetLifecycleTask(action, playerId, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult AdmitDurabilityTask(Func<CancellationToken, Task> action, string? coalesceKey = null, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.MustRun, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return SetDurabilityTask(action, coalesceKey, playerId, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult AdmitDefaultTask(Func<CancellationToken, Task> action, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return SetDefaultTask(action, playerId, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult AdmitBulkTask(Func<CancellationToken, Task> action, string? coalesceKey = null, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.SingleFlightJoin, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		return SetBulkTask(action, coalesceKey, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetLifecycleTask(Func<CancellationToken, Task> action, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return TaskQueue.EnqueueLifecycle(action, null, playerId, 0L, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetDurabilityTask(Func<CancellationToken, Task> action, string? coalesceKey = null, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.MustRun, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return TaskQueue.EnqueueDurability(action, coalesceKey, null, playerId, 0L, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetDefaultTask(Func<CancellationToken, Task> action, int playerId = -1, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return TaskQueue.EnqueueDefault(action, null, playerId, 0L, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetBulkTask(Func<CancellationToken, Task> action, string? coalesceKey = null, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.SingleFlightJoin, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return TaskQueue.EnqueueBulk(action, coalesceKey, null, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static bool IsPlayerTaskAlive(ExtPlayer player, int expectedPlayerId)
	{
		if (player == null)
		{
			return false;
		}
		if (!Main.PlayerIdToEntity.TryGetValue(expectedPlayerId, out ExtPlayer value) || value != player)
		{
			return false;
		}
		return player.SessionData?.IsConnect ?? false;
	}

	public static bool IsPlayerTaskAlive(int expectedPlayerId)
	{
		if (!Main.PlayerIdToEntity.TryGetValue(expectedPlayerId, out ExtPlayer value) || value == null)
		{
			return false;
		}
		return IsPlayerTaskAlive(value, expectedPlayerId);
	}

	public static bool IsPlayerGenerationAlive(int expectedPlayerId, long generation)
	{
		ExtPlayer player;
		return TryGetPlayerGeneration(expectedPlayerId, generation, out player);
	}

	public static bool TryGetPlayerHandle(int expectedPlayerId, out ExtPlayer player)
	{
		player = null;
		if (!Main.PlayerIdToEntity.TryGetValue(expectedPlayerId, out ExtPlayer value) || value == null)
		{
			return false;
		}
		try
		{
			if (!value.Exists)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		player = value;
		return true;
	}

	public static bool TryResolvePlayer(int expectedPlayerId, long generation, bool requireGeneration, out ExtPlayer player)
	{
		if (requireGeneration)
		{
			return TryGetPlayerGeneration(expectedPlayerId, generation, out player);
		}
		return TryGetPlayerHandle(expectedPlayerId, out player);
	}

	public static bool TryGetPlayerGeneration(int expectedPlayerId, long generation, out ExtPlayer player)
	{
		player = null;
		if (!Main.PlayerIdToEntity.TryGetValue(expectedPlayerId, out ExtPlayer value) || value == null)
		{
			return false;
		}
		if (!IsPlayerTaskAlive(value, expectedPlayerId))
		{
			return false;
		}
		SessionData sessionData = value.SessionData;
		if (sessionData == null || sessionData.SessionGeneration != generation)
		{
			return false;
		}
		player = value;
		return true;
	}

	public static TaskQueueAdmitResult SetPlayerLifecycleTask(ExtPlayer player, Func<ExtPlayer, CancellationToken, Task> action, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (player == null || action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		int playerId = player.Value;
		SessionData sessionData = player.SessionData;
		int generation = sessionData?.SessionGeneration ?? 0;
		CancellationToken cancellationToken2 = sessionData?.LifecycleToken ?? CancellationToken.None;
		CancellationToken cancellationToken3 = (cancellationToken2.CanBeCanceled ? cancellationToken2 : cancellationToken);
		return TaskQueue.EnqueueLifecycle(async (CancellationToken ct) =>
		{
			if (IsPlayerGenerationAlive(playerId, generation) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
			{
				await action(value, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, null, playerId, generation, cancellationToken3, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetPlayerDefaultTask(ExtPlayer player, Action<ExtPlayer, CancellationToken> action, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		return SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
		{
			action(live, ct);
			return Task.CompletedTask;
		}, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetPlayerDefaultTask(ExtPlayer player, Func<ExtPlayer, CancellationToken, Task> action, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.ExecuteAll, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (player == null || action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		return TaskQueue.EnqueueDefault(async (CancellationToken ct) =>
		{
			if (IsPlayerGenerationAlive(playerId, generation) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
			{
				await action(value, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, null, playerId, generation, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}

	public static TaskQueueAdmitResult SetPlayerDurabilityTask(ExtPlayer player, Func<ExtPlayer, CancellationToken, Task> action, string? coalesceKey = null, CancellationToken cancellationToken = default(CancellationToken), int deadlineMs = 0, TaskQueueWorkPolicy policy = TaskQueueWorkPolicy.MustRun, [CallerMemberName] string? callerMember = null, [CallerFilePath] string? callerFile = null, [CallerLineNumber] int callerLine = 0)
	{
		if (player == null || action == null)
		{
			return TaskQueueAdmitResult.Rejected;
		}
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		return TaskQueue.EnqueueDurability(async (CancellationToken ct) =>
		{
			if (IsPlayerGenerationAlive(playerId, generation) && Main.PlayerIdToEntity.TryGetValue(playerId, out ExtPlayer value) && !(value == null))
			{
				await action(value, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, coalesceKey, null, playerId, generation, cancellationToken, deadlineMs, policy, callerMember, callerFile, callerLine);
	}
}
