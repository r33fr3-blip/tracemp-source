namespace NeptuneEvo.Chars.Models;

public class ItemStruct
{
	public string? Location { get; set; }

	public int Index { get; set; }

	public InventoryItemData? Item { get; set; }

	public ItemStruct(string? Location, int Index, InventoryItemData? Item)
	{
		this.Location = Location;
		this.Index = Index;
		this.Item = Item;
	}
}
