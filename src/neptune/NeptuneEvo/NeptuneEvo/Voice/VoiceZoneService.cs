using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Voice;

public static class VoiceZoneService
{
	public static void SetVoiceZone(ExtPlayer player, int value = 0, bool addMicroToHand = false)
	{
		if (player == null || !player.Exists || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (value == 0)
		{
			player.ResetSharedData("VoiceDist");
			if (Attachments.HasAttachment(player, Attachments.AttachmentsName.News_mic))
			{
				Attachments.RemoveAttachment(player, Attachments.AttachmentsName.News_mic);
				if (!player.IsInVehicle)
				{
					Trigger.StopUpperBodyAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop");
				}
				Main.OffAntiAnim(player);
			}
			return;
		}
		player.SetSharedData("VoiceDist", value);
		if (!addMicroToHand)
		{
			return;
		}
		if (WorkToolHandLogic.ShouldBlockNewHandEquip(player, ItemId.Microphone))
		{
			WorkToolHandLogic.NotifyHandsBusy(player);
			return;
		}
		Commands.RPChat("sme", player, "достал" + (characterData.Gender ? "" : "а") + " Микрофон");
		Attachments.AddAttachment(player, Attachments.AttachmentsName.News_mic);
		if (!player.IsInVehicle)
		{
			Trigger.PlayAnimation(player, "anim@heists@humane_labs@finale@keycards", "ped_b_enter_loop", 49);
		}
	}
}
