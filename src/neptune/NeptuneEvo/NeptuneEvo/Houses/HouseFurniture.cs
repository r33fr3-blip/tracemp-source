using System;
using GTANetworkAPI;
using NeptuneEvo.Core;
using Newtonsoft.Json;

namespace NeptuneEvo.Houses;

public class HouseFurniture
{
	public string Name { get; }

	public string Model { get; }

	public int Id { get; }

	public Vector3? Position { get; set; }

	public Vector3? Rotation { get; set; }

	public bool IsSet { get; set; }

	[JsonIgnore]
	public GTANetworkAPI.Object? obj { get; private set; }

	public HouseFurniture(int id, string name, string model)
	{
		Name = name;
		Model = model;
		Id = id;
		IsSet = false;
	}

	public GTANetworkAPI.Object? Create(uint Dimension)
	{
		try
		{
			obj = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(Model), Position, Rotation, byte.MaxValue, Dimension);
			Selecting.Objects.TryAdd(obj.Id, new Selecting.ObjData
			{
				Type = (Name.Equals("Оружейный сейф") ? "WeaponSafe" : (Name.Equals("Шкаф с одеждой") ? "ClothesSafe" : (Name.Equals("Взломостойкий сейф") ? "BurglarProofSafe" : (Name.Equals("Шкаф с предметами") ? "SubjectSafe" : "InteriorItem")))),
				entity = obj
			});
			return obj;
		}
		catch (Exception ex)
		{
			FurnitureManager.Log.Write("Create Exception: " + ex.ToString());
			return null;
		}
	}
}
