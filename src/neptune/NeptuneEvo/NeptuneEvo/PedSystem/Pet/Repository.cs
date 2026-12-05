using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem.Pet.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.PedSystem.Pet;

internal class Repository
{
	private static int _moneyAttemptSeq;

	private static readonly nLog Log = new nLog("PedSystem.Pet");

	public static ConcurrentDictionary<ExtPed, PetData> PetsData = new ConcurrentDictionary<ExtPed, PetData>();

	private static List<uint> IsAttack = new List<uint> { 1462895032u, 2506301981u, 1318032802u, 882848737u, 1126154828u, 307287994u, 1682622302u, 3877461608u };

	public static Dictionary<int, PetShop> PetsShop = new Dictionary<int, PetShop>
	{
		{
			0,
			new PetShop(200000, isDonate: false, 1462895032u)
		},
		{
			1,
			new PetShop(42000, isDonate: true, 2506301981u)
		},
		{
			2,
			new PetShop(50000, isDonate: true, 1318032802u)
		},
		{
			3,
			new PetShop(500000, isDonate: false, 1125994524u)
		},
		{
			4,
			new PetShop(420000, isDonate: false, 1832265812u)
		},
		{
			5,
			new PetShop(800000, isDonate: false, 882848737u)
		},
		{
			6,
			new PetShop(1500000, isDonate: false, 1126154828u)
		},
		{
			7,
			new PetShop(15000, isDonate: true, 2910340283u)
		},
		{
			8,
			new PetShop(600000, isDonate: false, 2971380566u)
		},
		{
			9,
			new PetShop(1000000, isDonate: false, 3462393972u)
		},
		{
			10,
			new PetShop(3000000, isDonate: false, 307287994u)
		},
		{
			11,
			new PetShop(100000, isDonate: true, 3877461608u)
		},
		{
			12,
			new PetShop(750000, isDonate: false, 1682622302u)
		}
	};

	private static IReadOnlyDictionary<ItemId, int> PetFood = new Dictionary<ItemId, int>
	{
		{
			ItemId.Crisps,
			30
		},
		{
			ItemId.Pizza,
			70
		},
		{
			ItemId.Burger,
			50
		},
		{
			ItemId.PitStopToast,
			40
		},
		{
			ItemId.LegacyPitStopToast,
			40
		},
		{
			ItemId.Sandwich,
			45
		}
	};

	public static void LoadInGame()
	{
		Timers.Start("PetHealth", 480000, () =>
		{
			PetHealth();
		}, isnapitask: true);
		NeptuneEvo.PedSystem.Repository.CreateQuest("g_f_y_vagos_01", new Vector3(-201.7266, 6354.2974, 31.494427), -140.15651f, 0u, null, ColShapeEnums.PetShop, "~y~NPC~w~ Лара\nПродавец питомцев");
		Main.CreateBlip(new Main.BlipData(141, LangFunc.GetText(LangType.Ru, DataName.PetSeller), new Vector3(-201.7266, 6354.2974, 31.494427), 9, shortRange1: true));
	}

	private static void PetHealth()
	{
		foreach (ExtPed item in PetsData.Keys.ToList())
		{
			Damage(item, -1);
		}
	}

	[Interaction(ColShapeEnums.PetShop, false, false)]
	public static void PetShop(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null && player.GetCharacterData() != null)
		{
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else if (!Main.IHaveDemorgan(player, withsmg: true))
			{
				player.SelectQuest(new PlayerQuestModel("npc_petshop", 0, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, index, "npc_petshop", 0, 0, 0);
			}
		}
	}

	public static void OpenPetShop(ExtPlayer player)
	{
		if (player.GetSessionData() != null)
		{
			ClientEvents.client_petshop_open(player, EventJson.Of(PetsShop.Values.Select((PetShop p) => new ClientpetshopOpenA0Item
			{
				Price = p.Price,
				isDonate = p.isDonate,
				Ped = p.Ped
			}).ToList()));
		}
	}

	public static async Task<List<Pets>> LoadPlayerPet(ServerBD db, int uuid)
	{
		try
		{
			if (!FunctionsAccess.IsWorking("pet"))
			{
				return new List<Pets>();
			}
			return await LinqToDBAsyncCompatibility.ToListAsync(from p in db.Pet
				where p.InGame == false && p.OwnerUUID == uuid
				orderby p.AutoId descending
				select p);
		}
		catch (Exception ex)
		{
			Log.Write("LoadPlayerPet Exception: " + ex.ToString());
		}
		return new List<Pets>();
	}

	public static void InitPlayerPet(ExtPlayer player, List<Pets> pets)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			foreach (ExtPed item in (from p in PetsData
				where p.Value.OwnerUUID == characterData.UUID
				select p.Key).ToList())
			{
				item.Controller = player;
				string text = Main.GetSharedData(item, "petName", string.Empty) ?? string.Empty;
				item.SetSharedData("petName", $"{text} ({player.Value})");
				if (PetsData.TryGetValue(item, out PetData value))
				{
					item.SetSharedData("PET::OWNER", value.OwnerUUID);
				}
				ClientEvents.client_initPet(player, item, PetsData[item].Health, text);
			}
			foreach (Pets pet in pets)
			{
				if (pet.Health > 0)
				{
					Vector3 vector = JsonConvert.DeserializeObject<Vector3>(pet.Position);
					if (!(vector == null))
					{
						PetData petData = new PetData
						{
							AutoId = pet.AutoId,
							Name = pet.Name,
							OwnerUUID = pet.OwnerUUID,
							Model = (uint)pet.Model,
							Health = pet.Health,
							Death = pet.Death,
							InGame = false,
							Position = vector
						};
						CreatePed(player, petData);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadPlayerPet Exception: " + ex.ToString());
		}
	}

	public static void AttackPlayerToPlayer(ExtPlayer player, ExtPlayer target)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && target.IsCharacterData() && !(player == target))
		{
			ExtPed extPed = (from p in PetsData
				where p.Value.OwnerUUID == characterData.UUID
				select p.Key).FirstOrDefault();
			if (extPed != null && extPed.Exists && IsAttack.Contains(extPed.Model))
			{
				ClientEvents.client_pet_attack(player, target.Value);
			}
		}
	}

	public static void AttackPlayerToPet(ExtPed ped, ExtPlayer target)
	{
		if (PetsData.ContainsKey(ped) && target.IsCharacterData())
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(PetsData[ped].OwnerUUID);
			if (playerByUUID != null && playerByUUID != target && IsAttack.Contains(ped.Model))
			{
				ClientEvents.client_pet_attack(playerByUUID, target.Value);
			}
		}
	}

	public static void AttacPetToPet(ExtPed ped, ExtPed target)
	{
		if (PetsData.ContainsKey(ped) && PetsData.ContainsKey(target))
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(PetsData[ped].OwnerUUID);
			if (playerByUUID != null && ped != target && IsAttack.Contains(ped.Model))
			{
				ClientEvents.client_pet_attackPet(playerByUUID, target.Value);
			}
		}
	}

	public static void UnLoad(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		List<ExtPed> list = (from p in PetsData
			where p.Value.OwnerUUID == characterData.UUID
			select p.Key).ToList();
		if (list.Count <= 0)
		{
			return;
		}
		List<PetData> list2 = new List<PetData>();
		foreach (ExtPed item in list)
		{
			if (PetsData.ContainsKey(item))
			{
				PetData petData = PetsData[item];
				if (petData.InGame)
				{
					item.Controller = null;
					continue;
				}
				petData.Position = item.Position;
				petData.Rotation = item.Rotation;
				petData.Heading = item.Heading;
				petData.Dimension = item.Dimension;
				list2.Add(petData);
				item.Delete();
				PetsData.TryRemove(item, out PetData _);
			}
		}
		Save(list2);
	}

	private static void Save(List<PetData> ListSavePet)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				foreach (PetData petData in ListSavePet)
				{
					if (petData == null)
					{
						return;
					}
					await db.Pet.Where((Pets p) => p.AutoId == petData.AutoId).Set((Pets p) => p.Name, petData.Name).Set((Pets p) => p.Health, petData.Health)
						.Set((Pets p) => p.Death, petData.Death)
						.Set((Pets p) => p.Position, JsonConvert.SerializeObject(petData.Position))
						.Set((Pets p) => p.Heading, petData.Heading)
						.Set((Pets p) => p.Dimension, Convert.ToInt32(petData.Dimension))
						.UpdateAsync();
				}
			}
			catch (Exception ex)
			{
				Log.Write("Save Trigger.SetTask Exception: " + ex.ToString());
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 308) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("Repository admit rejected");
		}
	}

	public static void Damage(ExtPed ped, int amount)
	{
		if (!PetsData.ContainsKey(ped))
		{
			return;
		}
		PetData petData = PetsData[ped];
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(petData.OwnerUUID);
		SessionData sessionData = playerByUUID.GetSessionData();
		if (0 > amount && sessionData != null && sessionData.IsSafeZone)
		{
			return;
		}
		petData.Health += amount;
		if (petData.Health > 100)
		{
			petData.Health = 100;
		}
		if (petData.Health <= 0)
		{
			petData.Health = 0;
			petData.Death = DateTime.Now;
			Save(new List<PetData> { petData });
			ped.Delete();
			PetsData.TryRemove(ped, out PetData _);
			if (!(playerByUUID == null))
			{
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 911, LangFunc.GetText(LangType.Ru, DataName.PetDying), ServerTime.NowMsk);
			}
		}
		else if (playerByUUID != null)
		{
			ClientEvents.client_pet_health(playerByUUID, petData.Health);
		}
	}

	public static ExtPed GetPetToSpawn(int uuid, int autoId = -1)
	{
		return (from p in PetsData
			where p.Value.OwnerUUID == uuid && (autoId == -1 || autoId == p.Value.AutoId)
			select p.Key).FirstOrDefault();
	}

	private static ExtPed CreatePed(ExtPlayer player, PetData petData)
	{
		ExtPed extPed = (ExtPed)NAPI.Ped.CreatePed(petData.Model, petData.Position, petData.Heading, dynamic: true, invincible: true, frozen: false, controlLocked: false, 0u);
		extPed.SetSharedData("isPet", value: true);
		extPed.SetSharedData("petName", $"{petData.Name} ({player.Value})");
		extPed.SetSharedData("PET::OWNER", petData.OwnerUUID);
		extPed.Controller = player;
		ClientEvents.client_initPet(player, extPed, 100, petData.Name);
		PetsData.TryAdd(extPed, petData);
		return extPed;
	}

	private static void UnlockPetshopBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_petshop_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	public static async Task Create(ExtPlayer player, int index)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await Create(live, index);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 443) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			UnlockPetshopBuy(player);
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			UnlockPetshopBuy(player);
		}
		else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 5;
			try
			{
				PetShop pet = PetsShop[index];
				await using ServerBD db = ServerDb.OpenMain();
				if (await LinqToDBAsyncCompatibility.AnyAsync(db.Pet, (Pets p) => p.OwnerUUID == characterData.UUID))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHavePet), 5000);
					return;
				}
				if (!pet.isDonate && UpdateData.CanIChange(player, pet.Price, errortext: true) != byte.MaxValue)
				{
					return;
				}
				if (pet.isDonate && accountData.TraceCoins < pet.Price)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
					return;
				}
				string petBuyOp = null;
				bool charged;
				if (!pet.isDonate)
				{
					petBuyOp = EconomyOperationKeys.ForAttempt("pet", "buy", characterData.UUID, pet.Ped.ToString(), Interlocked.Increment(ref _moneyAttemptSeq).ToString());
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, petBuyOp, "pet", "buy", pet.Price, $"buyPet({pet.Ped})")))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						return;
					}
					charged = true;
					GameLog.Money($"player({characterData.UUID})", "buyPet", pet.Price, "buyPet(" + pet.Ped + ")");
				}
				else
				{
					if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -pet.Price, LangFunc.GetText(LangType.Ru, DataName.BoughtPet)).ConfigureAwait(continueOnCapturedContext: false)).Item1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
						return;
					}
					charged = true;
				}
				int autoId;
				try
				{
					autoId = await db.InsertWithInt32IdentityAsync(new Pets
					{
						Name = "",
						OwnerUUID = characterData.UUID,
						Model = pet.Ped,
						Death = DateTime.MinValue,
						Position = JsonConvert.SerializeObject(new Vector3()),
						Rotation = JsonConvert.SerializeObject(new Vector3()),
						Dimension = 0
					});
				}
				catch
				{
					if (charged)
					{
						if (pet.isDonate || petBuyOp == null)
						{
							await UpdateData.TraceCoinsTryApplyAsync(player, pet.Price, "refund_pet").ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							EconomyMoneyDebit.EnqueueRefund(petBuyOp, "pet", characterData.UUID, pet.Price, "buyPetRefund");
						}
					}
					throw;
				}
				int playerId = player.Value;
				int gen = player.SessionData?.SessionGeneration ?? 0;
				bool requireGen = player.SessionData != null;
				int ownerUuid = characterData.UUID;
				uint petModel = pet.Ped;
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							PetData petData = new PetData
							{
								AutoId = autoId,
								Name = "",
								OwnerUUID = ownerUuid,
								Model = petModel,
								Health = 100,
								Death = DateTime.MinValue,
								InGame = false,
								Position = player2.Position,
								Rotation = player2.Rotation
							};
							CreatePed(player2, petData);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("Create NAPI.Trigger.SetTask Exception: " + ex2.ToString());
					}
				}, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 545);
			}
			catch (Exception ex)
			{
				Log.Write("Create Trigger.SetTask Exception: " + ex.ToString());
			}
			finally
			{
				UnlockPetshopBuy(player);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 467) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static async Task RespawnPet(ExtPlayer player)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await RespawnPet(live);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RespawnPet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 589) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (!FunctionsAccess.IsWorking("pet"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			if (Enumerable.Count(PetsData, (KeyValuePair<ExtPed, PetData> p) => p.Value.OwnerUUID == characterData.UUID) > 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetIsOk), 5000);
			}
			else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 5;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					Pets pet = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Pet.Where((Pets p) => p.OwnerUUID == characterData.UUID && p.Health == 0));
					if (pet == null)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoPet), 5000);
						}, "RespawnPet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 629).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					int price = 777;
					string operationKey = $"pet:revive:{characterData.UUID}:{pet.AutoId}";
					if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "pet", "revive", price, "petRevive").ConfigureAwait(continueOnCapturedContext: false)))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}, "RespawnPet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 638).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 911, LangFunc.GetText(LangType.Ru, DataName.YouPetIsOk, price), ServerTime.NowMsk);
						Vector3 position = new Vector3(300.2901, -578.11456, 43.26088);
						PetData petData = new PetData
						{
							AutoId = pet.AutoId,
							Name = pet.Name,
							OwnerUUID = pet.OwnerUUID,
							Model = (uint)pet.Model,
							Health = 100,
							Death = DateTime.MinValue,
							InGame = false,
							Position = position
						};
						CreatePed(player, petData);
					}, "RespawnPet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 643).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception ex)
				{
					Log.Write("RespawnPet Trigger.SetTask Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RespawnPet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 617) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void AddBall(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			Commands.RPChat("do", player, "Питомец принёс мячик.");
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, ItemId.Ball, 1, send: false, "fastSlots") != 0)
			{
				NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.Ball);
			}
			else
			{
				NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "fastSlots", ItemId.Ball);
			}
		}
	}

	public static void OnToPos(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ExtPed petToSpawn = GetPetToSpawn(characterData.UUID);
				if (!(petToSpawn == null) && PetsData.ContainsKey(petToSpawn) && PetsData[petToSpawn].OwnerUUID == characterData.UUID)
				{
					petToSpawn.Position = (player.IsInVehicle ? player.Position.Around(4f) : player.Position);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnToPos Exception: " + ex.ToString());
		}
	}

	public static void OnSniff(ExtPlayer player, ExtPlayer target)
	{
		if (!player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = target.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		string key = $"char_{characterData.UUID}";
		if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(key))
		{
			foreach (string key2 in NeptuneEvo.Chars.Repository.ItemsData[key].Keys)
			{
				foreach (KeyValuePair<int, InventoryItemData> item in NeptuneEvo.Chars.Repository.ItemsData[key][key2])
				{
					if (key2 == "inventory" || key2 == "fastSlots")
					{
						InventoryItemData value = item.Value;
						if (Police.IllegalsItems.ContainsKey(value.ItemId))
						{
							Commands.RPChat("do", player, LangFunc.GetText(LangType.Ru, DataName.PetSniffed));
							return;
						}
					}
				}
			}
		}
		Commands.RPChat("do", player, LangFunc.GetText(LangType.Ru, DataName.PetSniffs, target.Name));
	}

	public static void OnUpdateDim(ExtPlayer player, uint dimension)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ExtPed petToSpawn = GetPetToSpawn(characterData.UUID);
				if (!(petToSpawn == null) && PetsData.ContainsKey(petToSpawn) && PetsData[petToSpawn].OwnerUUID == characterData.UUID)
				{
					petToSpawn.Dimension = dimension;
					petToSpawn.Position = player.Position;
					petToSpawn.Controller = player;
					ClientEvents.client_pet_unFreeze(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnUpdateDim Exception: " + ex.ToString());
		}
	}

	public static void OpenPetMenu(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка сессии. Попробуйте перезайти.", 5000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка персонажа. Данные недоступны.", 5000);
				return;
			}
			ExtPed petToSpawn = GetPetToSpawn(characterData.UUID);
			if (petToSpawn == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет активного питомца.", 5000);
				return;
			}
			if (!PetsData.ContainsKey(petToSpawn))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данные питомца повреждены или отсутствуют.", 5000);
				return;
			}
			if (PetsData[petToSpawn].OwnerUUID != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот питомец вам не принадлежит.", 5000);
				return;
			}
			sessionData.SelectPed = petToSpawn;
			Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.Name), LangFunc.GetText(LangType.Ru, DataName.InputPetName), 36, "make_ped_name");
		}
		catch (Exception arg)
		{
			Log.Write($"OpenPetMenu Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла внутренняя ошибка. Обратитесь к администратору.", 5000);
		}
	}

	public static void UpdateName(ExtPlayer player, ExtPed ped, string name)
	{
		try
		{
			if (ped == null || !PetsData.ContainsKey(ped))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				PetData petData = PetsData[ped];
				if (petData.OwnerUUID == characterData.UUID)
				{
					petData.Name = name;
					ped.SetSharedData("petName", $"{name} ({player.Value})");
					ClientEvents.client_pet_nameChange(player, name);
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetNameChanged, name), 5000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateName Exception: " + ex.ToString());
		}
	}

	public static void Sell(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка сессии. Попробуйте перезайти.", 5000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка персонажа. Данные недоступны.", 5000);
				return;
			}
			ExtPed petToSpawn = GetPetToSpawn(characterData.UUID);
			if (petToSpawn == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет активного питомца для продажи.", 5000);
				return;
			}
			if (!PetsData.ContainsKey(petToSpawn))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данные питомца не найдены или повреждены.", 5000);
				return;
			}
			PetData petData = PetsData[petToSpawn];
			if (petData.OwnerUUID != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете продать чужого питомца.", 5000);
				return;
			}
			PetShop petShop = PetsShop.Values.FirstOrDefault((PetShop p) => p.Ped == petData.Model);
			if (petShop == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот тип питомца нельзя продать.", 5000);
				return;
			}
			sessionData.SelectPed = petToSpawn;
			if (petShop.isDonate)
			{
				Trigger.OpenConfirmDialog(player, "sell_pet", LangFunc.GetText(LangType.Ru, DataName.PetSellRb, Wallet.Format(petShop.Price / 2)));
			}
			else
			{
				Trigger.OpenConfirmDialog(player, "sell_pet", LangFunc.GetText(LangType.Ru, DataName.PetSellMoney, Wallet.Format(petShop.Price / 2)));
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Sell Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Произошла внутренняя ошибка при попытке продажи питомца.", 5000);
		}
	}

	public static void ConfirmSell(ExtPlayer player, ExtPed ped)
	{
		try
		{
			if (ped == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Питомец не найден.", 5000);
				return;
			}
			if (!PetsData.ContainsKey(ped))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данные питомца отсутствуют или повреждены.", 5000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка данных персонажа.", 5000);
				return;
			}
			if (player.GetAccountData() == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка данных аккаунта.", 5000);
				return;
			}
			PetData petData = PetsData[ped];
			if (petData.OwnerUUID != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот питомец вам не принадлежит.", 5000);
				return;
			}
			PetShop petShop = (from p in PetsShop
				where p.Value.Ped == petData.Model
				select p.Value).FirstOrDefault();
			if (petShop == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот питомец не подлежит продаже.", 5000);
				return;
			}
			if (!PetsData.TryRemove(ped, out PetData _))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данные питомца отсутствуют или повреждены.", 5000);
				return;
			}
			int autoId = petData.AutoId;
			int sellPrice = Convert.ToInt32(petShop.Price / 2);
			bool isDonate = petShop.isDonate;
			string petName = petShop.Ped.ToString();
			ped.Delete();
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			int ownerUuid = characterData.UUID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					if (await db.Pet.Where((Pets p) => p.AutoId == autoId).DeleteAsync() <= 0)
					{
						Log.Write($"ConfirmSell DB delete missed AutoId={autoId}");
						return;
					}
					bool flag = isDonate;
					if (flag)
					{
						flag = !(await UpdateData.TraceCoinsTryApplyAsync(player, sellPrice, LangFunc.GetText(LangType.Ru, DataName.PetSell)).ConfigureAwait(continueOnCapturedContext: false)).Item1;
					}
					if (flag)
					{
						Log.Write($"ConfirmSell TraceCoins credit failed AutoId={autoId}");
						return;
					}
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
							{
								if (!isDonate)
								{
									GameLog.Money($"player({ownerUuid})", "sellPet", sellPrice, "sellPet(" + petName + ")");
									EconomyGrants.EnqueueCharacterCredit($"pet:sell:{ownerUuid}:{autoId}", "pet", "sell", ownerUuid, sellPrice, "sellPet(" + petName + ")");
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetGivenMoney, sellPrice), 5000);
								}
								else
								{
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetGivenRb, sellPrice), 5000);
								}
							}
						}
						catch (Exception arg3)
						{
							Log.Write($"ConfirmSell credit Exception: {arg3}");
						}
					}, "ConfirmSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 997);
				}
				catch (Exception arg2)
				{
					Log.Write($"ConfirmSell Task Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfirmSell", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 977) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ConfirmSell Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось завершить продажу питомца. Обратитесь к администратору.", 5000);
		}
	}

	public static void SetEat(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка сессии. Попробуйте перезайти.", 5000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка данных персонажа.", 5000);
				return;
			}
			ExtPed ped = GetPetToSpawn(characterData.UUID);
			if (ped == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет активного питомца.", 5000);
				return;
			}
			if (!PetsData.ContainsKey(ped))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Данные питомца повреждены.", 5000);
				return;
			}
			PetData petData = PetsData[ped];
			if (petData.OwnerUUID != characterData.UUID)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это не ваш питомец.", 5000);
				return;
			}
			if (ped.Position.DistanceTo(player.Position) > 3f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetTooFar), 5000);
				return;
			}
			if (petData.Health >= 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PetNoHungry), 5000);
				return;
			}
			ItemStruct itemStruct = null;
			foreach (ItemId key in PetFood.Keys)
			{
				itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "inventory", key);
				if (itemStruct != null)
				{
					break;
				}
			}
			if (itemStruct == null || itemStruct.Item == null || itemStruct.Index == -1 || !PetFood.ContainsKey(itemStruct.Item.ItemId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoFood), 5000);
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextEat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantDoThisNow), 3000);
				return;
			}
			int eatData = PetFood[itemStruct.Item.ItemId];
			sessionData.TimingsData.NextEat = DateTime.Now.AddSeconds(10.0);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Chars.Repository.RemoveIndexAsync(player, itemStruct.Location ?? string.Empty, itemStruct.Index).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetEat", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 1118) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			sessionData.ActiveWeap = new ItemStruct("", -1, null);
			Controller.SyncFromFastSlots(player);
			Trigger.PlayAnimation(player, "timetable@gardener@lawnmow@", "base", 39);
			switch (itemStruct.Item.ItemId)
			{
			case ItemId.Burger:
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Burger);
				break;
			case ItemId.PitStopToast:
			case ItemId.LegacyPitStopToast:
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Sandwich);
				break;
			case ItemId.Pizza:
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Pizza);
				break;
			case ItemId.Sandwich:
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Sandwich);
				break;
			case ItemId.Crisps:
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Crisps);
				break;
			}
			int timerPlayerId = player.Value;
			int timerGeneration = sessionData.SessionGeneration;
			ItemId eatItemId = itemStruct.Item.ItemId;
			bool eatGender = characterData.Gender;
			Timers.StartOnce(5000, () =>
			{
				try
				{
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2) && player2.IsCharacterData())
					{
						switch (eatItemId)
						{
						case ItemId.Burger:
							Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Burger);
							break;
						case ItemId.PitStopToast:
						case ItemId.LegacyPitStopToast:
							Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Sandwich);
							break;
						case ItemId.Pizza:
							Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Pizza);
							break;
						case ItemId.Sandwich:
							Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Sandwich);
							break;
						case ItemId.Crisps:
							Attachments.RemoveAttachment(player2, Attachments.AttachmentsName.Crisps);
							break;
						}
						Trigger.StopAnimation(player2);
						player2.Position.Z += 1.12f;
						Damage(ped, eatData);
						Commands.RPChat("sme", player2, "покормил" + (eatGender ? "" : "а") + " " + LangFunc.GetText(LangType.Ru, DataName.Pets));
					}
				}
				catch (Exception arg2)
				{
					Log.Write($"SetEat Timer Exception: {arg2}");
				}
			}, isnapitask: true, "SetEat", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\PedSystem\\Pet\\Repository.cs", 1151);
		}
		catch (Exception arg)
		{
			Log.Write($"SetEat Exception: {arg}");
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось покормить питомца. Попробуйте позже.", 5000);
		}
	}
}
