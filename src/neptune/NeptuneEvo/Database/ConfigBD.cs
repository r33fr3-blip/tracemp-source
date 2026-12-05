using LinqToDB;
using LinqToDB.Data;

namespace Database;

public class ConfigBD : DataConnection
{
	public ITable<ArmorSkinsFemales> ArmorSkinsFemale => this.GetTable<ArmorSkinsFemales>();

	public ITable<ArmorSkinsMales> ArmorSkinsMale => this.GetTable<ArmorSkinsMales>();

	public ITable<BarberFemaleBeards> BarberFemaleBeard => this.GetTable<BarberFemaleBeards>();

	public ITable<BarberFemaleBodies> BarberFemaleBody => this.GetTable<BarberFemaleBodies>();

	public ITable<BarberFemaleEyebrows> BarberFemaleEyebrows => this.GetTable<BarberFemaleEyebrows>();

	public ITable<BarberFemaleEyes> BarberFemaleEyes => this.GetTable<BarberFemaleEyes>();

	public ITable<BarberFemaleHair> BarberFemaleHair => this.GetTable<BarberFemaleHair>();

	public ITable<BarberFemaleLips> BarberFemaleLips => this.GetTable<BarberFemaleLips>();

	public ITable<BarberFemaleMakeups> BarberFemaleMakeup => this.GetTable<BarberFemaleMakeups>();

	public ITable<BarberFemalePalettes> BarberFemalePalette => this.GetTable<BarberFemalePalettes>();

	public ITable<BarberMaleBeards> BarberMaleBeard => this.GetTable<BarberMaleBeards>();

	public ITable<BarberMaleBodies> BarberMaleBody => this.GetTable<BarberMaleBodies>();

	public ITable<BarberMaleEyebrows> BarberMaleEyebrows => this.GetTable<BarberMaleEyebrows>();

	public ITable<BarberMaleEyes> BarberMaleEyes => this.GetTable<BarberMaleEyes>();

	public ITable<BarberMaleHair> BarberMaleHair => this.GetTable<BarberMaleHair>();

	public ITable<BarberMaleLips> BarberMaleLips => this.GetTable<BarberMaleLips>();

	public ITable<BarberMaleMakeups> BarberMaleMakeup => this.GetTable<BarberMaleMakeups>();

	public ITable<BarberMalePalettes> BarberMalePalette => this.GetTable<BarberMalePalettes>();

	public ITable<BusProducts> BusProducts => this.GetTable<BusProducts>();

	public ITable<ClothesFemaleAccessories> ClothesFemaleAccessories => this.GetTable<ClothesFemaleAccessories>();

	public ITable<ClothesFemaleBodyarmors> ClothesFemaleBodyarmors => this.GetTable<ClothesFemaleBodyarmors>();

	public ITable<ClothesFemaleBracelets> ClothesFemaleBracelets => this.GetTable<ClothesFemaleBracelets>();

	public ITable<ClothesFemaleBugs> ClothesFemaleBugs => this.GetTable<ClothesFemaleBugs>();

	public ITable<ClothesFemaleDecals> ClothesFemaleDecals => this.GetTable<ClothesFemaleDecals>();

	public ITable<ClothesFemaleEars> ClothesFemaleEars => this.GetTable<ClothesFemaleEars>();

	public ITable<ClothesFemaleGlasses> ClothesFemaleGlasses => this.GetTable<ClothesFemaleGlasses>();

	public ITable<ClothesFemaleHats> ClothesFemaleHats => this.GetTable<ClothesFemaleHats>();

	public ITable<ClothesFemaleLegs> ClothesFemaleLegs => this.GetTable<ClothesFemaleLegs>();

	public ITable<ClothesFemaleMasks> ClothesFemaleMasks => this.GetTable<ClothesFemaleMasks>();

	public ITable<ClothesFemaleShoes> ClothesFemaleShoes => this.GetTable<ClothesFemaleShoes>();

	public ITable<ClothesFemaleTops> ClothesFemaleTops => this.GetTable<ClothesFemaleTops>();

	public ITable<ClothesFemaleTorsos> ClothesFemaleTorsos => this.GetTable<ClothesFemaleTorsos>();

	public ITable<ClothesFemaleWatches> ClothesFemaleWatches => this.GetTable<ClothesFemaleWatches>();

	public ITable<ClothesMaleAccessories> ClothesMaleAccessories => this.GetTable<ClothesMaleAccessories>();

	public ITable<ClothesMaleBodyarmors> ClothesMaleBodyarmors => this.GetTable<ClothesMaleBodyarmors>();

	public ITable<ClothesMaleBracelets> ClothesMaleBracelets => this.GetTable<ClothesMaleBracelets>();

	public ITable<ClothesMaleBugs> ClothesMaleBugs => this.GetTable<ClothesMaleBugs>();

	public ITable<ClothesMaleDecals> ClothesMaleDecals => this.GetTable<ClothesMaleDecals>();

	public ITable<ClothesMaleEars> ClothesMaleEars => this.GetTable<ClothesMaleEars>();

	public ITable<ClothesMaleGlasses> ClothesMaleGlasses => this.GetTable<ClothesMaleGlasses>();

	public ITable<ClothesMaleHats> ClothesMaleHats => this.GetTable<ClothesMaleHats>();

	public ITable<ClothesMaleLegs> ClothesMaleLegs => this.GetTable<ClothesMaleLegs>();

	public ITable<ClothesMaleMasks> ClothesMaleMasks => this.GetTable<ClothesMaleMasks>();

	public ITable<ClothesMaleShoes> ClothesMaleShoes => this.GetTable<ClothesMaleShoes>();

	public ITable<ClothesMaleTops> ClothesMaleTops => this.GetTable<ClothesMaleTops>();

	public ITable<ClothesMaleTorsos> ClothesMaleTorsos => this.GetTable<ClothesMaleTorsos>();

	public ITable<ClothesMaleWatches> ClothesMaleWatches => this.GetTable<ClothesMaleWatches>();

	public ITable<Monthlyloginawards> Monthlyloginawards => this.GetTable<Monthlyloginawards>();

	public ITable<Ores> Ores => this.GetTable<Ores>();

	public ITable<Roulettes> Roulette => this.GetTable<Roulettes>();

	public ITable<Systemstates> Systemstate => this.GetTable<Systemstates>();

	public ITable<TattooHeads> TattooHead => this.GetTable<TattooHeads>();

	public ITable<TattooLeftarms> TattooLeftarm => this.GetTable<TattooLeftarms>();

	public ITable<TattooLeftlegs> TattooLeftleg => this.GetTable<TattooLeftlegs>();

	public ITable<TattooRightarms> TattooRightarm => this.GetTable<TattooRightarms>();

	public ITable<TattooRightlegs> TattooRightleg => this.GetTable<TattooRightlegs>();

	public ITable<TattooTorsoes> TattooTorso => this.GetTable<TattooTorsoes>();

	public ITable<VehInfo> VehInfo => this.GetTable<VehInfo>();

	public ITable<Monthlyloginawards> Monthlyloginaward => Monthlyloginawards;

	public ConfigBD()
	{
	}

	public ConfigBD(string configuration)
		: base(configuration)
	{
	}

	public ConfigBD(DataOptions options)
		: base(options)
	{
	}

	public ConfigBD(DataOptions<ConfigBD> options)
		: base(options.Options)
	{
	}
}
