using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Core;

internal class LobbyData
{
	[JsonIgnore]
	public int mafiaGameVoteStatus;

	[JsonIgnore]
	public int mafiaGameDiscussionStatus = -1;

	[JsonIgnore]
	public int mafiaGamePlayerTurn;

	[JsonIgnore]
	public List<ExtPlayer> MafiaPlayers = new List<ExtPlayer>();

	[JsonIgnore]
	public Dictionary<int, MafiaGamePlayerData> MafiaGamePlayersInfo = new Dictionary<int, MafiaGamePlayerData>();

	[JsonIgnore]
	public int totalPlayers;

	[JsonIgnore]
	public int totalMafia;

	[JsonIgnore]
	public string? mafiaGameTimer;

	[JsonIgnore]
	public List<int> mafiaGame_toKickList = new List<int>();

	[JsonIgnore]
	public int wasKilled = -1;

	[JsonIgnore]
	public int wasHealed = -1;

	[JsonIgnore]
	public bool doctorHealedYourself;

	[JsonIgnore]
	public int doctorLastHealNumber = -1;

	[JsonIgnore]
	public sbyte doctorLastHealNumberNightStatus;

	[JsonIgnore]
	public int wasFucked = -1;

	public int LobbyIndex { get; set; }

	public string LobbyName { get; set; } = "None";

	public int LobbyPrice { get; set; }

	public string? LobbyPassword { get; set; }

	public int LobbyMode { get; set; }

	public int LobbyMap { get; set; }

	[JsonIgnore]
	public int MaxPlayers { get; set; } = 15;

	[JsonIgnore]
	public int GameStatus { get; set; }

	[JsonIgnore]
	public int GameStartSeconds { get; set; } = 120;

	[JsonIgnore]
	public ConcurrentDictionary<int, Guid> EntryHolds { get; set; } = new ConcurrentDictionary<int, Guid>();

	[JsonIgnore]
	public bool EntriesBurned { get; set; }

	[JsonIgnore]
	public bool Settled { get; set; }

	[JsonIgnore]
	public int SettleGen { get; set; }

	public LobbyData(int index, string name, int price, string password, int lobby_map)
	{
		LobbyIndex = index;
		LobbyName = name;
		LobbyPrice = price;
		LobbyPassword = password;
		LobbyMap = lobby_map;
		MaxPlayers = 15;
		GameStatus = 1;
	}
}
