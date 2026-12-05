using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using LinqToDB;
using LinqToDB.Data;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players.Animations;
using NeptuneEvo.Players.Phone.Call.Models;
using NeptuneEvo.Players.Phone.Contacts.Models;
using NeptuneEvo.Players.Phone.Gps;
using NeptuneEvo.Players.Phone.Messages;
using NeptuneEvo.Players.Phone.Messages.Models;
using NeptuneEvo.Players.Phone.Models;
using NeptuneEvo.Players.Phone.Recents.Models;
using NeptuneEvo.Players.Phone.Settings.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.World.Weather;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone;

public class Repository
{
	private const int JsonChunkSize = 8000;

	public static void OpenIpad(ExtPlayer player)
	{
		if (!player.IsInVehicle)
		{
			Trigger.PlayAnimation(player, "amb@code_human_in_bus_passenger_idles@female@tablet@base", "base", 49);
			Attachments.AddAttachment(player, Attachments.AttachmentsName.Tablet);
		}
	}

	public static void CloseIpad(ExtPlayer player)
	{
		if (!player.IsInVehicle)
		{
			Attachments.RemoveAttachment(player, Attachments.AttachmentsName.Tablet);
			Trigger.StopUpperBodyAnimation(player, "amb@code_human_in_bus_passenger_idles@female@tablet@base", "base");
		}
	}

	public static void PhoneAnim(ExtPlayer player, int id)
	{
		if (player.IsCharacterData())
		{
			ClientEvents.client_phone_animInRange(player.Position, 50f, player.Id, id);
		}
	}

	public static void Open(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && !phoneData.IsOpen)
		{
			phoneData.IsOpen = true;
			AnimPlay(player);
		}
	}

	public static void AnimPlay(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.IsOpen)
		{
			CallData call = phoneData.Call;
			if (call == null || (call.Type != CallType.Calling && call.Type != CallType.Talk))
			{
				NeptuneEvo.Players.Animations.Repository.PlayScenario(player, "cphone_base");
			}
		}
	}

	public static void Close(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.IsOpen)
		{
			AnimStop(player);
			phoneData.IsOpen = false;
		}
	}

	public static void AnimStop(ExtPlayer player)
	{
		PhoneData phoneData = player.getPhoneData();
		if (phoneData != null && phoneData.IsOpen)
		{
			CallData call = phoneData.Call;
			if (call == null || (call.Type != CallType.Calling && call.Type != CallType.Talk))
			{
				NeptuneEvo.Players.Animations.Repository.StopScenario(player);
			}
		}
	}

	private static bool IsEmptyJson(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return true;
		}
		string text = json.Trim();
		if (!(text == "[]"))
		{
			return text == "{}";
		}
		return true;
	}

	private static string? ToDbJsonOrNull(string json)
	{
		if (!IsEmptyJson(json))
		{
			return json;
		}
		return null;
	}

	private static Dictionary<int, List<object>> ParseContacts(string json)
	{
		if (IsEmptyJson(json))
		{
			return new Dictionary<int, List<object>>();
		}
		try
		{
			JToken jToken = JToken.Parse(json);
			if (jToken.Type == JTokenType.Array)
			{
				return new Dictionary<int, List<object>>();
			}
			if (jToken.Type != JTokenType.Object)
			{
				return new Dictionary<int, List<object>>();
			}
			return jToken.ToObject<Dictionary<int, List<object>>>() ?? new Dictionary<int, List<object>>();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return new Dictionary<int, List<object>>();
		}
	}

	private static List<T> ParseList<T>(string json)
	{
		if (IsEmptyJson(json))
		{
			return new List<T>();
		}
		try
		{
			return JsonConvert.DeserializeObject<List<T>>(json) ?? new List<T>();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return new List<T>();
		}
	}

	private static SettingsData ParseSettings(string json)
	{
		if (IsEmptyJson(json))
		{
			return new SettingsData();
		}
		try
		{
			return JsonConvert.DeserializeObject<SettingsData>(json) ?? new SettingsData();
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			return new SettingsData();
		}
	}

	private static string? SerializeListOrNull<T>(ICollection<T> list)
	{
		if (list != null && list.Count != 0)
		{
			return JsonConvert.SerializeObject(list);
		}
		return null;
	}

	private static async Task<PhoneData> LoadSettings(ServerBD db, int uuid)
	{
		PhoneData phoneData = new PhoneData();
		try
		{
			Phoneinfoes phoneinfoes = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Phoneinfo.Where((Phoneinfoes pi) => pi.Uuid == uuid));
			if (phoneinfoes == null)
			{
				await db.ExecuteAsync("INSERT IGNORE INTO `phoneinfo` (`uuid`,`contacts`,`blackList`,`settings`,`gallery`,`recents`) VALUES (@uuid, @contacts, @blackList, @settings, @gallery, @recents)", new
				{
					uuid = uuid,
					contacts = "[]",
					blackList = "[]",
					settings = JsonConvert.SerializeObject(phoneData.Settings),
					gallery = "[]",
					recents = "[]"
				});
			}
			else
			{
				phoneData.BlackList = ParseList<int>(phoneinfoes.BlackList);
				phoneData.PhoneContacts = ContactsUnJson(ParseContacts(phoneinfoes.Contacts));
				phoneData.Settings = ParseSettings(phoneinfoes.Settings);
				phoneData.Recents = RecentsUnJson(ParseList<List<object>>(phoneinfoes.Recents));
				phoneData.Gallery = ParseList<List<object>>(phoneinfoes.Gallery);
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
		return phoneData;
	}

	public static async Task SaveSettings(ServerBD db, ExtPlayer player, int uuid)
	{
		try
		{
			PhoneData phoneData = player.getPhoneData();
			if (phoneData != null)
			{
				await SaveSettings(db, uuid, CaptureSaveSnapshot(phoneData));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
		}
	}

	public static PhoneSettingsSaveSnapshot CaptureSaveSnapshot(PhoneData phoneData)
	{
		return new PhoneSettingsSaveSnapshot
		{
			BlackList = SerializeListOrNull(phoneData.BlackList),
			Contacts = ToDbJsonOrNull(ContactsJson(phoneData.PhoneContacts)),
			Settings = JsonConvert.SerializeObject(phoneData.Settings ?? new SettingsData()),
			Recents = ToDbJsonOrNull(RecentsJson(phoneData.Recents)),
			Gallery = SerializeListOrNull(phoneData.Gallery)
		};
	}

	public static async Task SaveSettings(ServerBD db, int uuid, PhoneSettingsSaveSnapshot snapshot)
	{
		try
		{
			if (snapshot == null || await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Phoneinfo.Where((Phoneinfoes pi) => pi.Uuid == uuid).Set((Phoneinfoes pi) => pi.BlackList, snapshot.BlackList).Set((Phoneinfoes pi) => pi.Contacts, snapshot.Contacts)
				.Set((Phoneinfoes pi) => pi.Settings, snapshot.Settings)
				.Set((Phoneinfoes pi) => pi.Recents, snapshot.Recents)
				.Set((Phoneinfoes pi) => pi.Gallery, snapshot.Gallery)) > 0 || await LinqToDBAsyncCompatibility.AnyAsync(db.Phoneinfo, (Phoneinfoes pi) => pi.Uuid == uuid))
			{
				return;
			}
			int num = 0;
			try
			{
				await db.InsertAsync(new Phoneinfoes
				{
					Uuid = uuid,
					Contacts = (snapshot.Contacts ?? "{}"),
					BlackList = (snapshot.BlackList ?? "[]"),
					Settings = snapshot.Settings,
					Gallery = (snapshot.Gallery ?? "[]"),
					Recents = (snapshot.Recents ?? "[]")
				}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
			}
			catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
			{
				num = 1;
			}
			if (num == 1)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Phoneinfo.Where((Phoneinfoes pi) => pi.Uuid == uuid).Set((Phoneinfoes pi) => pi.BlackList, snapshot.BlackList).Set((Phoneinfoes pi) => pi.Contacts, snapshot.Contacts)
					.Set((Phoneinfoes pi) => pi.Settings, snapshot.Settings)
					.Set((Phoneinfoes pi) => pi.Recents, snapshot.Recents)
					.Set((Phoneinfoes pi) => pi.Gallery, snapshot.Gallery));
			}
		}
		catch (Exception e)
		{
			NeptuneEvo.Debugs.Repository.Exception(e);
			throw;
		}
	}

	public static async Task<PhoneData> Load(ServerBD db, int uuid, int phone)
	{
		PhoneData phoneData = await LoadSettings(db, uuid);
		if (!phoneData.Settings.IsAir)
		{
			PhoneData phoneData2 = phoneData;
			phoneData2.MessagesList = await NeptuneEvo.Players.Phone.Messages.Repository.Load(db, uuid, phone);
		}
		return phoneData;
	}

	private static string ContactsJson(Dictionary<int, PhoneContactsData> phoneContacts)
	{
		Dictionary<int, List<object>> dictionary = new Dictionary<int, List<object>>();
		if (phoneContacts != null)
		{
			foreach (KeyValuePair<int, PhoneContactsData> phoneContact in phoneContacts)
			{
				dictionary.Add(phoneContact.Key, new List<object>
				{
					phoneContact.Value.Name ?? "",
					phoneContact.Value.Avatar ?? ""
				});
			}
		}
		return JsonConvert.SerializeObject(dictionary);
	}

	private static Dictionary<int, PhoneContactsData> ContactsUnJson(Dictionary<int, List<object>> phoneContacts)
	{
		Dictionary<int, PhoneContactsData> dictionary = new Dictionary<int, PhoneContactsData>();
		if (phoneContacts == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<int, List<object>> phoneContact in phoneContacts)
		{
			if (phoneContact.Value != null && phoneContact.Value.Count >= 2)
			{
				dictionary.Add(phoneContact.Key, new PhoneContactsData
				{
					Name = Convert.ToString(phoneContact.Value[0]),
					Avatar = Convert.ToString(phoneContact.Value[1])
				});
			}
		}
		return dictionary;
	}

	private static string RecentsJson(List<RecentsData> phoneRecents)
	{
		List<List<object>> list = new List<List<object>>();
		if (phoneRecents != null)
		{
			foreach (RecentsData phoneRecent in phoneRecents)
			{
				list.Add(new List<object> { phoneRecent.Number, phoneRecent.Time, phoneRecent.IsCall, phoneRecent.Duration });
			}
		}
		return JsonConvert.SerializeObject(list);
	}

	private static List<RecentsData> RecentsUnJson(List<List<object>> phoneRecents)
	{
		List<RecentsData> list = new List<RecentsData>();
		if (phoneRecents == null)
		{
			return list;
		}
		foreach (List<object> phoneRecent in phoneRecents)
		{
			if (phoneRecent != null && phoneRecent.Count >= 4 && int.TryParse(Convert.ToString(phoneRecent[0]), out var result) && DateTime.TryParse(Convert.ToString(phoneRecent[1]), out var result2) && int.TryParse(Convert.ToString(phoneRecent[3]), out var result3))
			{
				list.Add(new RecentsData
				{
					Number = result,
					Time = result2,
					IsCall = NeptuneEvo.Utils.Repository.SafeConvertToBoolean(phoneRecent[2]),
					Duration = result3
				});
			}
		}
		return list;
	}

	public static string MessagesJson(List<PhoneMessageListData> phoneMessages)
	{
		List<List<object>> list = new List<List<object>>();
		if (phoneMessages == null)
		{
			return JsonConvert.SerializeObject(list);
		}
		foreach (PhoneMessageListData phoneMessage in phoneMessages)
		{
			list.Add(new List<object>
			{
				phoneMessage.IsMe,
				phoneMessage.Phone,
				phoneMessage.Text ?? "",
				phoneMessage.Type,
				ServerTime.FormatRoundTripMsk(phoneMessage.Date),
				phoneMessage.Status
			});
		}
		return JsonConvert.SerializeObject(list);
	}

	private static void SendJson(ExtPlayer player, string eventName, string json)
	{
		if (player == null)
		{
			return;
		}
		if (json == null)
		{
			json = string.Empty;
		}
		if (json.Length <= 8000)
		{
			Trigger.ClientEvent(player, eventName, json);
			return;
		}
		int num = (int)Math.Ceiling((double)json.Length / 8000.0);
		for (int i = 0; i < num; i++)
		{
			int num2 = i * 8000;
			int length = Math.Min(8000, json.Length - num2);
			string text = json.Substring(num2, length);
			Trigger.ClientEvent(player, eventName, text, i, num);
		}
	}

	public static void Init(ExtPlayer player, PhoneData phoneData)
	{
		try
		{
			if (player.GetSessionData() != null)
			{
				player.SetPhoneData(phoneData);
				string json = MessagesJson(phoneData.MessagesList);
				phoneData.MessagesList = new List<PhoneMessageListData>();
				if (string.IsNullOrEmpty(NeptuneEvo.Players.Phone.Gps.Repository.GpsListJson) || NeptuneEvo.Players.Phone.Gps.Repository.GpsListJson == "[]")
				{
					NeptuneEvo.Players.Phone.Gps.Repository.Init();
				}
				string json2 = (string.IsNullOrEmpty(NeptuneEvo.Players.Phone.Gps.Repository.GpsListJson) ? "[]" : NeptuneEvo.Players.Phone.Gps.Repository.GpsListJson);
				string json3 = (string.IsNullOrEmpty(NeptuneEvo.World.Weather.Repository.WeatherJson) ? "[]" : NeptuneEvo.World.Weather.Repository.WeatherJson);
				if (phoneData.BlackList == null)
				{
					phoneData.BlackList = new List<int>();
				}
				if (phoneData.PhoneContacts == null)
				{
					phoneData.PhoneContacts = new Dictionary<int, PhoneContactsData>();
				}
				if (phoneData.Recents == null)
				{
					phoneData.Recents = new List<RecentsData>();
				}
				if (phoneData.Gallery == null)
				{
					phoneData.Gallery = new List<List<object>>();
				}
				if (phoneData.Settings == null)
				{
					phoneData.Settings = new SettingsData();
				}
				JObject jObject = new JObject
				{
					["blackList"] = JToken.FromObject(phoneData.BlackList),
					["contacts"] = JToken.Parse(ContactsJson(phoneData.PhoneContacts)),
					["messages"] = JToken.Parse(json),
					["gps"] = JToken.Parse(json2),
					["weather"] = JToken.Parse(json3),
					["recents"] = JToken.Parse(RecentsJson(phoneData.Recents)),
					["settings"] = JToken.FromObject(phoneData.Settings),
					["gallery"] = JToken.FromObject(phoneData.Gallery)
				};
				SendJson(player, "client.phone.init", jObject.ToString(Formatting.None));
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("StartWork Exception: " + ex.ToString());
		}
	}
}
