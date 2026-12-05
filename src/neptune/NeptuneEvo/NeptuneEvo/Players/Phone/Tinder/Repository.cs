using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.NewCasino;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Tinder.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Tinder;

public class Repository
{
	private static Dictionary<int, TinderData> List = new Dictionary<int, TinderData>();

	private static readonly SemaphoreSlim SaveGate = new SemaphoreSlim(1, 1);

	public static void Init()
	{
		DateTime now = DateTime.Now;
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			List<Phonetinders> list = serverBD.Phonetinder.ToList();
			int num = 0;
			foreach (Phonetinders item in list)
			{
				num++;
				int uuid = item.Uuid;
				string avatar = item.Avatar ?? "";
				string text = item.Text ?? "";
				sbyte valueOrDefault = item.Type.GetValueOrDefault();
				bool valueOrDefault2 = item.IsVisible == true;
				List<int> list2 = SafeDeserialize<List<int>>(item.Likes);
				List<int> list3 = SafeDeserialize<List<int>>(item.NoLikes);
				List.Add(uuid, new TinderData
				{
					Avatar = avatar,
					Text = text,
					Type = (TinderType)valueOrDefault,
					IsVisible = valueOrDefault2,
					Likes = (list2 ?? new List<int>()),
					NoLikes = (list3 ?? new List<int>())
				});
			}
			Console.WriteLine($"[{DateTime.Now - now}] Load Tinder ({num})");
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	private static T SafeDeserialize<T>(string json) where T : new()
	{
		try
		{
			if (string.IsNullOrEmpty(json))
			{
				return new T();
			}
			T val = JsonConvert.DeserializeObject<T>(json);
			return (val != null) ? val : new T();
		}
		catch
		{
			return new T();
		}
	}

	public static async Task Saves(ServerBD db)
	{
		CancellationToken cancellationToken = SqlExecutionScope.CurrentToken;
		await SaveGate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			int[] array = await Trigger.RunOnMainThreadAsync(() => (from t in List
				where t.Value.IsSave
				select t.Key).ToArray(), cancellationToken, "Saves", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Tinder\\Repository.cs", 100).ConfigureAwait(continueOnCapturedContext: false);
			List<Exception> failures = new List<Exception>();
			int[] array2 = array;
			foreach (int uuid in array2)
			{
				(TinderData Source, Phonetinders Row) snapshot = await Trigger.RunOnMainThreadAsync(() =>
				{
					if (!List.TryGetValue(uuid, out TinderData value) || !value.IsSave)
					{
						return ((TinderData Source, Phonetinders Row))(Source: null, Row: null);
					}
					Phonetinders item = new Phonetinders
					{
						Uuid = uuid,
						Avatar = value.Avatar,
						Text = value.Text,
						Type = (sbyte)value.Type,
						IsVisible = value.IsVisible,
						Likes = JsonConvert.SerializeObject(value.Likes),
						NoLikes = JsonConvert.SerializeObject(value.NoLikes)
					};
					value.IsSave = false;
					return (Source: value, Row: item);
				}, cancellationToken, "Saves", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Tinder\\Repository.cs", 104).ConfigureAwait(continueOnCapturedContext: false);
				if (snapshot.Row != null && snapshot.Source != null)
				{
					try
					{
						await db.InsertOrReplaceAsync(snapshot.Row, null, null, null, null, TableOptions.NotSet, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					}
					catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
					{
						snapshot.Source.IsSave = true;
						throw;
					}
					catch (Exception ex2)
					{
						snapshot.Source.IsSave = true;
						NeptuneEvo.Debugs.Repository.Exception(ex2, "phonetinder");
						failures.Add(ex2);
					}
				}
			}
			if (failures.Count > 0)
			{
				throw new AggregateException("Tinder profile persistence failed", failures);
			}
		}
		finally
		{
			SaveGate.Release();
		}
	}

	public static void Init(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!List.ContainsKey(characterData.UUID) || !Main.ServerSettings.IsJobTinder)
		{
			ClientEvents.client_phone_tinder_create(player);
			return;
		}
		TinderData tinderData = List[characterData.UUID];
		ClientphoneTinderInitA0Payload value = new ClientphoneTinderInitA0Payload
		{
			avatar = tinderData.Avatar,
			text = tinderData.Text,
			type = tinderData.Type,
			isVisible = tinderData.IsVisible
		};
		List<TinderLikeRow> list = new List<TinderLikeRow>();
		foreach (int like in tinderData.Likes)
		{
			if (List.TryGetValue(like, out TinderData value2) && Main.PlayerNames.TryGetValue(like, out string value3) && value2.Likes.Contains(characterData.UUID))
			{
				int num = ((Main.TryGetSimByUuid(like, out var sim) && sim != -1) ? sim : (-1));
				list.Add(new TinderLikeRow
				{
					name = value3,
					avatar = value2.Avatar,
					number = num
				});
			}
		}
		List<int> list2 = tinderData.Likes.ToList();
		list2.AddRange(tinderData.NoLikes);
		list2.Add(characterData.UUID);
		List<TinderListRow> listRandom = GetListRandom(list2, tinderData.Type);
		ClientEvents.client_phone_tinder_init(player, EventJson.Of(value), EventJson.Of(list), EventJson.Of(listRandom));
	}

	private static List<TinderListRow> GetListRandom(List<int> likes, TinderType type, int count = 5)
	{
		List<TinderType> searchType = new List<TinderType>();
		switch (type)
		{
		case TinderType.Friends:
			searchType.Add(TinderType.Man);
			searchType.Add(TinderType.Woman);
			searchType.Add(TinderType.Friends);
			break;
		case TinderType.Man:
			searchType.Add(TinderType.Woman);
			break;
		case TinderType.Woman:
			searchType.Add(TinderType.Man);
			break;
		}
		List<int> list = Horses.Shuffle((from t in List
			where t.Key.NotIn(likes)
			where t.Value.IsVisible && searchType.Contains(t.Value.Type)
			select t.Key).ToList());
		List<TinderListRow> list2 = new List<TinderListRow>();
		foreach (int item in list)
		{
			if (List.TryGetValue(item, out TinderData value) && Main.PlayerNames.TryGetValue(item, out string value2))
			{
				list2.Add(new TinderListRow
				{
					uuid = item,
					name = value2,
					avatar = value.Avatar,
					text = value.Text
				});
				if (list2.Count >= count)
				{
					break;
				}
			}
		}
		return list2;
	}

	public static void OnAction(ExtPlayer player, int uuid, bool isLove)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (uuid <= 0 || !List.ContainsKey(characterData.UUID) || !List.ContainsKey(uuid))
		{
			AddOneList(player);
			return;
		}
		TinderData tinderData = List[characterData.UUID];
		if (isLove)
		{
			if (tinderData.Likes.Count < 1000)
			{
				tinderData.Likes.Add(uuid);
			}
			if (List[uuid].Likes.Contains(characterData.UUID))
			{
				int value = ((Main.TryGetSimByUuid(uuid, out var sim) && sim != -1) ? sim : (-1));
				ClientEvents.client_phone_tinder_addLikes(player, Main.PlayerNames[uuid], List[uuid].Avatar, value);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(player, 99999992, LangFunc.GetText(LangType.Ru, DataName.TinderMatch), ServerTime.NowMsk);
				ExtPlayer playerByUUID = Main.GetPlayerByUUID(uuid);
				if (playerByUUID != null)
				{
					NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 99999992, LangFunc.GetText(LangType.Ru, DataName.TinderMatch), ServerTime.NowMsk);
				}
			}
		}
		else if (tinderData.NoLikes.Count < 1000)
		{
			tinderData.NoLikes.Add(uuid);
		}
		tinderData.IsSave = true;
		AddOneList(player);
	}

	private static void AddOneList(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && List.ContainsKey(characterData.UUID))
		{
			TinderData tinderData = List[characterData.UUID];
			List<int> list = tinderData.Likes.ToList();
			list.AddRange(tinderData.NoLikes);
			list.Add(characterData.UUID);
			List<TinderListRow> listRandom = GetListRandom(list, tinderData.Type, 1);
			if (listRandom.Count > 0)
			{
				ClientEvents.client_phone_tinder_addList(player, EventJson.Of(listRandom));
			}
		}
	}

	public static void OnSave(ExtPlayer player, string avatar, string text, TinderType type, bool isVisible)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (text == null)
		{
			text = "";
		}
		if (avatar == null)
		{
			avatar = "";
		}
		if (text.Length < 5 || text.Length > 150)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Минимальное количество символов - 5, а максимальное - 150", 7000);
			return;
		}
		if (avatar.Length > 200)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ссылка на аватар слишком длинная", 7000);
			return;
		}
		bool flag = !List.ContainsKey(characterData.UUID);
		bool flag2 = false;
		string text2 = null;
		if (!flag)
		{
			flag2 = List[characterData.UUID].Type != type;
			text2 = List[characterData.UUID].Avatar;
		}
		TinderData tinderData = new TinderData
		{
			IsVisible = isVisible,
			Avatar = avatar,
			Text = text,
			Type = type,
			IsSave = true
		};
		if (!flag)
		{
			tinderData.Likes = List[characterData.UUID].Likes;
			tinderData.NoLikes = List[characterData.UUID].NoLikes;
		}
		if (!flag && !string.IsNullOrEmpty(text2) && text2 != avatar && text2.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
		{
			ImageDeleteHelper.DeleteImage(text2);
		}
		List[characterData.UUID] = tinderData;
		if (flag)
		{
			Init(player);
			TaskQueueAdmitResult taskQueueAdmitResult = TaskQueue.EnqueueDefault(async (CancellationToken ct) =>
			{
				_ = 1;
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					await Saves(db).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e, "phonetinder");
				}
			}, null, -1, 0L, default, 0, TaskQueueWorkPolicy.SingleFlightJoin, "OnSave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Tinder\\Repository.cs", 370, "phone.tinder.save");
			if (taskQueueAdmitResult != TaskQueueAdmitResult.Accepted && taskQueueAdmitResult != TaskQueueAdmitResult.Coalesced)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		else if (flag2)
		{
			List<int> list = tinderData.Likes.ToList();
			list.AddRange(tinderData.NoLikes);
			list.Add(characterData.UUID);
			List<TinderListRow> listRandom = GetListRandom(list, tinderData.Type);
			if (listRandom.Count > 0)
			{
				ClientEvents.client_phone_tinder_addList(player, EventJson.Of(listRandom), true);
			}
		}
	}
}
