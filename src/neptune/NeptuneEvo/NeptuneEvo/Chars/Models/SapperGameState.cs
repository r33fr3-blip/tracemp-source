using System.Collections.Generic;

namespace NeptuneEvo.Chars.Models;

public class SapperGameState
{
	public int BetAmount { get; set; }

	public int CurrentStep { get; set; }

	public List<List<int>>? Field { get; set; }

	public List<int> ValidMoves { get; set; } = new List<int>();
}
