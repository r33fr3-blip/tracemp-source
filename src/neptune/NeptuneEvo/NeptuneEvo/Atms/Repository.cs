using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using NeptuneEvo.Atms.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using Redage.SDK;

namespace NeptuneEvo.Atms;

public static class Repository
{
	public static ConcurrentDictionary<uint, AtmData> AtmById { get; } = new ConcurrentDictionary<uint, AtmData>();

	public static Dictionary<int, AtmData> AtmIndexToAtm { get; } = new Dictionary<int, AtmData>();

	public static IEnumerable<AtmData> GetAll()
	{
		return AtmById.Values;
	}

	public static AtmData? GetByIndex(int atmIndex)
	{
		if (atmIndex < 0)
		{
			return null;
		}
		if (!AtmIndexToAtm.TryGetValue(atmIndex, out AtmData value))
		{
			return null;
		}
		return value;
	}

	public static AtmData? GetById(uint id)
	{
		if (!AtmById.TryGetValue(id, out AtmData value))
		{
			return null;
		}
		return value;
	}

	public static AtmData? GetById(int id)
	{
		return GetById((uint)id);
	}

	public static List<AtmData> GetOwned(int uuid)
	{
		if (uuid <= 0)
		{
			return new List<AtmData>();
		}
		return (from a in AtmById.Values
			where a.OwnerUuid == uuid
			orderby a.AtmIndex
			select a).ToList();
	}

	public static List<AtmData> GetOwned(ExtPlayer player)
	{
		CharacterData characterData = player?.GetCharacterData();
		if (characterData != null)
		{
			return GetOwned(characterData.UUID);
		}
		return new List<AtmData>();
	}

	public static int GetOwnedCount(ExtPlayer player)
	{
		return GetOwned(player).Count;
	}

	public static int GetOwnedCount(int uuid)
	{
		return GetOwned(uuid).Count;
	}

	public static AtmData? GetByIdForOwner(uint atmId, int ownerUuid)
	{
		if (atmId == 0 || ownerUuid <= 0)
		{
			return null;
		}
		if (!AtmById.TryGetValue(atmId, out AtmData value) || value.OwnerUuid != ownerUuid)
		{
			return null;
		}
		return value;
	}

	public static void Register(AtmData atm)
	{
		if (atm != null && atm.AtmIndex >= 0)
		{
			AtmById[atm.Id] = atm;
			AtmIndexToAtm[atm.AtmIndex] = atm;
		}
	}

	public static async Task LoadAll()
	{
		AtmById.Clear();
		AtmIndexToAtm.Clear();
		await using ServerBD db = ServerDb.OpenMain();
		foreach (global::Database.Atms item in await LinqToDBAsyncCompatibility.ToListAsync(db.Atms))
		{
			AtmData atmData = new AtmData(item);
			if (atmData.AtmIndex >= 0 && atmData.AtmIndex < ATM.ATMs.Count)
			{
				atmData.Position = ATM.ATMs[atmData.AtmIndex];
			}
			Register(atmData);
		}
	}

	public static void MarkAllSave()
	{
		foreach (AtmData value in AtmById.Values)
		{
			value.IsSave = true;
		}
	}

	public static async Task Save(AtmData atm, ServerBD db)
	{
		try
		{
			atm.IsSave = false;
			Bank.SetSave(atm.BankId);
			Bank.SetSave(atm.CashBankId);
			await db.Atms.Where((global::Database.Atms a) => a.Id == atm.Id).Set((global::Database.Atms a) => a.SellPrice, atm.SellPrice).Set((global::Database.Atms a) => a.BankId, atm.BankId)
				.Set((global::Database.Atms a) => a.CashBankId, atm.CashBankId)
				.Set((global::Database.Atms a) => a.Tax, atm.Tax)
				.Set((global::Database.Atms a) => a.ChecksLeft, (uint)atm.ChecksLeft)
				.Set((global::Database.Atms a) => a.ChecksEmptySince, atm.ChecksEmptySince)
				.Set((global::Database.Atms a) => a.OwnerMarkup, (uint)atm.OwnerMarkup)
				.Set((global::Database.Atms a) => a.Pribil, atm.Pribil)
				.Set((global::Database.Atms a) => a.Zatratq, atm.Zatratq)
				.UpdateAsync(SqlExecutionScope.CurrentToken);
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			atm.IsSave = true;
			throw;
		}
		catch (Exception e)
		{
			atm.IsSave = true;
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}
}
