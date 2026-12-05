using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Jobs;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Premium;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Analytics;
using Redage.SDK;

namespace NeptuneEvo.GUI;

internal class GameUI : Script
{
	public class Category
	{
		public string? category { get; set; }

		public string? function { get; set; }

		public string? url { get; set; }

		public List<Item>? list { get; set; }
	}

	public class Item
	{
		public int id { get; set; }

		public string? model { get; set; }

		public string? name { get; set; }

		public string? img { get; set; }

		public int price { get; set; }

		public string? line { get; set; }
	}

	public class HouseInfo
	{
		public bool have { get; set; }

		public int ID { get; set; }

		public HouseInfo(bool h, int id)
		{
			have = h;
			ID = id;
		}
	}

	public class ApartamentInfo
	{
		public bool have { get; set; }

		public string? name { get; set; }

		public ApartamentInfo(bool h, string n)
		{
			have = h;
			name = n;
		}
	}

	public class BusinessInfo
	{
		public bool have { get; set; }

		public int id { get; set; }

		public string? name { get; set; }

		public BusinessInfo(bool h, int i, string n)
		{
			have = h;
			id = i;
			name = n;
		}
	}

	public class TransportInfo
	{
		public string? Name { get; set; }

		public string? Number { get; set; }

		public float Mile { get; set; }

		public TransportInfo(string name, string plate, float mile)
		{
			Name = name;
			Number = plate;
			Mile = mile;
		}
	}

	private static nLog Log = new nLog("GameUI");

	private static readonly HttpClient httpClient = TraceHttp.CreateClient(TimeSpan.FromSeconds(10.0));

	private static DateTime lastShopUpdate = DateTime.MinValue;

	private static List<Category>? cachedShopData;

	private static readonly SemaphoreSlim shopDataLock = new SemaphoreSlim(1, 1);

	private const int cacheDurationMinutes = 5;

	private static readonly ConcurrentDictionary<int, DateTime> _lastBuyDonateItemTime = new ConcurrentDictionary<int, DateTime>();

	private static readonly Dictionary<string, int> SpecialTransportPrices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		{ "solaris", 8000 },
		{ "rio2", 8000 },
		{ "s2000", 8000 },
		{ "kuruma", 8000 },
		{ "victoria", 8000 },
		{ "wrangler", 10000 },
		{ "gnx", 10500 },
		{ "astra", 11000 },
		{ "eclipse", 12000 },
		{ "a4", 14000 },
		{ "durango", 15000 },
		{ "carrera", 15000 },
		{ "cclass2", 22000 },
		{ "k5", 22000 },
		{ "q60s", 24000 },
		{ "firebird", 25000 },
		{ "eclass5", 30000 },
		{ "modelt", 30000 },
		{ "xclass", 34000 },
		{ "db5", 40000 },
		{ "defender", 45000 },
		{ "hummer", 45000 },
		{ "m12b", 50000 },
		{ "ct5", 50000 },
		{ "charger3", 60000 },
		{ "silverado", 60000 },
		{ "xts", 65000 },
		{ "xm", 65000 },
		{ "f1502", 120000 }
	};

	public static void ClearPlayerCaches(int playerId)
	{
		_lastBuyDonateItemTime.TryRemove(playerId, out var _);
	}

	[CustomEvent("server::donate:buySpecialCar")]
	private static void BuySpecialCar(ExtPlayer player, string model)
	{
		if (InboundArgs.server_donate_buySpecialCarArgs.TryParse(new object[1] { model }, out var dto, out var _))
		{
			model = dto.A0;
			BeginSpecialPurchase(player, model);
		}
	}

	[CustomEvent("server::donate:buyRub")]
	private static void BuyItem(ExtPlayer player, int id)
	{
		if (InboundArgs.server_donate_buyRubArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			BeginItemPurchase(player, id);
		}
	}

	private static async Task<List<Category>?> GetShopDataAsync(CancellationToken ct = default(CancellationToken))
	{
		ct.ThrowIfCancellationRequested();
		if (cachedShopData != null && DateTime.Now - lastShopUpdate < TimeSpan.FromMinutes(5.0))
		{
			return cachedShopData;
		}
		await shopDataLock.WaitAsync(ct);
		try
		{
			if (cachedShopData != null && DateTime.Now - lastShopUpdate < TimeSpan.FromMinutes(5.0))
			{
				return cachedShopData;
			}
			try
			{
				string requestUri = "https://api.trace-rp.com/server/donate/PriceList.php";
				using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, requestUri);
				using HttpResponseMessage response = await httpClient.SendAsync(request, ct).ConfigureAwait(continueOnCapturedContext: false);
				response.EnsureSuccessStatusCode();
				string s = await response.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (!JsonText.TryDeserialize<List<Category>>(s, out List<Category> value) || value == null)
				{
					Log.Write("Shop PriceList non-json preview=" + JsonText.Preview(s), nLog.Type.Warn);
					return cachedShopData;
				}
				cachedShopData = value;
				lastShopUpdate = DateTime.Now;
				return value;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (TaskCanceledException ex2)
			{
				Log.Write("Таймаут/отмена при загрузке данных магазина: " + ex2.Message, nLog.Type.Warn);
				return cachedShopData;
			}
			catch (HttpRequestException ex3)
			{
				Log.Write("Ошибка HTTP запроса при загрузке данных магазина: " + ex3.Message, nLog.Type.Warn);
				return cachedShopData;
			}
			catch (Exception ex4)
			{
				Log.Write("Ошибка при загрузке данных магазина: " + ex4.ToString(), nLog.Type.Error);
				return cachedShopData;
			}
		}
		finally
		{
			shopDataLock.Release();
		}
	}

	public static List<object> GetStats(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return new List<object>();
		}
		player.GetAccountData();
		long num = ((characterData.Bank != 0) ? Bank.GetBalance(characterData.Bank) : 0);
		House house = HouseManager.GetHouse(player);
		string text = ((house == null) ? "" : $"Дом #{house.ID}");
		string item = ((house == null) ? "Нет прописки" : text);
		string item2 = ((characterData.WorkID > 0) ? WorkManager.JobStats[characterData.WorkID - 1] : "Безработный");
		string item3 = (Manager.FractionNames.TryGetValue(player.GetFractionId(), out string value) ? (value ?? "Отсутствует") : "Отсутствует");
		string item4 = player.GetFractionRankName() ?? "Отсутствует";
		PremiumTier tier = NeptuneEvo.Premium.Repository.GetTier(player);
		DateTime? premiumUntil = characterData.PremiumUntil;
		string item5 = ((tier != PremiumTier.None) ? NeptuneEvo.Premium.Repository.GetTierName(tier) : "Игрок");
		return new List<object>
		{
			characterData.LVL,
			characterData.EXP,
			Convert.ToInt32(3 + characterData.LVL * 3),
			characterData.CreateDate.ToString("dd.MM.yyyy"),
			characterData.Money,
			num,
			24,
			item,
			item2,
			"Не женат",
			item4,
			item3,
			item5,
			(premiumUntil.HasValue && premiumUntil.Value > DateTime.Now) ? premiumUntil.Value.ToString("dd.MM.yyyy") : string.Empty
		};
	}

	private static void AdmitPurchase(ExtPlayer player, Func<StorefrontPurchases.Buyer, CancellationToken, Task<StorefrontPurchase?>> build)
	{
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (!buyer.IsCurrent())
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		if (!_lastBuyDonateItemTime.TryGetValue(player.Value, out var value) || !(utcNow - value < TimeSpan.FromMilliseconds(750.0)))
		{
			_lastBuyDonateItemTime[player.Value] = utcNow;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					StorefrontPurchase storefrontPurchase = await build(buyer, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (storefrontPurchase == null)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (buyer.IsCurrent())
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный товар или превышен лимит", 3000);
							}
						}, ct, "AdmitPurchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\GUI\\GameUI.Purchases.cs", 30).ConfigureAwait(continueOnCapturedContext: false);
					}
					else
					{
						await StorefrontPurchases.BuyAsync(buyer, storefrontPurchase, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception ex)
				{
					Log.Write($"Store purchase pending/failed uuid={buyer.Character.UUID}: {ex.GetType().Name}", nLog.Type.Error);
				}
			}, player.Value, default, 60000, TaskQueueWorkPolicy.ExecuteAll, "AdmitPurchase", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\GUI\\GameUI.Purchases.cs", 25) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static Task<bool> CanBuyCar(StorefrontPurchases.Buyer buyer, CancellationToken ct)
	{
		return Trigger.RunOnMainThreadAsync(() => buyer.IsCurrent() && VehicleManager.GetVehiclesCarCountToPlayer(buyer.Character.UUID) < GarageManager.GetMaxOwnedVehicles(buyer.Player), ct, "CanBuyCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\GUI\\GameUI.Purchases.cs", 41);
	}

	private static void BeginSpecialPurchase(ExtPlayer player, string model)
	{
		AdmitPurchase(player, async (StorefrontPurchases.Buyer buyer, CancellationToken ct) =>
		{
			int price = default;
			bool flag = string.IsNullOrWhiteSpace(model) || !SpecialTransportPrices.TryGetValue(model.Trim().ToLowerInvariant(), out price) || price <= 0;
			if (!flag)
			{
				flag = !(await CanBuyCar(buyer, ct).ConfigureAwait(continueOnCapturedContext: false));
			}
			return flag ? null : new StorefrontPurchase
			{
				Price = price,
				UseTraceCoins = true,
				Name = model,
				Items = 
				{
					new StorefrontItem
					{
						Id = 220,
						Data = model.Trim().ToLowerInvariant()
					}
				}
			};
		});
	}

	private static void BeginItemPurchase(ExtPlayer player, int id)
	{
		AdmitPurchase(player, async (StorefrontPurchases.Buyer buyer, CancellationToken ct) =>
		{
			Category category = (await GetShopDataAsync(ct).ConfigureAwait(continueOnCapturedContext: false))?.FirstOrDefault((Category c) => c.list?.Any((Item i) => i.id == id) ?? false);
			Item item = category?.list?.FirstOrDefault((Item i) => i.id == id);
			if (item == null || item.price <= 0)
			{
				return (StorefrontPurchase?)null;
			}
			StorefrontPurchase p = new StorefrontPurchase
			{
				Price = item.price,
				Name = (item.name ?? "")
			};
			switch (category.category)
			{
			case "Деньги":
			{
				if (!long.TryParse(item.model, out var result3) || !EconomyInputValidation.IsPositiveAmount(result3, 100000000000L))
				{
					return (StorefrontPurchase?)null;
				}
				p.Cash = result3;
				break;
			}
			case "Trace Coins":
			{
				if (!int.TryParse(item.model, out var result2) || result2 <= 0)
				{
					return (StorefrontPurchase?)null;
				}
				p.TraceCoins = result2;
				break;
			}
			case "Галочки":
			{
				if (!int.TryParse(item.model, out var result4) || result4 < 1 || result4 > 1000)
				{
					return (StorefrontPurchase?)null;
				}
				p.Levels = result4;
				break;
			}
			case "Автомобили":
			{
				bool flag = string.IsNullOrWhiteSpace(item.model);
				if (!flag)
				{
					flag = !(await CanBuyCar(buyer, ct).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					return (StorefrontPurchase?)null;
				}
				p.Items.Add(new StorefrontItem
				{
					Id = 220,
					Data = item.model
				});
				break;
			}
			case "Предметы":
			case "Оружие":
			{
				if (!short.TryParse(item.model, out var result) || !NeptuneEvo.Chars.Repository.ItemsInfo.ContainsKey((ItemId)result))
				{
					return (StorefrontPurchase?)null;
				}
				StorefrontItem storefrontItem = new StorefrontItem
				{
					Id = result,
					Count = ((result != 394 || !(category.category == "Предметы")) ? 1 : 10)
				};
				if (BodyArmorCatalog.IsBodyArmor((ItemId)result))
				{
					int item2 = BodyArmorCatalog.ResolveWarehouseArmor((ItemId)result, 100).MaxHp;
					storefrontItem.Data = BodyArmorSerial.DonatePack(Math.Min(100, item2), item2);
				}
				p.Items.Add(storefrontItem);
				break;
			}
			default:
				return (StorefrontPurchase?)null;
			}
			return p;
		});
	}
}
