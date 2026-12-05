namespace Redage.SDK.Models;

public class PricesSettings
{
	public int[] FireworkPrices = new int[4] { 150, 500, 1000, 2000 };

	public int[] InstrumentPrices = new int[4] { 400000, 400000, 1250, 2250 };

	public int[] FurtinurePrices = new int[40]
	{
		1500, 1500, 1500, 10000, 1000, 1000, 1000, 1000, 1000, 10000,
		10000, 10000, 500, 500, 500, 500, 500, 500, 750, 750,
		750, 750, 1000, 750, 2500, 10000, 1000, 10000, 25000, 50000,
		2500, 100000, 15000, 250, 1500, 500, 500, 500, 500, 500
	};

	public int[] GaragesPrice = new int[9] { 8000, 12000, 20000, 35000, 50000, 175000, 10000, 25000, 50000 };

	public long CreateOrgPrice = 10000000000L;

	public int FirstOrgPrice = 100000;

	public int SecondOrgPrice = 5000;

	public int StockPrice = 50000;

	public int UpdateTypeOrganization = 1999;

	public int UpdateOrganizationLeader = 250;

	public int UpdateOrganizationName = 9999;

	public long UpdateOrganizationInfo = 200000L;

	public int PosobieNew = 25;

	public int PosobieOld = 50;

	public int MaxOgrableine = 30000000;

	public int GovPaydayBaseSalary = 50000;

	public int GovNightStartHour = 2;

	public int GovNightEndHour = 7;

	public float GovNightPaydayMultiplier = 0.25f;
}
