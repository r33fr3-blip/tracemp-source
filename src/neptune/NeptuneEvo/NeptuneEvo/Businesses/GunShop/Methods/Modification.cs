using GTANetworkAPI;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Businesses.GunShop.Methods;

public class Modification : Script
{
	[CustomEvent("e-dev.gun-shop.buy-modification")]
	public static void Buy(ExtPlayer player, string weaponProductName, int modificationType, string componentHash, string paymentType)
	{
		NeptuneEvo.Businesses.GunShop.Methods.Buy.UnlockBuyUi(player);
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Обвесы доступны через крафт и награды.", 3000);
	}
}
