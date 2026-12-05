using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Quests;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class SpawnManager : Script
{
	private static readonly nLog Log = new nLog("Core.SpawnManager");

	private static List<ExtPed> SpawnNPCs = new List<ExtPed>();

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.SpawnManager.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			InitializeSpawnNPCs();
			Log.Write("SpawnManager initialized with 9 spawn points");
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString());
		}
	}

	private void InitializeSpawnNPCs()
	{
		try
		{
			SpawnData[] spawnPoints = Customization.SpawnPoints;
			foreach (SpawnData spawnData in spawnPoints)
			{
				float z = spawnData.NpcRotation.Z;
				ExtPed item = Repository.CreateQuest("u_m_m_partytarget", spawnData.NpcPosition, z, 0u, Zdobich.QuestName, ColShapeEnums.QuestZdobich, "~y~NPC~w~ Виталий Василич\nКвесты новичков", isBlipVisible: true, new PedBlipData
				{
					BlipId = 280,
					BlipColor = 4,
					BlipName = "Спавн"
				});
				SpawnNPCs.Add(item);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InitializeSpawnNPCs Exception: " + ex.ToString());
		}
	}
}
