using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Settings;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages;

public static class SmsBattlePassDelivery
{
	private static readonly nLog Log = new nLog("Phone.SmsBattlePass");

	private static readonly SmsBattlePassProgressStore Store = new SmsBattlePassProgressStore(MySQL.GetMainConnectionString);

	public static void Register()
	{
		EconomyEffects.Register("sms:bp77:", HandleAsync);
	}

	internal static SmsBattlePassIntent? Capture(ExtPlayer sender, ExtPlayer? target, int number, DateTime date)
	{
		CharacterData characterData = sender.GetCharacterData();
		CharacterData characterData2 = target?.GetCharacterData();
		PhoneData phoneData = target?.getPhoneData();
		BattlePassData battlePassData = sender.BattlePassData;
		BattlePassTasks battlePassTasks = battlePassData?.TasksDay?.FirstOrDefault((BattlePassTasks item) => item.Index == 77 && !item.IsDone);
		BattlePassTask battlePassTask = NeptuneEvo.BattlePass.Repository.CaptureSmsTask();
		if (characterData == null || characterData2 == null || characterData.UUID == characterData2.UUID || characterData2.Sim != number || phoneData == null || NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData.Settings) || battlePassTasks == null || battlePassTask == null || NeptuneEvo.BattlePass.Repository.CurrentSeason <= 0 || NeptuneEvo.BattlePass.Repository.IsMaxLvl(battlePassData.Lvl))
		{
			return null;
		}
		return new SmsBattlePassIntent
		{
			CharacterUuid = characterData.UUID,
			Season = NeptuneEvo.BattlePass.Repository.CurrentSeason,
			DayTicks = date.Date.Ticks,
			WipeVersion = characterData.Time.SmsBattlePassWipeVersion,
			TaskLastReplaceUnix = battlePassTasks.LastReplaceUnix,
			TaskCount = battlePassTask.Count,
			TaskExp = battlePassTask.Exp
		};
	}

	public static BattlePassData? BuildProgress(SmsBattlePassIntent intent, BattlePassData original, sbyte season, DateTime now, int maxLevel, long wipeVersion = 0L)
	{
		intent.Validate();
		BattlePassTasks battlePassTasks = original.TasksDay.FirstOrDefault((BattlePassTasks item) => item.Index == 77 && !item.IsDone);
		if (intent.Season != season || intent.DayTicks != now.Date.Ticks || intent.WipeVersion != wipeVersion || original.Lvl >= maxLevel || battlePassTasks == null || battlePassTasks.LastReplaceUnix != intent.TaskLastReplaceUnix)
		{
			return null;
		}
		return PayDayProgress.BuildBattlePass(original, new BattlePassTask[1]
		{
			new BattlePassTask(77, "", intent.TaskCount, intent.TaskExp)
		}, maxLevel, 77);
	}

	private static async Task HandleAsync(string actionKey, string? payload)
	{
		SmsBattlePassIntent intent = JsonConvert.DeserializeObject<SmsBattlePassIntent>(payload ?? "") ?? throw new ArgumentException("Missing SMS BattlePass intent");
		intent.Validate();
		if (actionKey != intent.Key)
		{
			throw new ArgumentException("SMS BattlePass effect key mismatch");
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(Admin.LifetimeToken);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				try
				{
					await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(intent.CharacterUuid) }, async () =>
					{
						if (await Store.IsCompletedAsync(intent, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							return true;
						}
						if (PlayerSaveCoordinator.IsCharacterOperationPending(intent.CharacterUuid))
						{
							throw new EconomyEffectDeferredException("SMS BattlePass character operation pending");
						}
						if (await Store.IsBlockedAsync(intent, budget.Token).ConfigureAwait(continueOnCapturedContext: false) || intent.Season != NeptuneEvo.BattlePass.Repository.CurrentSeason || intent.DayTicks != ServerTime.NowMsk.Date.Ticks)
						{
							await Store.PersistAsync(intent, null, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
							return true;
						}
						CharacterSaveSnapshot snapshot = null;
						CharacterData appliedCharacter = null;
						IDisposable reservation = null;
						long generation = 0L;
						bool skipped = false;
						bool completed = false;
						try
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(intent.CharacterUuid);
								CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
								BattlePassData battlePassData = playerByUUID?.BattlePassData;
								if (!(playerByUUID == null) && characterData != null && characterData.UUID == intent.CharacterUuid && battlePassData != null)
								{
									if (PlayerSaveCoordinator.IsCharacterOperationPending(intent.CharacterUuid))
									{
										throw new EconomyEffectDeferredException("SMS BattlePass character operation pending");
									}
									if (characterData.Time.SmsBattlePassWipeVersion != intent.WipeVersion)
									{
										skipped = true;
									}
									else
									{
										TimeInfo time = characterData.Time;
										if (time.SmsBattlePassOperations == null)
										{
											Dictionary<string, bool> dictionary = (time.SmsBattlePassOperations = new Dictionary<string, bool>());
										}
										BattlePassData battlePassData2 = null;
										if (!characterData.Time.SmsBattlePassOperations.ContainsKey(intent.OperationId))
										{
											battlePassData2 = BuildProgress(intent, battlePassData, NeptuneEvo.BattlePass.Repository.CurrentSeason, ServerTime.NowMsk, NeptuneEvo.BattlePass.Repository.MaximumLevel, characterData.Time.SmsBattlePassWipeVersion);
											if (battlePassData2 == null)
											{
												skipped = true;
												return;
											}
										}
										reservation = PlayerSaveCoordinator.TryReservePunishmentWrite(intent.CharacterUuid);
										if (reservation == null)
										{
											throw new EconomyEffectDeferredException("SMS BattlePass save recovery unavailable");
										}
										if (battlePassData2 != null)
										{
											completed = battlePassData2.Lvl >= NeptuneEvo.BattlePass.Repository.MaximumLevel || battlePassData2.TasksDay.Any((BattlePassTasks item) => item.Index == 77 && item.IsDone);
											battlePassData.Lvl = battlePassData2.Lvl;
											battlePassData.Exp = battlePassData2.Exp;
											battlePassData.TasksDay = battlePassData2.TasksDay;
											battlePassData.TasksWeek = battlePassData2.TasksWeek;
											battlePassData.TasksCompleted = battlePassData2.TasksCompleted;
											characterData.Time.SmsBattlePassOperations[intent.OperationId] = true;
										}
										appliedCharacter = characterData;
										generation = PlayerSaveCoordinator.Begin(intent.CharacterUuid);
										snapshot = NeptuneEvo.Character.Save.Repository.Capture(playerByUUID) ?? throw new InvalidOperationException("SMS BattlePass character snapshot missing");
									}
								}
							}, budget.Token, "HandleAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsBattlePassDelivery.cs", 87).ConfigureAwait(continueOnCapturedContext: false);
							if (skipped)
							{
								await Store.PersistAsync(intent, null, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
								return true;
							}
							if (snapshot == null)
							{
								throw new EconomyEffectDeferredException("SMS BattlePass player offline");
							}
							try
							{
								await PlayerSaveCoordinator.PublishFullSaveAsync(intent.CharacterUuid, reservation, generation, (CancellationToken token) => Store.PersistAsync(intent, snapshot, token), budget.Token, (CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
								{
									appliedCharacter?.Time.SmsBattlePassOperations?.Remove(intent.OperationId);
									ExtPlayer playerByUUID = Main.GetPlayerByUUID(intent.CharacterUuid);
									if (playerByUUID == null || playerByUUID.GetCharacterData() != appliedCharacter)
									{
										return;
									}
									try
									{
										NeptuneEvo.BattlePass.Repository.SyncTasksToClient(playerByUUID);
										BattlePassData battlePassData = playerByUUID.BattlePassData;
										if (battlePassData != null)
										{
											ClientEvents.client_battlepass_updateLvlAndExp(playerByUUID, battlePassData.Lvl, battlePassData.Exp, NeptuneEvo.BattlePass.Repository.IsMaxLvl(battlePassData.Lvl));
										}
										BattlePassTask battlePassTask = NeptuneEvo.BattlePass.Repository.CaptureSmsTask();
										if (completed && battlePassTask != null)
										{
											ClientEvents.client_battlepass_missionComplite(playerByUUID, battlePassTask.Text, LangFunc.GetText(LangType.Ru, DataName.BPEverydayComplete));
										}
									}
									catch (Exception ex5)
									{
										Log.Write("SMS BattlePass UI id=" + intent.OperationId + " type=" + ex5.GetType().Name, nLog.Type.Warn);
									}
								}, token, "HandleAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\SmsBattlePassDelivery.cs", 130)).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception)
							{
								throw new EconomyEffectDeferredException("SMS BattlePass persistence recovery pending");
							}
						}
						finally
						{
							reservation?.Dispose();
						}
						return true;
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (MySqlException)
				{
					throw new EconomyEffectDeferredException("SMS BattlePass SQL unavailable");
				}
				catch (OperationCanceledException) when (!Admin.LifetimeToken.IsCancellationRequested)
				{
					throw new EconomyEffectDeferredException("SMS BattlePass SQL budget expired");
				}
				catch (EconomyWriteCoordinator.EconomyBusyException)
				{
					throw new EconomyEffectDeferredException("SMS BattlePass character busy");
				}
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}
}
