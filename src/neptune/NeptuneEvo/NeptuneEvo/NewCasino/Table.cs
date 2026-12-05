using System;
using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.NewCasino;

public class Table
{
	public int TableId;

	public List<ExtPlayer?> Seats = new List<ExtPlayer> { null, null, null, null };

	public bool Process;

	public string? WaitTimeout;

	public string? EndTimeout;

	public DateTime WaitStarted;

	public DateTime ProcessStarted;

	public List<int> WinSpots = new List<int>();

	public string WinNum = "-";

	public int Win;

	public long RoundId;

	public List<string> LastResults = new List<string>();

	public const int MaxLastResults = 10;

	public Table(int table)
	{
		TableId = table;
	}
}
