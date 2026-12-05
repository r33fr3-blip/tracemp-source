using System;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character.Config.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Character.Config;

internal class Repository
{
	private static readonly nLog Log = new nLog("Core.Character.Config");

	public static async Task<ChatData> Load(ServerBD db, int uuid)
	{
		try
		{
			Chatcfgs chatcfgs = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Chatcfg.Where((Chatcfgs v) => v.Uuid == uuid));
			if (chatcfgs != null)
			{
				if (string.IsNullOrWhiteSpace(chatcfgs.Setting))
				{
					return new ChatData();
				}
				ChatData? obj = JsonConvert.DeserializeObject<ChatData>(chatcfgs.Setting) ?? new ChatData();
				obj.NormalizeVoiceVolumes();
				return obj;
			}
			await db.ExecuteAsync("INSERT IGNORE INTO `chatcfg` (`uuid`,`setting`) VALUES (@uuid, @setting)", new
			{
				uuid = uuid,
				setting = JsonConvert.SerializeObject(new ChatData())
			});
		}
		catch (Exception ex)
		{
			Log.Write("ConfigLoad Exception: " + ex.ToString());
		}
		return new ChatData();
	}

	public static void Init(ExtPlayer player, ChatData chatData)
	{
		try
		{
			if (chatData != null)
			{
				chatData.NormalizeVoiceVolumes();
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					ClientEvents.loadChatConfig(player, EventJson.Of(EventJson.From<LoadChatConfigA0Payload>(chatData)));
					sessionData.isDeaf = chatData.Deaf;
					sessionData.Punishments = chatData.APunishments;
					sessionData.HitPoint = chatData.hitPoint;
					sessionData.HitmarkerSound = chatData.hitmarkerSound;
					player.SetSharedData("FacialClipset", chatData.FacialEmotion);
					player.SetSharedData("WalkStyle", chatData.WalkStyle);
					player.SetSharedData("isDeaf", chatData.Deaf);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("StartWork Exception: " + ex.ToString());
		}
	}

	public static void Update(ExtPlayer player, string data)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData != null)
			{
				CharacterData characterData = player.GetCharacterData();
				if (characterData != null && !string.IsNullOrWhiteSpace(data))
				{
					JObject jObject = JObject.FromObject(characterData.ChatData ?? new ChatData());
					jObject.Merge(JObject.Parse(data), new JsonMergeSettings
					{
						MergeArrayHandling = MergeArrayHandling.Replace,
						MergeNullValueHandling = MergeNullValueHandling.Ignore
					});
					characterData.ChatData = jObject.ToObject<ChatData>() ?? new ChatData();
					characterData.ChatData.NormalizeVoiceVolumes();
					player.SetSharedData("FacialClipset", characterData.ChatData.FacialEmotion);
					player.SetSharedData("WalkStyle", characterData.ChatData.WalkStyle);
					player.SetSharedData("isDeaf", characterData.ChatData.Deaf);
					sessionData.isDeaf = characterData.ChatData.Deaf;
					sessionData.Punishments = characterData.ChatData.APunishments;
					sessionData.HitPoint = characterData.ChatData.hitPoint;
					sessionData.HitmarkerSound = characterData.ChatData.hitmarkerSound;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Update Exception: " + ex.ToString());
		}
	}

	public static async Task Save(ServerBD db, ExtPlayer player, int uuid)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (characterData.ChatData == null)
				{
					characterData.ChatData = new ChatData();
				}
				characterData.ChatData.NormalizeVoiceVolumes();
				await Save(db, uuid, CaptureSaveSnapshot(characterData.ChatData));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Save Exception: " + ex.ToString());
		}
	}

	public static ChatConfigSaveSnapshot CaptureSaveSnapshot(ChatData? chatData)
	{
		if (chatData == null)
		{
			chatData = new ChatData();
		}
		chatData.NormalizeVoiceVolumes();
		return new ChatConfigSaveSnapshot
		{
			Setting = JsonConvert.SerializeObject(chatData)
		};
	}

	public static async Task Save(ServerBD db, int uuid, ChatConfigSaveSnapshot snapshot)
	{
		try
		{
			if (snapshot == null || await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Chatcfg.Where((Chatcfgs v) => v.Uuid == uuid).Set((Chatcfgs v) => v.Setting, snapshot.Setting)) > 0 || await LinqToDBAsyncCompatibility.AnyAsync(db.Chatcfg, (Chatcfgs v) => v.Uuid == uuid))
			{
				return;
			}
			int num = 0;
			try
			{
				await db.InsertAsync(new Chatcfgs
				{
					Uuid = uuid,
					Setting = snapshot.Setting
				}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
			}
			catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
			{
				num = 1;
			}
			if (num == 1)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Chatcfg.Where((Chatcfgs v) => v.Uuid == uuid).Set((Chatcfgs v) => v.Setting, snapshot.Setting));
			}
		}
		catch (Exception ex2)
		{
			Log.Write("Save Exception: " + ex2.ToString());
			throw;
		}
	}
}
