using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class ReportSys : Script
{
	private enum ReportCreateAction
	{
		Merged,
		Created,
		LimitError
	}

	private struct ReportCreateOutcome
	{
		public ReportCreateAction Action;

		public int DeleteDbId;

		public int MergeId;

		public string? MergeJson;

		public ReportTicket? Ticket;

		public bool AlertQueueBusy;

		public bool NeedsDbDelete => DeleteDbId > 0;
	}

	public class ReportMsg
	{
		[JsonProperty("ts")]
		public string? Ts { get; set; }

		[JsonProperty("from")]
		public int From { get; set; }

		[JsonProperty("role")]
		public string? Role { get; set; }

		[JsonProperty("text")]
		public string? Text { get; set; }

		[JsonProperty("kind")]
		public string? Kind { get; set; }

		[JsonProperty("imageUrl")]
		public string? ImageUrl { get; set; }

		[JsonProperty("senderName")]
		public string? SenderName { get; set; }
	}

	public class ReportTicket
	{
		public int Id { get; set; }

		public int OwnerUuid { get; set; }

		public List<ReportMsg> Messages { get; set; } = new List<ReportMsg>();

		public int? AdminUuid { get; set; }

		public DateTime Opened { get; set; }

		public DateTime? Closed { get; set; }
	}

	private static readonly nLog Log = new nLog("Core.Report");

	private const int MaxMessagesPerReport = 200;

	private const int MaxReportFuncNameLength = 32;

	private const int MaxOpenReportsPerAdmin = 3;

	public static Dictionary<int, ReportTicket> Reports = new Dictionary<int, ReportTicket>();

	private const string ClearReportsSystemMessage = "Пожалуйста, продублируйте ваш репорт, если проблема еще актуальна";

	private static object ReportsLock => SharedSyncLocks.ReportsLock;

	internal static void RunWithReportsLock(Action action)
	{
		lock (ReportsLock)
		{
			action();
		}
	}

	internal static T RunWithReportsLock<T>(Func<T> func)
	{
		lock (ReportsLock)
		{
			return func();
		}
	}

	private static bool TryGetTicketLocked(int id, [NotNullWhen(true)] out ReportTicket? ticket)
	{
		lock (ReportsLock)
		{
			if (Reports.TryGetValue(id, out ticket) && ticket != null)
			{
				return true;
			}
			ticket = null;
			return false;
		}
	}

	private static ReportTicket? FindOpenTicketByOwnerUnlocked(int uuid)
	{
		return Reports.Values.FirstOrDefault((ReportTicket r) => r != null && r.OwnerUuid == uuid && !r.Closed.HasValue);
	}

	private static ReportTicket? FindOpenTicketByOwner(int uuid)
	{
		return RunWithReportsLock(() => FindOpenTicketByOwnerUnlocked(uuid));
	}

	private static List<ReportTicket> GetReportsSnapshot(Func<ReportTicket, bool>? filter = null)
	{
		return RunWithReportsLock(() =>
		{
			IEnumerable<ReportTicket> source = Reports.Values.Where((ReportTicket t) => t != null);
			if (filter != null)
			{
				source = source.Where(filter);
			}
			return source.ToList();
		});
	}

	private static bool MutateTicket(int id, Func<ReportTicket, bool> mutator)
	{
		return RunWithReportsLock(() => Reports.TryGetValue(id, out ReportTicket value) && value != null && mutator(value));
	}

	private static bool RemoveTicketLocked(int id)
	{
		return RunWithReportsLock(() => Reports.Remove(id));
	}

	private static int CountOpenReportsForAdminUnlocked(int adminUuid)
	{
		return Enumerable.Count(Reports.Values, (ReportTicket t) => t != null && !t.Closed.HasValue && t.AdminUuid.HasValue && t.AdminUuid.Value == adminUuid);
	}

	private static int CountOpenReportsForAdmin(int adminUuid)
	{
		return RunWithReportsLock(() => CountOpenReportsForAdminUnlocked(adminUuid));
	}

	private static List<ReportMsg> ParseMessages(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new List<ReportMsg>();
		}
		try
		{
			List<ReportMsg> list = JsonConvert.DeserializeObject<List<ReportMsg>>(json);
			if (list == null)
			{
				return new List<ReportMsg>();
			}
			list = list.Where((ReportMsg m) => m != null && !string.IsNullOrEmpty(m.Ts)).ToList();
			foreach (ReportMsg item in list)
			{
				NormalizeMessage(item);
			}
			if (list.Count > 200)
			{
				list = list.OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).Skip(list.Count - 200).ToList();
			}
			return list;
		}
		catch
		{
			return new List<ReportMsg>();
		}
	}

	private static string SerializeMessages(List<ReportMsg> messages)
	{
		return JsonConvert.SerializeObject(messages ?? new List<ReportMsg>());
	}

	private static void NormalizeMessage(ReportMsg msg)
	{
		if (msg != null)
		{
			msg.Text = msg.Text ?? "";
			msg.ImageUrl = (string.IsNullOrWhiteSpace(msg.ImageUrl) ? "" : msg.ImageUrl.Trim());
			if (string.IsNullOrWhiteSpace(msg.Kind))
			{
				msg.Kind = ((!string.IsNullOrWhiteSpace(msg.ImageUrl)) ? "image" : "text");
			}
			else
			{
				msg.Kind = msg.Kind.Trim().ToLowerInvariant();
			}
			if (msg.Kind != "image")
			{
				msg.Kind = "text";
				msg.ImageUrl = "";
			}
			if (msg.Kind == "image" && string.IsNullOrWhiteSpace(msg.ImageUrl))
			{
				msg.Kind = "text";
			}
			msg.SenderName = (string.IsNullOrWhiteSpace(msg.SenderName) ? "" : msg.SenderName.Trim());
		}
	}

	private static bool IsValidImageUrl(string imageUrl)
	{
		if (string.IsNullOrWhiteSpace(imageUrl))
		{
			return false;
		}
		if (!Uri.TryCreate(imageUrl.Trim(), UriKind.Absolute, out Uri result))
		{
			return false;
		}
		if (!result.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!result.Host.Equals("cloud.trace-rp.com", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!result.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string text = result.AbsolutePath.ToLowerInvariant();
		if (!text.EndsWith(".png") && !text.EndsWith(".jpg") && !text.EndsWith(".jpeg"))
		{
			return text.EndsWith(".webp");
		}
		return true;
	}

	private static ReportMsg CreateTextMessage(int from, string role, string text, string? senderName = null)
	{
		return new ReportMsg
		{
			Ts = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk),
			From = from,
			Role = role,
			Text = Main.EscapeHtml(text ?? ""),
			Kind = "text",
			ImageUrl = "",
			SenderName = (string.IsNullOrWhiteSpace(senderName) ? "" : senderName.Trim())
		};
	}

	private static ReportMsg CreateImageMessage(int from, string role, string imageUrl, string? senderName = null)
	{
		return new ReportMsg
		{
			Ts = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk),
			From = from,
			Role = role,
			Text = "",
			Kind = "image",
			ImageUrl = (imageUrl?.Trim() ?? ""),
			SenderName = (string.IsNullOrWhiteSpace(senderName) ? "" : senderName.Trim())
		};
	}

	private static ReportMsg CreateSystemMessage(string text)
	{
		return new ReportMsg
		{
			Ts = ServerTime.FormatRoundTripMsk(ServerTime.NowMsk),
			From = 0,
			Role = "system",
			Text = (text ?? ""),
			Kind = "text",
			ImageUrl = "",
			SenderName = ""
		};
	}

	private static string SanitizeForBoldMarkup(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		return s.Replace("*", "");
	}

	private static int GetPlayerStaticId(ExtPlayer? player)
	{
		if (player == null)
		{
			return 0;
		}
		return player.GetCharacterData()?.UUID ?? 0;
	}

	private static string BuildAdminActionSystemText(ExtPlayer player, int charUuid, string actionLabel)
	{
		string arg = SanitizeForBoldMarkup(NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(charUuid));
		return $"Администратор {arg}#{GetPlayerStaticId(player)} выбрал «{actionLabel}»";
	}

	private static string BuildAdminActionSystemText(string adminName, int adminUuid, string actionLabel)
	{
		string arg = SanitizeForBoldMarkup(string.IsNullOrEmpty(adminName) ? NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(adminUuid) : adminName);
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(adminUuid);
		return $"Администратор {arg}#{GetPlayerStaticId(playerByUUID)} выбрал «{actionLabel}»";
	}

	private static void NotifyReportOwnerAdminAction(ExtPlayer target, int ticketId, ExtPlayer admin, string actionLabel)
	{
		if (!(target == null) && target.IsCharacterData() && !(admin == null) && admin.IsCharacterData())
		{
			CharacterData characterData = admin.GetCharacterData();
			if (characterData != null)
			{
				string arg = BuildAdminActionSystemText(admin, characterData.UUID, actionLabel);
				Trigger.SendChatMessage(target, $"{ChatColors.Report}Репорт #{ticketId} | {arg}");
				ClientEvents.StartDangerButtonSound_client(target, "polic/icq");
			}
		}
	}

	private static string? GetReportFuncActionLabel(string funcName)
	{
		return funcName switch
		{
			"tp" => "Телепортироваться", 
			"sp" => "Следить", 
			"vanish" => "Следить (vanish)", 
			"metp" => "Телепортировать к себе", 
			_ => null, 
		};
	}

	private static string GetMessagePreview(ReportMsg? msg)
	{
		if (msg == null)
		{
			return "";
		}
		NormalizeMessage(msg);
		if (msg.Kind == "image")
		{
			return "[Фото]";
		}
		return msg.Text ?? "";
	}

	private static int CountReportCapableAdminsOnline()
	{
		int num = 0;
		foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
		{
			CharacterData characterData = item.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
			{
				num++;
			}
		}
		return num;
	}

	private static void NotifyReportCreatedForPlayer(ExtPlayer player, ReportMsg firstMsg)
	{
		if (player == null || !player.IsCharacterData())
		{
			return;
		}
		int num = RunWithReportsLock(() => Enumerable.Count(Reports.Values, (ReportTicket t) => t != null && !t.Closed.HasValue));
		int num2 = CountReportCapableAdminsOnline();
		NotifyType type = NotifyType.Info;
		string msg;
		int time;
		if (num2 == 0)
		{
			msg = "Обращение создано. Пока что в сети нет администраторов способных вам помочь. Если проблема серьёзная - сохраните видеозапись и напишите на forum.trace-rp.com";
			time = 15000;
			type = NotifyType.Alert;
		}
		else
		{
			double num3 = (double)num / (double)num2;
			if (num3 > 8.0)
			{
				msg = "Обращение создано. Пока что в сети нет администраторов способных вам помочь. Если проблема серьёзная - сохраните видеозапись и напишите на forum.trace-rp.com";
				time = 15000;
				type = NotifyType.Alert;
			}
			else if (num3 > 5.0)
			{
				msg = "Обращение создано. Сейчас администраторы загружены, ответ может занять более 10 минут";
				time = 7000;
			}
			else if (num3 >= 3.0)
			{
				msg = "Обращение создано. Ответ займёт чуть дольше обычного - 5-10 минут";
				time = 7000;
			}
			else
			{
				msg = "Обращение создано. Время ожидания ответа - 2-5 минут";
				time = 7000;
			}
		}
		Notify.Send(player, type, NotifyPosition.BottomCenter, msg, time);
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Текст: " + GetMessagePreview(firstMsg), 7000);
	}

	private static string ComputeStatus(ReportTicket t)
	{
		if (t.Closed.HasValue)
		{
			return "closed";
		}
		return "open";
	}

	private static string GetOwnerName(int uuid)
	{
		if (Main.TryGetPlayerName(uuid, out string name) && !string.IsNullOrEmpty(name))
		{
			return name;
		}
		return $"#{uuid}";
	}

	private static void AppendPlayerMessageToTicket(ExtPlayer player, ReportTicket ticket, string text, int uuid)
	{
		if (ticket.Messages.Count >= 200)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
			return;
		}
		ReportMsg item = CreateTextMessage(uuid, "player", text);
		ticket.Messages.Add(item);
		string json = SerializeMessages(ticket.Messages);
		int idCopy = ticket.Id;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerMessageToTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 383) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Report admit rejected");
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Сообщение добавлено в обращение.", 4000);
		BroadcastAdminsTicketUpdate(ticket);
		SendPlayerThread(player);
		SendPlayerReportList(player);
	}

	private static void AppendPlayerImageToTicket(ExtPlayer player, ReportTicket ticket, string imageUrl, int uuid)
	{
		if (ticket.Messages.Count >= 200)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
			return;
		}
		if (!IsValidImageUrl(imageUrl))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на изображение.", 4000);
			return;
		}
		ReportMsg item = CreateImageMessage(uuid, "player", imageUrl);
		ticket.Messages.Add(item);
		string json = SerializeMessages(ticket.Messages);
		int idCopy = ticket.Id;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerImageToTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 422) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Report admit rejected");
		}
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Изображение добавлено в обращение.", 4000);
		BroadcastAdminsTicketUpdate(ticket);
		SendPlayerThread(player);
		SendPlayerReportList(player);
	}

	private static ReportTicket TicketFromDbRow(Reports row)
	{
		return new ReportTicket
		{
			Id = row.Id,
			OwnerUuid = row.Uuid,
			Messages = ParseMessages(row.Messanges ?? "[]"),
			AdminUuid = row.AdminUuid,
			Opened = row.Opened,
			Closed = row.Closed
		};
	}

	private static bool IsPlayerLastMessageWaitingOverFiveMinutes(ReportTicket t)
	{
		List<ReportMsg> list = t.Messages.Where((ReportMsg m) => m != null).OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		ReportMsg reportMsg = list[list.Count - 1];
		if (string.IsNullOrEmpty(reportMsg.Ts))
		{
			return false;
		}
		if (!string.Equals(reportMsg.Role, "player", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!DateTimeOffset.TryParse(reportMsg.Ts, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result))
		{
			return false;
		}
		return ServerTime.NowMskOffset - result > TimeSpan.FromMinutes(5.0);
	}

	private static string GetLastMessageAdminDisplayName(ReportTicket t)
	{
		List<ReportMsg> list = t.Messages.Where((ReportMsg m) => m != null).OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).ToList();
		if (list.Count == 0)
		{
			return "";
		}
		ReportMsg reportMsg = list[list.Count - 1];
		if (!string.Equals(reportMsg.Role, "admin", StringComparison.OrdinalIgnoreCase))
		{
			return "";
		}
		return GetOwnerName(reportMsg.From);
	}

	private static object BuildPlayerListSummary(ReportTicket t)
	{
		List<ReportMsg> list = t.Messages.Where((ReportMsg m) => m != null).OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).ToList();
		ReportMsg reportMsg = ((list.Count > 0) ? list[list.Count - 1] : null);
		string messagePreview = GetMessagePreview(reportMsg);
		return new
		{
			id = t.Id,
			opened = t.Opened.ToString("s"),
			closed = t.Closed?.ToString("s"),
			status = ComputeStatus(t),
			adminName = (t.AdminUuid.HasValue ? NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(t.AdminUuid.Value) : ""),
			lastRole = (reportMsg?.Role ?? ""),
			preview = messagePreview,
			lastMessageAdminName = GetLastMessageAdminDisplayName(t)
		};
	}

	private static object BuildAdminListSummary(ReportTicket t)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(t.OwnerUuid);
		List<ReportMsg> list = t.Messages.Where((ReportMsg m) => m != null).OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).ToList();
		string messagePreview = GetMessagePreview((list.Count > 0) ? list[list.Count - 1] : null);
		return new
		{
			id = t.Id,
			ownerUuid = t.OwnerUuid,
			ownerName = GetOwnerName(t.OwnerUuid),
			ownerStaticId = (playerByUUID?.Value ?? 0),
			ownerOnline = (playerByUUID != null && playerByUUID.IsCharacterData()),
			opened = t.Opened.ToString("s"),
			closed = t.Closed?.ToString("s"),
			adminUuid = t.AdminUuid,
			adminName = (t.AdminUuid.HasValue ? NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(t.AdminUuid.Value) : ""),
			status = ComputeStatus(t),
			preview = messagePreview,
			lastMessageAdminName = GetLastMessageAdminDisplayName(t),
			playerLastMsgStale = IsPlayerLastMessageWaitingOverFiveMinutes(t)
		};
	}

	private static bool AdminCanViewTicket(ReportTicket t, int myUuid)
	{
		if (t != null && !t.Closed.HasValue)
		{
			if (t.AdminUuid.HasValue)
			{
				return t.AdminUuid.Value == myUuid;
			}
			return true;
		}
		return false;
	}

	private static object BuildClientDto(ReportTicket t)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(t.OwnerUuid);
		ExtPlayer extPlayer = (t.AdminUuid.HasValue ? Main.GetPlayerByUUID(t.AdminUuid.Value) : null);
		return new
		{
			id = t.Id,
			ownerUuid = t.OwnerUuid,
			ownerName = GetOwnerName(t.OwnerUuid),
			ownerStaticId = (playerByUUID?.Value ?? 0),
			ownerOnline = (playerByUUID != null && playerByUUID.IsCharacterData()),
			opened = t.Opened.ToString("s"),
			closed = t.Closed?.ToString("s"),
			adminUuid = t.AdminUuid,
			adminName = (t.AdminUuid.HasValue ? NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(t.AdminUuid.Value) : ""),
			adminStaticId = (extPlayer?.Value ?? 0),
			adminOnline = (extPlayer != null && extPlayer.IsCharacterData()),
			messages = t.Messages.Where((ReportMsg m) => m != null).OrderBy((ReportMsg m) => m.Ts, StringComparer.Ordinal).ToList(),
			status = ComputeStatus(t),
			playerLastMsgStale = IsPlayerLastMessageWaitingOverFiveMinutes(t),
			lastMessageAdminName = GetLastMessageAdminDisplayName(t)
		};
	}

	public static void SendPlayerReportList(ExtPlayer player)
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					List<Reports> rows = await LinqToDBAsyncCompatibility.ToListAsync((from r in db.PlayerReports
						where r.Uuid == uuid
						orderby r.Opened descending
						select r).Take(100));
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (!(player == null) && player.IsCharacterData())
							{
								List<object> payload = rows.Select((Reports r) => BuildPlayerListSummary(TicketFromDbRow(r))).ToList();
								EmitJson(player, "playerreport_list_json", payload);
							}
						}
						catch (Exception arg2)
						{
							Log.Write($"SendPlayerReportList SetMainTask Exception: {arg2}");
						}
					}, "SendPlayerReportList", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 566);
				}
				catch (Exception arg)
				{
					Log.Write($"SendPlayerReportList Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SendPlayerReportList", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 556) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
		}
	}

	private static void EmitJson(ExtPlayer player, string eventName, object payload)
	{
		string text = JsonConvert.SerializeObject(payload);
		Trigger.ClientEvent(player, eventName, text);
	}

	private static void NotifyReportCreateFailedSafe(ExtPlayer player)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (player != null && player.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось создать обращение. Попробуйте позже.", 5000);
				}
			}
			catch
			{
			}
		}, "NotifyReportCreateFailedSafe", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 598);
	}

	private static void BroadcastAdmins(string eventName, object payload)
	{
		string text = JsonConvert.SerializeObject(payload);
		foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
		{
			try
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
				{
					Trigger.ClientEvent(item, eventName, text);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"BroadcastAdmins Exception: {arg}");
			}
		}
	}

	private static int GetOpenReportQueueCountUnlocked()
	{
		return Enumerable.Count(Reports.Values, (ReportTicket t) => t != null && !t.Closed.HasValue && !t.AdminUuid.HasValue);
	}

	private static int GetOpenReportQueueCount()
	{
		return RunWithReportsLock(() => GetOpenReportQueueCountUnlocked());
	}

	private static object BuildAdminHudStatsPayload()
	{
		List<ReportTicket> reportsSnapshot = GetReportsSnapshot((ReportTicket t) => !t.Closed.HasValue);
		int queue = Enumerable.Count(reportsSnapshot, (ReportTicket t) => !t.AdminUuid.HasValue);
		int active = Enumerable.Count(reportsSnapshot, (ReportTicket t) => t.AdminUuid.HasValue);
		return new { queue, active };
	}

	private static void BroadcastAdminReportHudStats()
	{
		BroadcastAdmins("report_hud_stats_json", BuildAdminHudStatsPayload());
	}

	private static void BroadcastAdminsTicketUpdate(ReportTicket ticket)
	{
		BroadcastAdmins("updatereport_json", BuildAdminListSummary(ticket));
		if (ticket.AdminUuid.HasValue)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(ticket.AdminUuid.Value);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				EmitJson(playerByUUID, "adminreport_ticket_json", BuildClientDto(ticket));
			}
		}
		BroadcastAdminReportHudStats();
	}

	public static void SendReportSettings(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				bool showAdminReportPanel = characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport;
				EmitJson(player, "report_settings_json", new
				{
					minAdminLvlReport = Main.ServerSettings.MinAdminLvlReport,
					showAdminReportPanel = showAdminReportPanel
				});
			}
		}
	}

	public static void SendAdminHudStats(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
			{
				EmitJson(player, "report_hud_stats_json", BuildAdminHudStatsPayload());
			}
		}
	}

	public static void SendPlayerThread(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ReportTicket reportTicket = FindOpenTicketByOwner(characterData.UUID);
				if (reportTicket == null)
				{
					ClientEvents.playerreport_json(player, "null");
				}
				else
				{
					EmitJson(player, "playerreport_json", BuildClientDto(reportTicket));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SendPlayerThread Exception: {arg}");
		}
	}

	public static void Init()
	{
		try
		{
			Dictionary<int, ReportTicket> loadedReports = new Dictionary<int, ReportTicket>();
			using DataTable dataTable = MySQL.QueryRead("SELECT id, uuid, messanges, admin_uuid, opened, closed FROM reports WHERE closed IS NULL ORDER BY opened ASC, id ASC;");
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				foreach (DataRow row in dataTable.Rows)
				{
					if (row != null)
					{
						int num = Convert.ToInt32(row[0]);
						int ownerUuid = Convert.ToInt32(row[1]);
						string json = row[2]?.ToString() ?? "[]";
						int? adminUuid = ((row[3] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(row[3])));
						DateTime opened = Convert.ToDateTime(row[4]);
						DateTime? closed = ((row[5] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row[5])));
						loadedReports[num] = new ReportTicket
						{
							Id = num,
							OwnerUuid = ownerUuid,
							Messages = ParseMessages(json),
							AdminUuid = adminUuid,
							Opened = opened,
							Closed = closed
						};
					}
				}
			}
			List<int> idsClearAdmin = new List<int>();
			RunWithReportsLock(() =>
			{
				Reports = loadedReports;
				foreach (ReportTicket value in Reports.Values)
				{
					if (value != null && !value.Closed.HasValue && value.AdminUuid.HasValue)
					{
						idsClearAdmin.Add(value.Id);
						value.AdminUuid = null;
					}
				}
			});
			if (idsClearAdmin.Count > 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => idsClearAdmin.Contains(r.Id)).Set((Expression<Func<Reports, int?>>)((Reports r) => r.AdminUuid), (int?)null).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Init", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 742) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			BroadcastAdminReportHudStats();
		}
		catch (Exception arg)
		{
			Log.Write($"Init Exception: {arg}");
		}
	}

	public static void onAdminLoad(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
			{
				int myUuid = characterData.UUID;
				List<object> payload = (from t in GetReportsSnapshot((ReportTicket t) => !t.Closed.HasValue && (!t.AdminUuid.HasValue || t.AdminUuid.Value == myUuid))
					orderby t.Opened, t.Id
					select t).Select(BuildAdminListSummary).ToList();
				EmitJson(player, "reports_sync_json", payload);
				EmitJson(player, "report_hud_stats_json", BuildAdminHudStatsPayload());
			}
		}
		catch (Exception arg)
		{
			Log.Write($"onAdminLoad Exception: {arg}");
		}
	}

	public static void RefreshAdminReportPanel(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
				{
					onAdminLoad(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RefreshAdminReportPanel Exception: {arg}");
		}
	}

	public static void ClearAdminReportPanel(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			ClientEvents.reports_sync_json(player, "[]");
		}
	}

	public static void ReleaseOpenTicketsAssignedTo(int adminUuid)
	{
		if (adminUuid <= 0)
		{
			return;
		}
		try
		{
			List<ReportTicket> list = RunWithReportsLock(() =>
			{
				List<ReportTicket> list2 = (from t in Reports.Values
					where t != null && !t.Closed.HasValue && t.AdminUuid.HasValue && t.AdminUuid.Value == adminUuid
					orderby t.Opened, t.Id
					select t).ToList();
				foreach (ReportTicket item in list2)
				{
					item.AdminUuid = null;
				}
				return list2;
			});
			if (list.Count == 0)
			{
				return;
			}
			List<int> ids = list.Select((ReportTicket t) => t.Id).ToList();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => ids.Contains(r.Id)).Set((Expression<Func<Reports, int?>>)((Reports r) => r.AdminUuid), (int?)null).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReleaseOpenTicketsAssignedTo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 833) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			foreach (ReportTicket item2 in list)
			{
				BroadcastAdmins("updatereport_json", BuildAdminListSummary(item2));
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item2.OwnerUuid);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					SendPlayerThread(playerByUUID);
					SendPlayerReportList(playerByUUID);
				}
			}
			BroadcastAdminReportHudStats();
		}
		catch (Exception arg)
		{
			Log.Write($"ReleaseOpenTicketsAssignedTo Exception: {arg}");
		}
	}

	public static void OnAdminDisconnected(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null)
				{
					ReleaseOpenTicketsAssignedTo(characterData.UUID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnAdminDisconnected Exception: {arg}");
		}
	}

	[CustomEvent("requestPlayerReport")]
	public static void RequestPlayerReport(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			SendReportSettings(player);
			SendPlayerThread(player);
			SendPlayerReportList(player);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
			{
				onAdminLoad(player);
			}
		}
	}

	[CustomEvent("requestPlayerReportTicket")]
	public static void RequestPlayerReportTicket(ExtPlayer player, int id)
	{
		try
		{
			if (!player.IsCharacterData() || id <= 0)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int uuid = characterData.UUID;
				if (TryGetTicketLocked(id, out ReportTicket ticket) && ticket.OwnerUuid == uuid)
				{
					EmitJson(player, "playerreport_ticket_json", BuildClientDto(ticket));
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						Reports row = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.PlayerReports, (Reports r) => r.Id == id && r.Uuid == uuid);
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (!(player == null) && player.IsCharacterData())
								{
									if (row == null)
									{
										ClientEvents.playerreport_ticket_json(player, "null");
									}
									else
									{
										ReportTicket t = TicketFromDbRow(row);
										EmitJson(player, "playerreport_ticket_json", BuildClientDto(t));
									}
								}
							}
							catch (Exception arg3)
							{
								Log.Write($"RequestPlayerReportTicket SetMainTask Exception: {arg3}");
							}
						}, "RequestPlayerReportTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 919);
					}
					catch (Exception arg2)
					{
						Log.Write($"RequestPlayerReportTicket Exception: {arg2}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RequestPlayerReportTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 913) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RequestPlayerReportTicket outer Exception: {arg}");
		}
	}

	[CustomEvent("requestAdminReportTicket")]
	public static void RequestAdminReportTicket(ExtPlayer player, int id)
	{
		try
		{
			if (!player.IsCharacterData() || id <= 0)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ReportTicket ticket;
				if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
				{
					ClientEvents.adminreport_ticket_json(player, "null");
				}
				else if (!TryGetTicketLocked(id, out ticket) || !AdminCanViewTicket(ticket, characterData.UUID))
				{
					ClientEvents.adminreport_ticket_json(player, "null");
				}
				else
				{
					EmitJson(player, "adminreport_ticket_json", BuildClientDto(ticket));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RequestAdminReportTicket Exception: {arg}");
		}
	}

	[CustomEvent("funcreport")]
	public static void ReportFunc(ExtPlayer player, int id, string funcName)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || id <= 0)
			{
				return;
			}
			if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			funcName = (funcName ?? "").Trim();
			if (funcName.Length == 0 || funcName.Length > 32)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Неизвестное действие.", 3000);
				return;
			}
			string actionLabel = GetReportFuncActionLabel(funcName);
			if (actionLabel == null)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Неизвестное действие.", 3000);
				return;
			}
			ReportTicket ticket = null;
			string json = null;
			int? adminUuidCopy = null;
			int idCopy = id;
			if (!TryGetTicketLocked(id, out ReportTicket ticket2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				return;
			}
			if (ticket2.Closed.HasValue)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение закрыто.", 3000);
				return;
			}
			if (ticket2.OwnerUuid == characterData.UUID)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Действие недоступно для своего обращения.", 3000);
				return;
			}
			if (ticket2.AdminUuid.HasValue && ticket2.AdminUuid.Value != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это обращение ведёт другой администратор.", 3000);
				return;
			}
			if (!ticket2.AdminUuid.HasValue && CountOpenReportsForAdmin(characterData.UUID) >= 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас уже максимум активных обращений ({3}).", 5000);
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(ticket2.OwnerUuid);
			if (playerByUUID == null || !playerByUUID.IsCharacterData())
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Игрок не найден!", 3000);
			}
			else if (ticket2.Messages.Count >= 200)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
			}
			else
			{
				if (!MutateTicket(id, (ReportTicket t) =>
				{
					if (t.Closed.HasValue)
					{
						return false;
					}
					if (t.OwnerUuid == characterData.UUID)
					{
						return false;
					}
					if (t.AdminUuid.HasValue && t.AdminUuid.Value != characterData.UUID)
					{
						return false;
					}
					if (!t.AdminUuid.HasValue && CountOpenReportsForAdminUnlocked(characterData.UUID) >= 3)
					{
						return false;
					}
					if (t.Messages.Count >= 200)
					{
						return false;
					}
					if (!t.AdminUuid.HasValue)
					{
						t.AdminUuid = characterData.UUID;
					}
					ReportMsg item = CreateSystemMessage(BuildAdminActionSystemText(player, characterData.UUID, actionLabel));
					t.Messages.Add(item);
					ticket = t;
					json = SerializeMessages(t.Messages);
					adminUuidCopy = t.AdminUuid;
					return true;
				}) || ticket == null)
				{
					return;
				}
				Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).Set((Reports r) => r.AdminUuid, adminUuidCopy)
							.UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportFunc", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1062);
				BroadcastAdminsTicketUpdate(ticket);
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(ticket.OwnerUuid);
				if (playerByUUID2 != null)
				{
					SendPlayerThread(playerByUUID2);
					SendPlayerReportList(playerByUUID2);
				}
				NotifyReportOwnerAdminAction(playerByUUID, ticket.Id, player, actionLabel);
				switch (funcName)
				{
				case "tp":
					if (!AdminVanish.BlockIfVanish(player, "телепорт"))
					{
						Commands.CMD_teleport(player, playerByUUID.Value.ToString());
					}
					break;
				case "metp":
					Admin.teleportTargetToPlayer(player, playerByUUID);
					break;
				case "sp":
					AdminSP.Spectate(player, playerByUUID.Value);
					break;
				case "vanish":
					AdminVanish.EnterFollow(player, playerByUUID.Value);
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportFunc Exception: {arg}");
		}
	}

	[CustomEvent("releasereport")]
	public static void ReportRelease(ExtPlayer player, int id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || id <= 0)
			{
				return;
			}
			if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			string text = ReportReleaseByAdmin(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), id);
			if (text == null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Обращение возвращено в общую очередь.", 4000);
				return;
			}
			switch (text)
			{
			case "report_not_found":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				break;
			case "report_closed":
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение закрыто.", 3000);
				break;
			case "report_not_assigned":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Снять закрепление может только назначенный администратор.", 3000);
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportRelease Exception: {arg}");
		}
	}

	public static string? ReportSendByAdmin(int adminUuid, string adminName, int id, string answer)
	{
		try
		{
			if (id <= 0)
			{
				return "report_invalid";
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				return "report_not_found";
			}
			if (ticket.Closed.HasValue)
			{
				return "report_closed";
			}
			if (ticket.OwnerUuid == adminUuid)
			{
				return "report_own";
			}
			answer = (answer ?? "").Trim();
			if (answer.Length < 1 || answer.Length > 2000)
			{
				return "comment_invalid";
			}
			if (ticket.AdminUuid.HasValue && ticket.AdminUuid.Value != adminUuid)
			{
				return "report_other_admin";
			}
			if (!ticket.AdminUuid.HasValue && CountOpenReportsForAdmin(adminUuid) >= 3)
			{
				return "report_limit";
			}
			if (ticket.Messages.Count >= 200)
			{
				return "report_messages_limit";
			}
			bool flag = !ticket.AdminUuid.HasValue;
			ReportMsg msg = null;
			string json = null;
			int? adminUuidCopy = null;
			int idCopy = ticket.Id;
			ReportTicket sentTicket = ticket;
			if (!MutateTicket(id, (ReportTicket t) =>
			{
				if (t.Closed.HasValue)
				{
					return false;
				}
				if (t.OwnerUuid == adminUuid)
				{
					return false;
				}
				if (t.AdminUuid.HasValue && t.AdminUuid.Value != adminUuid)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue && CountOpenReportsForAdminUnlocked(adminUuid) >= 3)
				{
					return false;
				}
				if (t.Messages.Count >= 200)
				{
					return false;
				}
				msg = CreateTextMessage(adminUuid, "admin", answer, string.IsNullOrEmpty(adminName) ? NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(adminUuid) : adminName);
				if (!t.AdminUuid.HasValue)
				{
					t.AdminUuid = adminUuid;
				}
				t.Messages.Add(msg);
				sentTicket = t;
				json = SerializeMessages(t.Messages);
				adminUuidCopy = t.AdminUuid;
				return true;
			}))
			{
				return "report_mutate_failed";
			}
			if (flag)
			{
				GameLog.Admin(adminUuid, $"reportFirstReply(id:{sentTicket.Id})", sentTicket.OwnerUuid);
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).Set((Reports r) => r.AdminUuid, adminUuidCopy)
						.UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportSendByAdmin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1193) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(sentTicket.OwnerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Trigger.SendChatMessage(playerByUUID, $"{ChatColors.Report}Репорт #{sentTicket.Id} | Администратор {adminName} ({adminUuid}): {GetMessagePreview(msg)}");
				ClientEvents.StartDangerButtonSound_client(playerByUUID, "polic/icq");
			}
			BroadcastAdminsTicketUpdate(sentTicket);
			ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(sentTicket.OwnerUuid);
			if (playerByUUID2 != null)
			{
				SendPlayerThread(playerByUUID2);
				SendPlayerReportList(playerByUUID2);
			}
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"ReportSendByAdmin Exception: {arg}");
			return "exception";
		}
	}

	public static string? ReportClaimByAdmin(int adminUuid, string adminName, int id)
	{
		try
		{
			if (id <= 0)
			{
				return "report_invalid";
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				return "report_not_found";
			}
			if (ticket.Closed.HasValue)
			{
				return "report_closed";
			}
			if (ticket.OwnerUuid == adminUuid)
			{
				return "report_own";
			}
			if (ticket.AdminUuid.HasValue && ticket.AdminUuid.Value != adminUuid)
			{
				return "report_other_admin";
			}
			if (ticket.AdminUuid.HasValue && ticket.AdminUuid.Value == adminUuid)
			{
				return null;
			}
			if (CountOpenReportsForAdmin(adminUuid) >= 3)
			{
				return "report_limit";
			}
			ReportTicket claimed = ticket;
			int? adminUuidCopy = null;
			int idCopy = id;
			if (!MutateTicket(id, (ReportTicket t) =>
			{
				if (t.Closed.HasValue)
				{
					return false;
				}
				if (t.OwnerUuid == adminUuid)
				{
					return false;
				}
				if (t.AdminUuid.HasValue && t.AdminUuid.Value != adminUuid)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue && CountOpenReportsForAdminUnlocked(adminUuid) >= 3)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue)
				{
					t.AdminUuid = adminUuid;
				}
				claimed = t;
				adminUuidCopy = t.AdminUuid;
				return true;
			}))
			{
				return "report_mutate_failed";
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.AdminUuid, adminUuidCopy).UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportClaimByAdmin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1269) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			BroadcastAdminsTicketUpdate(claimed);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(claimed.OwnerUuid);
			if (playerByUUID != null)
			{
				SendPlayerThread(playerByUUID);
				SendPlayerReportList(playerByUUID);
			}
			GameLog.Admin(adminUuid, $"reportClaim(id:{claimed.Id})", claimed.OwnerUuid);
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"ReportClaimByAdmin Exception: {arg}");
			return "exception";
		}
	}

	public static string? ReportReleaseByAdmin(int adminUuid, string adminName, int id)
	{
		try
		{
			if (id <= 0)
			{
				return "report_invalid";
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				return "report_not_found";
			}
			if (ticket.Closed.HasValue)
			{
				return "report_closed";
			}
			if (!ticket.AdminUuid.HasValue || ticket.AdminUuid.Value != adminUuid)
			{
				return "report_not_assigned";
			}
			string json = null;
			int idCopy = id;
			ReportTicket releasedTicket = ticket;
			if (!MutateTicket(id, (ReportTicket t) =>
			{
				if (t.Closed.HasValue)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue || t.AdminUuid.Value != adminUuid)
				{
					return false;
				}
				if (t.Messages.Count < 200)
				{
					string actionLabel = "Помощь другого администратора";
					t.Messages.Add(CreateSystemMessage(BuildAdminActionSystemText(adminName, adminUuid, actionLabel)));
				}
				t.AdminUuid = null;
				releasedTicket = t;
				json = SerializeMessages(t.Messages);
				return true;
			}))
			{
				return "report_mutate_failed";
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).Set((Expression<Func<Reports, int?>>)((Reports r) => r.AdminUuid), (int?)null)
						.UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportReleaseByAdmin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1334) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			BroadcastAdminsTicketUpdate(releasedTicket);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(releasedTicket.OwnerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				SendPlayerThread(playerByUUID);
				SendPlayerReportList(playerByUUID);
				string arg = BuildAdminActionSystemText(adminName, adminUuid, "Помощь другого администратора");
				Trigger.SendChatMessage(playerByUUID, $"{ChatColors.Report}Репорт #{releasedTicket.Id} | {arg}");
				ClientEvents.StartDangerButtonSound_client(playerByUUID, "polic/icq");
			}
			return null;
		}
		catch (Exception arg2)
		{
			Log.Write($"ReportReleaseByAdmin Exception: {arg2}");
			return "exception";
		}
	}

	public static string? ReportCloseByAdmin(int adminUuid, string adminName, int id)
	{
		try
		{
			if (id <= 0)
			{
				return "report_invalid";
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				return "report_not_found";
			}
			if (ticket.Closed.HasValue)
			{
				return "report_closed";
			}
			if (ticket.OwnerUuid == adminUuid)
			{
				return "report_own";
			}
			if (ticket.AdminUuid.HasValue && ticket.AdminUuid.Value != adminUuid)
			{
				return "report_other_admin";
			}
			if (!ticket.AdminUuid.HasValue && CountOpenReportsForAdmin(adminUuid) >= 3)
			{
				return "report_limit";
			}
			DateTime now = DateTime.Now;
			int idCopy = id;
			string jsonClose = null;
			int? adminUuidClose = null;
			ReportTicket closedTicket = ticket;
			int ownerUuidCopy = ticket.OwnerUuid;
			if (!MutateTicket(id, (ReportTicket t) =>
			{
				if (t.Closed.HasValue)
				{
					return false;
				}
				if (t.AdminUuid.HasValue && t.AdminUuid.Value != adminUuid)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue)
				{
					if (CountOpenReportsForAdminUnlocked(adminUuid) >= 3)
					{
						return false;
					}
					t.AdminUuid = adminUuid;
				}
				if (t.Messages.Count < 200)
				{
					t.Messages.Add(CreateSystemMessage(BuildAdminActionSystemText(adminName, adminUuid, "Закрыть обращение")));
				}
				jsonClose = SerializeMessages(t.Messages);
				adminUuidClose = t.AdminUuid;
				t.Closed = now;
				closedTicket = t;
				ownerUuidCopy = t.OwnerUuid;
				return true;
			}))
			{
				return "report_mutate_failed";
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, jsonClose).Set((Reports r) => r.AdminUuid, adminUuidClose)
						.Set((Reports r) => r.Closed, now)
						.UpdateAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportCloseByAdmin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1413) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
			{
				try
				{
					CharacterData characterData = item.GetCharacterData();
					if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
					{
						ClientEvents.delreport(item, id);
					}
				}
				catch
				{
				}
			}
			RemoveTicketLocked(id);
			BroadcastAdminReportHudStats();
			GameLog.Admin(adminUuid, $"reportClose(id:{id})", ownerUuidCopy);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuidCopy);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, "Ваше обращение к администрации закрыто.", 5000);
				SendPlayerThread(playerByUUID);
				SendPlayerReportList(playerByUUID);
			}
			return null;
		}
		catch (Exception arg)
		{
			Log.Write($"ReportCloseByAdmin Exception: {arg}");
			return "exception";
		}
	}

	[CustomEvent("sendreport")]
	public static void ReportSend(ExtPlayer player, int id, string answer)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			string text = ReportSendByAdmin(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), id, answer);
			if (text == null || text == null)
			{
				return;
			}
			switch (text.Length)
			{
			case 16:
				if (text == "report_not_found")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				}
				break;
			case 13:
				if (text == "report_closed")
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение закрыто.", 3000);
				}
				break;
			case 10:
				if (text == "report_own")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "По своему обращению нельзя отвечать как администратор.", 3000);
				}
				break;
			case 15:
				if (text == "comment_invalid")
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Длина ответа от 1 до 2000 символов.", 3000);
				}
				break;
			case 18:
				if (text == "report_other_admin")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это обращение ведёт другой администратор.", 3000);
				}
				break;
			case 12:
				if (text == "report_limit")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас уже максимум активных обращений ({3}).", 5000);
				}
				break;
			case 21:
				if (text == "report_messages_limit")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
				}
				break;
			case 11:
			case 14:
			case 17:
			case 19:
			case 20:
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportSend Exception: {arg}");
		}
	}

	[CustomEvent("sendreport_image")]
	public static void ReportSendImage(ExtPlayer player, int id, string imageUrl)
	{
		if (!InboundArgs.sendreport_imageArgs.TryParse(new object[2] { id, imageUrl }, out var dto, out var _))
		{
			return;
		}
		id = dto.A0;
		imageUrl = dto.A1;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || id <= 0)
			{
				return;
			}
			if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				return;
			}
			if (ticket.Closed.HasValue)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение закрыто.", 3000);
				return;
			}
			if (ticket.OwnerUuid == characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "По своему обращению нельзя отвечать как администратор.", 3000);
				return;
			}
			imageUrl = (imageUrl ?? "").Trim();
			if (!IsValidImageUrl(imageUrl))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на изображение.", 4000);
				return;
			}
			if (ticket.AdminUuid.HasValue && ticket.AdminUuid.Value != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это обращение ведёт другой администратор.", 3000);
				return;
			}
			if (!ticket.AdminUuid.HasValue && CountOpenReportsForAdmin(characterData.UUID) >= 3)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас уже максимум активных обращений ({3}).", 5000);
				return;
			}
			if (ticket.Messages.Count >= 200)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
				return;
			}
			bool flag = !ticket.AdminUuid.HasValue;
			ReportMsg msg = null;
			string json = null;
			int? adminUuidCopy = null;
			int idCopy = ticket.Id;
			ReportTicket sentTicket = ticket;
			if (MutateTicket(id, (ReportTicket t) =>
			{
				if (t.Closed.HasValue)
				{
					return false;
				}
				if (t.OwnerUuid == characterData.UUID)
				{
					return false;
				}
				if (t.AdminUuid.HasValue && t.AdminUuid.Value != characterData.UUID)
				{
					return false;
				}
				if (!t.AdminUuid.HasValue && CountOpenReportsForAdminUnlocked(characterData.UUID) >= 3)
				{
					return false;
				}
				if (t.Messages.Count >= 200)
				{
					return false;
				}
				msg = CreateImageMessage(characterData.UUID, "admin", imageUrl, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player));
				if (!t.AdminUuid.HasValue)
				{
					t.AdminUuid = characterData.UUID;
				}
				t.Messages.Add(msg);
				sentTicket = t;
				json = SerializeMessages(t.Messages);
				adminUuidCopy = t.AdminUuid;
				return true;
			}))
			{
				if (flag)
				{
					GameLog.Admin(characterData.UUID, $"reportFirstReply(id:{sentTicket.Id})", sentTicket.OwnerUuid);
				}
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Messanges, json).Set((Reports r) => r.AdminUuid, adminUuidCopy)
							.UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ReportSendImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1588) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Report admit rejected");
				}
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(sentTicket.OwnerUuid);
				if (playerByUUID != null && playerByUUID.IsCharacterData())
				{
					Trigger.SendChatMessage(playerByUUID, $"{ChatColors.Report}Репорт #{sentTicket.Id} | Администратор {player.Name} ({GetPlayerStaticId(player)}): {GetMessagePreview(msg)}");
					ClientEvents.StartDangerButtonSound_client(playerByUUID, "polic/icq");
				}
				BroadcastAdminsTicketUpdate(sentTicket);
				ExtPlayer playerByUUID2 = Main.GetPlayerByUUID(sentTicket.OwnerUuid);
				if (playerByUUID2 != null)
				{
					SendPlayerThread(playerByUUID2);
					SendPlayerReportList(playerByUUID2);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportSendImage Exception: {arg}");
		}
	}

	[CustomEvent("closereport")]
	public static void ReportClose(ExtPlayer player, int id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || id <= 0)
			{
				return;
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				return;
			}
			if (ticket.Closed.HasValue)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение уже закрыто.", 3000);
				return;
			}
			int uUID = characterData.UUID;
			if (ticket.OwnerUuid != uUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
			}
			else
			{
				CloseReportAsOwner(player, id, ticket.OwnerUuid);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportClose Exception: {arg}");
		}
	}

	[CustomEvent("admin.closereport")]
	public static void ReportCloseAdmin(ExtPlayer player, int id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || id <= 0)
			{
				return;
			}
			if (characterData.AdminLVL < Main.ServerSettings.MinAdminLvlReport)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав.", 3000);
				return;
			}
			if (!TryGetTicketLocked(id, out ReportTicket ticket))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				return;
			}
			if (ticket.Closed.HasValue)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение уже закрыто.", 3000);
				return;
			}
			string text = ReportCloseByAdmin(characterData.UUID, NeptuneEvo.AdminDuty.Repository.GetAdminDisplayName(player), id);
			if (text == null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Обращение закрыто.", 4000);
				return;
			}
			switch (text)
			{
			case "report_other_admin":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Закрыть может только назначенный администратор.", 3000);
				break;
			case "report_limit":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас уже максимум активных обращений ({3}).", 5000);
				break;
			case "report_closed":
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Обращение уже закрыто.", 3000);
				break;
			case "report_not_found":
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обращение не найдено.", 3000);
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ReportCloseAdmin Exception: {arg}");
		}
	}

	private static void CloseReportAsOwner(ExtPlayer player, int id, int ownerUuid)
	{
		DateTime now = DateTime.Now;
		int idCopy = id;
		if (!MutateTicket(id, (ReportTicket t) =>
		{
			if (t.Closed.HasValue)
			{
				return false;
			}
			t.Closed = now;
			ownerUuid = t.OwnerUuid;
			return true;
		}))
		{
			return;
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.PlayerReports.Where((Reports r) => r.Id == idCopy).Set((Reports r) => r.Closed, now).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CloseReportAsOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1723) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Report admit rejected");
		}
		foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
		{
			try
			{
				CharacterData characterData = item.GetCharacterData();
				if (characterData != null && characterData.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
				{
					ClientEvents.delreport(item, id);
				}
			}
			catch
			{
			}
		}
		RemoveTicketLocked(id);
		BroadcastAdminReportHudStats();
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			SendPlayerThread(playerByUUID);
			SendPlayerReportList(playerByUUID);
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Обращение закрыто.", 4000);
	}

	public static void AppendPlayerMessage(ExtPlayer player, string text)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVL > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportForAdmins), 3000);
				return;
			}
			if (characterData.Unmute >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportMute), 3000);
				return;
			}
			text = (text ?? "").Trim();
			if (text.Length < 1 || text.Length > 2000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MsgLonger5Shorter2000), 3000);
				return;
			}
			int uuid = characterData.UUID;
			ReportTicket reportTicket = FindOpenTicketByOwner(uuid);
			if (reportTicket != null)
			{
				AppendPlayerMessageToTicket(player, reportTicket, text, uuid);
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextReport)
			{
				long num = sessionData.TimingsData.NextReport.Ticks - DateTime.Now.Ticks;
				if (num >= 1)
				{
					DateTime dateTime = new DateTime(num);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextReportCooldown, dateTime.Minute, dateTime.Second), 3000);
					return;
				}
			}
			ReportTicket reportTicket2 = FindOpenTicketByOwner(uuid);
			if (reportTicket2 != null)
			{
				AppendPlayerMessageToTicket(player, reportTicket2, text, uuid);
				return;
			}
			ReportMsg firstMsg = CreateTextMessage(uuid, "player", text);
			string payloadJson = SerializeMessages(new List<ReportMsg> { firstMsg });
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					int newId = await db.InsertWithInt32IdentityAsync(new Reports
					{
						Uuid = uuid,
						Messanges = payloadJson,
						AdminUuid = null,
						Opened = DateTime.Now,
						Closed = null
					});
					Trigger.SetMainTask(() =>
					{
						try
						{
							ReportCreateOutcome outcome = default;
							RunWithReportsLock(() =>
							{
								ReportTicket reportTicket3 = FindOpenTicketByOwnerUnlocked(uuid);
								if (reportTicket3 != null && reportTicket3.Id != newId)
								{
									outcome.DeleteDbId = newId;
									if (reportTicket3.Messages.Count < 200)
									{
										reportTicket3.Messages.Add(firstMsg);
										outcome.MergeJson = SerializeMessages(reportTicket3.Messages);
										outcome.MergeId = reportTicket3.Id;
										outcome.Ticket = reportTicket3;
										outcome.Action = ReportCreateAction.Merged;
									}
									else
									{
										outcome.Action = ReportCreateAction.LimitError;
									}
								}
								else
								{
									ReportTicket reportTicket4 = new ReportTicket
									{
										Id = newId,
										OwnerUuid = uuid,
										Messages = new List<ReportMsg> { firstMsg },
										AdminUuid = null,
										Opened = DateTime.Now,
										Closed = null
									};
									Reports[newId] = reportTicket4;
									if (NeptuneEvo.Premium.Repository.GetTier(player) != PremiumTier.Platinum)
									{
										sessionData.TimingsData.NextReport = DateTime.Now.AddMinutes(1.0);
									}
									outcome.Ticket = reportTicket4;
									outcome.Action = ReportCreateAction.Created;
									outcome.AlertQueueBusy = GetOpenReportQueueCountUnlocked() >= 7;
								}
							});
							if (outcome.NeedsDbDelete)
							{
								int deleteId = outcome.DeleteDbId;
								if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
								{
									_ = 1;
									try
									{
										await using ServerBD db2 = ServerDb.OpenMain();
										await db2.PlayerReports.Where((Reports r) => r.Id == deleteId).DeleteAsync();
									}
									catch (Exception e3)
									{
										NeptuneEvo.Debugs.Repository.Exception(e3);
									}
								}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1867) != TaskQueueAdmitResult.Accepted)
								{
									Log.Write("Report admit rejected");
								}
							}
							if (outcome.Action == ReportCreateAction.Merged)
							{
								ReportTicket ticket = outcome.Ticket;
								if (ticket != null)
								{
									int mergeId = outcome.MergeId;
									string mergeJson = outcome.MergeJson;
									if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
									{
										_ = 1;
										try
										{
											await using ServerBD db2 = ServerDb.OpenMain();
											await db2.PlayerReports.Where((Reports r) => r.Id == mergeId).Set((Reports r) => r.Messanges, mergeJson).UpdateAsync();
										}
										catch (Exception e3)
										{
											NeptuneEvo.Debugs.Repository.Exception(e3);
										}
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1890) != TaskQueueAdmitResult.Accepted)
									{
										Log.Write("Report admit rejected");
									}
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Сообщение добавлено в обращение.", 4000);
									BroadcastAdminsTicketUpdate(ticket);
									SendPlayerThread(player);
									SendPlayerReportList(player);
								}
							}
							else if (outcome.Action == ReportCreateAction.LimitError)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
							}
							else if (outcome.Action == ReportCreateAction.Created)
							{
								ReportTicket ticket2 = outcome.Ticket;
								if (ticket2 != null)
								{
									NotifyReportCreatedForPlayer(player, firstMsg);
									BroadcastAdmins("addreport_json", BuildAdminListSummary(ticket2));
									BroadcastAdminReportHudStats();
									SendPlayerThread(player);
									SendPlayerReportList(player);
									if (outcome.AlertQueueBusy)
									{
										foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
										{
											CharacterData characterData2 = item.GetCharacterData();
											if (characterData2 != null && characterData2.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
											{
												ClientEvents.StartDangerButtonSound_client(item, "polic/icq");
											}
										}
										return;
									}
								}
							}
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
							NotifyReportCreateFailedSafe(player);
						}
					}, "AppendPlayerMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1824);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					NotifyReportCreateFailedSafe(player);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 1811) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AppendPlayerMessage Exception: {arg}");
		}
	}

	public static void AddReport(ExtPlayer player, string question)
	{
		AppendPlayerMessage(player, question);
	}

	public static void AppendPlayerImage(ExtPlayer player, string imageUrl)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVL > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportForAdmins), 3000);
				return;
			}
			if (characterData.Unmute >= 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoReportMute), 3000);
				return;
			}
			imageUrl = (imageUrl ?? "").Trim();
			if (!IsValidImageUrl(imageUrl))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на изображение.", 4000);
				return;
			}
			int uuid = characterData.UUID;
			ReportTicket reportTicket = FindOpenTicketByOwner(uuid);
			if (reportTicket != null)
			{
				AppendPlayerImageToTicket(player, reportTicket, imageUrl, uuid);
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextReport)
			{
				long num = sessionData.TimingsData.NextReport.Ticks - DateTime.Now.Ticks;
				if (num >= 1)
				{
					DateTime dateTime = new DateTime(num);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NextReportCooldown, dateTime.Minute, dateTime.Second), 3000);
					return;
				}
			}
			ReportTicket reportTicket2 = FindOpenTicketByOwner(uuid);
			if (reportTicket2 != null)
			{
				AppendPlayerImageToTicket(player, reportTicket2, imageUrl, uuid);
				return;
			}
			ReportMsg firstMsg = CreateImageMessage(uuid, "player", imageUrl);
			string payloadJson = SerializeMessages(new List<ReportMsg> { firstMsg });
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					int newId = await db.InsertWithInt32IdentityAsync(new Reports
					{
						Uuid = uuid,
						Messanges = payloadJson,
						AdminUuid = null,
						Opened = DateTime.Now,
						Closed = null
					});
					Trigger.SetMainTask(() =>
					{
						try
						{
							ReportCreateOutcome outcome = default;
							RunWithReportsLock(() =>
							{
								ReportTicket reportTicket3 = FindOpenTicketByOwnerUnlocked(uuid);
								if (reportTicket3 != null && reportTicket3.Id != newId)
								{
									outcome.DeleteDbId = newId;
									if (reportTicket3.Messages.Count < 200)
									{
										reportTicket3.Messages.Add(firstMsg);
										outcome.MergeJson = SerializeMessages(reportTicket3.Messages);
										outcome.MergeId = reportTicket3.Id;
										outcome.Ticket = reportTicket3;
										outcome.Action = ReportCreateAction.Merged;
									}
									else
									{
										outcome.Action = ReportCreateAction.LimitError;
									}
								}
								else
								{
									ReportTicket reportTicket4 = new ReportTicket
									{
										Id = newId,
										OwnerUuid = uuid,
										Messages = new List<ReportMsg> { firstMsg },
										AdminUuid = null,
										Opened = DateTime.Now,
										Closed = null
									};
									Reports[newId] = reportTicket4;
									if (NeptuneEvo.Premium.Repository.GetTier(player) != PremiumTier.Platinum)
									{
										sessionData.TimingsData.NextReport = DateTime.Now.AddMinutes(1.0);
									}
									outcome.Ticket = reportTicket4;
									outcome.Action = ReportCreateAction.Created;
									outcome.AlertQueueBusy = GetOpenReportQueueCountUnlocked() >= 7;
								}
							});
							if (outcome.NeedsDbDelete)
							{
								int deleteId = outcome.DeleteDbId;
								if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
								{
									_ = 1;
									try
									{
										await using ServerBD db2 = ServerDb.OpenMain();
										await db2.PlayerReports.Where((Reports r) => r.Id == deleteId).DeleteAsync();
									}
									catch (Exception e3)
									{
										NeptuneEvo.Debugs.Repository.Exception(e3);
									}
								}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 2070) != TaskQueueAdmitResult.Accepted)
								{
									Log.Write("Report admit rejected");
								}
							}
							if (outcome.Action == ReportCreateAction.Merged)
							{
								ReportTicket ticket = outcome.Ticket;
								if (ticket != null)
								{
									int mergeId = outcome.MergeId;
									string mergeJson = outcome.MergeJson;
									if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
									{
										_ = 1;
										try
										{
											await using ServerBD db2 = ServerDb.OpenMain();
											await db2.PlayerReports.Where((Reports r) => r.Id == mergeId).Set((Reports r) => r.Messanges, mergeJson).UpdateAsync();
										}
										catch (Exception e3)
										{
											NeptuneEvo.Debugs.Repository.Exception(e3);
										}
									}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 2093) != TaskQueueAdmitResult.Accepted)
									{
										Log.Write("Report admit rejected");
									}
									Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Изображение добавлено в обращение.", 4000);
									BroadcastAdminsTicketUpdate(ticket);
									SendPlayerThread(player);
									SendPlayerReportList(player);
								}
							}
							else if (outcome.Action == ReportCreateAction.LimitError)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Достигнут лимит сообщений в обращении.", 5000);
							}
							else if (outcome.Action == ReportCreateAction.Created)
							{
								ReportTicket ticket2 = outcome.Ticket;
								if (ticket2 != null)
								{
									NotifyReportCreatedForPlayer(player, firstMsg);
									BroadcastAdmins("addreport_json", BuildAdminListSummary(ticket2));
									BroadcastAdminReportHudStats();
									SendPlayerThread(player);
									SendPlayerReportList(player);
									if (outcome.AlertQueueBusy)
									{
										foreach (ExtPlayer item in Main.GetAllAdminsOnlineSnapshot())
										{
											CharacterData characterData2 = item.GetCharacterData();
											if (characterData2 != null && characterData2.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
											{
												ClientEvents.StartDangerButtonSound_client(item, "polic/icq");
											}
										}
										return;
									}
								}
							}
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
							NotifyReportCreateFailedSafe(player);
						}
					}, "AppendPlayerImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 2027);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					NotifyReportCreateFailedSafe(player);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "AppendPlayerImage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 2014) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"AppendPlayerImage Exception: {arg}");
		}
	}

	public static void CloseAllOpenReports(ExtPlayer admin)
	{
		try
		{
			if (!admin.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = admin.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int adminUuid = characterData.UUID;
			DateTime now = DateTime.Now;
			List<(int Id, string Json, int? AdminUuid)> dbUpdates = new List<(int, string, int?)>();
			List<int> closedIds = new List<int>();
			HashSet<int> ownerUuids = new HashSet<int>();
			RunWithReportsLock(() =>
			{
				List<ReportTicket> list = (from t in Reports.Values
					where t != null && !t.Closed.HasValue
					orderby t.Opened, t.Id
					select t).ToList();
				if (list.Count == 0)
				{
					return;
				}
				foreach (ReportTicket item in list)
				{
					item.AdminUuid = adminUuid;
					if (item.Messages.Count < 200)
					{
						item.Messages.Add(CreateSystemMessage("Пожалуйста, продублируйте ваш репорт, если проблема еще актуальна"));
					}
					item.Closed = now;
					closedIds.Add(item.Id);
					ownerUuids.Add(item.OwnerUuid);
					dbUpdates.Add((item.Id, SerializeMessages(item.Messages), adminUuid));
				}
				foreach (int item2 in closedIds)
				{
					Reports.Remove(item2);
				}
			});
			if (closedIds.Count == 0)
			{
				Notify.Send(admin, NotifyType.Warning, NotifyPosition.BottomCenter, "Нет открытых обращений.", 4000);
				return;
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					foreach (var row in dbUpdates)
					{
						await db.PlayerReports.Where((Reports r) => r.Id == row.Id).Set((Reports r) => r.Messanges, row.Json).Set((Reports r) => r.AdminUuid, row.AdminUuid)
							.Set((Reports r) => r.Closed, now)
							.UpdateAsync();
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CloseAllOpenReports", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Report.cs", 2205) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Report admit rejected");
			}
			foreach (int item3 in closedIds)
			{
				foreach (ExtPlayer item4 in Main.GetAllAdminsOnlineSnapshot())
				{
					try
					{
						CharacterData characterData2 = item4.GetCharacterData();
						if (characterData2 != null && characterData2.AdminLVL >= Main.ServerSettings.MinAdminLvlReport)
						{
							ClientEvents.delreport(item4, item3);
						}
					}
					catch
					{
					}
				}
			}
			foreach (int item5 in ownerUuids)
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(item5);
				if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
				{
					if (playerByUUID != admin)
					{
						Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, "Ваше обращение к администрации закрыто.", 5000);
					}
					SendPlayerThread(playerByUUID);
					SendPlayerReportList(playerByUUID);
				}
			}
			BroadcastAdminReportHudStats();
			GameLog.Admin(characterData.UUID, $"clearreports(count:{closedIds.Count})");
			Notify.Send(admin, NotifyType.Success, NotifyPosition.BottomCenter, $"Закрыто обращений: {closedIds.Count}.", 5000);
		}
		catch (Exception arg)
		{
			Log.Write($"CloseAllOpenReports Exception: {arg}");
		}
	}
}
