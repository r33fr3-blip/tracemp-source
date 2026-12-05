using System;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Functions;

public class KeyClamp : Script
{
	public static void SetKeyClamp(ExtPlayer player, KeyClampData keyClampData)
	{
		try
		{
			ClearKeyClamp(player);
			ClientEvents.keyClamp_bind(player, keyClampData.Name);
			player.SetKeyClampData(keyClampData);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static void ClearKeyClamp(ExtPlayer player)
	{
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData != null)
			{
				try
				{
					keyClampData.EndCB?.Invoke(player, -1);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				ClientEvents.keyClamp_unbind(player, keyClampData.Name);
				player.SetKeyClampData();
			}
		}
		catch (Exception e2)
		{
			NeptuneEvo.Debugs.Repository.Exception(e2);
		}
	}

	public static void ClearKeyClamp(ExtPlayer player, ColShapeEnums colShapeId)
	{
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData != null && keyClampData.ColShapesData != null && keyClampData.ColShapesData.ColShapeId == colShapeId)
			{
				try
				{
					keyClampData.EndCB?.Invoke(player, -1);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				ClientEvents.keyClamp_unbind(player, keyClampData.Name);
				player.SetKeyClampData();
			}
		}
		catch (Exception e2)
		{
			NeptuneEvo.Debugs.Repository.Exception(e2);
		}
	}

	public static void ClearKeyClamp(ExtPlayer player, ColShapeEnums colShapeId, int index)
	{
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData != null && keyClampData.ColShapesData != null && keyClampData.ColShapesData.ColShapeId == colShapeId && keyClampData.ColShapesData.Index == index)
			{
				try
				{
					keyClampData.EndCB?.Invoke(player, -1);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
				ClientEvents.keyClamp_unbind(player, keyClampData.Name);
				player.SetKeyClampData();
			}
		}
		catch (Exception e2)
		{
			NeptuneEvo.Debugs.Repository.Exception(e2);
		}
	}

	public static void ClearKeyClamp(ColShapeEnums colShapeId, int index = -99, int listId = -99)
	{
		try
		{
			foreach (ExtPlayer item in Entities.Players.All.Cast<ExtPlayer>())
			{
				if (item.IsCharacterData())
				{
					KeyClampData keyClampData = item.GetKeyClampData();
					if (keyClampData != null && keyClampData.ColShapesData != null && keyClampData.ColShapesData.ColShapeId == colShapeId && keyClampData.ColShapesData.Index == index && keyClampData.ColShapesData.ListId == listId)
					{
						ClearKeyClamp(item);
						CustomColShape.SetColShapesData(item, keyClampData.ColShapesData.ColShapeId, keyClampData.ColShapesData.Index, keyClampData.ColShapesData.ListId, isAddColShapeData: true);
					}
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("keyClamp.keyDown")]
	public void OnKeyDown(ExtPlayer player)
	{
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData == null)
			{
				return;
			}
			KeyClampData.GetHealthCallBack getHealthCB = keyClampData.GetHealthCB;
			if (getHealthCB != null)
			{
				(int, int) tuple = getHealthCB(player);
				if (tuple.Item1 == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "\u0098\u0098\u0098 \u0098\u0098 \u0098\u0098\u0098\u0098\u0098 \u0098\u0098 \u0098\u0098\u0098", 3000);
				}
				else if (tuple.Item1 != 0)
				{
					ClientEvents.keyClamp_value(player, keyClampData.Name, tuple.Item1, tuple.Item2);
				}
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("keyClamp.end")]
	public void OnEnd(ExtPlayer player, int value)
	{
		if (!InboundArgs.keyClamp_endArgs.TryParse(new object[1] { value }, out var dto, out var _))
		{
			return;
		}
		value = dto.A0;
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData != null)
			{
				if (0 > value)
				{
					value = 0;
				}
				keyClampData.EndCB?.Invoke(player, value);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[CustomEvent("keyClamp.cancel")]
	public void OnCancel(ExtPlayer player)
	{
		try
		{
			KeyClampData keyClampData = player.GetKeyClampData();
			if (keyClampData != null)
			{
				Trigger.StopAnimation(player);
				keyClampData.EndCB?.Invoke(player, -1);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
