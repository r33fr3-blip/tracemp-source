using System;
using System.Collections.Concurrent;
using System.Data;
using System.Linq;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Businesses.Info.Classes;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.Info;

public class Controller : Script
{
	public static ConcurrentDictionary<int, InfoPoint> Pool = new ConcurrentDictionary<int, InfoPoint>();

	[ServerEvent(Event.ResourceStart)]
	public static void OnStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Businesses.Info.Controller.OnStart", () =>
		{
			OnStart();
		}))
		{
			return;
		}
		DataTable dataTable = MySQL.QueryRead("SELECT * FROM `business_info_points`");
		if (dataTable != null && dataTable.Rows.Count != 0)
		{
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				try
				{
					int num = Convert.ToInt32(item["id"]?.ToString() ?? "0");
					Vector3 vector = JsonConvert.DeserializeObject<Vector3>(item["position"]?.ToString() ?? "");
					if (!(vector == null))
					{
						InitPoint(num, new InfoPoint(num, vector));
					}
				}
				catch (Exception arg)
				{
					Console.WriteLine(string.Format("Error with business info point: {0} [{1}]", arg, "Controller"));
				}
			}
			Console.WriteLine("BusinessInfo system successfully loaded [Controller]");
		}
		else
		{
			Console.WriteLine("BusinessInfo system doesnt loaded [Controller]");
		}
	}

	private static void InitPoint(int id, InfoPoint point)
	{
		point.GTAElements();
		Pool.TryAdd(id, point);
	}

	[Interaction(ColShapeEnums.BusinessInfo, false, false)]
	public static void OnInteraction(ExtPlayer player, int businessId)
	{
		try
		{
			if (Pool.TryGetValue(businessId, out InfoPoint value))
			{
				value?.Interaction(player);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in business info interaction: " + ex.Message);
		}
	}

	[Command("createbusinessinfo", Alias = "Используйте: /createbusinessinfo [ID Бизнеса]")]
	public static void OnCommandCreate(ExtPlayer player, int businessId)
	{
		try
		{
			if (!CommandsAccess.CanUseCmd(player, "createbusinessinfo"))
			{
				return;
			}
			if (businessId <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректный ID бизнеса", 3000);
				return;
			}
			bool flag = false;
			if (Pool.ContainsKey(businessId))
			{
				if (Pool.TryRemove(businessId, out InfoPoint value))
				{
					value.Destroy();
				}
				flag = true;
			}
			InfoPoint infoPoint = new InfoPoint(businessId, player.Position);
			InitPoint(businessId, infoPoint);
			using (MySqlCommand mySqlCommand = new MySqlCommand())
			{
				if (flag)
				{
					mySqlCommand.CommandText = "UPDATE `business_info_points` SET `position` = @position WHERE `id` = @id";
				}
				else
				{
					mySqlCommand.CommandText = "INSERT INTO `business_info_points` (`id`, `position`) VALUES(@id, @position)";
				}
				mySqlCommand.Parameters.AddWithValue("@id", businessId);
				mySqlCommand.Parameters.AddWithValue("@position", JsonConvert.SerializeObject(infoPoint.Position));
				MySQL.Query(mySqlCommand);
			}
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Точка информации бизнеса " + (flag ? "обновлена" : "создана"), 3000);
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error creating business info point: " + ex.Message);
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка создания точки", 3000);
		}
	}
}
