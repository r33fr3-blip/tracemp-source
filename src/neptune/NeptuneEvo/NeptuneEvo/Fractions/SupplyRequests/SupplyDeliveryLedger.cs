using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Chars;
using Redage.SDK;

namespace NeptuneEvo.Fractions.SupplyRequests;

public static class SupplyDeliveryLedger
{
	public static async Task CreditAsync(MySqlConnection connection, MySqlTransaction transaction, string data, int units, int stock)
	{
		if (!MaterialSupplyRules.CanDeliver(data, stock))
		{
			throw new InventoryPlanFailedException("access_denied", "Carrier cargo must be accepted by the Army warehouse first");
		}
		int num = MaterialSupplyRules.RequestId(data);
		if (num <= 0 || units <= 0)
		{
			return;
		}
		using MySqlCommand command = new MySqlCommand("UPDATE fraction_supply_requests SET delivered_amount=delivered_amount+IF(requester_fraction_id=@stock,@units,0),seized_amount=seized_amount+IF(requester_fraction_id=@stock,0,@units) WHERE id=@id AND status='scheduled' AND delivered_amount+seized_amount<=issued_boxes*500-@units", connection, transaction);
		command.Parameters.AddWithValue("@id", num);
		command.Parameters.AddWithValue("@stock", stock);
		command.Parameters.AddWithValue("@units", units);
		if (await command.ExecuteNonQueryAsync(SqlExecutionScope.CurrentToken).ConfigureAwait(continueOnCapturedContext: false) != 1)
		{
			throw new InventoryPlanFailedException("invalid_request", "Supply receipt does not match issued cargo");
		}
	}
}
