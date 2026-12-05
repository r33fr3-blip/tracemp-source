using GTANetworkAPI;

namespace RAGE;

public class Entities
{
	public static EntityPoolBase<Player> Players = new EntityPoolBase<Player>(EntityManager.Players);

	public static EntityPoolBase<Vehicle> Vehicles = new EntityPoolBase<Vehicle>(EntityManager.Vehicles);

	public static EntityPoolBase<Object> Objects = new EntityPoolBase<Object>(EntityManager.Objects);

	public static EntityPoolBase<Pickup> Pickups = new EntityPoolBase<Pickup>(EntityManager.Pickups);

	public static EntityPoolBase<Blip> Blips = new EntityPoolBase<Blip>(EntityManager.Blips);

	public static EntityPoolBase<Checkpoint> Checkpoints = new EntityPoolBase<Checkpoint>(EntityManager.Checkpoints);

	public static EntityPoolBase<Marker> Markers = new EntityPoolBase<Marker>(EntityManager.Markers);

	public static EntityPoolBase<ColShape> Colshapes = new EntityPoolBase<ColShape>(EntityManager.Colshapes);

	public static EntityPoolBase<TextLabel> TextLabels = new EntityPoolBase<TextLabel>(EntityManager.TextLabels);

	public static EntityPoolBase<DummyEntity> DummyEntities = new EntityPoolBase<DummyEntity>(EntityManager.DummyEntities);

	public static EntityPoolBase<Ped> Peds = new EntityPoolBase<Ped>(EntityManager.Peds);
}
