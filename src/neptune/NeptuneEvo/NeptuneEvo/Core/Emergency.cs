using System;
using System.Collections.Concurrent;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Emergency : Script
{
	private sealed class CodeMark
	{
		public Blip? Blip;

		public string? TimerId;
	}

	private static readonly nLog Log = new nLog("Emergency");

	private static readonly ConcurrentDictionary<int, CodeMark> MarkCodes = new ConcurrentDictionary<int, CodeMark>();

	private const int MarkCodeTtlMs = 240000;

	private static readonly byte[] Colors = new byte[4] { 1, 40, 38, 25 };

	public static DateTime NextCode = DateTime.MinValue;

	private static string MarkCodeTimerId(int uuid)
	{
		return $"markcode:{uuid}";
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Emergency.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		try
		{
			Log.Write("Система кодов загружена ");
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	public static void ClearMarkCodes(ExtPlayer player)
	{
		if (!(player == null))
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				ClearMarkForUuid(characterData.UUID);
			}
		}
	}

	public static void ClearMarkForUuid(int uuid)
	{
		if (!MarkCodes.TryRemove(uuid, out CodeMark value))
		{
			return;
		}
		if (value.TimerId != null)
		{
			Timers.Stop(value.TimerId);
		}
		try
		{
			if (value.Blip != null && value.Blip.Exists)
			{
				value.Blip.Delete();
			}
		}
		catch
		{
		}
	}

	private static void ExpireMark(int uuid)
	{
		ClearMarkForUuid(uuid);
	}

	private static byte GetRandomColor()
	{
		return Colors[ThreadSafeRandom.Next(Colors.Length)];
	}

	public static bool IsGoska(int fracid)
	{
		if ((uint)(fracid - 6) <= 3u || fracid == 14 || fracid == 18)
		{
			return true;
		}
		return false;
	}

	private static bool IsMarkOnCooldown(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return true;
		}
		if (DateTime.Now >= sessionData.TimingsData.NextCode)
		{
			return false;
		}
		if (sessionData.TimingsData.NextCode.Ticks - DateTime.Now.Ticks < 1)
		{
			return false;
		}
		Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Вы уже недавно отправляли код, подождите некоторое время.", 3000);
		return true;
	}

	public static void MarkCode(ExtPlayer player, string text)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData == null)
			{
				return;
			}
			FractionData fractionData = Manager.GetFractionData(fractionMemberData.Id);
			if (fractionData == null || !IsGoska(fractionMemberData.Id))
			{
				return;
			}
			if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (text.Length > 30)
				{
					return;
				}
				int uuid = characterData.UUID;
				byte rank = fractionMemberData.Rank;
				string name = fractionData.Ranks[rank].Name;
				string firstName = characterData.FirstName;
				string lastName = characterData.LastName;
				Manager.sendFractionMessage(7, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				Manager.sendFractionMessage(18, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				Manager.sendFractionMessage(14, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				Manager.sendFractionMessage(9, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				Manager.sendFractionMessage(8, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				Manager.sendFractionMessage(6, "!{#286187}[F] [" + name + "] " + firstName + " " + lastName + " сообщил о происшествии: " + text, inChat: true);
				ClearMarkForUuid(uuid);
				byte randomColor = GetRandomColor();
				Blip blip = NAPI.Blip.CreateBlip(229, player.Position, 0.84f, randomColor, "Подкрепление - " + text, byte.MaxValue, 0f, shortRange: true, 0, 0u);
				string text2 = MarkCodeTimerId(uuid);
				CodeMark value = new CodeMark
				{
					Blip = blip,
					TimerId = text2
				};
				MarkCodes[uuid] = value;
				sessionData.TimingsData.NextCode = DateTime.Now.AddMinutes(4.0);
				foreach (ExtPlayer player2 in NeptuneEvo.Character.Repository.GetPlayers())
				{
					if (player2.GetFractionMemberData() != null)
					{
						Sounds.Play2d(player2, "https://cdn.trace-rp.com/sounds/alert3.ogg", 0.7f);
					}
				}
				Timers.StartOnce(text2, 240000, () =>
				{
					ExpireMark(uuid);
				}, isnapitask: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("MarkCode Exception: " + ex.ToString());
		}
	}

	[Command("mark", GreedyArg = true)]
	public static void CMD_mark(ExtPlayer player, string text)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null && player.GetCharacterData() != null)
			{
				if (sessionData.CuffedData.Cuffed)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
				}
				else if (sessionData.DeathData.InDeath)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
				}
				else if (text.Length <= 30 && !IsMarkOnCooldown(player))
				{
					MarkCode(player, text);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_mark Exception: " + ex.ToString());
		}
	}

	[CustomEvent("MarkAdded")]
	public static void Server_MarkAdded(ExtPlayer player, string text)
	{
		if (!InboundArgs.MarkAddedArgs.TryParse(new object[1] { text }, out var dto, out var _))
		{
			return;
		}
		text = dto.A0;
		try
		{
			if (!IsMarkOnCooldown(player))
			{
				MarkCode(player, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Server_MarkAdded Exception: " + ex.ToString());
		}
	}
}
