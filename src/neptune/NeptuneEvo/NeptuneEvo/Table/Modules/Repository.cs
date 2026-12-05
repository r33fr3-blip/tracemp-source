using System;
using System.Collections.Generic;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Modules;

public static class Repository
{
	public static bool TryLoadCommon(ExtPlayer player, TableSideKind side, string module, string? tab = null)
	{
		if (string.IsNullOrWhiteSpace(module))
		{
			return false;
		}
		module = module.Trim();
		if (module == "control")
		{
			object value;
			try
			{
				value = ControlHelper.BuildPayload();
			}
			catch (Exception arg)
			{
				value = new
				{
					control = new List<object>()
				};
				Console.WriteLine($"[Table.Modules.Repository] control BuildPayload failed: {arg}");
			}
			Trigger.ClientEvent(player, TableSideEvents.ControlInit(side), JsonConvert.SerializeObject(value));
			return true;
		}
		if (side == TableSideKind.Fraction)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return false;
			}
			FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null)
			{
				return false;
			}
			switch (module)
			{
			case "balance":
				BalanceHelper.LoadFractionBalance(player, fractionData, tab);
				return true;
			case "blacklist":
				NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.LoadAsync(player, fractionData.Id, tab);
				return true;
			case "bonuses":
				BonusesHelper.LoadFractionAsync(player, fractionData, tab);
				return true;
			case "store":
				StoreHelper.LoadFractionAsync(player, fractionData, tab);
				return true;
			case "fines":
				FinesHelper.LoadAsync(player, fractionData.Id, tab);
				return true;
			default:
				return false;
			}
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return false;
		}
		OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			return false;
		}
		switch (module)
		{
		case "balance":
			BalanceHelper.LoadOrganizationBalance(player, organizationData, tab);
			return true;
		case "blacklist":
			NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.LoadAsync(player, organizationData.Id, tab);
			return true;
		case "bonuses":
			BonusesHelper.LoadOrgAsync(player, organizationData, tab);
			return true;
		case "store":
			StoreHelper.LoadOrgAsync(player, organizationData, tab);
			return true;
		default:
			return false;
		}
	}
}
