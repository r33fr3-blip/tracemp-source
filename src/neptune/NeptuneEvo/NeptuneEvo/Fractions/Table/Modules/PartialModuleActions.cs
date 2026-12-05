using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class PartialModuleActions
{
	private sealed class MassBonusEntry
	{
		public int StaticId;

		public long Amount;

		public string? Comment;
	}

	public static void HandleDatabase(ExtPlayer player, string action, string payload)
	{
		switch (action)
		{
		case "trackingPlayer":
			HandleTracking(player, payload);
			break;
		case "stopTracking":
			HandleStopTracking(player, payload);
			break;
		case "setWanted":
			HandleSetWanted(player, payload);
			break;
		case "removeRecord":
			HandleRemoveRecord(player, payload);
			break;
		}
	}

	public static void HandleFines(ExtPlayer player, string action, string payload)
	{
		if (!(action == "ticketCar"))
		{
			if (action == "searchCar")
			{
				DatabaseSearchHelper.SearchAsync(player, payload ?? "", "vehicles");
			}
		}
		else
		{
			HandleTicketCar(player, payload);
		}
	}

	public static void HandleStoreLogs(ExtPlayer player, FractionData fractionData, string payload = "{}")
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				StoreLogFilter filter = ParseStoreLogFilter(payload);
				List<object> rows = await StoreHelper.BuildFractionRowsAsync(fractionData, filter, logsOnly: true);
				ClientEvents.client_frac_main_storeInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = (filter?.Query ?? ""),
					Rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleStoreLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 64) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void HandleBonusesMass(ExtPlayer player, FractionData fractionData, string action, string payload = "{}")
	{
		switch (action)
		{
		case "massGet":
			Trigger.SetTask(() =>
			{
				try
				{
					List<MassBonusEntry> list = ParseMassEntries(payload);
					if (list == null || list.Count == 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат файла", 3500);
						ClientEvents.client_frac_main_bonusesMassPreview(player, JsonConvert.SerializeObject(new ArrayPlayersPayload
						{
							ArrayPlayers = new List<object>()
						}));
					}
					else
					{
						Manager.EnsureFracMembers(fractionData.Id);
						Dictionary<int, FractionMemberData> dictionary = (Manager.AllMembers.TryGetValue(fractionData.Id, out List<FractionMemberData> value) ? value : new List<FractionMemberData>()).ToDictionary((FractionMemberData m) => m.UUID, (FractionMemberData m) => m);
						List<object> list2 = new List<object>();
						int num = 1;
						foreach (MassBonusEntry item in list)
						{
							if (!dictionary.TryGetValue(item.StaticId, out var value2))
							{
								list2.Add(new
								{
									id = num,
									staticId = item.StaticId,
									amount = item.Amount,
									comment = "Игрок не найден во фракции",
									error = true
								});
							}
							else
							{
								string fractionRankName = Manager.GetFractionRankName(fractionData.Id, value2.Rank);
								list2.Add(new
								{
									id = num,
									login = (value2.Name ?? "").Replace('_', ' '),
									staticId = item.StaticId,
									rank = (string.IsNullOrWhiteSpace(fractionRankName) ? value2.Rank.ToString() : fractionRankName),
									comment = item.Comment,
									amount = item.Amount,
									error = false
								});
							}
							num++;
						}
						ClientEvents.client_frac_main_bonusesMassPreview(player, JsonConvert.SerializeObject(new ArrayPlayersPayload
						{
							ArrayPlayers = list2
						}));
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, "HandleBonusesMass", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 86);
			break;
		case "massPay":
			Repository.BonusesMassPay(player, payload);
			break;
		case "clearMass":
			BonusesMassState.ClearFraction(fractionData.Id);
			break;
		}
	}

	private static List<MassBonusEntry>? ParseMassEntries(string payload)
	{
		if (string.IsNullOrWhiteSpace(payload) || payload.Trim() == "{}")
		{
			return null;
		}
		try
		{
			JArray jArray = JArray.Parse(payload);
			List<MassBonusEntry> list = new List<MassBonusEntry>();
			foreach (JToken item in jArray)
			{
				if (item is JObject jObject)
				{
					int valueOrDefault = jObject.Value<int?>("staticId").GetValueOrDefault();
					long valueOrDefault2 = jObject.Value<long?>("amount").GetValueOrDefault();
					string text = (jObject.Value<string>("comment") ?? "").Trim();
					if (valueOrDefault <= 0 || valueOrDefault2 <= 0 || text.Length < 3 || text.Length > 24)
					{
						return null;
					}
					list.Add(new MassBonusEntry
					{
						StaticId = valueOrDefault,
						Amount = valueOrDefault2,
						Comment = text
					});
				}
			}
			return (list.Count > 0) ? list : null;
		}
		catch
		{
			return null;
		}
	}

	public static void HandleCallsHistory(ExtPlayer player)
	{
		Repository.Load(player, "calls");
	}

	private static StoreLogFilter? ParseStoreLogFilter(string? payload)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(payload) || payload == "{}")
			{
				return null;
			}
			if (ModulePayloadParser.TryParse<StoreLogFilterPayload>(payload, out StoreLogFilterPayload result, out string _))
			{
				return new StoreLogFilter
				{
					Author = result.Author,
					Action = result.Action,
					Date = result.Date,
					Query = result.Query,
					Type = result.Type,
					PageNumber = result.PageNumber,
					PageSize = result.PageSize,
					Sort = result.Sort
				};
			}
			return JsonConvert.DeserializeObject<StoreLogFilter>(payload);
		}
		catch
		{
			return null;
		}
	}

	private static void HandleTracking(ExtPlayer player, string payload)
	{
		try
		{
			if (TabletDatabaseAuth.TryAuthorize(player, out string error) && ModulePayloadParser.TryParse<DatabaseTrackingPayload>(payload, out DatabaseTrackingPayload result, out error))
			{
				string uid = result.Uid;
				if (!string.IsNullOrWhiteSpace(uid) && int.TryParse(uid, out var result2))
				{
					WantedTrackingService.StartTracking(player, result2);
					DatabaseSearchHelper.SearchAsync(player, "", "wanted");
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleStopTracking(ExtPlayer player, string payload)
	{
		try
		{
			if (TabletDatabaseAuth.TryAuthorize(player, out string error) && player.GetFractionMemberData() != null && ModulePayloadParser.TryParse<DatabaseTrackingPayload>(payload, out DatabaseTrackingPayload result, out error))
			{
				string uid = result.Uid;
				if (!string.IsNullOrWhiteSpace(uid) && int.TryParse(uid, out var result2) && !WantedTrackingService.IsTracking(player.GetUUID(), result2))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не отслеживаете этого игрока", 3000);
					return;
				}
				WantedTrackingService.StopTracking(player.GetUUID());
				DatabaseSearchHelper.SearchAsync(player, "", "wanted");
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleSetWanted(ExtPlayer player, string payload)
	{
		try
		{
			if (!TabletDatabaseAuth.TryAuthorize(player, out string _))
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!ModulePayloadParser.TryParse<DatabaseSetWantedPayload>(payload, out DatabaseSetWantedPayload result, out string error2))
			{
				if (error2 == "wanted_level_range")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Уровень розыска должен быть от {0} до {5}", 3000);
				}
				return;
			}
			string text = result.Uid;
			string reason = (string.IsNullOrWhiteSpace(result.Reason) ? "Розыск через iPad" : result.Reason);
			int level = result.Level;
			if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(result.Query))
			{
				text = result.Query;
			}
			if (!int.TryParse(text, out var uuid))
			{
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
			if (playerByUUID != null)
			{
				SessionData sessionData = playerByUUID.GetSessionData();
				if (level > 0 && (sessionData == null || !sessionData.CuffedData.Cuffed))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть в наручниках", 3000);
					return;
				}
				WantedLevel wantedlevel = ((level > 0) ? new WantedLevel(level, player.Name, DateTime.Now, reason) : null);
				Police.setPlayerWantedLevel(playerByUUID, wantedlevel);
				GameLog.FracLog(fractionMemberData.Id, player.GetUUID(), uuid, player.Name, playerByUUID.Name, (level > 0) ? $"su({level})" : "su(0)");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Розыск обновлён", 3000);
				DatabaseSearchHelper.SearchAsync(player, "", "wanted");
			}
			else
			{
				string issuerName = player.Name;
				int playerId = player.Value;
				int gen = player.SessionData?.SessionGeneration ?? 0;
				bool requireGen = player.SessionData != null;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						string value = ((level > 0) ? CharacterJsonCodec.SerializeWanted(new WantedLevel(level, issuerName, DateTime.Now, reason)) : null);
						await db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Characters c) => c.Wanted, value).UpdateAsync();
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
							{
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, (level > 0) ? "Розыск установлен (offline)" : "Розыск снят (offline)", 3000);
								NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Su, string.Format("iPad розыск {0} #{1}: {2}", (level > 0) ? (level + "★") : "снят", uuid, reason));
								DatabaseSearchHelper.SearchAsync(player2, "", "wanted");
							}
						}, "HandleSetWanted", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 348);
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleSetWanted", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 336) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static bool CanClearConviction(ExtPlayer player)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null || fractionMemberData.Id != 6)
		{
			return false;
		}
		string text = (Manager.GetFractionRankName(fractionMemberData.Id, fractionMemberData.Rank) ?? "").Trim().ToLowerInvariant().Replace('ё', 'е');
		while (text.Contains("  "))
		{
			text = text.Replace("  ", " ");
		}
		switch (text)
		{
		case "губернатор":
		case "вице-губернатор":
		case "вице губернатор":
		case "генеральный прокурор":
		case "пвс":
		case "governor":
		case "vice governor":
			return true;
		default:
			if (text.StartsWith("пвс"))
			{
				return true;
			}
			if (text.Contains("представитель верховного суда"))
			{
				return true;
			}
			return false;
		}
	}

	private static void HandleRemoveRecord(ExtPlayer player, string payload)
	{
		if (!TabletDatabaseAuth.TryAuthorize(player, out string error))
		{
			return;
		}
		if (!CanClearConviction(player))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		if (!ModulePayloadParser.TryParse<DatabaseRemoveRecordPayload>(payload, out DatabaseRemoveRecordPayload result, out error) || !int.TryParse(result.Uid, out var uuid))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный UID", 3000);
			return;
		}
		string recordId = result.RecordId;
		string text = (string.IsNullOrWhiteSpace(result.Tab) ? "record" : result.Tab);
		string normalizedTab = text.Trim().ToLowerInvariant();
		error = normalizedTab;
		if ((!(error == "record") && !(error == "conviction")) || 1 == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		int removePlayerId = player.Value;
		int removeGen = player.SessionData?.SessionGeneration ?? 0;
		bool removeRequireGen = player.SessionData != null;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				bool removed = await DatabaseSearchHelper.RemoveRecordAsync(uuid, normalizedTab, recordId ?? "");
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(removePlayerId, removeGen, removeRequireGen, out ExtPlayer player2))
					{
						if (removed)
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Su, $"iPad снял судимость #{uuid} id={recordId}");
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Судимость снята", 3000);
						}
						else
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Запись не найдена", 3000);
						}
						DatabaseSearchHelper.SearchAsync(player2, "", "players");
					}
				}, "HandleRemoveRecord", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 438);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleRemoveRecord", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 433) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	private static void HandleTicketCar(ExtPlayer player, string payload)
	{
		try
		{
			if (!TabletDatabaseAuth.TryAuthorizeTicket(player, out string error))
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			if (!TabletDatabaseAuth.IsPoliceDatabaseFraction(fractionMemberData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			FinesTicketCarPayload result = null;
			if (!string.IsNullOrWhiteSpace(payload) && payload.TrimStart().StartsWith("{"))
			{
				if (!ModulePayloadParser.TryParse<FinesTicketCarPayload>(payload, out result, out error))
				{
					return;
				}
			}
			else
			{
				if (string.IsNullOrWhiteSpace(payload))
				{
					return;
				}
				result = new FinesTicketCarPayload
				{
					Query = payload.Trim()
				};
			}
			if (result == null)
			{
				return;
			}
			string number = result.Number;
			if (string.IsNullOrWhiteSpace(number))
			{
				number = result.Plate;
			}
			string reason = (string.IsNullOrWhiteSpace(result.Reason) ? "Штраф через iPad" : result.Reason);
			int sum = result.Sum;
			if (string.IsNullOrWhiteSpace(number))
			{
				DatabaseSearchHelper.SearchAsync(player, result.Query ?? payload ?? "", "vehicles");
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int officerUuid = characterData.UUID;
				string officerName = player.Name;
				int ticketPlayerId = player.Value;
				int ticketGen = player.SessionData?.SessionGeneration ?? 0;
				bool ticketRequireGen = player.SessionData != null;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						Vehicles vehicles = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Vehicles.Where((Vehicles v) => v.Number.ToLower() == number.ToLower()));
						if (vehicles == null)
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryResolvePlayer(ticketPlayerId, ticketGen, ticketRequireGen, out ExtPlayer player2))
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "ТС не найдено", 3000);
								}
							}, "HandleTicketCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 534);
							return;
						}
						int ownerUuid = vehicles.OwnerUuid;
						string text = ((ownerUuid > 0 && Main.PlayerNames.TryGetValue(ownerUuid, out string value)) ? value : "—");
						GameLog.Ticket(officerUuid, ownerUuid, sum, reason, officerName, text.Replace('_', ' '));
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryResolvePlayer(ticketPlayerId, ticketGen, ticketRequireGen, out ExtPlayer player2))
							{
								NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Ticket, $"Штраф ТС {number}: ${sum} ({reason})");
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Штраф на ТС " + number + " оформлен", 3000);
								Repository.Load(player2, "fines");
							}
						}, "HandleTicketCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 550);
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleTicketCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\PartialModuleActions.cs", 523) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
