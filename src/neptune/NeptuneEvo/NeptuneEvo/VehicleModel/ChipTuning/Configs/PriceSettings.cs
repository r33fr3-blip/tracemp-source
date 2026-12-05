using System;
using System.Threading;
using System.Threading.Tasks;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.VehicleModel.ChipTuning.Configs;

public class PriceSettings
{
	private static int _moneyAttemptSeq;

	[JsonProperty("cost")]
	public int Cost { get; set; }

	[JsonProperty("isDonate")]
	public bool IsDonate { get; set; }

	[JsonProperty("depends_vehicle")]
	public bool DependsVehicle { get; set; }

	public PriceSettings(int cost, bool isDonate, bool dependsVehicle)
	{
		Cost = cost;
		IsDonate = isDonate;
		DependsVehicle = dependsVehicle;
	}

	public async Task<bool> CanPayAsync(ExtPlayer player, int vehiclePrice, int salonPrice, bool isRemove, string message)
	{
		int num;
		if (isRemove)
		{
			num = Convert.ToInt32(Math.Truncate((decimal)Cost + (DependsVehicle ? ((decimal)vehiclePrice * Controller.Config.VehiclePriceMultiplayer) : 1m)) * Controller.Config.RemoveHandlingPriceMultiplayer);
		}
		else
		{
			num = Convert.ToInt32(Math.Truncate((decimal)salonPrice * 0.05m));
			if (num < Cost)
			{
				num = Cost;
			}
		}
		if (IsDonate)
		{
			if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -num, message).ConfigureAwait(continueOnCapturedContext: false)).Item1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно средств", 3000);
				return false;
			}
			return true;
		}
		int uUID = player.GetUUID();
		string operationKey = EconomyOperationKeys.ForAttempt("chiptuning", "pay", uUID, $"amt:{num}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
		if (!(await EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "chiptuning", "pay", num, message ?? "chipTuning").ConfigureAwait(continueOnCapturedContext: false)))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно средств", 3000);
			return false;
		}
		return true;
	}
}
