using System;
using System.Threading;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Board;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Table.Board;
using NeptuneEvo.Organizations.Table.Modules;
using NeptuneEvo.Table.Board;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GovModuleActions
{
	private static readonly int[] GovFuelFractionIds = new int[6] { 6, 7, 8, 9, 14, 15 };

	public static void HandleFraction(ExtPlayer player, FractionData fractionData, string module, string action, string payload)
	{
		if (module == null)
		{
			return;
		}
		switch (module.Length)
		{
		case 4:
			switch (module[0])
			{
			case 'n':
			{
				if (!(module == "news"))
				{
					break;
				}
				bool flag;
				switch (action)
				{
				case "create":
				case "edit":
				case "delete":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					HandleNewsAction(player, payload, () =>
					{
						Repository.Load(player, "news");
					}, isOrg: false, action);
				}
				break;
			}
			case 'l':
				if (module == "laws")
				{
					bool flag;
					switch (action)
					{
					case "create":
					case "update":
					case "delete":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						GovModuleHelpers.HandleLawArticleMutation(player, fractionData, action, payload);
					}
					else
					{
						HandleLawsModeration(player, fractionData, action, payload);
					}
				}
				break;
			}
			break;
		case 10:
			switch (module[1])
			{
			case 'i':
				if (module == "dispatcher")
				{
					bool flag;
					switch (action)
					{
					case "codeCreate":
					case "codeUpdate":
					case "codeDelete":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						GovModuleHelpers.HandleDispatcherCodeMutation(player, fractionData, action, payload);
					}
					else if ((action == "accept" || action == "close") ? true : false)
					{
						HandleDispatcherCallAction(player, payload, fractionData, action, isOrg: false);
					}
					else if (action == "create")
					{
						HandleDispatcherCreate(player, fractionData, payload, isOrg: false);
					}
				}
				break;
			case 'e':
				if (module == "deliveries")
				{
					if (action == "call")
					{
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleCall(player, fractionData, payload);
					}
					if (action == "dispatch")
					{
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleDispatch(player, fractionData, payload);
					}
					switch (action)
					{
					case "create":
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleCreate(player, fractionData, payload);
						break;
					case "approve":
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleApprove(player, fractionData, payload);
						break;
					case "reject":
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleReject(player, fractionData, payload);
						break;
					case "cancel":
						NeptuneEvo.Fractions.SupplyRequests.Repository.HandleCancel(player, fractionData, payload);
						break;
					}
				}
				break;
			}
			break;
		case 13:
			if (module == "advertisement")
			{
				HandleAdvertisement(player, action, payload, isOrg: false);
			}
			break;
		case 9:
			if (module == "financing")
			{
				HandleFinancing(player, action, payload, fractionData);
			}
			break;
		case 8:
			if (module == "taxation")
			{
				HandleTaxation(player, action, payload);
			}
			break;
		}
	}

	public static void HandleOrganization(ExtPlayer player, OrganizationData organizationData, string module, string action, string payload)
	{
		switch (module)
		{
		case "contracts":
			switch (action)
			{
			case "accept":
			case "claim":
			case "cancel":
				OrgContractsHelper.HandleAction(player, organizationData, action, payload);
				GovModuleHelpers.LoadContractsAsync(player, organizationData);
				break;
			case "bump":
				if (organizationData.CrimeOptions)
				{
					string contractType = (string.IsNullOrWhiteSpace(payload) ? "supply_run" : payload.Trim());
					OrgContractsHelper.TryBumpFromGameplay(organizationData, contractType, 10);
					GovModuleHelpers.LoadContractsAsync(player, organizationData);
				}
				break;
			}
			break;
		case "news":
		{
			bool flag;
			switch (action)
			{
			case "create":
			case "edit":
			case "delete":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				HandleNewsAction(player, payload, () =>
				{
					NeptuneEvo.Organizations.Table.Modules.Repository.Load(player, "news");
				}, isOrg: true, action);
			}
			break;
		}
		case "dispatcher":
			if (action == "create")
			{
				HandleDispatcherCreateOrg(player, organizationData, payload);
			}
			break;
		case "deliveries":
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Поставки доступны только гос. фракциям", 3000);
			break;
		case "advertisement":
			HandleAdvertisement(player, action, payload, isOrg: true);
			break;
		}
	}

	private static void HandleNewsAction(ExtPlayer player, string payload, Action reload, bool isOrg, string action)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<GovNewsPayload>(payload, out GovNewsPayload result, out string _))
			{
				return;
			}
			if (action == "edit" || action == "delete")
			{
				if (result.Id < 1)
				{
					return;
				}
				if (action == "edit")
				{
					if (result.Title == null || result.Title.Length < 2 || result.Title.Length > 64 || result.Text == null || result.Text.Length < 2 || result.Text.Length > 100)
					{
						return;
					}
					NeptuneEvo.Table.Board.Repository.Update(player, isOrg ? TableSideKind.Organization : TableSideKind.Fraction, result.Id, result.Title, result.Text);
				}
				else
				{
					NeptuneEvo.Table.Board.Repository.Delete(player, isOrg ? TableSideKind.Organization : TableSideKind.Fraction, result.Id);
				}
				reload();
			}
			else if (!(action != "create"))
			{
				string title = result.Title;
				string text = result.Text;
				if (title == null || text == null || title.Length < 2 || title.Length > 64 || text.Length < 2 || text.Length > 100)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Заголовок: 2–64 символа, текст: 2–100 символов", 3000);
				}
				else if (isOrg ? NeptuneEvo.Organizations.Table.Board.Repository.Add(player, title, text) : NeptuneEvo.Fractions.Table.Board.Repository.Add(player, title, text))
				{
					reload();
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleDispatcherCallAction(ExtPlayer player, string payload, FractionData fractionData, string action, bool isOrg)
	{
		if (ModulePayloadParser.TryParse<GovDispatcherAcceptPayload>(payload, out GovDispatcherAcceptPayload result, out string _))
		{
			int num = ((result.LogId > 0) ? result.LogId : result.Id);
			int callId = result.CallId;
			if (num > 0 && callId < 1)
			{
				GovModuleHelpers.HandleDispatcherLogAction(player, fractionData, action, num, isOrg);
				return;
			}
			if (action != "accept" || callId < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вызов не найден", 3000);
				return;
			}
			Repository.CallsAccept(player, callId);
			GovModuleHelpers.LoadDispatcherAsync(player, fractionData, isOrg);
		}
	}

	private static void HandleDispatcherCreate(ExtPlayer player, FractionData fractionData, string payload, bool isOrg)
	{
		try
		{
			if (ModulePayloadParser.TryParse<GovDispatcherPayload>(payload, out GovDispatcherPayload result, out string _))
			{
				string address = result.Address;
				string description = result.Description;
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Ticket, "Диспетчер: " + address + " — " + description);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вызов зарегистрирован", 3000);
				GovModuleHelpers.LoadDispatcherAsync(player, fractionData, isOrg);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleDispatcherCreateOrg(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		FractionData fractionData = Manager.GetFractionData(6);
		if (fractionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Диспетчер недоступен", 3000);
		}
		else
		{
			HandleDispatcherCreate(player, fractionData, payload, isOrg: true);
		}
	}

	private static void HandleAdvertisement(ExtPlayer player, string action, string payload, bool isOrg)
	{
		if (isOrg || player.GetFractionId() != 15 || !player.IsFractionAccess(RankToAccess.Ads))
		{
			return;
		}
		if (action == "release")
		{
			LsNewsSystem.ReleaseTabletAdvert(player);
			LsNewsSystem.RefreshTabletEditors();
		}
		else
		{
			if (!ModulePayloadParser.TryParse<GovAdvertisementPayload>(payload, out GovAdvertisementPayload adPayload, out string _))
			{
				return;
			}
			switch (action)
			{
			default:
				return;
			case "notify":
				if (adPayload.Enabled.HasValue)
				{
					LsNewsSystem.SetEditorNotifications(player, adPayload.Enabled.Value);
				}
				break;
			case "take":
				LsNewsSystem.TakeTabletAdvert(player, adPayload.Id);
				break;
			case "approve":
			case "edit":
				if (LsNewsSystem.AdvertEdit(player, adPayload.Id, adPayload.Text ?? "", (bool success) =>
				{
					if (success && player.IsCharacterData())
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Объявление добавлено в очередь на публикацию", 3000);
					}
				}))
				{
					return;
				}
				break;
			case "reject":
				if (LsNewsSystem.TryRejectAdvert(player, adPayload.Id, adPayload.Reason ?? "", (bool success) =>
				{
					if (success && player.IsCharacterData())
					{
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Ticket, $"Объявление отклонено (#{adPayload.Id}): {adPayload.Reason}");
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Объявление отклонено", 3000);
					}
				}))
				{
					return;
				}
				break;
			}
			LsNewsSystem.RefreshTabletEditors();
		}
	}

	private static void HandleLawsModeration(ExtPlayer player, FractionData fractionData, string action, string payload)
	{
		if (ModulePayloadParser.TryParse<GovLawPayload>(payload, out GovLawPayload result, out string _) && result.LogId >= 1)
		{
			int logId = result.LogId;
			string text;
			if (action == "approve")
			{
				text = "Утверждено";
			}
			else
			{
				text = ((action == "reject") ? "Отклонено" : null);
			}
			if (text != null)
			{
				GovModuleHelpers.SetLawModerationStatus(logId, text);
				NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.Ticket, $"Законы: {text} (#{logId})");
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Статус обновлён", 3000);
				GovModuleHelpers.LoadLawsAsync(player, isOrg: false);
			}
		}
	}

	private static void HandleTaxation(ExtPlayer player, string action, string payload)
	{
		if (!player.IsFractionLeader(6))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		switch (action)
		{
		case "take":
			HandleTaxationTake(player, payload);
			break;
		case "put":
			HandleTaxationPut(player, payload);
			break;
		case "setFuel":
			HandleTaxationSetFuel(player, payload);
			break;
		}
	}

	private static void HandleTaxationTake(ExtPlayer player, string payload)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<GovTreasuryMoneyPayload>(payload, out GovTreasuryMoneyPayload result, out string _))
			{
				return;
			}
			long amount = result.Amount;
			if (amount <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			if (amount > Cityhall.canGetMoney)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCityhallGov, Cityhall.canGetMoney), 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			lock (Manager.GetStockLock(6))
			{
				FractionData fractionData = Manager.GetFractionData(6);
				if (fractionData == null)
				{
					return;
				}
				if (fractionData.Money < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyGov), 3000);
					return;
				}
				fractionData.Money -= amount;
				fractionData.Money = Math.Max(0L, fractionData.Money);
			}
			int bankId = characterData.Bank;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				bool ok = await BankTransferStore.TryCreditAsync(bankId, amount, player).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!ok)
					{
						lock (Manager.GetStockLock(6))
						{
							FractionData fractionData2 = Manager.GetFractionData(6);
							if (fractionData2 != null)
							{
								fractionData2.Money += amount;
							}
						}
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
					}
					else
					{
						GameLog.Money("frac(6)", $"bank({bankId})", amount, "treasureTake");
						NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, "$" + Wallet.Format(amount), BalanceLogKind.TreasuryOut);
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Средства получены", 3000);
						GovModuleHelpers.LoadTaxationAsync(player, isOrg: false);
					}
				}, "HandleTaxationTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleActions.cs", 333).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleTaxationTake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleActions.cs", 329) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleTaxationPut(ExtPlayer player, string payload)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<GovTreasuryMoneyPayload>(payload, out GovTreasuryMoneyPayload result, out string _))
			{
				return;
			}
			long amount = result.Amount;
			if (amount <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int bankId = characterData.Bank;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					bool ok = await BankTransferStore.TryDebitAsync(bankId, amount, player).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!ok)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}
						else
						{
							lock (Manager.GetStockLock(6))
							{
								FractionData fractionData = Manager.GetFractionData(6);
								if (fractionData == null)
								{
									return;
								}
								fractionData.Money += amount;
								GameLog.Money($"bank({bankId})", "frac(6)", amount, "treasurePut");
								NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, "$" + Wallet.Format(amount), BalanceLogKind.TreasuryIn);
							}
							Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Средства внесены", 3000);
							GovModuleHelpers.LoadTaxationAsync(player, isOrg: false);
						}
					}, "HandleTaxationPut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleActions.cs", 386).ConfigureAwait(continueOnCapturedContext: false);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleTaxationPut", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleActions.cs", 382) != TaskQueueAdmitResult.Accepted)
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

	private static void HandleTaxationSetFuel(ExtPlayer player, string payload)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<GovFuelLimitPayload>(payload, out GovFuelLimitPayload result, out string _))
			{
				return;
			}
			int fracId = result.FracId;
			int limit = result.Limit;
			if (limit <= 0 || !Array.Exists(GovFuelFractionIds, (int id) => id == fracId))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fracId);
			if (fractionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Фракция не найдена", 3000);
				return;
			}
			fractionData.FuelLimit = limit;
			if (fractionData.FuelLeft > limit)
			{
				fractionData.FuelLeft = limit;
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, fracId switch
			{
				6 => DataName.FuelcontrolCity, 
				7 => DataName.FuelcontrolPolice, 
				8 => DataName.FuelcontrolEms, 
				9 => DataName.FuelcontrolFib, 
				14 => DataName.FuelcontrolArmy, 
				15 => DataName.FuelcontrolNews, 
				_ => DataName.FuelcontrolCity, 
			}, limit), 3000);
			GovModuleHelpers.LoadTaxationAsync(player, isOrg: false);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleFinancing(ExtPlayer player, string action, string payload, FractionData fractionData)
	{
		if (action == "approve")
		{
			HandleFinancingApprove(player, payload, fractionData);
		}
		else if (action == "transfer")
		{
			HandleFinancingTransfer(player, payload, fractionData);
		}
	}

	private static void HandleFinancingApprove(ExtPlayer player, string payload, FractionData fractionData)
	{
		try
		{
			if (ModulePayloadParser.TryParse<FinancingGivePayload>(payload, out FinancingGivePayload result, out string _))
			{
				string uid = result.Uid;
				long sum = result.Sum;
				string text = result.Comment;
				if (text == null || text.Length < 2)
				{
					text = "Финансирование";
				}
				if (text.Length > 45)
				{
					text = text.Substring(0, 45);
				}
				Repository.BonusPay(player, uid ?? "", sum, text);
				GovModuleHelpers.LoadFinancingAsync(player, fractionData, isOrg: false);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static void HandleFinancingTransfer(ExtPlayer player, string payload, FractionData fractionData)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<FinancingGivePayload>(payload, out FinancingGivePayload result, out string _))
			{
				return;
			}
			int targetFracId = result.FracId;
			if (targetFracId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная фракция", 3000);
				return;
			}
			long sum = result.Sum;
			string comment = result.Comment;
			if (comment == null || comment.Length < 2)
			{
				comment = "Перевод";
			}
			if (comment.Length > 45)
			{
				comment = comment.Substring(0, 45);
			}
			FractionData fractionData2 = Manager.GetFractionData(6);
			if (fractionData2 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
				return;
			}
			FractionData fractionData3 = Manager.GetFractionData(targetFracId);
			if (fractionData3 == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Фракция не найдена", 3000);
				return;
			}
			int id = fractionData2.Id;
			int fractionId = ((id < targetFracId) ? id : targetFracId);
			int fractionId2 = ((id < targetFracId) ? targetFracId : id);
			lock (Manager.GetStockLock(fractionId))
			{
				lock (Manager.GetStockLock(fractionId2))
				{
					if (fractionData2.Money < sum)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
						return;
					}
					fractionData2.Money -= sum;
					fractionData3.Money += sum;
				}
			}
			string text = (Manager.FractionNames.TryGetValue(targetFracId, out string value) ? value : targetFracId.ToString());
			string formattedSum = Wallet.Format(sum);
			GameLog.Money("frac(6)", $"frac({targetFracId})", sum, "financingTransfer");
			NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player, FractionLogsType.TakeMoney, "$" + formattedSum + " → " + text + " (" + comment + ")", BalanceLogKind.Transfer);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(targetFracId, "Город", 0, 0, FractionLogsType.TakeMoney, "от CITY: $" + formattedSum + " (" + comment + ")", BalanceLogKind.Replenish);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleFinancingTransfer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleActions.cs", 564) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Переведено $" + Wallet.Format(sum), 3000);
			GovModuleHelpers.LoadFinancingAsync(player, fractionData, isOrg: false);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
