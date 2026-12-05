using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class CommandCollection
{
	public Resources Resource;

	public Dictionary<string, CommandParser> ResourceCommands = new Dictionary<string, CommandParser>();

	public CommandCollection(Resources res)
	{
		Resource = res;
		string text = "";
		int num = 0;
		foreach (ScriptingEngine engine in res.Engines)
		{
			text = engine.ResourceParent.DirectoryName;
			List<MethodInfo> list = (from ifo in engine.CompiledScript.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				where ifo.CustomAttributes.Any((CustomAttributeData att) => att.AttributeType == typeof(CommandAttribute))
				select ifo).ToList();
			if (list.Any())
			{
				Program.Output($"{text}: loading commands.. found {list.Count} command(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
			}
			foreach (MethodInfo item in list)
			{
				num++;
				CommandAttribute customAttribute = item.GetCustomAttribute<CommandAttribute>();
				List<CommandConditionAttribute> list2 = item.GetCustomAttributes<CommandConditionAttribute>().ToList();
				ParameterInfo[] parameters = item.GetParameters();
				CommandParser commandParser = new CommandParser
				{
					Conditions = ((Enumerable.Count(list2) == 0) ? null : list2),
					Command = (string.IsNullOrWhiteSpace(customAttribute.CommandString) ? item.Name.ToLower() : customAttribute.CommandString),
					Greedy = customAttribute.GreedyArg,
					Engine = engine,
					ClassInstance = engine.CompiledScript,
					Parameters = parameters,
					Method = item,
					Sensitive = customAttribute.SensitiveInfo,
					ACLRequired = customAttribute.ACLRequired,
					Usage = customAttribute.CommandHelpText,
					Hide = customAttribute.Hide,
					Description = customAttribute.Description,
					Group = customAttribute.Group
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
				commandParser.PublicInfo = new CommandInfo(commandParser.Command, parameters, customAttribute);
				if (!string.IsNullOrEmpty(customAttribute.ArgumentConverter))
				{
					Script compiledScript = engine.CompiledScript;
					if (customAttribute.ArgumentConverter.IndexOf('.') != -1)
					{
						string[] spl = customAttribute.ArgumentConverter.Split('.');
						ScriptingEngine scriptingEngine = Resource.Engines.FirstOrDefault((ScriptingEngine r) => r.Filename == spl[0]);
						if (scriptingEngine != null)
						{
							compiledScript = scriptingEngine.CompiledScript;
						}
					}
					Delegate obj = Delegate.CreateDelegate(typeof(ArgumentConversionDelegate), compiledScript, compiledScript.GetType().GetMethod(customAttribute.ArgumentConverter));
					commandParser.CustomArgumentParser = (ArgumentConversionDelegate)obj;
				}
				if (!string.IsNullOrEmpty(customAttribute.Alias))
				{
					commandParser.Aliases = customAttribute.Alias.Split(',').ToArray();
					string[] aliases = commandParser.Aliases;
					foreach (string text2 in aliases)
					{
						if (ResourceCommands.ContainsKey(text2))
						{
							Program.Output(text + ": command '" + text2 + "' already exists!", System.Drawing.Color.Yellow, text + ":", System.Drawing.Color.CadetBlue);
						}
						else
						{
							ResourceCommands.Add(text2, commandParser);
						}
					}
				}
				if (ResourceCommands.ContainsKey(commandParser.Command))
				{
					Program.Output(text + ": command '" + commandParser.Command + "' already exists!", System.Drawing.Color.Yellow, text + ":", System.Drawing.Color.CadetBlue);
				}
				else
				{
					ResourceCommands.Add(commandParser.Command, commandParser);
				}
			}
		}
		if (ResourceCommands.Any())
		{
			Program.Output($"{text}: loaded {num} commands(s)", System.Drawing.Color.Gray, text + ":", System.Drawing.Color.CadetBlue);
		}
	}
}
