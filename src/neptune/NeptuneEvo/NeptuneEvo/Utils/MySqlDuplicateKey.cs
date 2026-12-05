using System;
using System.Threading.Tasks;
using MySqlConnector;

namespace NeptuneEvo.Utils;

public static class MySqlDuplicateKey
{
	public static bool Is(Exception ex)
	{
		for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
		{
			if (ex2 is MySqlException { Number: 1062 })
			{
				return true;
			}
			if (ex2.Message != null && ex2.Message.IndexOf("Duplicate entry", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public static async Task InsertOrUpdate(Func<Task> insert, Func<Task> updateOnDuplicate)
	{
		try
		{
			await insert();
		}
		catch (Exception ex) when (Is(ex))
		{
			await updateOnDuplicate();
		}
	}
}
