using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.World.ActivityWar.Classes;
using NeptuneEvo.World.ActivityWar.Data;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.ActivityWar;

public class Manager
{
	private static readonly nLog _log = new nLog("ActivityWar");

	private static int _lastId;

	public static Dictionary<int, ActivityPoint> Activities = new Dictionary<int, ActivityPoint>();

	public static void Initialize()
	{
		try
		{
			DataTable dataTable = MySQL.QueryRead("SELECT * from `family_activities`");
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return;
			}
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				try
				{
					ActivityPoint activityPoint = new ActivityPoint();
					activityPoint.Owner = Convert.ToInt32(item["owner"] ?? ((object)0));
					activityPoint.Name = Convert.ToString(item["name"]) ?? "";
					activityPoint.Point = JsonConvert.DeserializeObject<Vector3>(item["point"]?.ToString() ?? "null");
					activityPoint.Radius = Convert.ToInt32(item["radius"]);
					activityPoint.Heading = Convert.ToInt32(item["heading"]);
					activityPoint.LastCapture = ((item["lastcapture"] is DateTime dateTime) ? dateTime : Convert.ToDateTime(item["lastcapture"]));
					int num = Convert.ToInt32(item["id"]);
					if (num > _lastId)
					{
						_lastId = num;
					}
					CreateActivityPoint(activityPoint, num);
					_log.Write($"Загружено семейный актив #{num} - {activityPoint.Name}");
				}
				catch (Exception ex)
				{
					_log.Write("Error loading activity: " + ex.Message);
				}
			}
		}
		catch (Exception ex2)
		{
			_log.Write("Initialize: " + ex2.Message);
		}
	}

	public static void CreateActivityPoint(ActivityPoint activity, int id = -1)
	{
		try
		{
			int key = id;
			if (id == -1)
			{
				key = _lastId++;
			}
			activity.GTAElements();
			Activities.TryAdd(key, activity);
			if (id == -1)
			{
				using (MySqlCommand mySqlCommand = new MySqlCommand())
				{
					mySqlCommand.CommandText = "INSERT INTO `family_activities` (`owner`,`name`,`point`,`heading`,`radius`,`lastcapture`) VALUES(@owner, @name, @point, @heading, @radius, @lastcapture)";
					mySqlCommand.Parameters.AddWithValue("@owner", activity.Owner);
					mySqlCommand.Parameters.AddWithValue("@name", activity.Name);
					mySqlCommand.Parameters.AddWithValue("@point", JsonConvert.SerializeObject(activity.Point));
					mySqlCommand.Parameters.AddWithValue("@heading", activity.Heading);
					mySqlCommand.Parameters.AddWithValue("@radius", activity.Radius);
					mySqlCommand.Parameters.AddWithValue("@lastcapture", activity.LastCapture);
					MySQL.Query(mySqlCommand);
					return;
				}
			}
		}
		catch (Exception ex)
		{
			_log.Write("Error creating activity point: " + ex.Message);
		}
	}

	public static bool IsCapturing(ExtPlayer player)
	{
		if (player != null)
		{
			return player.HasData("AW_DATA_ACTIVE");
		}
		return false;
	}

	public static int GetActiveCaptureCount(int organizationId)
	{
		return Enumerable.Count(Activities.Values, (ActivityPoint a) => a.Captured == organizationId);
	}

	public static bool IsPlayerCaptured(ExtPlayer player)
	{
		try
		{
			bool flag = IsCapturing(player);
			if (flag)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы не можете выполнить это действие сейчас!", 3000);
			}
			return flag;
		}
		catch (Exception ex)
		{
			_log.Write("IsPlayerCaptured error: " + ex.Message);
			return false;
		}
	}

	public static void EveryHours()
	{
		try
		{
			foreach (KeyValuePair<int, ActivityPoint> activity in Activities)
			{
				ActivityPoint value = activity.Value;
				if (value.Owner == -1)
				{
					continue;
				}
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(value.Owner);
				if (organizationData != null)
				{
					lock (NeptuneEvo.Organizations.Manager.GetStockLock(organizationData.Id))
					{
						organizationData.Money += Config.PRICE_FOR_ANY_ACTIVIY;
					}
				}
			}
		}
		catch (Exception ex)
		{
			_log.Write("EveryHours: " + ex.Message);
		}
	}

	[Interaction(ColShapeEnums.OrganizationActivityWar, false, false)]
	public static void Interaction(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() != null && player.HasData("AW_DATA"))
			{
				player.GetData<ActivityPoint>("AW_DATA")?.InteractionNpc(player);
			}
		}
		catch (Exception ex)
		{
			_log.Write("Interaction: " + ex.Message);
		}
	}

	public static void UpdateTime(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData == null)
			{
				return;
			}
			foreach (KeyValuePair<int, ActivityPoint> activity in Activities)
			{
				string text = NeptuneEvo.Organizations.Manager.GetOrganizationData(activity.Value.Captured)?.Name ?? "-";
				DateTime dateTime = activity.Value.StartCapture.AddSeconds(Config.TIME_TO_WAR);
				if (activity.Value.Captured != -1 && activity.Value.Point != null && (activity.Value.Captured == organizationData.Id || activity.Value.Owner == organizationData.Id))
				{
					ClientEvents.client_activityWar_start(player, activity.Key, activity.Value.Point.X, activity.Value.Point.Y, activity.Value.Point.Z, activity.Value.Radius, (dateTime - DateTime.Now).TotalSeconds, text + " захватывает " + activity.Value.Name, activity.Value.Owner == organizationData.Id);
				}
			}
		}
		catch (Exception ex)
		{
			_log.Write("UpdateTime: " + ex.Message);
		}
	}
}
