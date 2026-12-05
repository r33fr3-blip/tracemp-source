using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;

namespace NeptuneEvo.Businesses.MarketPlace.Configs;

public class InteriorPositionConfig
{
	public class Shared
	{
		public static string IN_INTERIOR => "MARKETPLACE::IN:INTERIOR";
	}

	[JsonProperty("name")]
	public string? Name { get; set; }

	[JsonProperty("blip_sprite")]
	public uint BlipSprite { get; set; }

	[JsonProperty("blip_color")]
	public byte BlipColor { get; set; }

	[JsonProperty("blip_scale")]
	public float BlipScale { get; set; }

	[JsonProperty("exterior_position")]
	public Vector3 ExteriorPosition { get; set; }

	[JsonProperty("interior_position")]
	public Vector3 InteriorPosition { get; set; }

	[JsonProperty("marker_color")]
	public Color MarkerColor { get; set; }

	[JsonProperty("marker_scale")]
	public float MarkerScale { get; set; }

	[JsonProperty("dimension")]
	public uint Dimension { get; set; }

	public InteriorPositionConfig(string name, uint blipSprite, byte blipColor, float blipScale, Vector3 exteriorPosition, Vector3 interiorPosition, Color markerColor, float markerScale, uint dimension)
	{
		Name = name;
		BlipSprite = blipSprite;
		BlipColor = blipColor;
		BlipScale = blipScale;
		ExteriorPosition = exteriorPosition;
		InteriorPosition = interiorPosition;
		MarkerColor = markerColor;
		MarkerScale = markerScale;
		Dimension = dimension;
	}

	public void GTAElements()
	{
		NAPI.Blip.CreateBlip(BlipSprite, ExteriorPosition, BlipScale, BlipColor, Name, byte.MaxValue, 0f, shortRange: true, 0, 0u);
		CreateColshape(ExteriorPosition, isExterior: true);
		CreateColshape(InteriorPosition, isExterior: false);
		void CreateColshape(Vector3 position, bool isExterior)
		{
			uint dimension = ((!isExterior) ? Dimension : 0u);
			ExtColShape extColShape = CustomColShape.CreateCylinderColShape(position, 2f, 2f, dimension, ColShapeEnums.MarketPlaceInterior, isExterior ? 1 : 0);
			extColShape.OnEntityEnterColShape += (ColShape s, Player e) =>
			{
				if (e is ExtPlayer extPlayer)
				{
					extPlayer.SetData("InteriorPositionConfig", this);
				}
			};
			extColShape.OnEntityExitColShape += (ColShape s, Player e) =>
			{
				if (e is ExtPlayer extPlayer)
				{
					extPlayer.ResetData("InteriorPositionConfig");
				}
			};
			NAPI.Marker.CreateMarker(MarkerType.VerticalCylinder, position - new Vector3(0f, 0f, 1f), new Vector3(), new Vector3(), MarkerScale, MarkerColor, bobUpAndDown: false, dimension);
		}
	}

	public void Interaction(ExtPlayer player, bool isExterior)
	{
		Vector3 position = InteriorPosition;
		uint newDimension = Dimension;
		if (!isExterior)
		{
			position = ExteriorPosition;
			newDimension = 0u;
			player.ResetData(Shared.IN_INTERIOR);
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				characterData.ExteriorPos = ExteriorPosition;
			}
		}
		else
		{
			player.SetData(Shared.IN_INTERIOR, this);
			CharacterData characterData2 = player.GetCharacterData();
			if (characterData2 != null)
			{
				characterData2.ExteriorPos = new Vector3();
			}
		}
		TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, position, newDimension, instancedFullVoiceAndRadioReset: false);
		CustomColShape.ClearPlayerInteractionState(player);
		CustomColShape.BindInteraction(player, ColShapeEnums.MarketPlaceInterior, (!isExterior) ? 1 : 0);
	}

	[Interaction(ColShapeEnums.MarketPlaceInterior, false, false)]
	public static void OnInteraction(ExtPlayer player, int type)
	{
		if (!(player == null) && Main.SafeEntityExists(player) && player.HasData("InteriorPositionConfig"))
		{
			player.GetData<InteriorPositionConfig>("InteriorPositionConfig")?.Interaction(player, type == 1);
		}
	}
}
