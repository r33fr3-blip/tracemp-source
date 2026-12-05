using System.Collections.Generic;

namespace NeptuneEvo.Core;

public class Tattoo
{
	public string? Dictionary { get; set; }

	public string? Hash { get; set; }

	public List<int>? Slots { get; set; }

	public Tattoo(string dictionary, string hash, List<int> slots)
	{
		Dictionary = dictionary;
		Hash = hash;
		Slots = slots;
	}
}
