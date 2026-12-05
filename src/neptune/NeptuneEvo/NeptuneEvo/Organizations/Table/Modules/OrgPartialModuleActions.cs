using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Table.Modules;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Table.Modules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Table.Modules;

public static class OrgPartialModuleActions
{
	private sealed class MassBonusEntry
	{
		public int StaticId;

		public long Amount;

		public string? Comment;
	}

	public static void HandleStoreLogs(ExtPlayer player, OrganizationData organizationData, string payload = "{}")
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				StoreLogFilter filter = null;
				try
				{
					if (!string.IsNullOrWhiteSpace(payload) && payload.Trim() != "{}")
					{
						filter = JsonConvert.DeserializeObject<StoreLogFilter>(payload);
					}
				}
				catch
				{
				}
				List<object> rows = await StoreHelper.BuildOrgRowsAsync(organizationData, filter, logsOnly: true);
				ClientEvents.client_org_main_storeInit(player, JsonConvert.SerializeObject(new QueryRowsPayload
				{
					Query = (filter?.Query ?? ""),
					Rows = rows
				}));
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "HandleStoreLogs", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\OrgPartialModuleActions.cs", 20) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void HandleBonusesMass(ExtPlayer player, OrganizationData organizationData, string action, string payload = "{}")
	{
		switch (action)
		{
		case "massGet":
			Trigger.SetTask(() =>
			{
				try
				{
					List<MassBonusEntry> list = ParseMassEntries(payload);
					if (list == null || list.Count == 0)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неверный формат файла", 3500);
						ClientEvents.client_org_main_bonusesMassPreview(player, JsonConvert.SerializeObject(new ArrayPlayersPayload
						{
							ArrayPlayers = new List<object>()
						}));
					}
					else
					{
						Manager.EnsureOrgMembers(organizationData.Id);
						Dictionary<int, OrganizationMemberData> dictionary = (Manager.AllMembers.TryGetValue(organizationData.Id, out List<OrganizationMemberData> value) ? value : new List<OrganizationMemberData>()).ToDictionary((OrganizationMemberData m) => m.UUID, (OrganizationMemberData m) => m);
						List<object> list2 = new List<object>();
						int num = 1;
						foreach (MassBonusEntry item in list)
						{
							if (!dictionary.TryGetValue(item.StaticId, out var value2))
							{
								list2.Add(new
								{
									id = num,
									staticId = item.StaticId,
									amount = item.Amount,
									comment = "Игрок не найден в семье",
									error = true
								});
							}
							else
							{
								string organizationRankName = Manager.GetOrganizationRankName(organizationData.Id, value2.Rank);
								list2.Add(new
								{
									id = num,
									login = (value2.Name ?? "").Replace('_', ' '),
									staticId = item.StaticId,
									rank = (string.IsNullOrWhiteSpace(organizationRankName) ? value2.Rank.ToString() : organizationRankName),
									comment = item.Comment,
									amount = item.Amount,
									error = false
								});
							}
							num++;
						}
						ClientEvents.client_org_main_bonusesMassPreview(player, JsonConvert.SerializeObject(new ArrayPlayersPayload
						{
							ArrayPlayers = list2
						}));
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, "HandleBonusesMass", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Table\\Modules\\OrgPartialModuleActions.cs", 51);
			break;
		case "massPay":
			Repository.BonusesMassPay(player, payload);
			break;
		case "clearMass":
			BonusesMassState.ClearOrg(organizationData.Id);
			break;
		}
	}

	private static List<MassBonusEntry>? ParseMassEntries(string payload)
	{
		if (string.IsNullOrWhiteSpace(payload) || payload.Trim() == "{}")
		{
			return null;
		}
		try
		{
			JArray jArray = JArray.Parse(payload);
			List<MassBonusEntry> list = new List<MassBonusEntry>();
			foreach (JToken item in jArray)
			{
				if (item is JObject jObject)
				{
					int valueOrDefault = jObject.Value<int?>("staticId").GetValueOrDefault();
					long valueOrDefault2 = jObject.Value<long?>("amount").GetValueOrDefault();
					string text = (jObject.Value<string>("comment") ?? "").Trim();
					if (valueOrDefault <= 0 || valueOrDefault2 <= 0 || text.Length < 3 || text.Length > 24)
					{
						return null;
					}
					list.Add(new MassBonusEntry
					{
						StaticId = valueOrDefault,
						Amount = valueOrDefault2,
						Comment = text
					});
				}
			}
			return (list.Count > 0) ? list : null;
		}
		catch
		{
			return null;
		}
	}

	public static void HandleCallsHistory(ExtPlayer player)
	{
		Repository.Load(player, "calls");
	}

	public static void HandleDatabase(ExtPlayer player, string action, string payload)
	{
		if (TabletDatabaseAuth.TryAuthorizePoliceDatabase(player, out string _))
		{
			PartialModuleActions.HandleDatabase(player, action, payload);
		}
	}

	public static void HandleFines(ExtPlayer player, string action, string payload)
	{
		if (TabletDatabaseAuth.TryAuthorizePoliceDatabase(player, out string _))
		{
			PartialModuleActions.HandleFines(player, action, payload);
		}
	}
}
