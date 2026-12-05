using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events.HeliCrash.Models;
using NeptuneEvo.Inventory.Medical;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Events.HeliCrash;

internal static class HeliCrashLoot
{
	public static List<InventoryDomainService.WarehouseGrantLine>[] Build(HeliType type)
	{
		List<InventoryDomainService.WarehouseGrantLine>[] boxes = new List<InventoryDomainService.WarehouseGrantLine>[3]
		{
			new List<InventoryDomainService.WarehouseGrantLine>(),
			new List<InventoryDomainService.WarehouseGrantLine>(),
			new List<InventoryDomainService.WarehouseGrantLine>()
		};
		switch (type)
		{
		case HeliType.Army:
		{
			ItemId[] array2 = new ItemId[5]
			{
				ItemId.Revolver,
				ItemId.MicroSMG,
				ItemId.AssaultRifleMk2,
				ItemId.TacticalRifle,
				ItemId.HeavyShotgun
			};
			ItemId itemId = array2[ThreadSafeRandom.Next(array2.Length)];
			int num = ThreadSafeRandom.Next(1, 3);
			for (int i = 0; i < num; i++)
			{
				Add(0, itemId, 1, $"HELI{Guid.NewGuid():N}_{Math.Max(1, CustomDamage.WeaponsHP.GetValueOrDefault(itemId, 100) * ThreadSafeRandom.Next(50, 81) / 100)}");
			}
			Add(0, WeaponRepository.WeaponsAmmoTypes[itemId], (itemId == ItemId.HeavyShotgun) ? ThreadSafeRandom.Next(12, 25) : ThreadSafeRandom.Next(60, 121));
			num = ThreadSafeRandom.Next(1, 3);
			for (int j = 0; j < num; j++)
			{
				Add(1, ItemId.BodyArmorLightCriminal, 1, BodyArmorSerial.HeliCrash(ThreadSafeRandom.Next(25, 41), 50));
			}
			Add(1, ItemId.ArmorPlate, ThreadSafeRandom.Next(1, 4));
			if (ThreadSafeRandom.Next(100) < 25)
			{
				ItemId[] array3 = new ItemId[4]
				{
					ItemId.cClip,
					ItemId.cGrip,
					ItemId.cSuppressor,
					ItemId.cFlashlight
				};
				Add(1, array3[ThreadSafeRandom.Next(array3.Length)]);
			}
			if (ThreadSafeRandom.Next(100) < 5)
			{
				Add(1, ItemId.WeaponRepairKit);
			}
			break;
		}
		case HeliType.Medical:
			Add(0, ItemId.HealthKit, ThreadSafeRandom.Next(4, 9));
			Add(0, ItemId.Bint, ThreadSafeRandom.Next(5, 11));
			Add(1, ItemId.ExpiredEpinephrine, ThreadSafeRandom.Next(3, 7));
			if (ThreadSafeRandom.Next(100) < 10)
			{
				Add(1, ItemId.ExpiredDefibrillator, 1, MedicalItemService.GetInitialDefibrillatorCharges(ItemId.ExpiredDefibrillator).ToString());
			}
			if (ThreadSafeRandom.Next(100) < 5)
			{
				Add(1, ItemId.self_reanimation);
			}
			break;
		default:
			Add(0, ItemId.Wrench);
			Add(0, ItemId.ScrewdriverSet);
			Add(1, ItemId.ArmyLockpick, ThreadSafeRandom.Next(1, 3));
			if (ThreadSafeRandom.Next(100) < 20)
			{
				ItemId[] array = new ItemId[3]
				{
					ItemId.WireCutters,
					ItemId.EcuProgrammer,
					ItemId.AngleGrinder
				};
				Add(1, array[ThreadSafeRandom.Next(array.Length)]);
			}
			break;
		}
		return boxes;
		void Add(int box, ItemId item, int count = 1, string data = "")
		{
			boxes[box].Add(new InventoryDomainService.WarehouseGrantLine
			{
				ItemId = item,
				Count = count,
				Data = data
			});
		}
	}
}
