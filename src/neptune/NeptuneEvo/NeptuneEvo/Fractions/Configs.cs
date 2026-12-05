using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Fractions.Table.Modules.Blacklist;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Table.DatabaseAccess;
using NeptuneEvo.Table.Department;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Stock;
using NeptuneEvo.Table.Tasks;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class Configs : Script
{
	public sealed class FractionVehicleBootRow
	{
		public int FractionId;

		public string Number = string.Empty;

		public FractionVehicleData Vehicle;

		public bool NeedDefaultRankMigrate;
	}

	private static readonly nLog Log = new nLog("Fractions.Configs");

	public static int FractionCount = Enum.GetNames(typeof(NeptuneEvo.Fractions.Models.Fractions)).Length - 1;

	public static Dictionary<int, Dictionary<ExtVehicle, string>> FractionDrones = new Dictionary<int, Dictionary<ExtVehicle, string>>();

	public static Dictionary<int, Dictionary<string, int>> FractionWeapons = new Dictionary<int, Dictionary<string, int>>();

	private const int FractionStockBatchSize = 2;

	private const int FractionStockChunkDelayMs = 50;

	private static readonly List<int> _pendingFractionStockIds = new List<int>();

	private static int _pendingFractionStockIndex;

	private static Action? _onFractionStockComplete;

	private const int FractionSpawnBatchSize = 2;

	private const int FractionSpawnChunkDelayMs = 50;

	private static List<(int FractionId, string Number)>? _pendingFractionSpawns;

	private static int _pendingFractionSpawnIndex;

	private static Action? _onFractionSpawnComplete;

	public static void InitFractionDefaultAccessRanks()
	{
		FractionData? fractionData = Manager.GetFractionData(1);
		fractionData.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenStock,
			RankToAccess.StealGuns,
			RankToAccess.Pocket,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.Cuff,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.BuyDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin
		});
		fractionData.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData2 = Manager.GetFractionData(2);
		fractionData2.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenStock,
			RankToAccess.StealGuns,
			RankToAccess.Pocket,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.Cuff,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.BuyDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData2.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin
		});
		fractionData2.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData2.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData2.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData3 = Manager.GetFractionData(3);
		fractionData3.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenStock,
			RankToAccess.StealGuns,
			RankToAccess.Pocket,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.Cuff,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.BuyDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData3.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin
		});
		fractionData3.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData3.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData3.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData4 = Manager.GetFractionData(4);
		fractionData4.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenStock,
			RankToAccess.StealGuns,
			RankToAccess.Pocket,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.Cuff,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.BuyDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData4.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin
		});
		fractionData4.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData4.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData4.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData5 = Manager.GetFractionData(5);
		fractionData5.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenStock,
			RankToAccess.StealGuns,
			RankToAccess.Pocket,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.Cuff,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.BuyDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData5.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin
		});
		fractionData5.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData5.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData5.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Capture,
			RankToAccess.CaptureJoin,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData6 = Manager.GetFractionData(6);
		fractionData6.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.OpenGunStock,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData6.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.OpenWeaponStock });
		fractionData6.RanksDefaultAccess.Add(2, new List<RankToAccess> { RankToAccess.OpenWeaponStock });
		fractionData6.RanksDefaultAccess.Add(3, new List<RankToAccess> { RankToAccess.OpenWeaponStock });
		fractionData6.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData6.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData6.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData6.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep
		});
		fractionData6.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep
		});
		fractionData6.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(16, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(17, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(18, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(19, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData6.RanksDefaultAccess.Add(20, new List<RankToAccess>
		{
			RankToAccess.OpenWeaponStock,
			RankToAccess.Su,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Gov,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData7 = Manager.GetFractionData(7);
		fractionData7.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.Arrest,
			RankToAccess.Rfp,
			RankToAccess.Warg,
			RankToAccess.TakeGuns,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.TakeGunLic,
			RankToAccess.GiveGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Ticket,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.VehicleTicket,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.OpenGunStock,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData7.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.Arrest });
		fractionData7.RanksDefaultAccess.Add(2, new List<RankToAccess> { RankToAccess.Arrest });
		fractionData7.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket
		});
		fractionData7.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock
		});
		fractionData7.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData7.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData7.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData7.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData7.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData7.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp
		});
		fractionData7.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.InviteDepartment
		});
		fractionData7.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.InviteDepartment
		});
		fractionData7.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData7.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData7.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.OpenGunStock,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData8 = Manager.GetFractionData(8);
		fractionData8.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.OpenStock,
			RankToAccess.GiveMedLic,
			RankToAccess.GivePmLic,
			RankToAccess.Ems,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Heal,
			RankToAccess.Medkit,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData8.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.Heal });
		fractionData8.RanksDefaultAccess.Add(2, new List<RankToAccess> { RankToAccess.Heal });
		fractionData8.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems
		});
		fractionData8.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit
		});
		fractionData8.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic
		});
		fractionData8.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic
		});
		fractionData8.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic
		});
		fractionData8.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic
		});
		fractionData8.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep
		});
		fractionData8.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep
		});
		fractionData8.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData8.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData8.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.GivePmLic,
			RankToAccess.InviteDepartment
		});
		fractionData8.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.GivePmLic,
			RankToAccess.InviteDepartment
		});
		fractionData8.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.Heal,
			RankToAccess.Ems,
			RankToAccess.Medkit,
			RankToAccess.GiveMedLic,
			RankToAccess.Dep,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.GivePmLic,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData9 = Manager.GetFractionData(9);
		fractionData9.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.Arrest,
			RankToAccess.Rfp,
			RankToAccess.Warg,
			RankToAccess.TakeGuns,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.TakeGunLic,
			RankToAccess.GiveGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.OpenGunStock,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData9.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns
		});
		fractionData9.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic
		});
		fractionData9.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock
		});
		fractionData9.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock
		});
		fractionData9.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock
		});
		fractionData9.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock
		});
		fractionData9.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep
		});
		fractionData9.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic
		});
		fractionData9.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic
		});
		fractionData9.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic
		});
		fractionData9.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Warg,
			RankToAccess.InviteDepartment
		});
		fractionData9.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Warg,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData9.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Warg,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData9.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Warg,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData9.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.Follow,
			RankToAccess.TakeGuns,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.Rfp,
			RankToAccess.GiveGunLic,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.Warg,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData10 = Manager.GetFractionData(10);
		fractionData10.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.BizwarJoin,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.Pocket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData10.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket
		});
		fractionData10.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData10.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData10.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData10.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData10.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData10.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.InviteDepartment
		});
		fractionData10.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.InviteDepartment
		});
		fractionData10.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.InviteDepartment
		});
		fractionData10.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData11 = Manager.GetFractionData(11);
		fractionData11.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.BizwarJoin,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.Pocket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData11.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket
		});
		fractionData11.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData11.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData11.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData11.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData11.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData11.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.InviteDepartment
		});
		fractionData11.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.InviteDepartment
		});
		fractionData11.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.InviteDepartment
		});
		fractionData11.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData12 = Manager.GetFractionData(12);
		fractionData12.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.BizwarJoin,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.Pocket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData12.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket
		});
		fractionData12.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData12.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData12.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData12.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData12.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData12.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.InviteDepartment
		});
		fractionData12.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.InviteDepartment
		});
		fractionData12.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.InviteDepartment
		});
		fractionData12.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData13 = Manager.GetFractionData(13);
		fractionData13.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.BizwarJoin,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.Pocket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment
		};
		fractionData13.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket
		});
		fractionData13.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData13.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData13.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData13.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns
		});
		fractionData13.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData13.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.InviteDepartment
		});
		fractionData13.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.InviteDepartment
		});
		fractionData13.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.InviteDepartment
		});
		fractionData13.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.BizwarJoin,
			RankToAccess.Follow,
			RankToAccess.Pocket,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.StealGuns,
			RankToAccess.Invite,
			RankToAccess.TakeDrugs,
			RankToAccess.OpenStock,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.BizWar,
			RankToAccess.TakeStock,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData14 = Manager.GetFractionData(14);
		fractionData14.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.TakeGuns,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Warg,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.UpdateDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.OpenGunStock,
			RankToAccess.GiveMilitaryTicket,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData14.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData14.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData14.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock
		});
		fractionData14.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData14.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData14.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData14.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.Warg,
			RankToAccess.SupplyParticipant,
			RankToAccess.ZAKAZ_POSTAVO4KI,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.SetRank,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.Warg,
			RankToAccess.SupplyParticipant,
			RankToAccess.ZAKAZ_POSTAVO4KI,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow
		});
		fractionData14.RanksDefaultAccess.Add(16, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(17, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(18, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(19, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(20, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.Warg,
			RankToAccess.InviteDepartment
		});
		fractionData14.RanksDefaultAccess.Add(21, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Dep,
			RankToAccess.Cuff,
			RankToAccess.Follow,
			RankToAccess.Invite,
			RankToAccess.Gov,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.OpenStock,
			RankToAccess.Warg,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData15 = Manager.GetFractionData(15);
		fractionData15.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Delad,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.DoorControl,
			RankToAccess.SetVehicleRank,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Ads,
			RankToAccess.Dron,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.StartLiveStream,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData15.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads
		});
		fractionData15.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads,
			RankToAccess.StartLiveStream
		});
		fractionData15.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Ads,
			RankToAccess.StartLiveStream
		});
		fractionData15.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Invite,
			RankToAccess.StartLiveStream,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Dep,
			RankToAccess.Ads,
			RankToAccess.InviteDepartment
		});
		fractionData15.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Invite,
			RankToAccess.StartLiveStream,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Dep,
			RankToAccess.Gov,
			RankToAccess.Ads,
			RankToAccess.InviteDepartment
		});
		fractionData15.RanksDefaultAccess.Add(16, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Invite,
			RankToAccess.StartLiveStream,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Dep,
			RankToAccess.Gov,
			RankToAccess.Ads,
			RankToAccess.InviteDepartment
		});
		fractionData15.RanksDefaultAccess.Add(17, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Invite,
			RankToAccess.StartLiveStream,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Dep,
			RankToAccess.Gov,
			RankToAccess.Ads,
			RankToAccess.InviteDepartment
		});
		fractionData15.RanksDefaultAccess.Add(18, new List<RankToAccess>
		{
			RankToAccess.Delad,
			RankToAccess.Invite,
			RankToAccess.StartLiveStream,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Dep,
			RankToAccess.Gov,
			RankToAccess.Ads,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData16 = Manager.GetFractionData(16);
		fractionData16.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit
		};
		fractionData16.RanksDefaultAccess.Add(1, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs
		});
		fractionData16.RanksDefaultAccess.Add(2, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs
		});
		fractionData16.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs
		});
		fractionData16.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull
		});
		fractionData16.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits
		});
		fractionData16.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits
		});
		fractionData16.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits
		});
		fractionData16.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenStock,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.InviteDepartment
		});
		fractionData16.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenStock,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.SetRank,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData16.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.StealGuns,
			RankToAccess.BuyDrugs,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenStock,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Invite,
			RankToAccess.SetRank,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData17 = Manager.GetFractionData(17);
		fractionData17.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.TakeStock,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.TakeMoney,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Dep,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit
		};
		fractionData17.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(2, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(3, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(4, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(5, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(6, new List<RankToAccess> { RankToAccess.TakeStock });
		fractionData17.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData17.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData17.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock
		});
		fractionData17.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.InviteDepartment
		});
		fractionData17.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.Dep,
			RankToAccess.InviteDepartment
		});
		fractionData17.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.Dep,
			RankToAccess.InviteDepartment
		});
		fractionData17.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.Dep,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData17.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.Dep,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData17.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.TakeStock,
			RankToAccess.Cuff,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Pocket,
			RankToAccess.Follow,
			RankToAccess.TakeMedkits,
			RankToAccess.OpenWeaponStock,
			RankToAccess.SetRank,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.TakeMats,
			RankToAccess.TakeDrugs,
			RankToAccess.Dep,
			RankToAccess.OpenStock,
			RankToAccess.TakeMoney,
			RankToAccess.InviteDepartment
		});
		FractionData? fractionData18 = Manager.GetFractionData(18);
		fractionData18.DefaultAccess = new List<RankToAccess>
		{
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.OpenStock,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.Arrest,
			RankToAccess.Rfp,
			RankToAccess.Warg,
			RankToAccess.TakeGuns,
			RankToAccess.Gov,
			RankToAccess.Dep,
			RankToAccess.TakeGunLic,
			RankToAccess.GiveGunLic,
			RankToAccess.OpenWeaponStock,
			RankToAccess.Ticket,
			RankToAccess.SetVehicleRank,
			RankToAccess.DoorControl,
			RankToAccess.TableWall,
			RankToAccess.EditAllTabletWall,
			RankToAccess.Logs,
			RankToAccess.Reprimand,
			RankToAccess.Dron,
			RankToAccess.VehicleTicket,
			RankToAccess.CreateDepartment,
			RankToAccess.DeleteDepartment,
			RankToAccess.InviteDepartment,
			RankToAccess.ClothesEdit,
			RankToAccess.OpenGunStock,
			RankToAccess.ZAKAZ_POSTAVO4KI
		};
		fractionData18.RanksDefaultAccess.Add(1, new List<RankToAccess> { RankToAccess.Arrest });
		fractionData18.RanksDefaultAccess.Add(2, new List<RankToAccess> { RankToAccess.Arrest });
		fractionData18.RanksDefaultAccess.Add(3, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket
		});
		fractionData18.RanksDefaultAccess.Add(4, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock
		});
		fractionData18.RanksDefaultAccess.Add(5, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData18.RanksDefaultAccess.Add(6, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData18.RanksDefaultAccess.Add(7, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData18.RanksDefaultAccess.Add(8, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData18.RanksDefaultAccess.Add(9, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns
		});
		fractionData18.RanksDefaultAccess.Add(10, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp
		});
		fractionData18.RanksDefaultAccess.Add(11, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.InviteDepartment
		});
		fractionData18.RanksDefaultAccess.Add(12, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.InviteDepartment
		});
		fractionData18.RanksDefaultAccess.Add(13, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.InviteDepartment
		});
		fractionData18.RanksDefaultAccess.Add(14, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		fractionData18.RanksDefaultAccess.Add(15, new List<RankToAccess>
		{
			RankToAccess.Arrest,
			RankToAccess.InCar,
			RankToAccess.Pull,
			RankToAccess.Cuff,
			RankToAccess.Su,
			RankToAccess.Follow,
			RankToAccess.TakeGunLic,
			RankToAccess.Ticket,
			RankToAccess.OpenWeaponStock,
			RankToAccess.TakeGuns,
			RankToAccess.Rfp,
			RankToAccess.TakeHelLic,
			RankToAccess.TakePlaneLic,
			RankToAccess.Invite,
			RankToAccess.UnInvite,
			RankToAccess.BlacklistManage,
			RankToAccess.SetRank,
			RankToAccess.Warg,
			RankToAccess.Dep,
			RankToAccess.GiveGunLic,
			RankToAccess.Gov,
			RankToAccess.OpenStock,
			RankToAccess.InviteDepartment
		});
		foreach (FractionData value in Manager.Fractions.Values)
		{
			if (value?.DefaultAccess == null || (!value.DefaultAccess.Contains(RankToAccess.CaptureJoin) && !value.DefaultAccess.Contains(RankToAccess.BizwarJoin) && !value.DefaultAccess.Contains(RankToAccess.ZAKAZ_POSTAVO4KI)))
			{
				continue;
			}
			if (!value.DefaultAccess.Contains(RankToAccess.SupplyParticipant))
			{
				value.DefaultAccess.Add(RankToAccess.SupplyParticipant);
			}
			if (value.RanksDefaultAccess == null)
			{
				continue;
			}
			foreach (List<RankToAccess> value2 in value.RanksDefaultAccess.Values)
			{
				if (value2 != null && !value2.Contains(RankToAccess.SupplyParticipant))
				{
					value2.Add(RankToAccess.SupplyParticipant);
				}
			}
		}
		foreach (FractionData value3 in Manager.Fractions.Values)
		{
			if (value3?.DefaultAccess == null)
			{
				continue;
			}
			if (MaterialSupplyRules.IsMajesticFraction(value3.Id))
			{
				RankToAccess[] array = new RankToAccess[3]
				{
					RankToAccess.TakeStock,
					RankToAccess.TakeMats,
					RankToAccess.TakeMedkits
				};
				foreach (RankToAccess item in array)
				{
					if (!value3.DefaultAccess.Contains(item))
					{
						value3.DefaultAccess.Add(item);
					}
				}
			}
			StockManageAccess.EnsureCatalog(value3.DefaultAccess);
			if (value3.RanksDefaultAccess == null)
			{
				continue;
			}
			foreach (List<RankToAccess> value4 in value3.RanksDefaultAccess.Values)
			{
				StockManageAccess.EnsureOpenCraft(value4);
			}
		}
		foreach (FractionData value5 in Manager.Fractions.Values)
		{
			DatabaseRankAccess.EnsureFractionDefaults(value5);
		}
	}

	private static void AddFractionRanksData(int fractionId, int rank, string name, int salary, List<RankToAccess> access)
	{
		FractionData fractionData = Manager.GetFractionData(fractionId);
		if (!fractionData.Ranks.ContainsKey(rank))
		{
			RankData value = new RankData
			{
				Name = name,
				Salary = salary,
				Access = access
			};
			fractionData.Ranks.Add(rank, value);
		}
		if (!fractionData.DefaultRanks.ContainsKey(rank))
		{
			RankData value2 = new RankData
			{
				Name = name,
				Salary = salary,
				Access = access
			};
			fractionData.DefaultRanks.Add(rank, value2);
		}
	}

	public static void InitFractionDefaultRanksName()
	{
		List<int> list = new List<int>();
		int num = 1;
		FractionData fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Beginner", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Rapper", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Regular", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Gangstar", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Drug Dealer", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Legend", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "O.G.", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Lieutenant/OG", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Bro", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Big Bro", 0, fractionData.RanksDefaultAccess[10]);
		num = 2;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Beginner", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Rapper", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Regular", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Gangstar", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Drug Dealer", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Legend", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "O.G.", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Lieutenant/OG", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Bro", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Big Bro", 0, fractionData.RanksDefaultAccess[10]);
		num = 3;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Beginner", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Rapper", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Regular", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Gangstar", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Drug Dealer", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Legend", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "O.G.", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Lieutenant/OG", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Daddy", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Big Daddy", 0, fractionData.RanksDefaultAccess[10]);
		num = 4;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Beginner", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Rapper", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Regular", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Gangstar", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Drug Dealer", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Legend", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "O.G.", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Lieutenant/OG", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Daddy", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Big Daddy", 0, fractionData.RanksDefaultAccess[10]);
		num = 5;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Beginner", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Rapper", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Regular", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Gangstar", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Drug Dealer", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Legend", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "O.G.", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Lieutenant/OG", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Bro", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Big Bro", 0, fractionData.RanksDefaultAccess[10]);
		num = 6;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Jurist", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Officer USSS", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Senior Officer USSS", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Agent USSS", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Senior Specialist", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Deputy of Department Manager", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Department Manager", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Head of Administration", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Deputy Mayor", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Mayor", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Deputy Minister", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Minister", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Vice Governor", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Governor", 50000, fractionData.RanksDefaultAccess[15]);
		num = 7;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Cadet", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Officer I", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Officer II", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Officer III", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Senior Lead Officer", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Srg. I/Det.I", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Srg. II/Det.II", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Srg. III/Det.III", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Lieutenant", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Captain", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Commander", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Deputy Chief", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Assistent Chief", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Chief", 50000, fractionData.RanksDefaultAccess[15]);
		num = 8;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Student", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Trainee", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Intern", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Paramedic", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Intensivist", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Physiologist", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Therapist", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Physician", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Psychologist", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Surgeon", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Specialist", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Deputy Chief Department", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Chief Department", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Deputy Head Physician", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Head Physician", 50000, fractionData.RanksDefaultAccess[15]);
		num = 9;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Jr. Agent", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Agent", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Senior Agent", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Special Agent", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Secret Agent", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Agent NAT. Securities", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Managing Agency", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "FIB Inspector", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Deputy Chief Department", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Chief Department", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Head", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Head of FIB Academy", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Deputy Director", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Director", 50000, fractionData.RanksDefaultAccess[15]);
		num = 10;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Novizio", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Testato", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Associato", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Controllato", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Soldato", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Aiutante", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Capo", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Under Boss", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Consigliere", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "God Father", 0, fractionData.RanksDefaultAccess[10]);
		num = 11;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Охранник", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Разнорабочий", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Старший охранник", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Жулик", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Шулер", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Блатной", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Авторитет", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Смотрящий", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Положенец", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Вор в законе", 0, fractionData.RanksDefaultAccess[10]);
		num = 12;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Wakasu", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Ke Dai", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Sata gasira", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Vaka gasira", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Co kubintu", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Kambu", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Oazi", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Saiko Komon", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Oyabun", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Kumite", 0, fractionData.RanksDefaultAccess[10]);
		num = 13;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Gael", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Lav Tha", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Hardah", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Anchors", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Jepkir", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Ehpair", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Naioh", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Goh", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Kerop", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Kevor", 0, fractionData.RanksDefaultAccess[10]);
		num = 14;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Recruit", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Corporal", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Sergeant", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Sergeant First Class", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Sergeant Major", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Warrant Officer", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Chief Warrant Officer", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Second Lieutenant", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "First Lieutenant", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Captain", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Major", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Lieutenant Colonel", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Colonel", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Brigadier General", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Major General", 50000, fractionData.RanksDefaultAccess[15]);
		num = 15;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Journalist", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Specialist", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Mentor", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Photographer", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Rukurter", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Rewriter", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Operator", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Senior Editor", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "HR Manager", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Chief Editor", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Cheif Presenter", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Cheif Manager", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Deputy Director", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "General Director", 50000, fractionData.RanksDefaultAccess[15]);
		num = 16;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 0, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Prospect", 0, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Recruit", 0, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Loner", 0, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Support", 0, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Nomad", 0, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Hang Around", 0, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Road Captain", 0, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Vice-President", 0, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "President", 0, fractionData.RanksDefaultAccess[10]);
		num = 17;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Trainee", 210, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Driver", 220, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Operator", 230, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Security guard", 240, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Escort", 250, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Warder", 275, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Overseer", 300, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Sentry", 325, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Senior Security guard", 350, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Superviser", 375, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Intendent", 400, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Deputy Head of Security", 425, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Head of Security", 450, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Deputy Superintendent", 550, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Superintendent", 650, fractionData.RanksDefaultAccess[15]);
		num = 18;
		fractionData = Manager.GetFractionData(num);
		if (fractionData.Ranks.Count == 0)
		{
			list.Add(num);
		}
		AddFractionRanksData(num, 1, "Cadet", 50000, fractionData.RanksDefaultAccess[1]);
		AddFractionRanksData(num, 2, "Recruit Officer", 50000, fractionData.RanksDefaultAccess[2]);
		AddFractionRanksData(num, 3, "Sheriff Officer", 50000, fractionData.RanksDefaultAccess[3]);
		AddFractionRanksData(num, 4, "Detective", 50000, fractionData.RanksDefaultAccess[4]);
		AddFractionRanksData(num, 5, "Sergeant", 50000, fractionData.RanksDefaultAccess[5]);
		AddFractionRanksData(num, 6, "Lieutenant", 50000, fractionData.RanksDefaultAccess[6]);
		AddFractionRanksData(num, 7, "Captain", 50000, fractionData.RanksDefaultAccess[7]);
		AddFractionRanksData(num, 8, "Deputy Inspector", 50000, fractionData.RanksDefaultAccess[8]);
		AddFractionRanksData(num, 9, "Inspector Captain", 50000, fractionData.RanksDefaultAccess[9]);
		AddFractionRanksData(num, 10, "Deputy Chief Captain", 50000, fractionData.RanksDefaultAccess[10]);
		AddFractionRanksData(num, 11, "Chief Captain", 50000, fractionData.RanksDefaultAccess[11]);
		AddFractionRanksData(num, 12, "Deputy Chief of Staff", 50000, fractionData.RanksDefaultAccess[12]);
		AddFractionRanksData(num, 13, "Chief of Staff", 50000, fractionData.RanksDefaultAccess[13]);
		AddFractionRanksData(num, 14, "Deputy Sheriff", 50000, fractionData.RanksDefaultAccess[14]);
		AddFractionRanksData(num, 15, "Sheriff", 50000, fractionData.RanksDefaultAccess[15]);
		InsertFractionRanks(list).GetAwaiter().GetResult();
	}

	public static async Task InsertFractionRanks(List<int> fractions)
	{
		_ = 1;
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			foreach (int fractionId in fractions)
			{
				FractionData fractionData = Manager.GetFractionData(fractionId);
				if (fractionData == null)
				{
					continue;
				}
				foreach (KeyValuePair<int, RankData> rank in fractionData.Ranks)
				{
					await db.InsertAsync(new Fractionranks
					{
						Fraction = fractionId,
						Rank = rank.Key,
						Payday = rank.Value.Salary,
						Name = rank.Value.Name,
						Access = JsonConvert.SerializeObject(rank.Value.Access)
					});
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static List<FractionVehicleBootRow> ParseFractionVehicleBootRows(DataTable? table)
	{
		List<FractionVehicleBootRow> list = new List<FractionVehicleBootRow>();
		if (table == null || table.Rows.Count == 0)
		{
			return list;
		}
		foreach (DataRow row in table.Rows)
		{
			try
			{
				if (row == null)
				{
					continue;
				}
				int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "fraction");
				string text = row["number"]?.ToString() ?? "";
				if (!string.IsNullOrEmpty(text))
				{
					string model = (row["model"]?.ToString() ?? "").ToLower();
					Vector3 position = JsonConvert.DeserializeObject<Vector3>(row["position"]?.ToString() ?? "{}") ?? new Vector3();
					Vector3 rotation = JsonConvert.DeserializeObject<Vector3>(row["rotation"]?.ToString() ?? "{}") ?? new Vector3();
					int num2 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "rank");
					int num3 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "defaultrank");
					int num4 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "colorprim");
					int num5 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "colorsec");
					VehicleCustomization vehicleCustomization = JsonConvert.DeserializeObject<VehicleCustomization>(row["components"]?.ToString() ?? "{}") ?? new VehicleCustomization();
					bool flag = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "isDimension");
					vehicleCustomization.PrimModColor = num4;
					vehicleCustomization.SecModColor = num5;
					int mileage = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "mileage");
					int defaultRank = ((num3 == -1) ? num2 : num3);
					FractionVehicleData fractionVehicleData = new FractionVehicleData(model, position, rotation, num2, defaultRank, num4, num5, vehicleCustomization, mileage);
					if (flag)
					{
						fractionVehicleData.Dimension = (uint)(1750 + num);
					}
					list.Add(new FractionVehicleBootRow
					{
						FractionId = num,
						Number = text,
						Vehicle = fractionVehicleData,
						NeedDefaultRankMigrate = (num3 == -1)
					});
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ParseFractionVehicleBootRows Exception: {arg}");
			}
		}
		return list;
	}

	public static void LoadFractionConfigs(DataTable? prefetchedFractions = null, DataTable? prefetchedFracMembers = null, List<FractionVehicleBootRow>? prefetchedFractionVehicles = null, DataTable? prefetchedFractionRanks = null, DataTable? prefetchedFractionAccess = null, Action? onVehiclesSpawnComplete = null)
	{
		try
		{
			_pendingFractionStockIds.Clear();
			_pendingFractionStockIndex = 0;
			_onFractionStockComplete = null;
			for (int i = 1; i <= FractionCount; i++)
			{
				if (!Manager.Fractions.ContainsKey(i))
				{
					FractionData fractionData = new FractionData();
					fractionData.Id = i;
					fractionData.Name = Manager.GetName(i) ?? $"Frac#{i}";
					Manager.Fractions.Add(i, fractionData);
				}
				FractionDrones.Add(i, new Dictionary<ExtVehicle, string>());
				FractionWeapons.Add(i, new Dictionary<string, int>());
				if (!Manager.AllMembers.ContainsKey(i))
				{
					Manager.AllMembers.TryAdd(i, new List<FractionMemberData>());
				}
			}
			InitFractionDefaultAccessRanks();
			using DataTable dataTable = prefetchedFractions ?? MySQL.QueryRead(new MySqlCommand
			{
				CommandText = "SELECT * FROM fractions"
			});
			if (dataTable != null && dataTable.Rows.Count > 0)
			{
				foreach (DataRow row in dataTable.Rows)
				{
					if (row == null)
					{
						continue;
					}
					int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "id");
					FractionData fractionData2 = new FractionData();
					if (Manager.Fractions.ContainsKey(num))
					{
						fractionData2 = Manager.Fractions[num];
					}
					fractionData2.Drugs = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "drugs");
					fractionData2.Money = Math.Max(0L, NeptuneEvo.Utils.Repository.SafeConvertToInt64(row, "money", 0L));
					fractionData2.Materials = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "mats");
					fractionData2.MedKits = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "medkits");
					fractionData2.TechnicalMaterials = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "technical_materials");
					fractionData2.CoalOre = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "coalore");
					fractionData2.IronOre = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "ironore");
					fractionData2.SulfurOre = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "sulfurore");
					fractionData2.PreciousOre = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "preciousore");
					fractionData2.IsOpenStock = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "isopen");
					CraftAccessPersistence.ApplyFractionRow(fractionData2, row);
					IssueAccessSyncService.SeedCraftMatrixFromFractionWeapons(fractionData2);
					IssueAccessSyncService.EnsureCatalogDefaults(fractionData2, IssueCatalogService.GetFractionCatalog(fractionData2));
					fractionData2.IsOpenGunStock = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(row, "isopengunstock");
					fractionData2.FuelLimit = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "fuellimit");
					fractionData2.FuelLeft = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "fuelleft");
					fractionData2.HaveSpecialStock = false;
					fractionData2.Discord = row["discord"]?.ToString() ?? "";
					fractionData2.Departments = DepartmentPersistence.Deserialize(row["departments"]?.ToString());
					fractionData2.TasksData = JsonConvert.DeserializeObject<TableTaskPlayerData[]>(row["tasksData"]?.ToString() ?? "[]") ?? Array.Empty<TableTaskPlayerData>();
					fractionData2.BoardsList = JsonConvert.DeserializeObject<List<BoardData>>(row["BoardsList"]?.ToString() ?? "[]") ?? new List<BoardData>();
					string value = row["gang_perks"]?.ToString() ?? "[]";
					try
					{
						fractionData2.GangPerks = JsonConvert.DeserializeObject<List<int>>(value) ?? new List<int>();
					}
					catch
					{
						fractionData2.GangPerks = new List<int>();
					}
					GangPerkStorage.LoadFromFraction(fractionData2);
					string text = row["clothingsets"]?.ToString() ?? "";
					if (text != string.Empty && text.Length > 0)
					{
						FractionClothingSets.FractionSets[(NeptuneEvo.Fractions.Models.Fractions)num] = JsonConvert.DeserializeObject<Dictionary<bool, List<FractionSetData>>>(text) ?? new Dictionary<bool, List<FractionSetData>>();
					}
					WeaponRepository.FractionsLastSerial[num] = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row, "lastserial");
					if (num != 16 && num != 17)
					{
						if (!Manager.Fractions.ContainsKey(num))
						{
							fractionData2.Id = num;
							Manager.Fractions.Add(num, fractionData2);
						}
						if (Stocks.matsCoords.ContainsKey(num))
						{
							fractionData2.MaxMats = Stocks.GetMaxStock(num);
						}
						_pendingFractionStockIds.Add(num);
						List<TableTaskId> taskIds = new List<TableTaskId>();
						NeptuneEvo.Fractions.Models.Fractions id = (NeptuneEvo.Fractions.Models.Fractions)fractionData2.Id;
						if (id != NeptuneEvo.Fractions.Models.Fractions.None && NeptuneEvo.Table.Tasks.Repository.FractionTaskIds.ContainsKey(id))
						{
							taskIds = NeptuneEvo.Table.Tasks.Repository.FractionTaskIds[id].ToList();
						}
						fractionData2.TasksData = NeptuneEvo.Table.Tasks.Repository.GetData(JsonConvert.SerializeObject(fractionData2.TasksData), taskIds);
						fractionData2.SaveTasksData();
					}
				}
			}
			if (!Manager.LazyFracMembers)
			{
				using MySqlCommand command = new MySqlCommand
				{
					CommandText = "SELECT * FROM `fracranks`"
				};
				using DataTable dataTable2 = prefetchedFracMembers ?? MySQL.QueryRead(command);
				if (dataTable2 != null && dataTable2.Rows.Count > 0)
				{
					foreach (DataRow row2 in dataTable2.Rows)
					{
						if (row2 != null)
						{
							int num2 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row2, "id");
							if (!Manager.AllMembers.ContainsKey(num2))
							{
								Manager.AllMembers.TryAdd(num2, new List<FractionMemberData>());
							}
							Manager.RegisterFractionMember(new FractionMemberData
							{
								UUID = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row2, "uuid"),
								Name = (row2["name"]?.ToString() ?? ""),
								Id = num2,
								Rank = NeptuneEvo.Utils.Repository.SafeConvertToByte(row2, "rank", 0),
								Date = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(row2, "date"),
								LastLoginDate = NeptuneEvo.Utils.Repository.SafeConvertToDateTime(row2, "lastLoginDate"),
								Avatar = (row2["avatar"]?.ToString() ?? ""),
								Time = (JsonConvert.DeserializeObject<TimeInfo>(row2["time"]?.ToString() ?? "{}") ?? new TimeInfo()),
								TasksData = JsonConvert.DeserializeObject<TableTaskPlayerData[]>(row2["tasks"]?.ToString() ?? "[]"),
								InvitedBy = (row2["invited_by"]?.ToString() ?? ""),
								DepartmentId = DepartmentPersistence.ReadMemberDepartmentId(row2),
								DepartmentRank = DepartmentPersistence.ReadMemberDepartmentRank(row2),
								Access = (JsonConvert.DeserializeObject<List<RankToAccess>>(row2["access"]?.ToString() ?? "[]") ?? new List<RankToAccess>()),
								Lock = (JsonConvert.DeserializeObject<List<RankToAccess>>(row2["lock"]?.ToString() ?? "[]") ?? new List<RankToAccess>()),
								Warns = NeptuneEvo.Utils.Repository.SafeConvertToByte(row2, "warns", 0)
							});
						}
					}
				}
			}
			List<FractionVehicleBootRow> list = prefetchedFractionVehicles;
			if (list == null)
			{
				using MySqlCommand command2 = new MySqlCommand
				{
					CommandText = "SELECT * FROM `fractionvehicles`"
				};
				using DataTable table = MySQL.QueryRead(command2);
				list = ParseFractionVehicleBootRows(table);
			}
			if (list.Count > 0)
			{
				foreach (FractionVehicleBootRow item in list)
				{
					FractionData fractionData3 = Manager.GetFractionData(item.FractionId);
					if (fractionData3 == null)
					{
						continue;
					}
					fractionData3.Vehicles.Add(item.Number, item.Vehicle);
					if (!item.NeedDefaultRankMigrate)
					{
						continue;
					}
					string numberCapture = item.Number;
					int minrankCapture = item.Vehicle.rank;
					Trigger.SetTask(() =>
					{
						try
						{
							using MySqlCommand mySqlCommand = new MySqlCommand
							{
								CommandText = "UPDATE `fractionvehicles` SET `defaultrank`=@defaultrank WHERE `number`=@number"
							};
							mySqlCommand.Parameters.AddWithValue("@defaultrank", minrankCapture);
							mySqlCommand.Parameters.AddWithValue("@number", numberCapture);
							MySQL.Query(mySqlCommand);
						}
						catch (Exception arg)
						{
							Log.Write($"FractionVehicle defaultrank migrate Exception: {arg}");
						}
					}, "LoadFractionConfigs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1011);
				}
			}
			foreach (IGrouping<int, FractionVehicleBootRow> item2 in from row in list
				group row by row.FractionId into @group
				orderby @group.Key
				select @group)
			{
				if (Manager.GetFractionData(item2.Key) != null)
				{
					FractionVehicleBootRow fractionVehicleBootRow = item2.Where((FractionVehicleBootRow row) => row.Vehicle.Dimension == 0 && !FractionGarageInterior.StaysOutside(row.Vehicle.model)).OrderBy((FractionVehicleBootRow row) => row.Number, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
					Vector3 value2;
					if (fractionVehicleBootRow != null)
					{
						Manager.EnsureFleetGarage(item2.Key, fractionVehicleBootRow.Vehicle.position, fractionVehicleBootRow.Vehicle.rotation);
					}
					else if (Manager.FractionSpawns.TryGetValue(item2.Key, out value2))
					{
						Manager.EnsureFleetGarage(item2.Key, value2, new Vector3());
					}
				}
			}
			foreach (FractionVehicleBootRow item3 in list.OrderBy((FractionVehicleBootRow row) => row.FractionId).ThenBy((FractionVehicleBootRow row) => row.Number, StringComparer.OrdinalIgnoreCase))
			{
				FractionGarageInterior.ApplyParking(item3.FractionId, item3.Number, item3.Vehicle);
			}
			using MySqlCommand command3 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `fractionranks`"
			};
			using DataTable dataTable3 = prefetchedFractionRanks ?? MySQL.QueryRead(command3);
			if (dataTable3 != null && dataTable3.Rows.Count != 0)
			{
				foreach (DataRow row3 in dataTable3.Rows)
				{
					if (row3 == null)
					{
						continue;
					}
					int num3 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row3, "fraction");
					FractionData fractionData4 = Manager.GetFractionData(num3);
					if (fractionData4 == null)
					{
						continue;
					}
					int num4 = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row3, "rank");
					int salary = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row3, "payday");
					string name = row3["name"]?.ToString() ?? "";
					string text2 = row3["access"]?.ToString();
					RankData rankData = new RankData
					{
						Name = name,
						Salary = salary
					};
					switch (text2)
					{
					default:
						if (text2.Length > 1)
						{
							rankData.Access = JsonConvert.DeserializeObject<List<RankToAccess>>(text2) ?? new List<RankToAccess>();
							break;
						}
						goto case null;
					case null:
					case "null":
					case "NULL":
					case "-1":
					{
						rankData.Access = fractionData4.RanksDefaultAccess[num4].ToList();
						int fractionCapture = num3;
						int rankCapture = num4;
						string accessJson = JsonConvert.SerializeObject(rankData.Access);
						Trigger.SetTask(() =>
						{
							try
							{
								using MySqlCommand mySqlCommand = new MySqlCommand
								{
									CommandText = "UPDATE `fractionranks` SET `access`=@access WHERE `fraction`=@fraction AND `rank`=@rank"
								};
								mySqlCommand.Parameters.AddWithValue("@access", accessJson);
								mySqlCommand.Parameters.AddWithValue("@fraction", fractionCapture);
								mySqlCommand.Parameters.AddWithValue("@rank", rankCapture);
								MySQL.Query(mySqlCommand);
							}
							catch (Exception arg)
							{
								Log.Write($"FractionRank access migrate Exception: {arg}");
							}
						}, "LoadFractionConfigs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1085);
						break;
					}
					}
					fractionData4.Ranks.Add(num4, rankData);
				}
			}
			InitFractionDefaultRanksName();
			NeptuneEvo.Fractions.SupplyCombat.RankMigration.MigrateLiveRanks();
			ArmyDeputyRankMigration.MigrateLiveRanks();
			GovRankPaydayMigration.MigrateLiveRanks();
			NeptuneEvo.Fractions.Table.Modules.Blacklist.RankMigration.MigrateLiveRanks();
			StockManageRankMigration.MigrateLiveRanks();
			DatabaseRankMigration.MigrateLiveRanks();
			using MySqlCommand command4 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `fractionaccess`"
			};
			using DataTable dataTable4 = prefetchedFractionAccess ?? MySQL.QueryRead(command4);
			if (dataTable4 != null && dataTable4.Rows.Count != 0)
			{
				foreach (DataRow row4 in dataTable4.Rows)
				{
					if (row4 != null)
					{
						int key = NeptuneEvo.Utils.Repository.SafeConvertToInt32(row4, "fraction");
						string text3 = row4["weapons"]?.ToString() ?? "{}";
						Dictionary<string, int> value3;
						try
						{
							value3 = ((!text3.TrimStart().StartsWith("[")) ? (JsonConvert.DeserializeObject<Dictionary<string, int>>(text3) ?? new Dictionary<string, int>()) : new Dictionary<string, int>());
						}
						catch
						{
							value3 = new Dictionary<string, int>();
						}
						FractionWeapons[key] = value3;
					}
				}
			}
			Manager.onResourceStart();
			List<FractionVehicleBootRow> vehicleBoot = list;
			StartChunkedFractionStockNapi(() =>
			{
				if (vehicleBoot != null && vehicleBoot.Count > 0)
				{
					SpawnFractionCarsChunked(onVehiclesSpawnComplete);
				}
				else
				{
					onVehiclesSpawnComplete?.Invoke();
				}
			});
		}
		catch (Exception ex)
		{
			Log.Write("LoadFractionConfigs Exception: " + ex.ToString());
			onVehiclesSpawnComplete?.Invoke();
		}
	}

	private static void StartChunkedFractionStockNapi(Action onComplete)
	{
		try
		{
			_onFractionStockComplete = onComplete;
			_pendingFractionStockIndex = 0;
			if (_pendingFractionStockIds.Count == 0)
			{
				FinishFractionStockChunks();
			}
			else if (WorldBootGate.IsBlockingBoot)
			{
				while (_onFractionStockComplete != null && _pendingFractionStockIndex < _pendingFractionStockIds.Count)
				{
					ProcessFractionStockChunk();
					MainThreadDispatcher.PumpFromMain(16, 64);
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
			}
			else
			{
				Timers.StartOnce(1, () =>
				{
					Trigger.SetMainTask(ProcessFractionStockChunk, "StartChunkedFractionStockNapi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1195);
				}, isnapitask: true, "StartChunkedFractionStockNapi", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1195);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"StartChunkedFractionStockNapi Exception: {arg}");
			FinishFractionStockChunks();
		}
	}

	private static void ProcessFractionStockChunk()
	{
		try
		{
			int num = Math.Min(_pendingFractionStockIndex + 2, _pendingFractionStockIds.Count);
			for (int i = _pendingFractionStockIndex; i < num; i++)
			{
				CreateFractionStockWorld(_pendingFractionStockIds[i]);
			}
			_pendingFractionStockIndex = num;
			if (_pendingFractionStockIndex < _pendingFractionStockIds.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(50, () =>
					{
						Trigger.SetMainTask(ProcessFractionStockChunk, "ProcessFractionStockChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1217);
					}, isnapitask: true, "ProcessFractionStockChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1217);
				}
			}
			else
			{
				FinishFractionStockChunks();
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessFractionStockChunk Exception: {arg}");
			FinishFractionStockChunks();
		}
	}

	private static void FinishFractionStockChunks()
	{
		Action? onFractionStockComplete = _onFractionStockComplete;
		_onFractionStockComplete = null;
		_pendingFractionStockIds.Clear();
		_pendingFractionStockIndex = 0;
		onFractionStockComplete?.Invoke();
	}

	private static void CreateFractionStockWorld(int fractionId)
	{
		FractionData fractionData = Manager.GetFractionData(fractionId);
		if (fractionData != null)
		{
			if (Stocks.matsCoords.ContainsKey(fractionId))
			{
				fractionData.StockLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel("~w~Разгрузка / погрузка материалов\nЗагрузка склада...", Stocks.matsCoords[fractionId] + new Vector3(0f, 0f, (fractionId == 18) ? 2f : 3f), 10f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, NAPI.GlobalDimension);
				fractionData.MaxMats = Stocks.GetMaxStock(fractionId);
				fractionData.UpdateLabel();
			}
			if (Stocks.stockCoords.ContainsKey(fractionId) && Stocks.matsCoords.ContainsKey(fractionId))
			{
				CustomColShape.CreateCylinderColShape(Stocks.stockCoords[fractionId], 1f, 2f, 0u, ColShapeEnums.FractionStock, fractionId, 2);
				NAPI.Marker.CreateMarker(1, Stocks.stockCoords[fractionId] - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
				NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Склад ~r~" + Manager.GetName(fractionId)), new Vector3(Stocks.stockCoords[fractionId].X, Stocks.stockCoords[fractionId].Y, (double)Stocks.stockCoords[fractionId].Z + 0.6), 5f, 0.5f, 0, new Color(255, 255, 255));
				CustomColShape.CreateCylinderColShape(Stocks.matsCoords[fractionId], 3f, 5f, 0u, ColShapeEnums.FractionStock, fractionId, 1);
				Vector3 vector = Stocks.matsCoords[fractionId] - new Vector3(0f, 0f, (fractionId == 18) ? 1f : 0f);
				NAPI.Marker.CreateMarker(39, vector + new Vector3(0f, 0f, 1.05f), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
			}
		}
	}

	public static void SpawnFractionCars()
	{
		try
		{
			foreach (KeyValuePair<int, FractionData> fraction in Manager.Fractions)
			{
				foreach (KeyValuePair<string, FractionVehicleData> vehicle in fraction.Value.Vehicles)
				{
					SpawnFractionCar(fraction.Key, vehicle.Key);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SpawnFractionCars Exception: " + ex.ToString());
		}
	}

	private static void SpawnFractionCarsChunked(Action? onComplete = null)
	{
		try
		{
			_onFractionSpawnComplete = onComplete;
			List<(int, string)> list = new List<(int, string)>();
			foreach (KeyValuePair<int, FractionData> fraction in Manager.Fractions)
			{
				foreach (KeyValuePair<string, FractionVehicleData> vehicle in fraction.Value.Vehicles)
				{
					list.Add((fraction.Key, vehicle.Key));
				}
			}
			_pendingFractionSpawns = list;
			_pendingFractionSpawnIndex = 0;
			if (list.Count == 0)
			{
				FinishFractionSpawnChunks();
			}
			else if (WorldBootGate.IsBlockingBoot)
			{
				while (_onFractionSpawnComplete != null && _pendingFractionSpawns != null && _pendingFractionSpawnIndex < _pendingFractionSpawns.Count)
				{
					ProcessFractionSpawnChunk();
					MainThreadDispatcher.PumpFromMain(16, 64);
					MainThreadFlightTracker.TouchMainHeartbeat();
				}
			}
			else
			{
				Timers.StartOnce(1, () =>
				{
					Trigger.SetMainTask(ProcessFractionSpawnChunk, "SpawnFractionCarsChunked", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1320);
				}, isnapitask: true, "SpawnFractionCarsChunked", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1320);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SpawnFractionCarsChunked Exception: " + ex.ToString());
			FinishFractionSpawnChunks();
		}
	}

	private static void ProcessFractionSpawnChunk()
	{
		try
		{
			List<(int, string)> pendingFractionSpawns = _pendingFractionSpawns;
			if (pendingFractionSpawns == null)
			{
				FinishFractionSpawnChunks();
				return;
			}
			int num = Math.Min(_pendingFractionSpawnIndex + 2, pendingFractionSpawns.Count);
			for (int i = _pendingFractionSpawnIndex; i < num; i++)
			{
				(int, string) tuple = pendingFractionSpawns[i];
				SpawnFractionCar(tuple.Item1, tuple.Item2);
			}
			_pendingFractionSpawnIndex = num;
			if (_pendingFractionSpawnIndex < pendingFractionSpawns.Count)
			{
				if (!WorldBootGate.IsBlockingBoot)
				{
					Timers.StartOnce(50, () =>
					{
						Trigger.SetMainTask(ProcessFractionSpawnChunk, "ProcessFractionSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1352);
					}, isnapitask: true, "ProcessFractionSpawnChunk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1352);
				}
			}
			else
			{
				FinishFractionSpawnChunks();
			}
		}
		catch (Exception ex)
		{
			Log.Write("ProcessFractionSpawnChunk Exception: " + ex.ToString());
			FinishFractionSpawnChunks();
		}
	}

	private static void FinishFractionSpawnChunks()
	{
		_pendingFractionSpawns = null;
		_pendingFractionSpawnIndex = 0;
		Action? onFractionSpawnComplete = _onFractionSpawnComplete;
		_onFractionSpawnComplete = null;
		onFractionSpawnComplete?.Invoke();
	}

	public static ExtVehicle? SpawnFractionCar(int fractionId, string number)
	{
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => SpawnFractionCar(fractionId, number), "SpawnFractionCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1377).GetAwaiter().GetResult();
		}
		try
		{
			FractionData fractionData = Manager.GetFractionData(fractionId);
			if (fractionData == null)
			{
				return null;
			}
			if (!fractionData.Vehicles.TryGetValue(number, out FractionVehicleData value) || value == null)
			{
				return null;
			}
			if (!FractionGarageInterior.ApplyParking(fractionId, number, value))
			{
				return null;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Fraction, number);
			if (vehicleToNumber != null && vehicleToNumber.Exists)
			{
				return vehicleToNumber;
			}
			string model = value.model;
			bool cm = model.Equals("bcat", StringComparison.OrdinalIgnoreCase) || (fractionId == 14 && (model.Equals("titan") || model.Equals("avenger") || model.Equals("avenger2"))) || model.Equals("barracks") || model.Equals("cargobob") || model.Equals("brickade") || model.Equals("youga") || model.Equals("gburrito2") || model.Equals("burrito3") || model.Equals("gburrito") || model.Equals("terbyte") || model.Equals("nspeedo") || model.Equals("hellon") || model.Equals("hellon2") || model.Equals("benson") || model.Equals("bobcarxl") || model.Equals("pounder") || model.Equals("mule") || model.Equals("flatbed") || model.Equals("msprinter") || model.Equals("ram") || model.Equals("g63amg6x6") || model.Equals("f150") || model.Equals("speedo") || model.Equals("contender");
			bool cd = model.Equals("youga") || model.Equals("burrito3") || model.Equals("gburrito") || model.Equals("nspeedo") || model.Equals("hellon") || model.Equals("hellon2") || model.Equals("benson") || model.Equals("bobcarxl") || model.Equals("pounder") || model.Equals("mule") || model.Equals("flatbed") || model.Equals("msprinter") || model.Equals("ram") || model.Equals("g63amg6x6") || model.Equals("f150") || model.Equals("speedo") || model.Equals("contender");
			bool cmk = model.Equals("ambulance") || model.Equals("vapidse") || model.Equals("rumpo2") || model.Equals("emsnspeedo") || model.Equals("emsroamer") || model.Equals("speedo") || model.Equals("contender");
			uint hashKey = NAPI.Util.GetHashKey(model);
			Vector3 position = value.position;
			float z = value.rotation.Z;
			int color = value.color1;
			int color2 = value.color2;
			string numberPlate = number;
			uint dimension = value.Dimension;
			int fr = fractionId;
			int rank = value.rank;
			ExtVehicle extVehicle = VehicleStreaming.CreateVehicle(hashKey, position, z, color, color2, numberPlate, byte.MaxValue, locked: false, engine: false, dimension, 9999, -1, cm, cd, cmk, "NONE", VehicleAccess.Fraction, fr, -1, JobsId.None, 0f, rank);
			if (extVehicle == null)
			{
				return null;
			}
			extVehicle.Rotation = value.rotation;
			VehicleManager.FracApplyCustomization(extVehicle, fractionId);
			extVehicle.SetMod(11, 4);
			extVehicle.SetMod(18, 1);
			extVehicle.SetMod(13, 3);
			extVehicle.SetMod(15, 3);
			extVehicle.SetMod(12, 4);
			var value2 = new
			{
				fDriveBiasFront = 1f,
				fBrakeBiasFront = 1f,
				fHandBrakeForce = 2f,
				fTractionCurveMax = 4.95f,
				fTractionCurveMin = 4.95f
			};
			var value3 = new
			{
				fLowSpeedTractionLossMult = 0.15f,
				fTractionCurveLateral = 0.05f
			};
			extVehicle.SetSharedData("1695009407", JsonConvert.SerializeObject(value2));
			extVehicle.SetSharedData("3187124828", JsonConvert.SerializeObject(value3));
			if (model.Equals("submersible") || model.Equals("Thruster"))
			{
				VehicleStreaming.SetVehiclePetrol(extVehicle, 0);
			}
			if (extVehicle.Exists)
			{
				VehicleSlapperDetectMonitor.AfterServerMovedVehicle(extVehicle);
				VehicleSlapperDetectMonitor.ExtendSlapperSilenceNearPosition(extVehicle.Position, extVehicle.Dimension, 25f);
			}
			return extVehicle;
		}
		catch (Exception ex)
		{
			Log.Write("SpawnFractionCar Exception: " + ex.ToString());
		}
		return null;
	}

	public static int SpawnMissingFractionCars(int fractionId)
	{
		try
		{
			FractionData fractionData = Manager.GetFractionData(fractionId);
			if (fractionData == null)
			{
				return 0;
			}
			int num = 0;
			foreach (KeyValuePair<string, FractionVehicleData> vehicle in fractionData.Vehicles)
			{
				if (!NeptuneEvo.VehicleData.LocalData.Repository.IsVehicleToNumber(VehicleAccess.Fraction, vehicle.Key) && SpawnFractionCar(fractionId, vehicle.Key) != null)
				{
					num++;
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("SpawnMissingFractionCars Exception: " + ex.ToString());
		}
		return 0;
	}

	public static bool RespawnFractionCar(ExtVehicle vehicle, bool isEvacuation = false)
	{
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => RespawnFractionCar(vehicle, isEvacuation), "RespawnFractionCar", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Configs.cs", 1474).GetAwaiter().GetResult();
		}
		try
		{
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return false;
			}
			if (Main.GetSharedData(vehicle, "IS_POSTAVKA_VEHICLE", defaultValue: false))
			{
				return false;
			}
			string numberPlate = vehicle.NumberPlate;
			int fraction = vehicleLocalData.Fraction;
			FractionData fractionData = Manager.GetFractionData(fraction);
			if (fractionData == null)
			{
				return false;
			}
			if (!fractionData.Vehicles.TryGetValue(numberPlate, out FractionVehicleData value) || value == null)
			{
				return false;
			}
			if (!FractionGarageInterior.ApplyParking(fraction, numberPlate, value))
			{
				return false;
			}
			VehicleStreaming.PersistVehicleMileage(vehicle, flushSql: true);
			string model = value.model;
			bool flag = model.Equals("bcat", StringComparison.OrdinalIgnoreCase) || (fraction == 14 && (model.Equals("titan") || model.Equals("avenger") || model.Equals("avenger2"))) || model.Equals("barracks") || model.Equals("cargobob") || model.Equals("brickade") || model.Equals("youga") || model.Equals("gburrito2") || model.Equals("burrito3") || model.Equals("gburrito") || model.Equals("terbyte") || model.Equals("nspeedo") || model.Equals("hellon") || model.Equals("hellon2") || model.Equals("benson") || model.Equals("bobcarxl") || model.Equals("pounder") || model.Equals("mule") || model.Equals("flatbed") || model.Equals("msprinter") || model.Equals("ram") || model.Equals("g63amg6x6") || model.Equals("f150") || model.Equals("speedo") || model.Equals("contender");
			bool flag2 = model.Equals("youga") || model.Equals("burrito3") || model.Equals("gburrito") || model.Equals("nspeedo") || model.Equals("hellon") || model.Equals("hellon2") || model.Equals("benson") || model.Equals("bobcarxl") || model.Equals("pounder") || model.Equals("mule") || model.Equals("flatbed") || model.Equals("msprinter") || model.Equals("ram") || model.Equals("g63amg6x6") || model.Equals("f150") || model.Equals("speedo") || model.Equals("contender");
			bool num = model.Equals("ambulance") || model.Equals("vapidse") || model.Equals("rumpo2") || model.Equals("emsnspeedo") || model.Equals("emsroamer") || model.Equals("speedo") || model.Equals("contender");
			VehicleSlapperDetectMonitor.BeforeServerMovedVehicle(vehicle);
			vehicle.Position = value.position;
			vehicle.Rotation = value.rotation;
			vehicle.Dimension = value.Dimension;
			if (value.Dimension != 0)
			{
				vehicle.SetSharedData("garageSpawnAnchor", JsonConvert.SerializeObject(new
				{
					x = value.position.X,
					y = value.position.Y,
					z = value.position.Z,
					heading = value.rotation.Z,
					dimension = value.Dimension
				}));
			}
			else if (vehicle.HasSharedData("garageSpawnAnchor"))
			{
				vehicle.ResetSharedData("garageSpawnAnchor");
			}
			vehicleLocalData.MinRank = value.rank;
			VehicleManager.RepairCar(vehicle);
			if (flag)
			{
				vehicleLocalData.CanMats = true;
			}
			if (flag2)
			{
				vehicleLocalData.CanDrugs = true;
			}
			if (num)
			{
				vehicleLocalData.CanMedKits = true;
			}
			vehicle.SetSharedData("MATERIAL_TRANSPORT", MaterialCargoTransfer.IsTransport(vehicle));
			VehicleStreaming.SetVehiclePetrol(vehicle, 100);
			if (isEvacuation)
			{
				vehicleLocalData.ExitTime = DateTime.Now;
			}
			NAPI.Vehicle.SetVehicleNumberPlate(vehicle, numberPlate);
			VehicleStreaming.SetEngineState(vehicle, status: false);
			VehicleManager.FracApplyCustomization(vehicle, fraction);
			vehicle.SetMod(11, 4);
			vehicle.SetMod(18, 1);
			vehicle.SetMod(13, 3);
			vehicle.SetMod(15, 3);
			vehicle.SetMod(12, 4);
			var value2 = new
			{
				fDriveBiasFront = 1f,
				fBrakeBiasFront = 1f,
				fHandBrakeForce = 2f,
				fTractionCurveMax = 4.95f,
				fTractionCurveMin = 4.95f
			};
			var value3 = new
			{
				fLowSpeedTractionLossMult = 0.15f,
				fTractionCurveLateral = 0.05f
			};
			vehicle.SetSharedData("1695009407", JsonConvert.SerializeObject(value2));
			vehicle.SetSharedData("3187124828", JsonConvert.SerializeObject(value3));
			if (vehicle.Exists)
			{
				VehicleSlapperDetectMonitor.AfterServerMovedVehicle(vehicle);
				VehicleSlapperDetectMonitor.ExtendSlapperSilenceNearPosition(vehicle.Position, vehicle.Dimension, 30f, 8.0);
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("RespawnFractionCar Exception: " + ex.ToString());
		}
		return false;
	}

	public static bool IsFractionPolic(int fracid)
	{
		if (fracid == 7 || fracid == 9 || fracid == 18)
		{
			return true;
		}
		return false;
	}
}
