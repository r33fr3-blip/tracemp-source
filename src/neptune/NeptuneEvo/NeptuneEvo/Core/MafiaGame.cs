using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class MafiaGame : Script
{
	private static readonly nLog Log = new nLog("Events.MafiaGame");

	private static int _winGen;

	private static Dictionary<int, LobbyData> LobbyList = new Dictionary<int, LobbyData>();

	public static List<ExtPlayer> PlayersInLobbyMenu = new List<ExtPlayer>();

	private static Dictionary<int, string> role_names = new Dictionary<int, string>
	{
		[1] = "Мафия",
		[2] = "Комиссар",
		[3] = "Доктор",
		[4] = "Куртизанка",
		[5] = "Мирный житель"
	};

	private static List<List<(Vector3, float)>> MafiaGamePlayersPositions = new List<List<(Vector3, float)>>
	{
		new List<(Vector3, float)>
		{
			(new Vector3(2519.336, -238.23717, -70.73713), -96.85236f),
			(new Vector3(2522.4326, -237.52075, -70.73712), 123.83377f),
			(new Vector3(2520.157, -240.01765, -70.7315), -31.202871f),
			(new Vector3(2519.365, -238.89964, -70.73715), -77.21137f),
			(new Vector3(2519.5999, -239.52196, -70.7315), -54.13836f),
			(new Vector3(2521.3218, -236.8215, -70.73712), 165.52219f),
			(new Vector3(2522.793, -238.16722, -70.73712), 100.99569f),
			(new Vector3(2520.757, -240.25385, -70.73715), -7.7746263f),
			(new Vector3(2521.43, -240.24484, -70.73715), 17.733465f),
			(new Vector3(2522.1055, -239.96161, -70.73715), 36.686897f),
			(new Vector3(2522.5256, -239.43985, -70.73715), 65.24883f),
			(new Vector3(2519.6016, -237.58075, -70.73712), -125.53464f),
			(new Vector3(2520.0696, -237.10812, -70.73712), -142.99265f),
			(new Vector3(2520.6545, -236.81816, -70.73712), -169.7154f),
			(new Vector3(2521.9766, -237.00273, -70.73712), 143.42322f)
		},
		new List<(Vector3, float)>
		{
			(new Vector3(2934.0652, 5326.258, 100.74636), -84.42491f),
			(new Vector3(2938.2097, 5325.178, 100.84902), 29.284285f),
			(new Vector3(2934.0212, 5327.4595, 100.79833), -101.481865f),
			(new Vector3(2934.764, 5325.197, 100.62395), -49.474487f),
			(new Vector3(2934.6445, 5328.0967, 100.90689), -122.94486f),
			(new Vector3(2935.5889, 5324.6396, 100.628716), -23.359068f),
			(new Vector3(2935.3313, 5328.646, 101.01914), -144.65996f),
			(new Vector3(2937.4714, 5324.8887, 100.77214), 20.09977f),
			(new Vector3(2935.9521, 5328.751, 101.074295), -153.40901f),
			(new Vector3(2936.793, 5328.9453, 101.152794), -166.59279f),
			(new Vector3(2937.8982, 5328.615, 101.138466), 160.07335f),
			(new Vector3(2938.6807, 5327.9272, 101.09124), 127.20851f),
			(new Vector3(2939.2153, 5327.139, 101.03547), 119.46783f),
			(new Vector3(2939.018, 5325.62, 100.91758), 36.618145f),
			(new Vector3(2936.6394, 5324.7236, 100.70417), 18.478296f)
		}
	};

	private static void ClearMafiaEntryPending(ExtPlayer player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData != null)
		{
			sessionData.MafiaEntryPending = false;
		}
	}

	private static bool AttachLobbyHold(LobbyData lobby, int uuid, Guid holdId, ExtPlayer player)
	{
		if (lobby == null)
		{
			return false;
		}
		if (holdId == Guid.Empty)
		{
			return true;
		}
		if (lobby.EntryHolds.TryAdd(uuid, holdId))
		{
			return true;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await BetEscrow.ReleaseAsync(holdId, player).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AttachLobbyHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 151) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return false;
	}

	private static void ReleaseLobbyEntry(LobbyData lobby, ExtPlayer player)
	{
		if (lobby != null && !(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && lobby.EntryHolds.TryRemove(characterData.UUID, out var holdId) && holdId != Guid.Empty && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await BetEscrow.ReleaseAsync(holdId, player).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReleaseLobbyEntry", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 168) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void RefundAllLobbyEntries(LobbyData lobby)
	{
		if (lobby?.EntryHolds != null)
		{
			List<KeyValuePair<int, Guid>> snapshot = lobby.EntryHolds.ToList();
			lobby.EntryHolds.Clear();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				foreach (KeyValuePair<int, Guid> item in snapshot)
				{
					try
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(item.Key);
						await BetEscrow.ReleaseAsync(item.Value, playerByUUID).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RefundAllLobbyEntries", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 183) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("MafiaGame admit rejected");
			}
		}
	}

	private static void BurnLobbyEntriesAsync(LobbyData lobby, Action<bool> onComplete)
	{
		if (onComplete == null)
		{
			return;
		}
		if (lobby?.EntryHolds == null)
		{
			onComplete(obj: true);
			return;
		}
		List<Guid> holds = lobby.EntryHolds.Values.Where((Guid h) => h != Guid.Empty).ToList();
		lobby.EntryHolds.Clear();
		if (holds.Count == 0)
		{
			bool flag = lobby.LobbyPrice <= 0;
			lobby.EntriesBurned = flag;
			onComplete(flag);
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			bool ok = await BetEscrow.TryBurnOrReleaseEachAsync(holds).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				lobby.EntriesBurned = ok;
				onComplete(ok);
			}, "BurnLobbyEntriesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 220).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BurnLobbyEntriesAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 217) != TaskQueueAdmitResult.Accepted)
		{
			lobby.EntriesBurned = false;
			onComplete(obj: false);
		}
	}

	private static bool TryClaimLobbySettle(LobbyData lobby)
	{
		if (lobby == null)
		{
			return false;
		}
		lock (lobby)
		{
			if (lobby.Settled)
			{
				return false;
			}
			lobby.Settled = true;
			lobby.SettleGen = Interlocked.Increment(ref _winGen);
			return true;
		}
	}

	private static void CreditMafiaWin(ExtPlayer player, int lobbyId, int settleGen, long amount, string reason)
	{
		if (player == null || amount <= 0 || settleGen <= 0)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uuid = characterData.UUID;
			string opKey = $"mafia:win:{lobbyId}:{uuid}:g{settleGen}";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					if (!(await EconomyGrants.CreditCharacterAsync(opKey, "mafia", "win", uuid, amount, reason).ConfigureAwait(continueOnCapturedContext: false)))
					{
						Log.Write("CreditMafiaWin rejected key=" + opKey, nLog.Type.Warn);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"CreditMafiaWin: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreditMafiaWin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 252) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static int GetMafiaRole(ExtPlayer player)
	{
		return Main.GetSharedData(player, "mafiaGameRole", -1);
	}

	public static void MafiaLobbiesStartInterval()
	{
		try
		{
			if (LobbyList.Count < 1)
			{
				return;
			}
			foreach (KeyValuePair<int, LobbyData> lobby in LobbyList)
			{
				if (lobby.Value.GameStatus <= 1 && lobby.Value.GameStartSeconds > 0)
				{
					lobby.Value.GameStartSeconds--;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("MafiaLobbiesStartInterval Exception: " + ex.ToString());
		}
	}

	[CustomEvent("MafiaUpdateServerPlayersInLobbyMenuList")]
	public static void MafiaUpdateServerPlayersInLobbyMenuList(ExtPlayer player, int state)
	{
		if (!InboundArgs.MafiaUpdateServerPlayersInLobbyMenuListArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (player.IsCharacterData())
			{
				if (state == 1 && !PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Add(player);
				}
				else if (state == 2 && PlayersInLobbyMenu.Contains(player))
				{
					PlayersInLobbyMenu.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("MafiaUpdateServerPlayersInLobbyMenuList Exception: " + ex.ToString());
		}
	}

	public static void CheckMafiaLobby(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("checkMafiaLobby"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
				}
				else if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (!Main.IHaveDemorgan(player, withsmg: true))
				{
					ClientEvents.airsoft_lobbyMenuHandler(player, 1, EventJson.Of(LobbyList.Values), "mafia");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckMafiaLobby Exception: " + ex.ToString());
		}
	}

	public static void UpdateMafiaLobbyStats(int index)
	{
		try
		{
			if (LobbyList[index].GameStatus > 1 || LobbyList[index].MafiaPlayers.Count <= 0)
			{
				return;
			}
			foreach (ExtPlayer mafiaPlayer in LobbyList[index].MafiaPlayers)
			{
				if (mafiaPlayer.IsCharacterData())
				{
					ClientEvents.airsoft_lobbyMenuHandler(mafiaPlayer, 3, EventJson.Of(new int[3]
					{
						LobbyList[index].MafiaPlayers.Count,
						6,
						LobbyList[index].MaxPlayers
					}), "mafia", LobbyList[index].GameStartSeconds);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateMafiaLobbyStats Exception: " + ex.ToString());
		}
	}

	public static void OutMafiaLobbyZone(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inMafiaLobby = sessionData.InMafiaLobby;
			if (inMafiaLobby < 0 || !LobbyList.ContainsKey(inMafiaLobby) || LobbyList[inMafiaLobby].GameStatus > 1 || !LobbyList[inMafiaLobby].MafiaPlayers.Contains(player))
			{
				return;
			}
			sessionData.InMafiaLobby = -1;
			LobbyList[inMafiaLobby].MafiaPlayers.Remove(player);
			ReleaseLobbyEntry(LobbyList[inMafiaLobby], player);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LeftLobby), 3000);
			if (LobbyList[inMafiaLobby].MafiaPlayers.Count < 1)
			{
				string mafiaGameTimer = LobbyList[inMafiaLobby].mafiaGameTimer;
				if (mafiaGameTimer != null)
				{
					Timers.Stop(mafiaGameTimer);
				}
				LobbyList.Remove(inMafiaLobby);
				UpdateLobbyList();
			}
			else
			{
				UpdateMafiaLobbyStats(inMafiaLobby);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OutMafiaLobbyZone Exception: " + ex.ToString());
		}
	}

	[CustomEvent("mafia_createLobby_server")]
	public static void CreateMafiaLobby(ExtPlayer player, string lobby_name, int lobby_price, string lobby_password, int gameMap)
	{
		if (!InboundArgs.mafia_createLobby_serverArgs.TryParse(new object[4] { lobby_name, lobby_price, lobby_password, gameMap }, out var dto, out var _))
		{
			return;
		}
		lobby_name = dto.A0;
		lobby_price = dto.A1;
		lobby_password = dto.A2;
		gameMap = dto.A3;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("CreateMafiaLobby"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (LobbyList.ContainsKey(player.Value))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyAlreadyCreated), 3000);
				}
				else if (characterData.Money < lobby_price)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartPrice, lobby_price), 3000);
				}
				else if (!sessionData.MafiaEntryPending)
				{
					if (sessionData.InMafiaLobby >= 0)
					{
						LeaveMafiaGame(player);
					}
					string[] array = player.Name?.Split("_") ?? new string[1] { player.Name ?? "" };
					string name = ((lobby_name.Length < 1) ? array[0] : lobby_name);
					LobbyList.Add(player.Value, new LobbyData(player.Value, name, lobby_price, lobby_password, gameMap));
					sessionData.MafiaEntryPending = true;
					ExtPlayer playerRef = player;
					int lobbyKey = player.Value;
					int priceRef = Math.Abs(lobby_price);
					int uuidRef = characterData.UUID;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						Guid holdId = Guid.Empty;
						try
						{
							bool flag;
							Guid guid;
							if (priceRef > 0)
							{
								(flag, guid) = await BetEscrow.TryHoldAsync(playerRef, priceRef).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								Guid empty = Guid.Empty;
								guid = empty;
								flag = true;
							}
							holdId = guid;
							if (!flag)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									LobbyList.Remove(lobbyKey);
									ClearMafiaEntryPending(playerRef);
									Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartPrice, priceRef), 3000);
								}, "CreateMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 562).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								try
								{
									if (!LobbyList.TryGetValue(lobbyKey, out LobbyData value) || value == null)
									{
										if (holdId != Guid.Empty)
										{
											Guid releaseHold = holdId;
											if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
											{
												try
												{
													await BetEscrow.ReleaseAsync(releaseHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
												}
												catch
												{
												}
											}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 580) != TaskQueueAdmitResult.Accepted)
											{
												Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
											}
										}
									}
									else if (!AttachLobbyHold(value, uuidRef, holdId, playerRef))
									{
										LobbyList.Remove(lobbyKey);
										Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartPrice, priceRef), 3000);
									}
									else
									{
										holdId = Guid.Empty;
										value.MafiaPlayers.Add(playerRef);
										SessionData sessionData2 = playerRef.GetSessionData();
										if (sessionData2 != null)
										{
											sessionData2.InMafiaLobby = lobbyKey;
										}
										UpdateLobbyList();
										string mafiaGameTimer = value.mafiaGameTimer;
										if (mafiaGameTimer != null)
										{
											Timers.Stop(mafiaGameTimer);
										}
										value.mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 120000, () =>
										{
											mafiaGameTimerFunction(lobbyKey);
										}, isnapitask: true);
										Notify.Send(playerRef, NotifyType.Info, NotifyPosition.BottomCenter, "Чтобы игра началась, нужно от 6 участников в лобби. Если вы покините зону, то игра будет отменена.", 5000);
										ClientEvents.airsoft_lobbyMenuHandler(playerRef, 3, EventJson.Of(new int[3]
										{
											value.MafiaPlayers.Count,
											6,
											value.MaxPlayers
										}), "mafia", value.GameStartSeconds);
									}
								}
								finally
								{
									ClearMafiaEntryPending(playerRef);
								}
							}, "CreateMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 571).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"CreateMafiaLobby hold: {arg}");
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
								LobbyList.Remove(lobbyKey);
								ClearMafiaEntryPending(playerRef);
							}, "CreateMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 628).ConfigureAwait(continueOnCapturedContext: false);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 551) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateMafiaLobby Exception: " + ex.ToString());
		}
	}

	[CustomEvent("mafia_joinLobby_server")]
	public static void RemoteEvent_joinMafiaLobby(ExtPlayer player, int index, string password)
	{
		if (!InboundArgs.mafia_joinLobby_serverArgs.TryParse(new object[2] { index, password }, out var dto, out var _))
		{
			return;
		}
		index = dto.A0;
		password = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("joinMafiaLobby"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (sessionData.WorkData.OnDuty || sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true))
				{
					return;
				}
				if (!LobbyList.ContainsKey(index))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyNotFound), 3000);
				}
				else if (sessionData.InMafiaLobby >= 0 && sessionData.InMafiaLobby == index)
				{
					ClientEvents.airsoft_lobbyMenuHandler(player, 3, EventJson.Of(new int[3]
					{
						LobbyList[index].MafiaPlayers.Count,
						6,
						LobbyList[index].MaxPlayers
					}), "mafia", LobbyList[index].GameStartSeconds);
				}
				else if (LobbyList[index].LobbyPassword != null && LobbyList[index].LobbyPassword != password)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LobbyIncorrectPassowrd), 3000);
				}
				else if (LobbyList[index].MafiaPlayers.Count >= LobbyList[index].MaxPlayers)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MaxPlayersOn), 3000);
				}
				else if (LobbyList[index].GameStatus == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGameStarted), 5000);
				}
				else if (LobbyList[index].GameStatus >= 2)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameIsOn), 5000);
				}
				else
				{
					if (LobbyList[index].MafiaPlayers.Contains(player))
					{
						return;
					}
					if (characterData.Money < LobbyList[index].LobbyPrice)
					{
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartCost, LobbyList[index].LobbyPrice), 5000);
					}
					else if (!sessionData.MafiaEntryPending)
					{
						if (sessionData.InMafiaLobby >= 0)
						{
							LeaveMafiaGame(player);
						}
						sessionData.MafiaEntryPending = true;
						ExtPlayer playerRef = player;
						int indexRef = index;
						int uuidRef = characterData.UUID;
						int joinPrice = Math.Abs(LobbyList[index].LobbyPrice);
						if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
						{
							Guid holdId = Guid.Empty;
							try
							{
								bool flag;
								Guid guid;
								if (joinPrice > 0)
								{
									(flag, guid) = await BetEscrow.TryHoldAsync(playerRef, joinPrice).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									Guid empty = Guid.Empty;
									guid = empty;
									flag = true;
								}
								holdId = guid;
								if (!flag)
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										ClearMafiaEntryPending(playerRef);
										Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartCost, joinPrice), 5000);
									}, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 756).ConfigureAwait(continueOnCapturedContext: false);
									return;
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									try
									{
										if (!LobbyList.TryGetValue(indexRef, out LobbyData value) || value == null || value.GameStatus >= 2)
										{
											if (holdId != Guid.Empty)
											{
												Guid releaseHold = holdId;
												if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
												{
													try
													{
														await BetEscrow.ReleaseAsync(releaseHold, playerRef).ConfigureAwait(continueOnCapturedContext: false);
													}
													catch
													{
													}
												}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 773) != TaskQueueAdmitResult.Accepted)
												{
													Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
												}
											}
											Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGameStarted), 5000);
										}
										else if (value.MafiaPlayers.Contains(playerRef))
										{
											if (holdId != Guid.Empty)
											{
												Guid releaseHold2 = holdId;
												if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
												{
													try
													{
														await BetEscrow.ReleaseAsync(releaseHold2, playerRef).ConfigureAwait(continueOnCapturedContext: false);
													}
													catch
													{
													}
												}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 790) != TaskQueueAdmitResult.Accepted)
												{
													Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
												}
											}
										}
										else if (!AttachLobbyHold(value, uuidRef, holdId, playerRef))
										{
											Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameStartCost, joinPrice), 5000);
										}
										else
										{
											holdId = Guid.Empty;
											value.MafiaPlayers.Add(playerRef);
											SessionData sessionData2 = playerRef.GetSessionData();
											if (sessionData2 != null)
											{
												sessionData2.InMafiaLobby = indexRef;
											}
											Notify.Send(playerRef, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GameReg), 8000);
											UpdateMafiaLobbyStats(indexRef);
											string mafiaGameTimer = value.mafiaGameTimer;
											if (value.MafiaPlayers.Count == 15 && mafiaGameTimer != null)
											{
												Timers.Stop(mafiaGameTimer);
												mafiaGameTimerFunction(indexRef);
											}
										}
									}
									finally
									{
										ClearMafiaEntryPending(playerRef);
									}
								}, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 764).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg)
							{
								Log.Write($"joinMafiaLobby hold: {arg}");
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
									ClearMafiaEntryPending(playerRef);
								}, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 837).ConfigureAwait(continueOnCapturedContext: false);
							}
						}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_joinMafiaLobby", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\MafiaGame.cs", 745) != TaskQueueAdmitResult.Accepted)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("joinMafiaLobby Exception: " + ex.ToString());
		}
	}

	[CustomEvent("voteMafiaGame")]
	public static void RemoteEvent_voteMafiaGame(ExtPlayer player, int target_id)
	{
		if (!InboundArgs.voteMafiaGameArgs.TryParse(new object[1] { target_id }, out var dto, out var _))
		{
			return;
		}
		target_id = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inMafiaLobby = sessionData.InMafiaLobby;
			if (inMafiaLobby < 0 || !LobbyList.ContainsKey(inMafiaLobby))
			{
				return;
			}
			int mafiaRole = GetMafiaRole(player);
			if (player.Value == target_id && mafiaRole != 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantVoteYourself), 3000);
			}
			else if (player.Value == target_id && mafiaRole == 3 && LobbyList[inMafiaLobby].doctorHealedYourself)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHealYourself), 3000);
			}
			else if (!LobbyList[inMafiaLobby].MafiaGamePlayersInfo.ContainsKey(target_id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPlayerGame), 3000);
			}
			else if (LobbyList[inMafiaLobby].mafiaGameVoteStatus == 4 && mafiaRole == 1)
			{
				LobbyList[inMafiaLobby].mafiaGame_toKickList.Add(target_id);
				if (LobbyList[inMafiaLobby].mafiaGame_toKickList.Count >= LobbyList[inMafiaLobby].totalMafia)
				{
					string mafiaGameTimer = LobbyList[inMafiaLobby].mafiaGameTimer;
					if (mafiaGameTimer != null)
					{
						Timers.Stop(mafiaGameTimer);
					}
					mafiaGameTimerFunction(inMafiaLobby);
				}
				SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.VoteOk));
				ClientEvents.updateVoteStatusMafiaGame(player, false);
			}
			else if (LobbyList[inMafiaLobby].mafiaGameVoteStatus == 6 && mafiaRole == 2)
			{
				foreach (ExtPlayer mafiaPlayer in LobbyList[inMafiaLobby].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer.IsCharacterData() && mafiaPlayer.Value == target_id)
						{
							if (GetMafiaRole(mafiaPlayer) == 1)
							{
								SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.PlayerIsMafia), 10000);
							}
							else
							{
								SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.PlayerNotMafia), 10000);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Write("voteMafiaGame Foreach #2 Exception: " + ex.ToString());
					}
				}
				ClientEvents.mafia_closeGameMenu(player);
				string mafiaGameTimer2 = LobbyList[inMafiaLobby].mafiaGameTimer;
				if (mafiaGameTimer2 != null)
				{
					Timers.Stop(mafiaGameTimer2);
				}
				mafiaGameTimerFunction(inMafiaLobby);
			}
			else if (LobbyList[inMafiaLobby].mafiaGameVoteStatus == 7 && mafiaRole == 3)
			{
				if (LobbyList[inMafiaLobby].doctorLastHealNumber == target_id && LobbyList[inMafiaLobby].doctorLastHealNumberNightStatus > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHealedPlayerNight), 3000);
					return;
				}
				foreach (ExtPlayer mafiaPlayer2 in LobbyList[inMafiaLobby].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer2.IsCharacterData() && mafiaPlayer2.Value == target_id)
						{
							if (player.Value == target_id)
							{
								LobbyList[inMafiaLobby].doctorHealedYourself = true;
							}
							LobbyList[inMafiaLobby].wasHealed = target_id;
							LobbyList[inMafiaLobby].doctorLastHealNumber = target_id;
							LobbyList[inMafiaLobby].doctorLastHealNumberNightStatus = 2;
							SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.VoteOk));
						}
					}
					catch (Exception ex2)
					{
						Log.Write("voteMafiaGame Foreach #3 Exception: " + ex2.ToString());
					}
				}
				ClientEvents.mafia_closeGameMenu(player);
				string mafiaGameTimer3 = LobbyList[inMafiaLobby].mafiaGameTimer;
				if (mafiaGameTimer3 != null)
				{
					Timers.Stop(mafiaGameTimer3);
				}
				mafiaGameTimerFunction(inMafiaLobby);
			}
			else if (LobbyList[inMafiaLobby].mafiaGameVoteStatus == 8 && mafiaRole == 4)
			{
				foreach (ExtPlayer mafiaPlayer3 in LobbyList[inMafiaLobby].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer3.IsCharacterData() && mafiaPlayer3.Value == target_id)
						{
							LobbyList[inMafiaLobby].wasFucked = target_id;
							SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.VoteOk));
						}
					}
					catch (Exception ex3)
					{
						Log.Write("voteMafiaGame Foreach #4 Exception: " + ex3.ToString());
					}
				}
				ClientEvents.mafia_closeGameMenu(player);
				string mafiaGameTimer4 = LobbyList[inMafiaLobby].mafiaGameTimer;
				if (mafiaGameTimer4 != null)
				{
					Timers.Stop(mafiaGameTimer4);
				}
				mafiaGameTimerFunction(inMafiaLobby);
			}
			else
			{
				if (LobbyList[inMafiaLobby].mafiaGameVoteStatus != 12)
				{
					return;
				}
				LobbyList[inMafiaLobby].mafiaGame_toKickList.Add(target_id);
				if (LobbyList[inMafiaLobby].mafiaGame_toKickList.Count >= LobbyList[inMafiaLobby].MafiaPlayers.Count)
				{
					string mafiaGameTimer5 = LobbyList[inMafiaLobby].mafiaGameTimer;
					if (mafiaGameTimer5 != null)
					{
						Timers.Stop(mafiaGameTimer5);
					}
					mafiaGameTimerFunction(inMafiaLobby);
				}
				SendTextInfoForPlayer(player, LangFunc.GetText(LangType.Ru, DataName.VoteOk));
				ClientEvents.updateVoteStatusMafiaGame(player, false);
			}
		}
		catch (Exception ex4)
		{
			Log.Write("voteMafiaGame Exception: " + ex4.ToString());
		}
	}

	private static void mafiaGameTimerFunction(int index)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			string mafiaGameTimer = LobbyList[index].mafiaGameTimer;
			if (mafiaGameTimer != null)
			{
				Timers.Stop(mafiaGameTimer);
			}
			if (LobbyList[index].GameStatus == 1)
			{
				if (LobbyList[index].MafiaPlayers.Count < 6)
				{
					foreach (ExtPlayer mafiaPlayer in LobbyList[index].MafiaPlayers)
					{
						try
						{
							SessionData sessionData = mafiaPlayer.GetSessionData();
							if (mafiaPlayer.IsCharacterData() && sessionData != null)
							{
								Notify.Send(mafiaPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoPlayersMafia), 3000);
								ClientEvents.mafiaLobbyFunctions_client(mafiaPlayer, 2);
								ReleaseLobbyEntry(LobbyList[index], mafiaPlayer);
								sessionData.InMafiaLobby = -1;
							}
						}
						catch (Exception ex)
						{
							Log.Write("mafiaGameTimerFunction Foreach #1 Exception: " + ex.ToString());
						}
					}
					LobbyList.Remove(index);
					UpdateLobbyList();
					return;
				}
				sbyte b = 0;
				sbyte b2 = 0;
				sbyte b3 = 0;
				sbyte b4 = 0;
				sbyte b5 = 0;
				if (LobbyList[index].MafiaPlayers.Count >= 6 && LobbyList[index].MafiaPlayers.Count < 8)
				{
					b = 1;
					b2 = 1;
					b3 = 1;
				}
				else if (LobbyList[index].MafiaPlayers.Count >= 8 && LobbyList[index].MafiaPlayers.Count < 10)
				{
					b = 2;
					b2 = 1;
					b3 = 1;
				}
				else if (LobbyList[index].MafiaPlayers.Count >= 10)
				{
					b = 2;
					b2 = 1;
					b3 = 1;
					b4 = 1;
				}
				foreach (ExtPlayer mafiaPlayer2 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer2.IsCharacterData())
						{
							int num = 5;
							int num2 = ThreadSafeRandom.Next(1, 5);
							b5++;
							if ((num2 == 1 && b > 0) || (b5 == LobbyList[index].MafiaPlayers.Count - 2 && b > 0))
							{
								num = 1;
								b--;
							}
							else if ((num2 == 2 && b2 > 0) || (b5 == LobbyList[index].MafiaPlayers.Count - 2 && b2 > 0))
							{
								num = 2;
								b2--;
							}
							else if ((num2 == 3 && b3 > 0) || (b5 == LobbyList[index].MafiaPlayers.Count - 2 && b3 > 0))
							{
								num = 3;
								b3--;
							}
							else if ((num2 == 4 && b4 > 0) || (b5 == LobbyList[index].MafiaPlayers.Count - 2 && b4 > 0))
							{
								num = 4;
								b4--;
							}
							mafiaPlayer2.SetSharedData("mafiaGameRole", num);
							if (!LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer2.Value))
							{
								LobbyList[index].MafiaGamePlayersInfo.Add(mafiaPlayer2.Value, new MafiaGamePlayerData(mafiaPlayer2.Value, mafiaPlayer2.Name, num));
							}
							ClientEvents.freeze(mafiaPlayer2, true);
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(mafiaPlayer2, MafiaGamePlayersPositions[LobbyList[index].LobbyMap][b5 - 1].Item1, 150u, instancedFullVoiceAndRadioReset: true);
							NAPI.Entity.SetEntityRotation(mafiaPlayer2, new Vector3(0f, 0f, MafiaGamePlayersPositions[LobbyList[index].LobbyMap][b5 - 1].Item2));
							Animations.AnimationPlay(mafiaPlayer2, (LobbyList[index].LobbyMap == 0) ? "3_16" : "1_2");
							ClientEvents.mafia_startGameStatusUpdate(mafiaPlayer2);
							ClientEvents.openMafiaHelpStartPage(mafiaPlayer2, 145);
							ClientEvents.mafia_updateMicroStatus(mafiaPlayer2, 1);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("mafiaGameTimerFunction Foreach #2 Exception: " + ex2.ToString());
					}
				}
				LobbyList[index].GameStatus = 2;
				BurnLobbyEntriesAsync(LobbyList[index], (bool burned) =>
				{
					if (!burned)
					{
						Log.Write($"Mafia burn failed lobby={index}", nLog.Type.Warn);
					}
					if (LobbyList.ContainsKey(index))
					{
						LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 145000, () =>
						{
							mafiaGameTimerFunction(index);
						}, isnapitask: true);
					}
				});
			}
			else if (LobbyList[index].GameStatus == 2)
			{
				LobbyList[index].totalPlayers = LobbyList[index].MafiaPlayers.Count;
				LobbyList[index].totalMafia = 0;
				foreach (ExtPlayer mafiaPlayer3 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer3.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer3.Value))
						{
							SendTextInfoForPlayer(mafiaPlayer3, "Ваша роль в этой игре: " + role_names[Main.GetSharedData(mafiaPlayer3, "mafiaGameRole", -1)], 10000);
							ClientEvents.mafia_startSoundSpeech(mafiaPlayer3, "role_take");
							if (Main.GetSharedData(mafiaPlayer3, "mafiaGameRole", -1) == 1)
							{
								LobbyList[index].totalMafia++;
							}
						}
					}
					catch (Exception ex3)
					{
						Log.Write("mafiaGameTimerFunction Foreach #3 Exception: " + ex3.ToString());
					}
				}
				LobbyList[index].GameStatus = 3;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 10000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else if (LobbyList[index].GameStatus == 3)
			{
				if (LobbyList[index].totalMafia < 2)
				{
					foreach (ExtPlayer mafiaPlayer4 in LobbyList[index].MafiaPlayers)
					{
						try
						{
							if (mafiaPlayer4.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer4.Value))
							{
								ClientEvents.mafia_startSoundSpeech(mafiaPlayer4, "night_mafia");
								ClientEvents.setTimeCmd(mafiaPlayer4, 0, 0, 0);
								if (Main.GetSharedData(mafiaPlayer4, "mafiaGameRole", -1) == 1)
								{
									ClientEvents.showMafiaGameMenu(mafiaPlayer4, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), true, false, false, LangFunc.GetText(LangType.Ru, DataName.MafiaKillsMaf), LangFunc.GetText(LangType.Ru, DataName.YouHave30Sec));
								}
							}
						}
						catch (Exception ex4)
						{
							Log.Write("mafiaGameTimerFunction Foreach #4 Exception: " + ex4.ToString());
						}
					}
					LobbyList[index].GameStatus = 4;
					mafiaGameTimerFunction(index);
					return;
				}
				foreach (ExtPlayer mafiaPlayer5 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer5.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer5.Value))
						{
							ClientEvents.mafia_startSoundSpeech(mafiaPlayer5, "night_mafia");
							ClientEvents.setTimeCmd(mafiaPlayer5, 0, 0, 0);
							if (Main.GetSharedData(mafiaPlayer5, "mafiaGameRole", -1) == 1)
							{
								ClientEvents.mafia_updateMicroStatus(mafiaPlayer5, 2);
								ClientEvents.showMafiaGameMenu(mafiaPlayer5, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), true, false, false, LangFunc.GetText(LangType.Ru, DataName.MafiaKillsMaf), LangFunc.GetText(LangType.Ru, DataName.YouHave1Min));
								SendTextInfoForPlayer(mafiaPlayer5, LangFunc.GetText(LangType.Ru, DataName.YouHave1MinDiscuss), 10000);
							}
						}
					}
					catch (Exception ex5)
					{
						Log.Write("mafiaGameTimerFunction Foreach #5 Exception: " + ex5.ToString());
					}
				}
				LobbyList[index].GameStatus = 4;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 60000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else if (LobbyList[index].GameStatus == 4)
			{
				LobbyList[index].mafiaGameVoteStatus = 4;
				LobbyList[index].mafiaGame_toKickList = new List<int>();
				LobbyList[index].wasKilled = -1;
				foreach (ExtPlayer mafiaPlayer6 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer6.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer6.Value) && Main.GetSharedData(mafiaPlayer6, "mafiaGameRole", -1) == 1)
						{
							ClientEvents.mafia_updateMicroStatus(mafiaPlayer6, 1);
							ClientEvents.updateVoteStatusMafiaGame(mafiaPlayer6, true);
							SendTextInfoForPlayer(mafiaPlayer6, LangFunc.GetText(LangType.Ru, DataName.MafiaTakeChoice), 10000);
						}
					}
					catch (Exception ex6)
					{
						Log.Write("mafiaGameTimerFunction Foreach #7 Exception: " + ex6.ToString());
					}
				}
				LobbyList[index].GameStatus = 5;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", (LobbyList[index].totalMafia > 1) ? 15000 : 30000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else if (LobbyList[index].GameStatus == 5)
			{
				if (LobbyList[index].mafiaGame_toKickList.Count > 0)
				{
					List<(int, int)> list = new List<(int, int)>();
					for (int num3 = 0; num3 < LobbyList[index].MafiaPlayers.Count; num3++)
					{
						if (LobbyList[index].mafiaGame_toKickList.Count < 1)
						{
							break;
						}
						IGrouping<int, int> most = (from x in LobbyList[index].mafiaGame_toKickList
							group x by x into x
							orderby x.Count() descending
							select x).First();
						LobbyList[index].mafiaGame_toKickList.RemoveAll((int r) => r == most.Key);
						LobbyList[index].mafiaGame_toKickList.Remove(most.Key);
						list.Add((most.Key, most.Count()));
					}
					if (list.Count < 1 || (list.Count > 1 && list[0].Item2 == list[1].Item2))
					{
						LobbyList[index].wasKilled = -1;
					}
					else
					{
						LobbyList[index].wasKilled = list[0].Item1;
					}
				}
				else
				{
					LobbyList[index].wasKilled = -1;
				}
				foreach (ExtPlayer mafiaPlayer7 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer7.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer7.Value) && Main.GetSharedData(mafiaPlayer7, "mafiaGameRole", -1) == 1)
						{
							ClientEvents.mafia_closeGameMenu(mafiaPlayer7);
						}
					}
					catch (Exception ex7)
					{
						Log.Write("mafiaGameTimerFunction Foreach #10 Exception: " + ex7.ToString());
					}
				}
				LobbyList[index].GameStatus = 6;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 3000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else if (LobbyList[index].GameStatus == 6)
			{
				LobbyList[index].mafiaGameVoteStatus = 6;
				bool flag = false;
				foreach (KeyValuePair<int, MafiaGamePlayerData> item in LobbyList[index].MafiaGamePlayersInfo)
				{
					if (item.Value.PlayerRole == 2 && item.Value.PlayerLife)
					{
						flag = true;
					}
				}
				LobbyList[index].GameStatus = 7;
				if (flag)
				{
					foreach (ExtPlayer mafiaPlayer8 in LobbyList[index].MafiaPlayers)
					{
						try
						{
							if (mafiaPlayer8.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(mafiaPlayer8.Value))
							{
								ClientEvents.mafia_startSoundSpeech(mafiaPlayer8, "night_komisar");
								ClientEvents.setTimeCmd(mafiaPlayer8, 0, 0, 0);
								if (Main.GetSharedData(mafiaPlayer8, "mafiaGameRole", -1) == 2)
								{
									ClientEvents.showMafiaGameMenu(mafiaPlayer8, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), false, true, false, LangFunc.GetText(LangType.Ru, DataName.TryToFindMaf), LangFunc.GetText(LangType.Ru, DataName.YouHave30Sec));
									SendTextInfoForPlayer(mafiaPlayer8, LangFunc.GetText(LangType.Ru, DataName.YouCanProverit), 10000);
								}
							}
						}
						catch (Exception ex8)
						{
							Log.Write("mafiaGameTimerFunction Foreach #13 Exception: " + ex8.ToString());
						}
					}
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 30000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
				}
				else
				{
					mafiaGameTimerFunction(index);
				}
			}
			else if (LobbyList[index].GameStatus == 7)
			{
				LobbyList[index].mafiaGameVoteStatus = 7;
				LobbyList[index].wasHealed = -1;
				bool flag2 = false;
				foreach (KeyValuePair<int, MafiaGamePlayerData> item2 in LobbyList[index].MafiaGamePlayersInfo)
				{
					if (item2.Value.PlayerRole == 3 && item2.Value.PlayerLife)
					{
						flag2 = true;
					}
				}
				LobbyList[index].GameStatus = 8;
				if (flag2)
				{
					foreach (ExtPlayer mafiaPlayer9 in LobbyList[index].MafiaPlayers)
					{
						try
						{
							if (mafiaPlayer9.IsCharacterData())
							{
								ClientEvents.mafia_startSoundSpeech(mafiaPlayer9, "night_doctor");
								ClientEvents.setTimeCmd(mafiaPlayer9, 0, 0, 0);
								if (Main.GetSharedData(mafiaPlayer9, "mafiaGameRole", -1) == 2)
								{
									ClientEvents.mafia_closeGameMenu(mafiaPlayer9);
								}
								if (Main.GetSharedData(mafiaPlayer9, "mafiaGameRole", -1) == 3)
								{
									ClientEvents.showMafiaGameMenu(mafiaPlayer9, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), false, true, false, LangFunc.GetText(LangType.Ru, DataName.MafYouCanHeal), LangFunc.GetText(LangType.Ru, DataName.YouHave30Sec));
									SendTextInfoForPlayer(mafiaPlayer9, LangFunc.GetText(LangType.Ru, DataName.MafTryHeal), 10000);
								}
							}
						}
						catch (Exception ex9)
						{
							Log.Write("mafiaGameTimerFunction Foreach #15 Exception: " + ex9.ToString());
						}
					}
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 30000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
					return;
				}
				foreach (ExtPlayer mafiaPlayer10 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer10.IsCharacterData() && Main.GetSharedData(mafiaPlayer10, "mafiaGameRole", -1) == 2)
						{
							ClientEvents.mafia_closeGameMenu(mafiaPlayer10);
						}
					}
					catch (Exception ex10)
					{
						Log.Write("mafiaGameTimerFunction Foreach #15 Exception: " + ex10.ToString());
					}
				}
				mafiaGameTimerFunction(index);
			}
			else if (LobbyList[index].GameStatus == 8)
			{
				LobbyList[index].mafiaGameVoteStatus = 8;
				LobbyList[index].wasFucked = -1;
				bool flag3 = false;
				foreach (KeyValuePair<int, MafiaGamePlayerData> item3 in LobbyList[index].MafiaGamePlayersInfo)
				{
					if (item3.Value.PlayerRole == 4 && item3.Value.PlayerLife)
					{
						flag3 = true;
					}
				}
				LobbyList[index].GameStatus = 9;
				if (flag3)
				{
					foreach (ExtPlayer mafiaPlayer11 in LobbyList[index].MafiaPlayers)
					{
						try
						{
							if (!mafiaPlayer11.IsCharacterData())
							{
								continue;
							}
							ClientEvents.mafia_startSoundSpeech(mafiaPlayer11, "night_courtesan");
							ClientEvents.setTimeCmd(mafiaPlayer11, 0, 0, 0);
							if (Main.GetSharedData(mafiaPlayer11, "mafiaGameRole", -1) == 3)
							{
								if (LobbyList[index].wasHealed == -1)
								{
									SendTextInfoForPlayer(mafiaPlayer11, "К сожалению, время истекло. Вы никого не вылечили.");
								}
								ClientEvents.mafia_closeGameMenu(mafiaPlayer11);
							}
							if (Main.GetSharedData(mafiaPlayer11, "mafiaGameRole", -1) == 4)
							{
								ClientEvents.showMafiaGameMenu(mafiaPlayer11, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), false, true, false, LangFunc.GetText(LangType.Ru, DataName.MafSexGo), LangFunc.GetText(LangType.Ru, DataName.YouHave30Sec));
								SendTextInfoForPlayer(mafiaPlayer11, LangFunc.GetText(LangType.Ru, DataName.MafSexTry), 10000);
							}
						}
						catch (Exception ex11)
						{
							Log.Write("mafiaGameTimerFunction Foreach #17 Exception: " + ex11.ToString());
						}
					}
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 30000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
					return;
				}
				foreach (ExtPlayer mafiaPlayer12 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer12.IsCharacterData() && Main.GetSharedData(mafiaPlayer12, "mafiaGameRole", -1) == 3)
						{
							if (LobbyList[index].wasHealed == -1)
							{
								SendTextInfoForPlayer(mafiaPlayer12, LangFunc.GetText(LangType.Ru, DataName.MafHealTimeOut));
							}
							ClientEvents.mafia_closeGameMenu(mafiaPlayer12);
						}
					}
					catch (Exception ex12)
					{
						Log.Write("mafiaGameTimerFunction Foreach #17 Exception: " + ex12.ToString());
					}
				}
				mafiaGameTimerFunction(index);
			}
			else if (LobbyList[index].GameStatus == 9)
			{
				foreach (ExtPlayer mafiaPlayer13 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer13.IsCharacterData())
						{
							if (Main.GetSharedData(mafiaPlayer13, "mafiaGameRole", -1) == 4 && LobbyList[index].wasFucked == -1)
							{
								SendTextInfoForPlayer(mafiaPlayer13, LangFunc.GetText(LangType.Ru, DataName.MafSexTimeout));
							}
							ClientEvents.mafia_closeGameMenu(mafiaPlayer13);
						}
					}
					catch (Exception ex13)
					{
						Log.Write("mafiaGameTimerFunction Foreach #19 Exception: " + ex13.ToString());
					}
				}
				LobbyList[index].GameStatus = 10;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 5000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else if (LobbyList[index].GameStatus == 10)
			{
				ExtPlayer extPlayer = null;
				if (LobbyList[index].doctorLastHealNumberNightStatus > 0)
				{
					LobbyList[index].doctorLastHealNumberNightStatus--;
				}
				if (LobbyList[index].wasFucked > -1 && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(LobbyList[index].wasFucked))
				{
					if (LobbyList[index].MafiaGamePlayersInfo[LobbyList[index].wasFucked].PlayerRole == 3)
					{
						LobbyList[index].wasHealed = -1;
					}
					else if (LobbyList[index].MafiaGamePlayersInfo[LobbyList[index].wasFucked].PlayerRole == 1 && LobbyList[index].totalMafia <= 1)
					{
						LobbyList[index].wasKilled = -1;
					}
				}
				foreach (ExtPlayer mafiaPlayer14 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (!mafiaPlayer14.IsCharacterData())
						{
							continue;
						}
						ClientEvents.mafia_startSoundSpeech(mafiaPlayer14, "new_day");
						ClientEvents.updateClientMafiaStandbyStatus(mafiaPlayer14, false);
						ClientEvents.setTimeCmd(mafiaPlayer14, 12, 0, 0);
						if (LobbyList[index].wasKilled > -1 && LobbyList[index].wasKilled != LobbyList[index].wasHealed)
						{
							SendTextInfoForPlayer(mafiaPlayer14, LangFunc.GetText(LangType.Ru, DataName.MafDied, LobbyList[index].wasKilled), 10000);
							if (mafiaPlayer14.Value == LobbyList[index].wasKilled)
							{
								extPlayer = mafiaPlayer14;
							}
							NeptuneEvo.BattlePass.Repository.UpdateReward(mafiaPlayer14, 131);
						}
						else
						{
							SendTextInfoForPlayer(mafiaPlayer14, LangFunc.GetText(LangType.Ru, DataName.MafNoDied), 10000);
						}
					}
					catch (Exception ex14)
					{
						Log.Write("mafiaGameTimerFunction Foreach #21 Exception: " + ex14.ToString());
					}
				}
				if (extPlayer != null)
				{
					SessionData sessionData2 = extPlayer.GetSessionData();
					if (!extPlayer.IsCharacterData() || sessionData2 == null)
					{
						return;
					}
					if (Main.GetSharedData(extPlayer, "mafiaGameRole", -1) == 1)
					{
						LobbyList[index].totalMafia--;
					}
					LobbyList[index].MafiaPlayers.Remove(extPlayer);
					extPlayer.SetSharedData("mafiaGameRole", 0);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(extPlayer, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
					ClientEvents.freeze(extPlayer, false);
					ClientEvents.mafia_clearGameInfo(extPlayer);
					ClientEvents.setTimeCmd(extPlayer, -1, -1, -1);
					Animations.AnimationPlay(extPlayer, "-1");
					sessionData2.InMafiaLobby = -1;
					if (LobbyList[index].MafiaGamePlayersInfo.ContainsKey(extPlayer.Value))
					{
						LobbyList[index].MafiaGamePlayersInfo[extPlayer.Value].PlayerLife = false;
					}
					if (LobbyList[index].totalMafia >= LobbyList[index].MafiaPlayers.Count - LobbyList[index].totalMafia)
					{
						mafiaGame_finish(index, 1);
						return;
					}
					LobbyList[index].mafiaGameDiscussionStatus = LobbyList[index].MafiaPlayers.Count;
					LobbyList[index].mafiaGamePlayerTurn = 0;
					LobbyList[index].GameStatus = 11;
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 10000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
				}
				else
				{
					LobbyList[index].mafiaGameDiscussionStatus = LobbyList[index].MafiaPlayers.Count;
					LobbyList[index].mafiaGamePlayerTurn = 0;
					LobbyList[index].GameStatus = 11;
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 10000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
				}
			}
			else if (LobbyList[index].GameStatus == 11)
			{
				int num4 = 0;
				ExtPlayer extPlayer2 = null;
				if (LobbyList[index].mafiaGameDiscussionStatus > 0 && LobbyList[index].MafiaPlayers.Count > LobbyList[index].mafiaGamePlayerTurn)
				{
					extPlayer2 = LobbyList[index].MafiaPlayers[LobbyList[index].mafiaGamePlayerTurn];
				}
				foreach (KeyValuePair<int, MafiaGamePlayerData> item4 in LobbyList[index].MafiaGamePlayersInfo)
				{
					if (LobbyList[index].mafiaGameDiscussionStatus <= 0 && item4.Value.PlayerLife)
					{
						item4.Value.PlayerMute = false;
					}
					else
					{
						item4.Value.PlayerMute = true;
					}
				}
				if (LobbyList[index].mafiaGameDiscussionStatus > 0 && extPlayer2 != null && extPlayer2.IsCharacterData() && LobbyList[index].MafiaGamePlayersInfo.ContainsKey(extPlayer2.Value))
				{
					num4 = extPlayer2.Value;
					LobbyList[index].MafiaGamePlayersInfo[extPlayer2.Value].PlayerMute = false;
				}
				foreach (ExtPlayer mafiaPlayer15 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (!mafiaPlayer15.IsCharacterData())
						{
							continue;
						}
						if (LobbyList[index].mafiaGameDiscussionStatus >= LobbyList[index].MafiaPlayers.Count)
						{
							ClientEvents.mafia_startSoundSpeech(mafiaPlayer15, "day_discussion");
							ClientEvents.setTimeCmd(mafiaPlayer15, 12, 0, 0);
							ClientEvents.mafia_updateMicroStatus(mafiaPlayer15, 3);
							SendTextInfoForPlayer(mafiaPlayer15, LangFunc.GetText(LangType.Ru, DataName.EveryHave30Sec), 10000);
						}
						if (LobbyList[index].mafiaGameDiscussionStatus > 0)
						{
							ClientEvents.showMafiaGameMenu(mafiaPlayer15, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), true, false, true, LangFunc.GetText(LangType.Ru, DataName.DayMafiaVote), LangFunc.GetText(LangType.Ru, DataName.VseHave30Sec));
							if (mafiaPlayer15 == extPlayer2)
							{
								ClientEvents.mafia_updateMicroStatus(mafiaPlayer15, 2);
							}
							else
							{
								ClientEvents.mafia_updateMicroStatus(mafiaPlayer15, 3);
							}
							Notify.Send(mafiaPlayer15, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OcheredChela, num4), 3000);
						}
						else
						{
							ClientEvents.showMafiaGameMenu(mafiaPlayer15, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), true, false, true, LangFunc.GetText(LangType.Ru, DataName.DayVoteing), LangFunc.GetText(LangType.Ru, DataName.VseHave1Min));
							ClientEvents.mafia_updateMicroStatus(mafiaPlayer15, 2);
						}
					}
					catch (Exception ex15)
					{
						Log.Write("mafiaGameTimerFunction Foreach #23 Exception: " + ex15.ToString());
					}
				}
				if (LobbyList[index].mafiaGameDiscussionStatus >= 1)
				{
					LobbyList[index].mafiaGamePlayerTurn++;
					LobbyList[index].mafiaGameDiscussionStatus--;
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 30000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
				}
				else if (LobbyList[index].mafiaGameDiscussionStatus <= 0)
				{
					LobbyList[index].GameStatus = 12;
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 60000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
				}
			}
			else if (LobbyList[index].GameStatus == 12)
			{
				LobbyList[index].mafiaGameVoteStatus = 12;
				LobbyList[index].mafiaGame_toKickList = new List<int>();
				foreach (KeyValuePair<int, MafiaGamePlayerData> item5 in LobbyList[index].MafiaGamePlayersInfo)
				{
					item5.Value.PlayerMute = true;
				}
				foreach (ExtPlayer mafiaPlayer16 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer16.IsCharacterData())
						{
							ClientEvents.mafia_startSoundSpeech(mafiaPlayer16, "day_vote");
							ClientEvents.setTimeCmd(mafiaPlayer16, 12, 0, 0);
							ClientEvents.showMafiaGameMenu(mafiaPlayer16, EventJson.Of(LobbyList[index].MafiaGamePlayersInfo), true, true, true, LangFunc.GetText(LangType.Ru, DataName.DayPlayerChoice), LangFunc.GetText(LangType.Ru, DataName.VseHave15Sec));
							ClientEvents.mafia_updateMicroStatus(mafiaPlayer16, 1);
							SendTextInfoForPlayer(mafiaPlayer16, LangFunc.GetText(LangType.Ru, DataName.VoteJail15), 10000);
						}
					}
					catch (Exception ex16)
					{
						Log.Write("mafiaGameTimerFunction Foreach #25 Exception: " + ex16.ToString());
					}
				}
				LobbyList[index].GameStatus = 13;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 15000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
			else
			{
				if (LobbyList[index].GameStatus != 13)
				{
					return;
				}
				if (LobbyList[index].mafiaGame_toKickList.Count > 0)
				{
					int num5 = -1;
					ExtPlayer extPlayer3 = null;
					List<(int, int)> list2 = new List<(int, int)>();
					for (int num6 = 0; num6 < LobbyList[index].MafiaPlayers.Count; num6++)
					{
						if (LobbyList[index].mafiaGame_toKickList.Count < 1)
						{
							break;
						}
						IGrouping<int, int> most2 = (from x in LobbyList[index].mafiaGame_toKickList
							group x by x into x
							orderby x.Count() descending
							select x).First();
						LobbyList[index].mafiaGame_toKickList.RemoveAll((int r) => r == most2.Key);
						LobbyList[index].mafiaGame_toKickList.Remove(most2.Key);
						list2.Add((most2.Key, most2.Count()));
					}
					num5 = ((list2.Count >= 1 && (list2.Count <= 1 || list2[0].Item2 != list2[1].Item2)) ? list2[0].Item1 : (-1));
					if (num5 > -1)
					{
						foreach (ExtPlayer mafiaPlayer17 in LobbyList[index].MafiaPlayers)
						{
							try
							{
								if (!mafiaPlayer17.IsCharacterData())
								{
									continue;
								}
								ClientEvents.mafia_closeGameMenu(mafiaPlayer17);
								if (num5 >= 0)
								{
									SendTextInfoForPlayer(mafiaPlayer17, LangFunc.GetText(LangType.Ru, DataName.SomebodyJail, num5), 10000);
									if (mafiaPlayer17.Value == num5)
									{
										extPlayer3 = mafiaPlayer17;
									}
									NeptuneEvo.BattlePass.Repository.UpdateReward(mafiaPlayer17, 131);
								}
								else
								{
									SendTextInfoForPlayer(mafiaPlayer17, LangFunc.GetText(LangType.Ru, DataName.VoteEquals), 10000);
								}
							}
							catch (Exception ex17)
							{
								Log.Write("mafiaGameTimerFunction Foreach #28 Exception: " + ex17.ToString());
							}
						}
						SessionData sessionData3 = extPlayer3.GetSessionData();
						if (extPlayer3 != null && extPlayer3.IsCharacterData() && sessionData3 != null)
						{
							if (Main.GetSharedData(extPlayer3, "mafiaGameRole", -1) == 1)
							{
								LobbyList[index].totalMafia--;
							}
							LobbyList[index].MafiaPlayers.Remove(extPlayer3);
							extPlayer3.SetSharedData("mafiaGameRole", 0);
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(extPlayer3, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
							ClientEvents.freeze(extPlayer3, false);
							ClientEvents.mafia_clearGameInfo(extPlayer3);
							ClientEvents.setTimeCmd(extPlayer3, -1, -1, -1);
							Animations.AnimationPlay(extPlayer3, "-1");
							sessionData3.InMafiaLobby = -1;
							if (LobbyList[index].MafiaGamePlayersInfo.ContainsKey(extPlayer3.Value))
							{
								LobbyList[index].MafiaGamePlayersInfo[extPlayer3.Value].PlayerLife = false;
							}
							if (LobbyList[index].totalMafia >= LobbyList[index].MafiaPlayers.Count - LobbyList[index].totalMafia)
							{
								mafiaGame_finish(index, 1);
								return;
							}
							if (LobbyList[index].totalMafia <= 0)
							{
								mafiaGame_finish(index, 2);
								return;
							}
							LobbyList[index].GameStatus = 3;
							LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 5000, () =>
							{
								mafiaGameTimerFunction(index);
							}, isnapitask: true);
						}
						else
						{
							LobbyList[index].GameStatus = 3;
							LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 5000, () =>
							{
								mafiaGameTimerFunction(index);
							}, isnapitask: true);
						}
						return;
					}
					foreach (ExtPlayer mafiaPlayer18 in LobbyList[index].MafiaPlayers)
					{
						try
						{
							if (mafiaPlayer18.IsCharacterData())
							{
								ClientEvents.mafia_closeGameMenu(mafiaPlayer18);
								SendTextInfoForPlayer(mafiaPlayer18, LangFunc.GetText(LangType.Ru, DataName.VoteEquals), 10000);
							}
						}
						catch (Exception ex18)
						{
							Log.Write("mafiaGameTimerFunction Foreach #28 Exception: " + ex18.ToString());
						}
					}
					LobbyList[index].GameStatus = 3;
					LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 5000, () =>
					{
						mafiaGameTimerFunction(index);
					}, isnapitask: true);
					return;
				}
				foreach (ExtPlayer mafiaPlayer19 in LobbyList[index].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer19.IsCharacterData())
						{
							SendTextInfoForPlayer(mafiaPlayer19, LangFunc.GetText(LangType.Ru, DataName.NoJail));
							ClientEvents.mafia_closeGameMenu(mafiaPlayer19);
						}
					}
					catch (Exception ex19)
					{
						Log.Write("mafiaGameTimerFunction Foreach #29 Exception: " + ex19.ToString());
					}
				}
				LobbyList[index].GameStatus = 3;
				LobbyList[index].mafiaGameTimer = Timers.StartOnce("mafiaGameTimer", 5000, () =>
				{
					mafiaGameTimerFunction(index);
				}, isnapitask: true);
			}
		}
		catch (Exception ex20)
		{
			Log.Write("mafiaGameTimerFunction Exception: " + ex20.ToString());
		}
	}

	private static void mafiaGame_finish(int index, int state)
	{
		try
		{
			if (!LobbyList.ContainsKey(index))
			{
				return;
			}
			int num = LobbyList[index].LobbyPrice * LobbyList[index].totalPlayers / LobbyList[index].MafiaPlayers.Count;
			string mafiaGameTimer = LobbyList[index].mafiaGameTimer;
			if (mafiaGameTimer != null)
			{
				Timers.Stop(mafiaGameTimer);
			}
			bool flag = TryClaimLobbySettle(LobbyList[index]);
			int settleGen = (flag ? LobbyList[index].SettleGen : 0);
			foreach (ExtPlayer mafiaPlayer in LobbyList[index].MafiaPlayers)
			{
				try
				{
					if (!mafiaPlayer.IsCharacterData())
					{
						continue;
					}
					SessionData sessionData = mafiaPlayer.GetSessionData();
					if (sessionData == null)
					{
						continue;
					}
					ClientEvents.mafia_clearGameInfo(mafiaPlayer);
					sessionData.InMafiaLobby = -1;
					switch (state)
					{
					case 1:
						ClientEvents.mafia_startSoundSpeech(mafiaPlayer, "mafia_win");
						SendTextInfoForPlayer(mafiaPlayer, LangFunc.GetText(LangType.Ru, DataName.MafiaWin, num), 10000);
						if (flag && LobbyList[index].EntriesBurned && Main.GetSharedData(mafiaPlayer, "mafiaGameRole", -1) == 1)
						{
							CreditMafiaWin(mafiaPlayer, index, settleGen, Math.Abs(num), "mafia_win");
						}
						break;
					case 2:
						ClientEvents.mafia_startSoundSpeech(mafiaPlayer, "peaceful_win");
						SendTextInfoForPlayer(mafiaPlayer, LangFunc.GetText(LangType.Ru, DataName.MirWin, num), 10000);
						if (flag && LobbyList[index].EntriesBurned && Main.GetSharedData(mafiaPlayer, "mafiaGameRole", -1) > 1)
						{
							CreditMafiaWin(mafiaPlayer, index, settleGen, Math.Abs(num), "mafia_peaceful_win");
						}
						break;
					}
					mafiaPlayer.SetSharedData("mafiaGameRole", 0);
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(mafiaPlayer, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
					ClientEvents.setTimeCmd(mafiaPlayer, -1, -1, -1);
					Animations.AnimationPlay(mafiaPlayer, "-1");
					ClientEvents.freeze(mafiaPlayer, false);
					NeptuneEvo.BattlePass.Repository.UpdateReward(mafiaPlayer, 131);
				}
				catch (Exception ex)
				{
					Log.Write("mafiaGame_finish Foreach Exception: " + ex.ToString());
				}
			}
			LobbyList.Remove(index);
			UpdateLobbyList();
		}
		catch (Exception ex2)
		{
			Log.Write("mafiaGame_finish Exception: " + ex2.ToString());
		}
	}

	public static void LeaveMafiaGame(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inMafiaLobby = sessionData.InMafiaLobby;
			if (inMafiaLobby < 0 || !LobbyList.ContainsKey(inMafiaLobby) || !LobbyList[inMafiaLobby].MafiaPlayers.Remove(player))
			{
				return;
			}
			if (LobbyList[inMafiaLobby].MafiaGamePlayersInfo.ContainsKey(player.Value) && LobbyList[inMafiaLobby].GameStatus > 1)
			{
				LobbyList[inMafiaLobby].MafiaGamePlayersInfo[player.Value].PlayerLife = false;
			}
			if (LobbyList[inMafiaLobby].GameStatus > 1)
			{
				player.SetSharedData("mafiaGameRole", 0);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
				ClientEvents.freeze(player, false);
				ClientEvents.mafia_clearGameInfo(player);
				ClientEvents.setTimeCmd(player, -1, -1, -1);
				Animations.AnimationPlay(player, "-1");
			}
			sessionData.InMafiaLobby = -1;
			if (LobbyList[inMafiaLobby].GameStatus <= 1)
			{
				ReleaseLobbyEntry(LobbyList[inMafiaLobby], player);
			}
			if (LobbyList[inMafiaLobby].MafiaPlayers.Count < 6 && LobbyList[inMafiaLobby].GameStatus > 1)
			{
				string mafiaGameTimer = LobbyList[inMafiaLobby].mafiaGameTimer;
				if (mafiaGameTimer != null)
				{
					Timers.Stop(mafiaGameTimer);
				}
				foreach (ExtPlayer mafiaPlayer in LobbyList[inMafiaLobby].MafiaPlayers)
				{
					try
					{
						SessionData sessionData2 = mafiaPlayer.GetSessionData();
						if (mafiaPlayer.IsCharacterData() && sessionData2 != null)
						{
							Notify.Send(mafiaPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OstalosMaloPla), 3000);
							mafiaPlayer.SetSharedData("mafiaGameRole", 0);
							TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(mafiaPlayer, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
							ClientEvents.freeze(mafiaPlayer, false);
							ClientEvents.mafia_clearGameInfo(mafiaPlayer);
							ClientEvents.setTimeCmd(mafiaPlayer, -1, -1, -1);
							Animations.AnimationPlay(mafiaPlayer, "-1");
							sessionData2.InMafiaLobby = -1;
							NeptuneEvo.BattlePass.Repository.UpdateReward(mafiaPlayer, 131);
						}
					}
					catch (Exception ex)
					{
						Log.Write("LeaveMafiaGame Foreach Exception: " + ex.ToString());
					}
				}
				LobbyList.Remove(inMafiaLobby);
				UpdateLobbyList();
				return;
			}
			if (LobbyList[inMafiaLobby].MafiaPlayers.Count >= 1)
			{
				foreach (ExtPlayer mafiaPlayer2 in LobbyList[inMafiaLobby].MafiaPlayers)
				{
					try
					{
						if (mafiaPlayer2.IsCharacterData())
						{
							ClientEvents.airsoft_lobbyMenuHandler(player, 3, EventJson.Of(new int[3]
							{
								LobbyList[inMafiaLobby].MafiaPlayers.Count,
								6,
								LobbyList[inMafiaLobby].MaxPlayers
							}), "mafia", LobbyList[inMafiaLobby].GameStartSeconds);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("LeaveMafiaGame Foreach Exception: " + ex2.ToString());
					}
				}
				return;
			}
			LobbyList.Remove(inMafiaLobby);
			UpdateLobbyList();
		}
		catch (Exception ex3)
		{
			Log.Write("LeaveMafiaGame Exception: " + ex3.ToString());
		}
	}

	public static void SendTextInfoForPlayer(ExtPlayer player, string msg, int delay = 5000)
	{
		try
		{
			if (player.IsCharacterData())
			{
				player.SendChatMessage("~o~[Мафия] " + msg);
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, msg, delay);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendTextInfoForPlayer Exception: " + ex.ToString());
		}
	}

	public static void UpdateLobbyList()
	{
		try
		{
			lock (PlayersInLobbyMenu)
			{
				foreach (ExtPlayer item in PlayersInLobbyMenu)
				{
					if (item.IsCharacterData())
					{
						ClientEvents.airsoft_updateLobbyList_client(item, EventJson.Of(LobbyList), "mafia");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateLobbyList Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, Player killer, uint reason)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				int inMafiaLobby = sessionData.InMafiaLobby;
				if (inMafiaLobby >= 0 && LobbyList.ContainsKey(inMafiaLobby) && player.HasSharedData("mafiaGameRole") && Main.GetSharedData(player, "mafiaGameRole", -1) >= 1 && LobbyList[inMafiaLobby].MafiaPlayers.Contains(player))
				{
					LeaveMafiaGame(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			int inMafiaLobby = sessionData.InMafiaLobby;
			if (inMafiaLobby >= 0 && LobbyList.ContainsKey(inMafiaLobby) && player.HasSharedData("mafiaGameRole") && Main.GetSharedData(player, "mafiaGameRole", -1) >= 1)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, new Vector3(-264.86273, -2018.8616, 30.140831), 0u, instancedFullVoiceAndRadioReset: true);
				ClientEvents.setTimeCmd(player, -1, -1, -1);
				if (LobbyList[inMafiaLobby].MafiaPlayers.Contains(player))
				{
					LeaveMafiaGame(player);
				}
			}
			if (PlayersInLobbyMenu.Contains(player))
			{
				PlayersInLobbyMenu.Remove(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDisconnected Exception: " + ex.ToString());
		}
	}
}
