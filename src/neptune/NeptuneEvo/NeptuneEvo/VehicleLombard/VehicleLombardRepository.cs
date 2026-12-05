using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.ShopSupply;
using NeptuneEvo.Utils;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using NeptuneEvo.VehicleData.Models;
using Redage.SDK;

namespace NeptuneEvo.VehicleLombard;

public static class VehicleLombardRepository
{
	public const int BuybackMinutes = 120;

	public const int BuybackWarningMinutes = 15;

	private static readonly nLog Log = new nLog("VehicleLombard");

	private static readonly ConcurrentDictionary<int, uint> ActiveAutoIds = new ConcurrentDictionary<int, uint>();

	public static bool IsFeatureEnabled()
	{
		return FunctionsAccess.IsWorking("autolombard");
	}

	public static void InitCache()
	{
		try
		{
			ActiveAutoIds.Clear();
			using ServerBD serverBD = ServerDb.OpenMain();
			var list = (from r in serverBD.VehicleLombard
				where r.Status == "active"
				select new { r.AutoId, r.Id }).ToList();
			foreach (var item in list)
			{
				ActiveAutoIds[item.AutoId] = item.Id;
			}
			Log.Write($"Vehicle lombard cache loaded: {list.Count} active entries");
		}
		catch (Exception arg)
		{
			Log.Write($"InitCache Exception: {arg}");
		}
	}

	public static bool IsAutoInLombard(int autoId)
	{
		if (autoId > 0)
		{
			return ActiveAutoIds.ContainsKey(autoId);
		}
		return false;
	}

	public static List<VehicleLombardEntry> GetActiveBySeller(int sellerUuid)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			DateTime now = DateTime.Now;
			return (from r in serverBD.VehicleLombard
				where r.SellerUuid == sellerUuid && r.Status == "active" && r.ExpiresAt > now
				orderby r.ExpiresAt
				select r).ToList().Select(MapEntry).ToList();
		}
		catch (Exception arg)
		{
			Log.Write($"GetActiveBySeller Exception: {arg}");
			return new List<VehicleLombardEntry>();
		}
	}

	public static VehicleLombardEntry? GetActiveById(uint id, int sellerUuid)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			VehicleLombards vehicleLombards = serverBD.VehicleLombard.FirstOrDefault((VehicleLombards r) => r.Id == id && r.SellerUuid == sellerUuid && r.Status == "active" && r.ExpiresAt > DateTime.Now);
			return (vehicleLombards == null) ? null : MapEntry(vehicleLombards);
		}
		catch (Exception arg)
		{
			Log.Write($"GetActiveById Exception: {arg}");
			return null;
		}
	}

	public static bool TryCreatePledge(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, long payout, [NotNullWhen(true)] out VehicleLombardEntry? entry, out DataName errorKey)
	{
		entry = null;
		errorKey = DataName.NoEvac;
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (IsAutoInLombard(vehicleData.SqlId))
		{
			errorKey = DataName.AutoLombardAlreadyPawned;
			return false;
		}
		DateTime now = DateTime.Now;
		DateTime expiresAt = now.AddMinutes(120.0);
		try
		{
			using ServerBD dataContext = ServerDb.OpenMain();
			uint num = Convert.ToUInt32(dataContext.InsertWithIdentity(new VehicleLombards
			{
				AutoId = vehicleData.SqlId,
				SellerUuid = characterData.UUID,
				Number = vehicleData.Number,
				Model = vehicleData.Model,
				Payout = payout,
				SoldAt = now,
				ExpiresAt = expiresAt,
				Status = "active"
			}));
			ActiveAutoIds[vehicleData.SqlId] = num;
			entry = new VehicleLombardEntry
			{
				Id = num,
				AutoId = vehicleData.SqlId,
				SellerUuid = characterData.UUID,
				Number = vehicleData.Number,
				Model = vehicleData.Model,
				Payout = payout,
				SoldAt = now,
				ExpiresAt = expiresAt,
				Status = "active"
			};
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TryCreatePledge Exception: {arg}");
			return false;
		}
	}

	public static void SoftHoldVehicle(string number)
	{
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
		if (vehicleToNumber != null)
		{
			VehicleManager.ReleasePersonalVehicleBindings(vehicleToNumber);
			ExtVehicle vehicleToNumber2 = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
			if (vehicleToNumber2 != null)
			{
				VehicleStreaming.DeleteVehicle(vehicleToNumber2);
			}
			VehicleManager.SetVehicleOwnerProjection(vehicleToNumber, 0);
			VehicleManager.SaveOwner(number);
		}
	}

	public static bool CanRedeemToGarage(ExtPlayer player, NeptuneEvo.VehicleData.Models.VehicleData vehicleData, out DataName errorKey)
	{
		errorKey = DataName.NoEvac;
		if (player.GetSessionData() == null || vehicleData == null)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return false;
		}
		if (vehicleData.HomeId > 0)
		{
			House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == vehicleData.HomeId);
			if (house == null)
			{
				errorKey = DataName.AutoLombardNoGarageSpace;
				return false;
			}
			if (!house.IsOwner(player) && !house.Roommates.ContainsKey(characterData.UUID))
			{
				errorKey = DataName.AutoLombardNoGarageSpace;
				return false;
			}
			Garage garageData = house.GetGarageData();
			if (garageData == null || garageData.Type < 0 || garageData.Type >= GarageManager.GarageTypes.Count)
			{
				errorKey = DataName.AutoLombardNoGarageSpace;
				return false;
			}
			int maxCars = GarageManager.GarageTypes[garageData.Type].MaxCars;
			if (VehicleManager.GetVehicleCountForHouse(house.ID, house.GetResidentUuids()) >= maxCars)
			{
				errorKey = DataName.AutoLombardNoGarageSpace;
				return false;
			}
			return true;
		}
		House house2 = HouseManager.GetHouse(player, checkOwner: true);
		if (house2 == null)
		{
			errorKey = DataName.AutoLombardNoGarageSpace;
			return false;
		}
		Garage garageData2 = house2.GetGarageData();
		if (garageData2 == null || garageData2.Type < 0 || garageData2.Type >= GarageManager.GarageTypes.Count)
		{
			errorKey = DataName.AutoLombardNoGarageSpace;
			return false;
		}
		int maxCars2 = GarageManager.GarageTypes[garageData2.Type].MaxCars;
		if (VehicleManager.GetVehicleCountForHouse(house2.ID, house2.GetResidentUuids()) >= maxCars2)
		{
			errorKey = DataName.AutoLombardNoGarageSpace;
			return false;
		}
		return true;
	}

	public static bool TryCompleteBuyback(ExtPlayer player, VehicleLombardEntry entry, out DataName errorKey)
	{
		errorKey = DataName.NoEvac;
		if (Thread.CurrentThread.Name == "Main")
		{
			VehicleLombardEntry buyEntry = entry;
			if (Trigger.SetPlayerDefaultTask(player, (ExtPlayer live, CancellationToken ct) =>
			{
				TryCompleteBuyback(live, buyEntry, out var _);
				return Task.CompletedTask;
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "TryCompleteBuyback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleLombard\\VehicleLombardRepository.cs", 279) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			return false;
		}
		SessionData? sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (sessionData == null || characterData == null || entry == null)
		{
			return false;
		}
		VehicleLombardEntry activeById = GetActiveById(entry.Id, characterData.UUID);
		if (activeById == null)
		{
			errorKey = DataName.AutoLombardExpired;
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(activeById.AutoId);
		if (vehicleToAutoId == null || vehicleToAutoId.OwnerUuid > 0)
		{
			errorKey = DataName.AutoLombardExpired;
			return false;
		}
		if (characterData.Money < activeById.Payout)
		{
			errorKey = DataName.NoMoney;
			return false;
		}
		activeById = GetActiveById(entry.Id, characterData.UUID);
		if (activeById == null || activeById.ExpiresAt <= DateTime.Now)
		{
			errorKey = DataName.AutoLombardExpired;
			return false;
		}
		string operationKey = $"autolombard:buyback:{activeById.Id}";
		if (!EconomyMoneyDebit.TryDebitCharacterAsync(player, operationKey, "autolombard", "buyback", activeById.Payout, "autoLombardBuyback(" + activeById.Model + "," + activeById.Number + ")").ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
			.GetResult())
		{
			return false;
		}
		NeptuneEvo.VehicleData.Models.VehicleData vehicleRef = vehicleToAutoId;
		VehicleLombardEntry entryRef = activeById;
		Trigger.RunOnMainThreadAsync(() =>
		{
			VehicleManager.PersonalVehicleAssignResult personalVehicleAssignResult = VehicleManager.AssignPersonalVehicleToOwner(player, vehicleRef);
			DataName dataName = ((personalVehicleAssignResult == VehicleManager.PersonalVehicleAssignResult.GarageAssigned || personalVehicleAssignResult == VehicleManager.PersonalVehicleAssignResult.AirAssigned) ? DataName.AutoLombardRedeemed : ((personalVehicleAssignResult == VehicleManager.PersonalVehicleAssignResult.NoHouse) ? DataName.AutoLombardRedeemedNoHouse : DataName.AutoLombardRedeemedImpound));
			Admin.AdminsLog(1, $"[АвтоЛомбард] {player.Name}({player.Value}) выкупил {entryRef.Model} ({entryRef.Number}) за {Wallet.Format(entryRef.Payout)}$", 1, "#FFB833", highRankActionHide: true, 8);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, dataName, entryRef.Model, entryRef.Number), 5000);
		}, "TryCompleteBuyback", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleLombard\\VehicleLombardRepository.cs", 331).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
			.GetResult();
		MarkRedeemed(entryRef.Id, entryRef.AutoId);
		GameLog.Money($"player({characterData.UUID})", "server", entryRef.Payout, "autoLombardBuyback(" + entryRef.Model + "," + entryRef.Number + ")");
		return true;
	}

	public static void CancelActivePledge(uint id, int autoId, string holderName, string number)
	{
		ActiveAutoIds.TryRemove(autoId, out var _);
		NeptuneEvo.VehicleData.Models.VehicleData vehicleToNumber = VehicleManager.GetVehicleToNumber(number);
		if (vehicleToNumber != null && vehicleToNumber.OwnerUuid <= 0 && !string.IsNullOrEmpty(holderName))
		{
			ExtPlayer extPlayer = ExtPlayer.FromPlayer(NAPI.Player.GetPlayerFromName(holderName));
			int value2;
			if (extPlayer != null && extPlayer.IsCharacterData())
			{
				VehicleManager.AssignPersonalVehicleToOwner(extPlayer, vehicleToNumber);
			}
			else if (Main.PlayerUUIDs.TryGetValue(holderName, out value2) && value2 > 0)
			{
				VehicleManager.AssignPersonalVehicleToOwner(value2, vehicleToNumber);
			}
		}
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.VehicleLombard.Where((VehicleLombards r) => r.Id == id).DeleteAsync();
			}
			catch (Exception arg)
			{
				Log.Write($"CancelActivePledge Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "CancelActivePledge", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleLombard\\VehicleLombardRepository.cs", 376) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("VehicleLombardRepository admit rejected");
		}
	}

	public static void ProcessBuybackWarnings(int warnBeforeMinutes = 15)
	{
		if (!IsFeatureEnabled())
		{
			return;
		}
		try
		{
			DateTime now = DateTime.Now;
			DateTime deadline = now.AddMinutes(warnBeforeMinutes);
			using ServerBD serverBD = ServerDb.OpenMain();
			foreach (VehicleLombards item in serverBD.VehicleLombard.Where((VehicleLombards r) => r.Status == "active" && r.ExpiresAt > now && r.ExpiresAt <= deadline && r.WarnedAt == null).ToList())
			{
				SendBuybackWarning(item, warnBeforeMinutes);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessBuybackWarnings Exception: {arg}");
		}
	}

	private static void SendBuybackWarning(VehicleLombards row, int warnBeforeMinutes)
	{
		try
		{
			int num = Math.Max(1, (int)Math.Ceiling((row.ExpiresAt - DateTime.Now).TotalMinutes));
			string text = Wallet.Format(row.Payout);
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(row.SellerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardBuybackWarning, num, row.Model, row.Number, text), 6000);
				NeptuneEvo.Players.Phone.Messages.Repository.AddSystemMessage(playerByUUID, 4386, LangFunc.GetText(LangType.Ru, DataName.AutoLombardBuybackWarningSms, num, row.Model, row.Number, text), ServerTime.NowMsk);
			}
			using ServerBD serverBD = ServerDb.OpenMain();
			serverBD.VehicleLombard.Where((VehicleLombards r) => r.Id == row.Id).Set((VehicleLombards r) => r.WarnedAt, DateTime.Now).Update();
		}
		catch (Exception arg)
		{
			Log.Write($"SendBuybackWarning Exception: {arg}");
		}
	}

	public static void MarkRedeemed(uint id, int autoId)
	{
		ActiveAutoIds.TryRemove(autoId, out var _);
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			_ = 1;
			try
			{
				await using ServerBD db = ServerDb.OpenMain();
				await db.VehicleLombard.Where((VehicleLombards r) => r.Id == id).Set((VehicleLombards r) => r.Status, "redeemed").UpdateAsync();
			}
			catch (Exception arg)
			{
				Log.Write($"MarkRedeemed Exception: {arg}");
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "MarkRedeemed", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\VehicleLombard\\VehicleLombardRepository.cs", 471) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("VehicleLombardRepository admit rejected");
		}
	}

	public static void ProcessExpiredEntries()
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			List<VehicleLombards> list = serverBD.VehicleLombard.Where((VehicleLombards r) => r.Status == "active" && r.ExpiresAt <= DateTime.Now).ToList();
			if (list.Count == 0)
			{
				return;
			}
			foreach (VehicleLombards item in list)
			{
				ExpireEntry(item);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ProcessExpiredEntries Exception: {arg}");
		}
	}

	private static void ExpireEntry(VehicleLombards row)
	{
		try
		{
			ActiveAutoIds.TryRemove(row.AutoId, out var _);
			NeptuneEvo.VehicleData.Models.VehicleData vehicleToAutoId = VehicleManager.GetVehicleToAutoId(row.AutoId);
			if (vehicleToAutoId != null && vehicleToAutoId.OwnerUuid <= 0)
			{
				VehicleManager.Remove(row.Number);
			}
			if (NeptuneEvo.ShopSupply.Repository.IsFeatureEnabled() && BusinessManager.VehInfosData.TryGetValue(row.Model, out BusinessManager.VehInfoData value2) && value2.salon == BusinessManager.AutoSaloType.MotorsDonate && value2.Supply.HasValue)
			{
				NeptuneEvo.ShopSupply.Repository.AddBonusVehicleStock(row.Model);
				Admin.AdminsLog(1, "[АвтоЛомбард] " + row.Model + " (" + row.Number + ") истёк срок — +1 к складу премиум-автосалона", 1, "#FFB833", highRankActionHide: true, 8);
			}
			using (ServerBD serverBD = ServerDb.OpenMain())
			{
				serverBD.VehicleLombard.Where((VehicleLombards r) => r.Id == row.Id).Set((VehicleLombards r) => r.Status, "expired").Update();
			}
			ExtPlayer playerByUUID = Main.GetPlayerByUUID(row.SellerUuid);
			if (playerByUUID != null && playerByUUID.IsCharacterData())
			{
				Notify.Send(playerByUUID, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AutoLombardExpiredNotify, row.Model, row.Number), 5000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ExpireEntry Exception: {arg}");
		}
	}

	public static bool ForceBuybackWarning(uint id)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			VehicleLombards vehicleLombards = serverBD.VehicleLombard.FirstOrDefault((VehicleLombards r) => r.Id == id && r.Status == "active" && r.ExpiresAt > DateTime.Now);
			if (vehicleLombards == null)
			{
				return false;
			}
			SendBuybackWarning(vehicleLombards, 15);
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"ForceBuybackWarning Exception: {arg}");
			return false;
		}
	}

	public static bool TrySetExpireMinutes(uint id, int minutes)
	{
		if (id == 0 || minutes < 0)
		{
			return false;
		}
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			if (serverBD.VehicleLombard.FirstOrDefault((VehicleLombards r) => r.Id == id && r.Status == "active") == null)
			{
				return false;
			}
			DateTime value = DateTime.Now.AddMinutes(minutes);
			serverBD.VehicleLombard.Where((VehicleLombards r) => r.Id == id).Set((VehicleLombards r) => r.ExpiresAt, value).Update();
			return true;
		}
		catch (Exception arg)
		{
			Log.Write($"TrySetExpireMinutes Exception: {arg}");
			return false;
		}
	}

	public static void ForceExpire(uint id)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			VehicleLombards vehicleLombards = serverBD.VehicleLombard.FirstOrDefault((VehicleLombards r) => r.Id == id && r.Status == "active");
			if (vehicleLombards != null)
			{
				ExpireEntry(vehicleLombards);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"ForceExpire Exception: {arg}");
		}
	}

	public static List<VehicleLombardEntry> GetActiveEntriesForAdmin(int sellerUuid = 0)
	{
		try
		{
			using ServerBD serverBD = ServerDb.OpenMain();
			IQueryable<VehicleLombards> source = serverBD.VehicleLombard.Where((VehicleLombards r) => r.Status == "active");
			if (sellerUuid > 0)
			{
				source = source.Where((VehicleLombards r) => r.SellerUuid == sellerUuid);
			}
			return source.OrderBy((VehicleLombards r) => r.ExpiresAt).ToList().Select(MapEntry)
				.ToList();
		}
		catch (Exception arg)
		{
			Log.Write($"GetActiveEntriesForAdmin Exception: {arg}");
			return new List<VehicleLombardEntry>();
		}
	}

	private static VehicleLombardEntry MapEntry(VehicleLombards row)
	{
		return new VehicleLombardEntry
		{
			Id = row.Id,
			AutoId = row.AutoId,
			SellerUuid = row.SellerUuid,
			Number = row.Number,
			Model = row.Model,
			Payout = row.Payout,
			SoldAt = row.SoldAt,
			ExpiresAt = row.ExpiresAt,
			Status = row.Status
		};
	}

	public static int GetMinutesLeft(VehicleLombardEntry entry)
	{
		if (entry == null)
		{
			return 0;
		}
		TimeSpan timeSpan = entry.ExpiresAt - DateTime.Now;
		if (!(timeSpan.TotalMinutes <= 0.0))
		{
			return (int)Math.Ceiling(timeSpan.TotalMinutes);
		}
		return 0;
	}
}
