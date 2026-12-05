using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Stolbiki : Script
{
	private static readonly nLog Log = new nLog("Core.Stolbiki");

	private static Dictionary<int, StolbikiData> StolbikiDataDict = new Dictionary<int, StolbikiData>();

	private static List<(string, Vector3)> StolbikiPos = new List<(string, Vector3)>
	{
		("prop_bollard_01c", new Vector3(-1077.6079, -261.2756, 37.806717)),
		("prop_bollard_01c", new Vector3(-1076.8809, -262.7879, 37.799107)),
		("prop_bollard_01c", new Vector3(-1078.4034, -263.54565, 37.792774)),
		("prop_bollard_01c", new Vector3(-1080.2568, -264.42358, 37.786034)),
		("prop_bollard_01c", new Vector3(-1081.9829, -265.17468, 37.75497)),
		("prop_bollard_01c", new Vector3(-1082.614, -263.78485, 37.782993)),
		("prop_bollard_01c", new Vector3(-1083.32, -262.23874, 37.792984)),
		("prop_bollard_01c", new Vector3(1311.5743f, 4305.791f, 37.85697f)),
		("prop_bollard_01c", new Vector3(1314.4813f, 4307.18f, 37.95467f)),
		("prop_bollard_01c", new Vector3(1317.7991f, 4306.1157f, 38.052322f)),
		("prop_bollard_01c", new Vector3(1313.931f, 4285.303f, 33.90869f)),
		("prop_bollard_01c", new Vector3(1310.7775f, 4285.6865f, 34.678192f))
	};

	[ServerEvent(Event.ResourceStart)]
	public void StolbikiCreate()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Core.Stolbiki.StolbikiCreate", () =>
		{
			StolbikiCreate();
		}))
		{
			return;
		}
		try
		{
			for (int num = 0; num < StolbikiPos.Count; num++)
			{
				Vector3 item = StolbikiPos[num].Item2;
				StolbikiData stolbikiData = new StolbikiData(new Vector3(item.X, item.Y, (double)item.Z - 1.0));
				stolbikiData.StolbikiObject = NAPI.Object.CreateObject(NAPI.Util.GetHashKey(StolbikiPos[num].Item1), stolbikiData.StolbikiPos, new Vector3(0f, 0f, 0f), byte.MaxValue, 0u);
				StolbikiDataDict.Add(num, stolbikiData);
			}
		}
		catch (Exception ex)
		{
			Log.Write("StolbikiCreate Exception: " + ex.ToString());
		}
	}
}
