using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Freeze;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class MafiaWars : Script
{
	private static readonly nLog Log = new nLog("Fractions.MafiaWars");

	private static Dictionary<int, DateTime> nextCaptDate = new Dictionary<int, DateTime>
	{
		{
			10,
			DateTime.Now
		},
		{
			11,
			DateTime.Now
		},
		{
			12,
			DateTime.Now
		},
		{
			13,
			DateTime.Now
		}
	};

	private static Dictionary<int, DateTime> protectDate = new Dictionary<int, DateTime>
	{
		{
			10,
			DateTime.Now
		},
		{
			11,
			DateTime.Now
		},
		{
			12,
			DateTime.Now
		},
		{
			13,
			DateTime.Now
		}
	};

	private static Vector3[] warPoints = new Vector3[5]
	{
		new Vector3(1713.4241, -1646.3751, 112.477806),
		new Vector3(33f, -2678f, 6f),
		new Vector3(503.4392, -3163.064, 6.0652146),
		new Vector3(-1271.0, -2663.0005, 13.921528),
		new Vector3(-481.99838, -1716.0093, 18.688194)
	};

	private static Vector3[] warCenterPoints = new Vector3[5]
	{
		new Vector3(1713.4241, -1646.3751, 112.477806),
		new Vector3(33f, -2678f, 6f),
		new Vector3(503.4392, -3163.064, 6.0652146),
		new Vector3(-1271.0, -2663.0005, 13.921528),
		new Vector3(-481.99838, -1716.0093, 18.688194)
	};

	private static Vector3[] warNearCenterPoints = new Vector3[5]
	{
		new Vector3(1733.8965, -1953.6902, 116.761795),
		new Vector3(251.92728, -2540.5017, 5.8491406),
		new Vector3(445.48645, -2951.1714, 6.00438),
		new Vector3(-1130.1005, -2918.0957, 13.945399),
		new Vector3(-290.82724, -1827.242, 26.411165)
	};

	private static Dictionary<int, ExtBlip> warBlips = new Dictionary<int, ExtBlip>();

	private static float Range = 150f;

	public static float WarZoneRange => Range;

	public static bool TryGetWarPoint(int mapId, out Vector3 point)
	{
		if (mapId < 0 || mapId >= warPoints.Length)
		{
			point = new Vector3();
			return false;
		}
		point = warPoints[mapId];
		return true;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Fractions.MafiaWars.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		try
		{
			int num = 0;
			Vector3[] array = warPoints;
			foreach (Vector3 position in array)
			{
				CustomColShape.CreateSphereColShape(position, Range, NAPI.GlobalDimension, ColShapeEnums.WarPoint, num);
				warBlips.Add(num, (ExtBlip)NAPI.Blip.CreateBlip(543, position, 1f, 40, Main.StringToU16(LangFunc.GetText(LangType.Ru, DataName.BizWar)), byte.MaxValue, 0f, shortRange: true, 0, 0u));
				num++;
			}
		}
		catch (Exception ex)
		{
			Log.Write("onResourceStart Exception: " + ex.ToString());
		}
	}

	[Command("bizwar")]
	public static void CMD_startBizwar(ExtPlayer player)
	{
		try
		{
			if (!player.IsFractionAccess(RankToAccess.BizWar))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("CMD_startBizwar"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			if (characterData.IsBannedCrime)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizWarBan, characterData.BanCrimeReason), 5000);
				return;
			}
			OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
			if (organizationMemberData != null)
			{
				OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
				if (organizationData != null && organizationData.IsFrozen())
				{
					NeptuneEvo.Organizations.Freeze.Repository.OrganizationFreezeData freezeData = NeptuneEvo.Organizations.Freeze.Repository.GetFreezeData(organizationMemberData.Id);
					string msg = "Ваша семья заморожена и не может участвовать в войнах за предприятия";
					if (freezeData != null)
					{
						msg = $"Ваша семья заморожена до {freezeData.EndDate:dd.MM.yyyy-HH:mm}. Причина: {freezeData.Reason}. Не можете участвовать в войнах за предприятия";
					}
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, 8000);
					return;
				}
			}
			int dataToEnum = CustomColShape.GetDataToEnum(player, ColShapeEnums.BusinessAction);
			if (dataToEnum == -99)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotOnBiz), 3000);
			}
			else
			{
				if (!BusinessManager.BizList.ContainsKey(dataToEnum))
				{
					return;
				}
				Business business = BusinessManager.BizList[dataToEnum];
				int fractionId = player.GetFractionId();
				if (business.Mafia == fractionId)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouCantCaptYourBiz), 3000);
					return;
				}
				if (business.Mafia == -1)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizNotBelongsToMaf), 3000);
					return;
				}
				if (Main.ServerNumber != 0 && (ServerTime.NowMsk.Hour < 13 || ServerTime.NowMsk.Hour >= 23))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MafiaTimeWar), 3000);
					return;
				}
				if (Main.ServerNumber != 0 && DateTime.Now < nextCaptDate[fractionId])
				{
					long num = nextCaptDate[fractionId].Ticks - DateTime.Now.Ticks;
					if (num > 0)
					{
						DateTime dateTime = new DateTime(num);
						if (dateTime.Minute >= 5)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarTimeMafHours, dateTime.Hour, dateTime.Minute, dateTime.Second), 6000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarTimeMaf, dateTime.Minute, dateTime.Second), 6000);
						}
					}
					return;
				}
				if (Main.ServerNumber != 0 && DateTime.Now < protectDate[business.Mafia])
				{
					long num2 = protectDate[business.Mafia].Ticks - DateTime.Now.Ticks;
					if (num2 > 0)
					{
						DateTime dateTime2 = new DateTime(num2);
						if (dateTime2.Minute >= 5)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarTimeMafHours, dateTime2.Hour, dateTime2.Minute, dateTime2.Second), 6000);
						}
						else
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarTimeMaf, dateTime2.Minute, dateTime2.Second), 6000);
						}
					}
					return;
				}
				if (Main.ServerNumber != 0 && Manager.FractionMembersCount(business.Mafia) < 4)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoOnline), 3000);
					return;
				}
				if (NeptuneEvo.World.War.Repository.Wars.Values.Any((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Mafia))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WarBizGoing), 3000);
					return;
				}
				int num3 = ThreadSafeRandom.Next(0, 5);
				NeptuneEvo.Players.Models.WarData warData = new NeptuneEvo.Players.Models.WarData
				{
					ObjectId = (ushort)business.ID,
					Type = WarType.Mafia,
					MapName = string.Empty,
					MapId = (ushort)num3,
					Position = warPoints[num3],
					Range = Range,
					AttackingId = (ushort)fractionId,
					ProtectingId = (ushort)business.Mafia
				};
				ushort num4 = NeptuneEvo.World.War.Repository.War(player, warData, 3, 0, 0, 0, 0, 0, isCheckTime: false);
				if (num4 != 0)
				{
					warBlips[num3].Color = 49;
					Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.AdminBizWar, ChatColors.Red, player.Name, player.Value, Manager.GetName(fractionId), Manager.GetName(business.Mafia)), 0);
					GameLog.FracLog(fractionId, characterData.UUID, -1, player.Name, "-1", $"bizwar({business.ID}, {BusinessManager.BusinessTypeNames[business.Type]}, {Manager.GetName(business.Mafia) ?? $"Frac#{business.Mafia}"})");
					Manager.sendFractionMessage(business.Mafia, LangFunc.GetText(LangType.Ru, DataName.BizWarDefendStart, Manager.GetName(fractionId)));
					Manager.sendFractionMessage(fractionId, LangFunc.GetText(LangType.Ru, DataName.YouStartBizWar));
					if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(num4, out NeptuneEvo.World.War.Models.WarData value))
					{
						NeptuneEvo.World.War.Repository.OnWarZoneGoLive(value);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_startBizwar Exception: " + ex.ToString());
		}
	}

	public static void Update(byte id, int fractionId, int mapId, ushort attackingId, ushort protectingId)
	{
		try
		{
			protectDate[protectingId] = DateTime.Now.AddMinutes(20.0);
			protectDate[attackingId] = DateTime.Now.AddMinutes(20.0);
			DateTime value = DateTime.Now.AddMinutes(Main.ServerSettings.CaptureNextTimeMinutes);
			nextCaptDate[attackingId] = value;
			if (!BusinessManager.BizList.ContainsKey(id))
			{
				return;
			}
			Business business = BusinessManager.BizList[id];
			if (business.Mafia == fractionId)
			{
				return;
			}
			_ = business.Mafia;
			if (business.Type >= 0 && business.Type < BusinessManager.BusinessTypeNames.Length)
			{
				_ = BusinessManager.BusinessTypeNames[business.Type];
			}
			business.Mafia = fractionId;
			business.UpdateLabel();
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (warBlips.ContainsKey(mapId))
					{
						warBlips[mapId].Color = 40;
					}
				}
				catch (Exception e2)
				{
					NeptuneEvo.Debugs.Repository.Exception(e2);
				}
			}, "Update", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\MafiaWars.cs", 284);
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	[Interaction(ColShapeEnums.WarPoint, true, false)]
	public static void InWarPoint(ExtPlayer player, int index)
	{
		try
		{
			int fracId = player.GetFractionId();
			if (fracId >= 10 && fracId <= 13 && player.IsFractionAccess(RankToAccess.BizwarJoin, notify: false) && NeptuneEvo.World.War.Repository.Wars.Values.Any((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Mafia && w.MapId == index && w.Status != WarStatus.Create && (w.AttackingId == fracId || w.ProtectingId == fracId)))
			{
				NeptuneEvo.World.War.Repository.InWarZone(player, WarType.Mafia, index);
			}
		}
		catch (Exception ex)
		{
			Log.Write("InWarPoint Exception: " + ex.ToString());
		}
	}

	[Interaction(ColShapeEnums.WarPoint, false, true)]
	public static void OutWarPoint(ExtPlayer player, int index)
	{
		NeptuneEvo.World.War.Repository.OutWarZone(player, WarType.Mafia, index);
	}

	[Command("tpbizwar")]
	public static void CMD_tpbizwar(ExtPlayer player)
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
			if (characterData.IsBannedCrime)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BizWarBan, characterData.BanCrimeReason), 5000);
			}
			else if (sessionData.CuffedData.Cuffed)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsCuffed), 3000);
			}
			else if (sessionData.DeathData.InDeath)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.IsDying), 3000);
			}
			else
			{
				if (Main.IHaveDemorgan(player, withsmg: true) || !player.IsFractionAccess(RankToAccess.BizwarJoin))
				{
					return;
				}
				int fractionId = player.GetFractionId();
				NeptuneEvo.World.War.Models.WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((NeptuneEvo.World.War.Models.WarData w) => w.Type == WarType.Mafia);
				if (warData != null && (fractionId == warData.ProtectingId || fractionId == warData.AttackingId))
				{
					if (sessionData.UsedTPOnCaptureOrBizwar == 1)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyGoToWarZone), 3000);
					}
					else if (sessionData.UsedTPOnCaptureOrBizwar == 2)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyInWarZone), 3000);
					}
					else if (sessionData.WarData.IsWarZone)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyInWarZone), 3000);
					}
					else if (fractionId == warData.ProtectingId)
					{
						sessionData.PositionCaptureOrBizwar = player.GetPosition();
						TeleportDetectMonitor.SetEntityPositionWithReset(player, warCenterPoints[warData.MapId]);
						sessionData.UsedTPOnCaptureOrBizwar = 1;
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WastpCenterWar), 5000);
					}
					else
					{
						sessionData.PositionCaptureOrBizwar = player.GetPosition();
						TeleportDetectMonitor.SetEntityPositionWithReset(player, warNearCenterPoints[warData.MapId]);
						sessionData.UsedTPOnCaptureOrBizwar = 1;
						Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.WasTPNearWar), 7000);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_tpbizwar Exception: " + ex.ToString());
		}
	}
}
