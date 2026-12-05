using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Jobs;

internal class TreesData
{
	public int TreeIndex;

	public Vector3? TreePosition;

	public ExtColShape? TreeShape;

	public GTANetworkAPI.Object? TreeObject;

	public byte TreeStage;

	public short TreeHP = 100;

	public string? RebirthTimer;

	public ExtPlayer? StartedTreeHitPlayerInfo { get; set; }

	public ExtPlayer? LastTreeHitPlayer { get; set; }

	public DateTime LastTreeHitTime { get; set; } = DateTime.MinValue;

	public TreesData(int index, Vector3 TreePosition)
	{
		TreeIndex = index;
		this.TreePosition = TreePosition;
	}
}
