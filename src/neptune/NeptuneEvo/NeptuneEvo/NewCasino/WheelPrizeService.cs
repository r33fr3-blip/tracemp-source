using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

public static class WheelPrizeService
{
	public sealed class Reward
	{
		public int WheelSlot;

		public string Label = "";

		public string Kind = "";

		public int Count = 1;

		public ItemId ItemId;

		public string Data = "";

		public byte? F2CaseId;

		public string Model = "";
	}

	private static readonly nLog Log = new nLog("NewCasino.WheelPrizeService");

	private static readonly (ItemId ItemId, byte? CaseId, int Weight, int Min, int Max, bool Weapon, string Name)[] MysticPrizes = new (ItemId, byte?, int, int, int, bool, string)[8]
	{
		(ItemId.SniperAmmo, null, 30, 24, 48, false, "Патроны снайперские"),
		(ItemId.HeavySniper, null, 6, 1, 1, true, "Heavy Sniper"),
		(ItemId.ArmorPlate, null, 94, 2, 8, false, "Бронепластины"),
		(ItemId.Musket, null, 94, 1, 1, true, "Musket"),
		(ItemId.AssaultShotgun, null, 94, 1, 1, true, "Assault Shotgun"),
		(ItemId.SpecialCarbine, null, 94, 1, 1, true, "Special Carbine"),
		(ItemId.Debug, (byte)0, 94, 3, 5, false, "Обычный кейс"),
		(ItemId.Debug, (byte)1, 94, 1, 3, false, "Премиум кейс")
	};

	private static readonly string[] HatPrizeData = new string[4] { "77_0_1", "40_0_1", "22_0_1", "42_0_1" };

	private static readonly (ItemId ItemId, string Data)[] ClothesPrizeData = new (ItemId, string)[7]
	{
		(ItemId.Jewelry, "341_11_True"),
		(ItemId.Bag, "162_2_True"),
		(ItemId.Top, "1235_0_True"),
		(ItemId.Top, "1041_0_True"),
		(ItemId.Top, "938_1_True"),
		(ItemId.Leg, "463_0_True"),
		(ItemId.Feet, "190_0_True")
	};

	public static object[] GetPreview()
	{
		return new object[6]
		{
			new
			{
				kind = "vehicle",
				label = "Эксклюзивная машина",
				detail = (BusinessManager.GetVehInfoData(LuckyWheel.DailyPrizeVehicleModel)?.name ?? LuckyWheel.DailyPrizeVehicleModel),
				mainPrize = true
			},
			new
			{
				kind = "cash",
				label = "Игровая валюта",
				detail = "$20 000 000 — $80 000 000",
				mainPrize = false
			},
			new
			{
				kind = "tracecoins",
				label = "Trace Coins",
				detail = "2 000 — 10 000",
				mainPrize = false
			},
			new
			{
				kind = "item",
				label = "Предметы и кейсы",
				detail = string.Join(", ", MysticPrizes.Select(((ItemId ItemId, byte? CaseId, int Weight, int Min, int Max, bool Weapon, string Name) prize) => prize.Name)),
				mainPrize = false
			},
			new
			{
				kind = "clothes",
				label = "Одежда",
				detail = "1 предмет",
				mainPrize = false
			},
			new
			{
				kind = "exp",
				label = "Опыт",
				detail = "1 — 5",
				mainPrize = false
			}
		};
	}

	public static Reward Draw()
	{
		int num = CasinoSecureRandom.Next(0, 20);
		Reward reward = new Reward
		{
			WheelSlot = num
		};
		switch (num)
		{
		case 0:
		case 8:
		case 12:
		case 16:
			reward.Kind = "item";
			reward.Label = "Одежда";
			if (CasinoSecureRandom.Next(0, 100) < 75)
			{
				reward.ItemId = ItemId.Hat;
				reward.Data = HatPrizeData[CasinoSecureRandom.Next(0, HatPrizeData.Length)];
			}
			else
			{
				(reward.ItemId, reward.Data) = ClothesPrizeData[CasinoSecureRandom.Next(0, ClothesPrizeData.Length)];
			}
			break;
		case 1:
		case 5:
		case 9:
		case 13:
		case 17:
			reward.Kind = "exp";
			reward.Count = CasinoSecureRandom.Next(1, 6);
			reward.Label = $"Опыт в размере {reward.Count}";
			break;
		case 2:
		case 6:
		case 14:
		case 19:
			reward.Kind = "cash";
			reward.Count = CasinoSecureRandom.Next(20000000, 80000001);
			reward.Label = $"Игровая валюта в размере {reward.Count}";
			break;
		case 3:
		case 7:
		case 10:
		case 15:
			reward.Kind = "tracecoins";
			reward.Count = CasinoSecureRandom.Next(2000, 10001);
			reward.Label = $"TraceCoins в размере {reward.Count}";
			break;
		case 4:
		case 11:
		{
			int num2 = CasinoSecureRandom.Next(0, 600);
			(ItemId, byte?, int, int, int, bool, string)[] mysticPrizes = MysticPrizes;
			for (int i = 0; i < mysticPrizes.Length; i++)
			{
				(ItemId, byte?, int, int, int, bool, string) tuple = mysticPrizes[i];
				num2 -= tuple.Item3;
				if (num2 < 0)
				{
					reward.Kind = (tuple.Item2.HasValue ? "case" : "item");
					reward.ItemId = tuple.Item1;
					reward.F2CaseId = tuple.Item2;
					reward.Count = ((tuple.Item4 == tuple.Item5) ? tuple.Item4 : CasinoSecureRandom.Next(tuple.Item4, tuple.Item5 + 1));
					reward.Data = (tuple.Item6 ? $"{NeptuneEvo.BattlePass.Repository.GetSerial()}_{(CustomDamage.WeaponsHP.TryGetValue(tuple.Item1, out var value) ? value : 100)}" : "");
					reward.Label = ((reward.Count > 1) ? $"{tuple.Item7} x{reward.Count}" : tuple.Item7);
					break;
				}
			}
			break;
		}
		case 18:
		{
			reward.Kind = "item";
			reward.ItemId = ItemId.CarCoupon;
			string dailyPrizeVehicleModel = LuckyWheel.DailyPrizeVehicleModel;
			reward.Model = (string.IsNullOrWhiteSpace(dailyPrizeVehicleModel) ? "bolide" : dailyPrizeVehicleModel);
			reward.Data = reward.Model;
			reward.Label = "Эксклюзивная машина";
			break;
		}
		}
		return reward;
	}

	public static async Task<bool> GrantAsync(ExtPlayer player, int expectedUuid, Reward reward, string operationKey)
	{
		if (player == null || reward == null || reward.WheelSlot < 0 || reward.WheelSlot > 19 || reward.Count <= 0 || string.IsNullOrWhiteSpace(operationKey))
		{
			return false;
		}
		CharacterData character = await Trigger.RunOnMainThreadAsync(() => player.GetCharacterData(), "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelPrizeService.cs", 137).ConfigureAwait(continueOnCapturedContext: false);
		if (character == null || character.UUID != expectedUuid || expectedUuid <= 0)
		{
			return false;
		}
		int uuid = character.UUID;
		string payloadJson = JsonConvert.SerializeObject(new { uuid, reward });
		try
		{
			switch (reward.Kind)
			{
			case "cash":
				return await EconomyGrants.CreditCharacterAsync(operationKey, "luckywheel", "cash_prize", uuid, reward.Count, "luckywheel_cash", payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			case "tracecoins":
			{
				AccountData accountData = player.GetAccountData();
				if (accountData == null || accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue)
				{
					return false;
				}
				return await EconomyTraceCoins.TryApplyByAccountIdAsync(operationKey, "luckywheel", "tracecoins_prize", (int)accountData.AccountId, reward.Count, player, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
			}
			case "item":
				return (await InventoryDomainService.GrantWarehouseAsync(operationKey, "luckywheel_prize", uuid, new InventoryDomainService.WarehouseGrantLine[1]
				{
					new InventoryDomainService.WarehouseGrantLine
					{
						ItemId = reward.ItemId,
						Count = reward.Count,
						Data = reward.Data
					}
				}).ConfigureAwait(continueOnCapturedContext: false)).Ok;
			case "case":
				if (!reward.F2CaseId.HasValue || reward.Count > 255)
				{
					return false;
				}
				if (!(await NeptuneEvo.Character.Cases.Repository.AddByUuidIdempotentAsync(operationKey, uuid, reward.F2CaseId.Value, (byte)reward.Count, "luckywheel", "case_prize").ConfigureAwait(continueOnCapturedContext: false)).Item1)
				{
					return false;
				}
				return await NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(uuid, async () =>
				{
					bool result;
					await using (ServerBD db = ServerDb.OpenMain())
					{
						Cases cases = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Cases.Where((Cases c) => c.Uuid == uuid)).ConfigureAwait(continueOnCapturedContext: false);
						if (cases == null)
						{
							result = false;
						}
						else
						{
							Dictionary<byte, byte> cases2 = JsonConvert.DeserializeObject<Dictionary<byte, byte>>(cases.CasesColumn);
							if (cases2 == null)
							{
								result = false;
							}
							else
							{
								bool projected = false;
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (player.GetCharacterData() == character)
									{
										character.CasesData.Cases = cases2;
										NeptuneEvo.Character.Cases.Repository.Init(player, character.CasesData);
										projected = true;
									}
								}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelPrizeService.cs", 171).ConfigureAwait(continueOnCapturedContext: false);
								result = projected;
							}
						}
					}
					return result;
				}, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
			case "exp":
			{
				EconomyOpRow receipt = await EconomyOps.EnsureAsync(operationKey, "luckywheel", "exp_prize", payloadJson).ConfigureAwait(continueOnCapturedContext: false);
				if (receipt == null)
				{
					return false;
				}
				if (EconomyOps.IsTerminalSuccess(receipt.Status))
				{
					return true;
				}
				if (!(await EconomyOps.MarkStatusAsync(receipt.Id, "pending", "completed").ConfigureAwait(continueOnCapturedContext: false)))
				{
					return EconomyOps.IsTerminalSuccess((await EconomyOps.FindByKeyAsync(operationKey).ConfigureAwait(continueOnCapturedContext: false))?.Status ?? "");
				}
				bool applied = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() != character)
					{
						return false;
					}
					UpdateData.Exp(player, reward.Count);
					return true;
				}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\LuckyWheel\\WheelPrizeService.cs", 186).ConfigureAwait(continueOnCapturedContext: false);
				if (!applied)
				{
					await EconomyOps.MarkStatusAsync(receipt.Id, "completed", "pending").ConfigureAwait(continueOnCapturedContext: false);
				}
				return applied;
			}
			default:
				return false;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"GrantAsync key={operationKey} uuid={uuid}: {arg}");
			return false;
		}
	}
}
