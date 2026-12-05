using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Animations;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Chars.WeaponAttachments;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.EternalFactions.Arrest;
using NeptuneEvo.Fractions.EternalFactions.Wanted;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Inventory.Crafting;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Jobs;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using NeptuneEvo.VehicleModel;
using NeptuneEvo.World.ActivityWar;
using Newtonsoft.Json;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Selecting : Script
{
	public class ObjData
	{
		public string? Type { get; set; } = "NONE";

		public bool PickedTemp { get; set; }

		public int Id { get; set; }

		public InventoryItemData Item { get; set; } = new InventoryItemData();

		public string? DeleteTimer { get; set; }

		public GTANetworkAPI.Object? entity { get; set; }

		public ExtPlayer? Player { get; set; }
	}

	internal class SearchObject
	{
		public string? Name { get; set; }

		public List<string>? Weapons { get; set; }

		public List<string>? Items { get; set; }
	}

	private static readonly nLog Log = new nLog("Core.Selecting");

	private const float ReviveMaxDistance = 5f;

	public static ConcurrentDictionary<int, ObjData> Objects = new ConcurrentDictionary<int, ObjData>();

	public static readonly int DeleteTime = 1800000;

	private static readonly HashSet<int> RestrictedFractions = new HashSet<int> { 14, 7, 18, 6, 9, 8, 15 };

	private static int _cashTransferTicketSeq;

	private const string AcceptCashTransferPrefix = "AcceptCashTransfer:";

	public static object? Where { get; internal set; }

	public static void DeleteObject(int entityid)
	{
		try
		{
			if (Objects.ContainsKey(entityid))
			{
				ObjData objData = Objects[entityid];
				if (objData.DeleteTimer != null)
				{
					Timers.Stop(objData.DeleteTimer);
					objData.DeleteTimer = null;
				}
				if (objData.entity != null && Main.SafeEntityExists(objData.entity))
				{
					objData.entity.Delete();
				}
				Objects.TryRemove(entityid, out ObjData _);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteObject Exception: " + ex.ToString());
		}
	}

	public static ObjData? FindObjectByID(int entityid)
	{
		try
		{
			if (!Objects.ContainsKey(entityid))
			{
				return null;
			}
			return Objects[entityid];
		}
		catch (Exception ex)
		{
			Log.Write("FindObjectByID Exception: " + ex.ToString());
			return null;
		}
	}

	[CustomEvent("oSelected")]
	public static void objectSelected(ExtPlayer player, string entityidString)
	{
		if (!InboundArgs.oSelectedArgs.TryParse(new object[1] { entityidString }, out var dto, out var _))
		{
			return;
		}
		entityidString = dto.A0;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1 || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || sessionData.AntiAnimDown || !characterData.IsAlive || !int.TryParse(entityidString?.ToString(), out var entityid))
			{
				return;
			}
			ObjData odata = FindObjectByID(entityid);
			if (odata == null || odata.entity == null || !odata.entity.Exists)
			{
				return;
			}
			if (odata.entity.Position.DistanceTo(player.Position) >= 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 1500);
			}
			else
			{
				if (odata.PickedTemp)
				{
					return;
				}
				string objType = odata.Type ?? "NONE";
				switch (objType)
				{
				case "WeaponSafe":
				case "SubjectSafe":
				case "ClothesSafe":
				case "BurglarProofSafe":
					if (!FunctionsAccess.IsWorking("lockpick"))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
					}
					else
					{
						if (characterData.InsideHouseID == -1)
						{
							break;
						}
						int houseID = characterData.InsideHouseID;
						House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseID);
						if (house == null)
						{
							break;
						}
						if (!house.IsOwner(player) && (!house.Roommates.ContainsKey(characterData.UUID) || !house.Roommates[characterData.UUID].isFurniture) && characterData.AdminLVL < 6)
						{
							ItemStruct lockpick = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Lockpick);
							int count = (lockpick?.Item?.Count).GetValueOrDefault();
							if (count == 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickNeedForHijackMebel), 3000);
								break;
							}
							if (objType == "BurglarProofSafe")
							{
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SafeCantHijacked), 5000);
								break;
							}
							FractionMemberData fractionMemberData = player.GetFractionMemberData();
							if (fractionMemberData != null)
							{
								FractionsType fractionsType = NeptuneEvo.Fractions.Manager.FractionTypes[fractionMemberData.Id];
								if ((uint)fractionsType <= 1u || fractionsType == FractionsType.Bikers)
								{
									if (fractionMemberData.Rank < 3)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackFrom3Rank), 3000);
										break;
									}
								}
								else if (!player.IsOrganizationAccess(RankToAccess.OrgCrime))
								{
									break;
								}
							}
							if (house.ItemsGot <= 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelEmpty), 3000);
							}
							else
							{
								if (sessionData.IsHicjacking)
								{
									break;
								}
								sessionData.IsHicjacking = true;
								Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartHijackMebel), 5000);
								Trigger.PlayAnimation(player, "amb@code_human_wander_texting@male@base", "static", 39);
								Main.OnAntiAnim(player);
								ClientEvents.fullblockMove(player, true);
								ClientEvents.freeze(player, true);
								int hijackPlayerId = player.Value;
								int hijackGen = sessionData.SessionGeneration;
								Timers.StartOnce(10000, () =>
								{
									Trigger.SetMainTask(() =>
									{
										try
										{
											if (Trigger.TryResolvePlayer(hijackPlayerId, hijackGen, requireGeneration: true, out ExtPlayer player3) && player3.IsCharacterData())
											{
												SessionData sessionData2 = player3.GetSessionData();
												if (sessionData2 != null && sessionData2.IsHicjacking)
												{
													CharacterData liveCharacter = player3.GetCharacterData();
													if (liveCharacter != null)
													{
														Trigger.StopAnimation(player3);
														Main.OffAntiAnim(player3);
														ClientEvents.fullblockMove(player3, false);
														ClientEvents.freeze(player3, false);
														sessionData2.IsHicjacking = false;
														odata = FindObjectByID(entityid);
														if (odata == null || odata.entity == null || !Main.SafeEntityExists(odata.entity) || odata.entity.Position.DistanceTo(player3.Position) >= 10f)
														{
															Notify.Send(player3, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelTooFar), 3000);
														}
														else
														{
															lockpick = NeptuneEvo.Chars.Repository.isItem(player3, "inventory", ItemId.Lockpick);
															count = (lockpick?.Item?.Count).GetValueOrDefault();
															if (count == 0)
															{
																Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickNeedForHijackMebel), 3000);
															}
															else
															{
																house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == liveCharacter.InsideHouseID);
																if (house == null)
																{
																	Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotInHouse), 3000);
																}
																else if (house.ItemsGot <= 0)
																{
																	Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelEmpty), 3000);
																}
																else
																{
																	NeptuneEvo.Chars.Repository.Remove(player3, $"char_{liveCharacter.UUID}", "inventory", ItemId.Lockpick);
																	int num = ThreadSafeRandom.Next(0, 100);
																	switch (objType)
																	{
																	case "WeaponSafe":
																		if (num < 20)
																		{
																			HouseHiJackItem(player3, house, 0, odata.Id.ToString());
																			player3.AddTableScore(TableTaskId.Item29);
																		}
																		else
																		{
																			Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickBroken), 3000);
																		}
																		break;
																	case "SubjectSafe":
																		if (num < 30)
																		{
																			HouseHiJackItem(player3, house, 1, odata.Id.ToString());
																			player3.AddTableScore(TableTaskId.Item29);
																		}
																		else
																		{
																			Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickBroken), 3000);
																		}
																		break;
																	case "ClothesSafe":
																		if (num < 50)
																		{
																			HouseHiJackItem(player3, house, 2, odata.Id.ToString());
																			player3.AddTableScore(TableTaskId.Item29);
																		}
																		else
																		{
																			Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickBroken), 3000);
																		}
																		break;
																	default:
																		Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LickpickError), 3000);
																		break;
																	}
																}
															}
														}
													}
												}
											}
										}
										catch (Exception ex2)
										{
											Log.Write("objectSelected Task Exception: " + ex2.ToString());
										}
									}, "objectSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 200);
								}, isnapitask: true, "objectSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 200);
							}
						}
						else
						{
							ExtPlayer player2 = player;
							string name = $"furniture_{house.ID}";
							string id = odata.Id.ToString();
							int otherId;
							if (objType == "WeaponSafe" || objType == "BurglarProofSafe")
							{
								otherId = 2;
							}
							else
							{
								otherId = ((objType == "SubjectSafe") ? 3 : 4);
							}
							NeptuneEvo.Chars.Repository.LoadOtherItemsData(player2, name, id, otherId, (objType == "BurglarProofSafe") ? 50 : NeptuneEvo.Chars.Repository.InventoryMaxSlots["furniture"]);
						}
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("objectSelected Exception: " + ex.ToString());
		}
	}

	public static void HouseHiJackItem(ExtPlayer player, House house, byte typesafe, string id)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || house == null || house.ID != characterData.InsideHouseID)
			{
				return;
			}
			lock (house)
			{
				if (house.ItemsGot <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MebelEmpty), 3000);
					return;
				}
				house.ItemsGot--;
			}
			string text = $"furniture_{house.ID}_{id}";
			if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(text))
			{
				List<InventoryItemData> list = new List<InventoryItemData>();
				foreach (ConcurrentDictionary<int, InventoryItemData> value in NeptuneEvo.Chars.Repository.ItemsData[text].Values)
				{
					foreach (KeyValuePair<int, InventoryItemData> item in value)
					{
						if (item.Value.ItemId != ItemId.Debug && item.Value.ItemId != ItemId.GasCan)
						{
							list.Add(item.Value);
						}
					}
				}
				InventoryItemData inventoryItemData = null;
				if (list.Count >= 1 && ThreadSafeRandom.Next(0, 5) == 0)
				{
					if (list.Count == 1)
					{
						inventoryItemData = list[0];
					}
					else
					{
						int num = ThreadSafeRandom.Next(0, list.Count);
						if (num < list.Count)
						{
							inventoryItemData = list[num];
						}
					}
				}
				if (inventoryItemData != null && !NeptuneEvo.Chars.Repository.TryDropSlotFrom(player, text, "furniture", inventoryItemData.Index, inventoryItemData))
				{
					inventoryItemData = null;
				}
				switch (typesafe)
				{
				case 0:
					GameLog.Money("system", $"player({characterData.UUID})", 1200L, $"hijackWeaponSafe({house.ID})");
					EconomyGrants.EnqueueCharacterCredit($"house:hijackSafe:{characterData.UUID}:h{house.ID}:t0", "house", "hijack_safe", characterData.UUID, 1200L, $"hijackWeaponSafe({house.ID})");
					if (inventoryItemData != null)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackWeaponSafeW), 5000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackWeaponSafe), 5000);
					}
					break;
				case 1:
					GameLog.Money("system", $"player({characterData.UUID})", 900L, $"hijackSubjectSafe({house.ID})");
					EconomyGrants.EnqueueCharacterCredit($"house:hijackSafe:{characterData.UUID}:h{house.ID}:t1", "house", "hijack_safe", characterData.UUID, 900L, $"hijackSubjectSafe({house.ID})");
					if (inventoryItemData != null)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackItemSafeW), 5000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackItemSafe), 5000);
					}
					break;
				case 2:
					GameLog.Money("system", $"player({characterData.UUID})", 600L, $"hijackClothesSafe({house.ID})");
					EconomyGrants.EnqueueCharacterCredit($"house:hijackSafe:{characterData.UUID}:h{house.ID}:t2", "house", "hijack_safe", characterData.UUID, 600L, $"hijackClothesSafe({house.ID})");
					if (inventoryItemData != null)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackClothesSafeW), 5000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SuccHijackClothesSafe), 5000);
					}
					break;
				default:
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackError, house.ID), 5000);
					break;
				}
			}
			else
			{
				GameLog.Money("system", $"player({characterData.UUID})", 600L, $"hijackEmptySafe({house.ID})");
				EconomyGrants.EnqueueCharacterCredit($"house:hijackSafe:{characterData.UUID}:h{house.ID}:empty", "house", "hijack_safe", characterData.UUID, 600L, $"hijackEmptySafe({house.ID})");
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackEmptyMebel), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("HouseHiJackItem Exception: " + ex.ToString());
		}
	}

	[CustomEvent("beltSelected")]
	public static void BeltSelected(ExtPlayer player, bool toggle)
	{
		if (!InboundArgs.beltSelectedArgs.TryParse(new object[1] { toggle }, out var dto, out var _))
		{
			return;
		}
		toggle = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!toggle)
				{
					Commands.RPChat("sme", player, "пристегнул" + (characterData.Gender ? "" : "а") + " ремень безопасности");
				}
				else
				{
					Commands.RPChat("sme", player, "отстегнул" + (characterData.Gender ? "" : "а") + " ремень безопасности");
				}
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 86);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BeltSelected Exception: " + ex.ToString());
		}
	}

	[CustomEvent("vehicleSelected")]
	public static void vehicleSelected(ExtPlayer player, ExtVehicle vehicle, int index)
	{
		if (!InboundArgs.vehicleSelectedArgs.TryParse(new object[2] { vehicle, index }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		index = dto.A1;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || Main.IHaveDemorgan(player) || VehicleManager.IsVehicleDeath(vehicle))
			{
				return;
			}
			if (vehicle == null || player.Position.DistanceTo(vehicle.Position) > (float)(player.IsInVehicle ? 15 : 5))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarTooFar), 3000);
				return;
			}
			VehicleLocalData vehicleLocalData;
			switch (index)
			{
			case 0:
				if (characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1)
				{
					break;
				}
				if (!VehicleManager.canAccessByNumber(player, vehicle.NumberPlate) && characterData.AdminLVL <= 9)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
				}
				else if (VehicleStreaming.GetDoorState(vehicle, DoorId.DoorHood) == DoorState.DoorClosed)
				{
					if (VehicleStreaming.GetLockState(vehicle))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCapotClosedCar), 3000);
						break;
					}
					VehicleStreaming.SetDoorState(vehicle, DoorId.DoorHood, DoorState.DoorOpen);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 87);
				}
				else
				{
					VehicleStreaming.SetDoorState(vehicle, DoorId.DoorHood, DoorState.DoorClosed);
				}
				break;
			case 1:
			{
				if (characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1)
				{
					break;
				}
				if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false) && !CraftToolService.CanAccessCargo(player, vehicle) && !MaterialCarryService.CanOpenCargo(player, vehicle) && VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorClosed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Багажник загруженной матовозки недоступен до разгрузки на складе", 3000);
					break;
				}
				if (VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorOpen)
				{
					Commands.RPChat("sme", player, "закрыл" + (characterData.Gender ? "" : "а") + " багажник");
					VehicleStreaming.SetDoorState(vehicle, DoorId.DoorTrunk, DoorState.DoorClosed);
					NeptuneEvo.Chars.Repository.ItemsAllClose(VehicleManager.GetVehicleToInventory(vehicle.NumberPlate));
					NeptuneEvo.Chars.Repository.ClearVehicleBagInUse(vehicle);
					break;
				}
				int fractionId = player.GetFractionId();
				VehicleLocalData vehicleLocalData2 = vehicle.GetVehicleLocalData();
				if (vehicleLocalData2 == null)
				{
					break;
				}
				if (vehicleLocalData2.Access == VehicleAccess.Personal || vehicleLocalData2.Access == VehicleAccess.Garage)
				{
					if (!VehicleManager.canAccessByNumber(player, vehicle.NumberPlate) && characterData.AdminLVL <= 9)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
						break;
					}
				}
				else if (vehicleLocalData2.Access == VehicleAccess.Fraction && vehicleLocalData2.Fraction != fractionId && !CraftToolService.CanAccessCargo(player, vehicle))
				{
					if (!Configs.IsFractionPolic(fractionId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBagazhnikCar), 3000);
						break;
					}
				}
				else if (vehicleLocalData2.Access == VehicleAccess.Organization && !CraftToolService.CanAccessCargo(player, vehicle))
				{
					OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
					if (organizationMemberData == null || vehicleLocalData2.Fraction != organizationMemberData.Id)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBagazhnikCar), 3000);
						break;
					}
					if (vehicleLocalData2.MinRank > organizationMemberData.Rank)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoAccessToVeh), 3000);
						break;
					}
				}
				else if (vehicleLocalData2.Access == VehicleAccess.Admin && characterData.AdminLVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoKeysFromVeh), 3000);
					break;
				}
				VehicleStreaming.SetDoorState(vehicle, DoorId.DoorTrunk, DoorState.DoorOpen);
				Commands.RPChat("sme", player, "открыл" + (characterData.Gender ? "" : "а") + " багажник");
				break;
			}
			case 2:
				VehicleManager.ChangeVehicleDoors(player, vehicle);
				break;
			case 3:
			{
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null || characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1)
				{
					break;
				}
				if (vehicle.Class == 13 || (vehicleLocalData.Access != VehicleAccess.Garage && vehicleLocalData.Access != VehicleAccess.Personal && vehicleLocalData.Access != VehicleAccess.Fraction && vehicleLocalData.Access != VehicleAccess.Organization && vehicleLocalData.Access != VehicleAccess.OrganizationGarage && vehicleLocalData.Access != VehicleAccess.VZH))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehNoInventory), 3000);
					break;
				}
				if (characterData.AdminLVL <= 9 && VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorClosed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBagazhnikCarClosed), 3000);
					break;
				}
				string numberPlate2 = vehicle.NumberPlate;
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber3 = VehicleManager.GetVehicleToNumber(numberPlate2);
				if (vehicleToNumber3 != null && vehicleToNumber3.Health == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarDead), 3000);
					break;
				}
				if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false) && !CraftToolService.CanAccessCargo(player, vehicle) && !MaterialCarryService.CanOpenCargo(player, vehicle))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет доступа к содержимому грузового транспорта", 3000);
					break;
				}
				FractionData fractionData = player.GetFractionData();
				if (vehicleLocalData.LoaderMats != null && fractionData != null && RestrictedFractions.Contains(fractionData.Id) && !CraftToolService.CanAccessCargo(player, vehicle) && !MaterialCarryService.CanOpenCargo(player, vehicle))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не доступно!", 3000);
					break;
				}
				string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicleToNumber3?.SqlId ?? 0);
				if (vehicleToNumber3 == null)
				{
					vehicleToInventory = VehicleManager.GetVehicleToInventory(numberPlate2);
				}
				if (!NeptuneEvo.Chars.Repository.TryClaimVehicleBag(player, vehicle, vehicleToInventory))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OtherUsingBagazh), 3000);
					break;
				}
				bool isArmyCar = vehicleLocalData.Fraction == 14;
				NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "vehicle", (vehicleToNumber3 != null) ? vehicleToNumber3.SqlId.ToString() : numberPlate2, 1, vMain.GetMaxSlots(vehicle), "", isArmyCar);
				break;
			}
			case 5:
				Ticket.OpenTicket(player, vehicle);
				break;
			case 6:
			{
				if (CraftToolService.TryStartCargoLock(player, vehicle))
				{
					break;
				}
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					break;
				}
				FractionMemberData fractionMemberData = player.GetFractionMemberData();
				if (fractionMemberData != null)
				{
					FractionsType fractionsType = NeptuneEvo.Fractions.Manager.FractionTypes[fractionMemberData.Id];
					if ((uint)fractionsType <= 1u || fractionsType == FractionsType.Bikers)
					{
						if (fractionMemberData.Rank < 3)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackBagazh3Rank), 3000);
							break;
						}
					}
					else if (!player.IsOrganizationAccess(RankToAccess.OrgCrime))
					{
						break;
					}
				}
				if (characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1 || sessionData.IsHicjacking)
				{
					break;
				}
				if (!vehicle.HasData("Hijacking") && vehicleLocalData.Access != VehicleAccess.DeliveryGang && vehicleLocalData.Access != VehicleAccess.DeliveryMafia && vehicleLocalData.Access != VehicleAccess.DeliveryBike && vehicleLocalData.Access != VehicleAccess.VZH && sessionData.InsideSafeZone != -1)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackSafeZone), 3000);
					break;
				}
				if (vehicleLocalData.Access != VehicleAccess.Personal && vehicleLocalData.Access != VehicleAccess.Fraction && vehicleLocalData.Access != VehicleAccess.Organization && vehicleLocalData.Access != VehicleAccess.DeliveryGang && vehicleLocalData.Access != VehicleAccess.DeliveryMafia && vehicleLocalData.Access != VehicleAccess.DeliveryBike && vehicleLocalData.Access != VehicleAccess.VZH)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VehEmptyBagazh), 3000);
					break;
				}
				if (!FunctionsAccess.IsWorking("lockpick"))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
					break;
				}
				if ((NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.Lockpick)?.Item?.Count).GetValueOrDefault() == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HijackBagazhWithLockpickOnly), 7000);
					break;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(vehicle.NumberPlate);
				if (vehicleToNumber2 != null)
				{
					if (vehicleToNumber2.OwnerUuid == characterData.UUID)
					{
						break;
					}
					if (vehicleToNumber2.HijackTime > DateTime.Now)
					{
						TimeSpan timeSpan = vehicleToNumber2.HijackTime - DateTime.Now;
						int num = (int)timeSpan.TotalHours;
						int minutes = timeSpan.Minutes;
						string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Этот транспорт недавно взламывали, попробуйте позже! (" + text + ")", 5000);
						break;
					}
				}
				else if (vehicleLocalData.VehHijackTime > DateTime.Now)
				{
					TimeSpan timeSpan2 = vehicleLocalData.VehHijackTime - DateTime.Now;
					int num2 = (int)timeSpan2.TotalHours;
					int minutes2 = timeSpan2.Minutes;
					string text2 = ((num2 > 0) ? $"через {num2} ч. {minutes2} мин." : $"через {minutes2} мин.");
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Этот транспорт недавно взламывали, попробуйте позже! (" + text2 + ")", 5000);
					break;
				}
				sessionData.IsHicjacking = true;
				sessionData.HijackingVehicle = vehicle;
				NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", ItemId.Lockpick);
				CallPoliceHijack(player, 1, Convert.ToString(vehicle.Value));
				Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
				Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.breakingbagazhnik));
				ClientEvents.fullblockMove(player, true);
				ClientEvents.freeze(player, true);
				ClientEvents.Client_LockBreak_Open(player);
				break;
			}
			case 7:
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null || characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1 || player.IsInVehicle || sessionData.AntiAnimDown)
				{
					break;
				}
				if (player.Position.DistanceTo(vehicle.Position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarTooFar), 5000);
				}
				else if (sessionData.ActiveWeap.Item != null)
				{
					if (sessionData.ActiveWeap.Index == -1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWrench), 2000);
						break;
					}
					InventoryItemData Item = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
					if (Item.ItemId == ItemId.Debug)
					{
						sessionData.ActiveWeap = new ItemStruct("", -1, null);
						NeptuneEvo.Chars.WeaponAttachments.Controller.SyncFromFastSlots(player);
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWrench), 2000);
					}
					else if (Item.ItemId == ItemId.Wrench)
					{
						player.Rotation = new Vector3(player.Rotation.X, player.Rotation.Y, player.Rotation.Z - 180f);
						ClientEvents.blockMove(player, true);
						Main.OnAntiAnim(player);
						Trigger.PlayAnimation(player, "anim@amb@garage@chassis_repair@", "base_amy_skater_01", 39);
						Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartRepairing, vehicle.NumberPlate), 5000);
						int repairPlayerId = player.Value;
						int repairGen = sessionData.SessionGeneration;
						Timers.StartOnce(15000, () =>
						{
							Trigger.SetMainTask(() =>
							{
								try
								{
									if (Trigger.TryResolvePlayer(repairPlayerId, repairGen, requireGeneration: true, out ExtPlayer live) && live.IsCharacterData())
									{
										SessionData sessionData2 = live.GetSessionData();
										if (sessionData2 != null)
										{
											Main.OffAntiAnim(live);
											ClientEvents.blockMove(live, false);
											Trigger.StopAnimation(live);
											TeleportDetectMonitor.SetEntityPositionWithReset(live, live.Position + new Vector3(0.0, 0.0, 0.2));
											if (vehicle == null || vehicleLocalData == null || live.Position.DistanceTo(vehicle.Position) > 3f)
											{
												Notify.Send(live, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarTooFar), 3000);
											}
											else if (sessionData2.ActiveWeap.Item != null && sessionData2.ActiveWeap.Index != -1)
											{
												Item = NeptuneEvo.Chars.Repository.GetItemData(live, "fastSlots", sessionData2.ActiveWeap.Index);
												if (Item.ItemId != ItemId.Wrench)
												{
													Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWrench), 2000);
												}
												else
												{
													VehicleManager.RepairCar(vehicle);
													ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
													if (extVehicle != null && extVehicle.Exists)
													{
														VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(extVehicle);
													}
													else
													{
														TeleportDetectMonitor.ArmServerTeleport(live);
													}
													NAPI.Entity.SetEntityPosition(vehicle, vehicle.Position + new Vector3(0f, 0f, 0.5f));
													NAPI.Entity.SetEntityRotation(vehicle, new Vector3(0f, 0f, vehicle.Rotation.Z));
													if (extVehicle != null && extVehicle.Exists)
													{
														VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle);
													}
													ItemStruct ItemStruct = sessionData2.ActiveWeap;
													if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
													{
														await NeptuneEvo.Chars.Repository.RemoveIndexAsync(live, "fastSlots", ItemStruct.Index).ConfigureAwait(continueOnCapturedContext: false);
													}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 760) != TaskQueueAdmitResult.Accepted)
													{
														Log.Write("Selecting admit rejected");
													}
													Notify.Send(live, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SucRepair), 3000);
													NeptuneEvo.BattlePass.Repository.UpdateReward(live, 12);
													NeptuneEvo.BattlePass.Repository.UpdateReward(live, 191);
												}
											}
										}
									}
								}
								catch (Exception ex2)
								{
									Log.Write("vehicleSelected Task #2 Exception: " + ex2.ToString());
								}
							}, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 722);
						}, isnapitask: true, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 722);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWrench), 2000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustWrench), 2000);
				}
				break;
			case 9:
				MaterialCargoTransfer.Transfer(player, vehicle);
				break;
			case 10:
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData != null && characterData.DemorganTime < 1 && characterData.ArrestTime < 1 && !(sessionData.Following != null) && !(sessionData.CarryPlayer != null) && !(sessionData.Follower != null) && UpdateData.GetPlayerDimension(player) == 0)
				{
					if (sessionData.CuffedData.Cuffed)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
						break;
					}
					if (vehicleLocalData.AttachToPlayer != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyInBagazh), 3000);
						break;
					}
					if (VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorClosed)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhClosed), 3000);
						break;
					}
					sessionData.AttachToVehicle = vehicle;
					vehicleLocalData.AttachToPlayer = player;
					ClientEvents.client_vehicle_trunk_attachPlayerInRange(player.Position, 250f, player.Value, vehicle.Value);
					Trigger.PlayAnimation(player, "timetable@floyd@cryingonbed@base", "base", 33);
					player.SetSharedData("AttachToVehicle", vehicle.Value);
					ClientEvents.setPocketEnabled(player, true);
					Commands.RPChat("sme", player, "залез" + (characterData.Gender ? "" : "ла") + " в багажник");
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 88);
				}
				break;
			case 11:
			{
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null || characterData.DemorganTime >= 1 || characterData.ArrestTime >= 1)
				{
					break;
				}
				if (vehicleLocalData.AttachToPlayer == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NobodyInBagazh), 3000);
					break;
				}
				if (VehicleStreaming.GetDoorState(vehicle, DoorId.DoorTrunk) == DoorState.DoorClosed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhClosed), 3000);
					break;
				}
				ExtPlayer attachToPlayer = vehicleLocalData.AttachToPlayer;
				if (attachToPlayer.IsCharacterData() && ForceDetachFromTrunk(attachToPlayer, vehicle))
				{
					Commands.RPChat("sme", player, "вытащил" + (characterData.Gender ? "" : "а") + " " + attachToPlayer.Name + " из багажника");
				}
				break;
			}
			case 12:
			{
				vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					break;
				}
				string numberPlate = vehicleLocalData.NumberPlate;
				if (VehicleManager.NeedsVehicleLoadByNumber(numberPlate) && Trigger.IsOnMainThread)
				{
					string hopNumber = numberPlate;
					ExtVehicle hopVehicle = vehicle;
					if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
					{
						await VehicleManager.EnsureVehicleLoadedAsync(hopNumber).ConfigureAwait(continueOnCapturedContext: false);
						Trigger.SetMainTask(() =>
						{
							vehicleSelected(live, hopVehicle, 12);
						}, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 847);
					}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 844) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					break;
				}
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
				if (vehicleToNumber == null || vehicleToNumber.OwnerUuid != characterData.UUID)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Сменить можно только на своем авто", 3000);
					break;
				}
				if (sessionData.ActiveWeap.Item == null || sessionData.ActiveWeap.Index == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В руках должен быть номерной знак", 2000);
					break;
				}
				InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "fastSlots", sessionData.ActiveWeap.Index);
				if (itemData.ItemId != ItemId.VehicleNumber)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В руках должен быть номерной знак", 2000);
					break;
				}
				if (itemData.Data == null || itemData.Data.Length == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В руках должен быть номерной знак", 2000);
					break;
				}
				string data = itemData.Data;
				itemData.Data = numberPlate;
				NeptuneEvo.Chars.Repository.SetItemData(player, "fastSlots", sessionData.ActiveWeap.Index, itemData, send: true);
				NAPI.Vehicle.SetVehicleNumberPlate(vehicle, data);
				vehicleToNumber.Number = data;
				VehicleManager.RenameVehicle(numberPlate, vehicleToNumber);
				NeptuneEvo.VehicleData.LocalData.Repository.Delete(vehicleLocalData.Access, numberPlate);
				if (NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.TryGetValue(vehicleLocalData.Access, out ConcurrentDictionary<string, ExtVehicle> value))
				{
					value[data] = vehicle;
				}
				vehicleLocalData.NumberPlate = data;
				VehicleManager.SaveNumber(data);
				Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
				Commands.RPChat("sme", player, "меняет номера");
				ClientEvents.fullblockMove(player, true);
				ClientEvents.freeze(player, true);
				int platePlayerId = player.Value;
				int plateGen = sessionData.SessionGeneration;
				Timers.StartOnce(3500, () =>
				{
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryResolvePlayer(platePlayerId, plateGen, requireGeneration: true, out ExtPlayer player2) && player2.IsCharacterData())
						{
							Trigger.StopAnimation(player2);
							ClientEvents.fullblockMove(player2, false);
							ClientEvents.freeze(player2, false);
						}
					}, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 905);
				}, isnapitask: true, "vehicleSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 905);
				break;
			}
			case 4:
			case 8:
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Write("vehicleSelected Exception: " + ex.ToString());
		}
	}

	[CustomEvent("vehicleFractionSelected")]
	public static void vehicleFractionSelected(ExtPlayer player, ExtVehicle vehicle, string action)
	{
		if (!InboundArgs.vehicleFractionSelectedArgs.TryParse(new object[2] { vehicle, action }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		action = dto.A1;
		try
		{
			if (player == null || vehicle == null || string.IsNullOrEmpty(action))
			{
				return;
			}
			if (action == "check_vin")
			{
				PoliceInteractionService.CheckVin(player, vehicle);
			}
			else if (action == "confiscate_items")
			{
				PoliceEvidenceService.ConfiscateStolen(player, vehicle);
			}
			else
			{
				if (action != "evacuate" || player.GetSessionData() == null)
				{
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return;
				}
				if (player.Position.DistanceTo(vehicle.Position) > 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CarTooFar), 3000);
					return;
				}
				if (!Configs.IsFractionPolic(player.GetFractionId()))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Доступно только для гос фракций", 3000);
					return;
				}
				VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
				if (vehicleLocalData == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Транспорт не найден", 3000);
				}
				else if (vehicleLocalData.Occupants.Count > 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В транспорте находятся игроки", 3000);
				}
				else
				{
					if (Hijacking.TryReturnVehicle(player, vehicle))
					{
						return;
					}
					if (!CarDelivery.TryClaimDeliveryPayout(vehicleLocalData, new VehicleAccess[3]
					{
						VehicleAccess.DeliveryGang,
						VehicleAccess.DeliveryMafia,
						VehicleAccess.DeliveryBike
					}, out ExtPlayer whosVeh))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот транспорт не может быть эвакуирован", 3000);
						return;
					}
					if (whosVeh != null)
					{
						SessionData sessionData = whosVeh.GetSessionData();
						if (sessionData != null)
						{
							sessionData.DeliveryData.Vehicle = null;
						}
					}
					VehicleStreaming.DeleteVehicle(vehicle);
					EconomyGrants.EnqueueCharacterCredit($"crime:evacuateCar:{characterData.UUID}:v{vehicle.Value}", "crime", "evacuate_car", characterData.UUID, 45000000L, "evacuateCar");
					GameLog.Money("server", $"player({characterData.UUID})", 45000000L, "evacuateCar");
					FractionData fractionData = player.GetFractionData();
					if (fractionData != null)
					{
						lock (NeptuneEvo.Fractions.Manager.GetStockLock(fractionData.Id))
						{
							fractionData.Money += 5000000L;
						}
						GameLog.Money("server", $"frac({fractionData.Id})", 5000000L, "evacuateCar");
					}
					ClientEvents.remove_blip_delivery(player);
					foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
					{
						FractionMemberData fractionMemberData = player2.GetFractionMemberData();
						if (fractionMemberData != null && (fractionMemberData.Id == 7 || fractionMemberData.Id == 18 || fractionMemberData.Id == 9))
						{
							ClientEvents.remove_blip_delivery(player2);
						}
					}
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы эвакуировали машину", 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("vehicleFractionSelected Exception: " + ex.ToString());
		}
	}

	public static void onPlayerDisconnectedhandler(ExtPlayer player)
	{
		try
		{
			Police.ClearPoliceCall(player);
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDisconnectedhandler Exception: " + ex.ToString());
		}
	}

	public static string GetColorName(Color color)
	{
		return GetColorNameFromHex(ColorToHex(color));
	}

	public static string ColorToHex(Color color)
	{
		return $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";
	}

	public static string GetColorNameFromHex(string hexColor)
	{
		string result = "Неизвестный цвет";
		switch (hexColor.ToUpper())
		{
		case "#000000":
			result = "Черный";
			break;
		case "#FFFFFF":
			result = "Белый";
			break;
		case "#FF0000":
			result = "Красный";
			break;
		case "#00FF00":
			result = "Зеленый";
			break;
		case "#0000FF":
			result = "Синий";
			break;
		case "#FFFF00":
			result = "Желтый";
			break;
		case "#FF00FF":
			result = "Фиолетовый";
			break;
		case "#00FFFF":
			result = "Голубой";
			break;
		case "#800000":
			result = "Темно-красный";
			break;
		case "#808080":
			result = "Серый";
			break;
		}
		return result;
	}

	public static void CallPoliceHijack(ExtPlayer player, byte type, string vnumber, int signalHouseId = -1)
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
			onPlayerDisconnectedhandler(player);
			ExtBlip extBlip = (ExtBlip)NAPI.Blip.CreateBlip(0, player.Position, 1f, 70, "", 0, 0f, shortRange: true, 0, 0u);
			if (type == 0)
			{
				int num = ((signalHouseId >= 0) ? signalHouseId : CustomColShape.GetStandingHouseId(player));
				NeptuneEvo.Fractions.Manager.sendFractionMessage(7, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SignalHouse, num), inChat: true);
				NeptuneEvo.Fractions.Manager.sendFractionMessage(18, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SignalHouse, num), inChat: true);
				NeptuneEvo.Fractions.Manager.sendFractionMessage(9, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SignalHouse, num), inChat: true);
				extBlip.Name = $"Сигнализация дома {num}";
				extBlip.Transparency = 0;
				if (num != -1)
				{
					if (Police.PoliceHouseCalls.ContainsKey(num))
					{
						Blip blip = Police.PoliceHouseCalls[num];
						if (blip != null && blip.Exists)
						{
							blip.Delete();
						}
					}
					Police.PoliceHouseCalls[num] = extBlip;
				}
				ExtPlayer player2 = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(vnumber));
				if (player2.IsCharacterData())
				{
					Notify.Send(player2, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHouseSignal), 5000);
				}
				try
				{
					House house = HouseManager.GetHouse(vnumber);
					if (house != null && house.Roommates.Count > 0)
					{
						foreach (ExtPlayer player4 in NeptuneEvo.Character.Repository.GetPlayers())
						{
							if (player4.IsCharacterData())
							{
								CharacterData characterData2 = player4.GetCharacterData();
								if (characterData2 != null && house.Roommates.ContainsKey(characterData2.UUID))
								{
									Notify.Send(player4, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHouseSignal), 5000);
								}
							}
						}
					}
				}
				catch (Exception ex)
				{
					Log.Write("RoommatesNotify Exception: " + ex.ToString());
				}
				if (player.HasSharedData("IS_MASK") && !Main.GetSharedData(player, "IS_MASK", defaultValue: false) && (characterData.WantedLVL == null || characterData.WantedLVL.Level < 5))
				{
					Police.setPlayerWantedLevel(player, new WantedLevel(5, LangFunc.GetText(LangType.Ru, DataName.Police), DateTime.Now, LangFunc.GetText(LangType.Ru, DataName.ReasonHijackHouse)));
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SignalSrabotalWanted), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SignalSrabotal), 1000);
				}
			}
			else
			{
				Vector3 position = player.Position;
				ExtVehicle extVehicle = null;
				float num2 = float.MaxValue;
				foreach (ExtVehicle item in Entities.Vehicles.All.OfType<ExtVehicle>())
				{
					float num3 = item.Position.DistanceTo(position);
					if (num3 < num2)
					{
						num2 = num3;
						extVehicle = item;
					}
				}
				if (extVehicle != null)
				{
					string format = "Сработало сигнализация транспортного средства вот полная информация:\nНомер: " + extVehicle.NumberPlate + "\nМодель: " + extVehicle.DisplayName + "\nОсновной цвет: " + GetColorName(extVehicle.CustomPrimaryColor) + "\n, Номер вызова по котрому можно найти расположение т/c - /pd: " + vnumber + "\n";
					NeptuneEvo.Fractions.Manager.sendFractionMessage(7, "!{#F08080}[F] " + LangFunc.GetText(format), inChat: true);
					NeptuneEvo.Fractions.Manager.sendFractionMessage(9, "!{#F08080}[F] " + LangFunc.GetText(format), inChat: true);
					NeptuneEvo.Fractions.Manager.sendFractionMessage(18, "!{#F08080}[F] " + LangFunc.GetText(format), inChat: true);
				}
				extBlip.Name = "Сигнализация машины " + vnumber;
				extBlip.Transparency = 0;
				if (int.TryParse(vnumber?.ToString(), out var result))
				{
					if (Police.PoliceCarsCalls.ContainsKey(result))
					{
						Blip blip2 = Police.PoliceCarsCalls[result];
						if (blip2 != null && blip2.Exists)
						{
							blip2.Delete();
						}
					}
					Police.PoliceCarsCalls[result] = extBlip;
				}
				ItemStruct itemStruct = NeptuneEvo.Chars.Repository.isItem(player, "accessories", ItemId.Mask);
				if ((itemStruct == null || itemStruct.Item == null || !NeptuneEvo.Chars.Repository.IsDisguiseMask(characterData.Gender, itemStruct.Item)) && (!player.HasSharedData("IS_MASK") || (player.HasSharedData("IS_MASK") && !Main.GetSharedData(player, "IS_MASK", defaultValue: false))) && (characterData.WantedLVL == null || characterData.WantedLVL.Level < 5))
				{
					Police.setPlayerWantedLevel(player, new WantedLevel(5, LangFunc.GetText(LangType.Ru, DataName.Police), DateTime.Now, LangFunc.GetText(LangType.Ru, DataName.ReasonHijackVeh)));
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SignalSrabotalWanted), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SignalSrabotal), 1000);
				}
			}
			int hijackAlarmPlayerId = player.Value;
			int hijackAlarmGen = player.SessionData?.SessionGeneration ?? 0;
			bool hijackAlarmRequireGen = player.SessionData != null;
			Timers.StartOnce(60000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(hijackAlarmPlayerId, hijackAlarmGen, hijackAlarmRequireGen, out ExtPlayer player3))
						{
							onPlayerDisconnectedhandler(player3);
						}
					}
					catch (Exception ex3)
					{
						Log.Write("CallPoliceHijack Task Exception: " + ex3.ToString());
					}
				}, "CallPoliceHijack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 1223);
			}, isnapitask: true, "CallPoliceHijack", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 1223);
		}
		catch (Exception ex2)
		{
			Log.Write("CallPoliceHijack Exception: " + ex2.ToString());
		}
	}

	public static bool ForceDetachFromTrunk(ExtPlayer target, ExtVehicle? vehicle = null, bool placeAtTrunk = true, bool clientIsDeath = true, string? logReason = null)
	{
		try
		{
			if (target == null || !target.Exists)
			{
				return false;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (vehicle == null || !vehicle.Exists)
			{
				vehicle = sessionData.AttachToVehicle;
			}
			if (vehicle == null)
			{
				return false;
			}
			VehicleLocalData vehicleLocalData = (vehicle.Exists ? vehicle.GetVehicleLocalData() : null);
			if (vehicleLocalData != null && vehicleLocalData.AttachToPlayer == target)
			{
				vehicleLocalData.AttachToPlayer = null;
			}
			sessionData.AttachToVehicle = null;
			int value = (vehicle.Exists ? vehicle.Value : 0);
			ClientEvents.client_vehicle_trunk_detachPlayerInRange(target.Position, 250f, target.Value, value, clientIsDeath);
			Trigger.StopAnimation(target);
			target.ResetSharedData("AttachToVehicle");
			ClientEvents.setPocketEnabled(target, false);
			if (placeAtTrunk && vehicle.Exists)
			{
				Vector3 position = SafeMain.XYInFrontOfPoint(vehicle.Position, vehicle.Rotation.Z, -3f);
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(target, position, vehicle.Dimension, instancedFullVoiceAndRadioReset: false);
			}
			else
			{
				TeleportDetectMonitor.ResetAfterServerTeleport(target);
				AnticheatTac.NotifyMarkLegit(target);
			}
			if (!string.IsNullOrEmpty(logReason))
			{
				Log.Write($"trunkForceDetach uuid={target.GetUUID()} reason={logReason}");
			}
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"ForceDetachFromTrunk Exception: {arg}");
			return false;
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void onPlayerDeathHandler(ExtPlayer player, ExtPlayer entityKiller, uint weapon)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.IsCharacterData() && sessionData.AttachToVehicle != null)
			{
				ForceDetachFromTrunk(player, null, placeAtTrunk: false, clientIsDeath: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("onPlayerDeathHandler Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicle.detachPlayer")]
	public static void DetachPlayer(ExtPlayer player)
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
			ExtVehicle attachToVehicle = sessionData.AttachToVehicle;
			if (attachToVehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = attachToVehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				if (vehicleLocalData.AttachToPlayer == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NobodyInBagazh), 3000);
					return;
				}
				if (VehicleStreaming.GetDoorState(attachToVehicle, DoorId.DoorTrunk) == DoorState.DoorClosed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhClosed), 3000);
					return;
				}
			}
			if (ForceDetachFromTrunk(player, attachToVehicle))
			{
				Commands.RPChat("sme", player, "вылез" + (characterData.Gender ? "" : "ла") + " из багажника");
			}
		}
		catch (Exception ex)
		{
			Log.Write("DetachPlayer Exception: " + ex.ToString());
		}
	}

	[CustomEvent("pSelected")]
	public static void playerSelected(ExtPlayer player, ExtPlayer target, string action)
	{
		if (!InboundArgs.pSelectedArgs.TryParse(new object[2] { target, action }, out var dto, out var _))
		{
			return;
		}
		Entity entity = dto.A0 as Entity;
		if (entity == null)
		{
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			return;
		}
		target = extPlayer;
		if (target == null)
		{
			return;
		}
		action = dto.A1;
		SessionData sessionData;
		CharacterData characterData;
		string soundId;
		try
		{
			if (player == null || target == null || string.IsNullOrEmpty(action))
			{
				return;
			}
			sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData targetSessionData = target.GetSessionData();
			if (targetSessionData == null)
			{
				return;
			}
			CharacterData targetCharacterData = target.GetCharacterData();
			if (targetCharacterData == null)
			{
				return;
			}
			ItemId itemId = ItemId.Debug;
			bool flag = action.StartsWith("medical_", StringComparison.Ordinal);
			if (flag)
			{
				if (!int.TryParse(action.Substring(8), out var result) || !MedicalItemService.CanHealTarget((ItemId)result))
				{
					return;
				}
				itemId = (ItemId)result;
			}
			float num = (((flag || action == "heal" || action == "epinephrine" || action == "defibrillator") && (targetSessionData.DeathData.IsDying || targetSessionData.DeathData.InDeath)) ? 5f : 3f);
			if (action != "incar" && action != "pull" && player.Position.DistanceTo(target.Position) > num)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (characterData.DemorganTime >= 1 || targetCharacterData.DemorganTime >= 1)
				{
					return;
				}
				if (NeptuneEvo.World.ActivityWar.Manager.IsCapturing(target))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя взаимодействовать с игроком, который захватывает точку", 3000);
					return;
				}
				sessionData.SelectData.SelectedPlayer = target;
				if (flag)
				{
					playerHealTarget(player, target, itemId);
				}
				else
				{
					if (action == null)
					{
						return;
					}
					switch (action.Length)
					{
					case 9:
						switch (action[0])
						{
						case 'w':
							if (action == "wantedLvl")
							{
								NeptuneEvo.Fractions.EternalFactions.Wanted.Controller.Open(player, target);
							}
							break;
						case 'h':
							if (action == "handshake" && !player.IsInVehicle)
							{
								playerHandshakeTarget(player, target);
							}
							break;
						case 'g':
							if (action == "givemoney")
							{
								if (characterData.LVL < 1)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.flvltotransact), 3000);
									break;
								}
								if (!FunctionsAccess.IsWorking("transfer"))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
									break;
								}
								ClearCashTransferPending(sessionData);
								Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.GiveMoney), LangFunc.GetText(LangType.Ru, DataName.SumBucks), 6, "player_givemoney");
							}
							break;
						case 'О':
							if (action == "Отпустить" && !player.IsInVehicle)
							{
								if (targetSessionData.Following == null)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNoFollowing), 3000);
								}
								else if (sessionData.Follower != target)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyFollowing), 3000);
								}
								else
								{
									FractionCommands.unFollow(player, target);
								}
							}
							break;
						case 'o':
							if (action == "offerheal")
							{
								if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
								}
								else
								{
									Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.OfferHeal), LangFunc.GetText(LangType.Ru, DataName.SumBucks), 6, "player_heal");
								}
							}
							break;
						case 's':
							if (action == "sellhouse")
							{
								PropertySellHelper.BeginHouseSell(player, target);
							}
							break;
						}
						break;
					case 6:
						switch (action[0])
						{
						case 'a':
							if (action == "arrest")
							{
								NeptuneEvo.Fractions.EternalFactions.Arrest.Controller.Open(player, target);
							}
							break;
						case 's':
						{
							if (!(action == "search") || player.IsInVehicle)
							{
								break;
							}
							FractionMemberData fractionMemberData = player.GetFractionMemberData();
							if (fractionMemberData == null)
							{
								break;
							}
							if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[fractionMemberData.Id] == FractionsType.Gov)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
								break;
							}
							switch (fractionMemberData.Id)
							{
							case 6:
								switch (fractionMemberData.Rank)
								{
								default:
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
									return;
								case 4:
								case 7:
								case 10:
								case 13:
								case 16:
									break;
								}
								break;
							case 14:
								if (fractionMemberData.Rank <= 9)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoDostup), 3000);
									return;
								}
								break;
							}
							if (!targetSessionData.CuffedData.Cuffed)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
								break;
							}
							Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SearchingTarget), target);
							player.AddTableScore(TableTaskId.Item13);
							List<string> list = new List<string>();
							List<string> list2 = new List<string>();
							string key = $"char_{targetCharacterData.UUID}";
							if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(key))
							{
								foreach (ConcurrentDictionary<int, InventoryItemData> value in NeptuneEvo.Chars.Repository.ItemsData[key].Values)
								{
									foreach (KeyValuePair<int, InventoryItemData> item3 in value)
									{
										ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[item3.Value.ItemId];
										if (item3.Value.ItemId != ItemId.Debug && (itemsInfo.functionType != newItemType.Clothes || item3.Value.ItemId == ItemId.Bag))
										{
											if (itemsInfo.functionType == newItemType.Weapons)
											{
												list2.Add(itemsInfo.Name + " " + item3.Value.Data);
											}
											else if (item3.Value.ItemId != ItemId.Bag)
											{
												list.Add($"{itemsInfo.Name} x{item3.Value.Count}");
											}
										}
									}
								}
							}
							int num6 = NeptuneEvo.Chars.Repository.isBackpackItemsData(target);
							if (num6 != 0 && NeptuneEvo.Chars.Repository.ItemsData.ContainsKey($"backpack_{num6}") && NeptuneEvo.Chars.Repository.ItemsData[$"backpack_{num6}"].ContainsKey("backpack"))
							{
								foreach (KeyValuePair<int, InventoryItemData> item4 in NeptuneEvo.Chars.Repository.ItemsData[$"backpack_{num6}"]["backpack"])
								{
									ItemsInfo itemsInfo = NeptuneEvo.Chars.Repository.ItemsInfo[item4.Value.ItemId];
									if (item4.Value.ItemId != ItemId.Debug && itemsInfo.functionType != newItemType.Clothes)
									{
										if (itemsInfo.functionType == newItemType.Weapons)
										{
											list2.Add(LangFunc.GetText(LangType.Ru, DataName.inabag, itemsInfo.Name, item4.Value.Data));
										}
										else
										{
											list.Add(LangFunc.GetText(LangType.Ru, DataName.inabag, itemsInfo.Name, item4.Value.Count));
										}
									}
								}
							}
							SearchObject searchObject = new SearchObject();
							searchObject.Name = target.Name.Replace('_', ' ');
							searchObject.Weapons = list2;
							searchObject.Items = list;
							ClientEvents.newPassport(player, target, targetCharacterData.UUID);
							ClientEvents.bsearchOpen(player, EventJson.Of(EventJson.From<BsearchOpenA0Payload>(searchObject)));
							break;
						}
						case 'p':
							if (action == "pocket" && !player.IsInVehicle && !GovCrimeRestrictions.NotifyIfBlocked(player))
							{
								FractionCommands.playerChangePocket(player, target);
							}
							break;
						case 't':
							if (!(action == "ticket"))
							{
								if (action == "tinter" && !player.IsInVehicle)
								{
									Animations.playerInteractionTarget(player, target);
									NeptuneEvo.BattlePass.Repository.UpdateReward(player, 56);
								}
							}
							else
							{
								if (player.IsInVehicle)
								{
									break;
								}
								if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
									break;
								}
								sessionData.TicketsData.Target = target;
								if (!Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.SendTicket), LangFunc.GetText(LangType.Ru, DataName.Sum0to1000), 4, "player_ticketsum"))
								{
									sessionData.TicketsData = new TicketsData();
								}
								else
								{
									player.AddTableScore(TableTaskId.Item9);
								}
							}
							break;
						case 'v':
							if (action == "vmuted")
							{
								TriggerVoiceChange(player, target);
							}
							break;
						}
						break;
					case 8:
						switch (action[0])
						{
						case 'l':
							if (action == "leadaway" && !player.IsInVehicle)
							{
								FractionCommands.targetFollowPlayer(player, target);
							}
							break;
						case 'r':
							if (action == "roommate")
							{
								HouseManager.InviteToRoom(player, target);
							}
							break;
						case 't':
							if (action == "takemask" && !player.IsInVehicle)
							{
								FractionCommands.playerTakeoffMask(player, target);
							}
							break;
						}
						break;
					case 5:
						switch (action[0])
						{
						case 'i':
							if (action == "incar")
							{
								FractionCommands.playerInCar(player, target);
							}
							break;
						case 's':
						{
							if (!(action == "shave") || player.IsInVehicle)
							{
								break;
							}
							ItemStruct shaverItem = NeptuneEvo.Chars.Repository.isItem(player, "inventory", ItemId.shaver);
							if (shaverItem?.Item == null || shaverItem.Item.Count == 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет бритвы.", 3000);
								break;
							}
							InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(player, "accessories", 1);
							if (itemData == null || itemData.ItemId != ItemId.Mask)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для использования машинки для бритья необходима маска.", 3000);
							}
							else if (characterData.AdminLVL >= 1 && characterData.AdminLVL < 11)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Администраторы не могут использовать машинку для бритья.", 3000);
							}
							else
							{
								if (targetCharacterData == null)
								{
									break;
								}
								if (targetCharacterData.AdminLVL >= 1)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя побрить администратора.", 3000);
									break;
								}
								bool gender = targetCharacterData.Gender;
								if (CosmeticItemService.HasStyling(target))
								{
									CosmeticItemService.TryBlockShavingAsync(player, target, shaverItem.Location ?? "inventory", shaverItem.Index, shaverItem.Item);
									break;
								}
								CuffedData cuffedData = targetSessionData.CuffedData;
								if (!cuffedData.Cuffed || (!cuffedData.CuffedByMafia && !cuffedData.CuffedByCop))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок, которого вы пытаетесь подстричь, должен быть в наручниках или стяжках.", 3000);
									break;
								}
								DateTime lastHairChangeTime = targetSessionData.LastHairChangeTime;
								if (lastHairChangeTime == DateTime.MinValue && targetCharacterData != null)
								{
									lastHairChangeTime = targetCharacterData.LastHairChangeTime;
									targetSessionData.LastHairChangeTime = lastHairChangeTime;
								}
								TimeSpan timeSpan = DateTime.Now - lastHairChangeTime;
								if (timeSpan.TotalSeconds < 10800.0)
								{
									int num3 = 10800 - (int)timeSpan.TotalSeconds;
									int num4 = num3 / 3600;
									int num5 = num3 % 3600 / 60;
									Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Игрок недавно менял прическу. Подождите {num4}ч {num5}м.", 3000);
									break;
								}
								PlayerCustomization targetCustom = target.GetCustomization();
								if (targetCustom == null || targetCustom.Hair == null)
								{
									break;
								}
								if (gender)
								{
									if (targetCustom.Hair.Hair == 84)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже и так побрит.", 3000);
										break;
									}
								}
								else if (targetCustom.Hair.Hair == 0)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок уже и так лысый.", 3000);
									break;
								}
								Attachments.AddAttachment(player, Attachments.AttachmentsName.HairClipper);
								string url = "https://cdn.trace-rp.com/cloud/sound/inventory/shaving.ogg";
								soundId = NeptuneEvo.Audio.Controller.CreateSound(player, SoundType.Player, url, 50);
								Trigger.PlayTimedUseAnimation(player, "misshair_shop@hair_dressers", "keeper_idle_a", 1, 3000, () =>
								{
									try
									{
										FinishShaver();
										if (player.IsCharacterData() && target.IsCharacterData() && player.GetCharacterData() == characterData && player.GetSessionData() == sessionData && target.GetCharacterData() == targetCharacterData && target.GetSessionData() == targetSessionData)
										{
											CharacterData cbTargetCharacter = target.GetCharacterData();
											if (cbTargetCharacter != null)
											{
												if (CosmeticItemService.HasStyling(target))
												{
													CosmeticItemService.TryBlockShavingAsync(player, target, shaverItem.Location ?? "inventory", shaverItem.Index, shaverItem.Item);
												}
												else
												{
													CosmeticItemService.UseShaverAsync(player, target, shaverItem.Location ?? "inventory", shaverItem.Index, shaverItem.Item, () =>
													{
														if (targetCustom.Hair != null)
														{
															int color = targetCustom.Hair.Color;
															int highlightColor = targetCustom.Hair.HighlightColor;
															int hair = (cbTargetCharacter.Gender ? 84 : 0);
															targetCustom.Hair = new HairData(hair, color, highlightColor);
															ClothesComponents.SetSpecialClothes(target, 2, targetCustom.Hair.Hair, 0);
															ClothesComponents.UpdateClothes(target);
															DateTime now = DateTime.Now;
															targetSessionData.LastHairChangeTime = now;
															cbTargetCharacter.LastHairChangeTime = now;
															string hairJson = JsonConvert.SerializeObject(targetCustom.Hair);
															int hairUuid = cbTargetCharacter.UUID;
															Trigger.SetDefaultTask((CancellationToken ct) =>
															{
																using MySqlCommand mySqlCommand = new MySqlCommand
																{
																	CommandText = "UPDATE `characters` SET `hair` = @val0 WHERE `uuid` = @val1"
																};
																mySqlCommand.Parameters.AddWithValue("@val0", hairJson);
																mySqlCommand.Parameters.AddWithValue("@val1", hairUuid);
																MySQL.Query(mySqlCommand);
																return Task.CompletedTask;
															}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerSelected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 1622);
															Commands.RPChat("sme", player, "подстриг налысо человека");
															Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы постригли игрока " + target.Name + " налысо.", 3000);
															Notify.Send(target, NotifyType.Alert, NotifyPosition.BottomCenter, "Вас побрили налысо!", 3000);
														}
													});
												}
											}
										}
									}
									catch (Exception ex2)
									{
										Log.Write("Shave Task Exception: " + ex2.ToString());
									}
								}, null, skipPlayIfInVehicle: true, FinishShaver);
							}
							break;
						}
						case 'o':
							if (action == "offer")
							{
								if (!FunctionsAccess.IsWorking("trade"))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
									break;
								}
								if (targetSessionData.CuffedData.Cuffed || targetSessionData.DeathData.InDeath)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonCantTrade), 3000);
									break;
								}
								if (!PlayerOfferGate.TryBeginRequest(target, "OFFER_ITEMS", player))
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
									break;
								}
								EventSys.SendCoolMsg(target, "Предложение", "Обмен", LangFunc.GetText(LangType.Ru, DataName.OfferTrade) ?? "", "", 10000, player.GetOfferIdentityString());
								Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OfferedTrade, target.GetOfferIdentityId()), 5000);
							}
							break;
						}
						break;
					case 4:
						switch (action[0])
						{
						case 'p':
							if (action == "pull")
							{
								FractionCommands.playerOutCar(player, target);
							}
							break;
						case 'h':
							if (action == "heal")
							{
								if (player.IsInVehicle)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantHealveh), 3000);
								}
								else
								{
									playerHealTarget(player, target);
								}
							}
							break;
						}
						break;
					case 7:
						switch (action[4])
						{
						case 's':
							if (action == "handsup" && !player.IsInVehicle && !GovCrimeRestrictions.NotifyIfBlocked(player))
							{
								FractionCommands.playerHandsupOffer(player, target);
							}
							break;
						case 'g':
							if (action == "takegun" && !player.IsInVehicle)
							{
								playerTakeGuns(player, target);
							}
							break;
						case 'k':
							if (action == "sellkit")
							{
								if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
								}
								else
								{
									Trigger.OpenInput(player, LangFunc.GetText(LangType.Ru, DataName.OfferHealth), LangFunc.GetText(LangType.Ru, DataName.SumBucks), 6, "player_medkit");
								}
							}
							break;
						case 'c':
							if (action == "sellcar")
							{
								VehicleManager.sellCar(player, target);
							}
							break;
						case 'b':
							if (action == "sellbiz")
							{
								PropertySellHelper.BeginBusinessSell(player, target);
							}
							break;
						case 'u':
							if (action == "robguns" && !player.IsInVehicle && !GovCrimeRestrictions.NotifyIfBlocked(player))
							{
								FractionCommands.playerTakeGuns(player, target);
							}
							break;
						}
						break;
					case 11:
						switch (action[0])
						{
						case 't':
							if (action == "takeillegal" && !player.IsInVehicle)
							{
								playerTakeIlleagal(player, target);
							}
							break;
						case 'e':
							if (action == "epinephrine")
							{
								if (player.IsInVehicle)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantHealveh), 3000);
								}
								else
								{
									playerHealTarget(player, target, ItemId.Epinephrine);
								}
							}
							break;
						case 'i':
							if (action == "invitehouse")
							{
								HouseManager.InvitePlayerToHouse(player, target);
							}
							break;
						}
						break;
					case 15:
						if (action == "check_identikit")
						{
							PoliceInteractionService.CheckIdentikit(player, target);
						}
						break;
					case 12:
						if (action == "ETERNAL_DICE")
						{
							Trigger.OpenInput(player, "Введите сумму в долларах", "Сумма...", 14, "ETERNAL_DICE");
						}
						break;
					case 14:
					{
						if (!(action == "exchange_props") || NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
						{
							break;
						}
						if (target.HasData("exchange.owner") || target.HasData("exchange.target"))
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Игрок уже обменивается с кем-то!", 3000);
							break;
						}
						if (NeptuneEvo.AdminDuty.Repository.IsAdminRestricted(target))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdminDutyRestricted), 3000);
							break;
						}
						if (PlayerOfferGate.IsBusy(target))
						{
							PlayerOfferGate.NotifyOfferBusy(player);
							break;
						}
						CharacterData characterData2 = player.GetCharacterData();
						if (characterData2 != null)
						{
							player.SetData("exchange.target", target);
							target.SetData("exchange.owner", player);
							if (!Trigger.OpenConfirmDialog(target, "EXCHANGE_ACCEPT", $"Игрок #[{characterData2.UUID}] предлагает вам обменяться имуществом"))
							{
								player.ResetData("exchange.target");
								target.ResetData("exchange.owner");
								PlayerOfferGate.NotifyOfferBusy(player);
							}
						}
						break;
					}
					case 3:
						if (action == "rob" && !player.IsInVehicle && !GovCrimeRestrictions.NotifyIfBlocked(player))
						{
							FractionCommands.robberyTarget(player, target);
						}
						break;
					case 18:
					{
						if (!(action == "Посмотреть паспорт") || player.IsInVehicle)
						{
							break;
						}
						int fractionId2 = target.GetFractionId();
						if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[fractionId2] == FractionsType.Gov)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
							break;
						}
						if (!targetSessionData.CuffedData.Cuffed)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
							break;
						}
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.LooksPassport), target);
						string item = ((fractionId2 > 0) ? (NeptuneEvo.Fractions.Manager.GetName(fractionId2) ?? LangFunc.GetText(LangType.Ru, DataName.No)) : LangFunc.GetText(LangType.Ru, DataName.No));
						if ((fractionId2 >= 1 && fractionId2 <= 5) || (fractionId2 >= 10 && fractionId2 <= 13))
						{
							item = LangFunc.GetText(LangType.Ru, DataName.No);
						}
						string item2 = ((targetCharacterData.WorkID > 0) ? WorkManager.JobStats[targetCharacterData.WorkID - 1] : LangFunc.GetText(LangType.Ru, DataName.NoWorker));
						string a2 = JsonConvert.SerializeObject(new List<object>
						{
							targetCharacterData.UUID,
							targetCharacterData.FirstName ?? string.Empty,
							targetCharacterData.LastName ?? string.Empty,
							targetCharacterData.CreateDate.ToString("dd.MM.yyyy"),
							targetCharacterData.Gender ? LangFunc.GetText(LangType.Ru, DataName.Mans) : LangFunc.GetText(LangType.Ru, DataName.Womens),
							item,
							item2
						});
						ClientEvents.passport_show(player, a2);
						ClientEvents.newPassport(player, target, targetCharacterData.UUID);
						break;
					}
					case 19:
					{
						if (!(action == "Посмотреть лицензии") || player.IsInVehicle)
						{
							break;
						}
						if (!sessionData.WorkData.OnDuty && NeptuneEvo.Fractions.Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gov)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WorkDayNotStarted), 3000);
							break;
						}
						if (!targetSessionData.CuffedData.Cuffed)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCuffed), 3000);
							break;
						}
						Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.LooksLic), target);
						string text = "";
						int num2 = Math.Min(targetCharacterData.Licenses.Count, Main.LicWords.Length);
						for (int i = 0; i < num2; i++)
						{
							if (targetCharacterData.Licenses[i])
							{
								text = text + Main.LicWords[i] + " / ";
							}
						}
						if (text == "")
						{
							text = LangFunc.GetText(LangType.Ru, DataName.Nothing);
						}
						string a = JsonConvert.SerializeObject(new List<string>
						{
							targetCharacterData.FirstName ?? string.Empty,
							targetCharacterData.LastName ?? string.Empty,
							targetCharacterData.CreateDate.ToString("dd.MM.yyyy"),
							targetCharacterData.Gender ? LangFunc.GetText(LangType.Ru, DataName.Mans) : LangFunc.GetText(LangType.Ru, DataName.Womens),
							text
						});
						ClientEvents.licenses_show(player, a);
						break;
					}
					case 13:
						if (action == "defibrillator")
						{
							if (player.IsInVehicle)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantHealveh), 3000);
							}
							else
							{
								playerHealTarget(player, target, ItemId.defibrillator);
							}
						}
						break;
					case 21:
					{
						if (!(action == "attach_to_environment") || player.IsInVehicle || target.IsInVehicle || targetSessionData.DeathData.InDeath)
						{
							break;
						}
						if (!targetSessionData.CuffedData.Cuffed)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть в наручниках", 3000);
							break;
						}
						int fractionId = player.GetFractionId();
						if (!Configs.IsFractionPolic(fractionId) && fractionId != 14)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Только сотрудники LSPD, FIB, Sheriff и Army могут пристёгивать заключённых к окружению", 3000);
						}
						else
						{
							if (target == null)
							{
								break;
							}
							bool flag2 = false;
							try
							{
								if (target.HasSharedData("AttachToEnvironment"))
								{
									flag2 = Main.GetSharedData(target, "AttachToEnvironment", defaultValue: false);
								}
							}
							catch
							{
							}
							if (!flag2)
							{
								target.SetSharedData("AttachToEnvironment", true);
								ClientEvents.freeze(target, true);
								Commands.RPChat("sme", player, "пристегнул " + target.Name.Replace('_', ' ') + " к окружению");
							}
							else
							{
								target.ResetSharedData("AttachToEnvironment");
								ClientEvents.freeze(target, false);
								Commands.RPChat("sme", player, "отстегнул " + target.Name.Replace('_', ' ') + " от окружения");
							}
						}
						break;
					}
					case 20:
						if (action == "give_military_ticket" && !player.IsInVehicle)
						{
							FractionCommands.CMD_GiveMilitaryTicket(player, target.Id);
						}
						break;
					case 10:
					case 16:
					case 17:
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerSelected Exception: " + ex.ToString());
		}
		void FinishShaver()
		{
			if (player.GetSessionData() == sessionData && player.GetCharacterData() == characterData)
			{
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.HairClipper);
			}
			if (!string.IsNullOrEmpty(soundId))
			{
				NeptuneEvo.Audio.Controller.Destroy(soundId);
			}
		}
	}

	[CustomEvent("carryAnimations")]
	public static void carryAnimations(ExtPlayer player, int targetId, int action)
	{
		if (!InboundArgs.carryAnimationsArgs.TryParse(new object[2] { targetId, action }, out var dto, out var _))
		{
			return;
		}
		targetId = dto.A0;
		action = dto.A1;
		try
		{
			if (player == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("carryAnimations"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			ExtPlayer playerByID = Main.GetPlayerByID(targetId);
			if (playerByID == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.DeathData.InDeath || player.IsInVehicle)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1)
			{
				return;
			}
			SessionData sessionData2 = playerByID.GetSessionData();
			if (sessionData2 == null || playerByID.IsInVehicle)
			{
				return;
			}
			CharacterData characterData2 = playerByID.GetCharacterData();
			if (characterData2 == null || player.Position.DistanceTo(playerByID.Position) > 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (sessionData.CarryPlayerTime > DateTime.Now || sessionData2.CarryPlayerTime > DateTime.Now || characterData2.ArrestTime >= 1 || characterData.ArrestTime >= 1)
				{
					return;
				}
				if (sessionData2.DeathData.InDeath && (action == 0 || action == 2))
				{
					StartCarry(player, playerByID, $"carry_{action}");
				}
				else if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData.AntiAnimDown && !sessionData2.AntiAnimDown)
				{
					if (!PlayerOfferGate.TryBeginRequest(playerByID, $"carry_{action}", player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
						return;
					}
					string text = "";
					switch (action)
					{
					case 0:
						text = LangFunc.GetText(LangType.Ru, DataName.YouActionNaRuki);
						break;
					case 1:
						text = LangFunc.GetText(LangType.Ru, DataName.YouActionNaSheyu);
						break;
					case 2:
						text = LangFunc.GetText(LangType.Ru, DataName.YouActionNaPlecho);
						break;
					case 3:
						text = LangFunc.GetText(LangType.Ru, DataName.YouActionZalozhnik);
						break;
					}
					EventSys.SendCoolMsg(playerByID, "Предложение", "Парная анимация", LangFunc.GetText(LangType.Ru, DataName.PlayerWants, text) ?? "", "", 12000, player.GetOfferIdentityString());
					switch (action)
					{
					case 0:
						text = LangFunc.GetText(LangType.Ru, DataName.HeActionHands);
						break;
					case 1:
						text = LangFunc.GetText(LangType.Ru, DataName.HeActionSheya);
						break;
					case 2:
						text = LangFunc.GetText(LangType.Ru, DataName.HeActionPlecho);
						break;
					case 3:
						text = LangFunc.GetText(LangType.Ru, DataName.HeActionZalozhnik);
						break;
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWant, playerByID.Value, text), 5000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantInteractAtThisMoment), 4000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("carryAnimations Exception: " + ex.ToString());
		}
	}

	public static void StartCarry(ExtPlayer player, ExtPlayer target, string action)
	{
		try
		{
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			sessionData.RequestData = new RequestData();
			if (sessionData.CarryPlayer != null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAnim), 3000);
			}
			else
			{
				if (target.IsInVehicle || player == target || player.Dimension != target.Dimension || sessionData.Following != null || sessionData.Follower != null)
				{
					return;
				}
				SessionData sessionData2 = player.GetSessionData();
				if (sessionData2 == null || sessionData2.DeathData.InDeath || player.IsInVehicle || sessionData2.Following != null || sessionData2.Follower != null)
				{
					return;
				}
				if (sessionData2.CarryPlayer != null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyAnim), 3000);
					return;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null || characterData.DemorganTime >= 1)
				{
					return;
				}
				CharacterData characterData2 = target.GetCharacterData();
				if (characterData2 == null || characterData2.DemorganTime >= 1 || player.Position.DistanceTo(target.Position) > 5f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				}
				else
				{
					if (sessionData2.CarryPlayerTime > DateTime.Now || sessionData.CarryPlayerTime > DateTime.Now || characterData2.ArrestTime >= 1 || characterData.ArrestTime >= 1)
					{
						return;
					}
					if (!sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData.CuffedData.Cuffed && !sessionData2.AntiAnimDown && sessionData2.AttachToVehicle == null && sessionData.AttachToVehicle == null)
					{
						Animations.AnimationStop(player);
						Animations.AnimationStop(target);
						int num = 0;
						switch (action)
						{
						default:
							return;
						case "carry_0":
							num = 1;
							break;
						case "carry_1":
							num = 2;
							break;
						case "carry_2":
							num = 3;
							break;
						case "carry_3":
							num = 4;
							break;
						}
						HoldingHands.Stop(player);
						HoldingHands.Stop(target);
						Carrying.Start(player, target, num);
						sessionData2.CarryPlayer = target;
						sessionData2.CarryPlayerTime = DateTime.Now.AddSeconds(5.0);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 30);
						sessionData.CarryPlayer = player;
						sessionData.CarryPlayerTime = DateTime.Now.AddSeconds(5.0);
						NeptuneEvo.BattlePass.Repository.UpdateReward(target, 30);
						ClientEvents.syncCarryngInRange(player.Position, 120f, player, EventJson.Of(new SyncCarryngA1Payload
						{
							id = target.Value,
							type = num
						}));
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantInteractAtThisMoment), 3000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("carryAnimations Exception: " + ex.ToString());
		}
	}

	[CustomEvent("carryng.stop")]
	public void server_weapon_damage(ExtPlayer player)
	{
		Carrying.Stop(player);
	}

	[CustomEvent("pairedAnimations")]
	public static void pairedAnimations(ExtPlayer player, ExtPlayer target, string action)
	{
		if (!InboundArgs.pairedAnimationsArgs.TryParse(new object[2] { target, action }, out var dto, out var _))
		{
			return;
		}
		Entity entity = dto.A0 as Entity;
		if (entity == null)
		{
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			return;
		}
		target = extPlayer;
		if (target == null)
		{
			return;
		}
		action = dto.A1;
		try
		{
			if (action == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || player.IsInVehicle)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.DemorganTime >= 1)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || target.IsInVehicle)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null || characterData2.DemorganTime >= 1 || (double)player.Position.DistanceTo(target.Position) > 3.0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (NeptuneEvo.World.ActivityWar.Manager.IsPlayerCaptured(target) || NeptuneEvo.World.ActivityWar.Manager.IsPlayerCaptured(player))
				{
					return;
				}
				string text = LangFunc.GetText(LangType.Ru, DataName.pairanim);
				switch (action)
				{
				case "PAIRED_EMBRACE":
					text = LangFunc.GetText(LangType.Ru, DataName.hug);
					break;
				case "PAIRED_KISS":
					text = LangFunc.GetText(LangType.Ru, DataName.kiss);
					break;
				case "PAIRED_FIVE":
					text = LangFunc.GetText(LangType.Ru, DataName.hfive);
					break;
				case "PAIRED_SLAP":
					text = LangFunc.GetText(LangType.Ru, DataName.giveface);
					break;
				case "PAIRED_HOLD_HANDS":
					if (!HoldingHands.CanOffer(player, target))
					{
						return;
					}
					text = "идти за руку";
					break;
				}
				if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData.AntiAnimDown && !sessionData2.AntiAnimDown)
				{
					if (!PlayerOfferGate.TryBeginRequest(target, action, player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
						return;
					}
					if (action == "PAIRED_FIVE" || action == "PAIRED_SLAP")
					{
						EventSys.SendCoolMsg(target, "Предложение", "Парная анимация", LangFunc.GetText(LangType.Ru, DataName.PlayerWantInteractYou, text) ?? "", "", 10000, player.GetOfferIdentityString());
					}
					else
					{
						EventSys.SendCoolMsg(target, "Предложение", "Парная анимация", LangFunc.GetText(LangType.Ru, DataName.YouWantInteract, text) ?? "", "", 10000, player.GetOfferIdentityString());
					}
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouWant, target.Value, text), 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantInteract, text), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("pairedAnimations Exception: " + ex.ToString());
		}
	}

	public static void pairedAnimationAccept(ExtPlayer player, string action)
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
			ExtPlayer extPlayer = sessionData.RequestData.From;
			sessionData.RequestData = new RequestData();
			if (extPlayer == null)
			{
				return;
			}
			SessionData sessionData2 = extPlayer.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = extPlayer.GetCharacterData();
			if (characterData2 == null || (double)player.Position.DistanceTo(extPlayer.Position) > 1.5)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (player.IsInVehicle || extPlayer.IsInVehicle || characterData.DemorganTime >= 1 || characterData2.DemorganTime >= 1)
				{
					return;
				}
				if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath && !sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath && !sessionData.AntiAnimDown && !sessionData2.AntiAnimDown)
				{
					if (action == "PAIRED_HOLD_HANDS")
					{
						HoldingHands.Start(extPlayer, player);
						return;
					}
					HoldingHands.Stop(player);
					HoldingHands.Stop(extPlayer);
					Main.OnAntiAnim(player);
					Main.OnAntiAnim(extPlayer);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 30);
					NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 30);
					switch (action)
					{
					case "PAIRED_EMBRACE":
						Trigger.TaskPlayAnim(player, "mp_ped_interaction", "hugs_guy_a", 39);
						Trigger.TaskPlayAnim(extPlayer, "mp_ped_interaction", "hugs_guy_b", 39);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.hugsyou, extPlayer.Name), 2000);
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.youhug, player.Name), 2000);
						break;
					case "PAIRED_KISS":
						Trigger.TaskPlayAnim(player, "mp_ped_interaction", "kisses_guy_a", 39);
						Trigger.TaskPlayAnim(extPlayer, "mp_ped_interaction", "kisses_guy_b", 39);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.youkiss, extPlayer.Name), 2000);
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.kissyou, player.Name), 2000);
						break;
					case "PAIRED_FIVE":
						Trigger.TaskPlayAnim(player, "mp_ped_interaction", "highfive_guy_a", 39);
						Trigger.TaskPlayAnim(extPlayer, "mp_ped_interaction", "highfive_guy_b", 39);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.givehf, extPlayer.Name), 2000);
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.hfget, player.Name), 2000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 194);
						break;
					case "PAIRED_SLAP":
						Trigger.TaskPlayAnim(player, "melee@unarmed@streamed_variations", "victim_takedown_front_slap", 39);
						Trigger.TaskPlayAnim(extPlayer, "melee@unarmed@streamed_variations", "plyr_takedown_front_slap", 39);
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.givenface, extPlayer.Name), 2000);
						Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.facegiven, player.Name), 2000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 194);
						break;
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.cantpairanim), 3000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("pairedAnimationAccept Exception: " + ex.ToString());
		}
	}

	public static void TriggerVoiceChange(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = target.GetCharacterData();
			if (characterData != null)
			{
				if (sessionData.Muted.Contains(target.Name))
				{
					sessionData.Muted.Remove(target.Name);
					ClientEvents.unMuteMeForPlayer(target, player.Name);
					ClientEvents.unMutePlayer(player, target.Name);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.yougagleft, target.Value), 2000);
					Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.gagleft, player.Value), 2000);
				}
				else if (sessionData.Muted.Count >= 10)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.somanymuted), 10000);
				}
				else if (characterData.AdminLVL >= 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.nomuteadmin), 3000);
				}
				else
				{
					sessionData.Muted.Add(target.Name);
					ClientEvents.MutedMePlayer(target, player.Name);
					ClientEvents.MutePlayer(player, target.Name);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGag, target.Value), 2000);
					Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.GagYou, player.Value), 2000);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TriggerVoiceChange Exception: " + ex.ToString());
		}
	}

	[CustomEvent("unmuteAll")]
	public static void UnMuteAllList(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			if (sessionData.Muted.Count >= 1)
			{
				string name = player.Name;
				foreach (string item in sessionData.Muted)
				{
					try
					{
						ExtPlayer player2 = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(item));
						if (player2.IsCharacterData())
						{
							ClientEvents.unMuteMeForPlayer(player2, name);
						}
					}
					catch (Exception ex)
					{
						Log.Write("UnMuteAllList Foreach Exception: " + ex.ToString());
					}
				}
			}
			sessionData.Muted = new List<string>();
		}
		catch (Exception ex2)
		{
			Log.Write("UnMuteAllList Exception: " + ex2.ToString());
		}
	}

	[CustomEvent("pOrgSelected")]
	public static void playerOrgSelected(ExtPlayer player, ExtPlayer target, int action)
	{
		if (!InboundArgs.pOrgSelectedArgs.TryParse(new object[2] { target, action }, out var dto, out var _))
		{
			return;
		}
		Entity entity = dto.A0 as Entity;
		if (entity == null)
		{
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			return;
		}
		target = extPlayer;
		if (target == null)
		{
			return;
		}
		action = dto.A1;
		try
		{
			if (!player.IsOrganizationAccess(RankToAccess.OrgCrime))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || GovCrimeRestrictions.NotifyIfBlocked(player))
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (characterData.DemorganTime >= 1 || characterData2.DemorganTime >= 1)
				{
					return;
				}
				sessionData.SelectData.SelectedPlayer = target;
				switch (action)
				{
				case 0:
					if (!player.IsInVehicle)
					{
						FractionCommands.playerHandsupOffer(player, target);
					}
					break;
				case 1:
					if (!player.IsInVehicle)
					{
						FractionCommands.robberyTarget(player, target);
					}
					break;
				case 3:
					if (!player.IsInVehicle)
					{
						FractionCommands.playerChangePocket(player, target, force: true);
					}
					break;
				case 2:
					if (!player.IsInVehicle)
					{
						FractionCommands.playerTakeGuns(player, target, force: true);
					}
					break;
				case 4:
					if (player.IsInVehicle)
					{
						break;
					}
					if (sessionData.Follower != null)
					{
						if (sessionData2.Following == player)
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouReleasePlayer, target.Value), 3000);
							Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerReleaseYou, player.Value), 3000);
							FractionCommands.unFollow(player, target);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomebodyFollowing), 2000);
						}
					}
					else
					{
						FractionCommands.targetFollowPlayer(player, target, force: true);
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerOrgSelected Exception: " + ex.ToString());
		}
	}

	private static void ClearCashTransferPending(SessionData sessionData)
	{
		sessionData.CashTransferTicket = 0;
		sessionData.CashTransferOpKey = null;
		sessionData.CashTransferAmount = 0L;
		sessionData.CashTransferToUuid = 0;
	}

	public static void PrepareCashTransfer(ExtPlayer player, string arg)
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
			if (characterData.LVL < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.flvltotransact), 3000);
				return;
			}
			if (!long.TryParse(arg, out var amount) || amount < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			ExtPlayer target = sessionData.SelectData.SelectedPlayer;
			if (target == null)
			{
				return;
			}
			SessionData? sessionData2 = target.GetSessionData();
			CharacterData characterData2 = target.GetCharacterData();
			if (sessionData2 == null || characterData2 == null || player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
			}
			else
			{
				if (UpdateData.CanIChange(player, amount, errortext: true) != byte.MaxValue)
				{
					return;
				}
				if (DateTime.Now < sessionData.TimingsData.NextTransfer && characterData.AdminLVL == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LowTimeLastTransact), 3000);
					return;
				}
				int fromUuid = characterData.UUID;
				int toUuid = characterData2.UUID;
				if (sessionData.CashTransferTicket <= 0)
				{
					sessionData.CashTransferTicket = Interlocked.Increment(ref _cashTransferTicketSeq);
				}
				string opKey = EconomyOperationKeys.ForAttempt("transfer", "cash", fromUuid, $"{toUuid}:{amount}", $"t{sessionData.CashTransferTicket}");
				string payloadJson = $"{{\"from\":{fromUuid},\"to\":{toUuid},\"amount\":{amount}}}";
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						string prepared = await EconomyDomainTransaction.PrepareAsync(opKey, "transfer", "cash", fromUuid, payloadJson, TimeSpan.FromMinutes(5.0)).ConfigureAwait(continueOnCapturedContext: false);
						EconomyOpRow economyOpRow = ((!string.IsNullOrEmpty(prepared)) ? null : (await EconomyOps.FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false)));
						EconomyOpRow existing = economyOpRow;
						bool dialogBusy = false;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (string.IsNullOrEmpty(prepared))
							{
								if (existing != null && EconomyOps.IsTerminalSuccess(existing.Status) && !string.IsNullOrEmpty(existing.ResultJson))
								{
									try
									{
										Dictionary<string, long> dictionary = JsonConvert.DeserializeObject<Dictionary<string, long>>(existing.ResultJson);
										if (dictionary != null)
										{
											if (dictionary.TryGetValue("from", out var value))
											{
												EconomyRamProjection.SyncMoneyFromSqlHeld(fromUuid, value);
											}
											if (dictionary.TryGetValue("to", out var value2))
											{
												EconomyRamProjection.SyncMoneyFromSqlHeld(toUuid, value2);
											}
										}
									}
									catch
									{
									}
									ClearCashTransferPending(sessionData);
								}
								else
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
									ClearCashTransferPending(sessionData);
								}
							}
							else
							{
								sessionData.TimingsData.NextTransfer = DateTime.Now.AddSeconds(15.0);
								sessionData.CashTransferOpKey = opKey;
								sessionData.CashTransferAmount = amount;
								sessionData.CashTransferToUuid = toUuid;
								string text = LangFunc.GetText(LangType.Ru, DataName.YouGivePlayerMoney, target.Value, amount);
								if (!Trigger.OpenConfirmDialog(player, "AcceptCashTransfer:" + prepared, text))
								{
									dialogBusy = true;
									ClearCashTransferPending(sessionData);
								}
							}
						}, "PrepareCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2564).ConfigureAwait(continueOnCapturedContext: false);
						if (dialogBusy)
						{
							await EconomyDomainTransaction.CancelAsync(opKey, fromUuid, "dialog_busy").ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg3)
					{
						Log.Write($"PrepareCashTransfer async Exception: {arg3}");
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ClearCashTransferPending(sessionData);
						}, "PrepareCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2608).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PrepareCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2553) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Selecting admit rejected");
				}
			}
		}
		catch (Exception arg2)
		{
			Log.Write($"PrepareCashTransfer Exception: {arg2}");
		}
	}

	public static void ConfirmCashTransfer(ExtPlayer player, string rawToken)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				string opKey = sessionData.CashTransferOpKey;
				long amount = sessionData.CashTransferAmount;
				int toUuid = sessionData.CashTransferToUuid;
				int fromUuid = characterData.UUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						ExtPlayer target = null;
						CharacterData targetCharacterData = null;
						bool denyInvalid = false;
						bool denyTooFar = false;
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (string.IsNullOrWhiteSpace(rawToken) || string.IsNullOrEmpty(opKey) || amount < 1 || toUuid <= 0)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
								ClearCashTransferPending(sessionData);
								denyInvalid = true;
							}
							else
							{
								target = Main.GetPlayerByUUID(toUuid);
								targetCharacterData = target?.GetCharacterData();
								if (target == null || targetCharacterData == null || targetCharacterData.UUID != toUuid || player.Position.DistanceTo(target.Position) > 2f)
								{
									Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
									denyTooFar = true;
								}
							}
						}, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2644).ConfigureAwait(continueOnCapturedContext: false);
						if (denyInvalid)
						{
							return;
						}
						if (denyTooFar)
						{
							try
							{
								if (!string.IsNullOrEmpty(opKey) && fromUuid > 0)
								{
									await EconomyDomainTransaction.CancelAsync(opKey, fromUuid, "too_far").ConfigureAwait(continueOnCapturedContext: false);
								}
							}
							catch (Exception arg2)
							{
								Log.Write($"ConfirmCashTransfer cancel Exception: {arg2}");
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								ClearCashTransferPending(sessionData);
							}, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2681).ConfigureAwait(continueOnCapturedContext: false);
							return;
						}
						if (string.IsNullOrEmpty(opKey) || string.IsNullOrWhiteSpace(rawToken) || amount < 1 || toUuid <= 0)
						{
							return;
						}
						string liveOpKey = opKey;
						string payloadJson = $"{{\"from\":{fromUuid},\"to\":{toUuid},\"amount\":{amount}}}";
						string[] gates = new string[2]
						{
							EconomyWriteCoordinator.Character(Math.Min(fromUuid, toUuid)),
							EconomyWriteCoordinator.Character(Math.Max(fromUuid, toUuid))
						};
						await EconomyWriteCoordinator.RunAsync(gates, async () =>
						{
							EconomyOpRow economyOpRow = await EconomyOps.FindByKeyAsync(EconomyRewardTicks.BuildReceiptKey("transfer", "cash", fromUuid, toUuid, liveOpKey)).ConfigureAwait(continueOnCapturedContext: false);
							if (economyOpRow == null || !EconomyOps.IsTerminalSuccess(economyOpRow.Status))
							{
								await Money.FlushMoneyHeldAsync(fromUuid).ConfigureAwait(continueOnCapturedContext: false);
								await Money.FlushMoneyHeldAsync(toUuid).ConfigureAwait(continueOnCapturedContext: false);
							}
						}).ConfigureAwait(continueOnCapturedContext: false);
						string receiptKey = EconomyRewardTicks.BuildReceiptKey("transfer", "cash", fromUuid, toUuid, liveOpKey);
						EconomyDomainConfirmResult confirm = await EconomyDomainTransaction.ConfirmAsync(liveOpKey, rawToken, gates, async (MySqlConnection conn, MySqlTransaction tx) =>
						{
							EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(conn, tx, liveOpKey).ConfigureAwait(continueOnCapturedContext: false);
							PeerCashTransferOutcome peerCashTransferOutcome = await PeerTransferStore.PeerCashTransferInTx(conn, tx, fromUuid, toUuid, amount, receiptKey, "transfer", "cash", economyOpRow?.Id, payloadJson).ConfigureAwait(continueOnCapturedContext: false);
							if (!peerCashTransferOutcome.Ok)
							{
								throw new InvalidOperationException("peer_cash_transfer_failed");
							}
							return $"{{\"from\":{peerCashTransferOutcome.FromBalanceAfter},\"to\":{peerCashTransferOutcome.ToBalanceAfter}}}";
						}, null, null, null, null, fromUuid).ConfigureAwait(continueOnCapturedContext: false);
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (!confirm.Ok)
							{
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
								ClearCashTransferPending(sessionData);
							}
							else
							{
								long money = characterData.Money;
								long money2 = targetCharacterData?.Money ?? 0;
								if (!string.IsNullOrEmpty(confirm.ResultJson))
								{
									try
									{
										Dictionary<string, long> dictionary = JsonConvert.DeserializeObject<Dictionary<string, long>>(confirm.ResultJson);
										if (dictionary != null)
										{
											if (dictionary.TryGetValue("from", out var value))
											{
												money = value;
											}
											if (dictionary.TryGetValue("to", out var value2))
											{
												money2 = value2;
											}
										}
									}
									catch
									{
									}
								}
								EconomyRamProjection.SyncMoneyFromSqlHeld(fromUuid, money);
								EconomyRamProjection.SyncMoneyFromSqlHeld(toUuid, money2);
								ClearCashTransferPending(sessionData);
								if (!confirm.Replayed)
								{
									if (target != null)
									{
										Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerGivesYouMoney, player.Value, amount), 3000);
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouGivePlayerMoney, target.Value, amount), 3000);
										Commands.RPChat("sme", player, "передал" + (characterData.Gender ? "" : "а") + " " + Wallet.Format(amount) + "$ {name}", target);
									}
									int cashAnimPlayerId = player.Value;
									int cashAnimGeneration = sessionData.SessionGeneration;
									Trigger.PlayAnimation(player, "mp_common", "givetake1_a", 50);
									Timers.StartOnce(3000, () =>
									{
										if (Trigger.TryGetPlayerGeneration(cashAnimPlayerId, cashAnimGeneration, out ExtPlayer player2))
										{
											Trigger.StopAnimation(player2);
										}
									}, isnapitask: true, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2773);
									NeptuneEvo.BattlePass.Repository.UpdateReward(player, 14);
									GameLog.Money($"player({fromUuid})", $"player({toUuid})", amount, "transfer");
								}
							}
						}, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2728).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg3)
					{
						Log.Write($"ConfirmCashTransfer async Exception: {arg3}");
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
							ClearCashTransferPending(sessionData);
						}, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2785).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ConfirmCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2635) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Selecting admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ConfirmCashTransfer Exception: {arg}");
		}
	}

	public static void CancelCashTransfer(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData = player.GetCharacterData();
				string opKey = sessionData.CashTransferOpKey;
				int actorUuid = characterData?.UUID ?? 0;
				if (string.IsNullOrEmpty(opKey) || actorUuid <= 0)
				{
					ClearCashTransferPending(sessionData);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await EconomyDomainTransaction.CancelAsync(opKey, actorUuid, "user_reject").ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg2)
					{
						Log.Write($"CancelCashTransfer async Exception: {arg2}");
					}
					finally
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							ClearCashTransferPending(sessionData);
						}, "CancelCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2831).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelCashTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2818) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Selecting admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CancelCashTransfer Exception: {arg}");
		}
	}

	public static void RejectCashTransfer(ExtPlayer player)
	{
		CancelCashTransfer(player);
	}

	public static void playerHealTarget(ExtPlayer player, ExtPlayer target, ItemId itemId = ItemId.HealthKit)
	{
		if (!MedicalItemService.CanHealTarget(itemId))
		{
			return;
		}
		SessionData session = player.GetSessionData();
		SessionData targetSession = target.GetSessionData();
		if (session != null && targetSession != null)
		{
			int uuid = player.GetUUID();
			int targetUuid = target.GetUUID();
			int targetId = target.Value;
			int targetGeneration = targetSession.SessionGeneration;
			int targetEpoch = targetSession.DeathData.DeathEpoch;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				using (SqlExecutionScope.Enter(ct))
				{
					await MedicalItemService.PrepareOwnedMedicalItemsAsync(live).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (live.GetUUID() == uuid && live.GetSessionData() == session && Trigger.TryGetPlayerGeneration(targetId, targetGeneration, out ExtPlayer player2) && player2.GetUUID() == targetUuid && player2.GetSessionData() == targetSession && targetSession.DeathData.DeathEpoch == targetEpoch)
						{
							BeginHealTarget(live, player2, itemId);
						}
					}, "playerHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2862).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "playerHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 2858) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	private static void BeginHealTarget(ExtPlayer player, ExtPlayer target, ItemId itemId)
	{
		SessionData sessionData;
		CharacterData characterData;
		SessionData targetSessionData;
		CharacterData targetCharacterData;
		bool medicalRevival;
		ItemStruct dose;
		string doseDataId;
		string doseLocation;
		ItemStruct device;
		string deviceDataId;
		string deviceLocation;
		int revivalHealerId;
		int revivalHealerGen;
		int revivalTargetId;
		int revivalTargetGen;
		int revivalHealerUuid;
		int revivalTargetUuid;
		int revivalTargetEpoch;
		int revivalRevision;
		int revivalDelayMs;
		long revivalEndsAt;
		string operationKey;
		bool completionPending;
		try
		{
			sessionData = player.GetSessionData();
			characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null || sessionData.AntiAnimDown || sessionData.CuffedData.Cuffed || sessionData.DeathData.IsDying || sessionData.DeathData.InDeath || sessionData.MedicalUsePending || sessionData.ConsumableUsePending || player.Health <= 0 || player.IsInVehicle)
			{
				return;
			}
			targetSessionData = target.GetSessionData();
			targetCharacterData = target.GetCharacterData();
			if (targetSessionData == null || targetCharacterData == null || targetSessionData.DeathData.IsReviving || targetSessionData.DeathData.SelfReanimPending || targetSessionData.TimersData.SelfReanimTimer != null || targetSessionData.DeathData.HospitalTransitionStarted || target.IsInVehicle || player.Dimension != target.Dimension)
			{
				return;
			}
			float num = ((targetSessionData.DeathData.IsDying || targetSessionData.DeathData.InDeath) ? 5f : 2f);
			if (!(player.Position.DistanceTo(target.Position) <= num))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			ItemStruct item;
			string dataId;
			string healLoc;
			if (MedicalItemService.IsDefibrillator(itemId))
			{
				MedicalItemService.TryResolveOwnedDefibrillator(player, itemId, out item, out dataId, out healLoc);
			}
			else
			{
				MedicalBagService.TryResolveOwnedMedicalItem(player, itemId, out item, out dataId, out healLoc);
			}
			if (item?.Item == null || item.Item.Count < 1 || item.Item.SqlId <= 0 || item.Item.Locked)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoApteka, NeptuneEvo.Chars.Repository.ItemsInfo[itemId].Name), 3000);
				return;
			}
			InventoryItemData item2 = item.Item;
			int healIndex = item.Index;
			if (targetSessionData.DeathData.IsDying || targetSessionData.DeathData.InDeath)
			{
				if (!MedicalItemService.CanReviveTarget(itemId) || targetSessionData.DeathData.NokHp <= 0)
				{
					return;
				}
				medicalRevival = MedicalItemService.IsEpinephrine(itemId) || MedicalItemService.IsDefibrillator(itemId);
				dose = item;
				doseDataId = dataId;
				doseLocation = healLoc;
				device = null;
				deviceDataId = "";
				deviceLocation = "";
				ItemStruct item3;
				if (MedicalItemService.IsDefibrillator(itemId))
				{
					device = item;
					deviceDataId = dataId;
					deviceLocation = healLoc;
					if (!MedicalBagService.TryResolveOwnedMedicalItem(player, ItemId.ImprovedEpinephrine, out dose, out doseDataId, out doseLocation) && !MedicalBagService.TryResolveOwnedMedicalItem(player, ItemId.Epinephrine, out dose, out doseDataId, out doseLocation) && !MedicalBagService.TryResolveOwnedMedicalItem(player, ItemId.ExpiredEpinephrine, out dose, out doseDataId, out doseLocation))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для дефибриллятора нужен эпинефрин", 3000);
						return;
					}
				}
				else if (MedicalItemService.IsEpinephrine(itemId) && MedicalItemService.TryResolveOwnedDefibrillator(player, ItemId.Debug, out item3, out deviceDataId, out deviceLocation))
				{
					device = item3;
				}
				dose = new ItemStruct(dose.Location, dose.Index, new InventoryItemData
				{
					SqlId = dose.Item.SqlId,
					ItemId = dose.Item.ItemId
				});
				if (device?.Item != null)
				{
					device = new ItemStruct(device.Location, device.Index, new InventoryItemData
					{
						SqlId = device.Item.SqlId,
						ItemId = device.Item.ItemId
					});
				}
				Main.OnAntiAnim(player);
				targetSessionData.DeathData.IsReviving = true;
				targetSessionData.DeathData.RevivingMedicValue = player.Value;
				targetSessionData.DeathData.RevivingMedicGeneration = sessionData.SessionGeneration;
				sessionData.DeathData.RevivingTargetValue = target.Value;
				sessionData.DeathData.RevivingTargetEpoch = targetSessionData.DeathData.DeathEpoch;
				revivalHealerId = player.Value;
				revivalHealerGen = sessionData.SessionGeneration;
				revivalTargetId = target.Value;
				revivalTargetGen = targetSessionData.SessionGeneration;
				revivalHealerUuid = characterData.UUID;
				revivalTargetUuid = targetCharacterData.UUID;
				revivalTargetEpoch = targetSessionData.DeathData.DeathEpoch;
				revivalRevision = ++targetSessionData.DeathData.RevivingRevision;
				revivalDelayMs = MedicalItemService.GetReviveDelayMs(medicalRevival ? dose.Item.ItemId : itemId);
				revivalEndsAt = 0L;
				operationKey = $"ems:cpr:{revivalHealerUuid}:{Guid.NewGuid():N}";
				completionPending = false;
				if (medicalRevival)
				{
					if (CanConsumeMedicalRevival())
					{
						StartRevival(player, target);
					}
					else
					{
						CancelCurrentRevival();
					}
					return;
				}
				string healerBag = dataId;
				int healerItemSqlId = item2.SqlId;
				Timers.StartOnce(15000, () =>
				{
					Trigger.SetMainTask(() =>
					{
						if (revivalEndsAt == 0L)
						{
							CancelCurrentRevival();
						}
					}, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3142);
				}, isnapitask: true, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3142);
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					bool started = false;
					try
					{
						_ = 3;
						try
						{
							using (SqlExecutionScope.Enter(ct))
							{
								if (!(await Main.RunOnMainAsync(() => TryGetCurrentRevival(out var _, out var _), "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3152).ConfigureAwait(continueOnCapturedContext: false)))
								{
									goto end_IL_007c;
								}
								InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, "cpr_revive", revivalHealerUuid, InventoryWriteChannel.OrderedBagKeys($"char_{revivalHealerUuid}", healerBag), async (MySqlConnection connection, MySqlTransaction tx) =>
								{
									int preservationDeviceSqlId = 0;
									bool flag = !(await Main.RunOnMainAsync(() =>
									{
										if (!TryGetCurrentRevival(out var liveHealer, out var _))
										{
											return false;
										}
										preservationDeviceSqlId = MedicalItemService.GetPreservationDeviceSqlId(liveHealer);
										return MedicalBagService.CanAccessOwnedMedicalLocation(liveHealer, healerBag, healLoc, healerItemSqlId) && !(sessionData.ItemsTrade?.IsSqlReserved(healerItemSqlId) ?? false);
									}, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3157).ConfigureAwait(continueOnCapturedContext: false));
									if (!flag)
									{
										flag = !(await MedicalBagService.ValidateOwnedContainerAsync(connection, tx, revivalHealerUuid, healerBag).ConfigureAwait(continueOnCapturedContext: false));
									}
									return ((List<ItemLedger.MutationSnap> Snaps, string? ResultJson))(flag ? (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:cancelled") : (await MedicalItemService.ConsumeDoseAsync(connection, tx, healerBag, healLoc, (short)healIndex, healerItemSqlId, itemId, preservationDeviceSqlId, revivalHealerUuid, () => TryGetCurrentRevival(out var liveHealer, out var _) && MedicalItemService.GetPreservationDeviceSqlId(liveHealer) == preservationDeviceSqlId).ConfigureAwait(continueOnCapturedContext: false)));
								}, null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
								if (MedicalItemService.IsCommitted(result))
								{
									await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
								}
								await Trigger.RunOnMainThreadAsync(() =>
								{
									if (TryGetCurrentRevival(out var liveHealer, out var liveTarget))
									{
										NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(liveHealer);
										if (!MedicalItemService.IsCommitted(result))
										{
											Notify.Send(liveHealer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось начать реанимацию", 3000);
										}
										else
										{
											StartRevival(liveHealer, liveTarget);
											started = true;
										}
									}
								}, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3174).ConfigureAwait(continueOnCapturedContext: false);
								goto end_IL_004b;
								end_IL_007c:;
							}
						}
						catch (Exception arg2)
						{
							Log.Write($"BeginRevival Exception: {arg2}");
							goto end_IL_004b;
						}
						end_IL_004b:;
					}
					finally
					{
						if (!started)
						{
							await Trigger.RunOnMainThreadAsync(CancelCurrentRevival, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3195).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
				}, default, 15000, TaskQueueWorkPolicy.ExecuteAll, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3146) != TaskQueueAdmitResult.Accepted)
				{
					CancelCurrentRevival();
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				MedicalItemService.HealTarget(player, target, item, dataId, healLoc);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"playerHealTarget Exception: {arg}");
		}
		bool CanConsumeMedicalRevival()
		{
			if (TryGetCurrentRevival(out var liveHealer, out var _) && MedicalBagService.CanAccessOwnedMedicalLocation(liveHealer, doseDataId, doseLocation, dose.Item.SqlId))
			{
				if (device?.Item != null)
				{
					return MedicalItemService.CanAccessOwnedDefibrillator(liveHealer, deviceDataId, deviceLocation, device.Index, device.Item.SqlId);
				}
				return true;
			}
			return false;
		}
		void CancelCurrentRevival()
		{
			if (Trigger.TryResolvePlayer(revivalTargetId, revivalTargetGen, requireGeneration: true, out ExtPlayer player2) && player2.GetSessionData() == targetSessionData && player2.GetCharacterData() == targetCharacterData && targetSessionData.DeathData.DeathEpoch == revivalTargetEpoch && targetSessionData.DeathData.RevivingRevision == revivalRevision && targetSessionData.DeathData.IsReviving && targetSessionData.DeathData.RevivingMedicValue == revivalHealerId && targetSessionData.DeathData.RevivingMedicGeneration == revivalHealerGen)
			{
				Ems.CancelReviveOrHospital(player2);
			}
			StopHealer();
		}
		void CheckRevival()
		{
			Timers.StartOnce((int)Math.Max(1L, Math.Min(1000L, revivalEndsAt - Environment.TickCount64)), () =>
			{
				Trigger.SetMainTask(() =>
				{
					if (!TryGetCurrentRevival(out var liveHealer, out var liveTarget))
					{
						CancelCurrentRevival();
						if (liveHealer != null && liveHealer.GetCharacterData() == characterData && characterData.UUID == revivalHealerUuid)
						{
							Notify.Send(liveHealer, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ReanimTooFar), 3000);
						}
					}
					else if (Environment.TickCount64 < revivalEndsAt)
					{
						CheckRevival();
					}
					else if (medicalRevival)
					{
						CompleteMedicalRevival(liveHealer);
					}
					else
					{
						ProcessRevival(liveHealer, liveTarget, sessionData, targetSessionData, characterData, targetCharacterData, itemId, revivalTargetEpoch, revivalRevision);
					}
				}, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3111);
			}, isnapitask: true, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3111);
		}
		void CompleteMedicalRevival(ExtPlayer liveHealer)
		{
			if (completionPending)
			{
				return;
			}
			completionPending = true;
			if (!CanConsumeMedicalRevival())
			{
				CancelCurrentRevival();
				return;
			}
			bool num2;
			if (device?.Item == null)
			{
				if (liveHealer.GetFractionId() == 8 || characterData.AdminLVL > 0)
				{
					goto IL_00ab;
				}
				num2 = ThreadSafeRandom.Next(0, 11) > (characterData.Licenses[8] ? 3 : 6);
			}
			else
			{
				num2 = ThreadSafeRandom.Next(0, 100) < 99;
			}
			if (!num2)
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(liveHealer, 7);
				CancelCurrentRevival();
				Notify.Send(liveHealer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FailureReanim), 3000);
				return;
			}
			goto IL_00ab;
			IL_00ab:
			if (Trigger.SetPlayerDefaultTask(liveHealer, async (ExtPlayer live, CancellationToken ct) =>
			{
				bool completed = false;
				try
				{
					_ = 2;
					try
					{
						using (SqlExecutionScope.Enter(ct))
						{
							InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync(operationKey, "cpr_revive", revivalHealerUuid, InventoryWriteChannel.OrderedBagKeys($"char_{revivalHealerUuid}", doseDataId, deviceDataId), (MySqlConnection connection, MySqlTransaction tx) => MedicalItemService.ConsumeRevivalAsync(connection, tx, revivalHealerUuid, dose, doseDataId, doseLocation, device, deviceDataId, deviceLocation, CanConsumeMedicalRevival), null, recordOperation: true, projectViaOutbox: true).ConfigureAwait(continueOnCapturedContext: false);
							if (MedicalItemService.IsCommitted(result))
							{
								await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
							}
							await Trigger.RunOnMainThreadAsync(() =>
							{
								if (TryGetCurrentRevival(out var liveHealer2, out var liveTarget))
								{
									NeptuneEvo.Chars.Repository.ResyncOpenInventoryUi(liveHealer2);
									if (!MedicalItemService.IsCommitted(result))
									{
										Notify.Send(liveHealer2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось завершить реанимацию", 3000);
									}
									else
									{
										ProcessRevival(liveHealer2, liveTarget, sessionData, targetSessionData, characterData, targetCharacterData, itemId, revivalTargetEpoch, revivalRevision, medicalSuccess: true);
										completed = true;
									}
								}
							}, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3078).ConfigureAwait(continueOnCapturedContext: false);
						}
					}
					catch (Exception arg2)
					{
						Log.Write($"CompleteRevival Exception: {arg2}");
					}
				}
				finally
				{
					if (!completed)
					{
						await Trigger.RunOnMainThreadAsync(CancelCurrentRevival, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3099).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}, default, 15000, TaskQueueWorkPolicy.MustRun, "BeginHealTarget", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Selecting.cs", 3065) != TaskQueueAdmitResult.Accepted)
			{
				CancelCurrentRevival();
				Notify.Send(liveHealer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		void StartRevival(ExtPlayer liveHealer, ExtPlayer liveTarget)
		{
			Trigger.PlayAnimation(liveHealer, "missheistfbi3b_ig8_2", "cpr_loop_paramedic", 39);
			Notify.Send(liveHealer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouStartReanim, liveTarget.Value), 3000);
			Notify.Send(liveTarget, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.StartReanimOnYou, liveHealer.Value), 3000);
			revivalEndsAt = Environment.TickCount64 + revivalDelayMs;
			Ems.SendReviveProgress(liveHealer, revivalDelayMs, revivalTargetEpoch, isSelf: false, operationKey);
			if (revivalHealerUuid != revivalTargetUuid)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(liveHealer, "try_reanimate", 1, $"{operationKey}:target:{revivalTargetUuid}:epoch:{revivalTargetEpoch}");
			}
			CheckRevival();
		}
		void StopHealer()
		{
			if (Trigger.TryResolvePlayer(revivalHealerId, revivalHealerGen, requireGeneration: true, out ExtPlayer player2) && player2.GetSessionData() == sessionData && player2.GetCharacterData() == characterData && characterData.UUID == revivalHealerUuid && targetSessionData.DeathData.RevivingRevision == revivalRevision && sessionData.DeathData.RevivingTargetValue == revivalTargetId && sessionData.DeathData.RevivingTargetEpoch == revivalTargetEpoch)
			{
				sessionData.DeathData.RevivingTargetValue = -1;
				sessionData.DeathData.RevivingTargetEpoch = 0;
				Main.OffAntiAnim(player2);
				Trigger.StopAnimation(player2);
				Ems.SendReviveProgress(player2, 0, revivalTargetEpoch, isSelf: false);
			}
		}
		bool TryGetCurrentRevival(out ExtPlayer liveHealer, out ExtPlayer liveTarget)
		{
			liveHealer = null;
			liveTarget = null;
			if (Trigger.TryResolvePlayer(revivalTargetId, revivalTargetGen, requireGeneration: true, out liveTarget) && liveTarget.GetSessionData() == targetSessionData && liveTarget.GetCharacterData() == targetCharacterData && targetCharacterData.UUID == revivalTargetUuid && targetSessionData.DeathData.DeathEpoch == revivalTargetEpoch && targetSessionData.DeathData.RevivingRevision == revivalRevision && targetSessionData.DeathData.IsReviving && targetSessionData.DeathData.RevivingMedicValue == revivalHealerId && targetSessionData.DeathData.RevivingMedicGeneration == revivalHealerGen && Trigger.TryResolvePlayer(revivalHealerId, revivalHealerGen, requireGeneration: true, out liveHealer) && liveHealer.GetSessionData() == sessionData && liveHealer.GetCharacterData() == characterData && characterData.UUID == revivalHealerUuid && sessionData.DeathData.RevivingTargetValue == revivalTargetId && sessionData.DeathData.RevivingTargetEpoch == revivalTargetEpoch && sessionData.AntiAnimDown && !sessionData.CuffedData.Cuffed && !sessionData.DeathData.IsDying && !sessionData.DeathData.InDeath && liveHealer.Health > 0 && !liveHealer.IsInVehicle && !liveTarget.IsInVehicle && liveHealer.Dimension == liveTarget.Dimension && liveHealer.Position.DistanceTo(liveTarget.Position) <= 5f && (targetSessionData.DeathData.IsDying || targetSessionData.DeathData.InDeath) && targetSessionData.DeathData.NokHp > 0)
			{
				return !targetSessionData.DeathData.HospitalTransitionStarted;
			}
			return false;
		}
	}

	private static void ProcessRevival(ExtPlayer player, ExtPlayer target, SessionData sessionData, SessionData targetSessionData, CharacterData characterData, CharacterData targetCharacterData, ItemId itemId, int deathEpoch, int revision, bool medicalSuccess = false)
	{
		try
		{
			if (!targetSessionData.DeathData.IsReviving || targetSessionData.DeathData.DeathEpoch != deathEpoch || targetSessionData.DeathData.RevivingRevision != revision || targetSessionData.DeathData.HospitalTransitionStarted || targetSessionData.DeathData.NokHp <= 0)
			{
				return;
			}
			sessionData.DeathData.RevivingTargetValue = -1;
			sessionData.DeathData.RevivingTargetEpoch = 0;
			Main.OffAntiAnim(player);
			Trigger.StopAnimation(player);
			Ems.SendReviveProgress(player, 0, deathEpoch, isSelf: false);
			TeleportDetectMonitor.SetEntityPositionWithReset(player, player.Position + new Vector3(0.0, 0.0, 0.5));
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 7);
			targetSessionData.DeathData.IsReviving = false;
			targetSessionData.DeathData.RevivingMedicValue = -1;
			targetSessionData.DeathData.RevivingMedicGeneration = 0;
			if (!medicalSuccess && player.GetFractionId() != 8 && characterData.AdminLVL == 0)
			{
				int num = (characterData.Licenses[8] ? 3 : 6);
				if (ThreadSafeRandom.Next(0, 11) <= num)
				{
					Ems.CancelReviveOrHospital(target);
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FailureReanim), 3000);
					return;
				}
			}
			else if ((player.GetFractionId() == 8 || characterData.AdminLVL > 0) && DateTime.Now > targetSessionData.TimingsData.NextDeathMoney)
			{
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("ems", "revive", characterData.UUID, targetCharacterData.UUID, $"r{characterData.Revived}"), "ems", "revive", characterData.UUID, 1000L, $"revieve({targetCharacterData.UUID})");
				GameLog.Money("server", $"player({characterData.UUID})", 1000L, $"revieve({targetCharacterData.UUID})");
				targetSessionData.TimingsData.NextDeathMoney = DateTime.Now.AddMinutes(15.0);
			}
			Ems.StopHospitalTimer(target);
			Ems.ReviveFunc(target, reviveonplace: true, MedicalItemService.GetReviveHealth(target, itemId));
			if (MedicalItemService.IsDefibrillator(itemId))
			{
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 179);
			}
			characterData.Revived++;
			Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerReanimYou, player.Value), 3000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouReanimPlayer, target.Value), 3000);
			player.AddTableScore(TableTaskId.Item21);
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessRevival Exception: {arg}");
		}
	}

	public static void playerTakeGuns(ExtPlayer player, ExtPlayer target)
	{
		if (NeptuneEvo.Fractions.Progress.Repository.Branch(player.GetFractionId()) == "police")
		{
			PoliceEvidenceService.Seize(player, target, weapons: true);
		}
		else
		{
			if (!player.IsFractionAccess(RankToAccess.TakeGuns))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !sessionData.WorkData.OnDuty)
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 != null && sessionData2.CuffedData.Cuffed)
			{
				CharacterData? characterData = target.GetCharacterData();
				if (characterData != null && characterData.IsAlive && player.Dimension == target.Dimension && !(player.Position.DistanceTo(target.Position) > 2f))
				{
					NeptuneEvo.Chars.Repository.RemoveAllWeapons(target, ammo: true);
					Notify.Send(target, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTakeWeaponYou, player.Value), 3000);
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouTakeWeaponPlayer, target.Value), 3000);
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 208);
				}
			}
		}
	}

	public static void playerTakeIlleagal(ExtPlayer player, ExtPlayer target)
	{
		PoliceEvidenceService.Seize(player, target);
	}

	public static void playerHandshakeTarget(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			SessionData sessionData2 = target.GetSessionData();
			if (sessionData2 == null || !target.IsCharacterData())
			{
				return;
			}
			if (!sessionData.CuffedData.Cuffed && !sessionData.DeathData.InDeath)
			{
				if (!sessionData2.CuffedData.Cuffed && !sessionData2.DeathData.InDeath)
				{
					if (!PlayerOfferGate.TryBeginRequest(target, "HANDSHAKE", player))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
						return;
					}
					EventSys.SendCoolMsg(target, "Предложение", "Рукопожатие!", LangFunc.GetText(LangType.Ru, DataName.HandshakeYou) ?? "", "", 10000, player.GetOfferIdentityString());
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHandshake, target.Value), 5000);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantHandshake), 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantHandshake), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("playerHandshakeTarget Exception: " + ex.ToString());
		}
	}

	[CustomEvent("SitWalkSyle")]
	public static void IWantSeat(ExtPlayer player, bool state)
	{
		if (!InboundArgs.SitWalkSyleArgs.TryParse(new object[1] { state }, out var dto, out var _))
		{
			return;
		}
		state = dto.A0;
		try
		{
			if (player.IsCharacterData())
			{
				if (state)
				{
					player.SetSharedData("WalkStyle", 26);
				}
				else
				{
					player.SetSharedData("WalkStyle", 0);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("IWantSeat Exception: " + ex.ToString());
		}
	}

	[CustomEvent("LockpickOpen")]
	public static void OnLockpickOpen(ExtPlayer player)
	{
		try
		{
			if (CraftToolService.TryFinishCargoLock(player, success: true))
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !sessionData.IsHicjacking)
			{
				return;
			}
			ExtVehicle hijackingVehicle = sessionData.HijackingVehicle;
			if (hijackingVehicle == null || !hijackingVehicle.Exists || hijackingVehicle.Position.DistanceTo(player.Position) > 10f || UpdateData.GetVehicleDimension(hijackingVehicle) != UpdateData.GetPlayerDimension(player))
			{
				Trigger.StopAnimation(player);
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				sessionData.IsHicjacking = false;
				sessionData.HijackingVehicle = null;
				return;
			}
			VehicleLocalData vehicleLocalData = hijackingVehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				Trigger.StopAnimation(player);
				ClientEvents.fullblockMove(player, false);
				ClientEvents.freeze(player, false);
				sessionData.IsHicjacking = false;
				sessionData.HijackingVehicle = null;
				return;
			}
			Trigger.StopAnimation(player);
			ClientEvents.fullblockMove(player, false);
			ClientEvents.freeze(player, false);
			sessionData.IsHicjacking = false;
			if (vehicleLocalData.Access == VehicleAccess.DeliveryGang || vehicleLocalData.Access == VehicleAccess.DeliveryMafia || vehicleLocalData.Access == VehicleAccess.DeliveryBike || vehicleLocalData.Access == VehicleAccess.VZH)
			{
				VehicleStreaming.SetLockStatus(hijackingVehicle, status: false);
				VehicleStreaming.SetEngineState(hijackingVehicle, status: true);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhSuccess), 8000);
				sessionData.HijackingVehicle = null;
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				sessionData.HijackingVehicle = null;
				return;
			}
			string numberPlate = hijackingVehicle.NumberPlate;
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate);
			if (vehicleToNumber != null)
			{
				if (vehicleToNumber.HijackTime > DateTime.Now)
				{
					TimeSpan timeSpan = vehicleToNumber.HijackTime - DateTime.Now;
					int num = (int)timeSpan.TotalHours;
					int minutes = timeSpan.Minutes;
					string text = ((num > 0) ? $"через {num} ч. {minutes} мин." : $"через {minutes} мин.");
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Этот транспорт недавно взламывали, попробуйте позже! (" + text + ")", 5000);
					sessionData.HijackingVehicle = null;
					return;
				}
				vehicleToNumber.HijackTime = DateTime.Now.AddMinutes(30.0);
			}
			else
			{
				if (vehicleLocalData.VehHijackTime > DateTime.Now)
				{
					TimeSpan timeSpan2 = vehicleLocalData.VehHijackTime - DateTime.Now;
					int num2 = (int)timeSpan2.TotalHours;
					int minutes2 = timeSpan2.Minutes;
					string text2 = ((num2 > 0) ? $"через {num2} ч. {minutes2} мин." : $"через {minutes2} мин.");
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Этот транспорт недавно взламывали, попробуйте позже! (" + text2 + ")", 5000);
					sessionData.HijackingVehicle = null;
					return;
				}
				vehicleLocalData.VehHijackTime = DateTime.Now.AddMinutes(30.0);
			}
			string vehicleToInventory = VehicleManager.GetVehicleToInventory(numberPlate);
			List<InventoryItemData> list = new List<InventoryItemData>();
			GameLog.Money("system", $"player({characterData.UUID})", 600L, "hijackVehicle(" + numberPlate + ")");
			EconomyGrants.EnqueueCharacterCredit($"house:hijackVehicle:{characterData.UUID}:{numberPlate}", "house", "hijack_vehicle", characterData.UUID, 600L, "hijackVehicle(" + numberPlate + ")");
			if (NeptuneEvo.Chars.Repository.ItemsData.ContainsKey(vehicleToInventory))
			{
				foreach (ConcurrentDictionary<int, InventoryItemData> value in NeptuneEvo.Chars.Repository.ItemsData[vehicleToInventory].Values)
				{
					foreach (KeyValuePair<int, InventoryItemData> item in value)
					{
						if (item.Value.ItemId != ItemId.Debug && item.Value.ItemId != ItemId.GasCan)
						{
							list.Add(item.Value);
						}
					}
				}
				InventoryItemData inventoryItemData = null;
				if (list.Count >= 1 && ThreadSafeRandom.Next(0, 5) == 0)
				{
					if (list.Count == 1)
					{
						inventoryItemData = list[0];
					}
					else
					{
						int num3 = ThreadSafeRandom.Next(0, list.Count);
						if (num3 < list.Count)
						{
							inventoryItemData = list[num3];
						}
					}
				}
				if (inventoryItemData != null)
				{
					VehicleStreaming.SetEngineState(hijackingVehicle, status: true);
					VehicleStreaming.SetLockStatus(hijackingVehicle, status: false);
					if (!NeptuneEvo.Chars.Repository.TryDropSlotFrom(player, vehicleToInventory, "vehicle", inventoryItemData.Index, inventoryItemData))
					{
						inventoryItemData = null;
					}
					if (inventoryItemData != null)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно взломали авто и нашли в нём 600$, предмет а так же завели его.", 8000);
					}
					else
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhSuccess), 8000);
					}
				}
				else
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BagazhSuccess), 8000);
					VehicleStreaming.SetEngineState(hijackingVehicle, status: true);
					VehicleStreaming.SetLockStatus(hijackingVehicle, status: false);
					player.AddTableScore(TableTaskId.Item28);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BugazhSuccessEmpty), 8000);
				VehicleStreaming.SetEngineState(hijackingVehicle, status: true);
				VehicleStreaming.SetLockStatus(hijackingVehicle, status: false);
				player.AddTableScore(TableTaskId.Item28);
			}
			Trigger.StopAnimation(player);
			ClientEvents.fullblockMove(player, false);
			ClientEvents.freeze(player, false);
			ClientEvents.Client_LockBreak_Close(player);
			sessionData.IsHicjacking = false;
			sessionData.HijackingVehicle = null;
		}
		catch (Exception ex)
		{
			Log.Write("OnLockpickOpen Exception: " + ex.ToString());
		}
	}

	[CustomEvent("Lockpickbroken")]
	public static void OnLockpickBroken(ExtPlayer player)
	{
		try
		{
			if (!CraftToolService.TryFinishCargoLock(player, success: false))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.IsHicjacking)
				{
					sessionData.IsHicjacking = false;
					Trigger.StopAnimation(player);
					ClientEvents.fullblockMove(player, false);
					ClientEvents.freeze(player, false);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LockpickBroken), 3000);
					sessionData.HijackingVehicle = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnLockpickBroken Exception: " + ex.ToString());
		}
	}

	[CustomEvent("LockpickCanceled")]
	public static void OnLockpickCanceled(ExtPlayer player)
	{
		try
		{
			if (!CraftToolService.TryFinishCargoLock(player, success: false))
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null && sessionData.IsHicjacking)
				{
					Trigger.StopAnimation(player);
					ClientEvents.fullblockMove(player, false);
					ClientEvents.freeze(player, false);
					sessionData.IsHicjacking = false;
					sessionData.HijackingVehicle = null;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnLockpickCanceled Exception: " + ex.ToString());
		}
	}
}
