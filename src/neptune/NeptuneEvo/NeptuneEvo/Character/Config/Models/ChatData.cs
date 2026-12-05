using System.Collections.Generic;

namespace NeptuneEvo.Character.Config.Models;

public class ChatData
{
	public const byte VoiceVolumePercentMax = 200;

	public bool Timestamp { get; set; }

	public bool ChatShadow { get; set; } = true;

	public byte Fontsize { get; set; } = 14;

	public byte ChatOpacity { get; set; } = 100;

	public byte Chatalpha { get; set; } = 100;

	public byte Pagesize { get; set; } = 10;

	public byte Widthsize { get; set; } = 100;

	public byte Transition { get; set; } = 3;

	public byte ChatTheme { get; set; }

	public byte ChatBorderType { get; set; }

	public byte ChatFontWeight { get; set; } = 2;

	public byte ChatTimestampMode { get; set; }

	public string ChatColorBg { get; set; } = "7F63BCB3";

	public string ChatColorText { get; set; } = "FFFFFFFF";

	public byte ChatFontShadow { get; set; } = 1;

	public float ChatFontShadowAlpha { get; set; } = 1f;

	public byte ChatLinesMargin { get; set; } = 1;

	public byte ChatLineHeight { get; set; } = 5;

	public int ChatWidthPx { get; set; } = 700;

	public int ChatHeightPx { get; set; } = 250;

	public bool ChatFiltersEnabled { get; set; } = true;

	public bool ChatPrefixGlobal { get; set; } = true;

	public bool ChatPrefixOrg { get; set; } = true;

	public bool ChatPrefixFam { get; set; } = true;

	public bool ChatPrefixDep { get; set; } = true;

	public byte ChatCmdsSettings { get; set; }

	public bool ChatCmdAutoDetect { get; set; } = true;

	public List<string> ChatCmdsOrder { get; set; } = new List<string> { "report", "b", "me", "do", "try" };

	public byte WalkStyle { get; set; }

	public byte FacialEmotion { get; set; }

	public bool Deaf { get; set; }

	public bool TagsHead { get; set; } = true;

	public bool HudToggled { get; set; } = true;

	public bool HudStats { get; set; } = true;

	public bool HudSpeed { get; set; } = true;

	public byte HudSpeedmetr { get; set; } = 1;

	public bool HudOnline { get; set; } = true;

	public bool HudLocation { get; set; } = true;

	public bool HudKey { get; set; } = true;

	public bool HudMap { get; set; } = true;

	public bool HudCompass { get; set; }

	public bool HudAmmoCounter { get; set; } = true;

	public bool HudDriftCounter { get; set; }

	public byte HudDailyRewardMode { get; set; }

	public byte HudLuckyWheelMode { get; set; }

	public byte VolumeInterface { get; set; } = 100;

	public byte VolumeHitmarker { get; set; } = 5;

	public byte VolumeQuest { get; set; } = 50;

	public byte VolumeAmbient { get; set; } = 35;

	public byte VolumeAmbientMusic { get; set; } = 35;

	public bool AmbientMusicEnabled { get; set; } = true;

	public byte VolumeAnimMusic { get; set; } = 100;

	public bool AnimMusicEnabled { get; set; } = true;

	public byte VolumePhoneRadio { get; set; } = 50;

	public byte VolumeVoice { get; set; } = 100;

	public byte VolumeVoiceChat { get; set; } = 100;

	public byte VolumeRadio { get; set; } = 70;

	public byte VolumeBoombox { get; set; } = 70;

	public byte VolumeCinema { get; set; } = 50;

	public byte VolumeVehicleRadio { get; set; } = 50;

	public List<int> VehicleRadioFavorites { get; set; } = new List<int>();

	public List<string> ShopFavorites { get; set; } = new List<string>();

	public List<string> PhoneCarFavorites { get; set; } = new List<string>();

	public byte DistancePlayer { get; set; } = 50;

	public byte DistanceVehicle { get; set; } = 50;

	public bool cPToggled { get; set; }

	public byte cPWidth { get; set; } = 2;

	public byte cPGap { get; set; } = 2;

	public bool cPDot { get; set; } = true;

	public byte cPThickness { get; set; }

	public byte cPColorR { get; set; } = byte.MaxValue;

	public byte cPColorG { get; set; } = byte.MaxValue;

	public byte cPColorB { get; set; } = byte.MaxValue;

	public byte cPOpacity { get; set; } = 9;

	public bool cPCheck { get; set; } = true;

	public bool FirstMute { get; set; }

	public bool APunishments { get; set; }

	public bool CircleVehicle { get; set; } = true;

	public byte cEfValue { get; set; }

	public byte notifCount { get; set; } = 5;

	public float RadioVolume { get; set; } = 15f;

	public bool hitPoint { get; set; }

	public bool hitmarkerSound { get; set; } = true;

	public string camShoulderOrientation { get; set; } = "ShoulderRight";

	public bool InterfaceSoundsEnabled { get; set; } = true;

	public bool InterfaceSoundHover { get; set; } = true;

	public bool InterfaceSoundClick { get; set; } = true;

	public bool InterfaceSoundSelect { get; set; } = true;

	public bool InterfaceSoundNock { get; set; } = true;

	public bool InterfaceSoundTick { get; set; } = true;

	public bool InterfaceSoundError { get; set; } = true;

	public bool InterfaceSoundModal { get; set; } = true;

	public bool InterfaceSoundMoveSoft { get; set; } = true;

	public bool InterfaceSoundMoveSoftBack { get; set; } = true;

	public bool InterfaceSoundSettings { get; set; } = true;

	public bool InterfaceSoundSlider { get; set; } = true;

	public string GfxPreset { get; set; } = "balanced";

	public bool GfxAutoAsked { get; set; }

	public byte NametagDist { get; set; } = 15;

	public bool ReducePedBudget { get; set; }

	public bool ReduceVehBudget { get; set; }

	public byte AttachSpawnDist { get; set; } = 60;

	public void NormalizeVoiceVolumes()
	{
		if (HudDailyRewardMode > 2)
		{
			HudDailyRewardMode = 0;
		}
		if (HudLuckyWheelMode > 2)
		{
			HudLuckyWheelMode = 0;
		}
		if (VolumeVoice > 200)
		{
			VolumeVoice = 200;
		}
		if (VolumeVoiceChat > 200)
		{
			VolumeVoiceChat = 200;
		}
		if (VolumeHitmarker > 100)
		{
			VolumeHitmarker = 100;
		}
		if (VehicleRadioFavorites == null)
		{
			List<int> list = (VehicleRadioFavorites = new List<int>());
		}
		if (ShopFavorites == null)
		{
			List<string> list3 = (ShopFavorites = new List<string>());
		}
		if (PhoneCarFavorites == null)
		{
			List<string> list3 = (PhoneCarFavorites = new List<string>());
		}
		if (ChatCmdsOrder == null)
		{
			List<string> list3 = (ChatCmdsOrder = new List<string>());
		}
		if (string.IsNullOrEmpty(ChatColorBg))
		{
			ChatColorBg = "7F63BCB3";
		}
		if (string.IsNullOrEmpty(ChatColorText))
		{
			ChatColorText = "FFFFFFFF";
		}
		if (string.IsNullOrEmpty(GfxPreset))
		{
			GfxPreset = "balanced";
		}
		if (NametagDist < 10)
		{
			NametagDist = 10;
		}
		if (NametagDist > 40)
		{
			NametagDist = 40;
		}
		if (AttachSpawnDist < 20)
		{
			AttachSpawnDist = 20;
		}
		if (AttachSpawnDist > 120)
		{
			AttachSpawnDist = 120;
		}
		if (camShoulderOrientation != "ShoulderLeft" && camShoulderOrientation != "ShoulderRight")
		{
			camShoulderOrientation = "ShoulderRight";
		}
	}
}
