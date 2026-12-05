using System;
using GTANetworkInternals;

namespace GTANetworkMethods;

public class Log
{
	public void Exception(string exceptionText)
	{
		Program.LogException(Environment.NewLine + $"==================[{DateTime.Now}]==================" + Environment.NewLine + exceptionText + Environment.NewLine + "=========================================================");
	}
}
