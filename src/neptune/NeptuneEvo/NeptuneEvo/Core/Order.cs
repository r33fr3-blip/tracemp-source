using Newtonsoft.Json;

namespace NeptuneEvo.Core;

public class Order
{
	public string Name { get; set; } = "";

	public int Amount { get; set; }

	[JsonIgnore]
	public bool Taked { get; set; }

	[JsonIgnore]
	public int UID { get; set; }

	public Order(string name, int amount)
	{
		Name = name;
		Amount = amount;
		Taked = false;
	}
}
