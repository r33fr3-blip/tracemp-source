using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Models;

public class OrganizationData : TableData
{
	private static readonly nLog Log = new nLog("OrganizationData");

	public byte Salary;

	public Color Color;

	public Dictionary<string, OrganizationVehicleData> Vehicles = new Dictionary<string, OrganizationVehicleData>();

	public string Slogan = "";

	public DateTime Date;

	public Dictionary<int, byte> AttackingCount = new Dictionary<int, byte>();

	public Dictionary<int, byte> ProtectingCount = new Dictionary<int, byte>();

	public int OwnerUUID { get; set; } = -1;

	public byte OfficeUpgrade { get; set; }

	public bool Stock { get; set; }

	public int WarehouseSlot { get; set; }

	public DateTime WarehouseTaxPaidUntil { get; set; }

	public int WarehouseAuctionId { get; set; }

	public bool CrimeOptions { get; set; }

	public Dictionary<string, bool> Schemes { get; set; } = new Dictionary<string, bool>
	{
		{ "Pistol", false },
		{ "PistolMk2", false },
		{ "Pistol50", false },
		{ "HeavyPistol", false },
		{ "PumpShotgun", false },
		{ "DoubleBarrelShotgun", false },
		{ "SawnOffShotgun", false },
		{ "MiniSMG", false },
		{ "SMGMk2", false },
		{ "MachinePistol", false },
		{ "MicroSMG", false },
		{ "CombatPDW", false },
		{ "CompactRifle", false },
		{ "AssaultRifle", false },
		{ "Armor", false }
	};

	public bool Status { get; set; }

	public bool[] Used { get; set; } = new bool[15];

	public ExtColShape? OfficeExitColShape { get; set; }

	public int HouseId { get; set; } = -1;

	public int WarehouseMinRank { get; set; }

	public int GarageMinRank { get; set; }

	public string LogoUrl { get; set; } = "";

	public string Tag { get; set; } = "";

	public string IpadTheme { get; set; } = "black";

	public OrgColorSchemaData ColorSchema { get; set; } = OrgColorSchemaData.Default();

	public bool HasCustomColorSchema { get; set; }

	public int OfficeSlotId { get; set; } = -1;

	public DateTime? RoyaltyPaidUntil { get; set; }

	public int OrgLevel { get; set; } = 1;

	public int OrgExp { get; set; }

	public int Reputation { get; set; }

	public int MemberSlotsLevel { get; set; }

	public int MaxMembers { get; set; } = 20;

	public string IpadContracts { get; set; } = "";

	public bool IsFrozen()
	{
		return NeptuneEvo.Organizations.Freeze.Repository.IsFrozen(Id);
	}

	public void SaveStockFlags()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == Id).Set((global::Database.Organizations o) => o.IsOpen, Convert.ToSByte(IsOpenStock)).Set((global::Database.Organizations o) => o.IsCraftEnabled, Convert.ToSByte(IsCraftEnabled))
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveStockFlags", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 100) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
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
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == Id).Set((global::Database.Organizations o) => o.CraftAccess, CraftAccessPersistence.SerializeMatrix(CraftAccessMatrix)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveCraftAccessMatrix", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 123) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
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
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == Id).Set((global::Database.Organizations o) => o.GunStockAccess, CraftAccessPersistence.SerializeMatrix(GunStockAccessMatrix)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveGunStockAccessMatrix", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 145) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public async Task Save(ServerBD db)
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		SemaphoreSlim gate = TreasuryBalance.OrganizationGate(Id);
		await gate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			global::Database.Organizations snapshot = await Trigger.RunOnMainThreadAsync(() => new global::Database.Organizations
			{
				Organization = Id,
				Drugs = Drugs,
				Mats = Materials,
				MedKits = MedKits,
				Money = Money,
				IsOpen = Convert.ToSByte(IsOpenStock),
				IsCraftEnabled = Convert.ToSByte(IsCraftEnabled),
				CraftAccess = CraftAccessPersistence.SerializeMatrix(CraftAccessMatrix),
				AttackingCount = JsonConvert.SerializeObject(AttackingCount),
				ProtectingCount = JsonConvert.SerializeObject(ProtectingCount),
				HouseId = HouseId,
				WarehouseMinRank = WarehouseMinRank,
				GarageMinRank = GarageMinRank,
				RoyaltyPaidUntil = RoyaltyPaidUntil,
				OrgLevel = OrgLevel,
				OrgExp = OrgExp,
				Reputation = Reputation,
				MemberSlotsLevel = MemberSlotsLevel,
				MaxMembers = MaxMembers
			}, cancellationToken, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 172).ConfigureAwait(continueOnCapturedContext: false);
			await db.Organizations.Where((global::Database.Organizations o) => o.Organization == snapshot.Organization).Set((global::Database.Organizations o) => o.Drugs, snapshot.Drugs).Set((global::Database.Organizations o) => o.Mats, snapshot.Mats)
				.Set((global::Database.Organizations o) => o.MedKits, snapshot.MedKits)
				.Set((global::Database.Organizations o) => o.Money, snapshot.Money)
				.Set((global::Database.Organizations o) => o.IsOpen, snapshot.IsOpen)
				.Set((global::Database.Organizations o) => o.IsCraftEnabled, snapshot.IsCraftEnabled)
				.Set((global::Database.Organizations o) => o.CraftAccess, snapshot.CraftAccess)
				.Set((global::Database.Organizations o) => o.AttackingCount, snapshot.AttackingCount)
				.Set((global::Database.Organizations o) => o.ProtectingCount, snapshot.ProtectingCount)
				.Set((global::Database.Organizations o) => o.HouseId, snapshot.HouseId)
				.Set((global::Database.Organizations o) => o.WarehouseMinRank, snapshot.WarehouseMinRank)
				.Set((global::Database.Organizations o) => o.GarageMinRank, snapshot.GarageMinRank)
				.Set((global::Database.Organizations o) => o.RoyaltyPaidUntil, snapshot.RoyaltyPaidUntil)
				.Set((global::Database.Organizations o) => o.OrgLevel, snapshot.OrgLevel)
				.Set((global::Database.Organizations o) => o.OrgExp, snapshot.OrgExp)
				.Set((global::Database.Organizations o) => o.Reputation, snapshot.Reputation)
				.Set((global::Database.Organizations o) => o.MemberSlotsLevel, snapshot.MemberSlotsLevel)
				.Set((global::Database.Organizations o) => o.MaxMembers, snapshot.MaxMembers)
				.UpdateAsync(cancellationToken)
				.ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			gate.Release();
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
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.Ranks, JsonConvert.SerializeObject(Ranks)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveRank", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 224) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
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
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.BoardsList, JsonConvert.SerializeObject(BoardsList)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveBoardsList", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 247) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveLeader()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.OwnerUUID, OwnerUUID).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveLeader", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 269) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public uint GetDimension()
	{
		return (uint)(Manager.DefaultDimension + Id);
	}

	public void SaveDepartment()
	{
		try
		{
			DepartmentPersistence.SaveOrganizationDepartments(Id, Departments);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public void SaveSettings()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.Discord, Discord).Set((global::Database.Organizations v) => v.Salary, Convert.ToSByte(Salary))
					.Set((global::Database.Organizations v) => v.Color, JsonConvert.SerializeObject(Color))
					.Set((global::Database.Organizations v) => v.Slogan, Slogan)
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveSettings", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 307) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveAttackSlots()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == Id).Set((global::Database.Organizations o) => o.AttackingCount, JsonConvert.SerializeObject(AttackingCount)).Set((global::Database.Organizations o) => o.ProtectingCount, JsonConvert.SerializeObject(ProtectingCount))
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAttackSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 333) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveCrimeOptions()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations o) => o.Organization == Id).Set((global::Database.Organizations o) => o.CrimeOptions, Convert.ToSByte(CrimeOptions)).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveCrimeOptions", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 356) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveLogo()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.LogoUrl, LogoUrl).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveLogo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 379) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveProgress()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.RoyaltyPaidUntil, RoyaltyPaidUntil).Set((global::Database.Organizations v) => v.OrgLevel, OrgLevel)
					.Set((global::Database.Organizations v) => v.OrgExp, OrgExp)
					.Set((global::Database.Organizations v) => v.Reputation, Reputation)
					.Set((global::Database.Organizations v) => v.MemberSlotsLevel, MemberSlotsLevel)
					.Set((global::Database.Organizations v) => v.MaxMembers, MaxMembers)
					.Set((global::Database.Organizations v) => v.Money, Money)
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveProgress", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 402) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveName()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.Name, Name).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveName", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 430) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveTag()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.Tag, Tag).UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveTag", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 453) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public void SaveAppearance()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.Organizations.Where((global::Database.Organizations v) => v.Organization == Id).Set((global::Database.Organizations v) => v.IpadTheme, IpadTheme).Set((global::Database.Organizations v) => v.ColorSchema, JsonConvert.SerializeObject(ColorSchema))
					.Set((global::Database.Organizations v) => v.Color, JsonConvert.SerializeObject(Color))
					.UpdateAsync();
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SaveAppearance", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Models\\OrganizationData.cs", 476) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("OrganizationData admit rejected");
		}
	}

	public bool IsLeader(int uuid)
	{
		return uuid == OwnerUUID;
	}

	public int MoneyMultiplier()
	{
		if (!Status)
		{
			return 0;
		}
		if (Money < 50000)
		{
			return 0;
		}
		if (Money < 100000)
		{
			return 1;
		}
		if (Money < 150000)
		{
			return 2;
		}
		if (Money < 200000)
		{
			return 3;
		}
		if (Money < 250000)
		{
			return 4;
		}
		if (Money < 300000)
		{
			return 5;
		}
		if (Money < 350000)
		{
			return 6;
		}
		if (Money < 400000)
		{
			return 7;
		}
		if (Money < 450000)
		{
			return 8;
		}
		if (Money < 500000)
		{
			return 9;
		}
		if (Money < 550000)
		{
			return 10;
		}
		if (Money < 600000)
		{
			return 11;
		}
		if (Money < 650000)
		{
			return 12;
		}
		if (Money < 700000)
		{
			return 13;
		}
		if (Money < 750000)
		{
			return 14;
		}
		if (Money < 800000)
		{
			return 15;
		}
		if (Money < 850000)
		{
			return 16;
		}
		if (Money < 900000)
		{
			return 17;
		}
		if (Money < 950000)
		{
			return 18;
		}
		if (Money < 1000000)
		{
			return 19;
		}
		if (Money < 2000000)
		{
			return 20;
		}
		if (Money < 3000000)
		{
			return 21;
		}
		if (Money < 4000000)
		{
			return 22;
		}
		if (Money < 5000000)
		{
			return 23;
		}
		return 24;
	}

	public int DrugsMultiplier()
	{
		if (!Status)
		{
			return 0;
		}
		if (Drugs < 100)
		{
			return 0;
		}
		if (Drugs < 250)
		{
			return 1;
		}
		if (Drugs < 500)
		{
			return 2;
		}
		if (Drugs < 1000)
		{
			return 3;
		}
		if (Drugs < 2500)
		{
			return 4;
		}
		if (Drugs < 5000)
		{
			return 5;
		}
		return 6;
	}

	public int MaterialsMultiplier()
	{
		if (!Status)
		{
			return 0;
		}
		if (Materials < 5000)
		{
			return 0;
		}
		if (Materials < 25000)
		{
			return 1;
		}
		if (Materials < 45000)
		{
			return 2;
		}
		return 3;
	}

	public int MedKitsMultiplier()
	{
		if (!Status)
		{
			return 0;
		}
		if (MedKits < 100)
		{
			return 0;
		}
		if (MedKits < 250)
		{
			return 1;
		}
		if (MedKits < 500)
		{
			return 2;
		}
		if (MedKits < 1000)
		{
			return 3;
		}
		if (MedKits < 2500)
		{
			return 4;
		}
		if (MedKits < 5000)
		{
			return 5;
		}
		return 6;
	}
}
