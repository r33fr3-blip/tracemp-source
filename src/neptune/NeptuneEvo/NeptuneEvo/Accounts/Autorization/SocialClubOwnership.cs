using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Identity;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.Autorization;

public static class SocialClubOwnership
{
	private static readonly nLog Log = new nLog("Accounts.Autorization.SocialClubOwnership");

	public static readonly TimeSpan ReclaimIdleAge = TimeSpan.FromDays(14.0);

	public static bool HasEmptyCharacterSlots(global::Database.Accounts row)
	{
		if (row == null)
		{
			return false;
		}
		if (row.Character1 == -1 && row.Character2 == -1)
		{
			return row.Character3 == -2;
		}
		return false;
	}

	public static bool IsReclaimable(global::Database.Accounts? row, DateTime? now = null)
	{
		if (row == null)
		{
			return false;
		}
		if (!HasEmptyCharacterSlots(row))
		{
			return false;
		}
		if (row.TraceCoins != 0 || row.RubleCoins != 0)
		{
			return false;
		}
		DateTime dateTime = now ?? DateTime.Now;
		if (row.LastSelectCharUUID == 0)
		{
			return true;
		}
		return row.ExitDate < dateTime - ReclaimIdleAge;
	}

	public static async Task<global::Database.Accounts?> FindHolderByLiveScAsync(ServerBD db, string? liveSc, long exceptMainAccountId = 0L)
	{
		if (db == null || !SocialClubBind.IsLiveIdValid(liveSc))
		{
			return null;
		}
		IQueryable<global::Database.Accounts> source = db.Accounts.Where((global::Database.Accounts a) => a.Socialclub == liveSc);
		if (exceptMainAccountId > 0)
		{
			source = source.Where((global::Database.Accounts a) => a.Id != exceptMainAccountId);
		}
		return await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(source).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<(ScTakenDisposition disposition, global::Database.Accounts? holder)> ClassifyLiveTakenAsync(ServerBD db, string? liveSc, long exceptMainAccountId = 0L, DateTime? now = null)
	{
		global::Database.Accounts accounts = await FindHolderByLiveScAsync(db, liveSc, exceptMainAccountId).ConfigureAwait(continueOnCapturedContext: false);
		if (accounts == null)
		{
			return (disposition: ScTakenDisposition.Free, holder: null);
		}
		if (IsReclaimable(accounts, now))
		{
			return (disposition: ScTakenDisposition.Reclaimable, holder: accounts);
		}
		return (disposition: ScTakenDisposition.Alive, holder: accounts);
	}

	public static async Task<string?> TryResolveHolderLoginAsync(long traceId)
	{
		if (traceId <= 0)
		{
			return null;
		}
		try
		{
			return await IdentityClient.ResolveLoginAsync(traceId).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception arg)
		{
			Log.Write($"TryResolveHolderLoginAsync Exception: {arg}");
			return null;
		}
	}

	public static string FormatTakenMessage(string? holderLogin, long holderAccountId)
	{
		string text = ((!string.IsNullOrWhiteSpace(holderLogin)) ? holderLogin.Trim() : $"id={holderAccountId}");
		return "Этот Social Club уже привязан к аккаунту " + text + ". Войдите в него или обратитесь в поддержку.";
	}

	public static async Task<string> BuildTakenMessageAsync(ServerBD db, string? liveSc, long exceptMainAccountId = 0L)
	{
		global::Database.Accounts holder = await FindHolderByLiveScAsync(db, liveSc, exceptMainAccountId).ConfigureAwait(continueOnCapturedContext: false);
		if (holder == null)
		{
			return "Этот Social Club уже привязан к другому аккаунту.";
		}
		return FormatTakenMessage(await TryResolveHolderLoginAsync(holder.TraceId).ConfigureAwait(continueOnCapturedContext: false), holder.Id);
	}

	public static async Task<ScBindWrite> BindLiveAsync(ServerBD db, long targetAccountId, string? liveSc, string? liveName)
	{
		try
		{
			if (db == null || targetAccountId <= 0 || !SocialClubBind.IsLiveIdValid(liveSc))
			{
				return ScBindWrite.Invalid;
			}
			string live = liveSc;
			ScBindWrite result;
			await using (DataConnectionTransaction tx = await db.BeginTransactionAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					global::Database.Accounts accounts = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == targetAccountId)).ConfigureAwait(continueOnCapturedContext: false);
					string name;
					global::Database.Accounts holder;
					if (accounts == null)
					{
						await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
						result = ScBindWrite.MissingAccount;
					}
					else
					{
						name = SocialClubField.ForScNameOrNull(liveName);
						if (string.Equals(accounts.Socialclub, live, StringComparison.Ordinal))
						{
							if (name != null && !string.Equals(accounts.SocialclubName, name, StringComparison.Ordinal))
							{
								await db.Accounts.Where((global::Database.Accounts a) => a.Id == targetAccountId).Set((global::Database.Accounts a) => a.SocialclubName, name).UpdateAsync()
									.ConfigureAwait(continueOnCapturedContext: false);
							}
							await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
							result = ScBindWrite.Bound;
						}
						else
						{
							holder = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Socialclub == live && a.Id != targetAccountId)).ConfigureAwait(continueOnCapturedContext: false);
							if (holder == null)
							{
								goto IL_0aef;
							}
							if (!IsReclaimable(holder))
							{
								await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
								result = ScBindWrite.Taken;
							}
							else
							{
								if (await db.Accounts.Where((global::Database.Accounts a) => a.Id == holder.Id && a.Socialclub == live && a.Character1 == -1 && a.Character2 == -1 && a.Character3 == -2 && a.TraceCoins == 0 && a.RubleCoins == 0).Set((Expression<Func<global::Database.Accounts, string>>)((global::Database.Accounts a) => a.Socialclub), (string)null).Set((Expression<Func<global::Database.Accounts, string>>)((global::Database.Accounts a) => a.SocialclubName), (string)null)
									.UpdateAsync()
									.ConfigureAwait(continueOnCapturedContext: false) > 0)
								{
									goto IL_0aef;
								}
								await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
								result = ScBindWrite.Taken;
							}
						}
					}
					goto end_IL_01a2;
					IL_0aef:
					if (await db.Accounts.Where((global::Database.Accounts a) => a.Id == targetAccountId).Set((global::Database.Accounts a) => a.Socialclub, live).Set((global::Database.Accounts a) => a.SocialclubName, name)
						.UpdateAsync()
						.ConfigureAwait(continueOnCapturedContext: false) <= 0)
					{
						global::Database.Accounts accounts2 = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Accounts.Where((global::Database.Accounts a) => a.Id == targetAccountId)).ConfigureAwait(continueOnCapturedContext: false);
						if (accounts2 == null)
						{
							await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
							result = ScBindWrite.MissingAccount;
						}
						else if (string.Equals(accounts2.Socialclub, live, StringComparison.Ordinal))
						{
							await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
							result = ScBindWrite.Bound;
						}
						else
						{
							await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
							result = ScBindWrite.WriteFailed;
						}
					}
					else
					{
						await tx.CommitAsync().ConfigureAwait(continueOnCapturedContext: false);
						if (holder != null)
						{
							Log.Write($"SC_RECLAIM from={holder.Id} to={targetAccountId} live={live}");
						}
						else
						{
							Log.Write($"SC_BIND main={targetAccountId} -> {live}");
						}
						result = ScBindWrite.Bound;
					}
					end_IL_01a2:;
				}
				catch
				{
					try
					{
						await tx.RollbackAsync().ConfigureAwait(continueOnCapturedContext: false);
					}
					catch
					{
					}
					throw;
				}
			}
			return result;
		}
		catch (Exception arg)
		{
			Log.Write($"BindLiveAsync Exception: {arg}");
			return ScBindWrite.WriteFailed;
		}
	}

	public static async Task<bool> TryUnbindAsync(ServerBD db, long mainAccountId)
	{
		try
		{
			if (db == null || mainAccountId <= 0)
			{
				return false;
			}
			int num = await db.Accounts.Where((global::Database.Accounts a) => a.Id == mainAccountId).Set((Expression<Func<global::Database.Accounts, string>>)((global::Database.Accounts a) => a.Socialclub), (string)null).Set((Expression<Func<global::Database.Accounts, string>>)((global::Database.Accounts a) => a.SocialclubName), (string)null)
				.UpdateAsync()
				.ConfigureAwait(continueOnCapturedContext: false);
			if (num > 0)
			{
				Log.Write($"SC_UNBIND main={mainAccountId}");
			}
			return num > 0;
		}
		catch (Exception arg)
		{
			Log.Write($"TryUnbindAsync Exception: {arg}");
			return false;
		}
	}
}
