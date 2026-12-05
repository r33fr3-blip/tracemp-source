using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Players.Phone.News.Models;

namespace NeptuneEvo.Utils;

public static class AdvertisementModerationRows
{
	public const int MaxTextLength = 300;

	public const int MinReasonLength = 3;

	public const int MaxReasonLength = 20;

	public const int ChatType = 10;

	public const int NotificationType = 11;

	public static bool IsNotification(int type)
	{
		return type == 11;
	}

	public static bool IsValidText(string text)
	{
		if (!string.IsNullOrWhiteSpace(text) && text.Trim().Length >= 2)
		{
			return text.Length <= 300;
		}
		return false;
	}

	public static bool IsValidReason(string text)
	{
		if (!string.IsNullOrWhiteSpace(text) && text.Trim().Length >= 3)
		{
			return text.Length <= 20;
		}
		return false;
	}

	public static object[] BuildPending(IEnumerable<AdvertData> ads, Func<string, int> resolveAuthorId, Func<AdvertData, int> award)
	{
		return (from ad in ads
			where !ad.Status
			orderby ad.IsPremium descending, ad.Opened
			select new
			{
				id = ad.ID,
				userName = (ad.Author ?? "").Replace('_', ' '),
				userId = resolveAuthorId(ad.Author ?? ""),
				text = (string.IsNullOrWhiteSpace(ad.EditedAD) ? (ad.AD ?? "") : ad.EditedAD),
				createAt = new DateTimeOffset(ad.Opened).ToUnixTimeMilliseconds(),
				phoneNumber = ad.AuthorSIM,
				type = (IsNotification(ad.Type) ? "NOTIFICATION" : "CHAT"),
				isUrgent = ad.IsPremium,
				editorName = (ad.Editor ?? ""),
				award = award(ad),
				link = (ad.Link ?? "")
			}).Cast<object>().ToArray();
	}
}
