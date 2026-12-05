using System.Collections.Generic;

namespace Redage.SDK.Models;

public class ArmorSkinCatalogSettings
{
	public List<ArmorSkinCatalogEntry> LightCivilian = new List<ArmorSkinCatalogEntry>();

	public Dictionary<string, List<ArmorSkinCatalogEntry>> LightGangs = new Dictionary<string, List<ArmorSkinCatalogEntry>>();

	public ArmorSkinCatalogDualBuckets LightGovernment = new ArmorSkinCatalogDualBuckets();

	public ArmorSkinCatalogDualBuckets HeavyGovernment = new ArmorSkinCatalogDualBuckets();

	public void EnsureDefaults()
	{
		if (LightCivilian == null)
		{
			LightCivilian = new List<ArmorSkinCatalogEntry>();
		}
		if (LightGangs == null)
		{
			LightGangs = new Dictionary<string, List<ArmorSkinCatalogEntry>>();
		}
		if (LightGovernment == null)
		{
			LightGovernment = new ArmorSkinCatalogDualBuckets();
		}
		else
		{
			if (LightGovernment.Type1 == null)
			{
				LightGovernment.Type1 = new List<ArmorSkinCatalogEntry>();
			}
			if (LightGovernment.Type2 == null)
			{
				LightGovernment.Type2 = new List<ArmorSkinCatalogEntry>();
			}
		}
		if (HeavyGovernment == null)
		{
			HeavyGovernment = new ArmorSkinCatalogDualBuckets();
			return;
		}
		if (HeavyGovernment.Type1 == null)
		{
			HeavyGovernment.Type1 = new List<ArmorSkinCatalogEntry>();
		}
		if (HeavyGovernment.Type2 == null)
		{
			HeavyGovernment.Type2 = new List<ArmorSkinCatalogEntry>();
		}
	}
}
