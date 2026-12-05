using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Character.BindConfig.Models;
using NeptuneEvo.Character.Macro;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.BindConfig;

internal class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.BindConfig.Repository");

	public static async Task<ConfigData> Load(ServerBD db, int uuid)
	{
		try
		{
			Bindcfgs bindcfgs = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Bindcfg.Where((Bindcfgs bc) => bc.Uuid == uuid));
			if (bindcfgs != null)
			{
				ConfigData configData = new ConfigData();
				try
				{
					configData.BindConfig = JsonConvert.DeserializeObject<Dictionary<object, int>>(bindcfgs.BindSetting) ?? new Dictionary<object, int>();
				}
				catch
				{
					configData.BindConfig = new Dictionary<object, int>();
				}
				configData.AnimBind = (string.IsNullOrEmpty(bindcfgs.AnimBind) ? "[0,0,0,0,0,0,0,0]" : bindcfgs.AnimBind);
				configData.MacroData = bindcfgs.MacroData ?? "";
				try
				{
					configData.AdminOption = JsonConvert.DeserializeObject<AdminOption>(bindcfgs.AdminOption) ?? new AdminOption();
				}
				catch
				{
					configData.AdminOption = new AdminOption();
				}
				return configData;
			}
			await db.ExecuteAsync("INSERT IGNORE INTO `bindcfg` (`uuid`,`bindSetting`,`chatSetting`,`animBind`,`macroData`,`adminOption`) VALUES (@uuid, @bindSetting, @chatSetting, @animBind, @macroData, @adminOption)", new
			{
				uuid = uuid,
				bindSetting = JsonConvert.SerializeObject(new Dictionary<object, int>()),
				chatSetting = "{}",
				animBind = "[0,0,0,0,0,0,0,0]",
				macroData = "",
				adminOption = JsonConvert.SerializeObject(new AdminOption())
			});
		}
		catch (Exception ex)
		{
			Log.Write("Load Exception: " + ex.ToString());
		}
		return new ConfigData();
	}

	public static void Init(ExtPlayer player, ConfigData configData)
	{
		try
		{
			if (configData != null)
			{
				ClientEvents.loadBindConfig(player, EventJson.Of(new Dictionary<object, int>(configData.BindConfig ?? new Dictionary<object, int>())));
				ClientEvents.client_animationStore_animBind(player, configData.AnimBind);
				NeptuneEvo.Character.Macro.Repository.PushInit(player, string.IsNullOrEmpty(configData.MacroData) ? "{}" : configData.MacroData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartWork Exception: " + ex.ToString());
		}
	}

	public static void Update(ExtPlayer player, string func, int value)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && !string.IsNullOrEmpty(func))
			{
				characterData.ConfigData.BindConfig[func] = value;
			}
		}
		catch (Exception ex)
		{
			Log.Write("Update Exception: " + ex.ToString());
		}
	}

	public static void ReplaceAll(ExtPlayer player, Dictionary<string, int> binds)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || binds == null)
			{
				return;
			}
			Dictionary<object, int> dictionary = new Dictionary<object, int>();
			foreach (KeyValuePair<string, int> bind in binds)
			{
				if (!string.IsNullOrEmpty(bind.Key))
				{
					dictionary[bind.Key] = bind.Value;
				}
			}
			characterData.ConfigData.BindConfig = dictionary;
		}
		catch (Exception ex)
		{
			Log.Write("ReplaceAll Exception: " + ex.ToString());
		}
	}

	public static ConfigData Snapshot(ConfigData configData)
	{
		if (configData == null)
		{
			return new ConfigData();
		}
		return new ConfigData
		{
			BindConfig = new Dictionary<object, int>(configData.BindConfig ?? new Dictionary<object, int>()),
			AnimBind = (configData.AnimBind ?? ""),
			MacroData = (configData.MacroData ?? ""),
			AdminOption = (configData.AdminOption ?? new AdminOption())
		};
	}

	public static async Task Save(ServerBD db, ExtPlayer player, int uuid)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData?.ConfigData != null)
			{
				await SaveSnapshot(db, uuid, Snapshot(characterData.ConfigData));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	public static BindConfigSaveSnapshot CaptureSaveSnapshot(ConfigData? configData)
	{
		if (configData == null)
		{
			configData = new ConfigData();
		}
		return new BindConfigSaveSnapshot
		{
			BindSetting = JsonConvert.SerializeObject(new Dictionary<object, int>(configData.BindConfig ?? new Dictionary<object, int>())),
			AnimBind = (string.IsNullOrEmpty(configData.AnimBind) ? "[0,0,0,0,0,0,0,0]" : configData.AnimBind),
			MacroData = (configData.MacroData ?? ""),
			AdminOption = JsonConvert.SerializeObject(configData.AdminOption ?? new AdminOption())
		};
	}

	public static async Task SaveSnapshot(ServerBD db, int uuid, BindConfigSaveSnapshot snapshot)
	{
		try
		{
			if (snapshot == null || await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Bindcfg.Where((Bindcfgs bc) => bc.Uuid == uuid).Set((Bindcfgs bc) => bc.BindSetting, snapshot.BindSetting).Set((Bindcfgs bc) => bc.AnimBind, snapshot.AnimBind)
				.Set((Bindcfgs bc) => bc.MacroData, snapshot.MacroData)
				.Set((Bindcfgs bc) => bc.AdminOption, snapshot.AdminOption)) > 0 || await LinqToDBAsyncCompatibility.AnyAsync(db.Bindcfg, (Bindcfgs bc) => bc.Uuid == uuid))
			{
				return;
			}
			int num = 0;
			try
			{
				await db.InsertAsync(new Bindcfgs
				{
					Uuid = uuid,
					BindSetting = snapshot.BindSetting,
					ChatSetting = "{}",
					AnimBind = snapshot.AnimBind,
					MacroData = snapshot.MacroData,
					AdminOption = snapshot.AdminOption
				}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
			}
			catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
			{
				num = 1;
			}
			if (num == 1)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Bindcfg.Where((Bindcfgs bc) => bc.Uuid == uuid).Set((Bindcfgs bc) => bc.BindSetting, snapshot.BindSetting).Set((Bindcfgs bc) => bc.AnimBind, snapshot.AnimBind)
					.Set((Bindcfgs bc) => bc.MacroData, snapshot.MacroData)
					.Set((Bindcfgs bc) => bc.AdminOption, snapshot.AdminOption));
			}
		}
		catch (Exception ex2)
		{
			Log.Write("SaveSnapshot Exception: " + ex2.ToString());
			throw;
		}
	}

	public static async Task SaveSnapshot(ServerBD db, int uuid, ConfigData configData)
	{
		if (configData != null)
		{
			await SaveSnapshot(db, uuid, CaptureSaveSnapshot(configData));
		}
	}

	public static void InitAdmin(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL <= 0)
			{
				return;
			}
			AdminOption adminOption = characterData.ConfigData.AdminOption;
			sessionData.AdminData.MuteCount = 0;
			sessionData.AdminData.KickCount = 0;
			sessionData.AdminData.JailCount = 0;
			sessionData.AdminData.WarnCount = 0;
			sessionData.AdminData.BansCount = 0;
			sessionData.AdminData.AclearCount = 0;
			sessionData.AdminData.LastPunishMinute = ServerTime.NowMsk.Minute;
			player.SetSharedData("ALVL", characterData.AdminLVL);
			EventPrivilegedAccess.SyncClient(player);
			if (NeptuneEvo.AdminDuty.Repository.IsRedNameMandatory(characterData.AdminLVL))
			{
				adminOption.RedName = true;
				Trigger.SetSharedData(player, "REDNAME", true);
			}
			else if (adminOption.RedName)
			{
				Trigger.SetSharedData(player, "REDNAME", true);
			}
			if (adminOption.HideNick)
			{
				Trigger.SetSharedData(player, "HideNick", true);
			}
			if (adminOption.ESP > 0)
			{
				ClientEvents.setEspState(player, adminOption.ESP);
			}
			if (adminOption.AGM)
			{
				Trigger.SetSharedData(player, "AGM", true);
			}
			adminOption.Invisible = false;
			if (AdminWorldIsolation.IsActive(player) && AdminWorldIsolation.IsFlyKind(player.GetSessionData()?.AdminData.IsolationKind ?? AdminIsolationKind.None))
			{
				AdminWorldIsolation.ExitOptions exitOptions = new AdminWorldIsolation.ExitOptions
				{
					RestoreInvisible = false,
					TriggerClientFly = true
				};
				SessionData? sessionData2 = player.GetSessionData();
				exitOptions.SkipRelocate = sessionData2 != null && sessionData2.AdminData.IsolationKind == AdminIsolationKind.WorldFly;
				AdminWorldIsolation.Exit(player, exitOptions);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.UniqAdminSettings), 3000);
			lock (Main.AllAdminsOnlineLock)
			{
				if (!Main.AllAdminsOnline.Contains(player))
				{
					Main.AllAdminsOnline.Add(player);
				}
			}
			ReportSys.SendAdminHudStats(player);
		}
		catch (Exception ex)
		{
			Log.Write("CheckMyOptions Exception: " + ex.ToString());
		}
	}

	public static void DeleteAdmin(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || characterData.AdminLVL <= 0)
			{
				return;
			}
			int uUID = characterData.UUID;
			characterData.AdminLVL = 0;
			ReportSys.ReleaseOpenTicketsAssignedTo(uUID);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Characters.Where((Characters c) => c.Uuid == characterData.UUID).Set((Characters c) => c.Adminlvl, 0));
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "DeleteAdmin", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\BindConfig\\Repository.cs", 338) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			player.ResetSharedData("ALVL");
			player.ResetSharedData("REDNAME");
			player.ResetSharedData("HideNick");
			ClientEvents.setEspState(player, 0);
			AdminWorldIsolation.ForceExitGameplayGhost(player);
			player.ResetSharedData("INVISIBLE");
			player.Transparency = 255;
			player.ResetSharedData("AGM");
			EventPrivilegedAccess.SyncClient(player);
			lock (Main.AllAdminsOnlineLock)
			{
				if (Main.AllAdminsOnline.Contains(player))
				{
					Main.AllAdminsOnline.Remove(player);
				}
			}
			ReportSys.ClearAdminReportPanel(player);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.UniqAdminSettings), 3000);
		}
		catch (Exception ex)
		{
			Log.Write("DeleteAdmin Exception: " + ex.ToString());
		}
	}
}
