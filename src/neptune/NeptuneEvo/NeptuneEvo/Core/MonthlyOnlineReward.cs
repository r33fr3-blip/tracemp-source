using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Database;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class MonthlyOnlineReward
{
	private sealed class State
	{
		public int CompletedPeriod;
	}

	private sealed class Reward
	{
		public string Key = "";

		public int AccountId;

		public int Uuid;

		public int Period;

		public State State;

		public WeakReference<ExtPlayer> Player;

		public WeakReference<CharacterData> Character;
	}

	private static readonly ConditionalWeakTable<CharacterData, State> States = new ConditionalWeakTable<CharacterData, State>();

	private static readonly KeyedRetryBuffer<Reward> Pending = new KeyedRetryBuffer<Reward>(8192, 4);

	public static int PendingCount => Pending.Count;

	public static void Request(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		AccountData accountData = player.GetAccountData();
		if (characterData == null || characterData.Time.MonthTime < 18000 || accountData == null || accountData.AccountId <= 0 || accountData.AccountId > int.MaxValue)
		{
			return;
		}
		string key = $"played:monthtc:{characterData.UUID}:{characterData.Time.Year}-{characterData.Time.Month}";
		State orCreateValue = States.GetOrCreateValue(characterData);
		int num = checked(characterData.Time.Year * 12 + characterData.Time.Month);
		if (Volatile.Read(in orCreateValue.CompletedPeriod) >= num)
		{
			return;
		}
		if (!Pending.TryAdd(key, new Reward
		{
			Key = key,
			AccountId = (int)accountData.AccountId,
			Uuid = characterData.UUID,
			Period = num,
			State = orCreateValue,
			Player = new WeakReference<ExtPlayer>(player),
			Character = new WeakReference<CharacterData>(characterData)
		}))
		{
			Main.Log.Write("MonthlyOnlineReward admission rejected", nLog.Type.Warn);
			return;
		}
		WorkerLifecycle.Start("MonthlyOnlineReward", async (CancellationToken ct) =>
		{
			while (!ct.IsCancellationRequested)
			{
				await Pending.DrainAsync(ApplyAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
				await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		});
	}

	private static async Task<bool> ApplyAsync(Reward reward, CancellationToken ct)
	{
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				if (!(await AccountCurrencyEngine.TryApplyAsync(reward.Key, "played", "month_online", reward.AccountId, AccountCurrency.TraceCoins, 10000, null, budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
				{
					return false;
				}
				lock (reward.State)
				{
					Volatile.Write(ref reward.State.CompletedPeriod, Math.Max(reward.State.CompletedPeriod, reward.Period));
				}
				ExtPlayer syncPlayer = null;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (reward.Player.TryGetTarget(out ExtPlayer target) && reward.Character.TryGetTarget(out CharacterData target2) && target.GetCharacterData() == target2 && target.GetAccountData()?.AccountId == reward.AccountId)
					{
						syncPlayer = target;
					}
				}, ct, "ApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\MonthlyOnlineReward.cs", 67).ConfigureAwait(continueOnCapturedContext: false);
				bool flag = syncPlayer != null;
				if (flag)
				{
					flag = !(await UpdateData.SyncTraceCoinsFromDbAsync(syncPlayer).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					throw new InvalidOperationException("Monthly reward balance publication failed");
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (reward.Player.TryGetTarget(out ExtPlayer target) && reward.Character.TryGetTarget(out CharacterData target2) && target.GetCharacterData() == target2 && target.GetAccountData()?.AccountId == reward.AccountId && target2.Time.Year * 12 + target2.Time.Month == reward.Period)
					{
						Notify.Send(target, NotifyType.Success, NotifyPosition.BottomCenter, "Р’С‹ РїРѕР»СѓС‡РёР»Рё 10000 TraceCoins Р·Р° РјРµСЃСЏС‡РЅС‹Р№ РѕРЅР»Р°Р№РЅ!", 5000);
					}
				}, ct, "ApplyAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\MonthlyOnlineReward.cs", 74).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}
		}
		catch (Exception ex)
		{
			Main.Log.Write($"MonthlyOnlineReward remains pending uuid={reward.Uuid}: {ex.GetType().Name}", nLog.Type.Warn);
			return false;
		}
	}
}
