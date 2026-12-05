using System;
using System.Linq;
using System.Runtime.InteropServices;
using Bootstrapper;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class World : Clean, IWorld
{
	public void DeleteWorldProp(uint modelHash, Vector3 position, float radius)
	{
		GameServer.DeletedWorldProps.Add(new Tuple<uint, Vector3, float>(modelHash, position, radius));
		foreach (GTANetworkAPI.Player allPlayer in NAPI.Pools.GetAllPlayers())
		{
			Rage.RemoveObject(allPlayer.Handle.Value, modelHash, position.X, position.Y, position.Z, radius);
		}
	}

	public void DeleteWorldProp(int modelHash, Vector3 position, float radius)
	{
		DeleteWorldProp((uint)modelHash, position, radius);
	}

	public void RequestIpl(string iplName)
	{
		Rage.RequestIpl(iplName);
		GameServer.IPLs.Add(iplName);
	}

	public void RemoveIpl(string iplName)
	{
		Rage.RemoveIpl(iplName);
		GameServer.IPLs.Remove(iplName);
	}

	public void ResetIplList()
	{
		GameServer.IPLs.ForEach(RemoveIpl);
		GameServer.IPLs.Clear();
	}

	public void SetWeather(string weather)
	{
		Rage.SetWeather(weather);
	}

	public void SetWeather(Weather weather)
	{
		string name = Enum.GetName(typeof(Weather), weather).ToUpper();
		Rage.SetWeather(name);
	}

	public Weather GetWeather()
	{
		string data = Marshal.PtrToStringUTF8(Rage.GetWeather());
		return (from object value in Enum.GetValues(typeof(Weather))
			where data.ToUpper() == ((Weather)value/*cast due to constrained. prefix*/).ToString().ToUpper()
			select (Weather)value).FirstOrDefault();
	}

	public void SetTime(int hours, int minutes, int seconds)
	{
		Rage.SetTime((seconds << 16) + (minutes << 8) + hours);
	}

	public TimeSpan GetTime()
	{
		int num = Rage.GetTime();
		return new TimeSpan((num >> 24) & 0xFF, (num >> 16) & 0xFF, (num >> 8) & 0xFF);
	}
}
