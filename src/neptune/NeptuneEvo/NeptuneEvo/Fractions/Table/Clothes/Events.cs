using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Table.Clothes;

public class Events : Script
{
	[CustomEvent("server.frac.main.clothesLoad")]
	public void ClothesLoad(ExtPlayer player)
	{
		Repository.ClothesLoad(player);
	}

	[CustomEvent("server.frac.main.clothesUpdate")]
	public void ClothesUpdate(ExtPlayer player, string name, string newName, int rank, bool gender)
	{
		if (InboundArgs.server_frac_main_clothesUpdateArgs.TryParse(new object[4] { name, newName, rank, gender }, out var dto, out var _))
		{
			name = dto.A0;
			newName = dto.A1;
			rank = dto.A2;
			gender = dto.A3;
			Repository.ClothesUpdate(player, name, newName, rank, gender);
		}
	}

	[CustomEvent("server.frac.main.clothesDelete")]
	public void ClothesDelete(ExtPlayer player, string name, bool gender)
	{
		if (InboundArgs.server_frac_main_clothesDeleteArgs.TryParse(new object[2] { name, gender }, out var dto, out var _))
		{
			Repository.ClothesDelete(player, dto.A0 ?? string.Empty, dto.A1);
		}
	}

	[CustomEvent("server.frac.main.clothesSetActive")]
	public void ClothesSetActive(ExtPlayer player, string name, bool gender, bool active)
	{
		if (InboundArgs.server_frac_main_clothesSetActiveArgs.TryParse(new object[3] { name, gender, active }, out var dto, out var _))
		{
			Repository.ClothesSetActive(player, dto.A0 ?? string.Empty, dto.A1, dto.A2);
		}
	}

	[CustomEvent("server.frac.wardrobe.select")]
	public void WardrobeSelect(ExtPlayer player, string action)
	{
		if (InboundArgs.server_frac_wardrobe_selectArgs.TryParse(new object[1] { action }, out var dto, out var _))
		{
			FractionClothingSets.WardrobeSelect(player, dto.A0 ?? string.Empty);
		}
	}

	[CustomEvent("server.table.editClothingSet")]
	public void EditClothingSet(ExtPlayer player, string name, int id, int texture)
	{
		if (InboundArgs.server_table_editClothingSetArgs.TryParse(new object[3] { name, id, texture }, out var dto, out var _))
		{
			name = dto.A0;
			id = dto.A1;
			texture = dto.A2;
			Repository.EditClothingSet(player, name, id, texture);
		}
	}
}
