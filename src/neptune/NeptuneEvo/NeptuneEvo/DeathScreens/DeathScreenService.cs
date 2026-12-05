using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.DeathScreens;

public sealed class DeathScreenService : Script
{
	private static readonly HashSet<int> Pending = new HashSet<int>();

	private static readonly nLog Log = new nLog("DeathScreens");

	[CustomEvent("server.deathScreen.action")]
	public void Action(ExtPlayer player, string action, string entity, int id, int epoch)
	{
		if (action == null || action.Length > 16 || entity == null || entity.Length > 32)
		{
			return;
		}
		int handle = player.Value;
		int generation = player.GetSessionData()?.SessionGeneration ?? 0;
		Trigger.SetMainTask(() =>
		{
			if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player2) && player2.IsCharacterData())
			{
				if (action == "extend")
				{
					Ems.TryExtendDeathTimer(player2, epoch);
				}
				else if (action == "timer")
				{
					Timer(player2);
				}
				else if (action == "spawn")
				{
					DeathSpawnService.Select(player2, entity, epoch);
				}
				else if ((!(action != "catalog") || !(action != "equip")) && Pending.Add(player2.GetUUID()))
				{
					int uuid = player2.GetUUID();
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						string message = "";
						DeathSkinState state = new DeathSkinState();
						try
						{
							if (action == "equip")
							{
								bool flag = !(await Trigger.RunOnMainThreadAsync(() =>
								{
									if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == uuid)
									{
										SessionData sessionData = player3.GetSessionData();
										if (sessionData != null && !sessionData.DeathData.InDeath)
										{
											return !sessionData.DeathData.IsDying;
										}
									}
									return false;
								}, "Action", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 56).ConfigureAwait(continueOnCapturedContext: false));
								if (!flag)
								{
									flag = !(await DeathScreenStore.EquipAsync(uuid, entity, id).ConfigureAwait(continueOnCapturedContext: false));
								}
								if (flag)
								{
									message = "Это оформление недоступно.";
								}
							}
							state = await DeathScreenStore.LoadAsync(uuid).ConfigureAwait(continueOnCapturedContext: false);
						}
						catch (Exception arg)
						{
							Log.Write($"Catalog/equip uuid={uuid}: {arg}");
							message = "Не удалось обновить оформление. Повторите действие.";
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							Pending.Remove(uuid);
							if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == uuid)
							{
								ClientEvents.client_deathScreen_state(player3, JsonConvert.SerializeObject(new
								{
									mode = "catalog",
									owned = state.Owned,
									equipped = state.Equipped,
									message = message
								}));
							}
						}, "Action", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 65).ConfigureAwait(continueOnCapturedContext: false);
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Action", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 48) != TaskQueueAdmitResult.Accepted)
					{
						Pending.Remove(uuid);
						ClientEvents.client_deathScreen_state(player2, JsonConvert.SerializeObject(new
						{
							mode = "error",
							message = "Сервис перегружен. Повторите действие."
						}));
					}
				}
			}
		}, "Action", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 40);
	}

	public static void Timer(ExtPlayer player)
	{
		DeathData deathData = player.GetSessionData()?.DeathData;
		if (deathData == null)
		{
			return;
		}
		int deathEpoch = deathData.DeathEpoch;
		long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		long endsAt = ((deathData.DeathTimerEndsAt.Year < 1970) ? 0 : new DateTimeOffset(deathData.DeathTimerEndsAt).ToUnixTimeMilliseconds());
		bool active = deathData.InDeath && !deathData.HospitalTransitionStarted;
		bool canExtend = Ems.CanExtendDeathTimer(player);
		object[] places;
		if (!deathData.InDeath || deathData.HospitalChoiceMade)
		{
			places = Array.Empty<object>();
		}
		else
		{
			object[] array = (from place in DeathSpawnService.Options(player)
				select new
				{
					id = place.Id,
					title = place.Title,
					icon = place.Icon
				}).ToArray();
			places = array;
		}
		ClientEvents.client_deathScreen_state(player, JsonConvert.SerializeObject(new
		{
			mode = "timer",
			epoch = deathEpoch,
			now = now,
			endsAt = endsAt,
			active = active,
			canExtend = canExtend,
			extensionSeconds = 120,
			places = places
		}));
	}

	private static ItemId WeaponItem(uint hash)
	{
		if (!Enum.TryParse<ItemId>(Enum.GetName(typeof(WeaponRepository.Hash), (int)hash), out var result))
		{
			return ItemId.Debug;
		}
		return result;
	}

	public static void RecordHit(ExtPlayer victim, ExtPlayer? attacker, uint weapon, int damage)
	{
		DeathData deathData = victim.GetSessionData()?.DeathData;
		if (deathData != null && !(attacker == null) && !(attacker == victim) && damage > 0)
		{
			ItemId itemId = WeaponItem(weapon);
			string text;
			if (NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
			{
				text = value.Name;
			}
			else
			{
				text = (Ems.weaponHashToString.TryGetValue(weapon, out string value2) ? value2 : "Неизвестно");
			}
			deathData.RecentDamage.RemoveAll((DeathDamageEntry hit) => (DateTime.UtcNow - hit.At).TotalSeconds > 60.0);
			InventoryItemData inventoryItemData = attacker.GetSessionData()?.ActiveWeap?.Item;
			deathData.RecentDamage.Add(new DeathDamageEntry
			{
				WeaponSqlId = ((inventoryItemData != null && inventoryItemData.ItemId == itemId) ? inventoryItemData.SqlId : 0),
				WeaponId = (int)itemId,
				Name = attacker.Name.Replace('_', ' '),
				StaticId = attacker.GetUUID(),
				Weapon = (text ?? "Неизвестно"),
				Damage = damage,
				At = DateTime.UtcNow
			});
			if (deathData.RecentDamage.Count > 10)
			{
				deathData.RecentDamage.RemoveAt(0);
			}
		}
	}

	public static void Capture(ExtPlayer victim, ExtPlayer? killer, uint weapon)
	{
		SessionData session = victim.GetSessionData();
		if (session == null)
		{
			return;
		}
		int handle = victim.Value;
		int generation = session.SessionGeneration;
		int uuid = victim.GetUUID();
		int epoch = session.DeathData.DeathEpoch;
		if (killer == victim || (killer != null && !killer.IsCharacterData()))
		{
			killer = null;
		}
		int killerUuid = killer?.GetUUID() ?? 0;
		string killerName = killer?.Name.Replace('_', ' ');
		bool killerNone = killer == null;
		int distance = ((killer != null) ? ((int)killer.Position.DistanceTo(victim.Position)) : 0);
		long deathTime = session.DeathData.DeathStartedAt;
		string text = killer?.GetAccountData()?.SocialClubName ?? "";
		string avatar = ((text.Length > 0 && text.All((char c) => char.IsLetterOrDigit(c) || c == '_')) ? ("https://a.rsg.sc/n/" + text + "/s") : "");
		int weaponId;
		ItemId itemId = (ItemId)(weaponId = (int)WeaponItem(weapon));
		string weaponName;
		if (weaponId != 0 && NeptuneEvo.Chars.Repository.ItemsInfo.TryGetValue(itemId, out ItemsInfo value))
		{
			weaponName = value.Name;
		}
		else
		{
			weaponName = (Ems.weaponHashToString.TryGetValue(weapon, out string value2) ? value2 : "");
		}
		InventoryItemData inventoryItemData = killer?.GetSessionData()?.ActiveWeap?.Item;
		string weaponImage = ((inventoryItemData != null && inventoryItemData.ItemId == itemId) ? (inventoryItemData.SkinItemsPng ?? "") : "");
		int weaponSqlId = session.DeathData.RecentDamage.LastOrDefault((DeathDamageEntry hit) => hit.StaticId == killerUuid && hit.WeaponId == weaponId)?.WeaponSqlId ?? ((inventoryItemData != null && inventoryItemData.ItemId == itemId) ? inventoryItemData.SqlId : 0);
		RouletteItemData rouletteItemData = ((weaponImage.Length > 0) ? NeptuneEvo.Chars.Repository.RouletteCasesData.SelectMany((RouletteCaseData c) => c.RouletteItemsData ?? new List<RouletteItemData>()).FirstOrDefault((RouletteItemData prize) => prize.RewardType == RouletteRewardType.Item && (int?)prize.RewardData["itemId"] == weaponId && prize.Image != null && prize.Image.EndsWith("/" + weaponImage + ".png", StringComparison.OrdinalIgnoreCase)) : null);
		if (rouletteItemData != null && !string.IsNullOrWhiteSpace(rouletteItemData.Name))
		{
			weaponName = rouletteItemData.Name;
		}
		string weaponColor = ((rouletteItemData == null) ? "gray" : rouletteItemData.Color.ToString().ToLowerInvariant());
		var damage = (from hit in session.DeathData.RecentDamage
			where (DateTime.UtcNow - hit.At).TotalSeconds <= 60.0
			select new
			{
				name = hit.Name,
				staticId = hit.StaticId,
				weapon = hit.Weapon,
				weaponId = hit.WeaponId,
				damage = hit.Damage,
				time = new DateTimeOffset(hit.At).ToUnixTimeMilliseconds()
			}).ToArray();
		session.DeathData.KillerCard = BuildCard(new DeathSkinState(), 0);
		ClientEvents.client_deathScreen_state(victim, session.DeathData.KillerCard);
		Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			DeathSkinState state = new DeathSkinState();
			int weaponKills = 0;
			try
			{
				if (killerUuid > 0)
				{
					state = await DeathScreenStore.LoadAsync(killerUuid).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg)
			{
				Log.Write($"Killer card uuid={killerUuid}: {arg}");
			}
			try
			{
				if (killerUuid > 0)
				{
					weaponKills = await DeathWeaponStore.RecordAsync(weaponSqlId, uuid, generation, epoch).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (Exception arg2)
			{
				Log.Write($"Weapon counter item={weaponSqlId}: {arg2}");
			}
			await Trigger.RunOnMainThreadAsync(() =>
			{
				if (Trigger.TryResolvePlayer(handle, generation, requireGeneration: true, out ExtPlayer player) && player.GetUUID() == uuid && player.GetSessionData() == session && session.DeathData.DeathEpoch == epoch && session.DeathData.InDeath)
				{
					session.DeathData.KillerCard = BuildCard(state, weaponKills);
					ClientEvents.client_deathScreen_state(player, session.DeathData.KillerCard);
				}
			}, "Capture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 150).ConfigureAwait(continueOnCapturedContext: false);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Capture", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\DeathScreens\\DeathScreenService.cs", 142);
		string BuildCard(DeathSkinState state, int weaponKills)
		{
			return JsonConvert.SerializeObject(new
			{
				mode = "card",
				epoch = epoch,
				killerName = killerName,
				killerStatic = killerUuid,
				killerNone = killerNone,
				distance = distance,
				deathTime = deathTime,
				customSkin = state.Card(),
				avatar = avatar,
				weaponId = weaponId,
				weaponImage = weaponImage,
				weaponName = weaponName,
				weaponColor = weaponColor,
				weaponKills = weaponKills,
				lastDamage = damage
			});
		}
	}
}
