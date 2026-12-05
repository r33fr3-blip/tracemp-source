using System.Collections.Generic;

namespace Redage.SDK.Models;

public class ArmorSkinVestLayoutFile
{
	public ArmorSkinVestGenderLayoutDto? Male { get; set; }

	public ArmorSkinVestGenderLayoutDto? Female { get; set; }

	public void EnsureDefaults()
	{
		ArmorSkinVestLayoutFile armorSkinVestLayoutFile = CreateDefault();
		if (Male == null)
		{
			ArmorSkinVestGenderLayoutDto armorSkinVestGenderLayoutDto = (Male = armorSkinVestLayoutFile.Male);
		}
		if (Female == null)
		{
			ArmorSkinVestGenderLayoutDto armorSkinVestGenderLayoutDto = (Female = armorSkinVestLayoutFile.Female);
		}
		PatchGender(Male, armorSkinVestLayoutFile.Male);
		PatchGender(Female, armorSkinVestLayoutFile.Female);
	}

	private static void PatchGender(ArmorSkinVestGenderLayoutDto? target, ArmorSkinVestGenderLayoutDto? fallback)
	{
		if (target == null || fallback == null)
		{
			return;
		}
		ArmorSkinVestGenderLayoutDto armorSkinVestGenderLayoutDto = target;
		if (armorSkinVestGenderLayoutDto.Civilian == null)
		{
			ArmorSkinVestCivilianDto armorSkinVestCivilianDto = (armorSkinVestGenderLayoutDto.Civilian = fallback.Civilian);
		}
		if (target.Civilian != null && fallback.Civilian != null)
		{
			ArmorSkinVestCivilianDto armorSkinVestCivilianDto = target.Civilian;
			if (armorSkinVestCivilianDto.LightDefault == null)
			{
				ArmorSkinVestPair armorSkinVestPair = (armorSkinVestCivilianDto.LightDefault = fallback.Civilian.LightDefault);
			}
			armorSkinVestCivilianDto = target.Civilian;
			if (armorSkinVestCivilianDto.HeavySand == null)
			{
				ArmorSkinVestPair armorSkinVestPair = (armorSkinVestCivilianDto.HeavySand = fallback.Civilian.HeavySand);
			}
			armorSkinVestCivilianDto = target.Civilian;
			if (armorSkinVestCivilianDto.HeavyGreen == null)
			{
				ArmorSkinVestPair armorSkinVestPair = (armorSkinVestCivilianDto.HeavyGreen = fallback.Civilian.HeavyGreen);
			}
			armorSkinVestCivilianDto = target.Civilian;
			if (armorSkinVestCivilianDto.HeavyBlack == null)
			{
				ArmorSkinVestPair armorSkinVestPair = (armorSkinVestCivilianDto.HeavyBlack = fallback.Civilian.HeavyBlack);
			}
		}
		armorSkinVestGenderLayoutDto = target;
		if (armorSkinVestGenderLayoutDto.ServiceLight == null)
		{
			Dictionary<string, ArmorSkinVestPair> dictionary = (armorSkinVestGenderLayoutDto.ServiceLight = new Dictionary<string, ArmorSkinVestPair>());
		}
		armorSkinVestGenderLayoutDto = target;
		if (armorSkinVestGenderLayoutDto.ServiceHeavy == null)
		{
			Dictionary<string, ArmorSkinVestPair> dictionary = (armorSkinVestGenderLayoutDto.ServiceHeavy = new Dictionary<string, ArmorSkinVestPair>());
		}
		armorSkinVestGenderLayoutDto = target;
		if (armorSkinVestGenderLayoutDto.Cards == null)
		{
			List<ArmorSkinVestCardDto> list = (armorSkinVestGenderLayoutDto.Cards = new List<ArmorSkinVestCardDto>());
		}
	}

	public static ArmorSkinVestLayoutFile CreateDefault()
	{
		ArmorSkinVestCivilianDto civilian = new ArmorSkinVestCivilianDto
		{
			LightDefault = new ArmorSkinVestPair
			{
				Drawable = 28,
				Texture = 6
			},
			HeavySand = new ArmorSkinVestPair
			{
				Drawable = 15,
				Texture = 0
			},
			HeavyGreen = new ArmorSkinVestPair
			{
				Drawable = 15,
				Texture = 1
			},
			HeavyBlack = new ArmorSkinVestPair
			{
				Drawable = 15,
				Texture = 2
			}
		};
		Dictionary<string, ArmorSkinVestPair> serviceLight = new Dictionary<string, ArmorSkinVestPair>
		{
			["cityhall"] = new ArmorSkinVestPair
			{
				Drawable = 103,
				Texture = 8
			},
			["lspd"] = new ArmorSkinVestPair
			{
				Drawable = 71,
				Texture = 0
			},
			["ems"] = new ArmorSkinVestPair
			{
				Drawable = 114,
				Texture = 0
			},
			["fib"] = new ArmorSkinVestPair
			{
				Drawable = 71,
				Texture = 3
			},
			["army"] = new ArmorSkinVestPair
			{
				Drawable = 71,
				Texture = 2
			},
			["news"] = new ArmorSkinVestPair
			{
				Drawable = 114,
				Texture = 3
			},
			["sheriff"] = new ArmorSkinVestPair
			{
				Drawable = 71,
				Texture = 1
			}
		};
		Dictionary<string, ArmorSkinVestPair> serviceHeavy = new Dictionary<string, ArmorSkinVestPair>
		{
			["cityhall"] = new ArmorSkinVestPair
			{
				Drawable = 103,
				Texture = 8
			},
			["lspd"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 1
			},
			["ems"] = new ArmorSkinVestPair
			{
				Drawable = 114,
				Texture = 2
			},
			["fib"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 0
			},
			["army"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 2
			},
			["news"] = new ArmorSkinVestPair
			{
				Drawable = 114,
				Texture = 4
			},
			["sheriff"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 3
			}
		};
		List<ArmorSkinVestCardDto> cards = new List<ArmorSkinVestCardDto>
		{
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 2,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 3,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 4,
				FactionTag = "EMS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 5,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 6,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 7,
				FactionTag = "LSNEWS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 65,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 65,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 65,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 4,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 5,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 0,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 3,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 71,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 71,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 71,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 71,
				Texture = 3,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 74,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 74,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 74,
				Texture = 2,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 74,
				Texture = 3,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 75,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 2,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 3,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 4,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 5,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 6,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 7,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 103,
				Texture = 8,
				FactionTag = "CITY",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 114,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 114,
				Texture = 1,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 114,
				Texture = 2,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 114,
				Texture = 4,
				FactionTag = "LSNEWS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 5,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 6,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 7,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 8,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 9,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 136,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 136,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 136,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 136,
				Texture = 3,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 136,
				Texture = 4,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 135,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 135,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 135,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 135,
				Texture = 3,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 135,
				Texture = 4,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 1,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 2,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 4,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 5,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 6,
				FactionTag = "LSNEWS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 130,
				Texture = 7,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 1,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 2,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 4,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 5,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 6,
				FactionTag = "LSNEWS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 129,
				Texture = 7,
				FactionTag = "LSPD",
				Heavy = true
			}
		};
		ArmorSkinVestCivilianDto civilian2 = new ArmorSkinVestCivilianDto
		{
			LightDefault = new ArmorSkinVestPair
			{
				Drawable = 28,
				Texture = 6
			},
			HeavySand = new ArmorSkinVestPair
			{
				Drawable = 17,
				Texture = 0
			},
			HeavyGreen = new ArmorSkinVestPair
			{
				Drawable = 17,
				Texture = 1
			},
			HeavyBlack = new ArmorSkinVestPair
			{
				Drawable = 17,
				Texture = 2
			}
		};
		Dictionary<string, ArmorSkinVestPair> serviceLight2 = new Dictionary<string, ArmorSkinVestPair>
		{
			["cityhall"] = new ArmorSkinVestPair
			{
				Drawable = 113,
				Texture = 0
			},
			["lspd"] = new ArmorSkinVestPair
			{
				Drawable = 67,
				Texture = 0
			},
			["ems"] = new ArmorSkinVestPair
			{
				Drawable = 116,
				Texture = 0
			},
			["fib"] = new ArmorSkinVestPair
			{
				Drawable = 67,
				Texture = 2
			},
			["army"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 2
			},
			["news"] = new ArmorSkinVestPair
			{
				Drawable = 116,
				Texture = 3
			},
			["sheriff"] = new ArmorSkinVestPair
			{
				Drawable = 67,
				Texture = 1
			}
		};
		Dictionary<string, ArmorSkinVestPair> serviceHeavy2 = new Dictionary<string, ArmorSkinVestPair>
		{
			["cityhall"] = new ArmorSkinVestPair
			{
				Drawable = 103,
				Texture = 8
			},
			["lspd"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 1
			},
			["ems"] = new ArmorSkinVestPair
			{
				Drawable = 116,
				Texture = 2
			},
			["fib"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 0
			},
			["army"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 2
			},
			["news"] = new ArmorSkinVestPair
			{
				Drawable = 116,
				Texture = 4
			},
			["sheriff"] = new ArmorSkinVestPair
			{
				Drawable = 70,
				Texture = 3
			}
		};
		List<ArmorSkinVestCardDto> cards2 = new List<ArmorSkinVestCardDto>
		{
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 2,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 3,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 4,
				FactionTag = "EMS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 5,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 6,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 62,
				Texture = 7,
				FactionTag = "LSNEWS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 63,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 63,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 63,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 2,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 64,
				Texture = 3,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 66,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 67,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 0,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 68,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 69,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 0,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 70,
				Texture = 3,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 72,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 72,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 72,
				Texture = 2,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 72,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 1,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 2,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 73,
				Texture = 3,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 74,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 113,
				Texture = 1,
				FactionTag = "CITY",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 113,
				Texture = 2,
				FactionTag = "CITY",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 1,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 2,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 4,
				FactionTag = "LSNEWS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 5,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 6,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 7,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 8,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 116,
				Texture = 9,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 139,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 139,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 139,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 139,
				Texture = 3,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 139,
				Texture = 4,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 138,
				Texture = 0,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 138,
				Texture = 1,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 138,
				Texture = 2,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 138,
				Texture = 3,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 138,
				Texture = 4,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 1,
				FactionTag = "FIB",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 2,
				FactionTag = "GOV",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 4,
				FactionTag = "SANG",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 5,
				FactionTag = "SHERIFF",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 6,
				FactionTag = "LSNEWS",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 133,
				Texture = 7,
				FactionTag = "LSPD",
				Heavy = false
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 0,
				FactionTag = "EMS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 1,
				FactionTag = "FIB",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 2,
				FactionTag = "GOV",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 3,
				FactionTag = "LSPD",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 4,
				FactionTag = "SANG",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 5,
				FactionTag = "SHERIFF",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 6,
				FactionTag = "LSNEWS",
				Heavy = true
			},
			new ArmorSkinVestCardDto
			{
				Drawable = 132,
				Texture = 7,
				FactionTag = "LSPD",
				Heavy = true
			}
		};
		return new ArmorSkinVestLayoutFile
		{
			Male = new ArmorSkinVestGenderLayoutDto
			{
				Civilian = civilian,
				ServiceLight = serviceLight,
				ServiceHeavy = serviceHeavy,
				Cards = cards
			},
			Female = new ArmorSkinVestGenderLayoutDto
			{
				Civilian = civilian2,
				ServiceLight = serviceLight2,
				ServiceHeavy = serviceHeavy2,
				Cards = cards2
			}
		};
	}
}
