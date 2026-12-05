using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class KeyClampData
{
	public delegate void EndCallBack(ExtPlayer player, int value);

	public delegate(int, int) GetHealthCallBack(ExtPlayer player);

	public uint Name;

	public ExtColShapeData? ColShapesData;

	public EndCallBack? EndCB;

	public GetHealthCallBack? GetHealthCB;

	public void SetName(string name)
	{
		Name = NAPI.Util.GetHashKey(name);
	}
}
