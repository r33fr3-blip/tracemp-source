using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem.Models;

namespace NeptuneEvo.PedSystem;

internal class Repository : Script
{
	public static Dictionary<ExtPed, PedData> PedsData = new Dictionary<ExtPed, PedData>();

	public static ExtPed CreateQuest(string model, Vector3 pos, float heading, uint dimension = 0u, string? questName = null, ColShapeEnums colShapeEnums = ColShapeEnums.None, string? title = null, bool isBlipVisible = true, PedBlipData? pedBlipData = null)
	{
		ExtPed extPed = (ExtPed)NAPI.Ped.CreatePed(NAPI.Util.GetHashKey(model), pos, heading, dynamic: false, invincible: false, frozen: true, controlLocked: false, dimension);
		PedData pedData = new PedData();
		pedData.Ped = extPed;
		if (questName != null)
		{
			extPed.SetSharedData("questName", questName);
		}
		else if (colShapeEnums != ColShapeEnums.None)
		{
			extPed.SetSharedData("questName", string.Empty);
		}
		if (colShapeEnums != ColShapeEnums.None)
		{
			pedData.ColShape = CustomColShape.CreateCylinderColShape(pos, 2f, 2f, dimension, colShapeEnums, extPed.Value);
		}
		if (title != null)
		{
			pedData.TextLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(title, pos, 7f, 0.3f, 4, new Color(255, 255, 255, 155), entitySeethrough: false, dimension);
			if ((questName != null) & isBlipVisible)
			{
				if (pedBlipData != null)
				{
					Main.CreateBlip(new Main.BlipData(pedBlipData.BlipId, pedBlipData.BlipName ?? string.Empty, pos, pedBlipData.BlipColor, shortRange1: true));
				}
				else
				{
					string text = ((title.Split("\n").Length > 1) ? title.Split("\n")[0] : title);
					Main.CreateBlip(new Main.BlipData(456, (text.Split("~w~").Length > 1) ? text.Split("~w~")[1] : text, pos, 68, shortRange1: true));
				}
			}
		}
		PedsData.Add(extPed, pedData);
		FractionNavigation.Invalidate();
		return extPed;
	}

	public static void DestroyQuest(ExtPed ped)
	{
		if (ped != null && PedsData.ContainsKey(ped))
		{
			PedData pedData = PedsData[ped];
			if (pedData.TextLabel != null && pedData.TextLabel.Exists)
			{
				pedData.TextLabel.Delete();
			}
			CustomColShape.DeleteColShape(pedData.ColShape);
			if (pedData.Ped != null && pedData.Ped.Exists)
			{
				pedData.Ped.Delete();
			}
			PedsData.Remove(ped);
			FractionNavigation.Invalidate();
		}
	}

	[Command("tv")]
	public void testPeds1(ExtPlayer player, int value)
	{
		if (Main.ServerNumber == 0)
		{
			if (value == 0)
			{
				player.ResetSharedData("VoiceDist");
			}
			else
			{
				player.SetSharedData("VoiceDist", value);
			}
		}
	}

	[Command("se")]
	public void se(ExtPlayer player, string propName, string saveName, int isDell)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.client_editor_start(player, propName, saveName, isDell);
		}
	}

	[CustomEvent("server.editor.save")]
	public void sesave(ExtPlayer player, string propName, string saveName, float xPos, float yPos, float zPos, float rPos)
	{
		if (!InboundArgs.server_editor_saveArgs.TryParse(new object[6] { propName, saveName, xPos, yPos, zPos, rPos }, out var dto, out var _))
		{
			return;
		}
		propName = dto.A0;
		saveName = dto.A1;
		xPos = dto.A2;
		yPos = dto.A3;
		zPos = dto.A4;
		rPos = dto.A5;
		if (Main.ServerNumber != 0 || string.IsNullOrEmpty(saveName) || !Regex.IsMatch(saveName, "^[a-zA-Z0-9_-]{1,64}$"))
		{
			return;
		}
		string text = Path.Combine("coords");
		Directory.CreateDirectory(text);
		using StreamWriter streamWriter = new StreamWriter(Path.Combine(text, saveName + ".txt"), append: true, Encoding.UTF8);
		streamWriter.Write($"{propName}: new Vector3({xPos}, {yPos}, {zPos}), new Vector3(0.00000000, 0.00000000, {rPos}),\r\n");
	}

	[Command("es")]
	public void es(ExtPlayer player)
	{
		if (Main.ServerNumber == 0)
		{
			ClientEvents.client_editor_sit(player);
		}
	}
}
