using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Players;

internal class OfflineMarkerManager : Script
{
	private sealed class Entry
	{
		public Marker? Marker;

		public TextLabel? Label;

		public string Prefix = "";

		public long ExpiresAt;

		public int DisplayedSeconds = 60;
	}

	private static readonly Queue<Entry> Active = new Queue<Entry>();

	private static string? _timer;

	private const int BatchSize = 64;

	public static void OnPlayerDisconnected(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			Vector3 position = player.Position;
			string text = $"{characterData.FirstName} {characterData.LastName}\n#: {characterData.UUID} ID: {player.Value}\n{DateTime.Now:dd.MM.yyyy HH:mm}\n";
			Entry entry = new Entry
			{
				Prefix = text,
				ExpiresAt = Environment.TickCount64 + 60000
			};
			try
			{
				entry.Marker = NAPI.Marker.CreateMarker(42, position, new Vector3(), new Vector3(), 0.5f, new Color(255, 255, 255, 180));
				entry.Label = NAPI.TextLabel.CreateTextLabel(text + "01:00", position + new Vector3(0f, 0f, 0.2f), 3f, 0.01f, 0, new Color(255, 255, 255));
				if (_timer == null)
				{
					_timer = Timers.Start("players.offline-markers", 250, Pulse, isnapitask: true);
				}
				if (_timer == null)
				{
					Delete(entry);
				}
				else
				{
					Active.Enqueue(entry);
				}
			}
			catch
			{
				Delete(entry);
				throw;
			}
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[OfflineMarker] Ошибка: {arg}");
		}
	}

	private static void Pulse()
	{
		long tickCount = Environment.TickCount64;
		int num = Math.Min(64, Active.Count);
		for (int i = 0; i < num; i++)
		{
			Entry entry = Active.Dequeue();
			if (tickCount >= entry.ExpiresAt)
			{
				Delete(entry);
				continue;
			}
			int num2 = (int)((entry.ExpiresAt - tickCount + 999) / 1000);
			try
			{
				TextLabel? label = entry.Label;
				if ((object)label != null && label.Exists && num2 != entry.DisplayedSeconds)
				{
					entry.Label.Text = entry.Prefix + $"{num2 / 60:D2}:{num2 % 60:D2}";
				}
				entry.DisplayedSeconds = num2;
			}
			catch (Exception ex)
			{
				Console.WriteLine("[OfflineMarker] Update: " + ex.Message);
			}
			Active.Enqueue(entry);
		}
		if (Active.Count == 0 && _timer != null)
		{
			Timers.Stop(_timer);
			_timer = null;
		}
	}

	private static void Delete(Entry entry)
	{
		try
		{
			Marker? marker = entry.Marker;
			if ((object)marker != null && marker.Exists)
			{
				entry.Marker.Delete();
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[OfflineMarker] Delete marker: " + ex.Message);
		}
		try
		{
			TextLabel? label = entry.Label;
			if ((object)label != null && label.Exists)
			{
				entry.Label.Delete();
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine("[OfflineMarker] Delete label: " + ex2.Message);
		}
	}

	[ServerEvent(Event.ResourceStop)]
	public void OnStop()
	{
		if (_timer != null)
		{
			Timers.Stop(_timer);
		}
		_timer = null;
		while (Active.Count > 0)
		{
			Delete(Active.Dequeue());
		}
	}
}
