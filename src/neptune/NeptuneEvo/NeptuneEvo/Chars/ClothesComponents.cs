using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars;

internal class ClothesComponents : Script
{
	public enum BarberComponent
	{
		Hair,
		Beard,
		Body,
		Eyebrows,
		Eyes,
		Lips,
		Makeup,
		Palette
	}

	public enum TattooComponent
	{
		Head,
		Torso,
		LeftArm,
		RightArm,
		LeftLeg,
		RightLeg
	}

	private static readonly ConcurrentDictionary<(int observerId, int targetId), (string hash, DateTime lastSent)> _propIndexCache = new ConcurrentDictionary<(int, int), (string, DateTime)>();

	private static readonly TimeSpan _cacheExpiration = TimeSpan.FromMilliseconds(500.0);

	private static readonly nLog Log = new nLog("Chars.ClothesComponents");

	public static ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> ClothesComponentData = new ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>>();

	public static ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>>? ClothesComponentPriceData;

	public static ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>>? ClothesComponentDonateData;

	public static ConcurrentDictionary<int, ClothesData> ClothesBugsData = new ConcurrentDictionary<int, ClothesData>();

	public static ConcurrentDictionary<int, ClothesData> ClothesFemaleBugsData = new ConcurrentDictionary<int, ClothesData>();

	public static ConcurrentDictionary<int, ClothesData> ClothesMaleBugsData = new ConcurrentDictionary<int, ClothesData>();

	private static bool _exportCatalogJson = true;

	private static int _catalogsBootDone;

	public static int CatalogGeneration;

	public static IReadOnlyDictionary<bool, Dictionary<ClothesComponent, int>> MaxClothesComponent = new Dictionary<bool, Dictionary<ClothesComponent, int>>
	{
		{
			true,
			new Dictionary<ClothesComponent, int>
			{
				{
					ClothesComponent.Hat,
					221
				},
				{
					ClothesComponent.Torsos,
					214
				},
				{
					ClothesComponent.Legs,
					202
				},
				{
					ClothesComponent.Shoes,
					151
				},
				{
					ClothesComponent.Accessories,
					192
				},
				{
					ClothesComponent.BodyArmors,
					62
				},
				{
					ClothesComponent.Tops,
					544
				},
				{
					ClothesComponent.Undershirts,
					213
				},
				{
					ClothesComponent.Masks,
					244
				},
				{
					ClothesComponent.Ears,
					42
				},
				{
					ClothesComponent.Watches,
					49
				},
				{
					ClothesComponent.Glasses,
					59
				},
				{
					ClothesComponent.Bugs,
					111
				},
				{
					ClothesComponent.Bracelets,
					16
				},
				{
					ClothesComponent.Decals,
					207
				}
			}
		},
		{
			false,
			new Dictionary<ClothesComponent, int>
			{
				{
					ClothesComponent.Hat,
					220
				},
				{
					ClothesComponent.Torsos,
					248
				},
				{
					ClothesComponent.Legs,
					217
				},
				{
					ClothesComponent.Shoes,
					159
				},
				{
					ClothesComponent.Accessories,
					162
				},
				{
					ClothesComponent.BodyArmors,
					62
				},
				{
					ClothesComponent.Tops,
					588
				},
				{
					ClothesComponent.Undershirts,
					259
				},
				{
					ClothesComponent.Masks,
					245
				},
				{
					ClothesComponent.Ears,
					23
				},
				{
					ClothesComponent.Watches,
					38
				},
				{
					ClothesComponent.Glasses,
					61
				},
				{
					ClothesComponent.Bugs,
					111
				},
				{
					ClothesComponent.Bracelets,
					23
				},
				{
					ClothesComponent.Decals,
					223
				}
			}
		}
	};

	private static readonly int[] SyncedPropSlots = new int[5] { 0, 1, 2, 6, 7 };

	private const int MaxComponentSlot = 11;

	private const int MaxPropSlot = 7;

	private static readonly ConcurrentDictionary<string, byte> _loggedInvalidClothes = new ConcurrentDictionary<string, byte>();

	private static readonly Dictionary<int, ClothesComponent> ComponentSlotToClothes = new Dictionary<int, ClothesComponent>
	{
		{
			1,
			ClothesComponent.Masks
		},
		{
			3,
			ClothesComponent.Torsos
		},
		{
			4,
			ClothesComponent.Legs
		},
		{
			5,
			ClothesComponent.Bugs
		},
		{
			6,
			ClothesComponent.Shoes
		},
		{
			7,
			ClothesComponent.Accessories
		},
		{
			8,
			ClothesComponent.Undershort
		},
		{
			9,
			ClothesComponent.BodyArmors
		},
		{
			10,
			ClothesComponent.Decals
		},
		{
			11,
			ClothesComponent.Tops
		}
	};

	private static readonly Dictionary<int, ClothesComponent> PropSlotToClothes = new Dictionary<int, ClothesComponent>
	{
		{
			0,
			ClothesComponent.Hat
		},
		{
			1,
			ClothesComponent.Glasses
		},
		{
			2,
			ClothesComponent.Ears
		},
		{
			6,
			ClothesComponent.Watches
		},
		{
			7,
			ClothesComponent.Bracelets
		}
	};

	public static IReadOnlyDictionary<bool, Dictionary<BarberComponent, int>> MaxBarberComponent = new Dictionary<bool, Dictionary<BarberComponent, int>>
	{
		{
			true,
			new Dictionary<BarberComponent, int>
			{
				{
					BarberComponent.Hair,
					83
				},
				{
					BarberComponent.Beard,
					29
				},
				{
					BarberComponent.Body,
					33
				},
				{
					BarberComponent.Eyebrows,
					34
				},
				{
					BarberComponent.Eyes,
					300
				},
				{
					BarberComponent.Lips,
					10
				},
				{
					BarberComponent.Makeup,
					95
				},
				{
					BarberComponent.Palette,
					177
				}
			}
		},
		{
			false,
			new Dictionary<BarberComponent, int>
			{
				{
					BarberComponent.Hair,
					87
				},
				{
					BarberComponent.Beard,
					29
				},
				{
					BarberComponent.Body,
					33
				},
				{
					BarberComponent.Eyebrows,
					34
				},
				{
					BarberComponent.Eyes,
					300
				},
				{
					BarberComponent.Lips,
					10
				},
				{
					BarberComponent.Makeup,
					95
				},
				{
					BarberComponent.Palette,
					177
				}
			}
		}
	};

	public static ConcurrentDictionary<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>> BarberComponentData = new ConcurrentDictionary<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>>();

	public static ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>>? BarberComponentPriceData;

	public static ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>>? BarberComponentDonateData;

	public static ConcurrentDictionary<TattooComponent, ConcurrentDictionary<int, TattooData>> TattooComponentData = new ConcurrentDictionary<TattooComponent, ConcurrentDictionary<int, TattooData>>();

	public static ConcurrentDictionary<string, List<List<object>>> TattooComponentPriceData = new ConcurrentDictionary<string, List<List<object>>>();

	private static HashSet<string> _tattooCatalogKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static HashSet<string> _tattooCatalogHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static ClothesShopCurrency? ParseCurrencyType(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		return raw.Trim() switch
		{
			"Money" => (ClothesShopCurrency?)ClothesShopCurrency.Money, 
			"TraceCoin" => ClothesShopCurrency.TraceCoin, 
			"Ruble" => ClothesShopCurrency.Ruble, 
			"Exclusive" => ClothesShopCurrency.Exclusive, 
			_ => null, 
		};
	}

	public static string? ParseName(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		return Regex.Replace(raw.Trim(), "\\bMCL\\b", "TCL", RegexOptions.IgnoreCase);
	}

	public static string CurrencyTypeName(ClothesShopCurrency currency)
	{
		return currency switch
		{
			ClothesShopCurrency.TraceCoin => "TraceCoin", 
			ClothesShopCurrency.Ruble => "Ruble", 
			ClothesShopCurrency.Exclusive => "Exclusive", 
			_ => "Money", 
		};
	}

	public static bool IsClothesShopVisible(ClothesData data)
	{
		if (data == null || !data.CurrencyType.HasValue)
		{
			return false;
		}
		if (data.CurrencyType.Value == ClothesShopCurrency.Exclusive)
		{
			return true;
		}
		return data.Price > 0;
	}

	public static bool IsClothesPurchasable(ClothesData data)
	{
		if (IsClothesShopVisible(data) && data.CurrencyType.HasValue && data.CurrencyType.Value != ClothesShopCurrency.Exclusive)
		{
			return data.Price > 0;
		}
		return false;
	}

	[Command("refresh")]
	public void CMD_Refreshclothes(ExtPlayer player, string name)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "refresh"))
			{
				return;
			}
			string text = name;
			if (text == null)
			{
				return;
			}
			switch (text.Length)
			{
			default:
				return;
			case 7:
				switch (text[0])
				{
				case 'c':
				{
					if (!(text == "clothes"))
					{
						break;
					}
					if (Main.ServerNumber != 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Команда доступна только на тестовом сервере.", 3000);
						break;
					}
					ExtPlayer author = player;
					Trigger.SetTask(() =>
					{
						try
						{
							LoadCatalogs(exportJson: true);
							int generation = CatalogGeneration;
							Trigger.SetMainTask(() =>
							{
								try
								{
									foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
									{
										try
										{
											CharacterData characterData = player2.GetCharacterData();
											if (characterData != null && characterData.IsSpawned)
											{
												Repository.LoadAccessories(player2, characterData.Gender, isUpdateClothes: false);
												UpdateClothes(player2, force: true);
											}
											if (player2.IsCharacterData())
											{
												ClientEvents.client_clothes_catalogChanged(player2, generation);
											}
										}
										catch (Exception arg2)
										{
											Log.Write($"refresh clothes player Exception: {arg2}");
										}
									}
									Notify.Send(author, NotifyType.Success, NotifyPosition.BottomCenter, "Каталоги одежды, барбера и тату обновлены.", 3000);
								}
								catch (Exception arg3)
								{
									Log.Write($"refresh clothes apply Exception: {arg3}");
								}
							}, "CMD_Refreshclothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\ClothesComponents.cs", 259);
						}
						catch (Exception arg)
						{
							Log.Write($"refresh clothes Exception: {arg}");
						}
					}, "CMD_Refreshclothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\ClothesComponents.cs", 253);
					break;
				}
				case 'v':
					if (text == "vehinfo")
					{
						BusinessManager.InitVehInfo();
						NeptuneEvo.ShopSupply.Repository.EnsureCurrentPeriod();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Успешно!", 3000);
					}
					break;
				}
				return;
			case 4:
				switch (text[0])
				{
				case 'p':
					if (!(text == "prod"))
					{
						break;
					}
					BusinessManager.InitBusProducts();
					foreach (int key in BusinessManager.BizList.Keys)
					{
						BusinessManager.UpdateBusProd(BusinessManager.BizList[key]);
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Refreshprod), 3000);
					break;
				case 'o':
					if (text == "ores")
					{
						Miner.UpdateOres();
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Refreshore), 3000);
					}
					break;
				}
				return;
			case 8:
			{
				char c = text[0];
				if (c != 'r')
				{
					if (c != 's' || !(text == "settings"))
					{
						return;
					}
					goto IL_0257;
				}
				if (!(text == "roulette"))
				{
					return;
				}
				break;
			}
			case 2:
				if (!(text == "st"))
				{
					return;
				}
				goto IL_0257;
			case 3:
				if (text == "tcl")
				{
					Main.LoadTclSettings();
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "TCL_Settings.json перезагружен.", 3000);
				}
				return;
			case 5:
				if (!(text == "armor"))
				{
					return;
				}
				break;
			case 6:
				return;
				IL_0257:
				Main.LoadServerSettings();
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы обновили настройки", 3000);
				return;
			}
			int refreshGeneration = player.SessionData?.SessionGeneration ?? 0;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				bool refreshed = await Repository.InitRoulette().ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ct.IsCancellationRequested && Trigger.IsPlayerGenerationAlive(live.Value, refreshGeneration))
					{
						if (!refreshed)
						{
							Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось обновить каталог. Сохранена предыдущая версия.", 3000);
						}
						else
						{
							string msg = ((name == "armor") ? $"Скины брони обновлены (male {ArmorSkinCatalog.GetAllRows(genderMale: true).Count}, female {ArmorSkinCatalog.GetAllRows(genderMale: false).Count})." : "Вы обновили рулетку");
							Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, msg, 3000);
						}
					}
				}, "CMD_Refreshclothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\ClothesComponents.cs", 324).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 30000, TaskQueueWorkPolicy.SingleFlightJoin, "CMD_Refreshclothes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\ClothesComponents.cs", 321) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обновление временно недоступно. Попробуйте ещё раз.", 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_Refreshclothes Exception: " + ex.ToString());
		}
	}

	public static void BootBlocking()
	{
		if (Interlocked.Exchange(ref _catalogsBootDone, 1) != 0)
		{
			return;
		}
		try
		{
			new ClothesComponents().LoadCatalogs(exportJson: false);
			if (!HasClothesCatalog())
			{
				throw new InvalidOperationException("Clothes catalog empty after LoadCatalogs");
			}
		}
		catch (Exception arg)
		{
			Interlocked.Exchange(ref _catalogsBootDone, 0);
			Log.Write($"BootBlocking Exception: {arg}");
			throw;
		}
	}

	public static bool TryGetClothesMap(bool gender, ClothesComponent component, out ConcurrentDictionary<int, ClothesData> map)
	{
		map = null;
		if (ClothesComponentData.TryGetValue(gender, out ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value) && value != null && value.TryGetValue(component, out map))
		{
			return map != null;
		}
		return false;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Chars.ClothesComponents.OnResourceStart", () =>
		{
			OnResourceStart();
		});
	}

	private void LoadCatalogs(bool exportJson)
	{
		_exportCatalogJson = exportJson;
		try
		{
			LoadBarber();
			MemoryProbe.Checkpoint("ClothesComponents.LoadBarber.done");
			LoadTattoo();
			MemoryProbe.Checkpoint("ClothesComponents.LoadTattoo.done");
			using (ConfigBD configBD = ServerDb.OpenConfig())
			{
				try
				{
					ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> concurrentDictionary = new ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>>();
					concurrentDictionary.TryAdd(key: true, new ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>());
					concurrentDictionary.TryAdd(key: false, new ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>());
					ConcurrentDictionary<int, ClothesData> concurrentDictionary2 = new ConcurrentDictionary<int, ClothesData>();
					foreach (ClothesMaleBugs item in configBD.ClothesMaleBugs.ToList())
					{
						ClothesData clothesData = new ClothesData();
						clothesData.Variation = GetRealVariation(item.Variation, item.Cvariation, gender: false, ClothesComponent.Bugs);
						(List<int>, string) tuple = LoadTextures(item.Textures);
						clothesData.Textures = tuple.Item1;
						clothesData.TName = tuple.Item2;
						clothesData.Price = item.Price;
						clothesData.IsLeopold = item.IsLeopold;
						clothesData.CurrencyType = ParseCurrencyType(item.CurrencyType);
						clothesData.Name = ParseName(item.Name);
						clothesData.MaxSlots = item.MaxSlots;
						concurrentDictionary2.TryAdd(item.Id, clothesData);
					}
					OnSaveJsonClothes("Male_Bugs", concurrentDictionary2);
					ClothesMaleBugsData = concurrentDictionary2;
					Log.Write("Load Male_Bugs");
					ConcurrentDictionary<int, ClothesData> concurrentDictionary3 = new ConcurrentDictionary<int, ClothesData>();
					foreach (ClothesFemaleBugs item2 in configBD.ClothesFemaleBugs.ToList())
					{
						ClothesData clothesData2 = new ClothesData();
						clothesData2.Variation = GetRealVariation(item2.Variation, item2.Cvariation, gender: false, ClothesComponent.Bugs);
						(List<int>, string) tuple = LoadTextures(item2.Textures);
						clothesData2.Textures = tuple.Item1;
						clothesData2.TName = tuple.Item2;
						clothesData2.Price = item2.Price;
						clothesData2.IsLeopold = item2.IsLeopold;
						clothesData2.CurrencyType = ParseCurrencyType(item2.CurrencyType);
						clothesData2.Name = ParseName(item2.Name);
						clothesData2.MaxSlots = item2.MaxSlots;
						concurrentDictionary3.TryAdd(item2.Id, clothesData2);
					}
					OnSaveJsonClothes("Female_Bugs", concurrentDictionary3);
					ClothesFemaleBugsData = concurrentDictionary3;
					Log.Write("Load Female_Bugs");
					concurrentDictionary[false].TryAdd(ClothesComponent.Masks, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleMasks item3 in configBD.ClothesFemaleMasks.ToList())
					{
						ClothesData clothesData3 = new ClothesData();
						clothesData3.Variation = GetRealVariation(item3.Variation, item3.Cvariation, gender: false, ClothesComponent.Masks);
						(List<int>, string) tuple = LoadTextures(item3.Textures);
						clothesData3.Textures = tuple.Item1;
						clothesData3.TName = tuple.Item2;
						clothesData3.IsHair = item3.IsHair;
						clothesData3.IsHat = item3.IsHat;
						clothesData3.IsGlasses = item3.IsGlasses;
						clothesData3.Price = item3.Price;
						clothesData3.IsLeopold = item3.IsLeopold;
						clothesData3.CurrencyType = ParseCurrencyType(item3.CurrencyType);
						clothesData3.Name = ParseName(item3.Name);
						clothesData3.Gender = item3.Gender;
						concurrentDictionary[false][ClothesComponent.Masks].TryAdd(item3.Id, clothesData3);
					}
					OnSaveJsonClothes("Female_Masks", concurrentDictionary[false][ClothesComponent.Masks], IsHair: true, IsHat: true, IsGlasses: true);
					concurrentDictionary[true].TryAdd(ClothesComponent.Masks, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleMasks item4 in configBD.ClothesMaleMasks.ToList())
					{
						ClothesData clothesData4 = new ClothesData();
						clothesData4.Variation = GetRealVariation(item4.Variation, item4.Cvariation, gender: true, ClothesComponent.Masks);
						(List<int>, string) tuple = LoadTextures(item4.Textures);
						clothesData4.Textures = tuple.Item1;
						clothesData4.TName = tuple.Item2;
						clothesData4.IsHair = item4.IsHair;
						clothesData4.IsHat = item4.IsHat;
						clothesData4.IsGlasses = item4.IsGlasses;
						clothesData4.Price = item4.Price;
						clothesData4.IsLeopold = item4.IsLeopold;
						clothesData4.CurrencyType = ParseCurrencyType(item4.CurrencyType);
						clothesData4.Name = ParseName(item4.Name);
						clothesData4.Gender = item4.Gender;
						concurrentDictionary[true][ClothesComponent.Masks].TryAdd(item4.Id, clothesData4);
					}
					OnSaveJsonClothes("Male_Masks", concurrentDictionary[true][ClothesComponent.Masks], IsHair: true, IsHat: true, IsGlasses: true);
					Log.Write("Load Masks");
					concurrentDictionary[false].TryAdd(ClothesComponent.Hat, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleHats item5 in configBD.ClothesFemaleHats.ToList())
					{
						ClothesData clothesData5 = new ClothesData();
						clothesData5.Variation = GetRealVariation(item5.Variation, item5.Cvariation, gender: false, ClothesComponent.Hat);
						(List<int>, string) tuple = LoadTextures(item5.Textures);
						clothesData5.Textures = tuple.Item1;
						clothesData5.TName = tuple.Item2;
						clothesData5.Price = item5.Price;
						clothesData5.IsLeopold = item5.IsLeopold;
						clothesData5.CurrencyType = ParseCurrencyType(item5.CurrencyType);
						clothesData5.Name = ParseName(item5.Name);
						clothesData5.IsHair = item5.CleanHair;
						concurrentDictionary[false][ClothesComponent.Hat].TryAdd(item5.Id, clothesData5);
					}
					OnSaveJsonClothes("Female_Hats", concurrentDictionary[false][ClothesComponent.Hat], IsHair: true);
					concurrentDictionary[true].TryAdd(ClothesComponent.Hat, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleHats item6 in configBD.ClothesMaleHats.ToList())
					{
						ClothesData clothesData6 = new ClothesData();
						clothesData6.Variation = GetRealVariation(item6.Variation, item6.Cvariation, gender: true, ClothesComponent.Hat);
						(List<int>, string) tuple = LoadTextures(item6.Textures);
						clothesData6.Textures = tuple.Item1;
						clothesData6.TName = tuple.Item2;
						clothesData6.Price = item6.Price;
						clothesData6.IsLeopold = item6.IsLeopold;
						clothesData6.CurrencyType = ParseCurrencyType(item6.CurrencyType);
						clothesData6.Name = ParseName(item6.Name);
						clothesData6.IsHair = item6.CleanHair;
						concurrentDictionary[true][ClothesComponent.Hat].TryAdd(item6.Id, clothesData6);
					}
					OnSaveJsonClothes("Male_Hats", concurrentDictionary[true][ClothesComponent.Hat], IsHair: true);
					Log.Write("Load Hats");
					concurrentDictionary[false].TryAdd(ClothesComponent.Accessories, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleAccessories item7 in configBD.ClothesFemaleAccessories.ToList())
					{
						ClothesData clothesData7 = new ClothesData();
						clothesData7.Variation = GetRealVariation(item7.Variation, item7.Cvariation, gender: false, ClothesComponent.Accessories);
						(List<int>, string) tuple = LoadTextures(item7.Textures);
						clothesData7.Textures = tuple.Item1;
						clothesData7.TName = tuple.Item2;
						clothesData7.Price = item7.Price;
						clothesData7.IsLeopold = item7.IsLeopold;
						clothesData7.CurrencyType = ParseCurrencyType(item7.CurrencyType);
						clothesData7.Name = ParseName(item7.Name);
						concurrentDictionary[false][ClothesComponent.Accessories].TryAdd(item7.Id, clothesData7);
					}
					OnSaveJsonClothes("Female_Accessories", concurrentDictionary[false][ClothesComponent.Accessories]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Accessories, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleAccessories item8 in configBD.ClothesMaleAccessories.ToList())
					{
						ClothesData clothesData8 = new ClothesData();
						clothesData8.Variation = GetRealVariation(item8.Variation, item8.Cvariation, gender: true, ClothesComponent.Accessories);
						(List<int>, string) tuple = LoadTextures(item8.Textures);
						clothesData8.Textures = tuple.Item1;
						clothesData8.TName = tuple.Item2;
						clothesData8.Price = item8.Price;
						clothesData8.IsLeopold = item8.IsLeopold;
						clothesData8.CurrencyType = ParseCurrencyType(item8.CurrencyType);
						clothesData8.Name = ParseName(item8.Name);
						concurrentDictionary[true][ClothesComponent.Accessories].TryAdd(item8.Id, clothesData8);
					}
					OnSaveJsonClothes("Male_Accessories", concurrentDictionary[true][ClothesComponent.Accessories]);
					Log.Write("Load Accessories");
					concurrentDictionary[false].TryAdd(ClothesComponent.Ears, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleEars item9 in configBD.ClothesFemaleEars.ToList())
					{
						ClothesData clothesData9 = new ClothesData();
						clothesData9.Variation = GetRealVariation(item9.Variation, item9.Cvariation, gender: false, ClothesComponent.Ears);
						(List<int>, string) tuple = LoadTextures(item9.Textures);
						clothesData9.Textures = tuple.Item1;
						clothesData9.TName = tuple.Item2;
						clothesData9.Price = item9.Price;
						clothesData9.IsLeopold = item9.IsLeopold;
						clothesData9.CurrencyType = ParseCurrencyType(item9.CurrencyType);
						clothesData9.Name = ParseName(item9.Name);
						concurrentDictionary[false][ClothesComponent.Ears].TryAdd(item9.Id, clothesData9);
					}
					OnSaveJsonClothes("Female_Ears", concurrentDictionary[false][ClothesComponent.Ears]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Ears, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleEars item10 in configBD.ClothesMaleEars.ToList())
					{
						ClothesData clothesData10 = new ClothesData();
						clothesData10.Variation = GetRealVariation(item10.Variation, item10.Cvariation, gender: true, ClothesComponent.Ears);
						(List<int>, string) tuple = LoadTextures(item10.Textures);
						clothesData10.Textures = tuple.Item1;
						clothesData10.TName = tuple.Item2;
						clothesData10.Price = item10.Price;
						clothesData10.IsLeopold = item10.IsLeopold;
						clothesData10.CurrencyType = ParseCurrencyType(item10.CurrencyType);
						clothesData10.Name = ParseName(item10.Name);
						concurrentDictionary[true][ClothesComponent.Ears].TryAdd(item10.Id, clothesData10);
					}
					OnSaveJsonClothes("Male_Ears", concurrentDictionary[true][ClothesComponent.Ears]);
					Log.Write("Load Ears");
					concurrentDictionary[false].TryAdd(ClothesComponent.Glasses, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleGlasses item11 in configBD.ClothesFemaleGlasses.ToList())
					{
						ClothesData clothesData11 = new ClothesData();
						clothesData11.Variation = GetRealVariation(item11.Variation, item11.Cvariation, gender: false, ClothesComponent.Glasses);
						(List<int>, string) tuple = LoadTextures(item11.Textures);
						clothesData11.Textures = tuple.Item1;
						clothesData11.TName = tuple.Item2;
						clothesData11.Price = item11.Price;
						clothesData11.IsLeopold = item11.IsLeopold;
						clothesData11.CurrencyType = ParseCurrencyType(item11.CurrencyType);
						clothesData11.Name = ParseName(item11.Name);
						concurrentDictionary[false][ClothesComponent.Glasses].TryAdd(item11.Id, clothesData11);
					}
					OnSaveJsonClothes("Female_Glasses", concurrentDictionary[false][ClothesComponent.Glasses]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Glasses, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleGlasses item12 in configBD.ClothesMaleGlasses.ToList())
					{
						ClothesData clothesData12 = new ClothesData();
						clothesData12.Variation = GetRealVariation(item12.Variation, item12.Cvariation, gender: true, ClothesComponent.Glasses);
						(List<int>, string) tuple = LoadTextures(item12.Textures);
						clothesData12.Textures = tuple.Item1;
						clothesData12.TName = tuple.Item2;
						clothesData12.Price = item12.Price;
						clothesData12.IsLeopold = item12.IsLeopold;
						clothesData12.CurrencyType = ParseCurrencyType(item12.CurrencyType);
						clothesData12.Name = ParseName(item12.Name);
						concurrentDictionary[true][ClothesComponent.Glasses].TryAdd(item12.Id, clothesData12);
					}
					OnSaveJsonClothes("Male_Glasses", concurrentDictionary[true][ClothesComponent.Glasses]);
					Log.Write("Load Glasses");
					concurrentDictionary[false].TryAdd(ClothesComponent.Legs, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleLegs item13 in configBD.ClothesFemaleLegs.ToList())
					{
						ClothesData clothesData13 = new ClothesData();
						clothesData13.Variation = GetRealVariation(item13.Variation, item13.Cvariation, gender: false, ClothesComponent.Legs);
						(List<int>, string) tuple = LoadTextures(item13.Textures);
						clothesData13.Textures = tuple.Item1;
						clothesData13.TName = tuple.Item2;
						clothesData13.Price = item13.Price;
						clothesData13.IsLeopold = item13.IsLeopold;
						clothesData13.CurrencyType = ParseCurrencyType(item13.CurrencyType);
						clothesData13.Name = ParseName(item13.Name);
						concurrentDictionary[false][ClothesComponent.Legs].TryAdd(item13.Id, clothesData13);
					}
					OnSaveJsonClothes("Female_Legs", concurrentDictionary[false][ClothesComponent.Legs]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Legs, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleLegs item14 in configBD.ClothesMaleLegs.ToList())
					{
						ClothesData clothesData14 = new ClothesData();
						clothesData14.Variation = GetRealVariation(item14.Variation, item14.Cvariation, gender: true, ClothesComponent.Legs);
						(List<int>, string) tuple = LoadTextures(item14.Textures);
						clothesData14.Textures = tuple.Item1;
						clothesData14.TName = tuple.Item2;
						clothesData14.Price = item14.Price;
						clothesData14.IsLeopold = item14.IsLeopold;
						clothesData14.CurrencyType = ParseCurrencyType(item14.CurrencyType);
						clothesData14.Name = ParseName(item14.Name);
						concurrentDictionary[true][ClothesComponent.Legs].TryAdd(item14.Id, clothesData14);
					}
					OnSaveJsonClothes("Male_Legs", concurrentDictionary[true][ClothesComponent.Legs]);
					Log.Write("Load Legs");
					concurrentDictionary[false].TryAdd(ClothesComponent.Shoes, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleShoes item15 in configBD.ClothesFemaleShoes.ToList())
					{
						ClothesData clothesData15 = new ClothesData();
						clothesData15.Variation = GetRealVariation(item15.Variation, item15.Cvariation, gender: false, ClothesComponent.Shoes);
						(List<int>, string) tuple = LoadTextures(item15.Textures);
						clothesData15.Textures = tuple.Item1;
						clothesData15.TName = tuple.Item2;
						clothesData15.Price = item15.Price;
						clothesData15.IsLeopold = item15.IsLeopold;
						clothesData15.CurrencyType = ParseCurrencyType(item15.CurrencyType);
						clothesData15.Name = ParseName(item15.Name);
						concurrentDictionary[false][ClothesComponent.Shoes].TryAdd(item15.Id, clothesData15);
					}
					OnSaveJsonClothes("Female_Shoes", concurrentDictionary[false][ClothesComponent.Shoes]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Shoes, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleShoes item16 in configBD.ClothesMaleShoes.ToList())
					{
						ClothesData clothesData16 = new ClothesData();
						clothesData16.Variation = GetRealVariation(item16.Variation, item16.Cvariation, gender: true, ClothesComponent.Shoes);
						(List<int>, string) tuple = LoadTextures(item16.Textures);
						clothesData16.Textures = tuple.Item1;
						clothesData16.TName = tuple.Item2;
						clothesData16.Price = item16.Price;
						clothesData16.IsLeopold = item16.IsLeopold;
						clothesData16.CurrencyType = ParseCurrencyType(item16.CurrencyType);
						clothesData16.Name = ParseName(item16.Name);
						concurrentDictionary[true][ClothesComponent.Shoes].TryAdd(item16.Id, clothesData16);
					}
					OnSaveJsonClothes("Male_Shoes", concurrentDictionary[true][ClothesComponent.Shoes]);
					Log.Write("Load Shoes");
					concurrentDictionary[false].TryAdd(ClothesComponent.Tops, new ConcurrentDictionary<int, ClothesData>());
					concurrentDictionary[false].TryAdd(ClothesComponent.Undershort, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleTops item17 in configBD.ClothesFemaleTops.ToList())
					{
						ClothesData clothesData17 = new ClothesData();
						clothesData17.Variation = GetRealVariation(item17.Variation, item17.Cvariation, gender: false, ClothesComponent.Tops);
						clothesData17.Torso = item17.Torso;
						(List<int>, string) tuple = LoadTextures(item17.Textures);
						clothesData17.Textures = tuple.Item1;
						clothesData17.TName = tuple.Item2;
						clothesData17.Similar = item17.Similar;
						clothesData17.Type = item17.Type;
						clothesData17.Undershirt = item17.Undershirt;
						clothesData17.UndershirtButtoned = item17.UndershirtButtoned;
						clothesData17.UndershirtTorso = item17.UndershirtTorso;
						clothesData17.UndershirtButtonedTorso = item17.UndershirtButtonedTorso;
						clothesData17.IsClearLegs = item17.IsClearLegs;
						clothesData17.Price = item17.Price;
						clothesData17.IsLeopold = item17.IsLeopold;
						clothesData17.CurrencyType = ParseCurrencyType(item17.CurrencyType);
						clothesData17.Name = ParseName(item17.Name);
						concurrentDictionary[false][ClothesComponent.Tops].TryAdd(item17.Id, clothesData17);
						if (item17.Type == -1)
						{
							concurrentDictionary[false][ClothesComponent.Undershort].TryAdd(item17.Id, clothesData17);
						}
					}
					OnSaveJsonClothes("Female_Tops", concurrentDictionary[false][ClothesComponent.Tops], IsHair: false, IsHat: false, IsGlasses: false, isTorso: true, 1);
					OnSaveJsonClothes("Female_Undershort", concurrentDictionary[false][ClothesComponent.Tops], IsHair: false, IsHat: false, IsGlasses: false, isTorso: true, 2);
					concurrentDictionary[true].TryAdd(ClothesComponent.Tops, new ConcurrentDictionary<int, ClothesData>());
					concurrentDictionary[true].TryAdd(ClothesComponent.Undershort, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleTops item18 in configBD.ClothesMaleTops.ToList())
					{
						ClothesData clothesData18 = new ClothesData();
						clothesData18.Variation = GetRealVariation(item18.Variation, item18.Cvariation, gender: true, ClothesComponent.Tops);
						clothesData18.Torso = item18.Torso;
						(List<int>, string) tuple = LoadTextures(item18.Textures);
						clothesData18.Textures = tuple.Item1;
						clothesData18.TName = tuple.Item2;
						clothesData18.Similar = item18.Similar;
						clothesData18.Type = item18.Type;
						clothesData18.Undershirt = item18.Undershirt;
						clothesData18.UndershirtButtoned = item18.UndershirtButtoned;
						clothesData18.UndershirtTorso = item18.UndershirtTorso;
						clothesData18.UndershirtButtonedTorso = item18.UndershirtButtonedTorso;
						clothesData18.IsClearLegs = item18.IsClearLegs;
						clothesData18.Price = item18.Price;
						clothesData18.IsLeopold = item18.IsLeopold;
						clothesData18.CurrencyType = ParseCurrencyType(item18.CurrencyType);
						clothesData18.Name = ParseName(item18.Name);
						concurrentDictionary[true][ClothesComponent.Tops].TryAdd(item18.Id, clothesData18);
						if (item18.Type == -1)
						{
							concurrentDictionary[true][ClothesComponent.Undershort].TryAdd(item18.Id, clothesData18);
						}
					}
					OnSaveJsonClothes("Male_Tops", concurrentDictionary[true][ClothesComponent.Tops], IsHair: false, IsHat: false, IsGlasses: false, isTorso: true, 1);
					OnSaveJsonClothes("Male_Undershort", concurrentDictionary[true][ClothesComponent.Tops], IsHair: false, IsHat: false, IsGlasses: false, isTorso: true, 2);
					Log.Write("Load Tops");
					concurrentDictionary[false].TryAdd(ClothesComponent.Watches, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleWatches item19 in configBD.ClothesFemaleWatches.ToList())
					{
						ClothesData clothesData19 = new ClothesData();
						clothesData19.Variation = GetRealVariation(item19.Variation, item19.Cvariation, gender: false, ClothesComponent.Watches);
						(List<int>, string) tuple = LoadTextures(item19.Textures);
						clothesData19.Textures = tuple.Item1;
						clothesData19.TName = tuple.Item2;
						clothesData19.Price = item19.Price;
						clothesData19.IsLeopold = item19.IsLeopold;
						clothesData19.CurrencyType = ParseCurrencyType(item19.CurrencyType);
						clothesData19.Name = ParseName(item19.Name);
						concurrentDictionary[false][ClothesComponent.Watches].TryAdd(item19.Id, clothesData19);
					}
					OnSaveJsonClothes("Female_Watches", concurrentDictionary[false][ClothesComponent.Watches]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Watches, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleWatches item20 in configBD.ClothesMaleWatches.ToList())
					{
						ClothesData clothesData20 = new ClothesData();
						clothesData20.Variation = GetRealVariation(item20.Variation, item20.Cvariation, gender: true, ClothesComponent.Watches);
						(List<int>, string) tuple = LoadTextures(item20.Textures);
						clothesData20.Textures = tuple.Item1;
						clothesData20.TName = tuple.Item2;
						clothesData20.Price = item20.Price;
						clothesData20.IsLeopold = item20.IsLeopold;
						clothesData20.CurrencyType = ParseCurrencyType(item20.CurrencyType);
						clothesData20.Name = ParseName(item20.Name);
						concurrentDictionary[true][ClothesComponent.Watches].TryAdd(item20.Id, clothesData20);
					}
					OnSaveJsonClothes("Male_Watches", concurrentDictionary[true][ClothesComponent.Watches]);
					Log.Write("Load Watches");
					concurrentDictionary[false].TryAdd(ClothesComponent.Bracelets, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleBracelets item21 in configBD.ClothesFemaleBracelets.ToList())
					{
						ClothesData clothesData21 = new ClothesData();
						clothesData21.Variation = GetRealVariation(item21.Variation, item21.Cvariation, gender: false, ClothesComponent.Bracelets);
						(List<int>, string) tuple = LoadTextures(item21.Textures);
						clothesData21.Textures = tuple.Item1;
						clothesData21.TName = tuple.Item2;
						clothesData21.Price = item21.Price;
						clothesData21.IsLeopold = item21.IsLeopold;
						clothesData21.CurrencyType = ParseCurrencyType(item21.CurrencyType);
						clothesData21.Name = ParseName(item21.Name);
						concurrentDictionary[false][ClothesComponent.Bracelets].TryAdd(item21.Id, clothesData21);
					}
					OnSaveJsonClothes("Female_Bracelets", concurrentDictionary[false][ClothesComponent.Bracelets]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Bracelets, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleBracelets item22 in configBD.ClothesMaleBracelets.ToList())
					{
						ClothesData clothesData22 = new ClothesData();
						clothesData22.Variation = GetRealVariation(item22.Variation, item22.Cvariation, gender: true, ClothesComponent.Bracelets);
						(List<int>, string) tuple = LoadTextures(item22.Textures);
						clothesData22.Textures = tuple.Item1;
						clothesData22.TName = tuple.Item2;
						clothesData22.Price = item22.Price;
						clothesData22.IsLeopold = item22.IsLeopold;
						clothesData22.CurrencyType = ParseCurrencyType(item22.CurrencyType);
						clothesData22.Name = ParseName(item22.Name);
						concurrentDictionary[true][ClothesComponent.Bracelets].TryAdd(item22.Id, clothesData22);
					}
					OnSaveJsonClothes("Male_Bracelets", concurrentDictionary[true][ClothesComponent.Bracelets]);
					Log.Write("Load Bracelets");
					concurrentDictionary[false].TryAdd(ClothesComponent.Torsos, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleTorsos item23 in configBD.ClothesFemaleTorsos.ToList())
					{
						ClothesData clothesData23 = new ClothesData();
						clothesData23.Variation = GetRealVariation(item23.Variation, item23.Cvariation, gender: false, ClothesComponent.Torsos);
						(List<int>, string) tuple = LoadTextures(item23.Textures);
						clothesData23.Textures = tuple.Item1;
						clothesData23.TName = tuple.Item2;
						clothesData23.Price = item23.Price;
						clothesData23.IsLeopold = item23.IsLeopold;
						clothesData23.CurrencyType = ParseCurrencyType(item23.CurrencyType);
						clothesData23.Name = ParseName(item23.Name);
						try
						{
							clothesData23.Torsos = (string.IsNullOrWhiteSpace(item23.Torso) ? null : JsonConvert.DeserializeObject<Dictionary<int, int>>(item23.Torso));
						}
						catch (Exception ex)
						{
							Log.Write($"Female_Torsos[{item23.Id}] Torso json Exception: {ex.Message}");
							clothesData23.Torsos = null;
						}
						concurrentDictionary[false][ClothesComponent.Torsos].TryAdd(item23.Id, clothesData23);
					}
					OnSaveJsonClothes("Female_Torsos", concurrentDictionary[false][ClothesComponent.Torsos], IsHair: false, IsHat: false, IsGlasses: false, isTorso: false, -1, isTorsos: true);
					concurrentDictionary[true].TryAdd(ClothesComponent.Torsos, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleTorsos item24 in configBD.ClothesMaleTorsos.ToList())
					{
						ClothesData clothesData24 = new ClothesData();
						clothesData24.Variation = GetRealVariation(item24.Variation, item24.Cvariation, gender: true, ClothesComponent.Torsos);
						(List<int>, string) tuple = LoadTextures(item24.Textures);
						clothesData24.Textures = tuple.Item1;
						clothesData24.TName = tuple.Item2;
						clothesData24.Price = item24.Price;
						clothesData24.IsLeopold = item24.IsLeopold;
						clothesData24.CurrencyType = ParseCurrencyType(item24.CurrencyType);
						clothesData24.Name = ParseName(item24.Name);
						try
						{
							clothesData24.Torsos = (string.IsNullOrWhiteSpace(item24.Torso) ? null : JsonConvert.DeserializeObject<Dictionary<int, int>>(item24.Torso));
						}
						catch (Exception ex2)
						{
							Log.Write($"Male_Torsos[{item24.Id}] Torso json Exception: {ex2.Message}");
							clothesData24.Torsos = null;
						}
						concurrentDictionary[true][ClothesComponent.Torsos].TryAdd(item24.Id, clothesData24);
					}
					OnSaveJsonClothes("Male_Torsos", concurrentDictionary[true][ClothesComponent.Torsos], IsHair: false, IsHat: false, IsGlasses: false, isTorso: false, -1, isTorsos: true);
					Log.Write("Load Torsos");
					concurrentDictionary[false].TryAdd(ClothesComponent.BodyArmors, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleBodyarmors item25 in configBD.ClothesFemaleBodyarmors.ToList())
					{
						ClothesData clothesData25 = new ClothesData();
						clothesData25.Variation = GetRealVariation(item25.Variation, item25.Cvariation, gender: false, ClothesComponent.BodyArmors);
						(List<int>, string) tuple = LoadTextures(item25.Textures);
						clothesData25.Textures = tuple.Item1;
						clothesData25.TName = tuple.Item2;
						clothesData25.Price = item25.Price;
						clothesData25.IsLeopold = item25.IsLeopold;
						clothesData25.CurrencyType = ParseCurrencyType(item25.CurrencyType);
						clothesData25.Name = ParseName(item25.Name);
						concurrentDictionary[false][ClothesComponent.BodyArmors].TryAdd(item25.Id, clothesData25);
					}
					OnSaveJsonClothes("Female_BodyArmors", concurrentDictionary[false][ClothesComponent.BodyArmors]);
					concurrentDictionary[true].TryAdd(ClothesComponent.BodyArmors, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleBodyarmors item26 in configBD.ClothesMaleBodyarmors.ToList())
					{
						ClothesData clothesData26 = new ClothesData();
						clothesData26.Variation = GetRealVariation(item26.Variation, item26.Cvariation, gender: true, ClothesComponent.BodyArmors);
						(List<int>, string) tuple = LoadTextures(item26.Textures);
						clothesData26.Textures = tuple.Item1;
						clothesData26.TName = tuple.Item2;
						clothesData26.Price = item26.Price;
						clothesData26.IsLeopold = item26.IsLeopold;
						clothesData26.CurrencyType = ParseCurrencyType(item26.CurrencyType);
						clothesData26.Name = ParseName(item26.Name);
						concurrentDictionary[true][ClothesComponent.BodyArmors].TryAdd(item26.Id, clothesData26);
					}
					OnSaveJsonClothes("Male_BodyArmors", concurrentDictionary[true][ClothesComponent.BodyArmors]);
					Log.Write("Load BodyArmors");
					concurrentDictionary[false].TryAdd(ClothesComponent.Decals, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesFemaleDecals item27 in configBD.ClothesFemaleDecals.ToList())
					{
						ClothesData clothesData27 = new ClothesData();
						clothesData27.Variation = GetRealVariation(item27.Variation, item27.Cvariation, gender: false, ClothesComponent.Decals);
						(List<int>, string) tuple = LoadTextures(item27.Textures);
						clothesData27.Textures = tuple.Item1;
						clothesData27.TName = tuple.Item2;
						clothesData27.Price = item27.Price;
						clothesData27.IsLeopold = item27.IsLeopold;
						clothesData27.CurrencyType = ParseCurrencyType(item27.CurrencyType);
						clothesData27.Name = ParseName(item27.Name);
						concurrentDictionary[false][ClothesComponent.Decals].TryAdd(item27.Id, clothesData27);
					}
					OnSaveJsonClothes("Female_Decals", concurrentDictionary[false][ClothesComponent.Decals]);
					concurrentDictionary[true].TryAdd(ClothesComponent.Decals, new ConcurrentDictionary<int, ClothesData>());
					foreach (ClothesMaleDecals item28 in configBD.ClothesMaleDecals.ToList())
					{
						ClothesData clothesData28 = new ClothesData();
						clothesData28.Variation = GetRealVariation(item28.Variation, item28.Cvariation, gender: true, ClothesComponent.Decals);
						(List<int>, string) tuple = LoadTextures(item28.Textures);
						clothesData28.Textures = tuple.Item1;
						clothesData28.TName = tuple.Item2;
						clothesData28.Price = item28.Price;
						clothesData28.IsLeopold = item28.IsLeopold;
						clothesData28.CurrencyType = ParseCurrencyType(item28.CurrencyType);
						clothesData28.Name = ParseName(item28.Name);
						concurrentDictionary[true][ClothesComponent.Decals].TryAdd(item28.Id, clothesData28);
					}
					OnSaveJsonClothes("Male_Decals", concurrentDictionary[true][ClothesComponent.Decals]);
					Log.Write("Load Decals");
					concurrentDictionary[true][ClothesComponent.Bugs] = ClothesMaleBugsData;
					concurrentDictionary[false][ClothesComponent.Bugs] = ClothesFemaleBugsData;
					ApplySupplyFromConfig(configBD, concurrentDictionary);
					ClothesComponentPriceData = null;
					ClothesComponentDonateData = null;
					ClothesComponentData = concurrentDictionary;
					OnSaveClothesNamesIndex(concurrentDictionary);
					Log.Write("Load Clothes");
					MemoryProbe.Checkpoint("ClothesComponents.clothes.loaded");
					NeptuneEvo.ShopSupply.Repository.EnsureCurrentPeriod();
				}
				catch (Exception arg)
				{
					Log.Write($"Load clothes catalog Exception: {arg}");
					throw;
				}
			}
			Interlocked.Increment(ref CatalogGeneration);
			MemoryProbe.Checkpoint("ClothesComponents.OnResourceStart.end");
			NeptuneEvo.Fractions.FractionClothingSets.ScrubAndPersistInvalidClothingIndices();
			if (Trigger.SetBulkTask((CancellationToken ct) => SweepUnknownCatalogFromDatabase(), null, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "LoadCatalogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\ClothesComponents.cs", 1023) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("ClothesComponents admit rejected");
			}
		}
		finally
		{
			_exportCatalogJson = true;
		}
	}

	private static async Task SweepUnknownCatalogFromDatabase()
	{
		await Customization.SweepUnknownTattoosFromDatabase();
		await Repository.SweepUnknownClothesFromDatabase();
	}

	private static void ApplySupplyFromConfig(ConfigBD db, ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentData)
	{
		Apply<ClothesMaleBugs>(gender: true, ClothesComponent.Bugs, db.ClothesMaleBugs, (ClothesMaleBugs x) => x.Id, (ClothesMaleBugs x) => x.Supply);
		Apply<ClothesFemaleBugs>(gender: false, ClothesComponent.Bugs, db.ClothesFemaleBugs, (ClothesFemaleBugs x) => x.Id, (ClothesFemaleBugs x) => x.Supply);
		Apply<ClothesFemaleMasks>(gender: false, ClothesComponent.Masks, db.ClothesFemaleMasks, (ClothesFemaleMasks x) => x.Id, (ClothesFemaleMasks x) => x.Supply);
		Apply<ClothesMaleMasks>(gender: true, ClothesComponent.Masks, db.ClothesMaleMasks, (ClothesMaleMasks x) => x.Id, (ClothesMaleMasks x) => x.Supply);
		Apply<ClothesFemaleHats>(gender: false, ClothesComponent.Hat, db.ClothesFemaleHats, (ClothesFemaleHats x) => x.Id, (ClothesFemaleHats x) => x.Supply);
		Apply<ClothesMaleHats>(gender: true, ClothesComponent.Hat, db.ClothesMaleHats, (ClothesMaleHats x) => x.Id, (ClothesMaleHats x) => x.Supply);
		Apply<ClothesFemaleAccessories>(gender: false, ClothesComponent.Accessories, db.ClothesFemaleAccessories, (ClothesFemaleAccessories x) => x.Id, (ClothesFemaleAccessories x) => x.Supply);
		Apply<ClothesMaleAccessories>(gender: true, ClothesComponent.Accessories, db.ClothesMaleAccessories, (ClothesMaleAccessories x) => x.Id, (ClothesMaleAccessories x) => x.Supply);
		Apply<ClothesFemaleEars>(gender: false, ClothesComponent.Ears, db.ClothesFemaleEars, (ClothesFemaleEars x) => x.Id, (ClothesFemaleEars x) => x.Supply);
		Apply<ClothesMaleEars>(gender: true, ClothesComponent.Ears, db.ClothesMaleEars, (ClothesMaleEars x) => x.Id, (ClothesMaleEars x) => x.Supply);
		Apply<ClothesFemaleGlasses>(gender: false, ClothesComponent.Glasses, db.ClothesFemaleGlasses, (ClothesFemaleGlasses x) => x.Id, (ClothesFemaleGlasses x) => x.Supply);
		Apply<ClothesMaleGlasses>(gender: true, ClothesComponent.Glasses, db.ClothesMaleGlasses, (ClothesMaleGlasses x) => x.Id, (ClothesMaleGlasses x) => x.Supply);
		Apply<ClothesFemaleLegs>(gender: false, ClothesComponent.Legs, db.ClothesFemaleLegs, (ClothesFemaleLegs x) => x.Id, (ClothesFemaleLegs x) => x.Supply);
		Apply<ClothesMaleLegs>(gender: true, ClothesComponent.Legs, db.ClothesMaleLegs, (ClothesMaleLegs x) => x.Id, (ClothesMaleLegs x) => x.Supply);
		Apply<ClothesFemaleShoes>(gender: false, ClothesComponent.Shoes, db.ClothesFemaleShoes, (ClothesFemaleShoes x) => x.Id, (ClothesFemaleShoes x) => x.Supply);
		Apply<ClothesMaleShoes>(gender: true, ClothesComponent.Shoes, db.ClothesMaleShoes, (ClothesMaleShoes x) => x.Id, (ClothesMaleShoes x) => x.Supply);
		Apply<ClothesFemaleTops>(gender: false, ClothesComponent.Tops, db.ClothesFemaleTops, (ClothesFemaleTops x) => x.Id, (ClothesFemaleTops x) => x.Supply);
		Apply<ClothesMaleTops>(gender: true, ClothesComponent.Tops, db.ClothesMaleTops, (ClothesMaleTops x) => x.Id, (ClothesMaleTops x) => x.Supply);
		Apply<ClothesFemaleWatches>(gender: false, ClothesComponent.Watches, db.ClothesFemaleWatches, (ClothesFemaleWatches x) => x.Id, (ClothesFemaleWatches x) => x.Supply);
		Apply<ClothesMaleWatches>(gender: true, ClothesComponent.Watches, db.ClothesMaleWatches, (ClothesMaleWatches x) => x.Id, (ClothesMaleWatches x) => x.Supply);
		Apply<ClothesFemaleBracelets>(gender: false, ClothesComponent.Bracelets, db.ClothesFemaleBracelets, (ClothesFemaleBracelets x) => x.Id, (ClothesFemaleBracelets x) => x.Supply);
		Apply<ClothesMaleBracelets>(gender: true, ClothesComponent.Bracelets, db.ClothesMaleBracelets, (ClothesMaleBracelets x) => x.Id, (ClothesMaleBracelets x) => x.Supply);
		Apply<ClothesFemaleTorsos>(gender: false, ClothesComponent.Torsos, db.ClothesFemaleTorsos, (ClothesFemaleTorsos x) => x.Id, (ClothesFemaleTorsos x) => x.Supply);
		Apply<ClothesMaleTorsos>(gender: true, ClothesComponent.Torsos, db.ClothesMaleTorsos, (ClothesMaleTorsos x) => x.Id, (ClothesMaleTorsos x) => x.Supply);
		Apply<ClothesFemaleDecals>(gender: false, ClothesComponent.Decals, db.ClothesFemaleDecals, (ClothesFemaleDecals x) => x.Id, (ClothesFemaleDecals x) => x.Supply);
		Apply<ClothesMaleDecals>(gender: true, ClothesComponent.Decals, db.ClothesMaleDecals, (ClothesMaleDecals x) => x.Id, (ClothesMaleDecals x) => x.Supply);
		void Apply<T>(bool gender, ClothesComponent component, IEnumerable<T> items, Func<T, int> getId, Func<T, uint?> getSupply)
		{
			if (!clothesComponentData.TryGetValue(gender, out ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value) || !value.TryGetValue(component, out var value2))
			{
				return;
			}
			foreach (T item in items)
			{
				int key = getId(item);
				if (value2.TryGetValue(key, out var value3))
				{
					value3.Supply = getSupply(item);
				}
			}
		}
	}

	public static ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>> GetPrice(ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentData, bool isLeopold)
	{
		ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>> concurrentDictionary = new ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>>();
		foreach (KeyValuePair<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentDatum in clothesComponentData)
		{
			Dictionary<string, List<ClothesShopPriceRow>> dictionary = new Dictionary<string, List<ClothesShopPriceRow>>();
			foreach (KeyValuePair<ClothesComponent, ConcurrentDictionary<int, ClothesData>> item in clothesComponentDatum.Value)
			{
				List<ClothesShopPriceRow> list = new List<ClothesShopPriceRow>();
				foreach (KeyValuePair<int, ClothesData> item2 in item.Value)
				{
					if (IsClothesShopVisible(item2.Value) && item2.Value.IsLeopold == isLeopold)
					{
						list.Add(new ClothesShopPriceRow
						{
							Id = item2.Key,
							Price = item2.Value.Price,
							CurrencyType = item2.Value.CurrencyType.Value
						});
					}
				}
				dictionary[item.Key.ToString()] = list;
			}
			concurrentDictionary[clothesComponentDatum.Key] = dictionary;
		}
		return concurrentDictionary;
	}

	public (List<int>, string) LoadTextures(string list)
	{
		try
		{
			List<List<string>> list2 = JsonConvert.DeserializeObject<List<List<string>>>(list);
			List<int> list3 = new List<int>();
			string text = "";
			if (list2 != null && list2.Count > 0)
			{
				for (int i = 0; i < list2.Count; i++)
				{
					if (list2[i].Count == 2)
					{
						if (list2[i][1].ToString().Length == 0 || (list2[i][1].ToString().Length != 0 && list2[i][1].ToString() != "NO_LABEL"))
						{
							list3.Add(Convert.ToInt32(list2[i][0]));
						}
						if (text.Length == 0 && list2[i][1].ToString().Length != 0 && list2[i][1].ToString() != "NO_LABEL")
						{
							text = list2[i][1].ToString();
							text = text.Substring(0, text.Length - 1);
						}
					}
				}
			}
			return (list3, text);
		}
		catch (Exception ex)
		{
			Log.Write("LoadTextures(" + list + ") Exception: " + ex.ToString());
			return (new List<int>(), "null");
		}
	}

	private static void EnsureJsonDir()
	{
		Directory.CreateDirectory("json");
	}

	public static Dictionary<int, Dictionary<string, object>> BuildClothesDictionary(ConcurrentDictionary<int, ClothesData> clothesData, bool IsHair = false, bool IsHat = false, bool IsGlasses = false, bool isTorso = false, int type = -1, bool isTorsos = false)
	{
		Dictionary<int, Dictionary<string, object>> dictionary = new Dictionary<int, Dictionary<string, object>>();
		if (clothesData == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<int, ClothesData> clothesDatum in clothesData)
		{
			if ((type != 1 || clothesDatum.Value.Type != -1) && (type != 2 || clothesDatum.Value.Type == -1))
			{
				Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
				dictionary2.Add("Id", clothesDatum.Key);
				dictionary2.Add("Variation", clothesDatum.Value.Variation);
				dictionary2.Add("TName", clothesDatum.Value.TName);
				dictionary2.Add("Textures", clothesDatum.Value.Textures ?? new List<int>());
				if (!string.IsNullOrEmpty(clothesDatum.Value.Name))
				{
					dictionary2.Add("Name", clothesDatum.Value.Name);
				}
				if (IsHair)
				{
					dictionary2.Add("IsHair", clothesDatum.Value.IsHair);
				}
				if (IsHat)
				{
					dictionary2.Add("IsHat", clothesDatum.Value.IsHat);
				}
				if (IsGlasses)
				{
					dictionary2.Add("IsGlasses", clothesDatum.Value.IsGlasses);
				}
				if (isTorso)
				{
					dictionary2.Add("Torso", clothesDatum.Value.Torso);
				}
				if (isTorsos)
				{
					dictionary2.Add("Torsos", clothesDatum.Value.Torsos ?? new Dictionary<int, int>());
				}
				dictionary.Add(clothesDatum.Key, dictionary2);
			}
		}
		return dictionary;
	}

	public static Dictionary<int, Dictionary<string, object>> BuildBarberDictionary(ConcurrentDictionary<int, BarberData> clothesData)
	{
		Dictionary<int, Dictionary<string, object>> dictionary = new Dictionary<int, Dictionary<string, object>>();
		if (clothesData == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<int, BarberData> clothesDatum in clothesData)
		{
			Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
			dictionary2.Add("Id", clothesDatum.Key);
			dictionary2.Add("Variation", clothesDatum.Value.Variation);
			dictionary2.Add("Name", clothesDatum.Value.Name);
			dictionary2.Add("TName", clothesDatum.Value.TName);
			dictionary2.Add("Price", clothesDatum.Value.Price);
			dictionary2.Add("Donate", clothesDatum.Value.Donate);
			dictionary.Add(clothesDatum.Key, dictionary2);
		}
		return dictionary;
	}

	public static Dictionary<int, Dictionary<string, object>> BuildTattooDictionary(ConcurrentDictionary<int, TattooData> clothesData, bool? gender = null)
	{
		Dictionary<int, Dictionary<string, object>> dictionary = new Dictionary<int, Dictionary<string, object>>();
		if (clothesData == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<int, TattooData> clothesDatum in clothesData)
		{
			if (!gender.HasValue || !string.IsNullOrWhiteSpace(gender.Value ? clothesDatum.Value.MaleHash : clothesDatum.Value.FemaleHash))
			{
				Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
				dictionary2.Add("Id", clothesDatum.Key);
				dictionary2.Add("Name", clothesDatum.Value.Name);
				dictionary2.Add("Dictionary", clothesDatum.Value.Dictionary);
				dictionary2.Add("MaleHash", clothesDatum.Value.MaleHash);
				dictionary2.Add("FemaleHash", clothesDatum.Value.FemaleHash);
				if (!string.IsNullOrWhiteSpace(clothesDatum.Value.CdnImage))
				{
					dictionary2.Add("CdnImage", clothesDatum.Value.CdnImage);
				}
				dictionary2.Add("Slots", clothesDatum.Value.Slots ?? new List<int>());
				dictionary2.Add("Price", clothesDatum.Value.Price);
				dictionary2.Add("Donate", clothesDatum.Value.Donate);
				dictionary.Add(clothesDatum.Key, dictionary2);
			}
		}
		return dictionary;
	}

	public static bool TryBuildShopDictionary(string kind, bool gender, string name, out string json)
	{
		json = "{}";
		if (string.IsNullOrEmpty(kind) || string.IsNullOrEmpty(name))
		{
			return false;
		}
		Dictionary<int, Dictionary<string, object>> dictionary = null;
		switch (kind)
		{
		case "clothes":
		{
			if (!Enum.TryParse<ClothesComponent>(name, ignoreCase: true, out var result3) || result3 == ClothesComponent.None)
			{
				return false;
			}
			if (!ClothesComponentData.TryGetValue(gender, out ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value4))
			{
				return false;
			}
			ClothesComponent key = ((result3 == ClothesComponent.Undershort) ? ClothesComponent.Tops : result3);
			if (!value4.TryGetValue(key, out var value5))
			{
				return false;
			}
			dictionary = BuildClothesDictionary(value5, result3 == ClothesComponent.Hat || result3 == ClothesComponent.Masks, result3 == ClothesComponent.Masks, result3 == ClothesComponent.Masks, result3 == ClothesComponent.Tops || result3 == ClothesComponent.Undershort, (int)((result3 == ClothesComponent.Tops || result3 == ClothesComponent.Undershort) ? result3 : ((ClothesComponent)(-1))), result3 == ClothesComponent.Torsos);
			break;
		}
		case "barber":
		{
			if (!Enum.TryParse<BarberComponent>(name, ignoreCase: true, out var result2))
			{
				return false;
			}
			if (!BarberComponentData.TryGetValue(gender, out ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>> value2) || !value2.TryGetValue(result2, out var value3))
			{
				return false;
			}
			dictionary = BuildBarberDictionary(value3);
			break;
		}
		case "tattoo":
		{
			if (!Enum.TryParse<TattooComponent>(name, ignoreCase: true, out var result))
			{
				return false;
			}
			if (!TattooComponentData.TryGetValue(result, out ConcurrentDictionary<int, TattooData> value))
			{
				return false;
			}
			dictionary = BuildTattooDictionary(value, gender);
			break;
		}
		default:
			return false;
		}
		json = JsonConvert.SerializeObject(dictionary);
		return true;
	}

	private static string FormatCatalogJson(Dictionary<int, Dictionary<string, object>> saveData)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{\n");
		int num = 0;
		foreach (KeyValuePair<int, Dictionary<string, object>> saveDatum in saveData)
		{
			num++;
			if (saveData.Count == num)
			{
				stringBuilder.Append($"\t\"{saveDatum.Key}\": {JsonConvert.SerializeObject(saveDatum.Value)}\r\n");
			}
			else
			{
				stringBuilder.Append($"\t\"{saveDatum.Key}\": {JsonConvert.SerializeObject(saveDatum.Value)},\r\n");
			}
		}
		stringBuilder.Append("}");
		return stringBuilder.ToString();
	}

	private void OnSaveJsonClothes(string name, ConcurrentDictionary<int, ClothesData> clothesData, bool IsHair = false, bool IsHat = false, bool IsGlasses = false, bool isTorso = false, int type = -1, bool isTorsos = false)
	{
		if (!_exportCatalogJson)
		{
			return;
		}
		try
		{
			EnsureJsonDir();
			Dictionary<int, Dictionary<string, object>> saveData = BuildClothesDictionary(clothesData, IsHair, IsHat, IsGlasses, isTorso, type, isTorsos);
			string path = "json/clothes_" + name + ".json";
			string text = FormatCatalogJson(saveData);
			if (!File.Exists(path) || !string.Equals(File.ReadAllText(path, Encoding.UTF8), text, StringComparison.Ordinal))
			{
				File.WriteAllText(path, text, Encoding.UTF8);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaveJsonClothes Exception: {arg}");
		}
	}

	private static ItemId? TryResolveClothesItemId(ClothesComponent component, ClothesData data)
	{
		switch (component)
		{
		case ClothesComponent.Tops:
			return (data.Type == -1) ? ItemId.Undershit : ItemId.Top;
		case ClothesComponent.Undershort:
			return ItemId.Undershit;
		default:
		{
			if (Repository.ClothesComponentToPropId.TryGetValue(component, out ClothesComponentId value))
			{
				return value.ItemId;
			}
			if (Repository.ClothesComponentToComponentId.TryGetValue(component, out ClothesComponentId value2))
			{
				return value2.ItemId;
			}
			return null;
		}
		}
	}

	private void OnSaveClothesNamesIndex(ConcurrentDictionary<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentData)
	{
		if (!_exportCatalogJson)
		{
			return;
		}
		try
		{
			EnsureJsonDir();
			Dictionary<string, Dictionary<string, Dictionary<string, string>>> dictionary = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
			foreach (KeyValuePair<bool, ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>>> clothesComponentDatum in clothesComponentData)
			{
				string key = (clothesComponentDatum.Key ? "True" : "False");
				foreach (KeyValuePair<ClothesComponent, ConcurrentDictionary<int, ClothesData>> item in clothesComponentDatum.Value)
				{
					if (item.Key == ClothesComponent.Undershort)
					{
						continue;
					}
					foreach (KeyValuePair<int, ClothesData> item2 in item.Value)
					{
						if (string.IsNullOrEmpty(item2.Value.Name))
						{
							continue;
						}
						ItemId? itemId = TryResolveClothesItemId(item.Key, item2.Value);
						if (itemId.HasValue)
						{
							string key2 = ((int)itemId.Value).ToString();
							if (!dictionary.TryGetValue(key2, out var value))
							{
								value = (dictionary[key2] = new Dictionary<string, Dictionary<string, string>>());
							}
							if (!value.TryGetValue(key, out var value2))
							{
								value2 = (value[key] = new Dictionary<string, string>());
							}
							value2[item2.Key.ToString()] = item2.Value.Name;
						}
					}
				}
			}
			string path = "json/clothes_names.json";
			string text = JsonConvert.SerializeObject(dictionary);
			if (!File.Exists(path) || !string.Equals(File.ReadAllText(path, Encoding.UTF8), text, StringComparison.Ordinal))
			{
				File.WriteAllText(path, text, Encoding.UTF8);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaveClothesNamesIndex Exception: {arg}");
		}
	}

	public static bool IsTopUp(ClothesData Cloth)
	{
		return Cloth.Type != -1;
	}

	public static bool IsTopDown(ClothesData cloth)
	{
		return !IsTopUp(cloth);
	}

	public static int GetRealVariation(int Variation, int VariationCustom, bool gender, ClothesComponent ClothesComponent)
	{
		try
		{
			return (Variation != -1) ? Variation : (MaxClothesComponent[gender][ClothesComponent] + VariationCustom - 1);
		}
		catch (Exception ex)
		{
			Log.Write("GetRealVariation Exception: " + ex.ToString());
			return Variation;
		}
	}

	public static void SetHat(ExtPlayer player, bool gender)
	{
		try
		{
			bool flag = player.IsCharacterData();
			InventoryItemData itemData = GetItemData(player, "accessories", 1);
			Dictionary<string, int> data = itemData.GetData();
			if (!TryGetClothesMap(gender, ClothesComponent.Hat, out ConcurrentDictionary<int, ClothesData> map) || !TryGetClothesMap(gender, ClothesComponent.Masks, out ConcurrentDictionary<int, ClothesData> map2))
			{
				return;
			}
			InventoryItemData itemData2 = GetItemData(player, "accessories", 0);
			Dictionary<string, int> data2 = itemData2.GetData();
			bool flag2 = itemData.ItemId != ItemId.Debug && map2.ContainsKey(data["Variation"]);
			if ((flag2 && map2[data["Variation"]].IsHair) || (itemData2.ItemId != ItemId.Debug && map.ContainsKey(data2["Variation"]) && map[data2["Variation"]].IsHair))
			{
				SetClothes(player, 2, 0, 0);
			}
			else if (flag)
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization != null)
				{
					ConcurrentDictionary<int, BarberData> value = null;
					if (BarberComponentData.TryGetValue(gender, out ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>> value2))
					{
						value2?.TryGetValue(BarberComponent.Hair, out value);
					}
					if (value != null && customization?.Hair != null && value.ContainsKey(customization.Hair.Hair))
					{
						SetClothes(player, 2, value[customization.Hair.Hair].Variation, 0);
					}
					else if (customization?.Hair != null)
					{
						SetClothes(player, 2, customization.Hair.Hair, 0);
					}
				}
			}
			if (itemData2.ItemId == ItemId.Debug || (flag2 && map2[data["Variation"]].IsHat))
			{
				ClearAccessory(player, 0, isBlock: false);
			}
			else if (map.ContainsKey(data2["Variation"]))
			{
				SetAccessories(player, 0, map[data2["Variation"]].Variation, data2["Texture"]);
			}
			InventoryItemData itemData3 = GetItemData(player, "accessories", 2);
			Dictionary<string, int> data3 = itemData3.GetData();
			ClothesComponentData[gender].TryGetValue(ClothesComponent.Ears, out ConcurrentDictionary<int, ClothesData> value3);
			if ((flag2 && map2[data["Variation"]].IsGlasses) || itemData3.ItemId == ItemId.Debug)
			{
				ClearAccessory(player, 2, isBlock: false);
			}
			else if (value3 != null && value3.ContainsKey(data3["Variation"]))
			{
				SetAccessories(player, 2, value3[data3["Variation"]].Variation, data3["Texture"]);
			}
			InventoryItemData itemData4 = GetItemData(player, "accessories", 3);
			Dictionary<string, int> data4 = itemData4.GetData();
			if (!TryGetClothesMap(gender, ClothesComponent.Glasses, out ConcurrentDictionary<int, ClothesData> map3))
			{
				return;
			}
			if ((flag2 && map2[data["Variation"]].IsGlasses) || itemData4.ItemId == ItemId.Debug)
			{
				ClearAccessory(player, 1, isBlock: false);
			}
			else if (map3 != null && map3.ContainsKey(data4["Variation"]))
			{
				SetAccessories(player, 1, map3[data4["Variation"]].Variation, data4["Texture"]);
			}
			if (!flag2 || itemData.ItemId == ItemId.Debug)
			{
				if (flag)
				{
					player.GetCharacterData()?.UsedClothes.Remove(1);
				}
				SetClothes(player, 1, 0, 0);
				if (flag)
				{
					Trigger.SetSharedData(player, "IS_MASK", false);
					player.Eval("mp.game.graphics.setNightvision(false);");
				}
				return;
			}
			int variation = map2[data["Variation"]].Variation;
			SetClothes(player, 1, variation, data["Texture"]);
			if (!flag)
			{
				return;
			}
			int num = -1;
			if (itemData.ItemId == ItemId.Mask)
			{
				string[] array = itemData.Data?.Split('_');
				if (array != null && array.Length != 0 && int.TryParse(array[0], out var result))
				{
					num = result;
				}
			}
			ConcurrentDictionary<int, ClothesData> concurrentDictionary = ClothesComponentData[gender][ClothesComponent.Masks];
			if (num != -1 && concurrentDictionary != null && concurrentDictionary.ContainsKey(num) && (concurrentDictionary[num].IsLeopold || Repository.IsDisguiseMask(gender, itemData)))
			{
				Trigger.SetSharedData(player, "IS_MASK", true);
			}
			else
			{
				Trigger.SetSharedData(player, "IS_MASK", false);
			}
			if (data["Variation"] == 132)
			{
				player.Eval("mp.game.graphics.setNightvision(true);");
			}
			else
			{
				player.Eval("mp.game.graphics.setNightvision(false);");
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetHat Exception: " + ex.ToString());
		}
	}

	public static void SetTop(ExtPlayer player, bool gender)
	{
		try
		{
			if (!TryGetClothesMap(gender, ClothesComponent.Tops, out ConcurrentDictionary<int, ClothesData> map))
			{
				return;
			}
			InventoryItemData itemData = GetItemData(player, "accessories", 5);
			Dictionary<string, int> data = itemData.GetData();
			InventoryItemData itemData2 = GetItemData(player, "accessories", 6);
			Dictionary<string, int> data2 = itemData2.GetData();
			InventoryItemData itemData3 = GetItemData(player, "accessories", 12);
			Dictionary<string, int> data3 = itemData3.GetData();
			int drawable = Customization.EmtptySlots[gender][11];
			int num = -1;
			int num2 = -1;
			bool flag = false;
			bool flag2 = false;
			if (data2["Variation"] >= 1300)
			{
				if (ClothesComponentData[gender].TryGetValue(ClothesComponent.Undershirts, out ConcurrentDictionary<int, ClothesData> value))
				{
					if (value.ContainsKey(data2["Variation"]))
					{
						num = value[data2["Variation"]].Variation;
						flag2 = true;
					}
				}
				else if (map.ContainsKey(data2["Variation"]))
				{
					num = map[data2["Variation"]].Variation;
					flag2 = true;
				}
			}
			if (!flag2 && itemData2.ItemId != ItemId.Debug && map.ContainsKey(data2["Variation"]) && IsTopDown(map[data2["Variation"]]))
			{
				num = map[data2["Variation"]].Variation;
				if (itemData.ItemId == ItemId.Debug)
				{
					drawable = map[data2["Variation"]].Variation;
					flag = map[data2["Variation"]].IsClearLegs;
					data["Texture"] = data2["Texture"];
					num2 = data2["Variation"];
					num = -1;
				}
			}
			int num3 = 0;
			if (itemData.ItemId != ItemId.Debug && map.ContainsKey(data["Variation"]) && IsTopUp(map[data["Variation"]]))
			{
				drawable = map[data["Variation"]].Variation;
				flag = map[data["Variation"]].IsClearLegs;
				int type = map[data["Variation"]].Type;
				if (!flag2)
				{
					if (itemData2.ItemId == ItemId.Debug || type == 0)
					{
						num = -1;
					}
					else
					{
						switch (type)
						{
						case 1:
							num = ((map[data2["Variation"]].Variation != -1) ? map[data2["Variation"]].Undershirt : (MaxClothesComponent[gender][ClothesComponent.Undershirts] + map[data2["Variation"]].Undershirt));
							num3 = 1;
							break;
						case 2:
							num = ((map[data2["Variation"]].Variation != -1) ? map[data2["Variation"]].UndershirtButtoned : (MaxClothesComponent[gender][ClothesComponent.Undershirts] + map[data2["Variation"]].UndershirtButtoned));
							num3 = 2;
							break;
						}
					}
				}
				num2 = data["Variation"];
			}
			if (itemData.ItemId == ItemId.Debug && itemData2.ItemId == ItemId.Debug)
			{
				num = -1;
				drawable = Customization.EmtptySlots[gender][11];
				flag = false;
				data["Texture"] = 0;
			}
			if (num == -1)
			{
				num = Customization.EmtptySlots[gender][8];
				data2["Texture"] = 0;
			}
			SetClothes(player, 8, num, data2["Texture"]);
			SetClothes(player, 11, drawable, data["Texture"]);
			if (num2 == -1 || !map.ContainsKey(num2))
			{
				int num4 = Customization.EmtptySlots[gender][11];
				if (map.ContainsKey(num4))
				{
					num2 = num4;
				}
				else if (map.Count > 0)
				{
					num2 = map.Keys.OrderBy((int k) => k).First();
				}
			}
			if (!map.ContainsKey(num2))
			{
				return;
			}
			ClothesData clothesData = map[num2];
			int num5 = clothesData.Torso;
			if (num3 == 1 && clothesData.UndershirtTorso > 0)
			{
				num5 = clothesData.UndershirtTorso;
			}
			if (num3 == 2 && clothesData.UndershirtButtonedTorso > 0)
			{
				num5 = clothesData.UndershirtButtonedTorso;
			}
			ConcurrentDictionary<int, ClothesData> concurrentDictionary = ClothesComponentData[gender][ClothesComponent.Torsos];
			Dictionary<int, int> dictionary = ((concurrentDictionary != null && data3 != null && concurrentDictionary.ContainsKey(data3["Variation"])) ? concurrentDictionary[data3["Variation"]].Torsos : null);
			if (concurrentDictionary == null || itemData3 == null || data3 == null || itemData3.ItemId == ItemId.Debug || data3["Variation"] == -1 || dictionary == null || !dictionary.ContainsKey(num5))
			{
				SetClothes(player, 3, num5, 0);
			}
			else
			{
				SetClothes(player, 3, dictionary[num5], data3["Texture"]);
			}
			Dictionary<string, int> data4 = GetItemData(player, "accessories", 9).GetData();
			int key = data4["Variation"];
			if (!flag)
			{
				ConcurrentDictionary<int, ClothesData> concurrentDictionary2 = ClothesComponentData[gender][ClothesComponent.Legs];
				if (concurrentDictionary2.ContainsKey(key))
				{
					key = concurrentDictionary2[key].Variation;
				}
				else
				{
					key = Customization.EmtptySlots[gender][4];
					data4["Texture"] = 0;
				}
			}
			else
			{
				key = ((!gender) ? 13 : 11);
				data4["Texture"] = 0;
			}
			SetClothes(player, 4, key, data4["Texture"]);
		}
		catch (Exception ex)
		{
			Log.Write("SetTop Exception: " + ex.ToString());
		}
	}

	private static void LogInvalidClothesOnce(string key, string detail)
	{
		if (_loggedInvalidClothes.TryAdd(key, 0))
		{
			Log.Write("ClothesComponents invalid " + detail);
		}
	}

	private static bool TryValidateClothesComponent(int slot, int drawable, int texture, bool? gender = null)
	{
		if (slot < 0 || slot > 11)
		{
			LogInvalidClothesOnce($"comp:{slot}", $"component slot={slot} drawable={drawable} texture={texture}");
			return false;
		}
		if (drawable < 0)
		{
			LogInvalidClothesOnce($"comp:{slot}:d{drawable}", $"component slot={slot} drawable={drawable} texture={texture}");
			return false;
		}
		return true;
	}

	private static bool TryValidateClothesProp(int slot, int drawable, int texture, bool? gender = null)
	{
		if (slot < 0 || slot > 7)
		{
			LogInvalidClothesOnce($"prop:{slot}", $"prop slot={slot} drawable={drawable} texture={texture}");
			return false;
		}
		if (drawable < -1)
		{
			LogInvalidClothesOnce($"prop:{slot}:d{drawable}", $"prop slot={slot} drawable={drawable} texture={texture}");
			return false;
		}
		return true;
	}

	internal static List<int> GetMissingPropSlotsToClear(IReadOnlyDictionary<int, ComponentVariation> accessory)
	{
		List<int> list = new List<int>(SyncedPropSlots.Length);
		int[] syncedPropSlots = SyncedPropSlots;
		foreach (int num in syncedPropSlots)
		{
			if (accessory == null || !accessory.ContainsKey(num))
			{
				list.Add(num);
			}
		}
		return list;
	}

	public static void ClearAccessory(ExtPlayer player, int slot, bool isBlock = true)
	{
		if (!TryValidateClothesProp(slot, -1, 0))
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			ClothesComponentId clothesComponentId = Repository.ClothesComponentToPropId.Values.FirstOrDefault((ClothesComponentId c) => c.SlotId == slot);
			bool flag = characterData.Accessory.Remove(slot);
			Attachments.SyncClothing(player);
			ClearPropIndexCache(player);
			NAPI.Player.ClearPlayerAccessory(player, slot);
			ClientEvents.setPlayerPropIndexInRange(player.Position, 250f, player, slot, -1, 0);
			if (flag && clothesComponentId != null)
			{
				player.DeleteAccessories(clothesComponentId.AccessoriesSlotId);
			}
		}
	}

	public static void SetSpecialAccessories(ExtPlayer player, int slot, int drawable, int texture)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TryValidateClothesProp(slot, drawable, texture, characterData.Gender))
			{
				return;
			}
			bool flag = false;
			ComponentVariation componentVariation = default;
			if (characterData.Accessory.ContainsKey(slot))
			{
				flag = true;
				componentVariation = characterData.Accessory[slot];
			}
			if (!flag || componentVariation.Drawable != drawable || componentVariation.Texture != texture)
			{
				characterData.Accessory[slot] = new ComponentVariation(drawable, texture);
				ClearPropIndexCache(player);
				NAPI.Player.SetPlayerAccessory(player, slot, drawable, texture);
				Attachments.SyncClothing(player);
				ClothesComponentId clothesComponentId = Repository.ClothesComponentToPropId.Values.FirstOrDefault((ClothesComponentId c) => c.SlotId == slot);
				if (clothesComponentId != null)
				{
					string data = $"{drawable}_{texture}_{characterData.Gender}";
					InventoryItemData item = new InventoryItemData(0, clothesComponentId.ItemId, 1, data);
					player.SetAccessories(clothesComponentId.AccessoriesSlotId, item);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetSpecialAccessories Exception: " + ex.ToString());
		}
	}

	public static bool SetSpecialAccessoriesFromCatalog(ExtPlayer player, ClothesComponent clothesComponent, int catalogId, int texture)
	{
		try
		{
			if (!Repository.ClothesComponentToPropId.TryGetValue(clothesComponent, out ClothesComponentId value) || value == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!TryResolveClothesCatalog(characterData.Gender, clothesComponent, catalogId, texture, out var drawable))
			{
				return false;
			}
			if (!TryValidateClothesProp(value.SlotId, drawable, texture, characterData.Gender))
			{
				return false;
			}
			characterData.Accessory[value.SlotId] = new ComponentVariation(drawable, texture);
			ClearPropIndexCache(player);
			NAPI.Player.SetPlayerAccessory(player, value.SlotId, drawable, texture);
			string data = $"{catalogId}_{texture}_{characterData.Gender}";
			InventoryItemData item = new InventoryItemData(0, value.ItemId, 1, data);
			player.SetAccessories(value.AccessoriesSlotId, item);
			Attachments.SyncClothing(player);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"SetSpecialAccessoriesFromCatalog Exception: {arg}");
			return false;
		}
	}

	[CustomEvent("Server.setPlayerPropIndex")]
	public void Server_setPlayerPropIndex(ExtPlayer player, int targetId)
	{
		if (!InboundArgs.Server_setPlayerPropIndexArgs.TryParse(new object[1] { targetId }, out var dto, out var _))
		{
			return;
		}
		targetId = dto.A0;
		ExtPlayer playerByIDv = Main.GetPlayerByIDv2(targetId);
		if (playerByIDv == null)
		{
			return;
		}
		try
		{
			if (player == null || !player.IsCharacterData() || playerByIDv == null || !playerByIDv.Exists || player.Position.DistanceTo(playerByIDv.Position) > 250f)
			{
				return;
			}
			CharacterData characterData = playerByIDv.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			(int, int) key = (player.Value, playerByIDv.Value);
			string accessoryHash = GetAccessoryHash(characterData.Accessory);
			DateTime now = DateTime.Now;
			if (_propIndexCache.TryGetValue(key, out (string, DateTime) value))
			{
				TimeSpan timeSpan = now - value.Item2;
				if (value.Item1 == accessoryHash && timeSpan < _cacheExpiration)
				{
					return;
				}
			}
			int[] syncedPropSlots = SyncedPropSlots;
			foreach (int num in syncedPropSlots)
			{
				if (characterData.Accessory.TryGetValue(num, out var value2))
				{
					ClientEvents.setPlayerPropIndex(player, playerByIDv, num, value2.Drawable, value2.Texture);
				}
				else
				{
					ClientEvents.setPlayerPropIndex(player, playerByIDv, num, -1, 0);
				}
			}
			_propIndexCache[key] = (accessoryHash, now);
		}
		catch (Exception ex)
		{
			Log.Write("Server_setPlayerPropIndex Exception: " + ex.ToString());
		}
	}

	private static string GetAccessoryHash(Dictionary<int, ComponentVariation> accessory)
	{
		if (accessory == null || accessory.Count == 0)
		{
			return string.Empty;
		}
		IEnumerable<string> values = from x in accessory
			orderby x.Key
			select $"{x.Key}:{x.Value.Drawable}:{x.Value.Texture}";
		return string.Join("|", values);
	}

	private static void ClearPropIndexCache(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		int playerId = player.Value;
		foreach (var item in _propIndexCache.Keys.Where(((int observerId, int targetId) k) => k.targetId == playerId || k.observerId == playerId).ToList())
		{
			_propIndexCache.TryRemove(item, out (string, DateTime) _);
		}
	}

	public static void ClearPropIndexCacheForObserver(ExtPlayer observer)
	{
		if (observer == null)
		{
			return;
		}
		int observerId = observer.Value;
		foreach (var item in _propIndexCache.Keys.Where(((int observerId, int targetId) k) => k.observerId == observerId).ToList())
		{
			_propIndexCache.TryRemove(item, out (string, DateTime) _);
		}
	}

	public static void SyncLocalComponentClothes(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (KeyValuePair<int, ComponentVariation> usedClothe in characterData.UsedClothes)
			{
				Trigger.ClientEvent(player, "client.clothes.setComponentVariation", usedClothe.Key, usedClothe.Value.Drawable, usedClothe.Value.Texture, 0);
			}
			int[] syncedPropSlots = SyncedPropSlots;
			foreach (int num in syncedPropSlots)
			{
				if (characterData.Accessory.TryGetValue(num, out var value))
				{
					ClientEvents.setPlayerPropIndex(player, player, num, value.Drawable, value.Texture);
				}
				else
				{
					ClientEvents.setPlayerPropIndex(player, player, num, -1, 0);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SyncLocalComponentClothes Exception: {arg}");
		}
	}

	public static void BroadcastUsedClothesInRange(ExtPlayer player, float range = 250f)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (KeyValuePair<int, ComponentVariation> usedClothe in characterData.UsedClothes)
			{
				Trigger.ClientEventInRange(player.Position, range, "setComponentVariation", player, usedClothe.Key, usedClothe.Value.Drawable, usedClothe.Value.Texture, 0);
			}
			int[] syncedPropSlots = SyncedPropSlots;
			foreach (int num in syncedPropSlots)
			{
				if (characterData.Accessory.TryGetValue(num, out var value))
				{
					ClientEvents.setPlayerPropIndexInRange(player.Position, range, player, num, value.Drawable, value.Texture);
				}
				else
				{
					ClientEvents.setPlayerPropIndexInRange(player.Position, range, player, num, -1, 0);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"BroadcastUsedClothesInRange Exception: {arg}");
		}
	}

	[CustomEvent("Server.setComponentVariation")]
	public void Server_setComponentVariation(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.IsCharacterData())
			{
				SyncLocalComponentClothes(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Server_setComponentVariation Exception: {arg}");
		}
	}

	public static void SetAccessories(ExtPlayer player, int slot, int drawable, int texture)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (!TryValidateClothesProp(slot, drawable, texture, characterData?.Gender))
			{
				return;
			}
			if (characterData == null)
			{
				int selectUUID = sessionData.SelectUUID;
				if (!sessionData.Accessory.ContainsKey(selectUUID))
				{
					sessionData.Accessory[selectUUID] = new Dictionary<int, ComponentVariation>();
				}
				sessionData.Accessory[selectUUID][slot] = new ComponentVariation
				{
					Drawable = drawable,
					Texture = texture
				};
				return;
			}
			bool flag = false;
			ComponentVariation componentVariation = default;
			if (characterData.Accessory.ContainsKey(slot))
			{
				flag = true;
				componentVariation = characterData.Accessory[slot];
			}
			if (!flag || componentVariation.Drawable != drawable || componentVariation.Texture != texture)
			{
				characterData.Accessory[slot] = new ComponentVariation(drawable, texture);
				ClearPropIndexCache(player);
				ClientEvents.setPlayerPropIndex(player, player, slot, drawable, texture);
				ClientEvents.setPlayerPropIndexInRange(player.Position, 250f, player, slot, drawable, texture);
				Attachments.SyncClothing(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetAccessories Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerExitVehicle)]
	public void onPlayerExitVehicleSetAccessories(ExtPlayer player, Vehicle vehicle)
	{
		if (player == null || vehicle == null)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int[] syncedPropSlots = SyncedPropSlots;
		foreach (int num in syncedPropSlots)
		{
			if (characterData.Accessory.TryGetValue(num, out var value))
			{
				ClientEvents.setPlayerPropIndexInRange(player.Position, 250f, player, num, value.Drawable, value.Texture);
			}
			else
			{
				ClientEvents.setPlayerPropIndexInRange(player.Position, 250f, player, num, -1, 0);
			}
		}
	}

	public static void SetSpecialClothes(ExtPlayer player, int slot, int drawable, int texture)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TryValidateClothesComponent(slot, drawable, texture, characterData.Gender))
			{
				return;
			}
			bool flag = false;
			ComponentVariation componentVariation = default;
			if (characterData.Clothes.ContainsKey(slot))
			{
				flag = true;
				componentVariation = characterData.Clothes[slot];
			}
			if (!flag || componentVariation.Drawable != drawable || componentVariation.Texture != texture)
			{
				characterData.Clothes[slot] = new ComponentVariation(drawable, texture);
				ClothesComponentId clothesComponentId = Repository.ClothesComponentToComponentId.Values.FirstOrDefault((ClothesComponentId c) => c.SlotId == slot);
				if (clothesComponentId != null)
				{
					string data = $"{drawable}_{texture}_{characterData.Gender}";
					InventoryItemData item = new InventoryItemData(0, clothesComponentId.ItemId, 1, data);
					player.SetAccessories(clothesComponentId.AccessoriesSlotId, item);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetSpecialClothes Exception: " + ex.ToString());
		}
	}

	public static bool SetSpecialClothesFromCatalog(ExtPlayer player, ClothesComponent clothesComponent, int catalogId, int texture)
	{
		try
		{
			if (!Repository.ClothesComponentToComponentId.TryGetValue(clothesComponent, out ClothesComponentId value) || value == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (!TryResolveClothesCatalog(characterData.Gender, clothesComponent, catalogId, texture, out var drawable))
			{
				return false;
			}
			if (!TryValidateClothesComponent(value.SlotId, drawable, texture, characterData.Gender))
			{
				return false;
			}
			characterData.Clothes[value.SlotId] = new ComponentVariation(drawable, texture);
			string data = $"{catalogId}_{texture}_{characterData.Gender}";
			InventoryItemData item = new InventoryItemData(0, value.ItemId, 1, data);
			player.SetAccessories(value.AccessoriesSlotId, item);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"SetSpecialClothesFromCatalog Exception: {arg}");
			return false;
		}
	}

	public static void SetClothes(ExtPlayer player, int slot, int drawable, int texture)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (!TryValidateClothesComponent(slot, drawable, texture, characterData?.Gender))
			{
				return;
			}
			if (characterData == null)
			{
				int selectUUID = sessionData.SelectUUID;
				if (!sessionData.Clothes.ContainsKey(selectUUID))
				{
					sessionData.Clothes[selectUUID] = new Dictionary<int, ComponentVariation>();
				}
				sessionData.Clothes[selectUUID][slot] = new ComponentVariation
				{
					Drawable = drawable,
					Texture = texture
				};
				return;
			}
			bool flag = false;
			ComponentVariation componentVariation = default;
			if (characterData.Clothes.ContainsKey(slot))
			{
				flag = true;
				componentVariation = characterData.Clothes[slot];
			}
			if (!flag || componentVariation.Drawable != drawable || componentVariation.Texture != texture)
			{
				characterData.Clothes[slot] = new ComponentVariation(drawable, texture);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetSpecialClothes Exception: " + ex.ToString());
		}
	}

	public static void ClearClothes(ExtPlayer player, int slot, bool gender)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			characterData.Clothes[slot] = new ComponentVariation(Customization.EmtptySlots[gender][slot], 0);
			ClothesComponentId clothesComponentId = Repository.ClothesComponentToComponentId.Values.FirstOrDefault((ClothesComponentId c) => c.SlotId == slot);
			if (clothesComponentId != null)
			{
				player.DeleteAccessories(clothesComponentId.AccessoriesSlotId);
			}
		}
	}

	public static void UpdateClothes(ExtPlayer player, bool force = false)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !characterData.IsSpawned)
			{
				return;
			}
			if (characterData.Clothes.Count == 0)
			{
				Attachments.SyncClothing(player);
				return;
			}
			Dictionary<int, ComponentVariation> dictionary = new Dictionary<int, ComponentVariation>();
			foreach (KeyValuePair<int, ComponentVariation> item in characterData.Clothes)
			{
				if (force || !characterData.UsedClothes.ContainsKey(item.Key) || characterData.UsedClothes[item.Key].Drawable != item.Value.Drawable || characterData.UsedClothes[item.Key].Texture != item.Value.Texture)
				{
					dictionary[item.Key] = item.Value;
					characterData.UsedClothes[item.Key] = item.Value;
				}
			}
			if (dictionary.Count > 0)
			{
				NAPI.Player.SetPlayerClothes(player, dictionary);
			}
			if (dictionary.ContainsKey(2))
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization?.Hair != null)
				{
					NAPI.Player.SetPlayerHairColor(player, (byte)customization.Hair.Color, (byte)customization.Hair.HighlightColor);
				}
			}
			if (dictionary.ContainsKey(1))
			{
				int drawable = dictionary[1].Drawable;
				if (drawable <= 102)
				{
					switch (drawable)
					{
					}
				}
				else if (drawable <= 130)
				{
					switch (drawable)
					{
					}
				}
				else if (drawable <= 146)
				{
					switch (drawable)
					{
					}
				}
				else if ((uint)(drawable - 169) > 1u)
				{
					_ = 174;
				}
			}
			characterData.Clothes.Clear();
			Attachments.SyncClothing(player);
		}
		catch (Exception ex)
		{
			Log.Write("UpdateClothes Exception: " + ex.ToString());
		}
	}

	public static void ClearClothes(ExtPlayer player, bool gender)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			characterData.UsedClothes.Clear();
			for (int i = 0; i <= 7; i++)
			{
				ClearAccessory(player, i);
			}
			foreach (int key in Customization.EmtptySlots[gender].Keys)
			{
				ClearClothes(player, key, gender);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearClothes Exception: " + ex.ToString());
		}
	}

	[Command("clothoff")]
	public static void CMD_clothesOffsets(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tsc"))
			{
				ClientEvents.clothes_getOffsets(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_clothesOffsets Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.clothes.offsets")]
	public static void clothesOffsetsDump(ExtPlayer player, object dumpObj)
	{
		if (!InboundArgs.server_clothes_offsetsArgs.TryParse(new object[1] { dumpObj }, out var dto, out var _))
		{
			return;
		}
		string text = (dto.A0 as string) ?? dto.A0?.ToString() ?? "";
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tsc") && text.Length >= 8 && text.Length <= 65536 && text.StartsWith("MALE::"))
			{
				string text2 = Path.Combine(Directory.GetCurrentDirectory(), "clothes_offsets.txt");
				File.WriteAllText(text2, text, Encoding.UTF8);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Записано: " + text2, 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"clothesOffsetsDump Exception: {arg}");
		}
	}

	[Command("checkstream")]
	public static void CMD_checkstream(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tsc"))
			{
				ClientEvents.check_stream(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_checkstream Exception: " + ex.ToString());
		}
	}

	[Command("tsc")]
	public static void CMD_clothesEditor(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tsc"))
			{
				ClientEvents.client_clothesEditor_open(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_clothesEditor Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.clothesEditor.close")]
	public static void clothesEditorClose(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Customization.ApplyCharacter(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("clothesEditorClose Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.clothes.requestDictionary")]
	public static void RequestShopDictionary(ExtPlayer player, string kind, bool gender, string dictionary)
	{
		if (!InboundArgs.server_clothes_requestDictionaryArgs.TryParse(new object[3] { kind, gender, dictionary }, out var dto, out var _))
		{
			return;
		}
		kind = dto.A0 ?? "";
		gender = dto.A1;
		dictionary = dto.A2 ?? "";
		try
		{
			if (Main.ServerNumber == 0 && player.IsCharacterData())
			{
				if (!TryBuildShopDictionary(kind, gender, dictionary, out string json))
				{
					json = "{}";
				}
				ClientEvents.client_clothes_dictionary(player, kind, gender, dictionary, json);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RequestShopDictionary Exception: {arg}");
		}
	}

	[CustomEvent("server.clothes.update")]
	public static void clothesUpdate(ExtPlayer player, int slot)
	{
		if (!InboundArgs.server_clothes_updateArgs.TryParse(new object[1] { slot }, out var dto, out var _))
		{
			return;
		}
		slot = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			bool gender = characterData.Gender;
			ConcurrentDictionary<int, ClothesData> concurrentDictionary = ClothesComponentData[gender][ClothesComponent.Tops];
			switch (slot)
			{
			case 5:
			{
				InventoryItemData itemData2 = GetItemData(player, "accessories", 5);
				Dictionary<string, int> data2 = itemData2.GetData();
				bool gender3 = itemData2.GetGender();
				if (concurrentDictionary.ContainsKey(data2["Variation"]) && concurrentDictionary[data2["Variation"]].Similar > 0)
				{
					itemData2.Data = string.Format("{0}_{1}_{2}", concurrentDictionary[data2["Variation"]].Similar, data2["Texture"], gender3);
					Repository.SetItemData(player, "accessories", 5, itemData2, send: true);
				}
				break;
			}
			case 6:
			{
				InventoryItemData itemData = GetItemData(player, "accessories", 6);
				Dictionary<string, int> data = itemData.GetData();
				bool gender2 = itemData.GetGender();
				if (concurrentDictionary.ContainsKey(data["Variation"]) && concurrentDictionary[data["Variation"]].Similar > 0)
				{
					itemData.Data = string.Format("{0}_{1}_{2}", concurrentDictionary[data["Variation"]].Similar, data["Texture"], gender2);
					Repository.SetItemData(player, "accessories", 6, itemData, send: true);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("clothesEditorClose Exception: " + ex.ToString());
		}
	}

	public static bool IsBannedHairDrawable(bool genderMale, int drawable)
	{
		if (genderMale)
		{
			if (drawable != 23)
			{
				return drawable == 25;
			}
			return true;
		}
		return drawable == 24;
	}

	public static bool IsBannedBarberHair(bool genderMale, int id, BarberData data)
	{
		if (IsBannedHairDrawable(genderMale, id))
		{
			return true;
		}
		if (data != null && IsBannedHairDrawable(genderMale, data.Variation))
		{
			return true;
		}
		return false;
	}

	public static Dictionary<string, List<ClothesShopPriceRow>> GetClothesComponentShopData(bool gender, bool isLeopold)
	{
		ConcurrentDictionary<bool, Dictionary<string, List<ClothesShopPriceRow>>> concurrentDictionary = (isLeopold ? ClothesComponentDonateData : ClothesComponentPriceData);
		if (concurrentDictionary == null || !concurrentDictionary.ContainsKey(gender))
		{
			concurrentDictionary = GetPrice(ClothesComponentData, isLeopold);
			if (isLeopold)
			{
				ClothesComponentDonateData = concurrentDictionary;
			}
			else
			{
				ClothesComponentPriceData = concurrentDictionary;
			}
		}
		if (concurrentDictionary == null || !concurrentDictionary.TryGetValue(gender, out var value))
		{
			return new Dictionary<string, List<ClothesShopPriceRow>>();
		}
		return value;
	}

	public static Dictionary<string, List<List<object>>> GetBarberComponentShopData(bool gender, bool isDonate)
	{
		ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>> concurrentDictionary = (isDonate ? BarberComponentDonateData : BarberComponentPriceData);
		if (concurrentDictionary == null || !concurrentDictionary.ContainsKey(gender))
		{
			concurrentDictionary = GetPrice(BarberComponentData, isDonate);
			if (isDonate)
			{
				BarberComponentDonateData = concurrentDictionary;
			}
			else
			{
				BarberComponentPriceData = concurrentDictionary;
			}
		}
		if (concurrentDictionary == null || !concurrentDictionary.TryGetValue(gender, out var value))
		{
			return new Dictionary<string, List<List<object>>>();
		}
		return value;
	}

	public static int GetRealBarberVariation(int Variation, int VariationCustom, bool gender, BarberComponent BarberComponent)
	{
		try
		{
			return (Variation != -1) ? Variation : (MaxBarberComponent[gender][BarberComponent] + VariationCustom);
		}
		catch (Exception ex)
		{
			Log.Write("GetRealVariation Exception: " + ex.ToString());
			return Variation;
		}
	}

	private void LoadBarber()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		ConcurrentDictionary<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>> concurrentDictionary = new ConcurrentDictionary<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>>();
		concurrentDictionary.TryAdd(key: false, new ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>());
		concurrentDictionary.TryAdd(key: true, new ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>());
		concurrentDictionary[false].TryAdd(BarberComponent.Hair, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleHair item in configBD.BarberFemaleHair.ToList())
		{
			BarberData barberData = new BarberData();
			barberData.Variation = GetRealBarberVariation(item.Variation, item.Cvariation, gender: false, BarberComponent.Hair);
			barberData.Name = item.Name;
			barberData.Price = item.Price;
			barberData.Donate = item.Donate;
			if (IsBannedBarberHair(genderMale: false, item.Id, barberData))
			{
				barberData.Price = 0;
				barberData.Donate = 0;
			}
			concurrentDictionary[false][BarberComponent.Hair].TryAdd(item.Id, barberData);
		}
		OnSaveJsonBarber("Female_Hair", concurrentDictionary[false][BarberComponent.Hair]);
		concurrentDictionary[true].TryAdd(BarberComponent.Hair, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleHair item2 in configBD.BarberMaleHair.ToList())
		{
			BarberData barberData2 = new BarberData();
			barberData2.Variation = GetRealBarberVariation(item2.Variation, item2.Cvariation, gender: true, BarberComponent.Hair);
			barberData2.Name = item2.Name;
			barberData2.Price = item2.Price;
			barberData2.Donate = item2.Donate;
			if (IsBannedBarberHair(genderMale: true, item2.Id, barberData2))
			{
				barberData2.Price = 0;
				barberData2.Donate = 0;
			}
			concurrentDictionary[true][BarberComponent.Hair].TryAdd(item2.Id, barberData2);
		}
		OnSaveJsonBarber("Male_Hair", concurrentDictionary[true][BarberComponent.Hair]);
		Log.Write("Load Hair");
		concurrentDictionary[false].TryAdd(BarberComponent.Beard, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleBeards item3 in configBD.BarberFemaleBeard.ToList())
		{
			BarberData barberData3 = new BarberData();
			barberData3.Variation = GetRealBarberVariation(item3.Variation, item3.Cvariation, gender: false, BarberComponent.Beard);
			barberData3.Name = item3.Name;
			barberData3.Price = item3.Price;
			barberData3.Donate = item3.Donate;
			concurrentDictionary[false][BarberComponent.Beard].TryAdd(item3.Id, barberData3);
		}
		OnSaveJsonBarber("Female_Beard", concurrentDictionary[false][BarberComponent.Beard]);
		concurrentDictionary[true].TryAdd(BarberComponent.Beard, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleBeards item4 in configBD.BarberMaleBeard.ToList())
		{
			BarberData barberData4 = new BarberData();
			barberData4.Variation = GetRealBarberVariation(item4.Variation, item4.Cvariation, gender: true, BarberComponent.Beard);
			barberData4.Name = item4.Name;
			barberData4.Price = item4.Price;
			barberData4.Donate = item4.Donate;
			concurrentDictionary[true][BarberComponent.Beard].TryAdd(item4.Id, barberData4);
		}
		OnSaveJsonBarber("Male_Beard", concurrentDictionary[true][BarberComponent.Beard]);
		Log.Write("Load Beard");
		concurrentDictionary[false].TryAdd(BarberComponent.Body, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleBodies item5 in configBD.BarberFemaleBody.ToList())
		{
			BarberData barberData5 = new BarberData();
			barberData5.Variation = GetRealBarberVariation(item5.Variation, item5.Cvariation, gender: false, BarberComponent.Body);
			barberData5.Name = item5.Name;
			barberData5.Price = item5.Price;
			barberData5.Donate = item5.Donate;
			concurrentDictionary[false][BarberComponent.Body].TryAdd(item5.Id, barberData5);
		}
		OnSaveJsonBarber("Female_Body", concurrentDictionary[false][BarberComponent.Body]);
		concurrentDictionary[true].TryAdd(BarberComponent.Body, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleBodies item6 in configBD.BarberMaleBody.ToList())
		{
			BarberData barberData6 = new BarberData();
			barberData6.Variation = GetRealBarberVariation(item6.Variation, item6.Cvariation, gender: true, BarberComponent.Body);
			barberData6.Name = item6.Name;
			barberData6.Price = item6.Price;
			barberData6.Donate = item6.Donate;
			concurrentDictionary[true][BarberComponent.Body].TryAdd(item6.Id, barberData6);
		}
		OnSaveJsonBarber("Male_Body", concurrentDictionary[true][BarberComponent.Body]);
		Log.Write("Load Body");
		concurrentDictionary[false].TryAdd(BarberComponent.Eyebrows, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleEyebrows item7 in configBD.BarberFemaleEyebrows.ToList())
		{
			BarberData barberData7 = new BarberData();
			barberData7.Variation = GetRealBarberVariation(item7.Variation, item7.Cvariation, gender: false, BarberComponent.Eyebrows);
			barberData7.Name = item7.Name;
			barberData7.Price = item7.Price;
			barberData7.Donate = item7.Donate;
			concurrentDictionary[false][BarberComponent.Eyebrows].TryAdd(item7.Id, barberData7);
		}
		OnSaveJsonBarber("Female_Eyebrows", concurrentDictionary[false][BarberComponent.Eyebrows]);
		concurrentDictionary[true].TryAdd(BarberComponent.Eyebrows, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleEyebrows item8 in configBD.BarberMaleEyebrows.ToList())
		{
			BarberData barberData8 = new BarberData();
			barberData8.Variation = GetRealBarberVariation(item8.Variation, item8.Cvariation, gender: true, BarberComponent.Eyebrows);
			barberData8.Name = item8.Name;
			barberData8.Price = item8.Price;
			barberData8.Donate = item8.Donate;
			concurrentDictionary[true][BarberComponent.Eyebrows].TryAdd(item8.Id, barberData8);
		}
		OnSaveJsonBarber("Male_Eyebrows", concurrentDictionary[true][BarberComponent.Eyebrows]);
		Log.Write("Load Eyebrows");
		concurrentDictionary[false].TryAdd(BarberComponent.Eyes, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleEyes item9 in configBD.BarberFemaleEyes.ToList())
		{
			BarberData barberData9 = new BarberData();
			barberData9.Variation = GetRealBarberVariation(item9.Variation, item9.Cvariation, gender: false, BarberComponent.Eyes);
			barberData9.Name = item9.Name;
			barberData9.Price = item9.Price;
			barberData9.Donate = item9.Donate;
			concurrentDictionary[false][BarberComponent.Eyes].TryAdd(item9.Id, barberData9);
		}
		OnSaveJsonBarber("Female_Eyes", concurrentDictionary[false][BarberComponent.Eyes]);
		concurrentDictionary[true].TryAdd(BarberComponent.Eyes, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleEyes item10 in configBD.BarberMaleEyes.ToList())
		{
			BarberData barberData10 = new BarberData();
			barberData10.Variation = GetRealBarberVariation(item10.Variation, item10.Cvariation, gender: true, BarberComponent.Eyes);
			barberData10.Name = item10.Name;
			barberData10.Price = item10.Price;
			barberData10.Donate = item10.Donate;
			concurrentDictionary[true][BarberComponent.Eyes].TryAdd(item10.Id, barberData10);
		}
		OnSaveJsonBarber("Male_Eyes", concurrentDictionary[true][BarberComponent.Eyes]);
		Log.Write("Load Eyes");
		concurrentDictionary[false].TryAdd(BarberComponent.Lips, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleLips item11 in configBD.BarberFemaleLips.ToList())
		{
			BarberData barberData11 = new BarberData();
			barberData11.Variation = GetRealBarberVariation(item11.Variation, item11.Cvariation, gender: false, BarberComponent.Lips);
			barberData11.Name = item11.Name;
			barberData11.Price = item11.Price;
			barberData11.Donate = item11.Donate;
			concurrentDictionary[false][BarberComponent.Lips].TryAdd(item11.Id, barberData11);
		}
		OnSaveJsonBarber("Female_Lips", concurrentDictionary[false][BarberComponent.Lips]);
		concurrentDictionary[true].TryAdd(BarberComponent.Lips, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleLips item12 in configBD.BarberMaleLips.ToList())
		{
			BarberData barberData12 = new BarberData();
			barberData12.Variation = GetRealBarberVariation(item12.Variation, item12.Cvariation, gender: true, BarberComponent.Lips);
			barberData12.Name = item12.Name;
			barberData12.Price = item12.Price;
			barberData12.Donate = item12.Donate;
			concurrentDictionary[true][BarberComponent.Lips].TryAdd(item12.Id, barberData12);
		}
		OnSaveJsonBarber("Male_Lips", concurrentDictionary[true][BarberComponent.Lips]);
		Log.Write("Load Lips");
		concurrentDictionary[false].TryAdd(BarberComponent.Makeup, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemaleMakeups item13 in configBD.BarberFemaleMakeup.ToList())
		{
			BarberData barberData13 = new BarberData();
			barberData13.Variation = GetRealBarberVariation(item13.Variation, item13.Cvariation, gender: false, BarberComponent.Makeup);
			barberData13.Name = item13.Name;
			barberData13.Price = item13.Price;
			barberData13.Donate = item13.Donate;
			concurrentDictionary[false][BarberComponent.Makeup].TryAdd(item13.Id, barberData13);
		}
		OnSaveJsonBarber("Female_Makeup", concurrentDictionary[false][BarberComponent.Makeup]);
		concurrentDictionary[true].TryAdd(BarberComponent.Makeup, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMaleMakeups item14 in configBD.BarberMaleMakeup.ToList())
		{
			BarberData barberData14 = new BarberData();
			barberData14.Variation = GetRealBarberVariation(item14.Variation, item14.Cvariation, gender: true, BarberComponent.Makeup);
			barberData14.Name = item14.Name;
			barberData14.Price = item14.Price;
			barberData14.Donate = item14.Donate;
			concurrentDictionary[true][BarberComponent.Makeup].TryAdd(item14.Id, barberData14);
		}
		OnSaveJsonBarber("Male_Makeup", concurrentDictionary[true][BarberComponent.Makeup]);
		Log.Write("Load Makeup");
		concurrentDictionary[false].TryAdd(BarberComponent.Palette, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberFemalePalettes item15 in configBD.BarberFemalePalette.ToList())
		{
			BarberData barberData15 = new BarberData();
			barberData15.Variation = GetRealBarberVariation(item15.Variation, item15.Cvariation, gender: false, BarberComponent.Palette);
			barberData15.Name = item15.Name;
			barberData15.Price = item15.Price;
			barberData15.Donate = item15.Donate;
			concurrentDictionary[false][BarberComponent.Palette].TryAdd(item15.Id, barberData15);
		}
		OnSaveJsonBarber("Female_Palette", concurrentDictionary[false][BarberComponent.Palette]);
		concurrentDictionary[true].TryAdd(BarberComponent.Palette, new ConcurrentDictionary<int, BarberData>());
		foreach (BarberMalePalettes item16 in configBD.BarberMalePalette.ToList())
		{
			BarberData barberData16 = new BarberData();
			barberData16.Variation = GetRealBarberVariation(item16.Variation, item16.Cvariation, gender: true, BarberComponent.Palette);
			barberData16.Name = item16.Name;
			barberData16.Price = item16.Price;
			barberData16.Donate = item16.Donate;
			concurrentDictionary[true][BarberComponent.Palette].TryAdd(item16.Id, barberData16);
		}
		OnSaveJsonBarber("Male_Palette", concurrentDictionary[true][BarberComponent.Palette]);
		Log.Write("Load Palette");
		BarberComponentData = concurrentDictionary;
		BarberComponentPriceData = null;
		BarberComponentDonateData = null;
		Log.Write("Load Barber");
	}

	public static ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>> GetPrice(ConcurrentDictionary<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>> clothesComponentData, bool isDonate)
	{
		ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>> concurrentDictionary = new ConcurrentDictionary<bool, Dictionary<string, List<List<object>>>>();
		foreach (KeyValuePair<bool, ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>>> clothesComponentDatum in clothesComponentData)
		{
			Dictionary<string, List<List<object>>> dictionary = new Dictionary<string, List<List<object>>>();
			Dictionary<string, List<List<object>>> dictionary2 = new Dictionary<string, List<List<object>>>();
			foreach (KeyValuePair<BarberComponent, ConcurrentDictionary<int, BarberData>> item in clothesComponentDatum.Value)
			{
				List<List<object>> list = new List<List<object>>();
				List<List<object>> value = new List<List<object>>();
				foreach (KeyValuePair<int, BarberData> item2 in item.Value)
				{
					if ((item.Key != BarberComponent.Hair || !IsBannedBarberHair(clothesComponentDatum.Key, item2.Key, item2.Value)) && (item2.Value.Price != 0 || item2.Value.Donate != 0) && !((item2.Value.Donate == 0) & isDonate))
					{
						int num = (isDonate ? item2.Value.Donate : item2.Value.Price);
						List<object> list2 = new List<object> { item2.Key, num };
						if (!isDonate && item2.Value.Donate > 0)
						{
							list2.Add(item2.Value.Donate);
						}
						list.Add(list2);
					}
				}
				if (!dictionary.ContainsKey(item.Key.ToString()))
				{
					dictionary.Add(item.Key.ToString(), new List<List<object>>());
				}
				dictionary[item.Key.ToString()] = list;
				if (!dictionary2.ContainsKey(item.Key.ToString()))
				{
					dictionary2.Add(item.Key.ToString(), new List<List<object>>());
				}
				dictionary2[item.Key.ToString()] = value;
			}
			concurrentDictionary[clothesComponentDatum.Key] = dictionary;
		}
		return concurrentDictionary;
	}

	private void OnSaveJsonBarber(string name, ConcurrentDictionary<int, BarberData> clothesData)
	{
		if (!_exportCatalogJson)
		{
			return;
		}
		try
		{
			EnsureJsonDir();
			Dictionary<int, Dictionary<string, object>> saveData = BuildBarberDictionary(clothesData);
			File.WriteAllText("json/barber_" + name + ".json", FormatCatalogJson(saveData), Encoding.UTF8);
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaveJsonBarber Exception: {arg}");
		}
	}

	public static bool HasTattooCatalog()
	{
		if (_tattooCatalogHashes.Count <= 0)
		{
			return _tattooCatalogKeys.Count > 0;
		}
		return true;
	}

	public static bool IsKnownTattoo(string? dictionary, string? hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(dictionary) && _tattooCatalogKeys.Contains(dictionary + "\n" + hash))
		{
			return true;
		}
		return _tattooCatalogHashes.Contains(hash);
	}

	private static void RebuildTattooCatalogLookup()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ConcurrentDictionary<int, TattooData> value in TattooComponentData.Values)
		{
			if (value == null)
			{
				continue;
			}
			foreach (TattooData value2 in value.Values)
			{
				if (value2 == null)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(value2.MaleHash))
				{
					hashSet2.Add(value2.MaleHash);
					if (!string.IsNullOrEmpty(value2.Dictionary))
					{
						hashSet.Add(value2.Dictionary + "\n" + value2.MaleHash);
					}
				}
				if (!string.IsNullOrEmpty(value2.FemaleHash))
				{
					hashSet2.Add(value2.FemaleHash);
					if (!string.IsNullOrEmpty(value2.Dictionary))
					{
						hashSet.Add(value2.Dictionary + "\n" + value2.FemaleHash);
					}
				}
			}
		}
		_tattooCatalogKeys = hashSet;
		_tattooCatalogHashes = hashSet2;
	}

	public static bool HasClothesCatalog()
	{
		foreach (ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value in ClothesComponentData.Values)
		{
			if (value == null)
			{
				continue;
			}
			foreach (ConcurrentDictionary<int, ClothesData> value2 in value.Values)
			{
				if (value2 != null && value2.Count > 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool HasBarberCatalog()
	{
		foreach (ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>> value in BarberComponentData.Values)
		{
			if (value == null)
			{
				continue;
			}
			foreach (ConcurrentDictionary<int, BarberData> value2 in value.Values)
			{
				if (value2 != null && value2.Count > 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool TryGetClothesComponent(ItemId itemId, out ClothesComponent component)
	{
		switch (itemId)
		{
		case ItemId.Hat:
			component = ClothesComponent.Hat;
			return true;
		case ItemId.Mask:
			component = ClothesComponent.Masks;
			return true;
		case ItemId.Ears:
			component = ClothesComponent.Ears;
			return true;
		case ItemId.Glasses:
			component = ClothesComponent.Glasses;
			return true;
		case ItemId.Jewelry:
			component = ClothesComponent.Accessories;
			return true;
		case ItemId.Top:
			component = ClothesComponent.Tops;
			return true;
		case ItemId.Undershit:
			component = ClothesComponent.Undershort;
			return true;
		case ItemId.Leg:
			component = ClothesComponent.Legs;
			return true;
		case ItemId.Bracelets:
			component = ClothesComponent.Bracelets;
			return true;
		case ItemId.Watches:
			component = ClothesComponent.Watches;
			return true;
		case ItemId.Gloves:
			component = ClothesComponent.Torsos;
			return true;
		case ItemId.Feet:
			component = ClothesComponent.Shoes;
			return true;
		case ItemId.Decals:
			component = ClothesComponent.Decals;
			return true;
		default:
			component = ClothesComponent.None;
			return false;
		}
	}

	public static bool TryGetClothesCatalogEntry(bool gender, ClothesComponent component, int catalogId, out ClothesData entry)
	{
		entry = null;
		if (!ClothesComponentData.TryGetValue(gender, out ConcurrentDictionary<ClothesComponent, ConcurrentDictionary<int, ClothesData>> value) || value == null)
		{
			return false;
		}
		if (component == ClothesComponent.Undershort)
		{
			if (value.TryGetValue(ClothesComponent.Undershort, out var value2) && value2 != null && value2.TryGetValue(catalogId, out entry) && entry != null)
			{
				return true;
			}
			if (value.TryGetValue(ClothesComponent.Tops, out var value3) && value3 != null && value3.TryGetValue(catalogId, out entry))
			{
				return entry != null;
			}
			return false;
		}
		if (value.TryGetValue(component, out var value4) && value4 != null && value4.TryGetValue(catalogId, out entry))
		{
			return entry != null;
		}
		return false;
	}

	public static bool IsKnownClothesTexture(ClothesData entry, int texture)
	{
		if (entry?.Textures == null || entry.Textures.Count == 0)
		{
			return false;
		}
		return entry.Textures.Contains(texture);
	}

	public static bool TryResolveClothesCatalog(bool gender, ClothesComponent component, int catalogId, int texture, out int drawable)
	{
		drawable = 0;
		if (!TryGetClothesCatalogEntry(gender, component, catalogId, out ClothesData entry))
		{
			return false;
		}
		if (!IsKnownClothesTexture(entry, texture))
		{
			return false;
		}
		drawable = entry.Variation;
		return drawable >= 0;
	}

	public static bool IsKnownClothesItem(ItemId itemId, string? data)
	{
		if (itemId == ItemId.BodyArmor || itemId == ItemId.Bag)
		{
			return true;
		}
		if (!TryGetClothesComponent(itemId, out var component))
		{
			return true;
		}
		if (!HasClothesCatalog())
		{
			return true;
		}
		if (string.IsNullOrEmpty(data))
		{
			return false;
		}
		string[] array = data.Split('_');
		if (array.Length < 2 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
		{
			return false;
		}
		if (!TryGetClothesCatalogEntry(array.Length >= 3 && (array[2] == "1" || string.Equals(array[2], "true", StringComparison.OrdinalIgnoreCase)), component, result, out ClothesData entry))
		{
			return false;
		}
		return IsKnownClothesTexture(entry, result2);
	}

	public static bool IsKnownBarber(bool genderMale, BarberComponent component, int id)
	{
		if (component == BarberComponent.Hair && id == 0)
		{
			return true;
		}
		if (component == BarberComponent.Eyes && id == 0)
		{
			return true;
		}
		if (component != BarberComponent.Hair && component != BarberComponent.Eyes && id == 255)
		{
			return true;
		}
		if (!HasBarberCatalog())
		{
			return true;
		}
		if (BarberComponentData.TryGetValue(genderMale, out ConcurrentDictionary<BarberComponent, ConcurrentDictionary<int, BarberData>> value) && value != null && value.TryGetValue(component, out var value2) && value2 != null)
		{
			return value2.ContainsKey(id);
		}
		return false;
	}

	private void LoadTattoo()
	{
		using ConfigBD configBD = ServerDb.OpenConfig();
		ConcurrentDictionary<TattooComponent, ConcurrentDictionary<int, TattooData>> concurrentDictionary = new ConcurrentDictionary<TattooComponent, ConcurrentDictionary<int, TattooData>>();
		concurrentDictionary.TryAdd(TattooComponent.Head, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooHeads item in configBD.TattooHead.ToList())
		{
			TattooData tattooData = new TattooData();
			tattooData.Name = item.Name;
			tattooData.Dictionary = item.Dictionary;
			tattooData.MaleHash = item.MaleHash;
			tattooData.FemaleHash = item.FemaleHash;
			tattooData.CdnImage = item.CdnImage;
			tattooData.Slots = JsonConvert.DeserializeObject<List<int>>(item.Slots);
			tattooData.Price = item.Price;
			tattooData.Donate = item.Donate;
			concurrentDictionary[TattooComponent.Head].TryAdd(item.Id, tattooData);
		}
		OnSaveJsonTattoo("Head", concurrentDictionary[TattooComponent.Head]);
		concurrentDictionary.TryAdd(TattooComponent.Torso, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooTorsoes item2 in configBD.TattooTorso.ToList())
		{
			TattooData tattooData2 = new TattooData();
			tattooData2.Name = item2.Name;
			tattooData2.Dictionary = item2.Dictionary;
			tattooData2.MaleHash = item2.MaleHash;
			tattooData2.FemaleHash = item2.FemaleHash;
			tattooData2.CdnImage = item2.CdnImage;
			tattooData2.Slots = JsonConvert.DeserializeObject<List<int>>(item2.Slots);
			tattooData2.Price = item2.Price;
			tattooData2.Donate = item2.Donate;
			concurrentDictionary[TattooComponent.Torso].TryAdd(item2.Id, tattooData2);
		}
		OnSaveJsonTattoo("Torso", concurrentDictionary[TattooComponent.Torso]);
		concurrentDictionary.TryAdd(TattooComponent.LeftArm, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooLeftarms item3 in configBD.TattooLeftarm.ToList())
		{
			TattooData tattooData3 = new TattooData();
			tattooData3.Name = item3.Name;
			tattooData3.Dictionary = item3.Dictionary;
			tattooData3.MaleHash = item3.MaleHash;
			tattooData3.FemaleHash = item3.FemaleHash;
			tattooData3.CdnImage = item3.CdnImage;
			tattooData3.Slots = JsonConvert.DeserializeObject<List<int>>(item3.Slots);
			tattooData3.Price = item3.Price;
			tattooData3.Donate = item3.Donate;
			concurrentDictionary[TattooComponent.LeftArm].TryAdd(item3.Id, tattooData3);
		}
		OnSaveJsonTattoo("LeftArm", concurrentDictionary[TattooComponent.LeftArm]);
		concurrentDictionary.TryAdd(TattooComponent.RightArm, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooRightarms item4 in configBD.TattooRightarm.ToList())
		{
			TattooData tattooData4 = new TattooData();
			tattooData4.Name = item4.Name;
			tattooData4.Dictionary = item4.Dictionary;
			tattooData4.MaleHash = item4.MaleHash;
			tattooData4.FemaleHash = item4.FemaleHash;
			tattooData4.CdnImage = item4.CdnImage;
			tattooData4.Slots = JsonConvert.DeserializeObject<List<int>>(item4.Slots);
			tattooData4.Price = item4.Price;
			tattooData4.Donate = item4.Donate;
			concurrentDictionary[TattooComponent.RightArm].TryAdd(item4.Id, tattooData4);
		}
		OnSaveJsonTattoo("RightArm", concurrentDictionary[TattooComponent.RightArm]);
		concurrentDictionary.TryAdd(TattooComponent.LeftLeg, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooLeftlegs item5 in configBD.TattooLeftleg.ToList())
		{
			TattooData tattooData5 = new TattooData();
			tattooData5.Name = item5.Name;
			tattooData5.Dictionary = item5.Dictionary;
			tattooData5.MaleHash = item5.MaleHash;
			tattooData5.FemaleHash = item5.FemaleHash;
			tattooData5.CdnImage = item5.CdnImage;
			tattooData5.Slots = JsonConvert.DeserializeObject<List<int>>(item5.Slots);
			tattooData5.Price = item5.Price;
			tattooData5.Donate = item5.Donate;
			concurrentDictionary[TattooComponent.LeftLeg].TryAdd(item5.Id, tattooData5);
		}
		OnSaveJsonTattoo("LeftLeg", concurrentDictionary[TattooComponent.LeftLeg]);
		concurrentDictionary.TryAdd(TattooComponent.RightLeg, new ConcurrentDictionary<int, TattooData>());
		foreach (TattooRightlegs item6 in configBD.TattooRightleg.ToList())
		{
			TattooData tattooData6 = new TattooData();
			tattooData6.Name = item6.Name;
			tattooData6.Dictionary = item6.Dictionary;
			tattooData6.MaleHash = item6.MaleHash;
			tattooData6.FemaleHash = item6.FemaleHash;
			tattooData6.CdnImage = item6.CdnImage;
			tattooData6.Slots = JsonConvert.DeserializeObject<List<int>>(item6.Slots);
			tattooData6.Price = item6.Price;
			tattooData6.Donate = item6.Donate;
			concurrentDictionary[TattooComponent.RightLeg].TryAdd(item6.Id, tattooData6);
		}
		OnSaveJsonTattoo("RightLeg", concurrentDictionary[TattooComponent.RightLeg]);
		TattooComponentData = concurrentDictionary;
		TattooComponentPriceData = GetPrice(concurrentDictionary);
		RebuildTattooCatalogLookup();
		Log.Write("Load Tattoo");
	}

	public static ConcurrentDictionary<string, List<List<object>>> GetPrice(ConcurrentDictionary<TattooComponent, ConcurrentDictionary<int, TattooData>> componentsGender)
	{
		ConcurrentDictionary<string, List<List<object>>> concurrentDictionary = new ConcurrentDictionary<string, List<List<object>>>();
		foreach (KeyValuePair<TattooComponent, ConcurrentDictionary<int, TattooData>> item in componentsGender)
		{
			List<List<object>> list = new List<List<object>>();
			foreach (KeyValuePair<int, TattooData> item2 in item.Value)
			{
				if (item2.Value.Price != 0 || item2.Value.Donate != 0)
				{
					List<object> list2 = new List<object>
					{
						item2.Key,
						item2.Value.Price
					};
					if (item2.Value.Donate > 0)
					{
						list2.Add(item2.Value.Donate);
					}
					list.Add(list2);
				}
			}
			if (!concurrentDictionary.ContainsKey(item.Key.ToString()))
			{
				concurrentDictionary.TryAdd(item.Key.ToString(), new List<List<object>>());
			}
			concurrentDictionary[item.Key.ToString()] = list;
		}
		return concurrentDictionary;
	}

	private void OnSaveJsonTattoo(string name, ConcurrentDictionary<int, TattooData> clothesData)
	{
		if (!_exportCatalogJson)
		{
			return;
		}
		try
		{
			EnsureJsonDir();
			Dictionary<int, Dictionary<string, object>> saveData = BuildTattooDictionary(clothesData);
			File.WriteAllText("json/tattoo_" + name + ".json", FormatCatalogJson(saveData), Encoding.UTF8);
		}
		catch (Exception arg)
		{
			Log.Write($"OnSaveJsonTattoo Exception: {arg}");
		}
	}

	public static InventoryItemData GetItemData(ExtPlayer player, string location, int slotId)
	{
		try
		{
			string locationName = Repository.GetLocationName(player, location);
			if (location == "other")
			{
				string[] array = locationName?.Split('_') ?? new string[0];
				location = ((array.Length != 0) ? array[0] : "accessories");
			}
			if (location == "accessories" && player.Accessories != null && player.Accessories.ContainsKey(slotId))
			{
				return player.Accessories[slotId];
			}
			if (locationName != null && Repository.ItemsData.ContainsKey(locationName) && Repository.ItemsData[locationName].ContainsKey(location) && Repository.ItemsData[locationName][location].ContainsKey(slotId))
			{
				return Repository.ItemsData[locationName][location][slotId];
			}
			return new InventoryItemData();
		}
		catch (Exception ex)
		{
			Log.Write("GetItemData Exception: " + ex.ToString());
			return new InventoryItemData();
		}
	}
}
