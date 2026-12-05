namespace NeptuneEvo.Chars.Models;

public class wComponentData
{
	public string? Name { get; set; }

	public string? Desc { get; set; }

	public int Price { get; set; }

	public wComponentsType Type { get; set; }

	public int ClipSize { get; set; }

	public ItemId Item { get; set; }

	public wComponentData(string Name, string Desc, int Price, wComponentsType Type)
	{
		this.Name = Name;
		this.Desc = Desc;
		this.Price = Price;
		this.Type = Type;
	}
}
