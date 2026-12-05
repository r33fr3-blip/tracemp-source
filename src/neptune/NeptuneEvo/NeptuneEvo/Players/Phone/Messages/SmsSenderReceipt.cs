namespace NeptuneEvo.Players.Phone.Messages;

public sealed class SmsSenderReceipt
{
	public int PlayerId { get; set; }

	public long SessionGeneration { get; set; }

	public int CharacterUuid { get; set; }

	public int Phone { get; set; }

	public int ClientKey { get; set; }
}
