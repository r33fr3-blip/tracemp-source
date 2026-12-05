using System.Collections.Generic;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IPools
{
	List<GTANetworkAPI.Player> GetAllPlayers();
}
