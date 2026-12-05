using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.LSNews;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Players.Phone.News.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.News;

public class Repository
{
	private static int PriceSymbol = 3;

	private static List<List<object>> NewsList = new List<List<object>>();

	private static readonly Dictionary<int, List<object>> NewsById = new Dictionary<int, List<object>>();

	private static readonly Dictionary<List<object>, int> IdByNews = new Dictionary<List<object>, int>();

	private static string NewsListJson = JsonConvert.SerializeObject(NewsList);

	private static bool NewsListDirty;

	public static void Add(ExtPlayer player, string text, string? link, sbyte type, bool isPremium)
	{
		if (link == null)
		{
			link = string.Empty;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(text))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.VvedireCorrect), 3000);
			return;
		}
		if (DateTime.Now < sessionData.TimingsData.NextAD)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantGoAdNow), 3000);
			return;
		}
		if (LsNewsSystem.IsAdvertToName(player.Name))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdAlreadyQueue), 3000);
			return;
		}
		if (characterData.Sim == -1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoSimcard), 3000);
			return;
		}
		if (text.Length < 15 || text.Length > 300)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.AdTooShort), 3000);
			return;
		}
		switch (type)
		{
		case 0:
		case 1:
		case 2:
		case 3:
		case 4:
		case 10:
		case 11:
		{
			int num = text.Length * PriceSymbol;
			if (isPremium)
			{
				num *= 2;
			}
			int bank = characterData.Bank;
			int sessionGeneration = sessionData.SessionGeneration;
			CancellationToken lifecycleToken = sessionData.LifecycleToken;
			AdvertData advert = new AdvertData
			{
				Author = sessionData.Name,
				AuthorSIM = characterData.Sim,
				AD = Main.BlockSymbols(text),
				Link = link,
				Editor = "",
				EditedAD = "",
				Opened = DateTime.Now,
				Closed = new DateTime(1000, 1, 1),
				Status = false,
				Type = type,
				IsPremium = isPremium
			};
			DateTime previousCooldown = sessionData.TimingsData.NextAD;
			DateTime reservedCooldown = DateTime.Now.AddMinutes(15.0);
			AdvertisementSubmission submission = new AdvertisementSubmission
			{
				Advert = advert,
				BankId = bank,
				Price = num,
				PlayerId = player.Value,
				SessionGeneration = sessionGeneration,
				CharacterUuid = characterData.UUID,
				PreviousCooldown = previousCooldown,
				ReservedCooldown = reservedCooldown
			};
			sessionData.TimingsData.NextAD = reservedCooldown;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, lifecycleToken);
				AdvertisementSubmissionStatus result = await LsNewsSystem.AddAdvert(submission, cancellation.Token).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (player.GetCharacterData() == characterData && player.GetSessionData() == sessionData && sessionData.SessionGeneration == sessionGeneration && sessionData.IsConnect && !(sessionData.TimingsData.NextAD != reservedCooldown) && result != AdvertisementSubmissionStatus.Committed)
					{
						if (result != AdvertisementSubmissionStatus.Unknown)
						{
							sessionData.TimingsData.NextAD = previousCooldown;
						}
						ExtPlayer player2 = player;
						string msg = ((result == AdvertisementSubmissionStatus.InsufficientFunds) ? LangFunc.GetText(LangType.Ru, DataName.NoBankMoney) : ((result == AdvertisementSubmissionStatus.AlreadyQueued) ? LangFunc.GetText(LangType.Ru, DataName.AdAlreadyQueue) : ((result == AdvertisementSubmissionStatus.Unknown) ? "Не удалось подтвердить подачу объявления. Обратитесь к администрации" : "Не удалось подать объявление. Оплата не списана")));
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, msg, 3000);
					}
				}, "Add", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\News\\Repository.cs", 108).ConfigureAwait(continueOnCapturedContext: false);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Add", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\News\\Repository.cs", 104) != TaskQueueAdmitResult.Accepted)
			{
				sessionData.TimingsData.NextAD = previousCooldown;
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
			break;
		}
		}
	}

	public static void AddList(AdvertData advert, string message, DateTime? publishedAt = null)
	{
		if (!NewsById.ContainsKey(advert.ID))
		{
			DateTime dateTime = publishedAt ?? DateTime.Now;
			if (!(dateTime.AddHours(1.0) <= DateTime.Now))
			{
				List<object> list = new List<object>
				{
					dateTime.AddHours(1.0),
					advert.Author ?? "",
					advert.AuthorSIM,
					message ?? "",
					advert.Link ?? "",
					advert.Type,
					advert.IsPremium,
					dateTime
				};
				NewsList.Add(list);
				NewsById[advert.ID] = list;
				IdByNews[list] = advert.ID;
				NewsListDirty = true;
			}
		}
	}

	public static void Dell()
	{
		List<List<object>> list = NewsList.Where((List<object> d) => DateTime.Now >= (DateTime)d[0]).ToList();
		if (list.Count <= 0)
		{
			return;
		}
		foreach (List<object> item in list)
		{
			NewsList.Remove(item);
			if (IdByNews.TryGetValue(item, out var value))
			{
				IdByNews.Remove(item);
				NewsById.Remove(value);
			}
			if (item[4] is string text && text.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
			{
				ImageDeleteHelper.DeleteImage(text);
			}
		}
		NewsListDirty = true;
	}

	public static void LoadNews(ExtPlayer player)
	{
		if (player.IsCharacterData())
		{
			if (NewsListDirty)
			{
				NewsListJson = JsonConvert.SerializeObject(NewsList);
				NewsListDirty = false;
			}
			ClientEvents.client_phone_initNews(player, PriceSymbol, NewsListJson);
		}
	}
}
