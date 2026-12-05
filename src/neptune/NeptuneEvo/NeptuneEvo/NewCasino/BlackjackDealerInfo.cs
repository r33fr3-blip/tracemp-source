using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.NewCasino;

public class BlackjackDealerInfo
{
	public List<ExtPlayer> Players = new List<ExtPlayer>();

	public List<ExtPlayer> GamePlayers = new List<ExtPlayer>();

	public List<string> Hand = new List<string>();

	public List<string> Cards = new List<string>();

	public List<int> Chairs = new List<int>();

	public bool GameRunning;
}
