using NeptuneEvo.Chars.Models;

namespace NeptuneEvo.Events.Caches;

public class CacheLootItem
{
	public ItemId ItemId { get; set; }

	public int MinCount { get; set; }

	public int MaxCount { get; set; }

	public bool IsWeapon { get; set; }

	public int? Durability { get; set; }

	public string? Data { get; set; }
}
