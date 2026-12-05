using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory.Consumables;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars.WeaponAttachments;

public class Controller
{
	private class AttachedObject
	{
		public int Slot { get; set; }

		public int SqlId { get; set; }

		public uint Model { get; set; }

		public int Bone { get; set; }

		public Vector3 PosOffset { get; set; }

		public Vector3 RotOffset { get; set; }

		public List<uint>? ComponentsData { get; set; }

		public AttachedObject(int slot, int sqlId, uint model, int bone, Vector3 pos, Vector3 rot, List<uint> componentsData)
		{
			Slot = slot;
			SqlId = sqlId;
			Model = model;
			Bone = bone;
			PosOffset = pos;
			RotOffset = rot;
			ComponentsData = componentsData;
		}
	}

	private class AttachWepaonCoordinates
	{
		public WeaponAttachmentType WeaponAttachmentType { get; set; }

		public Vector3 Position { get; set; }

		public Vector3 Rotation { get; set; }

		public int Bone { get; set; }

		public AttachWepaonCoordinates(WeaponAttachmentType weaponAttachmentType, Vector3 position, Vector3 rotation, int bone)
		{
			WeaponAttachmentType = weaponAttachmentType;
			Position = position;
			Rotation = rotation;
			Bone = bone;
		}

		public static AttachWepaonCoordinates? GetAttachWepaonCoordinates(WeaponAttachmentType weaponAttachmentType)
		{
			return _attachmentWepaonCoordinates.Find((AttachWepaonCoordinates x) => x.WeaponAttachmentType == weaponAttachmentType);
		}
	}

	private enum WeaponAttachmentType
	{
		PistolAttachment = 1,
		SMGAttachment,
		ShotgunAttachment,
		RifleAttachment,
		SniperAttachment
	}

	private static nLog Logger = new nLog("Controller");

	private static readonly string DATA_NAME = "weapon.attachments";

	private static readonly int COUNT_OF_SLOTS = 5;

	private static readonly List<AttachWepaonCoordinates> _attachmentWepaonCoordinates = new List<AttachWepaonCoordinates>
	{
		new AttachWepaonCoordinates(WeaponAttachmentType.PistolAttachment, new Vector3(0.02, 0.06, 0.1), new Vector3(-100.0, 0.0, 0.0), 51826),
		new AttachWepaonCoordinates(WeaponAttachmentType.SMGAttachment, new Vector3(0.08, 0.03, -0.1), new Vector3(-80.77, 0.0, 0.0), 58271),
		new AttachWepaonCoordinates(WeaponAttachmentType.ShotgunAttachment, new Vector3(-0.1, -0.15, 0.11), new Vector3(-180.0, 0.0, 0.0), 24818),
		new AttachWepaonCoordinates(WeaponAttachmentType.RifleAttachment, new Vector3(-0.1, -0.15, -0.13), new Vector3(0.0, 0.0, 3.5), 24818),
		new AttachWepaonCoordinates(WeaponAttachmentType.SniperAttachment, new Vector3(-0.1, -0.15, 0.11), new Vector3(-180.0, 0.0, 0.0), 24818)
	};

	private static Dictionary<ItemId, WeaponAttachmentType> _weaponAttachments = new Dictionary<ItemId, WeaponAttachmentType>
	{
		{
			ItemId.TacticalSMG,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.BattleRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.Pistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.CombatPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.Pistol50,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.SNSPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.HeavyPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.VintagePistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.MarksmanPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.Revolver,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.APPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.FlareGun,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.DoubleAction,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.PistolMk2,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.SNSPistolMk2,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.RevolverMk2,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.StunGun,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.CeramicPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.NavyRevolver,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.SupernaturalRevolver,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.RayPistol,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.Glock,
			WeaponAttachmentType.PistolAttachment
		},
		{
			ItemId.MachinePistol,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.MicroSMG,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.SMG,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.AssaultSMG,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.CombatPDW,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.MiniSMG,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.SMGMk2,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.CompactRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.RayCarbine,
			WeaponAttachmentType.SMGAttachment
		},
		{
			ItemId.MG,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.CombatMG,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.CombatMGMk2,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.Gusenberg,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.AssaultRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.CarbineRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.AdvancedRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.SpecialCarbine,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.BullpupRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.AssaultRifleMk2,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.CarbineRifleMk2,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.SpecialCarbineMk2,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.BullpupRifleMk2,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.MilitaryRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.HeavyRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.CombatRifle,
			WeaponAttachmentType.RifleAttachment
		},
		{
			ItemId.SniperRifle,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.HeavySniper,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.MarksmanRifle,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.HeavySniperMk2,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.MarksmanRifleMk2,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.PrecisionRifle,
			WeaponAttachmentType.SniperAttachment
		},
		{
			ItemId.PumpShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.SawnOffShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.BullpupShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.AssaultShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.Musket,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.HeavyShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.DoubleBarrelShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.SweeperShotgun,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.PumpShotgunMk2,
			WeaponAttachmentType.ShotgunAttachment
		},
		{
			ItemId.CombatShotgun,
			WeaponAttachmentType.ShotgunAttachment
		}
	};

	private static WeaponAttachmentType GetWeaponAttachmentTypeByItemType(ItemId itemId)
	{
		return _weaponAttachments[itemId];
	}

	private static bool TryBuildAttachedObject(ExtPlayer player, InventoryItemData item, int slot, out AttachedObject? attObj)
	{
		attObj = null;
		if (item == null || item.ItemId == ItemId.Debug)
		{
			return false;
		}
		if (!_weaponAttachments.ContainsKey(item.ItemId))
		{
			return false;
		}
		if (!Repository.ItemsInfo.ContainsKey(item.ItemId))
		{
			return false;
		}
		if (Repository.ItemsInfo[item.ItemId].functionType != newItemType.Weapons && Repository.ItemsInfo[item.ItemId].functionType != newItemType.MeleeWeapons)
		{
			return false;
		}
		WeaponRepository.Hash hash = WeaponRepository.GetHash(item.ItemId.ToString());
		AttachWepaonCoordinates attachWepaonCoordinates = AttachWepaonCoordinates.GetAttachWepaonCoordinates(GetWeaponAttachmentTypeByItemType(item.ItemId));
		if (attachWepaonCoordinates == null)
		{
			return false;
		}
		List<uint> components = WeaponComponents.GetComponents(player, item, (uint)hash);
		attObj = new AttachedObject(slot, item.SqlId, (uint)hash, attachWepaonCoordinates.Bone, attachWepaonCoordinates.Position, attachWepaonCoordinates.Rotation, components);
		return true;
	}

	private static int GetActiveSlotIndex(ExtPlayer player)
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData?.ActiveWeap != null && sessionData.ActiveWeap.Item != null && sessionData.ActiveWeap.Index >= 0)
		{
			return sessionData.ActiveWeap.Index;
		}
		return -1;
	}

	public static void SyncFromFastSlots(ExtPlayer player)
	{
		if (!(player == null))
		{
			Trigger.SetMainTask(() =>
			{
				SyncFromFastSlotsOnMain(player);
			}, "SyncFromFastSlots", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponAttachments\\Controller.cs", 139);
		}
	}

	public static void SyncFromFastSlotsAfterExit(ExtPlayer player)
	{
		if (player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		int playerId = player.Value;
		int generation = sessionData.SessionGeneration;
		int uuid = player.GetUUID();
		Trigger.SetMainTask(() =>
		{
			try
			{
				if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetUUID() == uuid)
				{
					if (player2.IsInVehicle)
					{
						Timers.StartOnce(250, () =>
						{
							Trigger.SetMainTask(() =>
							{
								if (Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player3) && player3.GetUUID() == uuid)
								{
									SyncFromFastSlotsOnMain(player3);
								}
							}, "SyncFromFastSlotsAfterExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponAttachments\\Controller.cs", 160);
						}, isnapitask: true, "SyncFromFastSlotsAfterExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponAttachments\\Controller.cs", 160);
					}
					else
					{
						SyncFromFastSlotsOnMain(player2);
					}
				}
			}
			catch (Exception arg)
			{
				Logger.Write($"SyncFromFastSlotsAfterExit: {arg}", nLog.Type.Error);
			}
		}, "SyncFromFastSlotsAfterExit", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponAttachments\\Controller.cs", 152);
	}

	private static void SyncFromFastSlotsOnMain(ExtPlayer player)
	{
		try
		{
			if (player == null || !player.Exists)
			{
				return;
			}
			ParachuteItemService.SyncFromFastSlots(player);
			SessionData sessionData = player.GetSessionData();
			string text;
			if (player.IsInVehicle || player.Health <= 0 || (sessionData != null && sessionData.DeathData?.InDeath == true) || (sessionData != null && sessionData.DeathData?.IsDying == true) || (sessionData != null && sessionData.InAirsoftLobby >= 0) || Main.GetSharedData(player, "AirsoftWaitingRespawn", defaultValue: false))
			{
				text = "[]";
			}
			else
			{
				WeaponRepository.ReconcileActiveWeapon(player);
				List<AttachedObject> list = new List<AttachedObject>();
				int activeSlotIndex = GetActiveSlotIndex(player);
				for (int i = 0; i < COUNT_OF_SLOTS; i++)
				{
					if (i != activeSlotIndex)
					{
						InventoryItemData itemData = Repository.GetItemData(player, "fastSlots", i);
						if (TryBuildAttachedObject(player, itemData, i, out AttachedObject attObj) && attObj != null)
						{
							list.Add(attObj);
						}
					}
				}
				text = JsonConvert.SerializeObject(list);
			}
			if (sessionData == null || !(sessionData.LastWeaponAttachmentsJson == text))
			{
				if (sessionData != null)
				{
					sessionData.LastWeaponAttachmentsJson = text;
				}
				player.SetSharedData(DATA_NAME, text);
			}
		}
		catch (Exception arg)
		{
			Logger.Write($"SyncFromFastSlots: {arg}", nLog.Type.Error);
		}
	}

	public static void ClearAll(ExtPlayer player)
	{
		if (!(player == null))
		{
			Trigger.SetMainTask(() =>
			{
				ClearAllOnMain(player);
			}, "ClearAll", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\WeaponAttachments\\Controller.cs", 225);
		}
	}

	private static void ClearAllOnMain(ExtPlayer player)
	{
		try
		{
			if (!(player == null) && player.Exists)
			{
				SessionData sessionData = player.GetSessionData();
				if (sessionData != null)
				{
					sessionData.LastWeaponAttachmentsJson = "[]";
				}
				player.SetSharedData(DATA_NAME, "[]");
			}
		}
		catch (Exception arg)
		{
			Logger.Write($"ClearAll: {arg}", nLog.Type.Error);
		}
	}

	public static void OnSpawn(ExtPlayer player)
	{
		try
		{
			SyncFromFastSlots(player);
		}
		catch (Exception arg)
		{
			Logger.Write($"OnSpaw: {arg}", nLog.Type.Error);
		}
	}
}
