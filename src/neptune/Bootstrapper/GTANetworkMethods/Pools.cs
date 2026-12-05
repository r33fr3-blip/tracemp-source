using System.Collections.Generic;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class Pools : Clean, IPools
{
	public List<GTANetworkAPI.Player> GetAllPlayers()
	{
		return EntityManager.Players.GetAll();
	}

	public List<GTANetworkAPI.Vehicle> GetAllVehicles()
	{
		return EntityManager.Vehicles.GetAll();
	}

	public List<GTANetworkAPI.Object> GetAllObjects()
	{
		return EntityManager.Objects.GetAll();
	}

	public List<GTANetworkAPI.Blip> GetAllBlips()
	{
		return EntityManager.Blips.GetAll();
	}

	public List<GTANetworkAPI.Marker> GetAllMarkers()
	{
		return EntityManager.Markers.GetAll();
	}

	public List<GTANetworkAPI.Pickup> GetAllPickups()
	{
		return EntityManager.Pickups.GetAll();
	}

	public List<GTANetworkAPI.TextLabel> GetAllTextLabels()
	{
		return EntityManager.TextLabels.GetAll();
	}

	public List<GTANetworkAPI.ColShape> GetAllColShapes()
	{
		return EntityManager.Colshapes.GetAll();
	}

	public List<GTANetworkAPI.Checkpoint> GetAllCheckpoints()
	{
		return EntityManager.Checkpoints.GetAll();
	}

	public List<GTANetworkAPI.DummyEntity> GetAllDummyEntities()
	{
		return EntityManager.DummyEntities.GetAll();
	}

	public List<GTANetworkAPI.Ped> GetAllPeds()
	{
		return EntityManager.Peds.GetAll();
	}
}
