namespace GTANetworkAPI;

public class DummyEntity : Entity
{
	public int DummyType
	{
		get
		{
			return NAPI.DummyEntity.GetDummyEntityType(this);
		}
		set
		{
			NAPI.DummyEntity.SetDummyEntityType(this, value);
		}
	}

	public DummyEntity(NetHandle handle)
		: base(handle)
	{
	}
}
