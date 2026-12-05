using NeptuneEvo.VehicleModel.ChipTuning.Classes;
using NeptuneEvo.VehicleModel.ChipTuning.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.VehicleModel.ChipTuning.Configs;

public class ChipTunConfig
{
	[JsonProperty("blip_sprite")]
	public uint BlipSprite = 446u;

	[JsonProperty("blip_color")]
	public byte BlipColor = 4;

	[JsonProperty("remove-handling-price-mult")]
	public decimal RemoveHandlingPriceMultiplayer = 0.5m;

	[JsonProperty("vehicle-price-mult")]
	public decimal VehiclePriceMultiplayer = 0.1m;

	[JsonProperty("positions")]
	public ExtPosition[] Positions = new ExtPosition[1]
	{
		new ExtPosition(110.481544, 6627.144, 30.731223, -135.0)
	};

	[JsonProperty("handling-settings")]
	public HandlingSettingsData[] HandlingSettings { get; set; } = new HandlingSettingsData[13]
	{
		new HandlingSettingsData("Привод", "fDriveBiasFront", 0m, 1m, 0.5m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Смещение тормозной силы", "fBrakeBiasFront", 0m, 1m, 0.05m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Сила ручного тормоза", "fHandBrakeForce", 0m, 2m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Резкость входа в поворот", "fTractionCurveMax", 0m, 4.95m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Сцепление в повороте", "fTractionCurveMin", 0m, 4.95m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Пробуксовка на старте", "fLowSpeedTractionLossMult", 0.15m, 5m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Кривая потеря боковой тяги", "fTractionCurveLateral", 0.05m, 0.95m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true)),
		new HandlingSettingsData("Диаметр колес", "wheelRadius", 1m, 1.1m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true), dependsOnDefault: true, 1m),
		new HandlingSettingsData("Ширина колес", "wheelWidth", 1m, 1.2m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true), dependsOnDefault: true, 1m),
		new HandlingSettingsData("Развал колес", "wheelCamber", -0.3m, 0m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true), dependsOnDefault: false, 0m),
		new HandlingSettingsData("Ширина колесной базы", "wheelTrackWidth", 1m, 1.2m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true), dependsOnDefault: true, 1m),
		new HandlingSettingsData("Высота подвески", "wheelHeight", -0.1m, 0.15m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true), dependsOnDefault: true, 0m),
		new HandlingSettingsData("Максимальный угол поворота колес", "fSteeringLock", 0.3m, 0.9m, 0.01m, new PriceSettings(25000000, isDonate: false, dependsVehicle: true))
	};

	[JsonProperty("controller-settings")]
	public ControllerSettingsData[] ControllerSettings { get; set; } = new ControllerSettingsData[1]
	{
		new ControllerSettingsData("Переключение стабилизации Т/С", "Переключатель стабилизации позволяет в ручном режиме управлять стабилизацией автомобиля на ходу, чтобы уходить в занос или восстанавливать сцепление с покрытием", ChipControllers.StabilizationSwitching, new PriceSettings(200000000, isDonate: false, dependsVehicle: true))
	};
}
