using System;
using System.Collections.Generic;
using NeptuneEvo.Chars;

namespace NeptuneEvo.Businesses.GunShop;

public sealed class GunShopPurchase
{
	public string Id = Guid.NewGuid().ToString("N");

	public int Uuid;

	public int BusinessId;

	public int BankId;

	public int CashBankId;

	public int Count;

	public int Price;

	public int Slots;

	public int Cost;

	public int Tax;

	public bool Card;

	public string ProductName = "";

	public List<InventoryDomainService.WarehouseGrantLine> Lines = new List<InventoryDomainService.WarehouseGrantLine>();

	public string Key => "gun_shop:purchase:" + Id;
}
