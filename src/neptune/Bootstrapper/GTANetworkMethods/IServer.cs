using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IServer
{
	int GetMaxPlayers();

	string GetServerName();

	int GetServerPort();

	bool IsPasswordProtected();

	void SetCommandErrorMessage(string msg);

	void SetDefaultSpawnLocation(Vector3 location, float heading = 0f);

	void SetGamemodeName(string newName);

	void SetLogCommandParamParserExceptions(bool value);

	void SetLogRemoteEventParamParserExceptions(bool value);
}
