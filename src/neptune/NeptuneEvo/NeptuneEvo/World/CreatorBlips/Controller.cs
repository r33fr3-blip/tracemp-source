using System;
using System.Collections.Concurrent;
using System.Data;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.World.CreatorBlips.Classes;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.CreatorBlips;

public class Controller : Script
{
	public static ConcurrentDictionary<int, CustomBlip> Pool = new ConcurrentDictionary<int, CustomBlip>();

	private static int _nextId;

	private static readonly ConcurrentDictionary<int, byte> PendingWrites = new ConcurrentDictionary<int, byte>();

	public int GenerateId()
	{
		return Interlocked.Increment(ref _nextId);
	}

	private static bool CanUseCreatorBlips(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData != null)
		{
			return characterData.AdminLVL >= 1;
		}
		return false;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.World.CreatorBlips.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			return;
		}
		DataTable dataTable = MySQL.QueryRead("SELECT * FROM `e-dev_blips`");
		if (dataTable != null && dataTable.Rows.Count > 0)
		{
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				try
				{
					string text = item["settings"]?.ToString();
					if (!string.IsNullOrWhiteSpace(text) && !(text == "undefined") && !(text == "null"))
					{
						CustomBlipSettings customBlipSettings = JsonConvert.DeserializeObject<CustomBlipSettings>(text);
						if (customBlipSettings != null)
						{
							CustomBlip customBlip = new CustomBlip
							{
								Id = Convert.ToInt32(item["id"]),
								Settings = customBlipSettings
							};
							customBlip.GTAElements();
							Pool.TryAdd(customBlip.Id, customBlip);
						}
					}
				}
				catch
				{
				}
			}
		}
		Interlocked.Exchange(ref _nextId, Pool.Keys.DefaultIfEmpty(0).Max());
		Interlocked.Exchange(ref _nextId, Pool.Keys.DefaultIfEmpty(0).Max());
	}

	[CustomEvent("e-dev.creator_blips.request")]
	public void OpenMenu(ExtPlayer player)
	{
		if (CanUseCreatorBlips(player))
		{
			ClientEvents.e_dev_creator_blips_open(player, EventJson.Of(Pool));
		}
	}

	[CustomEvent("e-dev.creator_blips.teleport-to-blip")]
	public void TeleportToBlip(ExtPlayer player, int blipId)
	{
		if (InboundArgs.e_dev_creator_blips_teleport_to_blipArgs.TryParse(new object[1] { blipId }, out var dto, out var _))
		{
			blipId = dto.A0;
			if (CanUseCreatorBlips(player) && Pool.TryGetValue(blipId, out CustomBlip value) && value != null && value.Settings != null)
			{
				AdminWorldIsolation.RelocateKeepingWorldFly(player, value.Settings.Position + new Vector3(0.0, 0.0, 1.2), UpdateData.GetPlayerDimension(player));
			}
		}
	}

	[CustomEvent("e-dev.creator_blips.change-position")]
	public void ChangeBlipPosition(ExtPlayer player, int blipId)
	{
		if (!InboundArgs.e_dev_creator_blips_change_positionArgs.TryParse(new object[1] { blipId }, out var dto, out var _))
		{
			return;
		}
		blipId = dto.A0;
		if (CanUseCreatorBlips(player) && Pool.TryGetValue(blipId, out CustomBlip value) && value != null && value.Settings != null)
		{
			CustomBlipSettings customBlipSettings = JsonConvert.DeserializeObject<CustomBlipSettings>(JsonConvert.SerializeObject(value.Settings));
			if (customBlipSettings != null)
			{
				customBlipSettings.Position = player.Position;
				QueueWrite(player, value, customBlipSettings);
			}
		}
	}

	[CustomEvent("e-dev.creator_blips.create")]
	public void CreateBlip(ExtPlayer player)
	{
		if (CanUseCreatorBlips(player))
		{
			CustomBlip customBlip = new CustomBlip
			{
				Id = GenerateId(),
				Settings = new CustomBlipSettings(1u, player.Position, 1f, 1, "Made with CreatorBlips", byte.MaxValue, shortrange: true, 0, player.Dimension)
			};
			QueueWrite(player, customBlip, customBlip.Settings, create: true);
		}
	}

	[CustomEvent("e-dev.creator_blips.delete")]
	public void DeleteBlip(ExtPlayer player, int blipId)
	{
		if (InboundArgs.e_dev_creator_blips_deleteArgs.TryParse(new object[1] { blipId }, out var dto, out var _))
		{
			blipId = dto.A0;
			if (CanUseCreatorBlips(player) && Pool.TryGetValue(blipId, out CustomBlip value) && value != null && value.Settings != null)
			{
				QueueWrite(player, value, null);
			}
		}
	}

	[CustomEvent("e-dev.creator_blips.save")]
	public void UpdateBlipSettings(ExtPlayer player, int blipId, string settingsJson)
	{
		if (!InboundArgs.e_dev_creator_blips_saveArgs.TryParse(new object[2] { blipId, settingsJson }, out var dto, out var _))
		{
			return;
		}
		blipId = dto.A0;
		settingsJson = dto.A1;
		if (!CanUseCreatorBlips(player) || !Pool.TryGetValue(blipId, out CustomBlip value) || value == null || value.Settings == null)
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(settingsJson) || settingsJson == "undefined" || settingsJson == "null")
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные настройки блипа", 3000);
			return;
		}
		try
		{
			CustomBlipSettings customBlipSettings = JsonConvert.DeserializeObject<CustomBlipSettings>(settingsJson);
			if (customBlipSettings == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные настройки блипа", 3000);
			}
			else
			{
				QueueWrite(player, value, customBlipSettings);
			}
		}
		catch (Exception)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка JSON настроек блипа", 3000);
		}
	}

	private static void QueueWrite(ExtPlayer player, CustomBlip blip, CustomBlipSettings? settings, bool create = false)
	{
		if (!PendingWrites.TryAdd(blip.Id, 0))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изменение уже сохраняется", 3000);
			return;
		}
		int id = blip.Id;
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		string json = ((settings == null) ? null : JsonConvert.SerializeObject(settings));
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				string commandText = ((settings == null) ? "DELETE FROM `e-dev_blips` WHERE `id`=@id" : (create ? "INSERT INTO `e-dev_blips` (`id`,`settings`) VALUES (@id,@settings)" : "UPDATE `e-dev_blips` SET `settings`=@settings WHERE `id`=@id"));
				using MySqlCommand command = new MySqlCommand(commandText);
				command.Parameters.AddWithValue("@id", id);
				if (json != null)
				{
					command.Parameters.AddWithValue("@settings", json);
				}
				int num = await MySQL.ExecuteAsync(command, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (settings != null && num == 0)
				{
					using MySqlCommand exists = new MySqlCommand("SELECT 1 FROM `e-dev_blips` WHERE `id`=@id LIMIT 1");
					exists.Parameters.AddWithValue("@id", id);
					using DataTable dataTable = await MySQL.ReadAsync(exists, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (dataTable.Rows.Count == 0)
					{
						throw new InvalidOperationException("Blip row is missing");
					}
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (settings == null)
					{
						Blip? blip2 = blip.Blip;
						if ((object)blip2 != null && blip2.Exists)
						{
							blip.Blip.Delete();
						}
						blip.Blip = null;
						Pool.TryRemove(id, out CustomBlip _);
					}
					else
					{
						blip.Settings = settings;
						if (create)
						{
							blip.GTAElements();
							Pool[id] = blip;
						}
						else
						{
							blip.Reload();
						}
					}
					blip.UpdateUI();
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Изменение блипа сохранено", 3000);
					}
				}, "QueueWrite", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\CreatorBlips\\Controller.Persistence.cs", 47).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				new nLog("CreatorBlips").Write($"save id={id} failed type={ex.GetType().Name}", nLog.Type.Error);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось сохранить блип, повторите попытку", 3000);
					}
				}, "QueueWrite", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\CreatorBlips\\Controller.Persistence.cs", 69).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				PendingWrites.TryRemove(id, out var _);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "QueueWrite", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\CreatorBlips\\Controller.Persistence.cs", 28) != TaskQueueAdmitResult.Accepted)
		{
			PendingWrites.TryRemove(id, out var _);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, повторите попытку", 3000);
		}
	}
}
