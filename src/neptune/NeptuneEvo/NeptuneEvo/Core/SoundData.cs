namespace NeptuneEvo.Core;

public class SoundData
{
	public object? id { get; set; }

	public double volume { get; set; } = 0.75;

	public bool looped { get; set; }

	public bool loop { get; set; }

	public int maxDistance { get; set; } = 10;

	public int dimension { get; set; }

	public int rolloffFactor { get; set; } = 1;

	public int refDistance { get; set; } = 1;

	public int startOffsetPercent { get; set; }

	public PannerAttr? pannerAttr { get; set; }

	public int fade { get; set; } = 1000;

	public int syncAudio { get; set; }
}
