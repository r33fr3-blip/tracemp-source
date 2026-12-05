using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public static class TreasuryBalance
{
	private sealed class TreasurySetPayload
	{
		public int Id { get; set; }

		public long Money { get; set; }
	}

	public const string FractionSet = "treasury.fraction.set";

	public const string OrganizationSet = "treasury.organization.set";

	private static readonly ConcurrentDictionary<int, SemaphoreSlim> FractionGates = new ConcurrentDictionary<int, SemaphoreSlim>();

	private static readonly ConcurrentDictionary<int, SemaphoreSlim> OrganizationGates = new ConcurrentDictionary<int, SemaphoreSlim>();

	public static SemaphoreSlim FractionGate(int id)
	{
		return FractionGates.GetOrAdd(id, (int _) => new SemaphoreSlim(1, 1));
	}

	public static SemaphoreSlim OrganizationGate(int id)
	{
		return OrganizationGates.GetOrAdd(id, (int _) => new SemaphoreSlim(1, 1));
	}

	public static EconomyOutboxAction SetFraction(int id, long money)
	{
		return Set("treasury.fraction.set", id, money);
	}

	public static EconomyOutboxAction SetOrganization(int id, long money)
	{
		return Set("treasury.organization.set", id, money);
	}

	public static bool IsInline(EconomyOutboxAction? action)
	{
		string text = action?.ActionKey;
		if (!(text == "treasury.fraction.set"))
		{
			return text == "treasury.organization.set";
		}
		return true;
	}

	public static long Merge(long current, long before, long next)
	{
		long num = next + (current - before);
		if (num >= 0)
		{
			return num;
		}
		return 0L;
	}

	public static async Task<bool> TryApplyInTx(MySqlConnection conn, MySqlTransaction tx, EconomyOutboxAction? action)
	{
		if (!IsInline(action))
		{
			return true;
		}
		TreasurySetPayload treasurySetPayload = JsonConvert.DeserializeObject<TreasurySetPayload>(action.PayloadJson ?? "");
		if (treasurySetPayload == null || treasurySetPayload.Id <= 0 || treasurySetPayload.Money < 0)
		{
			return false;
		}
		string commandText = ((action.ActionKey == "treasury.fraction.set") ? "UPDATE `fractions` SET `money`=@m WHERE `id`=@id" : "UPDATE `organizations` SET `Money`=@m WHERE `Organization`=@id");
		bool result;
		await using (MySqlCommand cmd = new MySqlCommand(commandText, conn, tx))
		{
			cmd.Parameters.AddWithValue("@m", treasurySetPayload.Money);
			cmd.Parameters.AddWithValue("@id", treasurySetPayload.Id);
			result = await cmd.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) == 1;
		}
		return result;
	}

	private static EconomyOutboxAction Set(string key, int id, long money)
	{
		return new EconomyOutboxAction
		{
			ActionKey = key,
			PayloadJson = JsonConvert.SerializeObject(new TreasurySetPayload
			{
				Id = id,
				Money = money
			})
		};
	}
}
