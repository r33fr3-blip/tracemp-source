using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events;
using NeptuneEvo.Events.Halloween;
using NeptuneEvo.Events.HummerWars;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Crafting;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class WeaponRepository : Script
{
	internal enum Hash
	{
		Knife = -1716189206,
		Nightstick = 1737195953,
		Hammer = 1317494643,
		Bat = -1786099057,
		Crowbar = -2067956739,
		GolfClub = 1141786504,
		Bottle = -102323637,
		Dagger = -1834847097,
		Hatchet = -102973651,
		KnuckleDuster = -656458692,
		Machete = -581044007,
		Flashlight = -1951375401,
		SwitchBlade = -538741184,
		PoolCue = -1810795771,
		Wrench = 419712736,
		BattleAxe = -853065399,
		StoneHatchet = 940833800,
		Pistol = 453432689,
		CombatPistol = 1593441988,
		Pistol50 = -1716589765,
		SNSPistol = -1076751822,
		HeavyPistol = -771403250,
		VintagePistol = 137902532,
		MarksmanPistol = -598887786,
		Revolver = -1045183535,
		APPistol = 584646201,
		StunGun = 911657153,
		FlareGun = 1198879012,
		DoubleAction = -1746263880,
		PistolMk2 = -1075685676,
		SNSPistolMk2 = -2009644972,
		RevolverMk2 = -879347409,
		RayPistol = -1355376991,
		CeramicPistol = 727643628,
		NavyRevolver = -1853920116,
		SupernaturalRevolver = 1969216953,
		MicroSMG = 324215364,
		MachinePistol = -619010992,
		SMG = 736523883,
		AssaultSMG = -270015777,
		CombatPDW = 171789620,
		MG = -1660422300,
		CombatMG = 2144741730,
		Gusenberg = 1627465347,
		MiniSMG = -1121678507,
		SMGMk2 = 2024373456,
		CombatMGMk2 = -608341376,
		RayCarbine = 1198256469,
		AssaultRifle = -1074790547,
		CarbineRifle = -2084633992,
		AdvancedRifle = -1357824103,
		SpecialCarbine = -1063057011,
		BullpupRifle = 2132975508,
		CompactRifle = 1649403952,
		AssaultRifleMk2 = 961495388,
		CarbineRifleMk2 = -86904375,
		SpecialCarbineMk2 = -1768145561,
		BullpupRifleMk2 = -2066285827,
		MilitaryRifle = -1658906650,
		TacticalRifle = -774507221,
		TacticalSMG = 350597077,
		BattleRifle = 1924557585,
		StunRod = -624951259,
		HeavyRifle = -947031628,
		PrecisionRifle = 1853742572,
		CombatShotgun = 94989220,
		CombatRifle = -621661739,
		SniperRifle = 100416529,
		HeavySniper = 205991906,
		MarksmanRifle = -952879014,
		HeavySniperMk2 = 177293209,
		MarksmanRifleMk2 = 1785463520,
		PumpShotgun = 487013001,
		SawnOffShotgun = 2017895192,
		BullpupShotgun = -1654528753,
		AssaultShotgun = -494615257,
		Musket = -1466123874,
		HeavyShotgun = 984333226,
		DoubleBarrelShotgun = -275439685,
		SweeperShotgun = 317205821,
		PumpShotgunMk2 = 1432025498,
		GrenadeLauncher = -1568386805,
		RPG = -1312131151,
		Minigun = 1119849093,
		Firework = 2138347493,
		Railgun = 1834241177,
		HomingLauncher = 1672152130,
		GrenadeLauncherSmoke = 1305664598,
		CompactGrenadeLauncher = 125959754,
		Widowmaker = -1238556825,
		Grenade = -1813897027,
		StickyBomb = 741814745,
		ProximityMine = -1420407917,
		BZGas = -1600701090,
		Molotov = 615608432,
		FireExtinguisher = 101631238,
		PetrolCan = 883325847,
		Flare = 1233104067,
		Ball = 600439132,
		Snowball = 126349499,
		SmokeGrenade = -37975472,
		PipeBomb = -1169823560,
		Parachute = -72657034,
		Glock = 651271362,
		BrandnewAssaultRifleMk2 = 566595867,
		BrandnewCarbineRifleMk2 = -682692445,
		BrandnewCombatMGMk2 = -1830362125,
		BrandnewHeavyRifle = -1159690244,
		BrandnewHeavyShotgun = -1545134127,
		BrandnewHeavySniperMk2 = 1564954246,
		BrandnewTacticalRifle = -1585111558,
		BrandnewTacticalSMG = -688591196,
		BrandnewGusenberg = 1381806550,
		BrandnewRedAssaultRifleMk2 = 87406708,
		BrandnewRedCarbineRifleMk2 = 1574788720,
		BrandnewRedCombatMGMk2 = 1677387020,
		BrandnewRedHeavyRifle = -1980232325,
		BrandnewRedHeavyShotgun = -191449047,
		BrandnewRedHeavySniperMk2 = -1329305987,
		BrandnewRedTacticalRifle = 988922181,
		BrandnewRedTacticalSMG = 1762210883,
		BrandnewRedGusenberg = -1072524633,
		SkinBiscuitGusenberg = 416330935,
		SkinBiscuitAssaultRifleMk2 = -1109371201,
		SkinBiscuitCarbineRifleMk2 = -2135355543,
		SkinBiscuitCombatMGMk2 = -1565113422,
		SkinBiscuitTacticalSMG = -1404001794,
		SkinBiscuitHeavyRifle = -1370289448,
		SkinBiscuitHeavySniperMk2 = -462984345,
		SkinBiscuitTacticalRifle = -884343200,
		SkinBiscuitHeavyShotgun = -833132268,
		SkinBonusGusenberg = -1284343607,
		SkinBonusAssaultRifleMk2 = 206767096,
		SkinBonusCarbineRifleMk2 = -1287494454,
		SkinBonusCombatMGMk2 = -90126024,
		SkinBonusTacticalSMG = -918164929,
		SkinBonusHeavyRifle = 237204120,
		SkinBonusHeavySniperMk2 = 271227950,
		SkinBonusTacticalRifle = -1922451356,
		SkinBonusHeavyShotgun = 727805525,
		SkinCandyAssaultRifleMk2 = -240489213,
		SkinCandyCarbineRifle = -350120206,
		SkinCandyCarbineRifleMk2 = -1219489342,
		SkinCandyHeavyShotgun = 639441308,
		SkinCandyHeavySniper = 421516220,
		SkinCandyHeavySniperMk2 = -1152351046,
		SkinCandyMachinePistol = 2043994950,
		SkinCandyRevolver = -330662678,
		SkinChromeGusenberg = -1675828168,
		SkinChromeAssaultRifleMk2 = -2116183589,
		SkinChromeCarbineRifleMk2 = -1858147574,
		SkinChromeCombatMGMk2 = -509286797,
		SkinChromeTacticalSMG = -1666959425,
		SkinChromeHeavyRifle = -1043257113,
		SkinChromeHeavySniperMk2 = -452166062,
		SkinChromeTacticalRifle = -1963773613,
		SkinChromeHeavyShotgun = 801487983,
		SkinCosmicAssaultRifleMk2 = 1688703627,
		SkinCosmicCarbineRifleMk2 = 862453524,
		SkinCosmicCombatMGMk2 = 363962318,
		SkinCosmicTacticalSMG = 1932767251,
		SkinCosmicHeavyRifle = 1714882825,
		SkinCosmicTacticalRifle = -1560807189,
		SkinCosmicHeavyShotgun = -21470442,
		SkinCosmicSpecialCarbineMk2 = -669690268,
		SkinCosmicHeavySniperMk2 = -1293709521,
		SkinCrimsoneAPPistol = -511149165,
		SkinCrimsoneAssaultRifle = -1982472930,
		SkinCrimsoneAssaultRifleMk2 = 1283347984,
		SkinCrimsoneBullpupRifle = -1613147989,
		SkinCrimsoneCarbineRifle = 1376892589,
		SkinCrimsoneCarbineRifleMk2 = -800925325,
		SkinCrimsoneGusenberg = -626013825,
		SkinCrimsoneHeavyPistol = -1831460543,
		SkinCrimsoneHeavySniperMk2 = 1701054168,
		SkinCrimsoneMachinePistol = 847622055,
		SkinCrimsoneRevolver = 791175516,
		SkinCrimsoneMarksmanPistol = 1414948252,
		SkinCrimsoneSpecialCarbine = 348845421,
		SkinCrimsoneVintagePistol = -1014451926,
		SkinCrossTacticalSMG = 1417968959,
		SkinCrossHeavyShotgun = 1134594285,
		SkinCrossSpecialCarbineMk2 = -2012768328,
		SkinDarkgoldCombatMGMk2 = 496220440,
		SkinDarkgoldTacticalSMG = 593768464,
		SkinDarkgoldHeavyRifle = 1408029360,
		SkinDarkgoldHeavySniperMk2 = -1653346687,
		SkinDarkgoldHeavyShotgun = -1992087187,
		SkinDarkgoldSpecialCarbineMk2 = 1942441757,
		SkinFireGusenberg = 1519099088,
		SkinFireAssaultRifleMk2 = 227175855,
		SkinFireCarbineRifleMk2 = 1775248290,
		SkinFireCombatMGMk2 = -1616030775,
		SkinFireTacticalSMG = 1195523268,
		SkinFireHeavyRifle = 686644437,
		SkinFireHeavySniperMk2 = -66191296,
		SkinFireTacticalRifle = -98366691,
		SkinFireHeavyShotgun = 1686259353,
		SkinFlameAPPistol = -1956522085,
		SkinFlameAssaultRifle = -1453501791,
		SkinFlameAssaultRifleMk2 = -1081097113,
		SkinFlameBullpupRifle = 1214956044,
		SkinFlameCarbineRifle = 1030664306,
		SkinFlameCarbineRifleMk2 = 1083548805,
		SkinFlameGusenberg = 2008631392,
		SkinFlameHeavyPistol = -1757678718,
		SkinFlameHeavySniperMk2 = -325589586,
		SkinFlameMachinePistol = -609084301,
		SkinFlameRevolver = 1570222777,
		SkinFlameMarksmanPistol = -1710729342,
		SkinFlameSpecialCarbine = -998423555,
		SkinFlameVintagePistol = 1064953846,
		SkinFlowerGusenberg = -2018371325,
		SkinFlowerAssaultRifleMk2 = -2020128500,
		SkinFlowerCarbineRifleMk2 = 1507026597,
		SkinFlowerCombatMGMk2 = -1871645855,
		SkinFlowerTacticalSMG = 486177365,
		SkinFlowerHeavyRifle = -1788764300,
		SkinFlowerHeavySniperMk2 = -1279997595,
		SkinFlowerTacticalRifle = -873144733,
		SkinFlowerHeavyShotgun = -1177284378,
		SkinFrozenGusenberg = -608266819,
		SkinFrozenAssaultRifleMk2 = 1091201065,
		SkinFrozenCarbineRifleMk2 = -1363310760,
		SkinFrozenCombatMGMk2 = 181403328,
		SkinFrozenTacticalSMG = -949820208,
		SkinFrozenHeavyRifle = -367613717,
		SkinFrozenHeavySniperMk2 = 966335440,
		SkinFrozenTacticalRifle = 87201128,
		SkinFrozenHeavyShotgun = -1481730287,
		SkinGhostGusenberg = 1284405908,
		SkinGhostAssaultRifleMk2 = 29321256,
		SkinGhostCarbineRifleMk2 = 1403215271,
		SkinGhostCombatMGMk2 = -1958609946,
		SkinGhostTacticalSMG = -1425493647,
		SkinGhostHeavyRifle = -2144769261,
		SkinGhostHeavySniperMk2 = 945057284,
		SkinGhostTacticalRifle = -937010106,
		SkinGhostHeavyShotgun = -278132224,
		SkinGothicGusenberg = -1040724054,
		SkinGothicAssaultRifleMk2 = 892046496,
		SkinGothicCarbineRifleMk2 = 1845397145,
		SkinGothicCombatMGMk2 = 1120631847,
		SkinGothicTacticalSMG = 1615661012,
		SkinGothicHeavyRifle = 372833745,
		SkinGothicHeavySniperMk2 = -1542739771,
		SkinGothicTacticalRifle = 1589410086,
		SkinGothicHeavyShotgun = -2120530760,
		SkinGrillsGusenberg = -1860020951,
		SkinGrillsAssaultRifleMk2 = 829610333,
		SkinGrillsCarbineRifleMk2 = 785008475,
		SkinGrillsCombatMGMk2 = -582519238,
		SkinGrillsTacticalSMG = -1514039278,
		SkinGrillsHeavyRifle = 2010676011,
		SkinGrillsHeavySniperMk2 = -413605918,
		SkinGrillsTacticalRifle = 1883342297,
		SkinGrillsHeavyShotgun = 916989367,
		SkinIcedAssaultRifleMk2 = -76127535,
		SkinIcedCarbineRifleMk2 = 1712651475,
		SkinIcedCombatMGMk2 = 734899557,
		SkinIcedHeavyRifle = 527841498,
		SkinIcedHeavyShotgun = -14918043,
		SkinIcedHeavySniperMk2 = 1020363563,
		SkinIcedSpecialCarbineMk2 = -540965802,
		SkinIcedTacticalRifle = 207987678,
		SkinIcedTacticalSMG = -1814003140,
		SkinIceAssaultRifleMk2 = 2127349891,
		SkinIceCarbineRifle = 230039251,
		SkinIceCarbineRifleMk2 = -1784017999,
		SkinIceHeavyShotgun = -1652512322,
		SkinIceHeavySniper = -272031285,
		SkinIceHeavySniperMk2 = -2041394431,
		SkinIceMachinePistol = -1853467441,
		SkinIceRevolver = -1818371198,
		SkinInfiniteGusenberg = -31919465,
		SkinInfiniteAssaultRifleMk2 = -201764656,
		SkinInfiniteCarbineRifleMk2 = 407875273,
		SkinInfiniteCombatMGMk2 = 914357833,
		SkinInfiniteTacticalSMG = -12649959,
		SkinInfiniteHeavyRifle = 87718374,
		SkinInfiniteHeavySniperMk2 = -1167482057,
		SkinInfiniteTacticalRifle = 1543889760,
		SkinInfiniteHeavyShotgun = 2111401851,
		SkinJapAPPistol = -865095606,
		SkinJapAssaultRifle = 1003281236,
		SkinJapAssaultRifleMk2 = -1865514101,
		SkinJapBullpupRifle = 1981964871,
		SkinJapCarbineRifle = -366151014,
		SkinJapCarbineRifleMk2 = 2086638480,
		SkinJapGusenberg = 1099796464,
		SkinJapHeavyPistol = 1050546869,
		SkinJapHeavySniperMk2 = -1182186626,
		SkinJapMachinePistol = 1056927444,
		SkinJapRevolver = 1975687602,
		SkinJapMarksmanPistol = -1123064211,
		SkinJapSpecialCarbine = -2083446064,
		SkinJapVintagePistol = -977813262,
		SkinKatanaGusenberg = 1444592562,
		SkinKatanaAssaultRifleMk2 = -835666120,
		SkinKatanaCarbineRifleMk2 = -1649318977,
		SkinKatanaCombatMGMk2 = -637892198,
		SkinKatanaTacticalSMG = 2085675136,
		SkinKatanaHeavyRifle = 56427538,
		SkinKatanaHeavySniperMk2 = 1283793528,
		SkinKatanaTacticalRifle = 2124923714,
		SkinKatanaHeavyShotgun = 829038458,
		SkinLoveGusenberg = -462159488,
		SkinLoveAssaultRifleMk2 = -928714671,
		SkinLoveCarbineRifleMk2 = 202402119,
		SkinLoveCombatMGMk2 = -1531606739,
		SkinLoveTacticalSMG = 290350332,
		SkinLoveHeavyRifle = 364782141,
		SkinLoveHeavySniperMk2 = -1082074886,
		SkinLoveTacticalRifle = -1078712316,
		SkinLoveHeavyShotgun = -1989012593,
		SkinMhunterAPPistol = 677529067,
		SkinMhunterAssaultRifle = 468790951,
		SkinMhunterAssaultRifleMk2 = -817576409,
		SkinMhunterBullpupRifle = -980956103,
		SkinMhunterCarbineRifle = 335511182,
		SkinMhunterCarbineRifleMk2 = 824761685,
		SkinMhunterGusenberg = 42960458,
		SkinMhunterHeavyPistol = -1576477617,
		SkinMhunterHeavySniperMk2 = 1341575994,
		SkinMhunterMachinePistol = 1710640201,
		SkinMhunterRevolver = -843992678,
		SkinMhunterMarksmanPistol = -52313077,
		SkinMhunterSpecialCarbine = 879176026,
		SkinMhunterVintagePistol = 852578383,
		SkinNeonGusenberg = -93550686,
		SkinNeonAssaultRifleMk2 = -80702603,
		SkinNeonCarbineRifleMk2 = -86195230,
		SkinNeonCombatMGMk2 = 1120247556,
		SkinNeonTacticalSMG = -12039164,
		SkinNeonHeavyRifle = 404234117,
		SkinNeonHeavySniperMk2 = -113928758,
		SkinNeonTacticalRifle = -1606617302,
		SkinNeonHeavyShotgun = 843571786,
		SkinNutscrackerAssaultRifleMk2 = -1754094486,
		SkinNutscrackerCarbineRifle = -1587754811,
		SkinNutscrackerCarbineRifleMk2 = -412629674,
		SkinNutscrackerHeavyShotgun = -566309504,
		SkinNutscrackerHeavySniper = 473630896,
		SkinNutscrackerHeavySniperMk2 = 546358814,
		SkinNutscrackerMachinePistol = 923471091,
		SkinNutscrackerRevolver = 856461461,
		SkinNygiftGusenberg = 1215006209,
		SkinNygiftAssaultRifleMk2 = 618289335,
		SkinNygiftCarbineRifleMk2 = -599552793,
		SkinNygiftCombatMGMk2 = 2098096954,
		SkinNygiftTacticalSMG = 260459566,
		SkinNygiftHeavyRifle = 181368414,
		SkinNygiftHeavySniperMk2 = -1206612728,
		SkinNygiftTacticalRifle = -834091189,
		SkinNygiftHeavyShotgun = -1494986753,
		SkinOkoAssaultRifleMk2 = 1549119430,
		SkinOkoCarbineRifleMk2 = 744604241,
		SkinOkoCombatMGMk2 = 700082088,
		SkinOkoTacticalSMG = 2116592354,
		SkinOkoHeavyRifle = 747456649,
		SkinOkoTacticalRifle = -110479529,
		SkinOkoHeavyShotgun = 181618495,
		SkinOkoSpecialCarbineMk2 = 1481380360,
		SkinOkoHeavySniperMk2 = -1868712122,
		SkinOsirisAssaultRifleMk2 = -1028711882,
		SkinOsirisCarbineRifle = 1748613773,
		SkinOsirisCarbineRifleMk2 = -1592771991,
		SkinOsirisHeavyShotgun = 1019807879,
		SkinOsirisHeavySniper = -1077113774,
		SkinOsirisHeavySniperMk2 = 1750493137,
		SkinOsirisMachinePistol = -1918316364,
		SkinPirateGusenberg = 164885186,
		SkinPirateAssaultRifleMk2 = -925146491,
		SkinPirateCarbineRifleMk2 = 2116797620,
		SkinPirateCombatMGMk2 = 1077620099,
		SkinPirateTacticalSMG = -1320832515,
		SkinPirateHeavyRifle = -284565373,
		SkinPirateHeavySniperMk2 = 1065494926,
		SkinPirateTacticalRifle = 469991648,
		SkinPirateHeavyShotgun = 1622282501,
		SkinPumpkinAssaultRifleMk2 = 171372293,
		SkinPumpkinCarbineRifle = 839650590,
		SkinPumpkinCarbineRifleMk2 = 350309384,
		SkinPumpkinHeavyShotgun = -2120601338,
		SkinPumpkinHeavySniper = -986153696,
		SkinPumpkinHeavySniperMk2 = 254180257,
		SkinPumpkinMachinePistol = 1102378520,
		SkinPumpkinRevolver = -80077170,
		SkinRaggedTacticalSMG = -1205171179,
		SkinRaggedHeavySniperMk2 = -479049948,
		SkinRaggedHeavyShotgun = -1284116569,
		SkinRaggedHeavyRifle = -204185861,
		SkinRaggedCarbineRifleMk2 = 512435372,
		SkinRaggedCombatMGMk2 = 656166135,
		SkinRaggedSpecialCarbineMk2 = 1345412844,
		SkinRaggedAssaultShotgun = 6134854,
		SkinRaggedRevolver = -958660604,
		SkinRaggedMarksmanRifleMk2 = 171845156,
		SkinRedskullSpecialCarbineMk2 = 285428089,
		SkinRedskullHeavyShotgun = -163932619,
		SkinRedskullHeavySniperMk2 = -725989776,
		SkinRwaveAPPistol = 21177321,
		SkinRwaveAssaultRifle = 1258672729,
		SkinRwaveAssaultRifleMk2 = 619559217,
		SkinRwaveBullpupRifle = -1271969872,
		SkinRwaveCarbineRifle = -1596710169,
		SkinRwaveCarbineRifleMk2 = 1135835475,
		SkinRwaveGusenberg = -1018579051,
		SkinRwaveHeavyPistol = -109045507,
		SkinRwaveHeavySniperMk2 = -1251939578,
		SkinRwaveMachinePistol = 1966019760,
		SkinRwaveRevolver = 118597301,
		SkinRwaveMarksmanPistol = 1032990108,
		SkinRwaveSpecialCarbine = 1769595866,
		SkinRwaveVintagePistol = -1315982552,
		SkinSakuraGusenberg = -1607646394,
		SkinSakuraAssaultRifleMk2 = -1085171598,
		SkinSakuraCarbineRifleMk2 = 225580564,
		SkinSakuraCombatMGMk2 = -2078049451,
		SkinSakuraTacticalSMG = 1677190364,
		SkinSakuraHeavyRifle = 899718982,
		SkinSakuraHeavySniperMk2 = 781493388,
		SkinSakuraTacticalRifle = -1524681239,
		SkinSakuraHeavyShotgun = 1019510565,
		SkinSketchAssaultRifleMk2 = 1408610298,
		SkinSketchCarbineRifleMk2 = 1237922453,
		SkinSketchCombatMGMk2 = 1903037845,
		SkinSketchTacticalSMG = 732110069,
		SkinSketchHeavyRifle = -1551926466,
		SkinSketchHeavySniperMk2 = 1535009512,
		SkinSketchTacticalRifle = -1445862142,
		SkinSketchHeavyShotgun = -484872121,
		SkinSketchSpecialCarbineMk2 = 467263325,
		SkinSnakeGusenberg = -841853579,
		SkinSnakeAssaultRifleMk2 = 351967092,
		SkinSnakeCarbineRifleMk2 = 216462110,
		SkinSnakeCombatMGMk2 = -83564790,
		SkinSnakeTacticalSMG = 53994476,
		SkinSnakeHeavyRifle = -1483005419,
		SkinSnakeHeavySniperMk2 = -2108675199,
		SkinSnakeTacticalRifle = -1560331610,
		SkinSnakeHeavyShotgun = -2103446543,
		SkinTreeAssaultRifleMk2 = 1075261307,
		SkinTreeCarbineRifle = -768464310,
		SkinTreeCarbineRifleMk2 = 1546032537,
		SkinTreeHeavyShotgun = -570001119,
		SkinTreeHeavySniper = -613120549,
		SkinTreeHeavySniperMk2 = -333988532,
		SkinTreeMachinePistol = 238179847,
		SkinTreeRevolver = 197839282,
		SkinTribalAssaultRifleMk2 = 923952368,
		SkinTribalCarbineRifleMk2 = -336594816,
		SkinTribalCombatMGMk2 = -1594748776,
		SkinTribalTacticalSMG = -1113099611,
		SkinTribalHeavyRifle = 1829331587,
		SkinTribalHeavySniperMk2 = -707438240,
		SkinTribalTacticalRifle = 758962312,
		SkinTribalHeavyShotgun = -920828424,
		SkinTribalSpecialCarbineMk2 = 820722426,
		SkinUfoAssaultRifleMk2 = 1114443946,
		SkinUfoCarbineRifle = -2089639214,
		SkinUfoCarbineRifleMk2 = -368947319,
		SkinUfoHeavyShotgun = -381197209,
		SkinUfoHeavySniper = 560763064,
		SkinUfoHeavySniperMk2 = -542294403,
		SkinUfoMachinePistol = 800887806,
		SkinUfoRevolver = 174765702,
		SkinVelvetTacticalSMG = 211093751,
		SkinVelvetHeavySniperMk2 = 207725585,
		SkinVelvetHeavyShotgun = -1631889298,
		SkinVelvetHeavyRifle = 857257687,
		SkinVelvetCarbineRifleMk2 = -922459023,
		SkinVelvetCombatMGMk2 = -1483977227,
		SkinVelvetSpecialCarbineMk2 = 682626596,
		SkinVelvetAssaultShotgun = 1223228638,
		SkinVelvetRevolver = -1090911672,
		SkinVelvetMarksmanRifleMk2 = -933449397,
		SkinWhitexGusenberg = 613298344,
		SkinWhitexAssaultRifleMk2 = -1695385796,
		SkinWhitexCarbineRifleMk2 = -1738852979,
		SkinWhitexCombatMGMk2 = 1822438938,
		SkinWhitexTacticalSMG = -1939259845,
		SkinWhitexHeavyRifle = -869205883,
		SkinWhitexHeavySniperMk2 = -1876002402,
		SkinWhitexTacticalRifle = -497503306,
		SkinWhitexHeavyShotgun = 679867327,
		SkinAutoOldweaponmajestic00CarbineRifle = -301702806,
		SkinAutoOldweaponmajestic01CarbineRifle = -558251307,
		SkinAutoOldweaponmajestic02CarbineRifle = -778590063,
		SkinAutoOldweaponmajestic03CarbineRifle = -1007153838,
		SkinAutoOldweaponmajestic04CarbineRifle = -1234636236,
		SkinAutoOldweaponmajestic00CombatPDW = 753152344,
		SkinAutoOldweaponmajestic01CombatPDW = 1108761532,
		SkinAutoOldweaponmajestic02CombatPDW = -681212328,
		SkinAutoOldweaponmajestic03CombatPDW = -424401675,
		SkinAutoOldweaponmajesticGusenberg = -204269003,
		SkinAutoOldweaponmajestic00Revolver = -890324869,
		SkinAutoOldweaponmajestic01Revolver = 1771435467,
		SkinAutoOldweaponmajestic02Revolver = 929304936,
		SkinAutoOldweaponmajestic03Revolver = 1947306690,
		SkinAutoOldweaponmajestic04Revolver = 1518950322,
		SkinAutoOldweaponmajestic05Revolver = 543318877,
		SkinAutoOldweaponmajestic06Revolver = -163115225,
		SkinAutoOldweaponmajestic00CarbineRifleMk2 = 303427889,
		SkinAutoOldweaponmajestic01CarbineRifleMk2 = 806104349,
		SkinAutoOldweaponmajestic01AssaultRifleMk2 = 1235812865,
		SkinAutoOldweaponmajestic01MilitaryRifle = -45417291,
		SkinAutoOldweaponmajestic00SMGMk2 = 707849646,
		SkinAutoOldweaponmajestic01SMGMk2 = -1209628389,
		SkinAutoOldweaponmajestic02SMGMk2 = -715144203,
		SkinAutoOldweaponmajestic00MicroSMG = 1104090205,
		SkinAutoOldweaponmajestic00HeavyShotgun = -2013188794,
		SkinAutoOldweaponmajestic01HeavyShotgun = -1639523887,
		SkinAutoOldweaponmajestic02HeavyShotgun = -1366459810,
		SkinAutoOldweaponmajestic03HeavyShotgun = 1271969054,
		SkinAutoOldweaponmajestic04HeavyShotgun = 428331149,
		SkinAutoOldweaponmajestic05HeavyShotgun = 1464159239,
		SkinAutoOldweaponmajestic06HeavyShotgun = 1728441224,
		SkinAutoOldweaponmajestic07HeavyShotgun = 154513385,
		SkinAutoOldweaponmajestic08HeavyShotgun = -693515566
	}

	public readonly struct WeaponRepairResult
	{
		public bool Success { get; }

		public int NewHp { get; }

		public int MaxHp { get; }

		public int DurabilityPercent
		{
			get
			{
				if (MaxHp <= 0)
				{
					return 0;
				}
				return (int)Math.Floor((double)NewHp * 100.0 / (double)MaxHp);
			}
		}

		public WeaponRepairResult(bool success, int newHp, int maxHp)
		{
			Success = success;
			NewHp = newHp;
			MaxHp = maxHp;
		}
	}

	private static readonly nLog Log = new nLog("Core.Weapons");

	private static readonly AsyncLocal<List<Func<CancellationToken, Task>>?> InlineInventoryOps = new AsyncLocal<List<Func<CancellationToken, Task>>>();

	private const int InventoryOpDeadlineMs = 15000;

	private static readonly HashSet<int> SniperCaliberWeaponHashes = new HashSet<int> { 100416529, 205991906, -952879014, 177293209, 1785463520, 1853742572 };

	private static readonly HashSet<int> HeavyWeaponHashes = new HashSet<int>
	{
		-1355376991, 1198256469, -1568386805, -1312131151, 1119849093, 2138347493, 1834241177, 1672152130, 1305664598, 125959754,
		-1238556825, 651271362, -621661739
	};

	private static readonly HashSet<int> ShotgunWeaponHashes = new HashSet<int> { 487013001, 2017895192, -1654528753, -494615257, -1466123874, 984333226, -275439685, 317205821, 1432025498, 94989220 };

	private static readonly HashSet<int> MGWeaponHashes = new HashSet<int> { -1660422300, 2144741730, -608341376 };

	public static IReadOnlyDictionary<ItemId, ItemId> WeaponsAmmoTypes = new Dictionary<ItemId, ItemId>
	{
		{
			ItemId.TacticalSMG,
			ItemId.SMGAmmo
		},
		{
			ItemId.BattleRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.Pistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.CombatPistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.Pistol50,
			ItemId.PistolAmmo
		},
		{
			ItemId.SNSPistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.HeavyPistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.VintagePistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.MarksmanPistol,
			ItemId.MagnumAmmo
		},
		{
			ItemId.Revolver,
			ItemId.MagnumAmmo
		},
		{
			ItemId.APPistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.FlareGun,
			ItemId.PistolAmmo
		},
		{
			ItemId.DoubleAction,
			ItemId.MagnumAmmo
		},
		{
			ItemId.PistolMk2,
			ItemId.PistolAmmo
		},
		{
			ItemId.SNSPistolMk2,
			ItemId.PistolAmmo
		},
		{
			ItemId.RevolverMk2,
			ItemId.MagnumAmmo
		},
		{
			ItemId.CeramicPistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.NavyRevolver,
			ItemId.MagnumAmmo
		},
		{
			ItemId.SupernaturalRevolver,
			ItemId.MagnumAmmo
		},
		{
			ItemId.MicroSMG,
			ItemId.SMGAmmo
		},
		{
			ItemId.MachinePistol,
			ItemId.PistolAmmo
		},
		{
			ItemId.SMG,
			ItemId.SMGAmmo
		},
		{
			ItemId.AssaultSMG,
			ItemId.SMGAmmo
		},
		{
			ItemId.CombatPDW,
			ItemId.SMGAmmo
		},
		{
			ItemId.MG,
			ItemId.RiflesAmmo
		},
		{
			ItemId.CombatMG,
			ItemId.RifleAmmo556
		},
		{
			ItemId.Gusenberg,
			ItemId.SMGAmmo
		},
		{
			ItemId.MiniSMG,
			ItemId.PistolAmmo
		},
		{
			ItemId.SMGMk2,
			ItemId.SMGAmmo
		},
		{
			ItemId.CombatMGMk2,
			ItemId.RifleAmmo556
		},
		{
			ItemId.RayCarbine,
			ItemId.SMGAmmo
		},
		{
			ItemId.AssaultRifle,
			ItemId.RiflesAmmo
		},
		{
			ItemId.CarbineRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.AdvancedRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.SpecialCarbine,
			ItemId.RiflesAmmo
		},
		{
			ItemId.BullpupRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.CompactRifle,
			ItemId.RiflesAmmo
		},
		{
			ItemId.AssaultRifleMk2,
			ItemId.RiflesAmmo
		},
		{
			ItemId.CarbineRifleMk2,
			ItemId.RifleAmmo556
		},
		{
			ItemId.SpecialCarbineMk2,
			ItemId.RiflesAmmo
		},
		{
			ItemId.BullpupRifleMk2,
			ItemId.RifleAmmo556
		},
		{
			ItemId.MilitaryRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.TacticalRifle,
			ItemId.RifleAmmo556
		},
		{
			ItemId.HeavyRifle,
			ItemId.RiflesAmmo
		},
		{
			ItemId.CombatRifle,
			ItemId.RiflesAmmo
		},
		{
			ItemId.SniperRifle,
			ItemId.SniperAmmo
		},
		{
			ItemId.HeavySniper,
			ItemId.SniperAmmo
		},
		{
			ItemId.MarksmanRifle,
			ItemId.RiflesAmmo
		},
		{
			ItemId.HeavySniperMk2,
			ItemId.SniperAmmo
		},
		{
			ItemId.MarksmanRifleMk2,
			ItemId.RiflesAmmo
		},
		{
			ItemId.PrecisionRifle,
			ItemId.SniperAmmo
		},
		{
			ItemId.GrenadeLauncher,
			ItemId.PistolAmmo
		},
		{
			ItemId.RPG,
			ItemId.PistolAmmo
		},
		{
			ItemId.Minigun,
			ItemId.RiflesAmmo
		},
		{
			ItemId.Firework,
			ItemId.PistolAmmo
		},
		{
			ItemId.Railgun,
			ItemId.PistolAmmo
		},
		{
			ItemId.HomingLauncher,
			ItemId.PistolAmmo
		},
		{
			ItemId.GrenadeLauncherSmoke,
			ItemId.PistolAmmo
		},
		{
			ItemId.CompactGrenadeLauncher,
			ItemId.PistolAmmo
		},
		{
			ItemId.Widowmaker,
			ItemId.PistolAmmo
		},
		{
			ItemId.Glock,
			ItemId.PistolAmmo
		},
		{
			ItemId.PumpShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.SawnOffShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.BullpupShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.AssaultShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.Musket,
			ItemId.ShotgunAmmoRifled
		},
		{
			ItemId.HeavyShotgun,
			ItemId.ShotgunAmmoRifled
		},
		{
			ItemId.DoubleBarrelShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.SweeperShotgun,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.PumpShotgunMk2,
			ItemId.ShotgunsAmmo
		},
		{
			ItemId.CombatShotgun,
			ItemId.ShotgunsAmmo
		}
	};

	public static IReadOnlyDictionary<ItemId, int> WeaponsClipsMax = new Dictionary<ItemId, int>
	{
		{
			ItemId.TacticalSMG,
			33
		},
		{
			ItemId.BattleRifle,
			20
		},
		{
			ItemId.Pistol,
			12
		},
		{
			ItemId.CombatPistol,
			12
		},
		{
			ItemId.Pistol50,
			9
		},
		{
			ItemId.SNSPistol,
			6
		},
		{
			ItemId.HeavyPistol,
			18
		},
		{
			ItemId.VintagePistol,
			7
		},
		{
			ItemId.MarksmanPistol,
			1
		},
		{
			ItemId.Revolver,
			6
		},
		{
			ItemId.APPistol,
			18
		},
		{
			ItemId.StunGun,
			0
		},
		{
			ItemId.FlareGun,
			1
		},
		{
			ItemId.DoubleAction,
			6
		},
		{
			ItemId.PistolMk2,
			12
		},
		{
			ItemId.SNSPistolMk2,
			6
		},
		{
			ItemId.RevolverMk2,
			6
		},
		{
			ItemId.RayPistol,
			0
		},
		{
			ItemId.CeramicPistol,
			12
		},
		{
			ItemId.NavyRevolver,
			6
		},
		{
			ItemId.SupernaturalRevolver,
			6
		},
		{
			ItemId.Glock,
			12
		},
		{
			ItemId.MicroSMG,
			16
		},
		{
			ItemId.MachinePistol,
			12
		},
		{
			ItemId.SMG,
			30
		},
		{
			ItemId.AssaultSMG,
			30
		},
		{
			ItemId.CombatPDW,
			30
		},
		{
			ItemId.MG,
			54
		},
		{
			ItemId.CombatMG,
			100
		},
		{
			ItemId.Gusenberg,
			30
		},
		{
			ItemId.MiniSMG,
			20
		},
		{
			ItemId.SMGMk2,
			30
		},
		{
			ItemId.CombatMGMk2,
			100
		},
		{
			ItemId.RayCarbine,
			9999
		},
		{
			ItemId.AssaultRifle,
			30
		},
		{
			ItemId.CarbineRifle,
			30
		},
		{
			ItemId.AdvancedRifle,
			30
		},
		{
			ItemId.SpecialCarbine,
			30
		},
		{
			ItemId.BullpupRifle,
			30
		},
		{
			ItemId.CompactRifle,
			30
		},
		{
			ItemId.AssaultRifleMk2,
			30
		},
		{
			ItemId.CarbineRifleMk2,
			30
		},
		{
			ItemId.SpecialCarbineMk2,
			30
		},
		{
			ItemId.BullpupRifleMk2,
			30
		},
		{
			ItemId.MilitaryRifle,
			30
		},
		{
			ItemId.TacticalRifle,
			30
		},
		{
			ItemId.HeavyRifle,
			30
		},
		{
			ItemId.CombatRifle,
			30
		},
		{
			ItemId.SniperRifle,
			10
		},
		{
			ItemId.HeavySniper,
			6
		},
		{
			ItemId.MarksmanRifle,
			8
		},
		{
			ItemId.HeavySniperMk2,
			6
		},
		{
			ItemId.MarksmanRifleMk2,
			8
		},
		{
			ItemId.PrecisionRifle,
			5
		},
		{
			ItemId.GrenadeLauncher,
			10
		},
		{
			ItemId.RPG,
			1
		},
		{
			ItemId.Minigun,
			15000
		},
		{
			ItemId.Firework,
			1
		},
		{
			ItemId.Railgun,
			1
		},
		{
			ItemId.HomingLauncher,
			1
		},
		{
			ItemId.GrenadeLauncherSmoke,
			10
		},
		{
			ItemId.CompactGrenadeLauncher,
			1
		},
		{
			ItemId.Widowmaker,
			15000
		},
		{
			ItemId.PumpShotgun,
			8
		},
		{
			ItemId.SawnOffShotgun,
			8
		},
		{
			ItemId.BullpupShotgun,
			14
		},
		{
			ItemId.AssaultShotgun,
			8
		},
		{
			ItemId.Musket,
			1
		},
		{
			ItemId.HeavyShotgun,
			6
		},
		{
			ItemId.DoubleBarrelShotgun,
			2
		},
		{
			ItemId.SweeperShotgun,
			10
		},
		{
			ItemId.PumpShotgunMk2,
			8
		},
		{
			ItemId.Snowball,
			10
		},
		{
			ItemId.CombatShotgun,
			6
		}
	};

	public static Dictionary<int, int> FractionsLastSerial = new Dictionary<int, int>
	{
		{ 1, 0 },
		{ 2, 0 },
		{ 3, 0 },
		{ 4, 0 },
		{ 5, 0 },
		{ 6, 0 },
		{ 7, 0 },
		{ 8, 0 },
		{ 9, 0 },
		{ 10, 0 },
		{ 11, 0 },
		{ 12, 0 },
		{ 13, 0 },
		{ 14, 0 },
		{ 15, 0 },
		{ 16, 0 },
		{ 17, 0 },
		{ 18, 0 }
	};

	public static Dictionary<int, int> BusinessesLastSerial = new Dictionary<int, int>();

	private static readonly object SerialLock = new object();

	private static readonly SemaphoreSlim SerialSaveGate = new SemaphoreSlim(1, 1);

	public static int AirdropLastSerial = 1;

	private const int UnarmedWeaponHash = -1569615261;

	public static Hash GetHash(string name)
	{
		if (name == "TearGas")
		{
			return Hash.BZGas;
		}
		if (name == "Flashbang")
		{
			return Hash.SmokeGrenade;
		}
		if (!Enum.TryParse<Hash>(name, ignoreCase: true, out var result))
		{
			Log.Write("GetHash unknown weapon name: " + name);
			return (Hash)0;
		}
		Log.Debug(name + " " + Convert.ToString(result));
		return result;
	}

	public static bool IsSniperCaliberWeapon(int weaponHash)
	{
		return SniperCaliberWeaponHashes.Contains(weaponHash);
	}

	public static bool TryParseWeaponHash(string raw, out int weaponHash)
	{
		weaponHash = 0;
		if (string.IsNullOrEmpty(raw))
		{
			return false;
		}
		if (int.TryParse(raw, out weaponHash))
		{
			return true;
		}
		if (uint.TryParse(raw, out var result))
		{
			weaponHash = (int)result;
			return true;
		}
		if (long.TryParse(raw, out var result2))
		{
			weaponHash = (int)result2;
			return true;
		}
		return false;
	}

	public static bool IsHeavyWeaponHash(int weaponHash)
	{
		return HeavyWeaponHashes.Contains(weaponHash);
	}

	public static bool IsShotgunWeaponHash(int weaponHash)
	{
		return ShotgunWeaponHashes.Contains(weaponHash);
	}

	public static bool IsMGWeaponHash(int weaponHash)
	{
		return MGWeaponHashes.Contains(weaponHash);
	}

	public static bool IsEventBannedWeaponHash(int weaponHash)
	{
		if (!IsHeavyWeaponHash(weaponHash) && !IsShotgunWeaponHash(weaponHash) && !IsSniperCaliberWeapon(weaponHash) && !IsMGWeaponHash(weaponHash) && weaponHash != 911657153 && weaponHash != -624951259 && weaponHash != -1813897027 && weaponHash != -1600701090 && weaponHash != 615608432)
		{
			return weaponHash == -37975472;
		}
		return true;
	}

	public static bool IsEventBannedWeaponItem(ItemId itemId)
	{
		switch (itemId)
		{
		case ItemId.StunGun:
			return true;
		case ItemId.Debug:
			return false;
		default:
		{
			int hash = (int)GetHash(itemId.ToString());
			if (hash != 0)
			{
				return IsEventBannedWeaponHash(hash);
			}
			return false;
		}
		}
	}

	public static bool IsInVzhWeaponBan(ExtPlayer? player)
	{
		return NeptuneEvo.Events.HummerWars.Repository.IsInVzhZone(player);
	}

	public static bool IsInEventWeaponBanZone(ExtPlayer? player)
	{
		SessionData sessionData = player?.GetSessionData();
		if (sessionData == null)
		{
			return false;
		}
		if (sessionData.IsSupplyParticipant || sessionData.IsFortParticipant)
		{
			return true;
		}
		return IsInVzhWeaponBan(player);
	}

	public static void NotifyEventWeaponBanned(ExtPlayer? player)
	{
		if (!(player == null))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				string msg = ((sessionData.IsSupplyParticipant || sessionData.IsFortParticipant) ? "На поставке и нападении на Форт запрещены: тяжёлое оружие, снайперские винтовки, пулемёты, тайзер, дробовики." : "В зоне ВЗХ запрещены: тяжёлое оружие, снайперские винтовки, пулемёты, тайзер, дробовики.");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
			}
		}
	}

	public static void TryHolsterIfEventBanned(ExtPlayer player)
	{
		if (!(player == null) && IsInEventWeaponBanZone(player))
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap.Item != null && sessionData.ActiveWeap.Index != -1 && IsEventBannedWeaponItem(sessionData.ActiveWeap.Item.ItemId))
			{
				RemoveHands(player);
				NotifyEventWeaponBanned(player);
			}
		}
	}

	private static void PlayWeaponSwitchFx(ExtPlayer player, bool isDraw, ItemId itemId)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && !sessionData.AntiAnimDown && !sessionData.DeathData.InDeath && !player.IsInVehicle && NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemId) && NeptuneEvo.Chars.Repository.ItemsInfo[itemId].functionType == newItemType.Weapons)
				{
					string sound = (isDraw ? "cloud/sound/trace_sounds/guns/mg_hide_3.ogg" : "cloud/sound/trace_sounds/guns/mg_hide_1.ogg");
					Sounds.PlaySelfAndNearby(player, sound);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayWeaponSwitchFx Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void Event_ResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.WeaponRepository.Event_ResourceStart", () =>
		{
			Event_ResourceStart();
		}))
		{
			return;
		}
		try
		{
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM `weapons`"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Log.Write("Table 'weapons' returns null result", nLog.Type.Warn);
				return;
			}
			foreach (DataRow row in dataTable.Rows)
			{
				if (row != null)
				{
					string text = row["id"]?.ToString();
					string text2 = row["lastserial"]?.ToString();
					if (text != null && text2 != null && int.TryParse(text, out var result) && int.TryParse(text2, out var result2))
					{
						BusinessesLastSerial.Add(result, result2);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_ResourceStart Exception: " + ex.ToString());
		}
	}

	private static void CreateBusinessesLastSerial(int id)
	{
		lock (SerialLock)
		{
			if (!BusinessesLastSerial.ContainsKey(id))
			{
				BusinessesLastSerial.Add(id, 1);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await using ServerBD dataContext = ServerDb.OpenMain();
						dataContext.Insert(new Weapons
						{
							Id = id,
							Lastserial = 1
						});
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateBusinessesLastSerial", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 574) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("WeaponRepository admit rejected");
				}
			}
		}
	}

	public static string GetSerial(bool isFraction, int id, bool organization = false, int count = 1)
	{
		try
		{
			lock (SerialLock)
			{
				if (isFraction)
				{
					if (organization)
					{
						return $"{3000 + id}xxxxx";
					}
					if (!FractionsLastSerial.ContainsKey(id))
					{
						FractionsLastSerial[id] = 0;
					}
					checked
					{
						if (Manager.GovTags.ContainsKey(id))
						{
							string arg = Manager.GovTags[id];
							int num = FractionsLastSerial[id] + 1;
							FractionsLastSerial[id] = num + Math.Clamp(count, 1, 99999) - 1;
							return $"{arg}{num:D3}";
						}
					}
					if (!Manager.FractionTypes.TryGetValue(id, out var value))
					{
						return $"{1000 + id}xxxxx";
					}
					if (value == FractionsType.Mafia || value == FractionsType.Gangs || value == FractionsType.Nongov || value == FractionsType.Bikers)
					{
						return $"{1000 + id}xxxxx";
					}
					int num2 = 100000000 + id * 100000 + FractionsLastSerial[id];
					FractionsLastSerial[id]++;
					if (FractionsLastSerial[id] >= 99999)
					{
						FractionsLastSerial[id] = 0;
					}
					return num2.ToString();
				}
				CreateBusinessesLastSerial(id);
				int num3 = 200000000 + id * 100000 + BusinessesLastSerial[id];
				BusinessesLastSerial[id]++;
				if (BusinessesLastSerial[id] >= 99999)
				{
					BusinessesLastSerial[id] = 0;
				}
				return num3.ToString();
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetSerial Exception: " + ex.ToString());
			return "000000000";
		}
	}

	public static string GetAirdropSerial()
	{
		try
		{
			int num = 100000 + AirdropLastSerial;
			AirdropLastSerial++;
			if (AirdropLastSerial >= 900000)
			{
				AirdropLastSerial = 0;
			}
			return $"AIR{num}";
		}
		catch (Exception ex)
		{
			Log.Write("GetSerial Exception: " + ex.ToString());
			return "AIR000000";
		}
	}

	public static string GetMatwarSerial()
	{
		try
		{
			int num = 100000 + AirdropLastSerial;
			AirdropLastSerial++;
			if (AirdropLastSerial >= 900000)
			{
				AirdropLastSerial = 0;
			}
			return $"MW{num}";
		}
		catch (Exception ex)
		{
			Log.Write("GetSerial Exception: " + ex.ToString());
			return "MW000000";
		}
	}

	public static string GetHaliSerial()
	{
		try
		{
			int num = 100000 + AirdropLastSerial;
			AirdropLastSerial++;
			if (AirdropLastSerial >= 900000)
			{
				AirdropLastSerial = 0;
			}
			return $"HELI{num}";
		}
		catch (Exception ex)
		{
			Log.Write("GetSerial Exception: " + ex.ToString());
			return "HELI000000";
		}
	}

	public static int GiveWeapon(ExtPlayer player, ItemId type, string serial, int count = 1)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			int num = (CustomDamage.WeaponsHP.ContainsKey(type) ? CustomDamage.WeaponsHP[type] : 100);
			if (characterData == null)
			{
				return -1;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, type) != 0)
			{
				return -1;
			}
			return NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", type, count, $"{serial}_{num}");
		}
		catch (Exception ex)
		{
			Log.Write("GiveWeapon Exception: " + ex.ToString());
			return -1;
		}
	}

	public static async Task<int> GiveWeaponAsync(ExtPlayer player, ItemId type, string serial, int count = 1)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			int num = (CustomDamage.WeaponsHP.ContainsKey(type) ? CustomDamage.WeaponsHP[type] : 100);
			if (characterData == null)
			{
				return -1;
			}
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, type) != 0)
			{
				return -1;
			}
			return (await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{characterData.UUID}", "inventory", type, count, $"{serial}_{num}").ConfigureAwait(continueOnCapturedContext: false)).Item1;
		}
		catch (Exception arg)
		{
			Log.Write($"GiveWeaponAsync Exception: {arg}");
			return -1;
		}
	}

	public static async Task SaveWeaponsDB()
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		await SerialSaveGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			KeyValuePair<int, int>[] array = await Trigger.RunOnMainThreadAsync(() =>
			{
				lock (SerialLock)
				{
					return BusinessesLastSerial.ToArray();
				}
			}, cancellationToken, "SaveWeaponsDB", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 740).ConfigureAwait(continueOnCapturedContext: false);
			List<Exception> failures = new List<Exception>();
			KeyValuePair<int, int>[] array2 = array;
			for (int num = 0; num < array2.Length; num++)
			{
				KeyValuePair<int, int> entry = array2[num];
				cancellationToken.ThrowIfCancellationRequested();
				try
				{
					using MySqlCommand command = new MySqlCommand("INSERT INTO `weapons` (`id`,`lastserial`) VALUES (@id,@serial) ON DUPLICATE KEY UPDATE `lastserial`=@serial");
					command.Parameters.AddWithValue("@id", entry.Key);
					command.Parameters.AddWithValue("@serial", entry.Value);
					await MySQL.ExecuteAsync(command, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception ex2)
				{
					Log.Write($"SaveWeaponsDB Foreach Exception id={entry.Key}: {ex2}");
					failures.Add(ex2);
				}
			}
			if (failures.Count > 0)
			{
				throw new AggregateException("Weapon serial persistence failed", failures);
			}
			Log.Write("Weapons has been saved to DB", nLog.Type.Success);
		}
		finally
		{
			SerialSaveGate.Release();
		}
	}

	[CustomEvent("server.weapon.remove")]
	public static void RemoteEvent_playerRemove(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.ActiveWeap.Item == null || sessionData.ActiveWeap.Index == -1)
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
			if (itemData.ItemId == ItemId.Debug)
			{
				ReconcileActiveWeapon(player);
			}
			else if (itemData.ItemId == ItemId.Ball || itemData.ItemId == ItemId.Snowball)
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, "fastSlots", sessionData.ActiveWeap.Index).ConfigureAwait(continueOnCapturedContext: false);
				}, player.Value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_playerRemove", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 795) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("WeaponRepository admit rejected");
				}
				sessionData.ActiveWeap = new ItemStruct("", -1, null);
				Controller.SyncFromFastSlots(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_playerRemove Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.weapon.reload")]
	public static void RemoteEvent_playerReload(ExtPlayer player, int ammoInClip, int weaponHash = 0, int totalAmmo = 0)
	{
		if (!InboundArgs.server_weapon_reloadArgs.TryParse(new object[3] { ammoInClip, weaponHash, totalAmmo }, out var dto, out var _))
		{
			return;
		}
		ammoInClip = dto.A0;
		weaponHash = dto.A1;
		totalAmmo = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || AirHornItemService.IsAffected(player))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if ((nowMsk - sessionData.LastWeaponReloadAt).TotalMilliseconds < 400.0 || nowMsk < sessionData.WeaponReloadUntil)
			{
				return;
			}
			sessionData.LastWeaponReloadAt = nowMsk;
			if (sessionData.InAirsoftLobby >= 0 && weaponHash != 0)
			{
				try
				{
					Hash hash = (Hash)weaponHash;
					if (Enum.TryParse<ItemId>(hash.ToString(), out var result) && WeaponsAmmoTypes.ContainsKey(result) && WeaponsClipsMax.ContainsKey(result))
					{
						int num = WeaponsClipsMax[result];
						int num2 = Math.Min(Math.Max(0, totalAmmo), num);
						if (num2 <= 0)
						{
							num2 = Math.Min(Math.Max(0, ammoInClip), num);
						}
						if (num2 < num)
						{
							ClientWeaponSet(player, NextWeaponEquipGen(player), weaponHash, 500, (int)result, 0, isReload: true);
						}
					}
					return;
				}
				catch (Exception ex)
				{
					Log.Write("RemoteEvent_playerReload Arena Exception: " + ex.ToString());
					return;
				}
			}
			if (sessionData.ActiveWeap.Item == null || sessionData.ActiveWeap.Index == -1)
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
			if (itemData.ItemId == ItemId.Debug)
			{
				ReconcileActiveWeapon(player);
			}
			else
			{
				if (!WeaponsAmmoTypes.ContainsKey(itemData.ItemId))
				{
					return;
				}
				int maxClip = CraftAttachmentService.GetMaxClip(itemData);
				int num3 = Math.Min(Math.Max(0, totalAmmo), maxClip);
				if (itemData.SqlId > 0 && sessionData.SavedWeaponClipAmmo.TryGetValue(itemData.SqlId, out var value))
				{
					value = Math.Min(Math.Max(0, value), maxClip);
					if (num3 > value)
					{
						num3 = value;
					}
					if (value >= maxClip)
					{
						return;
					}
				}
				if (num3 >= maxClip)
				{
					return;
				}
				ItemId itemId = WeaponsAmmoTypes[itemData.ItemId];
				ItemStruct wItemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", itemId);
				if (wItemStruct?.Item == null || wItemStruct.Location == null)
				{
					return;
				}
				int count = wItemStruct.Item.Count;
				if (count == 0)
				{
					return;
				}
				int num4 = maxClip - num3;
				int delta = ((count < num4) ? count : num4);
				if (delta > 0)
				{
					ScheduleInventoryOp(player, async (CancellationToken ct) =>
					{
						await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, wItemStruct.Location, wItemStruct.Index, delta).ConfigureAwait(continueOnCapturedContext: false);
					});
					int num5 = num3 + delta;
					ClientWeaponSet(player, NextWeaponEquipGen(player), (int)GetHash(itemData.ItemId.ToString()), num5, (int)itemData.ItemId, itemData.SqlId, isReload: true);
					if (itemData.SqlId > 0)
					{
						sessionData.SavedWeaponClipAmmo[itemData.SqlId] = num5;
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Write("RemoteEvent_playerReload Exception: " + ex2.ToString());
		}
	}

	private static void ScheduleInventoryOp(ExtPlayer player, Func<CancellationToken, Task> work)
	{
		List<Func<CancellationToken, Task>> value = InlineInventoryOps.Value;
		if (value != null)
		{
			value.Add(work);
			return;
		}
		int playerId = player?.Value ?? (-1);
		if (Trigger.SetDefaultTask(work, playerId, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "ScheduleInventoryOp", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 918) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("WeaponRepository admit rejected");
		}
	}

	public static async Task ChangeWeaponFromInventoryAsync(ExtPlayer player, int key, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (player == null)
		{
			return;
		}
		(int Uuid, int Generation, int SqlId, ItemId ItemId) equip = await Trigger.RunOnMainThreadAsync(() =>
		{
			SessionData sessionData = player.GetSessionData();
			InventoryItemData inventoryItemData = (EconomyInputValidation.IsValidIndex(key - 1, 5) ? NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", key - 1) : null);
			return (Uuid: player.GetUUID(), Generation: sessionData?.SessionGeneration ?? 0, SqlId: inventoryItemData?.SqlId ?? 0, ItemId: inventoryItemData?.ItemId ?? ItemId.Debug);
		}, cancellationToken, "ChangeWeaponFromInventoryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 929).ConfigureAwait(continueOnCapturedContext: false);
		bool flag = equip.SqlId > 0 && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(equip.ItemId, out ItemsInfo value) && value.functionType == newItemType.Weapons;
		if (flag)
		{
			flag = !(await WeaponComponents.EnsureLoadedAsync($"weapon_{equip.SqlId}").ConfigureAwait(continueOnCapturedContext: false));
		}
		if (flag)
		{
			return;
		}
		List<Func<CancellationToken, Task>> pending = new List<Func<CancellationToken, Task>>(4);
		InlineInventoryOps.Value = pending;
		try
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Main.SafeEntityExists(player) && player.GetUUID() == equip.Uuid && player.GetSessionData()?.SessionGeneration == equip.Generation && (equip.SqlId <= 0 || NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", key - 1).SqlId == equip.SqlId))
				{
					ChangeWeaponCore(player, key);
				}
			}, "ChangeWeaponFromInventoryAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 945).ConfigureAwait(continueOnCapturedContext: false);
			foreach (Func<CancellationToken, Task> item in pending)
			{
				cancellationToken.ThrowIfCancellationRequested();
				await item(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			InlineInventoryOps.Value = null;
		}
	}

	private static void ReturnAmmoToInventory(ExtPlayer player, ItemId weaponItemId, int amount)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || amount <= 0 || !WeaponsAmmoTypes.ContainsKey(weaponItemId) || !WeaponsClipsMax.ContainsKey(weaponItemId))
		{
			return;
		}
		ItemId aType = WeaponsAmmoTypes[weaponItemId];
		int num = NeptuneEvo.Chars.Repository.isFreeSlots(player, aType, amount, send: false);
		if (num == -1)
		{
			InventoryItemData dropFull = new InventoryItemData(0, aType, amount);
			ScheduleInventoryOp(player, async (CancellationToken ct) =>
			{
				try
				{
					await NeptuneEvo.Chars.Repository.ItemsDropAsync(player, dropFull).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"ReturnAmmoToInventory ItemsDrop Exception: {arg}");
				}
			});
			return;
		}
		int uuid = characterData.UUID;
		int giveCount = ((num == 0) ? amount : ((num > 0) ? num : 0));
		if (giveCount > 0)
		{
			ScheduleInventoryOp(player, async (CancellationToken ct) =>
			{
				try
				{
					await NeptuneEvo.Chars.Repository.AddNewItemAsync(player, $"char_{uuid}", "inventory", aType, giveCount, "", stack: true, 35, isInfo: false).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"ReturnAmmoToInventory AddNewItem Exception: {arg}");
				}
			});
		}
		if (num <= 0)
		{
			return;
		}
		num = amount - num;
		InventoryItemData dropPartial = new InventoryItemData(0, aType, num);
		ScheduleInventoryOp(player, async (CancellationToken ct) =>
		{
			try
			{
				await NeptuneEvo.Chars.Repository.ItemsDropAsync(player, dropPartial).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"ReturnAmmoToInventory ItemsDrop Exception: {arg}");
			}
		});
	}

	public static void RefundSavedWeaponClip(ExtPlayer player, ItemId weaponItemId, int weaponSqlId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && weaponSqlId > 0)
			{
				if (!sessionData.SavedWeaponClipAmmo.TryGetValue(weaponSqlId, out var value) || value <= 0)
				{
					sessionData.SavedWeaponClipAmmo.Remove(weaponSqlId);
					return;
				}
				sessionData.SavedWeaponClipAmmo.Remove(weaponSqlId);
				ReturnAmmoToInventory(player, weaponItemId, value);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RefundSavedWeaponClip Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.weapon.ammoin")]
	public static void RemoveAmmo(ExtPlayer player, int hash, int ammoInClip, int weaponSqlId = 0)
	{
		if (!InboundArgs.server_weapon_ammoinArgs.TryParse(new object[3] { hash, ammoInClip, weaponSqlId }, out var dto, out var _))
		{
			return;
		}
		hash = dto.A0;
		ammoInClip = dto.A1;
		weaponSqlId = dto.A2;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.GetCharacterData() == null || weaponSqlId <= 0 || !sessionData.SavedWeaponClipAmmo.TryGetValue(weaponSqlId, out var value) || value <= 0 || !EconomyInputValidation.IsPositiveAmount(ammoInClip, 5000))
			{
				return;
			}
			Hash hash2 = (Hash)hash;
			if (Enum.TryParse<ItemId>(hash2.ToString(), out var result) && WeaponsAmmoTypes.ContainsKey(result) && WeaponsClipsMax.ContainsKey(result))
			{
				if (ammoInClip > value)
				{
					ammoInClip = value;
				}
				if (ammoInClip > 0)
				{
					sessionData.SavedWeaponClipAmmo.Remove(weaponSqlId);
					ReturnAmmoToInventory(player, result, ammoInClip);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_playerAmmoIn Exception: " + ex.ToString());
		}
	}

	public static WeaponRepairResult TryRepairActiveWeapon(ExtPlayer player, double targetPercent = 0.7)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap?.Item == null || sessionData.ActiveWeap.Index == -1)
			{
				return default;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
			if (itemData.ItemId == ItemId.Debug)
			{
				return default;
			}
			if (NeptuneEvo.Chars.Repository.ItemsInfo[itemData.ItemId].functionType != newItemType.Weapons)
			{
				return default;
			}
			if (!CustomDamage.WeaponsHP.TryGetValue(itemData.ItemId, out var value))
			{
				value = 100;
			}
			string text = "000000000";
			bool flag = false;
			int num = value;
			if (!string.IsNullOrEmpty(itemData.Data))
			{
				flag = itemData.Data.Contains("_CACHE");
				if (itemData.Data.Contains("_"))
				{
					string[] array = (flag ? itemData.Data.Replace("_CACHE", "") : itemData.Data).Split('_');
					if (array.Length >= 2)
					{
						text = array[0];
						if (int.TryParse(array[1], out var result))
						{
							num = result;
						}
					}
				}
				else
				{
					text = (flag ? itemData.Data.Replace("_CACHE", "") : itemData.Data);
					if (string.IsNullOrWhiteSpace(text))
					{
						text = "000000000";
					}
					num = value;
					itemData.Data = $"{text}_{value}" + (flag ? "_CACHE" : "");
				}
			}
			if (value > 0 && (double)num * 100.0 / (double)value >= targetPercent * 100.0)
			{
				return default;
			}
			int num2 = (int)Math.Floor((double)value * targetPercent);
			if (num2 < 1)
			{
				num2 = 1;
			}
			itemData.Data = $"{text}_{num2}" + (flag ? "_CACHE" : "");
			NeptuneEvo.Chars.Repository.SetItemData(player, "fastSlots", sessionData.ActiveWeap.Index, itemData, send: true, check: false, isSqlUpdate: true, isInfo: false, isWeaponShot: true);
			return new WeaponRepairResult(success: true, num2, value);
		}
		catch (Exception ex)
		{
			Log.Write("TryRepairActiveWeapon Exception: " + ex.ToString());
			return default;
		}
	}

	public static void ReconcileActiveWeapon(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData?.ActiveWeap?.Item != null && sessionData.ActiveWeap.Index >= 0)
			{
				InventoryItemData item = sessionData.ActiveWeap.Item;
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
				if (itemData.ItemId == ItemId.Debug || itemData.SqlId != item.SqlId)
				{
					TakeWeaponInternal(player, notifyRp: true, clearClient: true, syncAttachments: false);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ReconcileActiveWeapon Exception: " + ex.ToString());
		}
	}

	public static void RemoveHands(ExtPlayer player, bool syncAttachments = true, bool notifyRp = true)
	{
		try
		{
			TakeWeaponInternal(player, notifyRp, clearClient: true, syncAttachments);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Pickaxe);
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.WorkAxeProp);
		}
		catch (Exception ex)
		{
			Log.Write("RemoveHands Exception: " + ex.ToString());
		}
	}

	[CustomEvent("weapon.stripHolster")]
	public static void RemoteEvent_stripHolster(ExtPlayer player)
	{
		try
		{
			RemoveHands(player);
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_stripHolster Exception: " + ex.ToString());
		}
	}

	public static int NextWeaponEquipGen(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return 1;
		}
		sessionData.WeaponEquipGen++;
		if (sessionData.WeaponEquipGen <= 0)
		{
			sessionData.WeaponEquipGen = 1;
		}
		return sessionData.WeaponEquipGen;
	}

	public static void ClientWeaponSet(ExtPlayer player, int gen, int weaponHash, int ammo, int itemId, int sqlId, bool isReload = false)
	{
		if (weaponHash != -1569615261 && AirHornItemService.IsAffected(player))
		{
			weaponHash = -1569615261;
			ammo = 0;
			itemId = 0;
			sqlId = 0;
			isReload = false;
		}
		ThrowableItemService.SetEquipPermission(player, itemId, sqlId, ammo);
		if (isReload)
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				sessionData.WeaponReloadUntil = ServerTime.NowMsk.AddMilliseconds((itemId == 145) ? 4500 : 2500);
			}
		}
		ClientEvents.client_weapon_set(player, gen, weaponHash, ammo, itemId, sqlId, isReload);
	}

	[CustomEvent("TakeWeapon")]
	public static void TakeWeapon(ExtPlayer player, bool notifyRp = true, bool clearClient = true)
	{
		if (InboundArgs.TakeWeaponArgs.TryParse(new object[2] { notifyRp, clearClient }, out var dto, out var _))
		{
			notifyRp = dto.A0;
			clearClient = dto.A1;
			TakeWeaponInternal(player, notifyRp, clearClient);
		}
	}

	public static void TakeWeaponInternal(ExtPlayer player, bool notifyRp = true, bool clearClient = true, bool syncAttachments = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int num = 0;
			if (clearClient)
			{
				num = NextWeaponEquipGen(player);
				ClientWeaponSet(player, num, -1569615261, 0, 0, 0);
			}
			ItemStruct activeWeap = sessionData.ActiveWeap;
			if (activeWeap.Item == null || activeWeap.Index == -1)
			{
				sessionData.ActiveWeap = new ItemStruct("", -1, null);
				return;
			}
			ItemId itemId = activeWeap.Item.ItemId;
			if (itemId == ItemId.Debug)
			{
				sessionData.ActiveWeap = new ItemStruct("", -1, null);
				return;
			}
			sessionData.ActiveWeap = new ItemStruct("", -1, null);
			ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[itemId];
			if (itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons)
			{
				if (itemsInfo.functionType == newItemType.Weapons)
				{
					OnStartTimerWeaponUpdate(player, activeWeap.Item.SqlId);
					RefundSavedWeaponClip(player, itemId, activeWeap.Item.SqlId);
				}
				if (notifyRp)
				{
					Commands.RPChat("sme", player, "убрал" + (characterData.Gender ? "" : "а") + " " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name);
				}
				sessionData.LastActiveWeap = 0;
				WeaponComponents.Remove(player);
			}
			else if (activeWeap.Location != null && activeWeap.Item != null)
			{
				int num2 = NeptuneEvo.Chars.Repository.ItemsHands(player, activeWeap.Location, activeWeap.Index, activeWeap.Item, false);
				if (notifyRp && num2 == 1)
				{
					Commands.RPChat("sme", player, "убрал" + (characterData.Gender ? "" : "а") + " " + NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TakeWeapon Exception: " + ex.ToString());
		}
		finally
		{
			if (clearClient & syncAttachments)
			{
				Controller.SyncFromFastSlots(player);
			}
		}
	}

	public static void OnClearTimerWeaponUpdate(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			WeaponData lastActive = sessionData.LastActive;
			if (lastActive.ClearTime != string.Empty)
			{
				Timers.Stop(lastActive.ClearTime);
				lastActive.ClearTime = string.Empty;
			}
			lastActive.WeaponSqlId = 0;
		}
	}

	private static void OnStartTimerWeaponUpdate(ExtPlayer player, int nextSqlId)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			WeaponData lastActive = sessionData.LastActive;
			if (lastActive.WeaponSqlId != 0)
			{
				return;
			}
			lastActive.WeaponSqlId = nextSqlId;
			int weaponTimerPlayerId = player.Value;
			int weaponTimerGeneration = sessionData.SessionGeneration;
			lastActive.ClearTime = Timers.StartOnce(5000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(weaponTimerPlayerId, weaponTimerGeneration, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null)
					{
						WeaponData lastActive2 = sessionData2.LastActive;
						lastActive2.WeaponSqlId = 0;
						lastActive2.ClearTime = string.Empty;
					}
				}
			}, isnapitask: false, "OnStartTimerWeaponUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 1343) ?? string.Empty;
		}
		catch (Exception ex)
		{
			Log.Write("OnStartTimerWeaponUpdate Exception: " + ex.ToString());
		}
	}

	[CustomEvent("changeweap")]
	public static void RemoteEvent_changeWeapon(ExtPlayer player, int key)
	{
		if (!InboundArgs.changeweapArgs.TryParse(new object[1] { key }, out var dto, out var _))
		{
			return;
		}
		key = dto.A0;
		if (!(player == null) && player.Exists)
		{
			int value = player.Value;
			int keyLocal = key;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await ChangeWeaponFromInventoryAsync(player, keyLocal, ct).ConfigureAwait(continueOnCapturedContext: false);
			}, value, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "RemoteEvent_changeWeapon", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\WeaponRepository.cs", 1374) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("WeaponRepository admit rejected");
			}
		}
	}

	private static void ChangeWeaponCore(ExtPlayer player, int key)
	{
		if (HalloweenEvent.InMission(player))
		{
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1 || sessionData.DeathData.InDeath || sessionData.AntiAnimDown || AirHornItemService.IsAffected(player) || (sessionData.CuffedData != null && sessionData.CuffedData.Cuffed))
			{
				return;
			}
			key--;
			if (!EconomyInputValidation.IsValidIndex(key, 5))
			{
				return;
			}
			InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", key);
			if (ThrowableItemService.IsPending(itemData.SqlId))
			{
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			if ((nowMsk - sessionData.LastChangeWeapAt).TotalMilliseconds < 700.0 || nowMsk < sessionData.WeaponReloadUntil)
			{
				return;
			}
			sessionData.LastChangeWeapAt = nowMsk;
			int index = sessionData.ActiveWeap.Index;
			if (itemData.ItemId == ItemId.Debug)
			{
				if (index < 0 || index == key)
				{
					return;
				}
				InventoryItemData itemData2 = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", index);
				if (itemData2.ItemId == ItemId.Debug || !NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemData2.ItemId))
				{
					return;
				}
				ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[itemData2.ItemId];
				if (itemsInfo.functionType == newItemType.Weapons || itemsInfo.functionType == newItemType.MeleeWeapons || WorkToolHandLogic.IsHandPropItem(itemData2.ItemId))
				{
					TakeWeaponInternal(player);
					if (itemsInfo.functionType == newItemType.Weapons)
					{
						PlayWeaponSwitchFx(player, isDraw: false, itemData2.ItemId);
					}
				}
			}
			else
			{
				if (!NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey(itemData.ItemId))
				{
					return;
				}
				ItemsInfo itemsInfo2 = NeptuneEvo.Chars.Repository.ItemsInfo[itemData.ItemId];
				if (itemsInfo2.functionType == newItemType.Weapons || itemsInfo2.functionType == newItemType.MeleeWeapons)
				{
					if (index == key)
					{
						TakeWeaponInternal(player);
						if (itemsInfo2.functionType == newItemType.Weapons)
						{
							PlayWeaponSwitchFx(player, isDraw: false, itemData.ItemId);
						}
						return;
					}
					if (player.IsInVehicle && (itemsInfo2.functionType == newItemType.MeleeWeapons || (itemsInfo2.functionType == newItemType.Weapons && player.VehicleSeat == 0)))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoWeaponOnVeh), 3000);
						return;
					}
					if (UpdateData.IsCombatEquipBlocked(player, itemData.ItemId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoTimeWeapon), 3000);
						return;
					}
					if (characterData.ArrestTime >= 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoKPZ), 3000);
						return;
					}
					if (characterData.Ungunban > 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGunbanMins, DurationFormat.FromSeconds(characterData.Ungunban)), 3000);
						return;
					}
					if (!GangCaptureRules.CanEquipWeapon(player, itemData.ItemId))
					{
						GangCaptureRules.NotifyWeaponBlocked(player);
						return;
					}
					if (!FamilyCaptureRules.CanEquipWeapon(player, itemData.ItemId))
					{
						FamilyCaptureRules.NotifyWeaponBlocked(player);
						return;
					}
					if (IsInEventWeaponBanZone(player) && IsEventBannedWeaponItem(itemData.ItemId))
					{
						NotifyEventWeaponBanned(player);
						return;
					}
					if (sessionData.IsInAirDropZone && new HashSet<ItemId>
					{
						ItemId.SniperRifle,
						ItemId.MarksmanRifle,
						ItemId.MarksmanRifleMk2,
						ItemId.PrecisionRifle,
						ItemId.HeavySniper,
						ItemId.HeavySniperMk2
					}.Contains(itemData.ItemId))
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "В зоне AirDrop нельзя использовать снайперские винтовки!", 500);
						return;
					}
					TakeWeaponInternal(player, notifyRp: false, clearClient: false, syncAttachments: false);
					sessionData.ActiveWeap = new ItemStruct("", key, itemData);
					try
					{
						Hash hash = GetHash(itemData.ItemId.ToString());
						int gen = NextWeaponEquipGen(player);
						if (WeaponsAmmoTypes.ContainsKey(itemData.ItemId))
						{
							ItemId itemId = WeaponsAmmoTypes[itemData.ItemId];
							ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", itemId);
							if (itemStruct?.Item == null)
							{
								ClientWeaponSet(player, gen, (int)hash, 0, (int)itemData.ItemId, itemData.SqlId);
								if (itemData.SqlId > 0)
								{
									sessionData.SavedWeaponClipAmmo.Remove(itemData.SqlId);
								}
								WeaponComponents.Give(player, (uint)hash, $"weapon_{itemData.SqlId}", "weapon");
							}
							else
							{
								int count = itemStruct.Item.Count;
								int maxClip = CraftAttachmentService.GetMaxClip(itemData);
								int num = ((count == 0 || count < maxClip) ? count : maxClip);
								if (itemData.SqlId <= 0)
								{
									num = 0;
								}
								if (num != 0)
								{
									if (itemStruct.Location == null)
									{
										return;
									}
									string loc = itemStruct.Location;
									int idx = itemStruct.Index;
									int take = num;
									ScheduleInventoryOp(player, async (CancellationToken ct) =>
									{
										await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, loc, idx, take).ConfigureAwait(continueOnCapturedContext: false);
									});
								}
								ClientWeaponSet(player, gen, (int)hash, num, (int)itemData.ItemId, itemData.SqlId);
								if (itemData.SqlId > 0)
								{
									if (num > 0)
									{
										sessionData.SavedWeaponClipAmmo[itemData.SqlId] = num;
									}
									else
									{
										sessionData.SavedWeaponClipAmmo.Remove(itemData.SqlId);
									}
								}
								WeaponComponents.Give(player, (uint)hash, $"weapon_{itemData.SqlId}", "weapon");
							}
						}
						else
						{
							int ammo = ((itemData.ItemId != ItemId.Snowball) ? 1 : 10);
							ClientWeaponSet(player, gen, (int)hash, ammo, (int)itemData.ItemId, itemData.SqlId);
						}
						sessionData.LastActiveWeap = itemData.SqlId;
						NeptuneEvo.Fractions.Progress.Repository.Record(player, "weapon_fast_slot", 1, "fast_slot");
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 99);
						Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " " + itemsInfo2.Name);
						if (sessionData.HandsUp)
						{
							Trigger.StopAnimation(player);
							sessionData.HandsUp = false;
						}
						if (itemsInfo2.functionType == newItemType.Weapons)
						{
							PlayWeaponSwitchFx(player, isDraw: true, itemData.ItemId);
						}
						return;
					}
					finally
					{
						Controller.SyncFromFastSlots(player);
					}
				}
				if (itemsInfo2.functionType == newItemType.Alco || itemData.ItemId == ItemId.Beer)
				{
					if (NeptuneEvo.Chars.Repository.ItemsHands(player, "fastSlots", key, itemData) == -1)
					{
						int useKey = key;
						ScheduleInventoryOp(player, async (CancellationToken ct) =>
						{
							await NeptuneEvo.Chars.Repository.ItemsUseAsync(player, "fastSlots", useKey, fastSlotsToggled: false).ConfigureAwait(continueOnCapturedContext: false);
						});
					}
					else
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 99);
					}
					return;
				}
				if (index == key)
				{
					TakeWeaponInternal(player);
					return;
				}
				if (!player.IsInVehicle || !WorkToolHandLogic.IsHandPropItem(itemData.ItemId))
				{
					TakeWeaponInternal(player, notifyRp: false, clearClient: false, syncAttachments: false);
					try
					{
						int gen2 = NextWeaponEquipGen(player);
						ClientWeaponSet(player, gen2, -1569615261, 0, 0, 0);
						if (sessionData.HandsUp)
						{
							Trigger.StopAnimation(player);
							sessionData.HandsUp = false;
						}
						int num2 = NeptuneEvo.Chars.Repository.ItemsHands(player, "fastSlots", key, itemData, true);
						if (num2 != 1)
						{
							sessionData.ActiveWeap = new ItemStruct("", -1, null);
							if (num2 == -1)
							{
								int useKey2 = key;
								ScheduleInventoryOp(player, async (CancellationToken ct) =>
								{
									await NeptuneEvo.Chars.Repository.ItemsUseAsync(player, "fastSlots", useKey2, fastSlotsToggled: false).ConfigureAwait(continueOnCapturedContext: false);
								});
							}
						}
						else
						{
							sessionData.ActiveWeap = new ItemStruct("", key, itemData);
							NeptuneEvo.Fractions.Progress.Repository.Record(player, "weapon_fast_slot", 1, "fast_slot");
							NeptuneEvo.BattlePass.Repository.UpdateReward(player, 99);
						}
						return;
					}
					finally
					{
						Controller.SyncFromFastSlots(player);
					}
				}
				WorkToolHandLogic.NotifyCantEquipInVehicle(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoteEvent_changeWeapon Exception: " + ex.ToString());
		}
	}
}
