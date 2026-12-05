using System.Collections.Generic;
using NeptuneEvo.Players.Phone.Call.Models;
using NeptuneEvo.Players.Phone.Contacts.Models;
using NeptuneEvo.Players.Phone.Messages.Models;
using NeptuneEvo.Players.Phone.Recents.Models;
using NeptuneEvo.Players.Phone.Settings.Models;

namespace NeptuneEvo.Players.Phone.Models;

public class PhoneData
{
	public bool IsOpen;

	public int SimChanging;

	public List<int> BlackList = new List<int>();

	public Dictionary<int, PhoneContactsData> PhoneContacts = new Dictionary<int, PhoneContactsData>();

	public List<PhoneMessageListData> MessagesList = new List<PhoneMessageListData>();

	public int SelectedNumber = -1;

	public Dictionary<int, HashSet<int>> DeliveredMessageIds = new Dictionary<int, HashSet<int>>();

	public CallData? Call;

	public List<List<object>> Gallery = new List<List<object>>();

	public List<RecentsData> Recents = new List<RecentsData>();

	public SettingsData Settings = new SettingsData();
}
