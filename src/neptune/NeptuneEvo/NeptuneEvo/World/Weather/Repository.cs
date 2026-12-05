using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.Weather.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.World.Weather;

public class Repository
{
	private static IReadOnlyDictionary<int, List<int>> WeatherList = new Dictionary<int, List<int>>
	{
		{
			0,
			new List<int> { 1, 2, 3, 5, 4 }
		},
		{
			1,
			new List<int> { 0, 2, 3, 5, 4 }
		},
		{
			2,
			new List<int> { 1, 5, 6, 7, 4 }
		},
		{
			3,
			new List<int> { 0, 1, 2, 3, 4 }
		},
		{
			4,
			new List<int> { 1, 2, 3, 5 }
		},
		{
			5,
			new List<int> { 1, 2, 3, 4, 5 }
		},
		{
			6,
			new List<int> { 8, 4, 2 }
		},
		{
			7,
			new List<int> { 8, 4, 2 }
		},
		{
			8,
			new List<int> { 1, 3, 2 }
		},
		{
			10,
			new List<int> { 11, 12 }
		},
		{
			11,
			new List<int> { 10, 12 }
		},
		{
			12,
			new List<int> { 10, 11 }
		},
		{
			13,
			new List<int> { 13 }
		}
	};

	private static IReadOnlyDictionary<int, List<int>> WeatherTemp = new Dictionary<int, List<int>>
	{
		{
			0,
			new List<int> { 24, 30 }
		},
		{
			1,
			new List<int> { 23, 29 }
		},
		{
			2,
			new List<int> { 22, 27 }
		},
		{
			3,
			new List<int> { 22, 27 }
		},
		{
			4,
			new List<int> { 21, 26 }
		},
		{
			5,
			new List<int> { 20, 25 }
		},
		{
			6,
			new List<int> { 19, 24 }
		},
		{
			7,
			new List<int> { 18, 23 }
		},
		{
			8,
			new List<int> { 20, 22 }
		},
		{
			10,
			new List<int> { 13, 18 }
		},
		{
			11,
			new List<int> { 12, 17 }
		},
		{
			12,
			new List<int> { 11, 16 }
		},
		{
			13,
			new List<int> { 10, 15 }
		}
	};

	private static List<WeatherData> WeatherRandom = new List<WeatherData>();

	public static string WeatherJson = "";

	private static int MaxRandom = 8;

	private static int MaxTimeSeconds = 1800;

	public static int NextTime;

	private static IReadOnlyDictionary<int, int> WeatherRandomPercent = new Dictionary<int, int>
	{
		{ 0, 1500 },
		{ 1, 1500 },
		{ 2, 1500 },
		{ 3, 250 },
		{ 4, 250 },
		{ 5, 1500 },
		{ 6, 150 },
		{ 7, 150 },
		{ 8, 1500 },
		{ 10, 1500 },
		{ 11, 1500 },
		{ 12, 1500 },
		{ 13, 1500 }
	};

	private static int CustomWeather = -1;

	private static void UpdateNextTime()
	{
		DateTime dateTime = DateTime.Now.AddSeconds(MaxTimeSeconds);
		int minute = dateTime.Minute;
		minute = ((minute >= 30) ? 30 : 0);
		NextTime = (int)new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, minute, 0).Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
	}

	public static void Init(int defaultWeather, int hour, int minute)
	{
		minute = ((minute >= 30) ? 30 : 0);
		if (!WeatherList.ContainsKey(defaultWeather))
		{
			defaultWeather = 13;
		}
		List<WeatherData> list = new List<WeatherData>();
		for (int i = 0; i < MaxRandom; i++)
		{
			defaultWeather = GetRandomWeatherId(WeatherList[defaultWeather]);
			List<int> list2 = WeatherTemp[defaultWeather];
			list.Add(new WeatherData
			{
				WeatherId = defaultWeather,
				Hour = hour,
				Minute = minute,
				Temp = ThreadSafeRandom.Next(list2[0], list2[1])
			});
			minute += 30;
			if (minute > 30)
			{
				if (++hour > 23)
				{
					hour = 0;
				}
				minute = 0;
			}
		}
		WeatherData weatherData = list[0];
		if (weatherData.WeatherId == 13)
		{
			NAPI.World.SetWeather((GTANetworkAPI.Weather)weatherData.WeatherId);
		}
		WeatherRandom = list;
		UpdateNextTime();
		Get();
	}

	private static void Get()
	{
		List<List<object>> list = new List<List<object>>();
		foreach (WeatherData item in WeatherRandom)
		{
			List<object> list2 = new List<object>();
			list2.Add(item.WeatherId);
			list2.Add(item.Hour);
			list2.Add(item.Minute);
			list2.Add(item.Temp);
			list.Add(list2);
		}
		WeatherJson = JsonConvert.SerializeObject(list);
	}

	private static int GetRandomWeatherId(List<int> weatherList)
	{
		int num = 0;
		foreach (int weather in weatherList)
		{
			num += WeatherRandomPercent[weather];
		}
		int num2 = ThreadSafeRandom.Next(0, num);
		num = 0;
		foreach (int weather2 in weatherList)
		{
			num += WeatherRandomPercent[weather2];
			if (num >= num2)
			{
				return weather2;
			}
		}
		return 1;
	}

	public static void Set()
	{
		DateTime nowMsk = ServerTime.NowMsk;
		int hour = nowMsk.Hour;
		int minute = nowMsk.Minute;
		WeatherData weatherData = WeatherRandom[1];
		if (weatherData == null || weatherData.Hour != hour || weatherData.Minute != minute)
		{
			return;
		}
		if (!new int[4] { 10, 11, 12, 13 }.Contains(WeatherRandom[1].WeatherId) && new int[4] { 10, 11, 12, 13 }.Contains(weatherData.WeatherId))
		{
			NAPI.World.SetWeather(GTANetworkAPI.Weather.CLEAR);
		}
		WeatherRandom.Remove(WeatherRandom[0]);
		UpdateNextTime();
		ClientEvents.SetWeatherForAll(WeatherRandom[0].WeatherId, WeatherRandom[1].WeatherId, NextTime);
		if (new int[4] { 10, 11, 12, 13 }.Contains(WeatherRandom[0].WeatherId))
		{
			NAPI.World.SetWeather(GTANetworkAPI.Weather.XMAS);
		}
		WeatherData weatherData2 = WeatherRandom.LastOrDefault();
		if (weatherData2 == null)
		{
			return;
		}
		hour = weatherData2.Hour;
		minute = weatherData2.Minute + 30;
		if (minute > 30)
		{
			if (++hour > 23)
			{
				hour = 0;
			}
			minute = 0;
		}
		int randomWeatherId = GetRandomWeatherId(WeatherList[weatherData2.WeatherId]);
		List<int> list = WeatherTemp[weatherData2.WeatherId];
		int num = ThreadSafeRandom.Next(list[0], list[1]);
		ClientEvents.client_phone_addWeatherForAll(randomWeatherId, hour, minute, num);
		WeatherRandom.Add(new WeatherData
		{
			WeatherId = randomWeatherId,
			Hour = hour,
			Minute = minute,
			Temp = num
		});
		Get();
	}

	public static bool Update(int weatherId)
	{
		if (weatherId == -1 && CustomWeather == -1)
		{
			return false;
		}
		WeatherData weatherData = WeatherRandom[0];
		if (weatherId == -1 && CustomWeather != -1)
		{
			if (new int[4] { 10, 11, 12, 13 }.Contains(CustomWeather) && !new int[4] { 10, 11, 12, 13 }.Contains(weatherData.WeatherId))
			{
				NAPI.World.SetWeather(GTANetworkAPI.Weather.CLEAR);
			}
			CustomWeather = -1;
			ClientEvents.SetWeatherCMDForAll(-1);
			return true;
		}
		if (weatherId < 0 || weatherId > 14)
		{
			return false;
		}
		if (new int[4] { 10, 11, 12, 13 }.Contains(CustomWeather) && !new int[4] { 10, 11, 12, 13 }.Contains(weatherId))
		{
			NAPI.World.SetWeather(GTANetworkAPI.Weather.XMAS);
		}
		if (new int[4] { 10, 11, 12, 13 }.Contains(weatherId) && !new int[4] { 10, 11, 12, 13 }.Contains(weatherData.WeatherId))
		{
			NAPI.World.SetWeather(GTANetworkAPI.Weather.XMAS);
		}
		if (new int[4] { 10, 11, 12, 13 }.Contains(CustomWeather) && !new int[4] { 10, 11, 12, 13 }.Contains(weatherId))
		{
			NAPI.World.SetWeather(GTANetworkAPI.Weather.CLEAR);
		}
		ClientEvents.SetWeatherCMDForAll(weatherId);
		CustomWeather = weatherId;
		return true;
	}

	public static void Init(ExtPlayer player)
	{
		ClientEvents.DateTime(player, ServerTime.FormatRoundTripMsk(Main.ServerDateTime));
		if (Admin.TimeChanged)
		{
			ClientEvents.setTimeCmd(player, Admin.SetTime[0], Admin.SetTime[1], Admin.SetTime[2]);
		}
		if (CustomWeather != -1)
		{
			ClientEvents.SetWeatherCMD(player, CustomWeather);
		}
		ClientEvents.SetWeather(player, WeatherRandom[0].WeatherId, WeatherRandom[1].WeatherId, NextTime);
	}
}
