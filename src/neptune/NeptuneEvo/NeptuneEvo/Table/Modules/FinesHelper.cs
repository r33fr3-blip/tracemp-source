using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Database;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Table.Modules;

public static class FinesHelper
{
	private static readonly ConcurrentDictionary<int, List<object>> Cache = new ConcurrentDictionary<int, List<object>>();

	public static List<object> GetCachedRows(ExtPlayer player)
	{
		if (!Cache.TryGetValue(player.Value, out List<object> value))
		{
			return new List<object>();
		}
		return value;
	}

	public static void LoadAsync(ExtPlayer player, int fractionId, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				string normalizedQuery = (query ?? "").Trim();
				await using ServerBD db = ServerDb.OpenMain();
				List<object> list = await FinesRowsBuilder.BuildRecentRowsAsync(db, fractionId, normalizedQuery);
				Cache[player.Value] = list;
				ClientEvents.client_frac_main_finesInit(player, JsonConvert.SerializeObject(new
				{
					query = normalizedQuery,
					rows = list
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Table\\Modules\\ModuleHelpers.cs", 180) != TaskQueueAdmitResult.Accepted)
		{
			Main.Log.Write("ModuleHelpers admit rejected");
		}
	}
}
