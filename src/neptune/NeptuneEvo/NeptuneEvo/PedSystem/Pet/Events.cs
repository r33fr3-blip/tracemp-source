using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.PedSystem.Pet;

internal class Events : Script
{
	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.PedSystem.Pet.Events.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			Repository.LoadInGame();
		}
	}

	[CustomEvent("server.pet.getBall")]
	public void Save(ExtPlayer player, ExtPed ped)
	{
		if (InboundArgs.server_pet_getBallArgs.TryParse(new object[1] { ped }, out var dto, out var _))
		{
			ped = (ExtPed)dto.A0;
			if (ped != null)
			{
				ped.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint>()));
			}
			Repository.AddBall(player);
		}
	}

	[CustomEvent("server.pet.sniff")]
	public void OnSniff(ExtPlayer player, ExtPlayer target)
	{
		if (InboundArgs.server_pet_sniffArgs.TryParse(new object[1] { target }, out var dto, out var _))
		{
			ExtPlayer extPlayer = ExtPlayer.FromEntity(dto.A0 as Entity);
			if (!(extPlayer == null))
			{
				Repository.OnSniff(player, extPlayer);
			}
		}
	}

	[CustomEvent("server.pet.topos")]
	public void OnToPos(ExtPlayer player)
	{
		Repository.OnToPos(player);
	}

	[CustomEvent("server.pet.dellball")]
	public void petshopbuy(ExtPlayer player, ExtPed ped, float xPos, float yPos, float zPos)
	{
		if (InboundArgs.server_pet_dellballArgs.TryParse(new object[4] { ped, xPos, yPos, zPos }, out var dto, out var _))
		{
			ped = (ExtPed)dto.A0;
			xPos = dto.A1;
			yPos = dto.A2;
			zPos = dto.A3;
			if (ped != null)
			{
				ped.SetSharedData("attachmentsData", JsonConvert.SerializeObject(new List<uint> { Attachments.AttachmentsName.Ball }));
			}
			ClientEvents.client_pet_dellballInRange(new Vector3(xPos, yPos, zPos), 200f, xPos, yPos, zPos);
		}
	}

	[CustomEvent("server.pet.setEat")]
	public void SetEat(ExtPlayer player)
	{
		Repository.SetEat(player);
	}

	[CustomEvent("server.pet.updateDim")]
	public void OnUpdateDim(ExtPlayer player)
	{
	}

	private static void UnlockPetshopBuy(ExtPlayer player)
	{
		try
		{
			if (!(player == null))
			{
				ClientEvents.client_petshop_buyUnlock(player);
			}
		}
		catch (Exception)
		{
		}
	}

	[CustomEvent("server.petshop.buy")]
	public void petshopbuy(ExtPlayer player, int index)
	{
		if (!InboundArgs.server_petshop_buyArgs.TryParse(new object[1] { index }, out var dto, out var _))
		{
			UnlockPetshopBuy(player);
			return;
		}
		index = dto.A0;
		if (!FunctionsAccess.IsWorking("pet"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			UnlockPetshopBuy(player);
		}
		else
		{
			Repository.Create(player, index);
		}
	}
}
