using GTANetworkAPI;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Businesses.Info.Classes;

public class InfoPoint
{
	public int BusinessId { get; set; }

	public Vector3 Position { get; set; }

	private ExtColShape? _colShape { get; set; }

	private Marker? _marker { get; set; }

	public InfoPoint(int businessId, Vector3 position)
	{
		BusinessId = businessId;
		Position = position;
	}

	public void GTAElements()
	{
		_colShape = CustomColShape.CreateCylinderColShape(Position, 0.75f, 2f, 0u, ColShapeEnums.BusinessInfo, BusinessId);
		_marker = NAPI.Marker.CreateMarker(GameConfig_BizInfo.MARKER_TYPE, Position, new Vector3(), new Vector3(), GameConfig_BizInfo.MARKER_SCALE, GameConfig_BizInfo.MARKER_COLOR, bobUpAndDown: false, 0u);
	}

	public void Destroy()
	{
		if (_colShape != null)
		{
			CustomColShape.DeleteColShape(_colShape);
		}
		if (_marker != null)
		{
			_marker.Delete();
		}
	}

	public void Interaction(ExtPlayer player)
	{
		if (BusinessManager.BizList.TryGetValue(BusinessId, out Business value))
		{
			ClientbusinessInfoOpenA0Payload value2 = new ClientbusinessInfoOpenA0Payload
			{
				Id = value.ID,
				Name = BusinessManager.BusinessTypeNames[value.Type],
				Owner = value.Owner,
				Price = value.SellPrice,
				Mafia = ((value.Mafia == -1) ? "Нет" : Manager.GetName(value.Mafia))
			};
			ClientEvents.client_businessInfo_open(player, EventJson.Of(value2));
		}
	}
}
