using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.CustomEvents;

public class SchemaAdminCommands : Script
{
	[Command("reloadschema")]
	public void ReloadSchemaCmd(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.AdminLVL < 6)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		EventCatalog.Reload();
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Schema reloaded: {EventCatalog.Count} ({EventCatalog.LastSource})", 5000);
	}
}
