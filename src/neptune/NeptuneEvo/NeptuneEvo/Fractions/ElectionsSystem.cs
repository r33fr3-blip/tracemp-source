using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Popup.List;
using NeptuneEvo.Players.Popup.List.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Fractions;

internal class ElectionsSystem : Script
{
	private class ElectionPoints
	{
		public int ID { get; set; }

		public uint Election { get; set; }

		public Vector3? Position { get; set; }

		public uint Dimension { get; set; }

		public bool Opened { get; set; }

		public ExtTextLabel? Info { get; set; }

		public ExtColShape? Point { get; set; }
	}

	private class Elections
	{
		public int ID { get; set; }

		public uint Election { get; set; }

		public string Name { get; set; } = "";

		public ushort Votes { get; set; }
	}

	private class Voter
	{
		public uint Election { get; set; }

		public long AccountId { get; set; }

		public string VotedFor { get; set; } = "";
	}

	private static readonly nLog Log = new nLog("Fractions.Elections");

	private static ElectionPoints? ElectionPoint;

	private static List<Elections> CandidateList = new List<Elections>();

	private static List<Voter> Voters = new List<Voter>();

	public static void OnResourceStart()
	{
		LoadElections();
	}

	[Interaction(ColShapeEnums.ElectionPoint, false, false)]
	public static void OnElectionPoint(ExtPlayer player)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (characterData.LVL < Main.ServerSettings.MinVoteLvl)
			{
				Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MinLvlVote, Main.ServerSettings.MinVoteLvl));
				Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MinLvlVote, Main.ServerSettings.MinVoteLvl), 3000);
			}
			else
			{
				if (ElectionPoint == null)
				{
					return;
				}
				if (CandidateList.Count >= 2)
				{
					if (!CheckPlayerVoted(accountData.AccountId, ElectionPoint.Election))
					{
						OpenElectionMenu(player);
					}
					else
					{
						Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.AlreadyVoted));
					}
				}
				else
				{
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.NoCandidates));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Interaction Exception: " + ex.ToString());
		}
	}

	public static void OpenElectionMenu(ExtPlayer player)
	{
		try
		{
			if (player.IsCharacterData())
			{
				FrameListData frameListData = new FrameListData();
				frameListData.Header = LangFunc.GetText(LangType.Ru, DataName.Elections);
				frameListData.Callback = callback_electionsmenu;
				for (byte b = 0; b != CandidateList.Count; b++)
				{
					frameListData.List.Add(new ListData(CandidateList[b].Name ?? "", b));
				}
				NeptuneEvo.Players.Popup.List.Repository.Open(player, frameListData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OpenElectionMenu Exception: " + ex.ToString());
		}
	}

	private static void callback_electionsmenu(ExtPlayer player, string listItem)
	{
		try
		{
			if (listItem == null || !int.TryParse(listItem, out var result) || !player.IsCharacterData() || CandidateList.Count <= result || ElectionPoint?.Position == null)
			{
				return;
			}
			string name = CandidateList[result].Name;
			if (player.Position.DistanceTo(ElectionPoint.Position) <= 2f)
			{
				if (!ElectionPoint.Opened)
				{
					return;
				}
				AccountData accountData = player.GetAccountData();
				if (accountData == null)
				{
					return;
				}
				long accountId = accountData.AccountId;
				if (!CheckPlayerVoted(accountId, ElectionPoint.Election) && string.Equals(CandidateList[result].Name, name, StringComparison.Ordinal))
				{
					Voters.Add(new Voter
					{
						Election = CandidateList[result].Election,
						AccountId = accountId,
						VotedFor = (name ?? "")
					});
					CandidateList[result].Votes++;
					uint electionId = CandidateList[result].Election;
					ushort votesNow = CandidateList[result].Votes;
					string votedForName = name ?? "";
					if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
					{
						_ = 2;
						try
						{
							await using ServerBD db = ServerDb.OpenMain();
							await db.ECandidates.Where((ECandidates v) => v.Name == votedForName).Set((ECandidates v) => v.Votes, votesNow).UpdateAsync();
							await db.InsertAsync(new EVoters
							{
								Election = electionId,
								AccountId = accountData.AccountId,
								TimeVoted = DateTime.Now,
								VotedFor = votedForName
							});
						}
						catch (Exception e)
						{
							NeptuneEvo.Debugs.Repository.Exception(e);
						}
					}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "callback_electionsmenu", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Fractions\\Elections.cs", 151) != TaskQueueAdmitResult.Accepted)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
					}
					Trigger.SendChatMessage(player, LangFunc.GetText(LangType.Ru, DataName.MadeVote, ElectionPoint.Election, votedForName));
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.MadeVote, ElectionPoint.Election, votedForName), 3000);
				}
			}
			else
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.TooFar), 3000);
			}
		}
		catch (Exception ex)
		{
			Log.Write("callback_electionsmenu Exception: " + ex.ToString());
		}
	}

	[Command("elections")]
	public static void ElectionReload(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !CommandsAccess.CanUseCmd(player, "elections"))
			{
				return;
			}
			Notify.Send(player, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Reloading), 3000);
			if (ElectionPoint != null && ElectionPoint.Opened)
			{
				CustomColShape.DeleteColShape(ElectionPoint.Point);
				ElectionPoint.Point = null;
				if (ElectionPoint.Info != null && ElectionPoint.Info.Exists)
				{
					ElectionPoint.Info.Delete();
				}
				ElectionPoint.Info = null;
			}
			LoadElections();
		}
		catch (Exception ex)
		{
			Log.Write("ElectionReload Exception: " + ex.ToString());
		}
	}

	private static void LoadElections()
	{
		try
		{
			CandidateList = new List<Elections>();
			ElectionPoint = null;
			Voters = new List<Voter>();
			using MySqlCommand command = new MySqlCommand
			{
				CommandText = "SELECT * FROM `e_candidates`"
			};
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable != null && dataTable.Rows.Count != 0)
			{
				foreach (DataRow row in dataTable.Rows)
				{
					if (row != null)
					{
						CandidateList.Add(new Elections
						{
							ID = Convert.ToInt32(row[0]),
							Election = Convert.ToUInt32(row[1]),
							Name = (row[2]?.ToString() ?? ""),
							Votes = (ushort)Convert.ToUInt32(row[3])
						});
					}
				}
			}
			using MySqlCommand command2 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `e_points`"
			};
			using DataTable dataTable2 = MySQL.QueryRead(command2);
			if (dataTable2 != null && dataTable2.Rows.Count != 0)
			{
				DataRow dataRow2 = dataTable2.Rows[0];
				Vector3 vector = new Vector3(Convert.ToSingle(dataRow2[2]), Convert.ToSingle(dataRow2[3]), Convert.ToSingle(dataRow2[4]));
				ElectionPoint = new ElectionPoints
				{
					ID = Convert.ToInt32(dataRow2[0]),
					Election = Convert.ToUInt32(dataRow2[1]),
					Position = vector,
					Dimension = Convert.ToUInt32(dataRow2[5]),
					Opened = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(dataRow2[6])
				};
				if (ElectionPoint.Opened)
				{
					ElectionPoint.Point = CustomColShape.CreateSphereColShape(vector, 3f, 0u, ColShapeEnums.ElectionPoint);
					ElectionPoint.Info = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel($"Точка голосования\nВыборов №{ElectionPoint.Election}\n~w~Нажмите\n~g~'Взаимодействие'", new Vector3(vector.X, vector.Y, vector.Z + 1f), 10f, 1f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
				}
			}
			using MySqlCommand command3 = new MySqlCommand
			{
				CommandText = "SELECT * FROM `e_voters`"
			};
			using DataTable dataTable3 = MySQL.QueryRead(command3);
			if (dataTable3 == null || dataTable3.Rows.Count == 0)
			{
				return;
			}
			foreach (DataRow row2 in dataTable3.Rows)
			{
				if (row2 != null)
				{
					Voters.Add(new Voter
					{
						Election = Convert.ToUInt32(row2["Election"] ?? row2[1]),
						AccountId = (row2.Table.Columns.Contains("account_id") ? Convert.ToInt64(row2["account_id"] ?? ((object)0)) : 0),
						VotedFor = ((row2.Table.Columns.Contains("VotedFor") ? row2["VotedFor"] : row2[4])?.ToString() ?? "")
					});
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("LoadElections Exception: " + ex.ToString());
		}
	}

	private static bool CheckPlayerVoted(long accountId, uint election)
	{
		try
		{
			if (accountId <= 0)
			{
				return false;
			}
			foreach (Voter voter in Voters)
			{
				if (voter.Election == election && voter.AccountId == accountId)
				{
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("CheckPlayerVoted Exception: " + ex.ToString());
			return true;
		}
	}
}
