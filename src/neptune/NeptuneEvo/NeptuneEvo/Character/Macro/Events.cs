using System;
using System.Threading;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Character.BindConfig;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Character.Macro;

public class Events : Script
{
	private static readonly nLog Log = new nLog("Character.Macro.Events");

	[CustomEvent("macro.save")]
	public void MacroSave(ExtPlayer player, string json)
	{
		if (!InboundArgs.macro_saveArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			return;
		}
		json = dto.A0;
		try
		{
			Repository.Save(player, json);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await NeptuneEvo.Character.BindConfig.Repository.Save(db, player, characterData.UUID);
				}
				catch (Exception arg2)
				{
					Log.Write($"MacroSave DB Exception: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MacroSave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Macro\\Events.cs", 33) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"MacroSave Exception: {arg}");
		}
	}

	[CustomEvent("macro.execute")]
	public void MacroExecute(ExtPlayer player, byte slotIndex)
	{
		if (!InboundArgs.macro_executeArgs.TryParse(new object[1] { slotIndex }, out var dto, out var _))
		{
			return;
		}
		slotIndex = (byte)dto.A0;
		try
		{
			Repository.Execute(player, slotIndex);
		}
		catch (Exception arg)
		{
			Log.Write($"MacroExecute Exception: {arg}");
		}
	}

	[CustomEvent("macro.flags")]
	public void MacroFlags(ExtPlayer player)
	{
		try
		{
			Repository.PushFlags(player);
		}
		catch (Exception arg)
		{
			Log.Write($"MacroFlags Exception: {arg}");
		}
	}
}
