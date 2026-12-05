using System.Collections.Generic;

namespace Redage.SDK.Models;

public class ArmorSkinCatalogDualBuckets
{
	public List<ArmorSkinCatalogEntry> Type1 { get; set; } = new List<ArmorSkinCatalogEntry>();

	public List<ArmorSkinCatalogEntry> Type2 { get; set; } = new List<ArmorSkinCatalogEntry>();
}
