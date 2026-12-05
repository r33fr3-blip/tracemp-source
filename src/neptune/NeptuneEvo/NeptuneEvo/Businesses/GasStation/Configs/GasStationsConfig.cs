using System.Collections.Generic;
using NeptuneEvo.Businesses.GasStation.Enums;
using NeptuneEvo.Businesses.VehiclePetrol.Enums;
using NeptuneEvo.Chars.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.GasStation.Configs;

public class GasStationsConfig
{
	[JsonProperty("default_type")]
	public GasStationType DefaultType { get; set; } = GasStationType.LimitedLtd;

	[JsonProperty("station_types")]
	public Dictionary<int, GasStationType> StationTypes { get; set; } = new Dictionary<int, GasStationType>
	{
		{
			18,
			GasStationType.LimitedLtd
		},
		{
			19,
			GasStationType.Ron
		},
		{
			20,
			GasStationType.XEro
		},
		{
			21,
			GasStationType.GlobeOil
		},
		{
			22,
			GasStationType.LimitedLtd
		},
		{
			23,
			GasStationType.GlobeOil
		},
		{
			24,
			GasStationType.Ron
		},
		{
			25,
			GasStationType.LimitedLtd
		},
		{
			26,
			GasStationType.Ron
		},
		{
			27,
			GasStationType.Ron
		},
		{
			28,
			GasStationType.XEro
		},
		{
			29,
			GasStationType.LimitedLtd
		},
		{
			30,
			GasStationType.Ron
		},
		{
			31,
			GasStationType.XEro
		},
		{
			32,
			GasStationType.Ron
		},
		{
			33,
			GasStationType.LimitedLtd
		},
		{
			34,
			GasStationType.GlobeOil
		},
		{
			35,
			GasStationType.Ron
		}
	};

	[JsonProperty("petrol_types")]
	public Dictionary<PetrolType, PetrolTypeData> PetrolTypes { get; set; } = new Dictionary<PetrolType, PetrolTypeData>
	{
		{
			PetrolType.Regular,
			new PetrolTypeData
			{
				Name = "Regular",
				Price = 10
			}
		},
		{
			PetrolType.Plus,
			new PetrolTypeData
			{
				Name = "Plus",
				Price = 15
			}
		},
		{
			PetrolType.Premium,
			new PetrolTypeData
			{
				Name = "Premium",
				Price = 25
			}
		},
		{
			PetrolType.Diesel,
			new PetrolTypeData
			{
				Name = "Diesel",
				Price = 7
			}
		},
		{
			PetrolType.Electro,
			new PetrolTypeData
			{
				Name = "Electro",
				Price = 3
			}
		}
	};

	[JsonProperty("products")]
	public List<ProductData> Products { get; set; } = new List<ProductData>
	{
		new ProductData
		{
			Name = "Канистра",
			Price = 1500,
			ItemId = ItemId.GasCan,
			Count = 1
		},
		new ProductData
		{
			Name = "Гаечный ключ",
			Price = 700,
			ItemId = ItemId.Wrench,
			Count = 194
		},
		new ProductData
		{
			Name = "Пиво Pißwasser",
			Price = 210,
			ItemId = ItemId.Beer,
			Count = 1
		},
		new ProductData
		{
			Name = "Тост Пит-стоп",
			Price = 325,
			ItemId = ItemId.PitStopToast,
			Count = 1
		}
	};
}
