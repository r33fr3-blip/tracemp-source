using System;

namespace NeptuneEvo.Players.Phone.Messages;

public sealed class SmsBattlePassIntent
{
	public string OperationId { get; set; } = "";

	public int CharacterUuid { get; set; }

	public sbyte Season { get; set; }

	public long DayTicks { get; set; }

	public long WipeVersion { get; set; }

	public long TaskLastReplaceUnix { get; set; }

	public int TaskCount { get; set; }

	public int TaskExp { get; set; }

	public string Key => "sms:bp77:" + OperationId;

	public void Validate()
	{
		if (!Guid.TryParseExact(OperationId, "N", out var _) || CharacterUuid <= 0 || Season <= 0 || DayTicks <= 0 || DayTicks > DateTime.MaxValue.Ticks || DayTicks % 864000000000L != 0L || WipeVersion < 0 || TaskLastReplaceUnix < 0 || TaskCount <= 0 || TaskExp < 0)
		{
			throw new ArgumentException("Invalid SMS BattlePass intent");
		}
	}
}
