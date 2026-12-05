using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Core;

public static class PromoCodesService
{
	public static async Task<ulong> ReadUsedAsync(string promo)
	{
		string key = NormalizePromo(promo);
		if (key.Length == 0)
		{
			return 0uL;
		}
		ulong valueOrDefault;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			valueOrDefault = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from p in db.PromocodesNew
				where p.Promo.ToLower() == key
				select p.Used).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
		}
		return valueOrDefault;
	}

	public static async Task<ulong> IncrementUsedAsync(string promo)
	{
		string key = NormalizePromo(promo);
		if (key.Length == 0)
		{
			return 0uL;
		}
		ulong result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			if (await db.PromocodesNew.Where((PromocodesNews p) => p.Promo.ToLower() == key).Set((PromocodesNews p) => p.Used, (PromocodesNews p) => (p.Used ?? 0uL) + 1uL).UpdateAsync()
				.ConfigureAwait(continueOnCapturedContext: false) <= 0)
			{
				result = 0uL;
			}
			else
			{
				ulong valueOrDefault = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from p in db.PromocodesNew
					where p.Promo.ToLower() == key
					select p.Used).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
				lock (Main.PromoCodes)
				{
					if (Main.PromoCodes.TryGetValue(key, out Main.PromoCodesData value) && value != null)
					{
						value.UsedTimes = valueOrDefault;
					}
				}
				result = valueOrDefault;
			}
		}
		return result;
	}

	public static async Task<ulong> IncrementRewardReceivedAsync(string promo)
	{
		string key = NormalizePromo(promo);
		if (key.Length == 0)
		{
			return 0uL;
		}
		ulong result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			if (await db.PromocodesNew.Where((PromocodesNews p) => p.Promo.ToLower() == key).Set((PromocodesNews p) => p.Rewardreceived, (PromocodesNews p) => (p.Rewardreceived ?? 0uL) + 1uL).UpdateAsync()
				.ConfigureAwait(continueOnCapturedContext: false) <= 0)
			{
				result = 0uL;
			}
			else
			{
				ulong valueOrDefault = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from p in db.PromocodesNew
					where p.Promo.ToLower() == key
					select p.Rewardreceived).ConfigureAwait(continueOnCapturedContext: false)).GetValueOrDefault();
				lock (Main.PromoCodes)
				{
					if (Main.PromoCodes.TryGetValue(key, out Main.PromoCodesData value) && value != null)
					{
						value.RewardReceived = valueOrDefault;
					}
				}
				result = valueOrDefault;
			}
		}
		return result;
	}

	private static string NormalizePromo(string? promo)
	{
		return (promo ?? string.Empty).Trim().ToLowerInvariant();
	}

	public static void CheckMyBonusCode(ExtPlayer player, string bonuscode)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 7) || bonuscode.Length == 0)
			{
				return;
			}
			string text = bonuscode.ToLower();
			if (accountData.BonusCodes == null)
			{
				return;
			}
			if (!Main.BonusCodes.ContainsKey(text))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBonusMore), 5000);
				return;
			}
			Main.BonusCodesData value;
			lock (Main.BonusCodes)
			{
				if (accountData.BonusCodes.Contains(text))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusUsed), 5000);
					return;
				}
				if (!Main.BonusCodes.TryGetValue(text, out value) || value == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoBonusMore), 5000);
					return;
				}
				if (value.UsedLimit != 0L && value.UsedTimes >= value.UsedLimit)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusEnd, value.UsedLimit), 3000);
					return;
				}
			}
			int uuid = characterData.UUID;
			long rewardMoney = value.RewardMoney;
			byte rewardVipLvl = value.RewardVipLvl;
			ushort rewardVipDays = value.RewardVipDays;
			byte rewardExp = value.RewardExp;
			string rewardMessage = value.RewardMessage;
			bool gender = characterData.Gender;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					string operationKey = $"bonus:reward:{uuid}:code:{text}";
					if (rewardMoney == 0L || await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(operationKey, "bonus", "reward", "character", uuid, rewardMoney, "bonus_reward").ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							AccountData accountData2 = player.GetAccountData();
							CharacterData characterData2 = player.GetCharacterData();
							if (accountData2?.BonusCodes == null || characterData2 == null)
							{
								return;
							}
							lock (Main.BonusCodes)
							{
								if (!accountData2.BonusCodes.Contains(text) && Main.BonusCodes.TryGetValue(text, out Main.BonusCodesData value2) && value2 != null)
								{
									if (value2.UsedLimit != 0L && value2.UsedTimes >= value2.UsedLimit)
									{
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusEnd, value2.UsedLimit), 3000);
									}
									else
									{
										NeptuneEvo.Chars.Repository.Remove(player, $"char_{characterData2.UUID}", "inventory", ItemId.Present);
										Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OpenGift), 3000);
										if (gender)
										{
											Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.OpenedGift));
										}
										else
										{
											Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.OpenedaGift));
										}
										accountData2.BonusCodes.Add(text);
										GameLog.Money("server", $"player({characterData2.UUID})", rewardMoney, "BonusReward(" + text + ")");
										Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, rewardMessage ?? "", 15000);
										value2.UsedTimes++;
										ulong usedTimes = value2.UsedTimes;
										if (Trigger.SetDefaultTask(async (CancellationToken cancellationToken) =>
										{
											_ = 1;
											try
											{
												await using ServerBD db = ServerDb.OpenMain();
												await db.Bonuscodes.Where((Bonuscodes v) => v.Code == text).Set((Bonuscodes v) => v.Used, usedTimes).UpdateAsync();
											}
											catch (Exception e)
											{
												NeptuneEvo.Debugs.Repository.Exception(e);
											}
										}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CheckMyBonusCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 198) != TaskQueueAdmitResult.Accepted)
										{
											Main.Log.Write("PromoCodesService admit rejected");
										}
										if (rewardMoney != 0L)
										{
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"[BONUS] +{rewardMoney}$", 15000);
										}
										if (rewardVipLvl != 0)
										{
											NeptuneEvo.Chars.Repository.GrantPromoPremium(player, rewardVipLvl, rewardVipDays);
										}
										if (rewardExp != 0)
										{
											Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"[BONUS] +{rewardExp} EXP", 15000);
											UpdateData.Exp(player, rewardExp);
										}
									}
								}
							}
						}, "CheckMyBonusCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 169).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
				catch (Exception arg)
				{
					Main.Log.Write($"CheckMyBonusCode Task Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CheckMyBonusCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 150) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("PromoCodesService admit rejected");
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write("CheckMyBonusCode Exception: " + ex.ToString());
		}
	}

	public static void CheckMyPromoCode(ExtPlayer player, bool sendstats = true)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			List<string> promoCodes = accountData.PromoCodes;
			int uuid = characterData.UUID;
			long accountId = accountData.AccountId;
			string login = accountData.Login ?? "";
			string playerName = sessionData.Name;
			int refferalId = accountData.RefferalId;
			if (promoCodes != null && promoCodes.Count > 0 && promoCodes[0] != "noref" && !accountData.PresentGet)
			{
				string promo = promoCodes[0];
				if (!Main.PromoCodes.ContainsKey(promo))
				{
					promoCodes[0] = "noref";
					Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusOver), 7000);
				}
				else if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					try
					{
						await ApplyPromoPresentAsync(player, uuid, accountId, promo).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception arg)
					{
						Main.Log.Write($"ApplyPromoPresentAsync Exception: {arg}");
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CheckMyPromoCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 276) != TaskQueueAdmitResult.Accepted)
				{
					Main.Log.Write("PromoCodesService admit rejected");
				}
			}
			if (refferalId != 0 && !accountData.RefPresentGet && characterData.LVL >= 3 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await ApplyReferralPresentAsync(player, uuid, accountId, login, playerName, refferalId).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Main.Log.Write($"ApplyReferralPresentAsync Exception: {arg}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CheckMyPromoCode", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 295) != TaskQueueAdmitResult.Accepted)
			{
				Main.Log.Write("PromoCodesService admit rejected");
			}
			if (promoCodes != null && promoCodes.Count > 0 && promoCodes[0] == "noref" && refferalId == 0 && !accountData.PresentGet && !accountData.RefPresentGet)
			{
				Trigger.SendChatMessage(player, "~r~Вы не указывали промокод или реф.код при регистрации, но всё еще можете активировать любой из промокодов через телефон (M -> Подарок).");
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write("CheckMyPromoCode Exception: " + ex.ToString());
		}
	}

	private static async Task ApplyPromoPresentAsync(ExtPlayer player, int uuid, long accountId, string promo)
	{
		long rewardMoney;
		byte rewardVipLvl;
		ushort rewardVipDays;
		string rewardMessage;
		ulong rewardLimit;
		uint creatorUuid;
		lock (Main.PromoCodes)
		{
			if (!Main.PromoCodes.TryGetValue(promo, out Main.PromoCodesData value) || value == null)
			{
				return;
			}
			if (value.RewardLimit != 0L && value.RewardReceived >= value.RewardLimit)
			{
				rewardMoney = -1L;
				rewardVipLvl = 0;
				rewardVipDays = 0;
				rewardMessage = null;
				rewardLimit = value.RewardLimit;
				creatorUuid = 0u;
			}
			else
			{
				rewardMoney = value.RewardMoney;
				rewardVipLvl = value.RewardVipLvl;
				rewardVipDays = value.RewardVipDays;
				rewardMessage = value.RewardMessage;
				rewardLimit = value.RewardLimit;
				creatorUuid = value.CreatorUUID;
			}
		}
		if (rewardMoney < 0)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusEnd, rewardLimit), 3000);
			}, "ApplyPromoPresentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 356).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		string opKey = $"promo:reward:{uuid}:code:{promo}";
		if (!(await PreparePromoRewardsAsync(opKey, uuid, promo, rewardMoney, creatorUuid).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		EconomyOpRow economyOpRow = await EconomyOps.FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
		bool alreadyCompleted = economyOpRow != null && economyOpRow.Status == "completed";
		if (!alreadyCompleted)
		{
			if (rewardMoney != 0L)
			{
				if (!(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync(opKey, "promo", "reward", "character", uuid, rewardMoney, "promo_reward").ConfigureAwait(continueOnCapturedContext: false)))
				{
					return;
				}
			}
			else if (await EconomyOps.EnsureAsync(opKey, "promo", "reward", null).ConfigureAwait(continueOnCapturedContext: false) == null)
			{
				return;
			}
		}
		if (creatorUuid != 0)
		{
			try
			{
				if (await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"promo:creator:{creatorUuid}:from:{uuid}:code:{promo}", "promo", "creator_reward", "character", (int)creatorUuid, 500L, "promo_creator_reward").ConfigureAwait(continueOnCapturedContext: false))
				{
					GameLog.Money("server", $"player({creatorUuid})", 500L, "PromoOwnerReward(" + promo + ")");
				}
			}
			catch (Exception arg)
			{
				Main.Log.Write($"PromoCreatorReward Exception: {arg}");
			}
		}
		bool applied = false;
		bool shouldBumpReceived = false;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null || accountData.PresentGet)
			{
				return;
			}
			lock (Main.PromoCodes)
			{
				if (Main.PromoCodes.TryGetValue(promo, out Main.PromoCodesData value2) && value2 != null)
				{
					if (value2.RewardLimit != 0L && value2.RewardReceived >= value2.RewardLimit)
					{
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BonusEnd, value2.RewardLimit), 3000);
					}
					else
					{
						accountData.PresentGet = true;
						if (!alreadyCompleted && value2.RewardLimit != 0L)
						{
							shouldBumpReceived = true;
						}
						GameLog.Money("server", $"player({uuid})", rewardMoney, "PromoReward(" + promo + ")");
						if (rewardVipLvl != 0)
						{
							NeptuneEvo.Chars.Repository.GrantPromoPremium(player, rewardVipLvl, rewardVipDays, "promoCodeVIP");
						}
						Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, rewardMessage ?? "", 15000);
						if (creatorUuid != 0)
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID((int)creatorUuid);
							if (playerByUUID != null)
							{
								Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NagradaLvlPromo, player.Name), 5000);
							}
						}
						applied = true;
					}
				}
			}
		}, "ApplyPromoPresentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 415).ConfigureAwait(continueOnCapturedContext: false);
		if (!applied)
		{
			return;
		}
		await PersistAccountPresentAsync(accountId, true).ConfigureAwait(continueOnCapturedContext: false);
		if (rewardMoney == 0L && !alreadyCompleted)
		{
			EconomyOpRow economyOpRow2 = await EconomyOps.FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
			if (economyOpRow2 != null && economyOpRow2.Status != "completed" && !(await EconomyOps.MarkStatusAsync(economyOpRow2.Id, economyOpRow2.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
			{
				EconomyOpRow economyOpRow3 = await EconomyOps.FindByKeyAsync(opKey).ConfigureAwait(continueOnCapturedContext: false);
				if (economyOpRow3 == null || economyOpRow3.Status != "completed")
				{
					EconomyIntegrityDiagnostics.AlertImpossible("promo_mark_status_failed", "key=" + opKey);
				}
			}
		}
		if (shouldBumpReceived)
		{
			try
			{
				await IncrementRewardReceivedAsync(promo).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}
		try
		{
			ulong usedTimes = await ReadUsedAsync(promo).ConfigureAwait(continueOnCapturedContext: false);
			await PromoCodeLogger.LogRewardAsync(player, promo, (uint)rewardMoney, rewardVipLvl, rewardVipDays, "", usedTimes).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg2)
		{
			Main.Log.Write($"PromoCodeLogger.LogReward Exception: {arg2}");
		}
	}

	private static Task<bool> PreparePromoRewardsAsync(string opKey, int uuid, string promo, long rewardMoney, uint creatorUuid)
	{
		return checked(EconomyWriteCoordinator.RunAsync((creatorUuid != 0) ? new string[2]
		{
			EconomyWriteCoordinator.Character(uuid),
			EconomyWriteCoordinator.Character((int)creatorUuid)
		} : new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			bool result;
			await using (MySqlConnection connection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase)))
			{
				await connection.OpenAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
				bool flag;
				await using (MySqlTransaction tx = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (await EconomyOps.EnsureInTransaction(connection, tx, opKey, "promo", "reward", null).ConfigureAwait(continueOnCapturedContext: false) == null)
					{
						flag = false;
					}
					else
					{
						bool flag2 = rewardMoney != 0;
						if (flag2)
						{
							flag2 = await EconomyPayoutIntents.EnsureInTransaction(connection, tx, opKey, "promo", "reward", "character", uuid, rewardMoney, "cash", null, "promo_reward").ConfigureAwait(continueOnCapturedContext: false) == null;
						}
						if (flag2)
						{
							flag = false;
						}
						else
						{
							flag2 = creatorUuid != 0;
							if (flag2)
							{
								flag2 = await EconomyPayoutIntents.EnsureInTransaction(connection, tx, $"promo:creator:{creatorUuid}:from:{uuid}:code:{promo}", "promo", "creator_reward", "character", (int)creatorUuid, 500L, "cash", null, "promo_creator_reward").ConfigureAwait(continueOnCapturedContext: false) == null;
							}
							if (flag2)
							{
								flag = false;
							}
							else
							{
								await tx.CommitAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
								flag = true;
							}
						}
					}
				}
				result = flag;
			}
			return result;
		}));
	}

	private static async Task ApplyReferralPresentAsync(ExtPlayer player, int uuid, long accountId, string login, string playerName, int refferalId)
	{
		if (!(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"referral:present:{uuid}", "referral", "present", "character", uuid, 1500L, "referral_present").ConfigureAwait(continueOnCapturedContext: false)) || !(await TryApplyKeyedTraceCoinsAsync($"referral:present:tc:{uuid}", "referral", "present_tc", login, 100, player).ConfigureAwait(continueOnCapturedContext: false)) || !(await ApplyReferralOwnerRewardsAsync(uuid, playerName, refferalId).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return;
		}
		bool flagged = false;
		await Trigger.RunOnMainThreadAsync(() =>
		{
			AccountData accountData = player.GetAccountData();
			if (accountData != null && !accountData.RefPresentGet)
			{
				accountData.RefPresentGet = true;
				GameLog.Money("server", $"player({uuid})", 5000L, $"RefReward({refferalId})");
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RefBonus, player.GetCharacterData()?.LVL ?? 0), 15000);
				flagged = true;
			}
		}, "ApplyReferralPresentAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 561).ConfigureAwait(continueOnCapturedContext: false);
		if (flagged)
		{
			bool? refPresent = true;
			await PersistAccountPresentAsync(accountId, null, refPresent).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<bool> ApplyReferralOwnerRewardsAsync(int fromUuid, string playerName, int refferalId)
	{
		bool result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			int num = await LinqToDBAsyncCompatibility.CountAsync(db.Refferals.Where((Refferals v) => v.Uuidref == (int?)refferalId && v.Success == (bool?)true));
			RefferalData refferalData = null;
			for (int num2 = 0; num2 < NeptuneEvo.Chars.Repository.RefferalsData.Length; num2++)
			{
				if (NeptuneEvo.Chars.Repository.RefferalsData[num2].Count <= num)
				{
					refferalData = NeptuneEvo.Chars.Repository.RefferalsData[num2];
				}
			}
			bool targetOnline;
			if (refferalData == null)
			{
				result = true;
			}
			else
			{
				GameLog.Money("server", $"player({refferalId})", refferalData.Money, $"RefOwnerReward({num})");
				ExtPlayer target = Main.GetPlayerByUUID(refferalId);
				AccountData targetAccountData = target?.GetAccountData();
				targetOnline = target != null && targetAccountData != null;
				if (refferalData.Money > 0 && !(await NeptuneEvo.Character.Save.Repository.CreditTargetAsync($"referral:reward:{refferalId}:from:{fromUuid}", "referral", "reward", "character", refferalId, refferalData.Money, "referral_reward").ConfigureAwait(continueOnCapturedContext: false)))
				{
					result = false;
				}
				else
				{
					if (refferalData.TC <= 0)
					{
						goto IL_0488;
					}
					string text = (targetOnline ? (targetAccountData.Login ?? "") : Main.GetLoginFromUUID(refferalId));
					if (string.IsNullOrEmpty(text) || await TryApplyKeyedTraceCoinsAsync($"referral:reward:tc:{refferalId}:from:{fromUuid}", "referral", "reward_tc", text, refferalData.TC, targetOnline ? target : null).ConfigureAwait(continueOnCapturedContext: false))
					{
						goto IL_0488;
					}
					result = false;
				}
			}
			goto end_IL_008c;
			IL_0488:
			if (targetOnline)
			{
				int ownerUuid = refferalId;
				int money = refferalData.Money;
				int tc = refferalData.TC;
				int vipId = refferalData.VipId;
				int vipDays = refferalData.VipDays;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
					if (!(playerByUUID == null) && playerByUUID.IsCharacterData())
					{
						string text2 = LangFunc.GetText(LangType.Ru, DataName.RefBonusGet, playerName);
						if (vipId > 0)
						{
							string tierName = NeptuneEvo.Premium.Repository.GetTierName(NeptuneEvo.Chars.Repository.MapPromoVipToTier(vipId));
							text2 += $" {tierName} ({vipDays} дн.);";
							NeptuneEvo.Chars.Repository.GrantPromoPremium(playerByUUID, vipId, vipDays, "RefVIP");
						}
						if (money > 0)
						{
							text2 = text2 + " Игровая валюта (+" + Wallet.Format(money) + "$);";
						}
						if (tc > 0)
						{
							text2 = text2 + " TraceCoins (+" + Wallet.Format(tc) + "RB);";
						}
						Notify.Send(playerByUUID, NotifyType.Success, NotifyPosition.BottomCenter, text2, 5000);
					}
				}, "ApplyReferralOwnerRewardsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PromoCodesService.cs", 645).ConfigureAwait(continueOnCapturedContext: false);
			}
			else if (refferalData.VipId > 0)
			{
				PremiumTier rewardTier = NeptuneEvo.Chars.Repository.MapPromoVipToTier(refferalData.VipId);
				var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from c in db.Characters
					where c.Uuid == refferalId
					select new { c.PremiumTier, c.PremiumUntil });
				if (anon != null)
				{
					var (newTier, value, result2) = NeptuneEvo.Premium.Repository.ComputePromoGrant((byte)anon.PremiumTier, anon.PremiumUntil, rewardTier, refferalData.VipDays);
					if (result2 != NeptuneEvo.Premium.Repository.PromoGrantResult.SkippedLower)
					{
						await db.Characters.Where((Characters c) => c.Uuid == refferalId).Set((Characters c) => c.PremiumTier, (sbyte)newTier).Set((Characters c) => c.PremiumUntil, value)
							.UpdateAsync();
						GameLog.Money("server", $"player({refferalId})", 1L, $"RefVIP({newTier}lvl, {refferalData.VipDays}d, {result2})");
					}
				}
			}
			await db.Refferals.Where((Refferals r) => r.Uuid == fromUuid).Set((Refferals r) => r.Success, true).Set((Refferals r) => r.Successdate, DateTime.Now)
				.UpdateAsync();
			result = true;
			end_IL_008c:;
		}
		return result;
	}

	private static Task<bool> TryApplyKeyedTraceCoinsAsync(string operationKey, string domain, string operationType, string login, int delta, ExtPlayer? onlinePlayer)
	{
		return EconomyTraceCoins.TryApplyByLoginAsync(operationKey, domain, operationType, login, delta, onlinePlayer);
	}

	private static async Task PersistAccountPresentAsync(long accountId, bool? present = null, bool? refPresent = null)
	{
		if (accountId <= 0 || (present != true && refPresent != true))
		{
			return;
		}
		await using ServerBD db = ServerDb.OpenMain();
		if (present == true && refPresent == true)
		{
			await db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Set((Expression<Func<global::Database.Accounts, sbyte>>)((global::Database.Accounts a) => a.Present), (sbyte)1).Set((Expression<Func<global::Database.Accounts, sbyte>>)((global::Database.Accounts a) => a.Refpresent), (sbyte)1)
				.UpdateAsync();
		}
		else if (present == true)
		{
			await db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Set((Expression<Func<global::Database.Accounts, sbyte>>)((global::Database.Accounts a) => a.Present), (sbyte)1).UpdateAsync();
		}
		else
		{
			await db.Accounts.Where((global::Database.Accounts a) => a.Id == accountId).Set((Expression<Func<global::Database.Accounts, sbyte>>)((global::Database.Accounts a) => a.Refpresent), (sbyte)1).UpdateAsync();
		}
	}
}
