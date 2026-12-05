namespace NeptuneEvo.SoundSystem.Vehicles;

public class VehicleRadioItem
{
	public int Id { get; set; }

	public string? Name { get; set; }

	public string? Description { get; set; }

	public string? Url { get; set; }

	public string? Duration { get; set; }

	public VehicleRadioItem(int id, string name, string description, string url, string duration)
	{
		Id = id;
		Name = name;
		Description = description;
		Url = url;
		Duration = duration;
	}
}
