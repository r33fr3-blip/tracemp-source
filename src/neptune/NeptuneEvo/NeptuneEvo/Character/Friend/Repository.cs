using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Quests;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Character.Friend;

internal class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Friend");

	private static (string First, string Second) OrderPair(string a, string b)
	{
		if (string.CompareOrdinal(a, b) > 0)
		{
			return (First: b, Second: a);
		}
		return (First: a, Second: b);
	}

	public static async Task<Dictionary<string, bool>> Load(ServerBD db, string characterName)
	{
		try
		{
			List<Friends> list = await LinqToDBAsyncCompatibility.ToListAsync(db.Friends.Where((Friends v) => v.First == characterName || v.Second == characterName));
			Dictionary<string, bool> dictionary = new Dictionary<string, bool>();
			foreach (Friends item in list)
			{
				string key = ((item.Second == characterName) ? item.First : item.Second);
				dictionary[key] = item.Fullname;
			}
			return dictionary;
		}
		catch (Exception ex)
		{
			Log.Write("LoadFriends Exception: " + ex.ToString());
		}
		return new Dictionary<string, bool>();
	}

	public static void Init(ExtPlayer player, Dictionary<string, bool> friends)
	{
		if (friends.Count > 0)
		{
			ClientEvents.setFriendList(player, true, friends);
		}
	}

	public static void Handshake(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || sessionData.CuffedData.Cuffed || sessionData.DeathData.InDeath || player.IsInVehicle)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			sessionData.RequestData = new RequestData();
			if (extPlayer == null)
			{
				return;
			}
			SessionData sessionData2 = extPlayer.GetSessionData();
			if (sessionData2 == null || sessionData2.CuffedData.Cuffed || sessionData2.DeathData.InDeath || extPlayer.IsInVehicle)
			{
				return;
			}
			CharacterData characterData2 = extPlayer.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			string name = player.Name;
			string name2 = extPlayer.Name;
			if (characterData.Friends.ContainsKey(name2) && characterData.Friends[name2] && characterData2.Friends.ContainsKey(name) && characterData2.Friends[name])
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHi), 5000);
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AlreadyHi), 5000);
				Zdobich.TryAutoComplete(player);
				Zdobich.TryAutoComplete(extPlayer);
				return;
			}
			var (dbFirst, dbSecond) = OrderPair(name, name2);
			if (!characterData.Friends.ContainsKey(name2) || !characterData2.Friends.ContainsKey(name))
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						ServerBD db = ServerDb.OpenMain();
						try
						{
							await MySqlDuplicateKey.InsertOrUpdate(async () =>
							{
								await db.InsertAsync(new Friends
								{
									First = dbFirst,
									Second = dbSecond,
									Fullname = false
								});
							}, async () =>
							{
								await db.Friends.Where((Friends f) => (f.First == dbFirst && f.Second == dbSecond) || (f.First == dbSecond && f.Second == dbFirst)).Set((Friends f) => f.Fullname, value: false).UpdateAsync();
							});
						}
						finally
						{
							if (db != null)
							{
								await db.DisposeAsync();
							}
						}
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 110) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				characterData.Friends[name2] = false;
				characterData2.Friends[name] = false;
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HiSecond, name2.Split('_')[0]), 5000);
				Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.HiFirst, name.Split('_')[0]), 5000);
				NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 32);
			}
			else
			{
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 1;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						await db.Friends.Where((Friends f) => (f.First == dbFirst && f.Second == dbSecond) || (f.First == dbSecond && f.Second == dbFirst)).Set((Friends f) => f.Fullname, value: true).UpdateAsync();
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 145) != TaskQueueAdmitResult.Accepted)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
				}
				characterData.Friends[name2] = true;
				characterData2.Friends[name] = true;
			}
			characterData.Handshaked++;
			characterData2.Handshaked++;
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 195);
			NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 195);
			Zdobich.TryComplete(player, zdobich_quests.Handshake);
			Zdobich.TryComplete(extPlayer, zdobich_quests.Handshake);
			Zdobich.TryAutoComplete(player);
			Zdobich.TryAutoComplete(extPlayer);
			ClientEvents.setFriend(player, name2, characterData.Friends[name2]);
			ClientEvents.setFriend(extPlayer, name, characterData2.Friends[name]);
			if (!sessionData.AntiAnimDown)
			{
				Main.OnAntiAnim(player);
				Trigger.PlayAnimation(player, "mp_ped_interaction", "handshake_guy_a", 39);
				int playerId = player.Value;
				int gen = player.SessionData?.SessionGeneration ?? 0;
				bool requireGen = player.SessionData != null;
				Timers.StartOnce(4500, () =>
				{
					Trigger.SetMainTask(() =>
					{
						try
						{
							if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2) && player2.IsCharacterData())
							{
								Main.OffAntiAnim(player2);
								Trigger.StopAnimation(player2);
							}
						}
						catch (Exception ex2)
						{
							Log.Write("hanshakeTarget Task #1 Exception: " + ex2.ToString());
						}
					}, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 189);
				}, isnapitask: true, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 189);
			}
			if (sessionData2.AntiAnimDown)
			{
				return;
			}
			Main.OnAntiAnim(extPlayer);
			Trigger.PlayAnimation(extPlayer, "mp_ped_interaction", "handshake_guy_a", 39);
			int targetId = extPlayer.Value;
			int targetGen = extPlayer.SessionData?.SessionGeneration ?? 0;
			bool targetRequireGen = extPlayer.SessionData != null;
			Timers.StartOnce(4500, () =>
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(targetId, targetGen, targetRequireGen, out ExtPlayer player2) && player2.IsCharacterData())
						{
							Main.OffAntiAnim(player2);
							Trigger.StopAnimation(player2);
						}
					}
					catch (Exception ex2)
					{
						Log.Write("hanshakeTarget Task #2 Exception: " + ex2.ToString());
					}
				}, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 213);
			}, isnapitask: true, "Handshake", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 213);
		}
		catch (Exception ex)
		{
			Log.Write("hanshakeTarget Exception: " + ex.ToString());
		}
	}

	public static void ClearFriends(ExtPlayer? player, string oldName, string? newName = null)
	{
		try
		{
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				_ = 3;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					if (newName != null)
					{
						await db.Friends.Where((Friends v) => v.First == oldName).Set((Friends v) => v.First, newName).UpdateAsync();
						await db.Friends.Where((Friends v) => v.Second == oldName).Set((Friends v) => v.Second, newName).UpdateAsync();
					}
					else
					{
						await db.Friends.Where((Friends v) => v.First == oldName || v.Second == oldName).DeleteAsync();
					}
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ClearFriends", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Friend\\Repository.cs", 239) != TaskQueueAdmitResult.Accepted)
			{
				Log.Write("Repository admit rejected");
			}
			ClearFriendsForPlayer(oldName, newName);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.Friends = new Dictionary<string, bool>();
				ClientEvents.setFriendList(player, true, characterData.Friends);
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearFriends Exception: " + ex.ToString());
		}
	}

	internal static async Task RenameFriendsInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, string oldName, string newName, CancellationToken cancellationToken)
	{
		await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, cancellationToken, "friends").ConfigureAwait(continueOnCapturedContext: false);
		await using MySqlCommand command = new MySqlCommand("UPDATE friends SET `first`=IF(`first`=@old,@new,`first`),`second`=IF(`second`=@old,@new,`second`) WHERE `first`=@old OR `second`=@old", connection, transaction);
		command.Parameters.AddWithValue("@old", oldName);
		command.Parameters.AddWithValue("@new", newName);
		await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	internal static void ClearFriendsForPlayer(string oldName, string? newName)
	{
		try
		{
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && characterData.Friends.ContainsKey(oldName))
				{
					bool value = characterData.Friends[oldName];
					characterData.Friends.Remove(oldName);
					if (newName != null)
					{
						characterData.Friends[newName] = value;
					}
					ClientEvents.setFriendList(player, true, characterData.Friends);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ClearFriends Task #1 Exception: " + ex.ToString());
		}
	}
}
