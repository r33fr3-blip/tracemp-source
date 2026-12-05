using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using NeptuneEvo.Houses;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Houses
{
	private static readonly nLog Log = new nLog("Database.Houses");

	public static void Start()
	{
		WorkerLifecycle.Start("Houses", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			try
			{
				using (SqlExecutionScope.Enter(cancellationToken))
				{
					await FlushAsync();
				}
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex2)
			{
				Log.Write("LogsWorker Exception: " + ex2.ToString());
			}
			await Task.Delay(30000, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static async Task FlushAsync(ServerBD? db = null)
	{
		List<House> list = HouseManager.DirtyHouses.Values.ToList();
		List<Garage> garages = GarageManager.DirtyGarages.Values.ToList();
		List<House> houseFurnitures = HouseManager.Houses.Where((House h) => h.IsFurnitureSave).ToList();
		if (list.Count == 0 && garages.Count == 0 && houseFurnitures.Count == 0)
		{
			return;
		}
		bool ownDb = db == null;
		if (db == null)
		{
			db = ServerDb.OpenMain();
		}
		try
		{
			foreach (House item in list)
			{
				await item.Save(db);
			}
			foreach (Garage item2 in garages)
			{
				await item2.Save(db);
			}
			foreach (House house in houseFurnitures)
			{
				house.IsFurnitureSave = false;
				try
				{
					await FurnitureManager.Save(db, house.ID).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
					house.IsFurnitureSave = true;
					throw;
				}
			}
		}
		finally
		{
			if (ownDb)
			{
				await db.DisposeAsync();
			}
		}
	}
}
