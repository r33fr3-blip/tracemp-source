using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Weapons;

public class Events : Script
{
	[CustomEvent("server.org.main.weaponsLoad")]
	public void WeaponsLoad(ExtPlayer player)
	{
		Repository.WeaponsLoad(player);
	}

	[CustomEvent("server.org.main.weaponKitLoad")]
	public void WeaponKitLoad(ExtPlayer player, int kitId)
	{
		if (InboundArgs.server_org_main_weaponKitLoadArgs.TryParse(new object[1] { kitId }, out var dto, out var _))
		{
			kitId = dto.A0;
			Repository.WeaponKitLoad(player, kitId);
		}
	}

	[CustomEvent("server.org.main.updateKitName")]
	public void UpdateKitName(ExtPlayer player, int kitId, string name)
	{
		if (InboundArgs.server_org_main_updateKitNameArgs.TryParse(new object[2] { kitId, name }, out var dto, out var _))
		{
			kitId = dto.A0;
			name = dto.A1;
			Repository.UpdateKitName(player, kitId, name);
		}
	}

	[CustomEvent("server.org.main.updateKitAccess")]
	public void UpdateKitAccess(ExtPlayer player, int kitId, string json)
	{
		if (InboundArgs.server_org_main_updateKitAccessArgs.TryParse(new object[2] { kitId, json }, out var dto, out var _))
		{
			kitId = dto.A0;
			json = dto.A1;
			Repository.UpdateKitAccess(player, kitId, json);
		}
	}

	[CustomEvent("server.org.main.updateKitWeapons")]
	public void UpdateKitWeapons(ExtPlayer player, int kitId, string json)
	{
		if (InboundArgs.server_org_main_updateKitWeaponsArgs.TryParse(new object[2] { kitId, json }, out var dto, out var _))
		{
			kitId = dto.A0;
			json = dto.A1;
			Repository.UpdateKitWeapons(player, kitId, json);
		}
	}

	[CustomEvent("server.org.main.createWeaponKit")]
	public void CreateWeaponKit(ExtPlayer player, string name)
	{
		if (InboundArgs.server_org_main_createWeaponKitArgs.TryParse(new object[1] { name }, out var dto, out var _))
		{
			name = dto.A0;
			Repository.CreateWeaponKit(player, name);
		}
	}
}
