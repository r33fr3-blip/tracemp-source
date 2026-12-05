using GTANetworkAPI;
using NeptuneEvo.Businesses.VehicleMarket.Classes;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.VehicleMarket.Configs;

public class VehicleMarketConfig
{
	[JsonProperty("min_price")]
	public int MinPrice { get; set; } = 500;

	[JsonProperty("areas")]
	public Area[] Areas { get; set; } = new Area[1]
	{
		new Area(1, "Пляж", new Vector3(-1643f, -895f, 8f), 80f, new Position[42]
		{
			new Position(-1602.287, -885.97687, 9.666645, -40f),
			new Position(-1606.98459, -882.00758, 9.666645, -40f),
			new Position(-1611.68218, -878.03829, 9.666645, -40f),
			new Position(-1616.37977, -874.069, 9.666645, -40f),
			new Position(-1621.07736, -870.09971, 9.666645, -40f),
			new Position(-1625.77495, -866.13042, 9.666645, -40f),
			new Position(-1630.47254, -862.16113, 9.666645, -40f),
			new Position(-1634.4133, -859.3642, 9.666645, -40f),
			new Position(-1639.11089, -855.39491, 9.666645, -40f),
			new Position(-1643.80848, -851.42562, 9.666645, -40f),
			new Position(-1648.50607, -847.45633, 9.666645, -40f),
			new Position(-1653.20366, -843.48704, 9.666645, -40f),
			new Position(-1657.90125, -839.51775, 9.666645, -40f),
			new Position(-1662.5988399999999, -835.54846, 9.666645, -40f),
			new Position(-1615.0804, -901.13997, 9.666645, -40f),
			new Position(-1619.77799, -897.17068, 9.666645, -40f),
			new Position(-1624.47558, -893.20139, 9.666645, -40f),
			new Position(-1629.17317, -889.2321, 9.666645, -40f),
			new Position(-1633.87076, -885.26281, 9.666645, -40f),
			new Position(-1638.56835, -881.29352, 9.666645, -40f),
			new Position(-1643.26594, -877.32423, 9.666645, -40f),
			new Position(-1647.2067, -874.5273, 9.666645, -40f),
			new Position(-1651.90429, -870.55801, 9.666645, -40f),
			new Position(-1656.60188, -866.58872, 9.666645, -40f),
			new Position(-1661.29947, -862.61943, 9.666645, -40f),
			new Position(-1665.99706, -858.65014, 9.666645, -40f),
			new Position(-1670.69465, -854.68085, 9.666645, -40f),
			new Position(-1675.39224, -850.71156, 9.666645, -40f),
			new Position(-1627.8738, -916.3030699999999, 9.666645, -40f),
			new Position(-1632.57139, -912.3337799999999, 9.666645, -40f),
			new Position(-1637.26898, -908.3644899999999, 9.666645, -40f),
			new Position(-1641.96657, -904.3951999999999, 9.666645, -40f),
			new Position(-1646.66416, -900.4259099999999, 9.666645, -40f),
			new Position(-1651.36175, -896.4566199999999, 9.666645, -40f),
			new Position(-1656.05934, -892.4873299999999, 9.666645, -40f),
			new Position(-1660.0001, -889.6904, 9.666645, -40f),
			new Position(-1664.69769, -885.72111, 9.666645, -40f),
			new Position(-1669.39528, -881.75182, 9.666645, -40f),
			new Position(-1674.09287, -877.78253, 9.666645, -40f),
			new Position(-1678.79046, -873.81324, 9.666645, -40f),
			new Position(-1683.48805, -869.84395, 9.666645, -40f),
			new Position(-1688.18564, -865.87466, 9.666645, -40f)
		})
	};
}
