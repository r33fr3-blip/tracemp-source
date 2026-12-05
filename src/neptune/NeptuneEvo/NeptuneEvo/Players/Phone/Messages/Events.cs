using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Messages;

public class Events : Script
{
	[CustomEvent("server.phone.getMsg")]
	public void getMessage(ExtPlayer player, int number, int beforeId = 0)
	{
		if (!InboundArgs.server_phone_getMsgArgs.TryParse(new object[2] { number, beforeId }, out var dto, out var _))
		{
			return;
		}
		number = dto.A0;
		if (beforeId < 0)
		{
			return;
		}
		CharacterData character = player.GetCharacterData();
		if (character != null)
		{
			int uuid = character.UUID;
			int phone = character.Sim;
			int playerId = player.Value;
			int generation = player.SessionData?.SessionGeneration ?? 0;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				try
				{
					List<PhoneMsgRow> messages = await Repository.GetMessagesAsync(uuid, phone, number, ct, beforeId).ConfigureAwait(continueOnCapturedContext: false);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetCharacterData() == character && character.Sim == phone)
						{
							ClientEvents.client_phone_setMsg(player2, number, (beforeId == 0) ? EventJson.Of(messages) : EventJson.Of(new
							{
								BeforeId = beforeId,
								Messages = messages
							}));
							Repository.MarkMessagesDelivered(player2, number, messages);
						}
					}, ct, "getMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\Events.cs", 39).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
				}
				catch (Exception)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (Trigger.TryGetPlayerGeneration(playerId, generation, out ExtPlayer player2) && player2.GetCharacterData() == character && character.Sim == phone)
						{
							ClientEvents.client_phone_setMsg(player2, number, EventJson.Of(new
							{
								BeforeId = beforeId,
								Error = true
							}));
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить сообщения. Попробуйте ещё раз", 3000);
						}
					}, "getMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\Events.cs", 53).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "getMessage", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Messages\\Events.cs", 34) != TaskQueueAdmitResult.Accepted)
			{
				ClientEvents.client_phone_setMsg(player, number, EventJson.Of(new
				{
					BeforeId = beforeId,
					Error = true
				}));
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("server.phone.sendMsg")]
	public void SendMessage(ExtPlayer player, int number, int key, string text, int type)
	{
		if (InboundArgs.server_phone_sendMsgArgs.TryParse(new object[4] { number, key, text, type }, out var dto, out var _))
		{
			number = dto.A0;
			key = dto.A1;
			text = dto.A2;
			type = dto.A3;
			Repository.SendMessage(player, number, key, text, type);
		}
	}

	[CustomEvent("server.phone.sendSystemMsg")]
	public void SendSystemMessage(ExtPlayer player, int number, int key, string text, int type)
	{
		if (InboundArgs.server_phone_sendSystemMsgArgs.TryParse(new object[4] { number, key, text, type }, out var dto, out var _))
		{
			number = dto.A0;
			key = dto.A1;
			text = dto.A2;
			type = dto.A3;
			Repository.SendSystemMessage(player, number, key, text, type);
		}
	}

	[CustomEvent("server.phone.sNumber")]
	public void SelectedNumber(ExtPlayer player, int number)
	{
		if (InboundArgs.server_phone_sNumberArgs.TryParse(new object[1] { number }, out var dto, out var _))
		{
			number = dto.A0;
			Repository.SelectedNumber(player, number);
		}
	}

	[CustomEvent("server.phone.getChatStatus")]
	public void GetChatStatus(ExtPlayer player, int number, bool status)
	{
		if (InboundArgs.server_phone_getChatStatusArgs.TryParse(new object[2] { number, status }, out var dto, out var _))
		{
			number = dto.A0;
			status = dto.A1;
			Repository.GetChatStatus(player, number, status);
		}
	}

	[CustomEvent("server.phone.write")]
	public void UpdateWrite(ExtPlayer player, int number, bool toggled)
	{
		if (InboundArgs.server_phone_writeArgs.TryParse(new object[2] { number, toggled }, out var dto, out var _))
		{
			number = dto.A0;
			toggled = dto.A1;
			Repository.UpdateWrite(player, number, toggled);
		}
	}
}
