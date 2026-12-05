using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Anticheat;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;

namespace NeptuneEvo.Character;

public static class Repository
{
	public static string[] LoginsBlck = new string[1] { "fensy1337" };

	public static bool IsCharacterData([NotNullWhen(true)] this ExtPlayer? player)
	{
		if ((object)player == null)
		{
			return false;
		}
		return player.CharacterData != null;
	}

	public static bool IsPersistablePosition(Vector3? pos)
	{
		if (pos == null || pos == null)
		{
			return false;
		}
		if (float.IsNaN(pos.X) || float.IsNaN(pos.Y) || float.IsNaN(pos.Z) || float.IsInfinity(pos.X) || float.IsInfinity(pos.Y) || float.IsInfinity(pos.Z))
		{
			return false;
		}
		if (pos.Z < -40f || pos.Z > 500f)
		{
			return false;
		}
		return true;
	}

	private static bool IsLikelyFallingOrUndermap(Vector3 raw, Vector3? trusted)
	{
		if (!IsPersistablePosition(raw))
		{
			return true;
		}
		if (trusted == null || trusted == null || !IsPersistablePosition(trusted))
		{
			return false;
		}
		if (raw.DistanceTo2D(trusted) > 40f)
		{
			return false;
		}
		return trusted.Z - raw.Z >= 15f;
	}

	public static CharacterData? GetCharacterData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.CharacterData;
		}
		return null;
	}

	private static bool IsSpawnHandshakeActive(SessionData? sessionData)
	{
		if (sessionData != null)
		{
			return sessionData.SpawnOutcome == SpawnOutcome.Pending;
		}
		return false;
	}

	private static Vector3 ResolvePersistWorldPosition(ExtPlayer player, CharacterData characterData, SessionData? sessionData)
	{
		if (!characterData.IsSpawned)
		{
			return characterData.SpawnPos;
		}
		if (characterData.InsideHouseID != -1)
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == characterData.InsideHouseID);
			if (house != null)
			{
				return house.Position + new Vector3(0.0, 0.0, 1.12);
			}
		}
		else
		{
			if (characterData.InsideGarageID != -1)
			{
				return GarageManager.Garages[characterData.InsideGarageID].Position + new Vector3(0.0, 0.0, 1.12);
			}
			if (characterData.ExteriorPos != new Vector3())
			{
				return characterData.ExteriorPos + new Vector3(0.0, 0.0, 1.12);
			}
			if (characterData.TuningShop != -1)
			{
				return BusinessManager.BizList[characterData.TuningShop].EnterPoint + new Vector3(0.0, 0.0, 1.12);
			}
			if (characterData.InsideOrganizationID != -1)
			{
				return FamilyWarehouseConfig.FromSlot((int)(player.Dimension - 700000))?.Entrance ?? new Vector3(-112.8262, -605.96387, 36.280712);
			}
			if (characterData.InCasino)
			{
				return new Vector3(925.845, 52.97, 81.17576);
			}
			if (characterData.IsInPostalStock)
			{
				return new Vector3(132.9969, 96.3529, 83.5076);
			}
		}
		Vector3 position = player.Position;
		if (!IsPersistablePosition(position) || IsLikelyFallingOrUndermap(position, characterData.CurPosition))
		{
			Vector3 curPosition = characterData.CurPosition;
			if ((object)curPosition != null && IsPersistablePosition(curPosition))
			{
				return curPosition;
			}
			if (IsPersistablePosition(characterData.SpawnPos))
			{
				return characterData.SpawnPos;
			}
			Vector3 vector = sessionData?.LastVerifiedWorldPosition;
			if ((object)vector != null)
			{
				Vector3 vector2 = vector;
				if (IsPersistablePosition(vector2))
				{
					return vector2;
				}
			}
		}
		return position;
	}

	public static void SavePlayerPosition(this ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		CharacterData characterData = player.CharacterData;
		if (characterData == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if ((sessionData == null || !sessionData.AdminData.VanishMode) && !IsSpawnHandshakeActive(sessionData))
		{
			characterData.CurPosition = ResolvePersistWorldPosition(player, characterData, sessionData);
			if (characterData.IsSpawned && !characterData.IsAlive)
			{
				characterData.CurPosition = Ems.emsCheckpoints[2];
				characterData.Health = 20;
				characterData.Armor = 0;
			}
			else
			{
				characterData.Health = player.Health;
				characterData.Armor = NeptuneEvo.Chars.Repository.ResolveEquippedBodyArmorHp(player, player.Armor);
			}
		}
	}

	public static List<ExtPlayer> GetPlayers()
	{
		return Main.GetCharactersSnapshot();
	}

	public static void SetDefaultSkin(this ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			PedHash model = (characterData.Gender ? PedHash.FreemodeMale01 : PedHash.FreemodeFemale01);
			AnticheatTac.SyncExpectedSkin(player, (uint)model);
			player.setSkin(model);
			Customization.ApplyCharacter(player);
		}
	}

	public static MissionData? GetMissionData(this ExtPlayer player)
	{
		if (player != null)
		{
			return player.MissionData;
		}
		return null;
	}
}
