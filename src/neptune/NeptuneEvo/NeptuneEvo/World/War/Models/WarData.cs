using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Organizations.FamilyZones;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.War.Models;

public class WarData
{
	private static readonly nLog Log = new nLog("WarData");

	public ushort Id;

	public ushort ObjectId;

	public WarType Type;

	public string? MapName;

	public ushort MapId;

	public Vector3? Position;

	public float Range;

	public ushort AttackingId;

	public ushort ProtectingId;

	public ushort AttackingCount;

	public ushort ProtectingCount;

	public bool IsStartWar;

	public WarGripType GripType;

	public sbyte Composition;

	public sbyte AttackingPlayersInZone;

	public sbyte ProtectingPlayersInZone;

	public sbyte AttackingPlayersInZoneCount;

	public sbyte ProtectingPlayersInZoneCount;

	public sbyte WeaponsCategory;

	public DateTime Time;

	public List<int> RetiredUuId = new List<int>();

	public HashSet<int> EnteredRosterUuids = new HashSet<int>();

	public ushort EntryWindowLeft;

	public bool EntryWindowClosed;

	public WarStatus Status;

	public ushort Counting;

	public int RosterPostponeCount;

	public DateTime OriginalScheduledTime;

	public DateTime CaptureStartedAt;

	internal FamilyCaptureHistory.CaptureState FamilyCapture { get; } = new FamilyCaptureHistory.CaptureState();

	public uint GetDimension()
	{
		return Id + Repository.DefaultDimension;
	}

	public void Insert()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.InsertAsync(new Wars
				{
					Id = Convert.ToInt16(Id),
					ObjectId = Convert.ToInt16(ObjectId),
					Type = Convert.ToSByte(Type),
					AttackingId = Convert.ToInt16(AttackingId),
					ProtectingId = Convert.ToInt16(ProtectingId),
					MapName = MapName,
					MapId = Convert.ToInt16(MapId),
					Position = JsonConvert.SerializeObject(Position),
					Range = Range,
					GripType = Convert.ToSByte(GripType),
					Composition = Convert.ToSByte(Composition),
					WeaponsCategory = Convert.ToSByte(WeaponsCategory),
					Time = Time
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Insert", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\War\\Models\\WarData.cs", 63) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("WarData admit rejected");
		}
	}

	public void Update()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Wars.Where((Wars w) => w.Id == Id).Set((Wars w) => w.AttackingId, Convert.ToInt16(AttackingId)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Update", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\War\\Models\\WarData.cs", 99) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("WarData admit rejected");
		}
	}

	public void UpdateSchedule()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Wars.Where((Wars w) => w.Id == Id).Set((Wars w) => w.Time, Time).Set((Wars w) => w.Composition, Convert.ToSByte(Composition))
					.Set((Wars w) => w.WeaponsCategory, Convert.ToSByte(WeaponsCategory))
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateSchedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\War\\Models\\WarData.cs", 123) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("WarData admit rejected");
		}
	}

	public void Delete()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Wars.DeleteAsync((Wars w) => w.Id == Id);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Delete", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\War\\Models\\WarData.cs", 149) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("WarData admit rejected");
		}
	}
}
