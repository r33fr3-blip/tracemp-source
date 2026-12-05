using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Gallery;

public class Events : Script
{
	[CustomEvent("server.phone.addGallery")]
	public void AddGallery(ExtPlayer player, string link)
	{
		if (InboundArgs.server_phone_addGalleryArgs.TryParse(new object[1] { link }, out var dto, out var _))
		{
			link = dto.A0;
			Repository.AddGallery(player, link);
		}
	}

	[CustomEvent("server.phone.uploadPhoto")]
	public void UploadPhoto(ExtPlayer player, string base64)
	{
		if (InboundArgs.server_phone_uploadPhotoArgs.TryParse(new object[1] { base64 }, out var dto, out var _))
		{
			Repository.UploadPhoto(player, dto.A0);
		}
	}

	[CustomEvent("server.phone.dellGallery")]
	public void DellGallery(ExtPlayer player, string link)
	{
		if (InboundArgs.server_phone_dellGalleryArgs.TryParse(new object[1] { link }, out var dto, out var _))
		{
			link = dto.A0;
			Repository.DellGallery(player, link);
		}
	}
}
