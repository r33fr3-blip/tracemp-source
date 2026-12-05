using System;
using System.Collections.Generic;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Fractions.LSNews.LiveStream;

public class LiveStream
{
	private class Events
	{
		public const string UpdateHud = "client.livestream.updateHud";
	}

	private ExtPlayer? _owner;

	private ExtPlayer? _cooperator;

	private DateTime _ownerLastMessageTime = DateTime.Now;

	private DateTime _coopLastMessageTime = DateTime.Now;

	private List<Message> _messages = new List<Message>();

	private List<ExtPlayer> _callers = new List<ExtPlayer>();

	private static int LsNewsFracid = 15;

	public LiveStream(ExtPlayer owner)
	{
		_owner = owner;
	}

	public void Start()
	{
		if (!(_owner == null))
		{
			Manager.sendFractionMessage(LsNewsFracid, $"FF8C00 [F] {_owner.Name} ({_owner.Id}) начал прямой эфир.");
		}
	}

	public void Stop()
	{
		if (!(_owner == null))
		{
			Manager.sendFractionMessage(LsNewsFracid, $"FF8C00 [F] {_owner.Name} ({_owner.Id}) закончил прямой эфир.");
		}
	}

	public void SendMessage(ExtPlayer player, string msg)
	{
		_messages.Add(new Message("111", msg, IsOwner(player)));
		SendMessageToListeners(GetListeners(), msg, IsOwner(player));
		UpdateStreamInfo();
	}

	public void AddToCallersList(ExtPlayer player)
	{
		if (!_callers.Contains(player))
		{
			_callers.Add(player);
			UpdateStreamInfo();
		}
	}

	public void RemoveFromCallersList(ExtPlayer player)
	{
		if (_cooperator == player)
		{
			DisableCaller(player);
		}
		if (_callers.Remove(player))
		{
			UpdateStreamInfo();
		}
	}

	public void AcceptCaller(ExtPlayer player)
	{
		if (_callers.Contains(player))
		{
			_cooperator = player;
			UpdateStreamInfo();
		}
	}

	public void DisableCaller(ExtPlayer player)
	{
		_cooperator = null;
		RemoveFromCallersList(player);
	}

	public bool IsOwner(ExtPlayer player)
	{
		return player == _owner;
	}

	public bool IsCooperator(ExtPlayer player)
	{
		return player == _cooperator;
	}

	public bool IsInLiveStream(ExtPlayer player)
	{
		if (!IsOwner(player))
		{
			return IsCooperator(player);
		}
		return true;
	}

	private void SendMessageToListeners(IEnumerable<ExtPlayer> listeners, string msg, bool isOwner)
	{
		foreach (ExtPlayer listener in listeners)
		{
			string text = (isOwner ? "#FAFAD2 [Weazel News] Ведущий: " : " #FAFAD2 [Weazel News] Гость: ");
			listener.SendChatMessage(text + msg);
		}
	}

	private void UpdateStreamInfo()
	{
		List<object> list = new List<object>();
		foreach (ExtPlayer caller in _callers)
		{
			CharacterData characterData = caller.GetCharacterData();
			if (characterData != null)
			{
				list.Add(new { caller.Name, caller.Id, characterData.Sim });
			}
		}
		if (_owner != null)
		{
			Trigger.ClientEvent(_owner, "client.livestream.updateHud", JsonConvert.SerializeObject(_messages), JsonConvert.SerializeObject(list));
		}
		if (_cooperator != null)
		{
			Trigger.ClientEvent(_cooperator, "client.livestream.updateHud", JsonConvert.SerializeObject(_messages));
		}
	}

	private IEnumerable<ExtPlayer> GetListeners()
	{
		return Repository.GetPlayers();
	}
}
