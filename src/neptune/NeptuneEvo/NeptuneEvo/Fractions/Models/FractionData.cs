using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Chars;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Models;

public class FractionData : TableData
{
	private static readonly nLog Log = new nLog("FractionData");

	public Dictionary<string, FractionVehicleData> Vehicles = new Dictionary<string, FractionVehicleData>();

	public List<int> GangPerks = new List<int>();

	private int _stockLabelLoading;

	public int CoalOre { get; set; }

	public int IronOre { get; set; }

	public int SulfurOre { get; set; }

	public int PreciousOre { get; set; }

	public int TechnicalMaterials { get; set; }

	public bool IsOpenGunStock { get; set; }

	public int MaxMats { get; set; }

	public int FuelLimit { get; set; }

	public int FuelLeft { get; set; }

	public bool HaveSpecialStock { get; set; }

	public Dictionary<int, List<RankToAccess>> RanksDefaultAccess { get; set; } = new Dictionary<int, List<RankToAccess>>();

	public Dictionary<int, RankData> DefaultRanks { get; set; } = new Dictionary<int, RankData>();

	public void UpdateLabel()
	{
		if (StockLabel == null)
		{
			return;
		}
		string stockBag = $"Fraction_{Id}";
		if (MaterialSupplyRules.IsMajesticFraction(Id) && !NeptuneEvo.Chars.Repository.IsLocationReady(stockBag))
		{
			if (Interlocked.CompareExchange(ref _stockLabelLoading, 1, 0) == 0 && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					bool loaded = await LocationHydrationFlight.EnsureAsync(stockBag, () => NeptuneEvo.Chars.Repository.TryEnsureLoaded(stockBag)).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						Interlocked.Exchange(ref _stockLabelLoading, 0);
						if (loaded)
						{
							UpdateLabel();
						}
						else
						{
							Log.Write($"Stock label hydration failed fraction={Id}");
						}
					}, ct, "UpdateLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 50).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					Interlocked.Exchange(ref _stockLabelLoading, 0);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UpdateLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 45) != TaskQueueAdmitResult.Accepted)
			{
				Interlocked.Exchange(ref _stockLabelLoading, 0);
			}
			return;
		}
		string text = "~w~Разгрузка / погрузка материалов\n";
		if (MaterialSupplyRules.IsMajesticFraction(Id))
		{
			int maxStock = Stocks.GetMaxStock(Id);
			text = text + string.Format("~w~Оружейные материалы: ~r~{0}/{1}\n", Materials + MaterialSupplyRules.StoredUnits(Id, "weapon"), maxStock) + string.Format("~w~Медицинские материалы: ~r~{0}/{1}\n", MedKits + MaterialSupplyRules.StoredUnits(Id, "medical"), maxStock) + string.Format("~w~Технические материалы: ~r~{0}/{1}", TechnicalMaterials + MaterialSupplyRules.StoredUnits(Id, "technical"), maxStock);
		}
		else if (Drugs == 0 && Materials == 0 && MedKits == 0 && TechnicalMaterials == 0)
		{
			text += "Склад пуст";
		}
		else
		{
			if (Drugs > 0)
			{
				text += $"~w~Наркотики: ~r~{Drugs}/10000\n";
			}
			if (Materials > 0)
			{
				text += $"~w~Оружейные материалы: ~r~{Materials}/{MaxMats}\n";
			}
			if (TechnicalMaterials > 0)
			{
				text += $"~w~Технические материалы: ~r~{TechnicalMaterials}/{MaxMats}\n";
			}
			if (MedKits > 0)
			{
				text += (MaterialSupplyRules.IsMajesticFraction(Id) ? $"~w~Медицинские материалы: ~r~{MedKits}/{MaxMats}" : $"~w~Аптечки: ~r~{MedKits}");
			}
		}
		if (HaveSpecialStock)
		{
			text += $"\n\nНеобработанная руда:\n~w~Ископаемого угля ~r~{CoalOre} ~w~ед.\nЖелезной руды ~r~{IronOre} ~w~ед.\nСерной руды ~r~{SulfurOre} ~w~ед.\nДрагоценных камней ~r~{PreciousOre} ~w~ед.";
		}
		ExtTextLabel label = StockLabel;
		if (Trigger.IsOnMainThread)
		{
			ApplyStockLabelText(label, text);
			return;
		}
		Trigger.SetMainTask(() =>
		{
			ApplyStockLabelText(label, text);
		}, "UpdateLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 92);
	}

	private static void ApplyStockLabelText(ExtTextLabel? label, string text)
	{
		try
		{
			if (label != null)
			{
				label.Text = text;
			}
		}
		catch (Exception arg)
		{
			Manager.Log.Write($"UpdateLabel Exception: {arg}");
		}
	}

	public bool IsLeader(int rank)
	{
		return rank == LeaderRank();
	}

	public void SaveStockFlags()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Fractions.Where((global::Database.Fractions f) => f.Id == Id).Set((global::Database.Fractions f) => f.Isopen, Convert.ToSByte(IsOpenStock)).Set((global::Database.Fractions f) => f.IsCraftEnabled, Convert.ToSByte(IsCraftEnabled))
					.Set((global::Database.Fractions f) => f.Isopengunstock, Convert.ToSByte(IsOpenGunStock))
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveStockFlags", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 111) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveCraftAccessMatrix()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Fractions.Where((global::Database.Fractions f) => f.Id == Id).Set((global::Database.Fractions f) => f.CraftAccess, CraftAccessPersistence.SerializeMatrix(CraftAccessMatrix)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveCraftAccessMatrix", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 135) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveGunStockAccessMatrix()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Fractions.Where((global::Database.Fractions f) => f.Id == Id).Set((global::Database.Fractions f) => f.GunStockAccess, CraftAccessPersistence.SerializeMatrix(GunStockAccessMatrix)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveGunStockAccessMatrix", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 157) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveRank()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				foreach (KeyValuePair<int, RankData> rankData in Ranks)
				{
					await db.Fractionranks.Where((Fractionranks v) => v.Fraction == Id && v.Rank == rankData.Key).Set((Fractionranks v) => v.Name, rankData.Value.Name).Set((Fractionranks v) => v.Payday, rankData.Value.Salary)
						.Set((Fractionranks v) => v.Access, JsonConvert.SerializeObject(rankData.Value.Access))
						.UpdateAsync();
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 179) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveRank(int id)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				if (Ranks.ContainsKey(id))
				{
					await using ServerBD db = ServerDb.OpenMain();
					RankData rankData = Ranks[id];
					await db.Fractionranks.Where((Fractionranks v) => v.Fraction == Id && v.Rank == id).Set((Fractionranks v) => v.Name, rankData.Name).Set((Fractionranks v) => v.Payday, rankData.Salary)
						.Set((Fractionranks v) => v.Access, JsonConvert.SerializeObject(rankData.Access))
						.UpdateAsync();
				}
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 206) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveBoardsList()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Fractions.Where((global::Database.Fractions v) => v.Id == Id).Set((global::Database.Fractions v) => v.BoardsList, JsonConvert.SerializeObject(BoardsList)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveBoardsList", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 237) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}

	public void SaveDepartment()
	{
		try
		{
			DepartmentPersistence.SaveFractionDepartments(Id, Departments);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public void SaveTasksData()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Fractions.Where((global::Database.Fractions v) => v.Id == Id).Set((global::Database.Fractions v) => v.TasksData, JsonConvert.SerializeObject(TasksData)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveTasksData", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Models\\FractionData.cs", 270) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FractionData admit rejected");
		}
	}
}
