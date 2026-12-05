using System.Collections.Generic;
using System.Linq;
using LinqToDB.Configuration;

namespace NeptuneEvo.Database;

internal class DatabaseSettings : ILinqToDBSettings
{
	private readonly IConnectionStringSettings[] _connectionStrings;

	public IEnumerable<IDataProviderSettings> DataProviders => Enumerable.Empty<IDataProviderSettings>();

	public string DefaultConfiguration => "MariaDB.10.MySqlConnector";

	public string DefaultDataProvider => "MariaDB.10.MySqlConnector";

	public IEnumerable<IConnectionStringSettings> ConnectionStrings => _connectionStrings;

	public DatabaseSettings(IConnectionStringSettings[] connectionStrings)
	{
		_connectionStrings = connectionStrings;
	}
}
