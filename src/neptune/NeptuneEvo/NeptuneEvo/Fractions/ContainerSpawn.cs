using System;
using System.Collections.Generic;
using System.Globalization;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public class ContainerSpawn : Script
{
	public static class GlobalVariables
	{
		public static List<CustomLabel> customLabels = new List<CustomLabel>();

		public static List<GTANetworkAPI.Object> singleBoxes = new List<GTANetworkAPI.Object>();

		public static bool isPostavkaStarted;

		public static List<ContainerBoxesSpawner> containers = new List<ContainerBoxesSpawner>();

		public static GTANetworkAPI.Object? xm_prop_x17_sub;

		public static ExtColShape? postavkaColShape;

		public const float PostavkaInteractRadius = 3.5f;

		public const float PostavkaInteractHeight = 5f;

		public static int totalBoxCount;

		public static string MaterialType = "weapon";

		public static int maxTotalBoxCount = 30;

		public static Vector3 Postavka => MaterialSupplyRules.LoadingPoint(MaterialType);

		public static void ResetPostavkaVisuals()
		{
			FractionNavigation.Invalidate();
			foreach (ContainerBoxesSpawner container in containers)
			{
				container?.RemoveAllBoxes();
			}
			containers.Clear();
			foreach (CustomLabel customLabel in customLabels)
			{
				if (customLabel.Label.Exists)
				{
					customLabel.Delete();
				}
			}
			customLabels.Clear();
			if (xm_prop_x17_sub != null)
			{
				try
				{
					if (xm_prop_x17_sub.Exists)
					{
						xm_prop_x17_sub.Delete();
					}
				}
				catch
				{
				}
				xm_prop_x17_sub = null;
			}
			if (postavkaColShape != null)
			{
				try
				{
					CustomColShape.DeleteColShape(postavkaColShape);
				}
				catch
				{
				}
				postavkaColShape = null;
			}
		}

		public static void UpdatePostavkaCounter()
		{
			if (!isPostavkaStarted)
			{
				return;
			}
			int num = Math.Max(0, maxTotalBoxCount - totalBoxCount);
			CultureInfo cultureInfo = CultureInfo.GetCultureInfo("ru-RU");
			string text = ((long)num * 500L).ToString("N0", cultureInfo);
			string text2 = ((long)maxTotalBoxCount * 500L).ToString("N0", cultureInfo);
			string text3 = $"~w~{MaterialSupplyRules.Label(MaterialType)}\nОсталось: ~b~{text}~w~ / {text2}\nЯщиков: {num}";
			foreach (CustomLabel customLabel in customLabels)
			{
				if (customLabel.Label.Exists)
				{
					customLabel.Label.Text = text3;
				}
			}
		}

		public static void ForceStopPostavka()
		{
			isPostavkaStarted = false;
			totalBoxCount = 0;
			ResetPostavkaVisuals();
		}

		public static void NotifyPlayersInsidePostavkaColshape()
		{
			if (!isPostavkaStarted || postavkaColShape == null || !postavkaColShape.Exists)
			{
				return;
			}
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				if (!(player == null) && player.Exists && player.IsCharacterData() && CustomColShape.IsPointWithinColshape(postavkaColShape, player.Position))
				{
					CustomColShape.ProcessPlayerEnterColShape(player, postavkaColShape);
				}
			}
		}

		public static void TryEnterPostavkaColshapeForPlayer(ExtPlayer player)
		{
			if (isPostavkaStarted && !(postavkaColShape == null) && postavkaColShape.Exists && !(player == null) && player.Exists && player.IsCharacterData() && CustomColShape.IsPointWithinColshape(postavkaColShape, player.Position))
			{
				CustomColShape.ProcessPlayerEnterColShape(player, postavkaColShape);
			}
		}

		public static void StartPostavkaCommand(ExtPlayer player, int materialAmount = 50000)
		{
			FractionData fractionData = player.GetFractionData();
			if (fractionData != null)
			{
				NeptuneEvo.Fractions.SupplyRequests.Repository.HandleCall(player, fractionData, JsonConvert.SerializeObject(new
				{
					materialAmount = materialAmount,
					materialType = "weapon"
				}));
			}
		}

		public static void StartPostavkaScheduled(int materialAmount, int requestingFractionId, string materialType = "weapon", int issuedBoxes = 0)
		{
			ResetPostavkaVisuals();
			MaterialType = MaterialSupplyRules.NormalizeType(materialType);
			maxTotalBoxCount = materialAmount / 500;
			if (maxTotalBoxCount < 1)
			{
				maxTotalBoxCount = 1;
			}
			totalBoxCount = Math.Min(maxTotalBoxCount, Math.Max(0, issuedBoxes));
			if (totalBoxCount >= maxTotalBoxCount)
			{
				isPostavkaStarted = false;
				NeptuneEvo.Fractions.SupplyRequests.Repository.OnPierPhaseComplete();
				return;
			}
			isPostavkaStarted = true;
			FractionNavigation.Invalidate();
			new ContainerSpawn();
			containers.Add(new ContainerBoxesSpawner(Postavka, new Vector3(0f, 0f, 180f), maxTotalBoxCount - totalBoxCount));
			customLabels.Add(new CustomLabel(NAPI.TextLabel.CreateTextLabel(MaterialSupplyRules.Label(MaterialType), Postavka + new Vector3(0.0, 0.0, 1.5), 15f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u)));
			UpdatePostavkaCounter();
			postavkaColShape = CustomColShape.CreateCylinderColShape(Postavka, 3.5f, 5f, 0u, ColShapeEnums.Postavka);
			Timers.StartOnce(150, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						NotifyPlayersInsidePostavkaColshape();
					}
					catch (Exception arg)
					{
						Console.WriteLine($"NotifyPlayersInsidePostavkaColshape: {arg}");
					}
				}, "StartPostavkaScheduled", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Postavo4ka.cs", 139);
			}, isnapitask: true, "StartPostavkaScheduled", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Postavo4ka.cs", 139);
			string fractionDisplayNameForNotify = NeptuneEvo.Fractions.SupplyRequests.Repository.GetFractionDisplayNameForNotify(requestingFractionId);
			string text = "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaGOS);
			if (!string.IsNullOrWhiteSpace(fractionDisplayNameForNotify))
			{
				text = text + " (" + fractionDisplayNameForNotify + ")";
			}
			Manager.sendFractionMessage(14, text, inChat: true);
			Manager.sendFractionMessage(6, text, inChat: true);
			Manager.sendFractionMessage(18, text, inChat: true);
			Manager.sendFractionMessage(7, text, inChat: true);
			Manager.sendFractionMessage(9, text, inChat: true);
			Manager.sendFractionMessage(8, text, inChat: true);
			Manager.sendFractionMessage(17, text, inChat: true);
			Manager.sendFractionMessage(1, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(3, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(4, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(2, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(5, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(12, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(11, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(13, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
			Manager.sendFractionMessage(10, "!{#F08080}[F] " + LangFunc.GetText(LangType.Ru, DataName.SendInfoStartPostavkaCrime), inChat: true);
		}
	}
}
