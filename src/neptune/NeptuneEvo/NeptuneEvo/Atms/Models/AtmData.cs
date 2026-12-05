using System;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.Property;

namespace NeptuneEvo.Atms.Models;

public class AtmData
{
	public const string StateOwnerName = "Государство";

	public uint Id { get; set; }

	public int AtmIndex { get; set; }

	public Vector3? Position { get; set; }

	public int OwnerUuid { get; set; }

	public string? Owner { get; set; }

	public long SellPrice { get; set; }

	public bool IsPremium { get; set; }

	public int BankId { get; set; }

	public int CashBankId { get; set; }

	public double Tax { get; set; }

	public int ChecksLeft { get; set; }

	public DateTime? ChecksEmptySince { get; set; }

	public int ChecksMax { get; set; }

	public int ChecksPackSize { get; set; }

	public long ChecksPackCost { get; set; }

	public int OwnerMarkup { get; set; }

	public int OwnerMarkupMax { get; set; }

	public long CommissionThreshold { get; set; }

	public double CommissionInLow { get; set; }

	public double CommissionInHigh { get; set; }

	public double CommissionOutLow { get; set; }

	public double CommissionOutHigh { get; set; }

	public double CommissionTransferLow { get; set; }

	public double CommissionTransferHigh { get; set; }

	public long Pribil { get; set; }

	public long Zatratq { get; set; }

	public bool IsSave { get; set; }

	public bool IsAuction { get; set; }

	public AtmData()
	{
	}

	public AtmData(global::Database.Atms row)
	{
		Id = row.Id;
		AtmIndex = (int)row.AtmIndex;
		Position = new Vector3(row.PosX, row.PosY, row.PosZ);
		OwnerUuid = (int)row.OwnerUuid;
		Owner = ((OwnerUuid > 0) ? string.Empty : "Государство");
		SellPrice = row.SellPrice;
		IsPremium = row.IsPremium;
		BankId = row.BankId;
		CashBankId = row.CashBankId;
		Tax = row.Tax;
		ChecksLeft = (int)row.ChecksLeft;
		ChecksEmptySince = row.ChecksEmptySince;
		ChecksMax = (int)row.ChecksMax;
		ChecksPackSize = (int)row.ChecksPackSize;
		ChecksPackCost = row.ChecksPackCost;
		OwnerMarkup = (int)row.OwnerMarkup;
		OwnerMarkupMax = (int)row.OwnerMarkupMax;
		CommissionThreshold = row.CommissionThreshold;
		CommissionInLow = row.CommissionInLow;
		CommissionInHigh = row.CommissionInHigh;
		CommissionOutLow = row.CommissionOutLow;
		CommissionOutHigh = row.CommissionOutHigh;
		CommissionTransferLow = row.CommissionTransferLow;
		CommissionTransferHigh = row.CommissionTransferHigh;
		Pribil = row.Pribil;
		Zatratq = row.Zatratq;
	}

	public bool IsOwner()
	{
		return OwnerUuid > 0;
	}

	public bool IsOwner(int uuid)
	{
		if (OwnerUuid > 0)
		{
			return OwnerUuid == uuid;
		}
		return false;
	}

	public bool IsOwner(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData() || OwnerUuid <= 0)
		{
			return false;
		}
		CharacterData characterData = player.CharacterData;
		if (characterData != null)
		{
			return OwnerUuid == characterData.UUID;
		}
		return false;
	}

	public bool IsPlayerOwner(ExtPlayer player)
	{
		return IsOwner(player);
	}

	public long GetDisplaySellPrice()
	{
		if (SellPrice <= 0)
		{
			return AtmManager.GetDefaultSellPrice(AtmIndex);
		}
		return SellPrice;
	}

	public long GetHourlyTax()
	{
		long displaySellPrice = GetDisplaySellPrice();
		if (displaySellPrice <= 0 || Tax <= 0.0)
		{
			return 0L;
		}
		return Convert.ToInt64((double)displaySellPrice / 100.0 * Tax);
	}

	public int GetTaxPaidHours()
	{
		long hourlyTax = GetHourlyTax();
		if (hourlyTax <= 0 || BankId <= 0)
		{
			return 0;
		}
		long balance = Bank.GetBalance(BankId);
		if (balance <= 0)
		{
			return 0;
		}
		return (int)Math.Min(2147483647L, balance / hourlyTax);
	}

	public void SetDisplayOwner(string displayName)
	{
		Owner = ((OwnerUuid > 0) ? (displayName ?? string.Empty) : "Государство");
	}

	public double GetBaseCommissionPercent(long chargedAmount, string operationType)
	{
		switch (operationType)
		{
		case "AtmIn":
			if (chargedAmount > CommissionThreshold)
			{
				return CommissionInHigh;
			}
			return CommissionInLow;
		case "AtmOut":
			if (chargedAmount > CommissionThreshold)
			{
				return CommissionOutHigh;
			}
			return CommissionOutLow;
		case "Transfer":
			if (chargedAmount > CommissionThreshold)
			{
				return CommissionTransferHigh;
			}
			return CommissionTransferLow;
		default:
			return 0.0;
		}
	}

	public double GetCommissionPercent(long chargedAmount, string operationType)
	{
		double baseCommissionPercent = GetBaseCommissionPercent(chargedAmount, operationType);
		if (baseCommissionPercent <= 0.0 || !IsOwner() || OwnerMarkup <= 0)
		{
			return baseCommissionPercent;
		}
		return baseCommissionPercent * (1.0 + (double)OwnerMarkup / 100.0);
	}

	public long GetOwnerCommissionShare(long totalCommission)
	{
		if (totalCommission <= 0 || !IsOwner() || OwnerMarkup <= 0)
		{
			return 0L;
		}
		return (long)((double)totalCommission * ((double)OwnerMarkup / (100.0 + (double)OwnerMarkup)));
	}

	public void SetOwner(int ownerUuid, ExtPlayer? onlinePlayer = null)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				OwnerUuid = ownerUuid;
				Owner = ((ownerUuid > 0) ? PropertyOwnerHelper.ResolveOwnerName(ownerUuid) : "Государство");
				ChecksRepossessService.SyncChecksEmptyTracking(this);
				IsSave = true;
				ExtPlayer extPlayer = onlinePlayer ?? Main.GetPlayerByUUID(ownerUuid);
				if (extPlayer != null && extPlayer.IsCharacterData())
				{
					NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(extPlayer);
				}
			}
			catch (Exception arg)
			{
				AtmManager.Log.Write($"SetOwner Exception: {arg}");
			}
		}, "SetOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Atms\\Models\\AtmData.cs", 152);
	}

	public void ClearOwner()
	{
		int ownerUuid = OwnerUuid;
		ChecksLeft = 0;
		ChecksEmptySince = null;
		OwnerMarkup = 0;
		OwnerUuid = 0;
		Owner = "Государство";
		IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(playerByUUID);
			NeptuneEvo.Chars.Repository.PlayerStats(playerByUUID);
		}
	}

	public async Task Save(ServerBD db)
	{
		await Repository.Save(this, db);
	}
}
