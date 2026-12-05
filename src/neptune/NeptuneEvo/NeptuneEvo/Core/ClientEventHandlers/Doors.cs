using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core.ClientEventHandlers;

public class Doors : Script
{
	private sealed class Configuration
	{
		public List<DoorDefinition> Doors { get; set; } = new List<DoorDefinition>();

		public List<GateDefinition> Gates { get; set; } = new List<GateDefinition>();

		public Dictionary<string, Template> Templates { get; set; } = new Dictionary<string, Template>();
	}

	private sealed class Position
	{
		public double X { get; set; }

		public double Y { get; set; }

		public double Z { get; set; }
	}

	private class Definition
	{
		public Position Pos { get; set; } = new Position();

		public List<int> Fractions { get; set; } = new List<int>();

		public int Dimension { get; set; } = -1;
	}

	private sealed class DoorDefinition : Definition
	{
		public bool IsLeo { get; set; }

		public bool IsPrison { get; set; }

		public int Id { get; set; }

		public bool Locked { get; set; }

		public bool UseInVehicle { get; set; }

		public double InteractionRadius { get; set; } = 1.25;
	}

	private sealed class GateDefinition : Definition
	{
		public string Key { get; set; } = "";

		public string TemplateName { get; set; } = "";

		public double Speed { get; set; } = 1.0;

		public List<string> LinkedGates { get; set; } = new List<string>();

		public Shape Colshape { get; set; } = new Shape();

		public ExtraAccess? ExtraAccess { get; set; }
	}

	private sealed class Shape
	{
		public Position? Pos { get; set; }

		public double Radius { get; set; } = 2.0;
	}

	private sealed class ExtraAccess
	{
		public string Requirement { get; set; } = "";

		public List<int> Fractions { get; set; } = new List<int>();
	}

	private sealed class Template
	{
		public Animation Anim { get; set; } = new Animation();
	}

	private sealed class Animation
	{
		public List<Phase> Phases { get; set; } = new List<Phase>();
	}

	private sealed class Phase
	{
		public double Duration { get; set; }
	}

	private sealed class GateTransition
	{
		[JsonProperty("open")]
		public bool Open { get; set; }

		[JsonProperty("from")]
		public double From { get; set; }

		[JsonProperty("startTime")]
		public long StartTime { get; set; }

		[JsonProperty("duration")]
		public double Duration { get; set; } = 1.0;
	}

	private static readonly nLog Log = new nLog("WorldAccess");

	public static ConcurrentDictionary<string, bool> DoorsControl = new ConcurrentDictionary<string, bool>();

	private static Configuration? config;

	private static readonly object StateLock = new object();

	private static Dictionary<int, DoorDefinition> definitions = new Dictionary<int, DoorDefinition>();

	private static Dictionary<string, GateDefinition> gates = new Dictionary<string, GateDefinition>();

	private static readonly Dictionary<int, bool> doorStates = new Dictionary<int, bool>();

	private static readonly Dictionary<string, GateTransition> gateStates = new Dictionary<string, GateTransition>();

	private static readonly HashSet<string> persistentKeys = new HashSet<string>(StringComparer.Ordinal);

	private static float vaultAngle;

	private static readonly Dictionary<string, bool> forcedGateOriginal = new Dictionary<string, bool>();

	private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

	public static void SetVaultDoorAngle(float angle)
	{
		lock (StateLock)
		{
			vaultAngle = angle;
			Trigger.ClientEventForAll("doorsControl", EventJson.Of(Snapshot()));
		}
	}

	private static Configuration LoadConfig()
	{
		if (config != null)
		{
			return config;
		}
		Configuration configuration = JsonConvert.DeserializeObject<Configuration>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(Doors).Assembly.Location) ?? AppContext.BaseDirectory, "world-access.json"))) ?? throw new InvalidDataException("Empty world access configuration");
		if (configuration.Doors.Count < 500 || configuration.Gates.Count == 0)
		{
			throw new InvalidDataException("Incomplete world access configuration");
		}
		definitions = configuration.Doors.ToDictionary((DoorDefinition d) => d.Id);
		gates = configuration.Gates.ToDictionary((GateDefinition g) => g.Key);
		foreach (DoorDefinition value in definitions.Values)
		{
			doorStates[value.Id] = value.Locked;
		}
		foreach (GateDefinition value2 in gates.Values)
		{
			if (value2.Speed <= 0.0 || !configuration.Templates.ContainsKey(value2.TemplateName))
			{
				throw new InvalidDataException("Invalid gate template: " + value2.Key);
			}
			gateStates[value2.Key] = new GateTransition();
		}
		foreach (DoorDefinition value3 in definitions.Values)
		{
			persistentKeys.Add("d:" + value3.Id);
		}
		foreach (GateDefinition value4 in gates.Values)
		{
			if (!persistentKeys.Add(StorageKey(value4.Key)))
			{
				throw new InvalidDataException("Duplicate gate storage key: " + value4.Key);
			}
		}
		config = configuration;
		return configuration;
	}

	private static string StorageKey(string key)
	{
		using SHA256 sHA = SHA256.Create();
		return "g:" + BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(key)), 0, 6).Replace("-", "").ToLowerInvariant();
	}

	public static async Task InitDoorsControl()
	{
		lock (StateLock)
		{
			LoadConfig();
		}
		await using ServerBD db = ServerDb.OpenMain();
		string[] validIds = persistentKeys.ToArray();
		int inserted = 0;
		List<Doorscontrols> saved;
		int deleted;
		await using (DataConnectionTransaction tx = await db.BeginTransactionAsync())
		{
			saved = await LinqToDBAsyncCompatibility.ToListAsync(db.Doorscontrol.Where((Doorscontrols doorscontrols) => validIds.Contains(doorscontrols.Id)));
			HashSet<string> existing = new HashSet<string>(saved.Select((Doorscontrols doorscontrols) => doorscontrols.Id), StringComparer.Ordinal);
			foreach (DoorDefinition value in definitions.Values)
			{
				string text = "d:" + value.Id;
				if (!existing.Contains(text))
				{
					Doorscontrols row = new Doorscontrols
					{
						Id = text,
						Toggled = value.Locked
					};
					await db.InsertAsync(row);
					saved.Add(row);
					inserted++;
				}
			}
			foreach (GateDefinition value2 in gates.Values)
			{
				string text2 = StorageKey(value2.Key);
				if (!existing.Contains(text2))
				{
					Doorscontrols row = new Doorscontrols
					{
						Id = text2,
						Toggled = false
					};
					await db.InsertAsync(row);
					saved.Add(row);
					inserted++;
				}
			}
			deleted = await db.Doorscontrol.Where((Doorscontrols doorscontrols) => !validIds.Contains(doorscontrols.Id)).DeleteAsync();
			await tx.CommitAsync();
		}
		lock (StateLock)
		{
			DoorsControl.Clear();
			foreach (Doorscontrols item in saved)
			{
				DoorsControl[item.Id] = item.Toggled;
			}
			foreach (DoorDefinition value3 in definitions.Values)
			{
				doorStates[value3.Id] = DoorsControl["d:" + value3.Id];
			}
			DoorsControl["lcn_0"] = doorStates[3124];
			foreach (GateDefinition value4 in gates.Values)
			{
				bool flag = DoorsControl[StorageKey(value4.Key)];
				gateStates[value4.Key] = new GateTransition
				{
					Open = flag,
					From = (flag ? 1 : 0)
				};
			}
		}
		Log.Write($"World access migration: deleted={deleted}, inserted={inserted}, doors={definitions.Count}, gates={gates.Count}");
	}

	public static async Task SaveDoorsControl(ServerBD db)
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		KeyValuePair<string, bool>[] array;
		lock (StateLock)
		{
			array = (from row in DoorsControl
				where persistentKeys.Contains(row.Key)
				select (!forcedGateOriginal.TryGetValue(row.Key, out var value)) ? row : new KeyValuePair<string, bool>(row.Key, value)).ToArray();
		}
		KeyValuePair<string, bool>[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			KeyValuePair<string, bool> keyValuePair = array2[num];
			await db.InsertOrReplaceAsync(new Doorscontrols
			{
				Id = keyValuePair.Key,
				Toggled = keyValuePair.Value
			}, null, null, null, null, TableOptions.NotSet, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static object Snapshot()
	{
		lock (StateLock)
		{
			LoadConfig();
			return new
			{
				version = 1,
				serverTime = Now,
				doors = doorStates.ToDictionary((KeyValuePair<int, bool> d) => d.Key.ToString(), (KeyValuePair<int, bool> d) => d.Value),
				gates = gateStates.ToDictionary((KeyValuePair<string, GateTransition> g) => g.Key, (KeyValuePair<string, GateTransition> g) => g.Value),
				vaultAngle = vaultAngle
			};
		}
	}

	private static bool Near(ExtPlayer player, Position pos, double radius, double height)
	{
		Vector3 position = player.Position;
		double num = (double)position.X - pos.X;
		double num2 = (double)position.Y - pos.Y;
		if (num * num + num2 * num2 <= radius * radius)
		{
			return Math.Abs((double)position.Z - pos.Z) <= height;
		}
		return false;
	}

	private static bool RequiresDoorRank(int fraction)
	{
		if (fraction != 6 && fraction != 7 && fraction != 9 && fraction != 14 && fraction != 15)
		{
			return fraction == 18;
		}
		return true;
	}

	[CustomEvent("server.doorControl")]
	public void DoorControlState(ExtPlayer player, string command)
	{
		try
		{
			if (!player.IsCharacterData() || string.IsNullOrWhiteSpace(command) || command.Length > 80)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.DeathData.InDeath || sessionData.CuffedData.Cuffed || sessionData.AttachToVehicle != null || player.Health <= 0)
			{
				return;
			}
			lock (StateLock)
			{
				Configuration imported = LoadConfig();
				int fractionId = player.GetFractionId();
				long now = Now;
				DoorDefinition value = null;
				GateDefinition value2 = null;
				Definition definition;
				if (command.StartsWith("d:") && int.TryParse(command.Substring(2), out var result))
				{
					if (!definitions.TryGetValue(result, out value))
					{
						return;
					}
					definition = value;
				}
				else
				{
					if (!command.StartsWith("g:") || !gates.TryGetValue(command.Substring(2), out value2))
					{
						return;
					}
					definition = value2;
				}
				if (definition.Dimension >= 0 && player.Dimension != (uint)definition.Dimension)
				{
					return;
				}
				Position pos = value2?.Colshape.Pos ?? definition.Pos;
				if (value2 != null && value2.Colshape.Radius <= 0.0)
				{
					return;
				}
				double num = value?.InteractionRadius ?? ((value2?.Colshape.Radius ?? 2.0) / 2.0);
				if (!Near(player, pos, num + 0.5, (value != null) ? (num + 0.5) : 5.0) || (value != null && player.Vehicle != null && !value.UseInVehicle))
				{
					return;
				}
				bool flag = definition.Fractions.Contains(fractionId);
				if (!flag && value != null && (value.IsLeo || value.IsPrison))
				{
					flag = fractionId == 7 || fractionId == 9 || fractionId == 18;
				}
				if (!flag && value2?.ExtraAccess?.Requirement == "fortZancudoAlarm" && Army.is_warg)
				{
					flag = value2.ExtraAccess.Fractions.Contains(fractionId);
				}
				if (!flag || (RequiresDoorRank(fractionId) && !player.IsFractionAccess(RankToAccess.DoorControl)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к управлению этой дверью или воротами", 3000);
				}
				else
				{
					if (player.HasData("WORLD_ACCESS_LAST") && now - player.GetData<long>("WORLD_ACCESS_LAST") < 500)
					{
						return;
					}
					player.SetData("WORLD_ACCESS_LAST", now);
					if (value != null)
					{
						bool flag2 = !doorStates[value.Id];
						doorStates[value.Id] = flag2;
						DoorsControl["d:" + value.Id] = flag2;
						if (value.Id == 3124)
						{
							DoorsControl["lcn_0"] = flag2;
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, flag2 ? "Дверь закрыта" : "Дверь открыта", 3000);
					}
					else if (value2 != null)
					{
						if (forcedGateOriginal.ContainsKey(StorageKey(value2.Key)))
						{
							return;
						}
						bool open = !gateStates[value2.Key].Open;
						SetGateTarget(value2, open, now, imported);
						foreach (string linkedGate in value2.LinkedGates)
						{
							if (gates.TryGetValue(linkedGate, out GateDefinition value3))
							{
								SetGateTarget(value3, open, now, imported);
							}
						}
					}
					Trigger.ClientEventForAll("doorsControl", EventJson.Of(Snapshot()));
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"DoorControlState: {arg}");
		}
	}

	public static bool ForceGateOpen(string[] keys, int seconds)
	{
		lock (StateLock)
		{
			Configuration imported = LoadConfig();
			if (keys.Length == 0 || seconds < 1 || keys.Any((string key2) => !gates.ContainsKey(key2)))
			{
				return false;
			}
			if (keys.All((string key2) => forcedGateOriginal.ContainsKey(StorageKey(key2))))
			{
				return true;
			}
			if (keys.Any((string key2) => forcedGateOriginal.ContainsKey(StorageKey(key2))))
			{
				return false;
			}
			if (Timers.StartOnce(seconds * 1000, () =>
			{
				lock (StateLock)
				{
					string[] array2 = keys;
					foreach (string key2 in array2)
					{
						string key3 = StorageKey(key2);
						if (forcedGateOriginal.TryGetValue(key3, out var value))
						{
							forcedGateOriginal.Remove(key3);
							SetGateTarget(gates[key2], value, Now, imported);
						}
					}
					Trigger.ClientEventForAll("doorsControl", EventJson.Of(Snapshot()));
				}
			}, isnapitask: true, "ForceGateOpen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\ClientEvents\\Doors.cs", 201) == null)
			{
				return false;
			}
			string[] array = keys;
			foreach (string key in array)
			{
				forcedGateOriginal[StorageKey(key)] = gateStates[key].Open;
				SetGateTarget(gates[key], open: true, Now, imported);
			}
			Trigger.ClientEventForAll("doorsControl", EventJson.Of(Snapshot()));
			return true;
		}
	}

	private static void SetGateTarget(GateDefinition gate, bool open, long now, Configuration imported)
	{
		GateTransition gateTransition = gateStates[gate.Key];
		double num = Math.Min(1.0, Math.Max(0.0, (double)(now - gateTransition.StartTime) / gateTransition.Duration));
		double num2 = gateTransition.From + ((double)(gateTransition.Open ? 1 : 0) - gateTransition.From) * num;
		double val = imported.Templates[gate.TemplateName].Anim.Phases[0].Duration / gate.Speed * Math.Abs((double)(open ? 1 : 0) - num2);
		gateStates[gate.Key] = new GateTransition
		{
			Open = open,
			From = num2,
			StartTime = now,
			Duration = Math.Max(1.0, val)
		};
		DoorsControl[StorageKey(gate.Key)] = open;
	}
}
