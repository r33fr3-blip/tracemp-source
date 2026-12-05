using System.Collections.Generic;

namespace NeptuneEvo.Events.Caches;

public class CacheLootSet
{
	public List<CacheLootItem>? Medical { get; set; }

	public List<CacheLootItem>? Technical { get; set; }

	public List<CacheLootItem>? Weapon { get; set; }
}
