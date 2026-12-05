using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Database.Models;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Identity;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class SyncThread : Script
{
	private static readonly nLog Log = new nLog("Core.SyncThread");

	public static async Task PromoSync()
	{
		_ = 4;
		try
		{
			ConcurrentDictionary<string, Main.PromoCodesData> promoCodes = new ConcurrentDictionary<string, Main.PromoCodesData>();
			List<int> media = new List<int>();
			List<string> mediaLogins = new List<string>();
			await using ServerBD db = ServerDb.OpenMain();
			foreach (PromocodesNews item in await LinqToDBAsyncCompatibility.ToListAsync(db.PromocodesNew))
			{
				string key = item.Promo.ToLower();
				if (promoCodes.ContainsKey(key))
				{
					continue;
				}
				double donateTC = item.DonTcR ?? item.DonR.GetValueOrDefault();
				double valueOrDefault = item.DonRublesR.GetValueOrDefault();
				ulong num = Convert.ToUInt64(item.Used.GetValueOrDefault());
				ulong num2 = Convert.ToUInt64(item.Rewardreceived.GetValueOrDefault());
				if (Main.PromoCodes.TryGetValue(key, out Main.PromoCodesData value) && value != null)
				{
					if (value.UsedTimes > num)
					{
						num = value.UsedTimes;
					}
					if (value.RewardReceived > num2)
					{
						num2 = value.RewardReceived;
					}
				}
				promoCodes.TryAdd(key, new Main.PromoCodesData(Convert.ToUInt32(item.Createdby), num, num2, Convert.ToUInt64(item.Rewardlimit.GetValueOrDefault()), Convert.ToString(item.MsgR), Convert.ToUInt32(item.MoneyR), Convert.ToByte(item.VipR), Convert.ToUInt16(item.VipdaysR), Convert.ToDouble(item.DonR.GetValueOrDefault()), item.DonorAccountId.GetValueOrDefault(), Convert.ToUInt64(item.Donreceived.GetValueOrDefault()), donateTC, valueOrDefault));
				if (item.Createdby != 0 && !media.Contains(Convert.ToInt32(item.Createdby)))
				{
					media.Add(Convert.ToInt32(item.Createdby));
					string loginFromUUID = Main.GetLoginFromUUID(Convert.ToInt32(item.Createdby));
					if (loginFromUUID != null)
					{
						mediaLogins.Add(loginFromUUID);
					}
				}
			}
			if (mediaLogins.Count > 0)
			{
				IReadOnlyList<IdentityAccountSnapshot> readOnlyList = await IdentityClient.LookupAccountsBatchAsync(null, mediaLogins);
				Dictionary<string, long> loginToId = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
				foreach (IdentityAccountSnapshot item2 in readOnlyList)
				{
					if (!string.IsNullOrEmpty(item2.Login) && item2.AccountId > 0)
					{
						loginToId[item2.Login] = item2.AccountId;
					}
				}
				foreach (string item3 in mediaLogins)
				{
					long accountId = 0L;
					if (!loginToId.TryGetValue(item3, out accountId) || accountId <= 0)
					{
						accountId = await IdentityClient.ResolveAccountIdAsync(item3);
					}
					if (accountId > 0)
					{
						string text = (await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from a in db.Accounts
							where a.TraceId == accountId
							select a.Socialclub)) ?? "";
						if (!string.IsNullOrEmpty(text) && !Main.MediaSocials.Contains(text))
						{
							Main.MediaSocials.Add(text);
						}
					}
				}
			}
			Main.PromoCodes = promoCodes;
			Log.Write($"PromoCodes loaded {Enumerable.Count(promoCodes)}.", nLog.Type.Success);
			Main.Media = media;
		}
		catch (Exception ex)
		{
			Log.Write("PromoSync Exception: " + ex.ToString());
		}
	}

	public static async Task BonusSync()
	{
		_ = 1;
		try
		{
			ConcurrentDictionary<string, Main.BonusCodesData> bonusCodes = new ConcurrentDictionary<string, Main.BonusCodesData>();
			await using ServerBD db = ServerDb.OpenMain();
			foreach (Bonuscodes item in await LinqToDBAsyncCompatibility.ToListAsync(db.Bonuscodes))
			{
				if (!bonusCodes.ContainsKey(item.Code.ToLower()))
				{
					bonusCodes.TryAdd(item.Code.ToLower(), new Main.BonusCodesData(Convert.ToUInt64(item.Used), Convert.ToUInt64(item.Limit), Convert.ToString(item.MsgR), Convert.ToByte(item.ExpR), Convert.ToUInt32(item.MoneyR), Convert.ToByte(item.VipR), Convert.ToUInt16(item.VipdaysR)));
				}
			}
			Main.BonusCodes = bonusCodes;
			Log.Write($"BonusCodes loaded {Enumerable.Count(bonusCodes)}.", nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("BonusSync Exception: " + ex.ToString());
		}
	}

	public static void FClearBackground(ExtPlayer player, int fracId)
	{
		try
		{
			if (!Manager.AreFracMembersLoaded(fracId))
			{
				int playerId = player.Value;
				int generation = player.GetSessionData()?.SessionGeneration ?? 0;
				TaskQueueAdmitResult taskQueueAdmitResult = Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 15000);
					if (await Manager.EnsureFracMembersAsync(fracId).ConfigureAwait(continueOnCapturedContext: false))
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && CommandsAccess.CanUseCmd(player2, "fclear"))
							{
								FClearBackground(player2, fracId);
							}
						}, budget.Token, "FClearBackground", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\SyncThread.cs", 172).ConfigureAwait(continueOnCapturedContext: false);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "FClearBackground", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\SyncThread.cs", 168);
				Notify.Send(player, (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted) ? NotifyType.Error : NotifyType.Info, NotifyPosition.BottomCenter, (taskQueueAdmitResult == TaskQueueAdmitResult.Accepted) ? "Загружаем участников фракции" : "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			if (!Members.TryRemove(Manager.AllMembers.TryGetValue(fracId, out List<FractionMemberData> value) ? value : new List<FractionMemberData>(), organization: false))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				return;
			}
			Manager.AllMembers[fracId] = new List<FractionMemberData>();
			foreach (ExtPlayer player3 in NeptuneEvo.Character.Repository.GetPlayers())
			{
				FractionMemberData fractionMemberData = player3.GetFractionMemberData();
				if (fractionMemberData != null && fractionMemberData.Id == fracId)
				{
					player3.RemoveFractionMemberData(isBdDell: false);
					player3.ClearAccessories();
					Customization.ApplyCharacter(player3);
					Notify.Send(player3, NotifyType.Warning, NotifyPosition.BottomCenter, "Администратор " + player.Name + " очистил фракцию, в которой Вы находились.", 3000);
				}
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно очистили " + (Manager.GetName(fracId) ?? $"Frac#{fracId}"), 3000);
				Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) очистил фракцию {Manager.GetName(fracId) ?? $"Frac#{fracId}"}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("FClearBackground Exception: " + ex.ToString());
		}
	}
}
