using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Localization;
using MySqlConnector;
using NeptuneEvo.Character.Friend;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Events;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Character.Change;

public class Repository
{
	private sealed class NameChangeReceipt
	{
		public string Id = "";

		public int Uuid;

		public string OldName = "";

		public string NewName = "";

		public string Key => "character:name:" + Id;

		public string ProjectionKey => "character:name:projection:" + Id;
	}

	private static readonly nLog Log = new nLog("Core.Character");

	private const int MinNamePartLength = 3;

	private const int MaxNamePartLength = 24;

	private static readonly Regex NamePartRegex = new Regex("^[a-z]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static bool TryValidateChangeName(string rawName, string currentName, out string? normalizedName, out string? errorMessage)
	{
		normalizedName = null;
		errorMessage = null;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			errorMessage = "Имя не может быть пустым!";
			return false;
		}
		rawName = Main.BlockSymbols(Main.RainbowExploit(rawName.Trim()));
		if (!rawName.Contains('_') || rawName.Contains(' '))
		{
			errorMessage = "Неверный ввод нового имени, отсутствует нужный символ!";
			return false;
		}
		string[] array = rawName.Split('_');
		if (array.Length != 2)
		{
			errorMessage = "Неверный формат имени. Используйте формат: Имя_Фамилия";
			return false;
		}
		string text = array[0].Trim();
		string text2 = array[1].Trim();
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2))
		{
			errorMessage = "Имя и фамилия не могут быть пустыми!";
			return false;
		}
		if (text.Length < 3 || text2.Length < 3)
		{
			errorMessage = "Слишком маленькое имя или фамилия!";
			return false;
		}
		if (text.Length > 24 || text2.Length > 24)
		{
			errorMessage = "Слишком длинное имя или фамилия!";
			return false;
		}
		if (!NamePartRegex.IsMatch(text))
		{
			errorMessage = "Неверный ввод нового имени!";
			return false;
		}
		if (!NamePartRegex.IsMatch(text2))
		{
			errorMessage = "Неверный ввод новой фамилии!";
			return false;
		}
		normalizedName = text + "_" + text2;
		if (!string.IsNullOrEmpty(currentName) && string.Equals(normalizedName, currentName, StringComparison.OrdinalIgnoreCase))
		{
			errorMessage = "Новое имя совпадает с текущим!";
			return false;
		}
		if (Main.PlayerUUIDs.ContainsKey(normalizedName))
		{
			errorMessage = LangFunc.GetText(LangType.Ru, DataName.NameExists);
			return false;
		}
		return true;
	}

	public static void RegisterNameEffects()
	{
		EconomyEffects.Register("character:name:projection:", ProjectNameAsync);
	}

	public static async Task<(bool Committed, bool OutcomeKnown)> ChangeNameAsync(int uuid, string oldName, string newName, CancellationToken ct, Func<bool>? sourceGuard = null)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			return await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
			{
				string text = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (sourceGuard != null && !sourceGuard())
					{
						return (string)null;
					}
					string normalizedName;
					string errorMessage;
					return (!TryValidateChangeName(newName, oldName, out normalizedName, out errorMessage)) ? null : normalizedName;
				}, ct, "ChangeNameAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Change\\Repository.cs", 111).ConfigureAwait(continueOnCapturedContext: false);
				if (text == null)
				{
					return (false, true);
				}
				NameChangeReceipt receipt = new NameChangeReceipt
				{
					Id = Guid.NewGuid().ToString("N"),
					Uuid = uuid,
					OldName = oldName,
					NewName = text
				};
				(bool Committed, bool OutcomeKnown) outcome = await RenameSqlAsync(MySQL.GetMainConnectionString(), uuid, oldName, text, receipt.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
				if (outcome.Committed)
				{
					try
					{
						await ProjectNameHeldAsync(receipt, ct).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (Exception ex)
					{
						Log.Write($"Character name projection pending uuid={uuid}: {ex.GetType().Name}");
					}
				}
				return ((bool, bool))outcome;
			}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task ProjectNameAsync(string? json)
	{
		NameChangeReceipt receipt = JsonConvert.DeserializeObject<NameChangeReceipt>(json ?? "") ?? throw new ArgumentException("Character name projection missing");
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(receipt.Uuid) }, () => ProjectNameHeldAsync(receipt, budget.Token), 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task ProjectNameHeldAsync(NameChangeReceipt receipt, CancellationToken ct)
	{
		using MySqlCommand read = new MySqlCommand("SELECT CONCAT(firstname,'_',lastname),COALESCE(WeddingUUID,0) FROM characters WHERE uuid=@uuid");
		read.Parameters.AddWithValue("@uuid", receipt.Uuid);
		using DataTable rows = await MySQL.ReadAsync(read, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (rows.Rows.Count != 1)
		{
			throw new InvalidOperationException("Character name projection recipient missing");
		}
		string name = Convert.ToString(rows.Rows[0][0]) ?? "";
		if (!RegexName(name))
		{
			throw new InvalidOperationException("Character name projection invalid");
		}
		int weddingUuid = Convert.ToInt32(rows.Rows[0][1]);
		await Trigger.RunOnMainThreadAsync(() =>
		{
			ApplyCommittedName(receipt.Uuid, name, receipt.OldName, weddingUuid);
		}, ct, "ProjectNameHeldAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Change\\Repository.cs", 149).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void ApplyCommittedName(ExtPlayer player, string newName, string sourceName, int weddingUuid = 0)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Name projection requires Main");
		}
		CharacterData characterData = player.GetCharacterData() ?? throw new InvalidOperationException("Name recipient missing");
		string name = (player.GetSessionData() ?? throw new InvalidOperationException("Name session missing")).Name;
		string[] array = newName.Split('_');
		if (array.Length != 2)
		{
			throw new InvalidOperationException("Committed name invalid");
		}
		characterData.FirstName = array[0];
		characterData.LastName = array[1];
		player.Name = newName;
		player.SetName(newName);
		ApplyNameIdentity(characterData.UUID, newName, sourceName, name, weddingUuid);
		if (!string.Equals(name, newName, StringComparison.Ordinal))
		{
			LsNewsSystem.OnDisconnect(player);
			Airsoft.OnPlayerDisconnected(player);
			MafiaGame.OnPlayerDisconnected(player);
			Admin.RemoveQueue(player, "сменой ника");
			GameLog.Name(characterData.UUID, name, newName);
			GameLog.UpdateName(newName, characterData.UUID, player.Value);
		}
		PropertyOwnerHelper.UpdateDisplayOwnerCache(characterData.UUID, newName);
		PropertyOwnerHelper.RefreshOwnedPropertyBlips(player);
		NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(player);
	}

	internal static void ApplyCommittedName(int uuid, string newName, string oldName, int weddingUuid = 0)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if ((object)playerByUUID != null && playerByUUID.GetCharacterData()?.UUID == uuid)
		{
			SessionData? sessionData = playerByUUID.GetSessionData();
			if (sessionData != null && sessionData.IsConnect)
			{
				ApplyCommittedName(playerByUUID, newName, oldName, weddingUuid);
				return;
			}
		}
		string valueOrDefault = Main.PlayerNames.GetValueOrDefault(uuid);
		ApplyNameIdentity(uuid, newName, oldName, valueOrDefault, weddingUuid);
		PropertyOwnerHelper.UpdateDisplayOwnerCache(uuid, newName);
		if (valueOrDefault != newName)
		{
			GameLog.Name(uuid, oldName, newName);
			GameLog.UpdateName(newName, uuid, -1);
		}
	}

	private static void ApplyNameIdentity(int uuid, string newName, string oldName, string? visibleName, int weddingUuid)
	{
		bool num = !Main.PlayerUUIDs.TryGetValue(oldName, out var value) || value == uuid;
		bool flag = !string.IsNullOrEmpty(visibleName) && (!Main.PlayerUUIDs.TryGetValue(visibleName, out var value2) || value2 == uuid);
		Main.PlayerNames[uuid] = newName;
		((ICollection<KeyValuePair<string, int>>)Main.PlayerUUIDs).Remove(new KeyValuePair<string, int>(oldName, uuid));
		if (!string.IsNullOrEmpty(visibleName) && visibleName != newName)
		{
			((ICollection<KeyValuePair<string, int>>)Main.PlayerUUIDs).Remove(new KeyValuePair<string, int>(visibleName, uuid));
		}
		Main.PlayerUUIDs[newName] = uuid;
		OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(uuid);
		if (organizationMemberData != null)
		{
			organizationMemberData.Name = newName;
			organizationMemberData.IsSave = true;
		}
		FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(uuid);
		if (fractionMemberData != null)
		{
			fractionMemberData.Name = newName;
			fractionMemberData.IsSave = true;
		}
		ExtPlayer extPlayer = ((weddingUuid > 0 && weddingUuid != uuid) ? Main.GetPlayerByUUID(weddingUuid) : null);
		CharacterData characterData = (((object)extPlayer != null) ? extPlayer.GetCharacterData() : null);
		if (characterData != null && characterData.UUID == weddingUuid && characterData.WeddingUUID == uuid)
		{
			SessionData? sessionData = extPlayer.GetSessionData();
			if (sessionData != null && sessionData.IsConnect)
			{
				characterData.WeddingName = newName;
			}
		}
		if (num && oldName != newName)
		{
			NeptuneEvo.Character.Friend.Repository.ClearFriendsForPlayer(oldName, newName);
			HouseManager.UpdateOpenInterfaceOnRename(oldName, newName);
		}
		if (flag && visibleName != oldName && visibleName != newName)
		{
			NeptuneEvo.Character.Friend.Repository.ClearFriendsForPlayer(visibleName, newName);
			HouseManager.UpdateOpenInterfaceOnRename(visibleName, newName);
		}
	}

	public static async Task<(bool Committed, bool OutcomeKnown)> RenameSqlAsync(string connectionString, int uuid, string oldName, string newName, string operationId, CancellationToken ct)
	{
		if (uuid <= 0 || string.IsNullOrEmpty(oldName) || !Guid.TryParseExact(operationId, "N", out var _) || !RegexName(newName) || string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
		{
			throw new ArgumentException("Invalid character name change");
		}
		NameChangeReceipt receipt = new NameChangeReceipt
		{
			Id = operationId,
			Uuid = uuid,
			OldName = oldName,
			NewName = newName
		};
		string payload = JsonConvert.SerializeObject(receipt);
		string hash = EconomyOps.HashPayload(EconomyOps.NormalizePayloadJson(payload));
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
		ct = budget.Token;
		using (SqlExecutionScope.Enter(ct))
		{
			(bool Committed, bool OutcomeKnown) result2;
			await using (MySqlConnection connection = new MySqlConnection(connectionString))
			{
				await connection.OpenAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				(bool Committed, bool OutcomeKnown) tuple;
				await using (StorefrontPurchaseStore.UniqueLease lease = await StorefrontPurchaseStore.UniqueLease.AcquireNameAsync(connection, newName, ct).ConfigureAwait(continueOnCapturedContext: false))
				{
					if (lease == null)
					{
						tuple = (Committed: false, OutcomeKnown: true);
					}
					else
					{
						(bool Committed, bool OutcomeKnown) tuple3;
						await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct).ConfigureAwait(continueOnCapturedContext: false))
						{
							bool commitStarted = false;
							try
							{
								await SqlTransactionTables.RequireInnoDbAsync(connection, transaction, ct, "characters", "economy_ops", "economy_effects").ConfigureAwait(continueOnCapturedContext: false);
								bool recipientsLocked = await LockNameRecipientsAsync(connection, transaction, uuid, ct).ConfigureAwait(continueOnCapturedContext: false);
								(bool Committed, bool OutcomeKnown) tuple2;
								await using (MySqlCommand current = new MySqlCommand("SELECT CONCAT(firstname,'_',lastname) FROM characters WHERE uuid=@uuid FOR UPDATE", connection, transaction))
								{
									current.Parameters.AddWithValue("@uuid", uuid);
									string currentName = Convert.ToString(await current.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
									EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, receipt.Key).ConfigureAwait(continueOnCapturedContext: false);
									if (economyOpRow == null)
									{
										goto IL_076a;
									}
									if (!MatchesNameReceipt(economyOpRow, receipt, hash))
									{
										throw new InvalidOperationException("Character name receipt mismatch");
									}
									if (!EconomyOps.IsTerminalSuccess(economyOpRow.Status))
									{
										goto IL_076a;
									}
									await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
									tuple2 = (Committed: true, OutcomeKnown: true);
									goto end_IL_058e;
									IL_076a:
									if (!recipientsLocked || !string.Equals(currentName, oldName, StringComparison.Ordinal))
									{
										await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										tuple2 = (Committed: false, OutcomeKnown: true);
									}
									else if (!(await RenameInTransactionAsync(connection, transaction, uuid, oldName, newName, ct).ConfigureAwait(continueOnCapturedContext: false)))
									{
										await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
										tuple2 = (Committed: false, OutcomeKnown: true);
									}
									else
									{
										EconomyOpRow op = (await EconomyOps.EnsureInTransaction(connection, transaction, receipt.Key, "character", "rename", payload, uuid).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidOperationException("Character name receipt missing");
										if (!MatchesNameReceipt(op, receipt, hash))
										{
											throw new InvalidOperationException("Character name receipt mismatch");
										}
										await EconomyEffects.EnqueueInTransaction(connection, transaction, op.Id, "character", receipt.ProjectionKey, payload, receipt.Key).ConfigureAwait(continueOnCapturedContext: false);
										if (!(await EconomyOps.MarkStatusInTransaction(connection, transaction, op.Id, op.Status, "completed").ConfigureAwait(continueOnCapturedContext: false)))
										{
											throw new InvalidOperationException("Character name receipt completion failed");
										}
										ct.ThrowIfCancellationRequested();
										commitStarted = true;
										await transaction.CommitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
										tuple2 = (Committed: true, OutcomeKnown: true);
									}
									end_IL_058e:;
								}
								tuple3 = tuple2;
							}
							catch (Exception ex)
							{
								try
								{
									await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch
								{
								}
								if (!commitStarted)
								{
									throw;
								}
								try
								{
									tuple3 = await ConfirmNameReceiptAsync(connectionString, receipt, hash).ConfigureAwait(continueOnCapturedContext: false);
								}
								catch (Exception ex2)
								{
									Log.Write($"Character name confirmation pending uuid={uuid} operation={operationId}: {ex.GetType().Name}/{ex2.GetType().Name}");
									tuple3 = (Committed: false, OutcomeKnown: false);
								}
							}
						}
						tuple = tuple3;
					}
				}
				result2 = tuple;
			}
			return result2;
		}
	}

	internal static async Task<bool> LockNameRecipientsAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, CancellationToken ct)
	{
		bool result;
		await using (MySqlCommand read = new MySqlCommand("SELECT COALESCE(WeddingUUID,0) FROM characters WHERE uuid=@uuid", connection, transaction))
		{
			read.Parameters.AddWithValue("@uuid", uuid);
			object obj = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			if (obj == null || obj == DBNull.Value)
			{
				result = false;
			}
			else
			{
				int partnerUuid = Convert.ToInt32(obj);
				await using (MySqlCommand locked = new MySqlCommand("SELECT uuid FROM characters WHERE uuid IN (@uuid,@partner) ORDER BY uuid FOR UPDATE", connection, transaction))
				{
					locked.Parameters.AddWithValue("@uuid", uuid);
					locked.Parameters.AddWithValue("@partner", partnerUuid);
					await using MySqlDataReader rows = await locked.ExecuteReaderAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
					while (await rows.ReadAsync(ct).ConfigureAwait(continueOnCapturedContext: false))
					{
					}
				}
				object obj2 = await read.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
				result = obj2 != null && obj2 != DBNull.Value && Convert.ToInt32(obj2) == partnerUuid;
			}
		}
		return result;
	}

	internal static async Task<bool> RenameInTransactionAsync(MySqlConnection connection, MySqlTransaction transaction, int uuid, string oldName, string newName, CancellationToken ct)
	{
		if (uuid <= 0 || string.IsNullOrEmpty(oldName) || !RegexName(newName) || string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
		{
			throw new ArgumentException("Invalid character name change");
		}
		string[] parts = newName.Split('_');
		bool result;
		await using (MySqlCommand duplicate = new MySqlCommand("SELECT 1 FROM characters WHERE LOWER(firstname)=@first AND LOWER(lastname)=@last AND uuid<>@uuid LIMIT 1", connection, transaction))
		{
			duplicate.Parameters.AddWithValue("@first", parts[0].ToLowerInvariant());
			duplicate.Parameters.AddWithValue("@last", parts[1].ToLowerInvariant());
			duplicate.Parameters.AddWithValue("@uuid", uuid);
			if (await duplicate.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != null)
			{
				result = false;
			}
			else
			{
				bool flag;
				await using (MySqlCommand update = new MySqlCommand("UPDATE characters SET firstname=@first,lastname=@last WHERE uuid=@uuid AND BINARY CONCAT(firstname,'_',lastname)=BINARY @old", connection, transaction))
				{
					update.Parameters.AddWithValue("@first", parts[0]);
					update.Parameters.AddWithValue("@last", parts[1]);
					update.Parameters.AddWithValue("@uuid", uuid);
					update.Parameters.AddWithValue("@old", oldName);
					if (await update.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false) != 1)
					{
						flag = false;
					}
					else
					{
						await NeptuneEvo.Character.Friend.Repository.RenameFriendsInTransactionAsync(connection, transaction, oldName, newName, ct).ConfigureAwait(continueOnCapturedContext: false);
						bool flag2;
						await using (MySqlCommand readPartner = new MySqlCommand("SELECT COALESCE(WeddingUUID,0) FROM characters WHERE uuid=@uuid", connection, transaction))
						{
							readPartner.Parameters.AddWithValue("@uuid", uuid);
							int num = Convert.ToInt32(await readPartner.ExecuteScalarAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
							if (num > 0)
							{
								await using MySqlCommand spouse = new MySqlCommand("UPDATE characters SET WeddingName=@name WHERE uuid=@partner AND WeddingUUID=@uuid", connection, transaction);
								spouse.Parameters.AddWithValue("@uuid", uuid);
								spouse.Parameters.AddWithValue("@partner", num);
								spouse.Parameters.AddWithValue("@name", newName);
								await spouse.ExecuteNonQueryAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
							}
							flag2 = true;
						}
						flag = flag2;
					}
				}
				result = flag;
			}
		}
		return result;
	}

	private static bool RegexName(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			return Regex.IsMatch(name, "^[A-Za-z]{3,24}_[A-Za-z]{3,24}$");
		}
		return false;
	}

	private static bool MatchesNameReceipt(EconomyOpRow row, NameChangeReceipt receipt, string hash)
	{
		if (row.ActorUuid == receipt.Uuid && row.Domain == "character" && row.OpType == "rename")
		{
			return row.PayloadHash == hash;
		}
		return false;
	}

	private static async Task<(bool Committed, bool OutcomeKnown)> ConfirmNameReceiptAsync(string connectionString, NameChangeReceipt receipt, string hash)
	{
		using CancellationTokenSource budget = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		using (SqlExecutionScope.Enter(budget.Token))
		{
			(bool Committed, bool OutcomeKnown) result;
			await using (MySqlConnection connection = new MySqlConnection(connectionString))
			{
				await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				(bool Committed, bool OutcomeKnown) tuple2;
				await using (MySqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, budget.Token).ConfigureAwait(continueOnCapturedContext: false))
				{
					(bool Committed, bool OutcomeKnown) tuple;
					await using (MySqlCommand settle = new MySqlCommand("SELECT uuid FROM characters WHERE uuid=@uuid FOR UPDATE", connection, transaction))
					{
						settle.Parameters.AddWithValue("@uuid", receipt.Uuid);
						await settle.ExecuteScalarAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						EconomyOpRow economyOpRow = await EconomyOps.ReadByKeyForUpdateAsync(connection, transaction, receipt.Key).ConfigureAwait(continueOnCapturedContext: false);
						bool committed = economyOpRow != null && MatchesNameReceipt(economyOpRow, receipt, hash) && EconomyOps.IsTerminalSuccess(economyOpRow.Status);
						await transaction.RollbackAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						tuple = (Committed: committed, OutcomeKnown: true);
					}
					tuple2 = tuple;
				}
				result = tuple2;
			}
			return result;
		}
	}
}
