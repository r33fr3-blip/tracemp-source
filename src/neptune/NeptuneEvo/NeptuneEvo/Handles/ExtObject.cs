using System.Linq;
using GTANetworkAPI;
using RAGE;

namespace NeptuneEvo.Handles;

public class ExtObject : Object
{
	public ExtObject(NetHandle handle)
		: base(handle)
	{
	}

	public static ExtObject? FromObject(Object? obj)
	{
		if (obj == null || !obj.Exists)
		{
			return null;
		}
		if (obj is ExtObject result)
		{
			return result;
		}
		NetHandle handle = obj.Handle;
		try
		{
			ExtObject extObject = Entities.Objects.All.OfType<ExtObject>().FirstOrDefault((ExtObject o) => o.Handle == handle);
			if (extObject != null)
			{
				return extObject;
			}
			return new ExtObject(handle);
		}
		catch
		{
			return null;
		}
	}
}
