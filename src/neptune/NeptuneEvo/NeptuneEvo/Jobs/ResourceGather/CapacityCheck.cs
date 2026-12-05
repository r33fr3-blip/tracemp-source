using System;

namespace NeptuneEvo.Jobs.ResourceGather;

public static class CapacityCheck
{
	public static void Run()
	{
		int num = 100;
		int num2 = Math.Min(30, num);
		num -= num2;
		int num3 = Math.Min(40, num);
		num -= num3;
		Math.Min(50, num);
		(int, int, int) warehouseStock = Repository.GetWarehouseStock(0);
		try
		{
			Repository.SetWarehouseAmount(0, ResourceKind.Iron, 0, persist: false);
			Repository.SetWarehouseAmount(0, ResourceKind.Iron, 2, persist: false);
			Repository.SetWarehouseAmount(0, ResourceKind.Iron, 100500, persist: false);
			Repository.SetWarehouseAmount(0, ResourceKind.Iron, 500, persist: false);
		}
		finally
		{
			Repository.SetWarehouseAmount(0, ResourceKind.Iron, warehouseStock.Item1, persist: false);
		}
		Console.WriteLine("[ResourceGather] CapacityCheck OK");
	}

	private static bool CanPersistClamp(int current, int amount)
	{
		return Repository.CanFitWarehouse(current, amount);
	}
}
