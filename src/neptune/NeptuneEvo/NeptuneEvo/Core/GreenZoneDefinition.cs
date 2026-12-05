using System.Collections.Generic;

namespace NeptuneEvo.Core;

public class GreenZoneDefinition
{
	public int id { get; set; }

	public float height { get; set; }

	public List<GreenZoneVertex>? vertices { get; set; }
}
