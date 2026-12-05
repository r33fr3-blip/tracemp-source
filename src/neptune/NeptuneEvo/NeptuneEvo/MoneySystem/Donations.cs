using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Email;
using NeptuneEvo.Accounts.Email.Confirmation;
using NeptuneEvo.Accounts.Email.Registration;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.MoneySystem;

internal class Donations : Script
{
	private struct BonusInfo
	{
		public int Percent { get; set; }

		public ulong Amount { get; set; }
	}

	private static readonly nLog Log = new nLog("MoneySystem.Donations");

	private static Timer? scanTimer;

	private static Timer? emailVerificationTimer;

	private static string? SYNCSTR;

	private static string? Connection;

	private static string? MainConnection;

	private static readonly object TickLock = new object();

	private static int _tickRunning;

	private static readonly HashSet<int> _creditedIds = new HashSet<int>();

	private static void LogDonation(int id, string account, long sum, ulong total, string mode, string result, string detail = "")
	{
		try
		{
			string path = "logs/DonationFail.txt";
			string contents = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} id={id} account={account} sum={sum} total={total} mode={mode} result={result} detail={detail}{Environment.NewLine}";
			File.AppendAllText(path, contents, Encoding.UTF8);
		}
		catch
		{
		}
	}

	private static void LoadDonations()
	{
		Connection = MySQL.GetConnectionString(Main.DonateSettings, Main.DonateSettings.DataBase);
		MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
		MainConnection = MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase);
		SYNCSTR = "SELECT id, account, sum FROM rub_donations ORDER BY id";
	}

	public static void Start()
	{
		LoadDonations();
		scanTimer = new Timer(Tick, null, 30000, 30000);
		emailVerificationTimer = new Timer(TickEmailVerification, null, (Main.ServerNumber == 0) ? 3000 : 15000, (Main.ServerNumber == 0) ? 3000 : 15000);
	}

	public static void Stop()
	{
		scanTimer?.Change(-1, 0);
		emailVerificationTimer?.Change(-1, 0);
		emailVerificationTimer?.Dispose();
		emailVerificationTimer = null;
	}

	private static BonusInfo CalculateBonus(ulong amount)
	{
		if (amount >= 50000)
		{
			return new BonusInfo
			{
				Percent = 40,
				Amount = amount * 40 / 100
			};
		}
		if (amount >= 25000)
		{
			return new BonusInfo
			{
				Percent = 30,
				Amount = amount * 30 / 100
			};
		}
		if (amount >= 10000)
		{
			return new BonusInfo
			{
				Percent = 20,
				Amount = amount * 20 / 100
			};
		}
		if (amount >= 5000)
		{
			return new BonusInfo
			{
				Percent = 10,
				Amount = amount * 10 / 100
			};
		}
		if (amount >= 2000)
		{
			return new BonusInfo
			{
				Percent = 5,
				Amount = amount * 5 / 100
			};
		}
		if (amount >= 1000)
		{
			return new BonusInfo
			{
				Percent = 1,
				Amount = amount / 100
			};
		}
		return new BonusInfo
		{
			Percent = 0,
			Amount = 0uL
		};
	}

	private static async Task CheckPromoDonateAsync(int donationId, string login, ulong reds, ExtPlayer? player)
	{
		_ = 3;
		try
		{
			AccountData accountData = (((object)player != null) ? player.GetAccountData() : null);
			string promo = null;
			if (accountData == null)
			{
				long offlineId = 0L;
				try
				{
					offlineId = await AccountIds.ResolveByLoginAsync(login).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
				if (offlineId <= 0)
				{
					return;
				}
				using MySqlCommand mySqlCommand = new MySqlCommand
				{
					CommandText = "SELECT promocodes FROM `accounts` WHERE `id`=@val0"
				};
				mySqlCommand.Parameters.AddWithValue("@val0", offlineId);
				using DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable != null && dataTable.Rows.Count > 0)
				{
					string value = dataTable.Rows[0]["promocodes"].ToString();
					if (!string.IsNullOrEmpty(value))
					{
						List<string> list = JsonConvert.DeserializeObject<List<string>>(value);
						if (list != null && list.Count > 0)
						{
							promo = list[0];
						}
					}
				}
			}
			else if (accountData.PromoCodes != null && accountData.PromoCodes.Count >= 1 && accountData.PromoCodes[0] != null && !accountData.PromoCodes[0].Equals("noref"))
			{
				promo = accountData.PromoCodes[0];
			}
			if (string.IsNullOrWhiteSpace(promo))
			{
				return;
			}
			promo = promo.ToLowerInvariant();
			if (!Main.PromoCodes.TryGetValue(promo, out Main.PromoCodesData pcdata))
			{
				return;
			}
			using MySqlCommand cmdPromocodes_new = new MySqlCommand
			{
				CommandText = "UPDATE `promocodes_new` SET `donated`=`donated`+@val0 WHERE `promo`=@val1"
			};
			cmdPromocodes_new.Parameters.AddWithValue("@val0", reds);
			cmdPromocodes_new.Parameters.AddWithValue("@val1", promo);
			MySQL.Query(cmdPromocodes_new);
			if (pcdata.CreatorUUID == 0 || pcdata.DonateAccountId <= 0 || pcdata.DonateAccountId > int.MaxValue)
			{
				return;
			}
			double num;
			if (pcdata.DonatePercentTC > 0.0)
			{
				num = pcdata.DonatePercentTC;
			}
			else
			{
				num = ((pcdata.DonatePercent > 0.0) ? pcdata.DonatePercent : 0.0);
			}
			double donatePercentRubles = pcdata.DonatePercentRubles;
			ulong item = 0uL;
			ulong item2 = 0uL;
			if (num > 0.0)
			{
				item = Convert.ToUInt64((double)reds * num);
			}
			if (donatePercentRubles > 0.0)
			{
				item2 = Convert.ToUInt64((double)reds * donatePercentRubles);
			}
			int recipientAccountId = (int)pcdata.DonateAccountId;
			ExtPlayer target = NeptuneEvo.Accounts.Repository.GetPlayerByAccountId(recipientAccountId);
			(AccountCurrency Currency, ulong Amount)[] array = new (AccountCurrency, ulong)[2]
			{
				(AccountCurrency.TraceCoins, item),
				(AccountCurrency.RubleCoins, item2)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(AccountCurrency Currency, ulong Amount) reward = array[i];
				if (reward.Amount == 0L)
				{
					continue;
				}
				try
				{
					bool isTraceCoins = reward.Currency == AccountCurrency.TraceCoins;
					string payloadJson = JsonConvert.SerializeObject(new
					{
						donationId = donationId,
						login = login,
						promo = promo,
						originalAmount = reds
					});
					if (!(await AccountCurrencyEngine.TryApplyAsync($"promo:ref:{Main.ServerNumber}:{donationId}:{reward.Currency}", "promo", isTraceCoins ? "referral_tc" : "referral_rubles", recipientAccountId, reward.Currency, checked((int)reward.Amount), payloadJson).ConfigureAwait(continueOnCapturedContext: false)))
					{
						LogDonation(donationId, login, (long)reds, reward.Amount, "referral", "fail_credit", $"promo={promo} recipient={recipientAccountId} currency={reward.Currency}");
						continue;
					}
					if (isTraceCoins)
					{
						pcdata.DonateReceivedByStreamer += reward.Amount;
						using MySqlCommand mySqlCommand2 = new MySqlCommand("UPDATE `promocodes_new` SET `donreceived`=`donreceived`+@val2 WHERE `promo`=@val3");
						mySqlCommand2.Parameters.AddWithValue("@val2", reward.Amount);
						mySqlCommand2.Parameters.AddWithValue("@val3", promo);
						MySQL.Query(mySqlCommand2);
					}
					NeptuneEvo.Core.GameLog.AccountLog(recipientAccountId, "-", "-", "-", LangFunc.GetText(LangType.Ru, isTraceCoins ? DataName.RefTopUp : DataName.RefTopUpRubles, login, reward.Amount));
					if (target != null)
					{
						if (!isTraceCoins)
						{
							await UpdateData.SyncRubleCoinsFromDbAsync(target).ConfigureAwait(continueOnCapturedContext: false);
						}
						else
						{
							await UpdateData.SyncTraceCoinsFromDbAsync(target).ConfigureAwait(continueOnCapturedContext: false);
						}
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(target, 101, LangFunc.GetText(LangType.Ru, isTraceCoins ? DataName.ComeRbFromRef : DataName.ComeRublesFromRef, reward.Amount, login), ServerTime.NowMsk);
						CharacterData characterData = target.GetCharacterData();
						if (characterData != null)
						{
							NeptuneEvo.Core.GameLog.Money("promo(" + promo + ")", $"player({characterData.UUID})", (long)reward.Amount, $"PromoReferral{reward.Currency}({promo},from:{login},original:{reds})");
						}
					}
				}
				catch (Exception ex)
				{
					LogDonation(donationId, login, (long)reds, reward.Amount, "referral", "exception", $"promo={promo} recipient={recipientAccountId} currency={reward.Currency}: {ex.Message}");
					Log.Write($"CheckPromoDonate donation={donationId} recipient={recipientAccountId}: {ex}", nLog.Type.Error);
				}
			}
		}
		catch (Exception ex2)
		{
			LogDonation(donationId, login, (long)reds, 0uL, "referral", "exception", ex2.Message);
			Log.Write($"CheckPromoDonate donation={donationId} Exception: {ex2}", nLog.Type.Error);
		}
	}

	private static void TickEmailVerification(object? state)
	{
		if (!TaskQueue.IsStopping && !Admin.IsServerStoping && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			_ = 8;
			try
			{
				await using WebSiteBD webDb = ServerDb.OpenWebSite();
				List<Verifyconfirmhandlers> list = await LinqToDBAsyncCompatibility.ToListAsync(webDb.Verifyconfirmhandler);
				if (list.Count == 0)
				{
					return;
				}
				sbyte serverId = (sbyte)Main.ServerNumber;
				foreach (Verifyconfirmhandlers item in list)
				{
					string hash = item.Hash;
					string ga = item.Ga ?? string.Empty;
					if (string.IsNullOrEmpty(hash))
					{
						await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash && h.Ga == ga).DeleteAsync();
					}
					else
					{
						try
						{
							Verifyconfirms verifyconfirms = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(webDb.Verifyconfirm, (Verifyconfirms v) => v.Hash == hash);
							if (verifyconfirms == null)
							{
								await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash && h.Ga == ga).DeleteAsync();
							}
							else if (Main.ServerNumber == 0 || verifyconfirms.ServerId == serverId)
							{
								if (verifyconfirms.Type == 1)
								{
									NeptuneEvo.Accounts.Email.Confirmation.Repository.VerificationConfirm(hash, ga);
								}
								else
								{
									ExtPlayer playerHint = NeptuneEvo.Accounts.Email.Repository.ResolvePendingPlayer(hash);
									await NeptuneEvo.Accounts.Email.Registration.Repository.VerificationConfirmAsync(hash, ga, verifyconfirms, playerHint);
								}
								await webDb.Verifyconfirm.Where((Verifyconfirms v) => v.Hash == hash).DeleteAsync();
								await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash && h.Ga == ga).DeleteAsync();
							}
						}
						catch (Exception)
						{
							try
							{
								await webDb.Verifyconfirmhandler.Where((Verifyconfirmhandlers h) => h.Hash == hash && h.Ga == ga).DeleteAsync();
							}
							catch (Exception arg)
							{
								Log.Write($"Failed to delete failed verification entry for hash {hash}: {arg}");
							}
						}
					}
				}
			}
			catch (Exception arg2)
			{
				Log.Write($"TickEmailVerification Exception: {arg2}");
			}
		}, "donations_email_verify", default, 60000, TaskQueueWorkPolicy.SingleFlightJoin, "TickEmailVerification", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Donations.cs", 258) != TaskQueueAdmitResult.Accepted && !TaskQueue.IsStopping && !Admin.IsServerStoping)
		{
			Log.Write("Donations admit rejected");
		}
	}

	public static void Tick(object? state)
	{
		if (!TaskQueue.IsStopping && !Admin.IsServerStoping && Main.DonateSettings.IsCheck && Interlocked.CompareExchange(ref _tickRunning, 1, 0) == 0 && Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			try
			{
				await TickAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				Log.Write($"CRITICAL ERROR in Tick: {arg}", nLog.Type.Error);
			}
			finally
			{
				Interlocked.Exchange(ref _tickRunning, 0);
			}
		}, "donations_tick", default, 60000, TaskQueueWorkPolicy.SingleFlightJoin, "Tick", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\Donations.cs", 335) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref _tickRunning, 0);
			if (!TaskQueue.IsStopping && !Admin.IsServerStoping)
			{
				Log.Write("Donations tick admit rejected");
			}
		}
	}

	private static async Task TickAsync(CancellationToken ct)
	{
		List<(int, string, long)> list;
		lock (TickLock)
		{
			using MySqlConnection mySqlConnection = new MySqlConnection(Connection);
			mySqlConnection.Open();
			using MySqlCommand mySqlCommand = new MySqlCommand(SYNCSTR, mySqlConnection);
			using MySqlDataReader reader = mySqlCommand.ExecuteReader();
			using DataTable dataTable = new DataTable();
			dataTable.Load(reader);
			if (dataTable.Rows.Count == 0)
			{
				return;
			}
			list = new List<(int, string, long)>(dataTable.Rows.Count);
			foreach (DataRow item5 in dataTable.Rows.Cast<DataRow>())
			{
				int item = Convert.ToInt32(item5["id"]);
				string item2 = Convert.ToString(item5["account"])?.ToLower() ?? "";
				long item3 = Convert.ToInt64(item5["sum"]);
				list.Add((item, item2, item3));
			}
		}
		foreach (var (id, name, reds) in list)
		{
			ct.ThrowIfCancellationRequested();
			if (string.IsNullOrEmpty(name))
			{
				lock (TickLock)
				{
					using MySqlConnection mySqlConnection2 = new MySqlConnection(Connection);
					mySqlConnection2.Open();
					using MySqlCommand mySqlCommand2 = new MySqlCommand("DELETE FROM rub_donations WHERE id = @id", mySqlConnection2);
					mySqlCommand2.Parameters.AddWithValue("@id", id);
					mySqlCommand2.ExecuteNonQuery();
				}
				LogDonation(id, name, reds, 0uL, "orphan", "orphan_empty_account");
				continue;
			}
			ulong originalAmount = (ulong)reds;
			ulong totalAmount = originalAmount + CalculateBonus(originalAmount).Amount;
			if (_creditedIds.Contains(id))
			{
				int num;
				lock (TickLock)
				{
					using MySqlConnection mySqlConnection3 = new MySqlConnection(Connection);
					mySqlConnection3.Open();
					using MySqlCommand mySqlCommand3 = new MySqlCommand("DELETE FROM rub_donations WHERE id = @id", mySqlConnection3);
					mySqlCommand3.Parameters.AddWithValue("@id", id);
					num = mySqlCommand3.ExecuteNonQuery();
				}
				if (num == 1)
				{
					_creditedIds.Remove(id);
					LogDonation(id, name, reds, totalAmount, "retry", "ok", "delete_after_prior_credit");
				}
				else
				{
					LogDonation(id, name, reds, totalAmount, "retry", "fail_delete", $"RowsAffected={num}");
					Log.Write($"CRITICAL: Donation id={id} already credited but DELETE failed (RowsAffected={num}) — remove row manually", nLog.Type.Error);
				}
				continue;
			}
			try
			{
				ExtPlayer onlinePlayer = null;
				try
				{
					foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
					{
						if (!(player == null))
						{
							AccountData accountData = player.GetAccountData();
							if (accountData != null && accountData.Login != null && accountData.Login.Equals(name, StringComparison.OrdinalIgnoreCase))
							{
								onlinePlayer = player;
								break;
							}
						}
					}
				}
				catch (Exception arg)
				{
					Log.Write($"Error searching for player '{name}': {arg}");
				}
				string mode;
				bool flag;
				if (onlinePlayer == null)
				{
					mode = "offline";
					TraceCoinsAdjustResult item4 = (await Money.TryAdjustRubleCoinsByLoginAsync(name, (int)totalAmount, $"donation:{id}").ConfigureAwait(continueOnCapturedContext: false)).Item1;
					flag = item4 == TraceCoinsAdjustResult.Ok;
					if (!flag)
					{
						LogDonation(id, name, reds, totalAmount, mode, "fail_credit", item4.ToString());
					}
				}
				else if (DonatePack.IsDonate(onlinePlayer, name, (int)totalAmount))
				{
					mode = "pack";
					flag = true;
				}
				else
				{
					mode = "online";
					flag = await UpdateData.RubleCoinsTryApplyAsync(onlinePlayer, (int)totalAmount, "Пополнение").ConfigureAwait(continueOnCapturedContext: false);
					if (!flag)
					{
						LogDonation(id, name, reds, totalAmount, mode, "fail_credit", "RubleCoins returned false");
					}
				}
				if (!flag)
				{
					Log.Write($"CRITICAL: Donation id={id} account={name} sum={reds} credit failed, row kept in rub_donations", nLog.Type.Error);
					continue;
				}
				_creditedIds.Add(id);
				await CheckPromoDonateAsync(id, name, originalAmount, onlinePlayer).ConfigureAwait(continueOnCapturedContext: false);
				if (mode == "offline")
				{
					try
					{
						long num2 = await AccountIds.ResolveByLoginAsync(name).ConfigureAwait(continueOnCapturedContext: false);
						NeptuneEvo.Core.GameLog.AccountLog((num2 > 0) ? new long?(num2) : ((long?)null), "-", "-", "-", $"Пополнение ({totalAmount} RubleCoins)");
					}
					catch (Exception arg2)
					{
						Log.Write($"Donation id={id} offline AccountLog failed after credit: {arg2}", nLog.Type.Warn);
					}
				}
				else if (mode == "online" && onlinePlayer != null)
				{
					try
					{
						NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(onlinePlayer, 101, LangFunc.GetText(LangType.Ru, DataName.UvGotReds, totalAmount), ServerTime.NowMsk);
					}
					catch (Exception arg3)
					{
						Log.Write($"Donation id={id} notify failed after credit: {arg3}", nLog.Type.Warn);
					}
				}
				int num3;
				lock (TickLock)
				{
					using MySqlConnection mySqlConnection4 = new MySqlConnection(Connection);
					mySqlConnection4.Open();
					using MySqlCommand mySqlCommand4 = new MySqlCommand("DELETE FROM rub_donations WHERE id = @id", mySqlConnection4);
					mySqlCommand4.Parameters.AddWithValue("@id", id);
					num3 = mySqlCommand4.ExecuteNonQuery();
				}
				if (num3 == 1)
				{
					_creditedIds.Remove(id);
					LogDonation(id, name, reds, totalAmount, mode, "ok");
					continue;
				}
				LogDonation(id, name, reds, totalAmount, mode, "fail_delete", $"RowsAffected={num3}");
				Log.Write($"CRITICAL: Donation id={id} account={name} sum={reds} credited but DELETE failed (RowsAffected={num3}) — remove row manually to avoid double credit after restart", nLog.Type.Error);
			}
			catch (Exception ex)
			{
				LogDonation(id, name, reds, totalAmount, "unknown", "exception", ex.Message);
				Log.Write($"CRITICAL: Donation id={id} account={name} sum={reds} exception during credit, row kept in rub_donations: {ex}", nLog.Type.Error);
			}
		}
	}
}
