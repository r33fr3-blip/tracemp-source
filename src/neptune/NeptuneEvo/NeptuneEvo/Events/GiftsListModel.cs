using GTANetworkAPI;

namespace NeptuneEvo.Events;

internal class GiftsListModel
{
	public int Id { get; set; }

	public Vector3 Position { get; set; } = new Vector3();

	public Vector3 Rotation { get; set; } = new Vector3();

	public GiftsListModel(int Id, Vector3 Position, Vector3 Rotation)
	{
		this.Id = Id;
		this.Position = Position;
		this.Rotation = Rotation;
	}
}
