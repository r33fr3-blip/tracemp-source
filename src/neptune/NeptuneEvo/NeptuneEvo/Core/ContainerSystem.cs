using GTANetworkAPI;
using NeptuneEvo.Businesses.Containers;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class ContainerSystem : Script
{
	[Command("cont", "/cont ~o~[true/false]")]
	public void ChangeStateContainers(ExtPlayer player, bool state)
	{
		if (CommandsAccess.CanUseCmd(player, "cont"))
		{
			if (!state)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.Bottom, "Legacy instant-buy контейнеры отключены. Используйте /startcont.", 3000);
				return;
			}
			Manager.TryStart();
			Notify.Send(player, NotifyType.Success, NotifyPosition.Bottom, "Аукцион контейнеров запущен.", 3000);
		}
	}

	[Interaction(ColShapeEnums.ContainerSys, false, false)]
	public static void OpenMenuContainer(ExtPlayer player, int id)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Legacy контейнеры отключены", 3000);
	}

	[CustomEvent("openContainer")]
	public static void OpenContainer(ExtPlayer player, int id)
	{
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Legacy контейнеры отключены", 3000);
	}
}
