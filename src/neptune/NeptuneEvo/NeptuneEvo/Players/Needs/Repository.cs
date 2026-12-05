using System;
using System.Collections.Generic;
using System.Threading;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Players.Needs;

public static class Repository
{
	private static readonly nLog Log = new nLog("Players.Needs");

	public const int MaxValue = 100;

	public const int HungerDecaySec = 72;

	public const int ThirstDecaySec = 54;

	public const int HudThreshold = 25;

	public const int StarveDamage = 10;

	public const int StarveIntervalMinutes = 5;

	public const int FoodRestore = 35;

	public const int DrinkRestore = 35;

	private const int TickBudgetMs = 20;

	private static int _tickBusy;

	private static int _tickPending;

	private static List<ExtPlayer>? _tickPlayers;

	private static int _tickCursor;

	public static int Clamp(int value)
	{
		return Math.Clamp(value, 0, 100);
	}

	public static void OnCharacterSpawn(ExtPlayer player)
	{
		try
		{
			FoodItemService.RestoreEffects(player);
			Sync(player);
			RefreshHudEffects(player);
		}
		catch (Exception arg)
		{
			Log.Write($"OnCharacterSpawn Exception: {arg}");
		}
	}

	public static void Sync(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ClientEvents.client_needs_update(player, characterData.Hunger, characterData.Thirst, player.Health);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Sync Exception: {arg}");
		}
	}

	public static void Add(ExtPlayer player, int hungerDelta, int thirstDelta)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				Set(player, characterData.Hunger + hungerDelta, characterData.Thirst + thirstDelta);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Add Exception: {arg}");
		}
	}

	public static void Set(ExtPlayer player, int hunger, int thirst)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				int num = Clamp(hunger);
				int num2 = Clamp(thirst);
				if (characterData.Hunger != num || characterData.Thirst != num2)
				{
					characterData.Hunger = num;
					characterData.Thirst = num2;
					Sync(player);
					RefreshHudEffects(player);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Set Exception: {arg}");
		}
	}

	public static void OnTick()
	{
		if (Interlocked.CompareExchange(ref _tickBusy, 1, 0) != 0)
		{
			Interlocked.Exchange(ref _tickPending, 1);
		}
		else
		{
			DrainTick();
		}
	}

	private static void DrainTick()
	{
		bool flag = false;
		try
		{
			if (_tickPlayers == null)
			{
				_tickPlayers = Main.CapturePeriodicCharacters().Players;
				_tickCursor = 0;
			}
			List<ExtPlayer> tickPlayers = _tickPlayers;
			long num = Environment.TickCount64 + 20;
			while (_tickCursor < tickPlayers.Count)
			{
				TickPlayer(tickPlayers[_tickCursor++]);
				if (Environment.TickCount64 >= num && _tickCursor < tickPlayers.Count)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				_tickPlayers = null;
				_tickCursor = 0;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnTick Exception: {arg}");
			_tickPlayers = null;
			_tickCursor = 0;
			flag = false;
		}
		finally
		{
			if (flag)
			{
				MainThreadDispatcher.EnqueueBackground("needs.drain", DrainTick, "needs.drain");
			}
			else
			{
				Interlocked.Exchange(ref _tickBusy, 0);
				if (Interlocked.Exchange(ref _tickPending, 0) == 1)
				{
					OnTick();
				}
			}
		}
	}

	private static void TickPlayer(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!characterData.IsAlive)
		{
			RefreshHudEffects(player);
			return;
		}
		if (characterData.AdminLVL >= 1)
		{
			RefreshHudEffects(player);
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.SignoraPicUntilUtc > DateTime.UtcNow)
		{
			sessionData.TimingsData.NeedsHungerAcc = 0;
			sessionData.TimingsData.NeedsThirstAcc = 0;
			RefreshHudEffects(player);
			return;
		}
		bool flag = false;
		sessionData.TimingsData.NeedsHungerAcc++;
		if (sessionData.TimingsData.NeedsHungerAcc >= 72)
		{
			sessionData.TimingsData.NeedsHungerAcc = 0;
			if (characterData.Hunger > 0)
			{
				characterData.Hunger = Clamp(characterData.Hunger - 1);
				flag = true;
			}
		}
		sessionData.TimingsData.NeedsThirstAcc++;
		if (sessionData.TimingsData.NeedsThirstAcc >= 54)
		{
			sessionData.TimingsData.NeedsThirstAcc = 0;
			if (characterData.Thirst > 0)
			{
				characterData.Thirst = Clamp(characterData.Thirst - 1);
				flag = true;
			}
		}
		if (flag)
		{
			Sync(player);
			RefreshHudEffects(player);
		}
		else
		{
			RefreshHudEffects(player);
		}
		TryStarveDamage(player, characterData, sessionData);
	}

	public static void TryStarveDamage(ExtPlayer player, CharacterData? characterData = null, SessionData? sessionData = null)
	{
		try
		{
			if (characterData == null)
			{
				characterData = player.GetCharacterData();
			}
			if (characterData != null && characterData.IsAlive && characterData.AdminLVL < 1 && (characterData.Hunger <= 0 || characterData.Thirst <= 0))
			{
				if (sessionData == null)
				{
					sessionData = player.GetSessionData();
				}
				if (sessionData != null && !(sessionData.SignoraPicUntilUtc > DateTime.UtcNow) && !(DateTime.Now < sessionData.TimingsData.LastNeedsDamage.AddMinutes(5.0)))
				{
					sessionData.TimingsData.LastNeedsDamage = DateTime.Now;
					AnticheatTac.AddPlayerHealth(player, -10);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryStarveDamage Exception: {arg}");
		}
	}

	public static void RefreshHudEffects(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			bool flag = characterData.IsAlive && characterData.Hunger <= 25;
			bool flag2 = characterData.IsAlive && characterData.Thirst <= 25;
			if (flag != sessionData.TimingsData.NeedsHungerHud)
			{
				sessionData.TimingsData.NeedsHungerHud = flag;
				if (flag)
				{
					ClientEvents.client_addEffect_hud(player, "hunger", 0);
				}
				else
				{
					ClientEvents.client_removeEffect_Hud(player, "hunger");
				}
			}
			if (flag2 != sessionData.TimingsData.NeedsThirstHud)
			{
				sessionData.TimingsData.NeedsThirstHud = flag2;
				if (flag2)
				{
					ClientEvents.client_addEffect_hud(player, "thirst", 0);
				}
				else
				{
					ClientEvents.client_removeEffect_Hud(player, "thirst");
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RefreshHudEffects Exception: {arg}");
		}
	}
}
