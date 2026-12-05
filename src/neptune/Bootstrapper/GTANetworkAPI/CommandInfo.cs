using System.Linq;
using System.Reflection;

namespace GTANetworkAPI;

public struct CommandInfo
{
	public string Command;

	public string CustomUsage;

	public string Usage;

	public string[] Aliases;

	public bool Greedy;

	public ParameterInfo[] Parameters;

	public bool Sensitive;

	public bool ACLRequired;

	public bool Hide;

	public string Description;

	public string Group;

	public CommandInfo(string cmd, ParameterInfo[] param, CommandAttribute from)
	{
		Command = cmd;
		CustomUsage = from.CommandHelpText;
		Parameters = param;
		Aliases = (string.IsNullOrEmpty(from.Alias) ? new string[0] : from.Alias.Split(','));
		Greedy = from.GreedyArg;
		Sensitive = from.SensitiveInfo;
		ACLRequired = from.ACLRequired;
		Hide = from.Hide;
		Description = from.Description;
		Group = from.Group;
		if (Parameters.Length > 1)
		{
			int paramCounter = 0;
			Usage = " [" + (from par in Parameters.Skip(1)
				select (!par.IsOptional) ? par.Name : (par.Name + "?")).Aggregate((string prev, string next) => prev + ((paramCounter++ == 0) ? "]" : "") + " [" + next + "]") + ((Parameters.Length == 2) ? "]" : "");
		}
		else
		{
			Usage = "";
		}
	}

	public CommandInfo(string cmd, ParameterInfo[] param, RuntimeCommandInfo from)
	{
		Command = cmd;
		CustomUsage = from.CommandHelpText;
		Parameters = param;
		Aliases = (string.IsNullOrEmpty(from.Alias) ? new string[0] : from.Alias.Split(','));
		Greedy = from.GreedyArg;
		Sensitive = from.SensitiveInfo;
		ACLRequired = from.ACLRequired;
		Hide = from.Hide;
		Description = from.Description;
		Group = from.Group;
		if (Parameters.Length > 1)
		{
			int paramCounter = 0;
			Usage = " [" + (from par in Parameters.Skip(1)
				select (!par.IsOptional) ? par.Name : (par.Name + "?")).Aggregate((string prev, string next) => prev + ((paramCounter++ == 0) ? "]" : "") + " [" + next + "]") + ((Parameters.Length == 2) ? "]" : "");
		}
		else
		{
			Usage = "";
		}
	}
}
