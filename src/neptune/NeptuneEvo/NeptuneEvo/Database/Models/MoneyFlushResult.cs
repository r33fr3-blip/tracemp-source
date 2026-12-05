namespace NeptuneEvo.Database.Models;

public enum MoneyFlushResult
{
	NotQueued,
	Applied,
	StaleEpoch,
	MissingTarget,
	TransientFail,
	GateTimeout
}
