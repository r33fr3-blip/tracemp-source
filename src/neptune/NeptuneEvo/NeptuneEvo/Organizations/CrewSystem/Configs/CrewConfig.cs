using Newtonsoft.Json;

namespace NeptuneEvo.Organizations.CrewSystem.Configs;

public class CrewConfig
{
	[JsonProperty("invited_code_length")]
	public int InvitedCodeLength { get; set; } = 6;

	[JsonProperty("invited_code_pattern")]
	public string InvitedCodePattern { get; set; } = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijkl2mnopqrstuvwxyz0123456789";

	[JsonProperty("max_players_in_crew")]
	public int MaxPlayersInCrew { get; set; } = 100;

	[JsonProperty("max_alert_markers")]
	public int MaxAlertMarkers { get; set; } = 3;

	[JsonProperty("alert_marker_duration")]
	public int AlertMarkerDuration { get; set; } = 7000;
}
