using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Gallery;

public class Repository
{
	private static int MaxGallery = 25;

	public static void AddGallery(ExtPlayer player, string link)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null)
		{
			if (phoneData.Gallery.Count >= MaxGallery)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "На телефоне нет места", 3000);
				return;
			}
			ClientphonePushGalleryA0Payload value = new ClientphonePushGalleryA0Payload
			{
				link = link,
				date = DateTime.Now
			};
			phoneData.Gallery.Add(new List<object>
			{
				link,
				DateTime.Now
			});
			ClientEvents.client_phone_pushGallery(player, EventJson.Of(value));
		}
	}

	public static void UploadPhoto(ExtPlayer player, string base64)
	{
		if (string.IsNullOrWhiteSpace(base64) || base64.Length > 30000)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Изображение слишком большое или пустое", 3000);
			ClientEvents.client_phone_uploadPhotoResult(player, "");
			return;
		}
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			try
			{
				var (ok, urlOrError) = await ImageUploadHelper.UploadAsync(base64).ConfigureAwait(continueOnCapturedContext: false);
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						if (!ok)
						{
							Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, urlOrError, 4000);
							ClientEvents.client_phone_uploadPhotoResult(player2, "");
						}
						else
						{
							ClientEvents.client_phone_uploadPhotoResult(player2, urlOrError);
						}
					}
				}, "UploadPhoto", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Gallery\\Repository.cs", 63);
			}
			catch (Exception e)
			{
				NeptuneEvo.Debugs.Repository.Exception(e);
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось загрузить фото", 3000);
						ClientEvents.client_phone_uploadPhotoResult(player2, "");
					}
				}, "UploadPhoto", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Gallery\\Repository.cs", 80);
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "UploadPhoto", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Players\\Phone\\Gallery\\Repository.cs", 58) != TaskQueueAdmitResult.Accepted)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
		}
	}

	public static void DellGallery(ExtPlayer player, string link)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData?.Gallery == null)
		{
			return;
		}
		List<object> list = phoneData.Gallery.FirstOrDefault((List<object> g) => g[0].Equals(link));
		if (list != null && phoneData.Gallery.Contains(list))
		{
			if (!string.IsNullOrEmpty(link) && link.StartsWith("https://cloud.trace-rp.com/uploads/", StringComparison.OrdinalIgnoreCase))
			{
				ImageDeleteHelper.DeleteImage(link);
			}
			phoneData.Gallery.Remove(list);
		}
	}
}
