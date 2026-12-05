using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Cars;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.Houses;

public class House
{
	private long furnitureGeneration;

	private HouseFurniture[]? furnitureLoad;

	private int furnitureOffset;

	private readonly Queue<IEnumerator<KeyValuePair<int, int>>> furnitureRetired = new Queue<IEnumerator<KeyValuePair<int, int>>>();

	private string? furnitureTimer;

	private bool furnitureHydrating;

	private bool furnitureHydrationRequested;

	[JsonIgnore]
	public ExtBlip? blip;

	[JsonIgnore]
	private ExtTextLabel? label;

	[JsonIgnore]
	private ExtColShape? shape;

	[JsonIgnore]
	private ExtColShape? intshape;

	[JsonIgnore]
	private ExtMarker? intmarker;

	[JsonIgnore]
	private Dictionary<int, int> Objects = new Dictionary<int, int>();

	[JsonIgnore]
	private List<ExtPlayer> PlayersInside = new List<ExtPlayer>();

	[JsonIgnore]
	public bool Healkit;

	[JsonIgnore]
	private ExtColShape? Healkitshape;

	[JsonIgnore]
	private ExtMarker? Healkitmarker;

	[JsonIgnore]
	private ExtTextLabel? Healkitlabel;

	[JsonIgnore]
	public DateTime HealkitTime = DateTime.MinValue;

	[JsonIgnore]
	public bool Alarm;

	[JsonIgnore]
	public bool PersonalMechanic;

	[JsonIgnore]
	public DateTime PersonalMechanicLastPay = DateTime.MinValue;

	[JsonIgnore]
	public int[] LockAngles = new int[5];

	[JsonIgnore]
	public byte ItemsGot = 5;

	[JsonIgnore]
	public DateTime HijackTime = DateTime.MinValue;

	[JsonIgnore]
	public DateTime Removedall = DateTime.MinValue;

	[JsonIgnore]
	private static readonly nLog Log = new nLog("Houses.HouseManager");

	[JsonIgnore]
	private bool _isSave;

	public int ID { get; }

	public int OwnerUuid { get; private set; }

	public string Owner { get; private set; }

	public bool IsOwned => OwnerUuid > 0;

	public int Type { get; private set; }

	public Vector3 Position { get; }

	public long Price { get; set; }

	public bool Locked { get; private set; }

	[JsonIgnore]
	public string OpenInterface { get; set; } = string.Empty;

	public int GarageID { get; set; }

	private int PersistedGarageId
	{
		get
		{
			if (GarageID != 0)
			{
				return GarageID;
			}
			if (ID != 0)
			{
				return -ID;
			}
			return int.MinValue;
		}
	}

	public int BankID { get; set; }

	public Dictionary<int, ResidentData> Roommates { get; set; } = new Dictionary<int, ResidentData>();

	[JsonIgnore]
	public int Dimension { get; set; }

	[JsonIgnore]
	public bool IsSave
	{
		get
		{
			return _isSave;
		}
		set
		{
			_isSave = value;
			if (value)
			{
				HouseManager.DirtyHouses[ID] = this;
			}
			else
			{
				HouseManager.DirtyHouses.TryRemove(ID, out House _);
			}
		}
	}

	[JsonIgnore]
	public bool IsFurnitureSave { get; set; }

	private ExtColShape? _storageColShape { get; set; }

	private Marker? _storageMarker { get; set; }

	private TextLabel? _storageTextLabel { get; set; }

	private ExtColShape? _craftColShape { get; set; }

	private Marker? _craftMarker { get; set; }

	private TextLabel? _craftTextLabel { get; set; }

	private Blip? _organizationBlip { get; set; }

	private void QueueFurnitureLoad()
	{
		Trigger.SetMainTask(() =>
		{
			if (!FurnitureManager.HouseFurnitures.TryGetValue(ID, out Dictionary<int, HouseFurniture> value))
			{
				furnitureHydrationRequested = true;
				if (!furnitureHydrating)
				{
					furnitureHydrating = true;
					if (Trigger.SetDefaultTask((CancellationToken ct) =>
					{
						try
						{
							FurnitureManager.EnsureHouseFurniture(ID);
						}
						finally
						{
							Trigger.SetMainTask(() =>
							{
								furnitureHydrating = false;
								if (furnitureHydrationRequested)
								{
									QueueFurnitureLoad();
								}
							}, "QueueFurnitureLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\House.FurnitureBatch.cs", 31);
						}
						return Task.CompletedTask;
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueFurnitureLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\House.FurnitureBatch.cs", 28) != TaskQueueAdmitResult.Accepted)
					{
						furnitureHydrating = false;
						Log.Write($"Furniture load rejected house={ID}", nLog.Type.Warn);
					}
				}
			}
			else
			{
				furnitureHydrationRequested = false;
				furnitureLoad = value.Values.ToArray();
				furnitureOffset = 0;
				StartFurnitureTimer();
			}
		}, "QueueFurnitureLoad", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\House.FurnitureBatch.cs", 21);
	}

	private void QueueFurnitureDestroy()
	{
		Trigger.SetMainTask(() =>
		{
			furnitureGeneration++;
			furnitureHydrationRequested = false;
			furnitureLoad = null;
			furnitureOffset = 0;
			Dictionary<int, int> objects = Objects;
			Objects = new Dictionary<int, int>();
			if (objects.Count > 0)
			{
				furnitureRetired.Enqueue(objects.GetEnumerator());
			}
			StartFurnitureTimer();
		}, "QueueFurnitureDestroy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\House.FurnitureBatch.cs", 45);
	}

	private void StartFurnitureTimer()
	{
		if (furnitureTimer == null)
		{
			furnitureTimer = Timers.Start("houseFurniture:" + ID, 50, FurnitureTick, isnapitask: true);
		}
	}

	private void FurnitureTick()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		for (int i = 0; i < 12; i++)
		{
			if (stopwatch.ElapsedMilliseconds >= 2)
			{
				break;
			}
			if (furnitureRetired.Count > 0)
			{
				IEnumerator<KeyValuePair<int, int>> enumerator = furnitureRetired.Peek();
				if (!enumerator.MoveNext())
				{
					enumerator.Dispose();
					furnitureRetired.Dequeue();
					continue;
				}
				KeyValuePair<int, int> current = enumerator.Current;
				if (!Objects.ContainsKey(current.Key))
				{
					Selecting.ObjData objData = Selecting.FindObjectByID(current.Key);
					Selecting.Objects.TryRemove(current.Key, out Selecting.ObjData _);
					if (objData?.entity != null && objData.entity.Exists)
					{
						objData.entity.Delete();
					}
				}
				continue;
			}
			if (furnitureLoad != null && furnitureOffset < furnitureLoad.Length)
			{
				HouseFurniture houseFurniture = furnitureLoad[furnitureOffset++];
				if (FurnitureManager.HouseFurnitures.TryGetValue(ID, out Dictionary<int, HouseFurniture> value2) && value2.TryGetValue(houseFurniture.Id, out var value3) && value3 == houseFurniture && value3.IsSet && !Objects.Values.Contains(value3.Id))
				{
					CreateFurniture(value3);
				}
				continue;
			}
			furnitureLoad = null;
			if (furnitureTimer != null)
			{
				Timers.Stop(furnitureTimer);
			}
			furnitureTimer = null;
			break;
		}
	}

	public void UpdateFurniture(HouseFurniture furniture)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (FurnitureManager.HouseFurnitures.TryGetValue(ID, out Dictionary<int, HouseFurniture> value) && value.TryGetValue(furniture.Id, out var current) && current == furniture && current.IsSet && !(current.Position == null) && !(current.Rotation == null))
				{
					KeyValuePair<int, int> keyValuePair = Objects.FirstOrDefault((KeyValuePair<int, int> pair) => pair.Value == current.Id);
					if (Objects.TryGetValue(keyValuePair.Key, out var value2) && value2 == current.Id)
					{
						GTANetworkAPI.Object obj = Selecting.FindObjectByID(keyValuePair.Key)?.entity;
						if ((object)obj != null && obj.Exists)
						{
							obj.Position = current.Position;
							obj.Rotation = current.Rotation;
							return;
						}
						Selecting.Objects.TryRemove(keyValuePair.Key, out Selecting.ObjData _);
						Objects.Remove(keyValuePair.Key);
					}
					CreateFurniture(current);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"UpdateFurniture house={ID} furniture={furniture.Id}: {arg}", nLog.Type.Error);
			}
		}, "UpdateFurniture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\House.FurnitureProjection.cs", 12);
	}

	public House(int id, string owner, int ownerUuid, int type, Vector3 position, long price, bool locked, int garageID, int bank, Dictionary<int, ResidentData> roommates, int dimensionID, bool healkit, bool alarm, bool personalMechanic = false, DateTime personalMechanicLastPay = default(DateTime))
	{
		ID = id;
		OwnerUuid = ownerUuid;
		Owner = owner;
		Type = type;
		Position = position;
		Price = price;
		Locked = locked;
		GarageID = garageID;
		BankID = bank;
		Roommates = roommates;
		Dimension = dimensionID;
		Healkit = healkit;
		Alarm = alarm;
		PersonalMechanic = personalMechanic;
		PersonalMechanicLastPay = personalMechanicLastPay;
		for (int i = 0; i < 5; i++)
		{
			LockAngles[i] = ThreadSafeRandom.Next(10, 351);
		}
	}

	public void SpawnWorldEntities(bool createInterior = true)
	{
		if (!Trigger.IsOnMainThread)
		{
			bool create = createInterior;
			Trigger.SetMainTaskCoalesced($"house-spawn:{ID}", () =>
			{
				SpawnWorldEntities(create);
			}, "SpawnWorldEntities", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 190);
			return;
		}
		if (shape == null || !shape.Exists)
		{
			shape = CustomColShape.CreateCylinderColShape(Position, 1f, 2f, 0u, ColShapeEnums.EnterHouse, ID);
		}
		if (label == null || !Main.SafeEntityExists(label))
		{
			label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16($"Недвижимость {ID}"), Position + new Vector3(0.0, 0.0, 1.5), 5f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
		}
		UpdateLabel();
		UpdateColShapeHealkit();
		UpdateGarage();
		if (createInterior && Type != 7)
		{
			CreateInterior();
		}
	}

	public void CreateOrganizationPlaces()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTaskCoalesced($"house-org:{ID}", () =>
			{
				CreateOrganizationPlaces();
			}, "CreateOrganizationPlaces", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 221);
			return;
		}
		try
		{
			OrganizationData organizationDataByHouseId = Manager.GetOrganizationDataByHouseId(ID);
			if (organizationDataByHouseId == null)
			{
				DestroyOrganizationPlaces();
				return;
			}
			if (!IsOwned)
			{
				DestroyOrganizationPlaces();
				return;
			}
			if (Type < 0 || Type >= HouseManager.HouseTypeList.Count)
			{
				DestroyOrganizationPlaces();
				return;
			}
			HouseType houseType = HouseManager.HouseTypeList[Type];
			if (houseType == null)
			{
				DestroyOrganizationPlaces();
				return;
			}
			DestroyOrganizationPlaces();
			if (houseType.Name == "Семейный особняк" || Type == 11)
			{
				_organizationBlip = NAPI.Blip.CreateBlip(181, Position, 1f, 4, organizationDataByHouseId.Name, byte.MaxValue, 0f, shortRange: true, 0, 0u);
			}
			if ((object)houseType.CraftPosition != null && (object)houseType.StoragePosition != null)
			{
				_storageColShape = CustomColShape.CreateCylinderColShape(houseType.StoragePosition, 2f, 2f, (uint)Dimension, ColShapeEnums.Organizations, 2);
				_storageMarker = NAPI.Marker.CreateMarker(MarkerType.VerticalCylinder, houseType.StoragePosition, new Vector3(), new Vector3(), 0.8f, new Color(252, 3, 82, 200), bobUpAndDown: false, (uint)Dimension);
				_storageTextLabel = NAPI.TextLabel.CreateTextLabel("Склад", houseType.StoragePosition + new Vector3(0f, 0f, 1f), 10f, 5f, 4, new Color(255, 255, 255), entitySeethrough: false, (uint)Dimension);
				_craftColShape = CustomColShape.CreateCylinderColShape(houseType.CraftPosition, 1.5f, 2f, (uint)Dimension, ColShapeEnums.FractionQuickSets, -organizationDataByHouseId.Id);
				_craftMarker = NAPI.Marker.CreateMarker(MarkerType.VerticalCylinder, houseType.CraftPosition, new Vector3(), new Vector3(), 0.8f, new Color(77, 123, 255, 200), bobUpAndDown: false, (uint)Dimension);
				_craftTextLabel = NAPI.TextLabel.CreateTextLabel("Быстрые наборы", houseType.CraftPosition + new Vector3(0f, 0f, 1f), 10f, 5f, 4, new Color(255, 255, 255), entitySeethrough: false, (uint)Dimension);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateOrganizationPlaces: " + ex.ToString());
		}
	}

	public void DestroyOrganizationPlaces()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTaskCoalesced($"house-org:{ID}", () =>
			{
				DestroyOrganizationPlaces();
			}, "DestroyOrganizationPlaces", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 281);
			return;
		}
		try
		{
			if (_storageColShape != null)
			{
				CustomColShape.DeleteColShape(_storageColShape);
				_storageColShape = null;
			}
			if (_storageMarker != null)
			{
				_storageMarker.Delete();
				_storageMarker = null;
			}
			if (_storageTextLabel != null)
			{
				_storageTextLabel.Delete();
				_storageTextLabel = null;
			}
			if (_craftColShape != null)
			{
				CustomColShape.DeleteColShape(_craftColShape);
				_craftColShape = null;
			}
			if (_craftMarker != null)
			{
				_craftMarker.Delete();
				_craftMarker = null;
			}
			if (_craftTextLabel != null)
			{
				_craftTextLabel.Delete();
				_craftTextLabel = null;
			}
			if (_organizationBlip != null)
			{
				if (_organizationBlip.Exists)
				{
					_organizationBlip.Delete();
				}
				_organizationBlip = null;
			}
		}
		catch (Exception ex)
		{
			Log.Write("DestroyOrganizationPlaces: " + ex.ToString());
		}
	}

	public void SyncOrganizationBlip(OrganizationData organizationData)
	{
		try
		{
			if (!(_organizationBlip == null) && _organizationBlip.Exists && organizationData != null)
			{
				_organizationBlip.Name = organizationData.Name ?? "";
			}
		}
		catch (Exception ex)
		{
			Log.Write("SyncOrganizationBlip: " + ex.ToString());
		}
	}

	public List<int> GetResidentUuids()
	{
		List<int> list = Roommates.Keys.ToList();
		if (OwnerUuid > 0)
		{
			list.Add(OwnerUuid);
		}
		return list;
	}

	public List<string> GetResidentNames()
	{
		List<string> list = new List<string>();
		foreach (int key in Roommates.Keys)
		{
			if (Main.PlayerNames.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
			{
				list.Add(value);
			}
		}
		if (!string.IsNullOrEmpty(Owner))
		{
			list.Add(Owner);
		}
		return list;
	}

	public List<string> GetVehiclesCarNumber()
	{
		return VehicleManager.GetVehiclesForHouse(ID, GetResidentUuids());
	}

	public List<string> GetVehiclesCarAndAirNumber()
	{
		return VehicleManager.GetVehiclesForHouseAndAir(ID, GetResidentUuids());
	}

	public Garage? GetGarageData()
	{
		if (GarageManager.Garages.ContainsKey(GarageID))
		{
			return GarageManager.Garages[GarageID];
		}
		return null;
	}

	public void ScheduleCoalescedVisualUpdate()
	{
		int houseId = ID;
		Trigger.SetMainTaskCoalesced($"house-upd:{houseId}", () =>
		{
			if (HouseManager.HousesById.TryGetValue(houseId, out House value))
			{
				value.ApplyLabelOnMain();
				value.ApplyHealkitOnMain();
			}
		}, "ScheduleCoalescedVisualUpdate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 383);
	}

	public void UpdateColShapeHealkit()
	{
		if (!Trigger.IsOnMainThread)
		{
			ScheduleCoalescedVisualUpdate();
		}
		else
		{
			ApplyHealkitOnMain();
		}
	}

	private void ApplyHealkitOnMain()
	{
		try
		{
			if (Type == 7)
			{
				return;
			}
			if (Healkit)
			{
				if (!(Healkitshape != null) && HouseManager.HouseHealkitPos.Count() > Type)
				{
					Healkitmarker = (ExtMarker)NAPI.Marker.CreateMarker(1, HouseManager.HouseHealkitPos[Type] - new Vector3(0.0, 0.0, 1.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, (uint)Dimension);
					Healkitlabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~Аптечка"), HouseManager.HouseHealkitPos[Type], 5f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: false, (uint)Dimension);
					Healkitshape = CustomColShape.CreateCylinderColShape(HouseManager.HouseHealkitPos[Type], 1f, 2f, (uint)Dimension, ColShapeEnums.HealkitHouse);
				}
				return;
			}
			CustomColShape.DeleteColShape(Healkitshape);
			Healkitshape = null;
			if (Healkitmarker != null && Main.SafeEntityExists(Healkitmarker))
			{
				Healkitmarker.Delete();
			}
			Healkitmarker = null;
			if (Healkitlabel != null && Main.SafeEntityExists(Healkitlabel))
			{
				Healkitlabel.Delete();
			}
			Healkitlabel = null;
		}
		catch (Exception ex)
		{
			Log.Write("UpdateColShapeHealkit Exception: " + ex.ToString());
		}
	}

	public void UpdateLabel()
	{
		if (!Trigger.IsOnMainThread)
		{
			ScheduleCoalescedVisualUpdate();
		}
		else
		{
			ApplyLabelOnMain();
		}
	}

	public void ApplyLabelTextOnMain()
	{
		try
		{
			string text = "";
			text = ((Type == 7) ? (text + "~y~Парковка\n") : (text + "~w~" + HouseManager.HouseTypeList[Type].Name + "\n"));
			if (IsOwned)
			{
				if (!Manager.IsMansion(ID))
				{
					text = text + "~p~" + Owner + "\n";
				}
				else
				{
					OrganizationData organizationDataByHouseId = Manager.GetOrganizationDataByHouseId(ID);
					if (organizationDataByHouseId != null)
					{
						text = text + "~p~" + organizationDataByHouseId.Name + "\n";
					}
				}
				if (GarageID != 0 && GarageManager.Garages.ContainsKey(GarageID))
				{
					text += $"~w~Гараж: ~o~{GarageManager.GarageTypes[GarageManager.Garages[GarageID].Type].MaxCars} т.с.\n";
				}
				if (Type != 7)
				{
					text += (Locked ? "~r~Закрыто~c~\n" : "~g~Открыто~c~\n");
				}
			}
			else
			{
				text = text + "~w~Цена: ~g~" + Wallet.Format(Price) + "$\n";
				if (GarageID != 0 && GarageManager.Garages.ContainsKey(GarageID))
				{
					text += $"~w~Гараж: ~o~{GarageManager.GarageTypes[GarageManager.Garages[GarageID].Type].MaxCars} т.с.\n";
				}
			}
			text += $"~c~ID{ID}";
			if (label != null)
			{
				label.Text = text;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ApplyLabelTextOnMain Exception: {arg}");
		}
	}

	private void ApplyLabelOnMain()
	{
		try
		{
			ApplyLabelTextOnMain();
			CreateOrganizationPlaces();
		}
		catch (Exception ex)
		{
			Log.Write("UpdateLabel Exception: " + ex.ToString());
		}
	}

	public void UpdateGarage()
	{
		try
		{
			if (GarageManager.Garages.ContainsKey(GarageID))
			{
				GarageManager.Garages[GarageID].CreateShape();
			}
		}
		catch (Exception ex)
		{
			Log.Write("UpdateGarage Exception: " + ex.ToString());
		}
	}

	public void CreateAllFurnitures()
	{
		QueueFurnitureLoad();
	}

	public void CreateFurniture(HouseFurniture f)
	{
		try
		{
			GTANetworkAPI.Object obj = f.Create((uint)Dimension);
			if (obj == null)
			{
				return;
			}
			int value = obj.Value;
			Objects.Add(value, f.Id);
			string type = null;
			new Dictionary<string, object>().Add("Id", obj.Id);
			switch (f.Name)
			{
			case "Оружейный сейф":
			case "Шкаф с одеждой":
			case "Шкаф с предметами":
			case "Взломостойкий сейф":
				if (f.Name == "Оружейный сейф")
				{
					type = "WeaponSafe";
				}
				else if (f.Name == "Шкаф с одеждой")
				{
					type = "ClothesSafe";
				}
				else if (f.Name == "Шкаф с предметами")
				{
					type = "SubjectSafe";
				}
				else if (f.Name == "Взломостойкий сейф")
				{
					type = "BurglarProofSafe";
				}
				obj.SetSharedData("furniture", value: true);
				break;
			}
			if (Selecting.Objects.ContainsKey(value))
			{
				Selecting.Objects[value].Type = type;
				Selecting.Objects[value].Id = f.Id;
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateFurniture Exception: " + ex.ToString());
		}
	}

	public void DestroyFurnitures()
	{
		QueueFurnitureDestroy();
	}

	public void DestroyFurniture(int id)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				KeyValuePair<int, int> keyValuePair = Objects.FirstOrDefault((KeyValuePair<int, int> o) => o.Value == id);
				if (Objects.TryGetValue(keyValuePair.Key, out var value) && value == id)
				{
					Selecting.ObjData objData = Selecting.FindObjectByID(keyValuePair.Key);
					if (objData != null)
					{
						if (objData.entity != null && objData.entity.Exists)
						{
							objData.entity.Delete();
						}
						Selecting.Objects.TryRemove(keyValuePair.Key, out Selecting.ObjData _);
					}
					Objects.Remove(keyValuePair.Key);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"DestroyFurniture house={ID} furniture={id}: {arg}", nLog.Type.Error);
			}
		}, "DestroyFurniture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 555);
	}

	public bool Create()
	{
		try
		{
			MysqlSettings mysqlSettings = Settings.ReadAsync("mainDB", new MysqlSettings());
			using MySqlConnection mySqlConnection = new MySqlConnection(MySQL.GetConnectionString(mysqlSettings, mysqlSettings.DataBase));
			mySqlConnection.Open();
			using MySqlCommand mySqlCommand = new MySqlCommand
			{
				CommandText = "INSERT INTO `houses`(`id`,`owner_uuid`,`type`,`position`,`price`,`locked`,`garage`,`bank`,`roommates`) VALUES (@val0,@val1,@val2,@val3,@val4,@val5,@val6,@val7,@val8)",
				Connection = mySqlConnection
			};
			mySqlCommand.Parameters.AddWithValue("@val0", ID);
			mySqlCommand.Parameters.AddWithValue("@val1", OwnerUuid);
			mySqlCommand.Parameters.AddWithValue("@val2", Type);
			mySqlCommand.Parameters.AddWithValue("@val3", JsonConvert.SerializeObject(Position));
			mySqlCommand.Parameters.AddWithValue("@val4", Price);
			mySqlCommand.Parameters.AddWithValue("@val5", Locked);
			mySqlCommand.Parameters.AddWithValue("@val6", PersistedGarageId);
			mySqlCommand.Parameters.AddWithValue("@val7", BankID);
			mySqlCommand.Parameters.AddWithValue("@val8", JsonConvert.SerializeObject(Roommates));
			mySqlCommand.ExecuteNonQuery();
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("Create Exception: " + ex.ToString());
			return false;
		}
	}

	public async Task Save(ServerBD db)
	{
		try
		{
			IsSave = false;
			Bank.SetSave(BankID);
			await db.Houses.Where((global::Database.Houses h) => h.Id == ID).Set((global::Database.Houses h) => h.Type, Type).Set((global::Database.Houses h) => h.Position, JsonConvert.SerializeObject(Position))
				.Set((global::Database.Houses h) => h.Price, Price)
				.Set((global::Database.Houses h) => h.Locked, Convert.ToSByte(Locked))
				.Set((global::Database.Houses h) => h.Garage, PersistedGarageId)
				.Set((global::Database.Houses h) => h.Bank, BankID)
				.Set((global::Database.Houses h) => h.Healkit, Convert.ToSByte(Healkit))
				.Set((global::Database.Houses h) => h.Roommates, JsonConvert.SerializeObject(Roommates))
				.Set((global::Database.Houses h) => h.Alarm, Convert.ToSByte(Alarm))
				.Set((global::Database.Houses h) => h.PersonalMechanic, PersonalMechanic)
				.Set((global::Database.Houses h) => h.PersonalMechanicLastPay, (PersonalMechanicLastPay == DateTime.MinValue) ? ((DateTime?)null) : new DateTime?(PersonalMechanicLastPay))
				.UpdateAsync(SqlExecutionScope.CurrentToken);
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			IsSave = true;
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("Save Exception: " + ex2.ToString());
			IsSave = true;
		}
	}

	public void Destroy()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTask(() =>
			{
				Destroy();
			}, "Destroy", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 647);
			return;
		}
		try
		{
			RemoveAllPlayers();
			CustomColShape.DeleteColShape(shape);
			shape = null;
			CustomColShape.DeleteColShape(intshape);
			intshape = null;
			if (label != null && Main.SafeEntityExists(label))
			{
				label.Delete();
			}
			label = null;
			if (intmarker != null && Main.SafeEntityExists(intmarker))
			{
				intmarker.Delete();
			}
			intmarker = null;
			CustomColShape.DeleteColShape(Healkitshape);
			Healkitshape = null;
			if (Healkitmarker != null && Main.SafeEntityExists(Healkitmarker))
			{
				Healkitmarker.Delete();
			}
			Healkitmarker = null;
			if (Healkitlabel != null && Main.SafeEntityExists(Healkitlabel))
			{
				Healkitlabel.Delete();
			}
			Healkitlabel = null;
			DestroyFurnitures();
			DestroyOrganizationPlaces();
		}
		catch (Exception ex)
		{
			Log.Write("Destroy Exception: " + ex.ToString());
		}
	}

	public void SetLock(bool locked)
	{
		Locked = locked;
		UpdateLabel();
	}

	public void ClearOwner(bool isClearUpgraded = true, bool isSave = true)
	{
		Garage garage = GetGarageData();
		int lostHouseId = ID;
		int previousOwnerUuid = OwnerUuid;
		string ownerName = Owner;
		List<string> names = GetResidentNames();
		OwnerUuid = 0;
		Owner = string.Empty;
		Roommates.Clear();
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (garage != null)
				{
					VehicleManager.OnHouseOwnershipLost(lostHouseId, garage, ownerName, null);
					if (garage.Upgraded & isClearUpgraded)
					{
						garage.Destroy(withShape: false);
						garage.Type = garage.BDType;
						garage.Upgraded = false;
						if (garage.Type != -1 && garage.Type != 6)
						{
							garage.CreateInterior();
						}
					}
				}
				else
				{
					VehicleManager.OnHouseOwnershipLost(lostHouseId, null, ownerName, null);
				}
				OrganizationData organizationDataByHouseId = Manager.GetOrganizationDataByHouseId(ID);
				if (organizationDataByHouseId != null)
				{
					DestroyOrganizationPlaces();
					organizationDataByHouseId.HouseId = -1;
					Manager.SendOrgMessage(organizationDataByHouseId.Id, "У вашей организации теперь нет дома!");
					foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
					{
						OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
						if (organizationMemberData != null && organizationMemberData.Id == organizationDataByHouseId.Id)
						{
							GarageWorldMarkers.ClearFamily(player);
						}
					}
					OrganizationData orgToPersist = organizationDataByHouseId;
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 1;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await orgToPersist.Save(db);
						}
						catch (Exception arg)
						{
							Log.Write($"ClearOwner org Save Exception: {arg}");
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClearOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 737) != TaskQueueAdmitResult.Accepted)
					{
						Log.Write("HouseManager SetDefaultTask admit rejected");
					}
				}
				if (isClearUpgraded)
				{
					Healkit = false;
					Alarm = false;
					PersonalMechanic = false;
					PersonalMechanicLastPay = DateTime.MinValue;
					HealkitTime = DateTime.MinValue;
					UpdateColShapeHealkit();
				}
				UpdateLabel();
				if (isSave)
				{
					IsSave = true;
				}
				foreach (string item in names)
				{
					ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(item));
					if (extPlayer != null)
					{
						if (ownerName != item)
						{
							Notify.Send(extPlayer, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы были выселены из дома", 3000);
						}
						GarageWorldMarkers.SyncPersonal(extPlayer);
						if (item == ownerName && previousOwnerUuid > 0)
						{
							NeptuneEvo.Players.Phone.Cars.Repository.NotifyAndSyncHouseLossArrested(extPlayer);
						}
						NeptuneEvo.Players.Phone.Property.Repository.SyncForPlayer(extPlayer);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("ClearOwner Task Exception: " + ex.ToString());
			}
		}, "ClearOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 694);
	}

	public void SetOwner(int ownerUuid, ExtPlayer? onlinePlayer = null, bool reconcileGarage = false)
	{
		OwnerUuid = ownerUuid;
		Owner = PropertyOwnerHelper.ResolveOwnerName(ownerUuid);
		Trigger.SetMainTask(() =>
		{
			try
			{
				OwnerUuid = ownerUuid;
				Owner = PropertyOwnerHelper.ResolveOwnerName(ownerUuid);
				VehicleManager.SanitizeHouseVehicleBindings(this);
				ExtPlayer extPlayer = onlinePlayer ?? Main.GetPlayerByUUID(ownerUuid);
				if (extPlayer == null || !extPlayer.IsCharacterData())
				{
					UpdateLabel();
					IsSave = true;
				}
				else
				{
					Garage garageData = GetGarageData();
					if (garageData != null)
					{
						HouseManager.SetupGarageBlipsForPlayer(extPlayer);
						if (reconcileGarage)
						{
							VehicleManager.ReconcileBuyerGarageAfterHousePurchase(extPlayer, this);
						}
						else
						{
							garageData.SpawnCars(GetVehiclesCarNumber(), this);
						}
					}
					OrganizationData organizationData = extPlayer.GetOrganizationData();
					if (organizationData != null && garageData != null && organizationData.IsLeader(extPlayer.GetUUID()))
					{
						foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
						{
							OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
							if (organizationMemberData != null && organizationMemberData.Id == organizationData.Id && !organizationData.IsLeader(player.GetUUID()))
							{
								GarageWorldMarkers.SyncFamily(player, garageData.Position);
							}
						}
					}
					UpdateLabel();
					IsSave = true;
					if (!reconcileGarage)
					{
						VehicleManager.TryUnimpoundForPlayer(extPlayer);
					}
					NeptuneEvo.Players.Phone.Property.Repository.SyncForPlayer(extPlayer);
					Zdobich.TryComplete(extPlayer, zdobich_quests.BuyHouse);
					Zdobich.TryAutoComplete(extPlayer);
				}
			}
			catch (Exception ex)
			{
				Log.Write("SetOwner Task Exception: " + ex.ToString());
			}
		}, "SetOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 801);
	}

	public bool IsOwner(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData() || OwnerUuid <= 0)
		{
			return false;
		}
		return OwnerUuid == player.GetCharacterData()?.UUID;
	}

	public bool IsOwner(int uuid)
	{
		if (OwnerUuid > 0)
		{
			return OwnerUuid == uuid;
		}
		return false;
	}

	public bool CanUsePersonalMechanic(ExtPlayer player)
	{
		if (player == null)
		{
			return false;
		}
		if (IsOwner(player))
		{
			return true;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (Roommates.TryGetValue(characterData.UUID, out ResidentData value))
		{
			return value.isPark;
		}
		return false;
	}

	public void SetDisplayOwner(string displayName, bool refreshLabel = true)
	{
		Owner = displayName ?? string.Empty;
		if (refreshLabel)
		{
			UpdateLabel();
		}
	}

	public void GaragePlayerExit(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && OpenInterface == sessionData.Name)
			{
				OpenInterface = string.Empty;
			}
			Garage garageData = GetGarageData();
			if (garageData != null)
			{
				List<string> names = GetResidentNames();
				if ((from p in NeptuneEvo.Character.Repository.GetPlayers()
					where names.Contains(p.Name)
					select p).ToList().Count == 0)
				{
					garageData.SendVehiclesInsteadNearest(GetVehiclesCarNumber());
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("GaragePlayerExit Exception: " + ex.ToString());
		}
	}

	public void SendPlayer(ExtPlayer player)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				SendPlayer(player);
			}, "SendPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 924).GetAwaiter().GetResult();
			return;
		}
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!PlayersInside.Contains(player))
				{
					PlayersInside.Add(player);
				}
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, HouseManager.HouseTypeList[Type].Position + new Vector3(0.0, 0.0, 1.12), Convert.ToUInt32(Dimension), instancedFullVoiceAndRadioReset: false);
				ClientEvents.world_houseIpl(player, HouseManager.HouseTypeList[Type].IPL ?? string.Empty);
				characterData.InsideHouseID = ID;
				characterData.InsideGarageID = -1;
				characterData.InsideOrganizationID = -1;
				CustomColShape.ClearPlayerInteractionState(player);
				CustomColShape.BindInteraction(player, ColShapeEnums.ExitHouse);
				if (FurnitureManager.LazyFurniture && Objects.Count == 0)
				{
					CreateAllFurnitures();
				}
				if (!GetResidentNames().Contains(player.Name))
				{
					NeptuneEvo.BattlePass.Repository.UpdateReward(player, 25);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SendPlayer Exception: " + ex.ToString());
		}
	}

	public void RemovePlayer(ExtPlayer player, bool exit = true)
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.RunOnMainThreadAsync(() =>
			{
				RemovePlayer(player, exit);
			}, "RemovePlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 958).GetAwaiter().GetResult();
			return;
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (exit)
				{
					TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, Position + new Vector3(0.0, 0.0, 1.12), 0u, instancedFullVoiceAndRadioReset: false);
					characterData.InsideHouseID = -1;
					CustomColShape.ClearPlayerInteractionState(player);
				}
				sessionData.HouseData.InvitedHouseID = -1;
				ClientEvents.world_houseIpl(player, string.Empty);
				if (PlayersInside.Contains(player))
				{
					PlayersInside.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemovePlayer Exception: " + ex.ToString());
		}
	}

	public void RemoveFromList(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				ClientEvents.world_houseIpl(player, string.Empty);
				if (PlayersInside.Contains(player))
				{
					PlayersInside.Remove(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFromList Exception: " + ex.ToString());
		}
	}

	public void RemoveAllPlayers(ExtPlayer? requster = null)
	{
		try
		{
			for (int num = PlayersInside.Count - 1; num >= 0; num--)
			{
				ExtPlayer extPlayer = PlayersInside[num];
				SessionData sessionData = extPlayer.GetSessionData();
				if (sessionData == null || (requster != null && extPlayer == requster))
				{
					continue;
				}
				CharacterData characterData = extPlayer.GetCharacterData();
				if (characterData == null)
				{
					continue;
				}
				if (sessionData.ActiveWeap.Item != null)
				{
					if (sessionData.ActiveWeap.Index == -1)
					{
						continue;
					}
					InventoryItemData itemData = NeptuneEvo.Chars.Repository.GetItemData(extPlayer, "fastSlots", sessionData.ActiveWeap.Index);
					if (NeptuneEvo.Chars.Repository.ItemsInfo[itemData.ItemId].functionType == newItemType.Weapons)
					{
						continue;
					}
				}
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(extPlayer, Position + new Vector3(0.0, 0.0, 1.12), 0u, instancedFullVoiceAndRadioReset: false);
				sessionData.HouseData.InvitedHouseID = -1;
				characterData.InsideHouseID = -1;
				CustomColShape.ClearPlayerInteractionState(extPlayer);
				ClientEvents.world_houseIpl(extPlayer, string.Empty);
				PlayersInside.Remove(extPlayer);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveAllPlayers Exception: " + ex.ToString());
		}
	}

	public void CreateInterior()
	{
		if (!Trigger.IsOnMainThread)
		{
			Trigger.SetMainTaskCoalesced($"house-interior:{ID}", () =>
			{
				CreateInterior();
			}, "CreateInterior", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Houses\\HouseManager.cs", 1031);
			return;
		}
		try
		{
			if (intshape != null && intshape.Exists)
			{
				CustomColShape.DeleteColShape(intshape);
			}
			intmarker = (ExtMarker)NAPI.Marker.CreateMarker(1, HouseManager.HouseTypeList[Type].Position - new Vector3(0.0, 0.0, 0.7), new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220), bobUpAndDown: false, (uint)Dimension);
			intshape = CustomColShape.CreateCylinderColShape(HouseManager.HouseTypeList[Type].Position, 2f, 1.5f, (uint)Dimension, ColShapeEnums.ExitHouse);
		}
		catch (Exception ex)
		{
			Log.Write("CreateInterior Exception: " + ex.ToString());
		}
	}

	public void changeOwner(string newName)
	{
		SetDisplayOwner(newName);
	}

	public void changeType(int newType)
	{
		Type = newType;
		UpdateLabel();
		IsSave = true;
	}
}
