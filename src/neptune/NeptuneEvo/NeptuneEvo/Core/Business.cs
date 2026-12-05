using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Businesses.GasStation;
using NeptuneEvo.Businesses.GasStation.Configs;
using NeptuneEvo.Businesses.History;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Debugs;
using NeptuneEvo.Fractions;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players.Phone.Property;
using NeptuneEvo.Utils.Sync;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

public class Business
{
	public const string StateOwnerName = "Государство";

	[JsonIgnore]
	private ExtMarker? marker;

	[JsonIgnore]
	private ExtTextLabel? label;

	[JsonIgnore]
	private ExtTextLabel? mafiaLabel;

	[JsonIgnore]
	private ExtColShape? shape;

	[JsonIgnore]
	private ExtColShape? truckerShape;

	[JsonIgnore]
	public long Zatratq;

	[JsonIgnore]
	public int Pribil;

	public bool IsAuction;

	public bool IsSave;

	public int ID { get; set; }

	public int OwnerUuid { get; set; }

	public string Owner { get; set; } = "";

	public long SellPrice { get; set; }

	public int Type { get; set; }

	public string Address { get; set; } = "";

	public List<Product> Products { get; set; } = new List<Product>();

	public int BankID { get; set; }

	public int CashBankId { get; set; }

	public Vector3 EnterPoint { get; set; }

	public Vector3 UnloadPoint { get; set; }

	public int Mafia { get; set; }

	public double Tax { get; set; }

	public List<Order> Orders { get; set; } = new List<Order>();

	public Business(int id, string owner, int ownerUuid, long sellPrice, int type, List<Product> products, Vector3 enterPoint, Vector3 unloadPoint, int bankID, int mafia, List<Order> orders, double tax = 0.05)
	{
		ID = id;
		Owner = owner;
		OwnerUuid = ownerUuid;
		SellPrice = sellPrice;
		Type = type;
		foreach (Product product in products)
		{
			if (product.Ordered && !orders.Any((Order o) => o.Name == product.Name))
			{
				product.Ordered = false;
			}
		}
		Products = products;
		EnterPoint = enterPoint;
		UnloadPoint = unloadPoint;
		BankID = bankID;
		Mafia = mafia;
		Orders = orders;
		Zatratq = 0L;
		Pribil = 0;
		Tax = tax;
		IsAuction = false;
		foreach (Order order in orders)
		{
			do
			{
				order.UID = ThreadSafeRandom.Next(0, 999999);
			}
			while (BusinessManager.Orders.ContainsKey(order.UID));
			BusinessManager.Orders.TryAdd(order.UID, ID);
		}
		float num = ((Type == 1) ? 10f : ((Type != 12) ? 1f : 5f));
		shape = CustomColShape.CreateCylinderColShape(EnterPoint, num, 3f, 0u, ColShapeEnums.BusinessAction, ID);
		Main.CreateBlip(new Main.BlipData(BusinessManager.BlipByType[Type], BusinessManager.BusinessTypeNames[Type], EnterPoint, BusinessManager.BlipColorByType[Type], shortRange1: true, 0.9f));
		float range = ((Type == 1) ? 5f : 20f);
		string text = "~w~" + BusinessManager.BusinessTypeNames[Type] + "\n";
		text = (IsAuction ? (text + "~w~Выставлен на аукцион\n") : ((!IsOwner()) ? (text + "~w~Цена: ~g~" + Wallet.Format(SellPrice) + "$\n") : (text + "~p~" + Owner + "\n"))) + $"~c~ID{ID}";
		label = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel(Main.StringToU16(text), new Vector3(EnterPoint.X, EnterPoint.Y, (double)EnterPoint.Z + 1.5), range, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
		mafiaLabel = (ExtTextLabel)NAPI.TextLabel.CreateTextLabel("~w~Мафия: ~w~пусто", new Vector3(EnterPoint.X, EnterPoint.Y, EnterPoint.Z + 2f), 5f, 0.5f, 0, new Color(255, 255, 255), entitySeethrough: true, 0u);
		UpdateLabel();
		if (Type != 1)
		{
			marker = (ExtMarker)NAPI.Marker.CreateMarker(1, EnterPoint - new Vector3(0f, 0f, num - 0.3f), new Vector3(), new Vector3(), num, new Color(255, 255, 255, 220), bobUpAndDown: false, 0u);
		}
	}

	public void UpdateLabel()
	{
		if (Trigger.IsOnMainThread)
		{
			ApplyLabelTextOnMain();
		}
		else
		{
			Trigger.SetMainTask(ApplyLabelTextOnMain, "UpdateLabel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6496);
		}
	}

	public void ApplyLabelTextOnMain()
	{
		try
		{
			string text = "";
			if (Type == 1)
			{
				List<Product> list = Products.Where((Product p) => BusinessManager.BusProductsData.ContainsKey(p.Name) && Controller.Config.PetrolTypes.Values.FirstOrDefault((PetrolTypeData x) => x.Name == p.Name) != null).ToList();
				if (list.Count > 0)
				{
					foreach (Product item in list)
					{
						long finalPrice = BusinessManager.GetFinalPrice(item);
						text = text + "~w~" + item.Name + ": ~g~" + Wallet.Format(finalPrice) + "$/л\n";
					}
				}
				text = text + "\n~w~" + BusinessManager.BusinessTypeNames[Type] + "\n";
			}
			else
			{
				text = "~w~" + BusinessManager.BusinessTypeNames[Type] + "\n";
			}
			if (IsAuction)
			{
				text += "~w~Выставлен на аукцион\n";
			}
			else
			{
				text = ((!IsOwner()) ? (text + "~w~Цена: ~g~" + Wallet.Format(SellPrice) + "$\n") : (text + "~p~" + Owner + "\n"));
			}
			text += $"~c~ID{ID}";
			if (label != null && label.Exists)
			{
				NAPI.TextLabel.SetTextLabelText(label, text);
			}
			if (mafiaLabel != null && mafiaLabel.Exists)
			{
				if (Mafia != -1)
				{
					NAPI.TextLabel.SetTextLabelText(mafiaLabel, "~w~Мафия: ~r~" + Manager.GetName(Mafia));
				}
				else
				{
					NAPI.TextLabel.SetTextLabelText(mafiaLabel, "~w~Мафия: ~w~пусто");
				}
			}
		}
		catch (Exception ex)
		{
			BusinessManager.Log.Write("UpdateLabel Exception: " + ex.ToString());
		}
	}

	public void Destroy()
	{
		try
		{
			if (marker != null && marker.Exists)
			{
				marker.Delete();
			}
			marker = null;
			if (label != null && label.Exists)
			{
				label.Delete();
			}
			label = null;
			if (mafiaLabel != null && mafiaLabel.Exists)
			{
				mafiaLabel.Delete();
			}
			mafiaLabel = null;
			CustomColShape.DeleteColShape(shape);
			shape = null;
			CustomColShape.DeleteColShape(truckerShape);
			truckerShape = null;
		}
		catch (Exception ex)
		{
			BusinessManager.Log.Write("Destroy Exception: " + ex.ToString());
		}
	}

	public Task Save(ServerBD db)
	{
		return SaveForPurchaseAsync(db);
	}

	public Task<bool> SaveForPurchaseAsync(ServerBD db)
	{
		return EconomyWriteCoordinator.RunAsync(new string[1] { EconomyWriteCoordinator.Business(ID) }, () => SaveHeld(db));
	}

	private async Task<bool> SaveHeld(ServerBD db)
	{
		try
		{
			IsSave = false;
			Bank.SetSave(BankID);
			Bank.SetSave(CashBankId);
			int num = await db.Businesses.Where((global::Database.Businesses b) => b.Id == ID).Set((global::Database.Businesses b) => b.Sellprice, SellPrice).Set((global::Database.Businesses b) => b.Products, JsonConvert.SerializeObject(Products))
				.Set((global::Database.Businesses b) => b.Money, BankID)
				.Set((global::Database.Businesses b) => b.CashBankId, CashBankId)
				.Set((global::Database.Businesses b) => b.Mafia, Mafia)
				.Set((global::Database.Businesses b) => b.Orders, JsonConvert.SerializeObject(Orders))
				.UpdateAsync(SqlExecutionScope.CurrentToken);
			if (num != 1)
			{
				IsSave = true;
			}
			return num == 1;
		}
		catch (OperationCanceledException) when (SqlExecutionScope.CurrentToken.IsCancellationRequested)
		{
			IsSave = true;
			throw;
		}
		catch (Exception e)
		{
			IsSave = true;
			NeptuneEvo.Debugs.Repository.Exception(e);
			return false;
		}
	}

	public void BuyItemBusiness(int uuid, string itemName, int price, int count = 1)
	{
		if (count < 1)
		{
			count = 1;
		}
		int num = BusinessManager.GetHistoryUnitCost(itemName) * count;
		int num2 = (int)Math.Round((double)price * Tax);
		int profit = Math.Max(price - num - num2, 0);
		NeptuneEvo.Businesses.History.Repository.AddHistory(uuid, ID, itemName, price, count, num, num2, profit);
		Pribil += price;
		if (price > 0 && CashBankId > 0)
		{
			int cashBankId = CashBankId;
			int bizId = ID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (await BankTransferStore.TryCreditAsync(cashBankId, price).ConfigureAwait(continueOnCapturedContext: false))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						GameLog.Money($"biz({bizId})", $"bank({cashBankId})", price, "bizSaleProfit");
					}, "BuyItemBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6621).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyItemBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6617) != TaskQueueAdmitResult.Accepted)
			{
				BusinessManager.Log.Write("Businesses admit rejected");
			}
		}
	}

	public void BuyItemClothBusiness(int uuid, string itemName, int price, int count = 1)
	{
		if (count < 1)
		{
			count = 1;
		}
		int cost = BusinessManager.GetHistoryUnitCost(itemName) * count;
		int tax = (int)Math.Round((double)price * Tax);
		int credit = (int)((double)price * 0.5);
		NeptuneEvo.Businesses.History.Repository.AddHistory(uuid, ID, itemName, price, count, cost, tax, credit);
		Pribil += credit;
		if (credit > 0 && CashBankId > 0)
		{
			int cashBankId = CashBankId;
			int bizId = ID;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				if (await BankTransferStore.TryCreditAsync(cashBankId, credit).ConfigureAwait(continueOnCapturedContext: false))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						GameLog.Money($"biz({bizId})", $"bank({cashBankId})", credit, "bizSaleProfit");
					}, "BuyItemClothBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6647).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyItemClothBusiness", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6643) != TaskQueueAdmitResult.Accepted)
			{
				BusinessManager.Log.Write("Businesses admit rejected");
			}
		}
	}

	public void SetOwner(int ownerUuid, ExtPlayer? onlinePlayer = null)
	{
		OwnerUuid = ownerUuid;
		Owner = ((ownerUuid > 0) ? PropertyOwnerHelper.ResolveOwnerName(ownerUuid) : "Государство");
		IsAuction = false;
		IsSave = true;
		Trigger.SetMainTask(() =>
		{
			try
			{
				UpdateLabel();
				ExtPlayer extPlayer = onlinePlayer ?? Main.GetPlayerByUUID(ownerUuid);
				if (extPlayer != null)
				{
					VehicleManager.TryUnimpoundForPlayer(extPlayer);
				}
				if (extPlayer != null && extPlayer.IsCharacterData())
				{
					BusinessManager.SetupBusinessBlipsForPlayer(extPlayer);
				}
			}
			catch (Exception arg)
			{
				BusinessManager.Log.Write($"SetOwner Task Exception: {arg}");
			}
		}, "SetOwner", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Businesses.cs", 6666);
	}

	public void SetDisplayOwner(string displayName, bool refreshLabel = true)
	{
		Owner = displayName ?? string.Empty;
		if (refreshLabel)
		{
			UpdateLabel();
		}
	}

	public void ClearOwner()
	{
		int ownerUuid = OwnerUuid;
		OwnerUuid = 0;
		Owner = "Государство";
		UpdateLabel();
		IsSave = true;
		ExtPlayer playerByUUID = Main.GetPlayerByUUID(ownerUuid);
		if (playerByUUID != null && playerByUUID.IsCharacterData())
		{
			BusinessManager.SetupBusinessBlipsForPlayer(playerByUUID);
			NeptuneEvo.Players.Phone.Property.Repository.LoadProperty(playerByUUID);
			NeptuneEvo.Chars.Repository.PlayerStats(playerByUUID);
		}
	}

	public bool IsOwner()
	{
		return OwnerUuid > 0;
	}

	public bool IsOwner(ExtPlayer player)
	{
		if (player == null || !player.IsCharacterData() || OwnerUuid <= 0)
		{
			return false;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			return OwnerUuid == characterData.UUID;
		}
		return false;
	}

	public bool IsOwner(int uuid)
	{
		if (OwnerUuid > 0)
		{
			return OwnerUuid == uuid;
		}
		return false;
	}

	public bool IsPlayerOwner(ExtPlayer player)
	{
		return IsOwner(player);
	}
}
