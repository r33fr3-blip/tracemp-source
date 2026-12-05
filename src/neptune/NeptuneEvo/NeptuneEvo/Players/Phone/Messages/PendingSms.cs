using NeptuneEvo.Utils;

namespace NeptuneEvo.Players.Phone.Messages;

public sealed class PendingSms
{
	public PhoneMessageSnapshot Message { get; set; } = new PhoneMessageSnapshot();

	public SmsSenderReceipt? Sender { get; set; }

	public SmsBattlePassIntent? BattlePass { get; set; }
}
