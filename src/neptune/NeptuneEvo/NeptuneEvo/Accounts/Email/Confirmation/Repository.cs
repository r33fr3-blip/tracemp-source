using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Accounts.Email.Confirmation.Models;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Mail;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Email.Confirmation;

public class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Email.Confirmation.Repository");

	public static async Task<(EmailConfirmEnum result, string? canonicalHint)> Confirm(ExtPlayer player, string email)
	{
		_ = 2;
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return (result: EmailConfirmEnum.LoadingError, canonicalHint: "not_logged_in");
			}
			if (player.GetSessionData() == null)
			{
				return (result: EmailConfirmEnum.LoadingError, canonicalHint: "no_session");
			}
			if (string.IsNullOrWhiteSpace(email))
			{
				return (result: EmailConfirmEnum.DataError, canonicalHint: "empty");
			}
			email = email.Trim();
			string canonical;
			switch (EmailValidator.Validate(email, out canonical))
			{
			case EmailValidationCode.InvalidFormat:
				return (result: EmailConfirmEnum.InvalidEmailFormat, canonicalHint: null);
			case EmailValidationCode.DomainNotAllowed:
				return (result: EmailConfirmEnum.InvalidEmailDomain, canonicalHint: null);
			case EmailValidationCode.MustMatchCanonical:
				return (result: EmailConfirmEnum.InvalidEmailCanonical, canonicalHint: canonical);
			default:
			{
				email = canonical;
				if (!IdentityClient.IsAvailable)
				{
					return (result: EmailConfirmEnum.Error, canonicalHint: "identity");
				}
				if (accountData.IdentityId <= 0)
				{
					return (result: EmailConfirmEnum.Error, canonicalHint: "no_account");
				}
				IdentityAccountSnapshot identityAccountSnapshot = await IdentityClient.LookupAccountAsync(email, forceFresh: true);
				if (identityAccountSnapshot != null && identityAccountSnapshot.AccountId != accountData.IdentityId)
				{
					return (result: EmailConfirmEnum.EmailReg, canonicalHint: null);
				}
				string value = await NeptuneEvo.Accounts.Email.Repository.AddConfirmation(player, email);
				if (string.IsNullOrEmpty(value))
				{
					return (result: EmailConfirmEnum.Error, canonicalHint: "save");
				}
				MailSendResult mailSendResult = await MailApiClient.SendAsync("verify.php", new Dictionary<string, string>
				{
					["email"] = email,
					["name"] = accountData.Login ?? "",
					["hash"] = value,
					["sid"] = Main.ServerNumber.ToString()
				}).ConfigureAwait(continueOnCapturedContext: false);
				if (!mailSendResult.Ok)
				{
					return (result: EmailConfirmEnum.Error, canonicalHint: (mailSendResult.Error == "recipient_unavailable") ? "recipient_unavailable" : "mail");
				}
				return (result: EmailConfirmEnum.Success, canonicalHint: null);
			}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Register Exception: " + ex.ToString());
			return (result: EmailConfirmEnum.Error, canonicalHint: null);
		}
	}

	public static void VerificationConfirm(string hash, string ga)
	{
		Trigger.SetMainTask(() =>
		{
			ExtPlayer extPlayer = null;
			try
			{
				if (!string.IsNullOrWhiteSpace(hash) && hash.Length == 128)
				{
					string verificationEmail;
					(extPlayer, verificationEmail) = NeptuneEvo.Accounts.Email.Repository.GetConfirmation(hash);
					if (!(extPlayer == null) && !string.IsNullOrEmpty(verificationEmail))
					{
						AccountData accountData = extPlayer.GetAccountData();
						if (accountData == null)
						{
							Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала войдите в аккаунт.", 4000);
						}
						else
						{
							string playerLogin = accountData.Login;
							if (string.IsNullOrEmpty(playerLogin))
							{
								Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить почту. Перезайдите.", 4000);
							}
							else
							{
								string previousEmail = accountData.Email;
								string previousGa = accountData.Ga;
								accountData.Ga = ga;
								accountData.Email = verificationEmail;
								Main.LoginToEmail[playerLogin.ToLower()] = verificationEmail;
								if (Trigger.SetPlayerLifecycleTask(extPlayer, async (ExtPlayer live, CancellationToken ct) =>
								{
									try
									{
										await using ServerBD db = ServerDb.OpenMain();
										if (accountData.IdentityId > 0)
										{
											await IdentityClient.SetEmailAsync(accountData.IdentityId, verificationEmail);
										}
										await NeptuneEvo.Players.Session.Repository.DeleteByAccountAsync(db, accountData.AccountId);
										await db.Accounts.Where((global::Database.Accounts v) => v.Id == accountData.AccountId).Set((global::Database.Accounts v) => v.Ga, AccountJsonCodec.NullIfEmpty(ga)).UpdateAsync();
										NeptuneEvo.Accounts.Email.Repository.DeleteConfirmation(hash);
										Trigger.SetMainTask(() =>
										{
											ClientEvents.client_accountStore_Email(live, verificationEmail);
											ClientEvents.client_accountStore_Ga(live, accountData.Ga ?? "");
											Notify.Send(live, NotifyType.Info, NotifyPosition.BottomCenter, "Почта подтверждена успешно.", 5000);
											NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(live, 101, "Почта подтверждена успешно.", ServerTime.NowMsk);
										}, "VerificationConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Confirmation\\Repository.cs", 134);
									}
									catch (Exception arg2)
									{
										Log.Write($"VerificationConfirm Exception: {arg2}");
										accountData.Email = previousEmail;
										accountData.Ga = previousGa;
										if (string.IsNullOrEmpty(previousEmail))
										{
											Main.LoginToEmail.TryRemove(playerLogin.ToLower(), out string _);
										}
										else
										{
											Main.LoginToEmail[playerLogin.ToLower()] = previousEmail;
										}
										Notify.Send(live, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить почту. Запросите письмо ещё раз.", 5000);
									}
								}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "VerificationConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Confirmation\\Repository.cs", 117) == TaskQueueAdmitResult.Rejected)
								{
									accountData.Email = previousEmail;
									accountData.Ga = previousGa;
									if (string.IsNullOrEmpty(previousEmail))
									{
										Main.LoginToEmail.TryRemove(playerLogin.ToLower(), out string _);
									}
									else
									{
										Main.LoginToEmail[playerLogin.ToLower()] = previousEmail;
									}
									Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Запросите письмо ещё раз.", 5000);
								}
							}
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"VerificationConfirm Exception: {arg}");
				if (extPlayer != null)
				{
					Notify.Send(extPlayer, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось подтвердить почту. Запросите письмо ещё раз.", 5000);
				}
			}
		}, "VerificationConfirm", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\Email\\Confirmation\\Repository.cs", 84);
	}
}
