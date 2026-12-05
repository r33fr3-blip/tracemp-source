using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Database;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvWorldSync
{
	private static readonly nLog Log = new nLog("Fractions.Cctv.World");

	private static readonly ConcurrentDictionary<int, byte> SyncPlayerGate = new ConcurrentDictionary<int, byte>();

	private static readonly ConcurrentDictionary<int, byte> SyncPlayerPending = new ConcurrentDictionary<int, byte>();

	public static void SyncAll()
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			foreach (CctvSectors item in serverBD.CctvSectors.Where((CctvSectors s) => s.Enabled).ToList())
			{
				BroadcastSectorState(item.Id, item);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncAll Exception: {arg}");
		}
	}

	public static void SyncSector(uint sectorId)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			CctvSectors cctvSectors = serverBD.CctvSectors.FirstOrDefault((CctvSectors s) => s.Id == sectorId);
			if (cctvSectors != null && cctvSectors.Enabled)
			{
				BroadcastSectorState(sectorId, cctvSectors);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncSector Exception: {arg}");
		}
	}

	private static void BroadcastSectorState(uint sectorId, CctvSectors row, ExtPlayer? target = null)
	{
		CctvVec3 cctvVec = CctvPointsJsonHelper.FromRow(row)?.Sabotage;
		if (cctvVec == null)
		{
			return;
		}
		string a = JsonConvert.SerializeObject(new
		{
			sectorId = sectorId,
			state = row.State,
			sabotageX = cctvVec.X,
			sabotageY = cctvVec.Y,
			sabotageZ = cctvVec.Z
		});
		if (target != null && target.Exists)
		{
			if (CctvSabotageService.CanSeeSabotageMarkers(target))
			{
				ClientEvents.client_cctv_sectorState(target, a);
			}
			return;
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player == null) && player.Exists && CctvSabotageService.CanSeeSabotageMarkers(player))
			{
				ClientEvents.client_cctv_sectorState(player, a);
			}
		}
	}

	public static void SyncPlayer(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		if (!Trigger.IsOnMainThread)
		{
			int gen = 0;
			bool requireGen = false;
			int playerId;
			try
			{
				playerId = player.Value;
				SessionData sessionData = player.SessionData;
				if (sessionData != null)
				{
					gen = sessionData.SessionGeneration;
					requireGen = true;
				}
			}
			catch
			{
				return;
			}
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						SyncPlayer(player2);
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"SyncPlayer hop Exception: {arg2}");
				}
			}, "SyncPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvWorldSync.cs", 116);
		}
		else
		{
			if (!player.Exists)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			byte value;
			if (SyncPlayerGate.TryAdd(uUID, 0))
			{
				try
				{
					do
					{
						SyncPlayerPending.TryRemove(uUID, out value);
						SyncPlayerOnce(player);
					}
					while (SyncPlayerPending.TryRemove(uUID, out value));
					return;
				}
				catch (Exception arg)
				{
					Log.Write($"SyncPlayer Exception: {arg}");
					return;
				}
				finally
				{
					SyncPlayerGate.TryRemove(uUID, out value);
					if (SyncPlayerPending.ContainsKey(uUID) && player.Exists)
					{
						int syncPlayerId = player.Value;
						int syncGen = player.SessionData?.SessionGeneration ?? 0;
						bool syncRequireGen = player.SessionData != null;
						Timers.StartOnce(50, () =>
						{
							Trigger.SetMainTask(() =>
							{
								try
								{
									if (Trigger.TryResolvePlayer(syncPlayerId, syncGen, syncRequireGen, out ExtPlayer player2))
									{
										SyncPlayer(player2);
									}
								}
								catch
								{
								}
							}, "SyncPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvWorldSync.cs", 168);
						}, isnapitask: true, "SyncPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Cctv\\CctvWorldSync.cs", 168);
					}
				}
			}
			SyncPlayerPending[uUID] = 0;
		}
	}

	private static void SyncPlayerOnce(ExtPlayer player)
	{
		if (!CctvSabotageService.CanSeeSabotageMarkers(player))
		{
			ClientEvents.client_cctv_sabotageClear(player);
			return;
		}
		List<ClientcctvSectorStatesA0Item> list = new List<ClientcctvSectorStatesA0Item>();
		using (ServerBD serverBD = ServerDb.OpenMain())
		{
			foreach (CctvSectors item in serverBD.CctvSectors.Where((CctvSectors s) => s.Enabled).ToList())
			{
				CctvSlotPoints cctvSlotPoints = CctvPointsJsonHelper.FromRow(item);
				if (cctvSlotPoints?.Sabotage != null && CctvStateHelper.FromDb(item.State) == CctvSectorState.Active)
				{
					list.Add(new ClientcctvSectorStatesA0Item
					{
						sectorId = item.Id,
						state = item.State,
						sabotageX = cctvSlotPoints.Sabotage.X,
						sabotageY = cctvSlotPoints.Sabotage.Y,
						sabotageZ = cctvSlotPoints.Sabotage.Z
					});
				}
			}
		}
		ClientEvents.client_cctv_sectorStates(player, EventJson.Of(list));
	}

	public static void OnResourceStart()
	{
		SyncAll();
	}
}
