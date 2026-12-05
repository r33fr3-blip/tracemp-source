using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Fractions.LSNews.LiveStream;

public class LiveStreamSystem : Script
{
	private static LiveStream? _stream;

	[CustomEvent("server.ls.startStream")]
	public static void StartStream(ExtPlayer player)
	{
		if (_stream == null && player.IsFractionAccess(RankToAccess.StartLiveStream))
		{
			_stream = new LiveStream(player);
			_stream.Start();
		}
	}

	[CustomEvent("server.ls.stopStream")]
	public static void StopStream(ExtPlayer player)
	{
		if (_stream != null)
		{
			_stream.IsOwner(player);
			_stream.Stop();
			_stream = null;
		}
	}

	[CustomEvent("server.stream.acceptCaller")]
	public static void AcceptCaller(ExtPlayer player, int id)
	{
		if (InboundArgs.server_stream_acceptCallerArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			if (_stream != null && _stream.IsOwner(player))
			{
				_stream.AcceptCaller(player);
			}
		}
	}

	[CustomEvent("server.stream.disableCaller")]
	public static void DisableCaller(ExtPlayer player, int id)
	{
		if (InboundArgs.server_stream_disableCallerArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			if (_stream != null && _stream.IsOwner(player))
			{
				_stream.DisableCaller(player);
			}
		}
	}

	[CustomEvent("server.stream.addToCallers")]
	public static void AddToCallers(ExtPlayer player)
	{
		if (_stream != null)
		{
			_stream.AddToCallersList(player);
		}
	}

	[CustomEvent("server.stream.removeFromCallers")]
	public static void RemoveFromCallers(ExtPlayer player, int id)
	{
		if (InboundArgs.server_stream_removeFromCallersArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			if (_stream != null)
			{
				_stream.RemoveFromCallersList(player);
			}
		}
	}

	[CustomEvent("server.stream.sendMessage")]
	public static void SendMessage(ExtPlayer player, string message)
	{
		if (InboundArgs.server_stream_sendMessageArgs.TryParse(new object[1] { message }, out var dto, out var _))
		{
			message = dto.A0;
			if (IsMessageAcceptable(message) && _stream != null && _stream.IsInLiveStream(player))
			{
				_stream.SendMessage(player, message);
			}
		}
	}

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		if (_stream != null)
		{
			if (_stream.IsOwner(player))
			{
				_stream = null;
			}
			else
			{
				_stream.RemoveFromCallersList(player);
			}
		}
	}

	private static bool IsMessageAcceptable(string msg)
	{
		string[] array = msg.Split(' ');
		foreach (string value in array)
		{
			if (Main.stringGlobalBlock.Contains(value))
			{
				return false;
			}
		}
		return true;
	}
}
