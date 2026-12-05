using System;
using GTANetworkAPI;
using NeptuneEvo.World.War.Models;

namespace NeptuneEvo.Players.Models;

public class WarData
{
	public ushort ObjectId;

	public WarType Type;

	public string? MapName;

	public ushort MapId;

	public Vector3? Position;

	public float Range;

	public ushort AttackingId;

	public ushort ProtectingId;

	public ushort WarId;

	internal NeptuneEvo.World.War.Models.WarData? ActiveWar;

	public bool IsWarZone;

	public bool IsAttacking;

	public bool PendingZoneExit;

	public string? ExitGraceTimerId;

	public DateTime IgnoreZoneExitUntil;
}
