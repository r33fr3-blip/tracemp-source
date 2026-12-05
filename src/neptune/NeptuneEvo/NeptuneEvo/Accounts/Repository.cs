using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Handles;
using RAGE;
using Redage.SDK;

namespace NeptuneEvo.Accounts;

public static class Repository
{
	private static readonly nLog Log = new nLog("Accounts.Repository");

	public static bool IsAccountData([NotNullWhen(true)] this ExtPlayer? player)
	{
		if ((object)player == null)
		{
			return false;
		}
		return player.AccountData != null;
	}

	public static AccountData? GetAccountData(this ExtPlayer? player)
	{
		if (player != null)
		{
			return player.AccountData;
		}
		return null;
	}

	public static string GetLogin(this ExtPlayer? player)
	{
		AccountData accountData = player.GetAccountData();
		if (accountData != null)
		{
			return accountData.Login ?? "";
		}
		return "";
	}

	public static string GetSha512(string strData)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(strData ?? "");
		using SHA512 sHA = SHA512.Create();
		string text = "";
		byte[] array = sHA.ComputeHash(bytes);
		foreach (byte b in array)
		{
			text += $"{b:x2}";
		}
		return text;
	}

	public static ExtPlayer? GetPlayerToLogin(string login)
	{
		try
		{
			login = login.ToLower();
			return Entities.Players.All.Cast<ExtPlayer>().FirstOrDefault((ExtPlayer p) => p.AccountData != null && p.AccountData.Login != null && p.AccountData.Login.ToLower() == login);
		}
		catch (Exception ex)
		{
			Log.Write("GetPlayerToLogin Exception: " + ex.ToString());
		}
		return null;
	}

	public static ExtPlayer? GetPlayerByAccountId(long accountId)
	{
		try
		{
			if (accountId <= 0)
			{
				return null;
			}
			return Entities.Players.All.Cast<ExtPlayer>().FirstOrDefault((ExtPlayer p) => p.AccountData != null && p.AccountData.AccountId == accountId);
		}
		catch (Exception arg)
		{
			Log.Write($"GetPlayerByAccountId Exception: {arg}");
		}
		return null;
	}

	public static string? GetEmailToLogin(string login)
	{
		login = login.ToLower();
		if (Main.LoginToEmail.ContainsKey(login))
		{
			return Main.LoginToEmail[login];
		}
		return null;
	}
}
