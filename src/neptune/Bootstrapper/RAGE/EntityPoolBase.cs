using System.Collections.Generic;
using GTANetworkAPI;

namespace RAGE;

public class EntityPoolBase<T>
{
	public delegate T CreateEntityDelegate(NetHandle nh);

	internal EntityPool<T> BasePool;

	public int Count => BasePool.GetCount();

	public List<T> All => BasePool.GetAll();

	public IEnumerable<T> AsEnumerable => BasePool.AsEnumerable();

	public CreateEntityDelegate CreateEntity { get; set; }

	internal EntityPoolBase(EntityPool<T> basePool)
	{
		BasePool = basePool;
		CreateEntity = null;
	}

	public T GetAt(ushort id)
	{
		return BasePool.GetAt(id);
	}
}
