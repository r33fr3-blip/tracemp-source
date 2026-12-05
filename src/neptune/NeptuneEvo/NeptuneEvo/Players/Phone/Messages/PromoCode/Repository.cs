using System;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Core.Identity;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages.PromoCode;

public class Repository
{
	public static string Enter(ExtPlayer player, string text)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return string.Empty;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return string.Empty;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return string.Empty;
		}
		int uuid = 0;
		if (!int.TryParse(text, out uuid))
		{
			text = text.ToLower();
			if (Main.PromoCodes.ContainsKey(text))
			{
				if (accountData.PromoCodes != null && accountData.PromoCodes.Count > 0 && accountData.PromoCodes[0] == "noref")
				{
					accountData.PromoCodes[0] = text;
					long accountId = accountData.AccountId;
					string promoCodesJson = AccountJsonCodec.SerializeStringList(accountData.PromoCodes);
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 4;
						try
						{
							ulong used = await PromoCodesService.IncrementUsedAsync(text).ConfigureAwait(continueOnCapturedContext: false);
							if (used == 0L)
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									AccountData accountData2 = player.GetAccountData();
									if (accountData2?.PromoCodes != null && accountData2.PromoCodes.Count > 0 && accountData2.PromoCodes[0] == text)
									{
										accountData2.PromoCodes[0] = "noref";
									}
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось активировать промокод. Попробуйте ещё раз", 3000);
								}, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 54).ConfigureAwait(continueOnCapturedContext: false);
							}
							else
							{
								await using ServerBD db = ServerDb.OpenMain();
								if (accountId > 0)
								{
									await db.Accounts.Where((global::Database.Accounts v) => v.Id == accountId).Set((global::Database.Accounts v) => v.Promocodes, promoCodesJson).UpdateAsync()
										.ConfigureAwait(continueOnCapturedContext: false);
								}
								await PromoCodeLogger.LogActivationAsync(player, text, used).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 47) != TaskQueueAdmitResult.Accepted)
					{
						accountData.PromoCodes[0] = "noref";
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
						return string.Empty;
					}
					return LangFunc.GetText(LangType.Ru, DataName.PromoAddedToAcc);
				}
				return LangFunc.GetText(LangType.Ru, DataName.AlreadyPromoEntered);
			}
			if (Main.RefCodes.ContainsKey(text))
			{
				if (accountData.RefferalId == 0)
				{
					uuid = Main.RefCodes[text];
					if (accountData.Chars[0] == uuid || accountData.Chars[1] == uuid || accountData.Chars[2] == uuid)
					{
						return LangFunc.GetText(LangType.Ru, DataName.CantEnterPromoPersa);
					}
					accountData.RefferalId = uuid;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 2;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await db.Accounts.Where((global::Database.Accounts v) => v.Id == accountData.AccountId).Set((global::Database.Accounts v) => v.RefferalId, uuid).UpdateAsync();
							try
							{
								await db.InsertAsync(new Refferals
								{
									Uuid = characterData.UUID,
									Name = sessionData.Name,
									Uuidref = uuid,
									Success = false,
									Cost = 0,
									Createdate = DateTime.Now,
									Successdate = DateTime.MinValue,
									Refcode = text
								});
							}
							catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
							{
							}
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e, "refferals");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 109) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					return LangFunc.GetText(LangType.Ru, DataName.RefCodeUsed, text);
				}
				return LangFunc.GetText(LangType.Ru, DataName.RefCodeAlreadyUsed);
			}
			return LangFunc.GetText(LangType.Ru, DataName.NoCodeThisServ);
		}
		if (accountData.RefferalId == 0)
		{
			if (Trigger.IsOnMainThread && !UuidRegistry.IsCached(uuid))
			{
				string hopText = text;
				int hopUuid = uuid;
				if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
				{
					UuidRegistry.Contains(hopUuid);
					Trigger.SetMainTask(() =>
					{
						string text2 = Enter(live, hopText);
						if (!string.IsNullOrEmpty(text2))
						{
							NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(live, 101, text2, ServerTime.NowMsk);
						}
					}, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 162);
				}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 159) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return string.Empty;
			}
			if (!Main.ContainsUuid(uuid))
			{
				return LangFunc.GetText(LangType.Ru, DataName.NoCodeThisServ);
			}
			if (accountData.Chars[0] == uuid || accountData.Chars[1] == uuid || accountData.Chars[2] == uuid)
			{
				return LangFunc.GetText(LangType.Ru, DataName.CantEnterPromoPersa);
			}
			accountData.RefferalId = uuid;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.Accounts.Where((global::Database.Accounts v) => v.Id == accountData.AccountId).Set((global::Database.Accounts v) => v.RefferalId, uuid).UpdateAsync();
					try
					{
						await db.InsertAsync(new Refferals
						{
							Uuid = characterData.UUID,
							Name = sessionData.Name,
							Uuidref = uuid,
							Success = false,
							Cost = 0,
							Createdate = DateTime.Now,
							Successdate = DateTime.MinValue,
							Refcode = text
						});
					}
					catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
					{
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e, "refferals");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Enter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\PromoCode\\Repository.cs", 183) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return LangFunc.GetText(LangType.Ru, DataName.RefCodeUsed, uuid);
		}
		return LangFunc.GetText(LangType.Ru, DataName.RefCodeAlreadyUsed);
	}
}
