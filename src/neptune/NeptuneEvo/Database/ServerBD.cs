using LinqToDB;
using LinqToDB.Data;

namespace Database;

public class ServerBD : DataConnection
{
	public ITable<Reports> PlayerReports => Reports;

	public ITable<AccountLoginHistories> AccountLoginHistory => this.GetTable<AccountLoginHistories>();

	public ITable<AccountDevices> AccountDevices => this.GetTable<AccountDevices>();

	public ITable<Accounts> Accounts => this.GetTable<Accounts>();

	public ITable<Adminaccesses> Adminaccess => this.GetTable<Adminaccesses>();

	public ITable<Advertiseds> Advertised => this.GetTable<Advertiseds>();

	public ITable<Alcoclubs> Alcoclubs => this.GetTable<Alcoclubs>();

	public ITable<AnticheatTriggers> AnticheatTriggers => this.GetTable<AnticheatTriggers>();

	public ITable<ArmorSkinEquippeds> ArmorSkinEquipped => this.GetTable<ArmorSkinEquippeds>();

	public ITable<ArmorSkinUnlocks> ArmorSkinUnlocks => this.GetTable<ArmorSkinUnlocks>();

	public ITable<AtmHistories> AtmHistory => this.GetTable<AtmHistories>();

	public ITable<Atms> Atms => this.GetTable<Atms>();

	public ITable<BannedIps> BannedIps => this.GetTable<BannedIps>();

	public ITable<Banneds> Banned => this.GetTable<Banneds>();

	public ITable<Battlepasses> Battlepass => this.GetTable<Battlepasses>();

	public ITable<Bindcfgs> Bindcfg => this.GetTable<Bindcfgs>();

	public ITable<Bonuscodes> Bonuscodes => this.GetTable<Bonuscodes>();

	public ITable<BusinessInfoPoints> BusinessInfoPoints => this.GetTable<BusinessInfoPoints>();

	public ITable<Businesses> Businesses => this.GetTable<Businesses>();

	public ITable<Businesshistories> Businesshistory => this.GetTable<Businesshistories>();

	public ITable<CRecords> CRecord => this.GetTable<CRecords>();

	public ITable<Cases> Cases => this.GetTable<Cases>();

	public ITable<CctvFineCooldowns> CctvFineCooldowns => this.GetTable<CctvFineCooldowns>();

	public ITable<CctvFinesLogs> CctvFinesLog => this.GetTable<CctvFinesLogs>();

	public ITable<CctvSabotageLogs> CctvSabotageLog => this.GetTable<CctvSabotageLogs>();

	public ITable<CctvSectors> CctvSectors => this.GetTable<CctvSectors>();

	public ITable<Characters> Characters => this.GetTable<Characters>();

	public ITable<Chatcfgs> Chatcfg => this.GetTable<Chatcfgs>();

	public ITable<Compensations> Compensation => this.GetTable<Compensations>();

	public ITable<Containers> Containers => this.GetTable<Containers>();

	public ITable<Customizations> Customization => this.GetTable<Customizations>();

	public ITable<Doorscontrols> Doorscontrol => this.GetTable<Doorscontrols>();

	public ITable<ECandidates> ECandidates => this.GetTable<ECandidates>();

	public ITable<EDevAnimations> EDevAnimations => this.GetTable<EDevAnimations>();

	public ITable<EDevBlips> EDevBlips => this.GetTable<EDevBlips>();

	public ITable<EDevChiptunings> EDevChiptuning => this.GetTable<EDevChiptunings>();

	public ITable<EDevMarketplaceAuctions> EDevMarketplaceAuction => this.GetTable<EDevMarketplaceAuctions>();

	public ITable<EDevMarketplaceItems> EDevMarketplaceItems => this.GetTable<EDevMarketplaceItems>();

	public ITable<EDevMarketplaceProfiles> EDevMarketplaceProfiles => this.GetTable<EDevMarketplaceProfiles>();

	public ITable<EPoints> EPoints => this.GetTable<EPoints>();

	public ITable<EVoters> EVoters => this.GetTable<EVoters>();

	public ITable<Economies> Economy => this.GetTable<Economies>();

	public ITable<FamilyActivities> FamilyActivities => this.GetTable<FamilyActivities>();

	public ITable<Familyzones> Familyzones => this.GetTable<Familyzones>();

	public ITable<FishingJobs> FishingJob => this.GetTable<FishingJobs>();

	public ITable<ForbesJobsLogs> ForbesJobsLog => this.GetTable<ForbesJobsLogs>();

	public ITable<ForbesOrgHistories> ForbesOrgHistory => this.GetTable<ForbesOrgHistories>();

	public ITable<ForbesPlayerHistories> ForbesPlayerHistory => this.GetTable<ForbesPlayerHistories>();

	public ITable<ForbesPlayerSpots> ForbesPlayerSpot => this.GetTable<ForbesPlayerSpots>();

	public ITable<Fracranks> Fracranks => this.GetTable<Fracranks>();

	public ITable<FractionClothingSets> FractionClothingSets => this.GetTable<FractionClothingSets>();

	public ITable<FractionContracts> FractionContracts => this.GetTable<FractionContracts>();

	public ITable<FractionIpadBlacklistLogs> FractionIpadBlacklistLog => this.GetTable<FractionIpadBlacklistLogs>();

	public ITable<FractionIpadBlacklists> FractionIpadBlacklist => this.GetTable<FractionIpadBlacklists>();

	public ITable<FractionIpadLaws> FractionIpadLaws => this.GetTable<FractionIpadLaws>();

	public ITable<FractionIpadLawsModerations> FractionIpadLawsModeration => this.GetTable<FractionIpadLawsModerations>();

	public ITable<FractionSupplyRequests> FractionSupplyRequests => this.GetTable<FractionSupplyRequests>();

	public ITable<Fractionaccesses> Fractionaccess => this.GetTable<Fractionaccesses>();

	public ITable<Fractionlogs> Fractionlogs => this.GetTable<Fractionlogs>();

	public ITable<Fractionranks> Fractionranks => this.GetTable<Fractionranks>();

	public ITable<Fractions> Fractions => this.GetTable<Fractions>();

	public ITable<Fractionvehicles> Fractionvehicles => this.GetTable<Fractionvehicles>();

	public ITable<Friends> Friends => this.GetTable<Friends>();

	public ITable<Furnitures> Furniture => this.GetTable<Furnitures>();

	public ITable<GangCaptureHistories> GangCaptureHistory => this.GetTable<GangCaptureHistories>();

	public ITable<GangCaptureNotificationReads> GangCaptureNotificationRead => this.GetTable<GangCaptureNotificationReads>();

	public ITable<GangCapturePlayerStats> GangCapturePlayerStats => this.GetTable<GangCapturePlayerStats>();

	public ITable<GangHitmanDailies> GangHitmanDaily => this.GetTable<GangHitmanDailies>();

	public ITable<GangHitmanDailyRewards> GangHitmanDailyReward => this.GetTable<GangHitmanDailyRewards>();

	public ITable<GangWarExtras> GangWarExtras => this.GetTable<GangWarExtras>();

	public ITable<Gangspoints> Gangspoints => this.GetTable<Gangspoints>();

	public ITable<Garages> Garages => this.GetTable<Garages>();

	public ITable<Houses> Houses => this.GetTable<Houses>();

	public ITable<IpWhitelists> IpWhitelist => this.GetTable<IpWhitelists>();

	public ITable<ItemsData> ItemsData => this.GetTable<ItemsData>();

	public ITable<Lotteries> Lottery => this.GetTable<Lotteries>();

	public ITable<LotteryPlayers> LotteryPlayers => this.GetTable<LotteryPlayers>();

	public ITable<MarketplaceReports> MarketplaceReports => this.GetTable<MarketplaceReports>();

	public ITable<MineStocks> MineStocks => this.GetTable<MineStocks>();

	public ITable<ResourceWarehouses> ResourceWarehouses => this.GetTable<ResourceWarehouses>();

	public ITable<ResourceVehicleCargo> ResourceVehicleCargo => this.GetTable<ResourceVehicleCargo>();

	public ITable<Moneys> Money => this.GetTable<Moneys>();

	public ITable<Notes> Notes => this.GetTable<Notes>();

	public ITable<OrgCaptureAdmins> OrgCaptureAdmin => this.GetTable<OrgCaptureAdmins>();

	public ITable<OrganizationFreezes> OrganizationFreezes => this.GetTable<OrganizationFreezes>();

	public ITable<OrganizationIpadBlacklistLogs> OrganizationIpadBlacklistLog => this.GetTable<OrganizationIpadBlacklistLogs>();

	public ITable<OrganizationIpadBlacklists> OrganizationIpadBlacklist => this.GetTable<OrganizationIpadBlacklists>();

	public ITable<Organizations> Organizations => this.GetTable<Organizations>();

	public ITable<Orglogs> Orglogs => this.GetTable<Orglogs>();

	public ITable<Orgranks> Orgranks => this.GetTable<Orgranks>();

	public ITable<Orgvehicles> Orgvehicles => this.GetTable<Orgvehicles>();

	public ITable<Pets> Pet => this.GetTable<Pets>();

	public ITable<Phoneinfoes> Phoneinfo => this.GetTable<Phoneinfoes>();

	public ITable<Phonemessages> Phonemessage => this.GetTable<Phonemessages>();

	public ITable<Phonetinders> Phonetinder => this.GetTable<Phonetinders>();

	public ITable<PromocodesNews> PromocodesNew => this.GetTable<PromocodesNews>();

	public ITable<Questschars> Questschar => this.GetTable<Questschars>();

	public ITable<Refferals> Refferals => this.GetTable<Refferals>();

	public ITable<Reports> Reports => this.GetTable<Reports>();

	public ITable<Safes> Safes => this.GetTable<Safes>();

	public ITable<Sessions> Sessions => this.GetTable<Sessions>();

	public ITable<ShopSupplyStocks> ShopSupplyStock => this.GetTable<ShopSupplyStocks>();

	public ITable<VehicleLombards> VehicleLombard => this.GetTable<VehicleLombards>();

	public ITable<Vehicles> Vehicles => this.GetTable<Vehicles>();

	public ITable<Vehicletickets> Vehicleticket => this.GetTable<Vehicletickets>();

	public ITable<Wars> Wars => this.GetTable<Wars>();

	public ITable<Weapons> Weapons => this.GetTable<Weapons>();

	public ServerBD()
	{
	}

	public ServerBD(string configuration)
		: base(configuration)
	{
	}

	public ServerBD(DataOptions options)
		: base(options)
	{
	}

	public ServerBD(DataOptions<ServerBD> options)
		: base(options.Options)
	{
	}
}
