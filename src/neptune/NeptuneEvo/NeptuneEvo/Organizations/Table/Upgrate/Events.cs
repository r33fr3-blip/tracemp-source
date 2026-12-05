using System;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Organizations.Table.Upgrate;

public class Events : Script
{
	[CustomEvent("server.org.main.getUpgrate")]
	public void GetUpgrate(ExtPlayer player)
	{
		Repository.GetData(player);
	}

	[CustomEvent("server.org.main.buyUpgrate")]
	public void OnBuy(ExtPlayer player, string type)
	{
		if (InboundArgs.server_org_main_buyUpgrateArgs.TryParse(new object[1] { type }, out var dto, out var _))
		{
			type = dto.A0;
			Repository.OnBuy(player, type);
		}
	}

	[CustomEvent("server.org.main.updateName")]
	public async Task UpdateName(ExtPlayer player, string newName)
	{
		if (!InboundArgs.server_org_main_updateNameArgs.TryParse(new object[1] { newName }, out var dto, out var _))
		{
			return;
		}
		newName = dto.A0;
		try
		{
			if (await Manager.UpdateOrganizationName(player, newName).ConfigureAwait(continueOnCapturedContext: false))
			{
				await Trigger.RunOnMainThreadAsync(() =>
				{
					Repository.GetData(player);
				}, "UpdateName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Upgrate\\Events.cs", 40).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
