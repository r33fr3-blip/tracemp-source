using System;

namespace NeptuneEvo.Players.Phone.Settings.Models;

public class SettingsData
{
	public string? Avatar;

	public string Wallpaper = "https://cdn.trace-rp.com/cloud/img/iphone/wallpapers/1.png";

	public int BellId;

	public int SmsId;

	public bool IsAir;

	public DateTime IsAirAntiFlood = DateTime.Now;

	public DateTime SimUpdateAntiFlood = DateTime.Now;

	public bool ForbesVisible;
}
