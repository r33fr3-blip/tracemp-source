using System;
using System.Collections.Generic;
using LinqToDB.Configuration;
using LinqToDB.Data;
using NeptuneEvo.Database;
using Redage.SDK.Models;

namespace Database;

public sealed class LinqServerDbFactory : IServerDbFactory
{
	public const string MainConfiguration = "MainDB";

	public const string ConfigConfiguration = "ConfigDB";

	public const string WebSiteConfiguration = "WebSiteBD";

	public static void ConfigureFromMysqlSettings(MysqlSettings mainDb)
	{
		if (mainDb == null)
		{
			throw new ArgumentNullException("mainDb");
		}
		List<IConnectionStringSettings> list = new List<IConnectionStringSettings>
		{
			new ConnectionInfo("MainDB", mainDb.Server, mainDb.User, mainDb.Password, mainDb.DataBase),
			new ConnectionInfo("ConfigDB", mainDb.Server, mainDb.User, mainDb.Password, mainDb.DataBase + "config"),
			new ConnectionInfo("WebSiteBD", mainDb.Server, mainDb.User, mainDb.Password, "trace_website")
		};
		foreach (Mysql other in mainDb.OtherList)
		{
			list.Add(new ConnectionInfo(other.Name, other.Server, other.User, other.Password, other.DataBase));
		}
		DataConnection.DefaultSettings = new DatabaseSettings(list.ToArray());
		ServerDb.SetFactory(new LinqServerDbFactory());
	}

	public ServerBD OpenMain()
	{
		return new ServerBD("MainDB");
	}

	public ServerBD Open(string configuration)
	{
		return new ServerBD(configuration);
	}

	public ConfigBD OpenConfig()
	{
		return new ConfigBD("ConfigDB");
	}

	public WebSiteBD OpenWebSite()
	{
		return new WebSiteBD("WebSiteBD");
	}
}
