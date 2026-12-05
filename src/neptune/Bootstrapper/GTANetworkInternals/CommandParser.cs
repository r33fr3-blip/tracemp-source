using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class CommandParser
{
	public List<CommandConditionAttribute> Conditions;

	public bool ACLRequired;

	public bool Hide;

	public string[] Aliases;

	public string Command;

	public ArgumentConversionDelegate CustomArgumentParser;

	public string Description;

	public ScriptingEngine Engine;

	public object ClassInstance;

	public bool Greedy;

	public string Group;

	public MethodInfo Method;

	public ParameterInfo[] Parameters;

	public CommandInfo PublicInfo;

	public bool Sensitive;

	public string Usage;

	public string HelpText;

	public int OptionalArguments;

	public bool Parse(Player sender, string cmdRaw, string ourcmd, string[] args)
	{
		if (GameServer.GlobalDefaultCommandMessages && !Hide && (args.Length < Parameters.Length - OptionalArguments || (args.Length > Parameters.Length && !Greedy)))
		{
			NAPI.Chat.SendChatMessageToPlayer(sender, HelpText);
			return true;
		}
		if (GameServer.GlobalDefaultCommandMessages && !Hide && ACLRequired && !GameServer.ACLEnabled)
		{
			NAPI.Chat.SendChatMessageToPlayer(sender, "ERROR: ACL must be running!");
			return true;
		}
		if (Conditions != null)
		{
			bool flag = true;
			try
			{
				foreach (CommandConditionAttribute condition in Conditions)
				{
					if (!condition.Check(sender, ourcmd, cmdRaw))
					{
						flag = false;
						break;
					}
				}
			}
			catch (Exception)
			{
				flag = false;
			}
			if (!flag)
			{
				return true;
			}
		}
		object[] array = new object[Parameters.Length];
		array[0] = sender;
		for (int i = 1; i < Parameters.Length; i++)
		{
			if (args.Length <= i)
			{
				array[i] = Type.Missing;
				continue;
			}
			if (CustomArgumentParser != null)
			{
				try
				{
					object obj = CustomArgumentParser(Parameters[i].ParameterType, args[i]);
					if (obj != null)
					{
						array[i] = obj;
						continue;
					}
				}
				catch (ArgumentException ex2)
				{
					if (GameServer.GlobalDefaultCommandMessages && !Hide)
					{
						NAPI.Chat.SendChatMessageToPlayer(sender, string.IsNullOrWhiteSpace(ex2.Message) ? HelpText : ex2.Message);
					}
					return true;
				}
				catch (Exception exception)
				{
					if (GameServer.GlobalLogBadCommandParams)
					{
						Program.Output("UNHANDLED EXCEPTION WHEN PARSING COMMAND " + (Sensitive ? "[SENSITIVE INFO]" : cmdRaw) + " FROM PLAYER " + sender.Name);
						Program.Output(exception.Demystify().ToString());
					}
					if (GameServer.GlobalDefaultCommandMessages && !Hide)
					{
						NAPI.Chat.SendChatMessageToPlayer(sender, HelpText);
					}
					return true;
				}
			}
			if (Parameters[i].ParameterType == typeof(Player))
			{
				Player clientFromName = GameServer.ServerInstance.GetClientFromName(args[i]);
				if (clientFromName == null && GameServer.GlobalDefaultCommandMessages && !Hide)
				{
					NAPI.Chat.SendChatMessageToPlayer(sender, "~r~ERROR: ~w~ No player named \"" + args[i] + "\" has been found for argument \"" + Parameters[i].Name + "\"!");
					return true;
				}
				array[i] = clientFromName;
				continue;
			}
			if (Parameters[i].ParameterType.IsEnum)
			{
				object obj2;
				try
				{
					obj2 = Enum.Parse(Parameters[i].ParameterType, args[i], ignoreCase: true);
				}
				catch (ArgumentException)
				{
					if (GameServer.GlobalDefaultCommandMessages && !Hide)
					{
						NAPI.Chat.SendChatMessageToPlayer(sender, "~r~ERROR: ~w~ No value named \"" + args[i] + "\" has been found for argument \"" + Parameters[i].Name + "\"!");
					}
					return true;
				}
				array[i] = obj2;
				continue;
			}
			if (i == Parameters.Length - 1 && Greedy)
			{
				array[i] = string.Join(" ", args.Skip(i));
				continue;
			}
			try
			{
				array[i] = Convert.ChangeType(args[i], Parameters[i].ParameterType, CultureInfo.InvariantCulture);
			}
			catch (Exception exception2)
			{
				if (GameServer.GlobalLogBadCommandParams)
				{
					Program.Output("UNHANDLED EXCEPTION WHEN PARSING COMMAND " + (Sensitive ? "[SENSITIVE INFO]" : cmdRaw) + " FROM PLAYER " + sender.Name);
					Program.Output(exception2.Demystify().ToString());
				}
				if (GameServer.GlobalDefaultCommandMessages && !Hide)
				{
					NAPI.Chat.SendChatMessageToPlayer(sender, HelpText);
				}
				return true;
			}
		}
		try
		{
			Method.Invoke(ClassInstance, array);
		}
		catch (Exception exception3)
		{
			Program.Output("UNHANDLED EXCEPTION IN COMMAND " + Command + " FOR RESOURCE " + Engine.ResourceParent.DirectoryName);
			Program.Output(exception3.Demystify().ToString());
		}
		return true;
	}
}
