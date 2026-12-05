using System;
using System.Linq;
using LinqToDB;

namespace Database;

public static class TableExtensions
{
	public static ArmorSkinsFemales Find(this ITable<ArmorSkinsFemales> table, int Id)
	{
		return table.FirstOrDefault((ArmorSkinsFemales t) => t.Id == Id);
	}

	public static ArmorSkinsMales Find(this ITable<ArmorSkinsMales> table, int Id)
	{
		return table.FirstOrDefault((ArmorSkinsMales t) => t.Id == Id);
	}

	public static BarberFemaleBeards Find(this ITable<BarberFemaleBeards> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleBeards t) => t.Id == Id);
	}

	public static BarberFemaleBodies Find(this ITable<BarberFemaleBodies> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleBodies t) => t.Id == Id);
	}

	public static BarberFemaleEyebrows Find(this ITable<BarberFemaleEyebrows> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleEyebrows t) => t.Id == Id);
	}

	public static BarberFemaleEyes Find(this ITable<BarberFemaleEyes> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleEyes t) => t.Id == Id);
	}

	public static BarberFemaleHair Find(this ITable<BarberFemaleHair> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleHair t) => t.Id == Id);
	}

	public static BarberFemaleLips Find(this ITable<BarberFemaleLips> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleLips t) => t.Id == Id);
	}

	public static BarberFemaleMakeups Find(this ITable<BarberFemaleMakeups> table, int Id)
	{
		return table.FirstOrDefault((BarberFemaleMakeups t) => t.Id == Id);
	}

	public static BarberFemalePalettes Find(this ITable<BarberFemalePalettes> table, int Id)
	{
		return table.FirstOrDefault((BarberFemalePalettes t) => t.Id == Id);
	}

	public static BarberMaleBeards Find(this ITable<BarberMaleBeards> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleBeards t) => t.Id == Id);
	}

	public static BarberMaleBodies Find(this ITable<BarberMaleBodies> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleBodies t) => t.Id == Id);
	}

	public static BarberMaleEyebrows Find(this ITable<BarberMaleEyebrows> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleEyebrows t) => t.Id == Id);
	}

	public static BarberMaleEyes Find(this ITable<BarberMaleEyes> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleEyes t) => t.Id == Id);
	}

	public static BarberMaleHair Find(this ITable<BarberMaleHair> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleHair t) => t.Id == Id);
	}

	public static BarberMaleLips Find(this ITable<BarberMaleLips> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleLips t) => t.Id == Id);
	}

	public static BarberMaleMakeups Find(this ITable<BarberMaleMakeups> table, int Id)
	{
		return table.FirstOrDefault((BarberMaleMakeups t) => t.Id == Id);
	}

	public static BarberMalePalettes Find(this ITable<BarberMalePalettes> table, int Id)
	{
		return table.FirstOrDefault((BarberMalePalettes t) => t.Id == Id);
	}

	public static BusProducts Find(this ITable<BusProducts> table, string Name)
	{
		return table.FirstOrDefault((BusProducts t) => t.Name == Name);
	}

	public static ClothesFemaleAccessories Find(this ITable<ClothesFemaleAccessories> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleAccessories t) => t.Id == Id);
	}

	public static ClothesFemaleBodyarmors Find(this ITable<ClothesFemaleBodyarmors> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleBodyarmors t) => t.Id == Id);
	}

	public static ClothesFemaleBracelets Find(this ITable<ClothesFemaleBracelets> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleBracelets t) => t.Id == Id);
	}

	public static ClothesFemaleBugs Find(this ITable<ClothesFemaleBugs> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleBugs t) => t.Id == Id);
	}

	public static ClothesFemaleDecals Find(this ITable<ClothesFemaleDecals> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleDecals t) => t.Id == Id);
	}

	public static ClothesFemaleEars Find(this ITable<ClothesFemaleEars> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleEars t) => t.Id == Id);
	}

	public static ClothesFemaleGlasses Find(this ITable<ClothesFemaleGlasses> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleGlasses t) => t.Id == Id);
	}

	public static ClothesFemaleHats Find(this ITable<ClothesFemaleHats> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleHats t) => t.Id == Id);
	}

	public static ClothesFemaleLegs Find(this ITable<ClothesFemaleLegs> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleLegs t) => t.Id == Id);
	}

	public static ClothesFemaleMasks Find(this ITable<ClothesFemaleMasks> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleMasks t) => t.Id == Id);
	}

	public static ClothesFemaleShoes Find(this ITable<ClothesFemaleShoes> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleShoes t) => t.Id == Id);
	}

	public static ClothesFemaleTops Find(this ITable<ClothesFemaleTops> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleTops t) => t.Id == Id);
	}

	public static ClothesFemaleTorsos Find(this ITable<ClothesFemaleTorsos> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleTorsos t) => t.Id == Id);
	}

	public static ClothesFemaleWatches Find(this ITable<ClothesFemaleWatches> table, int Id)
	{
		return table.FirstOrDefault((ClothesFemaleWatches t) => t.Id == Id);
	}

	public static ClothesMaleAccessories Find(this ITable<ClothesMaleAccessories> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleAccessories t) => t.Id == Id);
	}

	public static ClothesMaleBodyarmors Find(this ITable<ClothesMaleBodyarmors> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleBodyarmors t) => t.Id == Id);
	}

	public static ClothesMaleBracelets Find(this ITable<ClothesMaleBracelets> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleBracelets t) => t.Id == Id);
	}

	public static ClothesMaleBugs Find(this ITable<ClothesMaleBugs> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleBugs t) => t.Id == Id);
	}

	public static ClothesMaleDecals Find(this ITable<ClothesMaleDecals> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleDecals t) => t.Id == Id);
	}

	public static ClothesMaleEars Find(this ITable<ClothesMaleEars> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleEars t) => t.Id == Id);
	}

	public static ClothesMaleGlasses Find(this ITable<ClothesMaleGlasses> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleGlasses t) => t.Id == Id);
	}

	public static ClothesMaleHats Find(this ITable<ClothesMaleHats> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleHats t) => t.Id == Id);
	}

	public static ClothesMaleLegs Find(this ITable<ClothesMaleLegs> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleLegs t) => t.Id == Id);
	}

	public static ClothesMaleMasks Find(this ITable<ClothesMaleMasks> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleMasks t) => t.Id == Id);
	}

	public static ClothesMaleShoes Find(this ITable<ClothesMaleShoes> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleShoes t) => t.Id == Id);
	}

	public static ClothesMaleTops Find(this ITable<ClothesMaleTops> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleTops t) => t.Id == Id);
	}

	public static ClothesMaleTorsos Find(this ITable<ClothesMaleTorsos> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleTorsos t) => t.Id == Id);
	}

	public static ClothesMaleWatches Find(this ITable<ClothesMaleWatches> table, int Id)
	{
		return table.FirstOrDefault((ClothesMaleWatches t) => t.Id == Id);
	}

	public static Monthlyloginawards Find(this ITable<Monthlyloginawards> table, int AutoId)
	{
		return table.FirstOrDefault((Monthlyloginawards t) => t.AutoId == AutoId);
	}

	public static Ores Find(this ITable<Ores> table, int Index)
	{
		return table.FirstOrDefault((Ores t) => t.Index == Index);
	}

	public static Roulettes Find(this ITable<Roulettes> table, int AutoId)
	{
		return table.FirstOrDefault((Roulettes t) => t.AutoId == AutoId);
	}

	public static Systemstates Find(this ITable<Systemstates> table, string Name)
	{
		return table.FirstOrDefault((Systemstates t) => t.Name == Name);
	}

	public static TattooHeads Find(this ITable<TattooHeads> table, int Id)
	{
		return table.FirstOrDefault((TattooHeads t) => t.Id == Id);
	}

	public static TattooLeftarms Find(this ITable<TattooLeftarms> table, int Id)
	{
		return table.FirstOrDefault((TattooLeftarms t) => t.Id == Id);
	}

	public static TattooLeftlegs Find(this ITable<TattooLeftlegs> table, int Id)
	{
		return table.FirstOrDefault((TattooLeftlegs t) => t.Id == Id);
	}

	public static TattooRightarms Find(this ITable<TattooRightarms> table, int Id)
	{
		return table.FirstOrDefault((TattooRightarms t) => t.Id == Id);
	}

	public static TattooRightlegs Find(this ITable<TattooRightlegs> table, int Id)
	{
		return table.FirstOrDefault((TattooRightlegs t) => t.Id == Id);
	}

	public static TattooTorsoes Find(this ITable<TattooTorsoes> table, int Id)
	{
		return table.FirstOrDefault((TattooTorsoes t) => t.Id == Id);
	}

	public static VehInfo Find(this ITable<VehInfo> table, string VehId)
	{
		return table.FirstOrDefault((VehInfo t) => t.VehId == VehId);
	}

	public static AccountLoginHistories Find(this ITable<AccountLoginHistories> table, int Id)
	{
		return table.FirstOrDefault((AccountLoginHistories t) => t.Id == Id);
	}

	public static Accounts Find(this ITable<Accounts> table, long Id)
	{
		return table.FirstOrDefault((Accounts t) => t.Id == Id);
	}

	public static Adminaccesses Find(this ITable<Adminaccesses> table, string Command)
	{
		return table.FirstOrDefault((Adminaccesses t) => t.Command == Command);
	}

	public static Advertiseds Find(this ITable<Advertiseds> table, int ID)
	{
		return table.FirstOrDefault((Advertiseds t) => t.ID == ID);
	}

	public static Alcoclubs Find(this ITable<Alcoclubs> table, uint Id)
	{
		return table.FirstOrDefault((Alcoclubs t) => t.Id == Id);
	}

	public static AnticheatTriggers Find(this ITable<AnticheatTriggers> table, int Id)
	{
		return table.FirstOrDefault((AnticheatTriggers t) => t.Id == Id);
	}

	public static ArmorSkinEquippeds Find(this ITable<ArmorSkinEquippeds> table, int CharacterUuid, string DrawableKey)
	{
		return table.FirstOrDefault((ArmorSkinEquippeds t) => t.CharacterUuid == CharacterUuid && t.DrawableKey == DrawableKey);
	}

	public static ArmorSkinUnlocks Find(this ITable<ArmorSkinUnlocks> table, int CharacterUuid)
	{
		return table.FirstOrDefault((ArmorSkinUnlocks t) => t.CharacterUuid == CharacterUuid);
	}

	public static AtmHistories Find(this ITable<AtmHistories> table, int Autoid)
	{
		return table.FirstOrDefault((AtmHistories t) => t.Autoid == Autoid);
	}

	public static Atms Find(this ITable<Atms> table, uint Id)
	{
		return table.FirstOrDefault((Atms t) => t.Id == Id);
	}

	public static BannedIps Find(this ITable<BannedIps> table, int Id)
	{
		return table.FirstOrDefault((BannedIps t) => t.Id == Id);
	}

	public static Banneds Find(this ITable<Banneds> table, int Id)
	{
		return table.FirstOrDefault((Banneds t) => t.Id == Id);
	}

	public static Battlepasses Find(this ITable<Battlepasses> table, int AutoId)
	{
		return table.FirstOrDefault((Battlepasses t) => t.AutoId == AutoId);
	}

	public static Bindcfgs Find(this ITable<Bindcfgs> table, int Uuid)
	{
		return table.FirstOrDefault((Bindcfgs t) => t.Uuid == Uuid);
	}

	public static Bonuscodes Find(this ITable<Bonuscodes> table, string Code)
	{
		return table.FirstOrDefault((Bonuscodes t) => t.Code == Code);
	}

	public static BusinessInfoPoints Find(this ITable<BusinessInfoPoints> table, int Id)
	{
		return table.FirstOrDefault((BusinessInfoPoints t) => t.Id == Id);
	}

	public static Businesses Find(this ITable<Businesses> table, int Id)
	{
		return table.FirstOrDefault((Businesses t) => t.Id == Id);
	}

	public static Businesshistories Find(this ITable<Businesshistories> table, int Autoid)
	{
		return table.FirstOrDefault((Businesshistories t) => t.Autoid == Autoid);
	}

	public static CRecords Find(this ITable<CRecords> table, int Id)
	{
		return table.FirstOrDefault((CRecords t) => t.Id == Id);
	}

	public static Cases Find(this ITable<Cases> table, int Id)
	{
		return table.FirstOrDefault((Cases t) => t.Id == Id);
	}

	public static CctvFineCooldowns Find(this ITable<CctvFineCooldowns> table, int HolderUuid)
	{
		return table.FirstOrDefault((CctvFineCooldowns t) => t.HolderUuid == HolderUuid);
	}

	public static CctvFinesLogs Find(this ITable<CctvFinesLogs> table, ulong Id)
	{
		return table.FirstOrDefault((CctvFinesLogs t) => t.Id == Id);
	}

	public static CctvSabotageLogs Find(this ITable<CctvSabotageLogs> table, ulong Id)
	{
		return table.FirstOrDefault((CctvSabotageLogs t) => t.Id == Id);
	}

	public static CctvSectors Find(this ITable<CctvSectors> table, uint Id)
	{
		return table.FirstOrDefault((CctvSectors t) => t.Id == Id);
	}

	public static Characters Find(this ITable<Characters> table, int Uuid)
	{
		return table.FirstOrDefault((Characters t) => t.Uuid == Uuid);
	}

	public static Chatcfgs Find(this ITable<Chatcfgs> table, int Uuid)
	{
		return table.FirstOrDefault((Chatcfgs t) => t.Uuid == Uuid);
	}

	public static Compensations Find(this ITable<Compensations> table, int AutoId)
	{
		return table.FirstOrDefault((Compensations t) => t.AutoId == AutoId);
	}

	public static Containers Find(this ITable<Containers> table, int Id)
	{
		return table.FirstOrDefault((Containers t) => t.Id == Id);
	}

	public static Customizations Find(this ITable<Customizations> table, int Uuid)
	{
		return table.FirstOrDefault((Customizations t) => t.Uuid == Uuid);
	}

	public static Doorscontrols Find(this ITable<Doorscontrols> table, string Id)
	{
		return table.FirstOrDefault((Doorscontrols t) => t.Id == Id);
	}

	public static ECandidates Find(this ITable<ECandidates> table, int ID)
	{
		return table.FirstOrDefault((ECandidates t) => t.ID == ID);
	}

	public static EDevAnimations Find(this ITable<EDevAnimations> table, int Uuid)
	{
		return table.FirstOrDefault((EDevAnimations t) => t.Uuid == Uuid);
	}

	public static EDevBlips Find(this ITable<EDevBlips> table, int Id)
	{
		return table.FirstOrDefault((EDevBlips t) => t.Id == Id);
	}

	public static EDevChiptunings Find(this ITable<EDevChiptunings> table, int VehicleId)
	{
		return table.FirstOrDefault((EDevChiptunings t) => t.VehicleId == VehicleId);
	}

	public static EDevMarketplaceAuctions Find(this ITable<EDevMarketplaceAuctions> table, int Id)
	{
		return table.FirstOrDefault((EDevMarketplaceAuctions t) => t.Id == Id);
	}

	public static EDevMarketplaceItems Find(this ITable<EDevMarketplaceItems> table, int Id)
	{
		return table.FirstOrDefault((EDevMarketplaceItems t) => t.Id == Id);
	}

	public static EDevMarketplaceProfiles Find(this ITable<EDevMarketplaceProfiles> table, int Uuid)
	{
		return table.FirstOrDefault((EDevMarketplaceProfiles t) => t.Uuid == Uuid);
	}

	public static EPoints Find(this ITable<EPoints> table, int ID)
	{
		return table.FirstOrDefault((EPoints t) => t.ID == ID);
	}

	public static EVoters Find(this ITable<EVoters> table, int ID)
	{
		return table.FirstOrDefault((EVoters t) => t.ID == ID);
	}

	public static Economies Find(this ITable<Economies> table, sbyte DONOTUSE)
	{
		return table.FirstOrDefault((Economies t) => t.DONOTUSE == DONOTUSE);
	}

	public static FamilyActivities Find(this ITable<FamilyActivities> table, int Id)
	{
		return table.FirstOrDefault((FamilyActivities t) => t.Id == Id);
	}

	public static Familyzones Find(this ITable<Familyzones> table, int Id)
	{
		return table.FirstOrDefault((Familyzones t) => t.Id == Id);
	}

	public static FishingJobs Find(this ITable<FishingJobs> table, int Uuid)
	{
		return table.FirstOrDefault((FishingJobs t) => t.Uuid == Uuid);
	}

	public static ForbesJobsLogs Find(this ITable<ForbesJobsLogs> table, long Id)
	{
		return table.FirstOrDefault((ForbesJobsLogs t) => t.Id == Id);
	}

	public static ForbesOrgHistories Find(this ITable<ForbesOrgHistories> table, long Id)
	{
		return table.FirstOrDefault((ForbesOrgHistories t) => t.Id == Id);
	}

	public static ForbesPlayerHistories Find(this ITable<ForbesPlayerHistories> table, long Id)
	{
		return table.FirstOrDefault((ForbesPlayerHistories t) => t.Id == Id);
	}

	public static ForbesPlayerSpots Find(this ITable<ForbesPlayerSpots> table, int CharacterUuid)
	{
		return table.FirstOrDefault((ForbesPlayerSpots t) => t.CharacterUuid == CharacterUuid);
	}

	public static FractionClothingSets Find(this ITable<FractionClothingSets> table, int Id)
	{
		return table.FirstOrDefault((FractionClothingSets t) => t.Id == Id);
	}

	public static FractionContracts Find(this ITable<FractionContracts> table, int FractionId)
	{
		return table.FirstOrDefault((FractionContracts t) => t.FractionId == FractionId);
	}

	public static FractionIpadBlacklistLogs Find(this ITable<FractionIpadBlacklistLogs> table, int Id)
	{
		return table.FirstOrDefault((FractionIpadBlacklistLogs t) => t.Id == Id);
	}

	public static FractionIpadBlacklists Find(this ITable<FractionIpadBlacklists> table, int Id)
	{
		return table.FirstOrDefault((FractionIpadBlacklists t) => t.Id == Id);
	}

	public static FractionIpadLaws Find(this ITable<FractionIpadLaws> table, int Id)
	{
		return table.FirstOrDefault((FractionIpadLaws t) => t.Id == Id);
	}

	public static FractionIpadLawsModerations Find(this ITable<FractionIpadLawsModerations> table, int LogId)
	{
		return table.FirstOrDefault((FractionIpadLawsModerations t) => t.LogId == LogId);
	}

	public static FractionSupplyRequests Find(this ITable<FractionSupplyRequests> table, uint Id)
	{
		return table.FirstOrDefault((FractionSupplyRequests t) => t.Id == Id);
	}

	public static Fractionaccesses Find(this ITable<Fractionaccesses> table, int Fraction)
	{
		return table.FirstOrDefault((Fractionaccesses t) => t.Fraction == Fraction);
	}

	public static Fractionlogs Find(this ITable<Fractionlogs> table, int AutoId)
	{
		return table.FirstOrDefault((Fractionlogs t) => t.AutoId == AutoId);
	}

	public static Fractionranks Find(this ITable<Fractionranks> table, int Fraction, int Rank)
	{
		return table.FirstOrDefault((Fractionranks t) => t.Fraction == Fraction && t.Rank == Rank);
	}

	public static Fractions Find(this ITable<Fractions> table, int Id)
	{
		return table.FirstOrDefault((Fractions t) => t.Id == Id);
	}

	public static Fractionvehicles Find(this ITable<Fractionvehicles> table, int Id)
	{
		return table.FirstOrDefault((Fractionvehicles t) => t.Id == Id);
	}

	public static Friends Find(this ITable<Friends> table, string First, string Second)
	{
		return table.FirstOrDefault((Friends t) => t.First == First && t.Second == Second);
	}

	public static Furnitures Find(this ITable<Furnitures> table, int Uuid)
	{
		return table.FirstOrDefault((Furnitures t) => t.Uuid == Uuid);
	}

	public static GangCaptureHistories Find(this ITable<GangCaptureHistories> table, int Id)
	{
		return table.FirstOrDefault((GangCaptureHistories t) => t.Id == Id);
	}

	public static GangCaptureNotificationReads Find(this ITable<GangCaptureNotificationReads> table, ushort FractionId, ushort WarId)
	{
		return table.FirstOrDefault((GangCaptureNotificationReads t) => t.FractionId == FractionId && t.WarId == WarId);
	}

	public static GangCapturePlayerStats Find(this ITable<GangCapturePlayerStats> table, int Id)
	{
		return table.FirstOrDefault((GangCapturePlayerStats t) => t.Id == Id);
	}

	public static GangHitmanDailies Find(this ITable<GangHitmanDailies> table, int FractionId, DateTime StatDate)
	{
		return table.FirstOrDefault((GangHitmanDailies t) => t.FractionId == FractionId && t.StatDate == StatDate);
	}

	public static GangHitmanDailyRewards Find(this ITable<GangHitmanDailyRewards> table, DateTime StatDate)
	{
		return table.FirstOrDefault((GangHitmanDailyRewards t) => t.StatDate == StatDate);
	}

	public static GangWarExtras Find(this ITable<GangWarExtras> table, ushort WarId)
	{
		return table.FirstOrDefault((GangWarExtras t) => t.WarId == WarId);
	}

	public static Gangspoints Find(this ITable<Gangspoints> table, int Id)
	{
		return table.FirstOrDefault((Gangspoints t) => t.Id == Id);
	}

	public static Garages Find(this ITable<Garages> table, int Id)
	{
		return table.FirstOrDefault((Garages t) => t.Id == Id);
	}

	public static Houses Find(this ITable<Houses> table, int Id)
	{
		return table.FirstOrDefault((Houses t) => t.Id == Id);
	}

	public static IpWhitelists Find(this ITable<IpWhitelists> table, int Id)
	{
		return table.FirstOrDefault((IpWhitelists t) => t.Id == Id);
	}

	public static ItemsData Find(this ITable<ItemsData> table, int AutoId)
	{
		return table.FirstOrDefault((ItemsData t) => t.AutoId == AutoId);
	}

	public static Lotteries Find(this ITable<Lotteries> table, uint Number)
	{
		return table.FirstOrDefault((Lotteries t) => t.Number == Number);
	}

	public static LotteryPlayers Find(this ITable<LotteryPlayers> table, int Id)
	{
		return table.FirstOrDefault((LotteryPlayers t) => t.Id == Id);
	}

	public static MarketplaceReports Find(this ITable<MarketplaceReports> table, int Id)
	{
		return table.FirstOrDefault((MarketplaceReports t) => t.Id == Id);
	}

	public static MineStocks Find(this ITable<MineStocks> table, int Id)
	{
		return table.FirstOrDefault((MineStocks t) => t.Id == Id);
	}

	public static ResourceWarehouses Find(this ITable<ResourceWarehouses> table, int Id)
	{
		return table.FirstOrDefault((ResourceWarehouses t) => t.Id == Id);
	}

	public static ResourceVehicleCargo Find(this ITable<ResourceVehicleCargo> table, int AutoId)
	{
		return table.FirstOrDefault((ResourceVehicleCargo t) => t.AutoId == AutoId);
	}

	public static Moneys Find(this ITable<Moneys> table, int Id)
	{
		return table.FirstOrDefault((Moneys t) => t.Id == Id);
	}

	public static Notes Find(this ITable<Notes> table, int ItemId)
	{
		return table.FirstOrDefault((Notes t) => t.ItemId == ItemId);
	}

	public static OrgCaptureAdmins Find(this ITable<OrgCaptureAdmins> table, int OrganizationId)
	{
		return table.FirstOrDefault((OrgCaptureAdmins t) => t.OrganizationId == OrganizationId);
	}

	public static OrganizationFreezes Find(this ITable<OrganizationFreezes> table, int Id)
	{
		return table.FirstOrDefault((OrganizationFreezes t) => t.Id == Id);
	}

	public static OrganizationIpadBlacklistLogs Find(this ITable<OrganizationIpadBlacklistLogs> table, int Id)
	{
		return table.FirstOrDefault((OrganizationIpadBlacklistLogs t) => t.Id == Id);
	}

	public static OrganizationIpadBlacklists Find(this ITable<OrganizationIpadBlacklists> table, int Id)
	{
		return table.FirstOrDefault((OrganizationIpadBlacklists t) => t.Id == Id);
	}

	public static Organizations Find(this ITable<Organizations> table, int Organization)
	{
		return table.FirstOrDefault((Organizations t) => t.Organization == Organization);
	}

	public static Orglogs Find(this ITable<Orglogs> table, int AutoId)
	{
		return table.FirstOrDefault((Orglogs t) => t.AutoId == AutoId);
	}

	public static Orgvehicles Find(this ITable<Orgvehicles> table, int Organization, sbyte Position)
	{
		return table.FirstOrDefault((Orgvehicles t) => t.Organization == Organization && t.Position == Position);
	}

	public static Pets Find(this ITable<Pets> table, int AutoId)
	{
		return table.FirstOrDefault((Pets t) => t.AutoId == AutoId);
	}

	public static Phoneinfoes Find(this ITable<Phoneinfoes> table, int Uuid)
	{
		return table.FirstOrDefault((Phoneinfoes t) => t.Uuid == Uuid);
	}

	public static Phonemessages Find(this ITable<Phonemessages> table, int AutoId)
	{
		return table.FirstOrDefault((Phonemessages t) => t.AutoId == AutoId);
	}

	public static Phonetinders Find(this ITable<Phonetinders> table, int Uuid)
	{
		return table.FirstOrDefault((Phonetinders t) => t.Uuid == Uuid);
	}

	public static PromocodesNews Find(this ITable<PromocodesNews> table, string Promo)
	{
		return table.FirstOrDefault((PromocodesNews t) => t.Promo == Promo);
	}

	public static Questschars Find(this ITable<Questschars> table, int QAutoId)
	{
		return table.FirstOrDefault((Questschars t) => t.QAutoId == QAutoId);
	}

	public static Refferals Find(this ITable<Refferals> table, int Uuid)
	{
		return table.FirstOrDefault((Refferals t) => t.Uuid == Uuid);
	}

	public static Reports Find(this ITable<Reports> table, int Id)
	{
		return table.FirstOrDefault((Reports t) => t.Id == Id);
	}

	public static Safes Find(this ITable<Safes> table, int Id)
	{
		return table.FirstOrDefault((Safes t) => t.Id == Id);
	}

	public static Sessions Find(this ITable<Sessions> table, string Hash)
	{
		return table.FirstOrDefault((Sessions t) => t.Hash == Hash);
	}

	public static ShopSupplyStocks Find(this ITable<ShopSupplyStocks> table, string ShopType, string ItemKey)
	{
		return table.FirstOrDefault((ShopSupplyStocks t) => t.ShopType == ShopType && t.ItemKey == ItemKey);
	}

	public static VehicleLombards Find(this ITable<VehicleLombards> table, uint Id)
	{
		return table.FirstOrDefault((VehicleLombards t) => t.Id == Id);
	}

	public static Vehicles Find(this ITable<Vehicles> table, int AutoId)
	{
		return table.FirstOrDefault((Vehicles t) => t.AutoId == AutoId);
	}

	public static Vehicletickets Find(this ITable<Vehicletickets> table, int AutoId)
	{
		return table.FirstOrDefault((Vehicletickets t) => t.AutoId == AutoId);
	}

	public static Wars Find(this ITable<Wars> table, short Id)
	{
		return table.FirstOrDefault((Wars t) => t.Id == Id);
	}

	public static Weapons Find(this ITable<Weapons> table, int Id)
	{
		return table.FirstOrDefault((Weapons t) => t.Id == Id);
	}

	public static RubDonations Find(this ITable<RubDonations> table, int Id)
	{
		return table.FirstOrDefault((RubDonations t) => t.Id == Id);
	}

	public static Verifyconfirmhandlers Find(this ITable<Verifyconfirmhandlers> table, string Hash)
	{
		return table.FirstOrDefault((Verifyconfirmhandlers t) => t.Hash == Hash);
	}

	public static Verifyconfirms Find(this ITable<Verifyconfirms> table, string Hash)
	{
		return table.FirstOrDefault((Verifyconfirms t) => t.Hash == Hash);
	}
}
