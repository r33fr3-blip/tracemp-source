using LinqToDB.Configuration;

namespace NeptuneEvo.Database;

internal sealed class ConnectionInfo : IConnectionStringSettings
{
	public string ConnectionString { get; }

	public string Name { get; }

	public string ProviderName { get; }

	public bool IsGlobal => false;

	public ConnectionInfo(string connectionName, string host, string user, string password, string database)
	{
		Name = connectionName;
		ProviderName = "MariaDB.10.MySqlConnector";
		ConnectionString = "Server=" + host + ";Database=" + database + ";User Id=" + user + ";Password=" + password + ";SslMode=None;Pooling=true;MinimumPoolSize=0;MaximumPoolSize=100;ConnectionTimeout=15;ConnectionIdleTimeout=30;ConnectionLifeTime=120;DefaultCommandTimeout=30;CancellationTimeout=2;ConnectionReset=false;DnsCheckInterval=0;Keepalive=10;Pipelining=true;UseAffectedRows=true;AllowUserVariables=true;TreatTinyAsBoolean=false;";
	}
}
