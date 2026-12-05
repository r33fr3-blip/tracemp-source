using GTANetworkInternals;
using GTANetworkMethods;

namespace GTANetworkAPI;

public static class NAPI
{
	public static readonly uint GlobalDimension = uint.MaxValue;

	public static readonly int MainThreadId = GameServer.MainThreadId;

	public static Task Task = new Task();

	public static ACL ACL = new ACL();

	public static GTANetworkMethods.Blip Blip = new GTANetworkMethods.Blip();

	public static Chat Chat = new Chat();

	public static GTANetworkMethods.Checkpoint Checkpoint = new GTANetworkMethods.Checkpoint();

	public static ClientEvent ClientEvent = new ClientEvent();

	public static LocalEvent LocalEvent = new LocalEvent();

	public static ClientEventThreadSafe ClientEventThreadSafe = new ClientEventThreadSafe();

	public static Command Command = new Command();

	public static GTANetworkMethods.ColShape ColShape = new GTANetworkMethods.ColShape();

	public static Data Data = new Data();

	public static GTANetworkMethods.Entity Entity = new GTANetworkMethods.Entity();

	public static Explosion Explosion = new Explosion();

	public static GTANetworkMethods.Marker Marker = new GTANetworkMethods.Marker();

	public static Native Native = new Native();

	public static Notification Notification = new Notification();

	public static GTANetworkMethods.Object Object = new GTANetworkMethods.Object();

	public static Particle Particle = new Particle();

	public static GTANetworkMethods.Ped Ped = new GTANetworkMethods.Ped();

	public static GTANetworkMethods.Pickup Pickup = new GTANetworkMethods.Pickup();

	public static GTANetworkMethods.Player Player = new GTANetworkMethods.Player();

	public static Pools Pools = new Pools();

	public static Resource Resource = new Resource();

	public static Server Server = new Server();

	public static GTANetworkMethods.TextLabel TextLabel = new GTANetworkMethods.TextLabel();

	public static GTANetworkMethods.DummyEntity DummyEntity = new GTANetworkMethods.DummyEntity();

	public static Util Util = new Util();

	public static GTANetworkMethods.Vehicle Vehicle = new GTANetworkMethods.Vehicle();

	public static World World = new World();

	public static Log Log = new Log();

	public static dynamic Exported => GameServer.ExportedFunctions;
}
