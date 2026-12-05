using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Classes;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Config.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.SoundSystem.Vehicles;

public class VehicleRadio : Script
{
	private static readonly nLog Log;

	private const string RadioModeDataKey = "radio.mode";

	private const string RadioModeAll = "all";

	private const string RadioModeFavorites = "favorites";

	static VehicleRadio()
	{
		Log = new nLog("VehicleRadio");
		Controller.TryAdvanceNonLoopedSound = TryPlayNext;
	}

	[ServerEvent(Event.ResourceStart)]
	public static void OnResourceStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.SoundSystem.Vehicles.VehicleRadio.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			return;
		}
		Controller.TryAdvanceNonLoopedSound = TryPlayNext;
		try
		{
			if (VehicleRadioList.List.Count >= 2)
			{
				string url = VehicleRadioList.List[0].Url;
				string url2 = VehicleRadioList.List[1].Url;
				string? nextUrl = VehicleRadioList.GetNextUrl(url, favoritesOnly: false, null);
				string nextUrl2 = VehicleRadioList.GetNextUrl(VehicleRadioList.List[VehicleRadioList.List.Count - 1].Url, favoritesOnly: false, null);
				if (nextUrl != url2 || nextUrl2 != url)
				{
					Log.Write("GetNextUrl self-check failed");
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetNextUrl self-check: " + ex);
		}
	}

	[CustomEvent("server.vehicleRadio.open")]
	public static void Open(ExtPlayer player)
	{
		try
		{
			Vehicle vehicle = player.Vehicle;
			if ((object)vehicle != null)
			{
				if (vehicle.Class == 8 || vehicle.Class == 13 || vehicle.Class == 14 || vehicle.Class == 15 || vehicle.Class == 16 || vehicle.Class == 21)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У данного вида транспорта нет автозвука!", 3000);
					return;
				}
				if (NAPI.Vehicle.GetVehicleDriver(player.Vehicle) != player)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сидеть за водительским местом!", 3000);
					return;
				}
				string a = (vehicle.HasData("sound.id") ? vehicle.GetData<string>("sound.id") : "");
				List<int> sanitizedFavorites = GetSanitizedFavorites(player);
				byte savedVolume = GetSavedVolume(player);
				ClientEvents.client_vehicleRadio_open(player, null, a, EventJson.Of(sanitizedFavorites), (int)savedVolume);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Open: " + ex.ToString());
		}
	}

	private static bool IsAllowedRadioUrl(string url)
	{
		if (string.IsNullOrWhiteSpace(url) || url.Length > 2048)
		{
			return false;
		}
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri result))
		{
			return false;
		}
		if (result.Scheme != Uri.UriSchemeHttp && result.Scheme != Uri.UriSchemeHttps)
		{
			return false;
		}
		if (string.IsNullOrEmpty(result.Host))
		{
			return false;
		}
		return true;
	}

	[CustomEvent("server.vehicleRadio.playOrPause")]
	public static void PlayOrPause(ExtPlayer player, string url, bool looped, int volume, bool fromFavorites)
	{
		if (!InboundArgs.server_vehicleRadio_playOrPauseArgs.TryParse(new object[4] { url, looped, volume, fromFavorites }, out var dto, out var _))
		{
			return;
		}
		url = dto.A0;
		looped = dto.A1;
		volume = dto.A2;
		fromFavorites = dto.A3;
		try
		{
			if (player == null || !player.IsInVehicle)
			{
				return;
			}
			if (NAPI.Vehicle.GetVehicleDriver(player.Vehicle) != player)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы должны сидеть за водительским местом!", 3000);
				return;
			}
			if (string.IsNullOrEmpty(url) || !IsAllowedRadioUrl(url))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректная ссылка на трек", 3000);
				return;
			}
			if (!player.IsTimeouted("vehicleRadio.playOrPause", 1))
			{
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Немного подождите...", 3000);
				return;
			}
			volume = ClampVolume(volume);
			SaveVolume(player, volume);
			Controller.GetSoundByEntity(player.Vehicle, out SoundEntity sound);
			if (sound == null || sound.Url != url)
			{
				player.Vehicle.SetData("radio.mode", fromFavorites ? "favorites" : "all");
				int durationMsByUrl = VehicleRadioList.GetDurationMsByUrl(url);
				string text;
				if (sound == null)
				{
					text = Controller.CreateSound(player.Vehicle, SoundType.Vehicle, url, volume, looped, 25, (!looped) ? durationMsByUrl : 0);
				}
				else if (!string.IsNullOrEmpty(sound.Id))
				{
					text = Controller.ChangeUrl(sound.Id, url, looped, (!looped) ? durationMsByUrl : 0);
					if (!string.IsNullOrEmpty(text))
					{
						Controller.SetVolume(text, volume);
					}
				}
				else
				{
					text = null;
				}
				if (!string.IsNullOrEmpty(text) && Controller.GetSound(text, out SoundEntity sound2) && sound2 != null && !sound2.StreamedTo.Contains(player))
				{
					sound2.Init(player);
				}
				NeptuneEvo.BattlePass.Repository.UpdateReward(player, 206);
			}
			else if ((sound.IsPausing || !((DateTime.Now - sound.Start).TotalSeconds < 2.5)) && !string.IsNullOrEmpty(sound.Id))
			{
				Controller.SetPaused(sound.Id, !sound.IsPausing);
			}
		}
		catch (Exception ex)
		{
			Log.Write("PlayOrPause: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicleRadio.setLooped")]
	public static void SetLooped(ExtPlayer player, string soundId, bool state)
	{
		if (!InboundArgs.server_vehicleRadio_setLoopedArgs.TryParse(new object[2] { soundId, state }, out var dto, out var _))
		{
			return;
		}
		soundId = dto.A0;
		state = dto.A1;
		try
		{
			if (player.IsTimeouted("vehicleRadio.setLooped", 1) && (object)player.Vehicle != null && !(NAPI.Vehicle.GetVehicleDriver(player.Vehicle) != player) && !string.IsNullOrEmpty(soundId))
			{
				Controller.GetSoundByEntity(player.Vehicle, out SoundEntity sound);
				if (sound != null && !(sound.Id != soundId))
				{
					Controller.SetLooped(soundId, state);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SetLooped: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicleRadio.volume.change")]
	public static void ChangeVolume(ExtPlayer player, string soundId, int volume)
	{
		if (!InboundArgs.server_vehicleRadio_volume_changeArgs.TryParse(new object[2] { soundId, volume }, out var dto, out var _))
		{
			return;
		}
		soundId = dto.A0;
		volume = dto.A1;
		try
		{
			if (player == null || (object)player.Vehicle == null || NAPI.Vehicle.GetVehicleDriver(player.Vehicle) != player)
			{
				return;
			}
			volume = ClampVolume(volume);
			SaveVolume(player, volume);
			if (!string.IsNullOrEmpty(soundId))
			{
				Controller.GetSoundByEntity(player.Vehicle, out SoundEntity sound);
				if (sound != null && !(sound.Id != soundId))
				{
					Controller.SetVolume(soundId, volume);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ChangeVolume: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicleRadio.favorite.toggle")]
	public static void ToggleFavorite(ExtPlayer player, int trackId)
	{
		if (!InboundArgs.server_vehicleRadio_favorite_toggleArgs.TryParse(new object[1] { trackId }, out var dto, out var _))
		{
			return;
		}
		trackId = dto.A0;
		try
		{
			if (player == null || !player.IsTimeouted("vehicleRadio.favorite", 1))
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && VehicleRadioList.HasId(trackId))
			{
				CharacterData characterData2 = characterData;
				ChatData chatData;
				if (characterData2.ChatData == null)
				{
					chatData = (characterData2.ChatData = new ChatData());
				}
				chatData = characterData.ChatData;
				if (chatData.VehicleRadioFavorites == null)
				{
					List<int> list = (chatData.VehicleRadioFavorites = new List<int>());
				}
				List<int> vehicleRadioFavorites = characterData.ChatData.VehicleRadioFavorites;
				int num = vehicleRadioFavorites.IndexOf(trackId);
				if (num >= 0)
				{
					vehicleRadioFavorites.RemoveAt(num);
				}
				else
				{
					vehicleRadioFavorites.Add(trackId);
				}
				characterData.ChatData.VehicleRadioFavorites = VehicleRadioList.SanitizeFavorites(vehicleRadioFavorites);
				ClientEvents.client_vehicleRadio_favorites(player, EventJson.Of(characterData.ChatData.VehicleRadioFavorites));
			}
		}
		catch (Exception ex)
		{
			Log.Write("ToggleFavorite: " + ex.ToString());
		}
	}

	[CustomEvent("server.vehicleRadio.trackEnded")]
	public static void TrackEnded(ExtPlayer player, string soundId)
	{
		if (!InboundArgs.server_vehicleRadio_trackEndedArgs.TryParse(new object[1] { soundId }, out var dto, out var _))
		{
			return;
		}
		soundId = dto.A0;
		try
		{
			if (!(player == null) && !string.IsNullOrEmpty(soundId) && (object)player.Vehicle != null && !(NAPI.Vehicle.GetVehicleDriver(player.Vehicle) != player) && player.IsTimeouted("vehicleRadio.trackEnded", 1))
			{
				Controller.GetSoundByEntity(player.Vehicle, out SoundEntity sound);
				if (sound != null && !(sound.Id != soundId) && !sound.IsPausing)
				{
					TryPlayNext(soundId);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("TrackEnded: " + ex.ToString());
		}
	}

	public static bool TryPlayNext(string soundId)
	{
		try
		{
			if (string.IsNullOrEmpty(soundId) || !Controller.GetSound(soundId, out SoundEntity sound) || sound == null)
			{
				return false;
			}
			if (sound.IsPausing)
			{
				return false;
			}
			if (sound.Type != SoundType.Vehicle || sound.IsLooped)
			{
				return false;
			}
			if (sound.Entity == null || !sound.Entity.Exists)
			{
				return false;
			}
			Vehicle vehicle = sound.Entity as Vehicle;
			if (vehicle == null)
			{
				return false;
			}
			ExtVehicle extVehicle = ExtVehicle.FromVehicle(vehicle);
			if (extVehicle == null || !VehicleManager.HasLiveOccupants(extVehicle))
			{
				return false;
			}
			bool flag = (vehicle.HasData("radio.mode") ? vehicle.GetData<string>("radio.mode") : "all") == "favorites";
			List<int> favoriteIds = null;
			ExtPlayer extPlayer = ExtPlayer.FromEntity(NAPI.Vehicle.GetVehicleDriver(vehicle));
			if (flag && extPlayer != null)
			{
				favoriteIds = GetSanitizedFavorites(extPlayer);
			}
			string nextUrl = VehicleRadioList.GetNextUrl(sound.Url, flag, favoriteIds);
			if (string.IsNullOrEmpty(nextUrl))
			{
				return false;
			}
			int durationMsByUrl = VehicleRadioList.GetDurationMsByUrl(nextUrl);
			if (extPlayer != null)
			{
				byte savedVolume = GetSavedVolume(extPlayer);
				sound.Volume = ClampVolume(savedVolume);
			}
			if (string.IsNullOrEmpty(sound.Id))
			{
				return false;
			}
			return !string.IsNullOrEmpty(Controller.ChangeUrl(sound.Id, nextUrl, isLooped: false, durationMsByUrl));
		}
		catch (Exception ex)
		{
			Log.Write("TryPlayNext: " + ex.ToString());
			return false;
		}
	}

	private static int ClampVolume(int volume)
	{
		if (volume < 0)
		{
			return 0;
		}
		if (volume > 100)
		{
			return 100;
		}
		return volume;
	}

	private static byte GetSavedVolume(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData?.ChatData == null)
		{
			return 50;
		}
		return characterData.ChatData.VolumeVehicleRadio;
	}

	private static void SaveVolume(ExtPlayer player, int volume)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			CharacterData characterData2 = characterData;
			if (characterData2.ChatData == null)
			{
				ChatData chatData = (characterData2.ChatData = new ChatData());
			}
			characterData.ChatData.VolumeVehicleRadio = (byte)ClampVolume(volume);
		}
	}

	private static List<int> GetSanitizedFavorites(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData?.ChatData == null)
		{
			return new List<int>();
		}
		ChatData chatData = characterData.ChatData;
		if (chatData.VehicleRadioFavorites == null)
		{
			List<int> list = (chatData.VehicleRadioFavorites = new List<int>());
		}
		List<int> list3 = VehicleRadioList.SanitizeFavorites(characterData.ChatData.VehicleRadioFavorites);
		if (list3.Count != characterData.ChatData.VehicleRadioFavorites.Count || !list3.SequenceEqual(characterData.ChatData.VehicleRadioFavorites))
		{
			characterData.ChatData.VehicleRadioFavorites = list3;
		}
		return list3;
	}

	[ServerEvent(Event.VehicleDeath)]
	public static void OnDeathVehicle(Vehicle vehicle)
	{
		try
		{
			string text = string.Empty;
			if (vehicle.HasData("sound.id"))
			{
				text = vehicle.GetData<string>("sound.id");
			}
			if (!string.IsNullOrEmpty(text))
			{
				Controller.Destroy(text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnDeathVehicle: " + ex.ToString());
		}
	}
}
