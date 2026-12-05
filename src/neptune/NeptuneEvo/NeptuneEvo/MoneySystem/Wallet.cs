using System;
using System.Globalization;
using System.Threading.Tasks;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Premium;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

internal class Wallet : Script
{
	private static readonly nLog Log = new nLog("MoneySystem.Wallet");

	public static bool Change(ExtPlayer player, long amount, bool isDisconnect = false)
	{
		try
		{
			int valueOrDefault = (player?.GetCharacterData()?.UUID).GetValueOrDefault();
			EconomyIntegrityDiagnostics.AlertImpossible("wallet_change_bypass", $"uuid={valueOrDefault} amount={amount} disconnect={isDisconnect}");
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("Change Exception: " + ex.ToString());
			return false;
		}
	}

	public static bool ChangeHeld(ExtPlayer player, long amount, bool isDisconnect = false)
	{
		try
		{
			int valueOrDefault = (player?.GetCharacterData()?.UUID).GetValueOrDefault();
			EconomyIntegrityDiagnostics.AlertImpossible("wallet_change_held_bypass", $"uuid={valueOrDefault} amount={amount} disconnect={isDisconnect}");
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("ChangeHeld Exception: " + ex.ToString());
			return false;
		}
	}

	public static Task<bool> TryTransferAsync(ExtPlayer from, ExtPlayer to, long amount)
	{
		return PeerTransferStore.TryPeerCashTransferAsync(from, to, amount);
	}

	public static long GetPriceToVip(ExtPlayer player, long price)
	{
		if (player.GetAccountData() == null)
		{
			return Convert.ToInt64(price);
		}
		return Convert.ToInt64((float)price * NeptuneEvo.Premium.Repository.GetGovSellMultiplier(player));
	}

	public static string Format(int Value)
	{
		if (Value >= -9 && Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}

	public static string Format(long Value)
	{
		if (Value >= -9 && Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}

	public static string Format(ulong Value)
	{
		if (Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}

	public static string Format(uint Value)
	{
		if (Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}

	public static string Format(short Value)
	{
		if (Value >= -9 && Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}

	public static string Format(ushort Value)
	{
		if (Value <= 9)
		{
			return Value.ToString();
		}
		CultureInfo cultureInfo = CultureInfo.CreateSpecificCulture("el-GR");
		return Value.ToString("0,0", cultureInfo);
	}
}
