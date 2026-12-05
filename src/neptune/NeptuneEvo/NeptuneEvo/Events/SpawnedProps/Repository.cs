using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Events.SpawnedProps;

internal class Repository : Script
{
	private static readonly nLog Log = new nLog("Events.SpawnedProps.Repository");

	private static readonly object PropsLock = new object();

	private static readonly List<GTANetworkAPI.Object> SpawnedProps = new List<GTANetworkAPI.Object>();

	private static readonly List<ExtColShape> ColShapes = new List<ExtColShape>();

	private static readonly List<Blip> Blips = new List<Blip>();

	private static List<Coordinate> AllCoordinates = new List<Coordinate>();

	private static readonly long PrizeMoney = 15000000L;

	private static readonly string PropModel = "prop_prlg_snowpile";

	public static DateTime DateTimeEnd = new DateTime(2026, 1, 28);

	public static bool Activity = ServerTime.NowMsk < DateTimeEnd;

	public static ItemId EventCoins = ItemId.Giftcoin;

	public static void Initialize()
	{
		AllCoordinates = new List<Coordinate>(SpawnedPropsCoordinates.Items);
	}

	[Command("xmasspawn", Alias = "Используйте: /xmasspawn [cound]")]
	public static void RemoveLotFromAuction(ExtPlayer player, int count)
	{
		if (CommandsAccess.CanUseCmd(player, "xmasspawn"))
		{
			SpawnBlipsBasedOnOnline(count);
		}
	}

	public static void SpawnBlipsBasedOnOnline(int onlineCount)
	{
		try
		{
			Cleanup();
			if (!Activity || AllCoordinates == null || AllCoordinates.Count == 0)
			{
				return;
			}
			int count = Math.Min(onlineCount, AllCoordinates.Count);
			foreach (Coordinate item2 in AllCoordinates.OrderBy((Coordinate x) => Guid.NewGuid()).Take(count).ToList())
			{
				Vector3 vector = new Vector3(item2.x, item2.y, item2.z);
				ExtColShape extColShape = CustomColShape.CreateCylinderColShape(vector, 1f, 2f, 0u, ColShapeEnums.SpawnedProps);
				if (extColShape != null)
				{
					ColShapes.Add(extColShape);
					GTANetworkAPI.Object obj = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(PropModel), vector - new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, ThreadSafeRandom.Next(0, 360)), byte.MaxValue, 0u);
					if (obj != null)
					{
						SpawnedProps.Add(obj);
					}
					else
					{
						CustomColShape.DeleteColShape(extColShape);
						ColShapes.Remove(extColShape);
					}
					Blip item = NAPI.Blip.CreateBlip(1, vector, 0.5f, 4, "Снеговик", byte.MaxValue, 0.5f, shortRange: true, 0, 0u);
					Blips.Add(item);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Error in SpawnBlipsBasedOnOnline: " + ex.Message);
			Log.Write(ex.StackTrace ?? "");
			Cleanup();
		}
	}

	public static void Cleanup()
	{
		try
		{
			foreach (GTANetworkAPI.Object spawnedProp in SpawnedProps)
			{
				if (spawnedProp != null && spawnedProp.Exists)
				{
					spawnedProp.Delete();
				}
			}
			SpawnedProps.Clear();
			foreach (ExtColShape colShape in ColShapes)
			{
				CustomColShape.DeleteColShape(colShape);
			}
			ColShapes.Clear();
			foreach (Blip blip in Blips)
			{
				if (blip != null && blip.Exists)
				{
					blip.Delete();
				}
			}
			Blips.Clear();
		}
		catch (Exception ex)
		{
			Log.Write("Error cleaning up Halloween objects: " + ex.Message);
			Log.Write(ex.StackTrace ?? "");
		}
	}

	[Interaction(ColShapeEnums.SpawnedProps, false, false)]
	public static void OnSpawnedPropsInteraction(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null || player.GetAccountData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Vector3 position = player.Position;
			GTANetworkAPI.Object propToRemove = null;
			ExtColShape extColShape = null;
			Blip blip = null;
			if (characterData.AdminLVL >= 1 && characterData.AdminLVL <= 9)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "У администраций нет доступа :(", 3000);
				return;
			}
			lock (PropsLock)
			{
				for (int i = 0; i < SpawnedProps.Count; i++)
				{
					if (Vector3.Distance(position, SpawnedProps[i].Position) < 2f)
					{
						propToRemove = SpawnedProps[i];
						extColShape = ColShapes[i];
						blip = Blips[i];
						SpawnedProps.RemoveAt(i);
						ColShapes.RemoveAt(i);
						Blips.RemoveAt(i);
						break;
					}
				}
			}
			if (!(propToRemove != null) || !(extColShape != null) || !(blip != null))
			{
				return;
			}
			CustomColShape.DeleteColShape(extColShape);
			blip.Delete();
			Main.OnAntiAnim(player);
			Trigger.PlayAnimation(player, "anim@mp_snowball", "pickup_snowball", 39);
			int collectPlayerId = player.Value;
			int collectGen = player.SessionData?.SessionGeneration ?? 0;
			bool collectRequireGen = player.SessionData != null;
			int collectCharUuid = characterData.UUID;
			Timers.StartOnce(2000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(collectPlayerId, collectGen, collectRequireGen, out ExtPlayer player2))
						{
							Trigger.StopAnimation(player2);
							Main.OffAntiAnim(player2);
							int value = propToRemove.Value;
							EconomyGrants.EnqueueCharacterCredit($"spawnedprops:gift:{collectCharUuid}:p{value}", "spawnedprops", "gift", collectCharUuid, PrizeMoney, "spawned_props_gift");
							propToRemove.Delete();
							int count = ThreadSafeRandom.Next(1, 3);
							if (NeptuneEvo.Chars.Repository.isFreeSlots(player2, EventCoins, count) == 0)
							{
								NeptuneEvo.Chars.Repository.AddNewItem(player2, $"char_{collectCharUuid}", "inventory", EventCoins, count);
								Notify.Send(player2, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно собрали подарок!", 3000);
							}
						}
					}
					catch (Exception ex2)
					{
						Log.Write("EventsCollect Task #1 Exception: " + ex2.ToString());
					}
				}, "OnSpawnedPropsInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\SpawnedProps\\Repository.cs", 204);
			}, isnapitask: true, "OnSpawnedPropsInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\SpawnedProps\\Repository.cs", 204);
		}
		catch (Exception ex)
		{
			Log.Write("Error in OnSpawnedPropsInteraction: " + ex.Message);
			Log.Write(ex.StackTrace ?? "");
		}
	}
}
