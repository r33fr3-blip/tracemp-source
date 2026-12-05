using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Events;

internal class LobbyData
{
	public int LobbyIndex { get; set; }

	public string LobbyName { get; set; } = "None";

	public int LobbyPrice { get; set; }

	public string? LobbyPassword { get; set; }

	public int LobbyMode { get; set; }

	public int LobbyWeapon { get; set; }

	public int LobbyMap { get; set; }

	[JsonIgnore]
	public int MaxPlayers { get; set; } = 4;

	[JsonIgnore]
	public int GameStatus { get; set; }

	[JsonIgnore]
	public int GameStartSeconds { get; set; } = 120;

	[JsonIgnore]
	public List<int> GameScore { get; set; } = new List<int> { 0, 0 };

	[JsonIgnore]
	public Dictionary<string, int> GunGameTop { get; set; } = new Dictionary<string, int>();

	[JsonIgnore]
	public int GameFinalReward { get; set; }

	[JsonIgnore]
	public bool Settled { get; set; }

	[JsonIgnore]
	public int SettleGen { get; set; }

	[JsonIgnore]
	public ConcurrentDictionary<int, Guid> EntryHolds { get; set; } = new ConcurrentDictionary<int, Guid>();

	[JsonIgnore]
	public Dictionary<int, int> NextSpawnIndexByMap { get; set; } = new Dictionary<int, int>();

	[JsonIgnore]
	public string? LobbyGameTimer { get; set; }

	[JsonIgnore]
	public List<ExtPlayer> LobbyPlayers { get; set; } = new List<ExtPlayer>();

	public LobbyData(int index, string name, int price, string password, int mode, int weapon, int lobby_map, int max_players)
	{
		LobbyIndex = index;
		LobbyName = name;
		LobbyPrice = price;
		LobbyPassword = password;
		LobbyMode = mode;
		LobbyWeapon = weapon;
		LobbyMap = lobby_map;
		MaxPlayers = max_players;
		GameStatus = 0;
	}
}
