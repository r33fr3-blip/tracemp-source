using System;

namespace Database;

public static class ServerDb
{
	private static IServerDbFactory _factory = new LinqServerDbFactory();

	public static IServerDbFactory Factory => _factory;

	public static void SetFactory(IServerDbFactory factory)
	{
		_factory = factory ?? throw new ArgumentNullException("factory");
	}

	public static ServerBD OpenMain()
	{
		return _factory.OpenMain();
	}

	public static ServerBD Open(string configuration)
	{
		return _factory.Open(configuration);
	}

	public static ConfigBD OpenConfig()
	{
		return _factory.OpenConfig();
	}

	public static WebSiteBD OpenWebSite()
	{
		return _factory.OpenWebSite();
	}
}
