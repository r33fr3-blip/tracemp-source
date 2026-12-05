using System;
using System.IO;
using System.Net.Sockets;
using MySqlConnector;

namespace Redage.SDK;

public static class MySqlTransient
{
	public static bool ShouldRetry(Exception exception)
	{
		for (Exception ex = exception; ex != null; ex = ex.InnerException)
		{
			if (ex is OperationCanceledException || ex is TimeoutException)
			{
				return false;
			}
			if (ex is MySqlException ex2)
			{
				string text = ex2.Message ?? "";
				if (text.IndexOf("Command Timeout expired", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Connect Timeout expired", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Connection Timeout expired", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return false;
				}
			}
			if (ex is SocketException || ex is IOException || ex is EndOfStreamException)
			{
				return true;
			}
			if (ex is MySqlException ex3 && (ex3.IsTransient || IsTransientMySqlNumber(ex3.Number)))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsTransientMySqlNumber(int number)
	{
		switch (number)
		{
		case 0:
		case 1042:
		case 1043:
		case 1077:
		case 1152:
		case 1158:
		case 1159:
		case 1160:
		case 1161:
		case 1184:
		case 1205:
		case 1213:
		case 2002:
		case 2003:
		case 2006:
		case 2013:
		case 2055:
			return true;
		default:
			return false;
		}
	}
}
