using System;
using GTANetworkAPI;

namespace NeptuneEvo.Players.Models;

public class AdminData
{
	public bool SpMode { get; set; }

	public bool SpInvise { get; set; }

	public bool SpRestoreOutgoingSync { get; set; }

	public uint SPDimension { get; set; }

	public Vector3 SPPosition { get; set; } = new Vector3();

	public int SPPlayer { get; set; } = -1;

	public DateTime SpLastFollowTick { get; set; } = DateTime.MinValue;

	public bool IsRemoveObject { get; set; }

	public int LastPunishMinute { get; set; } = -1;

	public int MuteCount { get; set; } = -1;

	public int KickCount { get; set; } = -1;

	public int JailCount { get; set; } = -1;

	public int WarnCount { get; set; } = -1;

	public int BansCount { get; set; } = -1;

	public int AclearCount { get; set; } = -1;

	public bool VanishMode { get; set; }

	public bool VanishFreeFly { get; set; }

	public int VanishTarget { get; set; } = -1;

	public Vector3 VanishRestorePos { get; set; } = new Vector3();

	public uint VanishRestoreDim { get; set; }

	public bool VanishRestoreInvise { get; set; }

	public bool VanishRestoreOutgoingSync { get; set; }

	public DateTime VanishLastFollowTick { get; set; } = DateTime.MinValue;

	public DateTime VanishLastPosSync { get; set; } = DateTime.MinValue;

	public bool IsolationActive { get; set; }

	public AdminIsolationKind IsolationKind { get; set; }

	public Vector3 IsolationRestorePos { get; set; } = new Vector3();

	public uint IsolationRestoreDim { get; set; }

	public bool IsolationRestoreInvise { get; set; }

	public bool WorldFlyPosValid { get; set; }

	public Vector3 WorldFlyPos { get; set; } = new Vector3();

	public float WorldFlyHeading { get; set; }

	public DateTime WorldFlyServerSnapUntil { get; set; } = DateTime.MinValue;
}
