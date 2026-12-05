using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Events;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using NeptuneEvo.World.PayDayBonus;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class PayDayProgressDelivery
{
	private sealed class Request
	{
		public string Scope = "";

		public int Uuid;

		public int Exp;

		public long Hour;

		public long Salary;

		public sbyte? Season;
	}

	private const string Prefix = "payday:progress:";

	private static readonly PayDayProgressStore Store = new PayDayProgressStore(MySQL.GetMainConnectionString);

	public static EconomyOutboxAction MakeAction(string scope, int uuid, long hour, int exp, long salary)
	{
		return new EconomyOutboxAction
		{
			ActionKey = "payday:progress:" + scope + ":" + uuid,
			PayloadJson = JsonConvert.SerializeObject(new Request
			{
				Scope = scope,
				Uuid = uuid,
				Hour = hour,
				Exp = exp,
				Salary = salary,
				Season = NeptuneEvo.BattlePass.Repository.CurrentSeason
			})
		};
	}

	public static void Register()
	{
		EconomyEffects.RegisterDeferred("payday:progress:", HandleAsync);
	}

	public static async Task EnsureAndApplyAsync(string scope, int uuid, long hour, int exp, long salary)
	{
		using (MySqlCommand command = new MySqlCommand("SELECT payload_json FROM economy_effects WHERE effect_key=@key"))
		{
			command.Parameters.AddWithValue("@key", "payday:progress:" + scope + ":" + uuid);
			using DataTable existing = await MySQL.QueryReadAsync(command).ConfigureAwait(continueOnCapturedContext: false);
			if (existing != null && existing.Rows.Count > 0)
			{
				await HandleAsync(existing.Rows[0]["payload_json"]?.ToString()).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
		}
		Request value = new Request
		{
			Scope = scope,
			Uuid = uuid,
			Hour = hour,
			Exp = exp,
			Salary = salary,
			Season = NeptuneEvo.BattlePass.Repository.CurrentSeason
		};
		string payload = JsonConvert.SerializeObject(value);
		await PayDayEffectStore.ExecuteAsync(scope, $"player:{uuid}:progress_intent", new string[1] { EconomyWriteCoordinator.Character(uuid) }, (MySqlConnection _, MySqlTransaction _) => Task.FromResult(new EffectResult
		{
			OutboxActions = new List<EconomyOutboxAction>
			{
				new EconomyOutboxAction
				{
					ActionKey = "payday:progress:" + scope + ":" + uuid,
					PayloadJson = payload
				}
			}
		})).ConfigureAwait(continueOnCapturedContext: false);
		await HandleAsync(payload).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<string?> HandleAsync(string? json)
	{
		Request request = JsonConvert.DeserializeObject<Request>(json ?? "") ?? throw new ArgumentException("Missing PayDay progress intent");
		if (request.Uuid <= 0 || request.Hour <= 0 || request.Exp < 0 || string.IsNullOrEmpty(request.Scope))
		{
			throw new ArgumentException("Invalid PayDay progress intent");
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(Admin.LifetimeToken);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				string key = PayDayEffectStore.StateKey(request.Scope, $"player:{request.Uuid}:progress");
				try
				{
					return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(request.Uuid) }, async () =>
					{
						if (await Store.IsAppliedAsync(key, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							return (string?)null;
						}
						PayDayProgressSnapshot snapshot = null;
						CharacterData appliedCharacter = null;
						string deferredReason = null;
						long generation = 0L;
						IDisposable reservation = null;
						try
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.Uuid);
								CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
								if (!(playerByUUID == null) && characterData != null && characterData.UUID == request.Uuid)
								{
									if (PlayerSaveCoordinator.IsCharacterOperationPending(request.Uuid))
									{
										deferredReason = "PayDay character operation pending";
									}
									else
									{
										reservation = PlayerSaveCoordinator.TryReservePunishmentWrite(request.Uuid);
										if (reservation == null)
										{
											deferredReason = "PayDay character save recovery unavailable";
										}
										else
										{
											TimeInfo time = characterData.Time;
											if (time.PayDayProgressHours == null)
											{
												time.PayDayProgressHours = new Dictionary<long, bool>();
											}
											BattlePassData battlePassData = playerByUUID.BattlePassData;
											if (!time.PayDayProgressHours.ContainsKey(request.Hour))
											{
												int lVL = characterData.LVL;
												int eXP = characterData.EXP;
												int exp = request.Exp;
												IReadOnlyList<BattlePassTask> tasks;
												if (!(new DateTime(request.Hour).Date == ServerTime.NowMsk.Date) || (request.Season.HasValue && request.Season != NeptuneEvo.BattlePass.Repository.CurrentSeason))
												{
													IReadOnlyList<BattlePassTask> readOnlyList = Array.Empty<BattlePassTask>();
													tasks = readOnlyList;
												}
												else
												{
													tasks = NeptuneEvo.BattlePass.Repository.CapturePayDayTasks();
												}
												PayDayProgressMutation payDayProgressMutation = PayDayProgress.Build(lVL, eXP, exp, battlePassData, tasks, NeptuneEvo.BattlePass.Repository.MaximumLevel);
												characterData.LVL = payDayProgressMutation.Level;
												characterData.EXP = payDayProgressMutation.Exp;
												if (battlePassData != null && payDayProgressMutation.BattlePass != null)
												{
													battlePassData.Lvl = payDayProgressMutation.BattlePass.Lvl;
													battlePassData.Exp = payDayProgressMutation.BattlePass.Exp;
													battlePassData.TasksDay = payDayProgressMutation.BattlePass.TasksDay;
													battlePassData.TasksWeek = payDayProgressMutation.BattlePass.TasksWeek;
													battlePassData.TasksCompleted = payDayProgressMutation.BattlePass.TasksCompleted;
												}
												time.PayDayProgressHours[request.Hour] = true;
												if (PayDayRunLedger.TruncateHour(ServerTime.NowMsk).Ticks == request.Hour)
												{
													NeptuneEvo.World.PayDayBonus.Repository.AddBonus(playerByUUID);
													characterData.LastHourMin = 0;
												}
											}
											appliedCharacter = characterData;
											generation = PlayerSaveCoordinator.Begin(request.Uuid);
											snapshot = new PayDayProgressSnapshot
											{
												Character = (NeptuneEvo.Character.Save.Repository.Capture(playerByUUID) ?? throw new InvalidOperationException("PayDay character snapshot missing")),
												Key = key,
												Uuid = request.Uuid,
												Hour = request.Hour
											};
										}
									}
								}
							}, budget.Token, "HandleAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDayProgressDelivery.cs", 74).ConfigureAwait(continueOnCapturedContext: false);
							if (snapshot == null)
							{
								return deferredReason ?? "PayDay player offline";
							}
							try
							{
								await PlayerSaveCoordinator.PublishFullSaveAsync(request.Uuid, reservation, generation, (CancellationToken token) => Store.PersistAsync(snapshot, token), budget.Token, (CancellationToken token) => Trigger.RunOnMainThreadAsync(() =>
								{
									appliedCharacter?.Time.PayDayProgressHours?.Remove(request.Hour);
									ExtPlayer playerByUUID = Main.GetPlayerByUUID(request.Uuid);
									if (playerByUUID == null || playerByUUID.GetCharacterData() != appliedCharacter)
									{
										return;
									}
									try
									{
										if (appliedCharacter.LVL >= 6)
										{
											Trigger.SetSharedData(playerByUUID, "NewUser", false);
										}
										ClientEvents.payday(playerByUUID, appliedCharacter.EXP, appliedCharacter.LVL, (int)Math.Min(Math.Max(request.Salary, -2147483648L), 2147483647L));
										NeptuneEvo.BattlePass.Repository.SyncTasksToClient(playerByUUID);
										BattlePassData battlePassData = playerByUUID.BattlePassData;
										if (battlePassData != null)
										{
											ClientEvents.client_battlepass_updateLvlAndExp(playerByUUID, battlePassData.Lvl, battlePassData.Exp, battlePassData.Lvl >= NeptuneEvo.BattlePass.Repository.MaximumLevel);
										}
										Airsoft.RefreshCombatLevelProtection(playerByUUID);
										PromoCodesService.CheckMyPromoCode(playerByUUID);
									}
									catch (Exception ex3)
									{
										Main.Log.Write($"PayDay progress UI uuid={request.Uuid}: {ex3.GetType().Name}", nLog.Type.Warn);
									}
								}, token, "HandleAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\PayDayProgressDelivery.cs", 130)).ConfigureAwait(continueOnCapturedContext: false);
							}
							catch (Exception arg2)
							{
								Main.Log.Write($"PayDay progress persistence uuid={request.Uuid}: {arg2}", nLog.Type.Warn);
								return "PayDay progress persistence recovery pending";
							}
						}
						finally
						{
							reservation?.Dispose();
						}
						return (string?)null;
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (MySqlException arg)
				{
					Main.Log.Write($"PayDay progress SQL uuid={request.Uuid}: {arg}", nLog.Type.Warn);
					return "PayDay progress SQL unavailable";
				}
				catch (OperationCanceledException) when (!Admin.LifetimeToken.IsCancellationRequested)
				{
					return "PayDay progress SQL budget expired";
				}
				catch (EconomyWriteCoordinator.EconomyBusyException)
				{
					return "PayDay progress character busy";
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
