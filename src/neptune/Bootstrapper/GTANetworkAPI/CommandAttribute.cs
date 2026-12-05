using System;

namespace GTANetworkAPI;

[AttributeUsage(AttributeTargets.Method)]
public class CommandAttribute : Attribute
{
	public readonly string CommandHelpText;

	public readonly string CommandString;

	public bool GreedyArg { get; set; }

	public bool SensitiveInfo { get; set; }

	public bool ACLRequired { get; set; }

	public string Alias { get; set; }

	public string ArgumentConverter { get; set; }

	public bool Hide { get; set; }

	public string Description { get; set; }

	public string Group { get; set; }

	public CommandAttribute(string command)
	{
		CommandString = command.TrimStart('/');
		CommandHelpText = null;
	}

	public CommandAttribute(string command, string helpText)
	{
		CommandString = command.TrimStart('/');
		CommandHelpText = helpText;
	}

	public CommandAttribute()
	{
		CommandString = null;
		CommandHelpText = null;
	}
}
