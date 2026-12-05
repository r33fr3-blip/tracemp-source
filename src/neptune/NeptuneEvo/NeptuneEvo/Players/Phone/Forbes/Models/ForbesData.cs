using System.Collections.Generic;

namespace NeptuneEvo.Players.Phone.Forbes.Models;

public class ForbesData
{
	public List<ForbesList> List = new List<ForbesList>();

	public string Name = "";

	public long Money;

	public long SumMoney;

	public int Lvl;

	public bool IsShowForbes;

	public int CharacterUuid = -1;
}
