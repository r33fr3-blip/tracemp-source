using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core.Demorgan;
using NeptuneEvo.Events.Fensy;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class SpawnPlacementResolver
{
	private static readonly nLog Log = new nLog("SpawnPlacementResolver");

	public const float OwnedAnchorRadiusM = 25f;

	public const float UndermapAnchorMinDz = 8f;

	private const float WorldXyLimit = 10000f;

	public const float WorldZMin = -40f;

	private const float WorldZMax = 2500f;

	public static bool IsFiniteWorldPos([NotNullWhen(true)] Vector3? pos)
	{
		if (pos == null || pos == null)
		{
			return false;
		}
		if (float.IsNaN(pos.X) || float.IsNaN(pos.Y) || float.IsNaN(pos.Z) || float.IsInfinity(pos.X) || float.IsInfinity(pos.Y) || float.IsInfinity(pos.Z))
		{
			return false;
		}
		if (Math.Abs(pos.X) > 10000f || Math.Abs(pos.Y) > 10000f)
		{
			return false;
		}
		if (pos.Z < -40f || pos.Z > 2500f)
		{
			return false;
		}
		return true;
	}

	public static Vector3 NormalizeOwnedPropertyZ(int ownerUuid, Vector3 pos)
	{
		if (!IsFiniteWorldPos(pos) || ownerUuid <= 0)
		{
			return pos;
		}
		float? num = TryFindNearbyOwnedAnchorZ(ownerUuid, pos);
		if (!num.HasValue)
		{
			return pos;
		}
		if (pos.Z >= num.Value - 8f)
		{
			return pos;
		}
		return new Vector3(pos.X, pos.Y, num.Value);
	}

	public static SpawnPlacement ResolveSpawnPlacement(ExtPlayer player, CharacterData characterData, string spawnId)
	{
		if (spawnId == null)
		{
			spawnId = "last";
		}
		if (characterData.ArrestTime > 0)
		{
			return new SpawnPlacement(characterData.ArrestType switch
			{
				1 => Sheriff.GetPrisonPosition(characterData.UUID), 
				2 => Sheriff.GetPrisonPosition(characterData.UUID), 
				_ => Police.GetPrisonPosition(characterData.UUID), 
			}, 0u, SpawnSourceKind.Arrest, spawnId);
		}
		if (characterData.DemorganTime > 0)
		{
			return new SpawnPlacement(DemorganConfig.KupolMiddle, 1337u, SpawnSourceKind.Demorgan, spawnId);
		}
		float? anchorZ = null;
		Vector3 vector;
		SpawnSourceKind sourceKind;
		switch (spawnId)
		{
		case "default":
		{
			Vector3 vector2 = PickStoredPos(characterData);
			if (!IsFiniteWorldPos(vector2))
			{
				vector2 = Customization.GetSpawnPos(0);
			}
			vector = Customization.GetSpawnPos(Customization.GetNearestSpawnId(vector2));
			sourceKind = SpawnSourceKind.Default;
			break;
		}
		case "0":
		case "last":
			vector = PickStoredPos(characterData);
			if (!IsFiniteWorldPos(vector))
			{
				vector = Customization.GetSpawnPos(Customization.GetNearestSpawnId(Customization.GetSpawnPos(0)));
				sourceKind = SpawnSourceKind.Canonical;
				break;
			}
			anchorZ = TryFindNearbyOwnedAnchorZ(player, vector);
			if (anchorZ.HasValue)
			{
				vector = new Vector3(vector.X, vector.Y, anchorZ.Value);
			}
			sourceKind = SpawnSourceKind.Last;
			break;
		case "1":
		case "organization":
		{
			int fractionId2 = player.GetFractionId();
			if (fractionId2 != 0 && Manager.FractionSpawns.ContainsKey(fractionId2))
			{
				vector = Manager.FractionSpawns[fractionId2];
				sourceKind = SpawnSourceKind.Fraction;
				break;
			}
			vector = PickStoredPos(characterData);
			sourceKind = SpawnSourceKind.Last;
			if (IsFiniteWorldPos(vector))
			{
				anchorZ = TryFindNearbyOwnedAnchorZ(player, vector);
			}
			if (anchorZ.HasValue)
			{
				vector = new Vector3(vector.X, vector.Y, anchorZ.Value);
			}
			break;
		}
		case "family":
		{
			int fractionId = player.GetFractionId();
			OrganizationData organizationData = player.GetOrganizationData();
			if (organizationData != null)
			{
				if (organizationData.HouseId != -1)
				{
					House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
					vector = ((house == null || !(house.Position != null)) ? new Vector3(-774.045, 311.2569, 85.70606) : (house.Position + new Vector3(0f, 0f, 1.12f)));
				}
				else
				{
					vector = new Vector3(-774.045, 311.2569, 85.70606);
				}
				sourceKind = SpawnSourceKind.Family;
				break;
			}
			if (fractionId != 0 && Manager.FractionSpawns.ContainsKey(fractionId))
			{
				vector = Manager.FractionSpawns[fractionId];
				sourceKind = SpawnSourceKind.Fraction;
				break;
			}
			vector = PickStoredPos(characterData);
			sourceKind = SpawnSourceKind.Last;
			if (IsFiniteWorldPos(vector))
			{
				anchorZ = TryFindNearbyOwnedAnchorZ(player, vector);
			}
			if (anchorZ.HasValue)
			{
				vector = new Vector3(vector.X, vector.Y, anchorZ.Value);
			}
			break;
		}
		case "2":
		case "house":
		case "apartment":
		{
			if (TryResolveHouseSpawnPosition(player, characterData, spawnId, out Vector3 position2))
			{
				vector = position2;
				sourceKind = SpawnSourceKind.House;
				break;
			}
			vector = PickStoredPos(characterData);
			sourceKind = SpawnSourceKind.Last;
			if (IsFiniteWorldPos(vector))
			{
				anchorZ = TryFindNearbyOwnedAnchorZ(player, vector);
			}
			if (anchorZ.HasValue)
			{
				vector = new Vector3(vector.X, vector.Y, anchorZ.Value);
			}
			break;
		}
		default:
		{
			if (TryResolveHouseSpawnPosition(player, characterData, spawnId, out Vector3 position))
			{
				vector = position;
				sourceKind = SpawnSourceKind.House;
				break;
			}
			if (int.TryParse(spawnId, out var result) && result >= 0 && result < Customization.SpawnPoints.Length)
			{
				vector = Customization.SpawnPoints[result].PlayerPosition;
				sourceKind = SpawnSourceKind.SpawnPoint;
				break;
			}
			vector = PickStoredPos(characterData);
			sourceKind = SpawnSourceKind.World;
			if (IsFiniteWorldPos(vector))
			{
				anchorZ = TryFindNearbyOwnedAnchorZ(player, vector);
			}
			if (anchorZ.HasValue)
			{
				vector = new Vector3(vector.X, vector.Y, anchorZ.Value);
			}
			break;
		}
		}
		if (!IsFiniteWorldPos(vector))
		{
			vector = Customization.GetSpawnPos(Customization.GetNearestSpawnId(Customization.GetSpawnPos(0)));
			sourceKind = SpawnSourceKind.Canonical;
			anchorZ = null;
		}
		else if (vector.Z < -40f)
		{
			Log.Write($"ResolveSpawnPlacement undermap fallback spawnId={spawnId} z={vector.Z:F2}", nLog.Type.Warn);
			vector = ResolveNearestCanonical(vector, spawnId).Position;
			sourceKind = SpawnSourceKind.Canonical;
			anchorZ = null;
		}
		uint dimension = ResolveDimension(characterData, vector);
		return new SpawnPlacement(vector, dimension, sourceKind, spawnId, anchorZ);
	}

	public static SpawnPlacement ResolveNearestCanonical(Vector3 nearPos, string spawnId)
	{
		return new SpawnPlacement(Customization.GetSpawnPos(Customization.GetNearestSpawnId(IsFiniteWorldPos(nearPos) ? nearPos : Customization.GetSpawnPos(0))), 0u, SpawnSourceKind.Canonical, spawnId ?? "default");
	}

	public static Vector3 ResolveVoidRescuePosition(CharacterData characterData, Vector3? lastVerified)
	{
		if (lastVerified != null && IsFiniteWorldPos(lastVerified))
		{
			return lastVerified;
		}
		if (characterData != null)
		{
			if (IsFiniteWorldPos(characterData.SpawnPos))
			{
				return characterData.SpawnPos;
			}
			if (characterData.CurPosition != null && IsFiniteWorldPos(characterData.CurPosition))
			{
				return Customization.GetSpawnPos(Customization.GetNearestSpawnId(characterData.CurPosition));
			}
		}
		return Customization.GetSpawnPos(0);
	}

	public static float? TryFindNearbyOwnedAnchorZ(ExtPlayer player, Vector3 pos)
	{
		if (player == null || !IsFiniteWorldPos(pos))
		{
			return null;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return null;
		}
		return TryFindNearbyOwnedAnchorZ(characterData.UUID, pos);
	}

	public static float? TryFindNearbyOwnedAnchorZ(int ownerUuid, Vector3 pos)
	{
		if (ownerUuid <= 0 || !IsFiniteWorldPos(pos))
		{
			return null;
		}
		float num = 25f;
		float? result = null;
		foreach (House ownedHouse in HouseManager.GetOwnedHouses(ownerUuid))
		{
			if (ownedHouse == null || ownedHouse.Position == null)
			{
				continue;
			}
			float num2 = pos.DistanceTo2D(ownedHouse.Position);
			if (num2 <= num)
			{
				num = num2;
				result = ownedHouse.Position.Z;
			}
			Garage garageData = ownedHouse.GetGarageData();
			if (garageData != null && !(garageData.Position == null))
			{
				num2 = pos.DistanceTo2D(garageData.Position);
				if (num2 <= num)
				{
					num = num2;
					result = garageData.Position.Z;
				}
			}
		}
		return result;
	}

	public static bool TryResolveHouseSpawnPosition(ExtPlayer player, CharacterData characterData, string spawnId, out Vector3 position)
	{
		position = new Vector3();
		if (player == null || characterData == null || string.IsNullOrEmpty(spawnId))
		{
			return false;
		}
		House house = null;
		switch (spawnId)
		{
		case "house":
		case "apartment":
		case "2":
			house = HouseManager.GetHouse(player);
			break;
		default:
		{
			if (spawnId.StartsWith("house_", StringComparison.Ordinal) && int.TryParse(spawnId.AsSpan(6), out var result))
			{
				house = HouseManager.GetHouseByIdForOwner(result, characterData.UUID);
			}
			break;
		}
		}
		if (house == null || house.Position == null)
		{
			return false;
		}
		position = house.Position + new Vector3(0f, 0f, 1.12f);
		return true;
	}

	public static Vector3 PickStoredPos(CharacterData characterData)
	{
		if (IsFiniteWorldPos(characterData.SpawnPos))
		{
			return characterData.SpawnPos;
		}
		if (characterData.CurPosition != null && characterData.CurPosition != null && IsFiniteWorldPos(characterData.CurPosition))
		{
			return characterData.CurPosition;
		}
		return Customization.GetSpawnPos(0);
	}

	private static uint ResolveDimension(CharacterData characterData, Vector3 position)
	{
		string questName = "zadanie2";
		QuestData questData = characterData.QuestsData?.FirstOrDefault((QuestData q) => q.ActorName == questName);
		if (questData != null && questData.Status == 1 && !string.IsNullOrEmpty(questData.Data) && questData.Data != "0")
		{
			return 0u;
		}
		if (characterData.DemorganTime > 0)
		{
			return 1337u;
		}
		if (ElfQuestSystem.IsWinterIslandPosition(position))
		{
			return 66u;
		}
		return 0u;
	}
}
