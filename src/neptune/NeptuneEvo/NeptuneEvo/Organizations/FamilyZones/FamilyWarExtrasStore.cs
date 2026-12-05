using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySqlConnector;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Organizations.Player;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Table.Models.Payloads;
using NeptuneEvo.Table.Models.Payloads.Outbound;
using NeptuneEvo.Utils;
using NeptuneEvo.World.War;
using NeptuneEvo.World.War.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Organizations.FamilyZones;

public static class FamilyWarExtrasStore
{
	public class Extras
	{
		public int[] SelectedMemberUuids { get; set; } = Array.Empty<int>();

		public int[] DefenderMemberUuids { get; set; } = Array.Empty<int>();
	}

	private class BeatMemberDto
	{
		public int uuid { get; set; }

		public string nickname { get; set; } = "";

		public string status { get; set; } = "offline";
	}

	private static readonly nLog Log = new nLog("FamilyWarExtrasStore");

	public static bool TryGet(ushort warId, out Extras extras)
	{
		if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value) && value.Type == WarType.OrgWarZone)
		{
			lock (value.FamilyCapture.Sync)
			{
				extras = Copy(value.FamilyCapture.Extras);
			}
			return true;
		}
		extras = new Extras();
		return false;
	}

	internal static Extras Copy(Extras extras)
	{
		return new Extras
		{
			SelectedMemberUuids = (int[])extras.SelectedMemberUuids.Clone(),
			DefenderMemberUuids = (int[])extras.DefenderMemberUuids.Clone()
		};
	}

	public static Extras GetOrEmpty(ushort warId)
	{
		if (!TryGet(warId, out Extras extras))
		{
			return new Extras();
		}
		return extras;
	}

	public static Extras GetOrEmpty(WarData war)
	{
		lock (war.FamilyCapture.Sync)
		{
			return Copy(war.FamilyCapture.Extras);
		}
	}

	private static bool UpdateRoster(WarData war, int[]? selected, int[]? defenders)
	{
		if (!NeptuneEvo.World.War.Repository.Wars.TryGetValue(war.Id, out WarData value) || value != war || war.Type != WarType.OrgWarZone)
		{
			return false;
		}
		lock (war.FamilyCapture.Sync)
		{
			if (war.FamilyCapture.Closed)
			{
				return false;
			}
			Extras extras = war.FamilyCapture.Extras;
			war.FamilyCapture.Extras = new Extras
			{
				SelectedMemberUuids = (int[])(selected ?? extras.SelectedMemberUuids).Clone(),
				DefenderMemberUuids = (int[])(defenders ?? extras.DefenderMemberUuids).Clone()
			};
			FamilyCaptureLog.RecordRosters(war);
		}
		WarAudienceIndex.RebuildOnlineRoster(war);
		return true;
	}

	public static void Upsert(ushort warId, int[] selected, int[] defenders)
	{
		if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value))
		{
			UpdateRoster(value, selected, defenders);
		}
	}

	public static void SetAttackRoster(ushort warId, int[] selected)
	{
		if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value))
		{
			UpdateRoster(value, selected, null);
		}
	}

	public static void SetDefendRoster(ushort warId, int[] defenders)
	{
		if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value))
		{
			UpdateRoster(value, null, defenders);
		}
	}

	public static void LoadAllFromDb()
	{
		try
		{
			using MySqlCommand command = new MySqlCommand("SELECT id, war_id, zone_id, attacker_id, defender_id, start_at, selected_uuids, defender_uuids FROM family_capture_history WHERE war_id IS NOT NULL AND status = 'scheduled'");
			using DataTable dataTable = MySQL.QueryRead(command);
			if (dataTable == null)
			{
				return;
			}
			for (int i = 0; i < dataTable.Rows.Count; i++)
			{
				DataRow dataRow = dataTable.Rows[i];
				if (dataRow == null)
				{
					continue;
				}
				ushort key = Convert.ToUInt16(dataRow["war_id"]);
				if (NeptuneEvo.World.War.Repository.Wars.TryGetValue(key, out WarData value) && value.Type == WarType.OrgWarZone && value.ObjectId == Convert.ToInt32(dataRow["zone_id"]) && value.AttackingId == Convert.ToInt32(dataRow["attacker_id"]) && value.ProtectingId == Convert.ToInt32(dataRow["defender_id"]) && !(Math.Abs((value.Time - Convert.ToDateTime(dataRow["start_at"])).TotalSeconds) >= 1.0))
				{
					lock (value.FamilyCapture.Sync)
					{
						value.FamilyCapture.CaptureId = Convert.ToInt32(dataRow["id"]);
						value.FamilyCapture.Scheduled = true;
						value.FamilyCapture.Extras = new Extras
						{
							SelectedMemberUuids = ParseUuidJson(Convert.ToString(dataRow["selected_uuids"]) ?? ""),
							DefenderMemberUuids = ParseUuidJson(Convert.ToString(dataRow["defender_uuids"]) ?? "")
						};
					}
					WarAudienceIndex.RebuildOnlineRoster(value);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"LoadAllFromDb failed: {arg}");
		}
	}

	private static int[] ParseUuidJson(string raw)
	{
		try
		{
			return JsonConvert.DeserializeObject<int[]>(raw ?? "[]") ?? Array.Empty<int>();
		}
		catch
		{
			return Array.Empty<int>();
		}
	}

	public static void FetchBeatMembers(ExtPlayer player, OrganizationData organizationData)
	{
		try
		{
			List<BeatMemberDto> beatMembers = GetBeatMembers(organizationData.Id);
			ClientEvents.client_org_main_captureMapBeatMembers(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = beatMembers.Cast<object>().ToList()
			}));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_org_main_captureMapBeatMembers(player, JsonConvert.SerializeObject(new RowsOnlyPayload
			{
				Rows = Array.Empty<object>()
			}));
		}
	}

	public static void FetchWarInfo(ExtPlayer player, OrganizationData organizationData, string payload)
	{
		try
		{
			if (!ModulePayloadParser.TryParse<CaptureMapActionPayload>(payload, out CaptureMapActionPayload dto, out string _) || dto.ZoneId <= 0)
			{
				ClientEvents.client_org_main_captureMapWarInfo(player, "{}");
				return;
			}
			WarData warData = NeptuneEvo.World.War.Repository.Wars.Values.FirstOrDefault((WarData w) => w.Type == WarType.OrgWarZone && w.ObjectId == dto.ZoneId);
			if (warData == null)
			{
				ClientEvents.client_org_main_captureMapWarInfo(player, "{}");
				return;
			}
			int id = organizationData.Id;
			bool flag = warData.AttackingId == id;
			bool flag2 = warData.ProtectingId == id;
			if (!flag && !flag2)
			{
				ClientEvents.client_org_main_captureMapWarInfo(player, "{}");
				return;
			}
			Extras orEmpty = GetOrEmpty(warData);
			ushort orgId = (flag2 ? warData.ProtectingId : warData.AttackingId);
			int[] activeRoster = (flag2 ? (orEmpty.DefenderMemberUuids ?? Array.Empty<int>()) : (orEmpty.SelectedMemberUuids ?? Array.Empty<int>()));
			List<BeatMemberDto> beatMembers = GetBeatMembers(orgId);
			List<BeatMemberDto> selectedMembers = beatMembers.Where((BeatMemberDto m) => activeRoster.Contains(m.uuid)).ToList();
			List<BeatMemberDto> nonSelectedMembers = beatMembers.Where((BeatMemberDto m) => !activeRoster.Contains(m.uuid)).ToList();
			bool flag3 = player.IsOrganizationAccess(RankToAccess.FamilyZone, notify: false);
			bool flag4 = FamilyCaptureConfig.IsLimitedComposition(warData.Composition);
			int num = (flag4 ? warData.Composition : 0);
			bool flag5 = flag3 && warData.Status == WarStatus.Create && warData.Time.AddSeconds(-120.0) > ServerTime.NowMsk;
			bool flag6 = (flag4 & flag3) && ((flag && warData.Status == WarStatus.Create) || (flag2 && (warData.Status == WarStatus.Create || warData.Status == WarStatus.Protection)));
			var value = new
			{
				index = dto.ZoneId,
				id = dto.ZoneId,
				warId = warData.Id,
				attackGangName = (Manager.GetOrganizationData(warData.AttackingId)?.Name ?? "—"),
				defendGangName = (Manager.GetOrganizationData(warData.ProtectingId)?.Name ?? "—"),
				attacker = (Manager.GetOrganizationData(warData.AttackingId)?.Name ?? "—"),
				defendGang = (Manager.GetOrganizationData(warData.ProtectingId)?.Name ?? "—"),
				fractionName = (Manager.GetOrganizationData(warData.ProtectingId)?.Name ?? "—"),
				countMembers = num,
				calibreIndex = FamilyCaptureConfig.DecodeWeaponIndex(warData.WeaponsCategory),
				gripType = (int)warData.GripType,
				hour = warData.Time.Hour,
				minute = warData.Time.Minute,
				startDate = warData.Time.ToString("dd.MM HH:mm"),
				startTime = new DateTimeOffset(warData.Time).ToUnixTimeMilliseconds(),
				isOwner = (flag & flag3),
				isDefender = flag2,
				canEdit = flag6,
				canEditRoster = flag6,
				canCancel = (flag5 & flag),
				buttonsTimeActive = flag5,
				selectedMembers = selectedMembers,
				nonSelectedMembers = nonSelectedMembers,
				requiredComposition = num,
				defenderRosterReady = (!flag4 || (orEmpty.DefenderMemberUuids ?? Array.Empty<int>()).Length >= num),
				defenderRosterCount = (orEmpty.DefenderMemberUuids ?? Array.Empty<int>()).Length,
				attackRosterReady = (!flag4 || (orEmpty.SelectedMemberUuids ?? Array.Empty<int>()).Length >= num),
				rosterPostponeCount = 0,
				rosterPostponeRemaining = 0,
				rosterPostponeWaiting = false,
				warStatus = (int)warData.Status
			};
			ClientEvents.client_org_main_captureMapWarInfo(player, JsonConvert.SerializeObject(value));
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			ClientEvents.client_org_main_captureMapWarInfo(player, "{}");
		}
	}

	public static bool TrySaveAttackRoster(OrganizationData organizationData, ushort warId, int[] uuids)
	{
		if (!NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value) || value.Type != WarType.OrgWarZone)
		{
			return false;
		}
		if (value.AttackingId != organizationData.Id)
		{
			return false;
		}
		if (value.Status != WarStatus.Create)
		{
			return false;
		}
		int requiredCount = (FamilyCaptureConfig.IsLimitedComposition(value.Composition) ? value.Composition : 0);
		if (!ValidateMembers(organizationData.Id, uuids, requiredCount))
		{
			return false;
		}
		return UpdateRoster(value, uuids, null);
	}

	public static bool TrySaveDefendRoster(OrganizationData organizationData, ushort warId, int[] uuids)
	{
		if (!NeptuneEvo.World.War.Repository.Wars.TryGetValue(warId, out WarData value) || value.Type != WarType.OrgWarZone)
		{
			return false;
		}
		if (value.ProtectingId != organizationData.Id)
		{
			return false;
		}
		if (value.Status != WarStatus.Create && value.Status != WarStatus.Protection)
		{
			return false;
		}
		int requiredCount = (FamilyCaptureConfig.IsLimitedComposition(value.Composition) ? value.Composition : 0);
		if (!ValidateMembers(organizationData.Id, uuids, requiredCount))
		{
			return false;
		}
		return UpdateRoster(value, null, uuids);
	}

	public static bool IsPlayerInFamilyWarRoster(ExtPlayer player, WarData war)
	{
		if (player == null || war == null || war.Type != WarType.OrgWarZone)
		{
			return false;
		}
		if (!FamilyCaptureConfig.IsLimitedComposition(war.Composition))
		{
			return true;
		}
		OrganizationMemberData organizationMemberData = player.GetOrganizationMemberData();
		if (organizationMemberData == null)
		{
			return false;
		}
		int uUID = player.GetUUID();
		Extras orEmpty = GetOrEmpty(war);
		if (organizationMemberData.Id == war.AttackingId)
		{
			return (orEmpty.SelectedMemberUuids ?? Array.Empty<int>()).Contains(uUID);
		}
		if (organizationMemberData.Id == war.ProtectingId)
		{
			return (orEmpty.DefenderMemberUuids ?? Array.Empty<int>()).Contains(uUID);
		}
		return false;
	}

	private static bool ValidateMembers(int orgId, int[] uuids, int requiredCount)
	{
		if (uuids == null)
		{
			return false;
		}
		if (requiredCount > 0 && uuids.Length != requiredCount)
		{
			return false;
		}
		if (!Manager.AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value) || value == null)
		{
			return uuids.Length == 0;
		}
		HashSet<int> hashSet = value.Select((OrganizationMemberData m) => m.UUID).ToHashSet();
		if (uuids.All(hashSet.Contains))
		{
			return uuids.Distinct().Count() == uuids.Length;
		}
		return false;
	}

	private static List<BeatMemberDto> GetBeatMembers(int orgId)
	{
		List<BeatMemberDto> list = new List<BeatMemberDto>();
		if (!Manager.AllMembers.TryGetValue(orgId, out List<OrganizationMemberData> value) || value == null)
		{
			return list;
		}
		foreach (OrganizationMemberData item in value)
		{
			list.Add(new BeatMemberDto
			{
				uuid = item.UUID,
				nickname = (item.Name ?? "—"),
				status = ((item.PlayerId != -1) ? "online" : "offline")
			});
		}
		list.Sort((BeatMemberDto a, BeatMemberDto b) =>
		{
			int num = (b.status == "online").CompareTo(a.status == "online");
			return (num != 0) ? num : string.Compare(a.nickname, b.nickname, StringComparison.OrdinalIgnoreCase);
		});
		return list;
	}
}
