using System;
using System.Collections.Generic;
using GTANetworkAPI;

namespace NeptuneEvo.NewCasino;

public class RoulettePlayerData
{
	public List<BetData> AllBets = new List<BetData>();

	public int SelectedTable = -1;

	public DateTime Time = DateTime.Now;

	public List<GTANetworkAPI.Object> BetObjects = new List<GTANetworkAPI.Object>();

	public long WinMoney;

	public uint SeatDim;

	public float SeatX;

	public float SeatY;

	public RoulettePlayerData(int SelectedTable)
	{
		this.SelectedTable = SelectedTable;
	}
}
