using GTANetworkAPI;

namespace RAGE;

internal class EntityManager
{
	internal static EntityPool<Player> Players = new EntityPool<Player>(0);

	internal static EntityPool<Vehicle> Vehicles = new EntityPool<Vehicle>(1);

	internal static EntityPool<Object> Objects = new EntityPool<Object>(2);

	internal static EntityPool<Pickup> Pickups = new EntityPool<Pickup>(3);

	internal static EntityPool<Blip> Blips = new EntityPool<Blip>(4);

	internal static EntityPool<Checkpoint> Checkpoints = new EntityPool<Checkpoint>(5);

	internal static EntityPool<Marker> Markers = new EntityPool<Marker>(6);

	internal static EntityPool<ColShape> Colshapes = new EntityPool<ColShape>(7);

	internal static EntityPool<TextLabel> TextLabels = new EntityPool<TextLabel>(8);

	internal static EntityPool<DummyEntity> DummyEntities = new EntityPool<DummyEntity>(9);

	internal static EntityPool<Ped> Peds = new EntityPool<Ped>(10);

	internal static Entity GetAt(EntityType type, ushort entityId)
	{
		return type switch
		{
			EntityType.Player => (Entity)Players.GetAt(entityId), 
			EntityType.Vehicle => Vehicles.GetAt(entityId), 
			EntityType.Object => Objects.GetAt(entityId), 
			EntityType.Pickup => Pickups.GetAt(entityId), 
			EntityType.Blip => Blips.GetAt(entityId), 
			EntityType.Checkpoint => Checkpoints.GetAt(entityId), 
			EntityType.Marker => Markers.GetAt(entityId), 
			EntityType.Colshape => Colshapes.GetAt(entityId), 
			EntityType.TextLabel => TextLabels.GetAt(entityId), 
			EntityType.DummyEntity => DummyEntities.GetAt(entityId), 
			EntityType.Ped => Peds.GetAt(entityId), 
			_ => null, 
		};
	}

	internal static void Destroy(EntityType type, ushort entityId)
	{
		switch (type)
		{
		case EntityType.Player:
			Players.Destroy(entityId);
			break;
		case EntityType.Vehicle:
			Vehicles.Destroy(entityId);
			break;
		case EntityType.Object:
			Objects.Destroy(entityId);
			break;
		case EntityType.Pickup:
			Pickups.Destroy(entityId);
			break;
		case EntityType.Blip:
			Blips.Destroy(entityId);
			break;
		case EntityType.Checkpoint:
			Checkpoints.Destroy(entityId);
			break;
		case EntityType.Marker:
			Markers.Destroy(entityId);
			break;
		case EntityType.Colshape:
			Colshapes.Destroy(entityId);
			break;
		case EntityType.TextLabel:
			TextLabels.Destroy(entityId);
			break;
		case EntityType.DummyEntity:
			DummyEntities.Destroy(entityId);
			break;
		case EntityType.Ped:
			Peds.Destroy(entityId);
			break;
		}
	}

	internal static Entity Create(EntityType type, ushort entityId)
	{
		NetHandle netHandle = new NetHandle(entityId, type);
		return type switch
		{
			EntityType.Player => (Entity)Players.Create((Entities.Players.CreateEntity != null) ? Entities.Players.CreateEntity(netHandle) : new Player(netHandle), entityId), 
			EntityType.Vehicle => Vehicles.Create((Entities.Vehicles.CreateEntity != null) ? Entities.Vehicles.CreateEntity(netHandle) : new Vehicle(netHandle), entityId), 
			EntityType.Object => Objects.Create((Entities.Objects.CreateEntity != null) ? Entities.Objects.CreateEntity(netHandle) : new Object(netHandle), entityId), 
			EntityType.Pickup => Pickups.Create((Entities.Pickups.CreateEntity != null) ? Entities.Pickups.CreateEntity(netHandle) : new Pickup(netHandle), entityId), 
			EntityType.Blip => Blips.Create((Entities.Blips.CreateEntity != null) ? Entities.Blips.CreateEntity(netHandle) : new Blip(netHandle), entityId), 
			EntityType.Checkpoint => Checkpoints.Create((Entities.Checkpoints.CreateEntity != null) ? Entities.Checkpoints.CreateEntity(netHandle) : new Checkpoint(netHandle), entityId), 
			EntityType.Marker => Markers.Create((Entities.Markers.CreateEntity != null) ? Entities.Markers.CreateEntity(netHandle) : new Marker(netHandle), entityId), 
			EntityType.Colshape => Colshapes.Create((Entities.Colshapes.CreateEntity != null) ? Entities.Colshapes.CreateEntity(netHandle) : new ColShape(netHandle), entityId), 
			EntityType.TextLabel => TextLabels.Create((Entities.TextLabels.CreateEntity != null) ? Entities.TextLabels.CreateEntity(netHandle) : new TextLabel(netHandle), entityId), 
			EntityType.DummyEntity => DummyEntities.Create((Entities.DummyEntities.CreateEntity != null) ? Entities.DummyEntities.CreateEntity(netHandle) : new DummyEntity(netHandle), entityId), 
			EntityType.Ped => Peds.Create((Entities.Peds.CreateEntity != null) ? Entities.Peds.CreateEntity(netHandle) : new Ped(netHandle), entityId), 
			_ => null, 
		};
	}

	internal static Entity AddToPool(EntityType type, ushort entityId, Entity entity)
	{
		return type switch
		{
			EntityType.Player => (Entity)Players.AddToPool(entity as Player, entityId), 
			EntityType.Vehicle => Vehicles.AddToPool(entity as Vehicle, entityId), 
			EntityType.Object => Objects.AddToPool(entity as Object, entityId), 
			EntityType.Pickup => Pickups.AddToPool(entity as Pickup, entityId), 
			EntityType.Blip => Blips.AddToPool(entity as Blip, entityId), 
			EntityType.Checkpoint => Checkpoints.AddToPool(entity as Checkpoint, entityId), 
			EntityType.Marker => Markers.AddToPool(entity as Marker, entityId), 
			EntityType.Colshape => Colshapes.AddToPool(entity as ColShape, entityId), 
			EntityType.TextLabel => TextLabels.AddToPool(entity as TextLabel, entityId), 
			EntityType.DummyEntity => DummyEntities.AddToPool(entity as DummyEntity, entityId), 
			EntityType.Ped => Peds.AddToPool(entity as Ped, entityId), 
			_ => null, 
		};
	}
}
