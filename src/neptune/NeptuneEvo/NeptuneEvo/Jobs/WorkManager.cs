using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.ChipRepair;
using NeptuneEvo.Jobs.Glassblower;
using NeptuneEvo.Jobs.Metalworking;
using NeptuneEvo.Jobs.Models;
using NeptuneEvo.Jobs.ResourceGather;
using NeptuneEvo.Jobs.Sawmill;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Mechanic.Orders;
using NeptuneEvo.Players.Phone.Taxi.Orders;
using NeptuneEvo.Quests.Models;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

internal class WorkManager : Script
{
	private static readonly nLog Log = new nLog("Jobs.WorkManager");

	public static List<string> JobStats = new List<string>
	{
		LangFunc.GetText(LangType.Ru, DataName.Shaxta),
		LangFunc.GetText(LangType.Ru, DataName.Postman),
		LangFunc.GetText(LangType.Ru, DataName.Taximan),
		LangFunc.GetText(LangType.Ru, DataName.Busdriver),
		LangFunc.GetText(LangType.Ru, DataName.Gazonman),
		LangFunc.GetText(LangType.Ru, DataName.Dalnoboy),
		LangFunc.GetText(LangType.Ru, DataName.Inkassman),
		LangFunc.GetText(LangType.Ru, DataName.Mechanicman),
		"Поставщик"
	};

	public static SortedList<int, Vector3> Points = new SortedList<int, Vector3>
	{
		{
			0,
			new Vector3(436.5074, -627.4617, 28.70753)
		},
		{
			1,
			new Vector3(1353.0763, -257.55453, 94.15909)
		},
		{
			2,
			new Vector3(79.04455, 112.50241, 81.16808)
		},
		{
			3,
			new Vector3(895.2195, -179.90054, 74.70007)
		},
		{
			4,
			new Vector3(-768.7868, -2063.659, 32.194183)
		},
		{
			5,
			new Vector3(-1330.482, 42.12986, 53.48915)
		},
		{
			6,
			new Vector3(1196.6221, -3253.5466, 7.0951877)
		},
		{
			7,
			new Vector3(-232.18617, -913.6583, 52.513546)
		},
		{
			8,
			new Vector3(1381.8777, -2079.4211, 55.90051)
		},
		{
			9,
			new Vector3(120.78116, -3092.7048, 6.009814)
		}
	};

	public static SortedList<int, string> JobList = new SortedList<int, string>
	{
		{
			1,
			LangFunc.GetText(LangType.Ru, DataName.Shaxtay)
		},
		{
			2,
			LangFunc.GetText(LangType.Ru, DataName.Postmany)
		},
		{
			3,
			LangFunc.GetText(LangType.Ru, DataName.Taximany)
		},
		{
			4,
			LangFunc.GetText(LangType.Ru, DataName.Busdrivery)
		},
		{
			5,
			LangFunc.GetText(LangType.Ru, DataName.Gazonmany)
		},
		{
			6,
			LangFunc.GetText(LangType.Ru, DataName.Dalnoboyy)
		},
		{
			7,
			LangFunc.GetText(LangType.Ru, DataName.Inkassmany)
		},
		{
			8,
			LangFunc.GetText(LangType.Ru, DataName.Mechanicmany)
		},
		{ 9, "Поставщиком" }
	};

	public static SortedList<int, int> JobsMinLvl = new SortedList<int, int>
	{
		{ 1, 0 },
		{ 2, 2 },
		{ 3, 2 },
		{ 4, 1 },
		{ 5, 0 },
		{ 6, 4 },
		{ 7, 3 },
		{ 8, 2 },
		{ 9, 1 }
	};

	public static bool BlockCivilianWorkIfOnDuty(ExtPlayer player)
	{
		if (!GovPaydayHelper.IsPlayerOnGovDuty(player))
		{
			return false;
		}
		Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
		return true;
	}

	public static void ForceStopActiveMinigames(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				NeptuneEvo.Jobs.ResourceGather.Repository.ForceStop(player);
				Lumberjack.ForceStop(player);
				Shaxta.ForceStop(player);
				NeptuneEvo.Jobs.Sawmill.Repository.ForceCloseMinigame(player);
				NeptuneEvo.Jobs.Metalworking.Repository.ForceCloseMinigame(player);
				NeptuneEvo.Jobs.Glassblower.Repository.ForceCloseMinigame(player);
				NeptuneEvo.Jobs.ChipRepair.Repository.ForceCloseMinigame(player);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceStopActiveMinigames Exception: {arg}");
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public void onResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Jobs.WorkManager.onResourceStart", () =>
		{
			onResourceStart();
		}))
		{
			return;
		}
		if (JobsMinLvl.Count != 9 || JobList.Count != 9 || JobStats.Count != 9)
		{
			throw new InvalidOperationException("WorkManager job maps size mismatch");
		}
		for (int num = 1; num <= 9; num++)
		{
			if (!Points.ContainsKey(num) || !JobsMinLvl.ContainsKey(num) || !JobList.ContainsKey(num))
			{
				throw new InvalidOperationException($"WorkManager missing job maps for {num}");
			}
		}
	}

	public static void Layoff(ExtPlayer player)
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
			if (sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (characterData.WorkID != 0)
			{
				if (characterData.WorkID == 7)
				{
					ClientEvents.deleteCheckpoint(player, 16.ToString());
					ClientEvents.deleteWorkBlip(player);
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouLeaveJob), 3000);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 10);
				UpdateData.Work(player, 0);
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotJober), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Layoff Exception: " + ex.ToString());
		}
	}

	public static void JobJoin(ExtPlayer player, int job)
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
			int value;
			string value2;
			if (characterData.WorkID != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeLeaveLastJob), 3000);
			}
			else if (sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
			}
			else if (!BlockCivilianWorkIfOnDuty(player) && JobsMinLvl.TryGetValue(job, out value) && JobList.TryGetValue(job, out value2) && Points.ContainsKey(job))
			{
				if (characterData.WorkID == job)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyJob, value2), 3000);
					return;
				}
				if (characterData.LVL < value)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NeedJobsLvl, value), 3000);
					return;
				}
				if ((job == 2 || job == 3 || job == 8) && !characterData.Licenses[1])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicB), 10000);
					return;
				}
				if ((job == 4 || job == 6 || job == 7) && !characterData.Licenses[2])
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JobLicC), 10000);
					return;
				}
				UpdateData.Work(player, job);
				string msg = ((job == 1) ? LangFunc.GetText(LangType.Ru, DataName.YouHiredJob, value2) : LangFunc.GetText(LangType.Ru, DataName.YouStartedJob, value2));
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, msg, 8000);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 9);
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 200);
			}
		}
		catch (Exception ex)
		{
			Log.Write("JobJoin Exception: " + ex.ToString());
		}
	}

	public static void OpenRentJobNpcMenu(ExtPlayer player, int pedIndex, int jobId, string questActor, string dataKey)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				player.SetData(dataKey, pedIndex);
				int num = ((characterData.WorkID == jobId) ? (-1) : 0);
				player.SelectQuest(new PlayerQuestModel(questActor, num, 0, Complete: false, DateTime.Now));
				ClientEvents.client_quest_open(player, pedIndex, questActor, num, 0, 0);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenRentJobNpcMenu Exception: {arg}");
		}
	}

	public static void TakeRentJobNpc(ExtPlayer player, int index, int jobId, string dataKey)
	{
		switch (index)
		{
		case 1:
			TryHire(player, jobId);
			break;
		case 2:
			TryFireRentJob(player, jobId);
			break;
		case 3:
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.WorkID != jobId)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BeforeNeedToWork), 3000);
				}
				else
				{
					OpenRentCars(player, dataKey);
				}
			}
			break;
		}
		}
	}

	public static void TryHire(ExtPlayer player, int job)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (characterData.WorkID == job)
		{
			if (JobList.TryGetValue(job, out string value))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouAlreadyJob, value), 3000);
			}
			return;
		}
		JobJoin(player, job);
		CharacterData characterData2 = player.GetCharacterData();
		if (characterData2 != null && characterData2.WorkID == job)
		{
			OnJobHired(player, job);
		}
	}

	private static void OnJobHired(ExtPlayer player, int job)
	{
		switch ((JobsId)job)
		{
		case JobsId.Postman:
			Gopostal.OnHired(player);
			break;
		case JobsId.Lawnmower:
			Lawnmower.OnHired(player);
			break;
		case JobsId.CashCollector:
			Collector.OnHired(player);
			break;
		}
	}

	public static void RestoreWorkUniform(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && characterData.WorkID != 0)
		{
			OnJobHired(player, characterData.WorkID);
		}
	}

	public static void TryFireRentJob(ExtPlayer player, int job)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			if (characterData.WorkID != job)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouNotJober), 3000);
				return;
			}
			if (sessionData.WorkData.OnWork)
			{
				EndWorkForJob(player, job);
			}
			if (sessionData.WorkData.OnWork)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MustEndWorkDay), 3000);
				return;
			}
			if (sessionData.RentData != null)
			{
				Rentcar.OnReturnVehicle(player);
			}
			if (job == 2 || job == 5 || job == 7)
			{
				Customization.ApplyCharacter(player);
			}
			Layoff(player);
		}
		catch (Exception arg)
		{
			Log.Write($"TryFireRentJob Exception: {arg}");
		}
	}

	private static void EndWorkForJob(ExtPlayer player, int job)
	{
		switch ((JobsId)job)
		{
		case JobsId.Lawnmower:
			Lawnmower.EndWork(player);
			return;
		case JobsId.Postman:
			Gopostal.EndWork(player);
			return;
		case JobsId.Taxi:
			NeptuneEvo.Players.Phone.Taxi.Orders.Repository.EndWork(player);
			return;
		case JobsId.Bus:
			Bus.EndWork(player);
			return;
		case JobsId.CarMechanic:
			NeptuneEvo.Players.Phone.Mechanic.Orders.Repository.EndWork(player);
			return;
		case JobsId.CashCollector:
			Collector.EndWork(player);
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData != null)
		{
			sessionData.WorkData.OnWork = false;
		}
	}

	public static void OpenRentCars(ExtPlayer player, string dataKey)
	{
		try
		{
			if (player.IsCharacterData())
			{
				int num = (player.HasData(dataKey) ? player.GetData<int>(dataKey) : (-1));
				if (num >= 0)
				{
					Rentcar.OpenRentMenuByPed(player, num);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"OpenRentCars Exception: {arg}");
		}
	}
}
