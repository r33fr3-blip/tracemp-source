using Newtonsoft.Json;

namespace NeptuneEvo.World.Creator.Classes;

public class ClothesData
{
	[JsonProperty("component")]
	public int Component { get; set; }

	[JsonProperty("drawable")]
	public int Drawable { get; set; }

	[JsonProperty("texture")]
	public int Texture { get; set; }
}
