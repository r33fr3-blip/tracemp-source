using System;
using System.Collections.Generic;

namespace NeptuneEvo.Chars;

public sealed class StarterPurchase
{
	public int Uuid;

	public int AccountId;

	public int PackId;

	public int Price;

	public int TraceCoins;

	public int BaseLevel;

	public int LevelReward;

	public long Cash;

	public List<ItemLedger.MutationSnap> CouponSnaps = new List<ItemLedger.MutationSnap>();

	public string Vehicle = "";

	public string LicensesJson = "[]";

	public byte PremiumTier;

	public DateTime? PremiumUntil;

	public DateTime? PremiumLastTcHour;

	public Dictionary<byte, byte> Cases = new Dictionary<byte, byte>();

	public string Key => $"starterpack:purchase:{Uuid}:{PackId}";

	public string ProjectionKey => $"starterpack:projection:{Uuid}:{PackId}";
}
