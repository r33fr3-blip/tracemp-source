using System;
using System.Threading.Tasks;
using NeptuneEvo.Events;
using NeptuneEvo.Minigames.Dice;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

public static class BetEscrowGameCancel
{
	private static readonly nLog Log = new nLog("MoneySystem.BetEscrowGameCancel");

	public static Task CancelHeldGamesForWipeAsync(int uuid)
	{
		if (uuid <= 0)
		{
			return Task.CompletedTask;
		}
		return Trigger.RunOnMainThreadAsync(() =>
		{
			try
			{
				Controller.CancelHeldForWipe(uuid);
			}
			catch (Exception ex)
			{
				Log.Write($"Dice cancel uuid={uuid}: {ex.Message}");
			}
			try
			{
				StreetRace.CancelHeldForWipe(uuid);
			}
			catch (Exception ex2)
			{
				Log.Write($"StreetRace cancel uuid={uuid}: {ex2.Message}");
			}
			try
			{
				Airsoft.CancelHeldForWipe(uuid);
			}
			catch (Exception ex3)
			{
				Log.Write($"Airsoft cancel uuid={uuid}: {ex3.Message}");
			}
		}, "CancelHeldGamesForWipeAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\MoneySystem\\BetEscrowGameCancel.cs", 20);
	}
}
