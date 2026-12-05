using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class ContractsHelper
{
	public static List<object> BuildOrganizationRows(OrganizationData organizationData)
	{
		List<object> list = new List<object>
		{
			new
			{
				title = "Казна семьи",
				reward = organizationData.Money,
				deadline = "—",
				status = "—",
				type = ""
			}
		};
		if (!organizationData.CrimeOptions)
		{
			list.Add(new
			{
				title = "Контракты",
				reward = "—",
				deadline = "—",
				status = "Доступны для криминальных семей",
				type = ""
			});
			return list;
		}
		foreach (KeyValuePair<string, bool> scheme in organizationData.Schemes)
		{
			int num = (NeptuneEvo.Organizations.Manager.WeaponsOrgPrice.TryGetValue(scheme.Key, out var value) ? value : 0);
			list.Add(new
			{
				title = "Чертёж " + scheme.Key,
				reward = ((num > 0) ? $"${num:N0}" : "—"),
				deadline = "—",
				status = (scheme.Value ? "Активен" : "Не куплен"),
				type = scheme.Key
			});
		}
		return list;
	}

	public static List<object> BuildFractionRows(FractionData fractionData)
	{
		return FractionContractsHelper.BuildRows(fractionData);
	}

	public static object BuildFractionEnvelope(FractionData fractionData)
	{
		return FractionContractsHelper.BuildEnvelope(fractionData);
	}

	public static void BuyScheme(ExtPlayer player, string schemeKey)
	{
		if (!string.IsNullOrWhiteSpace(schemeKey) && Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			if (!(await NeptuneEvo.Organizations.Manager.SchemeBuy(live, schemeKey).ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось купить контракт", 3000);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyScheme", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1672) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void BuyGangScheme(ExtPlayer player, FractionData fractionData, string schemeKey)
	{
		if (string.IsNullOrWhiteSpace(schemeKey) || !PerkTreeHelper.IsGangFraction(fractionData.Id))
		{
			return;
		}
		if (!new Dictionary<string, int>
		{
			{ "Pistol", 15000 },
			{ "MicroSMG", 25000 },
			{ "PumpShotgun", 35000 }
		}.TryGetValue(schemeKey, out var value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Схема не найдена", 3000);
			return;
		}
		if (fractionData.Money < value)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
			return;
		}
		lock (Manager.GetStockLock(fractionData.Id))
		{
			if (fractionData.Money < value)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
				return;
			}
			fractionData.Money -= value;
			fractionData.Materials += 50;
		}
		GameLog.Money($"frac({fractionData.Id})", "server", value, "gangSchemeBuy");
		NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, $"Покупка схемы {schemeKey}: ${value:N0}");
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Схема " + schemeKey + " куплена (+50 материалов)", 3000);
	}
}
