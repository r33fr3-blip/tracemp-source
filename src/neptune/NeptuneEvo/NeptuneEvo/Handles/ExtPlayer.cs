using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Quests.Models;
using NeptuneEvo.Table.Tasks.Models;
using RAGE;

namespace NeptuneEvo.Handles;

public class ExtPlayer : Player
{
	private int _startGameStarted;

	private int _connectHandshakeStarted;

	private string? CharacterName;

	private int UUID;

	public SessionData? SessionData;

	public bool IsRestartSaveCharacterData;

	public CharacterData? CharacterData;

	public bool IsRestartSaveAccountData;

	public bool OutgoingSyncDisabled;

	public AccountData? AccountData;

	public List<ExtColShapeData>? ColShapesData;

	public PlayerCustomization? Customization;

	public PlayerQuestModel? Quest;

	public ConcurrentDictionary<int, InventoryItemData>? Accessories;

	public PedHash Skin = PedHash.Skidrow01AMM;

	public BattlePassData? BattlePassData;

	public MissionData? MissionData;

	public PhoneData? PhoneData;

	public KeyClampData? KeyClampData;

	public OrganizationMemberData? OrganizationData;

	public FractionMemberData? FractionData;

	public TableTaskPlayerData[]? OrganizationTasksData;

	public TableTaskPlayerData[]? FractionTasksData;

	internal bool TryBeginStartGame()
	{
		return Interlocked.CompareExchange(ref _startGameStarted, 1, 0) == 0;
	}

	internal bool TryBeginConnectHandshake()
	{
		return Interlocked.CompareExchange(ref _connectHandshakeStarted, 1, 0) == 0;
	}

	public ExtPlayer(NetHandle handle)
		: base(handle)
	{
	}

	public new void SetSharedData(string key, object? value)
	{
		Trigger.SetSharedData(this, key, value);
	}

	public static ExtPlayer? FromPlayer(Player player)
	{
		if (player == null || !player.Exists)
		{
			return null;
		}
		if (player is ExtPlayer result)
		{
			return result;
		}
		NetHandle handle = player.Handle;
		try
		{
			ExtPlayer extPlayer = Entities.Players.All.OfType<ExtPlayer>().FirstOrDefault((ExtPlayer p) => p.Handle == handle);
			if (extPlayer != null)
			{
				return extPlayer;
			}
			return new ExtPlayer(handle);
		}
		catch
		{
			return null;
		}
	}

	public static ExtPlayer? FromEntity(Entity? entity)
	{
		if (entity == null || !entity.Exists)
		{
			return null;
		}
		if (entity is ExtPlayer result)
		{
			return result;
		}
		if (entity is Player player)
		{
			return FromPlayer(player);
		}
		return null;
	}

	public bool IsTimeouted(string nameTimeout, int time)
	{
		nameTimeout += ".timeout";
		if (!HasData(nameTimeout))
		{
			SetData(nameTimeout, DateTime.Now);
			return true;
		}
		if (DateTime.Now > GetData<DateTime>(nameTimeout).AddSeconds(time))
		{
			SetData(nameTimeout, DateTime.Now);
			return true;
		}
		return false;
	}

	public void SetName(string name)
	{
		CharacterName = name;
		if (SessionData != null)
		{
			SessionData.Name = name;
		}
	}

	public string GetName()
	{
		return CharacterName ?? string.Empty;
	}

	public void SetUUID(int uuid)
	{
		UUID = uuid;
	}

	public int GetUUID()
	{
		return UUID;
	}

	public int GetOfferIdentityId()
	{
		CharacterData characterData = CharacterData;
		if (characterData != null && characterData.UUID >= 0)
		{
			return characterData.UUID;
		}
		int uUID = GetUUID();
		if (uUID >= 0)
		{
			return uUID;
		}
		return Value;
	}

	public string GetOfferIdentityString()
	{
		return GetOfferIdentityId().ToString();
	}

	public void SetSessionData(SessionData sessionData)
	{
		SessionData = sessionData;
	}

	public void SetCharacterData(CharacterData characterData)
	{
		CharacterData = characterData;
	}

	public bool SetAccountData(AccountData accountData, SessionData sourceSession)
	{
		if (accountData.AccountId <= 0 || AccountData != null || CharacterData != null || sourceSession.DisconnectSaveSessionId != 0L || SessionData != sourceSession || !sourceSession.IsConnect || sourceSession.EventsRejected || sourceSession.LifecycleToken.IsCancellationRequested || !Main.PlayerIdToEntity.TryGetValue(Value, out ExtPlayer value) || (object)value != this)
		{
			return false;
		}
		long num = DurableDisconnectSave.TryReserveAccountSession(accountData.AccountId);
		if (num <= 0)
		{
			return false;
		}
		sourceSession.DisconnectSaveSessionId = num;
		sourceSession.DisconnectSaveAccountId = accountData.AccountId;
		AccountData = accountData;
		return true;
	}

	public bool ClearAccountData(AccountData accountData, SessionData sourceSession)
	{
		if (AccountData != accountData || SessionData != sourceSession)
		{
			return false;
		}
		AccountData = null;
		if (CharacterData == null)
		{
			DurableDisconnectSave.ReleaseAccountSession(sourceSession.DisconnectSaveSessionId);
			sourceSession.DisconnectSaveSessionId = 0L;
			sourceSession.DisconnectSaveAccountId = 0L;
		}
		return true;
	}

	public void AddColShapeData(ExtColShapeData сolShapeData)
	{
		if (ColShapesData == null)
		{
			ColShapesData = new List<ExtColShapeData>();
		}
		if (InteractionCollection.isFunction(сolShapeData.ColShapeId.ToString()))
		{
			ColShapesData.Add(сolShapeData);
		}
		else
		{
			ColShapesData.Insert(0, сolShapeData);
		}
	}

	public void DeleteColShapeData(ExtColShapeData сolShapeData)
	{
		if (ColShapesData != null && ColShapesData.Contains(сolShapeData))
		{
			ColShapesData.Remove(сolShapeData);
		}
	}

	public void SetCustomization(PlayerCustomization сustomization)
	{
		Customization = сustomization;
	}

	public void SelectQuest(PlayerQuestModel quest)
	{
		Quest = quest;
	}

	public void ClearQuest()
	{
		Quest = null;
	}

	public void SetAccessories(int slotId, InventoryItemData item)
	{
		if (Accessories == null)
		{
			Accessories = new ConcurrentDictionary<int, InventoryItemData>();
		}
		Accessories[slotId] = item;
	}

	public void DeleteAccessories(int slotId)
	{
		if (Accessories != null && Accessories.ContainsKey(slotId))
		{
			Accessories.TryRemove(slotId, out InventoryItemData _);
		}
	}

	public bool IsAccessories(int slotId)
	{
		if (Accessories != null)
		{
			return Accessories.ContainsKey(slotId);
		}
		return false;
	}

	public void ClearAccessories()
	{
		Accessories = null;
	}

	public PedHash GetSkin()
	{
		return Skin;
	}

	public void SetBattlePassData(BattlePassData battlePassData)
	{
		BattlePassData = battlePassData;
	}

	public void SetMissionTask(MissionData missionData)
	{
		MissionData = missionData;
	}

	public void SetPhoneData(PhoneData phoneData)
	{
		PhoneData = phoneData;
	}

	public void SetKeyClampData(KeyClampData? keyClampData = null)
	{
		KeyClampData = keyClampData;
	}

	public void SetOrganizationData(OrganizationMemberData? organizationData = null)
	{
		OrganizationData = organizationData;
	}

	public void SetFractionData(FractionMemberData? fractionData = null)
	{
		FractionData = fractionData;
	}
}
