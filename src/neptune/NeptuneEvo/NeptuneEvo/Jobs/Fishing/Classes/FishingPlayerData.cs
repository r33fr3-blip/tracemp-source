using System;
using System.Threading;
using MySqlConnector;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs.Fishing.Data;
using Redage.SDK;

namespace NeptuneEvo.Jobs.Fishing.Classes;

public class FishingPlayerData
{
	private static readonly nLog Log = new nLog("FishingPlayerData");

	private long _saveVersion;

	public int LVL { get; set; } = 1;

	public int Progress { get; set; }

	public int Total { get; set; }

	public void AddProgress(ExtPlayer player)
	{
		try
		{
			if (player.GetCharacterData() == null)
			{
				return;
			}
			if (Config.EXP_LVL_DATA.TryGetValue(LVL, out var value))
			{
				Progress++;
				if (Progress >= value)
				{
					LVL++;
					Progress = 0;
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Поздравляем с повышением уровня рыболова - {LVL}!", 3000);
				}
				else
				{
					Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"До достижения следующего уровня рыболова осталось выловить {value - Progress} рыб", 5555);
				}
			}
			Total++;
			Save(player);
		}
		catch (Exception ex)
		{
			Log.Write("AddProgress: " + ex.ToString());
		}
	}

	public void Save(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			int lvl = LVL;
			int progress = Progress;
			int total = Total;
			int uuid = characterData.UUID;
			long version = Interlocked.Increment(ref _saveVersion);
			DurableWorkRegistry.Enqueue($"fishing:{uuid}:{version}", async (CancellationToken ct) => await EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Character(uuid) }, async () =>
			{
				if (version != Volatile.Read(in _saveVersion))
				{
					return true;
				}
				using MySqlCommand cmd = new MySqlCommand("UPDATE `fishing_job` SET `lvl`=@lvl, `progress`=@progress, `total`=@total WHERE `uuid`=@uuid");
				cmd.Parameters.AddWithValue("@lvl", lvl);
				cmd.Parameters.AddWithValue("@progress", progress);
				cmd.Parameters.AddWithValue("@total", total);
				cmd.Parameters.AddWithValue("@uuid", uuid);
				await MySQL.ExecuteAsync(cmd, ct).ConfigureAwait(continueOnCapturedContext: false);
				return true;
			}, 5000, ct).ConfigureAwait(continueOnCapturedContext: false));
		}
		catch (Exception ex)
		{
			Log.Write("Save: " + ex.ToString());
		}
	}
}
