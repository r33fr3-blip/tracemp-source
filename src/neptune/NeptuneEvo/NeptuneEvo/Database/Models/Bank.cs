using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Bank
{
	private static readonly nLog Log = new nLog("Database.GameLog");

	private static readonly ReliableWriteBuffer<int> DellList = new ReliableWriteBuffer<int>();

	public static void Start()
	{
		WorkerLifecycle.Start("Bank", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				List<int> list = NeptuneEvo.MoneySystem.Bank.DirtyAccounts.Keys.ToList();
				if (list.Count > 0 || DellList.Count > 0)
				{
					await using ServerBD db = ServerDb.OpenMain();
					foreach (int item in list)
					{
						await NeptuneEvo.MoneySystem.Bank.Save(db, item);
					}
					await FlushDeletionsAsync(db).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			await Task.Delay(30000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static Task FlushDeletionsAsync(ServerBD db)
	{
		return DellList.FlushAsync(async (int bankId) =>
		{
			await db.Money.Where((Moneys m) => m.Id == bankId).DeleteAsync().ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	public static void OnDell(int id)
	{
		DellList.Add(id);
	}
}
