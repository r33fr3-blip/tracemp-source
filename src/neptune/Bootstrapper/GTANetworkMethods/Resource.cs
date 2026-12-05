using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTANetworkAPI;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Resource : Clean, IResource
{
	public object Call(Script scriptEngine, string className, string methodName, params object[] arguments)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine.ResourceParent.Engines.FirstOrDefault((ScriptingEngine en) => en.Filename == className);
		if (scriptingEngine != null)
		{
			return scriptingEngine.InvokeMethod(methodName, arguments);
		}
		Program.Output("ERROR: call() - No class named '" + className + "' was found.");
		return null;
	}

	public string GetResourceFolder(Script scriptEngine)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		return Path.GetFullPath(GameServer.BridgeFolder + "resources" + Path.DirectorySeparatorChar + scriptingEngine.ResourceParent.DirectoryName);
	}

	public string GetResourceName(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return null;
		}
		return GameServer.ServerInstance.GetResourceInfo(resource)?.Info?.Name;
	}

	public string GetResourceDescription(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return null;
		}
		return GameServer.ServerInstance.GetResourceInfo(resource)?.Info?.Description;
	}

	public string GetResourceAuthor(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return null;
		}
		return GameServer.ServerInstance.GetResourceInfo(resource)?.Info?.Author;
	}

	public string GetResourceVersion(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return null;
		}
		return GameServer.ServerInstance.GetResourceInfo(resource)?.Info?.Version;
	}

	public ResourceType GetResourceType(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return ResourceType.script;
		}
		return (GameServer.ServerInstance.GetResourceInfo(resource)?.Info?.Type).GetValueOrDefault();
	}

	public string[] GetResourceCommands(string resource)
	{
		if (!IsResourceRunning(resource))
		{
			return new string[0];
		}
		return GameServer.CommandHandler.GetResourceCommands(resource);
	}

	public CommandInfo[] GetResourceCommandInfos(string resource)
	{
		if (!IsResourceRunning(resource))
		{
			return new CommandInfo[0];
		}
		return GameServer.CommandHandler.GetResourceCommandInfos(resource);
	}

	public CommandInfo GetResourceCommandInfo(string resource, string command)
	{
		if (!IsResourceRunning(resource))
		{
			return default;
		}
		return GameServer.CommandHandler.GetCommandInfo(resource, command);
	}

	public string[] GetMapGamemodes(string resource)
	{
		if (!DoesResourceExist(resource))
		{
			return null;
		}
		ResourceMetaInfo resourceMetaInfo = GameServer.ServerInstance.GetResourceInfo(resource)?.Info;
		if (resourceMetaInfo == null || resourceMetaInfo.Type != ResourceType.map)
		{
			return new string[0];
		}
		if (!string.IsNullOrEmpty(resourceMetaInfo.Gamemodes))
		{
			return resourceMetaInfo.Gamemodes.Split(',');
		}
		return new string[0];
	}

	public string GetCurrentGamemode()
	{
		return GameServer.RunningResources.FirstOrDefault((Resources res) => res.MetaData.Info.Type == ResourceType.gamemode)?.DirectoryName;
	}

	public IEnumerable<string> GetMapsForGamemode(string gamemode)
	{
		return from map in GetAllResources()
			where GetMapGamemodes(map).Contains(gamemode)
			select map;
	}

	public bool HasSetting(Script scriptEngine, string settingName)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		_ = scriptingEngine.ResourceParent;
		if (scriptingEngine.ResourceParent.Settings != null)
		{
			return scriptingEngine.ResourceParent.Settings.ContainsKey(settingName);
		}
		return false;
	}

	public T GetSetting<T>(Script scriptEngine, string settingName)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		if (scriptingEngine.ResourceParent.Settings == null || !scriptingEngine.ResourceParent.Settings.ContainsKey(settingName))
		{
			return default;
		}
		CustomSetting value = scriptingEngine.ResourceParent.Settings[settingName];
		T val;
		if (!value.HasValue)
		{
			if (string.IsNullOrWhiteSpace(value.Value))
			{
				value.Value = value.DefaultValue;
			}
			try
			{
				val = (T)Convert.ChangeType(value.Value, typeof(T), CultureInfo.InvariantCulture);
			}
			catch (InvalidCastException)
			{
				val = (T)Convert.ChangeType(value.DefaultValue, typeof(T), CultureInfo.InvariantCulture);
			}
			catch (FormatException)
			{
				val = (T)Convert.ChangeType(value.DefaultValue, typeof(T), CultureInfo.InvariantCulture);
			}
			value.CastObject = val;
			value.HasValue = true;
			scriptingEngine.ResourceParent.Settings[settingName] = value;
		}
		else
		{
			val = (T)value.CastObject;
		}
		return val;
	}

	public void SetSetting(Script scriptEngine, string settingName, object value)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		if (scriptingEngine.ResourceParent.Settings != null && scriptingEngine.ResourceParent.Settings.ContainsKey(settingName))
		{
			CustomSetting value2 = scriptingEngine.ResourceParent.Settings[settingName];
			value2.CastObject = value;
			value2.HasValue = true;
			scriptingEngine.ResourceParent.Settings[settingName] = value2;
		}
	}

	public bool HasResourceSetting(string resource, string settingName)
	{
		Resources resources = GameServer.RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resource);
		if (resources?.Settings == null)
		{
			return false;
		}
		if (resources.Settings != null)
		{
			return resources.Settings.ContainsKey(settingName);
		}
		return false;
	}

	public T GetResourceSetting<T>(string resource, string setting)
	{
		Resources resources = GameServer.RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resource);
		if (resources?.Settings == null)
		{
			return default;
		}
		if (resources.Settings == null || !resources.Settings.ContainsKey(setting))
		{
			return default;
		}
		CustomSetting value = resources.Settings[setting];
		T val;
		if (!value.HasValue)
		{
			if (string.IsNullOrWhiteSpace(value.Value))
			{
				value.Value = value.DefaultValue;
			}
			try
			{
				val = (T)Convert.ChangeType(value.Value, typeof(T), CultureInfo.InvariantCulture);
			}
			catch (InvalidCastException)
			{
				val = (T)Convert.ChangeType(value.DefaultValue, typeof(T), CultureInfo.InvariantCulture);
			}
			catch (FormatException)
			{
				val = (T)Convert.ChangeType(value.DefaultValue, typeof(T), CultureInfo.InvariantCulture);
			}
			value.CastObject = val;
			value.HasValue = true;
			resources.Settings[setting] = value;
		}
		else
		{
			val = (T)value.CastObject;
		}
		return val;
	}

	public void SetResourceSetting(string resource, string setting, object value)
	{
		Resources resources = GameServer.RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resource);
		if (resources?.Settings != null && resources.Settings.ContainsKey(setting))
		{
			CustomSetting value2 = resources.Settings[setting];
			value2.CastObject = value;
			value2.HasValue = true;
			resources.Settings[setting] = value2;
		}
	}

	public string[] GetResourceSettings(string resource)
	{
		return GameServer.RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resource)?.Settings?.Select((KeyValuePair<string, CustomSetting> r) => r.Key).ToArray() ?? new string[0];
	}

	public string GetResourceSettingDescription(string resource, string setting)
	{
		Resources resources = GameServer.RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resource);
		if (resources?.Settings == null)
		{
			return null;
		}
		if (resources.Settings.ContainsKey(setting))
		{
			return resources.Settings[setting].Description;
		}
		return null;
	}

	public bool DoesConfigExist(Script scriptEngine, string configName)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		if (scriptingEngine.ResourceParent.MetaData.ConfigFiles != null)
		{
			return scriptingEngine.ResourceParent.MetaData.ConfigFiles.Any((ResourceConfigFile cfg) => cfg.Path == configName);
		}
		return false;
	}

	internal XmlGroup LoadConfig(Script scriptEngine, string configName)
	{
		ScriptingEngine scriptingEngine = scriptEngine.ScriptingEngine;
		if (!DoesConfigExist(scriptEngine, configName) || !File.Exists("resources" + Path.DirectorySeparatorChar + scriptingEngine.ResourceParent.DirectoryName + Path.DirectorySeparatorChar + configName))
		{
			return null;
		}
		XmlGroup xmlGroup = new XmlGroup();
		xmlGroup.Load("resources" + Path.DirectorySeparatorChar + scriptingEngine.ResourceParent.DirectoryName + Path.DirectorySeparatorChar + configName);
		return xmlGroup;
	}

	public XmlGroup LoadXml(string path)
	{
		if (!File.Exists(path))
		{
			throw new FileNotFoundException("File not found!");
		}
		XmlGroup xmlGroup = new XmlGroup();
		xmlGroup.Load(path);
		return xmlGroup;
	}

	public bool StartResource(string resourceName)
	{
		return GameServer.ServerInstance.StartResource(resourceName);
	}

	public bool StopResource(string name)
	{
		return GameServer.ServerInstance.StopResource(name);
	}

	public bool IsResourceRunning(string resource)
	{
		return GameServer.RunningResources.Any((Resources r) => r.DirectoryName == resource);
	}

	public bool DoesResourceExist(string resource)
	{
		if (!resource.Contains(".."))
		{
			return Directory.Exists("resources" + Path.DirectorySeparatorChar + resource);
		}
		return false;
	}

	public string[] GetRunningResources()
	{
		return GameServer.RunningResources.Select((Resources r) => r.DirectoryName).ToArray();
	}

	public string[] GetAllResources()
	{
		return (from s in Directory.GetDirectories("resources")
			where File.Exists(s + "/meta.xml")
			select s).Select(Path.GetFileName).ToArray();
	}

	public string GetThisResource(Script scriptEngine)
	{
		return scriptEngine.ScriptingEngine.ResourceParent.DirectoryName;
	}
}
