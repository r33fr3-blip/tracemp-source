using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Phone.Contacts;

public class Events : Script
{
	[CustomEvent("server.phone.addContact")]
	public void AddContact(ExtPlayer player, int number, string name, string avatar)
	{
		if (InboundArgs.server_phone_addContactArgs.TryParse(new object[3] { number, name, avatar }, out var dto, out var _))
		{
			number = dto.A0;
			name = dto.A1;
			avatar = dto.A2;
			Repository.AddContact(player, number, name, avatar);
		}
	}

	[CustomEvent("server.phone.updateContact")]
	public void UpdateContact(ExtPlayer player, int number, string name, string avatar)
	{
		if (InboundArgs.server_phone_updateContactArgs.TryParse(new object[3] { number, name, avatar }, out var dto, out var _))
		{
			number = dto.A0;
			name = dto.A1;
			avatar = dto.A2;
			Repository.UpdateContact(player, number, name, avatar);
		}
	}

	[CustomEvent("server.phone.dellContact")]
	public void DeleteContact(ExtPlayer player, int number)
	{
		if (InboundArgs.server_phone_dellContactArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.DeleteContact(player, number);
		}
	}
}
