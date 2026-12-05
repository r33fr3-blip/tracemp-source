using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Fishing.Classes;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing;

public static class FishingPlayer
{
	private static readonly nLog Log = new nLog("FishingPlayer");

	private static readonly ConcurrentDictionary<int, FishingPlayerData> _players = new ConcurrentDictionary<int, FishingPlayerData>();

	private static readonly AsyncSingleFlight<int, FishingPlayerData?> Flights = new AsyncSingleFlight<int, FishingPlayerData>();

	private static readonly SemaphoreSlim LoadGate = new SemaphoreSlim(4, 4);

	private static readonly FishingProgressStore Store = new FishingProgressStore(MySQL.GetMainConnectionString);

	public static void Inititalize()
	{
	}

	public static FishingPlayerData? GetFishingPlayer(this ExtPlayer player)
	{
		if (player.CharacterData != null)
		{
			return GetFishingPlayerByUUID(player.CharacterData.UUID);
		}
		return null;
	}

	public static FishingPlayerData? GetFishingPlayerByUUID(int uuid)
	{
		if (uuid <= 0)
		{
			return null;
		}
		if (_players.TryGetValue(uuid, out FishingPlayerData value))
		{
			return value;
		}
		Task<FishingPlayerData> fishingPlayerByUUIDAsync = GetFishingPlayerByUUIDAsync(uuid);
		if (Trigger.IsOnMainThread)
		{
			return null;
		}
		return fishingPlayerByUUIDAsync.ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
	}

	public static Task<FishingPlayerData?> GetFishingPlayerByUUIDAsync(int uuid, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uuid <= 0)
		{
			return Task.FromResult<FishingPlayerData>(null);
		}
		if (_players.TryGetValue(uuid, out FishingPlayerData value))
		{
			return Task.FromResult(value);
		}
		return Flights.RunAsync(uuid, () => Task.Run(async () =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(cancellationToken);
			using CancellationTokenSource lifetime = CancellationTokenSource.CreateLinkedTokenSource(budget.Token, Admin.LifetimeToken);
			using (SqlExecutionScope.Enter(lifetime.Token))
			{
				bool entered = false;
				try
				{
					await LoadGate.WaitAsync(lifetime.Token).ConfigureAwait(continueOnCapturedContext: false);
					entered = true;
					if (_players.TryGetValue(uuid, out FishingPlayerData value2))
					{
						return value2;
					}
					FishingPlayerData value3 = await Store.LoadAsync(uuid, lifetime.Token).ConfigureAwait(continueOnCapturedContext: false);
					lifetime.Token.ThrowIfCancellationRequested();
					return _players.GetOrAdd(uuid, value3);
				}
				catch (Exception ex)
				{
					Log.Write($"Fishing progress load failed uuid={uuid} type={ex.GetType().Name}", nLog.Type.Warn);
					return (FishingPlayerData)null;
				}
				finally
				{
					if (entered)
					{
						LoadGate.Release();
					}
				}
			}
		}));
	}
}
