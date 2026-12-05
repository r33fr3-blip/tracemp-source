using System;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Upgrate;

public class Repository
{
	public static List<OrganizationUpdateData> Get(ExtPlayer player, OrganizationData organizationData)
	{
		List<OrganizationUpdateData> list = new List<OrganizationUpdateData>();
		if (player.IsOrganizationAccess(RankToAccess.OrgUpgrate, notify: false))
		{
			switch ((int)organizationData.OfficeUpgrade)
			{
			case 0:
				list.Add(new OrganizationUpdateData("upgrade", "Улучшение офиса", "organisationsicon-office", isRb: false, Main.PricesSettings.FirstOrgPrice));
				break;
			case 1:
				list.Add(new OrganizationUpdateData("upgrade", "Улучшение офиса", "organisationsicon-office", isRb: true, Main.PricesSettings.SecondOrgPrice));
				break;
			}
			if (!organizationData.Stock)
			{
				list.Add(new OrganizationUpdateData("upgrades", "Построить склад", "inv-safe", isRb: false, Main.PricesSettings.StockPrice));
			}
			if (organizationData.CrimeOptions)
			{
				foreach (KeyValuePair<string, bool> scheme in organizationData.Schemes)
				{
					if (Manager.WeaponsOrgPrice.ContainsKey(scheme.Key) && !scheme.Value)
					{
						ItemId key = ((scheme.Key == "Armor") ? ItemId.BodyArmorLightCriminal : ((ItemId)Enum.Parse(typeof(ItemId), scheme.Key)));
						list.Add(new OrganizationUpdateData(scheme.Key, "Чертёж " + scheme.Key, NeptuneEvo.Chars.Repository.ItemsInfo[key].Icon ?? "", isRb: false, Manager.WeaponsOrgPrice[scheme.Key]));
					}
				}
			}
			if (organizationData.IsLeader(player.GetUUID()))
			{
				list.Add(new OrganizationUpdateData("updtype", "Сменить тип организации", "fractionsicon-fractions", isRb: true, Main.PricesSettings.UpdateTypeOrganization));
				list.Add(new OrganizationUpdateData("newleader", "Сменить лидера", "fractionsicon-members", isRb: true, Main.PricesSettings.UpdateOrganizationLeader));
				list.Add(new OrganizationUpdateData("updname", "Сменить название семьи", "fractionsicon-fractions", isRb: true, Main.PricesSettings.UpdateOrganizationName));
			}
		}
		return list;
	}

	public static void GetData(ExtPlayer player)
	{
		try
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				List<OrganizationUpdateData> value = Get(player, organizationData);
				ClientEvents.client_org_main_setUpgrate(player, JsonConvert.SerializeObject(value));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void OnBuy(ExtPlayer player, string type)
	{
		try
		{
			if (player.IsCharacterData() && player.IsOrganizationAccess(RankToAccess.OrgUpgrate) && Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					bool flag = false;
					switch (type)
					{
					case "controlWar":
					case "robPlayers":
					case "robBank":
					case "vehicleMaterials-bobcatxl":
					case "vehicleMaterials-guardian":
					case "interceptionOfTransport":
					case "vehicleMaterials-speedo":
					case "robBiz":
					case "attackOnTheArmy":
					case "airDropCapture":
						flag = await MaterialPerks.Buy(live, type).ConfigureAwait(continueOnCapturedContext: false);
						break;
					case "upgrade":
						flag = await Manager.UpgradeOrganization(live).ConfigureAwait(continueOnCapturedContext: false);
						break;
					case "upgrades":
						flag = await Manager.StockBuy(live).ConfigureAwait(continueOnCapturedContext: false);
						break;
					case "updtype":
						flag = await Manager.UpdateCrimeOptions(live).ConfigureAwait(continueOnCapturedContext: false);
						break;
					default:
						if (!string.IsNullOrEmpty(type) && type.StartsWith("members_", StringComparison.Ordinal))
						{
							Manager.BuyMemberSlots(live, type);
						}
						else
						{
							foreach (KeyValuePair<string, int> item in Manager.WeaponsOrgPrice)
							{
								if (!(item.Key != type))
								{
									flag = await Manager.SchemeBuy(live, item.Key, item.Value).ConfigureAwait(continueOnCapturedContext: false);
									break;
								}
							}
						}
						break;
					case "updname":
						break;
					}
					if (flag)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							GetData(live);
						}, "OnBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Upgrate\\Repository.cs", 136).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnBuy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Upgrate\\Repository.cs", 89) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
