using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.FortMaterials;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public class Repository
{
	private static int _moneyAttemptSeq;

	public static void Load(ExtPlayer player, string module, string? tab = null)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			if (module == "database")
			{
				EmitEmptyDatabaseInit(player, tab);
			}
			else if (module == "cameras")
			{
				GovModuleHelpers.LoadCamerasAsync(player, null, isOrg: false);
			}
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
		string error;
		if (fractionData == null)
		{
			if (module == "database")
			{
				EmitEmptyDatabaseInit(player, tab);
			}
			else if (module == "cameras")
			{
				GovModuleHelpers.LoadCamerasAsync(player, null, isOrg: false);
			}
		}
		else if (module == "database" && !TabletDatabaseAuth.TryAuthorizeDatabase(player, out error))
		{
			EmitEmptyDatabaseInit(player, tab);
		}
		else if (module == "news" && fractionMemberData.Id == 15)
		{
			GovModuleHelpers.LoadAdvertisementAsync(player, isOrg: false, tab);
		}
		else
		{
			if (NeptuneEvo.Table.Modules.Repository.TryLoadCommon(player, TableSideKind.Fraction, module, tab))
			{
				return;
			}
			if (module == "database" && !string.IsNullOrWhiteSpace(tab))
			{
				DatabaseSearchHelper.SearchAsync(player, "", tab.Trim().ToLowerInvariant());
				return;
			}
			switch (module)
			{
			case "laws":
				GovModuleHelpers.LoadLawsAsync(player, isOrg: false, tab);
				return;
			case "taxation":
				GovModuleHelpers.LoadTaxationAsync(player, isOrg: false);
				return;
			case "financing":
				GovModuleHelpers.LoadFinancingAsync(player, fractionData, isOrg: false, tab);
				return;
			case "dispatcher":
				GovModuleHelpers.LoadDispatcherAsync(player, fractionData, isOrg: false, tab);
				return;
			case "advertisement":
				GovModuleHelpers.LoadAdvertisementAsync(player, isOrg: false, tab);
				return;
			case "cameras":
				GovModuleHelpers.LoadCamerasAsync(player, fractionData, isOrg: false);
				return;
			case "contracts":
				GovModuleHelpers.LoadContractsFractionAsync(player, fractionData);
				return;
			case "perkTree":
				GovModuleHelpers.LoadPerkTreeFractionAsync(player, fractionData);
				return;
			case "captureMap":
				CaptureMapHelper.LoadFractionAsync(player, fractionData);
				return;
			case "deliveries":
				NeptuneEvo.Fractions.SupplyRequests.Repository.LoadAsync(player, fractionData, tab);
				return;
			}
			List<object> rows = DataBuilder.BuildRows(player, module, fractionData);
			Trigger.ClientEvent(player, "client.frac.main." + module + "Init", JsonConvert.SerializeObject(new QueryRowsPayload
			{
				Query = (tab ?? ""),
				Rows = rows
			}));
		}
	}

	public static async Task BalanceAction(ExtPlayer player, string type, long amount, string comment)
	{
		if (Thread.CurrentThread.Name == "Main")
		{
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				await BalanceAction(live, type, amount, comment);
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 141) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
		if (fractionData == null)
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
			if (!fractionData.IsLeader(fractionMemberData.Rank) && !player.IsFractionAccess(RankToAccess.TakeMoney, notify: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
				return;
			}
			SemaphoreSlim withdrawGate = TreasuryBalance.FractionGate(fractionData.Id);
			await withdrawGate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
			try
			{
				if (fractionData.Money < amount)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств на балансе", 3000);
					return;
				}
				long next = fractionData.Money;
				long before = next - amount;
				if (!(await EconomyGrants.CreditCharacterAsync(EconomyRewardTicks.BuildReceiptKey("fraction", "tablet_withdraw", characterData.UUID, characterData.UUID, $"frac:{fractionData.Id}:amt:{amount}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "fraction", "tablet_withdraw", characterData.UUID, amount, "tabletBalanceWithdraw", null, requireFunds: false, TreasuryBalance.SetFraction(fractionData.Id, before)).ConfigureAwait(continueOnCapturedContext: false)))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выдать средства", 3000);
					return;
				}
				fractionData.Money = TreasuryBalance.Merge(fractionData.Money, next, before);
			}
			finally
			{
				withdrawGate.Release();
			}
			GameLog.Money($"frac({fractionData.Id})", $"player({characterData.UUID})", amount, "tabletBalanceWithdraw");
			string withdrawLogText = "$" + Wallet.Format(amount) + " (" + comment + ")";
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Снято $" + Wallet.Format(amount), 3000);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await NeptuneEvo.Fractions.Table.Logs.Repository.AddLogsAsync(player, FractionLogsType.TakeMoney, withdrawLogText, BalanceLogKind.Withdraw);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				BalanceHelper.LoadFractionBalance(player, fractionData);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 279) != TaskQueueAdmitResult.Accepted)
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
		SemaphoreSlim gate = TreasuryBalance.FractionGate(fractionData.Id);
		await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (characterData.Money < amount)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
				return;
			}
			long before = fractionData.Money;
			long next = before + amount;
			string operationKey = EconomyOperationKeys.ForAttempt("fraction", "tablet_deposit", characterData.UUID, $"frac:{fractionData.Id}:amt:{amount}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "fraction", "tablet_deposit", amount, "tabletBalanceReplenish", null, TreasuryBalance.SetFraction(fractionData.Id, next)).ConfigureAwait(continueOnCapturedContext: false)))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoCoins), 3000);
				return;
			}
			fractionData.Money = TreasuryBalance.Merge(fractionData.Money, before, next);
		}
		finally
		{
			gate.Release();
		}
		GameLog.Money($"player({characterData.UUID})", $"frac({fractionData.Id})", amount, "tabletBalanceReplenish");
		string replenishLogText = "$" + Wallet.Format(amount) + " (" + comment + ")";
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Баланс пополнен на $" + Wallet.Format(amount), 3000);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddLogsAsync(player, FractionLogsType.TakeMoney, replenishLogText, BalanceLogKind.Replenish);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			BalanceHelper.LoadFractionBalance(player, fractionData);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BalanceAction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 220) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void DatabaseSearch(ExtPlayer player, string query, string tab)
	{
		string error;
		if (player.GetFractionMemberData() == null)
		{
			EmitEmptyDatabaseInit(player, tab, query ?? "");
		}
		else if (!TabletDatabaseAuth.TryAuthorizeDatabase(player, out error))
		{
			EmitEmptyDatabaseInit(player, tab, query ?? "");
		}
		else
		{
			DatabaseSearchHelper.SearchAsync(player, query, tab);
		}
	}

	public static void DatabasePlayerLoad(ExtPlayer player, string uid, string tab)
	{
		string error;
		if (player.GetFractionMemberData() == null)
		{
			ClientEvents.client_frac_main_databasePlayerInit(player, JsonConvert.SerializeObject(new
			{
				uid = (uid ?? ""),
				tab = (string.IsNullOrWhiteSpace(tab) ? "history" : tab.Trim().ToLowerInvariant()),
				rows = Array.Empty<object>()
			}));
		}
		else if (!TabletDatabaseAuth.TryAuthorizeDatabase(player, out error))
		{
			ClientEvents.client_frac_main_databasePlayerInit(player, JsonConvert.SerializeObject(new
			{
				uid = (uid ?? ""),
				tab = (string.IsNullOrWhiteSpace(tab) ? "history" : tab.Trim().ToLowerInvariant()),
				rows = Array.Empty<object>()
			}));
		}
		else
		{
			DatabaseSearchHelper.LoadPlayerCardAsync(player, uid, tab);
		}
	}

	public static void CallsAccept(ExtPlayer player, int callId)
	{
		if (NeptuneEvo.Fractions.FortMaterials.Repository.AcceptDispatcherCall(player, callId))
		{
			return;
		}
		ExtPlayer playerByID = Main.GetPlayerByID(callId);
		if (playerByID == null)
		{
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			if (fractionMemberData.Id == 8)
			{
				Ems.acceptCall(player, playerByID);
			}
			else
			{
				Police.acceptCall(player, callId);
			}
			DataBuilder.RecordCallHistory(fractionMemberData.Id, new
			{
				employee = (player.Name ?? "").Replace('_', ' '),
				uid = player.GetUUID().ToString(),
				citizen = (playerByID.Name ?? "").Replace('_', ' '),
				number = "—",
				reason = "Вызов",
				status = "Закрыт",
				comment = "Принят",
				date = DateTime.Now.ToString("dd.MM.yyyy")
			});
			Load(player, "calls");
		}
	}

	public static void BlacklistAdd(ExtPlayer player, string name, string uid, string reason)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null || !player.IsFractionAccess(RankToAccess.BlacklistManage))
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
		NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.Add(fractionMemberData.Id, name, uid, reason, player.Name, player.GetUUID().ToString());
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Игрок добавлен в чёрный список", 3000);
		Load(player, "blacklist");
	}

	public static void BlacklistRemove(ExtPlayer player, string uid, string reason)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null && player.IsFractionAccess(RankToAccess.BlacklistManage) && !string.IsNullOrWhiteSpace(uid))
		{
			if (string.IsNullOrWhiteSpace(reason) || reason.Length < 2 || reason.Length > 45)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Причина должна быть от 2 до 45 символов", 4500);
				return;
			}
			NeptuneEvo.Fractions.Table.Modules.Blacklist.Repository.Remove(fractionMemberData.Id, uid, reason, player.Name, player.GetUUID().ToString());
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Игрок удалён из чёрного списка", 3000);
			Load(player, "blacklist");
		}
	}

	public static void BonusPay(ExtPlayer player, string uid, long sum, string comment)
	{
		FractionMemberData memberFractionData = player.GetFractionMemberData();
		if (memberFractionData == null)
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(comment) || comment.Length < 2 || comment.Length > 45)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Комментарий должен быть от 2 до 45 символов", 4500);
			return;
		}
		FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
		if (fractionData == null)
		{
			return;
		}
		if (!fractionData.IsLeader(memberFractionData.Rank) && !player.IsFractionAccess(RankToAccess.TakeMoney, notify: false))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(sum, 100000000000L))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная сумма", 3000);
			return;
		}
		if (sum < 1 || fractionData.Money < sum)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
			return;
		}
		int targetUuid = (int.TryParse(uid, out var result) ? result : (-1));
		if (targetUuid <= 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный UID", 3000);
			return;
		}
		FractionMemberData targetMemberData = Manager.GetFractionMemberData(targetUuid, memberFractionData.Id);
		if (targetMemberData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Участник не найден во фракции", 3000);
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(targetUuid);
		if (playerByUUID == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок должен быть в сети для получения премии", 3000);
			return;
		}
		lock (Manager.GetStockLock(fractionData.Id))
		{
			if (fractionData.Money < sum)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств", 3000);
				return;
			}
			fractionData.Money -= sum;
			EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("fraction", "tablet_bonus", targetUuid, player.GetUUID(), $"frac:{fractionData.Id}:amt:{sum}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "fraction", "tablet_bonus", targetUuid, sum, "tabletBonusPay");
		}
		GameLog.Money($"frac({fractionData.Id})", $"player({targetUuid})", sum, "tabletBonusPay");
		string targetName = targetMemberData.Name ?? playerByUUID.Name ?? uid;
		string text = Wallet.Format(sum);
		string text2 = (player.Name ?? "").Replace('_', ' ');
		string issuerLogText = $"{targetName} ({targetUuid}): ${text} ({comment})";
		string memberLogText = "$" + text + " от " + text2 + ": " + comment;
		Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили премию $" + text + " от " + text2 + ": " + comment, 5000);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Премия выдана", 3000);
		int issuerPlayerId = player.Value;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value) && !(value == null))
			{
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddLogsAsync(value, FractionLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusIssue);
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(memberFractionData.Id, targetName, targetUuid, targetMemberData.Rank, FractionLogsType.TakeMoney, memberLogText, BalanceLogKind.Bonus);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && !(value2 == null))
					{
						BonusesHelper.RefreshFraction(value2, fractionData);
					}
				}, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 547).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 534) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void BonusesPayAll(ExtPlayer player, long sum, string? comment)
	{
		FractionMemberData memberFractionData = player.GetFractionMemberData();
		if (memberFractionData == null)
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(comment) || comment.Length < 2 || comment.Length > 45)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Комментарий должен быть от 2 до 45 символов", 4500);
			return;
		}
		FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
		if (fractionData == null)
		{
			return;
		}
		if (!fractionData.IsLeader(memberFractionData.Rank) && !player.IsFractionAccess(RankToAccess.TakeMoney, notify: false))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(sum, 100000000000L))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная сумма", 3000);
			return;
		}
		List<ExtPlayer> recipients = new List<ExtPlayer>();
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!(player2 == null) && player2.Exists)
			{
				FractionMemberData fractionMemberData = player2.GetFractionMemberData();
				if (fractionMemberData != null && fractionMemberData.Id == fractionData.Id)
				{
					recipients.Add(player2);
				}
			}
		}
		if (recipients.Count == 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет участников в сети", 3000);
			return;
		}
		long num = sum * recipients.Count;
		lock (Manager.GetStockLock(fractionData.Id))
		{
			if (fractionData.Money < num)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
				return;
			}
			fractionData.Money -= num;
			foreach (ExtPlayer item in recipients)
			{
				int uUID = item.GetUUID();
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("fraction", "tablet_bonus_all", uUID, player.GetUUID(), $"frac:{fractionData.Id}:amt:{sum}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "fraction", "tablet_bonus_all", uUID, sum, "tabletBonusPayAll");
			}
		}
		GameLog.Money($"frac({fractionData.Id})", "server", num, "tabletBonusPayAll");
		string formattedSum = Wallet.Format(sum);
		string issuerName = (player.Name ?? "").Replace('_', ' ');
		foreach (ExtPlayer item2 in recipients)
		{
			Notify.Send(item2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили премию $" + formattedSum + " от " + issuerName + ": " + comment, 5000);
		}
		string issuerLogText = $"${formattedSum} x{recipients.Count} ({comment})";
		BonusesMassState.SetFractionPending(fractionData.Id, sum, recipients.Count);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Премии выданы ({recipients.Count})", 3000);
		int issuerPlayerId = player.Value;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			foreach (ExtPlayer item3 in recipients)
			{
				FractionMemberData fractionMemberData2 = item3.GetFractionMemberData();
				if (fractionMemberData2 != null)
				{
					await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(memberFractionData.Id, fractionMemberData2.Name, fractionMemberData2.UUID, fractionMemberData2.Rank, FractionLogsType.TakeMoney, "$" + formattedSum + " от " + issuerName + ": " + comment, BalanceLogKind.Bonus);
				}
			}
			if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value) && !(value == null))
			{
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddLogsAsync(value, FractionLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusMass);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Main.PlayerIdToEntity.TryGetValue(issuerPlayerId, out ExtPlayer value2) && !(value2 == null))
					{
						BonusesHelper.RefreshFraction(value2, fractionData);
					}
				}, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 662).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesPayAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 641) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void BonusesMassPay(ExtPlayer player, string payload)
	{
		FractionMemberData memberFractionData = player.GetFractionMemberData();
		if (memberFractionData == null)
		{
			return;
		}
		FractionData fractionData = Manager.GetFractionData(memberFractionData.Id);
		if (fractionData == null)
		{
			return;
		}
		if (!fractionData.IsLeader(memberFractionData.Rank) && !player.IsFractionAccess(RankToAccess.TakeMoney, notify: false))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		List<(int, long, string)> list;
		try
		{
			JArray jArray = JArray.Parse(payload ?? "[]");
			list = new List<(int, long, string)>();
			foreach (JToken item in jArray)
			{
				if (item is JObject jObject)
				{
					int valueOrDefault = jObject.Value<int?>("staticId").GetValueOrDefault();
					long valueOrDefault2 = jObject.Value<long?>("amount").GetValueOrDefault();
					string text = (jObject.Value<string>("comment") ?? "").Trim();
					if (valueOrDefault <= 0 || valueOrDefault2 <= 0 || text.Length < 3 || text.Length > 24)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные выплаты", 3500);
						return;
					}
					list.Add((valueOrDefault, valueOrDefault2, text));
				}
			}
		}
		catch
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат файла", 3500);
			return;
		}
		if (list.Count == 0 || list.Count > 100)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Список выплат пуст или слишком большой", 3500);
			return;
		}
		Manager.EnsureFracMembers(fractionData.Id);
		if (!Manager.AllMembers.TryGetValue(fractionData.Id, out List<FractionMemberData> value))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нет участников фракции", 3000);
			return;
		}
		Dictionary<int, FractionMemberData> dictionary = new Dictionary<int, FractionMemberData>();
		foreach (FractionMemberData item2 in value)
		{
			dictionary[item2.UUID] = item2;
		}
		long num = 0L;
		foreach (var item3 in list)
		{
			if (!dictionary.ContainsKey(item3.Item1))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Игрок UID {item3.Item1} не состоит во фракции", 3500);
				return;
			}
			num += item3.Item2;
		}
		if (fractionData.Money < num)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно средств в казне", 3000);
			return;
		}
		fractionData.Money -= num;
		GameLog.Money($"frac({fractionData.Id})", "server", num, "tabletBonusMassPay");
		string issuerName = (player.Name ?? "").Replace('_', ' ');
		int num2 = 0;
		foreach (var e in list)
		{
			ExtPlayer extPlayer = NeptuneEvo.Character.Repository.GetPlayers().FirstOrDefault((ExtPlayer p) => p != null && p.Exists && p.GetUUID() == e.Item1);
			string text2 = Wallet.Format(e.Item2);
			if (extPlayer != null)
			{
				EconomyGrants.EnqueueCharacterCredit(EconomyRewardTicks.BuildReceiptKey("fraction", "tablet_bonus_mass", e.Item1, player.GetUUID(), $"frac:{fractionData.Id}:amt:{e.Item2}:s{Interlocked.Increment(ref _moneyAttemptSeq)}"), "fraction", "tablet_bonus_mass", e.Item1, e.Item2, "tabletBonusMassPay");
				Notify.Send(extPlayer, NotifyType.Success, NotifyPosition.BottomCenter, "Вы получили премию $" + text2 + " от " + issuerName + ": " + e.Item3, 5000);
				num2++;
				FractionMemberData member = dictionary[e.Item1];
				string commentCopy = e.Item3;
				long amountCopy = e.Item2;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					await NeptuneEvo.Fractions.Table.Logs.Repository.AddMemberLogAsync(memberFractionData.Id, member.Name, member.UUID, member.Rank, FractionLogsType.TakeMoney, "$" + Wallet.Format(amountCopy) + " от " + issuerName + ": " + commentCopy, BalanceLogKind.Bonus);
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 783) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				fractionData.Money += e.Item2;
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"UID {e.Item1} не в сети — пропущен", 3000);
			}
		}
		if (num2 > 0)
		{
			string issuerLogText = $"x{num2} (${Wallet.Format(num)})";
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				await NeptuneEvo.Fractions.Table.Logs.Repository.AddLogsAsync(player, FractionLogsType.TakeMoney, issuerLogText, BalanceLogKind.BonusMass);
				BonusesHelper.RefreshFraction(player, fractionData);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BonusesMassPay", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\Repository.cs", 801) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Премии выданы ({num2})", 3000);
		}
	}

	public static void PerkTreeBuy(ExtPlayer player, string type)
	{
		if (string.IsNullOrWhiteSpace(type))
		{
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData != null)
		{
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData != null)
			{
				PerkTreeHelper.BuyGangPerk(player, fractionData, type);
				GovModuleHelpers.LoadPerkTreeFractionAsync(player, fractionData);
			}
		}
	}

	public static void FinesIssue(ExtPlayer player, string uid, long sum, string reason)
	{
		if (!TabletDatabaseAuth.TryAuthorizeTicket(player, out string _))
		{
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			return;
		}
		if (!Configs.IsFractionPolic(fractionMemberData.Id) && fractionMemberData.Id != 9)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		if (!EconomyInputValidation.IsPositiveAmount(sum, 100000000000L))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная сумма", 3000);
			return;
		}
		if (string.IsNullOrWhiteSpace(reason))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Укажите причину", 3000);
			return;
		}
		if (!int.TryParse(uid, out var result))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный UID", 3000);
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(result);
		if (playerByUUID == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Игрок не найден", 3000);
			return;
		}
		FractionCommands.ticketToTarget(player, playerByUUID, (int)sum, reason.Trim());
		Load(player, "fines");
	}

	public static void ModuleAction(ExtPlayer player, string module, string action, string payload)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null)
		{
			if (module == "deliveries")
			{
				NeptuneEvo.Fractions.SupplyRequests.Repository.CompleteAction(player, payload);
			}
			return;
		}
		FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
		if (fractionData == null)
		{
			if (module == "deliveries")
			{
				NeptuneEvo.Fractions.SupplyRequests.Repository.CompleteAction(player, payload);
			}
		}
		else
		{
			if (module == null)
			{
				return;
			}
			switch (module.Length)
			{
			default:
				return;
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
							BonusesPayAll(player, result.Sum, result.Comment);
						}
						break;
					}
					case "massGet":
					case "clearMass":
					case "massPay":
						PartialModuleActions.HandleBonusesMass(player, fractionData, action, payload);
						break;
					}
					break;
				case 'c':
					if (module == "cameras")
					{
						switch (action)
						{
						case "view":
							CamerasHelper.ViewCamera(player, payload);
							break;
						case "install":
							CamerasHelper.InstallCamera(player, payload);
							break;
						case "reinstall":
							CamerasHelper.ReinstallCamera(player, payload);
							break;
						case "cancelInstall":
							CamerasHelper.CancelInstall(player);
							break;
						}
					}
					break;
				}
				return;
			case 5:
				switch (module[0])
				{
				case 's':
					if (module == "store")
					{
						if (action == "logs")
						{
							PartialModuleActions.HandleStoreLogs(player, fractionData, payload);
						}
						else
						{
							Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Склад: используйте управление фракцией", 3000);
						}
					}
					break;
				case 'f':
					if (module == "fines")
					{
						PartialModuleActions.HandleFines(player, action, payload);
					}
					break;
				case 'c':
					if (module == "calls" && action == "history")
					{
						PartialModuleActions.HandleCallsHistory(player);
					}
					break;
				}
				return;
			case 9:
				switch (module[0])
				{
				default:
					return;
				case 'c':
					if (module == "contracts")
					{
						switch (action)
						{
						case "buyScheme":
							ContractsHelper.BuyGangScheme(player, fractionData, payload);
							Load(player, "contracts");
							break;
						case "accept":
						case "claim":
						case "cancel":
							FractionContractsHelper.HandleAction(player, fractionData, action, payload);
							Load(player, "contracts");
							break;
						}
					}
					return;
				case 'f':
					break;
				}
				if (!(module == "financing"))
				{
					return;
				}
				break;
			case 8:
				switch (module[0])
				{
				default:
					return;
				case 'p':
					if (module == "perkTree")
					{
						switch (action)
						{
						case "buy":
							PerkTreeBuy(player, payload);
							break;
						case "returnPerk":
							PerkTreeHelper.ReturnPerk(player, fractionData, payload);
							Load(player, "perkTree");
							break;
						case "swapReputation":
							PerkTreeHelper.SwapReputation(player, fractionData, payload);
							Load(player, "perkTree");
							break;
						}
					}
					return;
				case 'd':
					if (module == "database")
					{
						PartialModuleActions.HandleDatabase(player, action, payload);
					}
					return;
				case 't':
					break;
				}
				if (!(module == "taxation"))
				{
					return;
				}
				break;
			case 10:
				switch (module[1])
				{
				default:
					return;
				case 'a':
					if (module == "captureMap")
					{
						CaptureMapHelper.HandleFractionAction(player, fractionData, action, payload);
					}
					return;
				case 'i':
					if (!(module == "dispatcher"))
					{
						return;
					}
					break;
				case 'e':
					if (!(module == "deliveries"))
					{
						return;
					}
					break;
				}
				break;
			case 4:
				switch (module[0])
				{
				default:
					return;
				case 'n':
					if (!(module == "news"))
					{
						return;
					}
					break;
				case 'l':
					if (!(module == "laws"))
					{
						return;
					}
					break;
				}
				break;
			case 13:
				if (!(module == "advertisement"))
				{
					return;
				}
				break;
			case 6:
			case 11:
			case 12:
				return;
			}
			GovModuleActions.HandleFraction(player, fractionData, module, action, payload);
		}
	}

	private static void EmitEmptyDatabaseInit(ExtPlayer player, string? tab, string query = "")
	{
		string tab2 = (string.IsNullOrWhiteSpace(tab) ? "players" : tab.Trim().ToLowerInvariant());
		ClientEvents.client_frac_main_databaseInit(player, JsonConvert.SerializeObject(new
		{
			tab = tab2,
			query = (query ?? ""),
			rows = Array.Empty<object>()
		}));
	}
}
