using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class Lottery : Script
{
	private static readonly nLog Log = new nLog("MoneySystem.Lottery");

	public static uint ID;

	public static uint Price;

	public static Dictionary<uint, int> LotteryBought = new Dictionary<uint, int>();

	internal static readonly object LotteryLock = new object();

	public static bool TryPurchaseTicket(int playerUuid, out uint ticketNumber)
	{
		lock (LotteryLock)
		{
			ticketNumber = (uint)(LotteryBought.Count + 1);
			if (LotteryBought.ContainsKey(ticketNumber))
			{
				return false;
			}
			LotteryBought.Add(ticketNumber, playerUuid);
			Price = 350 * ticketNumber;
			return true;
		}
	}

	public static int GetBoughtCount()
	{
		lock (LotteryLock)
		{
			return LotteryBought.Count;
		}
	}

	public static void OnResourceStart()
	{
		try
		{
			LotteryBought = new Dictionary<uint, int>();
			using DataTable dataTable = MySQL.QueryRead("SELECT * FROM `lottery`");
			if (dataTable == null || dataTable.Rows.Count == 0)
			{
				return;
			}
			ID = (uint)dataTable.Rows[0][0];
			using MySqlCommand mySqlCommand = new MySqlCommand("SELECT * FROM `lottery_players` WHERE `number`=@number");
			mySqlCommand.Parameters.AddWithValue("@number", ID);
			using DataTable dataTable2 = MySQL.QueryRead(mySqlCommand);
			if (dataTable2 == null || dataTable2.Rows.Count == 0)
			{
				Log.Write("Lottery successfully started", nLog.Type.Success);
				return;
			}
			int num = 0;
			foreach (DataRow item in dataTable2.Rows.Cast<DataRow>())
			{
				num = (int)item[2];
				LotteryBought.Add((uint)item[1], num);
			}
			Price = (uint)(350 * dataTable2.Rows.Count);
			Log.Write("Lottery successfully started", nLog.Type.Success);
		}
		catch (Exception ex)
		{
			Log.Write("OnResourceStart Exception: " + ex.ToString());
		}
	}

	[Command("lottery")]
	public static void CMD_CheckLottery(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.AdminLVL != 0)
			{
				int boughtCount = GetBoughtCount();
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LotteryAnnounce, boughtCount, Wallet.Format(Price)), 3000);
				return;
			}
			int count;
			int num;
			lock (LotteryLock)
			{
				count = LotteryBought.Count;
				if (count == 0)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ZeroTicketsLottery), 7000);
					return;
				}
				num = Enumerable.Count(LotteryBought, (KeyValuePair<uint, int> p) => p.Value == characterData.UUID);
			}
			if (num == 0)
			{
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.ZeroTicketsLottery), 7000);
				return;
			}
			double num2 = (double)num * 100.0 / (double)count;
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.LotteryMy, num, num2.ToString("0.##"), Wallet.Format(Price)), 7000);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.JackPotLottery), 7000);
			if (num2 >= 70.0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Chance70Lottery), 7000);
			}
			else if (num2 >= 50.0)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Chance50Lottery), 7000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CMD_CheckLottery Exception: " + ex.ToString());
		}
	}
}
