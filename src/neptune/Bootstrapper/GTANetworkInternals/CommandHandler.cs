using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class CommandHandler
{
	public CommandCollection[] CachedList;

	public Dictionary<string, CommandParser> InjectedCommands { get; set; }

	public Dictionary<string, CommandCollection> Commands { get; set; }

	public Dictionary<string, CommandParser> CachedCommands { get; set; }

	public CommandHandler()
	{
		InjectedCommands = new Dictionary<string, CommandParser>();
		Commands = new Dictionary<string, CommandCollection>();
		CachedCommands = new Dictionary<string, CommandParser>();
	}

	public void Reload()
	{
		CachedList = Commands.Values.ToArray();
		CachedCommands = new Dictionary<string, CommandParser>();
		for (int i = 0; i < CachedList.Length; i++)
		{
			foreach (KeyValuePair<string, CommandParser> resourceCommand in CachedList[i].ResourceCommands)
			{
				CachedCommands[resourceCommand.Key] = resourceCommand.Value;
			}
		}
		foreach (KeyValuePair<string, CommandParser> injectedCommand in InjectedCommands)
		{
			CachedCommands[injectedCommand.Key] = injectedCommand.Value;
		}
	}

	public void RegisterRuntime(MethodInfo method, RuntimeCommandInfo cmd)
	{
		ParameterInfo[] parameters = method.GetParameters();
		CommandParser commandParser = new CommandParser
		{
			Command = (string.IsNullOrWhiteSpace(cmd.CommandString) ? method.Name.ToLower() : cmd.CommandString),
			Greedy = cmd.GreedyArg,
			Engine = null,
			ClassInstance = cmd.ClassInstance,
			Parameters = parameters,
			Method = method,
			Sensitive = cmd.SensitiveInfo,
			ACLRequired = cmd.ACLRequired,
			Usage = cmd.CommandHelpText,
			Hide = cmd.Hide,
			Description = cmd.Description,
			Group = cmd.Group
		};
		if (!string.IsNullOrEmpty(commandParser.Usage))
		{
			commandParser.HelpText = commandParser.Usage;
		}
		else if (commandParser.Parameters.Length > 1)
		{
			int paramCounter = 0;
			commandParser.HelpText = "USAGE: /" + commandParser.Command + " [" + (from param in commandParser.Parameters.Skip(1)
				select (!param.IsOptional) ? param.Name : (param.Name + "?")).Aggregate((string prev, string next) => prev + ((paramCounter++ == 0) ? "]" : "") + " [" + next + "]") + ((commandParser.Parameters.Length == 2) ? "]" : "");
		}
		else
		{
			commandParser.HelpText = "USAGE: /" + commandParser.Command;
		}
		commandParser.OptionalArguments = commandParser.Parameters.Skip(1).Count((ParameterInfo p) => p.IsOptional);
		commandParser.PublicInfo = new CommandInfo(commandParser.Command, parameters, cmd);
		if (cmd.ArgumentConverter != null)
		{
			commandParser.CustomArgumentParser = cmd.ArgumentConverter;
		}
		if (!string.IsNullOrEmpty(cmd.Alias))
		{
			commandParser.Aliases = cmd.Alias.Split(',').ToArray();
			string[] aliases = commandParser.Aliases;
			foreach (string key in aliases)
			{
				InjectedCommands[key] = commandParser;
			}
		}
		InjectedCommands[commandParser.Command] = commandParser;
		Reload();
	}

	public void UnregisterRuntime(string commandName)
	{
		if (InjectedCommands.ContainsKey(commandName))
		{
			InjectedCommands.Remove(commandName);
		}
		Reload();
	}

	public void Register(Resources res)
	{
		Commands.Set(res.DirectoryName, new CommandCollection(res));
		Reload();
	}

	public void Unregister(string resource)
	{
		Commands.Remove(resource);
		Reload();
	}

	public string[] GetResourceCommands(string resource)
	{
		if (!Commands.ContainsKey(resource))
		{
			return new string[0];
		}
		return Commands[resource].ResourceCommands.Keys.Select((string cmds) => cmds.ToLower()).ToArray();
	}

	public CommandInfo[] GetResourceCommandInfos(string resource)
	{
		if (!Commands.ContainsKey(resource))
		{
			return new CommandInfo[0];
		}
		return Commands[resource].ResourceCommands.Values.Select((CommandParser cmds) => cmds.PublicInfo).ToArray();
	}

	public CommandInfo GetCommandInfo(string resource, string command)
	{
		if (Commands.ContainsKey(resource))
		{
			return Commands[resource].ResourceCommands.Values.FirstOrDefault((CommandParser cmds) => cmds.Command.ToLower() == command.ToLower())?.PublicInfo ?? default(CommandInfo);
		}
		return default;
	}

	public bool Parse(Player sender, string rawCommand)
	{
		if (string.IsNullOrWhiteSpace(rawCommand))
		{
			return false;
		}
		rawCommand = rawCommand.TrimEnd();
		string[] array = rawCommand.Split();
		string text = array[0].ToLower();
		if (CachedCommands.TryGetValue(text, out var value))
		{
			return value.Parse(sender, rawCommand, text, array);
		}
		return false;
	}
}
