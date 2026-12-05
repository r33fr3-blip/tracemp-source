using System;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class GangCraft : Script
{
	private static readonly nLog Log = new nLog("GangCraft");

	public static void InitializeQuickSetNpcs()
	{
		try
		{
			Log.Write("Craft Loaded");
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_stevehains", Fbi.fbiCheckpoints[10], 45.180084f, 0u, null, ColShapeEnums.FracFIB, "Агент Стив\nБыстрые наборы");
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_y_mexgoon_01", new Vector3(962.1418, -1834.0879, 31.302422), -90.48681f, 0u, null, ColShapeEnums.FracVagos, "Джейк\nБыстрые наборы");
			NeptuneEvo.PedSystem.Repository.CreateQuest("ig_claypain", new Vector3(505.49078, -1353.7, 29.48957), -91.30041f, 0u, null, ColShapeEnums.FracBloods, "Адам\nБыстрые наборы");
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_y_salvagoon_01", new Vector3(1036.9613, -2540.4788, 31.993164), -133.65344f, 0u, null, ColShapeEnums.FracMarabunta, "Сальво\nБыстрые наборы");
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_y_ballaeast_01", new Vector3(-95.1885, -1801.0774, 28.994259), -37.73458f, 0u, null, ColShapeEnums.FracBallas, "Джифер\nБыстрые наборы");
			NeptuneEvo.PedSystem.Repository.CreateQuest("g_m_y_famdnf_01", new Vector3(-260.27975, -1520.428, 31.560513), -130.36467f, 0u, null, ColShapeEnums.FracFamilies, "Пауло\nБыстрые наборы");
			foreach (PedData value in NeptuneEvo.PedSystem.Repository.PedsData.Values)
			{
				ExtPed ped = value.Ped;
				if ((object)ped != null && ped.Exists)
				{
					ExtTextLabel textLabel = value.TextLabel;
					if ((object)textLabel != null && textLabel.Exists && textLabel.Text.EndsWith("\nБыстрые наборы", StringComparison.Ordinal))
					{
						textLabel.Position = ped.Position + new Vector3(0f, 0f, 1.1f);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("InitializeQuickSetNpcs Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.FracFIB, false, false)]
	public static void OpenFIB(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 9)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangsGos), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenFIBGunMenu(player);
		}
	}

	[Interaction(ColShapeEnums.FracVagos, false, false)]
	public static void OpenVagos(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 3)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangs), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenVagosGunMenu(player);
		}
	}

	[Interaction(ColShapeEnums.FracBallas, false, false)]
	public static void OpenBallas(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangs), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenBallasGunMenu(player);
		}
	}

	[Interaction(ColShapeEnums.FracMarabunta, false, false)]
	public static void OpenMarabunta(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 4)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangs), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenMarabuntaGunMenu(player);
		}
	}

	[Interaction(ColShapeEnums.FracBloods, false, false)]
	public static void OpenBloods(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 5)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangs), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenBloodsGunMenu(player);
		}
	}

	[Interaction(ColShapeEnums.FracFamilies, false, false)]
	public static void OpenFamilies(ExtPlayer player, int index)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			return;
		}
		if (sessionData.DeathData.InDeath)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			return;
		}
		FractionData fractionData = player.GetFractionData();
		if (fractionData == null || fractionData.Id != 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoGangs), 3000);
		}
		else if (!fractionData.IsOpenStock)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarehouseClosed), 3000);
		}
		else
		{
			OpenFamiliesGunMenu(player);
		}
	}

	public static void OpenFIBGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				Manager.OpenFractionSM(player, "fbi");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenFIBGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenFamiliesGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gangs)
			{
				Manager.OpenFractionSM(player, "families");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenFamiliesGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenBallasGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gangs)
			{
				Manager.OpenFractionSM(player, "ballas");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenBallasGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenVagosGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gangs)
			{
				Manager.OpenFractionSM(player, "vagos");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenVagosGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenMarabuntaGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gangs)
			{
				Manager.OpenFractionSM(player, "marabunta");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenMarabuntaGunMenu Exception: " + ex.ToString());
		}
	}

	public static void OpenBloodsGunMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData() && Manager.FractionTypes[player.GetFractionId()] == FractionsType.Gangs)
			{
				Manager.OpenFractionSM(player, "bloods");
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenBloodsGunMenu Exception: " + ex.ToString());
		}
	}
}
