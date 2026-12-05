using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class MonthlyLoginLegacyRoutes : Script
{
	[CustomEvent("server.rl.day.load")]
	public static void Load(ExtPlayer player)
	{
		MonthlyLoginReward.OnRewardsList(player);
	}

	[CustomEvent("server.rl.day.take")]
	public static void ClaimDay(ExtPlayer player, int slotId)
	{
		MonthlyLoginReward.OnClaim(player);
	}

	[CustomEvent("server.everydayaward.open")]
	public static void Open(ExtPlayer player, bool isInit = false)
	{
		if (isInit)
		{
			Main.Compensation(player);
		}
		ClientEvents.client_rewardslist_legacyOpen(player, isInit);
	}

	[CustomEvent("server.everydayaward.checkbox")]
	public static void ShowLocation(ExtPlayer player)
	{
		Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Календарь находится в F2 → Задания → Календарь.", 3000);
	}

	[CustomEvent("server.everydayaward.take")]
	public static void Claim(ExtPlayer player)
	{
		MonthlyLoginReward.OnClaim(player);
	}
}
