using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Postavka;
using NeptuneEvo.Organizations;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public class Repository : Script
{
	private sealed class SupplyListQuery
	{
		public string Search { get; set; } = "";

		public string Field { get; set; } = "";

		public string Tab { get; set; } = "myRequests";

		public string Sort { get; set; } = "date";

		public bool Descending { get; set; } = true;

		public int Page { get; set; } = 1;
	}

	private static readonly nLog Log = new nLog("Fractions.SupplyRequests");

	private static readonly ConcurrentDictionary<int, string?> ScheduledTimers = new ConcurrentDictionary<int, string>();

	private static readonly ConcurrentDictionary<int, int> Destinations = new ConcurrentDictionary<int, int>();

	private const int HistoryDays = 14;

	private static readonly object PostavkaLock = new object();

	public static DateTime LastPostavkaAt { get; private set; } = DateTime.MinValue;

	public static int ActiveRequestId { get; private set; }

	public static SupplyDeliveryPhase Phase { get; private set; } = SupplyDeliveryPhase.Idle;

	public static int Destination(int requestId)
	{
		if (!Destinations.TryGetValue(requestId, out var value))
		{
			return 14;
		}
		return value;
	}

	public static void RememberDestination(int requestId, int fraction)
	{
		Destinations[requestId] = fraction;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.SupplyRequests.Repository.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	public static void BootBlocking()
	{
		try
		{
			FamilyMaterialVehicles.BootBlocking();
			RestoreCooldownBlocking();
			RestoreScheduledBlocking();
		}
		catch (Exception arg)
		{
			Log.Write($"BootBlocking Exception: {arg}");
		}
	}

	public static bool IsDeliveryInProgress()
	{
		lock (PostavkaLock)
		{
			return Phase != SupplyDeliveryPhase.Idle || ActiveRequestId != 0 || ContainerSpawn.GlobalVariables.isPostavkaStarted || NeptuneEvo.Fractions.SupplyCombat.Repository.HasActiveVehicles();
		}
	}

	public static SupplyDeliveryPhase GetRuntimePhase()
	{
		lock (PostavkaLock)
		{
			if (Phase != SupplyDeliveryPhase.Idle)
			{
				return Phase;
			}
			if (ContainerSpawn.GlobalVariables.isPostavkaStarted)
			{
				return SupplyDeliveryPhase.Pier;
			}
			if (ActiveRequestId != 0)
			{
				return SupplyDeliveryPhase.Transport;
			}
			return SupplyDeliveryPhase.Idle;
		}
	}

	public static bool TryCanSpawnApprovedDelivery(out string? blockReason)
	{
		lock (PostavkaLock)
		{
			return !IsLiveDeliveryBlocking(out blockReason);
		}
	}

	private static bool TryParseSupplySlot(string? raw, DateTime now, out DateTime scheduledAt)
	{
		scheduledAt = default;
		bool flag = DateTime.TryParseExact(raw, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result);
		if (!flag && !DateTime.TryParseExact(raw, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
		{
			return false;
		}
		if (result.TimeOfDay < TimeSpan.FromHours(15.0) || result.TimeOfDay > TimeSpan.FromHours(22.0) || result.Minute % 30 != 0)
		{
			return false;
		}
		scheduledAt = (flag ? now.Date : result.Date).Add(result.TimeOfDay);
		if (scheduledAt >= now.Date.AddHours(now.Hour).AddMinutes(now.Minute))
		{
			return scheduledAt < now.Date.AddDays(5.0);
		}
		return false;
	}

	private static bool IsLiveDeliveryBlocking(out string? blockReason)
	{
		if (ContainerSpawn.GlobalVariables.isPostavkaStarted)
		{
			blockReason = "Поставка материалов уже активна на точке погрузки";
			return true;
		}
		blockReason = null;
		return false;
	}

	public static bool IsGovFraction(int fractionId)
	{
		if (Manager.FractionTypes.TryGetValue(fractionId, out var value))
		{
			return value == FractionsType.Gov;
		}
		return false;
	}

	public static bool CanApprove(FractionData fractionData, int memberRank)
	{
		if (fractionData == null)
		{
			return false;
		}
		int id = fractionData.Id;
		if (id == 14 || id == 6)
		{
			return fractionData.IsLeader(memberRank);
		}
		return false;
	}

	public static bool IsWithinSupplyWindow(DateTime time)
	{
		if (Main.ServerNumber == 0)
		{
			return true;
		}
		if (time.TimeOfDay >= TimeSpan.FromHours(15.0))
		{
			return time.TimeOfDay < TimeSpan.FromHours(22.0).Add(TimeSpan.FromMinutes(1.0));
		}
		return false;
	}

	private static bool IsValidAmount(int amount)
	{
		return MaterialSupplyRules.IsValidAmount(amount);
	}

	public static string GetFractionDisplayNameForNotify(int fractionId)
	{
		return GetFractionDisplayName(fractionId);
	}

	private static string GetFractionDisplayName(int fractionId)
	{
		FractionData fractionData = Manager.GetFractionData(fractionId);
		if (fractionData != null && !string.IsNullOrWhiteSpace(fractionData.Name))
		{
			return fractionData.Name;
		}
		if (!Manager.FractionNames.TryGetValue(fractionId, out string value))
		{
			return $"Фракция #{fractionId}";
		}
		return value;
	}

	private static string FormatStatus(string? status)
	{
		return status switch
		{
			"pending" => "На утверждении", 
			"scheduled" => "Запланировано", 
			"rejected" => "Отклонено", 
			"completed" => "Завершено", 
			"cancelled" => "Отменено", 
			_ => status ?? "—", 
		};
	}

	private static string FormatRowStatus(SupplyRequestEntry entry)
	{
		if (entry.Id == ActiveRequestId && entry.Status == "scheduled")
		{
			lock (PostavkaLock)
			{
				if (ContainerSpawn.GlobalVariables.isPostavkaStarted)
				{
					return (entry.MaterialType == "weapon") ? "На авианосце" : "На погрузке";
				}
				if (Phase == SupplyDeliveryPhase.Transport || NeptuneEvo.Fractions.SupplyCombat.Repository.HasActiveVehicles())
				{
					return "В доставке";
				}
			}
		}
		if (entry.Status == "cancelled" && entry.IssuedBoxes > 0)
		{
			if (entry.DeliveredAmount <= 0)
			{
				return "Груз утрачен / перехвачен";
			}
			return "Доставлено частично";
		}
		if (entry.Status == "scheduled")
		{
			if (entry.IssuedBoxes <= 0)
			{
				if (!entry.SourceCalledAt.HasValue)
				{
					return "Ожидает вызова SANG";
				}
				return "Ожидает поставки";
			}
			return "В доставке";
		}
		return FormatStatus(entry.Status);
	}

	public static void LoadAsync(ExtPlayer player, FractionData fractionData, string? query = null)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null || fractionData == null)
		{
			ClientEvents.client_frac_main_deliveriesInit(player, JsonConvert.SerializeObject(new
			{
				query = (query ?? "").Trim(),
				loadError = true
			}));
			return;
		}
		int fractionId = fractionData.Id;
		bool canCreate = IsGovFraction(fractionId) && player.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI, notify: false);
		bool canApprove = CanApprove(fractionData, fractionMemberData.Rank);
		bool canDispatch = fractionId == 14 && player.IsFractionAccess(RankToAccess.SupplyParticipant, notify: false) && player.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI, notify: false);
		SessionData sourceSession = player.GetSessionData();
		int playerId = player.Value;
		int uuid = player.GetUUID();
		int generation = sourceSession?.SessionGeneration ?? 0;
		string normalizedQuery = (query ?? "").Trim();
		if (normalizedQuery.Length > 2048)
		{
			normalizedQuery = normalizedQuery.Substring(0, 2048);
		}
		long money = fractionData.Money;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				string json = JsonConvert.SerializeObject(await BuildEnvelopeAsync(fractionId, canCreate, canApprove, canDispatch, normalizedQuery, money));
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == sourceSession && player2.GetFractionId() == fractionId)
					{
						ClientEvents.client_frac_main_deliveriesInit(player2, json);
					}
				}, ct, "LoadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 251).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				RunOnMainThread(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == sourceSession && player2.GetFractionId() == fractionId)
					{
						ClientEvents.client_frac_main_deliveriesInit(player2, JsonConvert.SerializeObject(new
						{
							query = normalizedQuery,
							loadError = true
						}));
					}
				});
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 245) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
			ClientEvents.client_frac_main_deliveriesInit(player, JsonConvert.SerializeObject(new
			{
				query = normalizedQuery,
				loadError = true
			}));
		}
	}

	private static async Task<object> BuildEnvelopeAsync(int fractionId, bool canCreate, bool canApprove, bool canDispatch, string? query = null, long money = 0L)
	{
		string text = (query ?? "").Trim();
		SupplyListQuery listQuery = null;
		if (text.StartsWith("{", StringComparison.Ordinal) && text.Length <= 2048)
		{
			try
			{
				listQuery = JsonConvert.DeserializeObject<SupplyListQuery>(text);
			}
			catch (JsonException)
			{
			}
		}
		string q = (listQuery?.Search ?? text).Trim().ToLowerInvariant();
		if (q.Length > 256)
		{
			q = q.Substring(0, 256);
		}
		List<SupplyRequestEntry> allRows = await LoadAllRecentAsync(string.IsNullOrEmpty(q) ? 14 : Math.Max(14, 90));
		List<(SupplyRequestEntry, string)> list = new List<(SupplyRequestEntry, string)>();
		int num = Enumerable.Count(allRows, (SupplyRequestEntry r) => r.Status == "pending");
		foreach (SupplyRequestEntry item in allRows.Where((SupplyRequestEntry r) => r.RequesterFractionId == fractionId || (fractionId == 14 && r.Status == "scheduled")))
		{
			string status = item.Status;
			if ((status == "pending" || status == "scheduled") ? true : false)
			{
				list.Add((item, "myRequests"));
			}
		}
		if (canApprove)
		{
			foreach (SupplyRequestEntry item2 in allRows.Where((SupplyRequestEntry r) => r.Status == "pending"))
			{
				list.Add((item2, "pending"));
			}
		}
		foreach (SupplyRequestEntry item3 in allRows.Where((SupplyRequestEntry r) =>
		{
			bool flag = r.RequesterFractionId == fractionId || (canApprove && r.ApprovedByFractionId == fractionId);
			if (flag)
			{
				bool flag2;
				switch (r.Status)
				{
				case "rejected":
				case "completed":
				case "cancelled":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		}))
		{
			list.Add((item3, "history"));
		}
		List<(SupplyRequestEntry, string)> list2 = list.Where(((SupplyRequestEntry Entry, string Tab) item) => (listQuery == null || item.Tab == listQuery.Tab) && RowMatchesQuery(item.Entry, q, listQuery?.Field ?? "")).ToList();
		int count = list2.Count;
		int num2 = Math.Max(1, (count + 50 - 1) / 50);
		int num3 = Math.Max(1, Math.Min(num2, listQuery?.Page ?? 1));
		SupplyListQuery supplyListQuery = listQuery;
		IEnumerable<(SupplyRequestEntry, string)> source = ((supplyListQuery != null && !supplyListQuery.Descending) ? list2.OrderBy(((SupplyRequestEntry Entry, string Tab) item) => SortValue(item.Entry)).ThenBy(((SupplyRequestEntry Entry, string Tab) item) => item.Entry.Id) : list2.OrderByDescending(((SupplyRequestEntry Entry, string Tab) item) => SortValue(item.Entry)).ThenByDescending(((SupplyRequestEntry Entry, string Tab) item) => item.Entry.Id));
		if (listQuery != null)
		{
			source = source.Skip((num3 - 1) * 50).Take(50);
		}
		object[] rows = source.Select(((SupplyRequestEntry Entry, string Tab) item) => ToRow(item.Entry, item.Tab, fractionId)).ToArray();
		DateTime now = ServerTime.NowMsk;
		object[] markers = new string[3] { "medical", "weapon", "technical" }.SelectMany<string, object>((string type) =>
		{
			Vector3 position = MaterialSupplyRules.LoadingPoint(type);
			SupplyRequestEntry[] source2 = (from entry in allRows
				where entry.MaterialType == type && entry.Status == "scheduled" && entry.SourceCalledAt.HasValue && entry.IssuedBoxes < entry.MaterialAmount / 500
				orderby entry.ScheduledAt, entry.Id
				select entry).ToArray();
			return new object[1] { Marker(null) }.Concat(source2.Select((SupplyRequestEntry delivery) => Marker(delivery)));
			object Marker(SupplyRequestEntry? delivery)
			{
				return new
				{
					id = ((delivery == null) ? ("available:" + type) : $"delivery:{delivery.Id}"),
					type = type,
					markerType = ((delivery == null) ? "available" : "coming"),
					x = position.X,
					y = position.Y,
					price = MaterialSupplyRules.UnitPrice(type),
					state = ((delivery == null) ? "available" : MarkerState(delivery)),
					requestId = delivery?.Id,
					amount = ((delivery != null) ? (delivery.MaterialAmount - delivery.IssuedBoxes * 500) : 0),
					orderedAmount = (delivery?.MaterialAmount ?? 0),
					totalPrice = (long)(delivery?.MaterialAmount ?? 0) * (long)MaterialSupplyRules.UnitPrice(type),
					limits = new
					{
						min = 500,
						max = 50000,
						step = 500
					},
					paymentRequired = (fractionId != 14),
					deliveryDate = delivery?.ScheduledAt?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
				};
			}
		}).ToArray();
		return new
		{
			meta = new
			{
				canCreate = (canCreate && fractionId != 14),
				canApprove = (canApprove && num > 0),
				canCall = ((fractionId == 14) & canCreate),
				canDispatch = canDispatch,
				pendingCount = num
			},
			balance = money,
			pagination = new
			{
				page = num3,
				pageCount = num2,
				total = count,
				pageSize = 50
			},
			markers = markers,
			nextCallAt = allRows.Select((SupplyRequestEntry entry) => entry.SourceCalledAt).Max()?.AddMinutes(30.0).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
			bookedSlots = (from entry in allRows
				where entry.SourceCalledAt.HasValue && entry.ScheduledAt.HasValue
				select entry.ScheduledAt.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Distinct().ToArray(),
			query = (query ?? ""),
			rows = rows
		};
		string MarkerState(SupplyRequestEntry delivery)
		{
			lock (PostavkaLock)
			{
				string result;
				if (delivery.ScheduledAt > now)
				{
					result = "scheduled";
				}
				else if (delivery.Id != ActiveRequestId || Phase != SupplyDeliveryPhase.Pier || !ContainerSpawn.GlobalVariables.isPostavkaStarted)
				{
					result = "waiting";
				}
				else
				{
					result = ((delivery.IssuedBoxes > 0) ? "loading" : "ready");
				}
				return result;
			}
		}
		IComparable SortValue(SupplyRequestEntry entry)
		{
			return listQuery?.Sort switch
			{
				"fraction" => (IComparable)GetFractionDisplayName(entry.RequesterFractionId), 
				"author" => entry.RequesterName ?? "", 
				"uid" => entry.RequesterUuid, 
				"item" => MaterialSupplyRules.Label(entry.MaterialType), 
				"count" => entry.MaterialAmount, 
				"scheduledTime" => entry.ScheduledAt ?? DateTime.MinValue, 
				"executor" => entry.ApprovedByName ?? "", 
				"status" => FormatRowStatus(entry), 
				_ => entry.CreatedAt, 
			};
		}
	}

	private static bool RowMatchesQuery(SupplyRequestEntry entry, string q, string field)
	{
		if (string.IsNullOrEmpty(q))
		{
			return true;
		}
		return (field switch
		{
			"fraction" => GetFractionDisplayName(entry.RequesterFractionId), 
			"author" => entry.RequesterName ?? "", 
			"uid" => entry.RequesterUuid.ToString(CultureInfo.InvariantCulture), 
			"item" => MaterialSupplyRules.Label(entry.MaterialType), 
			"count" => entry.MaterialAmount.ToString(CultureInfo.InvariantCulture), 
			"date" => entry.CreatedAt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture), 
			"scheduledTime" => entry.ScheduledAt?.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) ?? "—", 
			"executor" => entry.ApprovedByName ?? "", 
			"status" => FormatRowStatus(entry), 
			_ => $"{entry.Id} {entry.RequesterName} {entry.RequesterUuid} {entry.ApprovedByName} {entry.MaterialAmount} {MaterialSupplyRules.Label(entry.MaterialType)} {entry.Status} {FormatRowStatus(entry)} {GetFractionDisplayName(entry.RequesterFractionId)} {entry.CreatedAt:dd.MM.yyyy HH:mm} {entry.ScheduledAt:dd.MM.yyyy HH:mm}", 
		}).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static object ToRow(SupplyRequestEntry entry, string tab, int fractionId)
	{
		return new
		{
			id = entry.Id,
			tab = tab,
			state = entry.Status,
			cancel = (entry.RequesterFractionId == fractionId && entry.RequesterFractionId != 14 && (entry.Status == "pending" || (entry.Status == "scheduled" && entry.IssuedBoxes == 0))),
			dispatch = (entry.Status == "scheduled" && !entry.SourceCalledAt.HasValue && entry.IssuedBoxes < entry.MaterialAmount / 500),
			fraction = GetFractionDisplayName(entry.RequesterFractionId),
			item = MaterialSupplyRules.Label(entry.MaterialType),
			materialType = entry.MaterialType,
			price = entry.PaymentAmount,
			count = entry.MaterialAmount.ToString("N0", CultureInfo.InvariantCulture),
			status = FormatRowStatus(entry),
			delivered = entry.DeliveredAmount,
			seized = entry.SeizedAmount,
			lost = entry.LostAmount,
			sourceCalled = entry.SourceCalledAt.HasValue,
			date = entry.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
			scheduledTime = (entry.ScheduledAt?.ToString("dd.MM.yyyy HH:mm") ?? "—"),
			author = entry.RequesterName,
			uid = ((entry.RequesterUuid > 0) ? entry.RequesterUuid.ToString() : "—"),
			executor = (entry.ApprovedByName ?? "—")
		};
	}

	private static async Task<List<SupplyRequestEntry>> LoadAllRecentAsync(int days = 14)
	{
		List<SupplyRequestEntry> list = new List<SupplyRequestEntry>();
		try
		{
			using (MySqlCommand cmd = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE created_at >= @cutoff ORDER BY id DESC LIMIT 500"))
			{
				cmd.Parameters.AddWithValue("@cutoff", ServerTime.NowMsk.AddDays(-(Math.Max(1, days) + 1)));
				using DataTable dataTable = await MySQL.QueryReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable == null)
				{
					throw new InvalidOperationException("Supply history query failed");
				}
				for (int i = 0; i < dataTable.Rows.Count; i++)
				{
					DataRow dataRow = dataTable.Rows[i];
					if (dataRow != null)
					{
						list.Add(MapRow(dataRow));
					}
				}
			}
			return list;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			throw;
		}
	}

	private static async Task<SupplyRequestEntry?> GetByIdAsync(int id)
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE id=@id LIMIT 1");
			cmd.Parameters.AddWithValue("@id", id);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				return MapRow(dataTable.Rows[0]);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return null;
	}

	private static SupplyRequestEntry MapRow(DataRow row)
	{
		if (row["status"]?.ToString() == "scheduled")
		{
			RememberDestination(Convert.ToInt32(row["id"]), Convert.ToInt32(row["requester_fraction_id"]));
		}
		return new SupplyRequestEntry
		{
			Id = Convert.ToInt32(row["id"]),
			RequesterFractionId = Convert.ToInt32(row["requester_fraction_id"]),
			RequesterUuid = Convert.ToInt32(row["requester_uuid"]),
			RequesterName = (row["requester_name"]?.ToString() ?? ""),
			MaterialAmount = Convert.ToInt32(row["material_amount"]),
			MaterialType = MaterialSupplyRules.NormalizeType(row["material_type"]?.ToString()),
			PaymentAmount = Convert.ToInt64(row["payment_amount"]),
			IssuedBoxes = Convert.ToInt32(row["issued_boxes"]),
			DeliveredAmount = Convert.ToInt32(row["delivered_amount"]),
			SeizedAmount = Convert.ToInt32(row["seized_amount"]),
			LostAmount = Convert.ToInt32(row["lost_amount"]),
			SourceCalledAt = ((row["source_called_at"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["source_called_at"]))),
			Status = (row["status"]?.ToString() ?? "pending"),
			CreatedAt = Convert.ToDateTime(row["created_at"]),
			ScheduledAt = ((row["scheduled_at"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["scheduled_at"]))),
			ApprovedByFractionId = ((row["approved_by_fraction_id"] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(row["approved_by_fraction_id"]))),
			ApprovedByUuid = ((row["approved_by_uuid"] == DBNull.Value) ? ((int?)null) : new int?(Convert.ToInt32(row["approved_by_uuid"]))),
			ApprovedByName = row["approved_by_name"]?.ToString(),
			ApprovedAt = ((row["approved_at"] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row["approved_at"]))),
			RejectReason = row["reject_reason"]?.ToString()
		};
	}

	internal static void CompleteAction(ExtPlayer player, string payload)
	{
		CreateActionCompletion(player, payload)();
	}

	private static Action CreateActionCompletion(ExtPlayer player, string payload)
	{
		string actionRequestId = null;
		try
		{
			Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(payload);
			if (dictionary != null && dictionary.TryGetValue("actionRequestId", out var value))
			{
				actionRequestId = value?.ToString();
			}
		}
		catch (JsonException)
		{
		}
		if (string.IsNullOrWhiteSpace(actionRequestId) || actionRequestId.Length > 64)
		{
			return () =>
			{
			};
		}
		int playerId = player.Value;
		SessionData session = player.GetSessionData();
		int generation = session?.SessionGeneration ?? 0;
		int uuid = player.GetUUID();
		int sent = 0;
		return () =>
		{
			if (Interlocked.Exchange(ref sent, 1) == 0)
			{
				RunOnMainThread(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetSessionData() == session)
					{
						ClientEvents.client_frac_main_deliveriesInit(player2, JsonConvert.SerializeObject(new
						{
							actionRequestId = actionRequestId,
							actionCompleted = true
						}));
					}
				});
			}
		};
	}

	public static void HandleCall(ExtPlayer player, FractionData fractionData, string payload, Action? onCompleted = null)
	{
		Action complete = onCompleted ?? CreateActionCompletion(player, payload);
		bool flag = false;
		try
		{
			if (fractionData.Id != 14 || !player.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI))
			{
				return;
			}
			if (!ModulePayloadParser.TryParse<GovSupplyRequestCreatePayload>(payload, out GovSupplyRequestCreatePayload input, out string _) || (input.RequestId <= 0 && (!IsValidAmount(input.MaterialAmount) || !MaterialSupplyRules.IsType(input.MaterialType))))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите 500–50 000 материалов, кратно 500", 4000);
				return;
			}
			if (!TryParseSupplySlot(input.ScheduledAt, ServerTime.NowMsk, out var scheduledAt))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выберите время на ближайшие пять дней: с 15:00 до 22:00, каждые 30 минут (МСК)", 5000);
				return;
			}
			int uuid = player.GetUUID();
			int playerId = player.Value;
			SessionData session = player.GetSessionData();
			int generation = session?.SessionGeneration ?? 0;
			CharacterData character = player.GetCharacterData();
			int deathEpoch = session?.DeathData.DeathEpoch ?? 0;
			string name = GetSafePlayerName(player);
			TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					SemaphoreSlim gate = TreasuryBalance.FractionGate(14);
					bool entered = false;
					try
					{
						await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						entered = true;
						if (await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetCharacterData() == character && player2.GetSessionData() == session && player2.GetUUID() == uuid && player2.GetFractionId() == 14 && player2.GetSessionData().DeathData.DeathEpoch == deathEpoch && !player2.GetSessionData().DeathData.InDeath && !player2.GetSessionData().CuffedData.Cuffed && player2.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI, notify: false) && TryParseSupplySlot(input.ScheduledAt, ServerTime.NowMsk, out var scheduledAt3) && scheduledAt3 == scheduledAt, ct, "HandleCall", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 591).ConfigureAwait(continueOnCapturedContext: false))
						{
							DateTime now = ServerTime.NowMsk;
							using MySqlCommand occupied = new MySqlCommand("SELECT MAX(source_called_at) AS last_call,COALESCE(MAX(scheduled_at>@from AND scheduled_at<@to),0) AS slot_occupied FROM fraction_supply_requests WHERE source_called_at IS NOT NULL");
							occupied.Parameters.AddWithValue("@from", scheduledAt.AddMinutes(-30.0));
							occupied.Parameters.AddWithValue("@to", scheduledAt.AddMinutes(30.0));
							using DataTable bookings = await MySQL.QueryReadAsync(occupied, ct).ConfigureAwait(continueOnCapturedContext: false);
							if (bookings == null || bookings.Rows.Count == 0)
							{
								return;
							}
							now = ServerTime.NowMsk;
							if (bookings.Rows[0]["last_call"] != DBNull.Value && now < Convert.ToDateTime(bookings.Rows[0]["last_call"]).AddMinutes(30.0))
							{
								int num = (int)Math.Ceiling((Convert.ToDateTime(bookings.Rows[0]["last_call"]).AddMinutes(30.0) - now).TotalMinutes);
								NotifyOriginal(playerId, generation, uuid, NotifyType.Error, $"Вызвать материалы можно через {num} мин. Интервал между вызовами — 30 минут");
								return;
							}
							if (Convert.ToInt32(bookings.Rows[0]["slot_occupied"]) != 0)
							{
								NotifyOriginal(playerId, generation, uuid, NotifyType.Error, "Это время поставки уже занято. Выберите другой получасовой слот");
								return;
							}
							if (!TryParseSupplySlot(input.ScheduledAt, ServerTime.NowMsk, out var scheduledAt2) || scheduledAt2 != scheduledAt)
							{
								NotifyOriginal(playerId, generation, uuid, NotifyType.Error, "Выбранное время уже прошло. Выберите следующий слот");
								return;
							}
							SupplyRequestEntry request;
							if (input.RequestId > 0)
							{
								request = await GetByIdAsync(input.RequestId).ConfigureAwait(continueOnCapturedContext: false);
								if (request == null || request.Status != "scheduled" || request.SourceCalledAt.HasValue || request.IssuedBoxes >= request.MaterialAmount / 500)
								{
									return;
								}
								using MySqlCommand call = new MySqlCommand("UPDATE fraction_supply_requests SET scheduled_at=@slot,source_called_at=@now,approved_by_fraction_id=14,approved_by_uuid=@uuid,approved_by_name=@name,approved_at=@now WHERE id=@id AND status='scheduled' AND source_called_at IS NULL AND issued_boxes=@issued");
								call.Parameters.AddWithValue("@slot", scheduledAt);
								call.Parameters.AddWithValue("@now", now);
								call.Parameters.AddWithValue("@uuid", uuid);
								call.Parameters.AddWithValue("@name", name);
								call.Parameters.AddWithValue("@id", request.Id);
								call.Parameters.AddWithValue("@issued", request.IssuedBoxes);
								if (await MySQL.QueryAsyncAffected(call, ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
								{
									return;
								}
								request.SourceCalledAt = now;
								request.ScheduledAt = scheduledAt;
							}
							else
							{
								using MySqlCommand call = new MySqlCommand("INSERT INTO fraction_supply_requests (requester_fraction_id,requester_uuid,requester_name,material_amount,material_type,status,scheduled_at,source_called_at,approved_by_fraction_id,approved_by_uuid,approved_by_name,approved_at) VALUES(14,@uuid,@name,@amount,@type,'scheduled',@slot,@now,14,@uuid,@name,@now); SELECT LAST_INSERT_ID();");
								call.Parameters.AddWithValue("@slot", scheduledAt);
								call.Parameters.AddWithValue("@uuid", uuid);
								call.Parameters.AddWithValue("@name", name);
								call.Parameters.AddWithValue("@amount", input.MaterialAmount);
								call.Parameters.AddWithValue("@type", input.MaterialType);
								call.Parameters.AddWithValue("@now", now);
								using DataTable result = await MySQL.QueryReadAsync(call, ct).ConfigureAwait(continueOnCapturedContext: false);
								if (result == null || result.Rows.Count == 0)
								{
									return;
								}
								request = await GetByIdAsync(Convert.ToInt32(result.Rows[0][0])).ConfigureAwait(continueOnCapturedContext: false);
								if (request == null)
								{
									return;
								}
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								LastPostavkaAt = now;
								ScheduleDelivery(request);
								Manager.sendFractionMessage(14, $"[F] Поставка #{request.Id} на {scheduledAt:HH:mm} (МСК): {MaterialSupplyRules.Label(request.MaterialType).ToLowerInvariant()}, {request.MaterialAmount - request.IssuedBoxes * 500:N0} ед.", inChat: true);
								if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
								{
									LoadAsync(player2, fractionData);
								}
							}, ct, "HandleCall", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 647).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg)
					{
						Log.Write($"Call failed uuid={uuid}: {arg}");
						NotifyOriginal(playerId, generation, uuid, NotifyType.Error, "Не удалось вызвать материалы");
					}
					finally
					{
						if (entered)
						{
							gate.Release();
						}
						complete();
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleCall", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 582);
			flag = taskQueueAdmitResult == TaskQueueAdmitResult.Accepted;
			if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		finally
		{
			if (!flag)
			{
				complete();
			}
		}
	}

	public static void HandleDispatch(ExtPlayer player, FractionData fractionData, string payload)
	{
		Action action = CreateActionCompletion(player, payload);
		if (fractionData.Id != 14 || !player.IsFractionAccess(RankToAccess.SupplyParticipant) || !ModulePayloadParser.TryParse<GovSupplyRequestApprovePayload>(payload, out GovSupplyRequestApprovePayload result, out string _) || result.RequestId <= 0)
		{
			action();
			return;
		}
		HandleCall(player, fractionData, JsonConvert.SerializeObject(new GovSupplyRequestCreatePayload
		{
			RequestId = result.RequestId,
			ScheduledAt = result.ScheduledAt
		}), action);
	}

	public static void HandleCreate(ExtPlayer player, FractionData fractionData, string payload)
	{
		if (fractionData.Id == 14)
		{
			HandleCall(player, fractionData, payload);
			return;
		}
		Action complete = CreateActionCompletion(player, payload);
		bool flag = false;
		int requesterUuid;
		int requesterFractionId;
		int requesterPlayerId;
		int requesterGeneration;
		int requesterDeathEpoch;
		try
		{
			if (!IsGovFraction(fractionData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Поставки доступны только гос. фракциям", 3000);
				return;
			}
			if (!player.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к заказу поставки", 3000);
				return;
			}
			if (!IsWithinSupplyWindow(ServerTime.NowMsk))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Заказ поставки доступен с 15:00 до 22:00", 3000);
				return;
			}
			if (!ModulePayloadParser.TryParse<GovSupplyRequestCreatePayload>(payload, out GovSupplyRequestCreatePayload result, out string _))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные заявки", 3000);
				return;
			}
			if (!IsValidAmount(result.MaterialAmount))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите 500–50 000 материалов, кратно 500", 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			requesterUuid = characterData.UUID;
			string requesterName = GetSafePlayerName(player);
			requesterFractionId = fractionData.Id;
			requesterPlayerId = player.Value;
			requesterGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			requesterDeathEpoch = player.GetSessionData()?.DeathData.DeathEpoch ?? 0;
			int materialAmount = result.MaterialAmount;
			string materialType = MaterialSupplyRules.NormalizeType(result.MaterialType);
			if (!MaterialSupplyRules.IsType(materialType))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выберите вид материалов", 3000);
				return;
			}
			SupplyRequestEntry request = new SupplyRequestEntry
			{
				RequesterFractionId = requesterFractionId,
				RequesterUuid = requesterUuid,
				RequesterName = requesterName,
				MaterialAmount = materialAmount,
				MaterialType = materialType
			};
			string key = $"supply:create:{requesterUuid}:{Guid.NewGuid():N}";
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					bool? flag2 = await SupplyPaymentStore.ApplyAsync(request, requesterUuid, requesterFractionId, requesterName, ServerTime.NowMsk, refund: false, "", ValidateActor, key).ConfigureAwait(continueOnCapturedContext: false);
					if (!flag2.HasValue)
					{
						return false;
					}
					if (!flag2.Value)
					{
						NotifyOriginal(requesterPlayerId, requesterGeneration, requesterUuid, NotifyType.Error, "Заказ не создан: проверьте средства казны, доступ и наличие активного заказа");
						complete();
						return true;
					}
					string fractionName = GetFractionDisplayName(requesterFractionId);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Manager.sendFractionMessage(14, $"!{{#F08080}}[F] Оплачен заказ #{request.Id} от {fractionName}: {materialAmount:N0} ед. {MaterialSupplyRules.Label(materialType).ToLowerInvariant()}", inChat: true);
						if (Trigger.TryResolvePlayer(requesterPlayerId, requesterGeneration, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == requesterUuid)
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.TakeStock, $"Заказ поставки #{request.Id}: {materialAmount} ед. {MaterialSupplyRules.Label(materialType).ToLowerInvariant()}");
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Заказ оплачен и передан SANG", 3000);
							LoadAsync(player2, fractionData);
						}
					}, ct, "HandleCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 765).ConfigureAwait(continueOnCapturedContext: false);
					complete();
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = requesterUuid,
				MaxAttempts = int.MaxValue
			});
			flag = true;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		finally
		{
			if (!flag)
			{
				complete();
			}
		}
		bool ValidateActor()
		{
			if (!Trigger.TryResolvePlayer(requesterPlayerId, requesterGeneration, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != requesterUuid)
			{
				return false;
			}
			SessionData sessionData = player2.GetSessionData();
			if (player2.GetFractionId() == requesterFractionId && IsGovFraction(requesterFractionId) && sessionData != null && !sessionData.DeathData.InDeath && sessionData.DeathData.DeathEpoch == requesterDeathEpoch && !sessionData.CuffedData.Cuffed && player2.IsFractionAccess(RankToAccess.ZAKAZ_POSTAVO4KI, notify: false))
			{
				return IsWithinSupplyWindow(ServerTime.NowMsk);
			}
			return false;
		}
	}

	public static void HandleApprove(ExtPlayer player, FractionData fractionData, string payload)
	{
		CharacterData characterData;
		int approverUuid;
		int approverFractionId;
		DateTime scheduledAtUtc;
		int generation;
		int playerId;
		int deathEpoch;
		try
		{
			GovSupplyRequestApprovePayload result;
			string error;
			if (!CanApprove(fractionData, player.GetFractionMemberData()?.Rank ?? 0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Утверждение доступно лидеру SANG или GOV", 3000);
			}
			else if (!ModulePayloadParser.TryParse<GovSupplyRequestApprovePayload>(payload, out result, out error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные", 3000);
			}
			else
			{
				if (result.RequestId < 1)
				{
					return;
				}
				DateTime result2 = ServerTime.NowMsk;
				if (!string.IsNullOrWhiteSpace(result.ScheduledAt) && !TryParseScheduledAt(result.ScheduledAt, out result2, out error))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное время поставки", 3000);
					return;
				}
				if (!IsWithinSupplyWindow(result2))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Поставка возможна с 15:00 до 22:00", 3000);
					return;
				}
				characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				approverUuid = characterData.UUID;
				string approverName = GetSafePlayerName(player);
				approverFractionId = fractionData.Id;
				int requestId = result.RequestId;
				scheduledAtUtc = result2;
				generation = player.GetSessionData()?.SessionGeneration ?? 0;
				playerId = player.Value;
				deathEpoch = player.GetSessionData()?.DeathData.DeathEpoch ?? 0;
				EconomyGrants.ScheduleCharacterCredit($"supply:approve_worker:{requestId}", async (CancellationToken ct) =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						bool? updated = await TryApproveAsync(requestId, approverFractionId, approverUuid, approverName, scheduledAtUtc, ValidateApprover);
						if (!updated.HasValue)
						{
							return false;
						}
						SupplyRequestEntry supplyRequestEntry = ((updated != true) ? null : (await GetByIdAsync(requestId)));
						SupplyRequestEntry request = supplyRequestEntry;
						if (updated == true && request == null)
						{
							return false;
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (request != null && request.Status == "scheduled")
							{
								ScheduleDelivery(request);
								SendApprovedNotifications(request);
							}
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == approverUuid)
							{
								Notify.Send(player2, (updated != true) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, (updated == true) ? "Заказ оплачен и передан SANG" : "Заявка недоступна или на счёте заказчика недостаточно средств", 5000);
								LoadAsync(player2, fractionData);
							}
						}, "HandleApprove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 851).ConfigureAwait(continueOnCapturedContext: false);
						return true;
					}
				}, new DurableWorkOptions
				{
					OwnerUuid = approverUuid,
					MaxAttempts = int.MaxValue
				});
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		bool ValidateApprover()
		{
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != approverUuid || player2.GetCharacterData() != characterData)
			{
				return false;
			}
			SessionData sessionData = player2.GetSessionData();
			FractionData fractionData2 = player2.GetFractionData();
			if (sessionData != null && !sessionData.DeathData.InDeath && sessionData.DeathData.DeathEpoch == deathEpoch && !sessionData.CuffedData.Cuffed && fractionData2 != null && fractionData2.Id == approverFractionId && CanApprove(fractionData2, player2.GetFractionMemberData()?.Rank ?? 0) && IsWithinSupplyWindow(ServerTime.NowMsk))
			{
				return IsWithinSupplyWindow(scheduledAtUtc);
			}
			return false;
		}
	}

	public static void HandleReject(ExtPlayer player, FractionData fractionData, string payload)
	{
		try
		{
			GovSupplyRequestRejectPayload result;
			string error;
			if (!CanApprove(fractionData, player.GetFractionMemberData()?.Rank ?? 0))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Отклонение доступно лидеру SANG или GOV", 3000);
			}
			else if (ModulePayloadParser.TryParse<GovSupplyRequestRejectPayload>(payload, out result, out error) && result.RequestId >= 1)
			{
				string reason = (string.IsNullOrWhiteSpace(result.Reason) ? "Отклонено" : result.Reason.Trim());
				if (reason.Length > 128)
				{
					reason = reason.Substring(0, 128);
				}
				int rejectorUuid = player.GetUUID();
				string rejectorName = GetSafePlayerName(player);
				int rejectorFractionId = fractionData.Id;
				int requestId = result.RequestId;
				int playerId = player.Value;
				int generation = player.GetSessionData()?.SessionGeneration ?? 0;
				CharacterData character = player.GetCharacterData();
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					using (SqlExecutionScope.Enter(ct))
					{
						_ = 2;
						try
						{
							SupplyRequestEntry supplyRequestEntry = await GetByIdAsync(requestId);
							if (supplyRequestEntry == null || supplyRequestEntry.Status != "pending")
							{
								NotifyOriginal(playerId, generation, rejectorUuid, NotifyType.Error, "Заявка недоступна");
							}
							else if (await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != rejectorUuid || player2.GetCharacterData() != character)
								{
									return false;
								}
								FractionData fractionData2 = player2.GetFractionData();
								return fractionData2 != null && fractionData2.Id == rejectorFractionId && CanApprove(fractionData2, player2.GetFractionMemberData()?.Rank ?? 0);
							}, ct, "HandleReject", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 912).ConfigureAwait(continueOnCapturedContext: false))
							{
								using MySqlCommand cmd = new MySqlCommand("UPDATE fraction_supply_requests SET status='rejected', reject_reason=@reason, approved_by_fraction_id=@fracId, approved_by_uuid=@uuid, approved_by_name=@name, approved_at=@approvedAt WHERE id=@id AND status='pending'");
								cmd.Parameters.AddWithValue("@reason", reason);
								cmd.Parameters.AddWithValue("@fracId", rejectorFractionId);
								cmd.Parameters.AddWithValue("@uuid", rejectorUuid);
								cmd.Parameters.AddWithValue("@name", rejectorName);
								cmd.Parameters.AddWithValue("@approvedAt", ServerTime.NowMsk);
								cmd.Parameters.AddWithValue("@id", requestId);
								bool updated = await MySQL.QueryAsyncAffected(cmd, ct).ConfigureAwait(continueOnCapturedContext: false) == 1;
								RunOnMainThread(() =>
								{
									if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == rejectorUuid)
									{
										if (updated)
										{
											NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.TakeStock, $"Заявка #{requestId} отклонена: {reason}");
										}
										Notify.Send(player2, (!updated) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, updated ? "Заявка отклонена" : "Заявка недоступна", 3000);
										LoadAsync(player2, fractionData);
									}
								});
							}
						}
						catch (Exception e2)
						{
							NeptuneEvo.Debugs.Repository.Exception(e2);
						}
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleReject", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 901) != TaskQueueAdmitResult.Accepted)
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

	public static void HandleCancel(ExtPlayer player, FractionData fractionData, string payload)
	{
		int actorUuid;
		int actorFractionId;
		int playerId;
		int generation;
		CharacterData character;
		SupplyRequestEntry request;
		try
		{
			if (!ModulePayloadParser.TryParse<GovSupplyRequestCancelPayload>(payload, out GovSupplyRequestCancelPayload result, out string _) || result.RequestId < 1)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			actorUuid = player.GetUUID();
			bool actorIsLeader = fractionData.IsLeader(fractionMemberData.Rank);
			actorFractionId = fractionData.Id;
			int requestId = result.RequestId;
			playerId = player.Value;
			generation = player.GetSessionData()?.SessionGeneration ?? 0;
			character = player.GetCharacterData();
			string key = $"supply:cancel_worker:{requestId}";
			request = null;
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					_ = 3;
					try
					{
						if (request == null)
						{
							request = await GetByIdAsync(requestId);
						}
						if (request == null || request.RequesterFractionId != actorFractionId || request.RequesterFractionId == 14 || (request.Status != "pending" && (request.Status != "scheduled" || request.IssuedBoxes > 0)))
						{
							NotifyOriginal(playerId, generation, actorUuid, NotifyType.Error, "Заявку нельзя отменить");
							return true;
						}
						if (request.RequesterUuid != actorUuid && !actorIsLeader)
						{
							NotifyOriginal(playerId, generation, actorUuid, NotifyType.Error, "Недостаточно прав");
							return true;
						}
						bool updated;
						if (request.Status == "scheduled")
						{
							bool? flag = await SupplyPaymentStore.ApplyAsync(request, actorUuid, actorFractionId, "", request.ScheduledAt ?? ServerTime.NowMsk, refund: true, "Отменено заказчиком", ValidateActor).ConfigureAwait(continueOnCapturedContext: false);
							if (!flag.HasValue)
							{
								return false;
							}
							updated = flag.Value;
						}
						else
						{
							if (!(await Trigger.RunOnMainThreadAsync((Func<bool>)ValidateActor, ct, "HandleCancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1017).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return true;
							}
							using MySqlCommand cmd = new MySqlCommand("UPDATE fraction_supply_requests SET status='cancelled' WHERE id=@id AND status='pending'");
							cmd.Parameters.AddWithValue("@id", requestId);
							updated = await MySQL.QueryAsyncAffected(cmd, ct).ConfigureAwait(continueOnCapturedContext: false) == 1;
						}
						RunOnMainThread(() =>
						{
							if (updated)
							{
								CancelTimer(requestId);
								if (ActiveRequestId == requestId)
								{
									lock (PostavkaLock)
									{
										ActiveRequestId = 0;
										Phase = SupplyDeliveryPhase.Idle;
									}
									ContainerSpawn.GlobalVariables.ForceStopPostavka();
								}
							}
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == actorUuid)
							{
								Notify.Send(player2, (!updated) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, updated ? "Заявка отменена" : "Заявку нельзя отменить", 3000);
								LoadAsync(player2, fractionData);
							}
						});
					}
					catch (Exception e2)
					{
						NeptuneEvo.Debugs.Repository.Exception(e2);
						return false;
					}
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = actorUuid,
				MaxAttempts = int.MaxValue
			});
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		bool ValidateActor()
		{
			if (!Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) || player2.GetUUID() != actorUuid || player2.GetCharacterData() != character)
			{
				return false;
			}
			FractionData fractionData2 = player2.GetFractionData();
			if (fractionData2 != null && fractionData2.Id == actorFractionId)
			{
				if (request.RequesterUuid != actorUuid)
				{
					return fractionData2.IsLeader(player2.GetFractionMemberData()?.Rank ?? 0);
				}
				return true;
			}
			return false;
		}
	}

	private static async Task<bool?> TryApproveAsync(int requestId, int approverFractionId, int approverUuid, string approverName, DateTime scheduledAt, Func<bool> validateActor)
	{
		SupplyRequestEntry supplyRequestEntry = await GetByIdAsync(requestId).ConfigureAwait(continueOnCapturedContext: false);
		if (supplyRequestEntry == null)
		{
			return false;
		}
		return await SupplyPaymentStore.ApplyAsync(supplyRequestEntry, approverUuid, approverFractionId, approverName, scheduledAt, refund: false, "", validateActor).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static void ScheduleDelivery(SupplyRequestEntry request)
	{
		if (!request.SourceCalledAt.HasValue)
		{
			return;
		}
		CancelTimer(request.Id);
		if (!request.ScheduledAt.HasValue)
		{
			ExecuteScheduled(request.Id);
			return;
		}
		int num = (int)Math.Max(0.0, (request.ScheduledAt.Value - ServerTime.NowMsk).TotalMilliseconds);
		if (num <= 0)
		{
			ExecuteScheduled(request.Id);
			return;
		}
		string text = Timers.StartOnce(num, () =>
		{
			ExecuteScheduled(request.Id);
		}, isnapitask: true, "ScheduleDelivery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1079);
		if (text != null)
		{
			ScheduledTimers[request.Id] = text;
		}
	}

	private static void CancelTimer(int requestId)
	{
		if (ScheduledTimers.TryRemove(requestId, out string value) && !string.IsNullOrEmpty(value))
		{
			Timers.Stop(value);
		}
	}

	private static async Task<bool> SetStatusAsync(int requestId, string status, string? rejectReason = null, DateTime? completedAt = null)
	{
		_ = 1;
		try
		{
			using MySqlCommand cmd = ((rejectReason == null) ? new MySqlCommand("UPDATE fraction_supply_requests SET status=@status,completed_at=CASE WHEN @status='completed' OR (@status='cancelled' AND issued_boxes>0) THEN @completed ELSE completed_at END WHERE id=@id AND status='scheduled'") : new MySqlCommand("UPDATE fraction_supply_requests SET status=@status, reject_reason=@reason,completed_at=CASE WHEN @status='completed' OR (@status='cancelled' AND issued_boxes>0) THEN @completed ELSE completed_at END WHERE id=@id AND status='scheduled'"));
			cmd.Parameters.AddWithValue("@status", status);
			cmd.Parameters.AddWithValue("@id", requestId);
			cmd.Parameters.AddWithValue("@completed", completedAt ?? ServerTime.NowMsk);
			if (rejectReason != null)
			{
				cmd.Parameters.AddWithValue("@reason", rejectReason);
			}
			if (await MySQL.QueryAsyncAffected(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1)
			{
				return true;
			}
			SupplyRequestEntry supplyRequestEntry = await GetByIdAsync(requestId).ConfigureAwait(continueOnCapturedContext: false);
			return supplyRequestEntry?.Status == status || supplyRequestEntry?.Status == "completed" || supplyRequestEntry?.Status == "cancelled" || supplyRequestEntry?.Status == "rejected";
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	private static async Task CancelScheduledWithNotifyAsync(SupplyRequestEntry request, string reason, bool scheduleRetry = true)
	{
		if (request == null)
		{
			return;
		}
		string trimmedReason = (string.IsNullOrWhiteSpace(reason) ? "Отменено" : reason.Trim());
		if (trimmedReason.Length > 128)
		{
			trimmedReason = trimmedReason.Substring(0, 128);
		}
		CancelTimer(request.Id);
		if (await SupplyPaymentStore.ApplyAsync(request, request.RequesterUuid, request.ApprovedByFractionId ?? 14, request.ApprovedByName ?? "", request.ScheduledAt ?? ServerTime.NowMsk, refund: true, trimmedReason).ConfigureAwait(continueOnCapturedContext: false) != true)
		{
			if (!scheduleRetry)
			{
				return;
			}
			EconomyGrants.ScheduleCharacterCredit($"supply:refund_worker:{request.Id}", async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					await CancelScheduledWithNotifyAsync(request, trimmedReason, scheduleRetry: false).ConfigureAwait(continueOnCapturedContext: false);
					return (await GetByIdAsync(request.Id).ConfigureAwait(continueOnCapturedContext: false))?.Status == "cancelled";
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = request.RequesterUuid,
				MaxAttempts = int.MaxValue
			});
		}
		else
		{
			string fractionDisplayName = GetFractionDisplayName(request.RequesterFractionId);
			string msg = $"!{{#F08080}}[F] Поставка #{request.Id} для {fractionDisplayName} отменена: {trimmedReason}.";
			RunOnMainThread(() =>
			{
				Manager.sendFractionMessage(request.RequesterFractionId, msg, inChat: true);
				Manager.sendFractionMessage(14, msg, inChat: true);
				Manager.sendFractionMessage(6, msg, inChat: true);
			});
			Log.Write($"Supply request #{request.Id} cancelled: {trimmedReason}");
		}
	}

	private static async Task TryExecuteScheduledAsync(int requestId)
	{
		SupplyRequestEntry request = await GetByIdAsync(requestId);
		if (request == null || request.Status != "scheduled")
		{
			return;
		}
		if (!request.SourceCalledAt.HasValue || request.IssuedBoxes >= request.MaterialAmount / 500)
		{
			HashSet<string> cargo = await ReadSavedCargoAsync(request.Id).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				RecoverSavedVehicles(request.Id, cargo);
			}, "TryExecuteScheduledAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1159).ConfigureAwait(continueOnCapturedContext: false);
			if (request.IssuedBoxes >= request.MaterialAmount / 500)
			{
				OnTransportPhaseComplete(request.Id);
			}
		}
		else
		{
			if (ActiveRequestId == requestId)
			{
				return;
			}
			if (request.ScheduledAt > ServerTime.NowMsk)
			{
				ScheduleDelivery(request);
				return;
			}
			int requestIdCopy = requestId;
			SupplyRequestEntry requestCopy = request;
			RunOnMainThread(() =>
			{
				lock (PostavkaLock)
				{
					if (ActiveRequestId != requestIdCopy)
					{
						if (!TryCanSpawnApprovedDelivery(out string _))
						{
							ScheduledTimers[requestCopy.Id] = Timers.StartOnce(1000, () =>
							{
								ExecuteScheduled(requestCopy.Id);
							}, isnapitask: true, "TryExecuteScheduledAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1183);
						}
						else
						{
							ActiveRequestId = requestIdCopy;
							Phase = SupplyDeliveryPhase.Pier;
							SpawnApprovedDelivery(requestCopy);
						}
					}
				}
			});
		}
	}

	private static void ExecuteScheduled(int requestId)
	{
		CancelTimer(requestId);
		if (WorldBootGate.IsBlockingBoot)
		{
			StartScheduledDeliveryBlocking(requestId);
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				await TryExecuteScheduledAsync(requestId).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ExecuteScheduled", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1202) != TaskQueueAdmitResult.Accepted)
		{
			ScheduledTimers[requestId] = Timers.StartOnce(1000, () =>
			{
				ExecuteScheduled(requestId);
			}, isnapitask: true, "ExecuteScheduled", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1208);
		}
	}

	private static void StartScheduledDeliveryBlocking(int requestId)
	{
		SupplyRequestEntry request = GetLatestScheduledRequestByIdBlocking(requestId);
		if (request == null || request.Status != "scheduled")
		{
			return;
		}
		if (!request.SourceCalledAt.HasValue || request.IssuedBoxes >= request.MaterialAmount / 500)
		{
			RecoverSavedVehicles(request.Id, ReadSavedCargoAsync(request.Id).GetAwaiter().GetResult());
			if (request.IssuedBoxes >= request.MaterialAmount / 500)
			{
				OnTransportPhaseComplete(request.Id);
			}
		}
		else
		{
			if (ActiveRequestId == requestId)
			{
				return;
			}
			if (!(request.ScheduledAt > ServerTime.NowMsk))
			{
				lock (PostavkaLock)
				{
					if (!TryCanSpawnApprovedDelivery(out string _))
					{
						ScheduledTimers[request.Id] = Timers.StartOnce(1000, () =>
						{
							ExecuteScheduled(request.Id);
						}, isnapitask: true, "StartScheduledDeliveryBlocking", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1235);
					}
					else
					{
						ActiveRequestId = requestId;
						Phase = SupplyDeliveryPhase.Pier;
						SpawnApprovedDelivery(request);
					}
					return;
				}
			}
			ScheduleDelivery(request);
		}
	}

	public static bool CanPickUpAtPier(ExtPlayer player, bool notify = true)
	{
		SessionData sessionData = player.GetSessionData();
		if (!player.Exists || sessionData == null || !sessionData.IsConnect || player.IsInVehicle || sessionData.DeathData.InDeath || sessionData.DeathData.IsDying || sessionData.CuffedData.Cuffed || player.Dimension != 0 || !(player.Position.DistanceTo(ContainerSpawn.GlobalVariables.Postavka) <= 4.5f) || !ContainerSpawn.GlobalVariables.isPostavkaStarted || ActiveRequestId <= 0 || Phase != SupplyDeliveryPhase.Pier || !MaterialSupplyRules.CanParticipate(player) || player.GetFractionId() != 14 || WorkToolHandLogic.IsHandsBusy(player) || !NeptuneEvo.Fractions.SupplyCombat.Repository.EnsurePickupAccess(player))
		{
			if (notify)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, (player.GetFractionId() != 14) ? "На точках погрузки материалы могут получать только сотрудники SANG." : "Нет доступа к получению ящиков на поставке", 3000);
			}
			return false;
		}
		return true;
	}

	private static void RestoreCooldownBlocking()
	{
		using MySqlCommand command = new MySqlCommand("SELECT MAX(source_called_at) FROM fraction_supply_requests WHERE source_called_at IS NOT NULL");
		using DataTable dataTable = MySQL.QueryRead(command);
		if (dataTable != null && dataTable.Rows.Count > 0 && dataTable.Rows[0][0] != DBNull.Value)
		{
			LastPostavkaAt = Convert.ToDateTime(dataTable.Rows[0][0]);
		}
	}

	private static void SpawnApprovedDelivery(SupplyRequestEntry request)
	{
		try
		{
			if (request.SourceCalledAt.HasValue && request.SourceCalledAt.Value > LastPostavkaAt)
			{
				LastPostavkaAt = request.SourceCalledAt.Value;
			}
			ContainerSpawn.GlobalVariables.StartPostavkaScheduled(request.MaterialAmount, request.RequesterFractionId, request.MaterialType, request.IssuedBoxes);
			Log.Write($"Supply request #{request.Id} spawned ({request.MaterialAmount} materials)");
		}
		catch (Exception arg)
		{
			ContainerSpawn.GlobalVariables.ForceStopPostavka();
			ActiveRequestId = 0;
			Phase = SupplyDeliveryPhase.Idle;
			ScheduledTimers[request.Id] = Timers.StartOnce(1000, () =>
			{
				ExecuteScheduled(request.Id);
			}, isnapitask: true, "SpawnApprovedDelivery", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1286);
			Log.Write($"Supply request #{request.Id} spawn retry: {arg}");
		}
	}

	private static void NotifyOriginal(int playerId, long generation, int uuid, NotifyType type, string message)
	{
		RunOnMainThread(() =>
		{
			if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == uuid)
			{
				Notify.Send(player, type, NotifyPosition.BottomCenter, message, 3000);
			}
		});
	}

	private static SupplyRequestEntry? GetLatestScheduledRequestByIdBlocking(int requestId)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE id=@id LIMIT 1");
		mySqlCommand.Parameters.AddWithValue("@id", requestId);
		using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
		if (dataTable == null || dataTable.Rows.Count == 0)
		{
			return null;
		}
		return MapRow(dataTable.Rows[0]);
	}

	private static void RecoverActiveDeliveryBlocking()
	{
		try
		{
			List<ExtVehicle> list = NeptuneEvo.Fractions.SupplyCombat.Repository.CollectPostavkaVehicles();
			SupplyRequestEntry result = GetLatestScheduledRequestAsync().GetAwaiter().GetResult();
			if (result == null)
			{
				if (list.Count != 0)
				{
					Log.Write($"RecoverActiveDelivery: {list.Count} postavka vehicle(s) without scheduled request — clearing flags");
					NeptuneEvo.Fractions.SupplyCombat.Repository.ClearPostavkaFlags(list);
				}
			}
			else if (result.IssuedBoxes != 0 || list.Count != 0)
			{
				HashSet<string> result2 = ReadSavedCargoAsync(result.Id).GetAwaiter().GetResult();
				RestoreDelivery(result, result2);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RecoverActiveDeliveryBlocking: {arg}");
		}
	}

	private static void RestoreScheduledBlocking()
	{
		try
		{
			using MySqlCommand command = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE status='scheduled' AND source_called_at IS NOT NULL AND scheduled_at IS NOT NULL");
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null)
			{
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				if (row == null)
				{
					continue;
				}
				SupplyRequestEntry supplyRequestEntry = MapRow(row);
				if (supplyRequestEntry.ScheduledAt.HasValue)
				{
					if (supplyRequestEntry.ScheduledAt <= ServerTime.NowMsk)
					{
						ExecuteScheduled(supplyRequestEntry.Id);
					}
					else
					{
						ScheduleDelivery(supplyRequestEntry);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RestoreScheduledBlocking: {arg}");
		}
	}

	public static void OnPierPhaseComplete()
	{
		int activeRequestId;
		lock (PostavkaLock)
		{
			if (ActiveRequestId <= 0)
			{
				return;
			}
			activeRequestId = ActiveRequestId;
			ActiveRequestId = 0;
			Phase = SupplyDeliveryPhase.Idle;
		}
		OnTransportPhaseComplete(activeRequestId);
	}

	public static void OnCarrierReleased(int requestId)
	{
		if (requestId <= 0)
		{
			return;
		}
		Trigger.SetMainTaskCoalesced($"supply:carrier_released:{requestId}", () =>
		{
			if (!MaterialCarryService.HasForRequest(requestId))
			{
				OnTransportPhaseComplete(requestId);
			}
		}, "OnCarrierReleased", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1385);
	}

	public static void OnTransportPhaseComplete(int requestId)
	{
		if (requestId <= 0)
		{
			return;
		}
		lock (PostavkaLock)
		{
			if ((ActiveRequestId == requestId && Phase == SupplyDeliveryPhase.Pier) || MaterialCarryService.HasForRequest(requestId))
			{
				return;
			}
		}
		long nextCargoCheckAt = 0L;
		EconomyGrants.ScheduleCharacterCredit($"supply:status:{requestId}:completed", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				if (!(await Trigger.RunOnMainThreadAsync(() => (ActiveRequestId != requestId || Phase != SupplyDeliveryPhase.Pier) && !MaterialCarryService.HasForRequest(requestId), ct, "OnTransportPhaseComplete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1406).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				if (Environment.TickCount64 < nextCargoCheckAt)
				{
					return false;
				}
				nextCargoCheckAt = Environment.TickCount64 + 10000;
				SupplyRequestEntry supplyRequestEntry = await GetByIdAsync(requestId).ConfigureAwait(continueOnCapturedContext: false);
				if (supplyRequestEntry == null)
				{
					return false;
				}
				if (supplyRequestEntry.Status != "scheduled")
				{
					return true;
				}
				if (supplyRequestEntry.IssuedBoxes < supplyRequestEntry.MaterialAmount / 500)
				{
					return false;
				}
				HashSet<string> cargo = await ReadSavedCargoAsync(requestId).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					RecoverSavedVehicles(requestId, cargo);
				}, ct, "OnTransportPhaseComplete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1416).ConfigureAwait(continueOnCapturedContext: false);
				if (cargo.Count > 0)
				{
					return false;
				}
				DateTime nowMsk = ServerTime.NowMsk;
				using MySqlCommand command = SavedCargoCommand("UPDATE fraction_supply_requests SET lost_amount=GREATEST(lost_amount,material_amount-delivered_amount-seized_amount),status=IF(delivered_amount>=material_amount,'completed','cancelled'),reject_reason=IF(delivered_amount>=material_amount,NULL,'Груз утрачен или перехвачен'),completed_at=@now WHERE id=@id AND status='scheduled' AND issued_boxes>=material_amount/500 AND NOT EXISTS (SELECT 1 FROM items_data WHERE (item_data=@tag OR item_data=@airTag OR item_data LIKE @wrappedTag OR item_data LIKE @wrappedAirTag) AND item_count>0 AND item_id IN (@weapon,@medical,@technical,@weaponRaw,@medicalRaw,@technicalRaw)) AND NOT EXISTS (SELECT 1 FROM item_drops WHERE (item_data=@tag OR item_data=@airTag OR item_data LIKE @wrappedTag OR item_data LIKE @wrappedAirTag) AND item_count>0 AND item_id IN (@weapon,@medical,@technical,@weaponRaw,@medicalRaw,@technicalRaw) AND status='ground' AND expires_at>@now)", requestId);
				command.Parameters.AddWithValue("@id", requestId);
				command.Parameters.AddWithValue("@now", nowMsk);
				if (await MySQL.QueryAsyncAffected(command, ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
				{
					using MySqlCommand read = new MySqlCommand("SELECT completed_at FROM fraction_supply_requests WHERE id=@id AND status IN ('completed','cancelled')");
					read.Parameters.AddWithValue("@id", requestId);
					using DataTable dataTable = await MySQL.QueryReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (dataTable == null || dataTable.Rows.Count == 0 || dataTable.Rows[0][0] == DBNull.Value)
					{
						return false;
					}
					Convert.ToDateTime(dataTable.Rows[0][0]);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					lock (PostavkaLock)
					{
						if (ActiveRequestId == requestId)
						{
							ActiveRequestId = 0;
							Phase = SupplyDeliveryPhase.Idle;
						}
					}
					Destinations.TryRemove(requestId, out var _);
					NeptuneEvo.Fractions.SupplyCombat.Repository.CompleteDelivery(requestId);
					Log.Write($"Supply request #{requestId} transport complete");
				}, ct, "OnTransportPhaseComplete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1434).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			MaxAttempts = int.MaxValue
		});
	}

	private static MySqlCommand SavedCargoCommand(string sql, int requestId)
	{
		MySqlCommand mySqlCommand = new MySqlCommand(sql);
		mySqlCommand.Parameters.AddWithValue("@tag", $"FARMY:R{requestId}");
		mySqlCommand.Parameters.AddWithValue("@airTag", $"FARMY:A{requestId}");
		mySqlCommand.Parameters.AddWithValue("@wrappedTag", $"FMAT:%|FARMY:R{requestId}");
		mySqlCommand.Parameters.AddWithValue("@wrappedAirTag", $"FMAT:%|FARMY:A{requestId}");
		mySqlCommand.Parameters.AddWithValue("@weapon", 650);
		mySqlCommand.Parameters.AddWithValue("@medical", 651);
		mySqlCommand.Parameters.AddWithValue("@technical", 652);
		mySqlCommand.Parameters.AddWithValue("@weaponRaw", 13);
		mySqlCommand.Parameters.AddWithValue("@medicalRaw", 648);
		mySqlCommand.Parameters.AddWithValue("@technicalRaw", 649);
		return mySqlCommand;
	}

	private static async Task<HashSet<string>> ReadSavedCargoAsync(int requestId)
	{
		using MySqlCommand command = SavedCargoCommand("SELECT data_id FROM items_data WHERE (item_data=@tag OR item_data=@airTag OR item_data LIKE @wrappedTag OR item_data LIKE @wrappedAirTag) AND item_count>0 AND item_id IN (@weapon,@medical,@technical,@weaponRaw,@medicalRaw,@technicalRaw) UNION SELECT '' FROM item_drops WHERE (item_data=@tag OR item_data=@airTag OR item_data LIKE @wrappedTag OR item_data LIKE @wrappedAirTag) AND item_count>0 AND item_id IN (@weapon,@medical,@technical,@weaponRaw,@medicalRaw,@technicalRaw) AND status='ground' AND expires_at>@now", requestId);
		command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
		using DataTable dataTable = await MySQL.QueryReadAsync(command, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
		if (dataTable == null)
		{
			throw new InvalidOperationException($"Supply cargo query failed request={requestId}");
		}
		return (from DataRow row in dataTable.Rows
			select row[0]?.ToString() ?? "").ToHashSet(StringComparer.Ordinal);
	}

	private static void RecoverSavedVehicles(int requestId, HashSet<string> cargo)
	{
		foreach (ExtVehicle item in VehicleWorldSnapshotCache.CaptureGeneration().Vehicles)
		{
			if (item == null || !item.Exists)
			{
				continue;
			}
			VehicleLocalData vehicleLocalData = item.GetVehicleLocalData();
			if (vehicleLocalData != null && cargo.Contains(VehicleManager.GetVehicleToInventory(vehicleLocalData.NumberPlate ?? item.NumberPlate)))
			{
				if (MaterialCargoTransfer.IsTransport(item))
				{
					NeptuneEvo.Fractions.SupplyCombat.Repository.RecoverVehicle(item, requestId);
				}
				NeptuneEvo.Jobs.Postavka.Repository.UpdateMaterialCountInVehicle(item);
			}
		}
	}

	private static void RestoreDelivery(SupplyRequestEntry request, HashSet<string> cargo)
	{
		lock (PostavkaLock)
		{
			ActiveRequestId = request.Id;
			Phase = ((request.IssuedBoxes < request.MaterialAmount / 500) ? SupplyDeliveryPhase.Pier : SupplyDeliveryPhase.Transport);
		}
		RecoverSavedVehicles(request.Id, cargo);
		if (Phase == SupplyDeliveryPhase.Pier)
		{
			SpawnApprovedDelivery(request);
		}
		else
		{
			OnTransportPhaseComplete(request.Id);
		}
		Log.Write($"RecoverActiveDelivery: restored request #{request.Id}, cargoBags={cargo.Count}, phase={GetRuntimePhase()}");
	}

	public static void OnForceCancelled(string reason)
	{
		DateTime completedAt = ServerTime.NowMsk;
		int requestId;
		lock (PostavkaLock)
		{
			requestId = ActiveRequestId;
			ActiveRequestId = 0;
			Phase = SupplyDeliveryPhase.Idle;
		}
		ContainerSpawn.GlobalVariables.ForceStopPostavka();
		if (requestId <= 0)
		{
			return;
		}
		string trimmedReason = (string.IsNullOrWhiteSpace(reason) ? "Принудительно завершено" : reason.Trim());
		if (trimmedReason.Length > 128)
		{
			trimmedReason = trimmedReason.Substring(0, 128);
		}
		EconomyGrants.ScheduleCharacterCredit($"supply:status:{requestId}:cancelled", async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				return await SetStatusAsync(requestId, "cancelled", trimmedReason, completedAt).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, new DurableWorkOptions
		{
			MaxAttempts = int.MaxValue
		});
		Log.Write($"Supply request #{requestId} force-cancelled: {trimmedReason}");
	}

	private static async Task RestoreScheduledAsync()
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE status='scheduled' AND source_called_at IS NOT NULL AND scheduled_at IS NOT NULL");
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null)
			{
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				if (row == null)
				{
					continue;
				}
				SupplyRequestEntry supplyRequestEntry = MapRow(row);
				if (supplyRequestEntry.ScheduledAt.HasValue)
				{
					if (supplyRequestEntry.ScheduledAt <= ServerTime.NowMsk)
					{
						ExecuteScheduled(supplyRequestEntry.Id);
					}
					else
					{
						ScheduleDelivery(supplyRequestEntry);
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RestoreScheduledAsync: {arg}");
		}
	}

	private static async Task RecoverActiveDeliveryAsync()
	{
		_ = 4;
		try
		{
			List<ExtVehicle> postavkaVehicles = await Trigger.RunOnMainThreadAsync(() => NeptuneEvo.Fractions.SupplyCombat.Repository.CollectPostavkaVehicles(), "RecoverActiveDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1569);
			SupplyRequestEntry request = await GetLatestScheduledRequestAsync();
			if (request == null)
			{
				if (postavkaVehicles.Count != 0)
				{
					Log.Write($"RecoverActiveDelivery: {postavkaVehicles.Count} postavka vehicle(s) without scheduled request — clearing flags");
					await Trigger.RunOnMainThreadAsync(() =>
					{
						NeptuneEvo.Fractions.SupplyCombat.Repository.ClearPostavkaFlags(postavkaVehicles);
					}, "RecoverActiveDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1576);
				}
			}
			else if (request.IssuedBoxes != 0 || postavkaVehicles.Count != 0)
			{
				HashSet<string> savedCargo = await ReadSavedCargoAsync(request.Id).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					RestoreDelivery(request, savedCargo);
				}, "RecoverActiveDeliveryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1582);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RecoverActiveDeliveryAsync: {arg}");
		}
	}

	private static async Task<SupplyRequestEntry?> GetLatestScheduledRequestAsync()
	{
		try
		{
			using MySqlCommand cmd = new MySqlCommand("SELECT id, requester_fraction_id, requester_uuid, requester_name, material_amount, material_type, payment_amount, issued_boxes, delivered_amount, seized_amount, lost_amount, source_called_at, status, created_at, scheduled_at, approved_by_fraction_id, approved_by_uuid, approved_by_name, approved_at, reject_reason FROM fraction_supply_requests WHERE status='scheduled' AND source_called_at IS NOT NULL AND issued_boxes<material_amount/500 AND (scheduled_at<=@now OR issued_boxes>0) ORDER BY (issued_boxes>0) DESC,scheduled_at,id LIMIT 1");
			cmd.Parameters.AddWithValue("@now", ServerTime.NowMsk);
			using DataTable dataTable = await MySQL.QueryReadAsync(cmd, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return null;
			}
			return MapRow(dataTable.Rows[0]);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return null;
		}
	}

	private static void SendApprovedNotifications(SupplyRequestEntry request)
	{
		if (!request.ScheduledAt.HasValue)
		{
			return;
		}
		string fractionDisplayName = GetFractionDisplayName(request.RequesterFractionId);
		string msg = $"!{{#F08080}}[F] Заказ #{request.Id} для {fractionDisplayName} оплачен. SANG может вызвать материалы на точку погрузки.";
		RunOnMainThread(() =>
		{
			Manager.sendFractionMessage(request.RequesterFractionId, msg, inChat: true);
			if (request.ApprovedByFractionId.HasValue)
			{
				Manager.sendFractionMessage(request.ApprovedByFractionId.Value, msg, inChat: true);
			}
			if (request.ApprovedByFractionId != 14)
			{
				Manager.sendFractionMessage(14, msg, inChat: true);
			}
		});
	}

	private static void NotifyOnlineApprovers(string text)
	{
		RunOnMainThread(() =>
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!(player == null) && player.IsCharacterData())
				{
					FractionData fractionData = player.GetFractionData();
					FractionMemberData fractionMemberData = player.GetFractionMemberData();
					if (fractionData != null && fractionMemberData != null && CanApprove(fractionData, fractionMemberData.Rank))
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, text, 8000);
					}
				}
			}
		});
	}

	private static string GetSafePlayerName(ExtPlayer player)
	{
		string name = player.GetName();
		if (!string.IsNullOrWhiteSpace(name))
		{
			return name;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return "Unknown";
		}
		return characterData.FirstName + "_" + characterData.LastName;
	}

	private static void RunOnMainThread(Action action)
	{
		if (action != null)
		{
			if (Trigger.IsOnMainThread)
			{
				action();
			}
			else
			{
				Trigger.RunOnMainThreadAsync(action, "RunOnMainThread", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\SupplyRequests\\Repository.cs", 1676).GetAwaiter().GetResult();
			}
		}
	}

	private static bool TryParseScheduledAt(string? raw, out DateTime result, out string? error)
	{
		return ServerTime.TryParseMskWall(raw, out result, out error);
	}
}
