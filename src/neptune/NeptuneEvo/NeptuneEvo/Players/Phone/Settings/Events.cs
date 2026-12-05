using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Settings;

public class Events : Script
{
	[CustomEvent("server.phone.settings.removeSim")]
	public void OnRemoveSim(ExtPlayer player)
	{
		Repository.OnRemoveSim(player);
	}

	[CustomEvent("server.phone.settings.air")]
	public void OnUpdateAir(ExtPlayer player)
	{
		Repository.OnUpdateAir(player);
	}

	[CustomEvent("server.phone.settings.forbesVisible")]
	public void OnUpdateForbesVisible(ExtPlayer player)
	{
		Repository.OnUpdateForbesVisible(player);
	}

	[CustomEvent("server.phone.settings.avatar")]
	public void OnUpdateAvatar(ExtPlayer player, string avatar)
	{
		if (InboundArgs.server_phone_settings_avatarArgs.TryParse(new object[1] { avatar }, out var dto, out var _))
		{
			avatar = dto.A0;
			Repository.OnUpdateAvatar(player, avatar);
		}
	}

	[CustomEvent("server.phone.settings.wallpaper")]
	public void OnUpdateWallpaper(ExtPlayer player, string wallpaper)
	{
		if (InboundArgs.server_phone_settings_wallpaperArgs.TryParse(new object[1] { wallpaper }, out var dto, out var _))
		{
			wallpaper = dto.A0;
			Repository.OnUpdateWallpaper(player, wallpaper);
		}
	}

	[CustomEvent("server.phone.settings.bellId")]
	public void OnUpdateBellId(ExtPlayer player, int bellId)
	{
		if (InboundArgs.server_phone_settings_bellIdArgs.TryParse(new object[1] { bellId }, out var dto, out var _))
		{
			bellId = dto.A0;
			Repository.OnUpdateBellId(player, bellId);
		}
	}

	[CustomEvent("server.phone.settings.smsId")]
	public void OnUpdateSmsId(ExtPlayer player, int smsId)
	{
		if (InboundArgs.server_phone_settings_smsIdArgs.TryParse(new object[1] { smsId }, out var dto, out var _))
		{
			smsId = dto.A0;
			Repository.OnUpdateSmsId(player, smsId);
		}
	}
}
