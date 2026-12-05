using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class StreetRace : Script
{
	private static readonly nLog Log = new nLog("Events.Race");

	private static readonly ConcurrentDictionary<int, object> RaceLocks = new ConcurrentDictionary<int, object>();

	public static Dictionary<int, StreetRaceData> StreetRaceList = new Dictionary<int, StreetRaceData>();

	public static Dictionary<int, int> PlayerToStreetRaceId = new Dictionary<int, int>();

	public static void CancelHeldForWipe(int uuid)
	{
		Trigger.SetMainTask(() =>
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			if (playerByUUID == null || !Main.SafeEntityExists(playerByUUID) || !PlayerToStreetRaceId.TryGetValue(playerByUUID.Value, out var value) || !StreetRaceList.TryGetValue(value, out StreetRaceData value2) || value2 == null)
			{
				return;
			}
			lock (RaceLocks.GetOrAdd(value, (int _) => new object()))
			{
				if (StreetRaceList.TryGetValue(value, out value2) && value2 != null)
				{
					ReleaseRaceHolds(value2);
					StreetRaceList.Remove(value);
					if (value2.created != null && Main.SafeEntityExists(value2.created))
					{
						PlayerToStreetRaceId.Remove(value2.created.Value);
					}
					if (value2.joined != null && Main.SafeEntityExists(value2.joined))
					{
						PlayerToStreetRaceId.Remove(value2.joined.Value);
					}
				}
			}
		}, "CancelHeldForWipe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 48);
	}

	[CustomEvent("server.streetrace.open")]
	public static void OpenStreetRaceMenu(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			ClearData(player, -1);
			if (PlayerToStreetRaceId.ContainsKey(player.Value))
			{
				return;
			}
			FrameListData frameListData = new FrameListData();
			frameListData.Header = "Уличные гонки";
			frameListData.Callback = callback_selectChar;
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 10f, UpdateData.GetPlayerDimension(player)))
			{
				if (!PlayerToStreetRaceId.ContainsKey(item.Value) && item.Value != player.Value && item.IsInVehicle && item.VehicleSeat == 0)
				{
					if (characterData.Friends.ContainsKey(item.Name))
					{
						frameListData.List.Add(new ListData($"{item.Name} - {item.Value} ID", item.Value));
					}
					else
					{
						frameListData.List.Add(new ListData($"{item.Value} ID", item.Value));
					}
				}
			}
			NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
		}
		catch (Exception ex)
		{
			Log.Write("OpenStreetRaceMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_selectChar(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !int.TryParse(listItem, out var result) || !player.IsCharacterData() || PlayerToStreetRaceId.ContainsKey(player.Value))
			{
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(result);
			if (playerByID.IsCharacterData() && !PlayerToStreetRaceId.ContainsKey(playerByID.Value))
			{
				StreetRaceList.Add(player.Value, new StreetRaceData(player, playerByID));
				PlayerToStreetRaceId.Add(player.Value, player.Value);
				PlayerToStreetRaceId.Add(playerByID.Value, player.Value);
				if (!Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.StreetRace), LangFunc.GetText(LangType.Ru, DataName.EnterStavka0to100k), 10, "streetrace"))
				{
					ClearData(player, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_selectChar Exception: " + ex.ToString());
		}
	}

	public static void SelectRate(ExtPlayer player, int rate)
	{
		try
		{
			if (!player.IsCharacterData() || !PlayerToStreetRaceId.ContainsKey(player.Value) || !StreetRaceList.ContainsKey(player.Value))
			{
				return;
			}
			StreetRaceData streetRaceData = StreetRaceList[PlayerToStreetRaceId[player.Value]];
			if (streetRaceData.created == null || streetRaceData.joined == null)
			{
				return;
			}
			CharacterData characterData = streetRaceData.created.GetCharacterData();
			if (characterData == null || characterData.Money < rate)
			{
				ClearData(streetRaceData.created, 0);
				return;
			}
			CharacterData characterData2 = streetRaceData.joined.GetCharacterData();
			if (characterData2 == null || characterData2.Money < rate)
			{
				ClearData(streetRaceData.joined, 0);
				return;
			}
			StreetRaceList[player.Value].rate = rate;
			ClientEvents.client_streetrace_position(player);
		}
		catch (Exception ex)
		{
			Log.Write("SelectRate Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			ClearData(player, 1);
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void Event_OnPlayerExitVehicle(ExtPlayer player, Vehicle vehicle)
	{
		try
		{
			if (!(player == null))
			{
				ClearData(player, 3);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_OnPlayerExitVehicle Exception: " + ex.ToString());
		}
	}

	private static bool TryClaimRaceSettle(StreetRaceData streetRaceData)
	{
		if (streetRaceData == null)
		{
			return false;
		}
		lock (streetRaceData)
		{
			if (streetRaceData.Settled)
			{
				return false;
			}
			streetRaceData.Settled = true;
			streetRaceData.Status = false;
			return true;
		}
	}

	private static void SettleRaceToWinner(StreetRaceData streetRaceData, ExtPlayer winner)
	{
		if (TryClaimRaceSettle(streetRaceData))
		{
			Guid createdHold = streetRaceData.CreatedHold;
			Guid joinedHold = streetRaceData.JoinedHold;
			streetRaceData.CreatedHold = Guid.Empty;
			streetRaceData.JoinedHold = Guid.Empty;
			ExtPlayer created = streetRaceData.created;
			ExtPlayer joined = streetRaceData.joined;
			int rate = streetRaceData.rate;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 4;
				try
				{
					if (rate <= 0 || winner == null)
					{
						if (createdHold != Guid.Empty)
						{
							await BetEscrow.ReleaseAsync(createdHold, created).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (joinedHold != Guid.Empty)
						{
							await BetEscrow.ReleaseAsync(joinedHold, joined).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					else
					{
						bool winnerIsCreated = created != null && created.Value == winner.Value;
						Guid guid = (winnerIsCreated ? createdHold : joinedHold);
						Guid loserHold = (winnerIsCreated ? joinedHold : createdHold);
						bool releaseOk = true;
						bool settleOk = true;
						if (guid != Guid.Empty)
						{
							releaseOk = await BetEscrow.ReleaseAsync(guid, winner).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (loserHold != Guid.Empty)
						{
							settleOk = await BetEscrow.SettleToWinnerAsync(loserHold, winner, rate, 20L).ConfigureAwait(continueOnCapturedContext: false);
						}
						if (!releaseOk || !settleOk)
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (winner != null && Main.SafeEntityExists(winner))
								{
									Notify.Send(winner, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
								}
								ExtPlayer extPlayer = (winnerIsCreated ? joined : created);
								if (extPlayer != null && Main.SafeEntityExists(extPlayer))
								{
									Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SystemErrorGame), 3000);
								}
							}, "SettleRaceToWinner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 251).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"SettleRaceToWinner: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SettleRaceToWinner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 227) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(winner, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void ReleaseRaceHolds(StreetRaceData streetRaceData)
	{
		if (TryClaimRaceSettle(streetRaceData))
		{
			Guid createdHold = streetRaceData.CreatedHold;
			Guid joinedHold = streetRaceData.JoinedHold;
			ExtPlayer created = streetRaceData.created;
			ExtPlayer joined = streetRaceData.joined;
			streetRaceData.CreatedHold = Guid.Empty;
			streetRaceData.JoinedHold = Guid.Empty;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					if (createdHold != Guid.Empty)
					{
						await BetEscrow.ReleaseAsync(createdHold, created).ConfigureAwait(continueOnCapturedContext: false);
					}
					if (joinedHold != Guid.Empty)
					{
						await BetEscrow.ReleaseAsync(joinedHold, joined).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg)
				{
					Log.Write($"ReleaseRaceHolds: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReleaseRaceHolds", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 279) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("StreetRace admit rejected");
			}
		}
	}

	public static void ClearData(ExtPlayer? player, int messageId)
	{
		try
		{
			if (player == null || !PlayerToStreetRaceId.ContainsKey(player.Value))
			{
				return;
			}
			int key = PlayerToStreetRaceId[player.Value];
			lock (RaceLocks.GetOrAdd(key, (int _) => new object()))
			{
				if (!PlayerToStreetRaceId.ContainsKey(player.Value))
				{
					return;
				}
				key = PlayerToStreetRaceId[player.Value];
				PlayerToStreetRaceId.Remove(player.Value);
				if (!StreetRaceList.ContainsKey(key))
				{
					return;
				}
				StreetRaceData streetRaceData = StreetRaceList[key];
				ExtPlayer extPlayer = ((streetRaceData.created?.Value == player.Value) ? streetRaceData.joined : streetRaceData.created);
				bool flag = streetRaceData.Status && !streetRaceData.Settled;
				if (flag && extPlayer != null)
				{
					SettleRaceToWinner(streetRaceData, extPlayer);
				}
				else
				{
					ReleaseRaceHolds(streetRaceData);
				}
				if (extPlayer != null && PlayerToStreetRaceId.ContainsKey(extPlayer.Value))
				{
					PlayerToStreetRaceId.Remove(extPlayer.Value);
				}
				StreetRaceList.Remove(key);
				if (flag && extPlayer != null && extPlayer.IsCharacterData())
				{
					ClientEvents.client_streetrace_clear(extPlayer);
				}
				if (player.IsCharacterData())
				{
					ClientEvents.client_streetrace_clear(player);
				}
				switch (messageId)
				{
				case 0:
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					if (extPlayer != null)
					{
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNotEnoughMoney), 3000);
					}
					break;
				case 1:
					if (flag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouDiedLose), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragDiedWin), 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragDiedCancel), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragDkSWin), 3000);
						}
					}
					break;
				case 2:
					if (extPlayer != null)
					{
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragDkWin), 3000);
					}
					break;
				case 3:
					if (flag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftTsLose), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragLeftTsWin), 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouleftTsCancel), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragLeftTsCancel), 3000);
						}
					}
					break;
				case 4:
					if (flag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustTsLose), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouMustTsLose), 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VragLeftTsWinS), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeftTsCancel), 3000);
						}
					}
					break;
				case 5:
					if (flag)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerFarWin), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFarCancel), 3000);
						}
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerFarWin), 3000);
						if (extPlayer != null)
						{
							Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouFarCancel), 3000);
						}
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("EndWork Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.streetrace.position")]
	public static void StreetRacePosition(ExtPlayer player, float sr_X, float sr_Y, float sr_Z)
	{
		if (!InboundArgs.server_streetrace_positionArgs.TryParse(new object[3] { sr_X, sr_Y, sr_Z }, out var dto, out var _))
		{
			return;
		}
		sr_X = dto.A0;
		sr_Y = dto.A1;
		sr_Z = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData() || !PlayerToStreetRaceId.ContainsKey(player.Value) || !StreetRaceList.ContainsKey(player.Value))
			{
				return;
			}
			StreetRaceData streetRaceData = StreetRaceList[player.Value];
			streetRaceData.Position = new Vector3(sr_X, sr_Y, sr_Z);
			if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath)
			{
				SessionData sessionData2 = streetRaceData.joined?.GetSessionData();
				if (sessionData2 != null && streetRaceData.joined != null && !sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath)
				{
					if (!PlayerOfferGate.TryBeginRequest(streetRaceData.joined, "Events.StreetRace", player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
						return;
					}
					EventSys.SendCoolMsg(streetRaceData.joined, "Гонка", "Вызов на гонку", LangFunc.GetText(LangType.Ru, DataName.PlayerOFferGonka, player.GetOfferIdentityId(), streetRaceData.rate) ?? "", "", 10000, player.GetOfferIdentityString());
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouOfferGonka, streetRaceData.joined.Value), 5000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGonkaNow), 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGonkaNow), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StreetRacePosition Exception: " + ex.ToString());
		}
	}

	public static void Accept(ExtPlayer player)
	{
		try
		{
			if (!PlayerToStreetRaceId.ContainsKey(player.Value))
			{
				return;
			}
			int streetRaceId = PlayerToStreetRaceId[player.Value];
			lock (RaceLocks.GetOrAdd(streetRaceId, (int _) => new object()))
			{
				if (!StreetRaceList.ContainsKey(streetRaceId))
				{
					return;
				}
				StreetRaceData streetRaceData = StreetRaceList[streetRaceId];
				if (streetRaceData.Status || streetRaceData.Settled)
				{
					return;
				}
				if (streetRaceData.created == null || !streetRaceData.created.IsInVehicle || streetRaceData.created.VehicleSeat != 0)
				{
					ClearData(streetRaceData.created, 4);
					return;
				}
				if (streetRaceData.joined == null || !streetRaceData.joined.IsInVehicle || streetRaceData.joined.VehicleSeat != 0)
				{
					ClearData(streetRaceData.joined, 4);
					return;
				}
				if (streetRaceData.created.Position.DistanceTo(streetRaceData.joined.Position) > 10f)
				{
					ClearData(streetRaceData.created, 5);
					return;
				}
				if (UpdateData.CanIChange(streetRaceData.created, streetRaceData.rate, errortext: true) != byte.MaxValue)
				{
					ClearData(streetRaceData.created, 0);
					return;
				}
				if (UpdateData.CanIChange(streetRaceData.joined, streetRaceData.rate, errortext: true) != byte.MaxValue)
				{
					ClearData(streetRaceData.joined, 0);
					return;
				}
				SessionData sessionData = streetRaceData.created.GetSessionData();
				if (sessionData == null)
				{
					return;
				}
				SessionData sessionData2 = streetRaceData.joined.GetSessionData();
				if (sessionData2 == null)
				{
					return;
				}
				if (streetRaceData.rate > 0)
				{
					ExtPlayer createdPlayer = streetRaceData.created;
					ExtPlayer joinedPlayer = streetRaceData.joined;
					int rate = streetRaceData.rate;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						Guid createdHold = Guid.Empty;
						Guid joinedHold = Guid.Empty;
						try
						{
							(bool, Guid) tuple = await BetEscrow.TryHoldAsync(createdPlayer, rate).ConfigureAwait(continueOnCapturedContext: false);
							bool item = tuple.Item1;
							Guid item2 = tuple.Item2;
							createdHold = item2;
							if (!item)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ClearData(createdPlayer, 0);
								}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 506).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							(bool, Guid) tuple2 = await BetEscrow.TryHoldAsync(joinedPlayer, rate).ConfigureAwait(continueOnCapturedContext: false);
							bool item3 = tuple2.Item1;
							Guid item4 = tuple2.Item2;
							joinedHold = item4;
							if (!item3)
							{
								await BetEscrow.ReleaseAsync(createdHold, createdPlayer).ConfigureAwait(continueOnCapturedContext: false);
								createdHold = Guid.Empty;
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ClearData(createdPlayer, 0);
								}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 518).ConfigureAwait(continueOnCapturedContext: false);
								return;
							}
							bool attachOk = false;
							await Trigger.RunOnMainThreadAsync(() =>
							{
								lock (RaceLocks.GetOrAdd(streetRaceId, (int _) => new object()))
								{
									if (StreetRaceList.ContainsKey(streetRaceId) && !streetRaceData.Settled && !streetRaceData.Status)
									{
										streetRaceData.CreatedHold = createdHold;
										streetRaceData.JoinedHold = joinedHold;
										streetRaceData.Status = true;
										attachOk = true;
										SessionData sessionData3 = streetRaceData.created.GetSessionData();
										SessionData sessionData4 = streetRaceData.joined.GetSessionData();
										if (sessionData3 != null)
										{
											sessionData3.StreetRaceTime = DateTime.Now.AddSeconds(10.0);
										}
										if (sessionData4 != null)
										{
											sessionData4.StreetRaceTime = DateTime.Now.AddSeconds(10.0);
										}
										ClientEvents.client_streetrace_start(streetRaceData.created, streetRaceData.Position.X, streetRaceData.Position.Y, streetRaceData.Position.Z, true);
										ClientEvents.client_streetrace_start(streetRaceData.joined, streetRaceData.Position.X, streetRaceData.Position.Y, streetRaceData.Position.Z, false);
									}
								}
							}, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 524).ConfigureAwait(continueOnCapturedContext: false);
							if (!attachOk)
							{
								if (createdHold != Guid.Empty)
								{
									await BetEscrow.ReleaseAsync(createdHold, createdPlayer).ConfigureAwait(continueOnCapturedContext: false);
								}
								if (joinedHold != Guid.Empty)
								{
									await BetEscrow.ReleaseAsync(joinedHold, joinedPlayer).ConfigureAwait(continueOnCapturedContext: false);
								}
								return;
							}
							createdHold = Guid.Empty;
							joinedHold = Guid.Empty;
						}
						catch (Exception arg)
						{
							Log.Write($"Accept hold: {arg}");
							if (createdHold != Guid.Empty)
							{
								try
								{
									await BetEscrow.ReleaseAsync(createdHold, createdPlayer).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
							}
							if (joinedHold != Guid.Empty)
							{
								try
								{
									await BetEscrow.ReleaseAsync(joinedHold, joinedPlayer).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
							}
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Accept", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\StreetRace.cs", 495) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
				}
				else
				{
					streetRaceData.Status = true;
					sessionData.StreetRaceTime = DateTime.Now.AddSeconds(10.0);
					sessionData2.StreetRaceTime = DateTime.Now.AddSeconds(10.0);
					ClientEvents.client_streetrace_start(streetRaceData.created, streetRaceData.Position.X, streetRaceData.Position.Y, streetRaceData.Position.Z, true);
					ClientEvents.client_streetrace_start(streetRaceData.joined, streetRaceData.Position.X, streetRaceData.Position.Y, streetRaceData.Position.Z, false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Accept Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.streetrace.finished")]
	public static void StreetRaceFinished(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !PlayerToStreetRaceId.ContainsKey(player.Value))
			{
				return;
			}
			int key = PlayerToStreetRaceId[player.Value];
			object orAdd = RaceLocks.GetOrAdd(key, (int _) => new object());
			ExtPlayer extPlayer = null;
			int num = 0;
			lock (orAdd)
			{
				if (!StreetRaceList.ContainsKey(key))
				{
					return;
				}
				StreetRaceData streetRaceData = StreetRaceList[key];
				if (!streetRaceData.Status || streetRaceData.Settled)
				{
					return;
				}
				num = Convert.ToInt32((double)(streetRaceData.rate * 2) * 0.9);
				extPlayer = ((streetRaceData.created != null && streetRaceData.created.Value == player.Value) ? streetRaceData.joined : streetRaceData.created);
				SettleRaceToWinner(streetRaceData, player);
				if (PlayerToStreetRaceId.ContainsKey(player.Value))
				{
					PlayerToStreetRaceId.Remove(player.Value);
				}
				if (extPlayer != null && PlayerToStreetRaceId.ContainsKey(extPlayer.Value))
				{
					PlayerToStreetRaceId.Remove(extPlayer.Value);
				}
				StreetRaceList.Remove(key);
			}
			ClientEvents.client_streetrace_clear(player);
			if (extPlayer != null && extPlayer.IsCharacterData())
			{
				ClientEvents.client_streetrace_clear(extPlayer);
			}
			EventSys.SendCoolMsg(player, "Гонка", "Победа!", LangFunc.GetText(LangType.Ru, DataName.YouWinGonka, num) ?? "", "", 10000);
			if (extPlayer != null)
			{
				EventSys.SendCoolMsg(extPlayer, "Гонка", "Поражение :(", LangFunc.GetText(LangType.Ru, DataName.YouLoseGonka, num) ?? "", "", 10000);
			}
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 35);
			if (extPlayer != null)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 35);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StreetRaceFinished Exception: " + ex.ToString());
		}
	}
}
