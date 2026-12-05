using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using NeptuneEvo.Debugs;
using NeptuneEvo.Organizations.Models;
using Redage.SDK;

namespace NeptuneEvo.Organizations.Freeze;

public class Repository
{
	public class OrganizationFreezeData
	{
		public int OrganizationId { get; set; }

		public DateTime EndDate { get; set; }

		public string? Reason { get; set; }

		public DateTime CreatedDate { get; set; }
	}

	private static readonly nLog Log = new nLog("Organizations.Freeze.Repository");

	private static Dictionary<int, OrganizationFreezeData> ActiveFreezes = new Dictionary<int, OrganizationFreezeData>();

	public static bool IsFrozen(int orgId)
	{
		try
		{
			if (!ActiveFreezes.ContainsKey(orgId))
			{
				return false;
			}
			if (ActiveFreezes[orgId].EndDate <= DateTime.Now)
			{
				ActiveFreezes.Remove(orgId);
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Write("IsFrozen Exception: " + ex.ToString());
			return false;
		}
	}

	public static OrganizationFreezeData? GetFreezeData(int orgId)
	{
		try
		{
			if (!ActiveFreezes.ContainsKey(orgId))
			{
				return null;
			}
			OrganizationFreezeData organizationFreezeData = ActiveFreezes[orgId];
			if (organizationFreezeData.EndDate <= DateTime.Now)
			{
				ActiveFreezes.Remove(orgId);
				return null;
			}
			return organizationFreezeData;
		}
		catch (Exception ex)
		{
			Log.Write("GetFreezeData Exception: " + ex.ToString());
			return null;
		}
	}

	public static void SetFreeze(int orgId, DateTime endDate, string reason)
	{
		try
		{
			OrganizationFreezeData value = new OrganizationFreezeData
			{
				OrganizationId = orgId,
				EndDate = endDate,
				Reason = (reason ?? string.Empty),
				CreatedDate = DateTime.Now
			};
			ActiveFreezes[orgId] = value;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 2;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.OrganizationFreezes.Where((OrganizationFreezes f) => f.OrganizationId == orgId).DeleteAsync();
					await db.InsertAsync(new OrganizationFreezes
					{
						OrganizationId = orgId,
						EndDate = endDate,
						Reason = (reason ?? string.Empty),
						CreatedDate = DateTime.Now
					});
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetFreeze", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Freeze\\Repository.cs", 87) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetFreeze Exception: " + ex.ToString());
		}
	}

	public static void RemoveFreeze(int orgId)
	{
		try
		{
			if (ActiveFreezes.ContainsKey(orgId))
			{
				ActiveFreezes.Remove(orgId);
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.OrganizationFreezes.Where((OrganizationFreezes f) => f.OrganizationId == orgId).DeleteAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "RemoveFreeze", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Freeze\\Repository.cs", 129) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("RemoveFreeze Exception: " + ex.ToString());
		}
	}

	public static void LoadAllFreezes()
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					List<OrganizationFreezes> list = await LinqToDBAsyncCompatibility.ToListAsync(db.OrganizationFreezes.Where((OrganizationFreezes f) => f.EndDate > DateTime.Now));
					ActiveFreezes.Clear();
					foreach (OrganizationFreezes item in list)
					{
						ActiveFreezes[item.OrganizationId] = new OrganizationFreezeData
						{
							OrganizationId = item.OrganizationId,
							EndDate = item.EndDate,
							Reason = (item.Reason ?? string.Empty),
							CreatedDate = item.CreatedDate
						};
					}
					Log.Write($"Загружено {ActiveFreezes.Count} активных заморозок организаций");
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "LoadAllFreezes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Freeze\\Repository.cs", 158) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadAllFreezes Exception: " + ex.ToString());
		}
	}

	public static void CheckExpiredFreezes()
	{
		try
		{
			DateTime now = DateTime.Now;
			List<int> expiredOrgIds = new List<int>();
			foreach (KeyValuePair<int, OrganizationFreezeData> item in ActiveFreezes.ToList())
			{
				if (item.Value.EndDate <= now)
				{
					expiredOrgIds.Add(item.Key);
				}
			}
			if (expiredOrgIds.Count <= 0)
			{
				return;
			}
			foreach (int item2 in expiredOrgIds)
			{
				ActiveFreezes.Remove(item2);
				OrganizationData organizationData = Manager.GetOrganizationData(item2);
				string arg = ((organizationData != null) ? organizationData.Name : $"ID {item2}");
				Log.Write($"Автоматически снята заморозка с семьи {arg} (ID: {item2})");
			}
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await db.OrganizationFreezes.Where((OrganizationFreezes f) => expiredOrgIds.Contains(f.OrganizationId)).DeleteAsync();
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CheckExpiredFreezes", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\Freeze\\Repository.cs", 223) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
		}
		catch (Exception ex)
		{
			Log.Write("CheckExpiredFreezes Exception: " + ex.ToString());
		}
	}
}
