using System;
using System.Collections.Generic;
using System.Text;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class TraceTclNpc : Script
{
	private class NpcEntry
	{
		public int Id;

		public ExtPed? Ped;

		public ExtColShape? Col;

		public ExtTextLabel? Label;

		public ItemId ItemId;

		public int Count;

		public int State;
	}

	private static readonly nLog Log = new nLog("Core.TraceTclNpc");

	private const int CooldownSec = 10;

	private const string PlayerDataKey = "TCL_NPC_ID";

	private static int _nextId = 1;

	private static readonly Dictionary<int, NpcEntry> _npcs = new Dictionary<int, NpcEntry>();

	private static readonly Dictionary<int, DateTime> _cd = new Dictionary<int, DateTime>();

	[Command("tcl_npc_create", GreedyArg = true)]
	public void Cmd_Spawn(ExtPlayer player, string args = "")
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tcl_npc_create") && !TclFamilyAccess.NotifyTclModeRequired(player))
			{
				ParseArgs(args.Trim(), out var itemId, out var count, out var state, out var valid);
				if (!valid)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /tcl_npc_create <itemId> <count> [state]. state используется только для BodyArmor (1-100).", 6000);
					return;
				}
				int num = _nextId++;
				Vector3 position = player.Position;
				string text = $"~b~TCL NPC #{num}";
				int maxArmor = BodyArmorCatalog.GetMaxArmor(itemId);
				string text2 = (BodyArmorCatalog.IsBodyArmor(itemId) ? $"~w~{FormatName(itemId)} x{count}, состояние {Math.Max(1, Math.Min(state, maxArmor))}%" : $"~w~{FormatName(itemId)} x{count}");
				NpcEntry npcEntry = new NpcEntry
				{
					Id = num,
					ItemId = itemId,
					Count = count,
					State = state,
					Ped = (ExtPed)NAPI.Ped.CreatePed(NAPI.Util.GetHashKey("s_m_y_armymech_01"), position, player.Rotation.Z, dynamic: false, invincible: true, frozen: true, controlLocked: true, 0u),
					Label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(text + "~n~" + text2, new Vector3(position.X, position.Y, position.Z + 0.4f), 10f, 0.35f, 4, new Color(0, 120, 255, 255), entitySeethrough: false, 0u),
					Col = (ExtColShape)NAPI.ColShape.CreateCylinderColShape(position, 2f, 2f, 0u)
				};
				_npcs[num] = npcEntry;
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"NPC #{num} — {LabelShort(npcEntry)}", 4000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Cmd_Spawn: {arg}");
		}
	}

	[Command("tcl_npc_del")]
	public void Cmd_Delete(ExtPlayer player, int id)
	{
		try
		{
			if (player.IsCharacterData() && CommandsAccess.CanUseCmd(player, "tcl_npc_del") && !TclFamilyAccess.NotifyTclModeRequired(player))
			{
				if (!_npcs.ContainsKey(id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"NPC #{id} не найден.", 3000);
					return;
				}
				DestroyEntry(_npcs[id]);
				_npcs.Remove(id);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"NPC #{id} удалён.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Cmd_Delete: {arg}");
		}
	}

	[Command("tcl_npc_list")]
	public void Cmd_List(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "tcl_npc_list") || TclFamilyAccess.NotifyTclModeRequired(player))
			{
				return;
			}
			if (_npcs.Count == 0)
			{
				player.SendChatMessage("!{#00AAFF}[TCL] Нет активных NPC.");
				return;
			}
			StringBuilder stringBuilder = new StringBuilder("!{#00AAFF}[TCL] Список NPC:");
			foreach (KeyValuePair<int, NpcEntry> npc in _npcs)
			{
				stringBuilder.Append($"\n!{{#FFFFFF}}  #{npc.Key} — {LabelShort(npc.Value)}");
			}
			player.SendChatMessage(stringBuilder.ToString());
		}
		catch (Exception arg)
		{
			Log.Write($"Cmd_List: {arg}");
		}
	}

	[ServerEvent(Event.PlayerEnterColshape)]
	public void OnEnterCol(ColShape shape, ExtPlayer player)
	{
		try
		{
			if (!TclFamilyAccess.IsTclModeEnabled())
			{
				return;
			}
			foreach (KeyValuePair<int, NpcEntry> npc in _npcs)
			{
				if (!(npc.Value.Col != shape))
				{
					if (player.IsCharacterData())
					{
						player.SetData("TCL_NPC_ID", npc.Key);
						ClientEvents.hud_oEnter(player, "TraceTCLNpc");
					}
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnEnterCol: {arg}");
		}
	}

	[ServerEvent(Event.PlayerExitColshape)]
	public void OnExitCol(ColShape shape, ExtPlayer player)
	{
		try
		{
			foreach (KeyValuePair<int, NpcEntry> npc in _npcs)
			{
				if (!(npc.Value.Col != shape))
				{
					if (player.IsCharacterData())
					{
						player.ResetData("TCL_NPC_ID");
						ClientEvents.hud_cEnter(player);
					}
					break;
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnExitCol: {arg}");
		}
	}

	[CustomEvent("server.tclNpcUse")]
	public void OnTclNpcUse(ExtPlayer player)
	{
		try
		{
			if (!TclFamilyAccess.IsTclModeEnabled() || !player.HasData("TCL_NPC_ID"))
			{
				return;
			}
			int data = player.GetData<int>("TCL_NPC_ID");
			if (!_npcs.ContainsKey(data))
			{
				return;
			}
			NpcEntry npcEntry = _npcs[data];
			if (!player.IsCharacterData())
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || player.GetSessionData() == null)
			{
				return;
			}
			int uUID = characterData.UUID;
			if (_cd.TryGetValue(uUID, out var value) && DateTime.Now < value)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Повторно через {(int)(value - DateTime.Now).TotalSeconds} сек.", 2500);
				return;
			}
			bool flag = false;
			int count = Math.Max(1, npcEntry.Count);
			if (NeptuneEvo.Chars.Repository.isFreeSlots(player, npcEntry.ItemId, count, send: false) == 0)
			{
				string text = null;
				if (BodyArmorCatalog.IsBodyArmor(npcEntry.ItemId))
				{
					int maxArmor = BodyArmorCatalog.GetMaxArmor(npcEntry.ItemId);
					text = BodyArmorSerial.Format("TCL", Math.Max(1, Math.Min(npcEntry.State, maxArmor)), maxArmor);
				}
				flag = NeptuneEvo.Chars.Repository.AddNewItem(player, $"char_{uUID}", "inventory", npcEntry.ItemId, count, text ?? "") != -1;
			}
			if (flag)
			{
				_cd[uUID] = DateTime.Now.AddSeconds(10.0);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Снаряжение получено!", 2500);
			}
			else
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Недостаточно места в инвентаре.", 3000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OnTclNpcUse: {arg}");
		}
	}

	private static void ParseArgs(string raw, out ItemId itemId, out int count, out int state, out bool valid)
	{
		itemId = ItemId.Debug;
		count = 0;
		state = 100;
		valid = false;
		if (string.IsNullOrEmpty(raw))
		{
			return;
		}
		string[] array = raw.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length >= 2 && int.TryParse(array[0], out var result) && Enum.IsDefined(typeof(ItemId), result) && int.TryParse(array[1], out var result2) && result2 > 0)
		{
			itemId = (ItemId)result;
			count = result2;
			if (BodyArmorCatalog.IsBodyArmor(itemId) && array.Length >= 3 && int.TryParse(array[2], out var result3))
			{
				state = Math.Max(1, Math.Min(result3, BodyArmorCatalog.GetMaxArmor(itemId)));
			}
			valid = true;
		}
	}

	private static string LabelShort(NpcEntry e)
	{
		if (BodyArmorCatalog.IsBodyArmor(e.ItemId))
		{
			return $"{FormatName(e.ItemId)} x{e.Count}, {Math.Max(1, Math.Min(e.State, BodyArmorCatalog.GetMaxArmor(e.ItemId)))}%";
		}
		return $"{FormatName(e.ItemId)} x{e.Count}";
	}

	private static string FormatName(ItemId id)
	{
		string text = id.ToString();
		StringBuilder stringBuilder = new StringBuilder();
		string text2 = text;
		foreach (char c in text2)
		{
			if (char.IsUpper(c) && stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(c);
		}
		return stringBuilder.ToString();
	}

	private static void DestroyEntry(NpcEntry e)
	{
		if (e.Col != null && e.Col.Exists)
		{
			e.Col.Delete();
		}
		if (e.Label != null && e.Label.Exists)
		{
			e.Label.Delete();
		}
		if (e.Ped != null && e.Ped.Exists)
		{
			e.Ped.Delete();
		}
	}
}
