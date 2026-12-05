using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Table.Bizwar;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Fractions.Table.Modules;

public class Events : Script
{
	[CustomEvent("server.frac.main.balanceLoad")]
	public void BalanceLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_balanceLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "balance", query);
		}
	}

	[CustomEvent("server.frac.main.databaseLoad")]
	public void DatabaseLoad(ExtPlayer player, string? tab = null)
	{
		if (InboundArgs.server_frac_main_databaseLoadArgs.TryParse(new object[1] { tab ?? "" }, out var dto, out var _))
		{
			tab = dto.A0;
			Repository.Load(player, "database", tab);
		}
	}

	[CustomEvent("server.frac.main.blacklistLoad")]
	public void BlacklistLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_blacklistLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "blacklist", query);
		}
	}

	[CustomEvent("server.frac.main.storeLoad")]
	public void StoreLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_storeLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "store", query);
		}
	}

	[CustomEvent("server.frac.main.callsLoad")]
	public void CallsLoad(ExtPlayer player)
	{
		Repository.Load(player, "calls");
	}

	[CustomEvent("server.frac.main.finesLoad")]
	public void FinesLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_finesLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "fines", query);
		}
	}

	[CustomEvent("server.frac.main.bonusesLoad")]
	public void BonusesLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_bonusesLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "bonuses", query);
		}
	}

	[CustomEvent("server.frac.main.camerasLoad")]
	public void CamerasLoad(ExtPlayer player)
	{
		Repository.Load(player, "cameras");
	}

	[CustomEvent("server.frac.main.deliveriesLoad")]
	public void DeliveriesLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_deliveriesLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "deliveries", query);
		}
	}

	[CustomEvent("server.frac.main.controlLoad")]
	public void ControlLoad(ExtPlayer player)
	{
		Repository.Load(player, "control");
	}

	[CustomEvent("server.frac.main.perkTreeLoad")]
	public void PerkTreeLoad(ExtPlayer player)
	{
		Repository.Load(player, "perkTree");
	}

	[CustomEvent("server.frac.main.contractsLoad")]
	public void ContractsLoad(ExtPlayer player)
	{
		Repository.Load(player, "contracts");
	}

	[CustomEvent("server.frac.main.captureMapLoad")]
	public void CaptureMapLoad(ExtPlayer player)
	{
		Repository.Load(player, "captureMap");
	}

	[CustomEvent("server.frac.main.newsLoad")]
	public void NewsLoad(ExtPlayer player)
	{
		Repository.Load(player, "news");
	}

	[CustomEvent("server.frac.main.lawsLoad")]
	public void LawsLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_lawsLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "laws", query);
		}
	}

	[CustomEvent("server.frac.main.taxationLoad")]
	public void TaxationLoad(ExtPlayer player)
	{
		Repository.Load(player, "taxation");
	}

	[CustomEvent("server.frac.main.financingLoad")]
	public void FinancingLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_financingLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "financing", query);
		}
	}

	[CustomEvent("server.frac.main.dispatcherLoad")]
	public void DispatcherLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_dispatcherLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "dispatcher", query);
		}
	}

	[CustomEvent("server.frac.main.advertisementLoad")]
	public void AdvertisementLoad(ExtPlayer player, string? query = null)
	{
		if (InboundArgs.server_frac_main_advertisementLoadArgs.TryParse(new object[1] { query ?? "" }, out var dto, out var _))
		{
			query = dto.A0;
			Repository.Load(player, "advertisement", query);
		}
	}

	[CustomEvent("server.frac.main.familyInfoLoad")]
	public void FamilyInfoLoad(ExtPlayer player)
	{
		Repository.Load(player, "familyInfo");
	}

	[CustomEvent("server.frac.main.balanceAction")]
	public void BalanceAction(ExtPlayer player, string type, long amount, string comment)
	{
		if (InboundArgs.server_frac_main_balanceActionArgs.TryParse(new object[3] { type, amount, comment }, out var dto, out var _))
		{
			type = dto.A0;
			amount = dto.A1;
			comment = dto.A2;
			Repository.BalanceAction(player, type, amount, comment ?? "");
		}
	}

	[CustomEvent("server.frac.main.databaseSearch")]
	public void DatabaseSearch(ExtPlayer player, string query, string tab)
	{
		if (InboundArgs.server_frac_main_databaseSearchArgs.TryParse(new object[2] { query, tab }, out var dto, out var _))
		{
			query = dto.A0;
			tab = dto.A1;
			Repository.DatabaseSearch(player, query ?? "", tab ?? "players");
		}
	}

	[CustomEvent("server.frac.main.databasePlayerLoad")]
	public void DatabasePlayerLoad(ExtPlayer player, string uid, string tab)
	{
		if (InboundArgs.server_frac_main_databasePlayerLoadArgs.TryParse(new object[2] { uid, tab }, out var dto, out var _))
		{
			uid = dto.A0;
			tab = dto.A1;
			Repository.DatabasePlayerLoad(player, uid ?? "", tab ?? "history");
		}
	}

	[CustomEvent("server.frac.main.callsAccept")]
	public void CallsAccept(ExtPlayer player, int callId)
	{
		if (InboundArgs.server_frac_main_callsAcceptArgs.TryParse(new object[1] { callId }, out var dto, out var _))
		{
			callId = dto.A0;
			Repository.CallsAccept(player, callId);
		}
	}

	[CustomEvent("server.frac.main.blacklistAdd")]
	public void BlacklistAdd(ExtPlayer player, string name, string uid, string reason)
	{
		if (InboundArgs.server_frac_main_blacklistAddArgs.TryParse(new object[3] { name, uid, reason }, out var dto, out var _))
		{
			name = dto.A0;
			uid = dto.A1;
			reason = dto.A2;
			Repository.BlacklistAdd(player, name, uid, reason);
		}
	}

	[CustomEvent("server.frac.main.blacklistRemove")]
	public void BlacklistRemove(ExtPlayer player, string uid, string reason)
	{
		if (InboundArgs.server_frac_main_blacklistRemoveArgs.TryParse(new object[2] { uid, reason }, out var dto, out var _))
		{
			uid = dto.A0;
			reason = dto.A1;
			Repository.BlacklistRemove(player, uid, reason);
		}
	}

	[CustomEvent("server.frac.main.bonusPay")]
	public void BonusPay(ExtPlayer player, string uid, long sum, string comment)
	{
		if (InboundArgs.server_frac_main_bonusPayArgs.TryParse(new object[3] { uid, sum, comment }, out var dto, out var _))
		{
			uid = dto.A0;
			sum = dto.A1;
			comment = dto.A2;
			Repository.BonusPay(player, uid, sum, comment ?? "");
		}
	}

	[CustomEvent("server.frac.main.finesIssue")]
	public void FinesIssue(ExtPlayer player, string uid, long sum, string reason)
	{
		if (InboundArgs.server_frac_main_finesIssueArgs.TryParse(new object[3] { uid, sum, reason }, out var dto, out var _))
		{
			uid = dto.A0;
			sum = dto.A1;
			reason = dto.A2;
			Repository.FinesIssue(player, uid ?? "", sum, reason ?? "");
		}
	}

	[CustomEvent("server.frac.main.perkTreeBuy")]
	public void PerkTreeBuy(ExtPlayer player, string type)
	{
		if (InboundArgs.server_frac_main_perkTreeBuyArgs.TryParse(new object[1] { type }, out var dto, out var _))
		{
			type = dto.A0;
			Repository.PerkTreeBuy(player, type);
		}
	}

	[CustomEvent("server.frac.main.moduleAction")]
	public void ModuleAction(ExtPlayer player, string module, string action, string payload)
	{
		if (InboundArgs.server_frac_main_moduleActionArgs.TryParse(new object[3] { module, action, payload }, out var dto, out var _))
		{
			module = dto.A0;
			action = dto.A1;
			payload = dto.A2;
			Repository.ModuleAction(player, module, action, payload ?? "");
		}
	}

	[CustomEvent("server.frac.main.bizwarLoad")]
	public void BizwarLoad(ExtPlayer player)
	{
		NeptuneEvo.Fractions.Table.Bizwar.Repository.Load(player);
	}

	[CustomEvent("server.frac.main.bizwarCapture")]
	public void BizwarCapture(ExtPlayer player, int bizId)
	{
		if (InboundArgs.server_frac_main_bizwarCaptureArgs.TryParse(new object[1] { bizId }, out var dto, out var _))
		{
			bizId = dto.A0;
			NeptuneEvo.Fractions.Table.Bizwar.Repository.Capture(player, bizId);
		}
	}
}
