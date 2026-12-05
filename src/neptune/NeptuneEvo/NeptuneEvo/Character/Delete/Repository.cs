using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.Sim;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Character.Delete;

internal class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Delete.Repository");

	public static async Task IsDeleteCharacter(ExtPlayer player, int slot)
	{
		_ = 3;
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден. Войдите ещё раз.", 3000);
				return;
			}
			int uuid = accountData.Chars[slot];
			if (uuid == -1 || uuid == -2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этом слоте нет персонажа.", 3000);
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			var anon = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Characters
				select new { v.Uuid, v.Lvl, v.IsDelete, v.Demorgan, v.Warns } into v
				where v.Uuid == uuid
				select v);
			if (anon == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.RecoveryCantFind) + " [4]", 3000);
				return;
			}
			if (anon.IsDelete)
			{
				await CancelDeleteCharacter(db, player, slot).ConfigureAwait(continueOnCapturedContext: false);
				return;
			}
			if (anon.Demorgan != 0 || anon.Warns != 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DeleteError), 3000);
				return;
			}
			await DeleteCharacter(db, player, slot).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Log.Write("DeleteCharacter Exception: " + ex.ToString());
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось удалить персонажа. Попробуйте ещё раз.", 3000);
		}
	}

	public static async Task DeleteCharacter(ServerBD db, ExtPlayer player, int slot)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден. Войдите ещё раз.", 3000);
				return;
			}
			int uuid = accountData.Chars[slot];
			if (uuid == -1 || uuid == -2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этом слоте нет персонажа.", 3000);
				return;
			}
			if (await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds v) => v.Uuid == uuid && v.Until > ServerTime.NowMsk))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DeleteError), 3000);
				return;
			}
			DateTime dellData = DateTime.Now.AddMinutes(4319.0);
			if (await EconomyWriteCoordinator.RunAsync(new string[2]
			{
				"character-delete:" + uuid,
				EconomyWriteCoordinator.Character(uuid)
			}, () => db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Characters c) => c.IsDelete, value: true).Set((Characters c) => c.DeleteData, dellData)
				.UpdateAsync(SqlExecutionScope.CurrentToken), 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 0)
			{
				throw new InvalidOperationException("Character is missing");
			}
			ClientEvents.client_character_delete(player, slot, EventJson.Of(dellData));
		}
		catch (Exception ex)
		{
			Log.Write("DeleteCharacter Exception: " + ex.ToString());
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось удалить персонажа. Попробуйте ещё раз.", 3000);
		}
	}

	public static async Task CancelDeleteCharacter(ServerBD db, ExtPlayer player, int slot)
	{
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Аккаунт не найден. Войдите ещё раз.", 3000);
				return;
			}
			int uuid = accountData.Chars[slot];
			if (uuid == -1 || uuid == -2)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "В этом слоте нет персонажа.", 3000);
				return;
			}
			if (await EconomyWriteCoordinator.RunAsync(new string[2]
			{
				"character-delete:" + uuid,
				EconomyWriteCoordinator.Character(uuid)
			}, () => db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Characters c) => c.IsDelete, value: false).UpdateAsync(SqlExecutionScope.CurrentToken), 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 0)
			{
				throw new InvalidOperationException("Character deletion already completed");
			}
			ClientEvents.client_character_canceldelete(player, slot);
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.DeleteCancel), 10000);
		}
		catch (Exception ex)
		{
			Log.Write("CancelDeleteCharacter Exception: " + ex.ToString());
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось отменить удаление. Попробуйте ещё раз.", 3000);
		}
	}

	public static async Task DeleteCharacters(ServerBD db)
	{
		try
		{
			var chars = await LinqToDBAsyncCompatibility.ToListAsync((from v in db.Characters
				select new { v.Uuid, v.Firstname, v.Lastname, v.IsDelete, v.DeleteData, v.Lvl, v.Sim, v.Bank, v.Demorgan, v.Warns } into c
				where c.IsDelete == true && c.DeleteData < DateTime.Now
				orderby c.DeleteData
				select c).Take(16), SqlExecutionScope.CurrentToken);
			List<int> charsUUID = new List<int>();
			foreach (var item in chars)
			{
				charsUUID.Add(item.Uuid);
			}
			var list = await LinqToDBAsyncCompatibility.ToListAsync(from b in db.Banned
				select new { b.Uuid } into v
				where v.Uuid.In(charsUUID)
				select v, SqlExecutionScope.CurrentToken);
			List<int> bansUUID = new List<int>();
			foreach (var item2 in list)
			{
				bansUUID.Add(item2.Uuid);
			}
			await db.Characters.Where((Characters c) => c.Uuid.In(bansUUID)).Set((Characters c) => c.IsDelete, value: false).UpdateAsync(SqlExecutionScope.CurrentToken);
			foreach (var charData in chars)
			{
				if (bansUUID.Contains(charData.Uuid))
				{
					continue;
				}
				await EconomyWriteCoordinator.RunAsync(new string[1] { "character-delete:" + charData.Uuid }, async () =>
				{
					if (await LinqToDBAsyncCompatibility.AnyAsync(db.Characters, (Characters c) => c.Uuid == charData.Uuid && c.IsDelete && c.DeleteData < DateTime.Now, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) && !(await LinqToDBAsyncCompatibility.AnyAsync(db.Banned, (Banneds c) => c.Uuid == charData.Uuid, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false)))
					{
						var vehicles = await LinqToDBAsyncCompatibility.ToListAsync(from v in db.Vehicles
							where v.OwnerUuid == charData.Uuid
							select new { v.AutoId, v.Number, v.Model }, SqlExecutionScope.CurrentToken);
						if (vehicles.Count > 0)
						{
							foreach (var item3 in vehicles)
							{
								await VehicleManager.RemoveOwnedAsync(new VehicleDeleteRequest
								{
									SqlId = item3.AutoId,
									Number = item3.Number,
									Model = item3.Model,
									OwnerUuid = charData.Uuid
								}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
							}
							Log.Write($"DeleteCharacters uuid={charData.Uuid} removed {vehicles.Count} vehicles from DB");
						}
						await db.Customization.Where((Customizations c) => c.Uuid == charData.Uuid).DeleteAsync(SqlExecutionScope.CurrentToken);
						await NeptuneEvo.Chars.Repository.RemoveAllAsync($"char_{charData.Uuid}").ConfigureAwait(continueOnCapturedContext: false);
						if (await LinqToDBAsyncCompatibility.AnyAsync(db.ItemsData, (ItemsData item) => item.DataId == "char_" + charData.Uuid, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							throw new InvalidOperationException("Character inventory purge is incomplete");
						}
						long deleteAid = await AccountIds.ResolveByUuidAsync(charData.Uuid).ConfigureAwait(continueOnCapturedContext: false);
						string login = (await Main.GetLoginFromUUIDAsync(charData.Uuid).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
						if (await CompleteDeleteSqlAsync(MySQL.GetMainConnectionString(), charData.Uuid, async (int currentSim, CancellationToken token) =>
						{
							await Trigger.RunOnMainThreadAsync(() =>
							{
								BusinessManager.changeOwner(charData.Firstname + "_" + charData.Lastname, "Государство");
								Main.UnregisterPersonalBank(charData.Uuid);
								Bank.Remove(charData.Bank.GetValueOrDefault());
								foreach (string item4 in VehicleManager.GetVehiclesCarAndAirNumberToPlayer(charData.Uuid))
								{
									VehicleManager.Remove(item4);
								}
								if (VehicleManager.GetVehiclesCarAndAirNumberToPlayer(charData.Uuid).Count > 0)
								{
									throw new InvalidOperationException("Character vehicle cleanup is still pending");
								}
								foreach (House house in HouseManager.Houses)
								{
									if (house.Roommates.Remove(charData.Uuid))
									{
										house.IsSave = true;
									}
								}
								GameLog.CharacterDelete(charData.Firstname + "_" + charData.Lastname, charData.Uuid, (deleteAid > 0) ? new long?(deleteAid) : ((long?)null), charData.Bank.GetValueOrDefault());
								Main.TryRemoveUuid(charData.Uuid);
								Main.PlayerNames.TryRemove(charData.Uuid, out string _);
								Main.PlayerUUIDs.TryRemove(charData.Firstname + "_" + charData.Lastname, out var _);
								int num = Convert.ToInt32(charData.Sim);
								if (num > 0)
								{
									NeptuneEvo.Players.Phone.Sim.Repository.RemoveAssignment(num, charData.Uuid);
								}
								if (currentSim > 0 && currentSim != num)
								{
									NeptuneEvo.Players.Phone.Sim.Repository.RemoveAssignment(currentSim, charData.Uuid);
								}
							}, token, "DeleteCharacters", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Delete\\Repository.cs", 268).ConfigureAwait(continueOnCapturedContext: false);
						}, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false))
						{
							using (CancellationTokenSource deliveryBudget = new CancellationTokenSource(TimeSpan.FromSeconds(5.0)))
							{
								await Trigger.RunOnMainThreadAsync(() =>
								{
									ExtPlayer playerToLogin = NeptuneEvo.Accounts.Repository.GetPlayerToLogin(login);
									int num = -1;
									if (playerToLogin != null)
									{
										AccountData accountData = playerToLogin.GetAccountData();
										if (accountData != null)
										{
											num = accountData.Chars.FindIndex((int c) => c == charData.Uuid);
											if (num != -1)
											{
												accountData.Chars[num] = -1;
												ClientEvents.client_character_deleteSuccess(playerToLogin, num);
											}
											GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? "", accountData.IP ?? "", accountData.SocialClub ?? "", "Удаление персонажа " + charData.Firstname + "_" + charData.Lastname);
											Notify.Send(playerToLogin, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CharDeleted, charData.Firstname, charData.Lastname), 3000);
										}
									}
									if (!string.IsNullOrEmpty(login))
									{
										if (!Main.Usernames.TryGetValue(login, out List<int> value) || value == null)
										{
											Main.TryGetUsernames(login, out value);
										}
										if (value != null)
										{
											num = value.FindIndex((int c) => c == charData.Uuid);
											if (num != -1)
											{
												value[num] = -1;
												Main.Usernames[login] = value;
											}
										}
									}
								}, deliveryBudget.Token, "DeleteCharacters", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Delete\\Repository.cs", 304).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
					}
				}, 5000, SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteCharacters Exception: " + ex.ToString());
		}
	}

	private static Task<bool> CompleteDeleteSqlAsync(string connectionString, int uuid, Func<int, CancellationToken, Task> cleanup, CancellationToken ct)
	{
		return EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 15000);
			CancellationToken token = budget.Token;
			using (SqlExecutionScope.Enter(token))
			{
				bool result;
				await using (MySqlConnection connection = new MySqlConnection(connectionString))
				{
					await connection.OpenAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					await SqlTransactionTables.RequireInnoDbAsync(connection, token, "characters", "accounts").ConfigureAwait(continueOnCapturedContext: false);
					bool flag2;
					await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(continueOnCapturedContext: false))
					{
						using (MySqlCommand accountLock = new MySqlCommand("SELECT `character1`,`character2`,`character3` FROM `accounts` WHERE `character1`=@uuid OR `character2`=@uuid OR `character3`=@uuid FOR UPDATE", connection, transaction))
						{
							accountLock.Parameters.AddWithValue("@uuid", uuid);
							await using MySqlDataReader reader = await accountLock.ExecuteReaderAsync(token).ConfigureAwait(continueOnCapturedContext: false);
							while (await reader.ReadAsync(token).ConfigureAwait(continueOnCapturedContext: false))
							{
							}
						}
						DateTime now = DateTime.Now;
						int sim = -1;
						using (MySqlCommand accountLock = new MySqlCommand("SELECT `sim` FROM `characters` WHERE `uuid`=@uuid AND `isDelete`=1 AND `DeleteData`<@now FOR UPDATE", connection, transaction))
						{
							accountLock.Parameters.AddWithValue("@uuid", uuid);
							accountLock.Parameters.AddWithValue("@now", now);
							bool flag;
							await using (MySqlDataReader reader = await accountLock.ExecuteReaderAsync(token).ConfigureAwait(continueOnCapturedContext: false))
							{
								if (!(await reader.ReadAsync(token).ConfigureAwait(continueOnCapturedContext: false)))
								{
									flag = false;
									goto IL_0703;
								}
								if (!reader.IsDBNull(0))
								{
									sim = reader.GetInt32(0);
								}
							}
							goto end_IL_04e2;
							IL_0703:
							flag2 = flag;
							goto end_IL_027e;
							end_IL_04e2:;
						}
						await cleanup(sim, token).ConfigureAwait(continueOnCapturedContext: false);
						using (MySqlCommand accountLock = new MySqlCommand("UPDATE `accounts` SET `character1`=IF(`character1`=@uuid,-1,`character1`), `character2`=IF(`character2`=@uuid,-1,`character2`), `character3`=IF(`character3`=@uuid,-1,`character3`) WHERE `character1`=@uuid OR `character2`=@uuid OR `character3`=@uuid", connection, transaction))
						{
							accountLock.Parameters.AddWithValue("@uuid", uuid);
							await accountLock.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
						}
						using (MySqlCommand accountLock = new MySqlCommand("DELETE FROM `characters` WHERE `uuid`=@uuid", connection, transaction))
						{
							accountLock.Parameters.AddWithValue("@uuid", uuid);
							await accountLock.ExecuteNonQueryAsync(token).ConfigureAwait(continueOnCapturedContext: false);
						}
						token.ThrowIfCancellationRequested();
						await transaction.CommitAsync(token).ConfigureAwait(continueOnCapturedContext: false);
						flag2 = true;
						end_IL_027e:;
					}
					result = flag2;
				}
				return result;
			}
		}, 5000, ct);
	}
}
