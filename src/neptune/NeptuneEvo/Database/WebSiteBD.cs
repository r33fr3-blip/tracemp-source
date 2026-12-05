using LinqToDB;
using LinqToDB.Data;

namespace Database;

public class WebSiteBD : DataConnection
{
	public ITable<RubDonations> RubDonations => this.GetTable<RubDonations>();

	public ITable<Verifyconfirmhandlers> Verifyconfirmhandler => this.GetTable<Verifyconfirmhandlers>();

	public ITable<Verifyconfirms> Verifyconfirm => this.GetTable<Verifyconfirms>();

	public WebSiteBD()
	{
	}

	public WebSiteBD(string configuration)
		: base(configuration)
	{
	}

	public WebSiteBD(DataOptions options)
		: base(options)
	{
	}

	public WebSiteBD(DataOptions<WebSiteBD> options)
		: base(options.Options)
	{
	}
}
