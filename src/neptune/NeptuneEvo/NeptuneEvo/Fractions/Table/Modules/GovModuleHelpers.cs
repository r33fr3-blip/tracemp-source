using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Cctv;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Table.Logs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players.Phone.News.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Modules;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions.Table.Modules;

public static class GovModuleHelpers
{
	private static readonly nLog Log = new nLog("GovModuleHelpers");

	private static readonly ConcurrentDictionary<int, string?> LawsModerationStatus = new ConcurrentDictionary<int, string>();

	private static readonly ConcurrentDictionary<int, string> DispatcherCallStatuses = new ConcurrentDictionary<int, string>();

	private static readonly object[] DefaultLaws = new object[5]
	{
		new
		{
			article = "1.1",
			description = "Превышение скорости",
			fine = 5000
		},
		new
		{
			article = "1.2",
			description = "Проезд на красный",
			fine = 3000
		},
		new
		{
			article = "2.1",
			description = "Угон транспорта",
			fine = 15000
		},
		new
		{
			article = "3.1",
			description = "Нападение на гражданина",
			fine = 10000
		},
		new
		{
			article = "4.1",
			description = "Ношение оружия",
			fine = 8000
		}
	};

	private static readonly object[] DispatcherCodes = new object[6]
	{
		new
		{
			code = "10-4",
			description = "Всё в норме"
		},
		new
		{
			code = "10-20",
			description = "Местоположение"
		},
		new
		{
			code = "10-38",
			description = "Остановить автомобиль"
		},
		new
		{
			code = "10-50",
			description = "ДТП"
		},
		new
		{
			code = "10-71",
			description = "Стрельба"
		},
		new
		{
			code = "10-80",
			description = "Погоня"
		}
	};

	public static bool CanManageDispatcherCodes(FractionData fractionData, int memberRank)
	{
		return fractionData?.IsLeader(memberRank) ?? false;
	}

	public static bool CanManageLaws(FractionData fractionData, int memberRank)
	{
		if (fractionData == null)
		{
			return false;
		}
		if (fractionData.Id == 6)
		{
			return fractionData.IsLeader(memberRank);
		}
		return false;
	}

	public static void LoadLawsAsync(ExtPlayer player, bool isOrg, string? query = null)
	{
		bool flag = false;
		if (!isOrg)
		{
			FractionData fractionData = player.GetFractionData();
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionData != null && fractionMemberData != null)
			{
				flag = CanManageLaws(fractionData, fractionMemberData.Rank);
			}
		}
		bool capturedCanManage = flag;
		string normalizedQuery = (query ?? "").Trim();
		string q = normalizedQuery.ToLowerInvariant();
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 4;
			try
			{
				List<object> rows = new List<object>();
				bool hasDbArticles = false;
				await using ServerBD db = ServerDb.OpenMain();
				DataConnection conn = db;
				try
				{
					foreach (LawArticleDbRow item in await conn.QueryToListAsync<LawArticleDbRow>("SELECT id AS Id, article AS Article, description AS Description, fine AS Fine FROM fraction_ipad_laws ORDER BY article"))
					{
						hasDbArticles = true;
						if (string.IsNullOrEmpty(q) || $"{item.Article} {item.Description} {item.Fine}".ToLowerInvariant().Contains(q))
						{
							rows.Add(new
							{
								id = item.Id,
								tab = "list",
								article = item.Article,
								description = item.Description,
								fine = item.Fine
							});
						}
					}
				}
				catch (Exception)
				{
				}
				if (!hasDbArticles)
				{
					object[] defaultLaws = DefaultLaws;
					foreach (object obj in defaultLaws)
					{
						if (string.IsNullOrEmpty(q) || JsonConvert.SerializeObject(obj).ToLowerInvariant().Contains(q))
						{
							rows.Add(obj);
						}
					}
				}
				try
				{
					foreach (LawModerationDbRow item2 in await conn.QueryToListAsync<LawModerationDbRow>("SELECT log_id AS LogId, status AS Status FROM fraction_ipad_laws_moderation"))
					{
						LawsModerationStatus[item2.LogId] = item2.Status;
					}
				}
				catch (Exception)
				{
				}
				SyncLawModerationFromLogs(await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
					where v.Text != null && v.Text.StartsWith("Законы:")
					orderby v.AutoId descending
					select v).Take(100)));
				int count = (string.IsNullOrEmpty(q) ? 80 : 250);
				IQueryable<Fractionlogs> source = from v in db.Fractionlogs
					where v.Type == 7
					where v.Text != null && v.Text.Contains("Закон") && !v.Text.StartsWith("Законы:")
					select v;
				if (!string.IsNullOrEmpty(q))
				{
					source = source.Where((Fractionlogs v) => (v.Name != null && v.Name.ToLower().Contains(q)) || (v.Text != null && v.Text.ToLower().Contains(q)) || v.Uuid.ToString().Contains(q));
				}
				foreach (Fractionlogs item3 in await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Fractionlogs v) => v.AutoId).Take(count)))
				{
					string status = (LawsModerationStatus.TryGetValue(item3.AutoId, out string value) ? value : "На модерации");
					int autoId = item3.AutoId;
					string text = item3.Text;
					rows.Add(new
					{
						id = autoId,
						tab = "moderation",
						article = ((text != null && text.Length > 48) ? (item3.Text.Substring(0, 48) + "…") : (item3.Text ?? "—")),
						author = (item3.Name?.Replace('_', ' ') ?? "—"),
						status = status,
						date = item3.Time.ToString("dd.MM.yyyy"),
						description = (item3.Text ?? "")
					});
				}
				EmitInit(player, isOrg, "laws", new
				{
					meta = new
					{
						canManage = capturedCanManage
					},
					query = normalizedQuery,
					rows = rows
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadLawsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 395) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GovModuleHelpers admit rejected");
		}
	}

	public static void HandleLawArticleMutation(ExtPlayer player, FractionData fractionData, string action, string payload)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null || !CanManageLaws(fractionData, fractionMemberData.Rank))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
			return;
		}
		if (!ModulePayloadParser.TryParse<GovLawArticlePayload>(payload, out GovLawArticlePayload result, out string _))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректные данные статьи", 3000);
			return;
		}
		string article = (result.Article ?? string.Empty).Trim();
		string description = (result.Description ?? string.Empty).Trim();
		int fine = result.Fine;
		int id = result.Id;
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		if (action == "delete")
		{
			if (id < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Статья не найдена", 3000);
				return;
			}
			int deleteId = id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					int deleted = await db.ExecuteAsync("DELETE FROM fraction_ipad_laws WHERE id = @id", new
					{
						id = deleteId
					});
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							if (deleted < 1)
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Статья не найдена", 3000);
							}
							else
							{
								NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Ticket, $"Законы: удалена статья #{deleteId}");
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Статья удалена", 3000);
								LoadLawsAsync(player2, isOrg: false);
							}
						}
					}, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 557);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 549) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (article.Length < 1 || article.Length > 16)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Номер статьи: 1–16 символов", 3000);
			return;
		}
		if (description.Length < 2 || description.Length > 256)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Описание: 2–256 символов", 3000);
			return;
		}
		if (fine < 0 || fine > 999999999)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный штраф", 3000);
			return;
		}
		int actorUuid = player.GetUUID();
		string updatedByName = player.Name?.Replace('_', ' ') ?? "—";
		if (action == "create")
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.ExecuteAsync("INSERT INTO fraction_ipad_laws (article, description, fine, updated_by_uuid, updated_by_name, updated_at)\r\n                              VALUES (@article, @description, @fine, @updatedByUuid, @updatedByName, @updatedAt)", new
					{
						article = article,
						description = description,
						fine = fine,
						updatedByUuid = actorUuid,
						updatedByName = updatedByName,
						updatedAt = DateTime.Now
					});
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Ticket, "Законы: добавлена " + article);
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Статья добавлена", 3000);
							LoadLawsAsync(player2, isOrg: false);
						}
					}, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 622);
				}
				catch (Exception ex)
				{
					Exception ex2 = ex;
					Exception e = ex2;
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							if (e.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("uk_article", StringComparison.OrdinalIgnoreCase))
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Такая статья уже существует", 3000);
							}
							else
							{
								NeptuneEvo.Debugs.Repository.Exception(e);
							}
						}
					}, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 632);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 604) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return;
		}
		if (action != "update" || id < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Статья не найдена", 3000);
			return;
		}
		int updateId = id;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				int updated = await db.ExecuteAsync("UPDATE fraction_ipad_laws\r\n                          SET article = @article, description = @description, fine = @fine,\r\n                              updated_by_uuid = @updatedByUuid, updated_by_name = @updatedByName, updated_at = @updatedAt\r\n                          WHERE id = @id", new
				{
					id = updateId,
					article = article,
					description = description,
					fine = fine,
					updatedByUuid = actorUuid,
					updatedByName = updatedByName,
					updatedAt = DateTime.Now
				});
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						if (updated < 1)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Статья не найдена", 3000);
						}
						else
						{
							NeptuneEvo.Fractions.Table.Logs.Repository.AddLogs(player2, FractionLogsType.Ticket, $"Законы: изменена {article} (#{updateId})");
							Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Статья сохранена", 3000);
							LoadLawsAsync(player2, isOrg: false);
						}
					}
				}, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 679);
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				Exception e = ex2;
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
					{
						if (e.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("uk_article", StringComparison.OrdinalIgnoreCase))
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Такая статья уже существует", 3000);
						}
						else
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}
				}, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 695);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleLawArticleMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 658) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void SetLawModerationStatus(int logId, string status)
	{
		if (logId > 0)
		{
			LawsModerationStatus[logId] = status;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.ExecuteAsync("INSERT INTO fraction_ipad_laws_moderation (log_id, status, updated_at)\r\n                          VALUES (@logId, @status, @updatedAt)\r\n                          ON DUPLICATE KEY UPDATE status = @status, updated_at = @updatedAt", new
					{
						logId = logId,
						status = status,
						updatedAt = DateTime.Now
					});
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetLawModerationStatus", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 717) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("GovModuleHelpers admit rejected");
			}
		}
	}

	private static void SyncLawModerationFromLogs(IEnumerable<Fractionlogs> statusLogs)
	{
		foreach (Fractionlogs statusLog in statusLogs)
		{
			if (statusLog.Text == null || !statusLog.Text.StartsWith("Законы:"))
			{
				continue;
			}
			int num = statusLog.Text.IndexOf('#');
			if (num >= 0 && int.TryParse(statusLog.Text.Substring(num + 1).Trim(), out var result))
			{
				if (statusLog.Text.Contains("Утверждено"))
				{
					LawsModerationStatus[result] = "Утверждено";
				}
				else if (statusLog.Text.Contains("Отклонено"))
				{
					LawsModerationStatus[result] = "Отклонено";
				}
			}
		}
	}

	public static void LoadTaxationAsync(ExtPlayer player, bool isOrg)
	{
		bool flag = !isOrg && player.IsFractionLeader(6);
		bool capturedCanManage = flag;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				long num = Manager.GetFractionData(6)?.Money ?? 0;
				List<object> rows = new List<object>
				{
					new
					{
						title = "Собрано за час",
						note = $"${Cityhall.lastHourTax:N0}",
						category = "city",
						monthProfit = Cityhall.lastHourTax,
						monthTaxes = Cityhall.lastHourTax,
						tax = 0
					},
					new
					{
						title = "Казна города",
						note = $"${num:N0}",
						category = "budget",
						monthProfit = Cityhall.canGetMoney,
						monthTaxes = 0,
						tax = 0
					},
					new
					{
						title = "Доступно для выдачи",
						note = $"${Cityhall.canGetMoney:N0}",
						category = "available",
						monthProfit = 0,
						monthTaxes = 0,
						tax = 0
					},
					new
					{
						title = "Налог на бизнес",
						note = "15%",
						category = "business",
						monthProfit = 0,
						monthTaxes = 0,
						tax = 15
					}
				};
				List<object> list = new List<object>();
				int[] array = new int[6] { 6, 7, 8, 9, 14, 15 };
				for (int i = 0; i < array.Length; i++)
				{
					int num2 = array[i];
					FractionData fractionData = Manager.GetFractionData(num2);
					if (fractionData != null)
					{
						string name = (Manager.FractionNames.TryGetValue(num2, out string value) ? value : num2.ToString());
						list.Add(new
						{
							fracId = num2,
							name = name,
							fuelLeft = fractionData.FuelLeft,
							fuelLimit = fractionData.FuelLimit
						});
					}
				}
				EmitInit(player, isOrg, "taxation", new
				{
					meta = new
					{
						canManage = capturedCanManage
					},
					rows = rows,
					fuel = list
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadTaxationAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 764) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GovModuleHelpers admit rejected");
		}
	}

	public static void LoadFinancingAsync(ExtPlayer player, FractionData fractionData, bool isOrg, string? query = null)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 2;
			try
			{
				List<object> rows = new List<object>();
				string q = (query ?? "").Trim().ToLowerInvariant();
				int num = fractionData?.Id ?? 0;
				foreach (KeyValuePair<int, string> fractionName in Manager.FractionNames)
				{
					FractionData fractionData2 = Manager.GetFractionData(fractionName.Key);
					if (fractionData2 != null && (string.IsNullOrEmpty(q) || fractionName.Value.ToLowerInvariant().Contains(q) || fractionName.Key.ToString().Contains(q)))
					{
						Manager.EnsureFracMembers(fractionName.Key);
						int totalCount = 0;
						string leader = null;
						if (Manager.AllMembers.TryGetValue(fractionName.Key, out List<FractionMemberData> value) && value != null)
						{
							totalCount = value.Count;
							int leaderRank = fractionData2.LeaderRank();
							FractionMemberData fractionMemberData = value.FirstOrDefault((FractionMemberData m) => m.Rank == leaderRank);
							if (fractionMemberData != null && !string.IsNullOrWhiteSpace(fractionMemberData.Name))
							{
								leader = (fractionMemberData.Name ?? "").Replace('_', ' ');
							}
						}
						rows.Add(new
						{
							org = fractionName.Value,
							fracId = fractionName.Key,
							sum = fractionData2.Money,
							balance = fractionData2.Money,
							comment = "Баланс фракции",
							date = DateTime.Now.ToString("dd.MM.yyyy"),
							green = fractionData2.Materials,
							red = fractionData2.MedKits,
							blue = fractionData2.Drugs,
							leader = leader,
							onlineCount = Manager.FractionMembersCount(fractionName.Key),
							totalCount = totalCount,
							canSendMoney = (fractionName.Key != num)
						});
					}
				}
				await using ServerBD db = ServerDb.OpenMain();
				int count = (string.IsNullOrEmpty(q) ? 30 : 80);
				IQueryable<Fractionlogs> source = from v in db.Fractionlogs
					where v.Type == 19
					where v.BalKind == "TRANSFER" || v.BalKind == "TREASURY_IN" || v.BalKind == "TREASURY_OUT" || v.BalKind == "REPLENISH" || v.BalKind == "WITHDRAW"
					select v;
				if (!string.IsNullOrEmpty(q))
				{
					source = source.Where((Fractionlogs v) => (v.Name != null && v.Name.ToLower().Contains(q)) || (v.Text != null && v.Text.ToLower().Contains(q)) || v.Uuid.ToString().Contains(q));
				}
				foreach (Fractionlogs item in await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Fractionlogs v) => v.AutoId).Take(count)))
				{
					rows.Add(new
					{
						from = (Manager.FractionNames.TryGetValue(item.Fraction, out string value2) ? value2 : item.Fraction.ToString()),
						org = (Manager.FractionNames.TryGetValue(item.Fraction, out string value3) ? value3 : item.Fraction.ToString()),
						sender = (item.Name?.Replace('_', ' ') ?? "—"),
						to = (item.Name?.Replace('_', ' ') ?? "—"),
						uid = ((item.Uuid > 0) ? item.Uuid.ToString() : "—"),
						rank = ((item.Rank > 0) ? item.Rank.ToString() : "—"),
						recipient = "—",
						sum = (FinesRowsBuilder.ParseSumFromText(item.Text) ?? "—"),
						comment = (item.Text ?? "—"),
						date = item.Time.ToString("dd.MM.yyyy HH:mm")
					});
				}
				int count2 = (string.IsNullOrEmpty(q) ? 20 : 60);
				IQueryable<Fractionlogs> source2 = from v in db.Fractionlogs
					where v.Type == 19
					where v.BalKind == "BONUS" || v.BalKind == "BONUS_MASS"
					select v;
				if (!string.IsNullOrEmpty(q))
				{
					source2 = source2.Where((Fractionlogs v) => (v.Name != null && v.Name.ToLower().Contains(q)) || (v.Text != null && v.Text.ToLower().Contains(q)) || v.Uuid.ToString().Contains(q));
				}
				foreach (Fractionlogs item2 in await LinqToDBAsyncCompatibility.ToListAsync(source2.OrderByDescending((Fractionlogs v) => v.AutoId).Take(count2)))
				{
					object obj = BonusesHelper.ParseBonusLog(item2.Name, item2.Uuid, item2.Rank, item2.Text, item2.Time, null, item2.BalKind);
					if (obj != null)
					{
						rows.Add(obj);
					}
				}
				EmitInit(player, isOrg, "financing", new
				{
					query = (query ?? ""),
					rows = rows
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadFinancingAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 858) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GovModuleHelpers admit rejected");
		}
	}

	private static bool IsDispatcherCallLog(string text)
	{
		if (string.IsNullOrWhiteSpace(text) || !text.StartsWith("Диспетчер:", StringComparison.Ordinal))
		{
			return false;
		}
		if (!text.Contains('—'))
		{
			return false;
		}
		if (text.Contains("код", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	public static void LoadDispatcherAsync(ExtPlayer player, FractionData fractionData, bool isOrg, string? query = null)
	{
		bool flag = false;
		if (!isOrg && fractionData != null)
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				flag = CanManageDispatcherCodes(fractionData, fractionMemberData.Rank);
			}
		}
		bool capturedCanManage = flag;
		int fractionId = fractionData?.Id ?? 0;
		string normalizedQuery = (query ?? "").Trim();
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 3;
			try
			{
				List<object> rows = new List<object>();
				string q = normalizedQuery.ToLowerInvariant();
				foreach (object item2 in DataBuilder.BuildCalls(player, fractionData))
				{
					string text = JsonConvert.SerializeObject(item2);
					Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(text);
					if (dictionary != null)
					{
						dictionary["tab"] = "calls";
						if (string.IsNullOrEmpty(q) || text.ToLowerInvariant().Contains(q))
						{
							rows.Add(dictionary);
						}
					}
				}
				await using ServerBD db = ServerDb.OpenMain();
				DataConnection conn = db;
				foreach (Fractionlogs item3 in await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Fractionlogs
					where v.Fraction == (sbyte)fractionId && v.Text != null && v.Text.StartsWith("Диспетчер:")
					orderby v.AutoId descending
					select v).Take(string.IsNullOrEmpty(q) ? 50 : 120)))
				{
					string text2 = item3.Text ?? "";
					if (IsDispatcherCallLog(text2) && (string.IsNullOrEmpty(q) || text2.ToLowerInvariant().Contains(q) || (item3.Name?.ToLowerInvariant().Contains(q) ?? false)))
					{
						string[] array = text2.Replace("Диспетчер:", "").Trim().Split('—');
						string address = ((array.Length != 0) ? array[0].Trim() : "—");
						string description = ((array.Length > 1) ? array[1].Trim() : "—");
						string status = (DispatcherCallStatuses.TryGetValue(item3.AutoId, out string value) ? value : "Новый");
						rows.Add(new
						{
							id = item3.AutoId,
							logId = item3.AutoId,
							tab = "calls",
							call = "Диспетчер",
							address = address,
							caller = (item3.Name?.Replace('_', ' ') ?? "—"),
							description = description,
							status = status,
							time = item3.Time.ToString("dd.MM.yyyy HH:mm")
						});
					}
				}
				int count = (string.IsNullOrEmpty(q) ? 40 : 120);
				IQueryable<Fractionlogs> source = from v in db.Fractionlogs
					where v.Fraction == (sbyte)fractionId && (v.Type == 7 || v.Type == 8)
					where v.Text == null || !v.Text.StartsWith("Диспетчер:")
					select v;
				if (!string.IsNullOrEmpty(q))
				{
					source = source.Where((Fractionlogs v) => (v.Text != null && v.Text.ToLower().Contains(q)) || (v.Name != null && v.Name.ToLower().Contains(q)) || v.Uuid.ToString().Contains(normalizedQuery));
				}
				foreach (Fractionlogs item4 in await LinqToDBAsyncCompatibility.ToListAsync(source.OrderByDescending((Fractionlogs v) => v.AutoId).Take(count)))
				{
					string employee = item4.Name?.Replace('_', ' ') ?? "—";
					string text3 = item4.Text;
					rows.Add(new
					{
						tab = "history",
						employee = employee,
						citizen = ((text3 != null && text3.Length > 40) ? item4.Text.Substring(0, 40) : item4.Text),
						address = "—",
						call = ((item4.Type == 8) ? "Арест" : "Штраф"),
						status = "Закрыт",
						date = item4.Time.ToString("dd.MM.yyyy")
					});
				}
				bool hasDbCodes = false;
				try
				{
					foreach (DispatcherCodeDbRow item5 in await conn.QueryToListAsync<DispatcherCodeDbRow>("SELECT id AS Id, code AS Code, description AS Description FROM fraction_ipad_dispatcher_codes WHERE fraction_id = @fractionId ORDER BY code", new { fractionId }))
					{
						if (string.IsNullOrEmpty(q) || (item5.Code?.ToLowerInvariant().Contains(q) ?? false) || (item5.Description?.ToLowerInvariant().Contains(q) ?? false))
						{
							hasDbCodes = true;
							rows.Add(new
							{
								id = item5.Id,
								tab = "codes",
								code = item5.Code,
								description = item5.Description
							});
						}
					}
				}
				catch (Exception)
				{
				}
				if (!hasDbCodes && string.IsNullOrEmpty(q))
				{
					object[] dispatcherCodes = DispatcherCodes;
					foreach (object item in dispatcherCodes)
					{
						rows.Add(item);
					}
				}
				EmitInit(player, isOrg, "dispatcher", new
				{
					meta = new
					{
						canManage = capturedCanManage
					},
					query = normalizedQuery,
					rows = rows
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadDispatcherAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1010) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("GovModuleHelpers admit rejected");
		}
	}

	public static void HandleDispatcherLogAction(ExtPlayer player, FractionData fractionData, string action, int logId, bool isOrg)
	{
		if (logId < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вызов не найден", 3000);
			return;
		}
		string text = (DispatcherCallStatuses.TryGetValue(logId, out string value) ? value : "Новый");
		if (text == "Закрыт")
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вызов уже закрыт", 3000);
			return;
		}
		if (!(action == "accept"))
		{
			if (!(action == "close"))
			{
				return;
			}
			DispatcherCallStatuses[logId] = "Закрыт";
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вызов закрыт", 3000);
		}
		else
		{
			if (text == "Принят")
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вызов уже принят", 3000);
				return;
			}
			DispatcherCallStatuses[logId] = "Принят";
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вызов принят", 3000);
		}
		LoadDispatcherAsync(player, fractionData, isOrg);
	}

	public static void HandleDispatcherCodeMutation(ExtPlayer player, FractionData fractionData, string action, string payload)
	{
		FractionMemberData fractionMemberData = player.GetFractionMemberData();
		if (fractionMemberData == null || !CanManageDispatcherCodes(fractionData, fractionMemberData.Rank))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно прав", 3000);
		}
		else
		{
			if (!ModulePayloadParser.TryParse<GovDispatcherCodePayload>(payload, out GovDispatcherCodePayload result, out string _))
			{
				return;
			}
			string code = (result.Code ?? string.Empty).Trim();
			string description = (result.Description ?? string.Empty).Trim();
			int id = result.Id;
			int fractionId = fractionData.Id;
			int playerId = player.Value;
			int generation = player.SessionData?.SessionGeneration ?? 0;
			if (action == "codeDelete")
			{
				if (id < 1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код не найден", 3000);
					return;
				}
				int deleteId = id;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						int deleted = await db.ExecuteAsync("DELETE FROM fraction_ipad_dispatcher_codes WHERE id = @id AND fraction_id = @fractionId", new
						{
							id = deleteId,
							fractionId = fractionId
						});
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
							{
								if (deleted < 1)
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Код не найден", 3000);
								}
								else
								{
									Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Код удалён", 3000);
									LoadDispatcherAsync(player2, fractionData, isOrg: false);
								}
							}
						}, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1225);
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1217) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			if (code.Length < 1 || code.Length > 16)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код: 1–16 символов", 3000);
				return;
			}
			if (description.Length < 2 || description.Length > 256)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Описание: 2–256 символов", 3000);
				return;
			}
			int actorUuid = player.GetUUID();
			string updatedByName = player.Name?.Replace('_', ' ') ?? "—";
			if (action == "codeCreate")
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.ExecuteAsync("INSERT INTO fraction_ipad_dispatcher_codes (fraction_id, code, description, updated_by_uuid, updated_by_name, updated_at)\r\n                              VALUES (@fractionId, @code, @description, @updatedByUuid, @updatedByName, @updatedAt)", new
						{
							fractionId = fractionId,
							code = code,
							description = description,
							updatedByUuid = actorUuid,
							updatedByName = updatedByName,
							updatedAt = DateTime.Now
						});
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
							{
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Код добавлен", 3000);
								LoadDispatcherAsync(player2, fractionData, isOrg: false);
							}
						}, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1283);
					}
					catch (Exception ex)
					{
						Exception ex2 = ex;
						Exception e = ex2;
						Trigger.SetMainTask(() =>
						{
							if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
							{
								if (e.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("uk_fraction_code", StringComparison.OrdinalIgnoreCase))
								{
									Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Такой код уже существует", 3000);
								}
								else
								{
									NeptuneEvo.Debugs.Repository.Exception(e);
								}
							}
						}, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1292);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1265) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				return;
			}
			if (action != "codeUpdate" || id < 1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Код не найден", 3000);
				return;
			}
			int updateId = id;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					int updated = await db.ExecuteAsync("UPDATE fraction_ipad_dispatcher_codes\r\n                          SET code = @code, description = @description,\r\n                              updated_by_uuid = @updatedByUuid, updated_by_name = @updatedByName, updated_at = @updatedAt\r\n                          WHERE id = @id AND fraction_id = @fractionId", new
					{
						id = updateId,
						fractionId = fractionId,
						code = code,
						description = description,
						updatedByUuid = actorUuid,
						updatedByName = updatedByName,
						updatedAt = DateTime.Now
					});
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							if (updated < 1)
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Код не найден", 3000);
							}
							else
							{
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Код сохранён", 3000);
								LoadDispatcherAsync(player2, fractionData, isOrg: false);
							}
						}
					}, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1339);
				}
				catch (Exception ex)
				{
					Exception ex2 = ex;
					Exception e = ex2;
					Trigger.SetMainTask(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
						{
							if (e.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("uk_fraction_code", StringComparison.OrdinalIgnoreCase))
							{
								Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Такой код уже существует", 3000);
							}
							else
							{
								NeptuneEvo.Debugs.Repository.Exception(e);
							}
						}
					}, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1354);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleDispatcherCodeMutation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1318) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void LoadAdvertisementAsync(ExtPlayer player, bool isOrg, string? query = null)
	{
		if (!isOrg && player.GetFractionId() == 15 && player.IsFractionAccess(RankToAccess.Ads, notify: false))
		{
			string query2 = (query ?? "").Trim();
			object[] rows = AdvertisementModerationRows.BuildPending(LsNewsSystem.AdvertList.Values, (string name) => Main.PlayerUUIDs.TryGetValue(name, out var value) ? value : 0, (AdvertData ad) => Convert.ToInt32((float)((ad.AD ?? "").Length / 7 * EconomyConfig.AdSymbCost) * EconomyConfig.AdEditorCost));
			EmitInit(player, isOrg: false, "advertisement", new
			{
				query = query2,
				rows = rows,
				advQueue = LsNewsSystem.NotificationQueueCount,
				advQueueChat = LsNewsSystem.ChatQueueCount,
				notifySwitch = LsNewsSystem.IsEditorNotificationEnabled(player),
				currentEditId = LsNewsSystem.AdvertList.Values.FirstOrDefault((AdvertData ad) => ad.Editor == player.Name)?.ID
			});
		}
	}

	public static void LoadCamerasAsync(ExtPlayer player, FractionData? fractionData, bool isOrg)
	{
		Trigger.SetTask(() =>
		{
			string text = (isOrg ? "client.org.main" : "client.frac.main");
			try
			{
				List<object> rows = CamerasHelper.BuildRows(fractionData);
				int fractionId = fractionData?.Id ?? 0;
				var value = new
				{
					rows = rows,
					meta = NeptuneEvo.Fractions.Cctv.Repository.BuildCamerasMeta(fractionId),
					stats = FinesLogHelper.BuildStatsEnvelope(fractionId)
				};
				Trigger.ClientEvent(player, text + ".camerasInit", JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				try
				{
					var value2 = new
					{
						rows = CamerasHelper.BuildRows(null),
						meta = NeptuneEvo.Fractions.Cctv.Repository.BuildCamerasMeta(0),
						stats = FinesLogHelper.BuildStatsEnvelope(0)
					};
					Trigger.ClientEvent(player, text + ".camerasInit", JsonConvert.SerializeObject(value2));
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
					Trigger.ClientEvent(player, text + ".camerasInit", "{\"rows\":[],\"meta\":{},\"stats\":{}}");
				}
			}
		}, "LoadCamerasAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1390);
	}

	public static void LoadContractsAsync(ExtPlayer player, OrganizationData organizationData)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				object value = OrgContractsHelper.BuildEnvelope(organizationData);
				ClientEvents.client_org_main_contractsInit(player, JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "LoadContractsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1429);
	}

	public static void LoadContractsFractionAsync(ExtPlayer player, FractionData fractionData)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				object value = ContractsHelper.BuildFractionEnvelope(fractionData);
				ClientEvents.client_frac_main_contractsInit(player, JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "LoadContractsFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1445);
	}

	public static void LoadPerkTreeFractionAsync(ExtPlayer player, FractionData fractionData)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				object value = PerkTreeHelper.BuildFractionEnvelope(player, fractionData);
				ClientEvents.client_frac_main_perkTreeInit(player, JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "LoadPerkTreeFractionAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1461);
	}

	public static void LoadPerkTreeOrgAsync(ExtPlayer player, OrganizationData organizationData)
	{
		Trigger.SetTask(() =>
		{
			try
			{
				object value = PerkTreeHelper.BuildOrganizationEnvelope(player, organizationData);
				ClientEvents.client_org_main_perkTreeInit(player, JsonConvert.SerializeObject(value));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, "LoadPerkTreeOrgAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Table\\Modules\\GovModuleHelpers.cs", 1477);
	}

	public static void EmitInit(ExtPlayer player, bool isOrg, string module, List<object> rows)
	{
		EmitInit(player, isOrg, module, (object)rows);
	}

	public static void EmitInit(ExtPlayer player, bool isOrg, string module, object payload)
	{
		string text = (isOrg ? "client.org.main" : "client.frac.main");
		Trigger.ClientEvent(player, text + "." + module + "Init", JsonConvert.SerializeObject(payload));
	}
}
