using System.Collections.Generic;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class DSchoolData
{
	public ExtVehicle? Vehicle { get; set; }

	public byte License { get; set; } = byte.MaxValue;

	public short Check { get; set; } = -1;

	public DrivingSchoolPhase Phase { get; set; }

	public bool IsDriving => Phase != DrivingSchoolPhase.Idle;

	public List<ExtColShape>? ExamColShapes { get; set; }
}
