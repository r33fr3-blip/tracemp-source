using System;
using System.Collections.Concurrent;
using System.Data;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Businesses.Containers.Classes;
using NeptuneEvo.Businesses.Containers.Data;
using NeptuneEvo.Businesses.Containers.Settlement;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Businesses.Containers;

public class Manager
{
	private static readonly nLog Log = new nLog("Manager");

	public static ConcurrentDictionary<int, Container> Containers = new ConcurrentDictionary<int, Container>();

	public static bool IsAuctionStarted;

	private static Blip? _blip;

	private static DateTime _lastAutomaticStartHour;

	public static void OnStart()
	{
		try
		{
			DateTime nowMsk = ServerTime.NowMsk;
			_lastAutomaticStartHour = nowMsk.Date.AddHours(nowMsk.Hour);
			DataTable dataTable = MySQL.QueryRead("SELECT * FROM `containers`");
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				Console.WriteLine("Database containers is empty [Manager]");
				return;
			}
			foreach (DataRow item in dataTable.Rows.Cast<DataRow>())
			{
				int num = NeptuneEvo.Utils.Repository.SafeConvertToInt32(item, "id");
				if (!Enum.TryParse<ContainerType>(item["type"]?.ToString(), out var result))
				{
					continue;
				}
				string text = item["position"]?.ToString();
				string text2 = item["rotation"]?.ToString();
				Vector3 vector = JsonConvert.DeserializeObject<Vector3>(text ?? "");
				if (text2 == null)
				{
					text2 = "";
				}
				Vector3 vector2 = JsonConvert.DeserializeObject<Vector3>(text2);
				if (!(vector == null) && !(vector2 == null))
				{
					Container container = new Container(num, result)
					{
						Position = vector,
						Rotation = vector2,
						Price = NeptuneEvo.Utils.Repository.SafeConvertToInt64(item, "price", 0L),
						MaxBet = NeptuneEvo.Utils.Repository.SafeConvertToInt64(item, "max_bet", 0L),
						Step = NeptuneEvo.Utils.Repository.SafeConvertToInt64(item, "step", 0L),
						NonRefDep = NeptuneEvo.Utils.Repository.SafeConvertToInt32(item, "non_ref_dep")
					};
					if (Containers.TryAdd(num, container))
					{
						container.GTAElements();
					}
				}
			}
			_blip = NAPI.Blip.CreateBlip(Config.BLIP_SPRITE, Config.LOCATION, 1f, Config.BLIP_INACTIVE_COLOR, Config.BLIP_NAME, byte.MaxValue, 0f, shortRange: true, 0, 0u);
			Timers.Start(1000, () =>
			{
				OnEverySecond();
			}, isnapitask: true, "OnStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 73);
			ContainerAuctionStore.StartRecovery();
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await ContainerAuctionStore.HydrateActiveRoundsAsync().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg2)
				{
					Console.WriteLine($"HydrateActiveRounds: {arg2}");
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 75) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Manager admit rejected");
			}
			Console.WriteLine("Containers system successfully loaded [Manager]");
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnStart", arg, "Manager"));
		}
	}

	public static void OnConnected(ExtPlayer player)
	{
		try
		{
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			Timers.StartOnce(5000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
						{
							ClientEvents.client_containers_create(player2, EventJson.Of(Containers.Values.Select((Container cont) => new ClientcontainersCreateA0Item
							{
								Id = cont.Id,
								Position = cont.Position,
								Rotation = cont.Rotation,
								Price = cont.GetCurrentPrice().ToString(),
								IsAuctionStarted = cont.IsAuctionStarted,
								Name = cont.Settings?.Name,
								IsDonate = (cont.Settings?.IsDonate ?? false)
							}).ToList()));
						}
					}
					catch (Exception arg2)
					{
						Console.WriteLine(string.Format("{0} delayed: {1} [{2}]", "OnConnected", arg2, "Manager"));
					}
				}, "OnConnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 96);
			}, isnapitask: true, "OnConnected", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 96);
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnConnected", arg, "Manager"));
		}
	}

	public static void OnDisconnected(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.CurrentContainer != null)
			{
				sessionData.CurrentContainer.UnSubscribe(player);
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnDisconnected", arg, "Manager"));
		}
	}

	public static void OnFinish()
	{
		try
		{
			if (IsAuctionStarted && !Containers.Values.Any((Container x) => x.IsAuctionStarted))
			{
				NAPI.Chat.SendChatMessageToAll("!{#ffcc00}Завершился аукцион грузовых контейнеров. Поздравляем победителей!");
				Trigger.SetMainTask(() =>
				{
					NAPI.Blip.SetBlipColor(_blip, Config.BLIP_INACTIVE_COLOR);
				}, "OnFinish", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 142);
				IsAuctionStarted = false;
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnFinish", arg, "Manager"));
		}
	}

	public static void OnEverySecond()
	{
		try
		{
			if (IsAuctionStarted)
			{
				foreach (Container value2 in Containers.Values)
				{
					value2.OnEverySecond();
				}
				return;
			}
			DateTime nowMsk = ServerTime.NowMsk;
			DateTime dateTime = nowMsk.Date.AddHours(nowMsk.Hour);
			if (Config.AUCTION_TIME.TryGetValue(nowMsk.DayOfWeek, out int[] value) && value.Contains(nowMsk.Hour) && nowMsk.Minute == 0 && !(_lastAutomaticStartHour >= dateTime))
			{
				_lastAutomaticStartHour = dateTime;
				TryStart();
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "OnEverySecond", arg, "Manager"));
		}
	}

	public static void TryStart()
	{
		try
		{
			if (IsAuctionStarted)
			{
				return;
			}
			IsAuctionStarted = true;
			foreach (Container value in Containers.Values)
			{
				value.StartAuction();
			}
			NAPI.Chat.SendChatMessageToAll("!{#ffcc00}Начался аукцион грузовых контейнеров! Удачных торгов!");
			Trigger.SetMainTask(() =>
			{
				NAPI.Blip.SetBlipColor(_blip, Config.BLIP_ACTIVE_COLOR);
			}, "TryStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Businesses\\Containers\\Manager.cs", 185);
		}
		catch (Exception arg)
		{
			Console.WriteLine(string.Format("{0}: {1} [{2}]", "TryStart", arg, "Manager"));
		}
	}
}
