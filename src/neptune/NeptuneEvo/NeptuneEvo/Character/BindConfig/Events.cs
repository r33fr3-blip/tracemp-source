using System;
using System.Collections.Generic;
using System.Threading;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.BindConfig;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Core.Character.BindConfig.Events");

	[CustomEvent("bindConfigGet")]
	public void BindConfigGet(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData?.ConfigData != null)
			{
				Repository.Init(player, characterData.ConfigData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BindConfigGet Exception: " + ex.ToString());
		}
	}

	[CustomEvent("bindConfigSave")]
	public void Save(ExtPlayer player, string func, int value)
	{
		if (!InboundArgs.bindConfigSaveArgs.TryParse(new object[2] { func, value }, out var dto, out var _))
		{
			return;
		}
		func = dto.A0;
		value = dto.A1;
		try
		{
			if (!string.IsNullOrEmpty(func))
			{
				Repository.Update(player, func, value);
				QueueSave(player);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	[CustomEvent("bindConfigSaveGroup")]
	public void SaveGroup(ExtPlayer player, string json)
	{
		if (!InboundArgs.bindConfigSaveGroupArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			return;
		}
		json = dto.A0;
		try
		{
			if (string.IsNullOrEmpty(json))
			{
				return;
			}
			Dictionary<string, int> dictionary;
			try
			{
				dictionary = JsonConvert.DeserializeObject<Dictionary<string, int>>(json);
			}
			catch
			{
				return;
			}
			if (dictionary == null || dictionary.Count == 0)
			{
				return;
			}
			foreach (KeyValuePair<string, int> item in dictionary)
			{
				if (!string.IsNullOrEmpty(item.Key))
				{
					Repository.Update(player, item.Key, item.Value);
				}
			}
			QueueSave(player);
		}
		catch (Exception ex)
		{
			Log.Write("SaveGroup Exception: " + ex.ToString());
		}
	}

	[CustomEvent("bindConfigSaveAll")]
	public void SaveAll(ExtPlayer player, string json)
	{
		if (!InboundArgs.bindConfigSaveAllArgs.TryParse(new object[1] { json }, out var dto, out var _))
		{
			return;
		}
		json = dto.A0;
		try
		{
			if (!string.IsNullOrEmpty(json))
			{
				Dictionary<string, int> dictionary;
				try
				{
					dictionary = JsonConvert.DeserializeObject<Dictionary<string, int>>(json);
				}
				catch
				{
					return;
				}
				if (dictionary != null)
				{
					Repository.ReplaceAll(player, dictionary);
					QueueSave(player);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveAll Exception: " + ex.ToString());
		}
	}

	private static void QueueSave(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData?.ConfigData != null)
		{
			int uuid = characterData.UUID;
			ConfigData snapshot = Repository.Snapshot(characterData.ConfigData);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await Repository.SaveSnapshot(db, uuid, snapshot);
				}
				catch (Exception ex)
				{
					Log.Write("QueueSave Exception: " + ex.ToString());
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueSave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\BindConfig\\Events.cs", 149) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
