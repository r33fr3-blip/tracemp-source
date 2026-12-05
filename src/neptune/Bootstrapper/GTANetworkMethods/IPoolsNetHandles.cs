using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IPoolsNetHandles
{
	List<NetHandle> GetAllVehicles();

	List<NetHandle> GetAllObjects();

	List<NetHandle> GetAllMarkers();

	List<NetHandle> GetAllBlips();

	List<NetHandle> GetAllPickups();

	List<NetHandle> GetAllTextLabels();

	List<NetHandle> GetAllColShapes();

	List<NetHandle> GetAllCheckpoints();

	List<NetHandle> GetAllPeds();
}
