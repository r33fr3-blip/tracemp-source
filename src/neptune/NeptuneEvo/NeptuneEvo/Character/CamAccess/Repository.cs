using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Character.CamAccess;

public static class Repository
{
	public static bool CanUse(ExtPlayer player)
	{
		return (player?.GetCharacterData())?.CamAccess ?? false;
	}

	public static async Task<bool> GrantAsync(int uuid, bool value = true)
	{
		if (uuid <= 0)
		{
			return false;
		}
		bool result;
		await using (ServerBD db = ServerDb.OpenMain())
		{
			bool flag = await db.Characters.Where((Characters c) => c.Uuid == uuid).Set((Characters c) => c.CamAccess, value ? ((sbyte)1) : ((sbyte)0)).UpdateAsync() > 0;
			if (!flag)
			{
				flag = await LinqToDBAsyncCompatibility.AnyAsync(db.Characters, (Characters c) => c.Uuid == uuid);
			}
			bool flag2 = flag;
			if (flag2)
			{
				Trigger.SetMainTask(() =>
				{
					try
					{
						ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
						if (!(playerByUUID == null))
						{
							CharacterData characterData = playerByUUID.GetCharacterData();
							if (characterData != null && characterData.UUID == uuid)
							{
								characterData.CamAccess = value;
								EventPrivilegedAccess.SyncClient(playerByUUID);
							}
						}
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, "GrantAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\CamAccess\\Repository.cs", 36);
			}
			result = flag2;
		}
		return result;
	}

	public static void GrantOnline(ExtPlayer target, bool value = true)
	{
		if (target == null)
		{
			return;
		}
		CharacterData characterData = target.GetCharacterData();
		if (characterData != null)
		{
			characterData.CamAccess = value;
			EventPrivilegedAccess.SyncClient(target);
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				try
				{
					await GrantAsync(characterData.UUID, value);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GrantOnline", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\CamAccess\\Repository.cs", 66) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(target, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	public static void RevokeOnline(ExtPlayer target)
	{
		GrantOnline(target, value: false);
	}

	public static async Task<bool> RevokeAsync(int uuid)
	{
		return await GrantAsync(uuid, value: false);
	}
}
