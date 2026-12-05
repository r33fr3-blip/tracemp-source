using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Chars;

public static class ArmyLockpickAccess
{
	public static bool HasInInventory(ExtPlayer player)
	{
		ItemStruct itemStruct = Repository.isItem(player, "inventory", ItemId.ArmyLockpick);
		if (itemStruct?.Item != null)
		{
			return itemStruct.Item.Count > 0;
		}
		return false;
	}

	public static bool TryRequireInInventory(ExtPlayer player)
	{
		if (HasInInventory(player))
		{
			return true;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && Repository.getCountItem($"char_{characterData.UUID}", ItemId.ArmyLockpick) > 0)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ArmyLockpickInBackpack), 3000);
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoArmyLockpick), 3000);
		return false;
	}
}
