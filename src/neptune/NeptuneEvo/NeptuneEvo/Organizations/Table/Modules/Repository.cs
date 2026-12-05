using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Organizations.Table.Logs;
using NeptuneEvo.Organizations.Table.Modules.Blacklist;
using NeptuneEvo.Organizations.Table.Settings;
using NeptuneEvo.Organizations.Table.Upgrate;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Modules;

public class Repository
{
	private static readonly nLog Log = new nLog("Repository");

	private static int _moneyAttemptSeq;

	public static void Load(ExtPlayer player, string module, string? tab = null)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			if (module == "cameras")
			{
				GovModuleHelpers.LoadCamerasAsync(player, null, isOrg: true);
			}
			return;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			if (module == "cameras")
			{
				GovModuleHelpers.LoadCamerasAsync(player, null, isOrg: true);
			}
		}
		else
		{
			if (NeptuneEvo.Table.Modules.Repository.TryLoadCommon(player, TableSideKind.Organization, module, tab))
			{
				return;
			}
			switch (module)
			{
			case "perkTree":
				GovModuleHelpers.LoadPerkTreeOrgAsync(player, organizationData);
				break;
			case "contracts":
				GovModuleHelpers.LoadContractsAsync(player, organizationData);
				break;
			case "captureMap":
				CaptureMapHelper.LoadFamilyAsync(player, organizationData);
				break;
			case "familyInfo":
				try
				{
					bool flag = organizationData.IsLeader(player.GetUUID());
					string text = (organizationData.IpadTheme ?? "black").ToLower();
					if (text != "white")
					{
						text = "black";
					}
					Color color = organizationData.Color;
					OrgColorSchemaData orgColorSchemaData = ((organizationData.HasCustomColorSchema && organizationData.ColorSchema != null) ? organizationData.ColorSchema : new OrgColorSchemaData
					{
						MainColor = ((color.Red != 0 || color.Green != 0 || color.Blue != 0) ? $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}" : "#FFC130"),
						Theme = text,
						BackgroundColor = Config.ThemeBackground(text),
						ChatColor = (organizationData.ColorSchema?.ChatColor ?? "#456dcb")
					});
					int current = 0;
					if (Manager.AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value) && value != null)
					{
						current = value.Count;
					}
					int num = organizationData.Vehicles?.Count ?? 0;
					int num2 = 0;
					List<object> list = new List<object>();
					if (organizationData.IsFrozen())
					{
						NeptuneEvo.Organizations.Freeze.Repository.OrganizationFreezeData freezeData = NeptuneEvo.Organizations.Freeze.Repository.GetFreezeData(organizationData.Id);
						list.Add(new
						{
							type = "frozen",
							title = "Организация заморожена",
							received = (freezeData?.CreatedDate.ToString("dd.MM.yyyy HH:mm") ?? DateTime.Now.ToString("dd.MM.yyyy HH:mm")),
							reason = (freezeData?.Reason ?? "")
						});
					}
					if (organizationData.HouseId > 0)
					{
						House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
						if (house != null)
						{
							num2 = GarageManager.GetGarageSlotsForHouse(house);
							long num3 = ((house.Price == 0L) ? 0 : Convert.ToInt64((double)house.Price / 100.0 * HouseManager.HouseTax));
							long num4 = ((house.BankID > 0) ? Bank.GetBalance(house.BankID) : 0);
							int num5 = (int)((num3 > 0 && num4 > 0) ? Math.Min(2147483647L, num4 / num3) : 0);
							DateTime dateTime = DateTime.Now.AddHours(num5);
							long dayRoyalty = num3 * 24;
							int num6 = ATM.GetMaxDays(player);
							if (num6 < 1)
							{
								num6 = 14;
							}
							list.Add(new
							{
								type = "tax",
								title = $"Дом #{house.ID}",
								propType = "house",
								royaltyType = "money",
								dayRoyalty = dayRoyalty,
								paidUntil = dateTime.ToString("dd.MM.yyyy HH:mm"),
								payLimit = num6,
								hoursLeft = num5,
								houseBank = num4
							});
						}
					}
					FamilyWarehouseConfig.Building building = FamilyWarehouseConfig.FromSlot(organizationData.WarehouseSlot);
					if (building != null)
					{
						bool flag2 = organizationData.WarehouseAuctionId > 0;
						list.Add(new
						{
							type = (flag2 ? "frozen" : "tax"),
							title = $"Склад №{building.Id} | {building.Size}",
							propType = "warehouse",
							royaltyType = "money",
							dayRoyalty = FamilyWarehouseTax.Daily(building),
							paidUntil = organizationData.WarehouseTaxPaidUntil.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
							payLimit = FamilyWarehouseTax.PaymentDays(organizationData.WarehouseTaxPaidUntil),
							capacity = building.Capacity,
							slot = organizationData.WarehouseSlot,
							salePrice = building.Price * 75 / 100,
							canSell = FamilyWarehouses.CanSellFromTablet(player, organizationData.WarehouseSlot),
							canPay = (FamilyWarehouseTax.SchemaReady && !organizationData.IsFrozen() && !flag2 && organizationData.WarehouseTaxPaidUntil.AddDays(7.0) > DateTime.UtcNow),
							received = (flag2 ? "Склад выставлен на аукцион за неуплату налога" : "")
						});
					}
					if (num2 <= 0)
					{
						num2 = Math.Max(num, 4);
					}
					OrganizationProgress.EnsureDefaults(organizationData);
					int orgLevel = organizationData.OrgLevel;
					int? needExp = ((orgLevel >= 100) ? ((int?)null) : new int?(OrganizationProgress.NeedExpForLevel(orgLevel)));
					int orgExp = organizationData.OrgExp;
					int reputation = organizationData.Reputation;
					int maxMembers = organizationData.MaxMembers;
					long updatePrice = Main.PricesSettings?.UpdateOrganizationInfo ?? 200000;
					ClientEvents.client_org_main_familyInfoInit(player, JsonConvert.SerializeObject(new
					{
						family = new
						{
							title = organizationData.Name,
							tag = (organizationData.Tag ?? ""),
							logo = (organizationData.LogoUrl ?? ""),
							money = organizationData.Money,
							reputation = reputation,
							level = orgLevel,
							exp = orgExp,
							needExp = needExp,
							mainColor = (orgColorSchemaData.MainColor ?? "#FFC130"),
							theme = (orgColorSchemaData.Theme ?? text),
							chatColor = (orgColorSchemaData.ChatColor ?? "#456dcb"),
							leaderId = organizationData.OwnerUUID
						},
						garage = new
						{
							current = num,
							max = num2
						},
						members = new
						{
							current = current,
							total = maxMembers
						},
						messages = list,
						isLeader = flag,
						canEditSettings = (flag && organizationData.Status),
						updatePrice = updatePrice,
						settingsForm = new
						{
							slogan = (organizationData.Slogan ?? ""),
							salary = organizationData.Salary,
							discord = (organizationData.Discord ?? ""),
							tag = (organizationData.Tag ?? ""),
							title = organizationData.Name,
							logo = (organizationData.LogoUrl ?? ""),
							appearance = new
							{
								theme = (orgColorSchemaData.Theme ?? text),
								mainColor = (orgColorSchemaData.MainColor ?? "#FFC130"),
								chatColor = (orgColorSchemaData.ChatColor ?? "#456dcb")
							}
						}
					}));
					break;
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					break;
				}
			case "laws":
				GovModuleHelpers.LoadLawsAsync(player, isOrg: true, tab);
				break;
			case "taxation":
				GovModuleHelpers.LoadTaxationAsync(player, isOrg: true);
				break;
			case "financing":
			{
				FractionData fractionData3 = NeptuneEvo.Fractions.Manager.GetFractionData(6);
				if (fractionData3 != null)
				{
					GovModuleHelpers.LoadFinancingAsync(player, fractionData3, isOrg: true, tab);
					break;
				}
				ClientEvents.client_org_main_financingInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = "",
					Rows = Array.Empty<object>()
				}));
				break;
			}
			case "dispatcher":
			{
				FractionData fractionData2 = NeptuneEvo.Fractions.Manager.GetFractionData(6);
				if (fractionData2 != null)
				{
					GovModuleHelpers.LoadDispatcherAsync(player, fractionData2, isOrg: true, tab);
					break;
				}
				ClientEvents.client_org_main_dispatcherInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = "",
					Rows = Array.Empty<object>()
				}));
				break;
			}
			case "advertisement":
				GovModuleHelpers.LoadAdvertisementAsync(player, isOrg: true, tab);
				break;
			case "cameras":
			{
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(7);
				GovModuleHelpers.LoadCamerasAsync(player, fractionData, isOrg: true);
				break;
			}
			default:
			{
				List<object> rows = DataBuilder.BuildRows(player, module, organizationData);
				Trigger.ClientEvent(player, "client.org.main." + module + "Init", JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = (tab ?? ""),
					Rows = rows
				}));
				break;
			}
			}
		}
	}

	public static async Task BalanceAction(ExtPlayer player, string type, long amount, string comment)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BalanceAction(live, type, amount, comment);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 286) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(amount, 100000000000L))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная сумма", 3000);
			return;
		}
		comment = (string.IsNullOrWhiteSpace(comment) ? "—" : comment.Trim());
		if (comment.Length > 64)
		{
			comment = comment.Substring(0, 64);
		}
		string text = type;
		if (!(text == "replenish"))
		{
			if (!(text == "withdraw"))
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()) && !player.IsOrganizationAccess(RankToAccess.TakeMoney, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			SemaphoreSlim withdrawGate = TreasuryBalance.OrganizationGate(organizationData.Id);
			await withdrawGate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				if (organizationData.Money < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на балансе", 3000);
					return;
				}
				long next = organizationData.Money;
				long before = next - amount;
				if (!(await EconomyGrants.CreditCharacterAsync(EconomyOperationKeys.ForAttempt("organization", "tablet_withdraw", characterData.UUID, $"org:{organizationData.Id}:amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()), "organization", "tablet_withdraw", characterData.UUID, amount, "tabletBalanceWithdraw", null, requireFunds: false, TreasuryBalance.SetOrganization(organizationData.Id, before)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать средства", 3000);
					return;
				}
				organizationData.Money = TreasuryBalance.Merge(organizationData.Money, next, before);
			}
			finally
			{
				withdrawGate.Release();
			}
			GameLog.Money($"org({organizationData.Id})", $"player({characterData.UUID})", amount, "tabletBalanceWithdraw");
			string orgWithdrawLogText = "$" + Wallet.Format(amount) + " (" + comment + ")";
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Снято $" + Wallet.Format(amount), 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await NeptuneEvo.Organizations.Table.Logs.Repository.AddLogsAsync(player, OrganizationLogsType.TakeMoney, orgWithdrawLogText, BalanceLogKind.Withdraw);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				BalanceHelper.RefreshOrganizationBalance(player, organizationData);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 423) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (characterData.Money < amount)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
			return;
		}
		SemaphoreSlim gate = TreasuryBalance.OrganizationGate(organizationData.Id);
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (characterData.Money < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
				return;
			}
			long before = organizationData.Money;
			long next = before + amount;
			string operationKey = EconomyOperationKeys.ForAttempt("organization", "tablet_deposit", characterData.UUID, $"org:{organizationData.Id}:amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "organization", "tablet_deposit", amount, "tabletBalanceReplenish", null, TreasuryBalance.SetOrganization(organizationData.Id, next)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
				return;
			}
			organizationData.Money = TreasuryBalance.Merge(organizationData.Money, before, next);
		}
		finally
		{
			gate.Release();
		}
		GameLog.Money($"player({characterData.UUID})", $"org({organizationData.Id})", amount, "tabletBalanceReplenish");
		string orgReplenishLogText = "$" + Wallet.Format(amount) + " (" + comment + ")";
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Баланс пополнен на $" + Wallet.Format(amount), 3000);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await NeptuneEvo.Organizations.Table.Logs.Repository.AddLogsAsync(player, OrganizationLogsType.TakeMoney, orgReplenishLogText, BalanceLogKind.Replenish);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			BalanceHelper.RefreshOrganizationBalance(player, organizationData);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 363) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void BlacklistAdd(ExtPlayer player, string name, string uid, string reason)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null || !player.IsOrganizationAccess(RankToAccess.BlacklistManage))
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(uid))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите Static ID", 3000);
			return;
		}
		if (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
			return;
		}
		if (string.IsNullOrWhiteSpace(name))
		{
			if (int.TryParse(uid, out var result))
			{
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(result);
				name = ((playerByUUID != null) ? playerByUUID.Name : uid);
			}
			else
			{
				name = uid;
			}
		}
		NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.Add(organizationMemberData.Id, name, uid, reason, player.Name, player.GetUUID().ToString());
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Игрок добавлен в чёрный список", 3000);
		Load(player, "blacklist");
	}

	public static void BlacklistRemove(ExtPlayer player, string uid, string reason)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData != null && player.IsOrganizationAccess(RankToAccess.BlacklistManage) && !string.IsNullOrWhiteSpace(uid))
		{
			if (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			NeptuneEvo.Organizations.Table.Modules.Blacklist.Repository.Remove(organizationMemberData.Id, uid, reason, player.Name, player.GetUUID().ToString());
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Игрок удалён из чёрного списка", 3000);
			Load(player, "blacklist");
		}
	}

	public static void PerkTreeBuy(ExtPlayer player, string type)
	{
		NeptuneEvo.Organizations.Table.Upgrate.Repository.OnBuy(player, type);
		Load(player, "perkTree");
	}

	public static void DatabaseSearch(ExtPlayer player, string query, string tab)
	{
		if (player.GetOrganizationMemberData() != null && TabletDatabaseAuth.TryAuthorizeDatabase(player, out string _))
		{
			OrgDatabaseSearchHelper.SearchAsync(player, query, tab);
		}
	}

	public static void DatabasePlayerLoad(ExtPlayer player, string uid, string tab)
	{
		if (player.GetOrganizationMemberData() != null && TabletDatabaseAuth.TryAuthorizeDatabase(player, out string _))
		{
			OrgDatabaseSearchHelper.LoadPlayerCardAsync(player, uid, tab);
		}
	}

	public static async Task BonusPay(ExtPlayer player, string uid, long sum, string comment)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BonusPay(live, uid, sum, comment).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 551) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		OrganizationMemberData memberOrganizationData = player.GetOrganizationMemberData();
		if (memberOrganizationData == null)
		{
			return;
		}
		int issuerPlayerId = player.Value;
		int issuerUuid = player.GetUUID();
		if (string.IsNullOrWhiteSpace(comment) || comment.Length < 2 || comment.Length > 45)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Комментарий должен быть от 2 до 45 символов", 4500);
			return;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(memberOrganizationData.Id);
		if (organizationData == null)
		{
			return;
		}
		if (!organizationData.IsLeader(issuerUuid) && !player.IsOrganizationAccess(RankToAccess.TakeMoney, notify: false))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Недостаточно прав");
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(sum, 100000000000L))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Некорректная сумма");
			return;
		}
		if (sum < 1 || organizationData.Money < sum)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Недостаточно средств");
			return;
		}
		int targetUuid = (int.TryParse(uid, out var result) ? result : (-1));
		if (targetUuid <= 0)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Некорректный UID");
			return;
		}
		OrganizationMemberData targetMemberData = Manager.GetOrganizationMemberData(targetUuid, memberOrganizationData.Id);
		if (targetMemberData == null)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Участник не найден в семье");
			return;
		}
		ExtPlayer target = Main.GetPlayerByUUID(targetUuid);
		if (target == null)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Игрок должен быть в сети для получения премии");
			return;
		}
		SemaphoreSlim gate = TreasuryBalance.OrganizationGate(organizationData.Id);
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (organizationData.Money < sum)
			{
				await NotifyIssuerAsync(NotifyType.Error, "Недостаточно средств");
				return;
			}
			long before = organizationData.Money;
			long next = before - sum;
			if (!(await EconomyGrants.CreditCharacterAsync(EconomyOperationKeys.ForAttempt("organization", "tablet_bonus", targetUuid, $"org:{organizationData.Id}:amt:{sum}:from:{issuerUuid}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()), "organization", "tablet_bonus", targetUuid, sum, "tabletBonusPay", null, requireFunds: false, TreasuryBalance.SetOrganization(organizationData.Id, next)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				await NotifyIssuerAsync(NotifyType.Error, "Не удалось выдать премию");
				return;
			}
			organizationData.Money = TreasuryBalance.Merge(organizationData.Money, before, next);
		}
		finally
		{
			gate.Release();
		}
		GameLog.Money($"org({organizationData.Id})", $"player({targetUuid})", sum, "tabletBonusPay");
		string targetName = (string.IsNullOrWhiteSpace(targetMemberData.Name) ? uid : targetMemberData.Name);
		string formattedSum = Wallet.Format(sum);
		string issuerName = (string.IsNullOrWhiteSpace(memberOrganizationData.Name) ? "Игрок" : memberOrganizationData.Name.Replace('_', ' '));
		string issuerLogText = $"{targetName} ({targetUuid}): ${formattedSum} ({comment})";
		string memberLogText = "$" + formattedSum + " от " + issuerName + ": " + comment;
		int targetPlayerId = target.Value;
		int orgIdForLog = memberOrganizationData.Id;
		byte targetRank = targetMemberData.Rank;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			if (Main.PlayerIdToEntity.TryGetValue(targetPlayerId, out ExtPlayer value) && value != null)
			{
				Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили премию $" + formattedSum + " от " + issuerName + ": " + comment, 5000);
			}
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && value2 != null)
			{
				Notify.Send(value2, NotifyType.Success, NotifyPosition.BottomCenter, "Премия выдана", 3000);
				BonusesHelper.RefreshOrg(value2, organizationData);
			}
		}, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 670).ConfigureAwait(continueOnCapturedContext: false);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value) && !(value == null))
			{
				await NeptuneEvo.Organizations.Table.Logs.Repository.AddLogsAsync(value, OrganizationLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusIssue);
				await NeptuneEvo.Organizations.Table.Logs.Repository.AddMemberLogAsync(orgIdForLog, targetName, targetUuid, targetRank, OrganizationLogsType.TakeMoney, memberLogText, BalanceLogKind.Bonus);
			}
		}, issuerPlayerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 684) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		async Task NotifyIssuerAsync(NotifyType type, string message, int duration = 3000)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.IsPlayerTaskAlive(issuerPlayerId) && Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value) && !(value == null))
				{
					Notify.Send(value, type, NotifyPosition.BottomCenter, message, duration);
				}
			}, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 568).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task BonusesPayAll(ExtPlayer player, long sum, string comment)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BonusesPayAll(live, sum, comment).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 706) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		OrganizationMemberData memberOrganizationData = player.GetOrganizationMemberData();
		if (memberOrganizationData == null)
		{
			return;
		}
		int issuerPlayerId = player.Value;
		int issuerUuid = player.GetUUID();
		if (string.IsNullOrWhiteSpace(comment) || comment.Length < 2 || comment.Length > 45)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Комментарий должен быть от 2 до 45 символов", 4500);
			return;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(memberOrganizationData.Id);
		if (organizationData == null)
		{
			return;
		}
		if (!organizationData.IsLeader(issuerUuid) && !player.IsOrganizationAccess(RankToAccess.TakeMoney, notify: false))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Недостаточно прав");
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(sum, 100000000000L))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Некорректная сумма");
			return;
		}
		List<(int playerId, int uuid, string name, int rank)> recipients = new List<(int, int, string, int)>();
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player2 == null))
			{
				OrganizationMemberData organizationMemberData = player2.GetOrganizationMemberData();
				if (organizationMemberData != null && organizationMemberData.Id == organizationData.Id)
				{
					recipients.Add((player2.Value, organizationMemberData.UUID, organizationMemberData.Name ?? "", organizationMemberData.Rank));
				}
			}
		}
		if (recipients.Count == 0)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Нет участников в сети");
			return;
		}
		long total = sum * recipients.Count;
		SemaphoreSlim gate = TreasuryBalance.OrganizationGate(organizationData.Id);
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (organizationData.Money < total)
			{
				await NotifyIssuerAsync(NotifyType.Error, "Недостаточно средств в казне");
				return;
			}
			organizationData.Money -= total;
			foreach (var item2 in recipients)
			{
				int item = item2.uuid;
				if (!(await EconomyGrants.CreditCharacterAsync(EconomyOperationKeys.ForAttempt("organization", "tablet_bonus_all", item, $"org:{organizationData.Id}:amt:{sum}:from:{issuerUuid}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()), "organization", "tablet_bonus_all", item, sum, "tabletBonusPayAll").ConfigureAwait(continueOnCapturedContext: false)))
				{
					organizationData.Money += sum;
				}
			}
		}
		finally
		{
			gate.Release();
		}
		GameLog.Money($"org({organizationData.Id})", "server", total, "tabletBonusPayAll");
		string formattedSum = Wallet.Format(sum);
		string issuerName = (string.IsNullOrWhiteSpace(memberOrganizationData.Name) ? "Игрок" : memberOrganizationData.Name.Replace('_', ' '));
		int orgIdForLog = memberOrganizationData.Id;
		List<(int playerId, int uuid, string name, int rank)> recipientSnapshot = recipients.ToList();
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (var item3 in recipientSnapshot)
			{
				if (Main.PlayerIdToEntity.TryGetValue(item3.playerId, out ExtPlayer value) && !(value == null))
				{
					Notify.Send(value, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили премию $" + formattedSum + " от " + issuerName + ": " + comment, 5000);
				}
			}
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && value2 != null)
			{
				Notify.Send(value2, NotifyType.Success, NotifyPosition.BottomCenter, $"Премии выданы ({recipientSnapshot.Count})", 3000);
				BonusesHelper.RefreshOrg(value2, organizationData);
			}
		}, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 815).ConfigureAwait(continueOnCapturedContext: false);
		string issuerLogText = $"${formattedSum} x{recipientSnapshot.Count} ({comment})";
		BonusesMassState.SetOrgPending(organizationData.Id, sum, recipientSnapshot.Count);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer liveIssuer) && !(liveIssuer == null))
			{
				foreach (var item4 in recipientSnapshot)
				{
					await NeptuneEvo.Organizations.Table.Logs.Repository.AddMemberLogAsync(orgIdForLog, string.IsNullOrEmpty(item4.name) ? item4.uuid.ToString() : item4.name, item4.uuid, item4.rank, OrganizationLogsType.TakeMoney, "$" + formattedSum + " от " + issuerName + ": " + comment, BalanceLogKind.Bonus);
				}
				await NeptuneEvo.Organizations.Table.Logs.Repository.AddLogsAsync(liveIssuer, OrganizationLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusMass);
			}
		}, issuerPlayerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 836) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		async Task NotifyIssuerAsync(NotifyType type, string message, int duration = 3000)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.IsPlayerTaskAlive(issuerPlayerId) && Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value) && !(value == null))
				{
					Notify.Send(value, type, NotifyPosition.BottomCenter, message, duration);
				}
			}, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 723).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task BonusesMassPay(ExtPlayer player, string payload)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BonusesMassPay(live, payload).ConfigureAwait(continueOnCapturedContext: false);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 862) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		OrganizationMemberData memberOrganizationData = player.GetOrganizationMemberData();
		if (memberOrganizationData == null)
		{
			return;
		}
		int issuerPlayerId = player.Value;
		int issuerUuid = player.GetUUID();
		OrganizationData organizationData = Manager.GetOrganizationData(memberOrganizationData.Id);
		if (organizationData == null)
		{
			return;
		}
		if (!organizationData.IsLeader(issuerUuid) && !player.IsOrganizationAccess(RankToAccess.TakeMoney, notify: false))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Недостаточно прав");
			return;
		}
		List<(int uuid, long amount, string comment)> entries;
		try
		{
			JArray jArray = JArray.Parse(payload ?? "[]");
			entries = new List<(int, long, string)>();
			foreach (JToken item in jArray)
			{
				if (item is JObject jObject)
				{
					int valueOrDefault = jObject.Value<int?>("staticId").GetValueOrDefault();
					long valueOrDefault2 = jObject.Value<long?>("amount").GetValueOrDefault();
					string text = (jObject.Value<string>("comment") ?? "").Trim();
					if (valueOrDefault <= 0 || valueOrDefault2 <= 0 || text.Length < 3 || text.Length > 24)
					{
						await NotifyIssuerAsync(NotifyType.Error, "Некорректные данные выплаты", 3500);
						return;
					}
					entries.Add((valueOrDefault, valueOrDefault2, text));
				}
			}
		}
		catch
		{
			await NotifyIssuerAsync(NotifyType.Error, "Неверный формат файла", 3500);
			return;
		}
		if (entries.Count == 0 || entries.Count > 100)
		{
			await NotifyIssuerAsync(NotifyType.Error, "Список выплат пуст или слишком большой", 3500);
			return;
		}
		Manager.EnsureOrgMembers(organizationData.Id);
		if (!Manager.AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value))
		{
			await NotifyIssuerAsync(NotifyType.Error, "Нет участников семьи");
			return;
		}
		Dictionary<int, OrganizationMemberData> byUuid = value.ToDictionary((OrganizationMemberData m) => m.UUID, (OrganizationMemberData m) => m);
		long total = 0L;
		foreach (var item2 in entries)
		{
			if (!byUuid.ContainsKey(item2.uuid))
			{
				await NotifyIssuerAsync(NotifyType.Error, $"Игрок UID {item2.uuid} не состоит в семье", 3500);
				return;
			}
			total += item2.amount;
		}
		SemaphoreSlim reserveGate = TreasuryBalance.OrganizationGate(organizationData.Id);
		await reserveGate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (organizationData.Money < total)
			{
				await NotifyIssuerAsync(NotifyType.Error, "Недостаточно средств в казне");
				return;
			}
			organizationData.Money -= total;
		}
		finally
		{
			reserveGate.Release();
		}
		GameLog.Money($"org({organizationData.Id})", "server", total, "tabletBonusMassPay");
		string issuerName = (string.IsNullOrWhiteSpace(memberOrganizationData.Name) ? "Игрок" : memberOrganizationData.Name.Replace('_', ' '));
		int paid = 0;
		List<(int playerId, string msg)> notifyTargetIds = new List<(int, string)>();
		List<string> warnIssuer = new List<string>();
		foreach (var e in entries)
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(e.uuid);
			string formatted = Wallet.Format(e.amount);
			if (playerByUUID != null)
			{
				int targetPlayerId = playerByUUID.Value;
				if (!(await EconomyGrants.CreditCharacterAsync(EconomyOperationKeys.ForAttempt("organization", "tablet_bonus_mass", e.uuid, $"org:{organizationData.Id}:amt:{e.amount}:from:{issuerUuid}", Interlocked.Increment(ref _moneyAttemptSeq).ToString()), "organization", "tablet_bonus_mass", e.uuid, e.amount, "tabletBonusMassPay").ConfigureAwait(continueOnCapturedContext: false)))
				{
					SemaphoreSlim refundGate = TreasuryBalance.OrganizationGate(organizationData.Id);
					await refundGate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						organizationData.Money += e.amount;
					}
					finally
					{
						refundGate.Release();
					}
					warnIssuer.Add($"UID {e.uuid} — выплата не удалась");
					continue;
				}
				notifyTargetIds.Add((targetPlayerId, "Вы получили премию $" + formatted + " от " + issuerName + ": " + e.comment));
				int num = paid;
				paid = num + 1;
				OrganizationMemberData member = byUuid[e.uuid];
				string commentCopy = e.comment;
				long amountCopy = e.amount;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Organizations.Table.Logs.Repository.AddMemberLogAsync(memberOrganizationData.Id, member.Name, member.UUID, member.Rank, OrganizationLogsType.TakeMoney, "$" + Wallet.Format(amountCopy) + " от " + issuerName + ": " + commentCopy, BalanceLogKind.Bonus);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 1026) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				SemaphoreSlim refundGate = TreasuryBalance.OrganizationGate(organizationData.Id);
				await refundGate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					organizationData.Money += e.amount;
				}
				finally
				{
					refundGate.Release();
				}
				warnIssuer.Add($"UID {e.uuid} не в сети — пропущен");
			}
		}
		await Trigger.RunOnMainThreadAsync(() =>
		{
			foreach (var item3 in notifyTargetIds)
			{
				if (Main.PlayerIdToEntity.TryGetValue(item3.playerId, out ExtPlayer value2) && !(value2 == null))
				{
					Notify.Send(value2, NotifyType.Success, NotifyPosition.BottomCenter, item3.msg, 5000);
				}
			}
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value3) && !(value3 == null))
			{
				foreach (string item4 in warnIssuer)
				{
					Notify.Send(value3, NotifyType.Warning, NotifyPosition.BottomCenter, item4, 3000);
				}
				if (paid > 0)
				{
					Notify.Send(value3, NotifyType.Success, NotifyPosition.BottomCenter, $"Премии выданы ({paid})", 3000);
					BonusesHelper.RefreshOrg(value3, organizationData);
				}
			}
		}, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 1041).ConfigureAwait(continueOnCapturedContext: false);
		if (paid > 0)
		{
			string issuerLogText = $"x{paid} (${Wallet.Format(total)})";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && !(value2 == null))
				{
					await NeptuneEvo.Organizations.Table.Logs.Repository.AddLogsAsync(value2, OrganizationLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusMass);
				}
			}, issuerPlayerId, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 1065) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		async Task NotifyIssuerAsync(NotifyType type, string message, int duration = 3000)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.IsPlayerTaskAlive(issuerPlayerId) && Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && !(value2 == null))
				{
					Notify.Send(value2, type, NotifyPosition.BottomCenter, message, duration);
				}
			}, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 879).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static void ModuleAction(ExtPlayer player, string module, string action, string payload)
	{
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return;
		}
		OrganizationData organizationData = Manager.GetOrganizationData(organizationMemberData.Id);
		if (organizationData == null || module == null)
		{
			return;
		}
		switch (module.Length)
		{
		case 7:
			switch (module[0])
			{
			case 'b':
				if (!(module == "bonuses"))
				{
					break;
				}
				switch (action)
				{
				case "payAll":
				{
					if (ModulePayloadParser.TryParse<BonusesPayAllPayload>(payload, out BonusesPayAllPayload result, out string _))
					{
						BonusesPayAll(player, result.Sum, result.Comment ?? "");
					}
					break;
				}
				case "massGet":
				case "clearMass":
				case "massPay":
					OrgPartialModuleActions.HandleBonusesMass(player, organizationData, action, payload);
					break;
				}
				break;
			case 'c':
				if (module == "cameras" && action == "view")
				{
					CamerasHelper.ViewCamera(player, payload);
				}
				break;
			}
			break;
		case 5:
			switch (module[0])
			{
			case 's':
				if (module == "store")
				{
					if (action == "logs")
					{
						OrgPartialModuleActions.HandleStoreLogs(player, organizationData, payload);
					}
					else
					{
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Склад: используйте управление семьёй", 3000);
					}
				}
				break;
			case 'f':
				if (module == "fines")
				{
					OrgPartialModuleActions.HandleFines(player, action, payload);
				}
				break;
			case 'c':
				if (module == "calls" && action == "history")
				{
					OrgPartialModuleActions.HandleCallsHistory(player);
				}
				break;
			}
			break;
		case 8:
			switch (module[0])
			{
			case 'p':
				if (module == "perkTree")
				{
					switch (action)
					{
					case "buy":
						PerkTreeBuy(player, payload);
						break;
					case "returnPerk":
					case "swapReputation":
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Действие недоступно для семьи", 3000);
						break;
					}
				}
				break;
			case 'd':
				if (module == "database")
				{
					OrgPartialModuleActions.HandleDatabase(player, action, payload);
				}
				break;
			}
			break;
		case 10:
			switch (module[2])
			{
			case 'p':
				if (module == "captureMap")
				{
					CaptureMapHelper.HandleAction(player, organizationData, action, payload);
				}
				return;
			case 'm':
				if (module == "familyInfo")
				{
					int result2;
					if (action == "payTax")
					{
						PayFamilyTax(player, organizationData, payload);
					}
					else if (action == "sellWarehouse" && int.TryParse(payload, out result2))
					{
						FamilyWarehouses.SellFromTablet(player, result2);
					}
					else if (action == "updateFamily")
					{
						NeptuneEvo.Organizations.Table.Settings.Repository.UpdateFamilyInfo(player, payload);
					}
					else if (action == "uploadLogo")
					{
						NeptuneEvo.Organizations.Table.Settings.Repository.UploadFamilyLogo(player, payload);
					}
				}
				return;
			case 's':
				if (!(module == "dispatcher"))
				{
					return;
				}
				break;
			case 'l':
				if (!(module == "deliveries"))
				{
					return;
				}
				break;
			default:
				return;
			}
			goto IL_0373;
		case 9:
			if (module == "contracts")
			{
				if (action == "buyScheme")
				{
					ContractsHelper.BuyScheme(player, payload);
					Load(player, "contracts");
				}
				else
				{
					GovModuleActions.HandleOrganization(player, organizationData, module, action, payload);
				}
			}
			break;
		case 4:
			if (!(module == "news"))
			{
				break;
			}
			goto IL_0373;
		case 13:
			if (!(module == "advertisement"))
			{
				break;
			}
			goto IL_0373;
		case 6:
		case 11:
		case 12:
			break;
			IL_0373:
			GovModuleActions.HandleOrganization(player, organizationData, module, action, payload);
			break;
		}
	}

	private static void PayFamilyTax(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!organizationData.IsLeader(player.GetUUID()))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(payload);
			if (dictionary == null || !dictionary.TryGetValue("days", out var value) || !int.TryParse(Convert.ToString(value), out var days))
			{
				return;
			}
			string text = (dictionary.TryGetValue("propType", out var value2) ? Convert.ToString(value2) : "house");
			if (text == "warehouse")
			{
				FamilyWarehouseTax.Pay(player, organizationData.Id, organizationData.WarehouseSlot, days, fromTablet: true);
			}
			else
			{
				if (text != "house")
				{
					return;
				}
				if (organizationData.HouseId <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Штаб не назначен", 3000);
					return;
				}
				House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
				if (house == null || house.BankID <= 0 || characterData.Bank <= 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Дом штаба не найден", 3000);
					return;
				}
				int num = ATM.GetMaxDays(player);
				if (num < 1)
				{
					num = 14;
				}
				days = Math.Clamp(days, 1, num);
				long num2 = ((house.Price == 0L) ? 0 : Convert.ToInt64((double)house.Price / 100.0 * HouseManager.HouseTax));
				if (num2 <= 0)
				{
					return;
				}
				long payAmount = num2 * 24 * days;
				long balance = Bank.GetBalance(house.BankID);
				long houseTaxMaxBalancePublic = ATM.GetHouseTaxMaxBalancePublic(house, num);
				if (balance + payAmount > houseTaxMaxBalancePublic)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете пополнить счёт на эту сумму", 3000);
					return;
				}
				int fromBank = characterData.Bank;
				int toBank = house.BankID;
				int houseId = house.ID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = await BankTransferStore.TryTransferAsync(fromBank, toBank, payAmount, 0L, player).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}
						else
						{
							GameLog.Money($"bank({fromBank})", $"bank({toBank})", payAmount, $"familyInfoHouseTax({houseId},{days})");
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы оплатили налог за дом #{houseId} на {days} д. ({Wallet.Format(payAmount)}$)", 3000);
							Load(player, "familyInfo");
						}
					}, "PayFamilyTax", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 1221).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "PayFamilyTax", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\Repository.cs", 1216) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
