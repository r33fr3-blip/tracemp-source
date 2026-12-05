using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.Organizations.Table.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Hub;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Settings;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Settings;

public class Repository
{
	private static int _moneyAttemptSeq;

	public static void UpdateWarehouseOpen(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateWarehouseOpen(player, TableSideKind.Organization);
	}

	public static void UpdateCraftEnabled(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateCraftEnabled(player, TableSideKind.Organization);
	}

	public static void UpdateStock(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.UpdateStock(player, TableSideKind.Organization);
	}

	public static void CraftMatrixLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMatrixLoad(player, TableSideKind.Organization);
	}

	public static void CraftMatrixSave(ExtPlayer player, string json)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMatrixSave(player, TableSideKind.Organization, json);
	}

	public static void SetCraftAccess(ExtPlayer player, string itemKey, int minRank)
	{
		NeptuneEvo.Table.Settings.Repository.SetCraftAccess(player, TableSideKind.Organization, itemKey, minRank);
	}

	public static void CraftMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		NeptuneEvo.Table.Settings.Repository.CraftMemberMatrixLoad(player, TableSideKind.Organization, memberUuid);
	}

	public static void GunStockMatrixLoad(ExtPlayer player)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMatrixLoad(player, TableSideKind.Organization);
	}

	public static void GunStockMatrixSave(ExtPlayer player, string json)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMatrixSave(player, TableSideKind.Organization, json);
	}

	public static void GunStockMemberMatrixLoad(ExtPlayer player, int memberUuid)
	{
		NeptuneEvo.Table.Settings.Repository.GunStockMemberMatrixLoad(player, TableSideKind.Organization, memberUuid);
	}

	private static void SyncFamilySharedColor(OrganizationData organizationData)
	{
		string value = Main.RgbaToHex(organizationData.Color.Red, organizationData.Color.Green, organizationData.Color.Blue, organizationData.Name ?? "");
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null && organizationMemberData.Id == organizationData.Id)
			{
				Trigger.SetSharedData(player, "family", value);
			}
		}
	}

	private static void NotifyFamilySettingsSaved(OrganizationData organizationData, ExtPlayer player)
	{
		string message = Manager.GetFamilyChatColorPrefix(organizationData) + "[FC] Лидер " + player.Name + " обновил настройки семьи.";
		foreach (ExtPlayer item in Manager.GetMembersInOrganization(organizationData.Id))
		{
			if (!(item == null) && Trigger.IsPlayerTaskAlive(item, item.Value))
			{
				NAPI.Chat.SendChatMessageToPlayer(item, message);
			}
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Настройки семьи обновлены", 3000);
	}

	private static void FinalizeFamilySettingsSave(ExtPlayer player, OrganizationData organizationData, string logMessage)
	{
		NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.None, logMessage);
		SyncFamilySharedColor(organizationData);
		BroadcastHubMeta(organizationData);
		NotifyFamilySettingsSaved(organizationData, player);
		foreach (ExtPlayer item in Manager.GetMembersInOrganization(organizationData.Id))
		{
			if (!(item == null) && Trigger.IsPlayerTaskAlive(item, item.Value))
			{
				NeptuneEvo.Organizations.Table.Player.Repository.MainLoad(item, isLoadLogs: false);
			}
		}
		NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
	}

	public static void UploadFamilyLogo(ExtPlayer player, string base64)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (string.IsNullOrWhiteSpace(base64) || base64.Length > 30000)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изображение слишком большое или пустое", 3000);
				ClientEvents.client_org_main_familyLogo(player, "");
				return;
			}
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					var (ok, urlOrError) = await ImageUploadHelper.UploadAsync(base64).ConfigureAwait(continueOnCapturedContext: false);
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							if (!ok)
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, urlOrError, 4000);
								ClientEvents.client_org_main_familyLogo(player2, "");
							}
							else
							{
								ClientEvents.client_org_main_familyLogo(player2, urlOrError);
							}
						}
					}, "UploadFamilyLogo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\Repository.cs", 143);
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить логотип", 3000);
							ClientEvents.client_org_main_familyLogo(player2, "");
						}
					}, "UploadFamilyLogo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\Repository.cs", 160);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UploadFamilyLogo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\Repository.cs", 137) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static async Task UpdateFamilyInfo(ExtPlayer player, string payload)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return;
			}
			if (!organizationData.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья неактивна", 3000);
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Dictionary<string, string> dictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(payload ?? "{}") ?? new Dictionary<string, string>();
			string title = (dictionary.TryGetValue("title", out var value) ? value : organizationData.Name) ?? "";
			string raw = (dictionary.TryGetValue("tag", out var value2) ? value2 : (organizationData.Tag ?? ""));
			string mainColor = (dictionary.TryGetValue("mainColor", out var value3) ? value3 : "#FFC130");
			string ipadTheme = (dictionary.TryGetValue("theme", out var value4) ? value4 : "black");
			string chatColor;
			if (dictionary.TryGetValue("chatColor", out var value5))
			{
				chatColor = value5;
			}
			else
			{
				chatColor = (dictionary.TryGetValue("blipColor", out var value6) ? value6 : "#456dcb");
			}
			string logoUrl = (dictionary.TryGetValue("logo", out var value7) ? value7 : null);
			if (!OrgNameHelper.TryValidate(title, out title, out string error))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4500);
				return;
			}
			if (!TagHelper.TryValidate(raw, out string normalizedTag, out string error2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error2 ?? "", 4500);
				return;
			}
			if (!string.Equals(organizationData.Tag ?? "", normalizedTag, StringComparison.OrdinalIgnoreCase) && TagHelper.IsTagTaken(normalizedTag, organizationData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Тэг [" + normalizedTag + "] уже занят.", 3000);
				return;
			}
			if (!AppearanceHelper.TryValidate(mainColor, ipadTheme, chatColor, out OrgColorSchemaData schema, out string error3))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error3 ?? "", 4500);
				return;
			}
			bool nameChanged = !(organizationData.Name ?? "").Equals(title, StringComparison.OrdinalIgnoreCase);
			if (nameChanged && OrgNameHelper.IsNameTaken(title, organizationData.Id))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "К сожалению, семья с названием " + title + " уже существует.", 3000);
				return;
			}
			long price = Main.PricesSettings.UpdateOrganizationInfo;
			if (characterData.Money < price)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств ($" + Wallet.Format(price) + ")", 3000);
				return;
			}
			string operationKey = EconomyOperationKeys.ForAttempt("organization", "update_info", characterData.UUID, $"org:{organizationData.Id}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "update_info", price, "orgUpdateInfo").ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств ($" + Wallet.Format(price) + ")", 3000);
				return;
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (nameChanged)
				{
					organizationData.Name = title;
					organizationData.SaveName();
					if (organizationData.StockLabel != null && Main.SafeEntityExists(organizationData.StockLabel))
					{
						organizationData.StockLabel.Text = (organizationData.Stock ? Main.StringToU16("~y~Склад " + title) : Main.StringToU16("~y~Склад " + title + "\n~r~Не активен"));
					}
					HouseManager.SyncOrganizationBlipForOrg(organizationData);
				}
				bool flag = !string.Equals(organizationData.Tag ?? "", normalizedTag, StringComparison.OrdinalIgnoreCase);
				organizationData.Tag = normalizedTag;
				organizationData.IpadTheme = schema.Theme;
				organizationData.ColorSchema = schema;
				organizationData.HasCustomColorSchema = true;
				organizationData.Color = Config.HexToGtaColor(mainColor);
				if (logoUrl != null)
				{
					Uri result;
					if (string.IsNullOrWhiteSpace(logoUrl))
					{
						organizationData.LogoUrl = "";
					}
					else if (logoUrl.Length <= 512 && Uri.TryCreate(logoUrl, UriKind.Absolute, out result) && result.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
					{
						string text = result.Host ?? "";
						if (text.EndsWith("cloud.trace-rp.com", StringComparison.OrdinalIgnoreCase) || text.EndsWith("trace-rp.com", StringComparison.OrdinalIgnoreCase))
						{
							organizationData.LogoUrl = logoUrl;
						}
					}
					organizationData.SaveLogo();
				}
				organizationData.SaveSettings();
				if (flag)
				{
					organizationData.SaveTag();
				}
				organizationData.SaveAppearance();
				GameLog.Money($"player({characterData.UUID})", "server", price, $"UpdateOrgInfo({organizationData.Id})");
				FinalizeFamilySettingsSave(player, organizationData, "Обновил информацию семьи");
			}, "UpdateFamilyInfo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\Repository.cs", 269).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SaveFamilySettings(ExtPlayer player, string slogan, byte salary, string discord, string tag, string mainColor, string ipadTheme, string chatColor)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			if (DateTime.Now < sessionData.TimingsData.NextGlobalChat)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Block10Min), 4500);
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не состоите в семье", 3000);
				return;
			}
			if (!organizationData.Status)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Семья неактивна", 3000);
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			slogan = Main.BlockSymbols(Main.RainbowExploit(slogan ?? ""));
			if (slogan.Length > 65)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слоган слишком длинный", 4500);
				return;
			}
			string testmsg = slogan.ToLower();
			if (Main.stringGlobalBlock.Any((string c) => testmsg.Contains(c)))
			{
				sessionData.TimingsData.NextGlobalChat = DateTime.Now.AddMinutes(10.0);
				Trigger.SendToAdmins(3, "!{#636363}[A] " + LangFunc.GetText(LangType.Ru, DataName.AdminAlertFTableNews, player.Name, player.Value, slogan), 0);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RestrictedWordsTableNews), 15000);
				return;
			}
			if (salary > 3)
			{
				salary = 3;
			}
			discord = discord ?? "";
			string text = organizationData.Tag ?? "";
			string normalized = text;
			bool flag = false;
			if (!string.IsNullOrWhiteSpace(tag) || !string.IsNullOrWhiteSpace(text))
			{
				if (!TagHelper.TryValidate(tag, out normalized, out string error))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "", 4500);
					return;
				}
				flag = !text.Equals(normalized, StringComparison.OrdinalIgnoreCase);
				if (flag && TagHelper.IsTagTaken(normalized, organizationData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Тэг [" + normalized + "] уже занят.", 3000);
					return;
				}
			}
			if (!AppearanceHelper.TryValidate(mainColor, ipadTheme, chatColor, out OrgColorSchemaData schema, out string error2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error2 ?? "", 4500);
				return;
			}
			organizationData.Slogan = slogan;
			organizationData.Salary = salary;
			organizationData.Discord = discord;
			if (flag)
			{
				organizationData.Tag = normalized;
			}
			organizationData.IpadTheme = schema.Theme;
			organizationData.ColorSchema = schema;
			organizationData.HasCustomColorSchema = true;
			organizationData.Color = Config.HexToGtaColor(mainColor);
			organizationData.SaveSettings();
			if (flag)
			{
				organizationData.SaveTag();
			}
			organizationData.SaveAppearance();
			FinalizeFamilySettingsSave(player, organizationData, "Обновил настройки семьи");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SaveLogo(ExtPlayer player, string logoUrl)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null || !organizationData.IsLeader(player.GetUUID()))
			{
				return;
			}
			if (string.IsNullOrEmpty(logoUrl))
			{
				organizationData.LogoUrl = "";
			}
			else
			{
				if (logoUrl.Length > 512)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ссылка на логотип слишком длинная", 3000);
					return;
				}
				if (!Uri.TryCreate(logoUrl, UriKind.Absolute, out Uri result) || !result.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на логотип", 3000);
					return;
				}
				string text = result.Host ?? "";
				if (!text.EndsWith("cloud.trace-rp.com", StringComparison.OrdinalIgnoreCase) && !text.EndsWith("trace-rp.com", StringComparison.OrdinalIgnoreCase))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Разрешены только ссылки с облака сервера", 3000);
					return;
				}
				organizationData.LogoUrl = logoUrl;
			}
			organizationData.SaveLogo();
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Логотип семьи обновлён", 3000);
			string a = organizationData.LogoUrl ?? "";
			ClientEvents.client_org_main_familyLogo(player, a);
			foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				OrganizationMemberData organizationMemberData = player2.GetOrganizationMemberData();
				if (organizationMemberData != null && organizationMemberData.Id == organizationData.Id && !(player2 == player))
				{
					ClientEvents.client_org_main_familyLogo(player2, a);
				}
			}
			NeptuneEvo.Organizations.Table.Player.Repository.MainLoad(player);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void BroadcastHubMeta(OrganizationData organizationData)
	{
		if (organizationData == null)
		{
			return;
		}
		string a = NeptuneEvo.Table.Hub.Repository.BuildHubMetaJson(organizationData);
		foreach (ExtPlayer item in Manager.GetMembersInOrganization(organizationData.Id))
		{
			if (!(item == null) && Trigger.IsPlayerTaskAlive(item, item.Value))
			{
				ClientEvents.client_org_main_hubMeta(item, a);
			}
		}
	}

	public static void GetFamilyLogo(ExtPlayer player)
	{
		try
		{
			OrganizationData? organizationData = player.GetOrganizationData();
			string a = organizationData?.LogoUrl ?? "";
			ClientEvents.client_org_main_familyLogo(player, a);
			string a2 = organizationData?.Name ?? "";
			ClientEvents.client_org_main_familyName(player, a2);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void SetOrgHouse(ExtPlayer player, int houseId)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			if (houseId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный дом", 3000);
				return;
			}
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == houseId);
			if (house == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дом не найден", 3000);
				return;
			}
			if (house.OwnerUuid != player.GetUUID())
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот дом вам не принадлежит", 3000);
				return;
			}
			if (house.Type < 0 || house.Type >= HouseManager.HouseTypeList.Count)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот дом не подходит для штаба организации", 4500);
				return;
			}
			HouseType houseType = HouseManager.HouseTypeList[house.Type];
			if (houseType.CraftPosition == null || houseType.StoragePosition == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот дом не подходит для штаба организации", 4500);
				return;
			}
			OrganizationData organizationDataByHouseId = Manager.GetOrganizationDataByHouseId(houseId);
			if (organizationDataByHouseId != null && organizationDataByHouseId.Id != organizationData.Id)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот дом уже используется другой организацией", 4500);
				return;
			}
			if (organizationData.HouseId == houseId)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Этот дом уже выбран как штаб", 3000);
				return;
			}
			int oldHouseId = organizationData.HouseId;
			if (oldHouseId > 0)
			{
				House? house2 = HouseManager.Houses.FirstOrDefault((House h) => h.ID == oldHouseId);
				house2?.DestroyOrganizationPlaces();
				house2?.UpdateLabel();
			}
			organizationData.HouseId = houseId;
			house.UpdateLabel();
			RefreshOrganizationGarageBlips(organizationData);
			OrganizationData orgToSave = organizationData;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await orgToSave.Save(db);
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetOrgHouse", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Settings\\Repository.cs", 599) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Manager.SendOrgMessage(organizationData.Id, $"Лидер назначил штаб: дом №{houseId}");
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Штаб организации: дом №{houseId}", 3000);
			NeptuneEvo.Organizations.Table.Logs.Repository.AddLogs(player, OrganizationLogsType.None, $"Назначен штаб: дом №{houseId}");
			NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "familyInfo");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void RefreshOrganizationGarageBlips(OrganizationData organizationData)
	{
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player == null || !player.Exists)
			{
				continue;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData == null || organizationMemberData.Id != organizationData.Id)
			{
				continue;
			}
			GarageWorldMarkers.ClearFamily(player);
			if (!organizationData.IsLeader(player.GetUUID()) && organizationData.HouseId > 0)
			{
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
				if (house != null && house.IsOwned && house.GarageID > 0 && GarageManager.Garages.ContainsKey(house.GarageID))
				{
					GarageWorldMarkers.SyncFamily(player, GarageManager.Garages[house.GarageID].Position);
				}
			}
		}
	}
}
