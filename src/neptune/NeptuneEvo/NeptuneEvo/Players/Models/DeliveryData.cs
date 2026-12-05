using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class DeliveryData
{
	public ExtVehicle? Vehicle { get; set; }

	public int Point { get; set; } = -1;

	public bool SpawnBusy { get; set; }

	public bool TryBeginSpawn()
	{
		lock (this)
		{
			if (Vehicle != null || SpawnBusy)
			{
				return false;
			}
			SpawnBusy = true;
			return true;
		}
	}

	public void FinishSpawn()
	{
		lock (this)
		{
			SpawnBusy = false;
		}
	}
}
