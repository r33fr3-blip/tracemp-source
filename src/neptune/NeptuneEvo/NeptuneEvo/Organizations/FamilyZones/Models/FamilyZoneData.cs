using System;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB.Data;
using NeptuneEvo.Debugs;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones.Models;

public class FamilyZoneData
{
	private static readonly nLog Log = new nLog("FamilyZoneData");

	public byte Id;

	public string Name;

	public int OrganizationId;

	public Vector3 Position;

	public FamilyZoneData(byte id, string name, int organizationId, Vector3 position)
	{
		Id = id;
		Name = name;
		OrganizationId = organizationId;
		Position = position;
	}

	public void Save()
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.ExecuteAsync("INSERT INTO `familyzones` (`id`, `orgid`) VALUES (@id, @orgid) ON DUPLICATE KEY UPDATE `orgid` = VALUES(`orgid`)", new
				{
					id = (int)Id,
					orgid = Convert.ToInt16(OrganizationId)
				});
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Save", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Organizations\\FamilyZones\\Models\\FamilyZoneData.cs", 29) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("FamilyZoneData admit rejected");
		}
	}
}
