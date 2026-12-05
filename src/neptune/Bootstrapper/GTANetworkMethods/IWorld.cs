using System;
using GTANetworkAPI;

namespace GTANetworkMethods;

public interface IWorld
{
	TimeSpan GetTime();

	Weather GetWeather();

	void RemoveIpl(string iplName);

	void RequestIpl(string iplName);

	void ResetIplList();

	void SetTime(int hours, int minutes, int seconds);

	void SetWeather(string weather);

	void SetWeather(Weather weather);

	void DeleteWorldProp(uint modelHash, Vector3 position, float radius);

	void DeleteWorldProp(int modelHash, Vector3 position, float radius);
}
