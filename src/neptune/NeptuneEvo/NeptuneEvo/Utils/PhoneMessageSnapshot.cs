using System;

namespace NeptuneEvo.Utils;

public sealed class PhoneMessageSnapshot
{
	public int FromUuid { get; set; }

	public int FromPhone { get; set; }

	public int ToUuid { get; set; }

	public int ToPhone { get; set; }

	public DateTime Date { get; set; }

	public sbyte Type { get; set; }

	public string Text { get; set; } = "";

	public bool FromStatus { get; set; }

	public bool ToStatus { get; set; }

	public PhoneMessageSnapshot CopyForPersistence()
	{
		return new PhoneMessageSnapshot
		{
			FromUuid = FromUuid,
			FromPhone = FromPhone,
			ToUuid = ToUuid,
			ToPhone = ToPhone,
			Date = DateTime.SpecifyKind(Date, DateTimeKind.Unspecified),
			Type = Type,
			Text = Text,
			FromStatus = FromStatus,
			ToStatus = ToStatus
		};
	}
}
