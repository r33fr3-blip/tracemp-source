using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Messages.BonusCode;
using NeptuneEvo.Players.Phone.Messages.Models;
using NeptuneEvo.Players.Phone.Messages.PromoCode;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Settings;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages;

public class Repository
{
	private static readonly nLog Log = new nLog("Players.Phone.Messages.Repository");

	private static readonly ReliableWriteBuffer<List<object>> UpdateToStatusMessagesList = new ReliableWriteBuffer<List<object>>();

	private static string ToClientDateJson(DateTime mskWall)
	{
		return JsonConvert.SerializeObject(ServerTime.FormatRoundTripMsk(mskWall));
	}

	public static async Task<List<PhoneMessageListData>> Load(ServerBD db, int uuid, int phone, CancellationToken cancellationToken = default(CancellationToken))
	{
		List<PhoneMessageListData> phoneMessageListData = new List<PhoneMessageListData>();
		try
		{
			var list = await LinqToDBAsyncCompatibility.ToListAsync(from pm in PhoneMessageQueries.LatestConversations(db.Phonemessage, uuid, phone)
				select new
				{
					Phone = ((pm.FromPhone == phone) ? pm.ToPhone : pm.FromPhone),
					IsMe = (pm.FromPhone == phone),
					Text = pm.Text,
					Type = pm.Type,
					Date = pm.Date,
					Status = ((pm.FromPhone == phone) ? pm.FromStatus : pm.ToStatus)
				}, cancellationToken);
			HashSet<int> hashSet = new HashSet<int>();
			foreach (var item in list)
			{
				if (hashSet.Add(item.Phone))
				{
					phoneMessageListData.Add(new PhoneMessageListData
					{
						Phone = item.Phone,
						IsMe = item.IsMe,
						Text = item.Text,
						Type = (MessageType)item.Type,
						Date = item.Date,
						Status = item.Status
					});
				}
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return phoneMessageListData;
	}

	public static async Task<List<PhoneMsgRow>> GetMessagesAsync(int uuid, int phone, int number, CancellationToken cancellationToken = default(CancellationToken), int beforeId = 0)
	{
		List<PhoneMsgRow> returnMessages = new List<PhoneMsgRow>();
		try
		{
			await using ServerBD db = ServerDb.OpenMain();
			DateTime? beforeDate = null;
			if (beforeId > 0)
			{
				DateTime? dateTime = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync((from message in PhoneMessageQueries.ConversationHistory(db.Phonemessage, uuid, phone, number)
					where message.AutoId == beforeId
					select message).Select((Expression<Func<Phonemessages, DateTime?>>)((Phonemessages message) => message.Date)), cancellationToken);
				if (!dateTime.HasValue)
				{
					throw new InvalidOperationException("Message cursor does not belong to this conversation");
				}
				beforeDate = dateTime;
			}
			Phonemessages[] array = await LinqToDBAsyncCompatibility.ToArrayAsync(PhoneMessageQueries.ConversationPage(db.Phonemessage, uuid, phone, number, beforeDate, beforeId), cancellationToken);
			foreach (Phonemessages phonemessages in array)
			{
				bool flag = phonemessages.FromUuid == uuid;
				returnMessages.Add(new PhoneMsgRow
				{
					Id = phonemessages.AutoId,
					Text = phonemessages.Text,
					Date = ServerTime.FormatRoundTripMsk(phonemessages.Date),
					Me = flag,
					Type = phonemessages.Type
				});
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			throw;
		}
		returnMessages.Reverse();
		return returnMessages;
	}

	private static SmsSenderReceipt CaptureReceipt(ExtPlayer player, int uuid, int phone, int key)
	{
		return new SmsSenderReceipt
		{
			PlayerId = player.Value,
			SessionGeneration = (player.SessionData?.SessionGeneration ?? 0),
			CharacterUuid = uuid,
			Phone = phone,
			ClientKey = key
		};
	}

	private static ExtPlayer? ResolveSender(SmsSenderReceipt? receipt)
	{
		if (receipt == null || receipt.SessionGeneration <= 0 || !Trigger.TryGetPlayerGeneration(receipt.PlayerId, receipt.SessionGeneration, out ExtPlayer player))
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || characterData.UUID != receipt.CharacterUuid || characterData.Sim != receipt.Phone)
		{
			return null;
		}
		return player;
	}

	internal static void FailPersistedMessage(SmsSenderReceipt? receipt, PhoneMessageSnapshot message)
	{
		ExtPlayer extPlayer = ResolveSender(receipt);
		if (extPlayer != null)
		{
			UpdateMessageStatus(extPlayer, message.ToPhone, receipt.ClientKey, ToClientDateJson(message.Date));
		}
	}

	internal static void DeliverPersistedMessage(PendingSms pending, int messageId)
	{
		PhoneMessageSnapshot message = pending.Message;
		ExtPlayer extPlayer = ResolveSender(pending.Sender);
		string text = ToClientDateJson(message.Date);
		if (extPlayer != null)
		{
			try
			{
				UpdateMessageStatus(extPlayer, message.ToPhone, pending.Sender.ClientKey, text, MessageStatus.Received, messageId);
			}
			catch (Exception ex)
			{
				Log.Write($"SMS committed, acknowledgement failed id={messageId} type={ex.GetType().Name}");
			}
		}
		if (message.ToUuid <= 0)
		{
			return;
		}
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(message.ToUuid);
		CharacterData characterData = (((object)playerByUUID != null) ? playerByUUID.GetCharacterData() : null);
		PhoneData phoneData = (((object)playerByUUID != null) ? playerByUUID.getPhoneData() : null);
		if (playerByUUID == null || characterData == null || characterData.Sim != message.ToPhone || phoneData == null || (message.FromUuid > 0 && NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData.Settings)))
		{
			return;
		}
		if (!phoneData.DeliveredMessageIds.TryGetValue(message.FromPhone, out HashSet<int> value) || !value.Contains(messageId))
		{
			ClientEvents.client_phone_msgAdd(playerByUUID, message.FromPhone, message.Text, text, message.Type, messageId);
		}
		RecordMessageWindow(phoneData, message.FromPhone, new int[1] { messageId });
		bool flag = phoneData.SelectedNumber == message.FromPhone;
		if (flag && !message.ToStatus)
		{
			QueueReadStatus(message.FromPhone, message.ToUuid, message.ToPhone, new int[1] { messageId });
		}
		try
		{
			if (!flag)
			{
				NeptuneEvo.Players.Phone.Settings.Repository.PlayNotify(playerByUUID);
			}
		}
		catch (Exception ex2)
		{
			Log.Write($"SMS committed, notification failed id={messageId} type={ex2.GetType().Name}");
		}
	}

	private static void RecordMessageWindow(PhoneData phone, int number, IEnumerable<int> messageIds)
	{
		if (!phone.DeliveredMessageIds.TryGetValue(number, out HashSet<int> value))
		{
			if (phone.DeliveredMessageIds.Count >= 64)
			{
				phone.DeliveredMessageIds.Remove(phone.DeliveredMessageIds.Keys.First());
			}
			value = new HashSet<int>();
			phone.DeliveredMessageIds[number] = value;
		}
		foreach (int messageId in messageIds)
		{
			if (messageId > 0)
			{
				value.Add(messageId);
			}
		}
		while (value.Count > 64)
		{
			value.Remove(value.Min());
		}
	}

	internal static void MarkMessagesDelivered(ExtPlayer player, int number, List<PhoneMsgRow> messages)
	{
		CharacterData characterData = player.GetCharacterData();
		PhoneData phoneData = player.getPhoneData();
		if (characterData != null && phoneData != null && messages.Count != 0)
		{
			int[] messageIds = (from message in messages
				where !Convert.ToBoolean(message.Me)
				select Convert.ToInt32(message.Id)).ToArray();
			RecordMessageWindow(phoneData, number, messageIds);
			if (phoneData.SelectedNumber == number)
			{
				QueueReadStatus(number, characterData.UUID, characterData.Sim, messageIds);
			}
		}
	}

	private static void QueueReadStatus(int fromPhone, int toUuid, int toPhone, int[] messageIds)
	{
		if (messageIds.Length != 0)
		{
			UpdateToStatusMessagesList.Add(new List<object> { fromPhone, toUuid, toPhone, messageIds });
		}
	}

	public static bool IsCountUpdateMessages()
	{
		return UpdateToStatusMessagesList.Count > 0;
	}

	public static async Task UpdateMessages(ServerBD db, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			await UpdateToStatusMessagesList.FlushAsync(async (List<object> message) =>
			{
				int fromPhone = Convert.ToInt32(message[0]);
				int toUuid = Convert.ToInt32(message[1]);
				int toPhone = Convert.ToInt32(message[2]);
				int[] messageIds = (int[])message[3];
				await db.Phonemessage.Where((Phonemessages pm) => pm.FromPhone == fromPhone && pm.ToUuid == toUuid && pm.ToPhone == toPhone && messageIds.Contains(pm.AutoId)).Set((Phonemessages pm) => pm.ToStatus, value: true).UpdateAsync(cancellationToken)
					.ConfigureAwait(continueOnCapturedContext: false);
			}, Admin.IsServerStoping ? int.MaxValue : 256, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log.Write("UpdateMessages Exception: " + ex2.ToString());
		}
	}

	private static void UpdateMessageStatus(ExtPlayer player, int number, int key, string? date = null, MessageStatus status = MessageStatus.Error, int messageId = 0)
	{
		if (date == null)
		{
			date = ToClientDateJson(ServerTime.NowMsk);
		}
		ClientEvents.client_phone_updMsgStatus(player, number, key, date, (int)status, messageId);
	}

	public static void AddSystemMessageToUuid(int uuid, int number, string text, DateTime date)
	{
		int sim = (Trigger.IsOnMainThread ? (Main.GetPlayerByUUID(uuid)?.GetCharacterData()?.Sim ?? (-1)) : (-1));
		if ((sim >= 0 || Main.TryGetSimByUuid(uuid, out sim)) && Main.SimCards.TryGetValue(sim, out var value) && value == uuid)
		{
			SmsPersistence.Enqueue(new PhoneMessageSnapshot
			{
				FromUuid = 0,
				FromPhone = number,
				ToUuid = uuid,
				ToPhone = sim,
				Date = date,
				Type = 0,
				Text = text,
				FromStatus = true,
				ToStatus = true
			});
		}
	}

	public static void AddSystemMessage(ExtPlayer player, int number, string text, DateTime date)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			int uUID = characterData.UUID;
			int sim = characterData.Sim;
			SmsPersistence.Enqueue(new PhoneMessageSnapshot
			{
				FromUuid = 0,
				FromPhone = number,
				ToUuid = uUID,
				ToPhone = sim,
				Date = date,
				Type = 0,
				Text = text,
				FromStatus = true,
				ToStatus = true
			});
		}
	}

	public static void SendSystemMessage(ExtPlayer player, int number, int key, string text, int type)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (type < 0 || type > 3 || text == null || Encoding.UTF8.GetByteCount(text) > 65535)
		{
			UpdateMessageStatus(player, number, key);
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		ToClientDateJson(nowMsk);
		string text2 = "";
		switch (number)
		{
		case 112:
			text2 = Police.OnCallPolice(player, text);
			break;
		case 911:
			text2 = Ems.OnCallEms(player);
			break;
		case 101:
		{
			bool flag = false;
			text2 = NeptuneEvo.Players.Phone.Messages.BonusCode.Repository.Enter(player, text);
			if (text2 != string.Empty)
			{
				flag = true;
				AddSystemMessage(player, number, text2, nowMsk);
			}
			text2 = NeptuneEvo.Players.Phone.Messages.PromoCode.Repository.Enter(player, text);
			if (text2 != string.Empty)
			{
				flag = true;
				AddSystemMessage(player, number, text2, nowMsk);
			}
			text2 = null;
			if (!flag)
			{
				text2 = "Что то не так :-(";
			}
			break;
		}
		}
		SmsPersistence.Enqueue(new PhoneMessageSnapshot
		{
			FromUuid = characterData.UUID,
			FromPhone = characterData.Sim,
			ToUuid = 0,
			ToPhone = number,
			Date = nowMsk,
			Type = (sbyte)type,
			Text = text,
			FromStatus = true,
			ToStatus = true
		}, CaptureReceipt(player, characterData.UUID, characterData.Sim, key));
		if (text2 != null)
		{
			AddSystemMessage(player, number, text2, nowMsk);
		}
	}

	public static void SendMessage(ExtPlayer player, int number, int key, string text, int type)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		text = Main.EscapeHtml(text ?? "");
		PhoneData phoneData = player.getPhoneData();
		if (phoneData == null)
		{
			return;
		}
		if (type < 0 || type > 3 || text == null || Encoding.UTF8.GetByteCount(text) > 65535)
		{
			UpdateMessageStatus(player, number, key);
			return;
		}
		DateTime nowMsk = ServerTime.NowMsk;
		string date = ToClientDateJson(nowMsk);
		if (!FunctionsAccess.IsWorking("phonesms"))
		{
			UpdateMessageStatus(player, number, key, date);
		}
		else if (characterData.Sim == -1 || NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData.Settings))
		{
			UpdateMessageStatus(player, number, key, date);
		}
		else if (!Main.SimCards.ContainsKey(number))
		{
			UpdateMessageStatus(player, number, key, date);
		}
		else
		{
			if (!Main.SimCards.TryGetValue(number, out var value))
			{
				return;
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(value);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				CharacterData characterData2 = playerByUUID.GetCharacterData();
				if (characterData2 != null)
				{
					if (characterData.Sim == characterData2.Sim)
					{
						UpdateMessageStatus(player, number, key, date);
						return;
					}
					PhoneData phoneData2 = playerByUUID.getPhoneData();
					if (phoneData2 != null && phoneData2.BlackList.Contains(characterData.Sim))
					{
						UpdateMessageStatus(player, number, key, date);
						return;
					}
				}
			}
			SmsPersistence.Enqueue(new PhoneMessageSnapshot
			{
				FromUuid = characterData.UUID,
				FromPhone = characterData.Sim,
				ToUuid = value,
				ToPhone = number,
				Date = nowMsk,
				Type = (sbyte)type,
				Text = text,
				FromStatus = true,
				ToStatus = false
			}, CaptureReceipt(player, characterData.UUID, characterData.Sim, key), SmsBattlePassDelivery.Capture(player, playerByUUID, number, nowMsk));
		}
	}

	public static void SelectedNumber(ExtPlayer player, int number)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			phoneData.SelectedNumber = number;
		}
	}

	public static void GetChatStatus(ExtPlayer player, int number, bool status)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (!Main.SimCards.ContainsKey(number))
		{
			ClientEvents.client_phone_setPhoneChatStatus(player, number, 2);
		}
		else
		{
			if (!Main.SimCards.TryGetValue(number, out var value))
			{
				return;
			}
			if (!status)
			{
				PhoneData phoneData = player.getPhoneData();
				if (phoneData != null && phoneData.SelectedNumber == number && phoneData.DeliveredMessageIds.TryGetValue(number, out HashSet<int> value2))
				{
					QueueReadStatus(number, characterData.UUID, characterData.Sim, value2.ToArray());
				}
			}
			PhoneData phoneData2 = Main.GetPlayerByUUID(value).getPhoneData();
			if (phoneData2 != null)
			{
				if (phoneData2.BlackList.Contains(characterData.Sim) || NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData2.Settings))
				{
					ClientEvents.client_phone_setPhoneChatStatus(player, number, 2);
				}
				else
				{
					ClientEvents.client_phone_setPhoneChatStatus(player, number, 1);
				}
			}
			else
			{
				ClientEvents.client_phone_setPhoneChatStatus(player, number, 2);
			}
		}
	}

	public static void UpdateWrite(ExtPlayer player, int number, bool toggled)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null && Main.SimCards.ContainsKey(number))
		{
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(Main.SimCards[number]);
			PhoneData phoneData = playerByUUID.getPhoneData();
			if (phoneData != null && !phoneData.BlackList.Contains(characterData.Sim) && !NeptuneEvo.Players.Phone.Settings.Repository.IsAir(phoneData.Settings))
			{
				ClientEvents.client_phone_setPhoneChatWrite(playerByUUID, characterData.Sim, toggled);
			}
		}
	}
}
