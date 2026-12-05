using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.PedSystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

public class FractionNavigation : Script
{
	private sealed class Definition
	{
		public int Fraction;

		public string Label = "Служебная точка";

		public string Kind = "service";

		public uint Sprite = 1u;

		public Definition(int fraction, string label, string kind = "service", uint sprite = 1u)
		{
			Fraction = fraction;
			Label = label;
			Kind = kind;
			Sprite = sprite;
		}
	}

	private static readonly nLog Log = new nLog("FractionNavigation");

	private static int revision;

	private static int cachedRevision = -1;

	private static bool refreshing;

	private static IEnumerator<byte>? refresh;

	private static string cached = "";

	private static readonly Dictionary<ExtColShape, TextLabel> WorldCaptions = new Dictionary<ExtColShape, TextLabel>();

	public static void Invalidate()
	{
		Interlocked.Increment(ref revision);
	}

	public static void Invalidate(ColShapeEnums type)
	{
		if (IsRelevant(type))
		{
			Invalidate();
		}
	}

	private static bool IsRelevant(ColShapeEnums type)
	{
		if (type != ColShapeEnums.Atm && type != ColShapeEnums.ElectionPoint && type != ColShapeEnums.EmsDellTatto)
		{
			return Describe(type, 0, 0) != null;
		}
		return true;
	}

	[ServerEvent(Event.ResourceStart)]
	public void Start()
	{
		Timers.Start("fractionNavigationRefresh", 15000, RequestRefresh, isnapitask: true);
	}

	public static void Send(ExtPlayer player)
	{
		try
		{
			if (cached.Length != 0)
			{
				SendSnapshot(player);
			}
			RequestRefresh();
		}
		catch (Exception arg)
		{
			Log.Write($"Send: {arg}");
		}
	}

	private static void SendSnapshot(ExtPlayer player)
	{
		OrganizationData organizationData = player.GetOrganizationData();
		int num = ((organizationData != null && MaterialPerks.HasMansion(organizationData)) ? organizationData.Id : 0);
		Trigger.ClientEvent(player, "client.fractionNavigation", cached.Substring(0, cached.Length - 1) + ",\"mansionFamilyId\":" + num + "}");
	}

	private static void RequestRefresh()
	{
		if (!refreshing && cachedRevision != Volatile.Read(in revision))
		{
			refreshing = true;
			refresh = BuildSnapshot(Volatile.Read(in revision)).GetEnumerator();
			ScheduleRefreshStep();
		}
	}

	private static void ScheduleRefreshStep()
	{
		if (Timers.StartOnce(25, RefreshStep, isnapitask: true, "ScheduleRefreshStep", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionNavigation.cs", 72) == null)
		{
			FailRefresh(new InvalidOperationException("Navigation refresh timer admission failed"));
		}
	}

	private static void FailRefresh(Exception error)
	{
		refresh?.Dispose();
		refresh = null;
		refreshing = false;
		Log.Write($"Refresh: {error}");
	}

	private static void RefreshStep()
	{
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			for (int i = 0; i < 128; i++)
			{
				if (stopwatch.ElapsedMilliseconds >= 2)
				{
					break;
				}
				if (refresh == null || !refresh.MoveNext())
				{
					refresh?.Dispose();
					refresh = null;
					return;
				}
			}
			ScheduleRefreshStep();
		}
		catch (Exception error)
		{
			FailRefresh(error);
		}
	}

	private static void SerializeSnapshot(List<object> points, int version)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken _) =>
		{
			try
			{
				string updated = JsonConvert.SerializeObject(new
				{
					version = 1,
					points = points
				});
				await Trigger.RunOnMainThreadAsync(() =>
				{
					refreshing = false;
					if (version != Volatile.Read(in revision))
					{
						RequestRefresh();
					}
					else
					{
						bool flag = !string.Equals(cached, updated, StringComparison.Ordinal);
						cached = updated;
						cachedRevision = version;
						if (flag)
						{
							Log.Write($"Navigation catalogue: {points.Count} faction service points");
							foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
							{
								SendSnapshot(player);
							}
						}
					}
				}, "SerializeSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionNavigation.cs", 110).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				Exception e = ex;
				await Trigger.RunOnMainThreadAsync(() =>
				{
					FailRefresh(e);
				}, "SerializeSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionNavigation.cs", 128).ConfigureAwait(continueOnCapturedContext: false);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SerializeSnapshot", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\FractionNavigation.cs", 105) != TaskQueueAdmitResult.Accepted)
		{
			throw new InvalidOperationException("Navigation serialization admission failed");
		}
	}

	private static Definition? Describe(ColShapeEnums type, int index, int listId)
	{
		switch (type)
		{
		case ColShapeEnums.CrimeGang:
		{
			int[] array = new int[5] { 5, 3, 4, 2, 1 };
			if (index < 0 || index >= array.Length)
			{
				return null;
			}
			return new Definition(array[index], "Задания фракции", "service", 280u);
		}
		case ColShapeEnums.CrimeMafia:
		case ColShapeEnums.CrimeBiker:
			return new Definition(index, "Задания фракции", "service", 280u);
		case ColShapeEnums.FractionStock:
			return new Definition(index, (listId == 1) ? "Разгрузка / погрузка материалов" : "Фракционный склад", "stock", 478u);
		case ColShapeEnums.PoliceDropDelivery:
			return new Definition(7, "Разгрузка поставки LSPD", "unloading", 478u);
		case ColShapeEnums.GangEndDelivery:
		case ColShapeEnums.MafiaEndDelivery:
			return new Definition(0, "Разгрузка поставки", "unloading", 478u);
		case ColShapeEnums.FractionCrafting:
			return new Definition((index < 1000) ? index : 0, FractionCraftLogistics.GetPoint(index)?.Title ?? "Крафт предметов", "craft", 652u);
		case ColShapeEnums.FractionQuickSets:
			return new Definition(index, "Быстрые наборы", "sets", 478u);
		case ColShapeEnums.FamilyWarehouseStock:
			return new Definition(0, "Склад семьи", "stock", 50u);
		case ColShapeEnums.FamilyWarehouseExit:
			return new Definition(0, "Выход", "exit", 280u);
		case ColShapeEnums.FractionCityhallBeginWorkDay:
			return new Definition(6, "Гардероб / рабочая форма", "wardrobe", 73u);
		case ColShapeEnums.FractionCityhallGunMenu:
			return new Definition(6, "Оружейная", "weapons", 351u);
		case ColShapeEnums.FractionCityhall:
			if (index >= 10 && index <= 27)
			{
				string label = ((index >= 21) ? "Лифт мэрии №2" : ((index >= 14) ? "Лифт мэрии №1" : "Лифт мэрии"));
				return new Definition(0, label, "lift");
			}
			return new Definition(6, (index == 2) ? "Сейф" : "Склад мэрии", "stock", 478u);
		case ColShapeEnums.FractionPolic:
		{
			if (index >= 30 && index <= 34)
			{
				return new Definition(7, "Лифт LSPD №1", "lift");
			}
			if (index >= 40 && index <= 42)
			{
				return new Definition(7, "Лифт LSPD №2", "lift");
			}
			string label3 = index switch
			{
				9 => "Ремонт транспорта", 
				5 => "Склад LSPD", 
				3 => "Спецгардероб", 
				2 => "Гардероб / рабочая форма", 
				1 => "Оружейная", 
				_ => "Обслуживание транспорта", 
			};
			string kind2;
			switch (index)
			{
			default:
				kind2 = "repair";
				break;
			case 5:
				kind2 = "stock";
				break;
			case 2:
			case 3:
				kind2 = "wardrobe";
				break;
			case 1:
				kind2 = "weapons";
				break;
			}
			int sprite2;
			switch (index)
			{
			default:
				sprite2 = 72;
				break;
			case 5:
				sprite2 = 478;
				break;
			case 2:
			case 3:
				sprite2 = 73;
				break;
			case 1:
				sprite2 = 351;
				break;
			}
			return new Definition(7, label3, kind2, (uint)sprite2);
		}
		case ColShapeEnums.FractionPolicArrest:
			return new Definition(7, "КПЗ / оформление ареста", "prison", 60u);
		case ColShapeEnums.FractionSheriffArrest:
			return new Definition(18, "КПЗ / оформление ареста", "prison", 60u);
		case ColShapeEnums.FractionSheriff:
		{
			string label2 = index switch
			{
				5 => "Склад", 
				3 => "Спецгардероб", 
				2 => "Гардероб / рабочая форма", 
				_ => "Обслуживание транспорта", 
			};
			string kind;
			switch (index)
			{
			default:
				kind = "repair";
				break;
			case 5:
				kind = "stock";
				break;
			case 2:
			case 3:
				kind = "wardrobe";
				break;
			}
			int sprite;
			switch (index)
			{
			default:
				sprite = 72;
				break;
			case 5:
				sprite = 478;
				break;
			case 2:
			case 3:
				sprite = 73;
				break;
			}
			return new Definition(18, label2, kind, (uint)sprite);
		}
		case ColShapeEnums.FractionFbi:
		{
			if (index == 2 || index == 9 || index == 10)
			{
				return new Definition(9, "Лифт FIB", "lift");
			}
			string label4 = index switch
			{
				8 => "Ремонт транспорта", 
				7 => "Оружейная", 
				6 => "Спецгардероб", 
				1 => "Гардероб / рабочая форма", 
				_ => "Склад материалов", 
			};
			string kind3;
			switch (index)
			{
			default:
				kind3 = "stock";
				break;
			case 8:
				kind3 = "repair";
				break;
			case 7:
				kind3 = "weapons";
				break;
			case 1:
			case 6:
				kind3 = "wardrobe";
				break;
			}
			int sprite3;
			switch (index)
			{
			default:
				sprite3 = 478;
				break;
			case 8:
				sprite3 = 72;
				break;
			case 7:
				sprite3 = 351;
				break;
			case 1:
			case 6:
				sprite3 = 73;
				break;
			}
			return new Definition(9, label4, kind3, (uint)sprite3);
		}
		case ColShapeEnums.FractionArmy:
			switch (index)
			{
			case 2:
				return new Definition(14, "Лифт армии", "lift");
			case 0:
				return new Definition(14, "Склад / снабжение армии", "stock", 478u);
			case 1:
				return new Definition(14, "Гардероб / рабочая форма", "wardrobe", 73u);
			case 3:
				return new Definition(14, "Оружейный склад", "weapons", 351u);
			case 4:
			case 5:
				return new Definition(14, (index == 4) ? "Ремонт наземного транспорта" : "Ремонт воздушного транспорта", "repair", 72u);
			default:
				return new Definition(14, "Тревожная кнопка", "service", 280u);
			}
		case ColShapeEnums.FractionEms:
			if (index == 6 || index == 7)
			{
				return new Definition(8, "Лифт EMS", "lift");
			}
			return new Definition(8, index switch
			{
				5 => "Получение медикаментов", 
				2 => "Гардероб / рабочая форма", 
				_ => "Склад EMS", 
			}, (index == 2) ? "wardrobe" : "stock", (index == 2) ? 73u : 478u);
		case ColShapeEnums.FractionLSNews:
			return new Definition(15, (index == 2 || index == 3) ? "Лифт Weazel News" : "Гардероб / рабочая форма", (index == 2 || index == 3) ? "lift" : "wardrobe", (index == 2 || index == 3) ? 1u : 73u);
		case ColShapeEnums.FractionMerryweather:
			return new Definition(17, "Служебная точка Merryweather");
		case ColShapeEnums.FractionGarageEnter:
			return new Definition(Manager.GetGarageFractionId(index), "Вход в гараж", "garage", 357u);
		case ColShapeEnums.FractionGarageExit:
			return new Definition(Manager.GetGarageFractionId(index), (listId == 1) ? "Пеший выход из гаража" : "Выезд из гаража", "exit", (listId == 1) ? 280u : 357u);
		case ColShapeEnums.FracPolic:
			return new Definition(7, "Сотрудник LSPD", "npc", 280u);
		case ColShapeEnums.FracSheriff:
			return new Definition(18, "Сотрудник шерифа", "npc", 280u);
		case ColShapeEnums.FracFIB:
			return new Definition(9, "Сотрудник FIB", "npc", 280u);
		case ColShapeEnums.FbiGunMenu:
			return new Definition(9, "Оружейная FIB", "weapons", 351u);
		case ColShapeEnums.FracLSNews:
			return new Definition(15, "Редакция Weazel News", "npc", 280u);
		case ColShapeEnums.FracVagos:
			return new Definition(3, "Быстрые наборы", "sets", 351u);
		case ColShapeEnums.FracBallas:
			return new Definition(2, "Быстрые наборы", "sets", 351u);
		case ColShapeEnums.FracFamilies:
			return new Definition(1, "Быстрые наборы", "sets", 351u);
		case ColShapeEnums.FracBloods:
			return new Definition(5, "Быстрые наборы", "sets", 351u);
		case ColShapeEnums.FracMarabunta:
			return new Definition(4, "Быстрые наборы", "sets", 351u);
		case ColShapeEnums.FracPrison:
			return new Definition(0, "Сотрудник тюрьмы", "npc", 280u);
		case ColShapeEnums.FracEms:
			return new Definition(0, "Дежурный врач", "npc", 61u);
		case ColShapeEnums.FracEmsVeterinarian:
			return new Definition(0, "Ветеринар", "npc", 61u);
		case ColShapeEnums.CallGovMember:
			return new Definition(6, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallArmyMember:
			return new Definition(14, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallEmsMember:
			return new Definition(8, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallNewsMember:
			return new Definition(15, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallPoliceMember:
			return new Definition(7, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallSheriffMember:
			return new Definition(18, "Приёмная / вызов сотрудника", "reception", 280u);
		case ColShapeEnums.CallFibMember:
			return new Definition(9, "Приёмная / вызов сотрудника", "reception", 280u);
		default:
			return null;
		}
	}

	private static IEnumerable<byte> BuildSnapshot(int version)
	{
		PedData[] npcs = NeptuneEvo.PedSystem.Repository.PedsData.Values.ToArray();
		HashSet<ExtColShape> npcShapes = new HashSet<ExtColShape>(from npc in npcs
			where npc.ColShape != null
			select npc.ColShape);
		List<KeyValuePair<ExtColShape, ColShapeRegistryEntry>> entries = new List<KeyValuePair<ExtColShape, ColShapeRegistryEntry>>();
		foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> entry in from keyValuePair in CustomColShape.GetActiveRegistrySnapshot()
			where IsRelevant(keyValuePair.Value.ColShapeEnum) || npcShapes.Contains(keyValuePair.Key)
			orderby keyValuePair.Key.Value
			select keyValuePair)
		{
			yield return 0;
			if (entry.Key.Exists)
			{
				entries.Add(entry);
			}
		}
		HashSet<ExtColShape> activeShapes = new HashSet<ExtColShape>(entries.Select((KeyValuePair<ExtColShape, ColShapeRegistryEntry> keyValuePair) => keyValuePair.Key));
		ExtColShape[] array = WorldCaptions.Keys.Where((ExtColShape shape) => !activeShapes.Contains(shape)).ToArray();
		foreach (ExtColShape retired in array)
		{
			yield return 0;
			TextLabel textLabel = WorldCaptions[retired];
			if (textLabel.Exists)
			{
				textLabel.Delete();
			}
			WorldCaptions.Remove(retired);
		}
		List<(TextLabel Label, uint Dimension, Vector3 Position, string Text)> existingCaptions = new List<(TextLabel, uint, Vector3, string)>();
		foreach (TextLabel caption in NAPI.Pools.GetAllTextLabels())
		{
			yield return 0;
			if (caption.Exists)
			{
				existingCaptions.Add((caption, caption.Dimension, caption.Position, caption.Text ?? ""));
			}
		}
		Dictionary<ExtColShape, string> npcLabels = new Dictionary<ExtColShape, string>();
		Dictionary<ExtColShape, int> npcIds = new Dictionary<ExtColShape, int>();
		PedData[] array2 = npcs;
		foreach (PedData ped in array2)
		{
			yield return 0;
			if (!(ped.ColShape == null) && !(ped.Ped == null) && ped.Ped.Exists)
			{
				npcIds[ped.ColShape] = ped.Ped.Value;
				if (ped.TextLabel != null && ped.TextLabel.Exists)
				{
					npcLabels[ped.ColShape] = Regex.Replace(ped.TextLabel.Text ?? "", "~[^~]*~", "").Replace("\n", " — ").Trim();
				}
			}
		}
		ColShapeRegistryEntry[] anchors = (from keyValuePair in entries.Where((KeyValuePair<ExtColShape, ColShapeRegistryEntry> keyValuePair) =>
			{
				ExtColShapeData colShapeData2 = keyValuePair.Key.GetColShapeData();
				if (colShapeData2 != null)
				{
					Definition? definition2 = Describe(keyValuePair.Value.ColShapeEnum, colShapeData2.Index, colShapeData2.ListId);
					if (definition2 == null)
					{
						return false;
					}
					return definition2.Fraction > 0;
				}
				return false;
			})
			select keyValuePair.Value).ToArray();
		List<object> points = new List<object>();
		foreach (KeyValuePair<ExtColShape, ColShapeRegistryEntry> entry2 in entries)
		{
			yield return 0;
			if (!entry2.Key.Exists)
			{
				continue;
			}
			ExtColShapeData colShapeData = entry2.Key.GetColShapeData();
			if (colShapeData == null)
			{
				continue;
			}
			Definition definition = Describe(entry2.Value.ColShapeEnum, colShapeData.Index, colShapeData.ListId);
			if (definition == null && npcIds.ContainsKey(entry2.Key))
			{
				definition = new Definition(0, "NPC / услуга", "npc", 280u);
			}
			bool flag = entry2.Value.ColShapeEnum == ColShapeEnums.Atm || entry2.Value.ColShapeEnum == ColShapeEnums.ElectionPoint || entry2.Value.ColShapeEnum == ColShapeEnums.EmsDellTatto || npcLabels.ContainsKey(entry2.Key);
			if (((definition == null) & flag) && anchors.Any((ColShapeRegistryEntry anchor) => anchor.Dimension == entry2.Value.Dimension && Math.Abs(anchor.Center.Z - entry2.Value.Center.Z) <= 3f && anchor.Center.DistanceTo(entry2.Value.Center) <= 35f))
			{
				if (entry2.Value.ColShapeEnum == ColShapeEnums.Atm)
				{
					definition = new Definition(0, "Банкомат", "service", 108u);
				}
				else if (entry2.Value.ColShapeEnum == ColShapeEnums.ElectionPoint)
				{
					definition = new Definition(0, "Выборы / голосование", "service", 280u);
				}
				else if (entry2.Value.ColShapeEnum == ColShapeEnums.EmsDellTatto)
				{
					definition = new Definition(0, "Удаление татуировок", "service", 61u);
				}
				else if (npcLabels.ContainsKey(entry2.Key))
				{
					definition = new Definition(0, "NPC / услуга", "npc", 280u);
				}
			}
			if (definition == null)
			{
				continue;
			}
			string text = ((npcLabels.TryGetValue(entry2.Key, out string value) && value.Length > 0) ? value : definition.Label);
			Vector3 pos = entry2.Value.Center;
			if (entry2.Value.ColShapeEnum == ColShapeEnums.FractionGarageExit)
			{
				int num2 = Array.FindIndex((colShapeData.ListId == 1) ? FractionGarageInterior.PedestrianEntrances : FractionGarageInterior.VehicleExits, ((Vector3 Position, Vector3 Rotation) point) => point.Position.DistanceTo(pos) < 1f);
				if (num2 >= 0)
				{
					text = text + "\n" + ((colShapeData.ListId == 1) ? "Вход №" : "Выезд №") + (num2 + 1);
				}
			}
			if ((entry2.Value.ColShapeEnum != ColShapeEnums.FractionStock || colShapeData.ListId != 1) && (entry2.Value.ColShapeEnum != ColShapeEnums.FractionCrafting || colShapeData.Index < 1000) && entry2.Value.ColShapeEnum != ColShapeEnums.FamilyWarehouseStock && (entry2.Value.ColShapeEnum != ColShapeEnums.FractionQuickSets || colShapeData.Index != 0) && !npcIds.ContainsKey(entry2.Key) && definition.Kind != "npc" && definition.Kind != "reception")
			{
				WorldCaptions.TryGetValue(entry2.Key, out TextLabel owned);
				(TextLabel, uint, Vector3, string) tuple = (from tuple2 in existingCaptions
					where tuple2.Label.Exists && tuple2.Label != owned && (tuple2.Dimension == entry2.Value.Dimension || tuple2.Dimension == uint.MaxValue) && tuple2.Position.DistanceTo(pos) <= 1.5f && !tuple2.Text.Contains("NPC")
					orderby tuple2.Position.DistanceTo(pos)
					select tuple2).FirstOrDefault();
				if (tuple.Item1 != null && tuple.Item1.Exists)
				{
					if (owned != null)
					{
						if (owned.Exists)
						{
							owned.Delete();
						}
						WorldCaptions.Remove(entry2.Key);
					}
					if (tuple.Item4.Contains("Нажмите"))
					{
						NAPI.TextLabel.SetTextLabelText(tuple.Item1, Main.StringToU16("~w~" + text));
					}
				}
				else if (owned != null && owned.Exists)
				{
					Vector3 vector = pos + new Vector3(0f, 0f, 0.35f);
					string text2 = Main.StringToU16("~w~" + text);
					if (owned.Position.DistanceTo(vector) > 0.001f)
					{
						owned.Position = vector;
					}
					if (owned.Dimension != entry2.Value.Dimension)
					{
						owned.Dimension = entry2.Value.Dimension;
					}
					if (!string.Equals(owned.Text, text2, StringComparison.Ordinal))
					{
						NAPI.TextLabel.SetTextLabelText(owned, text2);
					}
				}
				else
				{
					TextLabel textLabel2 = NAPI.TextLabel.CreateTextLabel(Main.StringToU16("~w~" + text), pos + new Vector3(0f, 0f, 0.35f), 5.5f, 0.28f, 0, new Color(255, 255, 255), entitySeethrough: true, entry2.Value.Dimension);
					WorldCaptions[entry2.Key] = textLabel2;
					existingCaptions.Add((textLabel2, entry2.Value.Dimension, pos + new Vector3(0f, 0f, 0.35f), Main.StringToU16("~w~" + text)));
				}
			}
			points.Add(new
			{
				id = entry2.Key.Value.ToString(),
				label = text.Replace("\n", " — "),
				kind = definition.Kind,
				fraction = definition.Fraction,
				sprite = definition.Sprite,
				audience = ((entry2.Value.ColShapeEnum != ColShapeEnums.FractionCrafting) ? null : FractionCraftLogistics.GetPoint(colShapeData.Index)?.Audience),
				material = ((entry2.Value.ColShapeEnum != ColShapeEnums.FractionCrafting) ? null : FractionCraftLogistics.GetPoint(colShapeData.Index)?.Material),
				exterior = (entry2.Value.ColShapeEnum == ColShapeEnums.FractionGarageEnter || (entry2.Value.ColShapeEnum == ColShapeEnums.FractionStock && colShapeData.ListId == 1) || entry2.Value.ColShapeEnum == ColShapeEnums.PoliceDropDelivery || entry2.Value.ColShapeEnum == ColShapeEnums.GangEndDelivery || entry2.Value.ColShapeEnum == ColShapeEnums.MafiaEndDelivery),
				pedId = (npcIds.TryGetValue(entry2.Key, out var value2) ? new int?(value2) : ((int?)null)),
				dimension = ((entry2.Value.Dimension == uint.MaxValue) ? (-1L) : ((long)entry2.Value.Dimension)),
				position = new
				{
					x = pos.X,
					y = pos.Y,
					z = pos.Z
				},
				radius = entry2.Value.Radius
			});
		}
		array2 = npcs;
		foreach (PedData ped in array2)
		{
			yield return 0;
			if (!(ped.Ped == null) && ped.Ped.Exists && !(ped.ColShape != null) && !(ped.TextLabel == null) && ped.TextLabel.Exists)
			{
				Vector3 position = ped.Ped.Position;
				string text3 = Regex.Replace(ped.TextLabel.Text ?? "", "~[^~]*~", "").Replace("\n", " — ").Trim();
				points.Add(new
				{
					id = $"npc:{ped.Ped.Value}",
					label = ((text3.Length > 0) ? text3 : "NPC"),
					kind = "npc",
					fraction = 0,
					sprite = 280,
					pedId = ped.Ped.Value,
					dimension = ((ped.Ped.Dimension == uint.MaxValue) ? (-1L) : ((long)ped.Ped.Dimension)),
					position = new
					{
						x = position.X,
						y = position.Y,
						z = position.Z
					},
					radius = 1
				});
			}
		}
		IEnumerable<KeyValuePair<int, Vector3>> enumerable = from pair in FractionClothingSets.FractionMainCloakrooms.Concat(FractionClothingSets.FractionSecondCloakrooms)
			group pair by new
			{
				pair.Key,
				pair.Value.X,
				pair.Value.Y,
				pair.Value.Z
			} into @group
			select @group.First();
		foreach (KeyValuePair<int, Vector3> wardrobe in enumerable)
		{
			yield return 0;
			if (!entries.Any((KeyValuePair<ExtColShape, ColShapeRegistryEntry> keyValuePair) =>
			{
				ExtColShapeData colShapeData2 = keyValuePair.Key.GetColShapeData();
				Definition definition2 = ((colShapeData2 == null) ? null : Describe(keyValuePair.Value.ColShapeEnum, colShapeData2.Index, colShapeData2.ListId));
				return keyValuePair.Value.Dimension == 0 && definition2?.Kind == "wardrobe" && definition2.Fraction == wardrobe.Key && (double)keyValuePair.Value.Center.DistanceTo(wardrobe.Value) < 1.5;
			}))
			{
				Vector3 value3 = wardrobe.Value;
				points.Add(new
				{
					id = $"wardrobe:{wardrobe.Key}:{value3.X}:{value3.Y}:{value3.Z}",
					label = "Гардероб / рабочая форма",
					kind = "wardrobe",
					fraction = wardrobe.Key,
					sprite = 73,
					dimension = 0,
					position = new
					{
						x = value3.X,
						y = value3.Y,
						z = value3.Z
					},
					radius = 1
				});
			}
		}
		string[] array3 = new string[3] { "weapon", "medical", "technical" };
		foreach (string text4 in array3)
		{
			Vector3 vector2 = MaterialSupplyRules.LoadingPoint(text4);
			points.Add(new
			{
				id = "supply:loading:" + text4,
				label = "Погрузка: " + MaterialSupplyRules.Label(text4),
				kind = "loading",
				fraction = 14,
				sprite = 478,
				dimension = 0,
				exterior = true,
				active = (ContainerSpawn.GlobalVariables.isPostavkaStarted && ContainerSpawn.GlobalVariables.MaterialType == text4),
				material = text4,
				position = new
				{
					x = vector2.X,
					y = vector2.Y,
					z = vector2.Z
				},
				radius = 3.5f
			});
		}
		SerializeSnapshot(points, version);
	}
}
