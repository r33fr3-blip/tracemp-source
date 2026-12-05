using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Atms;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Inventory.Tent.Models;
using NeptuneEvo.Jobs;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players.Phone.Gps.Models;
using NeptuneEvo.VehicleModel;
using Newtonsoft.Json;

namespace NeptuneEvo.Players.Phone.Gps;

public class Repository
{
	public static string GpsListJson = "[]";

	public static void Init()
	{
		List<GpsCategory> list = new List<GpsCategory>();
		GpsCategory gpsCategory = new GpsCategory();
		gpsCategory.Name = "Ближайшие места";
		gpsCategory.Icon = "recent";
		gpsCategory.Items = new List<GpsItem>();
		List<List<object>> list2 = new List<List<object>>();
		foreach (Vector3 aTM in ATM.ATMs)
		{
			list2.Add(new List<object> { aTM.X, aTM.Y });
		}
		gpsCategory.Items.Add(new GpsItem("Ближайший банкомат", list2));
		for (byte b = 0; b != BusinessManager.BusinessTypeNames.Length; b++)
		{
			list2 = new List<List<object>>();
			foreach (Business value in BusinessManager.BizList.Values)
			{
				if (value.Type == b)
				{
					list2.Add(new List<object>
					{
						value.EnterPoint.X,
						value.EnterPoint.Y
					});
				}
			}
			if (list2.Count > 0)
			{
				gpsCategory.Items.Add(new GpsItem("Ближайший '" + BusinessManager.BusinessTypeNames[b] + "'", list2));
			}
		}
		list2 = new List<List<object>>();
		foreach (Vector3 value2 in Bus.BusStations.Values)
		{
			list2.Add(new List<object> { value2.X, value2.Y });
		}
		gpsCategory.Items.Add(new GpsItem("Ближайшая остановка", list2));
		list2 = new List<List<object>>();
		List<RentCarId> list3 = new List<RentCarId>
		{
			RentCarId.Civilian,
			RentCarId.OffRoad,
			RentCarId.Holiday,
			RentCarId.Elite,
			RentCarId.Rally
		};
		RentZoneData[] rentPedsData = Rentcar.RentPedsData;
		foreach (RentZoneData rentZoneData in rentPedsData)
		{
			if (list3.Contains(rentZoneData.Index))
			{
				list2.Add(new List<object>
				{
					rentZoneData.Position.X,
					rentZoneData.Position.Y
				});
			}
		}
		gpsCategory.Items.Add(new GpsItem("Ближайшая аренда авто", list2));
		list2 = new List<List<object>>();
		list3 = new List<RentCarId> { RentCarId.WaterBased };
		rentPedsData = Rentcar.RentPedsData;
		foreach (RentZoneData rentZoneData2 in rentPedsData)
		{
			if (list3.Contains(rentZoneData2.Index))
			{
				list2.Add(new List<object>
				{
					rentZoneData2.Position.X,
					rentZoneData2.Position.Y
				});
			}
		}
		gpsCategory.Items.Add(new GpsItem("Ближайшая аренда лодки", list2));
		list.Add(gpsCategory);
		GpsCategory gpsCategory2 = new GpsCategory();
		gpsCategory2.Name = "Развлечения";
		gpsCategory2.Icon = "smiles";
		gpsCategory2.Items = new List<GpsItem>();
		gpsCategory2.Items.Add(new GpsItem("Казино", Casino.casinoChecks[0].X, Casino.casinoChecks[0].Y));
		gpsCategory2.Items.Add(new GpsItem("Арена 3 в 1", -264.84537f, -2016.2302f));
		list2 = new List<List<object>>();
		SpawnData[] spawnPoints = Customization.SpawnPoints;
		foreach (SpawnData spawnData in spawnPoints)
		{
			list2.Add(new List<object>
			{
				spawnData.NpcPosition.X,
				spawnData.NpcPosition.Y
			});
		}
		gpsCategory2.Items.Add(new GpsItem("Начальные квесты", list2));
		gpsCategory2.Items.Add(new GpsItem("Клуб Vanilla", 141.3792f, -1281.576f));
		gpsCategory2.Items.Add(new GpsItem("Клуб Tequilla", -564.5512f, 275.6993f));
		gpsCategory2.Items.Add(new GpsItem("Клуб Bahama Mamas West", -1388.761f, -586.3921f));
		gpsCategory2.Items.Add(new GpsItem("Кафе Stand Up", -439.601f, 271.704f));
		list.Add(gpsCategory2);
		GpsCategory gpsCategory3 = new GpsCategory();
		gpsCategory3.Name = "Бизнесы";
		gpsCategory3.Icon = "247";
		gpsCategory3.Items = new List<GpsItem>();
		gpsCategory3.Items.Add(new GpsItem("AirRoom", AirAutoRoom.NpcBuyPosition.X, AirAutoRoom.NpcBuyPosition.Y));
		gpsCategory3.Items.Add(new GpsItem("Premium Clothes Shop", -696.94507f, -380.24866f));
		for (byte b2 = 0; b2 != BusinessManager.BusinessTypeNames.Length; b2++)
		{
			list2 = new List<List<object>>();
			foreach (Business value3 in BusinessManager.BizList.Values)
			{
				if (value3.Type == b2)
				{
					list2.Add(new List<object>
					{
						value3.EnterPoint.X,
						value3.EnterPoint.Y,
						value3.ID
					});
				}
			}
			if (list2.Count > 0)
			{
				gpsCategory3.Items.Add(new GpsItem(BusinessManager.BusinessTypeNames[b2], list2));
			}
		}
		list.Add(gpsCategory3);
		GpsCategory gpsCategory4 = new GpsCategory();
		gpsCategory4.Name = "Гос. структуры";
		gpsCategory4.Icon = "gos";
		gpsCategory4.Items = new List<GpsItem>();
		gpsCategory4.Items.Add(new GpsItem("City Hall", Cityhall.GpsPosition.X, Cityhall.GpsPosition.Y));
		gpsCategory4.Items.Add(new GpsItem("National Guard", Manager.FractionSpawns[14].X, Manager.FractionSpawns[14].Y));
		gpsCategory4.Items.Add(new GpsItem("LSPD", Police.GpsPosition.X, Police.GpsPosition.Y));
		gpsCategory4.Items.Add(new GpsItem("EMS", Ems.emsCheckpoints[0].X, Ems.emsCheckpoints[0].Y));
		gpsCategory4.Items.Add(new GpsItem("FIB", Fbi.GpsPosition.X, Fbi.GpsPosition.Y));
		gpsCategory4.Items.Add(new GpsItem("NEWS", LsNewsSystem.LSNewsCoords[0].X, LsNewsSystem.LSNewsCoords[0].Y));
		gpsCategory4.Items.Add(new GpsItem("SHERIFF 1", Sheriff.FirstPosition.X, Sheriff.FirstPosition.Y));
		list.Add(gpsCategory4);
		GpsCategory gpsCategory5 = new GpsCategory();
		gpsCategory5.Name = "Банды";
		gpsCategory5.Icon = "weapons";
		gpsCategory5.Items = new List<GpsItem>();
		gpsCategory5.Items.Add(new GpsItem("The Families", Manager.FractionSpawns[1].X, Manager.FractionSpawns[1].Y));
		gpsCategory5.Items.Add(new GpsItem("The Ballas Gang", Manager.FractionSpawns[2].X, Manager.FractionSpawns[2].Y));
		gpsCategory5.Items.Add(new GpsItem("Los Santos Vagos", Manager.FractionSpawns[3].X, Manager.FractionSpawns[3].Y));
		gpsCategory5.Items.Add(new GpsItem("Marabunta Grande", Manager.FractionSpawns[4].X, Manager.FractionSpawns[4].Y));
		gpsCategory5.Items.Add(new GpsItem("Blood Street", Manager.FractionSpawns[5].X, Manager.FractionSpawns[5].Y));
		list.Add(gpsCategory5);
		GpsCategory gpsCategory6 = new GpsCategory();
		gpsCategory6.Name = "Мафии";
		gpsCategory6.Icon = "mafia";
		gpsCategory6.Items = new List<GpsItem>();
		gpsCategory6.Items.Add(new GpsItem("La Cosa Nostra", Manager.FractionSpawns[10].X, Manager.FractionSpawns[10].Y));
		gpsCategory6.Items.Add(new GpsItem("Russian Mafia", Manager.FractionSpawns[11].X, Manager.FractionSpawns[11].Y));
		gpsCategory6.Items.Add(new GpsItem("Yakuza", Manager.FractionSpawns[12].X, Manager.FractionSpawns[12].Y));
		gpsCategory6.Items.Add(new GpsItem("Armenian Mafia", Manager.FractionSpawns[13].X, Manager.FractionSpawns[13].Y));
		list.Add(gpsCategory6);
		GpsCategory gpsCategory7 = new GpsCategory();
		gpsCategory7.Name = "Работы";
		gpsCategory7.Icon = "licenses";
		gpsCategory7.Items = new List<GpsItem>();
		gpsCategory7.Items.Add(new GpsItem("Шахта", WorkManager.Points[1].X, WorkManager.Points[1].Y));
		gpsCategory7.Items.Add(new GpsItem("Отделение почты", WorkManager.Points[2].X, WorkManager.Points[2].Y));
		gpsCategory7.Items.Add(new GpsItem("Почтальон", 52.357464f, 108.79494f));
		gpsCategory7.Items.Add(new GpsItem("Таксопарк", WorkManager.Points[3].X, WorkManager.Points[3].Y));
		gpsCategory7.Items.Add(new GpsItem("Автобусный парк", WorkManager.Points[4].X, WorkManager.Points[4].Y));
		gpsCategory7.Items.Add(new GpsItem("Стоянка газонокосилок", WorkManager.Points[5].X, WorkManager.Points[5].Y));
		gpsCategory7.Items.Add(new GpsItem("Стоянка дальнобойщиков", WorkManager.Points[6].X, WorkManager.Points[6].Y));
		gpsCategory7.Items.Add(new GpsItem("Стоянка инкассаторов", WorkManager.Points[7].X, WorkManager.Points[7].Y));
		gpsCategory7.Items.Add(new GpsItem("Стоянка автомехаников", WorkManager.Points[8].X, WorkManager.Points[8].Y));
		gpsCategory7.Items.Add(new GpsItem("Инкассатор (выдача мешков)", Collector.TakeMoneyPosition.X, Collector.TakeMoneyPosition.Y));
		list.Add(gpsCategory7);
		GpsCategory gpsCategory8 = new GpsCategory();
		gpsCategory8.Name = "Подработка";
		gpsCategory8.Icon = "jobs";
		gpsCategory8.Items = new List<GpsItem>();
		gpsCategory8.Items.Add(new GpsItem("Гражданская шахта", WorkManager.Points[1].X, WorkManager.Points[1].Y));
		gpsCategory8.Items.Add(new GpsItem("Лесоруб", -704.233f, 5325.8584f));
		gpsCategory8.Items.Add(new GpsItem("Склад Палето", 148.95316f, 6362.6226f));
		gpsCategory8.Items.Add(new GpsItem("Склад Зерно", 2848.439f, 4450.162f));
		gpsCategory8.Items.Add(new GpsItem("Склад Ламеса", 833.484f, -1168.7441f));
		gpsCategory8.Items.Add(new GpsItem("Поставщик", 120.78116f, -3092.7048f));
		gpsCategory8.Items.Add(new GpsItem("Склад чипов", -105.97874f, -2512.1958f));
		gpsCategory8.Items.Add(new GpsItem("Склад железа (завод)", 777.4857f, -1262.2351f));
		list.Add(gpsCategory8);
		GpsCategory gpsCategory9 = new GpsCategory();
		gpsCategory9.Name = "Прочее";
		gpsCategory9.Icon = "clubs";
		gpsCategory9.Items = new List<GpsItem>();
		gpsCategory9.Items.Add(new GpsItem("Склад", -546.76056f, -200.66478f));
		gpsCategory9.Items.Add(new GpsItem("Автошкола", DrivingSchool.enterSchool.X, DrivingSchool.enterSchool.Y));
		gpsCategory9.Items.Add(new GpsItem("Семьи", -115.68063f, -605.091f));
		gpsCategory9.Items.Add(new GpsItem("Фейерверки", SafeMain.salutePoints[0].X, SafeMain.salutePoints[0].Y));
		gpsCategory9.Items.Add(new GpsItem("Амфитеатр", 683.739f, 570.4f));
		gpsCategory9.Items.Add(new GpsItem("Humane Labs", 3596.2517f, 3661.7234f));
		gpsCategory9.Items.Add(new GpsItem("Маяк", 3320.067f, 5169.669f));
		gpsCategory9.Items.Add(new GpsItem("Черный рынок", TentList.PositionGps[1].X, TentList.PositionGps[1].Y));
		gpsCategory9.Items.Add(new GpsItem("Церковь", -1668.4746f, -290.01553f));
		gpsCategory9.Items.Add(new GpsItem("Продавец питомцев", -201.7266f, 6354.2974f));
		gpsCategory9.Items.Add(new GpsItem("Риэлторское агентство", -1085.0887f, -247.78531f));
		gpsCategory9.Items.Add(new GpsItem("Мебельный магазин", FurnitureManager.FurnitureBuyPos.X, FurnitureManager.FurnitureBuyPos.Y));
		gpsCategory9.Items.Add(new GpsItem("Штрафстоянка", Ticket.PedPos.X, Ticket.PedPos.Y));
		list.Add(gpsCategory9);
		List<List<object>> list4 = new List<List<object>>();
		foreach (GpsCategory item in list)
		{
			List<object> list5 = new List<object>();
			list5.Add(item.Name ?? "");
			list5.Add(item.Icon ?? "");
			List<object> list6 = new List<object>();
			if (item.Items == null)
			{
				list5.Add(list6);
				list4.Add(list5);
				continue;
			}
			foreach (GpsItem item2 in item.Items)
			{
				if (item2 != null)
				{
					List<object> list7 = new List<object>();
					list7.Add(item2.Name ?? "");
					if (item2.PosList == null)
					{
						list7.Add(item2.Pos ?? new List<float>());
					}
					else
					{
						list7.Add(item2.PosList);
					}
					list6.Add(list7);
				}
			}
			list5.Add(list6);
			list4.Add(list5);
		}
		GpsListJson = JsonConvert.SerializeObject(list4);
	}

	public static void OnPointDefault(ExtPlayer player, string name)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		Vector3 vector = new Vector3();
		if (name == "house")
		{
			House house = HouseManager.GetHouse(player);
			if (house != null)
			{
				vector = house.Position;
			}
		}
		if (name == "biz" || name.StartsWith("biz:"))
		{
			Business business = null;
			if (name.StartsWith("biz:") && int.TryParse(name.Substring(4), out var result))
			{
				business = BusinessManager.GetBusinessByIdForOwner(result, characterData.UUID);
			}
			if (business == null)
			{
				List<Business> ownedBusinesses = BusinessManager.GetOwnedBusinesses(player);
				if (ownedBusinesses.Count > 0)
				{
					business = ownedBusinesses[0];
				}
			}
			if (business != null)
			{
				vector = business.EnterPoint;
			}
		}
		if (name == "atm" || name.StartsWith("atm:"))
		{
			AtmData atmData = null;
			if (name.StartsWith("atm:") && uint.TryParse(name.Substring(4), out var result2))
			{
				atmData = NeptuneEvo.Atms.Repository.GetByIdForOwner(result2, characterData.UUID);
			}
			if (atmData == null)
			{
				List<AtmData> owned = NeptuneEvo.Atms.Repository.GetOwned(player);
				if (owned.Count > 0)
				{
					atmData = owned[0];
				}
			}
			if (atmData != null && atmData.Position != null)
			{
				vector = atmData.Position;
			}
		}
		if (name == "frac" && fractionMemberData != null)
		{
			vector = Manager.FractionSpawns[fractionMemberData.Id];
		}
		if (name == "org")
		{
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				vector = Config.ResolveOrgMapPosition(organizationData);
			}
		}
		if (vector != new Vector3())
		{
			ClientEvents.createWaypoint(player, vector.X, vector.Y);
		}
	}
}
