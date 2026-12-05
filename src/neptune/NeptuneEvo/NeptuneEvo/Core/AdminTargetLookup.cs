using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal static class AdminTargetLookup
{
	internal static ExtPlayer? FindOnline(string name)
	{
		if (!Main.PlayerUUIDs.TryGetValue(name, out var value))
		{
			return null;
		}
		return FindOnline(value);
	}

	internal static ExtPlayer? FindOnline(int uuid)
	{
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
		if (playerByUUID != null && Main.SafeEntityExists(playerByUUID))
		{
			CharacterData? characterData = playerByUUID.GetCharacterData();
			if (characterData != null && characterData.UUID == uuid)
			{
				return playerByUUID;
			}
		}
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (Main.SafeEntityExists(player))
			{
				CharacterData? characterData2 = player.GetCharacterData();
				if (characterData2 != null && characterData2.UUID == uuid)
				{
					return player;
				}
			}
		}
		return null;
	}

	public static bool Prepare(ExtPlayer actor, string input, string command, Action<string> resume)
	{
		if (!CommandsAccess.CanUseCmd(actor, command))
		{
			return true;
		}
		string key = (input ?? "").Trim().Replace(' ', '_');
		if (Main.PlayerUUIDs.TryGetValue(key, out var value) && value > 0)
		{
			return false;
		}
		int? actorUuid = actor.GetCharacterData()?.UUID;
		int? generation = actor.GetSessionData()?.SessionGeneration;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			string name = null;
			string error = null;
			try
			{
				(error, name) = await ResolveAsync(key).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception arg)
			{
				new nLog("Core.AdminTargetLookup").Write($"Resolve failed: {arg}");
				error = "Ошибка поиска игрока. Попробуйте ещё раз.";
			}
			Trigger.SetMainTask(() =>
			{
				if (Main.SafeEntityExists(actor))
				{
					CharacterData? characterData = actor.GetCharacterData();
					if (!((characterData != null) ? (characterData.UUID != actorUuid) : actorUuid.HasValue))
					{
						SessionData? sessionData = actor.GetSessionData();
						if (!((sessionData != null) ? (sessionData.SessionGeneration != generation) : generation.HasValue))
						{
							if (error != null)
							{
								Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, error, 5000);
							}
							else if (name != null)
							{
								resume(name);
							}
						}
					}
				}
			}, "Prepare", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminTargetLookup.cs", 50);
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Prepare", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\AdminTargetLookup.cs", 40) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(actor, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
		return true;
	}

	internal static async Task<(string? Error, string? Name)> ResolveAsync(string input)
	{
		bool flag = int.TryParse(input.StartsWith("uuid:", StringComparison.OrdinalIgnoreCase) ? input.Substring(5) : input, out var result) && result > 0;
		using MySqlCommand cmd = new MySqlCommand(flag ? "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE `uuid`=@uuid LIMIT 2" : "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE LOWER(CONCAT(`firstname`,'_',`lastname`))=LOWER(@name) LIMIT 2");
		cmd.Parameters.AddWithValue("@uuid", result);
		cmd.Parameters.AddWithValue("@name", input);
		using DataTable exact = MySQL.QueryRead(cmd);
		if (exact == null)
		{
			throw new InvalidOperationException("Character lookup unavailable");
		}
		DataTable rows = exact;
		DataTable fallback = null;
		try
		{
			if (rows.Rows.Count == 0 && !flag)
			{
				cmd.CommandText = "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE LOWER(`admin_nick`)=LOWER(@name) LIMIT 2";
				fallback = MySQL.QueryRead(cmd);
				if (fallback == null)
				{
					throw new InvalidOperationException("Account lookup unavailable");
				}
				rows = fallback;
				if (rows.Rows.Count == 0 && !input.Contains("_"))
				{
					fallback.Dispose();
					cmd.CommandText = "SELECT `uuid`,`firstname`,`lastname` FROM `characters` WHERE LOWER(`firstname`)=LOWER(@name) LIMIT 2";
					fallback = MySQL.QueryRead(cmd);
					if (fallback == null)
					{
						throw new InvalidOperationException("Name lookup unavailable");
					}
					rows = fallback;
				}
			}
			if (rows.Rows.Count == 0 && !flag)
			{
				long num = await AccountIds.ResolveByLoginAsync(input).ConfigureAwait(continueOnCapturedContext: false);
				if (num > 0)
				{
					fallback?.Dispose();
					cmd.CommandText = "SELECT c.`uuid`,c.`firstname`,c.`lastname` FROM `characters` c JOIN `accounts` a ON c.`uuid` IN (a.`character1`,a.`character2`,a.`character3`) WHERE a.`id`=@account LIMIT 2";
					cmd.Parameters.AddWithValue("@account", num);
					fallback = MySQL.QueryRead(cmd);
					if (fallback == null)
					{
						throw new InvalidOperationException("Account character lookup unavailable");
					}
					rows = fallback;
				}
			}
			if (rows.Rows.Count == 0)
			{
				return (Error: "Персонаж не найден. Укажите UUID или Имя_Фамилия. Для аккаунта без персонажа используйте /banlogin или /unbanlogin.", Name: null);
			}
			if (rows.Rows.Count > 1)
			{
				return (Error: "Найдено несколько персонажей. Укажите UUID или полное Имя_Фамилия.", Name: null);
			}
			result = Convert.ToInt32(rows.Rows[0]["uuid"]);
			string text = string.Format("{0}_{1}", rows.Rows[0]["firstname"], rows.Rows[0]["lastname"]);
			Main.PlayerNames.TryAdd(result, text);
			Main.PlayerUUIDs[text] = result;
			return (Error: null, Name: text);
		}
		finally
		{
			fallback?.Dispose();
		}
	}
}
