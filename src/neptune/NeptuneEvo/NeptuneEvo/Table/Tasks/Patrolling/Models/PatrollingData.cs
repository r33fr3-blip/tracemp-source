using GTANetworkAPI;
using NeptuneEvo.Fractions.Models;

namespace NeptuneEvo.Table.Tasks.Patrolling.Models;

public class PatrollingData
{
	public Vector3 Position;

	public NeptuneEvo.Fractions.Models.Fractions Fraction;

	public bool IsAir;

	public PatrollingData(Vector3 position, NeptuneEvo.Fractions.Models.Fractions fraction, bool isAir)
	{
		Position = position;
		Fraction = fraction;
		IsAir = isAir;
	}
}
