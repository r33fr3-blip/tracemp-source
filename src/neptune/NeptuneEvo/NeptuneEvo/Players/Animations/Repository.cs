using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Animations.Models;

namespace NeptuneEvo.Players.Animations;

public class Repository
{
	private static Dictionary<AnimationList, AnimationData> Animations = new Dictionary<AnimationList, AnimationData>
	{
		{
			AnimationList.PhoneOpen,
			new AnimationData
			{
				AnimDict = "cellphone@str",
				AnimName = "cellphone_text_press_a",
				Flag = 49,
				StopAnimDict = "cellphone@",
				StopAnimName = "cellphone_text_out",
				StopFlag = 48,
				Attachment = Attachments.AttachmentsName.PhoneCall
			}
		},
		{
			AnimationList.PhoneCall,
			new AnimationData
			{
				AnimDict = "anim@cellphone@in_car@ds",
				AnimName = "cellphone_call_listen_base",
				Flag = 49,
				Attachment = Attachments.AttachmentsName.PhoneCall
			}
		}
	};

	public static void Play(ExtPlayer player, AnimationList animationList)
	{
		if (!Animations.ContainsKey(animationList))
		{
			return;
		}
		AnimationData animationData = Animations[animationList];
		if (animationData.AnimDict != null && animationData.AnimName != null)
		{
			Main.OnAntiAnim(player);
			Trigger.PlayAnimation(player, animationData.AnimDict, animationData.AnimName, animationData.Flag);
			if (animationData.Attachment != 0)
			{
				Attachments.AddAttachment(player, animationData.Attachment);
			}
		}
	}

	public static void Stop(ExtPlayer player, AnimationList animationList)
	{
		if (!Animations.ContainsKey(animationList))
		{
			return;
		}
		AnimationData animationData = Animations[animationList];
		Main.OffAntiAnim(player);
		if (!player.IsInVehicle)
		{
			if (animationData.StopAnimDict != string.Empty)
			{
				Trigger.PlayAnimation(player, animationData.StopAnimDict, animationData.StopAnimName, animationData.StopFlag);
			}
			else
			{
				Trigger.StopAnimation(player);
			}
		}
		if (animationData.Attachment != 0)
		{
			Attachments.RemoveAttachment(player, animationData.Attachment);
		}
	}

	public static void PlayScenario(ExtPlayer player, string name)
	{
		Trigger.SetMainTask(() =>
		{
			if (player.IsCharacterData())
			{
				player.SetSharedData("cSen", name);
			}
		}, "PlayScenario", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Animations\\Repository.cs", 75);
	}

	public static void StopScenario(ExtPlayer player)
	{
		Trigger.SetMainTask(() =>
		{
			if (player.IsCharacterData())
			{
				player.ResetSharedData("cSen");
			}
		}, "StopScenario", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Animations\\Repository.cs", 85);
	}
}
