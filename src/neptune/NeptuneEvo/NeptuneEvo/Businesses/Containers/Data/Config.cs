using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Businesses.Containers.Classes;
using NeptuneEvo.Businesses.Containers.Enums;
using NeptuneEvo.Core;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.Containers.Data;

public class Config
{
	[JsonProperty("command_start")]
	public const string COMMAND_START = "startcont";

	[JsonProperty("blip_name")]
	public static readonly string BLIP_NAME = "Аукцион контейнеров";

	[JsonProperty("blip_sprite")]
	public static readonly short BLIP_SPRITE = 842;

	[JsonProperty("blip_inactive_color")]
	public static readonly byte BLIP_INACTIVE_COLOR = 4;

	[JsonProperty("blip_active_color")]
	public static readonly byte BLIP_ACTIVE_COLOR = 2;

	[JsonProperty("location")]
	public static readonly Vector3 LOCATION = new Vector3(884.9928, -2938.086, 5.900781);

	[JsonProperty("container_auction_duration")]
	public static readonly int CONTAINER_AUCTION_DURATION = 40;

	[JsonProperty("time_rule_to_add_by_bet")]
	public static readonly int TIME_RULE_TO_ADD_BY_BET = 60;

	[JsonProperty("time_add_auction_by_bet")]
	public static readonly int TIME_ADD_AUCTION_BY_BET = 30;

	[JsonProperty("auction_time")]
	public static readonly Dictionary<DayOfWeek, int[]> AUCTION_TIME = new Dictionary<DayOfWeek, int[]>
	{
		{
			DayOfWeek.Monday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Tuesday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Wednesday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Thursday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Friday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Saturday,
			new int[1] { 18 }
		},
		{
			DayOfWeek.Sunday,
			new int[1] { 18 }
		}
	};

	[JsonProperty("container_settings")]
	public static readonly Dictionary<ContainerType, ContainerSettingsData> CONTAINER_SETTINGS = new Dictionary<ContainerType, ContainerSettingsData> { 
	{
		ContainerType.Donate,
		new ContainerSettingsData("Уникальный Транспорт", GenerateContainerPrizes(), isDonate: false, "prop_container_02a", "prop_cntrdoor_ld_l", "prop_cntrdoor_ld_r")
	} };

	private static List<string> GetDonateVehicles()
	{
		List<string> list = (from b in BusinessManager.VehInfosData
			where b.Value.salon == BusinessManager.AutoSaloType.BattlePass
			where b.Value.price > 0
			select b.Key).ToList();
		if (list.Count == 0)
		{
			return new List<string>();
		}
		return list;
	}

	private static List<PrizeData> GenerateContainerPrizes()
	{
		List<PrizeData> list = new List<PrizeData>();
		foreach (string donateVehicle in GetDonateVehicles())
		{
			list.Add(new PrizeData(donateVehicle, 100, Rarity.Unique));
		}
		return list;
	}
}
