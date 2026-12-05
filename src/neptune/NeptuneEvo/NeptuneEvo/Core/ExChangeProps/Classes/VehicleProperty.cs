namespace NeptuneEvo.Core.ExChangeProps.Classes;

public class VehicleProperty
{
	public class TuningData
	{
		public int Engine { get; set; }

		public int Turbo { get; set; }

		public int Suspension { get; set; }

		public int Transmission { get; set; }
	}

	public string? Model { get; set; }

	public string? Name { get; set; }

	public string? Number { get; set; }

	public int Mile { get; set; }

	public TuningData? Tun { get; set; }
}
