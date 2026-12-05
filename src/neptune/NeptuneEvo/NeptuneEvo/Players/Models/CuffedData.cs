namespace NeptuneEvo.Players.Models;

public class CuffedData
{
	public bool Cuffed { get; set; }

	public bool CuffedByCop { get; set; }

	public bool CuffedByMafia { get; set; }

	public int? CuffedByPlayerId { get; set; }
}
