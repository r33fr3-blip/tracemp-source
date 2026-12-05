using System;
using System.Collections.Generic;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Fractions.Progress;
using NeptuneEvo.Handles;
using NeptuneEvo.Jobs;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Tasks.Models;
using NeptuneEvo.Table.Tasks.Player;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.GUI;

internal class Docs : Script
{
	private static readonly nLog Log = new nLog("GUI.Docs");

	private static readonly JsonSerializerSettings DocsJson = JsonDefaults.Apply(new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore
	});

	private static List<DocsClass> DocsArray = new List<DocsClass>
	{
		new DocsClass("acceptPass", "свой паспорт", "паспорт"),
		new DocsClass("acceptLics", "свои лицензии", "лицензии"),
		new DocsClass("acceptIdcard", "свою ID-карту", "ID-карту"),
		new DocsClass("acceptCertificate", "своё удостоверение", "удостоверение")
	};

	public static void DocsFunction(ExtPlayer player, ExtPlayer target, int docsEnum)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null && target.GetSessionData() != null && target.IsCharacterData())
			{
				Vector3 position = target.Position;
				if (player.Position.DistanceTo(position) > 2f)
				{
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
					return;
				}
				if (!PlayerOfferGate.TryBeginRequest(target, DocsArray[docsEnum].Request, player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PersonHavBeenBusy), 7000);
					return;
				}
				Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouOfferShowDoc, DocsArray[docsEnum].SendFrom), 5000);
				EventSys.SendCoolMsg(target, "Предложение", "Документы", LangFunc.GetText(LangType.Ru, DataName.PlayerOfferShowDoc, DocsArray[docsEnum].Name) ?? "", "", 8000, player.GetOfferIdentityString());
				string text = ((!characterData.Gender) ? LangFunc.GetText(LangType.Ru, DataName.dostal) : LangFunc.GetText(LangType.Ru, DataName.dostala));
				Commands.RPChat("sme", player, text + " " + DocsArray[docsEnum].Name);
			}
		}
		catch (Exception ex)
		{
			Log.Write("DocsFunction Exception: " + ex.ToString());
		}
	}

	[CustomEvent("idcard")]
	public static void Event_Idcard(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			DocsFunction(player, target, 2);
		}
		catch (Exception ex)
		{
			Log.Write("Event_Idcard Exception: " + ex.ToString());
		}
	}

	[CustomEvent("certificate")]
	public static void Event_Certificate(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			FractionMemberData fractionMemberData = player.GetFractionMemberData();
			if (fractionMemberData != null)
			{
				if (fractionMemberData.Id == 0)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OnlyFracCan), 3000);
				}
				else if (!Manager.GovIds.Contains(fractionMemberData.Id))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.OnlyGosFracCan), 3000);
				}
				else if (!FractionIdentityService.HasCertificate(player))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Получите служебное удостоверение у регистратора в Government", 4000);
				}
				else
				{
					DocsFunction(player, target, 3);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_Certificate Exception: " + ex.ToString());
		}
	}

	[CustomEvent("passport.offer")]
	public static void Event_Passport(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			DocsFunction(player, target, 0);
		}
		catch (Exception ex)
		{
			Log.Write("Event_Passport Exception: " + ex.ToString());
		}
	}

	[CustomEvent("licenses.offer")]
	public static void Event_Licenses(ExtPlayer player, ExtPlayer target)
	{
		try
		{
			DocsFunction(player, target, 1);
		}
		catch (Exception ex)
		{
			Log.Write("Event_Licenses Exception: " + ex.ToString());
		}
	}

	public static void AcceptPasport(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			if (extPlayer == null)
			{
				return;
			}
			sessionData.RequestData = new RequestData();
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (player.Position.DistanceTo(extPlayer.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			FractionMemberData fractionMemberData = extPlayer.GetFractionMemberData();
			string item = (characterData.Gender ? LangFunc.GetText(LangType.Ru, DataName.Mans) : LangFunc.GetText(LangType.Ru, DataName.Womens));
			string item2 = ((fractionMemberData != null && Manager.FractionNames.TryGetValue(fractionMemberData.Id, out string value)) ? (value ?? LangFunc.GetText(LangType.Ru, DataName.No)) : LangFunc.GetText(LangType.Ru, DataName.No));
			if (fractionMemberData != null && ((fractionMemberData.Id >= 1 && fractionMemberData.Id <= 5) || fractionMemberData.Id == 9 || (fractionMemberData.Id >= 10 && fractionMemberData.Id <= 13)))
			{
				item2 = LangFunc.GetText(LangType.Ru, DataName.No);
			}
			string item3 = ((characterData.WorkID > 0) ? WorkManager.JobStats[characterData.WorkID - 1] : LangFunc.GetText(LangType.Ru, DataName.NoWorker));
			string a = JsonConvert.SerializeObject(new List<object>
			{
				characterData.UUID,
				characterData.FirstName ?? string.Empty,
				characterData.LastName ?? string.Empty,
				characterData.CreateDate.ToString("dd.MM.yyyy"),
				item,
				item2,
				item3
			});
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerShowYouPass, extPlayer.Value), 5000);
			Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouShowPassPlayer, player.Value), 5000);
			if (characterData.Gender)
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.HeShow, player.Name), player);
			}
			else
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.SheShow, player.Name), player);
			}
			player.AddTableScore(TableTaskId.Item12);
			if (player.GetUUID() != characterData.UUID)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_documents", 1, $"passport:{characterData.UUID}");
			}
			ClientEvents.passport_show(player, a);
			NeptuneEvo.BattlePass.Repository.UpdateReward(extPlayer, 101);
		}
		catch (Exception ex)
		{
			Log.Write("AcceptPasport Exception: " + ex.ToString());
		}
	}

	public static void AcceptLicenses(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			if (extPlayer == null)
			{
				return;
			}
			sessionData.RequestData = new RequestData();
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (player.Position.DistanceTo(extPlayer.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			string item = (characterData.Gender ? LangFunc.GetText(LangType.Ru, DataName.Mans) : LangFunc.GetText(LangType.Ru, DataName.Womens));
			string text = "";
			if (characterData.Licenses != null && Main.LicWords != null)
			{
				int num = Math.Min(characterData.Licenses.Count, Main.LicWords.Length);
				for (int i = 0; i < num; i++)
				{
					if (i < characterData.Licenses.Count && i < Main.LicWords.Length && characterData.Licenses[i])
					{
						text = text + Main.LicWords[i] + " / ";
					}
				}
			}
			if (text == "")
			{
				text = LangFunc.GetText(LangType.Ru, DataName.None);
			}
			List<string> value = new List<string>
			{
				characterData.FirstName ?? string.Empty,
				characterData.LastName ?? string.Empty,
				characterData.CreateDate.ToString("dd.MM.yyyy"),
				item,
				text
			};
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerShowLicyou, extPlayer.Value), 5000);
			Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouShowLicPlayer, player.Value), 5000);
			if (characterData.Gender)
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.HeShowLic, player.Name), player);
			}
			else
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.SheShowLic, player.Name), player);
			}
			string a = JsonConvert.SerializeObject(value);
			ClientEvents.licenses_show(player, a);
			if (player.GetUUID() != characterData.UUID)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_documents", 1, $"passport:{characterData.UUID}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("AcceptLicenses Exception: " + ex.ToString());
		}
	}

	public static void AcceptIdcard(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			if (extPlayer == null)
			{
				return;
			}
			sessionData.RequestData = new RequestData();
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (player.Position.DistanceTo(extPlayer.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			string text = "";
			if (characterData.Licenses != null && Main.LicWords != null)
			{
				int num = Math.Min(characterData.Licenses.Count, Main.LicWords.Length);
				for (int i = 0; i < num; i++)
				{
					if (i < characterData.Licenses.Count && i < Main.LicWords.Length && characterData.Licenses[i])
					{
						text = text + Main.LicWords[i] + " / ";
					}
				}
			}
			if (text == "")
			{
				text = LangFunc.GetText(LangType.Ru, DataName.Nothing);
			}
			ClientdocsA1Payload value = new ClientdocsA1Payload
			{
				name = (characterData.FirstName ?? string.Empty),
				surname = (characterData.LastName ?? string.Empty),
				rank = extPlayer.GetFractionRankName(),
				cardNO = player.Value.ToString(),
				dateReg = characterData.CreateDate.ToString("dd.MM.yyyy"),
				gender = (characterData.Gender ? LangFunc.GetText(LangType.Ru, DataName.Mans) : LangFunc.GetText(LangType.Ru, DataName.Womens)),
				lic = text
			};
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerShowIdToYou, extPlayer.Value), 5000);
			Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouShowIdToPlayer, player.Value), 5000);
			if (characterData.Gender)
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.HePokazal, player.Value), player);
			}
			else
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.ShePokazala, player.Value), player);
			}
			ClientEvents.client_docs(player, "passport", EventJson.Of(value, DocsJson));
			if (player.GetUUID() != characterData.UUID)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_documents", 1, $"passport:{characterData.UUID}");
			}
		}
		catch (Exception ex)
		{
			Log.Write("AcceptIdcard Exception: " + ex.ToString());
		}
	}

	public static void AcceptCertificate(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !player.IsCharacterData())
			{
				return;
			}
			ExtPlayer extPlayer = sessionData.RequestData.From;
			if (extPlayer == null)
			{
				return;
			}
			sessionData.RequestData = new RequestData();
			CharacterData characterData = extPlayer.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			FractionMemberData fractionMemberData = extPlayer.GetFractionMemberData();
			if (fractionMemberData == null || !FractionIdentityService.HasCertificate(extPlayer))
			{
				return;
			}
			if (player.Position.DistanceTo(extPlayer.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			ClientdocsA1Payload value = new ClientdocsA1Payload
			{
				name = (characterData.FirstName ?? string.Empty),
				surname = (characterData.LastName ?? string.Empty),
				rank = extPlayer.GetFractionRankName(),
				cardNO = player.Value.ToString(),
				gender = (characterData.Gender ? "male" : "female")
			};
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PokazalVamUdostoverenie, extPlayer.Value), 5000);
			Notify.Send(extPlayer, NotifyType.Info, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouPokazalUdostoverenie, player.Value), 5000);
			if (characterData.Gender)
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.PokazalUdo, player.Value), player);
			}
			else
			{
				Commands.RPChat("sme", extPlayer, LangFunc.GetText(LangType.Ru, DataName.PokazalaUdo, player.Value), player);
			}
			string a = "";
			switch (fractionMemberData.Id)
			{
			case 6:
				a = "goverment";
				break;
			case 7:
			case 18:
				a = "lspd";
				break;
			case 8:
				a = "ems";
				break;
			case 9:
				a = "fib";
				break;
			case 14:
				a = "army";
				break;
			case 17:
				a = "msc";
				break;
			case 15:
				a = "lsnews";
				break;
			}
			ClientEvents.client_docs(player, a, EventJson.Of(value, DocsJson));
			if (player.GetUUID() != characterData.UUID)
			{
				NeptuneEvo.Fractions.Progress.Repository.Record(player, "check_documents", 1, $"passport:{characterData.UUID}");
				NeptuneEvo.Fractions.Progress.Repository.Record(extPlayer, "show_id_card");
			}
		}
		catch (Exception ex)
		{
			Log.Write("AcceptCertificate Exception: " + ex.ToString());
		}
	}

	[CustomEvent("viewBadge")]
	public static void Event_viewBadge(ExtPlayer player, ExtPlayer target, string action)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			SessionData sessionData = target.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData2 = target.GetCharacterData();
			if (characterData2 == null)
			{
				return;
			}
			if (player.Position.DistanceTo(target.Position) > 2f)
			{
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerTooFar), 3000);
				return;
			}
			FractionMemberData fractionMemberData = target.GetFractionMemberData();
			if (!(action == "Посмотреть значок"))
			{
				if (!(action == "Посмотреть бейджик"))
				{
					return;
				}
				if (fractionMemberData == null || fractionMemberData.Id != 9 || !sessionData.WorkData.OnDuty)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNoBadges), 3000);
					return;
				}
				if (characterData.Gender)
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HeSeeBadge, target.Name), target);
				}
				else
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SheSeeBadge, target.Name), target);
				}
				ClientdocsA1Payload value = new ClientdocsA1Payload
				{
					gender = (characterData2.Gender ? "male" : "female"),
					name = characterData2.LastName
				};
				ClientEvents.client_docs(player, "fibbadge", EventJson.Of(value, DocsJson));
			}
			else if (fractionMemberData == null || (fractionMemberData.Id != 7 && fractionMemberData.Id != 18) || !sessionData.WorkData.OnDuty)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlayerNoBadge), 3000);
			}
			else
			{
				if (characterData.Gender)
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.HeSeeZnak, target.Name), target);
				}
				else
				{
					Commands.RPChat("sme", player, LangFunc.GetText(LangType.Ru, DataName.SheSeeZnak, target.Name), target);
				}
				ClientdocsA1Payload value2 = new ClientdocsA1Payload
				{
					gender = (characterData2.Gender ? "male" : "female"),
					name = characterData2.FirstName,
					surname = characterData2.LastName,
					rank = target.GetFractionRankName(),
					cardNO = target.Value.ToString()
				};
				ClientEvents.client_docs(player, "lspdbadge", EventJson.Of(value2, DocsJson));
			}
		}
		catch (Exception ex)
		{
			Log.Write("Event_viewBadge Exception: " + ex.ToString());
		}
	}
}
