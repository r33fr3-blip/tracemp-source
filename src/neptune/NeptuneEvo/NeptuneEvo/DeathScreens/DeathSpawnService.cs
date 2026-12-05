using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Organizations.Create;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Premium;
using Redage.SDK;

namespace NeptuneEvo.DeathScreens;

public static class DeathSpawnService
{
	public static bool HasAccess(ExtPlayer player)
	{
		CharacterData characterData = player.GetCharacterData();
		SessionData sessionData = player.GetSessionData();
		if (characterData != null && sessionData != null && NeptuneEvo.Premium.Repository.GetBenefits(player).ChooseDeathSpawn && player.Dimension == 0 && characterData.ArrestTime <= 0 && characterData.DemorganTime <= 0)
		{
			return sessionData.InAirsoftLobby < 0;
		}
		return false;
	}

	public static List<DeathSpawnOption> Options(ExtPlayer player)
	{
		List<DeathSpawnOption> list = new List<DeathSpawnOption>();
		if (!HasAccess(player))
		{
			return list;
		}
		list.Add(new DeathSpawnOption("hospital", "Больница", "hospital", new Vector3()));
		int uuid = player.GetUUID();
		foreach (House item in from h in HouseManager.Houses
			where h.OwnerUuid == uuid || h.Roommates.ContainsKey(uuid)
			orderby h.ID
			select h)
		{
			if (SpawnPlacementResolver.IsFiniteWorldPos(item.Position))
			{
				bool flag = item.Type >= 0 && item.Type < HouseManager.HouseTypeList.Count && HouseManager.HouseTypeList[item.Type].Name.Contains("Квартир", StringComparison.OrdinalIgnoreCase);
				list.Add(new DeathSpawnOption($"house_{item.ID}", string.Format("{0} №{1}", flag ? "Квартира" : "Дом", item.ID), flag ? "apartment" : "house", item.Position + new Vector3(0.0, 0.0, 1.12)));
			}
		}
		int fractionId = player.GetFractionId();
		if (fractionId > 0 && Manager.FractionSpawns.TryGetValue(fractionId, out Vector3 value) && SpawnPlacementResolver.IsFiniteWorldPos(value))
		{
			list.Add(new DeathSpawnOption("organization", "Организация", "organization", value + new Vector3(0.0, 0.0, 1.12)));
		}
		OrganizationData organizationData = player.GetOrganizationData();
		if (organizationData != null && !organizationData.IsFrozen())
		{
			House houseById = HouseManager.GetHouseById(organizationData.HouseId);
			if (houseById != null && houseById.OwnerUuid == organizationData.OwnerUUID && SpawnPlacementResolver.IsFiniteWorldPos(houseById.Position))
			{
				list.Add(new DeathSpawnOption("family", "Дом семьи", "family", houseById.Position + new Vector3(0.0, 0.0, 1.12)));
			}
			if (organizationData.OfficeSlotId > 0 && Config.GetOffice(organizationData.OfficeSlotId) != null)
			{
				list.Add(new DeathSpawnOption("office", "Офис семьи", "organization", Config.ResolveOrgMapPosition(organizationData) + new Vector3(0.0, 0.0, 1.12)));
			}
		}
		return list;
	}

	public static void Select(ExtPlayer player, string id, int epoch)
	{
		DeathData deathData = player.GetSessionData()?.DeathData;
		if (deathData != null && deathData.DeathEpoch == epoch && deathData.InDeath && !deathData.HospitalTransitionStarted)
		{
			if (deathData.HospitalChoiceMade)
			{
				Ems.OnHospitalDialogCallback(player, 2, epoch);
			}
			else if (!Options(player).Any((DeathSpawnOption option) => option.Id == id) || deathData.DeathTimerEndsAt <= DateTime.UtcNow)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Это место возрождения недоступно.", 3000);
				Ems.ReopenHospitalDialog(player);
			}
			else
			{
				deathData.RespawnId = id;
				Ems.OnHospitalDialogCallback(player, 2, epoch);
			}
		}
	}

	public static bool TryResolve(ExtPlayer player, out Vector3 position)
	{
		string id = player.GetSessionData()?.DeathData.RespawnId;
		DeathSpawnOption deathSpawnOption = ((id != "hospital") ? Options(player).FirstOrDefault((DeathSpawnOption item) => item.Id == id) : null);
		position = deathSpawnOption?.Position ?? new Vector3();
		return deathSpawnOption != null;
	}
}
