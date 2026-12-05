using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Voice;

public class VoiceRadioHandlers : Script
{
	[CustomEvent("TakeWalkieTalkie_server")]
	public static void TakeWalkieTalkie_server(ExtPlayer player)
	{
		VoiceRadioService.TakeWalkieTalkieServer(player);
	}

	[CustomEvent("PressedDangerButton")]
	public static void PressedDangerButton(ExtPlayer player)
	{
		VoiceRadioService.PressedDangerButton(player);
	}

	[CustomEvent("UpdateWalkieTalkieFrequency")]
	public static void UpdateWalkieTalkieFrequency(ExtPlayer player, int value)
	{
		if (InboundArgs.UpdateWalkieTalkieFrequencyArgs.TryParse(new object[1] { value }, out var dto, out var _))
		{
			value = dto.A0;
			VoiceRadioService.UpdateWalkieTalkieFrequency(player, value);
		}
	}

	[CustomEvent("addRadio")]
	public static void AddRadio(ExtPlayer player)
	{
		VoiceRadioService.AddRadio(player);
	}

	[CustomEvent("disableRadio")]
	public static void DisableRadio(ExtPlayer player)
	{
		VoiceRadioService.DisableRadio(player);
	}
}
