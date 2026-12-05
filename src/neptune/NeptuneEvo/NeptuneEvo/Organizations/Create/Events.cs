using System;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Create;

public class Events : Script
{
	private static readonly nLog Log = new nLog("Organizations.Create.Events");

	[CustomEvent("server.org.create.createFamily")]
	public void CreateFamily(ExtPlayer player, bool isCrime, string orgName, string tag, string mainColor, string ipadTheme, string chatColor, string hqType, int officeId, string logoExt)
	{
		if (!InboundArgs.server_org_create_createFamilyArgs.TryParse(new object[9] { isCrime, orgName, tag, mainColor, ipadTheme, chatColor, hqType, officeId, logoExt }, out var dto, out var _))
		{
			return;
		}
		isCrime = dto.A0;
		orgName = dto.A1;
		tag = dto.A2;
		mainColor = dto.A3;
		ipadTheme = dto.A4;
		chatColor = dto.A5;
		hqType = dto.A6;
		officeId = dto.A7;
		logoExt = dto.A8;
		try
		{
			if (logoExt == null)
			{
				logoExt = "png";
			}
			Repository.CreateFamily(player, isCrime, orgName, tag, mainColor, ipadTheme, chatColor, hqType, officeId, logoExt);
		}
		catch (Exception arg)
		{
			Log.Write($"CreateFamily Exception: {arg}");
		}
	}

	[CustomEvent("server.org.create.complete")]
	public void Complete(ExtPlayer player, int orgId, string logoUrl)
	{
		if (!InboundArgs.server_org_create_completeArgs.TryParse(new object[2] { orgId, logoUrl }, out var dto, out var _))
		{
			return;
		}
		orgId = dto.A0;
		logoUrl = dto.A1;
		try
		{
			if (logoUrl == null)
			{
				logoUrl = "";
			}
			Repository.Complete(player, orgId, logoUrl);
		}
		catch (Exception arg)
		{
			Log.Write($"Complete Exception: {arg}");
		}
	}
}
