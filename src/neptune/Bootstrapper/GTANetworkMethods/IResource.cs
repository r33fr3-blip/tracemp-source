using System.Collections.Generic;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public interface IResource
{
	object Call(Script scriptEnine, string className, string methodName, params object[] arguments);

	bool DoesConfigExist(Script scriptEngine, string configName);

	bool DoesResourceExist(string resource);

	string[] GetAllResources();

	string GetCurrentGamemode();

	string[] GetMapGamemodes(string resource);

	IEnumerable<string> GetMapsForGamemode(string gamemode);

	string GetResourceAuthor(string resource);

	CommandInfo GetResourceCommandInfo(string resource, string command);

	CommandInfo[] GetResourceCommandInfos(string resource);

	string[] GetResourceCommands(string resource);

	string GetResourceDescription(string resource);

	string GetResourceFolder(Script scriptEngine);

	string GetResourceName(string resource);

	T GetResourceSetting<T>(string resource, string setting);

	string GetResourceSettingDescription(string resource, string setting);

	string[] GetResourceSettings(string resource);

	ResourceType GetResourceType(string resource);

	string GetResourceVersion(string resource);

	string[] GetRunningResources();

	T GetSetting<T>(Script scriptEngine, string settingName);

	string GetThisResource(Script scriptEngine);

	bool HasResourceSetting(string resource, string settingName);

	bool HasSetting(Script scriptEngine, string settingName);

	bool IsResourceRunning(string resource);

	XmlGroup LoadXml(string path);

	void SetResourceSetting(string resource, string setting, object value);

	void SetSetting(Script scriptEngine, string settingName, object value);

	bool StartResource(string resourceName);

	bool StopResource(string name);
}
