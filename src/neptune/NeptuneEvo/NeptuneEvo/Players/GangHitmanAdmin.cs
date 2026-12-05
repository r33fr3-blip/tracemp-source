using System;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players;

internal class GangHitmanAdmin : Script
{
	private static readonly nLog Log = new nLog("Players.GangHitmanAdmin");

	[Command("hitmanstats")]
	public static void CMD_HitmanStats(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hitmanstats"))
			{
				return;
			}
			if (!GangHitman.AreDailyStatsLoaded && Trigger.IsOnMainThread)
			{
				if (Trigger.SetDefaultTask((CancellationToken ct) =>
				{
					GangHitman.GetDailyStatsText();
					Trigger.SetMainTask(() =>
					{
						CMD_HitmanStats(player);
					}, "CMD_HitmanStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\GangHitmanAdmin.cs", 28);
					return Task.CompletedTask;
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_HitmanStats", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\GangHitmanAdmin.cs", 25) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
			}
			else
			{
				string dailyStatsText = GangHitman.GetDailyStatsText();
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "[Hitman] " + dailyStatsText, 8000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_HitmanStats Exception: {arg}");
		}
	}

	[Command("hitmanreset")]
	public static void CMD_HitmanReset(ExtPlayer player, int id, int uuid = 0)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "hitmanreset"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID != null && playerByID.IsCharacterData())
				{
					GangHitman.AdminResetCooldown(player, playerByID);
				}
				else if (uuid > 0)
				{
					GangHitman.AdminResetCooldownByUuid(player, uuid);
				}
				else
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_HitmanReset Exception: {arg}");
		}
	}

	[Command("hitmanprotect")]
	public static void CMD_HitmanProtect(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "hitmanprotect"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null || !playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				}
				else
				{
					GangHitman.AdminResetProtection(player, playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_HitmanProtect Exception: {arg}");
		}
	}

	[Command("hitmandaily")]
	public static void CMD_HitmanDaily(ExtPlayer player)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "hitmandaily"))
			{
				return;
			}
			Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await GangHitman.ProcessDailyRewardAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Log.Write($"CMD_HitmanDaily task Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CMD_HitmanDaily", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\GangHitmanAdmin.cs", 95);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				GameLog.Admin(characterData.UUID, "hitmandaily");
				Admin.AdminsLog(characterData.AdminLVL, player.Name + " вызвал hitmandaily", 1, "#FFB833", highRankActionHide: true, 8);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ежедневная награда киллера выдана.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_HitmanDaily Exception: {arg}");
		}
	}

	[Command("hitmancancel")]
	public static void CMD_HitmanCancel(ExtPlayer player, int id)
	{
		try
		{
			if (CommandsAccess.CanUseCmd(player, "hitmancancel"))
			{
				ExtPlayer playerByID = Main.GetPlayerByID(id);
				if (playerByID == null || !playerByID.IsCharacterData())
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.SomethingWrong), 3000);
				}
				else
				{
					GangHitman.AdminCancelContract(player, playerByID);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"CMD_HitmanCancel Exception: {arg}");
		}
	}
}
