using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using GTANetworkAPI;
using GTANetworkInternals;
using Newtonsoft.Json;

namespace GTANetworkMethods;

public class Util : Clean, IUtil
{
	public dynamic FromJson(string json)
	{
		return JsonConvert.DeserializeObject(json);
	}

	public T FromJson<T>(string json)
	{
		return JsonConvert.DeserializeObject<T>(json);
	}

	public T FromJson<T>(object json)
	{
		return JsonConvert.DeserializeObject<T>(json.ToString());
	}

	public string ToJson(object data)
	{
		return JsonConvert.SerializeObject(data);
	}

	public uint GetHashKey(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return 0u;
		}
		byte[] bytes = Encoding.UTF8.GetBytes(input.ToLower().ToCharArray());
		uint num = 0u;
		int i = 0;
		for (int num2 = bytes.Length; i < num2; i++)
		{
			num += bytes[i];
			num += num << 10;
			num ^= num >> 6;
		}
		num += num << 3;
		num ^= num >> 11;
		return num + (num << 15);
	}

	public string GetHashSha256(string input)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(input);
		return new SHA256Managed().ComputeHash(bytes).Aggregate(string.Empty, (string current, byte x) => current + $"{x:x2}");
	}

	public void ConsoleOutput(string text)
	{
		Program.Output(text);
	}

	public void ConsoleOutput(string text, params object[] args)
	{
		Program.Output(string.Format(text, args));
	}

	public WeaponComponent[] GetAllWeaponComponents(WeaponHash weapon)
	{
		API.NotImplementedFunc("GetAllWeaponComponents");
		return null;
	}

	public VehicleHash VehicleNameToModel(string modelName)
	{
		return (from object value in Enum.GetValues(typeof(VehicleHash))
			where modelName.ToLower() == ((VehicleHash)value/*cast due to constrained. prefix*/).ToString().ToLower()
			select (VehicleHash)value).FirstOrDefault();
	}

	public PedHash PedNameToModel(string modelName)
	{
		return (from object value in Enum.GetValues(typeof(PedHash))
			where modelName.ToLower() == ((PedHash)value/*cast due to constrained. prefix*/).ToString().ToLower()
			select (PedHash)value).FirstOrDefault();
	}

	public PickupHash PickupNameToModel(string modelName)
	{
		return (from object value in Enum.GetValues(typeof(PickupHash))
			where modelName.ToLower() == ((PickupHash)value/*cast due to constrained. prefix*/).ToString().ToLower()
			select (PickupHash)value).FirstOrDefault();
	}

	public WeaponHash WeaponNameToModel(string modelName)
	{
		return (from object value in Enum.GetValues(typeof(WeaponHash))
			where modelName.ToLower() == ((WeaponHash)value/*cast due to constrained. prefix*/).ToString().ToLower()
			select (WeaponHash)value).FirstOrDefault();
	}
}
