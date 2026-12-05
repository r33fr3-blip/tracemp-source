using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.CreatorBlips.Classes;

public class CustomBlip
{
	public int Id { get; set; }

	public CustomBlipSettings? Settings { get; set; }

	[JsonIgnore]
	public Blip? Blip { get; set; }

	public void GTAElements()
	{
		if (Settings != null)
		{
			Blip = NAPI.Blip.CreateBlip(Settings.Sprite, Settings.Position, Settings.Scale, Settings.Color, Settings.Name, Settings.Alpha, 0f, Settings.ShortRange, Settings.Rotation, Settings.Dimension);
		}
	}

	public void Reload()
	{
		if (!(Blip == null) && Settings != null)
		{
			Blip.Position = Settings.Position;
			Blip.Sprite = Settings.Sprite;
			Blip.Scale = Settings.Scale;
			Blip.Color = Settings.Color;
			Blip.Name = Settings.Name;
			Blip.Transparency = Settings.Alpha;
			Blip.ShortRange = Settings.ShortRange;
			Blip.Dimension = Settings.Dimension;
		}
	}

	public void Create()
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("INSERT INTO `e-dev_blips` (`id`, `settings`) VALUES (@id, @settings)");
		mySqlCommand.Parameters.AddWithValue("@id", Id);
		mySqlCommand.Parameters.AddWithValue("@settings", JsonConvert.SerializeObject(Settings));
		MySQL.Query(mySqlCommand);
	}

	public void Delete()
	{
		if (Blip != null)
		{
			Blip.Delete();
		}
		Blip = null;
		using MySqlCommand mySqlCommand = new MySqlCommand("DELETE FROM `e-dev_blips` WHERE `id`=@id");
		mySqlCommand.Parameters.AddWithValue("@id", Id);
		MySQL.Query(mySqlCommand);
	}

	public void Update()
	{
		Reload();
		using MySqlCommand mySqlCommand = new MySqlCommand("UPDATE `e-dev_blips` SET `settings`=@settings WHERE `id`=@id");
		mySqlCommand.Parameters.AddWithValue("@id", Id);
		mySqlCommand.Parameters.AddWithValue("@settings", JsonConvert.SerializeObject(Settings));
		MySQL.Query(mySqlCommand);
		UpdateUI();
	}

	public void UpdateUI()
	{
		ClientEvents.e_dev_creator_blips_update_poolForAll(EventJson.Of(Controller.Pool));
	}
}
