using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GTANetworkAPI;
using GTANetworkMethods;
using NeptuneEvo.Businesses.VehiclePetrol;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class VehicleStreaming : Script
{
	private static readonly nLog Log = new nLog("Core.VehicleSync");

	private static readonly ConcurrentDictionary<string, byte> OffMainStackLogged = new ConcurrentDictionary<string, byte>();

	public static List<ExtVehicle> VehiclesDelele = new List<ExtVehicle>();

	private static void LogOffMainOnce(string api)
	{
		try
		{
			string stackTrace = Environment.StackTrace;
			string key = api + ":" + stackTrace.GetHashCode();
			if (OffMainStackLogged.TryAdd(key, 0))
			{
				Log.Write("off-main " + api + " stack=" + stackTrace);
			}
		}
		catch
		{
		}
	}

	public static void DeleteVehicleData(ExtVehicle vehicle, VehicleAccess vehicleAccess, string? numberPlate = null)
	{
		try
		{
			if (vehicle == null)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData != null)
			{
				numberPlate = vehicleLocalData.NumberPlate;
				if (vehicleLocalData.Access == VehicleAccess.Fraction && Configs.FractionDrones.ContainsKey(vehicleLocalData.Fraction) && Configs.FractionDrones[vehicleLocalData.Fraction].ContainsKey(vehicle))
				{
					Configs.FractionDrones[vehicleLocalData.Fraction].Remove(vehicle);
				}
			}
			if (numberPlate != null)
			{
				NeptuneEvo.VehicleData.LocalData.Repository.Delete(vehicleAccess, numberPlate);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteVehicleData Task Exception: " + ex.ToString());
		}
	}

	public static void DeleteVehicle(ExtVehicle vehicle, Action? action = null)
	{
		if (vehicle != null && !Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				DeleteVehicle(vehicle, action);
			}, "DeleteVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 104);
			return;
		}
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			VehicleWorldSnapshotCache.Unregister(vehicle);
			NeptuneEvo.Fractions.SupplyCombat.Repository.OnPostavkaStatusCleared(vehicle);
			if (!VehiclesDelele.Contains(vehicle))
			{
				VehiclesDelele.Add(vehicle);
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			bool wasCasinoPrize = vehicleLocalData != null && vehicleLocalData.Access == VehicleAccess.Casino && !LuckyWheel.IsReplacingPrizeVehicle;
			if (vehicleLocalData != null)
			{
				PersistVehicleMileage(vehicle, flushSql: true);
				if (vehicleLocalData.Access == VehicleAccess.Personal || vehicleLocalData.Access == VehicleAccess.Garage)
				{
					VehicleManager.PersistResourceCargo(vehicle);
				}
				DeleteVehicleData(vehicle, vehicleLocalData.Access);
			}
			if (wasCasinoPrize && (object)VehicleManager.CasinoVeh == vehicle)
			{
				VehicleManager.CasinoVeh = null;
			}
			Timers.StartOnce(wasCasinoPrize ? 500 : 0, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (VehiclesDelele.Contains(vehicle))
						{
							VehiclesDelele.Remove(vehicle);
						}
						if (vehicle.Exists)
						{
							vehicle.Delete();
						}
						if (wasCasinoPrize)
						{
							LuckyWheel.SpawnPrizeVehicle();
						}
					}
					catch (Exception ex2)
					{
						Timers.Log.Write("DeleteVehicle Task Exception: " + ex2.ToString());
					}
				}, "DeleteVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 135);
			}, isnapitask: true, "DeleteVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 135);
		}
		catch (Exception ex)
		{
			Timers.Log.Write("DeleteVehicle Exception: " + ex.ToString());
		}
	}

	public static ExtVehicle? CreateVehicle(uint model, Vector3 pos, float rot, int color1, int color2, string numberPlate = "", byte alpha = byte.MaxValue, bool locked = false, bool engine = false, uint dimension = 0u, int petrol = 0, int workdriv = -1, bool cm = false, bool cd = false, bool cmk = false, string by = "NONE", VehicleAccess acc = VehicleAccess.None, int fr = -1, int numb = -1, JobsId work = JobsId.None, float dirt = 0f, int minrank = 100)
	{
		uint model2 = model;
		string numberPlate2 = numberPlate;
		if (!Trigger.IsOnMainThread)
		{
			LogOffMainOnce("CreateVehicle");
			return Trigger.RunOnMainThreadAsync(() => CreateVehicle(model2, pos, rot, color1, color2, numberPlate2, alpha, locked, engine, dimension, petrol, workdriv, cm, cd, cmk, by, acc, fr, numb, work, dirt, minrank), "CreateVehicle", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 164).GetAwaiter().GetResult();
		}
		ExtVehicle extVehicle = null;
		try
		{
			uint model3 = model2;
			Vector3 pos2 = pos;
			float rot2 = rot;
			int color3 = color1;
			int color4 = color2;
			string numberPlate3 = numberPlate2;
			byte alpha2 = alpha;
			bool locked2 = locked;
			bool engine2 = engine;
			uint dimension2 = dimension;
			LogSpawnDiagnosticV1("create-before", model, numberPlate);
			ExtVehicle? extVehicle2 = ExtVehicle.CreateExtVehicle(model3, pos2, rot2, color3, color4, numberPlate3, alpha2, locked2, engine2, dimension2);
			LogSpawnDiagnosticV1("create-returned", model, numberPlate);
			extVehicle = extVehicle2;
			if (extVehicle == null || !extVehicle.Exists)
			{
				return null;
			}
			VehicleWorldSnapshotCache.Register(extVehicle);
			DeleteVehicleData(extVehicle, acc, numberPlate2);
			if (acc != VehicleAccess.None && !string.IsNullOrWhiteSpace(numberPlate2))
			{
				NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.GetOrAdd(acc, (VehicleAccess _) => new ConcurrentDictionary<string, ExtVehicle>())[numberPlate2] = extVehicle;
			}
			GTANetworkMethods.Vehicle vehicle = NAPI.Vehicle;
			NetHandle vehicle2 = extVehicle;
			string plate = numberPlate2;
			LogSpawnDiagnosticV1("plate-before", model, numberPlate);
			vehicle.SetVehicleNumberPlate(vehicle2, plate);
			LogSpawnDiagnosticV1("plate-queued", model, numberPlate);
			Trigger.Dimension(extVehicle, dimension);
			if (petrol <= 0)
			{
				petrol = 0;
			}
			VehicleManager.VehicleTank.TryGetValue(extVehicle.Class, out var value);
			int num = ((value > 0) ? value : 110);
			if (petrol == 9999 && value > 0)
			{
				petrol = value;
			}
			if (petrol > num)
			{
				petrol = num;
			}
			int resourceIron = 0;
			int resourceSand = 0;
			int resourceWood = 0;
			int resourceChips = 0;
			int num2 = 0;
			if (!string.IsNullOrWhiteSpace(numberPlate2))
			{
				if (acc == VehicleAccess.Personal || acc == VehicleAccess.Garage)
				{
					NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(numberPlate2);
					if (vehicleToNumber != null)
					{
						resourceIron = vehicleToNumber.ResourceIron;
						resourceSand = vehicleToNumber.ResourceSand;
						resourceWood = vehicleToNumber.ResourceWood;
						resourceChips = vehicleToNumber.ResourceChips;
						num2 = vehicleToNumber.Mileage;
					}
				}
				else if (acc == VehicleAccess.Organization || acc == VehicleAccess.OrganizationGarage)
				{
					OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(fr);
					if (organizationData != null && organizationData.Vehicles.TryGetValue(numberPlate2, out OrganizationVehicleData value2) && value2 != null)
					{
						num2 = value2.mileage;
					}
				}
				else if (acc == VehicleAccess.Fraction)
				{
					FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(fr);
					if (fractionData != null && fractionData.Vehicles.TryGetValue(numberPlate2, out FractionVehicleData value3) && value3 != null)
					{
						num2 = value3.mileage;
					}
				}
			}
			extVehicle.SetVehicleLocalData(new VehicleLocalData
			{
				Petrol = petrol,
				Class = extVehicle.Class,
				WorkDriver = workdriv,
				CanMats = cm,
				CanDrugs = cd,
				CanMedKits = cmk,
				By = by,
				Access = acc,
				NumberPlate = numberPlate2,
				Fraction = fr,
				MinRank = minrank,
				BagInUse = false,
				Number = numb,
				MaxPetrol = num,
				WorkId = work,
				ExitTime = DateTime.Now,
				ResourceIron = resourceIron,
				ResourceSand = resourceSand,
				ResourceWood = resourceWood,
				ResourceChips = resourceChips,
				Mileage = num2,
				Centimeters = 0u
			});
			extVehicle.SetSharedData("SIRENSOUND", false);
			extVehicle.SetSharedData("vehradio", 255);
			extVehicle.SetSharedData("PETROL", petrol);
			extVehicle.SetSharedData("MAX_PETROL", num);
			extVehicle.SetSharedData("FUEL_TYPE", Controller.GetValidPetrol(extVehicle).ToString());
			extVehicle.SetSharedData("MILEAGE", (double)num2);
			extVehicle.SetSharedData("fraction", (acc == VehicleAccess.Fraction) ? fr : 0);
			extVehicle.SetSharedData("MATERIAL_TRANSPORT", MaterialCargoTransfer.IsTransport(extVehicle));
			extVehicle.SetSharedData("vAccess", (int)acc);
			if (acc == VehicleAccess.Garage || acc == VehicleAccess.OrganizationGarage || (acc == VehicleAccess.Fraction && dimension != 0 && dimension == NeptuneEvo.Fractions.Manager.GetFractionGarageDimension(fr) && NeptuneEvo.Fractions.Manager.GetFractionGarageLayout(fr) != null))
			{
				extVehicle.SetSharedData("garageSpawnAnchor", JsonConvert.SerializeObject(new
				{
					x = pos.X,
					y = pos.Y,
					z = pos.Z,
					heading = rot,
					dimension = dimension
				}));
			}
			int num3 = 0;
			int num4 = 0;
			if ((acc == VehicleAccess.Personal || acc == VehicleAccess.Garage) && !string.IsNullOrWhiteSpace(numberPlate2))
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(numberPlate2);
				if (vehicleToNumber2 != null)
				{
					num3 = vehicleToNumber2.OwnerUuid;
				}
			}
			if (acc == VehicleAccess.Organization || acc == VehicleAccess.OrganizationGarage)
			{
				num4 = fr;
			}
			extVehicle.SetSharedData("vOwner", num3);
			extVehicle.SetSharedData("vOrg", num4);
			extVehicle.SetVehicleLocalStateData(new VehicleLocalStateData());
			SetLockStatus(extVehicle, locked);
			SetEngineState(extVehicle, engine);
			SetVehicleDirt(extVehicle, dirt);
			return extVehicle;
		}
		catch (Exception ex)
		{
			Log.Write("CreateVehicle #2 Exception: " + ex.ToString());
			try
			{
				if (extVehicle != null)
				{
					DeleteVehicleData(extVehicle, acc, numberPlate2);
					if (extVehicle.Exists)
					{
						DeleteVehicle(extVehicle);
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"CreateVehicle rollback Exception: {arg}");
			}
			return null;
		}
	}

	public static int SetVehiclePetrol(ExtVehicle veh, int petrol)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return 0;
			}
			VehicleLocalData vehicleLocalData = veh.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return 0;
			}
			int value = vehicleLocalData.MaxPetrol;
			if (value <= 0)
			{
				if (!VehicleManager.VehicleTank.TryGetValue(veh.Class, out value) || value <= 0)
				{
					value = 110;
				}
				vehicleLocalData.MaxPetrol = value;
				veh.SetSharedData("MAX_PETROL", value);
			}
			if (petrol < 0)
			{
				petrol = 0;
			}
			if (petrol > value)
			{
				petrol = value;
			}
			vehicleLocalData.Petrol = petrol;
			veh.SetSharedData("PETROL", petrol);
			return petrol;
		}
		catch (Exception ex)
		{
			Log.Write("SetVehiclePetrol Exception: " + ex.ToString());
			return 0;
		}
	}

	[ServerEvent(Event.PlayerEnterVehicle)]
	public void VehStreamEnter(ExtPlayer player, GTANetworkAPI.Vehicle vehicle, sbyte seat)
	{
		try
		{
			if (player == null || vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (!(extVehicle == null) && extVehicle.Exists && player.GetSessionData() != null)
			{
				VehicleLocalStateData vehicleLocalStateData = extVehicle.GetVehicleLocalStateData();
				if (vehicleLocalStateData != null && vehicleLocalStateData.Locked)
				{
					VehicleManager.WarpPlayerOutOfVehicle(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("VehStreamEnter Exception: " + ex.ToString());
		}
	}

	public static void SetDoorState(ExtVehicle vehicle, DoorId door, DoorState state)
	{
		try
		{
			if (!(vehicle == null) && vehicle.Exists)
			{
				VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
				if (vehicleLocalStateData != null)
				{
					vehicleLocalStateData.Door[(int)door] = (int)state;
					ClientEvents.client_vehicle_doorInRange(vehicle.Position, 250f, vehicle, (int)door, (int)state);
					vehicle.SetSharedData("vDoor", JsonConvert.SerializeObject(vehicleLocalStateData.Door));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetDoorState Exception: " + ex.ToString());
		}
	}

	public static DoorState GetDoorState(ExtVehicle vehicle, DoorId door)
	{
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return DoorState.DoorClosed;
			}
			return (DoorState)(vehicle.GetVehicleLocalStateData()?.Door[(int)door] ?? 0);
		}
		catch (Exception ex)
		{
			Log.Write("GetDoorState Exception: " + ex.ToString());
			return DoorState.DoorClosed;
		}
	}

	public static void SetEngineState(ExtVehicle vehicle, bool status)
	{
		if (Trigger.IsOnMainThread)
		{
			Apply();
		}
		else
		{
			Trigger.SetMainTask(Apply, "SetEngineState", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 443);
		}
		void Apply()
		{
			try
			{
				if (!(vehicle == null) && vehicle.Exists)
				{
					VehicleLocalStateData vehicleLocalStateData = vehicle.GetVehicleLocalStateData();
					if (vehicleLocalStateData != null)
					{
						vehicle.EngineStatus = status;
						vehicleLocalStateData.Engine = status;
						vehicleLocalStateData.RightIL = false;
						vehicleLocalStateData.LeftIL = false;
						vehicle.SetSharedData("vEngine", Convert.ToInt32(status));
						vehicle.SetSharedData("vIL", "0|0");
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("SetEngineState Task Exception: " + ex.ToString());
			}
		}
	}

	public static bool GetEngineState(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return false;
			}
			return veh.GetVehicleLocalStateData()?.Engine ?? false;
		}
		catch (Exception ex)
		{
			Log.Write("GetEngineState Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool GetVehicleIndicatorLights(ExtVehicle veh, bool light)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return false;
			}
			VehicleLocalStateData vehicleLocalStateData = veh.GetVehicleLocalStateData();
			if (vehicleLocalStateData != null)
			{
				if (!light)
				{
					return vehicleLocalStateData.RightIL;
				}
				return vehicleLocalStateData.LeftIL;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleIndicatorLights Exception: " + ex.ToString());
			return false;
		}
	}

	public static void SetLockStatus(ExtVehicle veh, bool status)
	{
		if (!Trigger.IsOnMainThread)
		{
			LogOffMainOnce("SetLockStatus");
			Trigger.RunOnMainThreadAsync(() =>
			{
				SetLockStatus(veh, status);
			}, "SetLockStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\VehicleSync.cs", 489).GetAwaiter().GetResult();
			return;
		}
		try
		{
			if (!(veh == null) && veh.Exists)
			{
				VehicleLocalStateData vehicleLocalStateData = veh.GetVehicleLocalStateData();
				if (vehicleLocalStateData != null)
				{
					vehicleLocalStateData.Locked = status;
					veh.Locked = status;
					veh.SetSharedData("vLock", Convert.ToInt32(status));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetLockStatus Exception: " + ex.ToString());
		}
	}

	public static bool GetLockState(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return false;
			}
			return veh.GetVehicleLocalStateData()?.Locked ?? false;
		}
		catch (Exception ex)
		{
			Log.Write("GetLockState Exception: " + ex.ToString());
			return false;
		}
	}

	public static void PersistVehicleMileage(ExtVehicle vehicle, bool flushSql = false)
	{
		try
		{
			if (vehicle == null || !vehicle.Exists)
			{
				return;
			}
			VehicleLocalData vehicleLocalData = vehicle.GetVehicleLocalData();
			if (vehicleLocalData == null)
			{
				return;
			}
			string numberPlate = vehicleLocalData.NumberPlate;
			if (string.IsNullOrWhiteSpace(numberPlate))
			{
				return;
			}
			ExtVehicle vehicleToNumber = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(vehicleLocalData.Access, numberPlate);
			if (vehicleToNumber != null && (object)vehicleToNumber != vehicle)
			{
				return;
			}
			int mileage = vehicleLocalData.Mileage;
			if (mileage < 0)
			{
				return;
			}
			if (vehicleLocalData.Access == VehicleAccess.Personal || vehicleLocalData.Access == VehicleAccess.Garage)
			{
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber2 = VehicleManager.GetVehicleToNumber(numberPlate);
				if (vehicleToNumber2 == null || string.IsNullOrWhiteSpace(vehicleToNumber2.Model))
				{
					return;
				}
				mileage = (vehicleToNumber2.Mileage = Math.Max(vehicleToNumber2.Mileage, mileage));
				if (flushSql)
				{
					int sqlId = vehicleToNumber2.SqlId;
					if (sqlId > 0)
					{
						LatestSqlWrites.Put($"veh_mileage:{sqlId}", "UPDATE `vehicles` SET `mileage`=GREATEST(`mileage`, @mileage) WHERE `auto_id`=@id AND `owner_uuid`=@owner AND `number`=@number AND `model`=@model", ("@id", sqlId), ("@owner", vehicleToNumber2.OwnerUuid), ("@number", numberPlate), ("@model", vehicleToNumber2.Model), ("@mileage", mileage));
					}
				}
			}
			else if (vehicleLocalData.Access == VehicleAccess.Organization || vehicleLocalData.Access == VehicleAccess.OrganizationGarage)
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(vehicleLocalData.Fraction);
				if (organizationData != null && organizationData.Vehicles.TryGetValue(numberPlate, out OrganizationVehicleData value) && value != null)
				{
					mileage = (value.mileage = Math.Max(value.mileage, mileage));
					if (flushSql)
					{
						int fraction = vehicleLocalData.Fraction;
						LatestSqlWrites.Put($"org_veh_mileage:{fraction}:{numberPlate}", "UPDATE `orgvehicles` SET `mileage`=GREATEST(`mileage`, @mileage) WHERE `organization`=@organization AND `number`=@number AND `owner_uuid`=@owner AND `model`=@model", ("@organization", fraction), ("@number", numberPlate), ("@owner", value.ownerUuid), ("@model", value.model), ("@mileage", mileage));
					}
				}
			}
			else
			{
				if (vehicleLocalData.Access != VehicleAccess.Fraction)
				{
					return;
				}
				FractionData fractionData = NeptuneEvo.Fractions.Manager.GetFractionData(vehicleLocalData.Fraction);
				if (fractionData != null && fractionData.Vehicles.TryGetValue(numberPlate, out FractionVehicleData value2) && value2 != null)
				{
					mileage = (value2.mileage = Math.Max(value2.mileage, mileage));
					if (flushSql)
					{
						int fraction2 = vehicleLocalData.Fraction;
						LatestSqlWrites.Put($"fraction_veh_mileage:{fraction2}:{numberPlate}", "UPDATE `fractionvehicles` SET `mileage`=GREATEST(`mileage`, @mileage) WHERE `fraction`=@fraction AND `number`=@number AND `model`=@model", ("@fraction", fraction2), ("@number", numberPlate), ("@model", value2.model), ("@mileage", mileage));
					}
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"PersistVehicleMileage Exception: {arg}");
		}
	}

	[CustomEvent("server.vehicle.updateMileage")]
	public void UpdateMileage(ExtPlayer player, int vehicleId, int centimeters)
	{
		if (!InboundArgs.server_vehicle_updateMileageArgs.TryParse(new object[2] { vehicleId, centimeters }, out var dto, out var _))
		{
			return;
		}
		vehicleId = dto.A0;
		centimeters = dto.A1;
		if (player == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || centimeters <= 0 || centimeters > 300000)
		{
			return;
		}
		ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
		if (extVehicle == null || !extVehicle.Exists)
		{
			return;
		}
		VehicleLocalData vehicleLocalData = extVehicle.GetVehicleLocalData();
		if (vehicleLocalData != null && extVehicle.Value == vehicleId)
		{
			vehicleLocalData.Centimeters += (uint)centimeters;
			int num = 0;
			while (vehicleLocalData.Centimeters >= 100000 && num < 3)
			{
				vehicleLocalData.Mileage++;
				vehicleLocalData.Centimeters -= 100000u;
				num++;
			}
			PersistVehicleMileage(extVehicle);
			extVehicle.SetSharedData("MILEAGE", (double)vehicleLocalData.Mileage + (double)vehicleLocalData.Centimeters / 100000.0);
			if (vehicleLocalData.WorkId == JobsId.Taxi && characterData.UUID == vehicleLocalData.WorkDriver)
			{
				NeptuneEvo.Players.Phone.Taxi.Orders.Repository.TaxiPayFromServerPosition(player);
			}
		}
	}

	[CustomEvent("VehStream_RadioChange")]
	public void VehStreamRadioChange(ExtPlayer player, short index)
	{
		if (!InboundArgs.VehStream_RadioChangeArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			return;
		}
		index = (short)dto.A0;
		try
		{
			if (!player.IsCharacterData() || !player.IsInVehicle)
			{
				return;
			}
			GTANetworkAPI.Vehicle vehicle = player.Vehicle;
			if (!(vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
				if (!(extVehicle == null) && extVehicle.Exists)
				{
					NAPI.Data.SetEntitySharedData(vehicle, "vehradio", index);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("VehStreamRadioChange Exception: " + ex.ToString());
		}
	}

	[CustomEvent("VehStream_SetVehicleDirt")]
	public void SetVehicleDirtLevel(ExtPlayer player, ExtVehicle vehicle, float dirt)
	{
		if (!InboundArgs.VehStream_SetVehicleDirtArgs.TryParse(new object[2] { vehicle, dirt }, out var dto, out var _))
		{
			return;
		}
		vehicle = (ExtVehicle)dto.A0;
		dirt = dto.A1;
		try
		{
			if (player.IsCharacterData() && !(vehicle == null) && vehicle.Exists && player.IsInVehicle && !(player.Vehicle == null) && ExtVehicle.FromVehicle(player.Vehicle)?.Value == vehicle.Value && !float.IsNaN(dirt) && !float.IsInfinity(dirt))
			{
				SetVehicleDirt(vehicle, Math.Clamp(dirt, 0f, 15f));
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetVehicleDirtLevel Exception: " + ex.ToString());
		}
	}

	[CustomEvent("VehStream_SetIndicatorLightsData")]
	public void VehStreamSetIndicatorLightsData(ExtPlayer player, ExtVehicle veh, bool isLeft, bool isRight)
	{
		if (!InboundArgs.VehStream_SetIndicatorLightsDataArgs.TryParse(new object[3] { veh, isLeft, isRight }, out var dto, out var _))
		{
			return;
		}
		veh = (ExtVehicle)dto.A0;
		isLeft = dto.A1;
		isRight = dto.A2;
		try
		{
			if (!player.IsCharacterData() || veh == null || !veh.Exists)
			{
				return;
			}
			VehicleLocalStateData vehicleLocalStateData = veh.GetVehicleLocalStateData();
			if (vehicleLocalStateData == null || !vehicleLocalStateData.Engine)
			{
				return;
			}
			if (isRight && !isLeft)
			{
				vehicleLocalStateData.RightIL = !vehicleLocalStateData.RightIL;
				vehicleLocalStateData.LeftIL = false;
			}
			else if (isLeft && !isRight)
			{
				vehicleLocalStateData.LeftIL = !vehicleLocalStateData.LeftIL;
				vehicleLocalStateData.RightIL = false;
			}
			else if (isLeft & isRight)
			{
				if (vehicleLocalStateData.RightIL && vehicleLocalStateData.LeftIL)
				{
					vehicleLocalStateData.RightIL = false;
					vehicleLocalStateData.LeftIL = false;
				}
				else
				{
					vehicleLocalStateData.RightIL = true;
					vehicleLocalStateData.LeftIL = true;
				}
			}
			veh.SetSharedData("vIL", $"{Convert.ToInt32(vehicleLocalStateData.RightIL)}|{Convert.ToInt32(vehicleLocalStateData.LeftIL)}");
		}
		catch (Exception ex)
		{
			Log.Write("VehStreamSetIndicatorLightsData Exception: " + ex.ToString());
		}
	}

	[Command("setvehdirt")]
	public static void setvehdirt(ExtPlayer player, float dirt)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "setvehdirt") && !(player.Vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null))
				{
					SetVehicleDirt(extVehicle, dirt);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("setvehdirt Exception: " + ex.ToString());
		}
	}

	public static void SetVehicleDirt(ExtVehicle veh, float dirt)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return;
			}
			VehicleLocalStateData vehicleLocalStateData = veh.GetVehicleLocalStateData();
			if (vehicleLocalStateData != null)
			{
				vehicleLocalStateData.Dirt = dirt;
				NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(veh.NumberPlate);
				if (vehicleToNumber != null)
				{
					vehicleToNumber.Dirt = dirt;
				}
				veh.SetSharedData("vDirt", dirt);
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetVehicleDirt Exception: " + ex.ToString());
		}
	}

	public static float GetVehicleDirt(ExtVehicle veh)
	{
		try
		{
			if (veh == null)
			{
				return 0f;
			}
			return veh.GetVehicleLocalStateData()?.Dirt ?? 0f;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleDirt Exception: " + ex.ToString());
			return 0f;
		}
	}

	public static bool GetVehicleBulletproofTyres(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return false;
			}
			return veh.BulletproofTyres;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleBulletproofTyres Exception: " + ex.ToString());
			return false;
		}
	}

	public static Color GetVehicleTyreSmokeColor(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return new Color(255, 255, 255);
			}
			return veh.GetVehicleLocalStateData()?.TyreSmokeColor ?? new Color(255, 255, 255);
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleTyreSmokeColor Exception: " + ex.ToString());
			return new Color(255, 255, 255);
		}
	}

	public static float GetVehicleEnginePowerMultiplier(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return 1f;
			}
			return veh.GetVehicleLocalStateData()?.EnginePowerMultiplier ?? 1f;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleEnginePowerMultiplier Exception: " + ex.ToString());
			return 1f;
		}
	}

	public static float GetVehicleEngineTorqueMultiplier(ExtVehicle veh)
	{
		try
		{
			if (veh == null || !veh.Exists)
			{
				return 1f;
			}
			return veh.GetVehicleLocalStateData()?.EngineTorqueMultiplier ?? 1f;
		}
		catch (Exception ex)
		{
			Log.Write("GetVehicleEngineTorqueMultiplier Exception: " + ex.ToString());
			return 1f;
		}
	}

	private static void LogSpawnDiagnosticV1(string stage, uint model, string plate)
	{
		if (model == 970598228 || model == 3078201489u || model == 2629032570u || model == 488929743)
		{
			Console.WriteLine($"[VEH-SPAWN] {stage} model={model} plate=[{plate}]");
		}
	}
}
