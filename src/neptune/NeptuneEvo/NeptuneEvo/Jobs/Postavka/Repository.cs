using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyCombat;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.VehicleData.LocalData;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Postavka;

internal class Repository : Script
{
	public static class CacheCoordinates
	{
		public static Vector3[][] PositionGroups = new Vector3[1][] { new Vector3[3]
		{
			new Vector3(3607.423, 3730.893, 28.6),
			new Vector3(3613.8555, 3723.508, 28.7),
			new Vector3(3604.75, 3723.6, 28.7)
		} };

		public static Vector3[][] RotationGroups = new Vector3[1][] { new Vector3[3]
		{
			new Vector3(0.0, 0.0, -38.62839),
			new Vector3(0.0, 0.0, -38.70288),
			new Vector3(0.0, 0.0, -38.70288)
		} };
	}

	public class Cache
	{
		public ExtObject? Obj { get; set; }

		public ExtColShape? Shape { get; set; }

		public int PendingClaims { get; set; }

		public int Health { get; set; }

		public bool IsHacked { get; set; }

		public string? BoxType { get; set; }

		public int Index { get; set; }
	}

	private static readonly List<Cache> BoxList = new List<Cache>();

	public static Vector3 HackChitka = new Vector3(3596.7305, 3729.9695, 29.289396);

	private static bool isPostavkaActive;

	private static bool isClearingBoxes;

	private static Dictionary<int, DateTime> lastPostavkaEndTimeByFraction = new Dictionary<int, DateTime>();

	private static TimeSpan postavkaCooldown = TimeSpan.FromHours(8.0);

	private static int removedBoxesCount;

	private static readonly object hackLock = new object();

	private static readonly HashSet<int> criminalFactions = new HashSet<int> { 10, 1, 3, 4, 2, 5, 12, 11, 13 };

	private static Dictionary<int, Timer> hackTimers = new Dictionary<int, Timer>();

	private static Dictionary<int, int> remainingTime = new Dictionary<int, int>();

	private static ExtPlayer? currentHacker;

	private static Dictionary<int, DateTime> lastNotifyTime = new Dictionary<int, DateTime>();

	private static TimeSpan notifyCooldown = TimeSpan.FromMinutes(15.0);

	private const int HackDuration = 30000;

	private static DateTime lastHeavySniperBoxServerTime = DateTime.MinValue;

	public static bool LegacySourcesEnabled { get; } = false;

	public bool IsHacked { get; set; }

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (!LegacySourcesEnabled || ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.Postavka.Repository.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			CustomColShape.CreateCylinderColShape(HackChitka, 1f, 2f, 0u, ColShapeEnums.HackChitka, 2);
			NAPI.Marker.CreateMarker(27, HackChitka, new Vector3(), new Vector3(), 1f, new Color(255, 255, 255, 220));
		}
		catch (Exception ex)
		{
			Console.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Command("checkzonecolshape")]
	public static bool CanHackPanel(ExtPlayer player)
	{
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		float num = 50f;
		foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (!player2.Exists || player2.Position.DistanceTo(HackChitka) > num)
			{
				continue;
			}
			FractionData fractionData = player2.GetFractionData();
			if (fractionData != null)
			{
				int id = fractionData.Id;
				if (!dictionary.ContainsKey(id))
				{
					dictionary[id] = 0;
				}
				dictionary[id]++;
			}
		}
		FractionData fractionData2 = player.GetFractionData();
		if (fractionData2 == null)
		{
			return false;
		}
		int id2 = fractionData2.Id;
		if (dictionary.ContainsKey(id2))
		{
			return dictionary[id2] >= 2;
		}
		return false;
	}

	public static async Task StartCreateScheduler()
	{
		if (!LegacySourcesEnabled)
		{
			return;
		}
		Console.WriteLine("Starting scheduler with restricted time...");
		while (true)
		{
			try
			{
				bool flag = true;
				if (lastPostavkaEndTimeByFraction.Count > 0)
				{
					DateTime dateTime = lastPostavkaEndTimeByFraction.Values.Min();
					flag = DateTime.Now - dateTime >= postavkaCooldown;
				}
				if ((!isPostavkaActive && !isClearingBoxes) & flag)
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							CreateCaches();
							isPostavkaActive = true;
							Console.WriteLine($"CreateCaches executed successfully at {DateTime.Now}");
						}
						catch (Exception ex2)
						{
							Console.WriteLine("Error in CreateCaches: " + ex2.Message);
						}
					}, "StartCreateScheduler", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 129);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error in scheduler loop: " + ex.Message);
			}
			await Task.Delay(60000);
		}
	}

	private static void ClearBoxList()
	{
		isClearingBoxes = true;
		try
		{
			int num = 1;
			foreach (Cache box in BoxList)
			{
				KeyClamp.ClearKeyClamp(ColShapeEnums.TakeBoxPostavka, num);
				if (box.Obj != null && box.Obj.Exists)
				{
					box.Obj.Delete();
				}
				if (box.Shape != null && box.Shape.Exists)
				{
					CustomColShape.DeleteColShape(box.Shape);
				}
				num++;
			}
			BoxList.Clear();
		}
		finally
		{
			isClearingBoxes = false;
		}
	}

	public static void CreateCaches()
	{
		if (!LegacySourcesEnabled)
		{
			return;
		}
		try
		{
			ClearBoxList();
			SpawnBox();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static string GetBoxType()
	{
		string[] array = new string[2] { "Militry", "Medical" };
		return array[ThreadSafeRandom.Next(0, array.Length)];
	}

	private static uint GetCacheObjectHash(string boxType)
	{
		return boxType switch
		{
			"Militry" => NAPI.Util.GetHashKey("xm_prop_crates_weapon_mix_01a"), 
			"Medical" => NAPI.Util.GetHashKey("ex_prop_crate_med_sc"), 
			"Technical" => NAPI.Util.GetHashKey("prop_box_ammo03a"), 
			_ => NAPI.Util.GetHashKey("xm_prop_crates_weapon_mix_01a"), 
		};
	}

	public static void SpawnBox()
	{
		if (!LegacySourcesEnabled)
		{
			return;
		}
		try
		{
			ClearCaches();
			Timers.StartOnce(10000, () =>
			{
				Trigger.SetMainTask(() =>
				{
					string[] array = new string[3] { "Militry", "Medical", "Technical" };
					Vector3[] array2 = CacheCoordinates.PositionGroups[0];
					Vector3[] array3 = CacheCoordinates.RotationGroups[0];
					for (int i = 0; i < array2.Length; i++)
					{
						string text = array[i];
						Cache cache = new Cache
						{
							Obj = new ExtObject(NAPI.Object.CreateObject(GetCacheObjectHash(text), array2[i], array3[i], byte.MaxValue, 0u).Handle),
							Shape = CustomColShape.CreateCylinderColShape(array2[i], 1.5f, 5f, 0u, ColShapeEnums.TakeBoxPostavka, i + 1),
							BoxType = text,
							Index = i + 1,
							Health = 100,
							IsHacked = false
						};
						cache.Shape.SetData("BoxType", text);
						cache.Shape.SetData("Index", i + 1);
						BoxList.Add(cache);
					}
					Vector3 vector = CalculateGangZonePosition(array2);
					foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
					{
						foreach (Cache box in BoxList)
						{
							if (!(box.Obj == null) && box.BoxType != null)
							{
								Vector3 position = box.Obj.Position;
								ClientEvents.createPostavkaSprite(player, position.X, position.Y, position.Z, box.BoxType, box.Health, box.Index);
							}
						}
						ClientEvents.create_blip_postavka(player, vector.X, vector.Y, vector.Z);
					}
					ClientEvents.client_postavka_createInRange(vector, 400f, vector.X, vector.Y, vector.Z, 150, 38);
				}, "SpawnBox", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 224);
			}, isnapitask: true, "SpawnBox", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 222);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static Vector3 CalculateGangZonePosition(Vector3[] positions)
	{
		if (positions.Length == 0)
		{
			return new Vector3(0f, 0f, 0f);
		}
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		foreach (Vector3 vector in positions)
		{
			num += vector.X;
			num2 += vector.Y;
			num3 += vector.Z;
		}
		int num4 = positions.Length;
		return new Vector3(num / (float)num4, num2 / (float)num4, num3 / (float)num4);
	}

	public static void ClearCaches()
	{
		try
		{
			ClearBoxList();
			ClientEvents.clearPostavkaSpritesForAll();
			ClientEvents.remove_blip_postavkaForAll();
			ClientEvents.client_postavka_removeForAll(false);
			ReplaceItemDataInVehiclesWithPostavkaZone();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		lock (hackLock)
		{
			if (hackTimers.TryGetValue(uuid, out Timer value))
			{
				value.Stop();
				DictionaryExtensions.TryRemove(hackTimers, uuid, out var _);
			}
			DictionaryExtensions.TryRemove(remainingTime, uuid, out var _);
			DictionaryExtensions.TryRemove(lastNotifyTime, uuid, out var _);
			ExtPlayer extPlayer = currentHacker;
			if (extPlayer != null && GetPlayerUuid(extPlayer) == uuid)
			{
				currentHacker = null;
			}
		}
	}

	[Interaction(ColShapeEnums.HackChitka, false, false)]
	public void HackChitk(ExtPlayer player)
	{
		if (!LegacySourcesEnabled)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || sessionData.AnimationData.CurrentAnimation != null)
		{
			return;
		}
		lock (hackLock)
		{
			if (currentHacker != null && currentHacker.Exists && currentHacker != player)
			{
				player.SendChatMessage("Кто-то уже взламывает. Подождите.");
				return;
			}
			if (!CanHackPanel(player))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "В зоне должно быть минимум два игрока вашей фракции для взлома!", 3000);
				return;
			}
			if (isPostavkaActive)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Щиток уже взломан!", 3000);
				return;
			}
			FractionData fractionData = player.GetFractionData();
			if (fractionData == null)
			{
				return;
			}
			int id = fractionData.Id;
			if (lastPostavkaEndTimeByFraction.ContainsKey(id))
			{
				TimeSpan timeSpan = DateTime.Now - lastPostavkaEndTimeByFraction[id];
				if (timeSpan < postavkaCooldown)
				{
					TimeSpan timeSpan2 = postavkaCooldown - timeSpan;
					int num = (int)timeSpan2.TotalHours;
					int minutes = timeSpan2.Minutes;
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Ваша фракция недавно взламывала щиток, подождите еще {num} ч {minutes} мин.", 3000);
					return;
				}
			}
			if (!lastNotifyTime.TryGetValue(characterData.UUID, out var value) || DateTime.Now - value >= notifyCooldown)
			{
				NotifyStartHacker(player);
				lastNotifyTime[characterData.UUID] = DateTime.Now;
			}
			int timeLeft = (remainingTime.TryGetValue(characterData.UUID, out var value2) ? value2 : 30000);
			if (Main.GetSharedData(player, "HackerChitok", defaultValue: false))
			{
				return;
			}
			currentHacker = player;
			player.SetSharedData("HackerChitok", true);
			Main.OnAntiAnim(player);
			Trigger.PlayAnimation(player, "amb@prop_human_movie_studio_light@base", "base", 39);
			ClientEvents.ShowTextVzlom(player);
			Commands.RPChat("sme", player, LangFunc.GetText("начал взлом"));
			ClientEvents.fullblockMove(player, true);
			ClientEvents.freeze(player, true);
			int playerId = player.Value;
			int generation = player.SessionData?.SessionGeneration ?? 0;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
				{
					StartHackTimer(player2, timeLeft);
				}
			}, "HackChitk", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 434);
		}
	}

	private void StartHackTimer(ExtPlayer player, int timeLeft)
	{
		int uuid = GetPlayerUuid(player);
		if (uuid <= 0)
		{
			return;
		}
		Timer timer = new Timer(1000.0);
		int elapsed = 30000 - timeLeft;
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null)
		{
			return;
		}
		int fractionId = fractionData.Id;
		int playerId = player.Value;
		int generation = player.SessionData?.SessionGeneration ?? 0;
		timer.Elapsed += (object sender, ElapsedEventArgs e) =>
		{
			Trigger.SetMainTask(() =>
			{
				elapsed += 1000;
				_ = elapsed / 1000;
				int value;
				Timer value3;
				if (!Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2))
				{
					lock (hackLock)
					{
						DictionaryExtensions.TryRemove(remainingTime, uuid, out value);
						if (hackTimers.TryGetValue(uuid, out Timer value2))
						{
							value2.Stop();
							DictionaryExtensions.TryRemove(hackTimers, uuid, out value3);
						}
						if (currentHacker != null && currentHacker.Value == playerId)
						{
							currentHacker = null;
						}
						return;
					}
				}
				if (elapsed >= 30000)
				{
					timer.Stop();
					lock (hackLock)
					{
						DictionaryExtensions.TryRemove(remainingTime, uuid, out value);
						if (hackTimers.TryGetValue(uuid, out Timer value4))
						{
							value4.Stop();
							DictionaryExtensions.TryRemove(hackTimers, uuid, out value3);
						}
						if (currentHacker == player2)
						{
							currentHacker = null;
						}
					}
					if (player2.Exists)
					{
						Trigger.StopAnimation(player2);
						Main.OffAntiAnim(player2);
						player2.SetSharedData("HackerChitok", false);
						ClientEvents.OffShowTextVzlom(player2);
						ClientEvents.fullblockMove(player2, false);
						ClientEvents.freeze(player2, false);
						Notify.Send(player2, NotifyType.Info, NotifyPosition.BottomCenter, "Вы успешно взломали щиток!", 3000);
						NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 175);
					}
					lock (hackLock)
					{
						isPostavkaActive = true;
					}
					SpawnBox();
					if (player2.Exists)
					{
						player2.GetCharacterData();
						SendMessageToFactions(new int[1] { fractionId }, "Ваша фракция взломала щиток! У вас есть 30 минут, чтобы погрузить ящики и отвезти их на склад своей фракции!");
					}
				}
				else
				{
					remainingTime[uuid] = 30000 - elapsed;
				}
			}, "StartHackTimer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 465);
		};
		timer.Start();
		hackTimers[uuid] = timer;
		static void SendMessageToFactions(IEnumerable<int> factionIds, string message)
		{
			foreach (int factionId in factionIds)
			{
				Manager.sendFractionMessage(factionId, "!{#F08080}[F] " + message, inChat: true);
			}
		}
	}

	[CustomEvent("server.cancel.hack.chitok")]
	public void CancelHackChitok(ExtPlayer player)
	{
		try
		{
			int playerId = player.Value;
			int generation = player.SessionData?.SessionGeneration ?? 0;
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetSessionData() != null)
				{
					CharacterData characterData = player2.GetCharacterData();
					if (characterData != null)
					{
						lock (hackLock)
						{
							int uUID = characterData.UUID;
							if (Main.GetSharedData(player2, "HackerChitok", defaultValue: false))
							{
								if (hackTimers.TryGetValue(uUID, out Timer value))
								{
									value.Stop();
									DictionaryExtensions.TryRemove(hackTimers, uUID, out var _);
								}
								if (player2.Exists)
								{
									Trigger.StopAnimation(player2);
									Main.OffAntiAnim(player2);
									player2.SetSharedData("HackerChitok", false);
									ClientEvents.OffShowTextVzlom(player2);
									ClientEvents.fullblockMove(player2, false);
									ClientEvents.freeze(player2, false);
								}
								if (remainingTime.TryGetValue(uUID, out var value3))
								{
									int num = (30000 - value3) / 1000;
									Console.WriteLine($"Hacking canceled. Player hacked for {num} seconds. Remaining: {value3 / 1000} seconds.");
								}
								else
								{
									Console.WriteLine("Warning: No remaining time found for player " + player2.Name + ". Starting new hacking session.");
									remainingTime[uUID] = 30000;
								}
								if (currentHacker == player2)
								{
									currentHacker = null;
								}
							}
						}
					}
				}
			}, "CancelHackChitok", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 543);
		}
		catch (Exception arg)
		{
			Console.WriteLine($"CancelHackChitok Exception: {arg}");
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			ClearForPlayer(player);
		}
		catch (Exception arg)
		{
			Console.WriteLine($"OnPlayerDisconnected Exception: {arg}");
		}
	}

	[CustomEvent("server.take.box.postavka")]
	public void TakeBoxPostavka(ExtPlayer player, int index)
	{
		if (InboundArgs.server_take_box_postavkaArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			index = dto.A0;
			OpenCaches(player, index);
		}
	}

	[Interaction(ColShapeEnums.TakeBoxPostavka, false, false)]
	public void OpenCaches(ExtPlayer player, int index)
	{
		if (!LegacySourcesEnabled || player.GetSessionData() == null || player.GetCharacterData() == null)
		{
			return;
		}
		if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках уже есть ящик", 3000);
			return;
		}
		if (index <= 0 || index > BoxList.Count)
		{
			Console.WriteLine($"Invalid index: {index}, BoxList.Count: {BoxList.Count}");
			return;
		}
		Cache cache = BoxList[index - 1];
		if (cache == null)
		{
			Console.WriteLine("(cache == null)");
		}
		else
		{
			if (cache.Obj == null)
			{
				return;
			}
			Vector3 position = cache.Obj.Position;
			if (player.Position.DistanceTo(position) > 5f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы слишком далеко от ящика", 3000);
				return;
			}
			if (cache.Health <= 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот ящик пуст", 3000);
				return;
			}
			if (!cache.IsHacked)
			{
				StartPostavka(player, cache, BoxList.Count);
			}
			if (MaterialSupplyRules.IsMajesticFraction(player.GetFractionId()))
			{
				int sourceUuid = player.GetUUID();
				int sourceGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
				int sourcePlayerId = player.Value;
				int sourceFraction = player.GetFractionId();
				string type;
				if (cache.BoxType == "Medical")
				{
					type = "medical";
				}
				else
				{
					type = ((cache.BoxType == "Technical") ? "technical" : "weapon");
				}
				if (MaterialCarryService.Acquire(player, MaterialSupplyRules.Crate(type), Main.GetSharedData(player, "PostavkaColshape", defaultValue: false), (bool ok) =>
				{
					cache.PendingClaims--;
					if (BoxList.Contains(cache))
					{
						if (!ok)
						{
							cache.Health += 10;
						}
						if (ok)
						{
							ExtPlayer player2 = ((Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == sourceUuid) ? player3 : null);
							CompleteCachePickup(player2, cache, index, sourceFraction);
						}
					}
				}))
				{
					cache.Health -= 10;
					cache.PendingClaims++;
				}
			}
			else if (!(cache.BoxType == "Technical"))
			{
				TakeBox(player, cache, index);
				cache.Health -= 10;
				CompleteCachePickup(player, cache, index);
			}
		}
	}

	private void CompleteCachePickup(ExtPlayer? player, Cache cache, int index, int sourceFraction = 0)
	{
		if (cache.Health <= 0 && cache.PendingClaims == 0)
		{
			removedBoxesCount++;
			cache.Health = 0;
			int num = Enumerable.Count(BoxList, (Cache box) => box.Health > 0 || box.PendingClaims > 0);
			if (num <= 0)
			{
				if (player != null)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы забрали последний ящик!", 3000);
				}
			}
			else if (player != null)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Ящик взят", 3000);
			}
			NotifyDeleteBox(player, cache, index, sourceFraction);
			Vector3 vector;
			if (cache.Obj != null && cache.Obj.Exists)
			{
				vector = cache.Obj.Position;
			}
			else
			{
				vector = ((cache.Shape != null && cache.Shape.Exists) ? cache.Shape.Position : (player?.Position ?? new Vector3()));
			}
			if (cache.Obj != null && cache.Obj.Exists)
			{
				cache.Obj.Delete();
			}
			if (cache.Shape != null && cache.Shape.Exists)
			{
				CustomColShape.DeleteColShape(cache.Shape);
			}
			ClientEvents.removePostavkaSpriteInRange(vector, 400f, vector.X, vector.Y, vector.Z);
			if (num > 0)
			{
				return;
			}
			lock (hackLock)
			{
				isPostavkaActive = false;
			}
			FractionData fractionData = ((sourceFraction > 0) ? Manager.GetFractionData(sourceFraction) : player?.GetFractionData());
			if (fractionData != null)
			{
				int id = fractionData.Id;
				lock (hackLock)
				{
					lastPostavkaEndTimeByFraction[id] = DateTime.Now;
				}
			}
			removedBoxesCount = 0;
			Timers.StartOnce(120000, () =>
			{
				Trigger.SetMainTask(ClearCaches, "CompleteCachePickup", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 765);
			}, isnapitask: true, "CompleteCachePickup", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Jobs\\Postavka\\Repository.cs", 765);
		}
		else
		{
			if (player != null)
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Осталось {cache.Health}% от ресурсов этого ящика", 3000);
			}
			ExtObject obj = cache.Obj;
			if (obj != null && obj.Exists)
			{
				ClientEvents.updatePostavkaSpriteInRange(obj.Position, 400f, obj.Position.X, obj.Position.Y, obj.Position.Z, cache.Health);
			}
		}
	}

	public void NotifyDeleteBox(ExtPlayer? player, Cache cache, int totalBoxes, int sourceFraction = 0)
	{
		string boxType = cache.BoxType;
		if (boxType == null)
		{
			return;
		}
		int index = cache.Index;
		cache.IsHacked = true;
		string format = $"Сработала сигнализация на погрузочной площадке, ящик: {boxType} № {index} был полностью разобран. Срочно прибудьте на место!";
		string format2 = $"Стукач проинформировал: Погрузочная площадка, силовые структуры закончили погрузку ящика: {boxType} № {index}.";
		FractionData fractionData = ((sourceFraction > 0) ? Manager.GetFractionData(sourceFraction) : player?.GetFractionData());
		if (fractionData == null)
		{
			NeptuneEvo.Fractions.Models.Fractions[] source = new NeptuneEvo.Fractions.Models.Fractions[6]
			{
				NeptuneEvo.Fractions.Models.Fractions.ARMY,
				NeptuneEvo.Fractions.Models.Fractions.CITY,
				NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
				NeptuneEvo.Fractions.Models.Fractions.POLICE,
				NeptuneEvo.Fractions.Models.Fractions.FIB,
				NeptuneEvo.Fractions.Models.Fractions.EMS
			};
			NeptuneEvo.Fractions.Models.Fractions[] source2 = new NeptuneEvo.Fractions.Models.Fractions[9]
			{
				NeptuneEvo.Fractions.Models.Fractions.FAMILY,
				NeptuneEvo.Fractions.Models.Fractions.VAGOS,
				NeptuneEvo.Fractions.Models.Fractions.MARABUNTA,
				NeptuneEvo.Fractions.Models.Fractions.BALLAS,
				NeptuneEvo.Fractions.Models.Fractions.BLOOD,
				NeptuneEvo.Fractions.Models.Fractions.YAKUZA,
				NeptuneEvo.Fractions.Models.Fractions.RUSSIAN,
				NeptuneEvo.Fractions.Models.Fractions.ARMENIAN,
				NeptuneEvo.Fractions.Models.Fractions.LCN
			};
			foreach (int item in source.Cast<int>())
			{
				Manager.sendFractionMessage(item, "!{#F08080}[F] " + LangFunc.GetText(format), inChat: true);
			}
			{
				foreach (int item2 in source2.Cast<int>())
				{
					Manager.sendFractionMessage(item2, "!{#F08080}[F] " + LangFunc.GetText(format2), inChat: true);
				}
				return;
			}
		}
		int fractionId = fractionData.Id;
		NeptuneEvo.Fractions.Models.Fractions[] source3 = new NeptuneEvo.Fractions.Models.Fractions[6]
		{
			NeptuneEvo.Fractions.Models.Fractions.ARMY,
			NeptuneEvo.Fractions.Models.Fractions.CITY,
			NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
			NeptuneEvo.Fractions.Models.Fractions.POLICE,
			NeptuneEvo.Fractions.Models.Fractions.FIB,
			NeptuneEvo.Fractions.Models.Fractions.EMS
		};
		NeptuneEvo.Fractions.Models.Fractions[] source4 = new NeptuneEvo.Fractions.Models.Fractions[9]
		{
			NeptuneEvo.Fractions.Models.Fractions.FAMILY,
			NeptuneEvo.Fractions.Models.Fractions.VAGOS,
			NeptuneEvo.Fractions.Models.Fractions.MARABUNTA,
			NeptuneEvo.Fractions.Models.Fractions.BALLAS,
			NeptuneEvo.Fractions.Models.Fractions.BLOOD,
			NeptuneEvo.Fractions.Models.Fractions.YAKUZA,
			NeptuneEvo.Fractions.Models.Fractions.RUSSIAN,
			NeptuneEvo.Fractions.Models.Fractions.ARMENIAN,
			NeptuneEvo.Fractions.Models.Fractions.LCN
		};
		if (IsPlayerInCriminalFaction(fractionId))
		{
			SendMessageToFactions(source3.Cast<int>(), LangFunc.GetText(format));
			IEnumerable<NeptuneEvo.Fractions.Models.Fractions> source5 = source4.Where((NeptuneEvo.Fractions.Models.Fractions f) => f != (NeptuneEvo.Fractions.Models.Fractions)fractionId);
			object[] array = new object[4];
			NeptuneEvo.Fractions.Models.Fractions fractions = (NeptuneEvo.Fractions.Models.Fractions)fractionId;
			array[0] = fractions.ToString();
			array[1] = boxType;
			array[2] = index;
			array[3] = totalBoxes;
			string message = string.Format("Стукач проинформировал: Погрузочная площадка, {0} полностью погрузила ящик: {1} № {2} из {3}.", array);
			SendMessageToFactions(source5.Cast<int>(), message);
			SendMessageToFactions(new int[1] { fractionId }, $"Ваша фракция завершила погрузку ящика: {boxType} № {index} из {totalBoxes}");
		}
		else
		{
			SendMessageToFactions(source4.Cast<int>(), LangFunc.GetText(format2));
			SendMessageToFactions(new int[1] { fractionId }, $"Ваша фракция завершила погрузку ящика: {boxType} № {index} из {totalBoxes}");
		}
		static void SendMessageToFactions(IEnumerable<int> factionIds, string text)
		{
			foreach (int factionId in factionIds)
			{
				Manager.sendFractionMessage(factionId, "!{#F08080}[F] " + text, inChat: true);
			}
		}
	}

	public void NotifyStartHacker(ExtPlayer player)
	{
		string format = "Сработала сигнализация на Humane Labs, срочно прибудьте на место.";
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null)
		{
			foreach (int item in new NeptuneEvo.Fractions.Models.Fractions[6]
			{
				NeptuneEvo.Fractions.Models.Fractions.ARMY,
				NeptuneEvo.Fractions.Models.Fractions.CITY,
				NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
				NeptuneEvo.Fractions.Models.Fractions.POLICE,
				NeptuneEvo.Fractions.Models.Fractions.FIB,
				NeptuneEvo.Fractions.Models.Fractions.EMS
			}.Cast<int>())
			{
				Manager.sendFractionMessage(item, "!{#F08080}[F] " + LangFunc.GetText(format), inChat: true);
			}
			return;
		}
		int fractionId = fractionData.Id;
		NeptuneEvo.Fractions.Models.Fractions[] source = new NeptuneEvo.Fractions.Models.Fractions[6]
		{
			NeptuneEvo.Fractions.Models.Fractions.ARMY,
			NeptuneEvo.Fractions.Models.Fractions.CITY,
			NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
			NeptuneEvo.Fractions.Models.Fractions.POLICE,
			NeptuneEvo.Fractions.Models.Fractions.FIB,
			NeptuneEvo.Fractions.Models.Fractions.EMS
		};
		NeptuneEvo.Fractions.Models.Fractions[] source2 = new NeptuneEvo.Fractions.Models.Fractions[9]
		{
			NeptuneEvo.Fractions.Models.Fractions.FAMILY,
			NeptuneEvo.Fractions.Models.Fractions.VAGOS,
			NeptuneEvo.Fractions.Models.Fractions.MARABUNTA,
			NeptuneEvo.Fractions.Models.Fractions.BALLAS,
			NeptuneEvo.Fractions.Models.Fractions.BLOOD,
			NeptuneEvo.Fractions.Models.Fractions.YAKUZA,
			NeptuneEvo.Fractions.Models.Fractions.RUSSIAN,
			NeptuneEvo.Fractions.Models.Fractions.ARMENIAN,
			NeptuneEvo.Fractions.Models.Fractions.LCN
		};
		if (IsPlayerInCriminalFaction(fractionId))
		{
			SendMessageToFactions(source.Cast<int>(), LangFunc.GetText(format));
			IEnumerable<NeptuneEvo.Fractions.Models.Fractions> source3 = source2.Where((NeptuneEvo.Fractions.Models.Fractions f) => f != (NeptuneEvo.Fractions.Models.Fractions)fractionId);
			NeptuneEvo.Fractions.Models.Fractions fractions = (NeptuneEvo.Fractions.Models.Fractions)fractionId;
			SendMessageToFactions(text: "Стукач проинформировал: Humane Labs, " + fractions.ToString() + " взламывают щитки.", factionIds: source3.Cast<int>());
			SendMessageToFactions(new int[1] { fractionId }, "Ваша фракция начала взлом щитка! Продержитесь, и сможете погрузить ящики.");
		}
		else
		{
			NeptuneEvo.Fractions.Models.Fractions fractions = (NeptuneEvo.Fractions.Models.Fractions)fractionId;
			string message = "Стукач проинформировал: Humane Labs, " + fractions.ToString() + " взламывают щитки.";
			SendMessageToFactions(source2.Cast<int>(), message);
			SendMessageToFactions(new int[1] { fractionId }, "Ваша фракция начала взлом щитка! Продержитесь, и сможете погрузить ящики.");
		}
		static void SendMessageToFactions(IEnumerable<int> factionIds, string text)
		{
			foreach (int factionId in factionIds)
			{
				Manager.sendFractionMessage(factionId, "!{#F08080}[F] " + text, inChat: true);
			}
		}
	}

	public void StartPostavka(ExtPlayer player, Cache cache, int totalBoxes)
	{
		string boxType = cache.BoxType;
		if (boxType == null)
		{
			return;
		}
		int index = cache.Index;
		cache.IsHacked = true;
		string format = $"Сработала сигнализация на погрузочной площадке, ящик: {boxType} № {index} из {totalBoxes}. Срочно прибудьте на место!";
		string format2 = $"Стукач проинформировал: Погрузочная площадка, происходит погрузка от силовых структур ящика: {boxType} № {index} из {totalBoxes}.";
		if (player.GetSessionData() == null)
		{
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null)
		{
			return;
		}
		int fractionId = fractionData.Id;
		NeptuneEvo.Fractions.Models.Fractions[] source = new NeptuneEvo.Fractions.Models.Fractions[6]
		{
			NeptuneEvo.Fractions.Models.Fractions.ARMY,
			NeptuneEvo.Fractions.Models.Fractions.CITY,
			NeptuneEvo.Fractions.Models.Fractions.SHERIFF,
			NeptuneEvo.Fractions.Models.Fractions.POLICE,
			NeptuneEvo.Fractions.Models.Fractions.FIB,
			NeptuneEvo.Fractions.Models.Fractions.EMS
		};
		NeptuneEvo.Fractions.Models.Fractions[] source2 = new NeptuneEvo.Fractions.Models.Fractions[9]
		{
			NeptuneEvo.Fractions.Models.Fractions.FAMILY,
			NeptuneEvo.Fractions.Models.Fractions.VAGOS,
			NeptuneEvo.Fractions.Models.Fractions.MARABUNTA,
			NeptuneEvo.Fractions.Models.Fractions.BALLAS,
			NeptuneEvo.Fractions.Models.Fractions.BLOOD,
			NeptuneEvo.Fractions.Models.Fractions.YAKUZA,
			NeptuneEvo.Fractions.Models.Fractions.RUSSIAN,
			NeptuneEvo.Fractions.Models.Fractions.ARMENIAN,
			NeptuneEvo.Fractions.Models.Fractions.LCN
		};
		if (IsPlayerInCriminalFaction(fractionId))
		{
			SendMessageToFactions(source.Cast<int>(), LangFunc.GetText(format));
			IEnumerable<NeptuneEvo.Fractions.Models.Fractions> source3 = source2.Where((NeptuneEvo.Fractions.Models.Fractions f) => f != (NeptuneEvo.Fractions.Models.Fractions)fractionId);
			object[] array = new object[4];
			NeptuneEvo.Fractions.Models.Fractions fractions = (NeptuneEvo.Fractions.Models.Fractions)fractionId;
			array[0] = fractions.ToString();
			array[1] = boxType;
			array[2] = index;
			array[3] = totalBoxes;
			string message = string.Format("Стукач проинформировал: Погрузочная площадка, происходит погрузка от {0} ящика: {1} № {2} из {3}.", array);
			SendMessageToFactions(source3.Cast<int>(), message);
			SendMessageToFactions(new int[1] { fractionId }, $"Ваша фракция приступила ко взлому ящика: {boxType} № {index} из {totalBoxes}");
		}
		else
		{
			SendMessageToFactions(source2.Cast<int>(), LangFunc.GetText(format2));
			SendMessageToFactions(new int[1] { fractionId }, $"Ваша фракция приступила ко взлому ящика: {boxType} № {index} из {totalBoxes}");
		}
		static void SendMessageToFactions(IEnumerable<int> factionIds, string text)
		{
			foreach (int factionId in factionIds)
			{
				Manager.sendFractionMessage(factionId, "!{#F08080}[F] " + text, inChat: true);
			}
		}
	}

	public static bool IsPlayerInCriminalFaction(int fractionId)
	{
		return criminalFactions.Contains(fractionId);
	}

	private void TakeBox(ExtPlayer player, Cache cache, int index)
	{
		if (Attachments.HasAttachment(player, Attachments.AttachmentsName.Armybox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medbox) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Medboxaz) || Attachments.HasAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас в руках уже есть ящик", 3000);
			return;
		}
		bool flag = false;
		if (cache.BoxType == "Militry")
		{
			DateTime now = DateTime.Now;
			if ((now - lastHeavySniperBoxServerTime).TotalHours >= 24.0)
			{
				lock (hackLock)
				{
					if (ThreadSafeRandom.Next(100) < 30)
					{
						lastHeavySniperBoxServerTime = now;
						Attachments.AddAttachment(player, Attachments.AttachmentsName.Heavysnipermk2box);
						flag = true;
					}
				}
			}
			if (!flag)
			{
				Attachments.AddAttachment(player, Attachments.AttachmentsName.Armybox);
				flag = true;
			}
		}
		else if (cache.BoxType == "Medical")
		{
			lock (hackLock)
			{
				if (ThreadSafeRandom.Next(100) < 50)
				{
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Medbox);
				}
				else
				{
					Attachments.AddAttachment(player, Attachments.AttachmentsName.Medboxaz);
				}
			}
			flag = true;
		}
		if (flag)
		{
			ClientEvents.ShowTextPostavka(player);
			Trigger.PlayAnimation(player, "anim@heists@box_carry@", "idle", 49);
		}
	}

	public static void ReplaceItemDataInVehicle(ExtPlayer player)
	{
		try
		{
			if (player?.Vehicle == null)
			{
				return;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
			if (extVehicle == null || !extVehicle.Exists)
			{
				return;
			}
			extVehicle.GetVehicleLocalData();
			string numberPlate = extVehicle.NumberPlate;
			if (!NeptuneEvo.Chars.Repository.ItemsData.ContainsKey("vehicle_" + numberPlate) || !NeptuneEvo.Chars.Repository.ItemsData["vehicle_" + numberPlate].ContainsKey("vehicle"))
			{
				return;
			}
			foreach (InventoryItemData item in NeptuneEvo.Chars.Repository.ItemsData["vehicle_" + numberPlate]["vehicle"].Values.ToList())
			{
				if (!MaterialSupplyRules.IsCrate(item.ItemId) && !string.IsNullOrEmpty(item.Data) && item.Data.Contains("FARMY"))
				{
					item.Data = item.Data.Replace("FARMY", "ARMY");
					NeptuneEvo.Chars.Repository.SetItemData(player, "vehicle", item.Index, item, send: true);
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"ReplaceItemDataInVehicle Exception: {arg}");
		}
	}

	public static void ReplaceItemDataInVehiclesWithPostavkaZone()
	{
		try
		{
			foreach (ExtVehicle item in Entities.Vehicles.All.OfType<ExtVehicle>())
			{
				if (item == null || !item.Exists || !Main.GetSharedData(item, "IS_IN_POSTAVKA_ZONE", defaultValue: false) || item.GetVehicleLocalData() == null)
				{
					continue;
				}
				string numberPlate = item.NumberPlate;
				if (!NeptuneEvo.Chars.Repository.ItemsData.ContainsKey("vehicle_" + numberPlate) || !NeptuneEvo.Chars.Repository.ItemsData["vehicle_" + numberPlate].ContainsKey("vehicle"))
				{
					continue;
				}
				foreach (InventoryItemData item2 in NeptuneEvo.Chars.Repository.ItemsData["vehicle_" + numberPlate]["vehicle"].Values.ToList())
				{
					if (!MaterialSupplyRules.IsCrate(item2.ItemId) && !string.IsNullOrEmpty(item2.Data) && item2.Data.Contains("FARMY"))
					{
						item2.Data = item2.Data.Replace("FARMY", "ARMY");
					}
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"ReplaceItemDataInVehiclesWithPostavkaZone Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.Postavka, true, false)]
	public void In_Postavka(ExtPlayer player)
	{
		try
		{
			player.SetSharedData("PostavkaColshape", true);
		}
		catch (Exception arg)
		{
			Console.WriteLine($"In_Postavka Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.Postavka, false, true)]
	public void Out_Postavka(ExtPlayer player)
	{
		try
		{
			player.SetSharedData("PostavkaColshape", false);
			ReplaceItemDataInVehicle(player);
		}
		catch (Exception arg)
		{
			Console.WriteLine($"Out_Postavka Exception: {arg}");
		}
	}

	[CustomEvent("server.exit.postavka.colshape")]
	public void ExitColshapePostavka(ExtPlayer player)
	{
		try
		{
			player.SetSharedData("PostavkaColshape", false);
			ReplaceItemDataInVehicle(player);
			if (!(player.Vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null) && extVehicle.Exists && extVehicle.GetVehicleLocalData() != null)
				{
					extVehicle.SetSharedData("IS_IN_POSTAVKA_ZONE", false);
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"ExitColshapePostavka Exception: {arg}");
		}
	}

	[CustomEvent("server.enter.postavka.colshape")]
	public void EnterColshapePostavka(ExtPlayer player)
	{
		try
		{
			player.SetSharedData("PostavkaColshape", true);
			if (!(player.Vehicle == null))
			{
				ExtVehicle extVehicle = ExtVehicle.FromVehicle(player.Vehicle);
				if (!(extVehicle == null) && extVehicle.Exists && extVehicle.GetVehicleLocalData() != null)
				{
					extVehicle.SetSharedData("IS_IN_POSTAVKA_ZONE", true);
					UpdateMaterialCountInVehicle(extVehicle);
				}
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"ExitColshapePostavka Exception: {arg}");
		}
	}

	public static void LoadAllActiveBoxesForPlayer(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.IsCharacterData())
			{
				return;
			}
			Vector3 vector = CalculateGangZonePosition(CacheCoordinates.PositionGroups[0]);
			ClientEvents.client_postavka_create_only_shape(player, vector.X, vector.Y, vector.Z, 150, 38);
			if (BoxList == null || BoxList.Count == 0)
			{
				return;
			}
			List<Cache> list = BoxList.Where((Cache box) => box.Obj != null && box.Health > 0).ToList();
			if (list.Count == 0)
			{
				return;
			}
			foreach (Cache item in list)
			{
				if (!(item.Obj == null) && item.BoxType != null)
				{
					Vector3 position = item.Obj.Position;
					ClientEvents.createPostavkaSprite(player, position.X, position.Y, position.Z, item.BoxType, item.Health, item.Index);
				}
			}
			ClientEvents.client_postavka_create(player, vector.X, vector.Y, vector.Z, 150, 38);
			ClientEvents.create_blip_postavka(player, vector.X, vector.Y, vector.Z);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void UpdateMaterialCountInVehicle(Vehicle vehicle)
	{
		try
		{
			string vehicleToInventory = VehicleManager.GetVehicleToInventory(vehicle.NumberPlate);
			int num = 0;
			HashSet<int> hashSet = new HashSet<int>();
			bool value = false;
			if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(vehicleToInventory, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value2) && value2 != null && value2.TryGetValue("vehicle", out var value3))
			{
				foreach (InventoryItemData item in value3.Values.ToList())
				{
					if (MaterialSupplyRules.IsCargo(item.ItemId))
					{
						num += item.Count * MaterialSupplyRules.Units(item.ItemId, item.Data);
						if (MaterialSupplyRules.IsCrate(item.ItemId) && item.Count > 0)
						{
							value = true;
						}
						int num2 = MaterialSupplyRules.RequestId(item.Data);
						if (MaterialSupplyRules.IsAirCargo(item.Data) || num2 > 0)
						{
							hashSet.Add(MaterialSupplyRules.IsAirCargo(item.Data) ? 14 : NeptuneEvo.Fractions.SupplyRequests.Repository.Destination(num2));
						}
					}
				}
			}
			vehicle.SetSharedData("MATERIAL_COUNT", num);
			vehicle.SetSharedData("MATERIAL_HAS_CRATE", value);
			vehicle.SetSharedData("MATERIAL_DESTINATION", (from id in hashSet
				where Stocks.matsCoords.ContainsKey(id)
				orderby vehicle.Position.DistanceTo(Stocks.matsCoords[id])
				select id).FirstOrDefault());
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if ((object)extVehicle != null)
			{
				vehicle.SetSharedData("MATERIAL_CAPACITY", MaterialSupplyRules.VehicleCapacity(extVehicle));
				if (NeptuneEvo.Fractions.SupplyCombat.Repository.HasSupplyCargo(extVehicle))
				{
					NeptuneEvo.Fractions.SupplyCombat.Repository.RecoverVehicle(extVehicle);
				}
				else if (NeptuneEvo.Fractions.SupplyCombat.Repository.IsPostavkaVehicle(extVehicle))
				{
					NeptuneEvo.Fractions.SupplyCombat.Repository.OnPostavkaStatusCleared(extVehicle);
				}
			}
		}
		catch (Exception arg)
		{
			NAPI.Util.ConsoleOutput($"UpdateMaterialCountInVehicle Exception: {arg}");
		}
	}
}
