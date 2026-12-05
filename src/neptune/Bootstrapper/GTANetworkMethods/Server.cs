using System;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Server : Clean, IServer
{
	public void StartBatch()
	{
		Rage.StartBatch();
	}

	public void EndBatch()
	{
		Rage.EndBatch();
	}

	public void SetDefaultSpawnLocation(Vector3 location, float heading = 0f)
	{
		GameServer.DefaultSpawnLocation = location;
		GameServer.DefaultSpawnLocationHeading = heading;
	}

	public void SetGamemodeName(string newName)
	{
		if (string.IsNullOrWhiteSpace(newName))
		{
			throw new ArgumentNullException("newName");
		}
		GameServer.Gamemode.MetaData.Info.Name = newName;
	}

	public string GetGamemodeName()
	{
		return GameServer.Gamemode.MetaData.Info.Name;
	}

	public int GetMaxPlayers()
	{
		return GameServer.ServerConfig.MaxPlayers;
	}

	public int GetServerPort()
	{
		return GameServer.ServerConfig.Port;
	}

	public string GetServerName()
	{
		return GameServer.ServerConfig.Name;
	}

	public bool IsPasswordProtected()
	{
		return !string.IsNullOrEmpty(GameServer.ServerConfig.Password);
	}

	public void SetCommandErrorMessage(string msg)
	{
		GameServer.ErrorCmd = msg;
	}

	public void SetAutoRespawnAfterDeath(bool value)
	{
		GameServer.AutoRespawn = value;
	}

	public void SetAutoSpawnOnConnect(bool value)
	{
		GameServer.AutoConnectSpawn = value;
	}

	public void SetLogCommandParamParserExceptions(bool value)
	{
		GameServer.GlobalLogBadCommandParams = value;
	}

	public void SetLogRemoteEventParamParserExceptions(bool value)
	{
		GameServer.GlobalLogBadRemoteEventParams = value;
	}

	public void SetGlobalServerChat(bool value)
	{
		GameServer.GlobalChat = value;
	}

	public void SetGlobalDefaultCommandMessages(bool value)
	{
		GameServer.GlobalDefaultCommandMessages = value;
	}
}
