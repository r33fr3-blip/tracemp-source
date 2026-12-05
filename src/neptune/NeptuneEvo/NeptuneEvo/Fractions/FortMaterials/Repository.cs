using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using GTANetworkMethods;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Core.ClientEventHandlers;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Drop;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.FortMaterials;

public class Repository : Script
{
	private sealed class GateHack
	{
		public int Id;

		public Vector3 Position = new Vector3();

		public string[] Keys = Array.Empty<string>();

		public DateTime OpenUntil;

		public bool Pending;
	}

	private sealed class GateProjection
	{
		public int Id;

		public DateTime Until;
	}

	public sealed class Point
	{
		public int Id;

		public string Type;

		public Vector3 Position;

		public int Capacity;

		public int Batch;

		public int Remaining;

		public int Actor;

		public int CaptureUuid;

		public DateTime? CaptureUntil;

		public DateTime? RefreshAt;

		public bool Captured;

		public bool Pending;

		public bool Alerted;

		public GTANetworkAPI.Object? BeaconObject;

		public Point(int id, string type, Vector3 position, int capacity, int batch)
		{
			Id = id;
			Type = type;
			Position = position;
			Capacity = capacity;
			Batch = batch;
		}
	}

	private sealed class RadioAttempt
	{
		public ExtPlayer Player;

		public int Generation;

		public int Actor;

		public int ToolId;

		public short ToolSlot;

		public DateTime Started;

		public bool Repair;

		public string Token = Guid.NewGuid().ToString("N");

		public int[] Positions = Array.Empty<int>();

		public int Column;

		public int Round;

		public int Mistakes;

		public DateTime RevealUntil;

		public HashSet<(int, int, int)> Rejected = new HashSet<(int, int, int)>();
	}

	private static readonly GateHack[] GateHacks = new GateHack[2]
	{
		new GateHack
		{
			Id = 1,
			Position = new Vector3(-1564.167, 2756.7166, 17.9568),
			Keys = new string[2] { "army_1", "army_2" }
		},
		new GateHack
		{
			Id = 2,
			Position = new Vector3(-2324.3076, 3411.4285, 30.5267),
			Keys = new string[2] { "army_3", "army_4" }
		}
	};

	public static readonly Point[] Points = new Point[5]
	{
		new Point(1, "technical", new Vector3(-2455.125, 2984.84, 32.81), 20000, 250),
		new Point(2, "technical", new Vector3(-2120.683, 2834.899, 32.809), 20000, 250),
		new Point(3, "weapon", new Vector3(-1804.889, 3100.663, 32.841), 17000, 200),
		new Point(4, "weapon", new Vector3(-2193.872, 3306.08, 32.815), 17000, 200),
		new Point(5, "medical", new Vector3(-2429.2, 3306.082, 32.977), 17000, 200)
	};

	public static readonly Vector3 RadioPosition = new Vector3(-2501.573, 3303.124, 91.964);

	private static readonly nLog Log = new nLog("Fractions.FortMaterials");

	private static readonly HashSet<int> Visible = new HashSet<int>();

	private static readonly ConcurrentDictionary<int, int> TrackedCalls = new ConcurrentDictionary<int, int>();

	private static readonly Dictionary<int, (long Generation, string Json)> Snapshots = new Dictionary<int, (long, string)>();

	private static string window = "";

	private static bool loading;

	private static bool radioPending;

	private static DateTime radioDisabledUntil;

	private static RadioAttempt? radioAttempt;

	public const int CaptureSeconds = 600;

	public const float CaptureRadius = 150f;

	public static bool IsActive
	{
		get
		{
			if (window.Length > 0)
			{
				return window == Window(ServerTime.NowMsk);
			}
			return false;
		}
	}

	private static int MinimumParticipants => Math.Clamp(Main.ServerSettings.FortMinimumRaidParticipants, 1, 100);

	private static void StartGateHacks()
	{
		EconomyEffects.Register("fort:gate_open:", async (string? payload) =>
		{
			GateProjection state = JsonConvert.DeserializeObject<GateProjection>(payload ?? "") ?? throw new InvalidOperationException("Invalid gate projection");
			await Trigger.RunOnMainThreadAsync(() =>
			{
				ProjectGate(state);
			}, "StartGateHacks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\FortGateHack.cs", 42).ConfigureAwait(continueOnCapturedContext: false);
		});
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				using MySqlCommand command = new MySqlCommand("SELECT gate_id,open_until FROM fort_gate_hacks WHERE open_until>@now");
				command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
				using DataTable rows = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (rows == null)
				{
					throw new InvalidOperationException("Gate state load failed");
				}
				foreach (DataRow item in rows.Rows.Cast<DataRow>())
				{
					GateProjection state = new GateProjection
					{
						Id = Convert.ToInt32(item[0]),
						Until = Convert.ToDateTime(item[1])
					};
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ProjectGate(state);
					}, ct, "StartGateHacks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\FortGateHack.cs", 54).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "StartGateHacks", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\FortGateHack.cs", 44);
	}

	private static void ProjectGate(GateProjection state)
	{
		GateHack gateHack = GateHacks.FirstOrDefault((GateHack gate) => gate.Id == state.Id) ?? throw new InvalidOperationException("Unknown gate");
		int num = (int)Math.Ceiling((state.Until - ServerTime.NowMsk).TotalSeconds);
		if (num > 0)
		{
			if (!Doors.ForceGateOpen(gateHack.Keys, num))
			{
				throw new InvalidOperationException("Gate projection unavailable");
			}
			gateHack.OpenUntil = state.Until;
		}
	}

	[Interaction(ColShapeEnums.FortGateHack, false, false)]
	public static void InteractGate(ExtPlayer player, int index)
	{
		FortBattleRoster.Update();
		GateHack gate = GateHacks.FirstOrDefault((GateHack gateHack) => gateHack.Id == index);
		if (gate == null || !CanRaid(player) || gate.Pending || gate.OpenUntil > ServerTime.NowMsk || !IsActive || player.Position.DistanceTo(gate.Position) > 2f || WorkToolHandLogic.IsHandsBusy(player))
		{
			return;
		}
		ItemStruct itemStruct = new ItemId[2]
		{
			ItemId.WireCutters,
			ItemId.SteelMultitool
		}.Select((ItemId item) => NeptuneEvo.Chars.Repository.isItem(player, "inventory", item)).FirstOrDefault((ItemStruct tool) => tool?.Item != null && !tool.Item.Locked && (!int.TryParse(tool.Item.Data, out var result2) || result2 > 0));
		if (itemStruct?.Item == null || itemStruct.Item.Locked || (int.TryParse(itemStruct.Item.Data, out var result) && result <= 0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужны исправные кусачки или стальной мультитул", 4000);
			return;
		}
		int uuid = player.GetUUID();
		int playerId = player.Value;
		int generation = player.GetSessionData().SessionGeneration;
		ItemId type = itemStruct.Item.ItemId;
		int id = itemStruct.Item.SqlId;
		ulong version = itemStruct.Item.LedgerRowVersion;
		short slot = (short)itemStruct.Index;
		string operation = $"fort:gate:{index}:{uuid}:{Guid.NewGuid():N}";
		gate.Pending = true;
		Trigger.PlayTimedUseAnimation(player, "anim@heists@humane_labs@emp@hack_door", "hack_loop", 49, 10000, () =>
		{
			EconomyGrants.ScheduleCharacterCredit(operation, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					InventoryDomainService.ExecuteResult result2 = await InventoryDomainService.ExecuteAsync(operation, "fort_gate_hack", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && CanRaid(player2) && IsActive && gate.OpenUntil <= ServerTime.NowMsk && player2.Position.DistanceTo(gate.Position) <= 2f, ct, "InteractGate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\FortGateHack.cs", 94).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "fort_gate_hacks").ConfigureAwait(continueOnCapturedContext: false);
						using MySqlCommand seed = new MySqlCommand("INSERT IGNORE INTO fort_gate_hacks(gate_id) VALUES(@id)", connection, tx);
						seed.Parameters.AddWithValue("@id", index);
						await seed.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						using MySqlCommand reserve = new MySqlCommand("UPDATE fort_gate_hacks SET open_until=@until WHERE gate_id=@id AND (open_until IS NULL OR open_until<=@now)", connection, tx);
						reserve.Parameters.AddWithValue("@id", index);
						reserve.Parameters.AddWithValue("@now", ServerTime.NowMsk);
						DateTime until = ServerTime.NowMsk.AddMinutes(15.0);
						reserve.Parameters.AddWithValue("@until", until);
						if (await reserve.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{uuid}", "inventory").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						ItemLedger.SlotSnap slotSnap = rows.FirstOrDefault((ItemLedger.SlotSnap row) => row.AutoId == id && row.RowVersion == version && row.SlotId == slot && row.ItemId == (short)type && usable.Contains(row.AutoId));
						if (slotSnap == null)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						int num = (int.TryParse(slotSnap.Data, out var result3) ? Math.Clamp(result3, 0, 100) : 100);
						if (num <= 0)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:broken_tool");
						}
						List<ItemLedger.MutationSnap> snaps;
						if (num <= 20)
						{
							ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, $"char_{uuid}", "inventory", slot, 1).ConfigureAwait(continueOnCapturedContext: false);
							if (!ledgerResult.Ok)
							{
								return (Snaps: ledgerResult.Snaps, ResultJson: "fail:stale_slot");
							}
							snaps = ledgerResult.Snaps;
						}
						else
						{
							snaps = await ItemLedger.UpdateDataInSlotAsync(connection, tx, $"char_{uuid}", "inventory", slot, (num - 20).ToString()).ConfigureAwait(continueOnCapturedContext: false);
						}
						await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "fort_gate_hack", "fort:gate_open:" + operation, JsonConvert.SerializeObject(new GateProjection
						{
							Id = index,
							Until = until
						})).ConfigureAwait(continueOnCapturedContext: false);
						return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
					}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!result2.Ok && !FractionCraftService.IsTerminalFailure(result2.Error) && result2.Error != "broken_tool")
					{
						return false;
					}
					if (result2.Ok)
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result2.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						gate.Pending = false;
						bool ok = result2.Ok;
						if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2))
						{
							Notify.Send(player2, (!ok) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, ok ? "КПП разблокирован на 15 минут" : "Взлом КПП отменён", 4000);
						}
					}, ct, "InteractGate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\FortGateHack.cs", 123).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = uuid,
				MaxAttempts = int.MaxValue
			});
		}, null, skipPlayIfInVehicle: false, () =>
		{
			gate.Pending = false;
		});
	}

	private static bool CanUseRadar(ExtPlayer player, DateTime now)
	{
		bool flag = player.Dimension == 0 && radioDisabledUntil <= now;
		if (flag)
		{
			bool flag2;
			switch (player.GetFractionId())
			{
			case 7:
			case 9:
			case 14:
			case 18:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	public static string Window(DateTime now)
	{
		if (now.DayOfWeek != DayOfWeek.Monday && now.DayOfWeek != DayOfWeek.Wednesday && now.DayOfWeek != DayOfWeek.Friday && now.DayOfWeek != DayOfWeek.Saturday)
		{
			return "";
		}
		double totalHours = now.TimeOfDay.TotalHours;
		if (!(totalHours >= 17.0) || !(totalHours < 19.0))
		{
			if (!(totalHours >= 20.0) || !(totalHours < 23.0))
			{
				return "";
			}
			return $"{now:yyyyMMdd}:1";
		}
		return $"{now:yyyyMMdd}:0";
	}

	private static bool Alive(ExtPlayer player)
	{
		if (player.Exists && player.Dimension == 0 && !player.IsInVehicle)
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.IsConnect && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.DemorganTime == 0)
				{
					return characterData.ArrestTime == 0;
				}
				return false;
			}
		}
		return false;
	}

	internal static bool CanRaid(ExtPlayer player)
	{
		if (Alive(player))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.IsFortParticipant && !sessionData.IsFortPassive && MaterialSupplyRules.CanParticipate(player))
			{
				if (!MaterialSupplyRules.IsGang(player.GetFractionId()))
				{
					if (MaterialSupplyRules.SupplyActor(player) < 0)
					{
						OrganizationData organizationData = player.GetOrganizationData();
						if (organizationData != null)
						{
							return MaterialPerks.CanAttack(organizationData);
						}
					}
					return false;
				}
				return true;
			}
		}
		return false;
	}

	public static void OnPlayerDeath(ExtPlayer victim, ExtPlayer? killer)
	{
		if (killer == null || killer == victim || !killer.Exists || !victim.Exists || killer.GetFractionId() != 14 || !FortBattleRoster.IsParticipant(killer, 1) || !FortBattleRoster.IsParticipant(victim, 2))
		{
			return;
		}
		SessionData sessionData = killer.GetSessionData();
		if (sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying)
		{
			SessionData sessionData2 = victim.GetSessionData();
			if (sessionData2 != null)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(killer, "kill_fort_crime", 1, $"fort:{window}:{victim.GetUUID()}:{sessionData2.SessionGeneration}:{sessionData2.DeathData.DeathEpoch}");
			}
		}
	}

	private static ItemId Beacon(string type)
	{
		if (!(type == "technical"))
		{
			if (!(type == "medical"))
			{
				return ItemId.MilitaryBeaconGreen;
			}
			return ItemId.MilitaryBeaconRed;
		}
		return ItemId.MilitaryBeaconBlue;
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.FortMaterials.Repository.Start", Start))
		{
			StartGateHacks();
			GateHack[] gateHacks = GateHacks;
			foreach (GateHack gateHack in gateHacks)
			{
				CustomColShape.CreateCylinderColShape(gateHack.Position, 2f, 3f, 0u, ColShapeEnums.FortGateHack, gateHack.Id);
				NAPI.Object.CreateObject(NAPI.Util.GetHashKey("m23_2_prop_m32_lever_box_01a"), gateHack.Position, new Vector3(0.0, 0.0, (gateHack.Id == 1) ? 138.8976 : 324.5669), byte.MaxValue, 0u);
			}
			Point[] points = Points;
			foreach (Point point in points)
			{
				CustomColShape.CreateCylinderColShape(point.Position, 3.5f, 4f, 0u, ColShapeEnums.FortMaterial, point.Id);
			}
			CustomColShape.CreateCylinderColShape(RadioPosition, 3f, 4f, 0u, ColShapeEnums.FortRadio);
			Timers.Start("fortMaterialTick", 1000, Tick, isnapitask: true);
			LoadRadio();
			Tick();
		}
	}

	private static void LoadRadio()
	{
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				using MySqlCommand command = new MySqlCommand("SELECT disabled_until FROM fort_material_radio WHERE id=1");
				using DataTable rows = await MySQL.QueryReadAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
				DateTime until = ((rows != null && rows.Rows.Count > 0 && rows.Rows[0][0] != DBNull.Value) ? Convert.ToDateTime(rows.Rows[0][0]) : DateTime.MinValue);
				await Trigger.RunOnMainThreadAsync(() => radioDisabledUntil = until, ct, "LoadRadio", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 151).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadRadio", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 145);
	}

	private static void Load(string session)
	{
		if (!loading)
		{
			loading = true;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					try
					{
						_ = 2;
						try
						{
							Point[] points = Points;
							foreach (Point point in points)
							{
								using MySqlCommand seed = new MySqlCommand("INSERT INTO fort_material_points(point_id,session_key,remaining) VALUES(@id,@session,@stock) ON DUPLICATE KEY UPDATE remaining=IF(session_key=@session,remaining,@stock),actor=IF(session_key=@session,actor,0),capture_uuid=IF(session_key=@session,capture_uuid,0),capture_until=IF(session_key=@session,capture_until,NULL),captured=IF(session_key=@session,captured,0),refresh_at=IF(session_key=@session,refresh_at,NULL),session_key=@session");
								seed.Parameters.AddWithValue("@id", point.Id);
								seed.Parameters.AddWithValue("@session", session);
								seed.Parameters.AddWithValue("@stock", point.Capacity);
								await MySQL.QueryAsyncAffected(seed, ct).ConfigureAwait(continueOnCapturedContext: false);
							}
							using MySqlCommand read = new MySqlCommand("SELECT point_id,remaining,actor,capture_uuid,capture_until,captured,refresh_at FROM fort_material_points WHERE session_key=@session");
							read.Parameters.AddWithValue("@session", session);
							using DataTable rows = await MySQL.QueryReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
							if (rows == null || rows.Rows.Count != Points.Length)
							{
								throw new InvalidOperationException("Fort stock load failed");
							}
							(int Id, int Remaining, int Actor, int Uuid, DateTime? Until, bool Captured, DateTime? RefreshAt)[] states = (from DataRow row in rows.Rows
								select (Id: Convert.ToInt32(row[0]), Remaining: Convert.ToInt32(row[1]), Actor: Convert.ToInt32(row[2]), Uuid: Convert.ToInt32(row[3]), Until: (row[4] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row[4])), Captured: Convert.ToBoolean(row[5]), RefreshAt: (row[6] == DBNull.Value) ? ((DateTime?)null) : new DateTime?(Convert.ToDateTime(row[6])))).ToArray();
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (!(Window(ServerTime.NowMsk) != session))
								{
									(int, int, int, int, DateTime?, bool, DateTime?)[] array = states;
									for (int j = 0; j < array.Length; j++)
									{
										(int Id, int Remaining, int Actor, int Uuid, DateTime? Until, bool Captured, DateTime? RefreshAt) state = array[j];
										Point point2 = Points.First((Point p) => p.Id == state.Id);
										point2.Remaining = state.Remaining;
										point2.Actor = state.Actor;
										point2.CaptureUuid = state.Uuid;
										point2.CaptureUntil = state.Until;
										point2.Captured = state.Captured;
										point2.RefreshAt = state.RefreshAt;
									}
									window = session;
								}
							}, ct, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 177).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"Load failed: {arg}");
						}
					}
					finally
					{
						await Trigger.RunOnMainThreadAsync(() => loading = false, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 190).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 159) != TaskQueueAdmitResult.Accepted)
			{
				loading = false;
			}
		}
	}

	private static void Tick()
	{
		try
		{
			DateTime now = ServerTime.NowMsk;
			string text = Window(now);
			FortBattleRoster.Update();
			KeyValuePair<int, int>[] array = TrackedCalls.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<int, int> tracker = array[i];
				if (!IsActive || !Points.Any((Point point3) => point3.Id == tracker.Value && (point3.CaptureUuid > 0 || point3.Captured)))
				{
					TrackedCalls.TryRemove(tracker.Key, out var _);
				}
			}
			if (text.Length > 0 && window != text)
			{
				Load(text);
			}
			foreach (Point item in Points.Where((Point p) => p.Captured && !p.Pending && p.RefreshAt <= now))
			{
				if (text.Length > 0 && text == window)
				{
					RefreshPoint(item);
				}
			}
			foreach (Point point in Points.Where((Point p) => p.CaptureUuid > 0 && !p.Pending))
			{
				bool flag = text == window && text.Length > 0 && NeptuneEvo.Character.Repository.GetPlayers().Any((ExtPlayer p) => CanRaid(p) && MaterialSupplyRules.SupplyActor(p) == point.Actor && p.Position.DistanceTo(point.Position) <= 150f);
				if (!flag || !point.CaptureUntil.HasValue || point.CaptureUntil <= now)
				{
					FinishCapture(point, flag);
				}
				else if (!point.Alerted)
				{
					point.Alerted = true;
					Alert(point);
				}
			}
			RadioAttempt radioAttempt = Repository.radioAttempt;
			if (radioAttempt != null && (!Alive(radioAttempt.Player) || radioAttempt.Player.GetSessionData()?.SessionGeneration != radioAttempt.Generation || radioAttempt.Player.Position.DistanceTo(RadioPosition) > 3f || (now - radioAttempt.Started).TotalSeconds > 240.0))
			{
				FinishRadio(radioAttempt.Player, success: false);
			}
			Point[] points = Points;
			foreach (Point point2 in points)
			{
				if (text == window && text.Length > 0 && (point2.CaptureUuid > 0 || point2.Captured))
				{
					if (point2.BeaconObject == null || !point2.BeaconObject.Exists)
					{
						ref GTANetworkAPI.Object? beaconObject = ref point2.BeaconObject;
						GTANetworkMethods.Object obj = NAPI.Object;
						Util util = NAPI.Util;
						string input;
						if (point2.Type == "technical")
						{
							input = "mj_air_lamp_blue";
						}
						else
						{
							input = ((point2.Type == "medical") ? "mj_air_lamp_red" : "mj_air_lamp_green");
						}
						beaconObject = obj.CreateObject(util.GetHashKey(input), point2.Position, new Vector3(), byte.MaxValue, 0u);
					}
					continue;
				}
				GTANetworkAPI.Object? beaconObject2 = point2.BeaconObject;
				if ((object)beaconObject2 != null && beaconObject2.Exists)
				{
					point2.BeaconObject.Delete();
					point2.BeaconObject = null;
				}
			}
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				int value2 = player.Value;
				bool flag2 = player.Dimension == 0 && IsActive && radioDisabledUntil <= now && new int[4] { 7, 9, 14, 18 }.Contains(player.GetFractionId()) && Points.Any((Point point3) => point3.Alerted && (point3.CaptureUuid > 0 || point3.Captured));
				bool flag3 = player.Dimension == 0 && player.Position.DistanceTo(new Vector3(-2200f, 3100f, 33f)) < 1100f;
				bool flag4 = CanUseRadar(player, now);
				if (flag3 | flag2 | flag4)
				{
					Visible.Add(value2);
					Send(player, text.Length > 0 && text == window, !flag3);
				}
				else if (Visible.Remove(value2))
				{
					Send(player, active: false);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Tick failed: {arg}");
		}
	}

	private static void Send(ExtPlayer player, bool active, bool remote = false)
	{
		bool flag = CanUseRadar(player, ServerTime.NowMsk);
		bool active2 = active;
		object[] responders;
		if (!(TrackedCalls.TryGetValue(player.GetUUID(), out var call) & active) || !(radioDisabledUntil <= ServerTime.NowMsk))
		{
			responders = Array.Empty<object>();
		}
		else
		{
			object[] array = (from p in (from p in NeptuneEvo.Character.Repository.GetPlayers()
					where p.Exists && p.Dimension == 0 && p != player && TrackedCalls.TryGetValue(p.GetUUID(), out var value2) && value2 == call
					select p).Take(100)
				select new
				{
					id = 100000 + p.Value,
					x = p.Position.X,
					y = p.Position.Y,
					z = p.Position.Z,
					title = p.Name.Replace('_', ' '),
					color = 3
				}).ToArray();
			responders = array;
		}
		object[] gates;
		if (!active)
		{
			gates = Array.Empty<object>();
		}
		else
		{
			object[] array = GateHacks.Select((GateHack gate) => new
			{
				id = gate.Id,
				x = gate.Position.X,
				y = gate.Position.Y,
				z = gate.Position.Z,
				open = (gate.OpenUntil > ServerTime.NowMsk)
			}).ToArray();
			gates = array;
		}
		bool radarActive = flag;
		object[] aircraft;
		if (!flag)
		{
			aircraft = Array.Empty<object>();
		}
		else
		{
			object[] array = VehicleWorldSnapshotCache.CaptureGeneration().Vehicles.Where((ExtVehicle v) => v.Exists && v.Dimension == 0 && v.Class == 15 && v.Position.DistanceTo(RadioPosition) <= 1500f).Take(100).Select((ExtVehicle v) =>
			{
				int value2 = v.Value;
				float x = v.Position.X;
				float y = v.Position.Y;
				float z = v.Position.Z;
				string title = v.DisplayName + " [" + v.NumberPlate + "]";
				VehicleLocalData vehicleLocalData = v.GetVehicleLocalData();
				return new
				{
					id = value2,
					x = x,
					y = y,
					z = z,
					title = title,
					color = ((vehicleLocalData == null || !NeptuneEvo.Fractions.SupplyRequests.Repository.IsGovFraction(vehicleLocalData.Fraction)) ? 1 : 3)
				};
			})
				.ToArray();
			aircraft = array;
		}
		var radio = new
		{
			x = RadioPosition.X,
			y = RadioPosition.Y,
			z = RadioPosition.Z,
			disabled = (radioDisabledUntil > ServerTime.NowMsk)
		};
		object[] points;
		if (!active)
		{
			points = Array.Empty<object>();
		}
		else
		{
			object[] array = (from p in Points
				where !remote || (p.Alerted && (p.CaptureUuid > 0 || p.Captured))
				select new
				{
					id = p.Id,
					type = p.Type,
					x = p.Position.X,
					y = p.Position.Y,
					z = p.Position.Z,
					remaining = p.Remaining,
					capturing = (p.CaptureUuid > 0),
					radius = 150f,
					seconds = (p.CaptureUntil.HasValue ? Math.Max(0, (int)(p.CaptureUntil.Value - ServerTime.NowMsk).TotalSeconds) : 0),
					mine = (p.Actor != 0 && p.Actor == MaterialSupplyRules.SupplyActor(player)),
					captured = p.Captured,
					longRange = (p.Alerted && radioDisabledUntil <= ServerTime.NowMsk && new int[4] { 7, 9, 14, 18 }.Contains(player.GetFractionId()))
				}).ToArray();
			points = array;
		}
		string text = JsonConvert.SerializeObject(new
		{
			active = active2,
			responders = responders,
			gates = gates,
			radarActive = radarActive,
			aircraft = aircraft,
			radio = radio,
			points = points
		});
		int num = player.GetSessionData()?.SessionGeneration ?? 0;
		if (flag || !Snapshots.TryGetValue(player.Value, out (long, string) value) || value.Item1 != num || !(value.Item2 == text))
		{
			Snapshots[player.Value] = (num, text);
			ClientEvents.client_fortMaterials_state(player, text);
		}
	}

	public static void UseBeacon(ExtPlayer player, ItemId beacon)
	{
		Point point = Points.FirstOrDefault((Point point2) => player.Dimension == 0 && player.Position.DistanceTo(point2.Position) <= 3.5f && Beacon(point2.Type) == beacon);
		if (point == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Подойдите к точке Форта с соответствующим типом материалов", 4000);
		}
		else
		{
			Interact(player, point.Id);
		}
	}

	public static bool TryInteract(ExtPlayer player)
	{
		FortBattleRoster.Update();
		if (player.Dimension != 0 || player.IsInVehicle)
		{
			return false;
		}
		GateHack gateHack = GateHacks.FirstOrDefault((GateHack gate) => player.Position.DistanceTo(gate.Position) <= 2f);
		if (gateHack != null)
		{
			InteractGate(player, gateHack.Id);
			return true;
		}
		if (player.Position.DistanceTo(RadioPosition) <= 3f)
		{
			InteractRadio(player);
			return true;
		}
		if (!CanRaid(player) || MaterialCarryService.HasCarry(player))
		{
			return false;
		}
		Point point = Points.FirstOrDefault((Point p) => player.Position.DistanceTo(p.Position) <= 3.5f);
		if (point == null)
		{
			return false;
		}
		Interact(player, point.Id);
		return true;
	}

	[Interaction(ColShapeEnums.FortMaterial, false, false)]
	public static void Interact(ExtPlayer player, int index)
	{
		FortBattleRoster.Update();
		Point point = Points.FirstOrDefault((Point p) => p.Id == index);
		if (point == null || !CanRaid(player) || player.Position.DistanceTo(point.Position) > 3.5f)
		{
			return;
		}
		string session = Window(ServerTime.NowMsk);
		if (session.Length == 0 || session != window)
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Нападение на Форт доступно Пн/Ср/Пт/Сб с 17:00 до 19:00 и с 20:00 до 23:00 МСК", 6000);
		}
		else
		{
			if (point.Pending || MaterialCarryService.HasCarry(player))
			{
				return;
			}
			int actor = MaterialSupplyRules.SupplyActor(player);
			if (point.Captured)
			{
				if (point.Actor != actor || point.Remaining < point.Batch)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Точка недоступна вашей организации или материалы закончились", 4000);
				}
				else
				{
					Take(player, point, actor, session);
				}
				return;
			}
			if (point.CaptureUuid > 0)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Точка уже захватывается", 4000);
				return;
			}
			if (Enumerable.Count(NeptuneEvo.Character.Repository.GetPlayers(), (ExtPlayer p) => CanRaid(p) && MaterialSupplyRules.SupplyActor(p) == actor && p.Position.DistanceTo(point.Position) <= 150f) < MinimumParticipants)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Для начала захвата нужны {MinimumParticipants} участников вашей организации рядом с точкой", 5000);
				return;
			}
			ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", Beacon(point.Type));
			if (itemStruct?.Item == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужен военный маячок соответствующего типа материалов", 4000);
				return;
			}
			point.Pending = true;
			int uuid = player.GetUUID();
			int playerId = player.Value;
			int generation = player.GetSessionData().SessionGeneration;
			int toolId = itemStruct.Item.SqlId;
			ulong toolVersion = itemStruct.Item.LedgerRowVersion;
			short slot = (short)itemStruct.Index;
			DateTime until = ServerTime.NowMsk.AddSeconds(600.0);
			string key = $"fort:capture:{uuid}:{Guid.NewGuid():N}";
			bool finalized = false;
			EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "fort_capture", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
					{
						if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && CanRaid(player2) && MaterialSupplyRules.SupplyActor(player2) == actor && Window(ServerTime.NowMsk) == session && player2.Position.DistanceTo(point.Position) <= 3.5f && Enumerable.Count(NeptuneEvo.Character.Repository.GetPlayers(), (ExtPlayer p) => CanRaid(p) && MaterialSupplyRules.SupplyActor(p) == actor && p.Position.DistanceTo(point.Position) <= 150f) >= MinimumParticipants, ct, "Interact", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 323).ConfigureAwait(continueOnCapturedContext: false)))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						await SqlTransactionTables.RequireInnoDbAsync(connection, tx, ct, "fort_material_points", "fort_material_attacks").ConfigureAwait(continueOnCapturedContext: false);
						bool flag = actor < 0;
						if (flag)
						{
							flag = !(await Trigger.RunOnMainThreadAsync(() =>
							{
								OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(-actor);
								return organizationData != null && MaterialPerks.HasMansion(organizationData);
							}, ct, "Interact", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 328).ConfigureAwait(continueOnCapturedContext: false));
						}
						if (flag)
						{
							using MySqlCommand members = new MySqlCommand("SELECT COUNT(*) FROM orgranks WHERE id=@id", connection, tx);
							members.Parameters.AddWithValue("@id", -actor);
							if (Convert.ToInt32(await members.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) < 50)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
						}
						using MySqlCommand seed = new MySqlCommand("INSERT IGNORE INTO fort_material_attacks(actor,raid_date) VALUES(@actor,@date)", connection, tx);
						seed.Parameters.AddWithValue("@actor", actor);
						seed.Parameters.AddWithValue("@date", ServerTime.NowMsk.Date);
						await seed.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
						DateTime now = ServerTime.NowMsk;
						int num = 0;
						int num2 = 0;
						DateTime? dateTime;
						using (MySqlCommand members = new MySqlCommand("SELECT attacks,last_attack_at,raid_points FROM fort_material_attacks WHERE actor=@actor AND raid_date=@date FOR UPDATE", connection, tx))
						{
							members.Parameters.AddWithValue("@actor", actor);
							members.Parameters.AddWithValue("@date", now.Date);
							using MySqlDataReader reader = await members.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							if (!(await reader.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:raid_limit");
							}
							num = reader.GetInt32(0);
							dateTime = (reader.IsDBNull(1) ? ((DateTime?)null) : new DateTime?(reader.GetDateTime(1)));
							num2 = reader.GetInt32(2);
						}
						bool flag2 = dateTime.HasValue && (now - dateTime.Value).TotalMinutes < 30.0;
						if (flag2 ? (num2 >= 2) : (num >= 2))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:raid_limit");
						}
						using MySqlCommand limit = new MySqlCommand("UPDATE fort_material_attacks SET attacks=@attacks,last_attack_at=@at,raid_points=@points WHERE actor=@actor AND raid_date=@date", connection, tx);
						limit.Parameters.AddWithValue("@actor", actor);
						limit.Parameters.AddWithValue("@date", now.Date);
						limit.Parameters.AddWithValue("@attacks", num + ((!flag2) ? 1 : 0));
						limit.Parameters.AddWithValue("@at", flag2 ? dateTime.Value : now);
						limit.Parameters.AddWithValue("@points", (!flag2) ? 1 : (num2 + 1));
						if (await limit.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:raid_limit");
						}
						until = ServerTime.NowMsk.AddSeconds(600.0);
						using MySqlCommand claim = new MySqlCommand("UPDATE fort_material_points SET actor=@actor,capture_uuid=@uuid,capture_until=@until WHERE point_id=@id AND session_key=@session AND capture_uuid=0 AND captured=0 AND remaining>0", connection, tx);
						claim.Parameters.AddWithValue("@actor", actor);
						claim.Parameters.AddWithValue("@uuid", uuid);
						claim.Parameters.AddWithValue("@until", until);
						claim.Parameters.AddWithValue("@id", point.Id);
						claim.Parameters.AddWithValue("@session", session);
						if (await claim.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
						}
						List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{uuid}", "inventory").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!rows.Any((ItemLedger.SlotSnap r) => usable.Contains(r.AutoId) && r.AutoId == toolId && r.SlotId == slot && r.RowVersion == toolVersion && r.ItemId == (short)Beacon(point.Type)))
						{
							return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
						}
						ItemLedger.LedgerResult consumed = await ItemLedger.ConsumeFromSlotAsync(connection, tx, $"char_{uuid}", "inventory", slot, 1).ConfigureAwait(continueOnCapturedContext: false);
						if (consumed.Ok)
						{
							await MaterialInfluence.Enqueue(connection, tx, actor, 5, $"{session}:{point.Id}:beacon:{until.Ticks}", "Установка маячка").ConfigureAwait(continueOnCapturedContext: false);
						}
						return (Snaps: consumed.Snaps, ResultJson: consumed.Ok ? null : "fail:stale_slot");
					}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
					if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error) && result.Error != "raid_limit")
					{
						return false;
					}
					if (result.Ok)
					{
						await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!finalized)
						{
							finalized = true;
							point.Pending = false;
							if (result.Ok && window == session)
							{
								point.Actor = actor;
								point.CaptureUuid = uuid;
								point.CaptureUntil = until;
								point.Alerted = true;
								Alert(point);
								foreach (ExtPlayer item in from responder in NeptuneEvo.Character.Repository.GetPlayers()
									where responder.Exists && radioDisabledUntil <= ServerTime.NowMsk && new int[4] { 7, 9, 14, 18 }.Contains(responder.GetFractionId())
									select responder)
								{
									Send(item, active: true, remote: true);
								}
							}
							if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2))
							{
								ExtPlayer player3 = player2;
								int type = ((!result.Ok) ? 1 : 2);
								string msg = (result.Ok ? "Маячок установлен. Удерживайте круг 10 минут" : ((result.Error == "raid_limit") ? "Лимит: два нападения в день, по две точки за нападение" : "Захват не начат: проверьте участников, доступ и маячок"));
								Notify.Send(player3, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
							}
						}
					}, ct, "Interact", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 367).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}
			}, new DurableWorkOptions
			{
				OwnerUuid = uuid,
				MaxAttempts = int.MaxValue
			});
		}
	}

	private static void Take(ExtPlayer player, Point point, int actor, string session)
	{
		(ItemId, int)[] modifications = new (ItemId, int)[6]
		{
			(ItemId.cClip, 10),
			(ItemId.cGrip, 10),
			(ItemId.HolographicSight, 8),
			(ItemId.cScope, 8),
			(ItemId.cSuppressor, 8),
			(ItemId.cFlashlight, 8)
		}.Where(((ItemId, int) _) => ThreadSafeRandom.Next(100) < 25).ToArray();
		MaterialCarryService.Acquire(player, MaterialSupplyRules.Crate(point.Type), tagged: false, (bool success) =>
		{
			if (success && !(window != session) && point.Captured && point.Actor == actor)
			{
				point.Remaining = Math.Max(0, point.Remaining - point.Batch);
			}
		}, 0, $"FMAT:{point.Batch}", async (MySqlConnection connection, MySqlTransaction tx) =>
		{
			using MySqlCommand take = new MySqlCommand("UPDATE fort_material_points SET remaining=remaining-@batch WHERE point_id=@id AND session_key=@session AND actor=@actor AND captured=1 AND remaining>=@batch", connection, tx);
			take.Parameters.AddWithValue("@batch", point.Batch);
			take.Parameters.AddWithValue("@id", point.Id);
			take.Parameters.AddWithValue("@session", session);
			take.Parameters.AddWithValue("@actor", actor);
			if (await take.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
			{
				return false;
			}
			using MySqlCommand remaining = new MySqlCommand("SELECT remaining FROM fort_material_points WHERE point_id=@id", connection, tx);
			remaining.Parameters.AddWithValue("@id", point.Id);
			if (Convert.ToInt32(await remaining.ExecuteScalarAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)) == 0)
			{
				MySqlConnection connection2 = connection;
				MySqlTransaction tx2 = tx;
				int actor2 = actor;
				int delta = ((point.Type == "weapon") ? 15 : ((point.Type == "medical") ? 20 : 25));
				await MaterialInfluence.Enqueue(connection2, tx2, actor2, delta, $"{session}:{point.Id}:empty:{point.RefreshAt?.Ticks}", "Опустошение точки").ConfigureAwait(continueOnCapturedContext: false);
				for (int index = 0; index < modifications.Length; index++)
				{
					string itemData = CraftProductCrates.Pack(modifications[index].Item1, modifications[index].Item2, "", actor);
					ItemDropStore.DropRow dropRow = await ItemDropStore.InsertNewGroundAsync(connection, tx, 684, 1, itemData, 0, (double)(point.Position.X + 2f) + (double)(index % 3) * 0.6, (double)point.Position.Y + (double)(index / 3) * 0.6, point.Position.Z - 1f, 0, null).ConfigureAwait(continueOnCapturedContext: false);
					if (dropRow == null)
					{
						throw new InvalidOperationException("Fort modification drop creation failed");
					}
					await EconomyEffects.EnqueueInTransaction(connection, tx, 0uL, "fort_modification_drop", $"inventory:ground_spawn:{dropRow.Id}", dropRow.Id.ToString()).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			return true;
		}, (ExtPlayer live) => CanRaid(live) && MaterialSupplyRules.SupplyActor(live) == actor && window == session && Window(ServerTime.NowMsk) == session && point.Captured && point.Actor == actor && live.Position.DistanceTo(point.Position) <= 3.5f);
	}

	private static void FinishCapture(Point point, bool success)
	{
		point.Pending = true;
		int actor = point.Actor;
		int uuid = point.CaptureUuid;
		string session = window;
		long? influenceStamp = point.CaptureUntil?.Ticks;
		DateTime refresh = ServerTime.NowMsk.AddMinutes(30.0);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				try
				{
					_ = 2;
					try
					{
						bool changed = (await InventoryDomainService.ExecuteAsync($"fort:finish:{session}:{point.Id}:{influenceStamp}", "fort_capture_finish", uuid, InventoryWriteChannel.OrderedBagKeys($"fort_point_{point.Id}"), async (MySqlConnection connection, MySqlTransaction tx) =>
						{
							using MySqlCommand command = new MySqlCommand("UPDATE fort_material_points SET captured=@success,capture_uuid=0,capture_until=NULL,refresh_at=IF(@success=1,@refresh,NULL),actor=IF(@success=1,actor,0) WHERE point_id=@id AND session_key=@session AND capture_uuid=@uuid AND actor=@actor", connection, tx);
							command.Parameters.AddWithValue("@refresh", refresh);
							command.Parameters.AddWithValue("@success", success ? 1 : 0);
							command.Parameters.AddWithValue("@id", point.Id);
							command.Parameters.AddWithValue("@session", session);
							command.Parameters.AddWithValue("@uuid", uuid);
							command.Parameters.AddWithValue("@actor", actor);
							if (await command.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:stale_slot");
							}
							if (!success)
							{
								await MaterialInfluence.Enqueue(connection, tx, actor, -8, $"{session}:{point.Id}:failed:{influenceStamp}", "Провал захвата").ConfigureAwait(continueOnCapturedContext: false);
							}
							return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: null);
						}, null, recordOperation: true).ConfigureAwait(continueOnCapturedContext: false)).Ok;
						if (!changed)
						{
							using MySqlCommand read = new MySqlCommand("SELECT refresh_at FROM fort_material_points WHERE point_id=@id AND session_key=@session AND capture_uuid=0 AND captured=@success AND actor=@actor");
							read.Parameters.AddWithValue("@id", point.Id);
							read.Parameters.AddWithValue("@session", session);
							read.Parameters.AddWithValue("@success", success ? 1 : 0);
							read.Parameters.AddWithValue("@actor", success ? actor : 0);
							using DataTable dataTable = await MySQL.QueryReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
							changed = dataTable != null && dataTable.Rows.Count == 1;
							if ((changed & success) && dataTable.Rows[0][0] != DBNull.Value)
							{
								refresh = Convert.ToDateTime(dataTable.Rows[0][0]);
							}
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (changed && !(window != session) && point.CaptureUuid == uuid)
							{
								point.Captured = success;
								point.RefreshAt = (success ? new DateTime?(refresh) : ((DateTime?)null));
								point.CaptureUuid = 0;
								point.CaptureUntil = null;
								if (!success)
								{
									point.Actor = 0;
								}
								ExtPlayer extPlayer = NeptuneEvo.Character.Repository.GetPlayers().FirstOrDefault((ExtPlayer p) => p.GetUUID() == uuid);
								if (extPlayer != null)
								{
									Notify.Send(extPlayer, (!success) ? NotifyType.Error : NotifyType.Success, NotifyPosition.BottomCenter, success ? "Точка захвачена. Забирайте ящики через E и загружайте транспорт" : "Захват прерван: группа покинула круг или мероприятие закончилось", 5000);
								}
							}
						}, ct, "FinishCapture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 456).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"Finish failed point={point.Id}: {arg}");
					}
				}
				finally
				{
					await Trigger.RunOnMainThreadAsync(() => point.Pending = false, "FinishCapture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 467).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FinishCapture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 429) != TaskQueueAdmitResult.Accepted)
		{
			point.Pending = false;
		}
	}

	private static void RefreshPoint(Point point)
	{
		point.Pending = true;
		string session = window;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				try
				{
					_ = 1;
					try
					{
						using MySqlCommand command = new MySqlCommand("UPDATE fort_material_points SET remaining=@stock,actor=0,captured=0,refresh_at=NULL WHERE point_id=@id AND session_key=@session AND captured=1 AND refresh_at<=@now");
						command.Parameters.AddWithValue("@stock", point.Capacity);
						command.Parameters.AddWithValue("@id", point.Id);
						command.Parameters.AddWithValue("@session", session);
						command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
						bool updated = await MySQL.QueryAsyncAffected(command, ct).ConfigureAwait(continueOnCapturedContext: false) == 1;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (updated && !(window != session))
							{
								point.Remaining = point.Capacity;
								point.Actor = 0;
								point.Captured = false;
								point.RefreshAt = null;
							}
						}, ct, "RefreshPoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 485).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Log.Write($"Refresh failed point={point.Id}: {arg}");
					}
				}
				finally
				{
					await Trigger.RunOnMainThreadAsync(() => point.Pending = false, "RefreshPoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 492).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RefreshPoint", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 476) != TaskQueueAdmitResult.Accepted)
		{
			point.Pending = false;
		}
	}

	private static void Alert(Point point)
	{
		if (!(radioDisabledUntil > ServerTime.NowMsk))
		{
			int[] array = new int[4] { 7, 9, 14, 18 };
			for (int i = 0; i < array.Length; i++)
			{
				Manager.sendFractionMessage(array[i], $"[F] Форт-Занкудо: захват точки #{point.Id}, {MaterialSupplyRules.Label(point.Type).ToLowerInvariant()}", inChat: true);
			}
		}
	}

	[Interaction(ColShapeEnums.FortRadio, false, false)]
	public static void InteractRadio(ExtPlayer player)
	{
		if (!Alive(player) || player.Position.DistanceTo(RadioPosition) > 3f || radioAttempt != null || radioPending || player.GetSessionData().IsHicjacking)
		{
			return;
		}
		bool flag = new int[4] { 7, 9, 14, 18 }.Contains(player.GetFractionId());
		if (WorkToolHandLogic.IsHandsBusy(player))
		{
			return;
		}
		bool num;
		if (!flag)
		{
			if (!CanRaid(player) || Window(ServerTime.NowMsk).Length == 0)
			{
				return;
			}
			num = radioDisabledUntil > ServerTime.NowMsk;
		}
		else
		{
			num = radioDisabledUntil <= ServerTime.NowMsk;
		}
		if (!num)
		{
			ItemStruct itemStruct = (flag ? null : NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.EcuProgrammer));
			if (!flag && itemStruct?.Item == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нужен программатор ЭБУ", 4000);
				return;
			}
			radioAttempt = new RadioAttempt
			{
				Player = player,
				Generation = player.GetSessionData().SessionGeneration,
				Actor = MaterialSupplyRules.SupplyActor(player),
				ToolId = (itemStruct?.Item?.SqlId).GetValueOrDefault(),
				ToolSlot = (short)(itemStruct?.Index ?? 0),
				Started = ServerTime.NowMsk,
				Repair = flag
			};
			player.GetSessionData().IsHicjacking = true;
			Trigger.PlayAnimation(player, "anim@heists@humane_labs@emp@hack_door", "hack_loop", 49);
			ClientEvents.freeze(player, true);
			ClientEvents.fullblockMove(player, true);
			NextRadioRound(radioAttempt);
		}
	}

	private static void NextRadioRound(RadioAttempt attempt)
	{
		attempt.Positions = (from _ in Enumerable.Range(0, 6)
			select ThreadSafeRandom.Next(1, 6)).ToArray();
		attempt.Column = 0;
		attempt.RevealUntil = ServerTime.NowMsk.AddMilliseconds(2500.0);
		SendRadio(attempt);
	}

	private static void SendRadio(RadioAttempt attempt)
	{
		ClientEvents.client_fortMaterials_radio(attempt.Player, JsonConvert.SerializeObject(new
		{
			token = attempt.Token,
			positions = attempt.Positions,
			column = attempt.Column,
			round = attempt.Round,
			mistakes = attempt.Mistakes,
			revealMs = Math.Max(0, (int)(attempt.RevealUntil - ServerTime.NowMsk).TotalMilliseconds),
			remainingMs = Math.Max(0, (int)(attempt.Started.AddSeconds(240.0) - ServerTime.NowMsk).TotalMilliseconds)
		}));
	}

	[CustomEvent("server.fortMaterials.radioInput")]
	public static void RadioInput(ExtPlayer player, string token, int row)
	{
		RadioAttempt radioAttempt = Repository.radioAttempt;
		if (radioAttempt == null || (object)radioAttempt.Player != player || radioAttempt.Token != token)
		{
			return;
		}
		if (row == 0)
		{
			FinishRadio(player, success: false);
		}
		else if (!Alive(player) || player.GetSessionData()?.SessionGeneration != radioAttempt.Generation || player.Position.DistanceTo(RadioPosition) > 3f || (ServerTime.NowMsk - radioAttempt.Started).TotalSeconds >= 240.0)
		{
			FinishRadio(player, success: false);
		}
		else if (ServerTime.NowMsk < radioAttempt.RevealUntil || row < 1 || row > 5)
		{
			SendRadio(radioAttempt);
		}
		else if (radioAttempt.Positions[radioAttempt.Column] == row)
		{
			if (++radioAttempt.Column == 6)
			{
				if (++radioAttempt.Round == 4)
				{
					FinishRadio(player, success: true);
				}
				else
				{
					NextRadioRound(radioAttempt);
				}
			}
			else
			{
				SendRadio(radioAttempt);
			}
		}
		else if (!radioAttempt.Rejected.Add((radioAttempt.Round, radioAttempt.Column, row)))
		{
			SendRadio(radioAttempt);
		}
		else if (++radioAttempt.Mistakes >= 5)
		{
			FinishRadio(player, success: false);
		}
		else
		{
			SendRadio(radioAttempt);
		}
	}

	public static List<object> DispatcherCalls(int fraction, int uuid)
	{
		if (!new int[4] { 7, 9, 14, 18 }.Contains(fraction) || !IsActive || radioDisabledUntil > ServerTime.NowMsk)
		{
			return new List<object>();
		}
		return Points.Where((Point point) => point.Alerted && (point.CaptureUuid > 0 || point.Captured)).Select((Func<Point, object>)((Point point) => new
		{
			type = "Форт-Занкудо",
			call = "Нападение на Форт",
			address = $"Точка #{point.Id}: {MaterialSupplyRules.Label(point.Type)}",
			caller = "Система оповещения",
			tracked = (TrackedCalls.TryGetValue(uuid, out var value) && value == point.Id),
			description = "Отслеживают: " + Enumerable.Count(TrackedCalls, (KeyValuePair<int, int> entry) => entry.Value == point.Id),
			status = ((TrackedCalls.TryGetValue(uuid, out var value2) && value2 == point.Id) ? "Отслеживается вами" : "Активен"),
			time = (point.CaptureUntil?.AddSeconds(-600.0).ToString("HH:mm") ?? "—"),
			callId = 1000000 + point.Id
		})).ToList();
	}

	public static bool AcceptDispatcherCall(ExtPlayer player, int callId)
	{
		if (callId < 1000001 || callId > 1000005)
		{
			return false;
		}
		Point point = Points.First((Point point2) => point2.Id == callId - 1000000);
		if (!new int[4] { 7, 9, 14, 18 }.Contains(player.GetFractionId()) || !IsActive || !point.Alerted || (point.CaptureUuid <= 0 && !point.Captured) || radioDisabledUntil > ServerTime.NowMsk)
		{
			return true;
		}
		int uUID = player.GetUUID();
		bool flag = TrackedCalls.TryGetValue(uUID, out var value) && value == point.Id;
		if (flag)
		{
			TrackedCalls.TryRemove(uUID, out var _);
		}
		else
		{
			TrackedCalls[uUID] = point.Id;
			ClientEvents.createWaypoint(player, point.Position.X, point.Position.Y);
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, flag ? "Отслеживание вызова прекращено" : "Вы отслеживаете нападение на Форт", 4000);
		FractionData fractionData = player.GetFractionData();
		if (fractionData != null)
		{
			GovModuleHelpers.LoadDispatcherAsync(player, fractionData, isOrg: false);
		}
		return true;
	}

	public static bool FinishRadio(ExtPlayer player, bool success)
	{
		RadioAttempt attempt = radioAttempt;
		if (attempt == null || (object)attempt.Player != player)
		{
			return false;
		}
		radioAttempt = null;
		bool flag = Alive(player) && player.GetSessionData()?.SessionGeneration == attempt.Generation && player.Position.DistanceTo(RadioPosition) <= 3f && (ServerTime.NowMsk - attempt.Started).TotalSeconds >= 5.0 && (attempt.Repair ? new int[4] { 7, 9, 14, 18 }.Contains(player.GetFractionId()) : (CanRaid(player) && MaterialSupplyRules.SupplyActor(player) == attempt.Actor));
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.IsHicjacking = false;
		}
		if (player.Exists)
		{
			Trigger.StopAnimation(player);
			ClientEvents.freeze(player, false);
			ClientEvents.fullblockMove(player, false);
			ClientEvents.client_fortMaterials_radio(player, "");
		}
		if (!success || !flag)
		{
			return true;
		}
		radioPending = true;
		int uuid = player.GetUUID();
		int playerId = player.Value;
		DateTime until = (attempt.Repair ? ServerTime.NowMsk : ServerTime.NowMsk.AddMinutes(10.0));
		string key = $"fort:radio:{uuid}:{Guid.NewGuid():N}";
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(key, "fort_radio", uuid, InventoryWriteChannel.OrderedBagKeys($"char_{uuid}"), async (MySqlConnection connection, MySqlTransaction tx) =>
				{
					if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, attempt.Generation, requireGeneration: true, out ExtPlayer player2) && Alive(player2) && player2.Position.DistanceTo(RadioPosition) <= 3f && ((!attempt.Repair) ? (CanRaid(player2) && MaterialSupplyRules.SupplyActor(player2) == attempt.Actor && Window(ServerTime.NowMsk).Length > 0) : new int[4] { 7, 9, 14, 18 }.Contains(player2.GetFractionId())), ct, "FinishRadio", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 602).ConfigureAwait(continueOnCapturedContext: false)))
					{
						return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
					}
					List<ItemLedger.MutationSnap> snaps = new List<ItemLedger.MutationSnap>();
					if (!attempt.Repair)
					{
						List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, $"char_{uuid}", "inventory").ConfigureAwait(continueOnCapturedContext: false);
						HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, attempt.Generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
						if (!rows.Any((ItemLedger.SlotSnap row) => usable.Contains(row.AutoId) && row.AutoId == attempt.ToolId && row.SlotId == attempt.ToolSlot && row.ItemId == 688))
						{
							return (Snaps: snaps, ResultJson: "fail:stale_slot");
						}
						ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, $"char_{uuid}", "inventory", attempt.ToolSlot, 1).ConfigureAwait(continueOnCapturedContext: false);
						if (!ledgerResult.Ok)
						{
							return (Snaps: snaps, ResultJson: "fail:stale_slot");
						}
						snaps.AddRange(ledgerResult.Snaps);
					}
					using MySqlCommand command = new MySqlCommand(attempt.Repair ? "UPDATE fort_material_radio SET disabled_until=@until WHERE id=1 AND disabled_until>@now" : "UPDATE fort_material_radio SET disabled_until=@until WHERE id=1 AND (disabled_until IS NULL OR disabled_until<=@now)", connection, tx);
					command.Parameters.AddWithValue("@until", until);
					command.Parameters.AddWithValue("@now", ServerTime.NowMsk);
					if (await command.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						return (Snaps: snaps, ResultJson: "fail:access_denied");
					}
					return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(Snaps: snaps, ResultJson: null);
				}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
				if (!result.Ok && !FractionCraftService.IsTerminalFailure(result.Error))
				{
					return false;
				}
				if (result.Ok)
				{
					await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					radioPending = false;
					if (result.Ok)
					{
						radioDisabledUntil = until;
					}
					if (result.Ok && attempt.Repair && Trigger.TryResolvePlayer(playerId, attempt.Generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid && player2.GetFractionId() == 14)
					{
						NeptuneEvo.Fractions.Progress.Repository.Record(player2, "restore_fort", 1, key);
					}
					if (Trigger.TryResolvePlayer(playerId, attempt.Generation, requireGeneration: true, out ExtPlayer player3))
					{
						ExtPlayer player4 = player3;
						int type = ((!result.Ok) ? 1 : 2);
						string msg = ((!result.Ok) ? "Действие отменено" : (attempt.Repair ? "Связь радиовышки восстановлена" : "Радиовышка отключена на 10 минут"));
						Notify.Send(player4, (NotifyType)type, NotifyPosition.BottomCenter, msg, 5000);
					}
				}, ct, "FinishRadio", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FortMaterials\\Repository.cs", 623).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
		return true;
	}

	public static void GrantRobberyLoot(ExtPlayer player, int safe, int bagId)
	{
		int uuid = player.GetUUID();
		if (uuid <= 0 || bagId <= 0)
		{
			return;
		}
		Random random = new Random((bagId * 397) ^ safe);
		InventoryDomainService.WarehouseGrantLine[] lines = (from item in new ItemId[3]
			{
				ItemId.MilitaryBeaconBlue,
				ItemId.MilitaryBeaconGreen,
				ItemId.MilitaryBeaconRed
			}
			where random.Next(10000) < 50
			select new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = item,
				Count = 1
			}).ToArray();
		if (lines.Length == 0)
		{
			return;
		}
		string key = $"fort:robbery_loot:{bagId}";
		EconomyGrants.ScheduleCharacterCredit(key, async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.GrantInventoryOrWarehouseAsync(key, uuid, lines).ConfigureAwait(continueOnCapturedContext: false);
				return executeResult.Ok || FractionCraftService.IsTerminalFailure(executeResult.Error);
			}
		}, new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxAttempts = int.MaxValue
		});
	}

	[ServerEvent(Event.PlayerDisconnected)]
	public void Disconnect(ExtPlayer player, DisconnectionType type, string reason)
	{
		FinishRadio(player, success: false);
		FortBattleRoster.Disconnect(player);
		TrackedCalls.TryRemove(player.GetUUID(), out var _);
		Visible.Remove(player.Value);
		Snapshots.Remove(player.Value);
	}
}
