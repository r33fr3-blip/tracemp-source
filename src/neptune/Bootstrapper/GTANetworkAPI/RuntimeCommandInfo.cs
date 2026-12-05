namespace GTANetworkAPI;

public class RuntimeCommandInfo
{
	public readonly string CommandHelpText;

	public readonly string CommandString;

	public bool GreedyArg { get; set; }

	public bool SensitiveInfo { get; set; }

	public bool ACLRequired { get; set; }

	public string Alias { get; set; }

	public object ClassInstance { get; set; }

	public ArgumentConversionDelegate ArgumentConverter { get; set; }

	public bool Hide { get; set; }

	public string Description { get; set; }

	public string Group { get; set; }

	public RuntimeCommandInfo(string command)
	{
		CommandString = command.TrimStart('/');
		CommandHelpText = null;
	}

	public RuntimeCommandInfo(string command, string helpText)
	{
		CommandString = command.TrimStart('/');
		CommandHelpText = helpText;
	}

	public RuntimeCommandInfo()
	{
		CommandString = null;
		CommandHelpText = null;
	}
}
