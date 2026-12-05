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
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.FamilyZones;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Player;
using NeptuneEvo.Organizations.Table.Settings;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Create;

public static class Repository
{
	private static readonly nLog Log = new nLog("Organizations.Create");

	private static int _moneyAttemptSeq;

	private static readonly ConcurrentDictionary<int, int> PendingLogoOrgByPlayer = new ConcurrentDictionary<int, int>();

	public static void Init(ExtPlayer player)
	{
		try
		{
			if (player.IsInVehicle)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			CharacterData characterData = player.GetCharacterData();
			if (accountData == null || characterData == null)
			{
				return;
			}
			House house = HouseManager.GetHouse(player, checkOwner: true);
			JObject value = null;
			if (house != null && Config.IsHouseEligibleForHq(house))
			{
				value = new JObject
				{
					["id"] = house.ID,
					["garage"] = Config.GetHouseGarageSlots(house)
				};
			}
			JArray jArray = new JArray();
			if (Config.OfficesEnabled)
			{
				foreach (OrgOfficeSlot item in Config.GetOfficeCatalog())
				{
					jArray.Add(new JObject
					{
						["id"] = item.Id,
						["address"] = item.Address,
						["price"] = item.Price,
						["royalty"] = item.Royalty,
						["rooms"] = item.Rooms,
						["freeRooms"] = Config.GetFreeRooms(item.Id),
						["garageMin"] = item.GarageMin,
						["garageMax"] = item.GarageMax,
						["cam"] = new JObject
						{
							["x"] = item.CamPosition?.X ?? 0f,
							["y"] = item.CamPosition?.Y ?? 0f,
							["z"] = item.CamPosition?.Z ?? 0f,
							["lx"] = item.CamLookAt?.X ?? 0f,
							["ly"] = item.CamLookAt?.Y ?? 0f,
							["lz"] = item.CamLookAt?.Z ?? 0f
						}
					});
				}
			}
			JObject jObject = new JObject
			{
				["createPrice"] = Main.PricesSettings.CreateOrgPrice,
				["traceCoins"] = accountData.TraceCoins,
				["house"] = value,
				["offices"] = jArray
			};
			ClientEvents.client_org_create_init(player, jObject.ToString(Formatting.None));
		}
		catch (Exception arg)
		{
			Log.Write($"Init Exception: {arg}");
		}
	}

	public static async Task CreateFamily(ExtPlayer player, bool isCrime, string orgName, string tag, string mainColor, string ipadTheme, string chatColor, string hqType, int officeId, string logoExt)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.GetAccountData() == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
			}
			else
			{
				if (player.IsOrganizationMemberData())
				{
					return;
				}
				if (characterData.AdminLVL == 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недоступно для администрации.", 3000);
					ClientEvents.client_org_create_close(player);
					return;
				}
				if (characterData.Warns >= 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для создания семьи Вы не должны иметь предупреждений (Warns).", 3000);
					ClientEvents.client_org_create_close(player);
					return;
				}
				if (characterData.LVL < 3)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Для создания семьи необходим как минимум 3 уровень.", 3000);
					ClientEvents.client_org_create_close(player);
					return;
				}
				if (!OrgNameHelper.TryValidate(orgName, out orgName, out string error))
				{
					if (OrgNameHelper.HitsGlobalBlock(orgName))
					{
						sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
						Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, orgName), 0);
						ClientEvents.client_org_create_close(player);
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4500);
					return;
				}
				if (!TagHelper.TryValidate(tag, out tag, out string error2))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error2 ?? "", 4500);
					return;
				}
				if (string.IsNullOrWhiteSpace(mainColor) || string.IsNullOrWhiteSpace(chatColor))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выберите основной цвет и цвет семейного чата.", 3000);
					return;
				}
				ipadTheme = (ipadTheme ?? "black").ToLower();
				if (ipadTheme != "white")
				{
					ipadTheme = "black";
				}
				hqType = (hqType ?? "").ToLower();
				if (hqType != "house" && hqType != "office")
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Выберите штаб-квартиру.", 3000);
					return;
				}
				if (hqType == "office" && !Config.OfficesEnabled)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Система офисов временно недоступна. Используйте дом как штаб.", 4500);
					return;
				}
				logoExt = (logoExt ?? "").ToLower();
				if (!new string[3] { "png", "jpg", "jpeg" }.Contains(logoExt))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Загрузите логотип (.png или .jpg).", 3000);
					return;
				}
				if (OrgNameHelper.IsNameTaken(orgName))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + orgName + " уже существует.", 3000);
					return;
				}
				if (TagHelper.IsTagTaken(tag))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Тэг [" + tag + "] уже занят.", 3000);
					return;
				}
				House house = null;
				int houseId = -1;
				int officeSlotId = -1;
				long moneyCost = Main.PricesSettings.CreateOrgPrice;
				if (hqType == "house")
				{
					house = HouseManager.GetHouse(player, checkOwner: true);
					if (house == null || !Config.IsHouseEligibleForHq(house))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ваш дом не подходит для штаба семьи (нужен гараж от 4 мест и крафт/склад).", 4500);
						return;
					}
					if (house.OwnerUuid != characterData.UUID)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дом должен принадлежать вам.", 3000);
						return;
					}
					if (Manager.GetOrganizationDataByHouseId(house.ID) != null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот дом уже используется организацией.", 4500);
						return;
					}
					houseId = house.ID;
				}
				else
				{
					OrgOfficeSlot office = Config.GetOffice(officeId);
					if (office == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Офис не найден.", 3000);
						return;
					}
					if (Config.GetFreeRooms(officeId) <= 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этом офисе нет свободных помещений.", 3000);
						return;
					}
					officeSlotId = officeId;
					moneyCost += office.Royalty * 7;
					moneyCost += office.Price / 100;
				}
				string createFamilyOp = EconomyOperationKeys.ForAttempt("organization", "create_family", player.GetUUID(), $"cost:{moneyCost}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
				if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, createFamilyOp, "organization", "create_family", moneyCost, "createFamily")))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У Вас не хватает денег для создания семьи.", 3000);
					ClientEvents.client_org_create_close(player);
					return;
				}
				OrgColorSchemaData colorSchema = new OrgColorSchemaData
				{
					MainColor = mainColor,
					Theme = ipadTheme,
					BackgroundColor = Config.ThemeBackground(ipadTheme),
					ChatColor = chatColor
				};
				Color gtaColor = Config.HexToGtaColor(mainColor);
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						DateTime now = DateTime.Now;
						await using ServerBD db = ServerDb.OpenMain();
						int id = await db.InsertWithInt32IdentityAsync(new global::Database.Organizations
						{
							OwnerUUID = characterData.UUID,
							Name = orgName,
							Tag = tag,
							IpadTheme = ipadTheme,
							ColorSchema = JsonConvert.SerializeObject(colorSchema),
							OfficeUP = 0,
							OfficeSlotId = officeSlotId,
							Customs = 0,
							Stock = 0,
							CrimeOptions = Convert.ToSByte(isCrime),
							PistolScheme = 0,
							PistolMk2Scheme = 0,
							Pistol50Scheme = 0,
							HeavyPistolScheme = 0,
							PumpShotgunScheme = 0,
							DoubleBarrelShotgunScheme = 0,
							SawnOffShotgunScheme = 0,
							MiniSMGScheme = 0,
							SMGMk2Scheme = 0,
							MachinePistolScheme = 0,
							MicroSMGScheme = 0,
							CombatPDWScheme = 0,
							CompactRifleScheme = 0,
							AssaultRifleScheme = 0,
							ArmorScheme = 0,
							Drugs = 0,
							Mats = 0,
							MedKits = 0,
							Money = 0L,
							Weapons = "[]",
							IsOpen = 0,
							Status = (sbyte)1,
							Ranks = JsonConvert.SerializeObject(Manager.OrganizationDefaultRanks),
							Discord = "",
							Salary = 0,
							Color = JsonConvert.SerializeObject(gtaColor),
							Date = now,
							Slogan = "",
							AttackingCount = "{}",
							ProtectingCount = "{}",
							HouseId = houseId,
							BoardsList = "",
							LogoUrl = "",
							OrgLevel = 1,
							OrgExp = 0,
							Reputation = 0,
							MemberSlotsLevel = 0,
							MaxMembers = 20
						});
						PendingLogoOrgByPlayer[characterData.UUID] = id;
						Trigger.SetMainTask(() =>
						{
							try
							{
								if (!FinalizeOrganization(player, id, orgName, tag, isCrime, gtaColor, colorSchema, ipadTheme, houseId, officeSlotId, house, moneyCost))
								{
									ClientEvents.client_org_create_createFamilyResult(player, false, -1, "", "");
								}
								else
								{
									ClientEvents.client_org_create_createFamilyResult(player, true, id, "", logoExt);
								}
							}
							catch (Exception e2)
							{
								NeptuneEvo.Debugs.Repository.Exception(e2);
								ClientEvents.client_org_create_createFamilyResult(player, false, -1, "", "");
							}
						}, "CreateFamily", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Create\\Repository.cs", 361);
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
						EconomyMoneyDebit.EnqueueRefund(createFamilyOp, "organization", player.GetUUID(), moneyCost, "createFamilyRefund");
						Trigger.SetMainTask(() =>
						{
							ClientEvents.client_org_create_createFamilyResult(player, false, -1, "", "");
						}, "CreateFamily", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Create\\Repository.cs", 384);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CreateFamily", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Create\\Repository.cs", 300) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Repository admit rejected");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CreateFamily Exception: {arg}");
		}
	}

	private static bool FinalizeOrganization(ExtPlayer player, int id, string orgName, string tag, bool isCrime, Color gtaColor, OrgColorSchemaData colorSchema, string ipadTheme, int houseId, int officeSlotId, House? house, long moneyCost)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		OrganizationData organizationData = new OrganizationData
		{
			Id = id,
			OwnerUUID = characterData.UUID,
			Name = orgName,
			Tag = tag,
			IpadTheme = ipadTheme,
			ColorSchema = colorSchema,
			HasCustomColorSchema = true,
			Status = true,
			Ranks = (NeptuneEvo.Utils.Repository.Clone(Manager.OrganizationDefaultRanks) ?? new Dictionary<int, RankData>(Manager.OrganizationDefaultRanks)),
			DefaultAccess = Manager.OrganizationDefaultAccess.ToList(),
			Date = DateTime.Now,
			Discord = "",
			Color = gtaColor,
			HouseId = houseId,
			OfficeSlotId = officeSlotId,
			OrgLevel = 1,
			OrgExp = 0,
			Reputation = 0,
			MemberSlotsLevel = 0,
			MaxMembers = 20
		};
		organizationData.CrimeOptions = isCrime;
		if (organizationData.CrimeOptions)
		{
			organizationData.DefaultAccess.Add(RankToAccess.OrgCrime);
			organizationData.DefaultAccess.Add(RankToAccess.InCar);
			organizationData.DefaultAccess.Add(RankToAccess.Pull);
			organizationData.DefaultAccess.Add(RankToAccess.Cuff);
			FamilyCaptureConfig.ApplyCaptureAccess(organizationData, enabled: true);
		}
		Manager.CreateOrgOfficeExitColShape(organizationData);
		organizationData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~y~Склад " + orgName + "\n~r~Не активен"), Manager.StockPositions[0], 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, organizationData.GetDimension());
		Manager.RegisterOrganization(organizationData);
		if (!Manager.EnsureCreatedOrganizationOwner(player, organizationData))
		{
			return false;
		}
		Manager.SendPlayer(player);
		EventSys.SendCoolMsg(player, "Семья", "Создание семьи", "Поздравляем Вас с регистрацией собственной семьи - " + orgName + "!", "", 10000);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Поздравляем Вас с регистрацией собственной семьи - " + orgName + "!", 5000);
		GameLog.Money($"player({characterData.UUID})", "server", moneyCost, $"CreateOrg({id})");
		house?.UpdateLabel();
		return true;
	}

	public static void Complete(ExtPlayer player, int orgId, string logoUrl)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!PendingLogoOrgByPlayer.TryRemove(characterData.UUID, out var value) || value != orgId)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить логотип.", 3000);
				return;
			}
			OrganizationData organizationData = Manager.GetOrganizationData(orgId);
			if (organizationData == null || !organizationData.IsLeader(characterData.UUID))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Организация не найдена.", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(logoUrl))
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Семья создана без логотипа.", 3000);
				return;
			}
			if (logoUrl.Length > 512)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ссылка на логотип слишком длинная.", 3000);
				return;
			}
			if (!Uri.TryCreate(logoUrl, UriKind.Absolute, out Uri result) || !result.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на логотип.", 3000);
				return;
			}
			string text = result.Host ?? "";
			if (!text.EndsWith("cloud.trace-rp.com", StringComparison.OrdinalIgnoreCase) && !text.EndsWith("trace-rp.com", StringComparison.OrdinalIgnoreCase))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разрешены только ссылки с облака сервера.", 3000);
				return;
			}
			organizationData.LogoUrl = logoUrl;
			organizationData.SaveLogo();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Логотип семьи загружен.", 3000);
			NeptuneEvo.Organizations.Table.Settings.Repository.BroadcastHubMeta(organizationData);
			NeptuneEvo.Organizations.Table.Player.Repository.MainLoad(player, isLoadLogs: false);
		}
		catch (Exception arg)
		{
			Log.Write($"Complete Exception: {arg}");
		}
	}
}
