using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Database;
using MySqlConnector;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Database.Models;

public class Members
{
	public sealed class Snapshot
	{
		private readonly string name;

		private readonly string avatar;

		private readonly string access;

		private readonly string locks;

		private readonly string time;

		private readonly string tasks;

		private readonly string invitedBy;

		private readonly int rank;

		private readonly int warns;

		private readonly int departmentId;

		private readonly int departmentRank;

		private readonly DateTime date;

		private readonly DateTime lastLoginDate;

		public string Key { get; }

		public int UUID { get; }

		public int OwnerId { get; }

		public bool Organization { get; }

		public bool Deleted { get; }

		public int Bytes { get; }

		public Snapshot(MemberData member, bool organization, bool deleted = false)
		{
			UUID = member.UUID;
			OwnerId = member.Id;
			Organization = organization;
			Deleted = deleted;
			Key = (organization ? "orgranks:" : "fracranks:") + UUID;
			name = member.Name;
			avatar = member.Avatar;
			invitedBy = member.InvitedBy ?? "";
			rank = member.Rank;
			warns = member.Warns;
			departmentId = member.DepartmentId;
			departmentRank = member.DepartmentRank;
			date = ((member.Date == DateTime.MinValue) ? DateTime.Now : member.Date);
			lastLoginDate = ((member.LastLoginDate == DateTime.MinValue) ? DateTime.Now : member.LastLoginDate);
			access = JsonConvert.SerializeObject((member.Access ?? new List<RankToAccess>()).Where((RankToAccess a) => !organization || !IsRemovedFamilyAccess(a)).ToArray());
			locks = JsonConvert.SerializeObject((member.Lock ?? new List<RankToAccess>()).Where((RankToAccess a) => !organization || !IsRemovedFamilyAccess(a)).ToArray());
			TimeInfo timeInfo = member.Time ?? new TimeInfo();
			time = JsonConvert.SerializeObject((member.Time == null) ? null : new
			{
				timeInfo.TotalTime, timeInfo.Day, timeInfo.TodayTime, timeInfo.Month, timeInfo.MonthTime, timeInfo.Year, timeInfo.YearTime, timeInfo.Week, timeInfo.WeekTime, timeInfo.TodayActiveMinutes,
				timeInfo.FiveHourProgressMinutes
			});
			tasks = JsonConvert.SerializeObject(member.TasksData);
			Bytes = (deleted ? 64 : (256 + Encoding.UTF8.GetByteCount(name + avatar + access + locks + time + tasks + invitedBy)));
		}

		private static bool IsRemovedFamilyAccess(RankToAccess access)
		{
			if (access != RankToAccess.CreateDepartment && access != RankToAccess.UpdateDepartment && access != RankToAccess.DeleteDepartment && access != RankToAccess.InviteDepartment)
			{
				return access == RankToAccess.ClothesEdit;
			}
			return true;
		}

		public MySqlCommand CreateCommand()
		{
			string text = (Organization ? "orgranks" : "fracranks");
			MySqlCommand mySqlCommand = new MySqlCommand(Deleted ? ("DELETE FROM `" + text + "` WHERE `uuid`=@uuid") : ("INSERT INTO `" + text + "` (`uuid`,`name`,`id`,`rank`,`date`,`avatar`,`access`,`lock`,`lastLoginDate`,`time`,`tasks`,`warns`,`invited_by`,`department_id`,`department_rank`) VALUES (@uuid,@name,@id,@rank,@date,@avatar,@access,@lock,@lastLoginDate,@time,@tasks,@warns,@invitedBy,@departmentId,@departmentRank) ON DUPLICATE KEY UPDATE `name`=VALUES(`name`),`id`=VALUES(`id`),`rank`=VALUES(`rank`),`date`=VALUES(`date`),`avatar`=VALUES(`avatar`),`access`=VALUES(`access`),`lock`=VALUES(`lock`),`lastLoginDate`=VALUES(`lastLoginDate`),`time`=VALUES(`time`),`tasks`=VALUES(`tasks`),`warns`=VALUES(`warns`),`invited_by`=VALUES(`invited_by`),`department_id`=VALUES(`department_id`),`department_rank`=VALUES(`department_rank`)"));
			mySqlCommand.Parameters.AddWithValue("@uuid", UUID);
			if (Deleted)
			{
				return mySqlCommand;
			}
			mySqlCommand.Parameters.AddWithValue("@name", name);
			mySqlCommand.Parameters.AddWithValue("@id", OwnerId);
			mySqlCommand.Parameters.AddWithValue("@rank", rank);
			mySqlCommand.Parameters.AddWithValue("@date", date);
			mySqlCommand.Parameters.AddWithValue("@avatar", avatar);
			mySqlCommand.Parameters.AddWithValue("@access", access);
			mySqlCommand.Parameters.AddWithValue("@lock", locks);
			mySqlCommand.Parameters.AddWithValue("@lastLoginDate", lastLoginDate);
			mySqlCommand.Parameters.AddWithValue("@time", time);
			mySqlCommand.Parameters.AddWithValue("@tasks", tasks);
			mySqlCommand.Parameters.AddWithValue("@warns", warns);
			mySqlCommand.Parameters.AddWithValue("@invitedBy", invitedBy);
			mySqlCommand.Parameters.AddWithValue("@departmentId", departmentId);
			mySqlCommand.Parameters.AddWithValue("@departmentRank", departmentRank);
			return mySqlCommand;
		}
	}

	public sealed class LoadFence : IDisposable
	{
		private readonly string key;

		internal readonly bool Organization;

		internal long version;

		public long Version => Interlocked.Read(in version);

		internal LoadFence(string key, bool organization)
		{
			this.key = key;
			Organization = organization;
		}

		public void Dispose()
		{
			lock (LoadSync)
			{
				if (Loads.TryGetValue(key, out LoadFence value) && value == this)
				{
					Loads.Remove(key);
				}
			}
		}
	}

	private static readonly LatestWriteBuffer<Snapshot> Pending = new LatestWriteBuffer<Snapshot>(8192, 33554432L, 4, (Snapshot snapshot) => snapshot.Bytes);

	private static readonly nLog Log = new nLog("Database.Members");

	private static readonly Timer Retry = new Timer((object? _) =>
	{
		Schedule();
	}, null, 250, 250);

	private static int draining;

	private static readonly object LoadSync = new object();

	private static readonly Dictionary<string, LoadFence> Loads = new Dictionary<string, LoadFence>();

	private static readonly int[] UnobservedWrites = new int[2];

	public static bool HasPending
	{
		get
		{
			if (Pending.Count == 0 && !NeptuneEvo.Fractions.Manager.AllMembers.Values.Any((List<FractionMemberData> members) => members.Any((FractionMemberData member) => member.IsSave)))
			{
				return NeptuneEvo.Organizations.Manager.AllMembers.Values.Any((List<OrganizationMemberData> members) => members.Any((OrganizationMemberData member) => member.IsSave));
			}
			return true;
		}
	}

	public static async Task<LoadFence> WatchLoadAsync(int ownerId, bool organization, CancellationToken token)
	{
		string key = (organization ? "org:" : "frac:") + ownerId;
		LoadFence fence = new LoadFence(key, organization);
		lock (LoadSync)
		{
			Loads.Add(key, fence);
		}
		try
		{
			while (true)
			{
				token.ThrowIfCancellationRequested();
				lock (LoadSync)
				{
					if (UnobservedWrites[organization ? 1u : 0u] == 0)
					{
						return fence;
					}
				}
				await Task.Delay(25, token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch
		{
			fence.Dispose();
			throw;
		}
	}

	private static void Advance(bool organization, int ownerId)
	{
		lock (LoadSync)
		{
			if (Loads.TryGetValue((organization ? "org:" : "frac:") + ownerId, out LoadFence value))
			{
				Interlocked.Increment(ref value.version);
			}
		}
	}

	public static bool IsPending(int uuid, bool organization)
	{
		return Pending.ContainsKey((organization ? "orgranks:" : "fracranks:") + uuid);
	}

	public static async Task WaitUntilAppliedAsync(IEnumerable<int> uuids, bool organization, CancellationToken token)
	{
		string[] keys = (from uuid in uuids.Distinct()
			select (organization ? "orgranks:" : "fracranks:") + uuid).ToArray();
		while (keys.Any(Pending.ContainsKey))
		{
			token.ThrowIfCancellationRequested();
			if (Interlocked.CompareExchange(ref draining, 1, 0) == 0)
			{
				try
				{
					await Pending.DrainAsync(ApplyAsync, token).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					Interlocked.Exchange(ref draining, 0);
				}
			}
			await Task.Delay(25, token).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static bool TryAdd(MemberData member, bool organization)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Membership admission requires Main");
		}
		if (member.UUID <= 0 || member.Id <= 0)
		{
			return false;
		}
		if (organization)
		{
			OrganizationData? organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(member.Id);
			if (organizationData == null || !organizationData.Status)
			{
				return false;
			}
		}
		MemberData memberData = (organization ? ((MemberData)NeptuneEvo.Organizations.Manager.FindOrganizationMemberData(member.UUID)) : ((MemberData)NeptuneEvo.Fractions.Manager.FindFractionMemberData(member.UUID)));
		if (!Pending.TrySet((organization ? "orgranks:" : "fracranks:") + member.UUID, new Snapshot(member, organization)))
		{
			return false;
		}
		Advance(organization, member.Id);
		if (memberData != null && memberData.Id != member.Id)
		{
			Advance(organization, memberData.Id);
		}
		Schedule();
		return true;
	}

	public static bool TryRemove(IEnumerable<MemberData> members, bool organization)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Membership admission requires Main");
		}
		Dictionary<string, Snapshot> dictionary = (from member in members
			where member.UUID > 0
			group member by member.UUID into @group
			select new Snapshot(@group.First(), organization, deleted: true)).ToDictionary((Snapshot snapshot) => snapshot.Key);
		if (!Pending.TrySetMany(dictionary))
		{
			return false;
		}
		foreach (Snapshot value in dictionary.Values)
		{
			Advance(organization, value.OwnerId);
		}
		Schedule();
		return true;
	}

	public static bool TrySave(MemberData member, bool organization)
	{
		if (!Trigger.IsOnMainThread)
		{
			throw new InvalidOperationException("Membership capture requires Main");
		}
		MemberData current = null;
		List<FractionMemberData> value2;
		if (organization && NeptuneEvo.Organizations.Manager.AllMembers.TryGetValue(member.Id, out List<OrganizationMemberData> value))
		{
			current = value.FirstOrDefault((OrganizationMemberData item) => item == member);
		}
		else if (!organization && NeptuneEvo.Fractions.Manager.AllMembers.TryGetValue(member.Id, out value2))
		{
			current = value2.FirstOrDefault((FractionMemberData item) => item == member);
		}
		if (!TrySave(Pending, member, current, organization, !organization || (NeptuneEvo.Organizations.Manager.GetOrganizationData(member.Id)?.Status ?? false)))
		{
			return false;
		}
		Advance(organization, member.Id);
		Schedule();
		return true;
	}

	public static bool TrySave(LatestWriteBuffer<Snapshot> buffer, MemberData member, MemberData? current, bool organization, bool ownerActive = true)
	{
		if (!ownerActive || current != member || member.UUID <= 0 || member.Id <= 0)
		{
			return false;
		}
		Snapshot snapshot = new Snapshot(member, organization);
		if (!buffer.TrySet(snapshot.Key, snapshot))
		{
			return false;
		}
		member.IsSave = false;
		return true;
	}

	public static async Task SaveAsync(MemberData member, bool organization)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(default, 10000);
		budget.Token.ThrowIfCancellationRequested();
		if ((organization ? ((MemberData)NeptuneEvo.Organizations.Manager.FindOrganizationMemberData(member.UUID)) : ((MemberData)NeptuneEvo.Fractions.Manager.FindFractionMemberData(member.UUID))) != member)
		{
			return;
		}
		if (Trigger.IsOnMainThread)
		{
			TrySave(member, organization);
			return;
		}
		await Trigger.RunOnMainThreadAsync(() => TrySave(member, organization), budget.Token, "SaveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Database\\Models\\Members.cs", 176).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static void Start()
	{
		WorkerLifecycle.Start("Members", WorkerAsync);
	}

	private static async Task WorkerAsync(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				using (SqlExecutionScope.Enter(token))
				{
					await FlushAsync(waitForPending: false).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
			catch (OperationCanceledException) when (token.IsCancellationRequested)
			{
				break;
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
			}
			await Task.Delay(30000, token).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	public static Task FlushAsync(ServerBD? db = null)
	{
		return FlushAsync(waitForPending: true);
	}

	private static async Task FlushAsync(bool waitForPending)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(default, 10000);
		(MemberData, bool)[] captured = (from member in NeptuneEvo.Fractions.Manager.AllMembers.Values.SelectMany((List<FractionMemberData> list) => list)
			where member.IsSave
			select ((MemberData, bool))(member, false)).Concat(from member in NeptuneEvo.Organizations.Manager.AllMembers.Values.SelectMany((List<OrganizationMemberData> list) => list)
			where member.IsSave
			select ((MemberData, bool))(member, true)).ToArray();
		int offset = 0;
		while (offset < captured.Length)
		{
			await Trigger.RunOnMainThreadAsync(() =>
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				int num = Math.Min(offset + 32, captured.Length);
				while (offset < num)
				{
					(MemberData, bool) tuple = captured[offset++];
					if (tuple.Item1.IsSave)
					{
						TrySave(tuple.Item1, tuple.Item2);
					}
					if (stopwatch.ElapsedMilliseconds >= 2)
					{
						break;
					}
				}
			}, budget.Token, "FlushAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Database\\Models\\Members.cs", 198).ConfigureAwait(continueOnCapturedContext: false);
		}
		while (Pending.Count > 0)
		{
			budget.Token.ThrowIfCancellationRequested();
			if (Interlocked.CompareExchange(ref draining, 1, 0) == 0)
			{
				try
				{
					await Pending.DrainAsync(ApplyAsync, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				finally
				{
					Interlocked.Exchange(ref draining, 0);
				}
			}
			if (!waitForPending)
			{
				break;
			}
			if (Pending.Count > 0)
			{
				await Task.Delay(25, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}

	private static async Task ApplyAsync(Snapshot snapshot, CancellationToken token)
	{
		using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(token);
		bool observed;
		lock (LoadSync)
		{
			observed = Loads.Values.Any((LoadFence fence) => fence.Organization == snapshot.Organization);
			if (!observed)
			{
				UnobservedWrites[snapshot.Organization ? 1u : 0u]++;
			}
		}
		try
		{
			int previousOwner = 0;
			if (observed)
			{
				using MySqlCommand owner = new MySqlCommand("SELECT `id` FROM `" + (snapshot.Organization ? "orgranks" : "fracranks") + "` WHERE `uuid`=@uuid LIMIT 1");
				owner.Parameters.AddWithValue("@uuid", snapshot.UUID);
				using DataTable dataTable = await MySQL.ReadAsync(owner, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				if (dataTable.Rows.Count > 0)
				{
					previousOwner = Convert.ToInt32(dataTable.Rows[0]["id"]);
				}
			}
			using MySqlCommand command = snapshot.CreateCommand();
			await MySQL.ExecuteAsync(command, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
			Advance(snapshot.Organization, snapshot.OwnerId);
			if (previousOwner != snapshot.OwnerId)
			{
				Advance(snapshot.Organization, previousOwner);
			}
		}
		finally
		{
			if (!observed)
			{
				lock (LoadSync)
				{
					UnobservedWrites[snapshot.Organization ? 1u : 0u]--;
				}
			}
		}
	}

	private static void Schedule()
	{
		if (Pending.Count != 0 && Interlocked.CompareExchange(ref draining, 1, 0) == 0 && Trigger.SetDurabilityTask(async (CancellationToken ct) =>
		{
			try
			{
				await Pending.DrainAsync(ApplyAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			finally
			{
				Interlocked.Exchange(ref draining, 0);
			}
		}, "membership-snapshots", -1, default, 60000, TaskQueueWorkPolicy.MustRun, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Database\\Models\\Members.cs", 251) != TaskQueueAdmitResult.Accepted)
		{
			Interlocked.Exchange(ref draining, 0);
		}
	}
}
