using System.Threading.Tasks;
using Database;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players.Session;
using NeptuneEvo.Utils;

namespace NeptuneEvo.Accounts.NewPassword;

internal class Repository
{
	public enum ChangePasswordResult
	{
		Ok,
		NoAccount,
		BadCurrent,
		Same,
		Policy,
		DbError,
		IdentityUnavailable
	}

	public static async Task<(ChangePasswordResult result, PasswordValidationCode policyCode)> ChangePasswordWithCurrentAsync(ExtPlayer player, string currentPlain, string newPlain)
	{
		if (!player.IsCharacterData())
		{
			return (result: ChangePasswordResult.NoAccount, policyCode: PasswordValidationCode.Valid);
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return (result: ChangePasswordResult.NoAccount, policyCode: PasswordValidationCode.Valid);
		}
		currentPlain = currentPlain ?? "";
		newPlain = newPlain ?? "";
		if (currentPlain == newPlain)
		{
			return (result: ChangePasswordResult.Same, policyCode: PasswordValidationCode.Valid);
		}
		PasswordValidationCode passwordValidationCode = PasswordValidator.Validate(newPlain, accountData.Login ?? "");
		if (passwordValidationCode != PasswordValidationCode.Valid)
		{
			return (result: ChangePasswordResult.Policy, policyCode: passwordValidationCode);
		}
		await IdentityClient.EnsureHealthyCachedAsync();
		if (!IdentityClient.IsAvailable || accountData.IdentityId <= 0)
		{
			return (result: ChangePasswordResult.IdentityUnavailable, policyCode: PasswordValidationCode.Valid);
		}
		if (!(await IdentityClient.AuthenticateAsync(accountData.Login ?? "", currentPlain)).Ok)
		{
			return (result: ChangePasswordResult.BadCurrent, policyCode: PasswordValidationCode.Valid);
		}
		if (!(await IdentityClient.SetPasswordAsync(accountData.IdentityId, newPlain)))
		{
			return (result: ChangePasswordResult.DbError, policyCode: PasswordValidationCode.Valid);
		}
		await using (ServerBD db = ServerDb.OpenMain())
		{
			await NeptuneEvo.Players.Session.Repository.DeleteByAccountAsync(db, accountData.AccountId);
		}
		GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", "Смена пароля (Identity)");
		return (result: ChangePasswordResult.Ok, policyCode: PasswordValidationCode.Valid);
	}
}
