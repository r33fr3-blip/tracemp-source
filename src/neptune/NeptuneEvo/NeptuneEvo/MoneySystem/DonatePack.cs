using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.MoneySystem;

public class DonatePack : Script
{
	private class PackBuy
	{
		public int Id;

		public string? Login;

		public int UUID;

		public DateTime Time;
	}

	private class Pack
	{
		public int Id;

		public string Title;

		public int Donate;

		public int Money;

		public Pack(int id, string title, int donate, int money)
		{
			Id = id;
			Title = title;
			Donate = donate;
			Money = money;
		}
	}

	private static readonly nLog Log = new nLog("MoneySystem.DonatePack");

	private static List<PackBuy> PacksBuy = new List<PackBuy>();

	private static readonly object PacksBuyLock = new object();

	private static List<Pack> Packs = new List<Pack>
	{
		new Pack(0, "Покупка BattlePass", NeptuneEvo.BattlePass.Repository.PricePremiumRub, 1999),
		new Pack(1, "BPKingStart", 0, 27992),
		new Pack(2, "BPExpPack0", 0, 250),
		new Pack(3, "BPExpPack1", 0, 1250),
		new Pack(4, "BPExpPack2", 0, 5000),
		new Pack(5, "BPExpPack3", 0, 15000)
	};

	public static void RegisterPurchase(ExtPlayer player, int packId)
	{
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null || packId < 0 || packId >= Packs.Count)
		{
			return;
		}
		lock (PacksBuyLock)
		{
			PackBuy packBuy = PacksBuy.FirstOrDefault((PackBuy pb) => pb.Login != null && accountData.Login != null && pb.Login.Equals(accountData.Login.ToLower()));
			if (packBuy != null)
			{
				PacksBuy.Remove(packBuy);
			}
			PacksBuy.Add(new PackBuy
			{
				Id = packId,
				Login = accountData.Login?.ToLower(),
				UUID = characterData.UUID,
				Time = DateTime.Now.AddMinutes(30.0)
			});
		}
	}

	[CustomEvent("server.donatepack.donate")]
	public void ConfirmDonate(ExtPlayer player, int id)
	{
		if (InboundArgs.server_donatepack_donateArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			if (player.GetCharacterData() != null && player.GetAccountData() != null && id >= 0 && id < Packs.Count)
			{
				RegisterPurchase(player, id);
			}
		}
	}

	public static bool IsDonate(ExtPlayer player, string login, int money)
	{
		lock (PacksBuyLock)
		{
			PackBuy packBuy = PacksBuy.FirstOrDefault((PackBuy pb) => pb.Login != null && pb.Login.Equals(login));
			if (packBuy != null)
			{
				AccountData accountData = player.GetAccountData();
				if (accountData == null)
				{
					return false;
				}
				CharacterData characterData = player.GetCharacterData();
				if (characterData == null)
				{
					return false;
				}
				if (characterData.UUID != packBuy.UUID)
				{
					return false;
				}
				Pack pack = Packs[packBuy.Id];
				if (pack.Money != money)
				{
					return false;
				}
				PacksBuy.Remove(packBuy);
				Confirm(player, packBuy.Id, isBuyDonate: true);
				GameLog.AccountLog((accountData.AccountId > 0) ? new long?(accountData.AccountId) : ((long?)null), accountData.HWID ?? string.Empty, accountData.IP ?? string.Empty, accountData.SocialClub ?? string.Empty, pack.Title);
				return true;
			}
			return false;
		}
	}

	public static bool IsDonate(ExtPlayer player)
	{
		if (player.GetCharacterData() == null)
		{
			return false;
		}
		AccountData accountData = player.GetAccountData();
		if (accountData == null)
		{
			return false;
		}
		lock (PacksBuyLock)
		{
			return PacksBuy.FirstOrDefault((PackBuy pb) => pb.Login != null && accountData.Login != null && pb.Login.Equals(accountData.Login.ToLower())) != null;
		}
	}

	public static void DeleteTime()
	{
		try
		{
			lock (PacksBuyLock)
			{
				foreach (PackBuy item in PacksBuy.Where((PackBuy pb) => DateTime.Now > pb.Time).ToList())
				{
					if (PacksBuy.Contains(item))
					{
						PacksBuy.Remove(item);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("DeleteTime Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.donatepack.TC")]
	public static void ConfirmRB(ExtPlayer player, int id)
	{
		if (InboundArgs.server_donatepack_TCArgs.TryParse(new object[1] { id }, out var dto, out var _))
		{
			id = dto.A0;
			if (player.IsCharacterData() && id == 0)
			{
				Confirm(player, id);
			}
		}
	}

	public static void Confirm(ExtPlayer player, int id, bool isBuyDonate = false)
	{
		if (player.IsCharacterData())
		{
			switch (id)
			{
			case 0:
				NeptuneEvo.BattlePass.Repository.BuyPremium(player, isBuyDonate);
				break;
			case 1:
				NeptuneEvo.BattlePass.Repository.GiveKingStart(player);
				break;
			case 2:
				NeptuneEvo.BattlePass.Repository.GiveExpPack(player, 0);
				break;
			case 3:
				NeptuneEvo.BattlePass.Repository.GiveExpPack(player, 1);
				break;
			case 4:
				NeptuneEvo.BattlePass.Repository.GiveExpPack(player, 2);
				break;
			case 5:
				NeptuneEvo.BattlePass.Repository.GiveExpPack(player, 3);
				break;
			}
		}
	}
}
