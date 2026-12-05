namespace Database;

public interface IServerDbFactory
{
	ServerBD OpenMain();

	ServerBD Open(string configuration);

	ConfigBD OpenConfig();

	WebSiteBD OpenWebSite();
}
